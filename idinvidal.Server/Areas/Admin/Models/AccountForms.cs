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

public static class FormMessages
{
    public const string Required = "請輸入{0}";
    public const string MaxLength = "{0}最多 {1} 個字";
    public const string HttpUrl = "{0}必須以 http:// 或 https:// 開頭";
    public const string HttpUrlPattern = @"^https?://\S+$";
    public const string PhonePattern = @"^(?=(?:[^0-9]*[0-9]){7})[0-9+\-() #]+$";
}
