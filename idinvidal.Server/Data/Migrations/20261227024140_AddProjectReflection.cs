using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProjectReflection : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Reflection",
                table: "Project",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Project AS
                SELECT p.Id, p.Slug, p.Title, p.Role, p.Summary, p.Problem, p.Solution, p.Result, p.Reflection,
                       p.StartDate, p.EndDate, p.IsFeatured, p.RepoUrl, p.DemoUrl, p.VideoUrl,
                       e.Id AS ExperienceId, p.SortOrder
                FROM dbo.Project AS p
                LEFT JOIN dbo.Experience AS e ON e.Id = p.ExperienceId AND e.IsPublished = 1
                WHERE p.IsPublished = 1');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Project AS
                SELECT p.Id, p.Slug, p.Title, p.Role, p.Summary, p.Problem, p.Solution, p.Result,
                       p.StartDate, p.EndDate, p.IsFeatured, p.RepoUrl, p.DemoUrl, p.VideoUrl,
                       e.Id AS ExperienceId, p.SortOrder
                FROM dbo.Project AS p
                LEFT JOIN dbo.Experience AS e ON e.Id = p.ExperienceId AND e.IsPublished = 1
                WHERE p.IsPublished = 1');
                """);

            migrationBuilder.DropColumn(
                name: "Reflection",
                table: "Project");
        }
    }
}
