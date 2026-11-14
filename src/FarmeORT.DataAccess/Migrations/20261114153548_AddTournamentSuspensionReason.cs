using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmeORT.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentSuspensionReason : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SuspensionReason",
                table: "Tournaments",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "SuspensionReason",
                table: "Tournaments");
        }
    }
}
