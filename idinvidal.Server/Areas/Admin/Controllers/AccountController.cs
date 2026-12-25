using System.Security.Claims;
using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using QRCoder;

namespace idinvidal.Server.Areas.Admin.Controllers;

/// <summary>登入、MFA、修改自己的密碼與登出。未完成 MFA 的登入只能使用 SetupMfa 與 Logout。</summary>
[Authorize]
public class AccountController(
    SignInManager<IdentityUser> signIn,
    UserManager<IdentityUser> users,
    AccountService accounts,
    ILogger<AccountController> logger) : AdminAreaController
{
    private const int RecoveryCodeCount = 10;

    [HttpGet, AllowAnonymous]
    public IActionResult Login() => User.HasMfa() ? RedirectToHome() : View(new LoginForm());

    [HttpPost, AllowAnonymous, EnableRateLimiting(AdminSecurity.LoginRateLimit)]
    public async Task<IActionResult> Login(LoginForm form, string? returnUrl)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }

        var result = await signIn.PasswordSignInAsync(form.Email, form.Password, isPersistent: false, lockoutOnFailure: true);
        if (result.RequiresTwoFactor)
        {
            return RedirectToAction(nameof(Mfa), new { returnUrl });
        }
        if (result.Succeeded)
        {
            return RedirectToAction(nameof(SetupMfa));
        }

        logger.LogWarning("後台登入失敗，來源 {RemoteIp}，已鎖定：{IsLockedOut}", HttpContext.Connection.RemoteIpAddress, result.IsLockedOut);
        // 不透露帳號是否存在或是否鎖定
        ModelState.AddModelError("", "Email 或密碼錯誤。連續錯誤多次會暫時鎖定 15 分鐘。");
        return View(form);
    }

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Mfa() =>
        await signIn.GetTwoFactorAuthenticationUserAsync() is null ? RedirectToAction(nameof(Login)) : View(new CodeForm());

    [HttpPost, AllowAnonymous, EnableRateLimiting(AdminSecurity.LoginRateLimit)]
    public Task<IActionResult> Mfa(CodeForm form, string? returnUrl) =>
        CompleteSignInAsync(form, returnUrl, () =>
            signIn.TwoFactorAuthenticatorSignInAsync(Normalize(form.Code), isPersistent: false, rememberClient: false));

    [HttpGet, AllowAnonymous]
    public async Task<IActionResult> Recovery() =>
        await signIn.GetTwoFactorAuthenticationUserAsync() is null ? RedirectToAction(nameof(Login)) : View(new CodeForm());

    [HttpPost, AllowAnonymous, EnableRateLimiting(AdminSecurity.LoginRateLimit)]
    public Task<IActionResult> Recovery(CodeForm form, string? returnUrl) =>
        CompleteSignInAsync(form, returnUrl, () => signIn.TwoFactorRecoveryCodeSignInAsync(form.Code.Trim()));

    [HttpGet]
    public async Task<IActionResult> SetupMfa()
    {
        if (await users.GetUserAsync(User) is not { } user)
        {
            return Challenge();
        }
        return user.TwoFactorEnabled ? RedirectToHome() : View(await FillSetupAsync(new SetupMfaForm(), user));
    }

    [HttpPost, EnableRateLimiting(AdminSecurity.LoginRateLimit)]
    public async Task<IActionResult> SetupMfa(SetupMfaForm form)
    {
        if (await users.GetUserAsync(User) is not { } user)
        {
            return Challenge();
        }
        if (user.TwoFactorEnabled)
        {
            return RedirectToHome();
        }

        if (ModelState.IsValid && !await users.VerifyTwoFactorTokenAsync(
                user, users.Options.Tokens.AuthenticatorTokenProvider, Normalize(form.Code)))
        {
            ModelState.AddModelError(nameof(form.Code), "驗證碼不正確，請確認手機時間準確後再試。");
        }
        if (!ModelState.IsValid)
        {
            return View(await FillSetupAsync(form, user));
        }

        await users.SetTwoFactorEnabledAsync(user, true);
        var codes = await users.GenerateNewTwoFactorRecoveryCodesAsync(user, RecoveryCodeCount);
        await signIn.SignInWithClaimsAsync(user, isPersistent: false,
            [new Claim(AdminSecurity.MfaClaimType, AdminSecurity.MfaClaimValue)]);
        logger.LogInformation("管理者已啟用 MFA");

        // 復原碼只在此顯示一次
        return View("RecoveryCodes", codes!.ToList());
    }

    [HttpGet, Authorize(Policy = AdminSecurity.MfaPolicy)]
    public IActionResult ChangePassword() => View(new ChangePasswordForm());

    [HttpPost, Authorize(Policy = AdminSecurity.MfaPolicy), EnableRateLimiting(AdminSecurity.LoginRateLimit)]
    public async Task<IActionResult> ChangePassword(ChangePasswordForm form)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }
        if (users.GetUserId(User) is not { } id)
        {
            return Challenge();
        }

        var result = await accounts.ChangePasswordAsync(id, form.CurrentPassword, form.NewPassword);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                var field = error.Code == nameof(IdentityErrorDescriber.PasswordMismatch)
                    ? nameof(form.CurrentPassword) : nameof(form.NewPassword);
                ModelState.AddModelError(field, AccountService.Describe(error));
            }
            return View(form);
        }

        // 其他裝置會被登出，目前的畫面則以新的狀態繼續
        await signIn.SignInWithClaimsAsync((await users.FindByIdAsync(id))!, isPersistent: false,
            [new Claim(AdminSecurity.MfaClaimType, AdminSecurity.MfaClaimValue)]);
        TempData["Message"] = "密碼已修改";
        return RedirectToHome();
    }

    [HttpPost]
    public async Task<IActionResult> Logout()
    {
        await signIn.SignOutAsync();
        return RedirectToAction(nameof(Login));
    }

    private async Task<IActionResult> CompleteSignInAsync(
        CodeForm form, string? returnUrl, Func<Task<Microsoft.AspNetCore.Identity.SignInResult>> verify)
    {
        if (!ModelState.IsValid)
        {
            return View(form);
        }
        if ((await verify()).Succeeded)
        {
            return Url.IsLocalUrl(returnUrl) ? Redirect(returnUrl) : RedirectToHome();
        }

        logger.LogWarning("後台 MFA 驗證失敗，來源 {RemoteIp}", HttpContext.Connection.RemoteIpAddress);
        ModelState.AddModelError(nameof(form.Code), "驗證碼不正確，或登入已逾時。");
        return View(form);
    }

    private async Task<SetupMfaForm> FillSetupAsync(SetupMfaForm form, IdentityUser user)
    {
        var key = await users.GetAuthenticatorKeyAsync(user);
        if (string.IsNullOrEmpty(key))
        {
            await users.ResetAuthenticatorKeyAsync(user);
            key = await users.GetAuthenticatorKeyAsync(user);
            // 產生金鑰會更新安全戳記，需同步更新登入狀態，否則會被登出
            await signIn.RefreshSignInAsync(user);
        }

        var uri = $"otpauth://totp/idinvidal:{Uri.EscapeDataString(user.Email!)}?secret={key}&issuer=idinvidal&digits=6";
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(uri, QRCodeGenerator.ECCLevel.Q);
        using var svg = new SvgQRCode(data);

        form.SharedKey = string.Join(' ', key!.Chunk(4).Select(c => new string(c)));
        form.QrCodeSvg = svg.GetGraphic(4);
        return form;
    }

    private static string Normalize(string code) => code.Replace(" ", "").Replace("-", "");

    private RedirectToActionResult RedirectToHome() => RedirectToAction("Index", "Home");
}
