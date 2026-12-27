using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileStory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Story",
                table: "Profile",
                type: "nvarchar(2000)",
                maxLength: 2000,
                nullable: true);

            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Profile AS
                SELECT FullName, Headline, Summary, Story, Location, GitHubUrl, LinkedInUrl
                FROM dbo.Profile');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Profile AS
                SELECT FullName, Headline, Summary, Location, GitHubUrl, LinkedInUrl
                FROM dbo.Profile');
                """);

            migrationBuilder.DropColumn(
                name: "Story",
                table: "Profile");
        }
    }
}
