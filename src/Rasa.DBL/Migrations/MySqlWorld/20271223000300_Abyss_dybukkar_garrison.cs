using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.MySqlWorld
{
    [DbContext(typeof(MySqlWorldContext))]
    [Migration("20271223000300_Abyss_dybukkar_garrison")]
    public class Abyss_dybukkar_garrison : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssGarrisonV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssGarrisonV1.Down(migrationBuilder);
        }
    }
}
