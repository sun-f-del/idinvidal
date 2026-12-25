using idinvidal.Server.Data;
using idinvidal.Server.Dtos;
using idinvidal.Server.Services;
using Microsoft.EntityFrameworkCore;
using QuestPDF.Fluent;

namespace idinvidal.Server.Pdf;

public record CvPdfOptions(bool IncludePhone, bool UseRealCompanyNames, int ProjectCount);

public record CvPdfFile(byte[] Content, string FileName);

public record CvPdfData(
    ProfileDto Profile,
    string? Email,
    string? Phone,
    IReadOnlyList<ExperienceDto> Experiences,
    IReadOnlyList<SkillCategoryDto> Skills,
    IReadOnlyList<ProjectDetailDto> Projects,
    QualificationsDto Qualifications);

/// <summary>
/// 供訪客下載的 PDF 履歷。只依賴公開服務，因此讀不到 Email、電話與公司真名。
/// 不可注入 AppDbContext。
/// </summary>
public class PublicCvPdfService(IPublicContentService content)
{
    /// <summary>與後台下載的預設專案數相同。</summary>
    private const int ProjectCount = 3;

    /// <returns>尚未填寫個人資料時為 null。</returns>
    public async Task<CvPdfFile?> GenerateAsync(CancellationToken cancellationToken) =>
        await LoadAsync(ProjectCount, cancellationToken) is { } data ? Render(data) : null;

    /// <summary>載入公開內容，聯絡資料為 null。</summary>
    public async Task<CvPdfData?> LoadAsync(int projectCount, CancellationToken cancellationToken)
    {
        if (await content.GetProfileAsync(cancellationToken) is not { } profile)
        {
            return null;
        }

        var projects = new List<ProjectDetailDto>();
        foreach (var summary in (await content.GetProjectsAsync(cancellationToken)).Take(projectCount))
        {
            if (await content.GetProjectAsync(summary.Slug, cancellationToken) is { } project)
            {
                projects.Add(project);
            }
        }

        return new CvPdfData(
            profile,
            Email: null,
            Phone: null,
            await content.GetExperiencesAsync(cancellationToken),
            await content.GetSkillsAsync(cancellationToken),
            projects,
            await content.GetQualificationsAsync(cancellationToken));
    }

    public static CvPdfFile Render(CvPdfData data) =>
        new(new CvDocument(data).GeneratePdf(), $"履歷_{data.Profile.FullName}_{DateTime.Now:yyyyMMdd}.pdf");
}

/// <summary>後台下載的 PDF 履歷：在公開內容之外，加入 Email，並可選擇加入電話與公司真名。</summary>
public class CvPdfService(PublicCvPdfService publicCv, AppDbContext db)
{
    /// <returns>尚未填寫個人資料時為 null。</returns>
    public async Task<CvPdfFile?> GenerateAsync(CvPdfOptions options, CancellationToken cancellationToken)
    {
        if (await publicCv.LoadAsync(options.ProjectCount, cancellationToken) is not { } data)
        {
            return null;
        }

        var contact = await db.Profiles.Select(x => new { x.Email, x.Phone }).SingleAsync(cancellationToken);
        data = data with { Email = contact.Email, Phone = options.IncludePhone ? contact.Phone : null };

        if (options.UseRealCompanyNames)
        {
            var ids = data.Experiences.Select(x => x.Id).ToList();
            var names = await db.Experiences.Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.CompanyName, cancellationToken);
            data = data with
            {
                Experiences = [.. data.Experiences.Select(x => x with { CompanyName = names.GetValueOrDefault(x.Id, x.CompanyName) })],
            };
        }

        return PublicCvPdfService.Render(data);
    }
}
