using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddScreenshotsAndVideo : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectDocument_Kind",
                table: "ProjectDocument");

            migrationBuilder.AddColumn<string>(
                name: "Description",
                table: "ProjectDocument",
                type: "nvarchar(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "VideoUrl",
                table: "Project",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectDocument_Kind",
                table: "ProjectDocument",
                sql: "[Kind] IN (1, 2, 3, 4, 5)");

            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Project AS
                SELECT p.Id, p.Slug, p.Title, p.Role, p.Summary, p.Problem, p.Solution, p.Result,
                       p.StartDate, p.EndDate, p.IsFeatured, p.RepoUrl, p.DemoUrl, p.VideoUrl,
                       e.Id AS ExperienceId, p.SortOrder
                FROM dbo.Project AS p
                LEFT JOIN dbo.Experience AS e ON e.Id = p.ExperienceId AND e.IsPublished = 1
                WHERE p.IsPublished = 1');

                EXEC (N'ALTER VIEW pub.ProjectDocument AS
                SELECT d.Id, d.ProjectId, d.Title, d.Description, d.Kind, d.FileName, d.StoredName, d.ContentType, d.SizeBytes, d.SortOrder
                FROM dbo.ProjectDocument AS d
                INNER JOIN dbo.Project AS p ON p.Id = d.ProjectId
                WHERE d.IsPublished = 1 AND p.IsPublished = 1');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Project AS
                SELECT p.Id, p.Slug, p.Title, p.Role, p.Summary, p.Problem, p.Solution, p.Result,
                       p.StartDate, p.EndDate, p.IsFeatured, p.RepoUrl, p.DemoUrl,
                       e.Id AS ExperienceId, p.SortOrder
                FROM dbo.Project AS p
                LEFT JOIN dbo.Experience AS e ON e.Id = p.ExperienceId AND e.IsPublished = 1
                WHERE p.IsPublished = 1');

                EXEC (N'ALTER VIEW pub.ProjectDocument AS
                SELECT d.Id, d.ProjectId, d.Title, d.Kind, d.FileName, d.StoredName, d.ContentType, d.SizeBytes, d.SortOrder
                FROM dbo.ProjectDocument AS d
                INNER JOIN dbo.Project AS p ON p.Id = d.ProjectId
                WHERE d.IsPublished = 1 AND p.IsPublished = 1');
                """);

            // 系統畫面改為「其他」，才符合原本的限制
            migrationBuilder.Sql("UPDATE dbo.ProjectDocument SET Kind = 4 WHERE Kind = 5;");

            migrationBuilder.DropCheckConstraint(
                name: "CK_ProjectDocument_Kind",
                table: "ProjectDocument");

            migrationBuilder.DropColumn(
                name: "Description",
                table: "ProjectDocument");

            migrationBuilder.DropColumn(
                name: "VideoUrl",
                table: "Project");

            migrationBuilder.AddCheckConstraint(
                name: "CK_ProjectDocument_Kind",
                table: "ProjectDocument",
                sql: "[Kind] IN (1, 2, 3, 4)");
        }
    }
}
