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
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        var connection = connectionString ?? "Server=invalid.test;Database=none;Connect Timeout=1";
        builder.UseEnvironment(environment);
        builder.UseSetting("ConnectionStrings:DefaultConnection", connection);
        builder.UseSetting("ConnectionStrings:PublicConnection", connection);
        builder.UseSetting("Site:BaseUrl", "https://example.test");
        if (configureServices is not null)
        {
            builder.ConfigureTestServices(configureServices);
        }
    }
}
