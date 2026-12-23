using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Ashen;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271214000000_Share_ligo_officers")]
    public class Share_ligo_officers : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) => AshenFacilityHandoff.Share(migrationBuilder, true);
        protected override void Down(MigrationBuilder migrationBuilder) => AshenFacilityHandoff.Share(migrationBuilder, false);
    }
}
