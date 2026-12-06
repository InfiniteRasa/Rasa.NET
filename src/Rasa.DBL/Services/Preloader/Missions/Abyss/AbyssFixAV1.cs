using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;
using Rasa.Structures;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using T = AbyssPenumbraTwoNpcsV1;

    /// <summary>
    /// Abyss fix A (map 2028 adv_arieki_torden_abyss), from the real-client playtest of 2026-12-06:
    ///  - To-fix row 11: Corporal Cottman (upstream's 510051, (-105.5, 531.86, -44.7)) stands in the server's lava plane. Every
    ///    talk of 1334 and 1335 burned the player (LavaDamage, 555-981 Fire every 3 s at the talk spot (-104.8, 531.87, -45.5)).
    ///    The real client burned on all of the low floor round him (client y 531.87-531.93, tester 2026-12-06), also on the play
    ///    sheet's way in. He moves out of that lava basin to the dry edge of the Charon route; the 1334 and 1335 markers on him
    ///    move with him.
    ///  - To-fix row 9: 1420's Robo comes up beside Heard in the west walk lane ((-26, -544.5) -> (-34, -545) -> (-37, -542)) and
    ///    blocks it. His start moves south of the lane (the 1420 scene's spawn point).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3): the two places. No source names either spot.
    ///  - Cottman at (-73.0, 533.24, -62.0), 39 m from his old place, still at Charon's Crossing: LavaDamage.InLava false at the
    ///    navmesh floor and 0.35 m under it (the client floor stands about 0.24 m under the navmesh here), on the spot and on
    ///    16-point rings of 1.5 m and 3 m; joined to the Charon route by dry floor; on the client floor both ways from the route's
    ///    (-42.8, -80) by (-70, -70) (probe of 2026-12-06). Every dry spot nearer to the old place is an island in the lava.
    ///  - Robo at (-37.0, 535.95, -550.0): 5.7 m south of the lane, on the client floor both ways from Heard (probe of 2026-12-06).
    ///
    /// Plain SQL; each UPDATE only where the row holds the old value. Down puts the old values back.
    /// </summary>
    public static class AbyssFixAV1
    {
        public const uint Cottman = T.Cottman;
        public static readonly (double X, double Y, double Z) CottmanBefore = T.CottmanAt;
        public static readonly (double X, double Y, double Z) CottmanAt = (-73.0, 533.24, -62.0);

        public static readonly (double X, double Y, double Z) RoboBefore = AbyssPenumbraNpcsV1.RoboAt;
        public static readonly (double X, double Y, double Z) RoboAt = (-37.0, 535.95, -550.0);

        /// <summary>The markers on Cottman: mission, objective (marker 1 of each).</summary>
        public static readonly (uint Mission, uint Objective)[] CottmanMarkers =
        {
            (AbyssEnemyOfTheStateV1.MissionId, AbyssEnemyOfTheStateV1.Blackmail),
            (AbyssQuestioningAuthorityV1.MissionId, AbyssQuestioningAuthorityV1.Decide)
        };

        /// <summary>The pools this fix moves.</summary>
        public static uint[] Moved => new[] { Cottman };

        public const string Source = "repository:AbyssFixAV1";

        public const string CottmanNote =
            "Fix A (to-fix row 11, real client 2026-12-06): Cottman (510051) at upstream's (-105.5, 531.86, -44.7) stood in the " +
            "server's lava plane; each talk burned the player, and so did the floor round him. Moved out of the lava basin to " +
            "(-73.0, 533.24, -62.0) on the Charon route's dry edge: no lava on the spot, its talk rings or the way in (LavaDamage.InLava, " +
            "probe). ESTIMATE: the place.";

        public const string RoboNote =
            "Fix A (to-fix row 9, real client 2026-12-06): Robo's start (-33, 535.96, -544) blocked the west walk lane by Heard. " +
            "Moved to (-37.0, 535.95, -550.0), 5.7 m south of the lane, on the client floor both ways from Heard. ESTIMATE: the place.";

        /// <summary>The evidence rows fix A writes: mission, evidence id (the next after set 2 and 3), note.</summary>
        public static readonly (uint Mission, uint Evidence, string Note)[] Evidences =
        {
            (AbyssEnemyOfTheStateV1.MissionId, 4, CottmanNote),
            (AbyssQuestioningAuthorityV1.MissionId, 4, CottmanNote),
            (AbyssRobocrustyV1.MissionId, 4, RoboNote)
        };

        public static string RoboSceneBefore() => Json(AbyssRobocrustyV1.Scene(RoboBefore));
        public static string RoboSceneNow() => Json(AbyssRobocrustyV1.Scene(RoboAt));

        public static IEnumerable<string> UpSql()
        {
            yield return PoolSql(Cottman, CottmanAt, CottmanBefore);
            foreach (var (mission, objective) in CottmanMarkers)
                yield return MarkerSql(mission, objective, CottmanAt, CottmanBefore);
            yield return SceneSql(RoboSceneNow(), RoboSceneBefore());
        }

        public static IEnumerable<string> DownSql()
        {
            yield return SceneSql(RoboSceneBefore(), RoboSceneNow());
            foreach (var (mission, objective) in CottmanMarkers.Reverse())
                yield return MarkerSql(mission, objective, CottmanBefore, CottmanAt);
            yield return PoolSql(Cottman, CottmanBefore, CottmanAt);
        }

        public static void Up(MigrationBuilder migration)
        {
            foreach (var sql in UpSql())
                migration.Sql(sql);
            foreach (var (mission, evidence, note) in Evidences)
                AbyssMissionDataV1.Existing(migration, mission).Evidence(evidence, MissionEvidenceSourceKind.Reconstruction, Source, note, 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var (mission, evidence, _) in Evidences.Reverse())
                migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {mission} " +
                              $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = {evidence};");
            foreach (var sql in DownSql())
                migration.Sql(sql);
        }

        private static string F(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>The scene as the codec writes it (as AbyssMissionDataV1.Enable); plain JSON with no quote or backslash to escape.</summary>
        private static string Json(MissionSceneDefinition scene)
        {
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("1420's scene JSON holds a quote or a backslash: escape it for SQLite and MySQL alike.");
            return json;
        }

        /// <summary>An NPC's pool from one place to the other, only where it stands within 0.01 of the one (and holds its own creature).</summary>
        private static string PoolSql(uint pool, (double X, double Y, double Z) to, (double X, double Y, double Z) from) =>
            $"UPDATE spawnpool SET pos_x = {F(to.X)}, pos_y = {F(to.Y)}, pos_z = {F(to.Z)} WHERE id = {pool} AND creature_1_Id = {pool} " +
            $"AND ABS(pos_x - {F(from.X)}) < 0.01 AND ABS(pos_y - {F(from.Y)}) < 0.01 AND ABS(pos_z - {F(from.Z)}) < 0.01;";

        /// <summary>1420's scene from one JSON to the other, only where the row holds the one.</summary>
        private static string SceneSql(string to, string from) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {AbyssRobocrustyV1.MissionId} " +
            $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND script_key = 'marshes.escort' AND bindings = '{from}';";

        /// <summary>Marker 1 of an objective from one place to the other, only where it stands within 0.01 of the one.</summary>
        private static string MarkerSql(uint mission, uint objective, (double X, double Y, double Z) to, (double X, double Y, double Z) from) =>
            $"UPDATE mission_indicator SET pos_x = {F(to.X)}, pos_y = {F(to.Y)}, pos_z = {F(to.Z)} WHERE mission_id = {mission} " +
            $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND objective_id = {objective} AND indicator_id = {MissionIndicator.UnnamedFrom + 1} " +
            $"AND ABS(pos_x - {F(from.X)}) < 0.01 AND ABS(pos_y - {F(from.Y)}) < 0.01 AND ABS(pos_z - {F(from.Z)}) < 0.01;";
    }
}
