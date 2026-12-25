using System.Net;
using System.Net.Http.Json;
using System.Text.Json;

namespace idinvidal.Tests;

public class SkeletonTests
{
    [Fact]
    public async Task Status_api_returns_ok()
    {
        await using var factory = new IdinvidalServerFactory("Production");

        var body = await factory.CreateClient().GetFromJsonAsync<JsonElement>("/api/status");

        Assert.Equal("ok", body.GetProperty("status").GetString());
    }

    [Fact]
    public async Task Unknown_api_returns_problem_details_json()
    {
        await using var factory = new IdinvidalServerFactory("Production");

        var response = await factory.CreateClient().GetAsync("/api/not-exist");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
    }
}
