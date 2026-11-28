using System.Globalization;
using System.Linq;

using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadRivasaNpcsV1;
    using Troops = ThunderheadMissingTroopsV1;
    using Door = ThunderheadSlamTheDoorClosedV1;

    /// <summary>
    /// Ligo Thunderhead play follow-up (to-fix rows 27 and 28, 2026-11-27). Sets 7 and 8 (20271115000700, 20271115000750,
    /// 20271115000800) are live, so a delta.
    ///
    /// 1. Missing Troops (1414): Lt. Brown (quasso-lt-brown, creature 800042) follows the member from his cell to Lacey and can be
    /// killed by the station's foes on the way. The scene had no defeat sequence (DefeatSequences empty), so his death was no
    /// defeat of the scene's. Brown's role now has a defeat sequence (BrownDownSequence): his defeat is the scene's
    /// (defeated-quasso-lt-brown, handled). The sequence holds no world intent: the death itself stops the follow
    /// (CreatureManager.HandleCreatureKill sends the escort status off; the corpse goes after ScenarioActorCorpseMs), and
    /// SceneApplication applies no later effect to a defeated role, so a FollowActorIntent on Brown there would only stay
    /// Pending (measured, 2026-11-27). No reward, objective or step changes: 7 (the member in Lacey's r8 area, the player only)
    /// stays completable, and with it 4, 8 and the reward ("he doesn't survive anyway", TaRapedia). The sequence also runs when
    /// the scene's own Kill Switch or Lacey end kills him; it does nothing there either.
    /// 2. Rivasa Atta Colony (row 28): the arrival is the exit map link 120 itself (map_link 120 at (36.8221, 152.1395,
    /// -453.9412), radius 6, to Ligo Thunderhead; map link 91's destination is the same spot). A link fires on entering its
    /// radius (MapLinkManager, 2D). Set 8 stood Pfund and Kundla on the room's floor south of it ((31, -461), (41, -461)) and
    /// Sharman and Westhead on its north step ((31, -444), (41, -444)): a real-client walk from Kundla to Westhead crossed the
    /// circle and sent the player back to Ligo Thunderhead. Pfund and Kundla now stand on the north step too, a row behind
    /// Sharman and Westhead (PfundNow, KundlaNow): every straight line between two officers and from any officer to the colony
    /// way (its first corner (42, 157.56, -394), north) keeps radius + 1 m off the link's centre; a line from the arrival
    /// leaves the circle and does not come back. The four stay in the arrival room (D79), off the straight way from the
    /// arrival north (x 37.7-38.0 there). Heights between the client floor and the navmesh (both within 0.5 m; probe
    /// 2026-11-27); each seen from 2 and 4 m on all four sides, all eight spots standable.
    ///
    /// 3. Slam the Door Closed (1425, row 31, real client 2026-11-28): set 8 stood the three technicians at z 101-103, south of
    /// the chunnel's closed south bulkhead door (client entity 134419591464525, arch_bane_industrial_door_bulkhead_v01.geo at
    /// (-188, 104, 116): a collision plane at z 104.5, x -192.23..-183.77, y 103.8..112.27; the chunnel's jamb 134419591463068
    /// round it). There the navmesh is a 13.6 m2 island, not joined to the player's region (62963 m2): no route to the player,
    /// and every cover ray to or from them hits the door plane (6 of 6, local and upstream cover alike), so their own sight test
    /// failed (no attack) and every shot was cut to Cover.MinModifier ("wholly behind cover" from 3 m). They now stand in the
    /// chunnel by generator 1, inside both doors (TechniciansNow): on the player's region, 3.6-4 m apart, each seen with all six
    /// points clear from 2 and 4 m on all four sides (probe 2026-11-28, ScratchRow31). Kill the Technicians' marker moves with
    /// technician 1.
    ///
    /// The scene rows are swapped only where they hold the deployed JSON (1414: set 7 follow-up's
    /// ThunderheadSet7FollowUpV1.TroopsScene; 1425: set 8's ThunderheadSlamTheDoorClosedV1.Scene; as the codec writes them);
    /// each officer's pool and 1425's marker only where it stands at set 8's place. Up and Down are each safe to run twice, and
    /// Down is exact.
    /// </summary>
    public static class ThunderheadPlayFollowUpV1
    {
        /// <summary>Brown's defeat: the scene's, nothing more (a sequence only, no world intent, no scenario row).</summary>
        public const uint BrownDownSequence = 13;

        /// <summary>Pfund's and Kundla's places since (set 8's: N.PfundAt, N.KundlaAt; Sharman and Westhead stay).</summary>
        public static readonly (double X, double Y, double Z) PfundNow = (33.5, 154.9, -441);
        public static readonly (double X, double Y, double Z) KundlaNow = (40.5, 155, -441);

        /// <summary>The officers moved: pool (= creature id), set 8's place, the place since.</summary>
        public static readonly (uint Pool, (double X, double Y, double Z) Before, (double X, double Y, double Z) Now)[] OfficerMoves =
        {
            (N.Pfund, N.PfundAt, PfundNow), (N.Kundla, N.KundlaAt, KundlaNow)
        };

        /// <summary>Where an officer stands since this follow-up.</summary>
        public static (double X, double Y, double Z) OfficerAt(uint officer) =>
            OfficerMoves.Where(move => move.Pool == officer).Select(move => move.Now).DefaultIfEmpty(N.At(officer)).First();

        /// <summary>1425's technicians since (set 8's: Door.TechniciansAt, behind the chunnel's south door): in the chunnel by generator 1.</summary>
        public static readonly ScenePosition[] TechniciansNow = { new(-188f, 105.78f, 116f), new(-185f, 105.92f, 118f), new(-188f, 105.84f, 120f) };

        /// <summary>1425's Kill the Technicians marker (unnamed 1, on technician 1).</summary>
        public const uint TechnicianMarker = Rasa.Structures.MissionIndicator.UnnamedFrom + 1;

        /// <summary>Where 1425's technician <paramref name="index"/> stands since this follow-up.</summary>
        public static ScenePosition TechnicianAt(int index) => TechniciansNow[index];

        /// <summary>1425's scene as deployed (set 8).</summary>
        public static MissionSceneDefinition DoorSceneBefore() => Door.Scene();

        /// <summary>1425's scene since: the technicians in the chunnel.</summary>
        public static MissionSceneDefinition DoorScene()
        {
            var scene = DoorSceneBefore();
            for (var index = 0; index < TechniciansNow.Length; index++)
            {
                var role = Door.TechnicianRole(index);
                scene.Actors[role] = scene.Actors[role] with { Position = TechniciansNow[index] };
            }
            return scene;
        }

        /// <summary>1414's scene as deployed (set 7 follow-up).</summary>
        public static MissionSceneDefinition TroopsSceneBefore() => ThunderheadSet7FollowUpV1.TroopsScene();

        /// <summary>1414's scene since: Brown's defeat is the scene's.</summary>
        public static MissionSceneDefinition TroopsScene()
        {
            var scene = TroopsSceneBefore();
            scene.DefeatSequences[Troops.BrownRole] = BrownDownSequence;
            scene.Sequences[BrownDownSequence] = new SceneSequenceDefinition();
            return scene;
        }

        public static void Up(MigrationBuilder migration)
        {
            migration.Sql(SceneSql(Troops.MissionId, ThunderheadSet7FollowUpV1.Json(TroopsSceneBefore()), ThunderheadSet7FollowUpV1.Json(TroopsScene())));
            foreach (var (pool, before, now) in OfficerMoves)
                migration.Sql(PoolSql(pool, before, now));
            migration.Sql(SceneSql(Door.MissionId, ThunderheadSet7FollowUpV1.Json(DoorSceneBefore()), ThunderheadSet7FollowUpV1.Json(DoorScene())));
            migration.Sql(MarkerSql(Door.TechniciansAt[0], TechniciansNow[0]));
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql(MarkerSql(TechniciansNow[0], Door.TechniciansAt[0]));
            migration.Sql(SceneSql(Door.MissionId, ThunderheadSet7FollowUpV1.Json(DoorScene()), ThunderheadSet7FollowUpV1.Json(DoorSceneBefore())));
            foreach (var (pool, before, now) in OfficerMoves.Reverse())
                migration.Sql(PoolSql(pool, now, before));
            migration.Sql(SceneSql(Troops.MissionId, ThunderheadSet7FollowUpV1.Json(TroopsScene()), ThunderheadSet7FollowUpV1.Json(TroopsSceneBefore())));
        }

        private static string PoolSql(uint pool, (double X, double Y, double Z) from, (double X, double Y, double Z) to) =>
            string.Format(CultureInfo.InvariantCulture,
                "UPDATE spawnpool SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE id = {3} AND map_context_id = {4} " +
                "AND ABS(pos_x - {5:R}) < 0.01 AND ABS(pos_y - {6:R}) < 0.01 AND ABS(pos_z - {7:R}) < 0.01;",
                to.X, to.Y, to.Z, pool, N.Rivasa, from.X, from.Y, from.Z);

        private static string MarkerSql(ScenePosition from, ScenePosition to) =>
            string.Format(CultureInfo.InvariantCulture,
                "UPDATE mission_indicator SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE mission_id = {3} AND content_revision = '{4}' " +
                "AND objective_id = {5} AND indicator_id = {6} AND ABS(pos_x - {7:R}) < 0.01 AND ABS(pos_y - {8:R}) < 0.01 AND ABS(pos_z - {9:R}) < 0.01;",
                (double)to.X, (double)to.Y, (double)to.Z, Door.MissionId, ThunderheadMissionDataV1.Revision, Door.KillTheTechnicians, TechnicianMarker,
                (double)from.X, (double)from.Y, (double)from.Z);

        private static string SceneSql(uint mission, string from, string to) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {mission} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{from}';";
    }
}
