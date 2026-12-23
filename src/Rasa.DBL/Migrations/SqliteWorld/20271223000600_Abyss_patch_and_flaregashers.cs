using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000600_Abyss_patch_and_flaregashers")]
    public class Abyss_patch_and_flaregashers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssFlaregasherV1.Up(migrationBuilder);
            AbyssPatchV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssPatchV1.Down(migrationBuilder);
            AbyssFlaregasherV1.Down(migrationBuilder);
        }
    }
}
