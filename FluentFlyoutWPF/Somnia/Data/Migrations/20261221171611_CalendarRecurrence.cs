using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FluentFlyoutWPF.Somnia.Data.Migrations
{
    /// <inheritdoc />
    public partial class CalendarRecurrence : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "EndDate",
                table: "CalendarEvents",
                type: "TEXT",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "Frequency",
                table: "CalendarEvents",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "Interval",
                table: "CalendarEvents",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);

            migrationBuilder.AddColumn<int>(
                name: "WeekdaysMask",
                table: "CalendarEvents",
                type: "INTEGER",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "EndDate",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Frequency",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "Interval",
                table: "CalendarEvents");

            migrationBuilder.DropColumn(
                name: "WeekdaysMask",
                table: "CalendarEvents");
        }
    }
}
