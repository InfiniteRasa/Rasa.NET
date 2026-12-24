using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223001400_Abyss_spent_chambers")]
    public class Abyss_spent_chambers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssChamberWrecksV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssChamberWrecksV1.Down(migrationBuilder);
        }
    }
}
