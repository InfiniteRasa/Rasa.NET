using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Runtime;
using Rasa.Services.Preloader.Missions.Crucible;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    /// <summary>
    /// Ligo Thunderhead fix A, a delta on migration 20271115000000 (set 1, live; its data classes stay): the squad credit of
    /// Feeling Pressure (1564) and Showing Off (1565).
    ///
    /// Sourced: PlanetTR / PlayTR EU patch notes of 13 November 2007 (quoted in both missions' evidence 2): "Killing Bane should
    /// now properly credit entire group in 'Feeling Pressure'" and "Killing Juroaz should now properly credit entire group in
    /// 'Showing Off'" (0.5).
    ///
    /// Existing mechanic (no new one): a scene binding's Credit (MissionSceneDefinition.Credit) gives an objective the policy
    /// MissionCreditPolicy(NearbyParty, r) (MissionContentCatalog applies it with Mission.WithPolicies; GroupCreditService
    /// credits the killer and every member of the killer's squad on the map within r of the kill), as upstream's
    /// TargetsOfOpportunitySeed.Scene gives its kill objectives. Set 1 gave 1564 and 1565 no scene, so each gets the minimal
    /// one: no script, no actors, only the credit of its kill objective (objective 1, a CreatureKilled count, a shared
    /// progress rule: MissionProgressRule.IsShared).
    ///
    /// Reconstructed (ESTIMATE): the radius, TargetsOfOpportunitySeed.SquadRadius (200 m), upstream's squad radius for kills on
    /// the battlefields; the patch notes give none.
    ///
    /// Item 2 (to-fix row 2, real client 2026-11-15): 1564's Thrax pool 800003 at (795, 432.94, 420) stood on 1560's way from
    /// Thunderhead Base to E-104's door: the navmesh's walk (the way the tester went) passes 0.6 m from its spawn draws, and three
    /// Thrax Soldier Mark VI attacked at (795.9, 430.1, 409.7). It moves to (840, 444.35, 360) (ESTIMATE, probe of 2026-11-15:
    /// on the main navmesh with the ground 7 m round it and the client floor under it, open sky, 44 m from that navmesh walk and
    /// 45 m and more from 1560's corrected legs, 150 m and more from every other hostile pool, 75 m and more from the monitors and
    /// E-104's NPCs, walked to on the client floor from E-104's door and on to pool 800005). 1564's marker on it moves with it.
    ///
    /// Plain SQL; the inserts guarded on their keys (CrucibleSql.Guard), the UPDATEs on the rows' exact stored places (a second
    /// run changes nothing); Down deletes the two scene rows and puts the pool and its marker back where they hold fix A's place.
    /// </summary>
    public static class ThunderheadFixAV1
    {
        public static readonly uint[] MissionIds = { ThunderheadFeelingPressureV1.MissionId, ThunderheadShowingOffV1.MissionId };

        /// <summary>The kill objective of each (1564's Eliminate, 1565's Kill): objective 1.</summary>
        public const uint KillObjective = 1;

        public const float SquadRadius = TargetsOfOpportunitySeed.SquadRadius;

        /// <summary>The moved Thrax pool (item 2): its place in set 1 and now.</summary>
        public const uint MovedPool = 800003;
        public static readonly (double X, double Y, double Z) PoolBefore = (795, 432.94, 420), PoolNow = (840, 444.35, 360);

        /// <summary>1564's marker on the moved pool (objective 1, its first marker).</summary>
        public const uint PoolMarker = Rasa.Structures.MissionIndicator.UnnamedFrom + 1;

        /// <summary>The Thrax pools round E-104 as they stand after fix A (set 1's ThraxPools with 800003 moved).</summary>
        public static readonly (uint Pool, (double X, double Y, double Z) At)[] ThraxPools =
        {
            (MovedPool, PoolNow),
            ThunderheadSubstationNpcsV1.ThraxPools[1],
            ThunderheadSubstationNpcsV1.ThraxPools[2]
        };

        /// <summary>The scene of 1564 and 1565: the squad credit of the kill objective, nothing else.</summary>
        public static MissionSceneDefinition Scene() => new()
        {
            Credit = new Dictionary<uint, MissionCreditPolicy> { [KillObjective] = new(MissionCreditMode.NearbyParty, SquadRadius) }
        };

        public static void Up(MigrationBuilder migration)
        {
            foreach (var mission in MissionIds)
            {
                var scene = Scene();
                CrucibleSql.Insert(migration, "mission_scene_binding",
                    new[] { "mission_id", "content_revision", "script_key", "state_version", "bindings" },
                    new object[] { mission, ThunderheadMissionDataV1.Revision, scene.Script, scene.StateVersion,
                        JsonSerializer.Serialize(scene, MissionContentCodec.Options) });
            }
            Move(migration, PoolBefore, PoolNow);
        }

        /// <summary>Pool 800003 and 1564's marker on it from <paramref name="from"/> to <paramref name="to"/>, only where they stand at <paramref name="from"/>.</summary>
        private static void Move(MigrationBuilder migration, (double X, double Y, double Z) from, (double X, double Y, double Z) to)
        {
            string L(double value) => CrucibleSql.Literal(migration, value);
            migration.Sql($"UPDATE spawnpool SET pos_x = {L(to.X)}, pos_y = {L(to.Y)}, pos_z = {L(to.Z)} WHERE id = {MovedPool} " +
                          $"AND ABS(pos_x - {L(from.X)}) < 0.01 AND ABS(pos_y - {L(from.Y)}) < 0.01 AND ABS(pos_z - {L(from.Z)}) < 0.01;");
            migration.Sql($"UPDATE mission_indicator SET pos_x = {L(to.X)}, pos_y = {L(to.Y)}, pos_z = {L(to.Z)} " +
                          $"WHERE mission_id = {ThunderheadFeelingPressureV1.MissionId} AND content_revision = '{ThunderheadMissionDataV1.Revision}' " +
                          $"AND objective_id = {ThunderheadFeelingPressureV1.Eliminate} AND indicator_id = {PoolMarker} " +
                          $"AND ABS(pos_x - {L(from.X)}) < 0.01 AND ABS(pos_y - {L(from.Y)}) < 0.01 AND ABS(pos_z - {L(from.Z)}) < 0.01;");
        }

        public static void Down(MigrationBuilder migration)
        {
            Move(migration, PoolNow, PoolBefore);
            foreach (var mission in MissionIds)
                migration.Sql($"DELETE FROM mission_scene_binding WHERE mission_id = {mission} " +
                              $"AND content_revision = '{ThunderheadMissionDataV1.Revision}';");
        }
    }
}
