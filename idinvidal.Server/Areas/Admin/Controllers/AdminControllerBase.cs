using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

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
    private const int UniqueIndexViolation = 2601;
    private const int UniqueConstraintViolation = 2627;
    private const int ForeignKeyViolation = 547;

    /// <summary>公開的內容疑似含有不公開的資料時，要求管理者確認。回傳 false 代表尚未確認。</summary>
    protected async Task<bool> ConfirmPublishAsync(ContentForm form, EntityBase entity)
    {
        if (form.ConfirmPublish || !PublishChecker.IsPublic(entity))
        {
            return true;
        }
        var leaks = await FindLeaksAsync(entity);
        foreach (var leak in leaks)
        {
            ModelState.AddModelError("", leak);
        }
        form.NeedsConfirm = leaks.Count > 0;
        return leaks.Count == 0;
    }

    protected Task<List<string>> FindLeaksAsync(EntityBase entity) =>
        HttpContext.RequestServices.GetRequiredService<PublishChecker>().FindLeaksAsync(entity, HttpContext.RequestAborted);

    /// <summary>儲存變更。可預期的失敗會寫入 ModelState 並回傳 false。</summary>
    /// <param name="uniqueField">有唯一限制的欄位名稱，用來標示重複錯誤。</param>
    protected async Task<bool> TrySaveAsync(AppDbContext db, string uniqueField = "")
    {
        try
        {
            await db.SaveChangesAsync();
            return true;
        }
        catch (DbUpdateConcurrencyException)
        {
            ModelState.AddModelError("", "這筆資料已在其他視窗被修改或刪除。請重新開啟此頁，再修改一次。");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException
                                          { Number: UniqueIndexViolation or UniqueConstraintViolation })
        {
            ModelState.AddModelError(uniqueField, "已有相同的資料，請換一個。");
        }
        catch (DbUpdateException e) when (e.InnerException is SqlException { Number: ForeignKeyViolation })
        {
            ModelState.AddModelError("", "這筆資料仍被其他資料使用，或選擇的項目已不存在。");
        }
        return false;
    }
}
