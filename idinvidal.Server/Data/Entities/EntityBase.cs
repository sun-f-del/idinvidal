namespace idinvidal.Server.Data.Entities;

public abstract class EntityBase
{
    public int Id { get; set; }

    /// <summary>UTC，由 AppDbContext 自動填入。</summary>
    public DateTime CreatedAt { get; set; }

    /// <summary>UTC，由 AppDbContext 自動填入。</summary>
    public DateTime UpdatedAt { get; set; }

    public byte[] RowVersion { get; set; } = [];
}

/// <param name="Field">需要修改的欄位。</param>
public record PublishBlocker(string Field, string Message);

/// <summary>可在後台切換是否公開的內容。只能透過 Publish 公開，確保符合該內容的公開條件。</summary>
public abstract class PublishableEntity : EntityBase
{
    public bool IsPublished { get; private set; }

    /// <summary>目前不能公開的原因，可以公開時為 null。</summary>
    public virtual PublishBlocker? FindPublishBlocker() => null;

    /// <exception cref="InvalidOperationException">不符合公開條件。</exception>
    public void Publish()
    {
        if (FindPublishBlocker() is { } blocker)
        {
            throw new InvalidOperationException(blocker.Message);
        }
        IsPublished = true;
    }

    public void Unpublish() => IsPublished = false;
}
