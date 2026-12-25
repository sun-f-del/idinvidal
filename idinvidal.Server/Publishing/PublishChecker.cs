using System.Text.RegularExpressions;
using idinvidal.Server.Auditing;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Publishing;

/// <param name="IsLeak">公開的文字含有不公開的資料。false 為不影響安全的提醒。</param>
/// <param name="EntityType">實體類別名稱，對應 AuditCatalog。</param>
public record PublishIssue(bool IsLeak, string EntityType, int EntityId, string Title, string Message);

/// <summary>
/// 檢查公開內容：說明文字是否寫到不公開的公司真名、客戶名稱、Email 或電話，以及佐證是否完整。
/// 只能比對後台已填寫的資料，無法辨識上傳檔案的內容。
/// </summary>
public partial class PublishChecker(AppDbContext db, UploadStore files)
{
    /// <summary>不會公開的欄位。其餘文字欄位一律檢查，因此新增欄位時預設會被檢查。</summary>
    private static readonly HashSet<(Type, string)> PrivateFields =
    [
        (typeof(Profile), nameof(Profile.Email)),
        (typeof(Profile), nameof(Profile.Phone)),
        (typeof(Experience), nameof(Experience.CompanyName)),
        (typeof(Project), nameof(Project.ClientName)),
        (typeof(ProjectDocument), nameof(ProjectDocument.StoredName)),
        (typeof(ProjectDocument), nameof(ProjectDocument.ContentType)),
    ];

    private sealed record Term(string Label, string Text, bool IsPhone = false);

    /// <summary>檢查即將儲存的一筆資料，以尚未儲存的內容為準。</summary>
    public async Task<List<string>> FindLeaksAsync(EntityBase entity, CancellationToken cancellationToken = default) =>
        FindLeaks(entity, await LoadTermsAsync(entity, cancellationToken));

    /// <summary>檢查所有已公開的內容，外洩風險排在前面。</summary>
    public async Task<List<PublishIssue>> CheckAllAsync(CancellationToken cancellationToken = default)
    {
        var terms = await LoadTermsAsync(null, cancellationToken);
        var projects = await db.Projects.AsNoTracking().Include(x => x.ProjectSkills).ToListAsync(cancellationToken);
        var publicProjects = projects.Where(x => x.IsPublished).ToDictionary(x => x.Id);
        var provenSkills = publicProjects.Values.SelectMany(x => x.ProjectSkills).Select(x => x.SkillId).ToHashSet();

        List<EntityBase> entities =
        [
            .. await db.Profiles.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.Experiences.AsNoTracking().Include(x => x.Achievements).ToListAsync(cancellationToken),
            .. projects,
            .. await db.ProjectDocuments.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.ImprovementRecords.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.Skills.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.SkillCategories.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.ProfileHighlights.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.Educations.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.Certifications.AsNoTracking().ToListAsync(cancellationToken),
            .. await db.LanguageSkills.AsNoTracking().ToListAsync(cancellationToken),
        ];

        var issues = new List<PublishIssue>();
        foreach (var entity in entities.Where(IsPublic))
        {
            issues.AddRange(FindLeaks(entity, terms).Select(x => Issue(entity, true, x)));

            var reminder = entity switch
            {
                ProjectDocument x when files.Find(x.StoredName) is null => "檔案遺失，訪客無法開啟，請重新上傳",
                ProjectDocument x when !publicProjects.ContainsKey(x.ProjectId) => "所屬專案未公開，訪客看不到這份文件",
                ImprovementRecord x when !publicProjects.ContainsKey(x.ProjectId) => "所屬專案未公開，訪客看不到這筆紀錄",
                ProfileHighlight { Type: HighlightType.Strength, ProjectId: null } => "沒有佐證專案",
                ProfileHighlight { ProjectId: { } id } when !publicProjects.ContainsKey(id) => "佐證專案未公開，訪客看不到佐證連結",
                Skill x when !provenSkills.Contains(x.Id) => "沒有任何公開專案使用這項技能，不會出現在首頁",
                _ => null,
            };
            if (reminder is not null)
            {
                issues.Add(Issue(entity, false, reminder));
            }
        }
        return [.. issues.OrderByDescending(x => x.IsLeak)];
    }

