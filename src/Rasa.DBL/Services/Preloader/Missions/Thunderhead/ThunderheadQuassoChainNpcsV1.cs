using System.Collections.Generic;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;
    using Q = ThunderheadQuassoNpcsV1;

    /// <summary>
    /// The Thunderhead set 7 rows and places, for Headquarters' Quasso Station radio chain after Bug Em (Explosive Reinforcements
    /// 1411, Stopping the Unstoppable 1412, Barracks Sweep 1413, Missing Troops 1414), all in the squad instance 2105.
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-6 800000-800037). Set 7 uses 800038-800042:
    ///  - 800038 the Juggernaut (creature, stat), in the warehouse pools 800039 (Juggernaut Warehouse 01) and 800040 (02);
    ///  - 800041 Bane Stasis Room 04's pool (upstream has pools in rooms 01-03 only);
    ///  - 800042 Lt. Brown (creature, stat, look), a scene actor of 1414 (no pool).
    ///
    /// Sourced:
    ///  - The client map (2105, 1.0): uimapmarker staticmarkers 537/538 Juggernaut Warehouse 01/02, 533-536 Bane Stasis Room
    ///    01-04, 540 Quasso Infirmary; the room statics named on each place below.
    ///  - Name 9601 "Lt. Brown" (creaturenamelanguage). The client has no name for Sandra or Alex (1414's objectives 1, 2 only).
    ///  - TaRapedia Stopping the Unstoppable (0.5): the Kill Switches at {135, 308} and {-185, 353}. TaRapedia Missing Troops
    ///    (0.5): "All three prisoners are in the eastern bank of cells in the eastern section of the prison".
    ///  - Upstream's rows (World DB): pools 531754-531756 (Bane Stasis Rooms 03, 02, 01: Thrax Soldier 531101 2-3, Grenadier
    ///    531102 2, Technician 531103 1, respawn 120 s, radius 15-18); the Crucible Juggernaut 770041 (class 7722, level 42,
    ///    16,700 hit points).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - The Juggernaut a copy of 770041 at level 45; two in each warehouse (radius 6, respawn 300 s, the zone's bosses').
    ///  - Room 04's pool a copy of Room 03's (531754) on the room's floor.
    ///  - Lt. Brown a copy of Captain Flynn Harris' row and look (AFS, as Andrews), level 45.
    ///  - The places: below (each probed on the navmesh and the client floor; ThunderheadQuassoChainTests).
    /// </summary>
    public static class ThunderheadQuassoChainNpcsV1
    {
        public const uint Quasso = Q.Quasso;

        public const uint Juggernaut = 800038, JuggernautLevel = 45, JuggernautCopy = 770041;
        public const uint FirstWarehousePool = 800039, SecondWarehousePool = 800040, JuggernautsEach = 2, JuggernautRadius = 6;
        public const uint StasisRoom4Pool = 800041, StasisRoom3Pool = 531754, StasisRoom2Pool = 531755, StasisRoom1Pool = 531756;
        public const uint Brown = 800042, BrownName = 9601, BrownLevel = 45;
        public const uint NextFreeId = 800043;

        /// <summary>The warehouses' labels (uimapmarker 537, 538) and the Juggernaut pools on their floors.</summary>
        public static readonly ScenePosition FirstWarehouseAt = new(137.2f, 15.53f, 227.8f);
        public static readonly ScenePosition SecondWarehouseAt = new(-102f, 15.53f, 355.4f);
        public static readonly (double X, double Y, double Z) FirstJuggernautsAt = (137.2, 15.53, 227.8);
        public static readonly (double X, double Y, double Z) SecondJuggernautsAt = (-102, 15.53, 355.4);
        /// <summary>
        /// The Kill Switches on TaRapedia's {x, z}: the catwalk platforms (ArchBaneIndustrialChunnelCatwalkPlatform4MV01), on their
        /// client floor 24.71 (flat 2.5 m round; navmesh 24.77; probe 2026-11-16). The nearest hostile pools 44 m (531761) and 20.2 m
        /// (531764) off.
        /// </summary>
        public static readonly ScenePosition FirstKillSwitchAt = new(136.4f, 24.71f, 305.2f);
        public static readonly ScenePosition SecondKillSwitchAt = new(-180.2f, 24.71f, 356f);

        /// <summary>
        /// 1411: the Generator Control Panel at the observation room's north end; the middle landing pad. The panel on the room's
        /// flat client floor 44.02 (navmesh 44.31), 27 m from the nearest hostile pool (540186); the pad's marker on its floor 12.82
        /// (probe 2026-11-16).
        /// </summary>
        public static readonly ScenePosition GeneratorPanelAt = new(5f, 44.02f, -84f);
        public static readonly ScenePosition MiddlePadAt = new(8.4f, 12.82f, 13.4f);

        /// <summary>The stasis rooms' labels (uimapmarker 533-536) and Room 04's pool.</summary>
        public static readonly ScenePosition[] StasisRoomsAt =
        {
            new(-371.6f, -16.6f, 218.8f), new(-523.6f, -16.2f, 217.8f), new(-523.8f, -16.2f, 314.4f), new(-372f, -16.2f, 313.4f)
        };
        /// <summary>Room 04's pool on the room's client floor -17.33 (flat; navmesh -17.23; the label stands 1.1 m higher; probe 2026-11-16).</summary>
        public static readonly (double X, double Y, double Z) StasisRoom4PoolAt = (-376, -17.33, 309);

        /// <summary>1413: the poison in the infirmary (540), the Ventilation Control Receptor in the tunnels below Room 04.</summary>
        public static readonly ScenePosition PoisonAt = new(-447.2f, -9.29f, 147.8f);
        public static readonly ScenePosition ReceptorAt = new(-375.2f, -24f, 316f);
        /// <summary>Upstream's Thrax pool in the tunnels below Room 04 (531749, r 40): the receptor stands in its reach.</summary>
        public const uint ReceptorGuardPool = 531749;
        /// <summary>Upstream's Thrax pool in the infirmary (531751): the poison stands 3.9 m from its ground.</summary>
        public const uint PoisonGuardPool = 531751;

        /// <summary>
        /// 1414: the east prison chunnel (ArchBaneIndustrialChunnelStraight02Prison32mV02 at (-367.2, -49, 203.8)). The cells: the
        /// chunnel's raised east bank (client floor -45.51, x -359.5 .. -358, z 182-202; the walk from the floor -47.39 is on the
        /// client floor), the three prisoners in it; the kill switch and the cell door control on the chunnel's floor (flat -47.39,
        /// navmesh -47.03 .. -47.10). The nearest hostile pool (531756, Room 01's) 29-33 m (probe 2026-11-16).
        /// </summary>
        public static readonly ScenePosition SandraAt = new(-359f, -45.51f, 188f);
        public static readonly ScenePosition AlexAt = new(-359f, -45.51f, 194f);
        public static readonly ScenePosition BrownAt = new(-359f, -45.51f, 200f);
        public static readonly ScenePosition KillSwitchAt = new(-365f, -47.39f, 186f);
        public static readonly ScenePosition CellDoorAt = new(-362f, -47.39f, 198f);

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Juggernaut}, 'Juggernaut - Quasso Station, the warehouses (1412)', class_id, faction, {JuggernautLevel}, " +
                         "max_hp, name_id, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {JuggernautCopy};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Juggernaut}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {JuggernautCopy};";
            yield return Pool(FirstWarehousePool, FirstJuggernautsAt.X, FirstJuggernautsAt.Y, FirstJuggernautsAt.Z, Quasso, Juggernaut,
                JuggernautsEach, JuggernautsEach, Q.BossRespawnTenths, JuggernautRadius);
            yield return Pool(SecondWarehousePool, SecondJuggernautsAt.X, SecondJuggernautsAt.Y, SecondJuggernautsAt.Z, Quasso, Juggernaut,
                JuggernautsEach, JuggernautsEach, Q.BossRespawnTenths, JuggernautRadius);

            // Room 04: Room 03's pool (its creatures, counts, respawn, radius) on Room 04's floor.
            yield return "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
                         "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
                         "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
                         "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
                         $"SELECT {StasisRoom4Pool}, mode, anim_type, respown_time, {F(StasisRoom4PoolAt.X)}, {F(StasisRoom4PoolAt.Y)}, " +
                         $"{F(StasisRoom4PoolAt.Z)}, rotation, map_context_id, creature_1_Id, creature_1_min_count, creature_1_max_count, " +
                         "creature_2_Id, creature_2_min_count, creature_2_max_count, creature_3_Id, creature_3_min_count, creature_3_max_count, " +
                         "creature_4_Id, creature_4_min_count, creature_4_max_count, creature_5_Id, creature_5_min_count, creature_5_max_count, " +
                         $"creature_6_Id, creature_6_min_count, creature_6_max_count, radius FROM spawnpool WHERE id = {StasisRoom3Pool};";

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Brown}, 'Lt. Brown - Quasso Station, the prison (1414)', class_id, {Q.Friendly}, {BrownLevel}, {Q.HitPoints}, " +
                         $"{BrownName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {Q.Harris};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Brown}, slot_id, Class_id, color FROM creature_appearance WHERE id = {Q.Harris};";
            yield return Stat(Brown, Q.HitPoints, Q.Armor);
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id IN ({FirstWarehousePool}, {SecondWarehousePool}, {StasisRoom4Pool});";
            yield return $"DELETE FROM creature_stat WHERE id IN ({Juggernaut}, {Brown});";
            yield return $"DELETE FROM creature_appearance WHERE id = {Brown};";
            yield return $"DELETE FROM creature WHERE id IN ({Juggernaut}, {Brown});";
        }

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => new[] { Juggernaut, Brown };

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => new[] { FirstWarehousePool, SecondWarehousePool, StasisRoom4Pool };
    }
}
