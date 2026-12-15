using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class RenameGameDefinitionFlags : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Playable",
                table: "GameDefinitions",
                newName: "Visible");

            migrationBuilder.RenameColumn(
                name: "IsActive",
                table: "GameDefinitions",
                newName: "Locked");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "Visible",
                table: "GameDefinitions",
                newName: "Playable");

            migrationBuilder.RenameColumn(
                name: "Locked",
                table: "GameDefinitions",
                newName: "IsActive");
        }
    }
}
