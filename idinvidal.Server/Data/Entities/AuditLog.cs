using System.ComponentModel.DataAnnotations;

namespace idinvidal.Server.Data.Entities;

/// <summary>後台操作紀錄，只新增，不修改也不刪除。由 AppDbContext 在儲存時自動寫入。</summary>
public class AuditLog
{
    public int Id { get; set; }

    /// <summary>UTC。</summary>
    public DateTime OccurredAt { get; set; }

    /// <summary>操作者的登入帳號。</summary>
    public required string Actor { get; set; }

    public AuditAction Action { get; set; }

    /// <summary>實體類別名稱，例如 Project，對應 AuditCatalog。</summary>
    public required string EntityType { get; set; }

    public int EntityId { get; set; }

    /// <summary>操作當時的名稱，資料刪除後仍可辨識。</summary>
    public required string Title { get; set; }

    /// <summary>欄位異動的 JSON，內容為 AuditChange 陣列。</summary>
    public required string Changes { get; set; }
}

public enum AuditAction : byte
{
    [Display(Name = "新增")]
    Created = 1,

    [Display(Name = "修改")]
    Updated = 2,

    [Display(Name = "刪除")]
    Deleted = 3,
}
