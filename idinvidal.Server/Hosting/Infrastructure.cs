using idinvidal.Server.Files;
using Microsoft.AspNetCore.DataProtection;
using Serilog;
using Serilog.Formatting.Compact;

namespace idinvidal.Server.Hosting;

/// <summary>日誌、金鑰保存與安全標頭。</summary>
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
    }

    public static void UseSecurityHeaders(this WebApplication app) => app.Use((context, next) =>
    {
        var headers = context.Response.Headers;
        headers.XContentTypeOptions = "nosniff";
        headers["Referrer-Policy"] = "strict-origin-when-cross-origin";
        headers.ContentSecurityPolicy = "base-uri 'self'; object-src 'none'; frame-ancestors 'none'";
        return next(context);
    });
}
