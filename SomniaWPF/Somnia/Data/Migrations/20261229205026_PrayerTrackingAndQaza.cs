using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SomniaWPF.Somnia.Data.Migrations
{
    /// <inheritdoc />
    public partial class PrayerTrackingAndQaza : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "PrayerExtraLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    ExtraKind = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerExtraLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PrayerLogs",
                columns: table => new
                {
                    Id = table.Column<int>(type: "INTEGER", nullable: false)
                        .Annotation("Sqlite:Autoincrement", true),
                    Date = table.Column<DateOnly>(type: "TEXT", nullable: false),
                    PrayerSlot = table.Column<int>(type: "INTEGER", nullable: false),
                    Status = table.Column<int>(type: "INTEGER", nullable: false),
                    SunnahCompleted = table.Column<bool>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerLogs", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "PrayerQazaBalances",
                columns: table => new
                {
                    PrayerSlot = table.Column<int>(type: "INTEGER", nullable: false),
                    RemainingCount = table.Column<int>(type: "INTEGER", nullable: false),
                    CompletedCount = table.Column<int>(type: "INTEGER", nullable: false),
                    UpdatedAt = table.Column<DateTime>(type: "TEXT", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_PrayerQazaBalances", x => x.PrayerSlot);
                });

            migrationBuilder.CreateIndex(
                name: "IX_PrayerExtraLogs_Date",
                table: "PrayerExtraLogs",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_PrayerExtraLogs_Date_ExtraKind",
                table: "PrayerExtraLogs",
                columns: new[] { "Date", "ExtraKind" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_PrayerLogs_Date",
                table: "PrayerLogs",
                column: "Date");

            migrationBuilder.CreateIndex(
                name: "IX_PrayerLogs_Date_PrayerSlot",
                table: "PrayerLogs",
                columns: new[] { "Date", "PrayerSlot" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "PrayerExtraLogs");

            migrationBuilder.DropTable(
                name: "PrayerLogs");

            migrationBuilder.DropTable(
                name: "PrayerQazaBalances");
        }
    }
}
