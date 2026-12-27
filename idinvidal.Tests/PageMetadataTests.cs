using System.Net;
using System.Runtime.CompilerServices;
using System.Text.Json;
using System.Text.RegularExpressions;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Dtos;
using idinvidal.Server.Hosting;
using idinvidal.Server.Services;
using Microsoft.Extensions.DependencyInjection;

namespace idinvidal.Tests;

/// <summary>沒有最新 HTML 可用時，各頁仍有正確的標題與描述。不需要資料庫。</summary>
public class PageMetadataTests
{
    private const string EmptyPage =
        "<html><head><title>個人履歷</title><meta property=\"og:image\" content=\"old\"><meta name=\"twitter:card\" content=\"old\"></head><body></body></html>";

    [Theory]
    [InlineData("/", "王小明 — 工程師", "https://example.test/")]
    [InlineData("/experience", "經歷｜王小明 — 工程師", "https://example.test/experience")]
    [InlineData("/Skills/", "技能｜王小明 — 工程師", "https://example.test/skills")]
    [InlineData("/projects", "專案｜王小明 — 工程師", "https://example.test/projects")]
    [InlineData("/contact", "聯絡我｜王小明 — 工程師", "https://example.test/contact")]
    [InlineData("/qualifications", "經歷｜王小明 — 工程師", "https://example.test/experience")]
    [InlineData("/projects/demo", "示範｜王小明 — 工程師", "https://example.test/projects/demo")]
    public async Task Existing_pages_have_title_and_canonical(string url, string title, string canonical)
    {
        var (status, html) = await GetAsync(url, new FakeContent());

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Contains($"<title>{title}</title>", html);
        Assert.Contains($"<link rel=\"canonical\" href=\"{canonical}\">", html);
        Assert.Contains($"<meta property=\"og:url\" content=\"{canonical}\">", html);
        // 專案還在準備階段，PageMetadata.AllowCrawling 暫時關閉，所有頁面都會標示 noindex；
        // 之後把那個常數改回 true，這裡也要一起改回 DoesNotContain。
        Assert.Contains("noindex", html);
        // 建置時寫入的分享圖會被取代
        foreach (var name in new[] { "<title>", "name=\"description\"", "\"og:image\"", "twitter:card" })
        {
            Assert.Single(Regex.Matches(html, name));
        }
    }

    [Theory]
    [InlineData("/projects/hidden", "找不到專案｜王小明 — 工程師")]
    [InlineData("/no-such-page", "找不到頁面｜王小明 — 工程師")]
    public async Task Missing_pages_are_not_indexed(string url, string title)
    {
        var (status, html) = await GetAsync(url, new FakeContent());

        Assert.Equal(HttpStatusCode.NotFound, status);
        Assert.Contains($"<title>{title}</title>", html);
        Assert.Contains("<meta name=\"robots\" content=\"noindex\">", html);
        Assert.DoesNotContain("canonical", html);
        Assert.DoesNotContain("structured-data", html);
    }

    [Fact]
    public async Task Structured_data_describes_the_person_and_the_project()
    {
        var person = StructuredData((await GetAsync("/", new FakeContent())).Html).GetProperty("mainEntity");
        Assert.Equal("https://example.test/#person", person.GetProperty("@id").GetString());
        // 只列出有專案佐證的技能
        Assert.Equal(["C#"], person.GetProperty("knowsAbout").EnumerateArray().Select(x => x.GetString()));
        Assert.Equal(["https://github.test/me"], person.GetProperty("sameAs").EnumerateArray().Select(x => x.GetString()));

        var project = StructuredData((await GetAsync("/projects/demo", new FakeContent())).Html);
        Assert.Equal("CreativeWork", project.GetProperty("@type").GetString());
        Assert.Equal("https://example.test/api/documents/2", project.GetProperty("image").GetString());
        Assert.Equal("王小明", project.GetProperty("author").GetProperty("name").GetString());
    }

    [Fact]
    public async Task Content_cannot_break_out_of_the_page()
    {
        const string attack = "\"></title></script><script>alert(1)</script>$1";
        var (_, html) = await GetAsync("/projects/demo", new FakeContent { ProjectTitle = attack, ProjectSummary = attack });

        Assert.DoesNotContain("<script>alert", html);
        Assert.Single(Regex.Matches(html, "</script>"));
        Assert.Equal(attack, StructuredData(html).GetProperty("name").GetString());
    }

