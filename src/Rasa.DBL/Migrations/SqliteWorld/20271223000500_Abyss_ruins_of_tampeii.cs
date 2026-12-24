using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000500_Abyss_ruins_of_tampeii")]
    public class Abyss_ruins_of_tampeii : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssTampeiiV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssTampeiiV1.Down(migrationBuilder);
        }
    }
}
