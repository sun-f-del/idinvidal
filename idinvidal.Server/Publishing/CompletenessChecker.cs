using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Publishing;

/// <param name="Controller">處理這個項目的後台頁面。</param>
/// <param name="Id">要修改的資料，null 代表整個段落。</param>
public record MissingItem(string Controller, string Action, int? Id, string Title, string Message);

/// <param name="IsDone">已有公開內容。</param>
public record SectionStatus(string Controller, string Label, bool IsDone);

public record Completeness(List<SectionStatus> Sections, List<MissingItem> Missing);

/// <summary>
/// 找出履歷還可以補充的內容，包含未公開的資料。只是建議，不影響公開。
/// 與 PublishChecker 不同：後者檢查已公開的內容是否外洩或失效。
/// </summary>
public class CompletenessChecker(AppDbContext db)
{
    public async Task<Completeness> CheckAsync(CancellationToken cancellationToken = default)
    {
        var profile = await db.Profiles.AsNoTracking().SingleOrDefaultAsync(cancellationToken);
        List<SectionStatus> sections = [new("Profile", "個人資料", profile is not null)];
        List<MissingItem> missing = [];

        if (profile is null)
        {
            missing.Add(new("Profile", "Index", null, "個人資料", "尚未填寫"));
        }
        else
        {
            AddItem("Profile", "Index", null, "個人資料",
                profile.Email is null ? "沒有 Email，完整版 PDF 不會有聯絡方式" : null,
                profile.GitHubUrl is null && profile.LinkedInUrl is null ? "沒有 GitHub 或 LinkedIn 網址" : null);
        }

        // 證照與語言不是每個人都有，因此不列入
        await AddSectionAsync("Experiences", "工作經歷", db.Experiences);
        await AddSectionAsync("Projects", "專案", db.Projects);
        await AddSectionAsync("Skills", "技能", db.Skills);
        await AddSectionAsync("Highlights", "適合度與優點", db.ProfileHighlights);
        await AddSectionAsync("Educations", "學歷", db.Educations);

        var experiences = await db.Experiences.AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate)
            .Select(x => new { x.Id, Title = x.DisplayName + "｜" + x.JobTitle, Results = x.Achievements.Select(a => a.Description).ToList() })
            .ToListAsync(cancellationToken);
        foreach (var x in experiences)
        {
            AddItem("Experiences", "Edit", x.Id, $"工作經歷：{x.Title}",
                x.Results.Count == 0 ? "沒有成果" : x.Results.Any(HasNumber) ? null : NoNumber);
        }

        var projects = await db.Projects.AsNoTracking()
            .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate)
            .Select(x => new
            {
                x.Id, x.Title, x.Result, x.Reflection,
                HasSkill = x.ProjectSkills.Any(),
                HasEvidence = db.ProjectDocuments.Any(d => d.ProjectId == x.Id) || db.ImprovementRecords.Any(r => r.ProjectId == x.Id),
            })
            .ToListAsync(cancellationToken);
        foreach (var x in projects)
        {
            AddItem("Projects", "Edit", x.Id, $"專案：{x.Title}",
                HasNumber(x.Result) ? null : NoNumber,
                x.HasSkill ? null : "沒有勾選使用的技能",
                x.HasEvidence ? null : "沒有工程文件或改進紀錄",
                string.IsNullOrWhiteSpace(x.Reflection) ? "沒有寫反思，面試被追問時比較難展開" : null);
        }

        var improvements = await db.ImprovementRecords.AsNoTracking()
            .Where(x => x.Verification == null).OrderBy(x => x.SortOrder)
            .Select(x => new { x.Id, x.Title }).ToListAsync(cancellationToken);
        foreach (var x in improvements)
        {
            AddItem("Improvements", "Edit", x.Id, $"改進紀錄：{x.Title}", "尚未填寫驗證結果，填寫後才能公開");
        }
        return new Completeness(sections, missing);

        async Task AddSectionAsync<T>(string controller, string label, IQueryable<T> items) where T : PublishableEntity
        {
            var isDone = await items.AnyAsync(x => x.IsPublished, cancellationToken);
            sections.Add(new(controller, label, isDone));
            if (!isDone)
            {
                var hasAny = await items.AnyAsync(cancellationToken);
                missing.Add(new(controller, hasAny ? "Index" : "Create", null, label, hasAny ? "已有資料，但都未公開" : "尚未新增"));
            }
        }

        void AddItem(string controller, string action, int? id, string title, params string?[] messages)
        {
            var text = string.Join("；", messages.OfType<string>());
            if (text.Length > 0)
            {
                missing.Add(new(controller, action, id, title, text));
            }
        }
    }

    private const string NoNumber = "成果沒有數字，可補上實際量測的前後差異";

    private static bool HasNumber(string text) => text.Any(char.IsDigit);
}
