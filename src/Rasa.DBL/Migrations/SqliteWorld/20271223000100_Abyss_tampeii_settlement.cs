using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000100_Abyss_tampeii_settlement")]
    public class Abyss_tampeii_settlement : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            AbyssSettlementV1.Up(migrationBuilder);
            AbyssPerimeterV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssPerimeterV1.Down(migrationBuilder);
            AbyssSettlementV1.Down(migrationBuilder);
        }
    }
}
