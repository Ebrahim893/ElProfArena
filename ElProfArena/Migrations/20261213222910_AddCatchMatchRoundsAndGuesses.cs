using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddCatchMatchRoundsAndGuesses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CatchMatchRounds",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    RoundNumber = table.Column<int>(type: "int", nullable: false),
                    CatchPlayerId = table.Column<int>(type: "int", nullable: false),
                    StartedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false),
                    EndedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: true),
                    WinnerUserId = table.Column<string>(type: "nvarchar(max)", nullable: true),
                    EndReason = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatchMatchRounds", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatchMatchRounds_CatchPlayers_CatchPlayerId",
                        column: x => x.CatchPlayerId,
                        principalTable: "CatchPlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CatchMatchRounds_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "CatchMatchGuesses",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CatchMatchRoundId = table.Column<int>(type: "int", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    GuessedCatchPlayerId = table.Column<int>(type: "int", nullable: true),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatchMatchGuesses", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatchMatchGuesses_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_CatchMatchGuesses_CatchMatchRounds_CatchMatchRoundId",
                        column: x => x.CatchMatchRoundId,
                        principalTable: "CatchMatchRounds",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_CatchMatchGuesses_CatchPlayers_GuessedCatchPlayerId",
                        column: x => x.GuessedCatchPlayerId,
                        principalTable: "CatchPlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchGuesses_CatchMatchRoundId",
                table: "CatchMatchGuesses",
                column: "CatchMatchRoundId");

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchGuesses_GuessedCatchPlayerId",
                table: "CatchMatchGuesses",
                column: "GuessedCatchPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchGuesses_UserId",
                table: "CatchMatchGuesses",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchRounds_CatchPlayerId",
                table: "CatchMatchRounds",
                column: "CatchPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_CatchMatchRounds_MatchId",
                table: "CatchMatchRounds",
                column: "MatchId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatchMatchGuesses");

            migrationBuilder.DropTable(
                name: "CatchMatchRounds");
        }
    }
}
