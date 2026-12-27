using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Text.Unicode;
using idinvidal.Server.Data.Entities;
using idinvidal.Server.Dtos;
using idinvidal.Server.Services;

namespace idinvidal.Server.Hosting;

/// <summary>
/// 在沒有內容的 HTML 中填入該頁的標題、描述、標準網址與結構化資料，供不執行 JavaScript 的搜尋引擎與社群網站讀取。
/// 規則與前台 seo.service.ts 及各頁的 setPage 相同，修改時需一起調整。
/// </summary>
public partial class PageMetadata(
    IPublicContentService content, IConfiguration configuration, ILogger<PageMetadata> logger)
{
    private const string SiteName = "個人履歷";
    private const string ShareImage = "/og-image.png";
    private const int MaxDescription = 155;

    // 專案還在準備階段，先全面標示不收錄，跟 SeoController.AllowCrawling、seo.service.ts 的 AllowCrawling 一起調整。
    private static readonly bool AllowCrawling = false;

    /// <summary>資料庫無法連線時最多等待的時間，之後送出原本的 HTML。</summary>
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(3);

    /// <summary>標題與描述固定的頁面。</summary>
    public static readonly IReadOnlyDictionary<string, (string Title, string Description)> StaticPages =
        new Dictionary<string, (string, string)>(StringComparer.OrdinalIgnoreCase)
        {
            ["/experience"] = ("經歷", "歷年工作經歷、負責內容、具體成果與相關專案，以及學歷、證照與語言能力。"),
            ["/skills"] = ("技能", "各項技能用在哪些專案，以及從哪一年開始使用。"),
            ["/projects"] = ("專案", "參與過的專案：要解決的問題、採用的做法與成果。"),
            ["/contact"] = ("聯絡我", "透過表單留下訊息與聯絡方式。"),
        };

    // 中文保持可讀，< > & 與引號仍會跳脫
    private static readonly HtmlEncoder Html = HtmlEncoder.Create(UnicodeRanges.All);
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.Create(UnicodeRanges.All) };

    private readonly string _origin = configuration["Site:BaseUrl"]?.TrimEnd('/') ?? "";

    /// <param name="projectSlug">專案頁的網址代稱，其他頁面為 null。</param>
    /// <param name="exists">頁面不存在時為 false，內容會標示為不收錄。</param>
    /// <returns>填入後的 HTML。無法讀取資料時原樣傳回，頁面仍可由瀏覽器載入。</returns>
    public async Task<string> FillAsync(
        string html, string path, string? projectSlug, bool exists, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(Timeout);
        try
        {
            // 連線中的 SqlClient 不一定會立即回應取消，因此另外限制等待時間
            var page = await DescribeAsync(path, projectSlug, exists, timeout.Token).WaitAsync(timeout.Token);
            return Insert(html, page);
        }
        catch (Exception exception) when (!cancellationToken.IsCancellationRequested)
        {
            logger.LogWarning(exception, "無法產生 {Path} 的標題與描述，改送出不含內容的頁面", path);
            return html;
        }
    }

    private async Task<Page> DescribeAsync(
        string path, string? projectSlug, bool exists, CancellationToken cancellationToken)
    {
        var profile = await content.GetProfileAsync(cancellationToken);
        var owner = profile is null ? SiteName : $"{profile.FullName} — {profile.Headline}";
        var author = profile?.FullName;
        var keywords = profile?.Keywords;

        if (projectSlug is not null)
        {
            return exists && await content.GetProjectAsync(projectSlug, cancellationToken) is { } project
                ? new($"{project.Title}｜{owner}", project.Summary, $"/projects/{project.Slug}", DescribeProject(project, profile), author, keywords)
                : new($"找不到專案｜{owner}", "找不到這個專案。", null);
        }
        if (!exists)
        {
            return new($"找不到頁面｜{owner}", "找不到這個頁面。", null);
        }
        if (path == "")
        {
            return profile is null
                ? new(SiteName, "個人履歷：工作經歷、技能與專案。", "/")
                : new(owner, $"{profile.Headline}。{profile.Summary}", "/",
                    DescribeOwner(profile, await content.GetSkillsAsync(cancellationToken)), author, keywords);
        }

        // 舊網址，前台會轉到經歷頁
        var target = path.Equals("/qualifications", StringComparison.OrdinalIgnoreCase) ? "/experience" : path;
        return StaticPages.TryGetValue(target, out var page)
            ? new($"{page.Title}｜{owner}", page.Description, target.ToLowerInvariant(), null, author, keywords)
            : throw new InvalidOperationException($"{nameof(StaticPages)} 沒有 {path}");
    }

    private JsonObject DescribeOwner(ProfileDto profile, IReadOnlyList<SkillCategoryDto> skills)
    {
        var person = Person(profile);
        person["description"] = profile.Summary;
        AddList(person, "knowsAbout", skills.SelectMany(x => x.Skills).Where(x => x.Evidence.Count > 0).Select(x => x.Name));
        AddList(person, "sameAs", new[] { profile.GitHubUrl, profile.LinkedInUrl }.OfType<string>().Where(x => x != ""));
        return new()
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "ProfilePage",
            ["url"] = UrlOf("/"),
            ["mainEntity"] = person,
        };
    }

    private JsonObject? DescribeProject(ProjectDetailDto project, ProfileDto? profile)
    {
        if (profile is null)
        {
            return null;
        }
        var url = UrlOf($"/projects/{project.Slug}");
        var data = new JsonObject
        {
            ["@context"] = "https://schema.org",
            ["@type"] = "CreativeWork",
            ["@id"] = url,
            ["url"] = url,
            ["name"] = project.Title,
            ["description"] = project.Summary,
            ["inLanguage"] = "zh-Hant",
        };
        if (project.Documents.FirstOrDefault(x => x.Kind == DocumentKind.Screenshot) is { } image)
        {
            data["image"] = UrlOf(image.Url);
        }
        AddList(data, "keywords", project.Skills.Select(x => x.Name));
        data["author"] = Person(profile);
        return data;
    }

    private JsonObject Person(ProfileDto profile) => new()
    {
        ["@type"] = "Person",
        ["@id"] = UrlOf("/#person"),
        ["name"] = profile.FullName,
        ["jobTitle"] = profile.Headline,
        ["url"] = UrlOf("/"),
    };

    private string UrlOf(string path) => _origin + path;

    /// <summary>沒有內容的項目不輸出。</summary>
    private static void AddList(JsonObject target, string name, IEnumerable<string> values)
    {
        var items = values.Select(x => (JsonNode)x!).ToArray();
        if (items.Length > 0)
        {
            target[name] = new JsonArray(items);
        }
    }

    private string Insert(string html, Page page)
    {
        var description = Shorten(page.Description);
        var head = new StringBuilder($"<title>{Html.Encode(page.Title)}</title>");
        Meta("name", "description", description);
        Meta("property", "og:title", page.Title);
        Meta("property", "og:description", description);
        Meta("property", "og:type", "website");
        Meta("property", "og:locale", "zh_TW");
        if (page.Author is { Length: > 0 } author)
        {
            Meta("name", "author", author);
        }
        if (page.Keywords is { Length: > 0 } keywords)
        {
            Meta("name", "keywords", keywords);
        }
        if (page.Path is null || !AllowCrawling)
        {
            Meta("name", "robots", "noindex");
        }
        if (_origin != "")
        {
            if (page.Path is not null)
            {
                Meta("property", "og:url", UrlOf(page.Path));
                head.Append($"<link rel=\"canonical\" href=\"{Html.Encode(UrlOf(page.Path))}\">");
            }
            Meta("property", "og:image", UrlOf(ShareImage));
            Meta("property", "og:image:width", "1200");
            Meta("property", "og:image:height", "630");
            Meta("property", "og:image:alt", SiteName);
            Meta("name", "twitter:card", "summary_large_image");
            // 建置時已寫入的分享圖，避免重複
            html = BuiltInShareImage().Replace(html, "");
        }
        if (page.StructuredData is not null)
        {
            // id 與前台相同，前台更新時才會取代而不是重複
            head.Append($"<script id=\"structured-data\" type=\"application/ld+json\">{page.StructuredData.ToJsonString(Json)}</script>");
        }
        return Title().Replace(html, _ => head.ToString(), 1);

        void Meta(string kind, string name, string value) =>
            head.Append($"<meta {kind}=\"{name}\" content=\"{Html.Encode(value)}\">");
    }

    private static string Shorten(string text)
    {
        var line = Whitespace().Replace(text, " ").Trim();
        if (line.Length <= MaxDescription)
        {
            return line;
        }
        // 不從表情符號等雙字元的中間切斷
        var length = char.IsHighSurrogate(line[MaxDescription - 2]) ? MaxDescription - 2 : MaxDescription - 1;
        return line[..length] + "…";
    }

    /// <param name="Path">標準網址的路徑，頁面不存在時為 null。</param>
    /// <param name="Keywords">個人資料的 SEO 關鍵字，以逗號分隔，沒有填寫時為 null。</param>
    private record Page(
        string Title, string Description, string? Path,
        JsonObject? StructuredData = null, string? Author = null, string? Keywords = null);

    [GeneratedRegex("<title>.*?</title>", RegexOptions.Singleline)]
    private static partial Regex Title();

    [GeneratedRegex("<meta (?:property=\"og:image\"|name=\"twitter:card\")[^>]*>")]
    private static partial Regex BuiltInShareImage();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