    /// <summary>沒有公開開關的內容（個人資料、技能分類）視為公開。</summary>
    public static bool IsPublic(EntityBase entity) => entity is not IPublishable { IsPublished: false };

    private static PublishIssue Issue(EntityBase entity, bool isLeak, string message)
    {
        var type = entity.GetType();
        var title = (string)type.GetProperty(AuditCatalog.Types[type].TitleField)!.GetValue(entity)!;
        return new PublishIssue(isLeak, type.Name, entity.Id, title, message);
    }

    private static List<string> FindLeaks(EntityBase entity, List<Term> terms) =>
        [.. PublicTexts(entity)
            .SelectMany(text => terms.Where(term => Contains(text.Value, term))
                .Select(term => $"「{text.Label}」含有{term.Label}「{term.Text}」"))
            .Distinct()];

    private static bool Contains(string text, Term term) => term.IsPhone
        ? PhoneSeparators().Replace(text, "").Contains(PhoneSeparators().Replace(term.Text, ""))
        : text.Contains(term.Text, StringComparison.OrdinalIgnoreCase);

    private static IEnumerable<(string Label, string Value)> PublicTexts(EntityBase entity)
    {
        var type = entity.GetType();
        foreach (var field in AuditCatalog.Types[type].Fields.Where(x => !PrivateFields.Contains((type, x.Name))))
        {
            IEnumerable<string?> values = (field.Name, entity) switch
            {
                (AuditCatalog.AchievementsField, Experience x) => x.Achievements.Select(a => a.Description),
                (AuditCatalog.SkillsField, Project x) => x.ProjectSkills.Select(s => s.EvidenceNote),
                _ => [type.GetProperty(field.Name)!.GetValue(entity) as string],
            };
            foreach (var value in values)
            {
                if (!string.IsNullOrEmpty(value))
                {
                    yield return (field.Label, value);
                }
            }
        }
    }

    /// <param name="current">正在編輯的資料，取代資料庫中的舊值。</param>
    private async Task<List<Term>> LoadTermsAsync(EntityBase? current, CancellationToken cancellationToken)
    {
        var companies = await db.Experiences.AsNoTracking()
            .Select(x => new { x.Id, x.CompanyName, x.DisplayName }).ToListAsync(cancellationToken);
        if (current is Experience experience)
        {
            companies.RemoveAll(x => x.Id == experience.Id);
            companies.Add(new { experience.Id, experience.CompanyName, experience.DisplayName });
        }
        var clients = await db.Projects.AsNoTracking()
            .Select(x => new { x.Id, x.ClientName }).ToListAsync(cancellationToken);
        if (current is Project project)
        {
            clients.RemoveAll(x => x.Id == project.Id);
            clients.Add(new { project.Id, project.ClientName });
        }
        var profile = current as Profile ?? await db.Profiles.AsNoTracking().SingleOrDefaultAsync(cancellationToken);

        // 公開顯示名稱已使用真名的公司，視為可以公開
        var openNames = companies.Select(x => x.DisplayName).ToList();
        var terms = companies.Select(x => new Term("公司真實名稱", ShortName(x.CompanyName)))
            .Concat(clients.Select(x => new Term("客戶名稱", ShortName(x.ClientName))))
            .Where(x => x.Text.Length >= 2 && !openNames.Any(name => name.Contains(x.Text, StringComparison.OrdinalIgnoreCase)))
            .ToList();
        if (profile?.Email is { Length: > 0 } email)
        {
            terms.Add(new Term("Email", email));
        }
        if (profile?.Phone is { } phone && phone.Count(char.IsDigit) >= 7)
        {
            terms.Add(new Term("電話", phone, IsPhone: true));
        }
        return [.. terms.Distinct()];
    }

    /// <summary>說明文字通常只寫簡稱，因此去掉公司類型再比對。</summary>
    private static string ShortName(string? name) => CompanySuffix().Replace(name ?? "", "").Trim();

    [GeneratedRegex("(股份)?有限公司$")]
    private static partial Regex CompanySuffix();

    [GeneratedRegex(@"[\s\-()（）.]")]
    private static partial Regex PhoneSeparators();
}
