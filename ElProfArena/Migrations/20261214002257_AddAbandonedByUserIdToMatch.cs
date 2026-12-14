using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddAbandonedByUserIdToMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "AbandonedByUserId",
                table: "Matches",
                type: "nvarchar(max)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "AbandonedByUserId",
                table: "Matches");
        }
    }
}
