using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Dtos;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Services;

/// <remarks>只能使用 PublicDbContext，確保讀不到未公開的資料。</remarks>
public class PublicContentService(PublicDbContext db) : IPublicContentService
{
    private const string DocumentPath = "/api/documents/";

    public async Task<ProfileDto?> GetProfileAsync(CancellationToken cancellationToken)
    {
        var profile = await db.Profiles.SingleOrDefaultAsync(cancellationToken);
        if (profile is null)
        {
            return null;
        }

        var highlights = await db.ProfileHighlights
            .OrderBy(h => h.Type).ThenBy(h => h.SortOrder).ThenBy(h => h.Id)
            .ToListAsync(cancellationToken);

        return new ProfileDto(
            profile.FullName,
            profile.Headline,
            profile.Summary,
            profile.Story,
            profile.Keywords,
            profile.Location,
            profile.GitHubUrl,
            profile.LinkedInUrl,
            highlights.ConvertAll(h => new HighlightDto(
                h.Type,
                h.Title,
                h.Description,
                h.ProjectSlug is null ? null : new ProjectLinkDto(h.ProjectSlug, h.ProjectTitle!))));
    }

    public async Task<IReadOnlyList<ExperienceDto>> GetExperiencesAsync(CancellationToken cancellationToken)
    {
        var experiences = await db.Experiences
            .OrderBy(e => e.SortOrder).ThenByDescending(e => e.StartDate).ThenBy(e => e.Id)
            .ToListAsync(cancellationToken);

        var achievements = (await db.ExperienceAchievements
                .OrderBy(a => a.SortOrder).ThenBy(a => a.Id)
                .ToListAsync(cancellationToken))
            .ToLookup(a => a.ExperienceId, a => a.Description);

        var projects = (await db.Projects
                .Where(p => p.ExperienceId != null)
                .OrderBy(p => p.SortOrder).ThenByDescending(p => p.StartDate).ThenBy(p => p.Id)
                .Select(p => new { p.ExperienceId, p.Slug, p.Title })
                .ToListAsync(cancellationToken))
            .ToLookup(p => p.ExperienceId!.Value, p => new ProjectLinkDto(p.Slug, p.Title));

        return experiences.ConvertAll(e => new ExperienceDto(
            e.Id, e.DisplayName, e.JobTitle, e.StartDate, e.EndDate, e.Summary,
            [.. achievements[e.Id]], [.. projects[e.Id]]));
    }

    public async Task<IReadOnlyList<SkillCategoryDto>> GetSkillsAsync(CancellationToken cancellationToken)
    {
        var skills = await db.Skills
            .OrderBy(s => s.CategorySortOrder).ThenBy(s => s.CategoryName)
            .ThenBy(s => s.SortOrder).ThenBy(s => s.Name)
            .ToListAsync(cancellationToken);

        var evidence = (await (
                from link in db.ProjectSkills
                join project in db.Projects on link.ProjectId equals project.Id
                orderby project.SortOrder, project.StartDate descending, project.Id
                select new { link.SkillId, project.Slug, project.Title, link.EvidenceNote })
            .ToListAsync(cancellationToken))
            .ToLookup(x => x.SkillId, x => new SkillEvidenceDto(x.Slug, x.Title, x.EvidenceNote));

        return [.. skills
            .GroupBy(s => s.CategoryName)
            .Select(g => new SkillCategoryDto(
                g.Key,
                [.. g.Select(s => new SkillDto(s.Name, s.Level, s.StartedYear, [.. evidence[s.Id]]))]))];
    }

    public async Task<IReadOnlyList<ProjectSummaryDto>> GetProjectsAsync(CancellationToken cancellationToken)
    {
        // 列表不需要 Problem、Solution、Result 等長文字
        var projects = await db.Projects
            .OrderByDescending(p => p.IsFeatured).ThenBy(p => p.SortOrder)
            .ThenByDescending(p => p.StartDate).ThenBy(p => p.Id)
            .Select(p => new { p.Id, p.Slug, p.Title, p.Role, p.Summary, p.StartDate, p.EndDate, p.IsFeatured })
            .ToListAsync(cancellationToken);

        var skills = (await (
                from link in db.ProjectSkills
                join skill in db.Skills on link.SkillId equals skill.Id
                orderby skill.CategorySortOrder, skill.SortOrder, skill.Name
                select new { link.ProjectId, skill.Name })
            .ToListAsync(cancellationToken))
            .ToLookup(x => x.ProjectId, x => x.Name);

        var screenshots = (await db.ProjectDocuments
                .Where(x => x.Kind == DocumentKind.Screenshot)
                .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
                .Select(x => new { x.ProjectId, x.Id })
                .ToListAsync(cancellationToken))
            .ToLookup(x => x.ProjectId, x => DocumentPath + x.Id);

        return projects.ConvertAll(p => new ProjectSummaryDto(
            p.Slug, p.Title, p.Role, p.Summary, p.StartDate, p.EndDate, p.IsFeatured,
            screenshots[p.Id].FirstOrDefault(), [.. skills[p.Id]]));
    }

