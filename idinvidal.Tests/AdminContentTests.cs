using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

public class AdminContentTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly IdinvidalServerFactory _factory = new("Production", fixture.ConnectionString);
    private AdminClient _admin = null!;

    public async Task InitializeAsync()
    {
        await AdminClient.CreateAdminAsync(_factory);
        _admin = new AdminClient(_factory);
        await _admin.SignInWithNewMfaAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Theory]
    [InlineData("/admin")]
    [InlineData("/admin/profile")]
    [InlineData("/admin/highlights")]
    [InlineData("/admin/highlights/create")]
    [InlineData("/admin/experiences")]
    [InlineData("/admin/experiences/create")]
    [InlineData("/admin/projects")]
    [InlineData("/admin/projects/create")]
    [InlineData("/admin/educations")]
    [InlineData("/admin/educations/create")]
    [InlineData("/admin/certifications")]
    [InlineData("/admin/certifications/create")]
    [InlineData("/admin/languages")]
    [InlineData("/admin/languages/create")]
    [InlineData("/admin/documents")]
    [InlineData("/admin/documents/create")]
    [InlineData("/admin/improvements")]
    [InlineData("/admin/improvements/create")]
    [InlineData("/admin/messages")]
    [InlineData("/admin/checks")]
    [InlineData("/admin/auditlogs")]
    [InlineData("/admin/skills")]
    [InlineData("/admin/skills/create")]
    [InlineData("/admin/skillcategories")]
    [InlineData("/admin/skillcategories/create")]
    public async Task Pages_render(string url) => await _admin.GetHtmlAsync(url);

    [Fact]
    public async Task Project_can_be_created_published_and_edited_with_public_site_updating_immediately()
    {
        var categoryId = await CreateAsync("skillcategories", new() { ["Name"] = "流程分類", ["SortOrder"] = "9" });
        var skillId = await CreateAsync("skills", new()
        {
            ["Name"] = "流程技能", ["CategoryId"] = categoryId, ["Level"] = "2", ["SortOrder"] = "0", ["IsPublished"] = "true",
        });
        var fields = ProjectFields("flow", "流程專案");
        fields["Skills[0].SkillId"] = skillId;
        fields["Skills[0].Selected"] = "true";
        fields["Skills[0].EvidenceNote"] = "使用說明";
        var projectId = await CreateAsync("projects", fields);

        // 新增後預設不公開；先查一次列表，讓結果進入快取
        Assert.DoesNotContain("流程專案", await PublicTitlesAsync());

        await _admin.PostAsync($"/admin/projects/setpublished/{projectId}", new() { ["isPublished"] = "true" }, "/admin/projects");
        Assert.Contains("流程專案", await PublicTitlesAsync());

        // 修改標題並取消技能
        var editUrl = $"/admin/projects/edit/{projectId}";
        var html = await _admin.GetHtmlAsync(editUrl);
        Assert.Contains("使用說明", html);
        var edit = ProjectFields("flow", "改名後");
        edit["IsPublished"] = "true";
        edit["RowVersion"] = AdminClient.HiddenValue(html, "RowVersion");
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync(editUrl, edit)).StatusCode);

        Assert.Contains("改名後", await PublicTitlesAsync());
        await using var db = fixture.CreateContext();
        Assert.False(await db.ProjectSkills.AnyAsync(x => x.SkillId == int.Parse(skillId)));

        // 用舊版本再存一次要被拒絕
        edit["Title"] = "覆蓋";
        Assert.Contains("已在其他視窗被修改", await PostExpectingErrorAsync(editUrl, edit));
    }

    [Fact]
    public async Task Experience_achievements_are_saved_line_by_line()
    {
        var fields = ExperienceFields("第一\r\n\r\n 第二 \r\n第三");
        var id = await CreateAsync("experiences", fields);
        Assert.Equal(["第一", "第二", "第三"], await AchievementsAsync(id));

        var url = $"/admin/experiences/edit/{id}";
        fields = ExperienceFields("第二\n新增");
        fields["RowVersion"] = AdminClient.HiddenValue(await _admin.GetHtmlAsync(url), "RowVersion");
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync(url, fields)).StatusCode);
        Assert.Equal(["第二", "新增"], await AchievementsAsync(id));

        // 只改成果時，舊版本也要被偵測
        fields["Achievements"] = "覆蓋";
        Assert.Contains("已在其他視窗被修改", await PostExpectingErrorAsync(url, fields));
    }

    [Theory]
    [InlineData("educations", "School=測試學校&Major=資工&Degree=學士&StartDate=2015-09-01&SortOrder=0")]
    [InlineData("certifications", "Name=測試證照&Issuer=單位&IssuedDate=2022-05-01&SortOrder=0")]
    [InlineData("languages", "Name=測試語言&Level=母語&SortOrder=0")]
    public async Task Qualifications_can_be_created_and_edited(string controller, string query)
    {
        Dictionary<string, string> Fields() => query.Split('&').Select(x => x.Split('=')).ToDictionary(x => x[0], x => x[1]);
        var id = await CreateAsync(controller, Fields());

        var url = $"/admin/{controller}/edit/{id}";
        var fields = Fields();
        fields["IsPublished"] = "true";
        fields["RowVersion"] = AdminClient.HiddenValue(await _admin.GetHtmlAsync(url), "RowVersion");
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync(url, fields)).StatusCode);

        var body = await new AdminClient(_factory).Http.GetFromJsonAsync<JsonElement>("/api/qualifications");
        Assert.Contains("測試", body.EnumerateObject().SelectMany(p => p.Value.EnumerateArray())
            .SelectMany(x => x.EnumerateObject()).Select(p => p.Value.ToString()).FirstOrDefault(v => v.StartsWith("測試")) ?? "");
    }

    [Fact]
    public async Task Profile_can_be_updated()
    {
        var fields = new Dictionary<string, string>
        {
            ["FullName"] = "王小明", ["Headline"] = "新的定位", ["Summary"] = "摘要", ["Email"] = "me@example.test",
            ["RowVersion"] = AdminClient.HiddenValue(await _admin.GetHtmlAsync("/admin/profile"), "RowVersion"),
        };
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync("/admin/profile", fields)).StatusCode);

        var json = await _admin.Http.GetStringAsync("/api/profile");
        Assert.Equal("新的定位", JsonDocument.Parse(json).RootElement.GetProperty("headline").GetString());
        Assert.DoesNotContain("me@example.test", json);
    }

    [Fact]
    public async Task Invalid_input_is_rejected_with_messages()
    {
        var fields = ProjectFields("Bad Slug", "x");
        fields["StartDate"] = "2024-02-01";
        fields["EndDate"] = "2024-01-01";
        fields["RepoUrl"] = "javascript:alert(1)";
        var html = await PostExpectingErrorAsync("/admin/projects/create", fields);
        Assert.Contains("只能使用小寫英文", html);
        Assert.Contains("必須以 http:// 或 https:// 開頭", html);

        fields = ProjectFields("ok-slug", "x");
        fields["StartDate"] = "2024-02-01";
        fields["EndDate"] = "2024-01-01";
        Assert.Contains("結束日期不能早於開始日期", await PostExpectingErrorAsync("/admin/projects/create", fields));

        Assert.Contains("已有相同的資料", await PostExpectingErrorAsync("/admin/projects/create", ProjectFields("open", "x")));
        Assert.Contains("請輸入專案名稱", await PostExpectingErrorAsync("/admin/projects/create", ProjectFields("ok-slug", "")));
    }

    [Fact]
    public async Task Item_in_use_cannot_be_deleted_but_unused_can()
    {
        await using var db = fixture.CreateContext();
        var used = await db.SkillCategories.Where(x => x.Name == "後端").Select(x => x.Id).SingleAsync();
        await _admin.PostAsync($"/admin/skillcategories/delete/{used}", [], "/admin/skillcategories");
        Assert.Contains("無法刪除", await _admin.GetHtmlAsync("/admin/skillcategories"));
        Assert.True(await db.SkillCategories.AnyAsync(x => x.Id == used));

        var unused = await CreateAsync("skillcategories", new() { ["Name"] = "待刪除", ["SortOrder"] = "0" });
        await _admin.PostAsync($"/admin/skillcategories/delete/{unused}", [], "/admin/skillcategories");
        Assert.False(await db.SkillCategories.AnyAsync(x => x.Id == int.Parse(unused)));
    }

    /// <summary>新增資料並從列表最大的編號取得 Id。</summary>
    private async Task<string> CreateAsync(string controller, Dictionary<string, string> fields)
    {
        var response = await _admin.PostAsync($"/admin/{controller}/create", fields);
        Assert.True(response.StatusCode == HttpStatusCode.Redirect, WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync()));
        var html = await _admin.GetHtmlAsync($"/admin/{controller}");
        return Regex.Matches(html, @"/edit/(\d+)", RegexOptions.IgnoreCase).Max(m => int.Parse(m.Groups[1].Value)).ToString();
    }

    private async Task<string> PostExpectingErrorAsync(string url, Dictionary<string, string> fields)
    {
        var response = await _admin.PostAsync(url, fields);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return WebUtility.HtmlDecode(await response.Content.ReadAsStringAsync());
    }

    /// <summary>以未登入的訪客讀取，才會使用快取。</summary>
    private async Task<List<string?>> PublicTitlesAsync()
    {
        var projects = await new AdminClient(_factory).Http.GetFromJsonAsync<JsonElement>("/api/projects");
        return [.. projects.EnumerateArray().Select(p => p.GetProperty("title").GetString())];
    }

    private async Task<List<string>> AchievementsAsync(string experienceId)
    {
        await using var db = fixture.CreateContext();
        return await db.ExperienceAchievements.Where(x => x.ExperienceId == int.Parse(experienceId))
            .OrderBy(x => x.SortOrder).Select(x => x.Description).ToListAsync();
    }

    private static Dictionary<string, string> ProjectFields(string slug, string title) => new()
    {
        ["Slug"] = slug, ["Title"] = title, ["Role"] = "後端", ["Summary"] = "摘要", ["Problem"] = "問題",
        ["Solution"] = "做法", ["Result"] = "成果", ["StartDate"] = "2024-01-01", ["SortOrder"] = "0",
    };

    private static Dictionary<string, string> ExperienceFields(string achievements) => new()
    {
        ["CompanyName"] = "真名", ["DisplayName"] = "公開名稱", ["JobTitle"] = "工程師", ["Summary"] = "內容",
        ["StartDate"] = "2024-01-01", ["SortOrder"] = "0", ["Achievements"] = achievements,
    };
}
