using idinvidal.Server.Areas.Admin.Models;
using idinvidal.Server.Areas.Admin.Services;
using idinvidal.Server.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace idinvidal.Tests;

/// <summary>不經過網頁直接使用服務，例如匯入或排程，也要套用相同規則。</summary>
public class ContentServiceTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly IdinvidalServerFactory _factory = new("Production", fixture.ConnectionString);

    public Task InitializeAsync() => Task.CompletedTask;

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Unverified_improvement_is_not_saved_as_public()
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var form = new ImprovementForm
        {
            ProjectId = await db.Projects.Where(x => x.Slug == "open").Select(x => x.Id).SingleAsync(), Title = "未驗證",
            RecordedDate = new DateOnly(2024, 1, 1), Problem = "a", Cause = "a", Action = "a", IsPublished = true,
        };

        var result = await scope.ServiceProvider.GetRequiredService<ImprovementService>().CreateAsync(form);

        Assert.Equal(nameof(ImprovementForm.Verification), Assert.Single(result.Errors).Field);
        Assert.False(await db.ImprovementRecords.AnyAsync(x => x.Title == "未驗證"));
    }

    [Fact]
    public async Task Leaks_need_confirmation_and_duplicates_point_to_the_field()
    {
        Assert.True((await CreateSkillAsync("重複技能", false)).Succeeded);
        Assert.Equal(nameof(SkillForm.Name), Assert.Single((await CreateSkillAsync("重複技能", false)).Errors).Field);

        // 測試資料的公司與客戶名稱
        var leak = await CreateSkillAsync(DatabaseFixture.Secret + "技能", false);
        Assert.True(leak.NeedsConfirm);
        Assert.False(leak.Succeeded);
        Assert.True((await CreateSkillAsync(DatabaseFixture.Secret + "技能", true)).Succeeded);
    }

    private async Task<SaveResult> CreateSkillAsync(string name, bool confirmed)
    {
        await using var scope = _factory.Services.CreateAsyncScope();
        var categoryId = await scope.ServiceProvider.GetRequiredService<AppDbContext>().SkillCategories.Select(x => x.Id).FirstAsync();
        return await scope.ServiceProvider.GetRequiredService<SkillService>().CreateAsync(
            new SkillForm { Name = name, CategoryId = categoryId, IsPublished = true, ConfirmPublish = confirmed });
    }
}
