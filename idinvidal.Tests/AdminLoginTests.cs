using System.Net;
using System.Reflection;
using idinvidal.Server.Areas.Admin.Controllers;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;

namespace idinvidal.Tests;

public class AdminLoginTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public void Every_admin_controller_except_account_requires_mfa()
    {
        var unprotected = typeof(AdminControllerBase).Assembly.GetTypes()
            .Where(t => !t.IsAbstract && typeof(ControllerBase).IsAssignableFrom(t))
            .Where(t => t.Namespace!.Contains("Areas.Admin") || t.GetCustomAttribute<AreaAttribute>() is not null)
            .Where(t => !typeof(AdminControllerBase).IsAssignableFrom(t));

        Assert.Equal([typeof(AccountController)], unprotected);
    }

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/profile")]
    [InlineData("/admin/projects/create")]
    [InlineData("/admin/account/setupmfa")]
    public async Task Anonymous_user_is_sent_to_login(string url)
    {
        await using var factory = CreateFactory();
        var response = await new AdminClient(factory).Http.GetAsync(url);

        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        Assert.StartsWith("/admin/account/login", response.Headers.Location!.PathAndQuery);
    }

    [Fact]
    public async Task Full_sign_in_flow_requires_mfa()
    {
        await using var factory = CreateFactory();
        await AdminClient.CreateAdminAsync(factory);

        // 只有密碼時不能進入後台
        var first = new AdminClient(factory);
        await first.LoginAsync();
        var blocked = await first.Http.GetAsync("/admin/projects");
        Assert.Equal(HttpStatusCode.Redirect, blocked.StatusCode);
        Assert.StartsWith("/admin/account/setupmfa", blocked.Headers.Location!.PathAndQuery);

        var wrong = await first.PostAsync("/admin/account/setupmfa", new() { ["Code"] = "abc" });
        Assert.Contains("驗證碼不正確", WebUtility.HtmlDecode(await wrong.Content.ReadAsStringAsync()));

        var (key, recoveryCodes) = await first.SignInWithNewMfaAsync();
        Assert.Equal(10, recoveryCodes.Count);
        await first.GetHtmlAsync("/admin/projects");
        // 每次請求都重新驗證身分時，MFA 標記仍要保留
        await first.GetHtmlAsync("/admin/projects");

        await first.PostAsync("/admin/account/logout", [], formUrl: "/admin");
        Assert.Equal(HttpStatusCode.Redirect, (await first.Http.GetAsync("/admin")).StatusCode);

        // 啟用後，密碼正確仍要通過驗證碼；不能重新設定 MFA 繞過
        var second = new AdminClient(factory);
        Assert.StartsWith("/admin/account/mfa", (await second.LoginAsync()).Headers.Location!.OriginalString, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("/login", (await second.Http.GetAsync("/admin/account/setupmfa")).Headers.Location!.PathAndQuery);
        await second.PostAsync("/admin/account/mfa", new() { ["Code"] = AdminClient.Totp(key) });
        await second.GetHtmlAsync("/admin");

        // 復原碼只能用一次
        var third = new AdminClient(factory);
        await third.LoginAsync();
        await third.PostAsync("/admin/account/recovery", new() { ["Code"] = recoveryCodes[0] });
        await third.GetHtmlAsync("/admin");
        var fourth = new AdminClient(factory);
        await fourth.LoginAsync();
        await fourth.PostAsync("/admin/account/recovery", new() { ["Code"] = recoveryCodes[0] });
        Assert.Equal(HttpStatusCode.Redirect, (await fourth.Http.GetAsync("/admin")).StatusCode);
    }

    [Fact]
    public async Task Account_is_locked_after_repeated_failures()
    {
        await using var factory = CreateFactory();
        await AdminClient.CreateAdminAsync(factory);
        var client = new AdminClient(factory);

        for (var i = 0; i < 5; i++)
        {
            Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync("wrong password")).StatusCode);
        }

        // 已鎖定，即使密碼正確也不能登入
        Assert.Equal(HttpStatusCode.OK, (await client.LoginAsync()).StatusCode);
    }

    [Fact]
    public async Task Login_attempts_are_rate_limited()
    {
        await using var factory = new IdinvidalServerFactory("Production", fixture.ConnectionString);
        var client = new AdminClient(factory);
        HttpResponseMessage response = null!;
        for (var i = 0; i < 11; i++)
        {
            response = await client.LoginAsync("wrong password");
        }
        Assert.Equal(HttpStatusCode.TooManyRequests, response.StatusCode);
    }

    [Fact]
    public async Task Post_without_csrf_token_is_rejected()
    {
        await using var factory = CreateFactory();
        var response = await new AdminClient(factory).Http.PostAsync(
            "/admin/account/login", new FormUrlEncodedContent([new("Email", "a"), new("Password", "b")]));
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    /// <summary>正式環境設定，並讓每次請求都重新驗證身分；放寬限流以便連續測試。</summary>
    private IdinvidalServerFactory CreateFactory() => new("Production", fixture.ConnectionString, services =>
    {
        services.Configure<SecurityStampValidatorOptions>(o => o.ValidationInterval = TimeSpan.Zero);
        services.AddSingleton<Microsoft.AspNetCore.Hosting.IStartupFilter, DistinctIpStartupFilter>();
    });
}
