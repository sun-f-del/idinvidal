using System.Net;
using idinvidal.Server.Auditing;
using idinvidal.Server.Data.Entities;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

public class AuditLogTests(DatabaseFixture fixture) : IClassFixture<DatabaseFixture>, IAsyncLifetime
{
    private readonly IdinvidalServerFactory _factory = new("Production", fixture.ConnectionString);
    private AdminClient _admin = null!;

    public async Task InitializeAsync()
    {
        await AdminClient.CreateAdminAsync(_factory);
        _admin = new AdminClient(_factory);
        await _admin.SignInWithNewMfaAsync();
    }

    public async Task DisposeAsync() => await _factory.DisposeAsync();

    [Fact]
    public async Task Every_content_field_is_registered()
    {
        await using var db = fixture.CreateContext();
        var entities = db.Model.GetEntityTypes().Where(x => typeof(EntityBase).IsAssignableFrom(x.ClrType)).ToList();
        var missing = entities.Select(x => x.ClrType)
            .Except(AuditCatalog.Types.Keys).Except([typeof(ExperienceAchievement), typeof(ContentDraft)]).ToList();
        Assert.Empty(missing);

        foreach (var entity in entities.Where(x => AuditCatalog.Types.ContainsKey(x.ClrType) && x.ClrType != typeof(ContactMessage)))
        {
            var fields = AuditCatalog.Types[entity.ClrType].Fields;
            var expected = entity.GetProperties().Select(x => x.Name).Except(AuditCatalog.IgnoredFields);
            Assert.Equal(expected.Order(),
                fields.Select(x => x.Name)
                    .Except([AuditCatalog.AchievementsField, AuditCatalog.SkillsField, AuditCatalog.JobLinkProjectsField])
                    .Order());

            // 外部鍵必須以名稱記錄
            foreach (var key in entity.GetForeignKeys())
            {
                Assert.Equal(key.PrincipalEntityType.ClrType, fields.Single(x => x.Name == key.Properties[0].Name).Reference);
            }
        }
    }

    [Fact]
    public async Task Experience_history_shows_who_changed_what_including_achievements()
    {
        var fields = new Dictionary<string, string>
        {
            ["CompanyName"] = "稽核公司", ["DisplayName"] = "公開", ["JobTitle"] = "工程師", ["Summary"] = "內容",
            ["StartDate"] = "2024-01-01", ["SortOrder"] = "0", ["Achievements"] = "第一\n第二",
        };
        await _admin.PostAsync("/admin/experiences/create", fields);
        await using var db = fixture.CreateContext();
        var id = await db.Experiences.Where(x => x.CompanyName == "稽核公司").Select(x => x.Id).SingleAsync();

        var created = Assert.Single(await LogsAsync("Experience", id));
        Assert.Equal((AuditAction.Created, AdminClient.Email, "稽核公司"), (created.Action, created.Actor, created.Title));
        Assert.Contains(new AuditChange("Achievements", null, "第一\n第二"), AuditChange.Parse(created.Changes));
        Assert.Contains(new AuditChange("IsPublished", null, "否"), AuditChange.Parse(created.Changes));

        // 沒有改內容時不留紀錄
        var url = $"/admin/experiences/edit/{id}";
        await SaveAsync(url, fields);
        Assert.Single(await LogsAsync("Experience", id));

        fields["Achievements"] = "第二";
        fields["JobTitle"] = "資深工程師";
        await SaveAsync(url, fields);
        Assert.Equal(
            [new("JobTitle", "工程師", "資深工程師"), new("Achievements", "第一\n第二", "第二")],
            AuditChange.Parse((await LogsAsync("Experience", id))[0].Changes));

        await _admin.PostAsync($"/admin/experiences/setpublished/{id}", new() { ["isPublished"] = "true" }, "/admin/experiences");
        Assert.Equal([new("IsPublished", "否", "是")], AuditChange.Parse((await LogsAsync("Experience", id))[0].Changes));

        await _admin.PostAsync($"/admin/experiences/delete/{id}", [], "/admin/experiences");
        var deleted = (await LogsAsync("Experience", id))[0];
        Assert.Equal(AuditAction.Deleted, deleted.Action);
        Assert.Contains(new AuditChange("Achievements", "第二", null), AuditChange.Parse(deleted.Changes));

        // 編輯頁連結的單筆歷程
        var html = await _admin.GetHtmlAsync($"/admin/auditlogs?Type=Experience&EntityId={id}");
        Assert.Contains("共 4 筆", html);
        Assert.Contains("資深工程師", html);
    }

