using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace idinvidal.Server.Areas.Admin.Models;

public class LoginForm
{
    [Display(Name = "Email")]
    [Required(ErrorMessage = FormMessages.Required)]
    public string Email { get; set; } = "";

    [Display(Name = "密碼")]
    [Required(ErrorMessage = FormMessages.Required)]
    [DataType(DataType.Password)]
    public string Password { get; set; } = "";
}

public class CodeForm
{
    [Display(Name = "驗證碼")]
    [Required(ErrorMessage = FormMessages.Required)]
    public string Code { get; set; } = "";
}

public class SetupMfaForm : CodeForm
{
    [ValidateNever]
    public string SharedKey { get; set; } = "";

    [ValidateNever]
    public string QrCodeSvg { get; set; } = "";
}

public class ChangePasswordForm : IValidatableObject
{
    [Display(Name = "目前的密碼")]
    [Required(ErrorMessage = FormMessages.Required)]
    [DataType(DataType.Password)]
    public string CurrentPassword { get; set; } = "";

    [Display(Name = "新密碼")]
    [Required(ErrorMessage = FormMessages.Required)]
    [StringLength(128, MinimumLength = 12, ErrorMessage = "{0}必須是 {2} 到 {1} 個字元")]
    [DataType(DataType.Password)]
    public string NewPassword { get; set; } = "";

    [Display(Name = "再輸入一次新密碼")]
    [Required(ErrorMessage = "請再輸入一次新密碼")]
    [Compare(nameof(NewPassword), ErrorMessage = "兩次輸入的新密碼不同")]
    [DataType(DataType.Password)]
    public string ConfirmPassword { get; set; } = "";

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (NewPassword == CurrentPassword)
        {
            yield return new ValidationResult("新密碼不能與目前的密碼相同", [nameof(NewPassword)]);
        }
    }
}

public class AccountForm
{
    [Display(Name = "Email")]
    [Required(ErrorMessage = FormMessages.Required)]
    [StringLength(254, ErrorMessage = FormMessages.MaxLength)]
    [EmailAddress(ErrorMessage = "Email 格式不正確")]
    public string Email { get; set; } = "";
}

public record AccountItem(string Id, string Email, bool IsOwner, bool HasMfa, string Status, bool IsDisabled);

public record TemporaryPasswordModel(string Email, string Password, bool IsNew);

public static class FormMessages
{
    public const string Required = "請輸入{0}";
    public const string MaxLength = "{0}最多 {1} 個字";
    public const string HttpUrl = "{0}必須以 http:// 或 https:// 開頭";
    public const string HttpUrlPattern = @"^https?://\S+$";
    public const string PhonePattern = @"^(?=(?:[^0-9]*[0-9]){7})[0-9+\-() #]+$";
}
