using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddCatchThePlayerTables : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "CatchPlayers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ImageUrl = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatchPlayers", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "CatchPlayerTransfers",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    CatchPlayerId = table.Column<int>(type: "int", nullable: false),
                    Order = table.Column<int>(type: "int", nullable: false),
                    Season = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClubFromName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClubFromLogo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClubToName = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    ClubToLogo = table.Column<string>(type: "nvarchar(max)", nullable: false),
                    Fee = table.Column<string>(type: "nvarchar(max)", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_CatchPlayerTransfers", x => x.Id);
                    table.ForeignKey(
                        name: "FK_CatchPlayerTransfers_CatchPlayers_CatchPlayerId",
                        column: x => x.CatchPlayerId,
                        principalTable: "CatchPlayers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_CatchPlayerTransfers_CatchPlayerId",
                table: "CatchPlayerTransfers",
                column: "CatchPlayerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "CatchPlayerTransfers");

            migrationBuilder.DropTable(
                name: "CatchPlayers");
        }
    }
}
