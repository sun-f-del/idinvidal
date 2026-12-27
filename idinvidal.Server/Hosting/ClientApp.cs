using System.Text.RegularExpressions;
using idinvidal.Server.Files;
using idinvidal.Server.Services;
using Microsoft.Extensions.FileProviders;

namespace idinvidal.Server.Hosting;

/// <summary>由本站直接提供建置完成的 Angular 前台（client 目錄）。開發時沒有此目錄，不啟用。</summary>
public static partial class ClientApp
{
    // 不含內容、完全在瀏覽器渲染的頁面
    private const string EmptyPage = "index.csr.html";

    public static void UseClientApp(this WebApplication app)
    {
        var root = Path.GetFullPath(app.Configuration["Client:Path"] ?? "client", app.Environment.ContentRootPath);
        if (!File.Exists(Path.Combine(root, "index.html")))
        {
            app.Logger.LogInformation("找不到前台檔案 {ClientPath}，只提供 API 與後台", root);
            return;
        }

        var files = new PhysicalFileProvider(root);
        app.Lifetime.ApplicationStopped.Register(files.Dispose);

        // HTML 一律經由下方的 fallback 判斷，不直接提供
        app.UseWhen(
            context => !context.Request.Path.Value!.EndsWith(".html", StringComparison.OrdinalIgnoreCase),
            branch => branch.UseStaticFiles(new StaticFileOptions
            {
                FileProvider = files,
                OnPrepareResponse = context => context.Context.Response.Headers.CacheControl =
                    HashedFile().IsMatch(context.File.Name) ? "public,max-age=31536000,immutable" : "public,max-age=3600",
            }));

        app.MapFallback("{*path:nonfile}", (HttpContext context, IPublicContentService content, PageMetadata metadata, AppStorage storage) =>
            ServePageAsync(context, content, metadata, storage, files));
    }

    private static async Task ServePageAsync(
        HttpContext context, IPublicContentService content, PageMetadata metadata, AppStorage storage, PhysicalFileProvider files)
    {
        // 轉成小寫：網址代稱一律是小寫，統一轉換後查檔案才不會在 Linux（區分大小寫的檔案系統）上找不到
        var path = context.Request.Path.Value!.TrimEnd('/').ToLowerInvariant();
        if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)
            || ServerPath().IsMatch(path))
        {
            context.Response.StatusCode = StatusCodes.Status404NotFound;
            return;
        }

        var page = files.GetFileInfo($"{path}/index.html");
        var slug = ProjectPath().Match(path) is { Success: true } match ? match.Groups[1].Value : null;
        // 專案是否存在以資料庫為準：可能在建置後才新增或取消公開
        var exists = slug is null ? page.Exists : await content.ProjectExistsAsync(slug, context.RequestAborted);

        // 建置後內容有異動時，HTML 可能含有已撤下的內容，改由瀏覽器載入最新資料，
        // 標題與描述則在這裡填入，不執行 JavaScript 的搜尋引擎與社群網站才讀得到
        var isCurrent = page.Exists && !(storage.ContentChangedAt > page.LastModified.UtcDateTime);

        context.Response.StatusCode = exists ? StatusCodes.Status200OK : StatusCodes.Status404NotFound;
        context.Response.ContentType = "text/html; charset=utf-8";
        context.Response.Headers.CacheControl = "no-cache";
        if (exists && isCurrent)
        {
            await context.Response.SendFileAsync(page, context.RequestAborted);
            return;
        }

        var html = await File.ReadAllTextAsync(files.GetFileInfo(EmptyPage).PhysicalPath!, context.RequestAborted);
        await context.Response.WriteAsync(
            await metadata.FillAsync(html, path, slug, exists, context.RequestAborted), context.RequestAborted);
    }

    [GeneratedRegex(@"-[A-Z0-9]{8}\.(js|css)$")]
    private static partial Regex HashedFile();

    [GeneratedRegex("^/(api|admin|health|error|openapi|swagger)(/|$)", RegexOptions.IgnoreCase)]
    private static partial Regex ServerPath();

    [GeneratedRegex("^/projects/([^/]+)$")]
    private static partial Regex ProjectPath();
}
