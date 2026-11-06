using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmeORT.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddTournamentEloRule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "EloRuleId",
                table: "Tournaments",
                type: "int",
                nullable: true);

            // Solo los torneos previos reciben Estándar; las altas nuevas deben elegir regla.
            migrationBuilder.Sql("EXEC(N'UPDATE [Tournaments] SET [EloRuleId] = 1;');");

            migrationBuilder.AlterColumn<int>(
                name: "EloRuleId",
                table: "Tournaments",
                type: "int",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "int",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Tournaments_EloRuleId",
                table: "Tournaments",
                column: "EloRuleId");

            migrationBuilder.AddForeignKey(
                name: "FK_Tournaments_EloRules_EloRuleId",
                table: "Tournaments",
                column: "EloRuleId",
                principalTable: "EloRules",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Tournaments_EloRules_EloRuleId",
                table: "Tournaments");

            migrationBuilder.DropIndex(
                name: "IX_Tournaments_EloRuleId",
                table: "Tournaments");

            migrationBuilder.DropColumn(
                name: "EloRuleId",
                table: "Tournaments");
        }
    }
}