using System.Net;
using System.Text.RegularExpressions;
using idinvidal.Server.Auditing;
using idinvidal.Server.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace idinvidal.Tests;

public class AccountManagementTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private const string NewPassword = "my own long password"; // pragma: allowlist secret

    // 每次請求都重新驗證身分，並放寬限流
    private readonly IdinvidalServerFactory _factory = new("Production", fixture.ConnectionString, services =>
    {
        services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
        services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, DistinctIpStartupFilter>();
    });

    private AdminClient _owner = null!;
    private string _ownerId = null!;

    public async Task InitializeAsync()
    {
        await AdminClient.CreateAdminAsync(_factory);
        await using (var scope = _factory.Services.CreateAsyncScope())
        {
            var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
            var user = (await users.FindByEmailAsync(AdminClient.Email))!;
            await users.AddClaimAsync(user, AdminSecurity.Owner);
            _ownerId = user.Id;
        }
        _owner = new AdminClient(_factory);
        await _owner.SignInWithNewMfaAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Editor_must_replace_temporary_password_and_cannot_manage_accounts()
    {
        var temporary = await CreateEditorAsync("first@example.test");
        var editor = new AdminClient(_factory);
        await SignInAsync(editor, "first@example.test", temporary);

        // 完成 MFA 後仍必須先改密碼
        var blocked = await editor.Http.GetAsync("/admin/projects");
        Assert.Contains("changepassword", blocked.Headers.Location!.OriginalString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("目前的密碼不正確", await ChangePasswordAsync(editor, "wrong password", NewPassword));
        Assert.Contains("不能與目前的密碼相同", await ChangePasswordAsync(editor, temporary, temporary));
        Assert.Contains("不同的字元太少", await ChangePasswordAsync(editor, temporary, "aaaaaaaaaaaaaa"));
        await ChangePasswordAsync(editor, temporary, NewPassword);

        var html = await editor.GetHtmlAsync("/admin/projects");
        Assert.DoesNotContain("帳號管理", html);
        Assert.Equal(HttpStatusCode.Redirect, (await editor.Http.GetAsync("/admin/accounts")).StatusCode);
        var id = await IdOfAsync("first@example.test");
        var response = await editor.PostAsync($"/admin/accounts/setdisabled/{id}", new() { ["disabled"] = "true" }, "/admin/projects");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.DoesNotContain("停用", await RowAsync("first@example.test"));

        await using var db = fixture.CreateContext();
        var logs = await db.AuditLogs.Where(x => x.EntityType == AuditCatalog.AccountType && x.Title == "first@example.test")
            .OrderBy(x => x.Id).ToListAsync();
        Assert.Equal([AdminClient.Email, "first@example.test"], logs.Select(x => x.Actor));
        Assert.DoesNotContain(logs, x => x.Changes.Contains(temporary) || x.Changes.Contains(NewPassword));
        Assert.DoesNotContain(temporary, (await db.Users.SingleAsync(x => x.Id == id)).PasswordHash);
    }

    [Fact]
    public async Task Disabling_ends_session_and_blocks_login_until_enabled()
    {
        var temporary = await CreateEditorAsync("second@example.test");
        var editor = new AdminClient(_factory);
        await SignInAsync(editor, "second@example.test", temporary);
        await ChangePasswordAsync(editor, temporary, NewPassword);
        await editor.GetHtmlAsync("/admin");
        var id = await IdOfAsync("second@example.test");

        await _owner.PostAsync($"/admin/accounts/setdisabled/{id}", new() { ["disabled"] = "true" }, "/admin/accounts");
        Assert.Contains("login", (await editor.Http.GetAsync("/admin")).Headers.Location!.OriginalString);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(new AdminClient(_factory), "second@example.test", NewPassword)).StatusCode);

        // 重設密碼不會讓停用的帳號恢復
        var reset = await ResetAsync(id, clearMfa: true);
        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(new AdminClient(_factory), "second@example.test", reset)).StatusCode);
        Assert.Contains("停用", await RowAsync("second@example.test"));

        await _owner.PostAsync($"/admin/accounts/setdisabled/{id}", new() { ["disabled"] = "false" }, "/admin/accounts");
        var again = new AdminClient(_factory);
        await SignInAsync(again, "second@example.test", reset); // 已清除 MFA，需重新設定
        Assert.Contains("臨時密碼", await again.GetHtmlAsync("/admin/account/changepassword"));
    }

    [Fact]
    public async Task Reset_without_clearing_mfa_keeps_it()
    {
        var temporary = await CreateEditorAsync("third@example.test");
        await SignInAsync(new AdminClient(_factory), "third@example.test", temporary);

        var reset = await ResetAsync(await IdOfAsync("third@example.test"), clearMfa: false);

        Assert.Equal(HttpStatusCode.OK, (await LoginAsync(new AdminClient(_factory), "third@example.test", temporary)).StatusCode);
        var response = await LoginAsync(new AdminClient(_factory), "third@example.test", reset);
        Assert.Contains("/mfa", response.Headers.Location!.OriginalString, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task Owner_account_is_protected_and_duplicates_are_rejected()
    {
        foreach (var action in new[] { "setdisabled", "resetpassword" })
        {
            var response = await _owner.PostAsync($"/admin/accounts/{action}/{_ownerId}", new() { ["disabled"] = "true" }, "/admin/accounts");
            Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        }
        var duplicate = await _owner.PostAsync("/admin/accounts/create", new() { ["Email"] = AdminClient.Email.ToUpperInvariant() });
        Assert.Contains("已有帳號", WebUtility.HtmlDecode(await duplicate.Content.ReadAsStringAsync()));
    }

    private async Task<string> CreateEditorAsync(string email) =>
        await PasswordInAsync(await _owner.PostAsync("/admin/accounts/create", new() { ["Email"] = email }));

    private async Task<string> ResetAsync(string id, bool clearMfa) => await PasswordInAsync(await _owner.PostAsync(
        $"/admin/accounts/resetpassword/{id}", clearMfa ? new() { ["clearMfa"] = "true" } : [], $"/admin/accounts/edit/{id}"));

    private static async Task<string> PasswordInAsync(HttpResponseMessage response)
    {
        var match = Regex.Match(await response.Content.ReadAsStringAsync(), "user-select-all\">([^<]+)<");
        Assert.True(match.Success);
        return match.Groups[1].Value;
    }

    private static Task<HttpResponseMessage> LoginAsync(AdminClient client, string email, string password) =>
        client.PostAsync("/admin/account/login", new() { ["Email"] = email, ["Password"] = password });

    private static async Task SignInAsync(AdminClient client, string email, string password)
    {
        await LoginAsync(client, email, password);
        var html = await client.GetHtmlAsync("/admin/account/setupmfa");
        var key = Regex.Match(html, "請手動輸入金鑰：<code>([A-Z2-7 ]+)</code>").Groups[1].Value.Replace(" ", "");
        await client.PostAsync("/admin/account/setupmfa", new() { ["Code"] = AdminClient.Totp(key) });
    }

    private static async Task<string> ChangePasswordAsync(AdminClient client, string current, string password)
    {
        var response = await client.PostAsync("/admin/account/changepassword",
            new() { ["CurrentPassword"] = current, ["NewPassword"] = password, ["ConfirmPassword"] = password });
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    private async Task<string> IdOfAsync(string email)
    {
        await using var db = fixture.CreateContext();
        return await db.Users.Where(x => x.Email == email).Select(x => x.Id).SingleAsync();
    }

    private async Task<string> RowAsync(string email) =>
        Regex.Matches(await _owner.GetHtmlAsync("/admin/accounts"), "<tr.*?</tr>", RegexOptions.Singleline)
            .Select(x => x.Value).Single(x => x.Contains(email));
}
