namespace idinvidal.Server.Data.Entities;

/// <summary>
/// 尚未發布的編輯內容。與正式資料分開存放，修改已公開的內容時不影響前台。
/// 內容可能含有公司真名等不公開的資料，因此不建立公開 View，也不留操作紀錄（發布時才由正式資料留下）。
/// </summary>
public class ContentDraft : EntityBase
{
    /// <summary>實體類別名稱，例如 Project，對應 AuditCatalog。</summary>
    public required string EntityType { get; set; }

    /// <summary>
    /// 正在修改的資料編號，null 代表尚未建立的新資料。
    /// 沒有外部索引鍵，因此刪除正式資料時必須一併刪除草稿。
    /// </summary>
    public int? EntityId { get; set; }

    /// <summary>開始編輯時正式資料的 RowVersion，發布時用來偵測內容是否已被修改。新資料為 null。</summary>
    public byte[]? BaseRowVersion { get; set; }

    /// <summary>表單欄位的 JSON。可以是未填完的內容，發布時才驗證。不含上傳的檔案。</summary>
    public required string Content { get; set; }
}
