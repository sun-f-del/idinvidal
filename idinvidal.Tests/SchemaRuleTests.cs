using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

public class SchemaRuleTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    [Fact]
    public async Task Migrations_match_the_model()
    {
        await using var db = fixture.CreateContext();
        Assert.False(db.Database.HasPendingModelChanges());
    }

    [Theory]
    [InlineData("INSERT dbo.Profile (Id, FullName, Headline, Summary, CreatedAt, UpdatedAt) VALUES (2, N'a', N'a', N'a', SYSUTCDATETIME(), SYSUTCDATETIME())", "CK_Profile_Singleton")]
    [InlineData("UPDATE dbo.Experience SET EndDate = '2000-01-01'", "CK_Experience_Dates")]
    [InlineData("UPDATE dbo.Project SET EndDate = '2000-01-01'", "CK_Project_Dates")]
    [InlineData("UPDATE dbo.Skill SET Level = 9", "CK_Skill_Level")]
    [InlineData("UPDATE dbo.ProfileHighlight SET Type = 9", "CK_ProfileHighlight_Type")]
    [InlineData("DELETE dbo.Skill", "FK_ProjectSkill_Skill_SkillId")]
    [InlineData("DELETE dbo.Experience", "FK_Project_Experience_ExperienceId")]
    public async Task Database_rejects_invalid_changes(string sql, string constraint)
    {
        await using var db = fixture.CreateContext();
        var exception = await Assert.ThrowsAsync<Microsoft.Data.SqlClient.SqlException>(() => db.Database.ExecuteSqlRawAsync(sql));
        Assert.Contains(constraint, exception.Message);
    }

    [Fact]
    public async Task Concurrent_update_is_rejected()
    {
        await using var first = fixture.CreateContext();
        await using var second = fixture.CreateContext();
        var a = await first.Set<Profile>().SingleAsync();
        var b = await second.Set<Profile>().SingleAsync();

        a.Headline = "先存檔";
        await first.SaveChangesAsync();
        b.Headline = "後存檔";

        await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveChangesAsync());
    }

    [Fact]
    public async Task New_items_are_unpublished_and_timestamped_in_utc()
    {
        await using var db = fixture.CreateContext();
        var category = new SkillCategory { Name = "測試分類" };
        var skill = new Skill { Name = "測試技能", Level = SkillLevel.Basic, Category = category };
        db.Add(skill);
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.Skills.SingleAsync(s => s.Id == skill.Id);
        Assert.False(saved.IsPublished);
        Assert.Equal(DateTimeKind.Utc, saved.CreatedAt.Kind);
        Assert.InRange(saved.CreatedAt, DateTime.UtcNow.AddMinutes(-1), DateTime.UtcNow.AddMinutes(1));
    }
}
