using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 7, Quasso Station (squad instance 2105): Headquarters' radio chain after Bug Em: the Juggernauts,
    /// Bane Stasis Room 04's pool and Lt. Brown (ThunderheadQuassoChainNpcsV1), with Explosive Reinforcements (1411,
    /// ThunderheadExplosiveReinforcementsV1), Stopping the Unstoppable (1412, ThunderheadStoppingTheUnstoppableV1), Barracks
    /// Sweep (1413, ThunderheadBarracksSweepV1) and Missing Troops (1414, ThunderheadMissingTroopsV1). Data only, plain SQL
    /// (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_quasso_chain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadQuassoChainNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadExplosiveReinforcementsV1.Up(migrationBuilder);
            ThunderheadStoppingTheUnstoppableV1.Up(migrationBuilder);
            ThunderheadBarracksSweepV1.Up(migrationBuilder);
            ThunderheadMissingTroopsV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadMissingTroopsV1.Down(migrationBuilder);
            ThunderheadBarracksSweepV1.Down(migrationBuilder);
            ThunderheadStoppingTheUnstoppableV1.Down(migrationBuilder);
            ThunderheadExplosiveReinforcementsV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadQuassoChainNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
