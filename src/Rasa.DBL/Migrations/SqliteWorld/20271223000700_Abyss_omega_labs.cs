using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000700_Abyss_omega_labs")]
    public class Abyss_omega_labs : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssOmegaV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssOmegaV1.Down(migrationBuilder);
        }
    }
}
