using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271214000100_Abyss_tantalus_and_styx")]
    public class Abyss_tantalus_and_styx : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssCrossingNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssMantaHuntsV1.Up(migrationBuilder);
            AbyssCrossingGuardV1.Up(migrationBuilder);
            AbyssStyxAndStonesV1.Up(migrationBuilder);
            AbyssFaultyWiringV1.Up(migrationBuilder);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssFaultyWiringV1.Down(migrationBuilder);
            AbyssStyxAndStonesV1.Down(migrationBuilder);
            AbyssCrossingGuardV1.Down(migrationBuilder);
            AbyssMantaHuntsV1.Down(migrationBuilder);
            foreach (var sql in AbyssCrossingNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
