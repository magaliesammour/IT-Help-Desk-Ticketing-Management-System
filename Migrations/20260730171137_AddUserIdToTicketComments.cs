using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ItHelpDesk.Migrations
{
    /// <inheritdoc />
    public partial class AddUserIdToTicketComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UserId",
                table: "TicketComments",
                type: "int",
                nullable: false,
                defaultValue: 0);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UserId",
                table: "TicketComments");
        }
    }
}
