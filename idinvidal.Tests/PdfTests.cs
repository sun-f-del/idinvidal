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
                     "後端", "C#（1 個專案）", "公開學校", "公開證照", "公開語言",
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

    [Fact]
    public async Task Public_pdf_has_no_private_data_and_ignores_query()
    {
        await using var factory = new IdinvidalServerFactory("Production", fixture.ConnectionString);
        await SetContactAsync("me@example.test", "0912-345-678");
        var client = new AdminClient(factory).Http;

        var response = await client.GetAsync("/api/cv.pdf?IncludePhone=true&UseRealCompanyNames=true");
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal("attachment", response.Content.Headers.ContentDisposition?.DispositionType);
        Assert.Contains("王小明", response.Content.Headers.ContentDisposition?.FileNameStar);

        var text = ReadText(await response.Content.ReadAsByteArrayAsync());
        Assert.Contains("公開經歷", text);
        Assert.Contains("公開專案", text);
        Assert.DoesNotContain(DatabaseFixture.Secret, text);
        Assert.DoesNotContain("me@example.test", text);
        Assert.DoesNotContain("0912-345-678", text);

        // 查詢字串不同時仍使用快取
        Assert.Null(response.Headers.Age);
        Assert.NotNull((await client.GetAsync("/api/cv.pdf?x=1")).Headers.Age);
    }

    private static async Task<string> DownloadTextAsync(AdminClient admin, string query)
    {
        var response = await admin.Http.GetAsync("/admin/pdf/download" + query);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("application/pdf", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);

        return ReadText(await response.Content.ReadAsByteArrayAsync());
    }

    internal static string ReadText(byte[] content)
    {
        using var pdf = PdfDocument.Open(content);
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
