using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <summary>
    /// 建立 pub schema 的公開 View，以及只能讀取該 schema 的 public_reader 角色。
    /// View 不使用 SELECT *，新增欄位時必須明確決定是否公開。
    /// </summary>
    public partial class AddPublicViews : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema("pub");

            // 不公開 Email、Phone
            CreateView(migrationBuilder, """
                CREATE VIEW pub.Profile AS
                SELECT FullName, Headline, Summary, Location, GitHubUrl, LinkedInUrl
                FROM dbo.Profile
                """);

            CreateView(migrationBuilder, """
                CREATE VIEW pub.ProfileHighlight AS
                SELECT h.Id, h.Type, h.Title, h.Description,
                       p.Slug AS ProjectSlug, p.Title AS ProjectTitle, h.SortOrder
                FROM dbo.ProfileHighlight AS h
                LEFT JOIN dbo.Project AS p ON p.Id = h.ProjectId AND p.IsPublished = 1
                WHERE h.IsPublished = 1
                """);

            // 不公開 CompanyName
            CreateView(migrationBuilder, """
                CREATE VIEW pub.Experience AS
                SELECT Id, DisplayName, JobTitle, StartDate, EndDate, Summary, SortOrder
                FROM dbo.Experience
                WHERE IsPublished = 1
                """);

            CreateView(migrationBuilder, """
                CREATE VIEW pub.ExperienceAchievement AS
                SELECT a.Id, a.ExperienceId, a.Description, a.SortOrder
                FROM dbo.ExperienceAchievement AS a
                INNER JOIN dbo.Experience AS e ON e.Id = a.ExperienceId
                WHERE e.IsPublished = 1
                """);

            // 不公開 ClientName；所屬經歷未公開時 ExperienceId 為 NULL
            CreateView(migrationBuilder, """
                CREATE VIEW pub.Project AS
                SELECT p.Id, p.Slug, p.Title, p.Role, p.Summary, p.Problem, p.Solution, p.Result,
                       p.StartDate, p.EndDate, p.IsFeatured, p.RepoUrl, p.DemoUrl,
                       e.Id AS ExperienceId, p.SortOrder
                FROM dbo.Project AS p
                LEFT JOIN dbo.Experience AS e ON e.Id = p.ExperienceId AND e.IsPublished = 1
                WHERE p.IsPublished = 1
                """);

            CreateView(migrationBuilder, """
                CREATE VIEW pub.Skill AS
                SELECT s.Id, s.Name, c.Name AS CategoryName, c.SortOrder AS CategorySortOrder,
                       s.Level, s.StartedYear, s.SortOrder
                FROM dbo.Skill AS s
                INNER JOIN dbo.SkillCategory AS c ON c.Id = s.CategoryId
                WHERE s.IsPublished = 1
                """);

            CreateView(migrationBuilder, """
                CREATE VIEW pub.ProjectSkill AS
                SELECT ps.ProjectId, ps.SkillId, ps.EvidenceNote
                FROM dbo.ProjectSkill AS ps
                INNER JOIN dbo.Project AS p ON p.Id = ps.ProjectId
                INNER JOIN dbo.Skill AS s ON s.Id = ps.SkillId
                WHERE p.IsPublished = 1 AND s.IsPublished = 1
                """);

            migrationBuilder.Sql("""
                CREATE ROLE public_reader;
                GRANT SELECT ON SCHEMA::pub TO public_reader;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP VIEW pub.ProjectSkill, pub.Skill, pub.Project, pub.ExperienceAchievement,
                          pub.Experience, pub.ProfileHighlight, pub.Profile;

                DECLARE @sql nvarchar(max) = N'';
                SELECT @sql += N'ALTER ROLE public_reader DROP MEMBER ' + QUOTENAME(USER_NAME(member_principal_id)) + N';'
                FROM sys.database_role_members
                WHERE role_principal_id = DATABASE_PRINCIPAL_ID(N'public_reader');
                EXEC (@sql);
                """);
            migrationBuilder.DropSchema("pub");
            migrationBuilder.Sql("DROP ROLE public_reader;");
        }

        // CREATE VIEW 必須是批次的第一個陳述式，包在 EXEC 內才能用於 idempotent 腳本
        private static void CreateView(MigrationBuilder migrationBuilder, string sql) =>
            migrationBuilder.Sql($"EXEC (N'{sql.Replace("'", "''")}');");
    }
}
