using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223001000_Abyss_warhead_launcher")]
    public class Abyss_warhead_launcher : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssWarheadLauncherV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssWarheadLauncherV1.Down(migrationBuilder);
        }
    }
}