    [Fact]
    public async Task Related_items_are_recorded_by_name()
    {
        await using var db = fixture.CreateContext();
        var project = await db.Projects.Include(x => x.ProjectSkills).SingleAsync(x => x.Slug == "hidden");
        project.ExperienceId = await db.Experiences.Where(x => x.DisplayName == "公開經歷").Select(x => x.Id).SingleAsync();
        project.SetSkills([]);
        await db.SaveChangesAsync();

        var changes = AuditChange.Parse((await LogsAsync("Project", project.Id))[0].Changes);
        Assert.Contains(new AuditChange("ExperienceId", null, $"{DatabaseFixture.Secret}｜公開經歷"), changes);
        Assert.Contains(new AuditChange("ProjectSkills", $"C#：{DatabaseFixture.Secret}", null), changes);
    }

    [Fact]
    public async Task Rejected_change_leaves_no_record()
    {
        await using var db = fixture.CreateContext();
        var category = await db.SkillCategories.SingleAsync(x => x.Name == "後端");
        var before = (await LogsAsync("SkillCategory", category.Id)).Count;
        await _admin.PostAsync($"/admin/skillcategories/delete/{category.Id}", [], "/admin/skillcategories");
        Assert.Equal(before, (await LogsAsync("SkillCategory", category.Id)).Count);
    }

    [Fact]
    public async Task Change_is_cancelled_when_the_record_cannot_be_written()
    {
        await using var db = fixture.CreateContext();
        await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.AuditLog ADD CONSTRAINT CK_Test CHECK (Title <> N'寫入失敗')");
        try
        {
            db.Add(new SkillCategory { Name = "寫入失敗" });
            await Assert.ThrowsAnyAsync<Exception>(() => db.SaveChangesAsync());
            await using var check = fixture.CreateContext();
            Assert.False(await check.SkillCategories.AnyAsync(x => x.Name == "寫入失敗"));
        }
        finally
        {
            await db.Database.ExecuteSqlRawAsync("ALTER TABLE dbo.AuditLog DROP CONSTRAINT CK_Test");
        }
    }

    [Fact]
    public async Task Deleting_a_message_is_recorded_without_visitor_data()
    {
        await using var db = fixture.CreateContext();
        var message = new ContactMessage { Name = "訪客甲", Email = "visitor@example.test", Message = "私人內容", MailStatus = MailStatus.Sent };
        db.Add(message);
        await db.SaveChangesAsync();
        Assert.Empty(await LogsAsync("ContactMessage", message.Id));

        await _admin.PostAsync($"/admin/messages/delete/{message.Id}", [], $"/admin/messages/detail/{message.Id}");
        Assert.False(await db.ContactMessages.AnyAsync(x => x.Id == message.Id));
        var log = Assert.Single(await LogsAsync("ContactMessage", message.Id));
        Assert.Equal(($"編號 {message.Id}", "[]", AdminClient.Email), (log.Title, log.Changes, log.Actor));
    }

    [Fact]
    public async Task Records_can_be_filtered_and_paged()
    {
        await using var db = fixture.CreateContext();
        db.AddRange(Enumerable.Range(1, 51).Select(i => new SkillCategory { Name = $"分頁{i:00}" }));
        await db.SaveChangesAsync();
        var today = DateTime.Now.ToString("yyyy-MM-dd");
        var yesterday = DateTime.Now.AddDays(-1).ToString("yyyy-MM-dd");
        var query = $"/admin/auditlogs?Type=SkillCategory&Do=Created&Keyword=分頁&From={yesterday}&To={today}";

        var html = await _admin.GetHtmlAsync(query);
        Assert.Contains("共 51 筆", html);
        Assert.Contains("分頁51", html);
        Assert.DoesNotContain("分頁01", html);
        Assert.Contains("系統", html);
        Assert.Contains("分頁01", await _admin.GetHtmlAsync(query + "&Page=2"));

        Assert.Contains("共 0 筆", await _admin.GetHtmlAsync($"/admin/auditlogs?Keyword=分頁&To={yesterday}"));
        Assert.Contains("共 0 筆", await _admin.GetHtmlAsync("/admin/auditlogs?Keyword=分頁&Do=Deleted"));

        var visitor = await new AdminClient(_factory).Http.GetAsync("/admin/auditlogs");
        Assert.Equal(HttpStatusCode.Redirect, visitor.StatusCode);
    }

    private async Task SaveAsync(string url, Dictionary<string, string> fields)
    {
        fields["RowVersion"] = AdminClient.HiddenValue(await _admin.GetHtmlAsync(url), "RowVersion");
        Assert.Equal(HttpStatusCode.Redirect, (await _admin.PostAsync(url, fields)).StatusCode);
    }

    /// <summary>由新到舊。</summary>
    private async Task<List<AuditLog>> LogsAsync(string type, int id)
    {
        await using var db = fixture.CreateContext();
        return await db.AuditLogs.Where(x => x.EntityType == type && x.EntityId == id).OrderByDescending(x => x.Id).ToListAsync();
    }
}
