using Microsoft.Extensions.DependencyInjection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;

namespace idinvidal.Tests;

/// <summary>在記憶體中啟動網站。未指定連線字串時指向不存在的主機，確保不會碰到真實資料庫。</summary>
public sealed class IdinvidalServerFactory(
    string environment,
    string? connectionString = null,
    Action<IServiceCollection>? configureServices = null) : WebApplicationFactory<Program>
{
    /// <summary>每個測試各自的資料目錄，結束後刪除。</summary>
    private readonly string _root = Directory.CreateTempSubdirectory("idinvidal-test-").FullName;

    /// <summary>前台檔案目錄。預設為空，等同未部署前台。</summary>
    public string ClientPath => Path.Combine(_root, "client");

    public string[] UploadedFiles()
    {
        var uploads = Path.Combine(_root, "storage", "uploads");
        return Directory.Exists(uploads) ? Directory.GetFiles(uploads) : [];
    }

    public override async ValueTask DisposeAsync()
    {
        await base.DisposeAsync();
        Directory.Delete(_root, recursive: true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = connectionString ?? "Server=invalid.test;Database=none;Connect Timeout=1";
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:DefaultConnection", connection);
        builder.UseSetting("ConnectionStrings:PublicConnection", connection);
        builder.UseSetting("Storage:Path", Path.Combine(_root, "storage"));
        builder.UseSetting("Client:Path", ClientPath);
        builder.UseSetting("Logs:ToFile", "false");
        builder.UseSetting("Site:BaseUrl", "https://example.test");
        if (configureServices is not null)
        {
            builder.ConfigureTestServices(configureServices);
        }
    }
}
