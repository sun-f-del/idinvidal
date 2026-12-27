using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddQualityCheck : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "QualityCheck",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Category = table.Column<byte>(type: "tinyint", nullable: false),
                    Status = table.Column<byte>(type: "tinyint", nullable: false),
                    Summary = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                    DetailUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                    RanOn = table.Column<DateOnly>(type: "date", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_QualityCheck", x => x.Id);
                });

            migrationBuilder.Sql("""
                EXEC (N'CREATE VIEW pub.QualityCheck AS
                SELECT Id, Category, Status, Summary, DetailUrl, RanOn
                FROM dbo.QualityCheck');
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP VIEW pub.QualityCheck;");

            migrationBuilder.DropTable(
                name: "QualityCheck");
        }
    }
}
