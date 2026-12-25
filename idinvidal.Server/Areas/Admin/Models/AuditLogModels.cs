using System.ComponentModel.DataAnnotations;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace idinvidal.Server.Areas.Admin.Models;

/// <summary>操作紀錄的查詢條件與結果。條件放在網址，方便保存與返回。</summary>
public class AuditLogSearch
{
    [Display(Name = "起始日期")]
    public DateOnly? From { get; set; }

    [Display(Name = "結束日期")]
    public DateOnly? To { get; set; }

    [Display(Name = "內容")]
    public string? Type { get; set; }

    [Display(Name = "動作")]
    public AuditAction? Do { get; set; }

    [Display(Name = "名稱或操作者")]
    public string? Keyword { get; set; }

    /// <summary>只看某一筆資料的歷程，需搭配 Type。</summary>
    public int? EntityId { get; set; }

    public int Page { get; set; } = 1;

    [BindNever, ValidateNever]
    public List<AuditLog> Items { get; set; } = [];

    [BindNever, ValidateNever]
    public int Total { get; set; }

    [BindNever, ValidateNever]
    public int PageCount { get; set; }

    /// <summary>換頁連結要保留的條件。</summary>
    public Dictionary<string, string> RouteFor(int page) => new Dictionary<string, string?>
    {
        [nameof(From)] = From?.ToString("yyyy-MM-dd"),
        [nameof(To)] = To?.ToString("yyyy-MM-dd"),
        [nameof(Type)] = Type,
        [nameof(Do)] = Do?.ToString(),
        [nameof(Keyword)] = Keyword,
        [nameof(EntityId)] = EntityId?.ToString(),
        [nameof(Page)] = page.ToString(),
    }.Where(x => !string.IsNullOrEmpty(x.Value)).ToDictionary(x => x.Key, x => x.Value!);
}
