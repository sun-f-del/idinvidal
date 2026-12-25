using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace idinvidal.Server.Data.Entities;

/// <summary>專案的工程文件，檔案存在 AppStorage.Uploads，資料庫只存描述。</summary>
public class ProjectDocument : EntityBase, IPublishable
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public required string Title { get; set; }
    public DocumentKind Kind { get; set; }

    /// <summary>原始檔名，下載時使用。</summary>
    public required string FileName { get; set; }

    /// <summary>磁碟上的檔名，由系統產生，不使用使用者提供的名稱。</summary>
    public required string StoredName { get; set; }

    public required string ContentType { get; set; }
    public long SizeBytes { get; set; }
    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<DocumentKind>))]
public enum DocumentKind : byte
{
    [Display(Name = "需求文件")]
    Requirement = 1,

    [Display(Name = "流程圖")]
    Diagram = 2,

    [Display(Name = "測試證據")]
    TestEvidence = 3,

    [Display(Name = "其他")]
    Other = 4,
}

/// <summary>改進紀錄。必須有驗證結果才能公開。</summary>
public class ImprovementRecord : EntityBase, IPublishable
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public required string Title { get; set; }
    public DateOnly RecordedDate { get; set; }
    public required string Problem { get; set; }
    public required string Cause { get; set; }
    public required string Action { get; set; }

    /// <summary>如何驗證及結果，尚未驗證時為 null。</summary>
    public string? Verification { get; set; }

    public int SortOrder { get; set; }
    public bool IsPublished { get; set; }
}
