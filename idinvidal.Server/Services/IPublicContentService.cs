using idinvidal.Server.Dtos;

namespace idinvidal.Server.Services;

/// <summary>查詢可公開的履歷內容。</summary>
public interface IPublicContentService
{
    /// <returns>尚未建立個人資料時為 null。</returns>
    Task<ProfileDto?> GetProfileAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ExperienceDto>> GetExperiencesAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<SkillCategoryDto>> GetSkillsAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<ProjectSummaryDto>> GetProjectsAsync(CancellationToken cancellationToken);

    /// <summary>專案是否存在且已公開。</summary>
    Task<bool> ProjectExistsAsync(string slug, CancellationToken cancellationToken);

    /// <returns>專案不存在或未公開時為 null。</returns>
    Task<ProjectDetailDto?> GetProjectAsync(string slug, CancellationToken cancellationToken);

    Task<QualificationsDto> GetQualificationsAsync(CancellationToken cancellationToken);

    /// <returns>找不到這個連結時為 null。</returns>
    Task<JobLinkDto?> GetJobLinkAsync(string slug, CancellationToken cancellationToken);

    /// <summary>每一類最近一次的品質／安全檢查結果。</summary>
    Task<IReadOnlyList<QualityCheckDto>> GetQualityChecksAsync(CancellationToken cancellationToken);
}
