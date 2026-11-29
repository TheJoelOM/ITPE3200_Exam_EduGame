using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EduGameMVC.Migrations
{
    /// <inheritdoc />
    public partial class AddAdventureBestRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AdventureBestRecords",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    AdventureId = table.Column<int>(type: "INTEGER", nullable: false),
                    PlayerKey = table.Column<string>(type: "TEXT", maxLength: 120, nullable: false),
                    HighestLevel = table.Column<int>(type: "INTEGER", nullable: false),
                    UpdatedAtUtc = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AdventureBestRecords", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AdventureBestRecords_Adventures_AdventureId",
                        column: x => x.AdventureId,
                        principalTable: "Adventures",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AdventureBestRecords_AdventureId_PlayerKey",
                table: "AdventureBestRecords",
                columns: new[] { "AdventureId", "PlayerKey" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AdventureBestRecords");
        }
    }
}
