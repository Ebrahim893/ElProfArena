using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ElProfArena.Migrations
{
    /// <inheritdoc />
    public partial class AddMatchRoutePrefixToGameDefinition : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "MatchRoutePrefix",
                table: "GameDefinitions",
                type: "nvarchar(max)",
                nullable: false,
                defaultValue: "");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "MatchRoutePrefix",
                table: "GameDefinitions");
        }
    }
}
