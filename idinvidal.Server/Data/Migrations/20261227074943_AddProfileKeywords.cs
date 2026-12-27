using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddProfileKeywords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Keywords",
                table: "Profile",
                type: "nvarchar(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Profile AS
                SELECT FullName, Headline, Summary, Story, Keywords, Location, GitHubUrl, LinkedInUrl
                FROM dbo.Profile');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                EXEC (N'ALTER VIEW pub.Profile AS
                SELECT FullName, Headline, Summary, Story, Location, GitHubUrl, LinkedInUrl
                FROM dbo.Profile');
                """);

            migrationBuilder.DropColumn(
                name: "Keywords",
                table: "Profile");
        }
    }
}
