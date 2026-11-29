using System.Collections.Generic;
using System.Linq;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Q = ThunderheadQuassoNpcsV1;

    /// <summary>
    /// The Thunderhead set 8 rows, for the Rivasa Atta Colony missions (Operation Sledgehammer 1424, Slam the Door Closed 1425,
    /// Anthill Exterminator 1426, Destination Nowhere 1427). Rivasa Atta Colony is map 2112 adv_arieki_ligo_thunderhead_
    /// rivasaattacolony, a squad instance (SquadInstancePolicies; client gamecontext level 41-44), entered from Ligo Thunderhead by
    /// map_link 91 at (-955.0, 390.0, 111.8); its arrival (map_link 120) is (36.8, 152.1, -453.9). The World DB has none of the
    /// four Black Cat officers, no Atta Imperial Guard and no General Zothgar in the colony.
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-7 800000-800042). Set 8 uses 800043-800050:
    ///  - 800043 Colonel Pfund, 800044 Major Sharman, 800045 Lt. Colonel Kundla, 800046 Captain Westhead (creature, stat, look,
    ///    package, pool each);
    ///  - 800047 the Atta Imperial Guard and its pool 800048; 800049 General Zothgar and his pool 800050.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9567 "Colonel Pfund", 9568 "Major Sharman", 9569 "Lt. Colonel Kundla", 9570
    ///    "Captain Westhead", 9952 "Atta Imperial Guard", 9949 "General Zothgar" (1424's counter 12390 "General Zothgar
    ///    Killed"). The client gives none of the four a package (no objectiveconversation for 1424-1427): server-only packages
    ///    (their ids), as Jacobs'.
    ///  - TaRapedia (0.5): each officer gives his mission "at Rivasa Atta Colony"; Pfund (1424's offer 12348): "Black Cat is my
    ///    commando squadron ... Take some of my girls with you".
    ///  - The colony's map (the client .map and uimapmarker staticmarkers, 1.0): the arrival room TerraAriekiCavernInstance16mV01 at
    ///    (36, 152, -460); label 143 "Queen's Chamber" at (-62.6, 64.6, 395.2) and the throne
    ///    ArchAttaThroneV01 at (-38.5, 67, 392.5).
    ///  - Upstream's rows (World DB): the Atta Imperial Guard of the Bane Conscription Facility (520002, class 22627, level 44,
    ///    4,900 hit points); Overseer Mitecht (520004, the Thrax boss class 10504, level 44, as set 6's Jrigarax).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Pfund and Westhead copies of Ida Hayner's row and look (the female AFS class: "my girls"), Sharman and Kundla of Captain
    ///    Flynn Harris'; level 44; in the arrival room (each on the navmesh and the client floor, seen from all four sides;
    ///    ThunderheadRivasaTests).
    ///  - The Guard a copy of 520002 (its class, actions and stats; a row of its own, so an Ashen kill does not count for 1424);
    ///    Zothgar Mitecht's row at level 44, 4,900 hit points, armour 420. Each alone in his pool (radius 0) in the Queen's
    ///    Chamber, respawn 300 s (the zone's bosses').
    /// </summary>
    public static class ThunderheadRivasaNpcsV1
    {
        public const uint Thunderhead = ThunderheadMissionDataV1.MapContextId;
        public const uint Rivasa = 2112;                // adv_arieki_ligo_thunderhead_rivasaattacolony, a squad instance
        public const uint Friendly = ThunderheadSubstationNpcsV1.Friendly;
        public const uint HitPoints = ThunderheadSubstationNpcsV1.HitPoints, Armor = ThunderheadSubstationNpcsV1.Armor;
        public const uint OfficerLevel = 44;

        public const uint Pfund = 800043, PfundName = 9567;
        public const uint Sharman = 800044, SharmanName = 9568;
        public const uint Kundla = 800045, KundlaName = 9569;
        public const uint Westhead = 800046, WestheadName = 9570;
        public const uint Guard = 800047, GuardName = 9952, GuardPool = 800048, GuardLevel = 44, GuardCopy = 520002;
        public const uint Zothgar = 800049, ZothgarName = 9949, ZothgarPool = 800050, ZothgarLevel = 44;
        public const uint ZothgarHitPoints = 4900, ZothgarArmor = 420;
        public const uint BossRespawnTenths = Q.BossRespawnTenths;
        public const uint NextFreeId = 800051;

        /// <summary>Map link 120 (World DB): the arrival in the colony from Ligo Thunderhead's door (map_link 91).</summary>
        public static readonly (double X, double Y, double Z) ArrivalAt = (36.8221, 152.1395, -453.9412);
        public static readonly (double X, double Y, double Z) DoorAt = (-955.0184, 390.0408, 111.8128);

        /// <summary>
        /// The officers in the arrival room, 8-12 m from the arrival, on its floor (152.50) and its north step (154.43), each on
        /// the arrival's navmesh region (the room's raised terraces at 156.06 are not walked to: a knee-high edge, probe 2026-11-16).
        /// </summary>
        public static readonly (double X, double Y, double Z) PfundAt = (31, 152.5, -461);
        public static readonly (double X, double Y, double Z) KundlaAt = (41, 152.5, -461);
        public static readonly (double X, double Y, double Z) SharmanAt = (31, 154.43, -444);
        public static readonly (double X, double Y, double Z) WestheadAt = (41, 154.43, -444);

        /// <summary>The Guard before the throne, Zothgar at the chamber's north end (the client floor).</summary>
        public static readonly (double X, double Y, double Z) GuardAt = (-48, 67.05, 402);
        public static readonly (double X, double Y, double Z) ZothgarAt = (-56, 66.93, 416);

        /// <summary>The officers: id, comment (under 50), the row they copy, name, place.</summary>
        public static readonly (uint Id, string Comment, uint Copy, uint Name, (double X, double Y, double Z) At)[] Officers =
        {
            (Pfund, "Colonel Pfund - Rivasa (1424)", Q.IdaHayner, PfundName, PfundAt),
            (Sharman, "Major Sharman - Rivasa (1427)", Q.Harris, SharmanName, SharmanAt),
            (Kundla, "Lt. Colonel Kundla - Rivasa (1425)", Q.Harris, KundlaName, KundlaAt),
            (Westhead, "Captain Westhead - Rivasa (1426)", Q.IdaHayner, WestheadName, WestheadAt)
        };

        public static IEnumerable<string> Up()
        {
            foreach (var (id, comment, copy, name, at) in Officers)
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                             "action1, action2, action3, action4, action5, action6, action7, action8) " +
                             $"SELECT {id}, '{comment}', class_id, {Friendly}, {OfficerLevel}, {HitPoints}, {name}, 0, 0, " +
                             $"action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {copy};";
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                             $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {copy};";
                yield return Stat(id, HitPoints, Armor);
                yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({id}, {id}, '{comment}');";
                yield return Pool(id, at.X, at.Y, at.Z, Rivasa, id, 1, 1, 20, 0);
            }

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Guard}, 'Atta Imperial Guard - Rivasa (1424)', class_id, faction, {GuardLevel}, max_hp, {GuardName}, " +
                         $"run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {GuardCopy};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Guard}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {GuardCopy};";
            yield return Pool(GuardPool, GuardAt.X, GuardAt.Y, GuardAt.Z, Rivasa, Guard, 1, 1, BossRespawnTenths, 0);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Zothgar}, 'General Zothgar - Rivasa (1424)', {Q.JrigaraxClass}, faction, {ZothgarLevel}, {ZothgarHitPoints}, " +
                         $"{ZothgarName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {Q.Mitecht};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Zothgar}, body, mind, spirit, {ZothgarHitPoints}, {ZothgarArmor} FROM creature_stat WHERE id = {Q.Mitecht};";
            yield return Pool(ZothgarPool, ZothgarAt.X, ZothgarAt.Y, ZothgarAt.Z, Rivasa, Zothgar, 1, 1, BossRespawnTenths, 0);
        }

        public static IEnumerable<string> Down()
        {
            var officers = string.Join(", ", Officers.Select(row => row.Id));
            yield return $"DELETE FROM spawnpool WHERE id IN ({officers}, {GuardPool}, {ZothgarPool});";
            yield return $"DELETE FROM npc_package WHERE id IN ({officers});";
            yield return $"DELETE FROM creature_stat WHERE id IN ({officers}, {Guard}, {Zothgar});";
            yield return $"DELETE FROM creature_appearance WHERE id IN ({officers});";
            yield return $"DELETE FROM creature WHERE id IN ({officers}, {Guard}, {Zothgar});";
        }

        /// <summary>Where a pooled creature of set 8 stands.</summary>
        public static (double X, double Y, double Z) At(uint pool) => pool switch
        {
            GuardPool => GuardAt,
            ZothgarPool => ZothgarAt,
            _ => Officers.Single(row => row.Id == pool).At
        };

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => Officers.Select(row => row.Id).Append(Guard).Append(Zothgar).ToArray();

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => Officers.Select(row => row.Id).Append(GuardPool).Append(ZothgarPool).ToArray();
    }
}
