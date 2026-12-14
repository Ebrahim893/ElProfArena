using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddUniqueRoundIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CatchMatchRounds_MatchId",
                table: "CatchMatchRounds");

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchRounds_MatchId_RoundNumber",
                table: "CatchMatchRounds",
                columns: new[] { "MatchId", "RoundNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CatchMatchRounds_MatchId_RoundNumber",
                table: "CatchMatchRounds");

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchRounds_MatchId",
                table: "CatchMatchRounds",
                column: "MatchId");
        }
    }
}
