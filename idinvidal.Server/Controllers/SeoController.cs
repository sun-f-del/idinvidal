using System.Xml.Linq;
using idinvidal.Server.Caching;
using idinvidal.Server.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.OutputCaching;

namespace idinvidal.Server.Controllers;

/// <summary>供搜尋引擎使用的 robots.txt 與 sitemap.xml，專案清單隨後台內容更新。</summary>
[ApiExplorerSettings(IgnoreApi = true)]
[OutputCache(PolicyName = PublicCache.Policy)]
public class SeoController(IPublicContentService content, IConfiguration configuration) : ControllerBase
{
    private static readonly string[] Pages = ["/", "/experience", "/skills", "/projects", "/contact"];

    /// <summary>正式網址，在 Site:BaseUrl 設定。</summary>
    private string? BaseUrl => configuration["Site:BaseUrl"]?.TrimEnd('/');

    // 專案還在準備階段，先全面擋爬蟲，之後要公開再改回 Allow。
    private static readonly bool AllowCrawling = false;

    [HttpGet("/robots.txt")]
    public ContentResult Robots()
    {
        if (!AllowCrawling)
        {
            return Content("User-agent: *\nDisallow: /\n", "text/plain; charset=utf-8");
        }

        var text = "User-agent: *\nAllow: /\n";
        if (!string.IsNullOrEmpty(BaseUrl))
        {
            text += $"Sitemap: {BaseUrl}/sitemap.xml\n";
        }
        return Content(text, "text/plain; charset=utf-8");
    }

    [HttpGet("/sitemap.xml")]
    public async Task<IActionResult> Sitemap(CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(BaseUrl))
        {
            return NotFound();
        }

        XNamespace ns = "http://www.sitemaps.org/schemas/sitemap/0.9";
        var projects = await content.GetProjectsAsync(cancellationToken);
        var urls = Pages.Concat(projects.Select(p => $"/projects/{p.Slug}"));
        var document = new XElement(ns + "urlset",
            urls.Select(path => new XElement(ns + "url", new XElement(ns + "loc", BaseUrl + path))));
        return Content($"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n{document}", "application/xml; charset=utf-8");
    }
}
