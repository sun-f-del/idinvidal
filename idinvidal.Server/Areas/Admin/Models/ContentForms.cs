using System.ComponentModel.DataAnnotations;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;
using static idinvidal.Server.Areas.Admin.Models.FormMessages;

namespace idinvidal.Server.Areas.Admin.Models;

public record ContentListItem(int Id, string Title, string Subtitle, int SortOrder, bool? IsPublished);

/// <summary>編輯表單的共用欄位。</summary>
public abstract class ContentForm
{
    /// <summary>開啟表單時的版本，用來偵測同時修改。新增時為 null。</summary>
    public byte[]? RowVersion { get; set; }

    /// <summary>發布檢查發現疑似不公開的資料時，管理者確認仍要公開。</summary>
    [Display(Name = "我已確認以上內容可以公開")]
    public bool ConfirmPublish { get; set; }

    /// <summary>是否顯示確認選項。</summary>
    [BindNever, ValidateNever]
    public bool NeedsConfirm { get; set; }
}

public abstract class SortableForm : ContentForm
{
    [Display(Name = "排序（數字小的在前）"), Required(ErrorMessage = Required)]
    public int SortOrder { get; set; }
}

public abstract class PublishableForm : SortableForm
{
    [Display(Name = "公開")]
    public bool IsPublished { get; set; }
}

public class ProfileForm : ContentForm
{
    [Display(Name = "姓名"), Required(ErrorMessage = Required), StringLength(50, ErrorMessage = MaxLength)]
    public string FullName { get; set; } = "";

