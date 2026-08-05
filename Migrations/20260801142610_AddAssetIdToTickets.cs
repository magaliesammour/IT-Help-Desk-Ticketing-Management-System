using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ItHelpDesk.Migrations
{
    /// <inheritdoc />
    public partial class AddAssetIdToTickets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "AssetId",
                table: "Tickets",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AssetId",
                table: "Tickets");
        }
    }
}
