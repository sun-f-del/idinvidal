using System.Text;
using idinvidal.Server.Data;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Server.Security;

/// <summary>
/// 指令 set-admin：建立管理者，編輯者則由管理者在後台新增。管理者已存在時重設密碼、解除鎖定並清除 MFA，
/// 供忘記密碼或遺失驗證器時使用。
/// </summary>
public static class SetAdminCommand
{
    public const string Name = "set-admin";

    public static async Task<int> RunAsync(IServiceProvider services)
    {
        Console.OutputEncoding = Encoding.UTF8;

        await using var scope = services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();

        var existing = (await users.GetUsersForClaimAsync(AdminSecurity.Owner)).SingleOrDefault();
        if (existing is null && await db.Users.CountAsync() == 1)
        {
            existing = await db.Users.SingleAsync(); // 尚未區分身分時建立的管理者
        }
        string email;
        if (existing is null)
        {
            Console.Write("管理者 Email：");
            email = Console.ReadLine()?.Trim() ?? "";
        }
        else
        {
            email = existing.Email!;
            Console.WriteLine($"管理者 {email} 已存在，將重設密碼、解除鎖定並清除 MFA。按 Ctrl+C 可取消。");
        }

        var password = ReadPassword($"新密碼（至少 {users.Options.Password.RequiredLength} 個字元）：");
        if (password != ReadPassword("再輸入一次："))
        {
            Console.Error.WriteLine("兩次輸入的密碼不同，未做任何變更。");
            return 1;
        }

        var user = existing ?? new IdentityUser { UserName = email, Email = email };

        // 先檢查密碼，避免重設到一半才失敗
        foreach (var validator in users.PasswordValidators)
        {
            var check = await validator.ValidateAsync(users, user, password);
            if (!check.Succeeded)
            {
                return Fail(check);
            }
        }

        if (existing is null)
        {
            var created = await users.CreateAsync(user, password);
            if (!created.Succeeded)
            {
                return Fail(created);
            }
        }
        else
        {
            var token = await users.GeneratePasswordResetTokenAsync(user);
            foreach (var step in new Func<Task<IdentityResult>>[]
                     {
                         () => users.ResetPasswordAsync(user, token, password),
                         () => users.SetTwoFactorEnabledAsync(user, false),
                         () => users.ResetAuthenticatorKeyAsync(user),
                         () => users.SetLockoutEndDateAsync(user, null),
                         () => users.ResetAccessFailedCountAsync(user),
                     })
            {
                var result = await step();
                if (!result.Succeeded)
                {
                    return Fail(result);
                }
            }
        }

        if (!(await users.GetClaimsAsync(user)).Any(AdminSecurity.IsOwnerClaim))
        {
            var granted = await users.AddClaimAsync(user, AdminSecurity.Owner);
            if (!granted.Succeeded)
            {
                return Fail(granted);
            }
        }

        Console.WriteLine("完成。請登入 /admin 並設定 MFA。");
        return 0;
    }

    private static int Fail(IdentityResult result)
    {
        foreach (var error in result.Errors)
        {
            Console.Error.WriteLine(AccountService.Describe(error));
        }
        return 1;
    }

    private static string ReadPassword(string prompt)
    {
        Console.Write(prompt);
        if (Console.IsInputRedirected)
        {
            return Console.ReadLine() ?? "";
        }

        var password = new StringBuilder();
        while (Console.ReadKey(intercept: true) is var key && key.Key != ConsoleKey.Enter)
        {
            if (key.Key == ConsoleKey.Backspace)
            {
                if (password.Length > 0)
                {
                    password.Length--;
                }
            }
            else if (!char.IsControl(key.KeyChar))
            {
                password.Append(key.KeyChar);
            }
        }
        Console.WriteLine();
        return password.ToString();
    }
}
