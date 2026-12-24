using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223001300_Abyss_launch_confirmation")]
    public class Abyss_launch_confirmation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssLaunchConfirmationV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssLaunchConfirmationV1.Down(migrationBuilder);
        }
    }
}
