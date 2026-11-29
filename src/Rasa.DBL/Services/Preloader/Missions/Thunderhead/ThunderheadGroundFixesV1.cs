using System.Globalization;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using C = ThunderheadQuassoChainNpcsV1;
    using Rotten = ThunderheadRottenToTheCoreV1;

    /// <summary>
    /// Two places off the shipped navmesh (MissionGroundTests.EveryMissionPlacementStandsOnWalkableGround, full suite on the
    /// upstream meshes, 2026-11-28). Both sets are live (20271115000300, 20271115000700), so a delta. Both missions passed in the
    /// real client; the moves are small and stay on the client's floor (MarshesClientFloorTests.FloorAt, flat 0.5 m round).
    ///  - 1230's second Beam Manta (ambush-manta-2) stood at y 337.6, 0.76 m under the client's floor (338.36) and 1.16 m under
    ///    the navmesh (338.76), past the 1.1 m the test allows. Now on the client's floor at the same x and z: 0.39 m under the
    ///    navmesh. Height only.
    ///  - Room 04's pool (800041) stood 1.96 m sideways of the navmesh (the room's floor mesh ends short of the point). Now 1.41 m
    ///    west-south-west, on the same client floor (-17.33): 0.56 m sideways, 0.10 m height. Its radius (15.3) and all else stay.
    /// The local (live) Quasso Station navmesh gives the same distances at both places (probe 2026-11-28); 1911's is upstream's.
    ///
    /// The scene row is swapped only where it holds set 3's exact JSON; the pool moves only from its exact place. Up and Down are
    /// each safe to run twice, and Down is exact.
    /// </summary>
    public static class ThunderheadGroundFixesV1
    {
        public const int MantaIndex = 1;    // ambush-manta-2
        public static readonly ScenePosition MantaNow = new(-286f, 338.36f, -336f);

        public static readonly (double X, double Y, double Z) StasisRoom4PoolNow = (-377, -17.33, 308);

        /// <summary>1230's scene as deployed (set 3).</summary>
        public static MissionSceneDefinition SceneBefore() => Rotten.Scene();

        /// <summary>1230's scene since: the second manta on the client's floor.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = SceneBefore();
            var role = Rotten.MantaRole(MantaIndex);
            scene.Actors[role] = scene.Actors[role] with { Position = MantaNow };
            return scene;
        }

        public static void Up(MigrationBuilder migration)
        {
            migration.Sql(SceneSql(ThunderheadSet7FollowUpV1.Json(SceneBefore()), ThunderheadSet7FollowUpV1.Json(Scene())));
            migration.Sql(PoolSql(C.StasisRoom4PoolAt, StasisRoom4PoolNow));
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql(PoolSql(StasisRoom4PoolNow, C.StasisRoom4PoolAt));
            migration.Sql(SceneSql(ThunderheadSet7FollowUpV1.Json(Scene()), ThunderheadSet7FollowUpV1.Json(SceneBefore())));
        }

        private static string PoolSql((double X, double Y, double Z) from, (double X, double Y, double Z) to) =>
            string.Format(CultureInfo.InvariantCulture,
                "UPDATE spawnpool SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE id = {3} AND map_context_id = {4} " +
                "AND ABS(pos_x - {5:R}) < 0.01 AND ABS(pos_y - {6:R}) < 0.01 AND ABS(pos_z - {7:R}) < 0.01;",
                to.X, to.Y, to.Z, C.StasisRoom4Pool, C.Quasso, from.X, from.Y, from.Z);

        private static string SceneSql(string from, string to) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {Rotten.MissionId} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{from}';";
    }
}
