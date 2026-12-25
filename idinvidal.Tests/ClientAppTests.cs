using System.Net;

namespace idinvidal.Tests;

public class ClientAppTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Theory]
    [InlineData("/", HttpStatusCode.OK, "首頁內容")]
    [InlineData("/experience", HttpStatusCode.OK, "經歷內容")]
    [InlineData("/projects/open", HttpStatusCode.OK, "專案內容")]
    [InlineData("/projects/orphan", HttpStatusCode.OK, "空白頁")] // 已公開但建置後才新增
    [InlineData("/projects/hidden", HttpStatusCode.NotFound, "空白頁")] // 有舊 HTML，但已取消公開
    [InlineData("/no-such-page", HttpStatusCode.NotFound, "空白頁")]
    [InlineData("/experience/index.html", HttpStatusCode.NotFound, "")]
    [InlineData("/api/nope", HttpStatusCode.NotFound, "problem")]
    [InlineData("/admin/nope", HttpStatusCode.NotFound, "")]
    [InlineData("/main-ABCDEFGH.js", HttpStatusCode.OK, "script")]
    public async Task Pages_are_served_by_publication_state(string url, HttpStatusCode status, string content)
    {
        await using var factory = CreateFactory();
        var response = await factory.CreateClient().GetAsync(url);
        var body = await response.Content.ReadAsStringAsync();

        Assert.Equal(status, response.StatusCode);
        if (content == "problem")
        {
            Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        }
        else
        {
            Assert.Equal(content, body);
        }
        Assert.Contains("frame-ancestors 'none'", response.Headers.GetValues("Content-Security-Policy").Single());
    }

    [Fact]
    public async Task Prerendered_page_is_not_used_after_content_changes()
    {
        await using var factory = CreateFactory();
        await AdminClient.CreateAdminAsync(factory);
        var admin = new AdminClient(factory);
        await admin.SignInWithNewMfaAsync();
        // 登入不算內容異動
        Assert.Equal("經歷內容", await admin.Http.GetStringAsync("/experience"));

        await admin.PostAsync("/admin/skillcategories/create", new() { ["Name"] = "異動", ["SortOrder"] = "0" });
        Assert.Equal("空白頁", await admin.Http.GetStringAsync("/experience"));
    }

    private IdinvidalServerFactory CreateFactory()
    {
        var factory = new IdinvidalServerFactory("Production", fixture.ConnectionString);
        foreach (var (path, content) in new[]
                 {
                     ("index.html", "首頁內容"), ("index.csr.html", "空白頁"), ("experience/index.html", "經歷內容"),
                     ("projects/open/index.html", "專案內容"), ("projects/hidden/index.html", "舊內容"), ("main-ABCDEFGH.js", "script"),
                 })
        {
            var file = Path.Combine(factory.ClientPath, path);
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, content);
        }
        return factory;
    }
}
