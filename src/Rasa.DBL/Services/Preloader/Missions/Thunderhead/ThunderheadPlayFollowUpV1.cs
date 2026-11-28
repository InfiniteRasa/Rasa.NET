using System.Globalization;
using System.Linq;

using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadRivasaNpcsV1;
    using Troops = ThunderheadMissingTroopsV1;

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
    /// The scene row is swapped only where it holds the deployed JSON (set 7 follow-up's ThunderheadSet7FollowUpV1.TroopsScene,
    /// as the codec writes it); each officer's pool only where it stands at set 8's place. Up and Down are each safe to run
    /// twice, and Down is exact.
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
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var (pool, before, now) in OfficerMoves.Reverse())
                migration.Sql(PoolSql(pool, now, before));
            migration.Sql(SceneSql(Troops.MissionId, ThunderheadSet7FollowUpV1.Json(TroopsScene()), ThunderheadSet7FollowUpV1.Json(TroopsSceneBefore())));
        }

        private static string PoolSql(uint pool, (double X, double Y, double Z) from, (double X, double Y, double Z) to) =>
            string.Format(CultureInfo.InvariantCulture,
                "UPDATE spawnpool SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE id = {3} AND map_context_id = {4} " +
                "AND ABS(pos_x - {5:R}) < 0.01 AND ABS(pos_y - {6:R}) < 0.01 AND ABS(pos_z - {7:R}) < 0.01;",
                to.X, to.Y, to.Z, pool, N.Rivasa, from.X, from.Y, from.Z);

        private static string SceneSql(uint mission, string from, string to) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {mission} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{from}';";
    }
}
