using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271224000100_Abyss_targetable_couplings")]
    public class Abyss_targetable_couplings : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssTargetableCouplingsV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssTargetableCouplingsV1.Down(migrationBuilder);
        }
    }
}
