using System.Collections.Generic;
using System.Linq;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    /// <summary>
    /// The Thunderhead set 6 creatures, for the Quasso Station missions (Bug Em 1391, Help Bug Em 1578, Kill the Crustie 1415,
    /// The Other Cell 1454). Quasso Station is map 2105 adv_arieki_ligo_thunderhead_quassostation, a squad instance
    /// (SquadInstancePolicies; client gamecontext level 44-46), entered from Ligo Thunderhead by map_link 90 at (-104.1, 435.6,
    /// 705.5). The new rows: Communications Officer Andrews at Thunderhead Base, next to Commander Jawan (Ashen set 20's 790671),
    /// and in Quasso Station Field Medic Lacey, the Dying Forean Prisoner, the Bane Communications Tech and Jrigarax, the Thrax
    /// Lieutenant. The World DB has none of them.
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-5 800000-800030). Set 6 uses 800031-800037:
    ///  - 800031 Andrews, 800032 Lacey, 800033 the Dying Forean Prisoner (creature, stat, package, pool each; Andrews and Lacey a
    ///    look too);
    ///  - 800034 the Bane Communications Tech and his pool 800035; 800036 Jrigarax and his pool 800037.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9526 "Communications Officer Andrews", 9558 "Field Medic Lacey", 9729 "Dying
    ///    Forean Prisoner", 9527 "Bane Communications Tech", 9555 "Jrigarax". Packages (client objectiveconversation, 1.0): 1647
    ///    Andrews (1391,1 and 1454,2), 1676 Lacey (1391,5 and 1578,5), 1648 Jawan (1415,2). The client gives the prisoner no
    ///    package: his package is server-only (his id), as Jacobs'.
    ///  - TaRapedia Bug Em (0.5): "talk to Communications Officer Andrews (just next to Commander Jawan)". TaRapedia Kill the
    ///    Crustie (0.5): "several waves of assorted Bane before Jrigarax appears" (he is the Thrax Lieutenant of the client's
    ///    texts 12225/12226; indicator 208 "Thrax Lieutenant"). Client 12282 (1.0), Lacey: "I am not going any further than
    ///    this. So if you need my assistance you had better just get your butt back up here to me."
    ///  - The station's map (the client .map, 1.0): the arrival hall at y 46 (map_link 116, with upstream's hospital 500058 and
    ///    entrance NPC 500059); the yard at y 12-16; ArchBaneIndustrialEntranceV01 at (-7, 15, 100), the facility's door; the top
    ///    floor's console room (consoles round (-160, 24-31, 322), ArchBaneIndustrialChunnelStraight02OverlookEnclosedV01 at
    ///    (-153.9, 23.6, 326.6)); the deep control room ArchBaneIndustrialRoomControl24mV08 at (-423.2, -49, 188); the prison
    ///    chunnel ArchBaneIndustrialChunnelStraight02Prison32mV03 at (-479.2, -49, 172).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Andrews a copy of Captain Flynn Harris' row and look (AFS, as Jacobs), level 45 (Jawan's); Lacey a copy of Ida Hayner's
    ///    (the female AFS class, as Karter), level 44; the prisoner a copy of the Dying Forean of Caves of Donn (566004, class 7035,
    ///    the client's name 9729 on it), level 44.
    ///  - The Tech a copy of the World DB's level-44 Thrax Technician (531031, Howling Maw: class 7043, its actions and stats)
    ///    under the client's name; Jrigarax the Thrax boss class 10504 on Overseer Mitecht's row (as Juroaz and Kretas), level 45,
    ///    4900 hit points, armour 420. Each alone in his pool (radius 0), respawn 300 s (the zone's bosses').
    ///  - The places: below (each probed on the navmesh and the client floor, 2026-11-15; ThunderheadQuassoTests).
    /// </summary>
    public static class ThunderheadQuassoNpcsV1
    {
        public const uint Thunderhead = ThunderheadMissionDataV1.MapContextId;
        public const uint Quasso = 2105;                // adv_arieki_ligo_thunderhead_quassostation, a squad instance
        public const uint Friendly = ThunderheadSubstationNpcsV1.Friendly;
        public const uint HitPoints = ThunderheadSubstationNpcsV1.HitPoints, Armor = ThunderheadSubstationNpcsV1.Armor;

        public const uint Andrews = 800031, AndrewsName = 9526, AndrewsPackage = 1647, AndrewsLevel = 45;
        public const uint Lacey = 800032, LaceyName = 9558, LaceyPackage = 1676, LaceyLevel = 44;
        public const uint Prisoner = 800033, PrisonerName = 9729, PrisonerPackage = 800033, PrisonerLevel = 44;
        public const uint Tech = 800034, TechName = 9527, TechPool = 800035, TechLevel = 44;
        public const uint Jrigarax = 800036, JrigaraxName = 9555, JrigaraxPool = 800037, JrigaraxLevel = 45;
        public const uint JrigaraxHitPoints = 4900, JrigaraxArmor = 420;
        public const uint BossRespawnTenths = 3000;     // 300 s (the zone's bosses', ESTIMATE)
        public const uint NextFreeId = 800038;

        /// <summary>Commander Jawan (Ashen set 20, AshenConscriptionQueenNpcsV1: creature = pool 790671) and his package.</summary>
        public const uint Jawan = 790671, JawanPackage = 1648;
        public static readonly (double X, double Y, double Z) JawanAt = (672, 339.0, -527);

        /// <summary>The rows copied: Harris and Ida Hayner (AFS), the Dying Forean (Caves of Donn), the level-44 Thrax Technician, Mitecht.</summary>
        public const uint Harris = 510008, IdaHayner = 510011, DyingForean = 566004, ThraxTechnician = 531031, Mitecht = 520004;
        public const uint JrigaraxClass = 10504;        // Bane_Thrax_Soldier_Rifle_Boss

        /// <summary>Map link 90 (World DB): Ligo Thunderhead's door into Quasso Station, and its arrival in the station.</summary>
        public static readonly (double X, double Y, double Z) DoorAt = (-104.0988, 435.6077, 705.4872);
        public static readonly (double X, double Y, double Z) ArrivalAt = (9.8535, 46.2043, -197.0577);

        /// <summary>Andrews 4 m west of Jawan (TaRapedia's "just next to"); the client floor 339.00, the navmesh 339.20.</summary>
        public static readonly (double X, double Y, double Z) AndrewsAt = (668, 339.0, -527);
        /// <summary>Lacey in the arrival tunnel, 32 m north of the arrival and 12 m from upstream's hospital: seen from all four sides.</summary>
        public static readonly (double X, double Y, double Z) LaceyAt = (10.4, 46.17, -165);
        /// <summary>The prisoner in the prison chunnel (ArchBaneIndustrialChunnelStraight02Prison32mV03 at (-479.2, -49, 172)).</summary>
        public static readonly (double X, double Y, double Z) PrisonerAt = (-479.2, -47.06, 172);
        /// <summary>The Tech by the top floor's consoles, 4.5 m from the communications console.</summary>
        public static readonly (double X, double Y, double Z) TechAt = (-162, 24.77, 318);
        /// <summary>Jrigarax in the deep control room (ArchBaneIndustrialRoomControl24mV08 at (-423.2, -49, 188)).</summary>
        public static readonly (double X, double Y, double Z) JrigaraxAt = (-424.5, -49.23, 193);

        /// <summary>The friendly creatures with a pool: id, comment, the row they copy, name, level, package, map, place, a look.</summary>
        public static readonly (uint Id, string Comment, uint Copy, uint Name, uint Level, uint Package, uint Map, (double X, double Y, double Z) At, bool Look)[] Friends =
        {
            (Andrews, "Communications Officer Andrews - Thunderhead Base (1391, 1454)", Harris, AndrewsName, AndrewsLevel, AndrewsPackage, Thunderhead, AndrewsAt, true),
            (Lacey, "Field Medic Lacey - Quasso Station (1391, 1578, 1415)", IdaHayner, LaceyName, LaceyLevel, LaceyPackage, Quasso, LaceyAt, true),
            (Prisoner, "Dying Forean Prisoner - Quasso Station (1454)", DyingForean, PrisonerName, PrisonerLevel, PrisonerPackage, Quasso, PrisonerAt, false)
        };

        public static IEnumerable<string> Up()
        {
            foreach (var (id, comment, copy, name, level, package, map, at, look) in Friends)
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                             "action1, action2, action3, action4, action5, action6, action7, action8) " +
                             $"SELECT {id}, '{comment}', class_id, {Friendly}, {level}, {HitPoints}, {name}, 0, 0, " +
                             $"action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {copy};";
                if (look)
                    yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                                 $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {copy};";
                yield return Stat(id, HitPoints, Armor);
                // npc_package.comment is varchar(50): the name and the missions only.
                var packageComment = comment[..comment.IndexOf(" - ", System.StringComparison.Ordinal)] + comment[comment.LastIndexOf(" (", System.StringComparison.Ordinal)..];
                yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({id}, {package}, '{packageComment}');";
                yield return Pool(id, at.X, at.Y, at.Z, map, id, 1, 1, 20, 0);
            }

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Tech}, 'Bane Communications Tech - Quasso Station (1391, 1578)', class_id, faction, {TechLevel}, max_hp, " +
                         $"{TechName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {ThraxTechnician};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Tech}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {ThraxTechnician};";
            yield return Pool(TechPool, TechAt.X, TechAt.Y, TechAt.Z, Quasso, Tech, 1, 1, BossRespawnTenths, 0);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Jrigarax}, 'Jrigarax - Quasso Station, the Thrax Lieutenant (1415)', {JrigaraxClass}, faction, {JrigaraxLevel}, " +
                         $"{JrigaraxHitPoints}, {JrigaraxName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, " +
                         $"action7, action8 FROM creature WHERE id = {Mitecht};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Jrigarax}, body, mind, spirit, {JrigaraxHitPoints}, {JrigaraxArmor} FROM creature_stat WHERE id = {Mitecht};";
            yield return Pool(JrigaraxPool, JrigaraxAt.X, JrigaraxAt.Y, JrigaraxAt.Z, Quasso, Jrigarax, 1, 1, BossRespawnTenths, 0);
        }

        public static IEnumerable<string> Down()
        {
            var friends = string.Join(", ", Friends.Select(row => row.Id));
            yield return $"DELETE FROM spawnpool WHERE id IN ({friends}, {TechPool}, {JrigaraxPool});";
            yield return $"DELETE FROM npc_package WHERE id IN ({friends});";
            yield return $"DELETE FROM creature_stat WHERE id IN ({friends}, {Tech}, {Jrigarax});";
            yield return $"DELETE FROM creature_appearance WHERE id IN ({Andrews}, {Lacey});";
            yield return $"DELETE FROM creature WHERE id IN ({friends}, {Tech}, {Jrigarax});";
        }

        /// <summary>Where a pooled creature of set 6 stands.</summary>
        public static (double X, double Y, double Z) At(uint pool) => pool switch
        {
            TechPool => TechAt,
            JrigaraxPool => JrigaraxAt,
            Jawan => JawanAt,
            _ => Friends.Single(row => row.Id == pool).At
        };

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => Friends.Select(row => row.Id).Append(Tech).Append(Jrigarax).ToArray();

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => Friends.Select(row => row.Id).Append(TechPool).Append(JrigaraxPool).ToArray();
    }
}
