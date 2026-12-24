using System.Collections.Generic;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;

    /// <summary>
    /// The Thunderhead set 3 creatures, Ligo Thunderhead (map 1911), for the rest of the Viddia / Larai chain (Bait and Destroy
    /// 1227, Core of the Problem 1228, Rotten to the Core 1230, Where's Rein? 1233), and a delta on set 2's Zupa Yrun (migration
    /// 20271115000200, live; ThunderheadViddiaNpcsV1 stays as it is):
    ///  - Yrun's package becomes the client's 1378 (objectiveconversation (1233,2) gives Yrun's talk on 1378; set 2 had his id
    ///    800006, server only, as no set 2 mission talks to him);
    ///  - Yrun moves from (-6, 337.2, -426) to YrunNow (to-fix row 7, real client 2026-11-15: from (-8, -434), (-7, -429.5) and
    ///    (-6, -421) the client said "You cannot see your target from here", pm 274; he talked only from the west (-11, -426)).
    ///  - new: Sigal Nuren at the Viddia camp and the Warden Abomination at TaRapedia's place west of the camp.
    /// Zupar Dyro (510049, package 1380, the Larai tower's deck) is the World DB's.
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-2 800000-800008). Set 3 uses 800009-800011:
    ///  - 800009 Sigal Nuren (creature, creature_appearance, npc_package, spawn pool);
    ///  - 800010 the Warden Abomination (creature, creature_stat) and its pool 800011.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9188 "Sigal Nuren", 6770 "Warden Abomination". Packages (client
    ///    objectiveconversation, 1.0): 1377 Nuren (1233,3), 1378 Yrun (1233,2), 1380 Dyro (1230,1 and 1233,5).
    ///  - The Abomination: TaRapedia Bait and Destroy "Found at -420, 350, -450" (0.5; the ground there is 350.68, so the
    ///    middle number is the height); "Warden Bot augmented with organic tissue" (client 9704). Ellatha's boss page: "Roams
    ///    around by the western exit to Crucible" (0.5, vague; not used: TaRapedia's place is the more exact).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Nuren a copy of Irial's row and look (as Yrun, D12), standing still at NurenAt in the camp.
    ///  - YrunNow and NurenAt: on the main navmesh and the client floor, seen by the client's sight rule
    ///    (MarshesClientFloorTests.ClientSees) from all eight sides at 2-5 m (probe of 2026-11-15; the old place fails it from
    ///    the north and north-east, as in the real client); both 295 m and more from every hostile pool.
    ///  - The Abomination: the client's Warden Bot boss class 10315 (Creature_Prison_Bot_Warden_Boss, Crucible's Headsman's) on
    ///    the World DB's Thunderhead Warden Bot row (540001: faction, speeds, weapons, body/mind/spirit); level 44, 16700 hit
    ///    points, armour 300 (as Grundran, D13); no tint (no colour source). Alone, standing (radius 0; Ellatha's roaming not
    ///    built, as D4), respawn 300 s. 300 m and more from every hostile pool.
    ///
    /// Plain SQL, valid on SQLite and MySQL; the inserts guarded on their keys, the UPDATEs on the rows' stored values (a second
    /// run changes nothing); Down takes out the new rows and puts Yrun's package and place back.
    /// </summary>
    public static class ThunderheadViddiaChainNpcsV1
    {
        public const uint MapContextId = ThunderheadMissionDataV1.MapContextId;

        public const uint Nuren = 800009, NurenName = 9188, NurenPackage = 1377;
        public const uint Abomination = 800010, AbominationName = 6770, AbominationPool = 800011;
        public const uint AbominationClass = 10315;     // Creature_Prison_Bot_Warden_Boss
        public const uint AbominationLevel = 44, AbominationHitPoints = 16700, AbominationArmor = 300;
        public const uint AbominationRespawnTenths = 3000;  // 300 s, as Grundran
        public const uint NextFreeId = 800012;

        /// <summary>The upstream rows used: the Thunderhead Warden Bot (540001).</summary>
        public const uint WardenBot = 540001;

        /// <summary>Yrun's package: set 2's server-only one (his id) and the client's.</summary>
        public const uint YrunPackageBefore = V.YrunPackage, YrunPackage = 1378;

        /// <summary>Yrun's place: set 2's and now.</summary>
        public static readonly (double X, double Y, double Z) YrunBefore = V.YrunAt, YrunNow = (-12, 337.25, -428);

        public static readonly (double X, double Y, double Z) NurenAt = (-14, 337.2, -436);
        public static readonly (double X, double Y, double Z) AbominationAt = (-420, 350.68, -450);

        /// <summary>Zupar Dyro on the Larai tower's deck (World DB pool 510049, its single floats).</summary>
        public const uint Dyro = 510049, DyroPackage = 1380;
        public static readonly (double X, double Y, double Z) DyroAt = (-533.9000244140625, 380.6000061035156, -206.39999389648438);

        public static (double X, double Y, double Z) At(uint pool) => pool switch
        {
            V.Yrun => YrunNow,
            Nuren => NurenAt,
            AbominationPool => AbominationAt,
            Dyro => DyroAt,
            _ => V.At(pool)
        };

        public static IEnumerable<string> Up()
        {
            yield return $"UPDATE npc_package SET package_id = {YrunPackage} WHERE id = {V.Yrun} AND package_id = {YrunPackageBefore};";
            yield return Move(YrunBefore, YrunNow);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Nuren}, 'Sigal Nuren - Thunderhead, Viddia Syndicate Camp (1228, 1233)', class_id, faction, level, max_hp, " +
                         $"{NurenName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {V.Irial};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Nuren}, slot_id, Class_id, color FROM creature_appearance WHERE id = {V.Irial};";
            yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({Nuren}, {NurenPackage}, 'Sigal Nuren (1233)');";
            yield return Pool(Nuren, NurenAt.X, NurenAt.Y, NurenAt.Z, MapContextId, Nuren, 1, 1, 20, 0);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Abomination}, 'Warden Abomination - Thunderhead, west of Viddia (1227, 1233)', {AbominationClass}, faction, " +
                         $"{AbominationLevel}, {AbominationHitPoints}, {AbominationName}, run_speed, walk_speed, action1, action2, action3, " +
                         $"action4, action5, action6, action7, action8 FROM creature WHERE id = {WardenBot};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Abomination}, body, mind, spirit, {AbominationHitPoints}, {AbominationArmor} FROM creature_stat WHERE id = {WardenBot};";
            yield return Pool(AbominationPool, AbominationAt.X, AbominationAt.Y, AbominationAt.Z, MapContextId, Abomination, 1, 1, AbominationRespawnTenths, 0);
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id IN ({Nuren}, {AbominationPool});";
            yield return $"DELETE FROM npc_package WHERE id = {Nuren};";
            yield return $"DELETE FROM creature_stat WHERE id = {Abomination};";
            yield return $"DELETE FROM creature_appearance WHERE id = {Nuren};";
            yield return $"DELETE FROM creature WHERE id IN ({Nuren}, {Abomination});";
            yield return Move(YrunNow, YrunBefore);
            yield return $"UPDATE npc_package SET package_id = {YrunPackageBefore} WHERE id = {V.Yrun} AND package_id = {YrunPackage};";
        }

        /// <summary>Yrun's pool from <paramref name="from"/> to <paramref name="to"/>, only where it stands at <paramref name="from"/>.</summary>
        private static string Move((double X, double Y, double Z) from, (double X, double Y, double Z) to) =>
            $"UPDATE spawnpool SET pos_x = {F(to.X)}, pos_y = {F(to.Y)}, pos_z = {F(to.Z)} WHERE id = {V.Yrun} " +
            $"AND ABS(pos_x - {F(from.X)}) < 0.01 AND ABS(pos_y - {F(from.Y)}) < 0.01 AND ABS(pos_z - {F(from.Z)}) < 0.01;";

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => new[] { Nuren, Abomination };

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => new[] { Nuren, AbominationPool };
    }
}
