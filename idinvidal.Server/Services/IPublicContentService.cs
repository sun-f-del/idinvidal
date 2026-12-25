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

    /// <returns>專案不存在或未公開時為 null。</returns>
    Task<ProjectDetailDto?> GetProjectAsync(string slug, CancellationToken cancellationToken);

    Task<QualificationsDto> GetQualificationsAsync(CancellationToken cancellationToken);
}
