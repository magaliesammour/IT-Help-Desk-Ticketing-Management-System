using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ItHelpDesk.Migrations
{
    /// <inheritdoc />
    public partial class AddSlaBreachTracking : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "SlaBreachNotifiedAt",
                table: "Tickets",
                type: "datetime(6)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SlaBreachNotifiedAt",
                table: "Tickets");
        }
    }
}
