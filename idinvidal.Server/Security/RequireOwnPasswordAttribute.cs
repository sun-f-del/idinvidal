using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace idinvidal.Server.Security;

/// <summary>仍在使用臨時密碼時，必須先改成自己的密碼才能使用後台。</summary>
[AttributeUsage(AttributeTargets.Class)]
public sealed class RequireOwnPasswordAttribute : Attribute, IAuthorizationFilter
{
    public void OnAuthorization(AuthorizationFilterContext context)
    {
        if (context.HttpContext.User.HasTemporaryPassword())
        {
            context.Result = new RedirectToActionResult("ChangePassword", "Account", new { area = "Admin", id = "" });
        }
    }
}
