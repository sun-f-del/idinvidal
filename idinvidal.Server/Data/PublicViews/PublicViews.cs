using idinvidal.Server.Data.Entities;

namespace idinvidal.Server.Data.PublicViews;

// 對應 pub schema 的 View，只包含可公開的欄位與已公開的資料。
// 新增欄位前，請先確認該欄位可以公開。

public class PublicProfile
{
    public required string FullName { get; init; }
    public required string Headline { get; init; }
    public required string Summary { get; init; }
    public string? Story { get; init; }
    public string? Keywords { get; init; }
    public string? Location { get; init; }
    public string? GitHubUrl { get; init; }
    public string? LinkedInUrl { get; init; }
}

public class PublicProfileHighlight
{
    public int Id { get; init; }
    public HighlightType Type { get; init; }
    public required string Title { get; init; }
    public required string Description { get; init; }

    /// <summary>佐證專案未公開時為 null。</summary>
    public string? ProjectSlug { get; init; }
    public string? ProjectTitle { get; init; }
    public int SortOrder { get; init; }
}

public class PublicExperience
{
    public int Id { get; init; }
    public required string DisplayName { get; init; }
    public required string JobTitle { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public required string Summary { get; init; }
    public int SortOrder { get; init; }
}

public class PublicExperienceAchievement
{
    public int Id { get; init; }
    public int ExperienceId { get; init; }
    public required string Description { get; init; }
    public int SortOrder { get; init; }
}

public class PublicProject
{
    public int Id { get; init; }
    public required string Slug { get; init; }
    public required string Title { get; init; }
    public required string Role { get; init; }
    public required string Summary { get; init; }
    public required string Problem { get; init; }
    public required string Solution { get; init; }
    public required string Result { get; init; }
    public string? Reflection { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public bool IsFeatured { get; init; }
    public string? RepoUrl { get; init; }
    public string? DemoUrl { get; init; }
    public string? VideoUrl { get; init; }

    /// <summary>所屬經歷未公開時為 null。</summary>
    public int? ExperienceId { get; init; }
    public int SortOrder { get; init; }
}

public class PublicJobLink
{
    public int Id { get; init; }
    public required string Slug { get; init; }
    public string? HeadlineOverride { get; init; }
}

/// <summary>專案未公開時整筆不會出現，前端依剩下的順序呈現即可。</summary>
public class PublicJobLinkProject
{
    public int JobLinkId { get; init; }
    public required string ProjectSlug { get; init; }
    public int SortOrder { get; init; }
}

public class PublicSkill
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string CategoryName { get; init; }
    public int CategorySortOrder { get; init; }
    public SkillLevel Level { get; init; }
    public short? StartedYear { get; init; }
    public int SortOrder { get; init; }
}

public class PublicProjectSkill
{
    public int ProjectId { get; init; }
    public int SkillId { get; init; }
    public string? EvidenceNote { get; init; }
}

public class PublicEducation
{
    public int Id { get; init; }
    public required string School { get; init; }
    public required string Major { get; init; }
    public string? Degree { get; init; }
    public DateOnly StartDate { get; init; }
    public DateOnly? EndDate { get; init; }
    public int SortOrder { get; init; }
}

public class PublicCertification
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string Issuer { get; init; }
    public DateOnly IssuedDate { get; init; }
    public DateOnly? ExpiryDate { get; init; }
    public string? CredentialUrl { get; init; }
    public int SortOrder { get; init; }
}

public class PublicLanguageSkill
{
    public int Id { get; init; }
    public required string Name { get; init; }
    public required string Level { get; init; }
    public int SortOrder { get; init; }
}

public class PublicProjectDocument
{
    public int Id { get; init; }
    public int ProjectId { get; init; }
    public required string Title { get; init; }
    public string? Description { get; init; }
    public DocumentKind Kind { get; init; }
    public required string FileName { get; init; }

    /// <summary>磁碟檔名，只供伺服器讀檔，不可放入 DTO。</summary>
    public required string StoredName { get; init; }
    public required string ContentType { get; init; }
    public long SizeBytes { get; init; }
    public int SortOrder { get; init; }
}

public class PublicQualityCheck
{
    public int Id { get; init; }
    public QualityCheckCategory Category { get; init; }
    public QualityCheckStatus Status { get; init; }
    public required string Summary { get; init; }
    public string? DetailUrl { get; init; }
    public DateOnly RanOn { get; init; }
}

public class PublicImprovementRecord
{
    public int Id { get; init; }
    public int ProjectId { get; init; }
    public required string Title { get; init; }
    public DateOnly RecordedDate { get; init; }
    public required string Problem { get; init; }
    public required string Cause { get; init; }
    public required string Action { get; init; }
    public required string Verification { get; init; }
    public int SortOrder { get; init; }
}