    [Display(Name = "定位一句話"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Headline { get; set; } = "";

    [Display(Name = "摘要"), Required(ErrorMessage = Required), StringLength(1000, ErrorMessage = MaxLength)]
    public string Summary { get; set; } = "";

    [Display(Name = "個人故事／動機"), StringLength(2000, ErrorMessage = MaxLength)]
    public string? Story { get; set; }

    [Display(Name = "SEO 關鍵字"), StringLength(300, ErrorMessage = MaxLength)]
    public string? Keywords { get; set; }

    [Display(Name = "所在地"), StringLength(50, ErrorMessage = MaxLength)]
    public string? Location { get; set; }

    [Display(Name = "GitHub 網址"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? GitHubUrl { get; set; }

    [Display(Name = "LinkedIn 網址"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? LinkedInUrl { get; set; }

    [Display(Name = "Email（不公開，供 PDF 使用）"), StringLength(254, ErrorMessage = MaxLength), EmailAddress(ErrorMessage = "Email 格式不正確")]
    public string? Email { get; set; }

    [Display(Name = "電話（不公開，產生 PDF 時可選擇加入）"), StringLength(30, ErrorMessage = MaxLength)]
    [RegularExpression(PhonePattern, ErrorMessage = "電話至少 7 碼，只能使用數字、空格和 + - ( ) #，例如 0912-345-678")]
    public string? Phone { get; set; }
}

public class HighlightForm : PublishableForm
{
    [Display(Name = "類型")]
    public HighlightType Type { get; set; } = HighlightType.SuitableRole;

    [Display(Name = "標題"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Title { get; set; } = "";

    [Display(Name = "說明"), Required(ErrorMessage = Required), StringLength(500, ErrorMessage = MaxLength)]
    public string Description { get; set; } = "";

    [Display(Name = "佐證專案")]
    public int? ProjectId { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> ProjectOptions { get; set; } = [];
}

public abstract class PeriodForm : PublishableForm, IValidatableObject
{
    [Display(Name = "開始日期"), Required(ErrorMessage = Required), NotFuture]
    public DateOnly? StartDate { get; set; }

    [Display(Name = "結束日期（進行中請留空）")]
    public DateOnly? EndDate { get; set; }

    /// <summary>結束日期可以是未來，例如預計畢業日。</summary>
    protected virtual bool AllowsFutureEnd => false;

    public virtual IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (EndDate < StartDate)
        {
            yield return new ValidationResult("結束日期不能早於開始日期", [nameof(EndDate)]);
        }
        if (!AllowsFutureEnd && EndDate > NotFutureAttribute.Today)
        {
            yield return new ValidationResult("結束日期不能晚於今天，進行中請留空", [nameof(EndDate)]);
        }
    }
}

public class ExperienceForm : PeriodForm
{
    public const int AchievementMaxLength = 500;

    [Display(Name = "公司真實名稱（不公開）"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string CompanyName { get; set; } = "";

    [Display(Name = "公開顯示名稱"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string DisplayName { get; set; } = "";

    [Display(Name = "職稱"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string JobTitle { get; set; } = "";

    [Display(Name = "工作內容"), Required(ErrorMessage = Required), StringLength(1000, ErrorMessage = MaxLength)]
    public string Summary { get; set; } = "";

    [Display(Name = "成果（一行一項）")]
    public string? Achievements { get; set; }

    public string[] AchievementLines() =>
        (Achievements ?? "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

    public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in base.Validate(validationContext))
        {
            yield return result;
        }
        if (AchievementLines().Any(line => line.Length > AchievementMaxLength))
        {
            yield return new ValidationResult($"每項成果最多 {AchievementMaxLength} 個字", [nameof(Achievements)]);
        }
    }
}

public class ProjectForm : PeriodForm
{
    [Display(Name = "專案名稱（公開）"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Title { get; set; } = "";

    [Display(Name = "網址代稱"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "{0}只能使用小寫英文、數字和連字號，例如 clinic-booking")]
    public string Slug
    {
        get;
        set => field = value?.ToLowerInvariant() ?? "";
    } = "";

    [Display(Name = "客戶名稱（不公開）"), StringLength(100, ErrorMessage = MaxLength)]
    public string? ClientName { get; set; }

    [Display(Name = "擔任角色"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Role { get; set; } = "";

    [Display(Name = "摘要"), Required(ErrorMessage = Required), StringLength(300, ErrorMessage = MaxLength)]
    public string Summary { get; set; } = "";

    [Display(Name = "問題"), Required(ErrorMessage = Required), StringLength(2000, ErrorMessage = MaxLength)]
    public string Problem { get; set; } = "";

    [Display(Name = "做法"), Required(ErrorMessage = Required), StringLength(2000, ErrorMessage = MaxLength)]
    public string Solution { get; set; } = "";

    [Display(Name = "成果"), Required(ErrorMessage = Required), StringLength(2000, ErrorMessage = MaxLength)]
    public string Result { get; set; } = "";

    [Display(Name = "反思"), StringLength(2000, ErrorMessage = MaxLength)]
    public string? Reflection { get; set; }

    [Display(Name = "原始碼網址"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? RepoUrl { get; set; }

    [Display(Name = "展示網址"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? DemoUrl { get; set; }

    [Display(Name = "影片網址"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? VideoUrl { get; set; }

    [Display(Name = "精選（列表優先顯示）")]
    public bool IsFeatured { get; set; }

    [Display(Name = "所屬經歷")]
    public int? ExperienceId { get; set; }

    public List<ProjectSkillInput> Skills { get; set; } = [];

    [BindNever, ValidateNever]
    public List<SelectListItem> ExperienceOptions { get; set; } = [];

    public override IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        foreach (var result in base.Validate(validationContext))
        {
            yield return result;
        }
        // 沒有勾選的技能不會儲存，避免說明默默遺失
        for (var i = 0; i < Skills.Count; i++)
        {
            if (!Skills[i].Selected && !string.IsNullOrWhiteSpace(Skills[i].EvidenceNote))
            {
                yield return new ValidationResult(
                    "這項技能沒有勾選，說明不會儲存。請勾選技能，或清除說明",
                    [$"{nameof(Skills)}[{i}].{nameof(ProjectSkillInput.EvidenceNote)}"]);
            }
        }
    }
}

public class ProjectSkillInput
{
    public int SkillId { get; set; }

    [BindNever, ValidateNever]
    public string Name { get; set; } = "";

    public bool Selected { get; set; }

    [Display(Name = "使用說明"), StringLength(300, ErrorMessage = MaxLength)]
    public string? EvidenceNote { get; set; }
}

public class SkillCategoryForm : SortableForm
{
    [Display(Name = "分類名稱"), Required(ErrorMessage = Required), StringLength(50, ErrorMessage = MaxLength)]
    public string Name { get; set; } = "";
}

public class SkillForm : PublishableForm, IValidatableObject
{
    [Display(Name = "技能名稱"), Required(ErrorMessage = Required), StringLength(50, ErrorMessage = MaxLength)]
    public string Name { get; set; } = "";

    [Display(Name = "分類"), Required(ErrorMessage = "請選擇{0}")]
    public int? CategoryId { get; set; }

    [Display(Name = "程度")]
    public SkillLevel Level { get; set; } = SkillLevel.Proficient;

    [Display(Name = "開始使用年份"), Range(1970, 2100, ErrorMessage = "{0}必須介於 {1} 到 {2}")]
    public short? StartedYear { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> CategoryOptions { get; set; } = [];

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (StartedYear > NotFutureAttribute.Today.Year)
        {
            yield return new ValidationResult("開始使用年份不能晚於今年", [nameof(StartedYear)]);
        }
    }
}

public class NoteForm : ContentForm
{
    [Display(Name = "標題"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Title { get; set; } = "";

    [Display(Name = "日期"), Required(ErrorMessage = Required), NotFuture]
    public DateOnly? RecordedDate { get; set; }

    [Display(Name = "內容"), Required(ErrorMessage = Required), StringLength(2000, ErrorMessage = MaxLength)]
    public string Content { get; set; } = "";

    [Display(Name = "標籤（用逗號分隔，例如：衝突,效能）"), StringLength(200, ErrorMessage = MaxLength)]
    public string? Tags { get; set; }

    [Display(Name = "相關專案")]
    public int? ProjectId { get; set; }

    [BindNever, ValidateNever]
    public List<SelectListItem> ProjectOptions { get; set; } = [];
}

public class JobLinkProjectInput
{
    public int ProjectId { get; set; }

    [BindNever, ValidateNever]
    public string Name { get; set; } = "";

    public bool Selected { get; set; }

    [Display(Name = "順序（數字小的在前）"), Range(0, 999, ErrorMessage = "{0}必須介於 {1} 到 {2}")]
    public int SortOrder { get; set; }
}

public class QualityCheckForm : ContentForm
{
    [Display(Name = "類別")]
    public QualityCheckCategory Category { get; set; } = QualityCheckCategory.UnitTest;

    [Display(Name = "狀態")]
    public QualityCheckStatus Status { get; set; } = QualityCheckStatus.Pass;

    [Display(Name = "摘要"), Required(ErrorMessage = Required), StringLength(200, ErrorMessage = MaxLength)]
    public string Summary { get; set; } = "";

    [Display(Name = "參考連結（選填）"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? DetailUrl { get; set; }

    [Display(Name = "日期"), Required(ErrorMessage = Required), NotFuture]
    public DateOnly? RanOn { get; set; }
}

public class JobLinkForm : ContentForm
{
    [Display(Name = "網址代稱"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    [RegularExpression("^[a-z0-9]+(-[a-z0-9]+)*$", ErrorMessage = "{0}只能使用小寫英文、數字和連字號，例如 backend-a")]
    public string Slug
    {
        get;
        set => field = value?.ToLowerInvariant() ?? "";
    } = "";

    [Display(Name = "名稱（後台用，方便辨識，不會顯示在前台）"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Label { get; set; } = "";

    [Display(Name = "定位一句話（覆蓋，選填）"), StringLength(100, ErrorMessage = MaxLength)]
    public string? HeadlineOverride { get; set; }

    public List<JobLinkProjectInput> Projects { get; set; } = [];
}
