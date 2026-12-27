using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddNotesAndJobLinks : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ExperienceNote",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    RecordedDate = table.Column<DateOnly>(type: "date", nullable: false),
                    Title = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    Content = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: false),
                    Tags = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                    ProjectId = table.Column<int>(type: "int", nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ExperienceNote", x => x.Id);
                    table.ForeignKey(
                        name: "FK_ExperienceNote_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                });

            migrationBuilder.CreateTable(
                name: "JobLink",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Slug = table.Column<string>(type: "varchar(100)", unicode: false, maxLength: 100, nullable: false),
                    Label = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                    HeadlineOverride = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobLink", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "JobLinkProject",
                columns: table => new
                {
                    JobLinkId = table.Column<int>(type: "int", nullable: false),
                    ProjectId = table.Column<int>(type: "int", nullable: false),
                    SortOrder = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_JobLinkProject", x => new { x.JobLinkId, x.ProjectId });
                    table.ForeignKey(
                        name: "FK_JobLinkProject_JobLink_JobLinkId",
                        column: x => x.JobLinkId,
                        principalTable: "JobLink",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_JobLinkProject_Project_ProjectId",
                        column: x => x.ProjectId,
                        principalTable: "Project",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_ExperienceNote_ProjectId",
                table: "ExperienceNote",
                column: "ProjectId");

            migrationBuilder.CreateIndex(
                name: "IX_JobLink_Slug",
                table: "JobLink",
                column: "Slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_JobLinkProject_ProjectId",
                table: "JobLinkProject",
                column: "ProjectId");

            // ExperienceNote 只給自己看，不建立對應的 pub view
            migrationBuilder.Sql("""
                EXEC (N'CREATE VIEW pub.JobLink AS
                SELECT Id, Slug, HeadlineOverride
                FROM dbo.JobLink');

                EXEC (N'CREATE VIEW pub.JobLinkProject AS
                SELECT jlp.JobLinkId, p.Slug AS ProjectSlug, jlp.SortOrder
                FROM dbo.JobLinkProject AS jlp
                INNER JOIN dbo.Project AS p ON p.Id = jlp.ProjectId
                WHERE p.IsPublished = 1');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW pub.JobLinkProject, pub.JobLink;");

            migrationBuilder.DropTable(
                name: "ExperienceNote");

            migrationBuilder.DropTable(
                name: "JobLinkProject");

            migrationBuilder.DropTable(
                name: "JobLink");
        }
    }
}
