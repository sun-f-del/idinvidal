using idinvidal.Server.Data.Entities;
using idinvidal.Server.Files;

namespace idinvidal.Server.Publishing;

/// <summary>規則共用的資料，只查詢一次。</summary>
/// <param name="ProjectIds">已公開的專案。</param>
/// <param name="ProvenSkillIds">已公開的專案使用的技能。</param>
public record PublicFacts(IReadOnlySet<int> ProjectIds, IReadOnlySet<int> ProvenSkillIds);

/// <summary>
/// 已公開內容的提醒，不影響安全。新增規則時繼承 PublishRule，並加入 AddPublishChecks。
/// </summary>
public interface IPublishRule
{
    /// <summary>不適用或沒有問題時回傳 null。</summary>
    string? Check(EntityBase entity, PublicFacts facts);
}

public abstract class PublishRule<TEntity> : IPublishRule where TEntity : EntityBase
{
    public string? Check(EntityBase entity, PublicFacts facts) => entity is TEntity x ? Check(x, facts) : null;

    protected abstract string? Check(TEntity entity, PublicFacts facts);
}

public class DocumentFileExistsRule(UploadStore files) : PublishRule<ProjectDocument>
{
    protected override string? Check(ProjectDocument entity, PublicFacts facts) =>
        files.Find(entity.StoredName) is null ? "檔案遺失，訪客無法開啟，請重新上傳" : null;
}

public class DocumentProjectIsPublicRule : PublishRule<ProjectDocument>
{
    protected override string? Check(ProjectDocument entity, PublicFacts facts) =>
        facts.ProjectIds.Contains(entity.ProjectId) ? null : "所屬專案未公開，訪客看不到這份文件";
}

public class ImprovementProjectIsPublicRule : PublishRule<ImprovementRecord>
{
    protected override string? Check(ImprovementRecord entity, PublicFacts facts) =>
        facts.ProjectIds.Contains(entity.ProjectId) ? null : "所屬專案未公開，訪客看不到這筆紀錄";
}

public class StrengthHasProjectRule : PublishRule<ProfileHighlight>
{
    protected override string? Check(ProfileHighlight entity, PublicFacts facts) =>
        entity is { Type: HighlightType.Strength, ProjectId: null } ? "沒有佐證專案" : null;
}

public class HighlightProjectIsPublicRule : PublishRule<ProfileHighlight>
{
    protected override string? Check(ProfileHighlight entity, PublicFacts facts) =>
        entity.ProjectId is { } id && !facts.ProjectIds.Contains(id) ? "佐證專案未公開，訪客看不到佐證連結" : null;
}

public class SkillIsProvenRule : PublishRule<Skill>
{
    protected override string? Check(Skill entity, PublicFacts facts) =>
        facts.ProvenSkillIds.Contains(entity.Id) ? null : "沒有任何公開專案使用這項技能，不會出現在首頁";
}

public class CertificationNotExpiredRule : PublishRule<Certification>
{
    protected override string? Check(Certification entity, PublicFacts facts) =>
        entity.ExpiryDate is { } expiry && expiry < DateOnly.FromDateTime(DateTime.UtcNow) ? "已過期，考慮續證或下架" : null;
}

public static class PublishCheckRegistration
{
    public static IServiceCollection AddPublishChecks(this IServiceCollection services) => services
        .AddSingleton<IPublishRule, DocumentFileExistsRule>()
        .AddSingleton<IPublishRule, DocumentProjectIsPublicRule>()
        .AddSingleton<IPublishRule, ImprovementProjectIsPublicRule>()
        .AddSingleton<IPublishRule, StrengthHasProjectRule>()
        .AddSingleton<IPublishRule, HighlightProjectIsPublicRule>()
        .AddSingleton<IPublishRule, SkillIsProvenRule>()
        .AddSingleton<IPublishRule, CertificationNotExpiredRule>()
        .AddScoped<PublishChecker>();
}
