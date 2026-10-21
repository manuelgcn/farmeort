using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmeORT.DataAccess.Migrations
{
    /// <inheritdoc />
    public partial class AddEloRules : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "EloRules",
                columns: table => new
                {
                    Id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("SqlServer:Identity", "1, 1"),
                    Name = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                    KFactor = table.Column<int>(type: "int", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_EloRules", x => x.Id);
                });

            migrationBuilder.InsertData(
                table: "EloRules",
                columns: new[] { "Id", "KFactor", "Name" },
                values: new object[] { 1, 32, "Estándar" });

            migrationBuilder.CreateIndex(
                name: "IX_EloRules_Name",
                table: "EloRules",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "EloRules");
        }
    }
}
