using System.Net;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Publishing;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

public class PublishCheckTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly IdinvidalServerFactory _factory = new("Production", fixture.ConnectionString);
    private AdminClient _admin = null!;

    public async Task InitializeAsync()
    {
        await AdminClient.CreateAdminAsync(_factory);
        _admin = new AdminClient(_factory);
        await _admin.SignInWithNewMfaAsync();

        await using var db = fixture.CreateContext();
        var profile = await db.Profiles.SingleAsync();
        (profile.Email, profile.Phone) = ("me@example.test", "0912-345-678");
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Publishing_private_text_requires_confirmation()
    {
        var fields = Experience("大樹科技股份有限公司", "某科技公司", "在大樹科技負責系統，請撥 0912 345 678");
        // 未公開時可以自由儲存
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync("/admin/experiences/create", fields)).StatusCode);
        var id = await IdAsync("大樹科技股份有限公司");

        // 從列表公開會被擋下，並回到編輯頁
        var response = await _admin.PostAsync($"/admin/experiences/setpublished/{id}", new() { ["isPublished"] = "true" }, "/admin/experiences");
        var url = $"/admin/experiences/edit/{id}";
        Assert.Equal(url, response.Headers.Location?.OriginalString, ignoreCase: true);
        var html = await _admin.GetHtmlAsync(url);
        Assert.Contains("「工作內容」含有公司真實名稱「大樹科技」", html);
        Assert.False(await IsPublishedAsync(id));

        // 編輯頁也需要確認
        fields["IsPublished"] = "true";
        fields["RowVersion"] = AdminClient.HiddenValue(html, "RowVersion");
        response = await _admin.PostAsync(url, fields);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        html = WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
        Assert.Contains("含有電話", html);
        Assert.Contains("我已確認以上內容可以公開", html);
        Assert.False(await IsPublishedAsync(id));

        fields["ConfirmPublish"] = "true";
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync(url, fields)).StatusCode);
        Assert.True(await IsPublishedAsync(id));

        // 確認後仍列在發布檢查與總覽
        Assert.Contains("大樹科技", await _admin.GetHtmlAsync("/admin/checks"));
        Assert.Contains("請優先處理", await _admin.GetHtmlAsync("/admin"));
    }

    [Fact]
    public async Task Company_shown_publicly_by_its_real_name_is_allowed()
    {
        var fields = Experience("公開企業有限公司", "公開企業", "在公開企業工作");
        fields["IsPublished"] = "true";
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync("/admin/experiences/create", fields)).StatusCode);
    }

    [Fact]
    public async Task Profile_text_is_checked_because_it_is_always_public()
    {
        var response = await _admin.PostAsync("/admin/profile", new()
        {
            ["FullName"] = "王小明", ["Headline"] = "定位", ["Summary"] = "請寄 ME@example.test", ["Email"] = "me@example.test",
            ["RowVersion"] = AdminClient.HiddenValue(await _admin.GetHtmlAsync("/admin/profile"), "RowVersion"),
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Contains("「摘要」含有Email", WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
    }

    [Fact]
    public async Task Overview_and_checks_show_pending_work()
    {
        await using var db = fixture.CreateContext();
        db.Add(new ContactMessage { Name = "訪客", Email = "v@example.test", Message = "x", MailStatus = MailStatus.Failed });
        await db.SaveChangesAsync();

        var overview = await _admin.GetHtmlAsync("/admin");
        Assert.Contains("則未讀", overview);
        Assert.Contains("<strong class=\"text-danger\">1</strong>通知信寄送失敗", overview);
        Assert.Contains("未公開的內容", overview);

        var checks = await _admin.GetHtmlAsync("/admin/checks");
        Assert.Contains("檔案遺失", checks);
        Assert.Contains("佐證專案未公開", checks);
        // 未公開的內容不列入
        Assert.DoesNotContain($"技能：{DatabaseFixture.Secret}</a>", checks);
    }

    [Fact]
    public async Task Overview_lists_what_can_be_added_and_clears_when_filled()
    {
        var fields = Experience("待補公司", "待補公司", "工作內容");
        await _admin.PostAsync("/admin/experiences/create", fields);
        var id = await IdAsync("待補公司");
        const string title = "工作經歷：待補公司｜工程師";
        Assert.Equal("沒有成果", await MissingAsync());

        await SaveAchievementAsync("縮短報表時間");
        Assert.Contains("成果沒有數字", await MissingAsync());

        await SaveAchievementAsync("報表從 40 秒降到 3 秒");
        Assert.Null(await MissingAsync());
        Assert.Contains("個段落已公開", await _admin.GetHtmlAsync("/admin"));

        async Task SaveAchievementAsync(string text)
        {
            var url = $"/admin/experiences/edit/{id}";
            fields["Achievements"] = text;
            fields["RowVersion"] = AdminClient.HiddenValue(await _admin.GetHtmlAsync(url), "RowVersion");
            Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync(url, fields)).StatusCode);
        }

        async Task<string?> MissingAsync()
        {
            await using var db = fixture.CreateContext();
            return (await new CompletenessChecker(db).CheckAsync()).Missing.SingleOrDefault(x => x.Title == title)?.Message;
        }
    }

    [Fact]
    public async Task Edit_page_links_to_the_public_page_only_when_visitors_can_see_it()
    {
        await using var db = fixture.CreateContext();
        var projects = await db.Projects.Select(x => new { x.Id, x.Slug, x.IsPublished }).ToListAsync();
        Assert.Contains(projects, x => x.IsPublished);
        Assert.Contains(projects, x => !x.IsPublished);
        foreach (var project in projects)
        {
            var html = await _admin.GetHtmlAsync($"/admin/projects/edit/{project.Id}");
            Assert.Equal(project.IsPublished, html.Contains($"href=\"/projects/{project.Slug}\""));
        }
    }

    private static Dictionary<string, string> Experience(string company, string display, string summary) => new()
    {
        ["CompanyName"] = company, ["DisplayName"] = display, ["JobTitle"] = "工程師", ["Summary"] = summary,
        ["StartDate"] = "2024-01-01", ["SortOrder"] = "0",
    };

    private async Task<int> IdAsync(string company)
    {
        await using var db = fixture.CreateContext();
        return await db.Experiences.Where(x => x.CompanyName == company).Select(x => x.Id).SingleAsync();
    }

    private async Task<bool> IsPublishedAsync(int id)
    {
        await using var db = fixture.CreateContext();
        return await db.Experiences.Where(x => x.Id == id).Select(x => x.IsPublished).SingleAsync();
    }
}
