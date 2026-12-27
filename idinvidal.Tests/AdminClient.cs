using System.Net;
using System.Security.Cryptography;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;

namespace idinvidal.Tests;

/// <summary>模擬瀏覽器操作後台：保留 Cookie、自動帶入 CSRF Token、不自動轉址。</summary>
public sealed partial class AdminClient(IdinvidalServerFactory factory)
{
    public const string Email = "admin@example.test";
    public const string Password = "correct horse battery"; // pragma: allowlist secret

    public HttpClient Http { get; } = factory.CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false,
    });

    public static async Task CreateAdminAsync(IdinvidalServerFactory factory)
    {
        await using var scope = factory.Services.CreateAsyncScope();
        var users = scope.ServiceProvider.GetRequiredService<UserManager<IdentityUser>>();
        if (await users.FindByEmailAsync(Email) is { } old)
        {
            await users.DeleteAsync(old);
        }
        var result = await users.CreateAsync(new IdentityUser { UserName = Email, Email = Email }, Password);
        Assert.True(result.Succeeded, string.Join(",", result.Errors.Select(e => e.Code)));
    }

    /// <summary>以密碼登入並完成 MFA 設定，回傳金鑰與復原碼。</summary>
    public async Task<(string Key, List<string> RecoveryCodes)> SignInWithNewMfaAsync()
    {
        await LoginAsync();
        var key = SharedKeyRegex().Match(await GetHtmlAsync("/admin/account/setupmfa")).Groups[1].Value.Replace(" ", "");
        var response = await PostAsync("/admin/account/setupmfa", new() { ["Code"] = Totp(key) });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var html = await response.Content.ReadAsStringAsync();
        return (key, [.. RecoveryCodeRegex().Matches(html).Select(m => m.Groups[1].Value)]);
    }

    public Task<HttpResponseMessage> LoginAsync(string password = Password) =>
        PostAsync("/admin/account/login", new() { ["Email"] = Email, ["Password"] = password });

    public async Task<string> GetHtmlAsync(string url)
    {
        var response = await Http.GetAsync(url);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    /// <param name="formUrl">取得 CSRF Token 的頁面，預設與送出網址相同。</param>
    public async Task<HttpResponseMessage> PostAsync(string url, Dictionary<string, string> fields, string? formUrl = null)
    {
        fields["__RequestVerificationToken"] = HiddenValue(await GetHtmlAsync(formUrl ?? url), "__RequestVerificationToken");
        return await Http.PostAsync(url, new FormUrlEncodedContent(fields));
    }

    public static string HiddenValue(string html, string name)
    {
        var tag = Regex.Matches(html, "<input[^>]*>").Select(m => m.Value).First(t => t.Contains($"name=\"{name}\""));
        return Regex.Match(tag, "value=\"([^\"]*)\"").Groups[1].Value;
    }

    /// <summary>RFC 6238，與驗證器 App 相同的演算法。</summary>
    public static string Totp(string base32Key)
    {
        var bits = string.Concat(base32Key.Select(c => Convert.ToString("ABCDEFGHIJKLMNOPQRSTUVWXYZ234567".IndexOf(c), 2).PadLeft(5, '0')));
        var key = Enumerable.Range(0, bits.Length / 8).Select(i => Convert.ToByte(bits.Substring(i * 8, 8), 2)).ToArray();
        var counter = BitConverter.GetBytes(DateTimeOffset.UtcNow.ToUnixTimeSeconds() / 30);
        Array.Reverse(counter);
        var hash = HMACSHA1.HashData(key, counter);
        var offset = hash[^1] & 0xf;
        var code = ((hash[offset] & 0x7f) << 24) | (hash[offset + 1] << 16) | (hash[offset + 2] << 8) | hash[offset + 3];
        return (code % 1_000_000).ToString("D6");
    }

    [GeneratedRegex("請手動輸入金鑰：<code>([A-Z2-7 ]+)</code>")]
    private static partial Regex SharedKeyRegex();

    [GeneratedRegex("<li>([A-Z0-9]+-[A-Z0-9]+)</li>")]
    private static partial Regex RecoveryCodeRegex();
}
