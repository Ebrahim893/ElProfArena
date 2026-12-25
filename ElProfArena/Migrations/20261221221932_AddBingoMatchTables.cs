using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddBingoMatchTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BingoMatchAnswers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    UserId = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    ColIndex = table.Column<int>(type: "int", nullable: false),
                    RowIndex = table.Column<int>(type: "int", nullable: false),
                    GuessedBingoPlayerId = table.Column<int>(type: "int", nullable: true),
                    IsCorrect = table.Column<bool>(type: "bit", nullable: false),
                    CreatedAtUtc = table.Column<DateTime>(type: "datetime2", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BingoMatchAnswers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BingoMatchAnswers_AspNetUsers_UserId",
                        column: x => x.UserId,
                        principalTable: "AspNetUsers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BingoMatchAnswers_BingoPlayers_GuessedBingoPlayerId",
                        column: x => x.GuessedBingoPlayerId,
                        principalTable: "BingoPlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_BingoMatchAnswers_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BingoMatchCells",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    ColIndex = table.Column<int>(type: "int", nullable: false),
                    RowIndex = table.Column<int>(type: "int", nullable: false),
                    ValidPlayerIdsCsv = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BingoMatchCells", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BingoMatchCells_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BingoMatchHeaders",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    MatchId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                    Side = table.Column<int>(type: "int", nullable: false),
                    Index = table.Column<int>(type: "int", nullable: false),
                    CriterionType = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    DisplayName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    LogoUrl = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BingoMatchHeaders", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BingoMatchHeaders_Matches_MatchId",
                        column: x => x.MatchId,
                        principalTable: "Matches",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BingoMatchAnswers_GuessedBingoPlayerId",
                table: "BingoMatchAnswers",
                column: "GuessedBingoPlayerId");

            migrationBuilder.CreateIndex(
                name: "IX_BingoMatchAnswers_MatchId_UserId_ColIndex_RowIndex",
                table: "BingoMatchAnswers",
                columns: new[] { "MatchId", "UserId", "ColIndex", "RowIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BingoMatchAnswers_UserId",
                table: "BingoMatchAnswers",
                column: "UserId");

            migrationBuilder.CreateIndex(
                name: "IX_BingoMatchCells_MatchId_ColIndex_RowIndex",
                table: "BingoMatchCells",
                columns: new[] { "MatchId", "ColIndex", "RowIndex" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BingoMatchHeaders_MatchId_Side_Index",
                table: "BingoMatchHeaders",
                columns: new[] { "MatchId", "Side", "Index" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BingoMatchAnswers");

            migrationBuilder.DropTable(
                name: "BingoMatchCells");

            migrationBuilder.DropTable(
                name: "BingoMatchHeaders");
        }
    }
}
