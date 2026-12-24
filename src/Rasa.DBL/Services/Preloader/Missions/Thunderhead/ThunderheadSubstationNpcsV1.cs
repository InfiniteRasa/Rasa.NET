using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    /// <summary>
    /// The Thunderhead set 1 creatures, Ligo Thunderhead (map 1911), for the AFS Substation E-104 chain (Babysitting 1560,
    /// Feeling Pressure 1564, Showing Off 1565, Spy On Something 1562, Get Out and Stay Out 1566): Captain Jacobs at Thunderhead
    /// Base and Juroaz west of E-104 new (the World DB has neither), three Thrax pools round E-104 (the World DB has no hostile
    /// pool within 360 m of it: triage), and Captain Sera Karter's package (Ashen Desert set 2's row) set to the client's.
    ///
    /// Id block (triage 2026-11-14: no row of the World DB and no constant of the code uses 800000-809999): the Thunderhead
    /// missions take 800000-800999, set 1 800000-800039. Set 1 uses 800000-800005:
    ///  - 800000 Captain Jacobs (creature, creature_appearance, creature_stat, npc_package, spawn pool);
    ///  - 800001 Juroaz (creature, creature_stat) and his pool 800002;
    ///  - 800003, 800004, 800005 the Thrax pools (the World DB's Thunderhead Thrax row 531101, no new creature).
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9197 "Captain Jacobs", 9756 "Juroaz", 355 "Thrax Soldier Mark VI" (the
    ///    World DB's "Thrax Soldier - Thunderhead" 531101 carries it). Packages (client objectiveconversation, 1.0): (1566,1) 1413
    ///    Karter; Howry 1395, MacGruber 1393, Dempster 1396 (the World DB's rows have them). The client gives Jacobs no objective
    ///    conversation (1560 goes by giver only): a server-only package (his id), as Ashen's Ames.
    ///  - Places: Jacobs "Thunderhead Base", level 45, loc 719, 376, -454 (TaRapedia Captain Jacobs, 0.5); Juroaz "Thrax
    ///    Soldier", "Patrols west of AFS Substation E-104" (Ellatha boss NPC 112, no level, no loc, 0.5) and "the Thrax named
    ///    Juroaz who roams near E104", "the squad leader of those hateful Bane outside E104" (client 14328, 14324, 1.0); the
    ///    Thrax "that surround E104" (client 14320), 12 kills (TaRapedia Feeling Pressure "Thrax Soldiers killed x/12", 0.5).
    ///  - Juroaz in BossTitles' Thunderhead list (name 9756): his kill counts for Thunderhead Hero with nothing else changed.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Jacobs a copy of Captain Flynn Harris' row and look (AFS, class 3846), level 45 (TaRapedia), 4500 hit points and armour
    ///    300 (as Ashen's quest NPCs), friendly, standing still, rotation 0. His place: the base's ground floor at (700, -475),
    ///    under TaRapedia's loc, which is on the catwalk deck 43 m up (y 382): the deck is reached only over the base's local
    ///    teleporters (upstream C31: none of them is placed on the live server) and the client-floor walk to it from the
    ///    services waypoint 85 fails (probe of 2026-11-15). On the client's floor and the navmesh, nothing over the head, seen
    ///    from 16 of 16 places 2 m round it, walked to on the client floor from waypoint 85, 30 m from the crafting vendor.
    ///  - Juroaz the Ashen Desert Overseers' row (Overseer Mitecht 520004: class 10504 Bane_Thrax_Soldier_Rifle_Boss), as Ashen's
    ///    Jirex: level 44, 4900 hit points, armour 420. One alone at (630, 525), on the open valley floor 280 m west of E-104's
    ///    entrance, 108 m and more from every other hostile pool, respawn 3000 tenths = 300 s (Ashen's boss respawn). He stands
    ///    at his pool (no beat: decision D4; Ellatha's "patrols" is not built).
    ///  - The Thrax: three pools of three of 531101 (level 40, the zone's own Thrax), radius 0 (rings round the point, as Ashen's
    ///    Atta), respawn 1200 tenths = 120 s (the Thunderhead Thrax camps' own 1200), in the valley west of E-104's entrance:
    ///    800003 (795, 420), 800004 (720, 465), 800005 (690, 405); 67 m and more apart, each on the main navmesh region with the
    ///    ground 7 m round it, 126 m and more from the entrance (probe of 2026-11-15).
    ///
    /// Karter's package (Ashen Desert set 2, AshenMaunaBarrensNpcsV1, 790042): her server-only 790042 becomes the client's 1413,
    /// the package of 1566's report (objectiveconversation (1566,1) 1413, text 14384), so the client shows her text. No trigger
    /// and no scene names 790042 (her Ashen missions 1245 and 1247 go by giver and receiver: World DB, 2026-11-15), and the
    /// client gives 1413 no other conversation. Down puts 790042 back while she still has 1413.
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copies are INSERT ... SELECT); Down takes out only these rows.
    /// </summary>
    public static class ThunderheadSubstationNpcsV1
    {
        public const uint MapContextId = ThunderheadMissionDataV1.MapContextId;
        public const uint HitPoints = 4500, Armor = 300, Friendly = 1;

        public const uint Jacobs = 800000, JacobsName = 9197, JacobsPackage = 800000, JacobsLevel = 45;
        public const uint Juroaz = 800001, JuroazName = 9756, JuroazPool = 800002;
        public const uint JuroazClass = 10504;          // Bane_Thrax_Soldier_Rifle_Boss, the Ashen Overseers' class (as Ashen's Jirex)
        public const uint JuroazLevel = 44, JuroazHitPoints = 4900, JuroazArmor = 420;
        public const uint JuroazRespawnTenths = 3000;   // 300 s (Ashen fix F's boss respawn, ESTIMATE)
        public const uint NextFreeId = 800006;

        /// <summary>The World DB's Thunderhead Thrax (Bane_Thrax_Soldier_Pistol_NoBeaminBirth, level 40, name 355 Thrax Soldier Mark VI).</summary>
        public const uint Thrax = 531101;
        public const uint ThraxCount = 3, ThraxRespawnTenths = 1200, ThraxRadius = 0;

        /// <summary>The upstream rows used: Captain Flynn Harris (AFS, Ashen Desert), Overseer Mitecht (the Overseers' row).</summary>
        public const uint Harris = 510008, Mitecht = 520004;

        /// <summary>The E-104 NPCs (World DB pools, creature = pool): Captain Howry, Corporal MacGruber, Sergeant Dempster, and their packages.</summary>
        public const uint Howry = 510039, MacGruber = 510041, Dempster = 510046;
        public const uint HowryPackage = 1395, MacGruberPackage = 1393, DempsterPackage = 1396;

        /// <summary>Captain Sera Karter at Shadow's Edge Post (Ashen Desert set 2), her package before and now.</summary>
        public const uint Karter = 790042, KarterOldPackage = 790042, KarterPackage = 1413;
        public const uint AshenDesert = 1734;

        public static readonly (double X, double Y, double Z) JacobsAt = (700, 339.27, -475);
        public static readonly (double X, double Y, double Z) JuroazAt = (630, 407.9, 525);

        /// <summary>The Thrax pools round E-104: pool, centre.</summary>
        public static readonly (uint Pool, (double X, double Y, double Z) At)[] ThraxPools =
        {
            (800003, (795, 432.94, 420)),
            (800004, (720, 413.32, 465)),
            (800005, (690, 403.38, 405))
        };

        /// <summary>Where the E-104 NPCs stand (World DB, the pools' single floats as the rows hold them).</summary>
        public static readonly (double X, double Y, double Z) HowryAt = (955.2999877929688, 440.6000061035156, 455.20001220703125);
        public static readonly (double X, double Y, double Z) MacGruberAt = (953.2999877929688, 440.6000061035156, 458.70001220703125);
        public static readonly (double X, double Y, double Z) DempsterAt = (953.2999877929688, 440.6000061035156, 451.70001220703125);
        /// <summary>Where Karter stands on Ashen Desert (AshenMaunaBarrensNpcsV1.KarterAt).</summary>
        public static readonly (double X, double Y, double Z) KarterAt = (-112, 296.19, -748);

        public static (double X, double Y, double Z) At(uint pool) => pool switch
        {
            Jacobs => JacobsAt,
            JuroazPool => JuroazAt,
            Howry => HowryAt,
            MacGruber => MacGruberAt,
            Dempster => DempsterAt,
            Karter => KarterAt,
            _ => ThraxPools.Single(entry => entry.Pool == pool).At
        };

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Jacobs}, 'Captain Jacobs - Thunderhead, Thunderhead Base (1560)', class_id, {Friendly}, {JacobsLevel}, " +
                         $"{HitPoints}, {JacobsName}, 0, 0, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {Harris};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Jacobs}, slot_id, Class_id, color FROM creature_appearance WHERE id = {Harris};";
            yield return Stat(Jacobs, HitPoints, Armor);
            yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({Jacobs}, {JacobsPackage}, 'Captain Jacobs (1560)');";
            yield return Pool(Jacobs, JacobsAt.X, JacobsAt.Y, JacobsAt.Z, MapContextId, Jacobs, 1, 1, 20, 0);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Juroaz}, 'Juroaz - Thunderhead, west of E-104 (1565)', {JuroazClass}, faction, {JuroazLevel}, " +
                         $"{JuroazHitPoints}, {JuroazName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, " +
                         $"action7, action8 FROM creature WHERE id = {Mitecht};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Juroaz}, body, mind, spirit, {JuroazHitPoints}, {JuroazArmor} FROM creature_stat WHERE id = {Mitecht};";
            yield return Pool(JuroazPool, JuroazAt.X, JuroazAt.Y, JuroazAt.Z, MapContextId, Juroaz, 1, 1, JuroazRespawnTenths, 0);

            foreach (var (pool, at) in ThraxPools)
                yield return Pool(pool, at.X, at.Y, at.Z, MapContextId, Thrax, ThraxCount, ThraxCount, ThraxRespawnTenths, ThraxRadius);

            yield return $"UPDATE npc_package SET package_id = {KarterPackage} WHERE id = {Karter} AND package_id = {KarterOldPackage};";
        }

        public static IEnumerable<string> Down()
        {
            yield return $"UPDATE npc_package SET package_id = {KarterOldPackage} WHERE id = {Karter} AND package_id = {KarterPackage};";
            var pools = string.Join(", ", ThraxPools.Select(pool => pool.Pool.ToString(CultureInfo.InvariantCulture)));
            yield return $"DELETE FROM spawnpool WHERE id IN ({pools});";
            yield return $"DELETE FROM spawnpool WHERE id IN ({Jacobs}, {JuroazPool});";
            yield return $"DELETE FROM npc_package WHERE id = {Jacobs};";
            yield return $"DELETE FROM creature_stat WHERE id IN ({Jacobs}, {Juroaz});";
            yield return $"DELETE FROM creature_appearance WHERE id = {Jacobs};";
            yield return $"DELETE FROM creature WHERE id IN ({Jacobs}, {Juroaz});";
        }

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => new[] { Jacobs, Juroaz };

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => new[] { Jacobs, JuroazPool }.Concat(ThraxPools.Select(pool => pool.Pool)).ToArray();
    }
}
