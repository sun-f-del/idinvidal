using System.ComponentModel.DataAnnotations;
using static idinvidal.Server.Areas.Admin.Models.FormMessages;

namespace idinvidal.Server.Areas.Admin.Models;

public class EducationForm : PeriodForm
{
    [Display(Name = "學校"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string School { get; set; } = "";

    [Display(Name = "科系"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Major { get; set; } = "";

    [Display(Name = "學位（例如：學士）"), StringLength(50, ErrorMessage = MaxLength)]
    public string? Degree { get; set; }

    protected override bool AllowsFutureEnd => true;
}

public class CertificationForm : PublishableForm, IValidatableObject
{
    [Display(Name = "證照名稱"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Name { get; set; } = "";

    [Display(Name = "發證單位"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Issuer { get; set; } = "";

    [Display(Name = "取得日期"), Required(ErrorMessage = Required), NotFuture]
    public DateOnly? IssuedDate { get; set; }

    [Display(Name = "到期日期（永久有效請留空）")]
    public DateOnly? ExpiryDate { get; set; }

    [Display(Name = "查證網址"), StringLength(300, ErrorMessage = MaxLength), RegularExpression(HttpUrlPattern, ErrorMessage = HttpUrl)]
    public string? CredentialUrl { get; set; }

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (ExpiryDate < IssuedDate)
        {
            yield return new ValidationResult("到期日期不能早於取得日期", [nameof(ExpiryDate)]);
        }
    }
}

public class LanguageForm : PublishableForm
{
    [Display(Name = "語言"), Required(ErrorMessage = Required), StringLength(50, ErrorMessage = MaxLength)]
    public string Name { get; set; } = "";

    [Display(Name = "程度或成績（例如：母語、TOEIC 750）"), Required(ErrorMessage = Required), StringLength(100, ErrorMessage = MaxLength)]
    public string Level { get; set; } = "";
}

public class PdfForm
{
    [Display(Name = "加入電話")]
    public bool IncludePhone { get; set; }

    [Display(Name = "使用公司真實名稱")]
    public bool UseRealCompanyNames { get; set; }

    [Display(Name = "專案數量"), Required(ErrorMessage = Required), Range(0, 20, ErrorMessage = "{0}必須介於 {1} 到 {2}")]
    public int ProjectCount { get; set; } = 3;
}
