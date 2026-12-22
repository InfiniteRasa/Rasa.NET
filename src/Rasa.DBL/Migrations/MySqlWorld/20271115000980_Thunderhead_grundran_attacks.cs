using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Thunderhead;

namespace Rasa.Migrations.MySqlWorld
{
    [DbContext(typeof(MySqlWorldContext))]
    [Migration("20271115000980_Thunderhead_grundran_attacks")]
    public class Thunderhead_grundran_attacks : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(ThunderheadViddiaNpcsV1.AddGrundranAttacks);

        protected override void Down(MigrationBuilder migrationBuilder) =>
            migrationBuilder.Sql(ThunderheadViddiaNpcsV1.RemoveGrundranAttacks);
    }
}
