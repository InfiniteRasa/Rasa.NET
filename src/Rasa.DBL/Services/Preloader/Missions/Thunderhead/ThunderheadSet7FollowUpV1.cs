using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.Json;

using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;
using Rasa.Structures;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using C = ThunderheadQuassoChainNpcsV1;
    using Jugs = ThunderheadStoppingTheUnstoppableV1;
    using Sweep = ThunderheadBarracksSweepV1;
    using Troops = ThunderheadMissingTroopsV1;

    /// <summary>
    /// Ligo Thunderhead set 7 follow-up (set 7 audit, 2026-11-16). Set 7 (migration 20271115000700) may be live, so a delta.
    ///
    /// 1. The room pools come back on their own time. Stopping the Unstoppable (1412) counts each warehouse's Juggernaut pool
    ///    (800039, 800040) and Barracks Sweep (1413) each stasis room's pool (upstream's 531756, 531755, 531754 and set 7's
    ///    800041) dead at once (SpawnPoolCleared). In a squad's copy a cleared pool comes back only after
    ///    SquadInstances.RespawnMinutes (45 min), and a pool cleared before the accept does not count (D67): set 6's Kill the
    ///    Crustie (1415) route clears rooms 01 and 02 (531756, 531755) on the way to Jrigarax, and 1411's way passes the
    ///    warehouses, so the objective stood blocked for 45 min. QUEST-RULES: a kill objective that needs a pool's refill names
    ///    the pool as a PublicSpawn scene actor; such a pool comes back on its own respawn time in the copy
    ///    (SpawnPoolManager.ReturnsOnOwnTime: IsNamedPublicSpawn). Both scenes get one actor per pool (the existing mechanic, as
    ///    Kill the Crustie's Jrigarax): rooms 01-03 then return after upstream's 120 s, room 04 and the warehouses after theirs.
    ///    Nothing else changes in either scene.
    /// 2. Missing Troops' (1414) Cell Door Control at set 7's (-362, -47.39, 198) is not seen by the client's sight rule from 4 m
    ///    north (MarshesClientFloorTests.ClientSees with the station's statics: the cell bank's frame; to-fix rows 19 and 25's
    ///    lesson). It moves to CellDoorNow (-364, -47.39, 195) on the chunnel's floor (flat, navmesh -47.08): seen by a male and a
    ///    female avatar from 2 and 4 m north, south, east and west, all eight spots standable (probe 2026-11-16); 9 m from the
    ///    prison's Kill Switch. Its scene row and its marker (objective 6, indicator 6) move with it.
    /// 3. The Juggernaut's creature comment (50 characters) shortened to JuggernautComment (under 50).
    ///
    /// Each scene row is swapped only where it holds set 7's exact JSON (the scene as set 7's data class writes it); the
    /// marker and the comment are guarded on their old values. Up and Down are each safe to run twice, and Down is exact.
    /// </summary>
    public static class ThunderheadSet7FollowUpV1
    {
        public const string OldJuggernautComment = "Juggernaut - Quasso Station, the warehouses (1412)";
        public const string JuggernautComment = "Juggernaut - Quasso warehouses (1412)";

        /// <summary>The Cell Door Control: set 7's place and its place since.</summary>
        public static readonly ScenePosition CellDoorBefore = C.CellDoorAt;
        public static readonly ScenePosition CellDoorNow = new(-364f, -47.39f, 195f);
        public const uint CellDoorIndicator = MissionIndicator.UnnamedFrom + 6;

        /// <summary>The pools each scene names (PublicSpawn) and their roles.</summary>
        public static readonly (uint Pool, string Role)[] WarehousePools =
        {
            (C.FirstWarehousePool, "quasso-warehouse-1-juggernauts"), (C.SecondWarehousePool, "quasso-warehouse-2-juggernauts")
        };
        public static readonly (uint Pool, string Role)[] RoomPools =
        {
            (C.StasisRoom1Pool, "quasso-stasis-room-01-thrax"), (C.StasisRoom2Pool, "quasso-stasis-room-02-thrax"),
            (C.StasisRoom3Pool, "quasso-stasis-room-03-thrax"), (C.StasisRoom4Pool, "quasso-stasis-room-04-thrax")
        };

        /// <summary>1412's scene as set 7 wrote it, and since (its pools named).</summary>
        public static MissionSceneDefinition JuggernautsScene() => Named(Jugs.Scene(), WarehousePools);

        /// <summary>1413's scene as set 7 wrote it, and since (its pools named).</summary>
        public static MissionSceneDefinition SweepScene() => Named(Sweep.Scene(), RoomPools);

        /// <summary>1414's scene since: the Cell Door Control at CellDoorNow.</summary>
        public static MissionSceneDefinition TroopsScene()
        {
            var scene = Troops.Scene();
            scene.Actors[Troops.CellDoorRole] = scene.Actors[Troops.CellDoorRole] with { Position = CellDoorNow };
            return scene;
        }

        /// <summary>The three scenes: mission, set 7's JSON, the follow-up's.</summary>
        public static (uint Mission, string Before, string Now)[] Scenes() => new[]
        {
            (Jugs.MissionId, Json(Jugs.Scene()), Json(JuggernautsScene())),
            (Sweep.MissionId, Json(Sweep.Scene()), Json(SweepScene())),
            (Troops.MissionId, Json(Troops.Scene()), Json(TroopsScene()))
        };

        public static void Up(MigrationBuilder migration)
        {
            foreach (var (mission, before, now) in Scenes())
                migration.Sql(SceneSql(mission, before, now));
            migration.Sql(MarkerSql(CellDoorBefore, CellDoorNow));
            migration.Sql(CommentSql(OldJuggernautComment, JuggernautComment));
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql(CommentSql(JuggernautComment, OldJuggernautComment));
            migration.Sql(MarkerSql(CellDoorNow, CellDoorBefore));
            foreach (var (mission, before, now) in Scenes())
                migration.Sql(SceneSql(mission, now, before));
        }

        private static MissionSceneDefinition Named(MissionSceneDefinition scene, IEnumerable<(uint Pool, string Role)> pools)
        {
            foreach (var (pool, role) in pools)
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.PublicSpawn, pool);
            return scene;
        }

        private static string SceneSql(uint mission, string from, string to) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {mission} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{from}';";

        private static string MarkerSql(ScenePosition from, ScenePosition to) => string.Format(CultureInfo.InvariantCulture,
            "UPDATE mission_indicator SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE mission_id = {3} AND content_revision = '{4}' " +
            "AND objective_id = {5} AND indicator_id = {6} AND ABS(pos_x - {7:R}) < 0.01 AND ABS(pos_y - {8:R}) < 0.01 AND ABS(pos_z - {9:R}) < 0.01;",
            (double)to.X, (double)to.Y, (double)to.Z, Troops.MissionId, ThunderheadMissionDataV1.Revision, Troops.OpenCell, CellDoorIndicator,
            (double)from.X, (double)from.Y, (double)from.Z);

        private static string CommentSql(string from, string to) =>
            $"UPDATE creature SET comment = '{to}' WHERE id = {C.Juggernaut} AND comment = '{from}';";

        /// <summary>The scene as the codec writes it (as ThunderheadMissionDataV1.Enable); plain JSON with no quote or backslash to escape.</summary>
        public static string Json(MissionSceneDefinition scene)
        {
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("A scene's JSON holds a quote or a backslash: escape it for SQLite and MySQL alike.");
            return json;
        }
    }
}
