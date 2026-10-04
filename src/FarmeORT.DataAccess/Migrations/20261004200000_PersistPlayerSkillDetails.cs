using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace FarmeORT.DataAccess.Migrations
{
    public partial class PersistPlayerSkillDetails : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Los valores originales nunca se guardaron: no inventar datos para declaraciones existentes.
            migrationBuilder.Sql("IF EXISTS (SELECT 1 FROM [PlayerSkills]) THROW 50000, 'PlayerSkills requires explicit recovery of Level and DeclarationDate before migration.', 1;");

            migrationBuilder.AddColumn<int>(
                name: "Level",
                table: "PlayerSkills",
                type: "int",
                nullable: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "DeclarationDate",
                table: "PlayerSkills",
                type: "date",
                nullable: false);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(name: "Level", table: "PlayerSkills");
            migrationBuilder.DropColumn(name: "DeclarationDate", table: "PlayerSkills");
        }
    }
}
