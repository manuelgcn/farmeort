using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmeORT.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddAcceptedRegistrationUniqueIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Registrations_TournamentId_PlayerId",
                table: "Registrations",
                columns: new[] { "TournamentId", "PlayerId" },
                unique: true,
                filter: "[Status] = 'Accepted' AND [TournamentId] IS NOT NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Registrations_TournamentId_PlayerId",
                table: "Registrations");
        }
    }
}