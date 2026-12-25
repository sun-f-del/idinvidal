namespace idinvidal.Server.Data.Entities;

/// <summary>可在後台切換是否公開的內容。</summary>
public interface IPublishable
{
    bool IsPublished { get; set; }
}

public abstract class EntityBase
{
    public int Id { get; set; }

    /// <summary>UTC，由 AppDbContext 自動填入。</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>UTC，由 AppDbContext 自動填入。</summary>
    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}
