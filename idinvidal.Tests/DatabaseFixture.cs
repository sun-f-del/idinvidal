using idinvidal.Server.Data;
using idinvidal.Server.Data.Entities;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace idinvidal.Tests;

/// <summary>
/// 建立獨立的暫時資料庫並套用 Migration，測試結束後刪除，不會碰到開發資料庫。
/// 伺服器預設為 localhost，可用環境變數 IDINVIDAL_TEST_SQLSERVER 指定。
/// 預設用 Windows 整合驗證；若同時設定 IDINVIDAL_TEST_SQLSERVER_USER／_PASSWORD
/// （例如 CI 用 Linux 容器跑 SQL Server，沒有整合驗證可用），改用帳號密碼登入。
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    /// <summary>所有不應公開的欄位與資料都含有此字串。</summary>
    public const string Secret = "不可公開";

    private const string Reader = "test_reader";

    public string ConnectionString { get; } = BuildConnectionString();

    private static string BuildConnectionString()
    {
        var user = Environment.GetEnvironmentVariable("IDINVIDAL_TEST_SQLSERVER_USER");
        var password = Environment.GetEnvironmentVariable("IDINVIDAL_TEST_SQLSERVER_PASSWORD");
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = Environment.GetEnvironmentVariable("IDINVIDAL_TEST_SQLSERVER") ?? "localhost",
            InitialCatalog = $"idinvidal_test_{Guid.NewGuid():N}",
            TrustServerCertificate = true,
            Pooling = false,
        };
        if (user is not null && password is not null)
        {
            builder.UserID = user;
            builder.Password = password;
        }
        else
        {
            builder.IntegratedSecurity = true;
        }
        return builder.ConnectionString;
    }

    public AppDbContext CreateContext() =>
        new(new DbContextOptionsBuilder<AppDbContext>().UseSqlServer(ConnectionString).Options);

    /// <summary>開啟只具備 public_reader 權限的連線。</summary>
    public async Task<SqlConnection> OpenReaderConnectionAsync()
    {
        var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = new SqlCommand($"EXECUTE AS USER = '{Reader}'", connection);
        await command.ExecuteNonQueryAsync();
        return connection;
    }

    public async Task InitializeAsync()
    {
        await using var db = CreateContext();
        await db.Database.MigrateAsync();
        await db.Database.ExecuteSqlRawAsync(
            $"CREATE USER {Reader} WITHOUT LOGIN; ALTER ROLE public_reader ADD MEMBER {Reader};");
        Seed(db);
        await db.SaveChangesAsync();
    }

    public async Task DisposeAsync()
    {
        await using var db = CreateContext();
        await db.Database.EnsureDeletedAsync();
    }

    private static void Seed(AppDbContext db)
    {
        db.Add(new Profile
        {
            Id = Profile.SingletonId, FullName = "王小明", Headline = "定位", Summary = "摘要",
            Email = Secret, Phone = Secret,
        });

        var openExperience = NewExperience("公開經歷", published: true);
        var hiddenExperience = NewExperience(Secret, published: false);

        var openProject = NewProject("open", "公開專案", published: true);
        openProject.Experience = openExperience;
        var orphanProject = NewProject("orphan", "所屬經歷未公開", published: true);
        orphanProject.Experience = hiddenExperience;
        var hiddenProject = NewProject("hidden", Secret, published: false);

        var openCategory = new SkillCategory { Name = "後端" };
        var hiddenCategory = new SkillCategory { Name = Secret };
        var openSkill = NewSkill("C#", openCategory, published: true);
        var hiddenSkill = NewSkill(Secret, hiddenCategory, published: false);

        db.AddRange(openProject, orphanProject, hiddenProject, openSkill, hiddenSkill);
        db.AddRange(
            new ProjectSkill { Project = openProject, Skill = openSkill, EvidenceNote = "公開證據" },
            new ProjectSkill { Project = openProject, Skill = hiddenSkill, EvidenceNote = Secret },
            new ProjectSkill { Project = hiddenProject, Skill = openSkill, EvidenceNote = Secret });
        // 只有「公開專案的公開項目」可以被看到
        db.AddRange(NewEvidence(openProject, "公開", published: true));
        db.AddRange(NewEvidence(openProject, Secret, published: false));
        db.AddRange(NewEvidence(hiddenProject, Secret, published: true));
        db.AddRange(NewQualifications("公開", published: true));
        db.AddRange(NewQualifications(Secret, published: false));
        db.AddRange(
            NewHighlight("有公開佐證", openProject, published: true),
            NewHighlight("佐證未公開", hiddenProject, published: true),
            NewHighlight(Secret, null, published: false));

        var jobLink = new JobLink { Slug = "demo", Label = Secret };
        db.AddRange(jobLink, new JobLinkProject { JobLink = jobLink, Project = openProject, SortOrder = 0 });

        db.Add(new QualityCheck
        {
            Category = QualityCheckCategory.UnitTest, Status = QualityCheckStatus.Pass,
            Summary = "測試", RanOn = new DateOnly(2024, 1, 1),
        });
    }

    private static IEnumerable<object> NewEvidence(Project project, string text, bool published) =>
    [
        NewDocument(project, text).With(published),
        new ImprovementRecord
        {
            Project = project, Title = text, Problem = text, Cause = text, Action = text, Verification = text,
            RecordedDate = new DateOnly(2024, 1, 1),
        }.With(published),
    ];

    private static ProjectDocument NewDocument(Project project, string text)
    {
        var document = new ProjectDocument { Project = project, Title = text, Kind = DocumentKind.Diagram };
        document.AttachFile(text, "x.png", "image/png", 0);
        return document;
    }

    private static IEnumerable<object> NewQualifications(string prefix, bool published) =>
    [
        new Education { School = prefix + "學校", Major = prefix, StartDate = new DateOnly(2015, 9, 1) }.With(published),
        new Certification { Name = prefix + "證照", Issuer = prefix, IssuedDate = new DateOnly(2022, 5, 1) }.With(published),
        new LanguageSkill { Name = prefix + "語言", Level = prefix }.With(published),
    ];

    private static Experience NewExperience(string text, bool published)
    {
        var experience = new Experience
        {
            CompanyName = Secret, DisplayName = text, JobTitle = text, Summary = text, StartDate = new DateOnly(2020, 1, 1),
        };
        experience.ReplaceAchievements([text]);
        return experience.With(published);
    }

    private static Project NewProject(string slug, string text, bool published) => new Project
    {
        Slug = slug, Title = text, ClientName = Secret, Role = text, Summary = text, Problem = text,
        Solution = text, Result = text, StartDate = new DateOnly(2021, 1, 1),
    }.With(published);

    private static Skill NewSkill(string name, SkillCategory category, bool published) =>
        new Skill { Name = name, Category = category, Level = SkillLevel.Expert }.With(published);

    private static ProfileHighlight NewHighlight(string title, Project? project, bool published) =>
        new ProfileHighlight { Type = HighlightType.Strength, Title = title, Description = title, Project = project }.With(published);
}

internal static class PublishableEntityExtensions
{
    public static T With<T>(this T entity, bool published) where T : PublishableEntity
    {
        if (published)
        {
            entity.Publish();
        }
        return entity;
    }
}
