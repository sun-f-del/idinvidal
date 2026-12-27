using idinvidal.Server.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

/// <summary>確認公開用帳號讀不到任何未公開的資料。</summary>
public class PublicDataLeakTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>
{
    private const int PermissionDenied = 229;

    [Fact]
    public async Task Reader_cannot_select_any_base_table()
    {
        List<string> tables = [.. await GetObjectNamesAsync("dbo", "U"), .. await GetObjectNamesAsync("auth", "U")];
        Assert.Contains("[dbo].[Profile]", tables);
        Assert.Contains("[auth].[User]", tables);

        await using var reader = await fixture.OpenReaderConnectionAsync();
        foreach (var table in tables)
        {
            var exception = await Assert.ThrowsAsync<SqlException>(() => ReadAllAsync(reader, $"SELECT * FROM {table}"));
            Assert.Equal(PermissionDenied, exception.Number);
        }
    }

    [Fact]
    public async Task Reader_cannot_modify_data_through_views()
    {
        await using var reader = await fixture.OpenReaderConnectionAsync();
        foreach (var sql in new[] { "UPDATE pub.Profile SET Headline = N'x'", "DELETE FROM pub.Experience" })
        {
            await using var command = new SqlCommand(sql, reader);
            var exception = await Assert.ThrowsAsync<SqlException>(() => command.ExecuteNonQueryAsync());
            Assert.Equal(PermissionDenied, exception.Number);
        }
    }

    [Fact]
    public async Task Public_views_return_data_without_any_secret()
    {
        var views = await GetObjectNamesAsync("pub", "V");
        Assert.Equal(15, views.Count);

        await using var reader = await fixture.OpenReaderConnectionAsync();
        foreach (var view in views)
        {
            var values = await ReadAllAsync(reader, $"SELECT * FROM {view}");
            Assert.NotEmpty(values);
            Assert.DoesNotContain(values, v => v.Contains(DatabaseFixture.Secret));
        }
    }

    [Fact]
    public async Task Public_context_hides_links_to_unpublished_items()
    {
        await using var connection = await fixture.OpenReaderConnectionAsync();
        await using var db = new PublicDbContext(
            new DbContextOptionsBuilder<PublicDbContext>().UseSqlServer(connection).Options);

        // 逐一查詢，確認每個模型都與 View 的欄位相符
        Assert.Single(await db.Profiles.ToListAsync());
        Assert.Single(await db.Experiences.ToListAsync());
        Assert.Single(await db.ExperienceAchievements.ToListAsync());
        Assert.Equal("後端", Assert.Single(await db.Skills.ToListAsync()).CategoryName);
        Assert.Equal("公開證據", Assert.Single(await db.ProjectSkills.ToListAsync()).EvidenceNote);

        Assert.Single(await db.Educations.ToListAsync());
        Assert.Single(await db.Certifications.ToListAsync());
        Assert.Single(await db.LanguageSkills.ToListAsync());

        Assert.Single(await db.ProjectDocuments.ToListAsync());
        Assert.Single(await db.ImprovementRecords.ToListAsync());
        Assert.Single(await db.QualityChecks.ToListAsync());

        var projects = await db.Projects.ToDictionaryAsync(p => p.Slug);
        Assert.Equal(2, projects.Count);
        Assert.NotNull(projects["open"].ExperienceId);
        Assert.Null(projects["orphan"].ExperienceId);

        var highlights = await db.ProfileHighlights.ToDictionaryAsync(h => h.Title);
        Assert.Equal(2, highlights.Count);
        Assert.Equal("open", highlights["有公開佐證"].ProjectSlug);
        Assert.Null(highlights["佐證未公開"].ProjectSlug);
        Assert.Null(highlights["佐證未公開"].ProjectTitle);
    }

    private async Task<List<string>> GetObjectNamesAsync(string schema, string type)
    {
        await using var db = fixture.CreateContext();
        return await db.Database.SqlQuery<string>(
            $"SELECT QUOTENAME(SCHEMA_NAME(schema_id)) + '.' + QUOTENAME(name) AS Value FROM sys.objects WHERE SCHEMA_NAME(schema_id) = {schema} AND type = {type}")
            .ToListAsync();
    }

    private static async Task<List<string>> ReadAllAsync(SqlConnection connection, string sql)
    {
        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync();
        var values = new List<string>();
        while (await reader.ReadAsync())
        {
            for (var i = 0; i < reader.FieldCount; i++)
            {
                values.Add(reader.GetValue(i).ToString() ?? "");
            }
        }
        return values;
    }
}
