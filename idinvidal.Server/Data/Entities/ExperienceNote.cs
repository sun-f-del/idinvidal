namespace idinvidal.Server.Data.Entities;

/// <summary>面試準備用的素材庫，只給自己看，不會出現在任何公開 API。</summary>
public class ExperienceNote : EntityBase
{
    public DateOnly RecordedDate { get; set; }
    public required string Title { get; set; }
    public required string Content { get; set; }

    /// <summary>自由輸入、逗號分隔，例如「衝突,效能」，面試前依此篩選。</summary>
    public string? Tags { get; set; }

    public int? ProjectId { get; set; }
    public Project? Project { get; set; }
}
