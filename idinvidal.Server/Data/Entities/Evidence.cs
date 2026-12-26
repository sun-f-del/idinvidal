using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace idinvidal.Server.Data.Entities;

/// <summary>專案的工程文件，檔案存在 AppStorage.Uploads，資料庫只存描述。</summary>
public class ProjectDocument : PublishableEntity
{
    public int ProjectId { get; set; }
    public Project Project { get; set; } = null!;

    public required string Title { get; set; }

    /// <summary>顯示在圖片或連結下方，說明重點。</summary>
    public string? Description { get; set; }

    public DocumentKind Kind { get; set; }

    /// <summary>原始檔名，下載時使用。</summary>
    public string FileName { get; private set; } = "";

    /// <summary>磁碟上的檔名，由系統產生，不使用使用者提供的名稱。</summary>
    public string StoredName { get; private set; } = "";

    public string ContentType { get; private set; } = "";
    public long SizeBytes { get; private set; }
    public int SortOrder { get; set; }

    /// <summary>系統畫面會直接顯示在頁面上，因此必須是圖片。</summary>
    public bool Accepts(string contentType) => Kind != DocumentKind.Screenshot || contentType.StartsWith("image/");

    public bool HasFile => StoredName != "";

    /// <summary>設定或更換檔案，四項檔案資訊一起更新。</summary>
    /// <exception cref="InvalidOperationException">這個類型不接受此格式。</exception>
    public void AttachFile(string fileName, string storedName, string contentType, long sizeBytes)
    {
        if (!Accepts(contentType))
        {
            throw new InvalidOperationException($"{Kind} 不接受 {contentType}");
        }
        (FileName, StoredName, ContentType, SizeBytes) = (fileName, storedName, contentType, sizeBytes);
    }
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

    /// <summary>只接受圖片。顯示在專案頁上方，第一張也是首頁的縮圖。</summary>
    [Display(Name = "系統畫面")]
    Screenshot = 5,
}

/// <summary>改進紀錄。必須有驗證結果才能公開。</summary>
public class ImprovementRecord : PublishableEntity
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

    public override PublishBlocker? FindPublishBlocker() =>
        string.IsNullOrWhiteSpace(Verification) ? new(nameof(Verification), "公開前必須填寫驗證方式與結果") : null;
}