    public Task<bool> ProjectExistsAsync(string slug, CancellationToken cancellationToken) =>
        db.Projects.AnyAsync(p => p.Slug == slug, cancellationToken);

    public async Task<ProjectDetailDto?> GetProjectAsync(string slug, CancellationToken cancellationToken)
    {
        var project = await db.Projects.SingleOrDefaultAsync(p => p.Slug == slug, cancellationToken);
        if (project is null)
        {
            return null;
        }

        var skills = await (
                from link in db.ProjectSkills
                join skill in db.Skills on link.SkillId equals skill.Id
                where link.ProjectId == project.Id
                orderby skill.CategorySortOrder, skill.SortOrder, skill.Name
                select new ProjectSkillDto(skill.Name, link.EvidenceNote))
            .ToListAsync(cancellationToken);

        var improvements = await db.ImprovementRecords
            .Where(x => x.ProjectId == project.Id)
            .OrderBy(x => x.SortOrder).ThenByDescending(x => x.RecordedDate).ThenBy(x => x.Id)
            .Select(x => new ImprovementDto(x.Title, x.RecordedDate, x.Problem, x.Cause, x.Action, x.Verification))
            .ToListAsync(cancellationToken);

        var documents = await db.ProjectDocuments
            .Where(x => x.ProjectId == project.Id)
            .OrderBy(x => x.Kind).ThenBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new DocumentDto(
                x.Title, x.Description, x.Kind, DocumentPath + x.Id, x.ContentType.StartsWith("image/"), x.SizeBytes))
            .ToListAsync(cancellationToken);

        return new ProjectDetailDto(
            project.Slug, project.Title, project.Role, project.Summary,
            project.Problem, project.Solution, project.Result, project.Reflection,
            project.StartDate, project.EndDate, project.RepoUrl, project.DemoUrl, project.VideoUrl,
            skills, improvements, documents);
    }

    public async Task<JobLinkDto?> GetJobLinkAsync(string slug, CancellationToken cancellationToken)
    {
        var link = await db.JobLinks.SingleOrDefaultAsync(x => x.Slug == slug, cancellationToken);
        if (link is null)
        {
            return null;
        }
        var slugs = await db.JobLinkProjects
            .Where(x => x.JobLinkId == link.Id)
            .OrderBy(x => x.SortOrder)
            .Select(x => x.ProjectSlug)
            .ToListAsync(cancellationToken);
        return new JobLinkDto(link.HeadlineOverride, slugs);
    }

    public async Task<IReadOnlyList<QualityCheckDto>> GetQualityChecksAsync(CancellationToken cancellationToken)
    {
        var checks = await db.QualityChecks.ToListAsync(cancellationToken);
        return [.. checks
            .GroupBy(x => x.Category)
            .Select(g => g.OrderByDescending(x => x.RanOn).ThenByDescending(x => x.Id).First())
            .OrderBy(x => x.Category)
            .Select(x => new QualityCheckDto(x.Category, x.Status, x.Summary, x.DetailUrl, x.RanOn))];
    }

    public async Task<QualificationsDto> GetQualificationsAsync(CancellationToken cancellationToken) => new(
        await db.Educations
            .OrderBy(x => x.SortOrder).ThenByDescending(x => x.StartDate).ThenBy(x => x.Id)
            .Select(x => new EducationDto(x.School, x.Major, x.Degree, x.StartDate, x.EndDate))
            .ToListAsync(cancellationToken),
        await db.Certifications
            .OrderBy(x => x.SortOrder).ThenByDescending(x => x.IssuedDate).ThenBy(x => x.Id)
            .Select(x => new CertificationDto(x.Name, x.Issuer, x.IssuedDate, x.ExpiryDate, x.CredentialUrl))
            .ToListAsync(cancellationToken),
        await db.LanguageSkills
            .OrderBy(x => x.SortOrder).ThenBy(x => x.Id)
            .Select(x => new LanguageDto(x.Name, x.Level))
            .ToListAsync(cancellationToken));
}
