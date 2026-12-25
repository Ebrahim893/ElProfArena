using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddBingoGameTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "BingoPlayers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    TmPlayerId = table.Column<int>(type: "int", nullable: false),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BingoPlayers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "BingoPlayersClub",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BingoPlayerId = table.Column<int>(type: "int", nullable: false),
                    ClubId = table.Column<int>(type: "int", nullable: false),
                    ClubName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClubLogo = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BingoPlayersClub", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BingoPlayersClub_BingoPlayers_BingoPlayerId",
                        column: x => x.BingoPlayerId,
                        principalTable: "BingoPlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "BingoPlayersTrophies",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    BingoPlayerId = table.Column<int>(type: "int", nullable: false),
                    TrophyName = table.Column<string>(type: "nvarchar(450)", nullable: false),
                    TitlesCount = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_BingoPlayersTrophies", x => x.Id);
                    table.ForeignKey(
                        name: "FK_BingoPlayersTrophies_BingoPlayers_BingoPlayerId",
                        column: x => x.BingoPlayerId,
                        principalTable: "BingoPlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_BingoPlayers_TmPlayerId",
                table: "BingoPlayers",
                column: "TmPlayerId",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BingoPlayersClub_BingoPlayerId_ClubId",
                table: "BingoPlayersClub",
                columns: new[] { "BingoPlayerId", "ClubId" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BingoPlayersClub_ClubId",
                table: "BingoPlayersClub",
                column: "ClubId");

            migrationBuilder.CreateIndex(
                name: "IX_BingoPlayersTrophies_BingoPlayerId_TrophyName",
                table: "BingoPlayersTrophies",
                columns: new[] { "BingoPlayerId", "TrophyName" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_BingoPlayersTrophies_TrophyName",
                table: "BingoPlayersTrophies",
                column: "TrophyName");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "BingoPlayersClub");

            migrationBuilder.DropTable(
                name: "BingoPlayersTrophies");

            migrationBuilder.DropTable(
                name: "BingoPlayers");
        }
    }
}
