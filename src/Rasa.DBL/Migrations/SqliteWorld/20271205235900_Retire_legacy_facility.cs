using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Ashen;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271205235900_Retire_legacy_facility")]
    public class Retire_legacy_facility : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) => AshenFacilityHandoff.Retire(migrationBuilder, true);
        protected override void Down(MigrationBuilder migrationBuilder) => AshenFacilityHandoff.Retire(migrationBuilder, false);
    }
}
