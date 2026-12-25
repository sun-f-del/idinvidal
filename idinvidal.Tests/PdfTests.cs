using System.Net;
using UglyToad.PdfPig;
using UglyToad.PdfPig.DocumentLayoutAnalysis.TextExtractor;

namespace idinvidal.Tests;

public class PdfTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Pdf_requires_login()
    {
        await using var factory = new IdinvidalServerFactory("Production", fixture.ConnectionString);
        var response = await new AdminClient(factory).Http.GetAsync("/admin/pdf/download");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
    }

    [Fact]
    public async Task Pdf_text_is_readable_and_respects_options()
    {
        await using var factory = new IdinvidalServerFactory("Production", fixture.ConnectionString);
        await AdminClient.CreateAdminAsync(factory);
        var admin = new AdminClient(factory);
        await admin.SignInWithNewMfaAsync();
        await admin.GetHtmlAsync("/admin/pdf");

        // 測試資料的 Email、電話與公司真名都是 Secret
        await SetContactAsync("me@example.test", "0912-345-678");

        var text = await DownloadTextAsync(admin, "");
        foreach (var expected in new[]
                 {
                     "王小明", "me@example.test", "工作經歷", "公開經歷", "2020/01", "至今", "代表專案", "公開專案",
                     "後端", "C#（精通）", "公開學校", "公開證照", "公開語言",
                     // 容易被抽取成部首碼位的字，會導致關鍵字搜尋失敗
                     "工", "力", "言",
                 })
        {
            Assert.Contains(expected, text);
        }
        Assert.DoesNotContain(DatabaseFixture.Secret, text);
        Assert.DoesNotContain("0912-345-678", text);

        var full = await DownloadTextAsync(admin, "?IncludePhone=true&UseRealCompanyNames=true&ProjectCount=0");
        Assert.Contains("0912-345-678", full);
        Assert.Contains(DatabaseFixture.Secret + "｜公開經歷", full);
        Assert.DoesNotContain("代表專案", full);
    }

    private static async Task<string> DownloadTextAsync(AdminClient admin, string query)
    {
        var response = await admin.Http.GetAsync("/admin/pdf/download" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);

        using var pdf = PdfDocument.Open(await response.Content.ReadAsByteArrayAsync());
        return string.Join('\n', pdf.GetPages().Select(p => ContentOrderTextExtractor.GetText(p)));
    }

    private async Task SetContactAsync(string email, string phone)
    {
        await using var db = fixture.CreateContext();
        var profile = db.Profiles.Single();
        profile.Email = email;
        profile.Phone = phone;
        await db.SaveChangesAsync();
    }
}
