using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;

namespace Rasa.Migrations.SqliteWorld
{
    // On the December Indra Caverns navmesh a 14.9 m draw can put the Command Center
    // guards within aggro range of both the console and Kretas' teleporter.
    // Spawn the group around its center. Even an 8 m circle can select the entire adjoining polygon.
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271110002210_Ashen_indra_command_center")]
    public class Ashen_indra_command_center : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("UPDATE spawnpool SET radius = 0 WHERE id = 531095 AND map_context_id = 2055 AND ABS(radius - 14.9) < 0.0001;");

        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql("UPDATE spawnpool SET radius = 14.9 WHERE id = 531095 AND map_context_id = 2055 AND radius = 0;");
    }
}
