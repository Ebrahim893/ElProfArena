using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddGameDefinitionIdToMatch : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "GameDefinitionId",
                table: "Matches",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Matches_GameDefinitionId",
                table: "Matches",
                column: "GameDefinitionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Matches_GameDefinitions_GameDefinitionId",
                table: "Matches",
                column: "GameDefinitionId",
                principalTable: "GameDefinitions",
                principalColumn: "Id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Matches_GameDefinitions_GameDefinitionId",
                table: "Matches");

            migrationBuilder.DropIndex(
                name: "IX_Matches_GameDefinitionId",
                table: "Matches");

            migrationBuilder.DropColumn(
                name: "GameDefinitionId",
                table: "Matches");
        }
    }
}
