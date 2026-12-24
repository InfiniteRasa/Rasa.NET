using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271224000200_Abyss_recharger_geometry")]
    public class Abyss_recharger_geometry : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssRechargerGeometryV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssRechargerGeometryV1.Down(migrationBuilder);
        }
    }
}
