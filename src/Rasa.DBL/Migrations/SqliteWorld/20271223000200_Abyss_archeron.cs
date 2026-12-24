using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000200_Abyss_archeron")]
    public class Abyss_archeron : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssArcheronV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssArcheronV1.Down(migrationBuilder);
        }
    }
}
