using System.Collections.Generic;
using System.Globalization;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    /// <summary>
    /// The Thunderhead set 5 world rows, Ligo Thunderhead (map 1911), for the Larai Atta chain (Up and Atta 'em 1574, Atta
    /// Standstill 1575) and the Eastern Rim (Taking the Pills 1886): the tame Tiamox of 1574, the Conscription Transport
    /// Terminal's pad and the Atta Collector's link to it (1575), and waypoint 325's height (to-fix row 5, upstream C39).
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-4 800000-800028). Set 5 uses 800029-800030:
    ///  - 800029 the tame Tiamox (creature, creature_stat): a scene creature of 1574, no pool of its own;
    ///  - 800030 the teleporter "Local Teleporter: Conscription Transport Terminal" (teleporter, local_teleporter_link); re-id'd to
    ///    929 by the set 6 follow-up (to-fix row 21: a map teleporter's id stays under 1000, where the wormholes' entity ids begin,
    ///    PersonalWaypointTests). This class writes set 5's 800030 (Set5TerminalPad); TerminalPad is the id since.
    ///
    /// Sourced:
    ///  - Tiamox: the World DB's 520064 (class 22627, level 45, 5000 hit points, name 9787 "Tiamox"), pool 520064 at
    ///    (-830, 390.9, 110), upstream's from Ellatha's /loc -830, 110 (0.5); TaRapedia "Stationary at -830, 110, semi-hiding at
    ///    the bottom of the mountain" (0.5). Client 14372 (1.0): "If you carrying musk from these Atta glands maybe he think you
    ///    other Atta no? Maybe you can get real close."; 14373 "Leading him around like baby lasher".
    ///  - The Atta Collector: the World DB's teleporter 550 "Local Teleporter: Atta Collector" (class 29648, local, type 1) at
    ///    (-563.5, 384.1, 340.2), linked to nothing (local_teleporter_link has no row for it: it takes nobody anywhere).
    ///    Ellatha's Painrox: "Inside the Conscription Transport Terminal, use teleport at 550, 350" (0.5; read as -550, 350, the
    ///    collector's place with the sign lost, ESTIMATE); TaRapedia Thunderhead Targets of Opportunity: Painrox "Inside the
    ///    Conscription Transport Terminal, which can also be reached by entering the teleporters at 550, 350" (0.5). Client 14377
    ///    (1.0): "The noise just drives them into the Collectors. I wonder what happens to them then."; client names 286 "Atta
    ///    Collector", 287 "Conscription Transport Terminal" (missionobjectiveindicatorlanguage).
    ///  - Painrox: the World DB's 520063 (class 25413, level 45, 5000 hit points), pool 520063 at (550, 393.6, 350) (upstream, from
    ///    Ellatha's "550, 350"), on the navmesh and a client floor (probe 2026-11-15); the map has no structure within 90 m.
    ///  - Waypoint 325 "Eastern Rim (Control Point)": upstream (624.668, 369.4125, 15.51612), 22.9 m over the ground; the real client
    ///    stood under it at y 346.5 (to-fix row 5, 2026-11-15); the client floor there 346.49, the navmesh 347.03 (probe 2026-11-15).
    ///    A waypoint is gained within 2 m (3D: HasPositionExtensions.IsNear2m), so at 369.41 it is never gained.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - The tame Tiamox: a copy of 520064 with the friendly faction (1), the Atta that the musk makes follow the player; the
    ///    player's own (OwnerOnly), the public Tiamox hidden from the player while it lives (ReplaceWhilePresent, as Petrovich's
    ///    Run). It stands TameAt, 49 m from the public pool's place (outside its aggro reach and the 30 m walk rule: the public one,
    ///    hidden, still fights).
    ///  - Pad 800030 at Set5PadAt (moved to PadAt by the set 6 follow-up, to-fix row 23), 25 m west of Painrox on the open ground the map gives (the Conscription Transport Terminal's walls
    ///    and forcefield of TaRapedia's walkthrough are not on the map); 550 links to it and it links back to 550 (a way out; the
    ///    ground is open too: the walk to Eastern Rim is 170 m).
    ///  - Waypoint 325 down to the client floor, y 346.5; only where it is at upstream's height; Down puts upstream's back.
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copy is INSERT ... SELECT); Down takes out only these rows.
    /// </summary>
    public static class ThunderheadRimNpcsV1
    {
        public const uint MapContextId = ThunderheadMissionDataV1.MapContextId;
        public const uint Friendly = ThunderheadSubstationNpcsV1.Friendly;

        /// <summary>Tiamox (World DB, upstream): creature = pool.</summary>
        public const uint Tiamox = 520064, TiamoxName = 9787;
        public static readonly (double X, double Y, double Z) TiamoxAt = (-830, 390.9, 110);
        /// <summary>The tame Tiamox of 1574 (a scene creature).</summary>
        public const uint TameTiamox = 800029;
        public static readonly ScenePosition TameAt = new(-797f, 391.8f, 74f);

        /// <summary>Painrox (World DB, upstream): creature = pool.</summary>
        public const uint Painrox = 520063;
        public static readonly (double X, double Y, double Z) PainroxAt = (550, 392.77, 350);

        /// <summary>The Atta Collector (World DB teleporter 550) and the Conscription Transport Terminal's pad (new).</summary>
        public const uint Collector = 550, Set5TerminalPad = 800030;
        /// <summary>The pad's id since the set 6 follow-up (ThunderheadSet6FollowUpV1, to-fix row 21).</summary>
        public const uint TerminalPad = 929;
        public const uint PadClass = 29648, LocalTeleporter = 1;
        public static readonly (double X, double Y, double Z) CollectorAt = (-563.5, 384.1, 340.2);
        /// <summary>Set 5's place of the pad (000500 writes it), on the player's line to Painrox (to-fix row 23).</summary>
        public static readonly (double X, double Y, double Z) Set5PadAt = (525, 391.64, 350);
        /// <summary>
        /// The pad's place since the set 6 follow-up (to-fix row 23): 75 m west of Painrox's pool, 15 m outside the 60 m he can
        /// be chased from home (BehaviorManager.MaxChaseDistance), so no corpse of his lies within its 2 m and the walk from it to
        /// him never comes back over it; the client floor 392.62 (flat 2.5 m round), the navmesh 393.04, a straight 75 m navmesh
        /// way to him, no hostile pool within 66 m (probe 2026-11-16).
        /// </summary>
        public static readonly (double X, double Y, double Z) PadAt = (475, 392.62, 350);
        public const string PadDescription = "Local Teleporter: Conscription Transport Terminal (1575)";

        /// <summary>Waypoint 325 "Eastern Rim (Control Point)": upstream's height and the client floor's.</summary>
        public const uint EasternRimWaypoint = 325;
        public const double WaypointUpstreamY = 369.4125, WaypointFloorY = 346.5;
        public static readonly (double X, double Z) WaypointAt = (624.668, 15.51612);

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {TameTiamox}, 'Tiamox - Thunderhead, tame (1574)', class_id, {Friendly}, level, max_hp, name_id, run_speed, " +
                         $"walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {Tiamox};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {TameTiamox}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {Tiamox};";
            yield return "INSERT INTO teleporter (id, class_id, type, description, pos_x, pos_y, pos_z, rotation, map_context_id) " +
                         $"VALUES ({Set5TerminalPad}, {PadClass}, {LocalTeleporter}, '{PadDescription}', {R(Set5PadAt.X)}, {R(Set5PadAt.Y)}, {R(Set5PadAt.Z)}, 0, {MapContextId});";
            yield return Link(Collector, Set5TerminalPad);
            yield return Link(Set5TerminalPad, Collector);
            yield return $"UPDATE teleporter SET pos_y = {R(WaypointFloorY)} WHERE id = {EasternRimWaypoint} AND map_context_id = {MapContextId} " +
                         $"AND ABS(pos_y - {R(WaypointUpstreamY)}) < 0.001;";
        }

        public static IEnumerable<string> Down()
        {
            yield return $"UPDATE teleporter SET pos_y = {R(WaypointUpstreamY)} WHERE id = {EasternRimWaypoint} AND map_context_id = {MapContextId} " +
                         $"AND ABS(pos_y - {R(WaypointFloorY)}) < 0.001;";
            yield return $"DELETE FROM local_teleporter_link WHERE from_teleporter_id = {Set5TerminalPad} AND to_teleporter_id = {Collector};";
            yield return $"DELETE FROM local_teleporter_link WHERE from_teleporter_id = {Collector} AND to_teleporter_id = {Set5TerminalPad};";
            yield return $"DELETE FROM teleporter WHERE id = {Set5TerminalPad};";
            yield return $"DELETE FROM creature_stat WHERE id = {TameTiamox};";
            yield return $"DELETE FROM creature WHERE id = {TameTiamox};";
        }

        private static string Link(uint from, uint to) =>
            $"INSERT INTO local_teleporter_link (from_teleporter_id, to_teleporter_id) VALUES ({from}, {to});";

        private static string R(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
