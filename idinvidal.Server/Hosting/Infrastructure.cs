using System.IO.Compression;
using idinvidal.Server.Files;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.ResponseCompression;
using Serilog;
using Serilog.Formatting.Compact;

namespace idinvidal.Server.Hosting;

/// <summary>日誌、金鑰保存、壓縮與安全標頭。</summary>
public static class Infrastructure
{
    public static void AddInfrastructure(this WebApplicationBuilder builder)
    {
        var storage = new AppStorage(builder.Configuration, builder.Environment);
        builder.Services.AddSingleton(storage);

        builder.Services.AddSerilog((_, logger) =>
        {
            logger.ReadFrom.Configuration(builder.Configuration).Enrich.FromLogContext().WriteTo.Console();
            if (builder.Configuration.GetValue("Logs:ToFile", true))
            {
                // 每行一筆 JSON，每天一個檔案，保留 31 天
                logger.WriteTo.File(new CompactJsonFormatter(), Path.Combine(storage.Logs, "idinvidal-.json"),
                    rollingInterval: RollingInterval.Day, retainedFileCountLimit: 31, shared: true);
            }
        }, preserveStaticLogger: true);

        // 固定保存金鑰，否則網站重啟後登入狀態會失效
        var protection = builder.Services.AddDataProtection()
            .SetApplicationName("idinvidal")
            .PersistKeysToFileSystem(new DirectoryInfo(storage.Keys));
        if (OperatingSystem.IsWindows())
        {
            protection.ProtectKeysWithDpapi(protectToLocalMachine: true);
        }

        // 圖片與 PDF 本身已壓縮，不在預設的格式清單內
        builder.Services.AddResponseCompression(options =>
        {
            options.EnableForHttps = true;
            options.MimeTypes = [.. ResponseCompressionDefaults.MimeTypes, "image/svg+xml"];
        });
        builder.Services.Configure<BrotliCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
        builder.Services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Optimal);
    }

    /// <summary>
    /// 壓縮公開網站的文字內容。後台不壓縮：頁面含有防偽權杖，
    /// 在 HTTPS 下與使用者輸入一起壓縮時，可能從大小推測出內容（BREACH）。
    /// </summary>
    public static void UsePublicCompression(this WebApplication app) => app.UseWhen(
        context => !context.Request.Path.StartsWithSegments("/admin"),
        branch => branch.UseResponseCompression());

    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers.ContentSecurityPolicy = "base-uri 'self'; object-src 'none'; frame-ancestors 'none'";
        return next(context);
    });
}
