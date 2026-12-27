using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace idinvidal.Server.Data.Entities;

/// <summary>履歷網站本身的品質與安全檢查紀錄（測試、掃描等），供技術頁顯示最新狀態。</summary>
public class QualityCheck : EntityBase
{
    public QualityCheckCategory Category { get; set; }
    public QualityCheckStatus Status { get; set; }

    public required string Summary { get; set; }

    /// <summary>選填的參考連結，例如 CI 執行紀錄。</summary>
    public string? DetailUrl { get; set; }

    public DateOnly RanOn { get; set; }
}

[JsonConverter(typeof(JsonStringEnumConverter<QualityCheckCategory>))]
public enum QualityCheckCategory : byte
{
    [Display(Name = "單元測試")]
    UnitTest = 1,

    [Display(Name = "整合測試")]
    IntegrationTest = 2,

    [Display(Name = "源碼掃描")]
    Sast = 3,

    [Display(Name = "套件弱點掃描")]
    Sca = 4,

    [Display(Name = "密鑰掃描")]
    SecretsScan = 5,

    [Display(Name = "動態掃描")]
    Dast = 6,

    [Display(Name = "主機掃描")]
    HostScan = 7,
}

[JsonConverter(typeof(JsonStringEnumConverter<QualityCheckStatus>))]
public enum QualityCheckStatus : byte
{
    [Display(Name = "通過")]
    Pass = 1,

    [Display(Name = "警告")]
    Warn = 2,

    [Display(Name = "失敗")]
    Fail = 3,
}
