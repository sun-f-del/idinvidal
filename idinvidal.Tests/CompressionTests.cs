using System.IO.Compression;
using System.Net;
using System.Text;

namespace idinvidal.Tests;

/// <summary>不需要資料庫。</summary>
public class CompressionTests
{
    private static readonly string Text = string.Concat(Enumerable.Repeat("內容 content ", 500));

    [Theory]
    [InlineData("/", "br")]
    [InlineData("/main-ABCDEFGH.js", "br")]
    [InlineData("/main-ABCDEFGH.js", "gzip")]
    [InlineData("/icon.svg", "br")]
    [InlineData("/robots.txt", "br")]
    public async Task Public_text_is_compressed(string url, string encoding)
    {
        await using var factory = CreateFactory();
        var response = await GetAsync(factory, url, encoding);

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal([encoding], response.Content.Headers.ContentEncoding);
        Assert.Contains("Accept-Encoding", response.Headers.Vary);
        if (url != "/robots.txt")
        {
            var body = await response.Content.ReadAsByteArrayAsync();
            Assert.True(body.Length < Encoding.UTF8.GetByteCount(Text) / 2);
            await using var source = new MemoryStream(body);
            await using Stream unpacked = encoding == "br"
                ? new BrotliStream(source, CompressionMode.Decompress)
                : new GZipStream(source, CompressionMode.Decompress);
            Assert.Equal(Text, await new StreamReader(unpacked).ReadToEndAsync());
        }
    }

    [Theory]
    [InlineData("/photo.webp", "image/webp")] // 已是壓縮格式
    [InlineData("/admin/account/login", "text/html")] // 含有防偽權杖
    public async Task Images_and_admin_pages_are_not_compressed(string url, string contentType)
    {
        await using var factory = CreateFactory();
        var response = await GetAsync(factory, url, "br");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(contentType, response.Content.Headers.ContentType?.MediaType);
        Assert.Empty(response.Content.Headers.ContentEncoding);
    }

    private static async Task<HttpResponseMessage> GetAsync(IdinvidalServerFactory factory, string url, string encoding)
    {
        var client = factory.CreateClient(new() { BaseAddress = new("https://localhost") });
        client.DefaultRequestHeaders.Add("Accept-Encoding", encoding);
        return await client.GetAsync(url);
    }

    private static IdinvidalServerFactory CreateFactory()
    {
        var factory = new IdinvidalServerFactory("Production");
        Directory.CreateDirectory(factory.ClientPath);
        foreach (var name in new[] { "index.html", "main-ABCDEFGH.js", "icon.svg", "photo.webp" })
        {
            File.WriteAllText(Path.Combine(factory.ClientPath, name), Text);
        }
        return factory;
    }
}