    [Fact]
    public async Task Long_description_is_one_short_line()
    {
        var (_, html) = await GetAsync("/projects/demo", new FakeContent { ProjectSummary = "第一行\n" + new string('字', 300) });

        var description = Regex.Match(html, "name=\"description\" content=\"([^\"]*)\"").Groups[1].Value;
        Assert.StartsWith("第一行 字", description);
        Assert.EndsWith("…", description);
        Assert.Equal(155, description.Length);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Page_is_still_served_when_content_cannot_be_read(bool hangs)
    {
        var (status, html) = await GetAsync("/experience", new FakeContent { Fails = !hangs, Hangs = hangs });

        Assert.Equal(HttpStatusCode.OK, status);
        Assert.Equal(EmptyPage, html);
    }

    [Fact]
    public async Task Without_a_profile_only_the_page_name_is_shown()
    {
        var content = new FakeContent { HasProfile = false };
        Assert.Contains("<title>個人履歷</title>", (await GetAsync("/", content)).Html);
        Assert.Contains("<title>示範｜個人履歷</title>", (await GetAsync("/projects/demo", content)).Html);
    }

    /// <summary>前台與後端各有一份固定文字，只改其中一邊時會失敗。</summary>
    [Fact]
    public void Texts_match_the_client()
    {
        var pages = Path.Combine(Path.GetDirectoryName(SourcePath())!, "..", "idinvidal.Client", "src", "app", "pages");
        foreach (var (path, (title, description)) in PageMetadata.StaticPages)
        {
            var name = path[1..];
            var source = File.ReadAllText(Path.Combine(pages, name, $"{name}.ts"));
            Assert.Contains($"title: '{title}'", source);
            Assert.Contains($"description: '{description}'", source);
        }
    }

    private static string SourcePath([CallerFilePath] string path = "") => path;

    private static JsonElement StructuredData(string html) => JsonDocument.Parse(
        Regex.Match(html, "<script id=\"structured-data\" type=\"application/ld\\+json\">(.*?)</script>").Groups[1].Value).RootElement;

    private static async Task<(HttpStatusCode Status, string Html)> GetAsync(string url, FakeContent content)
    {
        await using var factory = new IdinvidalServerFactory("Production",
            configureServices: services => services.AddSingleton<IPublicContentService>(content));
        // 後台內容在建置後有異動
        var storage = Directory.CreateDirectory(Path.Combine(factory.ClientPath, "..", "storage"));
        File.WriteAllText(Path.Combine(storage.FullName, "content-changed.txt"), "");
        foreach (var page in new[] { "", "experience", "skills", "projects", "contact", "qualifications", "projects/demo", "projects/hidden" })
        {
            var file = Path.Combine(factory.ClientPath, page, "index.html");
            Directory.CreateDirectory(Path.GetDirectoryName(file)!);
            File.WriteAllText(file, "舊內容");
            File.SetLastWriteTimeUtc(file, DateTime.UtcNow.AddHours(-1));
        }
        File.WriteAllText(Path.Combine(factory.ClientPath, "index.csr.html"), EmptyPage);

        var response = await factory.CreateClient().GetAsync(url);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private class FakeContent : IPublicContentService
    {
        public bool HasProfile { get; init; } = true;
        public bool Fails { get; init; }
        public bool Hangs { get; init; }
        public string ProjectTitle { get; init; } = "示範";
        public string ProjectSummary { get; init; } = "摘要";

        public async Task<ProfileDto?> GetProfileAsync(CancellationToken cancellationToken)
        {
            if (Fails)
            {
                throw new InvalidOperationException("無法連線");
            }
            if (Hangs)
            {
                // 不理會取消，模擬卡住的連線
                await Task.Delay(TimeSpan.FromMinutes(1), CancellationToken.None);
            }
            return HasProfile ? new("王小明", "工程師", "簡介", null, null, null, "https://github.test/me", null, []) : null;
        }

        public Task<IReadOnlyList<SkillCategoryDto>> GetSkillsAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<SkillCategoryDto>>([new("後端",
            [
                new("C#", SkillLevel.Expert, null, [new("demo", "示範", null)]),
                new("Go", SkillLevel.Basic, null, []),
            ])]);

        public Task<bool> ProjectExistsAsync(string slug, CancellationToken cancellationToken) => Task.FromResult(slug == "demo");

        public Task<ProjectDetailDto?> GetProjectAsync(string slug, CancellationToken cancellationToken) =>
            Task.FromResult(slug != "demo" ? null : new ProjectDetailDto(
                "demo", ProjectTitle, "後端", ProjectSummary, "", "", "", null, new(2024, 1, 1), null, null, null, null,
                [new("C#", null)], [],
                [
                    new("流程", null, DocumentKind.Diagram, "/api/documents/1", true, 1),
                    new("畫面", null, DocumentKind.Screenshot, "/api/documents/2", true, 1),
                ]));

        public Task<IReadOnlyList<ExperienceDto>> GetExperiencesAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<ProjectSummaryDto>> GetProjectsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<QualificationsDto> GetQualificationsAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<JobLinkDto?> GetJobLinkAsync(string slug, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<QualityCheckDto>> GetQualityChecksAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
    }
}
