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
/// 產生 PDF 履歷。履歷內容取自公開服務，因此不會包含未公開的項目；
/// 只有聯絡資料與公司真名另外從後台資料讀取。
/// </summary>
public class CvPdfService(IPublicContentService content, AppDbContext db)
{
    /// <returns>尚未填寫個人資料時為 null。</returns>
    public async Task<CvPdfFile?> GenerateAsync(CvPdfOptions options, CancellationToken cancellationToken)
    {
        if (await content.GetProfileAsync(cancellationToken) is not { } profile)
        {
            return null;
        }

        var contact = await db.Profiles.Select(x => new { x.Email, x.Phone }).SingleAsync(cancellationToken);

        var experiences = await content.GetExperiencesAsync(cancellationToken);
        if (options.UseRealCompanyNames)
        {
            var ids = experiences.Select(x => x.Id).ToList();
            var names = await db.Experiences.Where(x => ids.Contains(x.Id))
                .ToDictionaryAsync(x => x.Id, x => x.CompanyName, cancellationToken);
            experiences = [.. experiences.Select(x => x with { CompanyName = names.GetValueOrDefault(x.Id, x.CompanyName) })];
        }

        var projects = new List<ProjectDetailDto>();
        foreach (var summary in (await content.GetProjectsAsync(cancellationToken)).Take(options.ProjectCount))
        {
            if (await content.GetProjectAsync(summary.Slug, cancellationToken) is { } project)
            {
                projects.Add(project);
            }
        }

        var data = new CvPdfData(
            profile,
            contact.Email,
            options.IncludePhone ? contact.Phone : null,
            experiences,
            await content.GetSkillsAsync(cancellationToken),
            projects,
            await content.GetQualificationsAsync(cancellationToken));

        return new CvPdfFile(new CvDocument(data).GeneratePdf(), $"履歷_{profile.FullName}.pdf");
    }
}
