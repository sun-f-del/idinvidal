using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

public class EvidenceTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private static readonly byte[] Png = TestImage.Create(1000, 500);

    private readonly IdinvidalServerFactory _factory = new("Production", fixture.ConnectionString);
    private AdminClient _admin = null!;

    public async Task InitializeAsync()
    {
        await AdminClient.CreateAdminAsync(_factory);
        _admin = new AdminClient(_factory);
        await _admin.SignInWithNewMfaAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Document_is_public_only_while_published_and_its_file_is_cleaned_up()
    {
        var projectId = await ProjectIdAsync("open");
        var response = await UploadAsync("/admin/documents/create", projectId, "流程圖", Png, "流程.exe");
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);

        await using var db = fixture.CreateContext();
        var document = await db.ProjectDocuments.AsNoTracking().SingleAsync(x => x.Title == "流程圖");
        Assert.Equal("流程.webp", document.FileName);
        var url = $"/api/documents/{document.Id}";
        var visitor = new AdminClient(_factory).Http;
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(url)).StatusCode);

        await PublishAsync("documents", document.Id, true);
        var file = await visitor.GetAsync(url);
        var full = await file.Content.ReadAsByteArrayAsync();
        Assert.Equal((1000, 500), TestImage.SizeOf(full));
        Assert.Equal(document.SizeBytes, full.Length);
        Assert.Equal((800, 400), TestImage.SizeOf(await visitor.GetByteArrayAsync($"{url}?width=800")));
        // 沒有這個尺寸時傳回原圖
        Assert.Equal(full, await visitor.GetByteArrayAsync($"{url}?width=1280"));
        Assert.Equal("image/webp", file.Content.Headers.ContentType?.MediaType);
        Assert.Equal("nosniff", file.Headers.GetValues("X-Content-Type-Options").Single());
        var project = await visitor.GetFromJsonAsync<JsonElement>("/api/projects/open");
        Assert.Contains(project.GetProperty("documents").EnumerateArray(), x => x.GetProperty("url").GetString() == url);
        Assert.DoesNotContain(document.StoredName, project.ToString());

        // 更換檔案時刪除舊檔
        var edit = $"/admin/documents/edit/{document.Id}";
        await UploadAsync(edit, projectId, "流程圖", [.. "%PDF-1.7 test content"u8], "新.pdf", published: true);
        Assert.Equal("application/pdf", (await visitor.GetAsync(url)).Content.Headers.ContentType?.MediaType);
        Assert.Single(_factory.UploadedFiles());

        await PublishAsync("documents", document.Id, false);
        Assert.Equal(HttpStatusCode.NotFound, (await visitor.GetAsync(url)).StatusCode);

        await _admin.PostAsync($"/admin/documents/delete/{document.Id}", [], "/admin/documents");
        Assert.Empty(_factory.UploadedFiles());
    }

    [Fact]
    public async Task Disguised_or_missing_file_is_rejected()
    {
        var projectId = await ProjectIdAsync("open");
        var html = await UploadAsync("/admin/documents/create", projectId, "x", [.. "<script>alert(1)</script>"u8], "a.png");
        Assert.Contains("只接受 PDF", WebUtility.HtmlDecode(await html.Content.ReadAsStringAsync()));
        var broken = await UploadAsync("/admin/documents/create", projectId, "x", Png[..100], "a.png");
        Assert.Contains("圖片已損壞", WebUtility.HtmlDecode(await broken.Content.ReadAsStringAsync()));
        var none = await UploadAsync("/admin/documents/create", projectId, "x", null, "");
        Assert.Contains("請選擇檔案", WebUtility.HtmlDecode(await none.Content.ReadAsStringAsync()));
        Assert.Empty(_factory.UploadedFiles());
    }

    [Fact]
    public async Task Screenshot_must_be_an_image_and_first_public_one_becomes_the_thumbnail()
    {
        var projectId = await ProjectIdAsync("open");
        var pdf = await UploadAsync("/admin/documents/create", projectId, "x", [.. "%PDF-1.7 test content"u8], "a.pdf", kind: DocumentKind.Screenshot);
        Assert.Contains("系統畫面必須是圖片", WebUtility.HtmlDecode(await pdf.Content.ReadAsStringAsync()));
        Assert.Empty(_factory.UploadedFiles());

        await UploadAsync("/admin/documents/create", projectId, "第二張", Png, "b.png", true, DocumentKind.Screenshot, sortOrder: 2);
        await UploadAsync("/admin/documents/create", projectId, "第一張", Png, "a.png", true, DocumentKind.Screenshot, sortOrder: 1);
        await UploadAsync("/admin/documents/create", projectId, "未公開", Png, "c.png", false, DocumentKind.Screenshot, sortOrder: 0);

        await using var db = fixture.CreateContext();
        var ids = await db.ProjectDocuments.Where(x => x.Kind == DocumentKind.Screenshot).ToDictionaryAsync(x => x.Title, x => x.Id);
        var visitor = new AdminClient(_factory).Http;
        var projects = await visitor.GetFromJsonAsync<JsonElement>("/api/projects");
        string? Thumbnail(string slug) => projects.EnumerateArray()
            .Single(x => x.GetProperty("slug").GetString() == slug).GetProperty("thumbnailUrl").GetString();
        Assert.Equal($"/api/documents/{ids["第一張"]}", Thumbnail("open"));
        Assert.Null(Thumbnail("orphan"));

        var project = await visitor.GetFromJsonAsync<JsonElement>("/api/projects/open");
        var shown = project.GetProperty("documents").EnumerateArray()
            .Where(x => x.GetProperty("kind").GetString() == "Screenshot")
            .Select(x => (x.GetProperty("title").GetString(), x.GetProperty("description").GetString()));
        Assert.Equal([("第一張", "第一張的說明"), ("第二張", "第二張的說明")], shown);

        foreach (var id in ids.Values)
        {
            await _admin.PostAsync($"/admin/documents/delete/{id}", [], "/admin/documents");
        }
    }

    [Fact]
    public async Task Document_of_unpublished_project_is_not_public()
    {
        await UploadAsync("/admin/documents/create", await ProjectIdAsync("hidden"), "隱藏", Png, "a.png", published: true);
        await using var db = fixture.CreateContext();
        var id = await db.ProjectDocuments.Where(x => x.Title == "隱藏").Select(x => x.Id).SingleAsync();
        Assert.Equal(HttpStatusCode.NotFound, (await new AdminClient(_factory).Http.GetAsync($"/api/documents/{id}")).StatusCode);
        await _admin.PostAsync($"/admin/documents/delete/{id}", [], "/admin/documents");
    }

    [Fact]
    public async Task Improvement_needs_verification_before_publishing()
    {
        var fields = new Dictionary<string, string>
        {
            ["ProjectId"] = (await ProjectIdAsync("open")).ToString(), ["Title"] = "查詢變快", ["RecordedDate"] = "2024-05-01",
            ["Problem"] = "慢", ["Cause"] = "缺索引", ["Action"] = "加索引", ["SortOrder"] = "0", ["IsPublished"] = "true",
        };
        var rejected = await _admin.PostAsync("/admin/improvements/create", fields);
        Assert.Contains("公開前必須填寫", WebUtility.HtmlDecode(await rejected.Content.ReadAsStringAsync()));

        fields["IsPublished"] = "false";
        await _admin.PostAsync("/admin/improvements/create", fields);
        await using var db = fixture.CreateContext();
        var record = await db.ImprovementRecords.AsNoTracking().SingleAsync(x => x.Title == "查詢變快");

        // 從列表直接按公開也要被擋下
        await PublishAsync("improvements", record.Id, true);
        Assert.Contains("無法變更：公開前必須填寫驗證方式與結果", await _admin.GetHtmlAsync($"/admin/improvements/edit/{record.Id}"));
        Assert.False(await db.ImprovementRecords.Where(x => x.Id == record.Id).Select(x => x.IsPublished).SingleAsync());

        await db.ImprovementRecords.ExecuteUpdateAsync(x => x.SetProperty(r => r.Verification, "量測 3 次"));
        await PublishAsync("improvements", record.Id, true);
        var project = await new AdminClient(_factory).Http.GetFromJsonAsync<JsonElement>("/api/projects/open");
        Assert.Contains(project.GetProperty("improvements").EnumerateArray(), x => x.GetProperty("title").GetString() == "查詢變快");
    }

    private async Task<int> ProjectIdAsync(string slug)
    {
        await using var db = fixture.CreateContext();
        return await db.Projects.Where(x => x.Slug == slug).Select(x => x.Id).SingleAsync();
    }

    private Task PublishAsync(string controller, int id, bool value) =>
        _admin.PostAsync($"/admin/{controller}/setpublished/{id}", new() { ["isPublished"] = value ? "true" : "false" }, $"/admin/{controller}");

    private async Task<HttpResponseMessage> UploadAsync(
        string url, int projectId, string title, byte[]? content, string fileName, bool published = false,
        DocumentKind kind = DocumentKind.Diagram, int sortOrder = 0)
    {
        var html = await _admin.GetHtmlAsync(url);
        var form = new MultipartFormDataContent
        {
            { new StringContent(projectId.ToString()), "ProjectId" },
            { new StringContent(title), "Title" },
            { new StringContent(title + "的說明"), "Description" },
            { new StringContent(((int)kind).ToString()), "Kind" },
            { new StringContent(sortOrder.ToString()), "SortOrder" },
            { new StringContent(published ? "true" : "false"), "IsPublished" },
            { new StringContent(AdminClient.HiddenValue(html, "RowVersion")), "RowVersion" },
            { new StringContent(AdminClient.HiddenValue(html, "__RequestVerificationToken")), "__RequestVerificationToken" },
        };
        if (content is not null)
        {
            form.Add(new ByteArrayContent(content), "File", fileName);
        }
        return await _admin.Http.PostAsync(url, form);
    }
}
