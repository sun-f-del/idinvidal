using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace idinvidal.Tests;

public class PublicApiTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Theory]
    [InlineData("/api/profile")]
    [InlineData("/api/experiences")]
    [InlineData("/api/skills")]
    [InlineData("/api/projects")]
    [InlineData("/api/qualifications")]
    [InlineData("/api/projects/open")]
    [InlineData("/api/projects/orphan")]
    public async Task Public_endpoints_never_return_secrets(string url)
    {
        await using var factory = CreateFactory();

        // 反序列化後再檢查，避免中文在 JSON 中被跳脫而漏判
        var body = await factory.CreateClient().GetFromJsonAsync<JsonElement>(url);
        var values = Strings(body).ToList();

        Assert.NotEmpty(values);
        Assert.DoesNotContain(values, v => v.Contains(DatabaseFixture.Secret));
    }

    [Theory]
    [InlineData("hidden")] // 存在但未公開，回應必須與不存在相同
    [InlineData("missing")]
    public async Task Unpublished_or_missing_project_returns_not_found(string slug)
    {
        await using var factory = CreateFactory();

        var response = await factory.CreateClient().GetAsync($"/api/projects/{slug}");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }

    [Fact]
    public async Task Sitemap_lists_only_published_projects()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();

        var sitemap = await client.GetStringAsync("/sitemap.xml");
        Assert.Contains("<loc>https://example.test/projects/open</loc>", sitemap);
        Assert.DoesNotContain("hidden", sitemap);
        Assert.Contains("Sitemap: https://example.test/sitemap.xml", await client.GetStringAsync("/robots.txt"));
    }

    [Fact]
    public async Task Related_items_are_included()
    {
        await using var factory = CreateFactory();
        var client = factory.CreateClient();

        var experience = Assert.Single((await client.GetFromJsonAsync<JsonElement>("/api/experiences")).EnumerateArray());
        Assert.Equal("公開經歷", experience.GetProperty("companyName").GetString());
        Assert.Equal(1, experience.GetProperty("achievements").GetArrayLength());
        Assert.Equal("open", experience.GetProperty("projects")[0].GetProperty("slug").GetString());

        var category = Assert.Single((await client.GetFromJsonAsync<JsonElement>("/api/skills")).EnumerateArray());
        var skill = Assert.Single(category.GetProperty("skills").EnumerateArray());
        Assert.Equal("Expert", skill.GetProperty("level").GetString());
        Assert.Equal("open", Assert.Single(skill.GetProperty("evidence").EnumerateArray()).GetProperty("projectSlug").GetString());

        var project = await client.GetFromJsonAsync<JsonElement>("/api/projects/open");
        Assert.Equal("C#", Assert.Single(project.GetProperty("skills").EnumerateArray()).GetProperty("name").GetString());
    }

    private IdinvidalServerFactory CreateFactory() => new("Production", fixture.ConnectionString);

    private static IEnumerable<string> Strings(JsonElement element) => element.ValueKind switch
    {
        JsonValueKind.Object => element.EnumerateObject().SelectMany(p => Strings(p.Value)),
        JsonValueKind.Array => element.EnumerateArray().SelectMany(Strings),
        JsonValueKind.String => [element.GetString()!],
        _ => [],
    };
}
