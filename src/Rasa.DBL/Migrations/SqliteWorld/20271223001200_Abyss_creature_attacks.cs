using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223001200_Abyss_creature_attacks")]
    public class Abyss_creature_attacks : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssAttackAnimationsV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssAttackAnimationsV1.Down(migrationBuilder);
        }
    }
}
