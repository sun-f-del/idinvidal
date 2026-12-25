using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace idinvidal.Server.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddContentDraft : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "ContentDraft",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    EntityType = table.Column<string>(type: "varchar(50)", unicode: false, maxLength: 50, nullable: false),
                    EntityId = table.Column<int>(type: "int", nullable: true),
                    BaseRowVersion = table.Column<byte[]>(type: "binary(8)", nullable: true),
                    Content = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    CreatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "datetime2(0)", precision: 0, nullable: false),
                    RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_ContentDraft", x => x.Id);
                    table.CheckConstraint("CK_ContentDraft_BaseRowVersion", "([EntityId] IS NULL AND [BaseRowVersion] IS NULL) OR ([EntityId] IS NOT NULL AND [BaseRowVersion] IS NOT NULL)");
                    table.CheckConstraint("CK_ContentDraft_Content", "ISJSON([Content]) = 1");
                });

            migrationBuilder.CreateIndex(
                name: "IX_ContentDraft_EntityType_EntityId",
                table: "ContentDraft",
                columns: new[] { "EntityType", "EntityId" },
                unique: true,
                filter: "[EntityId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "ContentDraft");
        }
    }
}
