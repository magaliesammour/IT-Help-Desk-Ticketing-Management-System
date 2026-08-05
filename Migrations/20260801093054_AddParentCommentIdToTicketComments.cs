using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ItHelpDesk.Migrations
{
    /// <inheritdoc />
    public partial class AddParentCommentIdToTicketComments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "ParentCommentId",
                table: "TicketComments",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "ParentCommentId",
                table: "TicketComments");
        }
    }
}
