using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223001100_Abyss_instance_passages")]
    public class Abyss_instance_passages : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssLocalPadIdsV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssLocalPadIdsV1.Down(migrationBuilder);
        }
    }
}
