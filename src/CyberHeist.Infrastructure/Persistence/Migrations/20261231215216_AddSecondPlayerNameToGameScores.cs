using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CyberHeist.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddSecondPlayerNameToGameScores : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SecondPlayerName",
                table: "GameScores",
                type: "TEXT",
                maxLength: 50,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SecondPlayerName",
                table: "GameScores");
        }
    }
}
