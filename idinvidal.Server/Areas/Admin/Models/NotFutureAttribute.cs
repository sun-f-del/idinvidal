using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace idinvidal.Server.Areas.Admin.Models;

/// <summary>日期必須介於 1950 年到今天，擋下未來日期與年份打錯（例如 0202 年）。</summary>
[AttributeUsage(AttributeTargets.Property)]
public sealed class NotFutureAttribute() : ValidationAttribute("{0}必須介於 1950/01/01 到今天"), IClientModelValidator
{
    private static readonly DateOnly Min = new(1950, 1, 1);

    public static DateOnly Today => DateOnly.FromDateTime(DateTime.Now);

    public override bool IsValid(object? value) => value is not DateOnly date || (date >= Min && date <= Today);

    /// <summary>瀏覽器的日期選擇器也會依 min、max 限制範圍。</summary>
    public void AddValidation(ClientModelValidationContext context)
    {
        var message = FormatErrorMessage(context.ModelMetadata.GetDisplayName());
        context.Attributes["min"] = Min.ToString("yyyy-MM-dd");
        context.Attributes["max"] = Today.ToString("yyyy-MM-dd");
        context.Attributes["data-msg-min"] = message;
        context.Attributes["data-msg-max"] = message;
    }
}
