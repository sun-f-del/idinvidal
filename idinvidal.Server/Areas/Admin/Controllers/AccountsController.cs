using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Data;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>帳號管理，只有管理者能使用。登入與修改自己的密碼見 <see cref="AccountController"/>。</summary>
[Authorize(Policy = AdminSecurity.OwnerPolicy)]
public class AccountsController(AppDbContext db, AccountService accounts) : AdminControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Index() => View(await LoadAsync(db.Users));

    [HttpGet]
    public IActionResult Create() => View(new AccountForm());

    [HttpPost]
    public async Task<IActionResult> Create(AccountForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }
        var (result, password) = await accounts.CreateAsync(form.Email);
        if (!result.Succeeded)
        {
            foreach (var message in result.Errors.Select(AccountService.Describe).Distinct())
            {
                ModelState.AddModelError(nameof(form.Email), message);
            }
            return View(form);
        }
        return View("Password", new TemporaryPasswordModel(form.Email, password!, IsNew: true));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string id) =>
        await FindEditorAsync(id) is { } account ? View(account) : NotFound();

    [HttpPost]
    public async Task<IActionResult> ResetPassword(string id, bool clearMfa)
    {
        if (await FindEditorAsync(id) is not { } account)
        {
            return NotFound();
        }
        var (result, password) = await accounts.ResetPasswordAsync(id, clearMfa);
        return result.Succeeded
            ? View("Password", new TemporaryPasswordModel(account.Email, password!, IsNew: false))
            : Failed(id, result);
    }

    [HttpPost]
    public async Task<IActionResult> SetDisabled(string id, bool disabled)
    {
        if (await FindEditorAsync(id) is null)
        {
            return NotFound();
        }
        var result = await accounts.SetDisabledAsync(id, disabled);
        if (!result.Succeeded)
        {
            return Failed(id, result);
        }
        TempData["Message"] = disabled ? "已停用。對方若正在使用後台，最多一分鐘內會被登出。" : "已啟用";
        return RedirectToAction(nameof(Index), new { id = "" });
    }

    private RedirectToActionResult Failed(string id, IdentityResult result)
    {
        TempData["Error"] = string.Join("", result.Errors.Select(AccountService.Describe));
        return RedirectToAction(nameof(Edit), new { id });
    }

    private async Task<AccountItem?> FindEditorAsync(string id) =>
        (await LoadAsync(db.Users.Where(x => x.Id == id))).SingleOrDefault(x => !x.IsOwner);

    private async Task<List<AccountItem>> LoadAsync(IQueryable<IdentityUser> query)
    {
        var claims = (await db.UserClaims.AsNoTracking().ToListAsync()).ToLookup(x => x.UserId, x => x.ToClaim());
        return [.. (await query.AsNoTracking().ToListAsync())
            .Select(x => new AccountItem(x.Id, x.Email!, claims[x.Id].Any(AdminSecurity.IsOwnerClaim), x.TwoFactorEnabled,
                x.IsDisabled() ? "停用"
                : x.LockoutEnd > DateTimeOffset.UtcNow ? "暫時鎖定"
                : claims[x.Id].Any(c => c.Type == AdminSecurity.TemporaryPassword.Type) ? "尚未改臨時密碼"
                : "啟用", x.IsDisabled()))
            .OrderByDescending(x => x.IsOwner).ThenBy(x => x.Email)];
    }
}
