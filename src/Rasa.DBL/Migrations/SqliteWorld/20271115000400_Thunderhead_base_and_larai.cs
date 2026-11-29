using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 4, Thunderhead Base and Larai: Junior Officer Tonnes at Brimstone Cavern's mouth, Handyman Hank at the
    /// Brimstone water treatment facility, the Brimstone and Vashtar Pass Lashers, Esoobac and the set's pools new
    /// (ThunderheadBaseNpcsV1), with Tonnes' Cleaning Crew (1570, ThunderheadCleaningCrewV1), Hank's Warped Waypoint (1571,
    /// ThunderheadWarpedWaypointV1), Captain Jacobs' Supply Pass (1883, ThunderheadSupplyPassV1), Field Sgt. Eiserloh's Tough
    /// Translating (1882, ThunderheadToughTranslatingV1) and Enforcer Bonree's Atta Boy (1573, ThunderheadAttaBoyV1). Data only,
    /// plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_base_and_larai : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadBaseNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadCleaningCrewV1.Up(migrationBuilder);
            ThunderheadWarpedWaypointV1.Up(migrationBuilder);
            ThunderheadSupplyPassV1.Up(migrationBuilder);
            ThunderheadToughTranslatingV1.Up(migrationBuilder);
            ThunderheadAttaBoyV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadAttaBoyV1.Down(migrationBuilder);
            ThunderheadToughTranslatingV1.Down(migrationBuilder);
            ThunderheadSupplyPassV1.Down(migrationBuilder);
            ThunderheadWarpedWaypointV1.Down(migrationBuilder);
            ThunderheadCleaningCrewV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadBaseNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
