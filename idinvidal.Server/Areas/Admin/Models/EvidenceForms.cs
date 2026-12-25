using System.ComponentModel.DataAnnotations;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using static idinvidal.Server.Areas.Admin.Models.FormMessages;

namespace idinvidal.Server.Areas.Admin.Models;

/// <summary>屬於某個專案的內容。</summary>
public abstract class ProjectItemForm : PublishableForm
{
    [Display(Name = "專案"), Required(ErrorMessage = "請選擇{0}")]
    public int? ProjectId { get; set; }

    [Display(Name = "標題"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Title { get; set; } = "";

    [BindNever, ValidateNever]
    public List<SelectListItem> ProjectOptions { get; set; } = [];
}

public class DocumentForm : ProjectItemForm
{
    [Display(Name = "類型")]
    public DocumentKind Kind { get; set; } = DocumentKind.Diagram;

    [Display(Name = "檔案")]
    public IFormFile? File { get; set; }

    /// <summary>修改時顯示目前的檔名。</summary>
    [BindNever, ValidateNever]
    public string? CurrentFileName { get; set; }
}

public class ImprovementForm : ProjectItemForm, IValidatableObject
{
    [Display(Name = "日期"), Required(ErrorMessage = Required), NotFuture]
    public DateOnly? RecordedDate { get; set; }

    [Display(Name = "問題"), Required(ErrorMessage = Required), StringLength(1000, ErrorMessage = MaxLength)]
    public string Problem { get; set; } = "";

    [Display(Name = "原因"), Required(ErrorMessage = Required), StringLength(1000, ErrorMessage = MaxLength)]
    public string Cause { get; set; } = "";

    [Display(Name = "改善做法"), Required(ErrorMessage = Required), StringLength(1000, ErrorMessage = MaxLength)]
    public string Action { get; set; } = "";

    [Display(Name = "驗證方式與結果（公開前必填）"), StringLength(1000, ErrorMessage = MaxLength)]
    public string? Verification { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (IsPublished && string.IsNullOrWhiteSpace(Verification))
        {
            yield return new ValidationResult("公開前必須填寫驗證方式與結果", [nameof(Verification)]);
        }
    }
}
