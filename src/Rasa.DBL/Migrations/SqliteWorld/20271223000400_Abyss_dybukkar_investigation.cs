using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000400_Abyss_dybukkar_investigation")]
    public class Abyss_dybukkar_investigation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssInvestigationV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssInvestigationV1.Down(migrationBuilder);
        }
    }
}
