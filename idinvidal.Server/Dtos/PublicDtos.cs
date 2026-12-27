using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Dtos;

public record ProfileDto(
    string FullName,
    string Headline,
    string Summary,
    string? Story,
    string? Keywords,
    string? Location,
    string? GitHubUrl,
    string? LinkedInUrl,
    IReadOnlyList<HighlightDto> Highlights);

/// <param name="Project">佐證專案，沒有或未公開時為 null。</param>
public record HighlightDto(HighlightType Type, string Title, string Description, ProjectLinkDto? Project);

public record ProjectLinkDto(string Slug, string Title);

/// <param name="EndDate">null 代表在職。</param>
public record ExperienceDto(
    int Id,
    string CompanyName,
    string JobTitle,
    DateOnly StartDate,
    DateOnly? EndDate,
    string Summary,
    IReadOnlyList<string> Achievements,
    IReadOnlyList<ProjectLinkDto> Projects);

public record SkillCategoryDto(string Name, IReadOnlyList<SkillDto> Skills);

public record SkillDto(string Name, SkillLevel Level, int? StartedYear, IReadOnlyList<SkillEvidenceDto> Evidence);

public record SkillEvidenceDto(string ProjectSlug, string ProjectTitle, string? Note);

/// <param name="ThumbnailUrl">第一張系統畫面，沒有時為 null。</param>
public record ProjectSummaryDto(
    string Slug,
    string Title,
    string Role,
    string Summary,
    DateOnly StartDate,
    DateOnly? EndDate,
    bool IsFeatured,
    string? ThumbnailUrl,
    IReadOnlyList<string> Skills);

public record ProjectDetailDto(
    string Slug,
    string Title,
    string Role,
    string Summary,
    string Problem,
    string Solution,
    string Result,
    string? Reflection,
    DateOnly StartDate,
    DateOnly? EndDate,
    string? RepoUrl,
    string? DemoUrl,
    string? VideoUrl,
    IReadOnlyList<ProjectSkillDto> Skills,
    IReadOnlyList<ImprovementDto> Improvements,
    IReadOnlyList<DocumentDto> Documents);

public record ProjectSkillDto(string Name, string? Note);

/// <param name="Headline">覆蓋首頁的定位一句話，null 代表不覆蓋。</param>
/// <param name="FeaturedProjectSlugs">依序突顯的專案，前端依這個順序排列精選專案。</param>
public record JobLinkDto(string? Headline, IReadOnlyList<string> FeaturedProjectSlugs);

public record QualificationsDto(
    IReadOnlyList<EducationDto> Educations,
    IReadOnlyList<CertificationDto> Certifications,
    IReadOnlyList<LanguageDto> Languages);

/// <param name="EndDate">null 代表在學。</param>
public record EducationDto(string School, string Major, string? Degree, DateOnly StartDate, DateOnly? EndDate);

/// <param name="ExpiryDate">null 代表永久有效。</param>
public record CertificationDto(string Name, string Issuer, DateOnly IssuedDate, DateOnly? ExpiryDate, string? CredentialUrl);

public record LanguageDto(string Name, string Level);

/// <param name="Url">檔案網址，圖片可直接顯示。</param>
public record DocumentDto(
    string Title, string? Description, DocumentKind Kind, string Url, bool IsImage, long SizeBytes);

public record ImprovementDto(
    string Title, DateOnly RecordedDate, string Problem, string Cause, string Action, string Verification);

/// <summary>某一類品質／安全檢查最近一次的結果。</summary>
public record QualityCheckDto(
    QualityCheckCategory Category, QualityCheckStatus Status, string Summary, string? DetailUrl, DateOnly RanOn);
