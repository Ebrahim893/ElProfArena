using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddTmPlayerIdToCatchPlayer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "TmPlayerId",
                table: "CatchPlayers",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.CreateIndex(
                name: "IX_CatchPlayers_TmPlayerId",
                table: "CatchPlayers",
                column: "TmPlayerId",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CatchPlayers_TmPlayerId",
                table: "CatchPlayers");

            migrationBuilder.DropColumn(
                name: "TmPlayerId",
                table: "CatchPlayers");
        }
    }
}
