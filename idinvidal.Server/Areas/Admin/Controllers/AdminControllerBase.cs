using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>後台區域共用設定：CSRF 防護與禁止快取。</summary>
[Area("Admin")]
[AutoValidateAntiforgeryToken]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public abstract class AdminAreaController : Controller;

/// <summary>所有後台功能的基底類別，必須以 MFA 登入。只有登入流程（AccountController）例外。</summary>
[Authorize(Policy = AdminSecurity.MfaPolicy)]
[RequireOwnPassword]
public abstract class AdminControllerBase : AdminAreaController
{
    /// <summary>將儲存失敗的原因顯示在表單上。</summary>
    protected void ShowErrors(SaveResult result, ContentForm form)
    {
        foreach (var error in result.Errors)
        {
            ModelState.AddModelError(error.Field, error.Message);
        }
        form.NeedsConfirm = result.NeedsConfirm;
    }
}
