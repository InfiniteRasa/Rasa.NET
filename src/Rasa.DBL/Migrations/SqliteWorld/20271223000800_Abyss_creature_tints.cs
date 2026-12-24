using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000800_Abyss_creature_tints")]
    public class Abyss_creature_tints : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssCreatureTintsV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssCreatureTintsV1.Down(migrationBuilder);
        }
    }
}
