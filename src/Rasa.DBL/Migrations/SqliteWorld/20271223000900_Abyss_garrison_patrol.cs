using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000900_Abyss_garrison_patrol")]
    public class Abyss_garrison_patrol : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssGarrisonPatrolV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssGarrisonPatrolV1.Down(migrationBuilder);
        }
    }
}
