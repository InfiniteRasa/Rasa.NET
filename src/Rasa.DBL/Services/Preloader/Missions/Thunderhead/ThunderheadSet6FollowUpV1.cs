using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;

using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;
using Rasa.Structures;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Pills = ThunderheadTakingThePillsV1;
    using Atta = ThunderheadUpAndAttaEmV1;
    using R = ThunderheadRimNpcsV1;

    /// <summary>
    /// Ligo Thunderhead set 6 follow-up (set 6 audit, 2026-11-16): Taking the Pills' (1886) objective 2 "Return to Field Sgt
    /// Barnes" marker (set 5, migration 20271115000500, applied on the live server) stayed at Barnes' old height y 369.85 when
    /// to-fix row 19 (ThunderheadBarnesFloorV1, 20271115000550) raised his pool onto the Eastern Rim control point's floor at
    /// 372.05. The marker follows him: pos_y only, x and z stay. A delta migration, not an edit of 000500 (applied data).
    ///
    /// To-fix row 20 (real client, 2026-11-16): Up and Atta 'em's (1574) objective 1 "Get Close to Tiamox" is an area of 6 m at
    /// the tame Tiamox's place (ThunderheadRimNpcsV1.TameAt, set 5), but he strolls off it: the client saw him at (-790.7, 387.3,
    /// 72.3), and a player 3.3 m from him, 9.7 m from TameAt, got nothing. No mechanic completes an objective by the distance to a
    /// live creature (the triggers are a talk, a progress event, an objective's state, an area entry and a timer;
    /// MissionTriggerKind), so the area is widened to cover his strolls: a scene creature has no pool, so he strolls within
    /// BehaviorManager.WanderZoneFallbackRadius (10 m) of his place (WanderZoneOf); he never fights (friendly, unhurt), so no
    /// chase takes him further; 10 m and the 6 m of "close" make 16 m (CloseRadius). Its edge stays 33 m off upstream's Tiamox
    /// pool (49 m from TameAt), outside the 30 m walk rule.
    ///
    /// To-fix row 21: set 5's pad by the Conscription Transport Terminal (1575) is teleporter 800030 (live since 000500), but a
    /// map teleporter's id stays under 1000: the window keeps waypoints and wormholes in one list by id, and the wormholes' are
    /// entity ids from 1000 up (PersonalWaypointTests.TheWindowsNameAndTheWormholesIdsAreNoWaypointOfTheWorld). It becomes 929,
    /// the first free id under 1000 (the World DB's teleporters 900-928 and 946-998 are taken; the live DB has no 929; the
    /// client's waypointlanguage has no 929; Ashen fix Q (/tmp/ashen-fixq, AshenFixQV1) used 929/930 but is dropped, so no kept
    /// code names it), with its two links to and from the Atta Collector 550: the row is copied to 929 (only while 929 is free),
    /// the links moved onto that copy (its id, map, class and description), then 800030 deleted once both links name 929; Down
    /// the same back. Nothing else names the pad (no mission row; wormhole_lock has none of it). Set 5's data class
    /// (ThunderheadAttaStandstillV1's evidence "a new pad 800030") stays as written: applied data.
    ///
    /// To-fix row 23 (real client, 2026-11-16): the pad stood at (525, 391.64, 350), 25 m west of Painrox's pool, on the
    /// player's line to him: after the kill, the walk to his corpse crossed it, the passage ran, and the corpse's claim failed
    /// while the transfer was pending (MissionLootPlanner.IsCurrentSource). The pad goes to ThunderheadRimNpcsV1.PadAt (475,
    /// 392.62, 350): 75 m from his pool, 15 m outside the 60 m he can be chased (BehaviorManager.MaxChaseDistance), not on the
    /// way to him (it is the arrival from the Atta Collector; the way from the Eastern Rim comes from the south-east). No
    /// use-pad mechanic is taken: a local teleporter takes whoever stands within 2 m (DynamicObjectManager.LocalTeleporterWorker).
    /// The new row is written with the new place, Down's with set 5's.
    ///
    /// To-fix row 25 (real client, 2026-11-16): 1886's Golf console (set 5's (102.4, 430.2, 518.7)) refused the use with the key
    /// ("You cannot see your target from here", pm 274, the client's own sight test) from 4.3 m east, and the client's walk to
    /// it stopped north, west and south of it (a prop at (102.7, 433.1, 516.2)); only from 2 m east did it work. The console
    /// goes to GolfNow (99.4, 429.91, 513.7), 6 m north of the Golf pillbox (99.4, 507.7) on open client floor (flat 1.5 m round,
    /// navmesh 430.00; the client's sight rule, MarshesClientFloorTests.ClientSees, clear for a male and a female avatar from 2
    /// and 4 m north, south, east and west, with the map's statics and control point meshes; probe 2026-11-16). Its scene row
    /// (ThunderheadTakingThePillsV1.Scene with the new place), its guard area (r20) and its marker 400 move with it. The other
    /// four consoles pass the same test where a player can stand (Alpha's north and south, Lima's east and west at 4 m have no
    /// room: the pillbox's walls). The scene's row is swapped only where it holds set 5's exact JSON.
    ///
    /// Plain SQL; each update is guarded on the old value (ABS &lt; 0.01) and on the row's key, so Up and Down are each safe to
    /// run twice, and Down is exact (back to set 5's 369.85 and 6 m).
    /// </summary>
    public static class ThunderheadSet6FollowUpV1
    {
        public const uint MissionId = Pills.MissionId;
        public const uint Objective = Pills.ReturnToBarnes;
        public const uint Indicator = MissionIndicator.UnnamedFrom + 1;

        /// <summary>Set 5's height (ThunderheadTakingThePillsV1.BarnesAt), exact for Down.</summary>
        public const double OldY = 369.85;

        /// <summary>Barnes' pool since row 19 (ThunderheadBarnesFloorV1.NewY).</summary>
        public const double NewY = ThunderheadBarnesFloorV1.NewY;

        /// <summary>Row 20: 1574's "Get Close to Tiamox" area: set 5's 6 m, now his strolls (10 m) and 6 m.</summary>
        public const uint CloseMission = Atta.MissionId, CloseArea = Atta.CloseArea;
        public const double OldCloseRadius = Atta.GetCloseRadius, StrollRadius = 10, CloseRadius = StrollRadius + Atta.GetCloseRadius;

        /// <summary>Row 21: the pad's set 5 id and its id since.</summary>
        public const uint OldPad = R.Set5TerminalPad, NewPad = R.TerminalPad, Collector = R.Collector;

        /// <summary>Row 25: the Golf console's set 5 place and its place since.</summary>
        public const int GolfIndex = 2;
        public static readonly ScenePosition GolfBefore = Pills.Pillboxes[GolfIndex].Console;
        public static readonly ScenePosition GolfNow = new(99.4f, 429.91f, 513.7f);

        /// <summary>1886's five console places: set 5's, or the follow-up's (Golf moved).</summary>
        public static ScenePosition[] Consoles(bool now) =>
            Pills.Pillboxes.Select((pillbox, index) => index == GolfIndex && now ? GolfNow : pillbox.Console).ToArray();

        /// <summary>1886's scene as set 5 wrote it into mission_scene_binding.bindings, and the follow-up's.</summary>
        public static string SceneBefore() => Json(Pills.Scene(Consoles(false)));
        public static string SceneNow() => Json(Pills.Scene(Consoles(true)));

        public static void Up(MigrationBuilder migration)
        {
            migration.Sql(Sql(OldY, NewY));
            foreach (var sql in Golf(GolfBefore, GolfNow, SceneBefore(), SceneNow()))
                migration.Sql(sql);
            migration.Sql(AreaSql(OldCloseRadius, CloseRadius));
            foreach (var sql in Repad(OldPad, NewPad, R.PadAt))
                migration.Sql(sql);
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var sql in Repad(NewPad, OldPad, R.Set5PadAt))
                migration.Sql(sql);
            migration.Sql(AreaSql(CloseRadius, OldCloseRadius));
            foreach (var sql in Golf(GolfNow, GolfBefore, SceneNow(), SceneBefore()))
                migration.Sql(sql);
            migration.Sql(Sql(NewY, OldY));
        }

        /// <summary>The pad's row copied from <paramref name="from"/> to <paramref name="to"/> at <paramref name="at"/> (only while that id is free), its links moved, the old row deleted.</summary>
        public static IEnumerable<string> Repad(uint from, uint to, (double X, double Y, double Z) at)
        {
            yield return "INSERT INTO teleporter (id, class_id, type, description, pos_x, pos_y, pos_z, rotation, map_context_id) " +
                         string.Format(CultureInfo.InvariantCulture, "SELECT {0}, class_id, type, description, {1:R}, {2:R}, {3:R}, rotation, map_context_id FROM teleporter ", to, at.X, at.Y, at.Z) +
                         $"WHERE id = {from} AND map_context_id = {R.MapContextId} AND NOT EXISTS (SELECT 1 FROM (SELECT id FROM teleporter WHERE id = {to}) AS taken);";
            // The links move only onto the copied row itself (its id, map, class and description); MySQL refuses a subquery on
            // the table being changed (error 1093), so each guard reads the other table.
            var copied = $"EXISTS (SELECT 1 FROM teleporter WHERE id = {to} AND map_context_id = {R.MapContextId} AND class_id = {R.PadClass} " +
                         $"AND type = {R.LocalTeleporter} AND description = '{R.PadDescription}')";
            yield return $"UPDATE local_teleporter_link SET from_teleporter_id = {to} WHERE from_teleporter_id = {from} AND to_teleporter_id = {Collector} AND {copied};";
            yield return $"UPDATE local_teleporter_link SET to_teleporter_id = {to} WHERE from_teleporter_id = {Collector} AND to_teleporter_id = {from} AND {copied};";
            // The old row goes only once both links name the copy.
            yield return $"DELETE FROM teleporter WHERE id = {from} AND map_context_id = {R.MapContextId} AND class_id = {R.PadClass} " +
                         $"AND EXISTS (SELECT 1 FROM local_teleporter_link WHERE from_teleporter_id = {to} AND to_teleporter_id = {Collector}) " +
                         $"AND EXISTS (SELECT 1 FROM local_teleporter_link WHERE from_teleporter_id = {Collector} AND to_teleporter_id = {to});";
        }

        /// <summary>Row 25: the Golf console's scene row, guard area and marker from one place to the other, each only where it holds the one.</summary>
        public static IEnumerable<string> Golf(ScenePosition from, ScenePosition to, string sceneFrom, string sceneTo)
        {
            var golf = Pills.Pillboxes[GolfIndex];
            yield return $"UPDATE mission_scene_binding SET bindings = '{sceneTo}' WHERE mission_id = {MissionId} " +
                         $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{sceneFrom}';";
            yield return string.Format(CultureInfo.InvariantCulture,
                "UPDATE mission_area SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE mission_id = {3} AND content_revision = '{4}' " +
                "AND area_id = {5} AND ABS(pos_x - {6:R}) < 0.01 AND ABS(pos_y - {7:R}) < 0.01 AND ABS(pos_z - {8:R}) < 0.01;",
                (double)to.X, (double)to.Y, (double)to.Z, MissionId, ThunderheadMissionDataV1.Revision, golf.Area, (double)from.X, (double)from.Y, (double)from.Z);
            yield return string.Format(CultureInfo.InvariantCulture,
                "UPDATE mission_indicator SET pos_x = {0:R}, pos_y = {1:R}, pos_z = {2:R} WHERE mission_id = {3} AND content_revision = '{4}' " +
                "AND objective_id = {5} AND indicator_id = {6} AND ABS(pos_x - {7:R}) < 0.01 AND ABS(pos_y - {8:R}) < 0.01 AND ABS(pos_z - {9:R}) < 0.01;",
                (double)to.X, (double)to.Y, (double)to.Z, MissionId, ThunderheadMissionDataV1.Revision, golf.Objective, golf.MarkerName,
                (double)from.X, (double)from.Y, (double)from.Z);
        }

        /// <summary>The scene as the codec writes it (as ThunderheadMissionDataV1.Enable); plain JSON with no quote or backslash to escape.</summary>
        private static string Json(MissionSceneDefinition scene)
        {
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("1886's scene JSON holds a quote or a backslash: escape it for SQLite and MySQL alike.");
            return json;
        }

        private static string AreaSql(double from, double to) => string.Format(CultureInfo.InvariantCulture,
            "UPDATE mission_area SET radius = {0:R} WHERE mission_id = {1} AND content_revision = '{2}' AND area_id = {3} " +
            "AND ABS(radius - {4:R}) < 0.01;",
            to, CloseMission, ThunderheadMissionDataV1.Revision, CloseArea, from);

        private static string Sql(double from, double to) => string.Format(CultureInfo.InvariantCulture,
            "UPDATE mission_indicator SET pos_y = {0:R} WHERE mission_id = {1} AND content_revision = '{2}' AND objective_id = {3} " +
            "AND indicator_id = {4} AND ABS(pos_y - {5:R}) < 0.01;",
            to, MissionId, ThunderheadMissionDataV1.Revision, Objective, Indicator, from);
    }
}
