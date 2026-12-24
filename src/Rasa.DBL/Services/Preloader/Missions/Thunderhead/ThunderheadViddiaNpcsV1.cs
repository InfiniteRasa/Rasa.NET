using System.Collections.Generic;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    /// <summary>
    /// The Thunderhead set 2 creatures, Ligo Thunderhead (map 1911), for the Viddia Syndicate Camp missions (Help You to Help Us
    /// 1226, Tracking Anklets 1225, Arming the Brann 1898, Scientific Salvage 1884): Zupa Yrun at the Viddia camp and Grundran
    /// by the downed dropship north-east of it new (the World DB has neither). Scientist Irial (510045, package 1379), Sigal
    /// Swona (510048, 2354) and Sigal Cisra (510047, 1390, Larai tower deck) are the World DB's, with the client's packages.
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999 the Thunderhead missions; set 1 800000-800005). Set 2 uses
    /// 800006-800008:
    ///  - 800006 Zupa Yrun (creature, creature_appearance, npc_package, spawn pool);
    ///  - 800007 Grundran (creature, creature_stat) and his pool 800008.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9189 "Zupa Yrun", 10308 "Grundran". Yrun gives Help You to Help Us
    ///    (TaRapedia, at Viddia Camp, 0.5); the client gives him no objective conversation (1226 goes by giver only): a
    ///    server-only package (his id), as Jacobs'. Grundran: "the Juggernaut named Grundran near a downed dropship to the north
    ///    of Viddia Outpost", "Very big Juggernaut in field to north shoot it down" (client 19458, 19291, 1.0).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Yrun a copy of Irial's row and look (class 7776, level 10, 1000 hit points, no creature_stat, friendly: every Brann NPC
    ///    of the World DB has that row and look), standing still, rotation 0, at (-6, 337.2, -426), 6.6 m north-west of Swona
    ///    in the camp: on the client's floor (337.11) and the navmesh, walked to from the camp's hospital (the spot north of
    ///    Irial and Swona at (-3, -424) is a navmesh island), nothing over the head, 295 m and more from every hostile pool
    ///    (probe of 2026-11-15).
    ///  - Grundran the Juggernaut boss class of the client, 24555 Vehicle_Bane_Juggernaut_Boss, with the World DB's row of that
    ///    class (Prototype Juggernaut 750026, Plateau: faction, speeds, weapon 750027, body/mind/spirit), level 44, 16700 hit
    ///    points and armour 300 (Crucible's Juggernaut 770041), no tint (no source for a colour). One alone at (535, 337.46,
    ///    -95), 37 m west of the black box at the wreck: the map's only downed dropship statics (3767 at (581.2, 338.2, -77.9),
    ///    3753 at (566.8, 343.1, -105.9)) lie north-east of the camp, not north (deviation). 55 m from the declared base-to-E-104
    ///    route, 72 m from its navmesh walk, 180 m and more from every hostile pool (probe of 2026-11-15). Respawn 3000 tenths
    ///    = 300 s (Juroaz's).
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copies are INSERT ... SELECT); Down takes out only these rows.
    /// </summary>
    public static class ThunderheadViddiaNpcsV1
    {
        public const uint MapContextId = ThunderheadMissionDataV1.MapContextId;

        public const uint Yrun = 800006, YrunName = 9189, YrunPackage = 800006;
        public const uint Grundran = 800007, GrundranName = 10308, GrundranPool = 800008;
        public const uint GrundranClass = 24555;        // Vehicle_Bane_Juggernaut_Boss
        public const uint GrundranLevel = 44, GrundranHitPoints = 16700, GrundranArmor = 300;
        public const uint GrundranRespawnTenths = 3000; // 300 s, as Juroaz
        public const uint NextFreeId = 800009;

        /// <summary>The upstream rows used: Scientist Irial (Viddia), the Prototype Juggernaut (Plateau, class 24555).</summary>
        public const uint Irial = 510045, PrototypeJuggernaut = 750026;

        /// <summary>The Viddia and Larai NPCs (World DB pools, creature = pool) and their packages (client objectiveconversation).</summary>
        public const uint Swona = 510048, Cisra = 510047;
        public const uint IrialPackage = 1379, SwonaPackage = 2354, CisraPackage = 1390;

        public static readonly (double X, double Y, double Z) YrunAt = (-6, 337.2, -426);
        public static readonly (double X, double Y, double Z) GrundranAt = (535, 337.46, -95);

        /// <summary>Where the World DB's NPCs stand (the pools' single floats as the rows hold them).</summary>
        public static readonly (double X, double Y, double Z) IrialAt = (1.899999976158142, 337.21, -431.3999938964844);
        public static readonly (double X, double Y, double Z) SwonaAt = (-1.7999999523162842, 337.21, -431.3999938964844);
        public static readonly (double X, double Y, double Z) CisraAt = (-533.9000244140625, 380.45, -199.39999389648438);

        public static (double X, double Y, double Z) At(uint pool) => pool switch
        {
            Yrun => YrunAt,
            GrundranPool => GrundranAt,
            Irial => IrialAt,
            Swona => SwonaAt,
            Cisra => CisraAt,
            _ => ThunderheadSubstationNpcsV1.At(pool)
        };

        // Older Viddia worlds copied the Prototype before it gained mortars and a blackhole.
        // Set 2 keeps those two slots empty so a fresh world and an upgrade have the same rollback.
        private const string GrundranRow = " WHERE id = 800007 AND class_id = 24555 AND name_id = 10308 AND action1 = 750027";
        internal const string AddGrundranAttacks =
            "UPDATE creature SET action2 = 790001, action3 = 790002" + GrundranRow +
            " AND action2 = 0 AND action3 = 0" +
            " AND EXISTS (SELECT 1 FROM creature_action WHERE id = 790001 AND action_id = 244 AND action_arg_id = 2)" +
            " AND EXISTS (SELECT 1 FROM creature_action WHERE id = 790002 AND action_id = 493 AND action_arg_id = 1);";
        internal const string RemoveGrundranAttacks =
            "UPDATE creature SET action2 = 0, action3 = 0" + GrundranRow + " AND action2 = 790001 AND action3 = 790002;";

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Yrun}, 'Zupa Yrun - Thunderhead, Viddia Syndicate Camp (1226)', class_id, faction, level, max_hp, " +
                         $"{YrunName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {Irial};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Yrun}, slot_id, Class_id, color FROM creature_appearance WHERE id = {Irial};";
            yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({Yrun}, {YrunPackage}, 'Zupa Yrun (1226)');";
            yield return Pool(Yrun, YrunAt.X, YrunAt.Y, YrunAt.Z, MapContextId, Yrun, 1, 1, 20, 0);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Grundran}, 'Grundran - Thunderhead, by the downed dropship (1884)', {GrundranClass}, faction, " +
                         $"{GrundranLevel}, {GrundranHitPoints}, {GrundranName}, run_speed, walk_speed, action1, 0, 0, " +
                         $"action4, action5, action6, action7, action8 FROM creature WHERE id = {PrototypeJuggernaut};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Grundran}, body, mind, spirit, {GrundranHitPoints}, {GrundranArmor} FROM creature_stat WHERE id = {PrototypeJuggernaut};";
            yield return Pool(GrundranPool, GrundranAt.X, GrundranAt.Y, GrundranAt.Z, MapContextId, Grundran, 1, 1, GrundranRespawnTenths, 0);
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id IN ({Yrun}, {GrundranPool});";
            yield return $"DELETE FROM npc_package WHERE id = {Yrun};";
            yield return $"DELETE FROM creature_stat WHERE id = {Grundran};";
            yield return $"DELETE FROM creature_appearance WHERE id = {Yrun};";
            yield return $"DELETE FROM creature WHERE id IN ({Yrun}, {Grundran});";
        }

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => new[] { Yrun, Grundran };

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => new[] { Yrun, GrundranPool };
    }
}
