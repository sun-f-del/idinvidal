using System.Security.Claims;
using System.Security.Cryptography;
using idinvidal.Server.Auditing;
using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Security;

/// <param name="Password">成功時的臨時密碼，只在此時可取得。</param>
public record AccountResult(IdentityResult Result, string? Password = null);

/// <summary>後台帳號的異動。帳號資料與操作紀錄在同一個交易內完成。</summary>
public class AccountService(AppDbContext db, UserManager<IdentityUser> users, CurrentUser currentUser)
{
    // 不含容易看錯的 0、O、1、l、I。字元集本身不是密碼。
    private const string PasswordCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZabcdefghijkmnpqrstuvwxyz23456789"; // pragma: allowlist secret

    /// <summary>新增編輯者。</summary>
    public async Task<AccountResult> CreateAsync(string email)
    {
        var password = NewPassword();
        var result = await RunAsync(async () =>
        {
            var user = new IdentityUser { UserName = email, Email = email };
            return await FirstFailureAsync(
                       () => users.CreateAsync(user, password),
                       () => users.AddClaimAsync(user, AdminSecurity.TemporaryPassword))
                   ?? Log(user, AuditAction.Created, new AuditChange("Status", null, "啟用"));
        });
        return new AccountResult(result, password);
    }

    /// <summary>改為新的臨時密碼並解除暫時鎖定。停用中的帳號維持停用。</summary>
    public async Task<AccountResult> ResetPasswordAsync(string id, bool clearMfa)
    {
        var password = NewPassword();
        var result = await RunAsync(async () =>
        {
            var user = await FindEditorAsync(id);
            var hasClaim = (await users.GetClaimsAsync(user)).Any(x => x.Type == AdminSecurity.TemporaryPassword.Type);
            var token = await users.GeneratePasswordResetTokenAsync(user);
            List<Func<Task<IdentityResult>>> steps = [() => users.ResetPasswordAsync(user, token, password)];
            if (!hasClaim)
            {
                steps.Add(() => users.AddClaimAsync(user, AdminSecurity.TemporaryPassword));
            }
            if (!user.IsDisabled())
            {
                steps.Add(() => users.SetLockoutEndDateAsync(user, null));
                steps.Add(() => users.ResetAccessFailedCountAsync(user));
            }
            List<AuditChange> changes = [new("Password", null, "已重設為臨時密碼")];
            if (clearMfa)
            {
                steps.Add(() => users.SetTwoFactorEnabledAsync(user, false));
                steps.Add(() => users.ResetAuthenticatorKeyAsync(user));
                changes.Add(new("Mfa", null, "已清除，下次登入需重新設定"));
            }
            return await FirstFailureAsync([.. steps]) ?? Log(user, AuditAction.Updated, [.. changes]);
        });
        return new AccountResult(result, password);
    }

    public Task<IdentityResult> SetDisabledAsync(string id, bool disabled) => RunAsync(async () =>
    {
        var user = await FindEditorAsync(id);
        if (user.IsDisabled() == disabled)
        {
            return IdentityResult.Success;
        }
        return await FirstFailureAsync(
                   () => users.SetLockoutEndDateAsync(user, disabled ? DateTimeOffset.MaxValue : null),
                   () => users.ResetAccessFailedCountAsync(user),
                   // 讓已登入的畫面失效
                   () => users.UpdateSecurityStampAsync(user))
               ?? Log(user, AuditAction.Updated, new AuditChange("Status", disabled ? "啟用" : "停用", disabled ? "停用" : "啟用"));
    });

    /// <summary>使用者修改自己的密碼。</summary>
    public Task<IdentityResult> ChangePasswordAsync(string id, string current, string password) => RunAsync(async () =>
    {
        var user = await users.FindByIdAsync(id) ?? throw new InvalidOperationException("找不到帳號。");
        return await FirstFailureAsync(
                   () => users.ChangePasswordAsync(user, current, password),
                   () => users.RemoveClaimAsync(user, AdminSecurity.TemporaryPassword))
               ?? Log(user, AuditAction.Updated, new AuditChange("Password", null, "已由本人修改"));
    });

    public static string Describe(IdentityError error) => error.Code switch
    {
        nameof(IdentityErrorDescriber.PasswordTooShort) => "密碼太短。",
        nameof(IdentityErrorDescriber.PasswordRequiresUniqueChars) => "密碼中不同的字元太少。",
        nameof(IdentityErrorDescriber.PasswordMismatch) => "目前的密碼不正確。",
        nameof(IdentityErrorDescriber.DuplicateEmail) or nameof(IdentityErrorDescriber.DuplicateUserName) => "這個 Email 已有帳號。",
        nameof(IdentityErrorDescriber.InvalidEmail) or nameof(IdentityErrorDescriber.InvalidUserName) => "Email 格式不正確。",
        nameof(IdentityErrorDescriber.ConcurrencyFailure) => "這個帳號剛被修改過，請重新操作一次。",
        _ => error.Description,
    };

    /// <summary>管理者帳號不可在此停用或重設，避免無人能管理。</summary>
    private async Task<IdentityUser> FindEditorAsync(string id)
    {
        var user = await users.FindByIdAsync(id);
        return user is null || (await users.GetClaimsAsync(user)).Any(AdminSecurity.IsOwnerClaim)
            ? throw new InvalidOperationException("找不到可管理的帳號。")
            : user;
    }

    /// <summary>沒有成功時整批取消。連線中斷重試時，重新讀取資料再執行。</summary>
    private Task<IdentityResult> RunAsync(Func<Task<IdentityResult>> action) =>
        db.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            db.ChangeTracker.Clear();
            await using var transaction = await db.Database.BeginTransactionAsync();
            var result = await action();
            if (result.Succeeded)
            {
                await db.SaveChangesAsync();
                await transaction.CommitAsync();
            }
            db.ChangeTracker.Clear();
            return result;
        });

    private static async Task<IdentityResult?> FirstFailureAsync(params Func<Task<IdentityResult>>[] steps)
    {
        foreach (var step in steps)
        {
            if (await step() is { Succeeded: false } failure)
            {
                return failure;
            }
        }
        return null;
    }

    private IdentityResult Log(IdentityUser user, AuditAction action, params AuditChange[] changes)
    {
        db.AuditLogs.Add(new AuditLog
        {
            OccurredAt = DateTime.UtcNow,
            Actor = currentUser.Name,
            Action = action,
            EntityType = AuditCatalog.AccountType,
            EntityId = 0, // 帳號編號不是數字，以 Title 的 Email 辨識
            Title = user.Email!.Length > 200 ? user.Email[..200] : user.Email,
            Changes = AuditChange.Serialize([.. changes]),
        });
        return IdentityResult.Success;
    }

    private static string NewPassword() =>
        string.Join('-', Enumerable.Range(0, 4).Select(_ => RandomNumberGenerator.GetString(PasswordCharacters, 4)));
}
