using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Q = ThunderheadQuassoNpcsV1;
    using R = ThunderheadRimNpcsV1;

    /// <summary>
    /// The Thunderhead set 9 rows, for the Fault Lever missions (Wrench in the Gears 1764, Process of Elimination 1765, Proof of
    /// Assurance 1766). The Fault Lever is map 2103 adv_arieki_ligo_thunderhead_faultlever, a squad instance (SquadInstancePolicies;
    /// client gamecontext 2103 "Fault Lever"), entered from Ligo Thunderhead by map_link 89 at (0.39, 323.6, -14.9); its arrival is
    /// (0.5, 325.75, 120), a closed tunnel cross (ArchBaneIndustrialTunnelCross32mV01 at (0.5, 324, 130)) with end caps west, east
    /// and north. The World DB has no Engineer Danners, no Zlinar and no way out of the arrival room: the map's three stations
    /// (West, East, North) are separate floors (the client floor's components, probe 2026-11-27); retail's teleporters were
    /// dynamic (none in the .map).
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-8 800000-800050). Set 9 uses 800051-800053:
    ///  - 800051 Engineer Danners (creature, stat, look; a scene actor of 1766, no pool, no package);
    ///  - 800052 Zlinar, the hammer control technician, and his pool 800053 in the West station.
    /// Teleporters (ids below 1000, free 930-945 in the World DB): 930-935, three pairs of local teleporters.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 10149 "Engineer Danners", 10171 "Zlinar".
    ///  - TaRapedia (0.5): Wrench in the Gears' walkthrough: teleporters from the entrance room to the stations, Zlinar drops the
    ///    "Yankee" key; Proof of Assurance: Danners, the north teleporter, the control room.
    ///  - Upstream's rows (World DB): Captain Flynn Harris (510008, the AFS class 3846) and the Thrax Technician 531031 (class
    ///    7043), as set 6's Andrews and the Bane Communications Tech.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Danners a copy of Harris' row and look, level 47 (the missions'), friendly, run 7 and walk 2 (he follows the member, as
    ///    set 7's Brown).
    ///  - Zlinar a copy of the Thrax Technician at level 47, alone in his pool (300 s, the zone's bosses') on the West station's
    ///    upper ring beside the control room.
    ///  - The pads (class 29648, local, type 1; LocalTeleporterWorker takes whoever stands within 2 m to the linked pad): the
    ///    arrival room's west, east and north end caps, each linked both ways with a pad inside its station's entrance. The Hex Key
    ///    and Poly Key gates of the walkthrough are not built (a local pad has no lock; a scene pad would leave a member who comes
    ///    back from the hospital outside).
    /// </summary>
    public static class ThunderheadFaultLeverNpcsV1
    {
        public const uint Thunderhead = ThunderheadMissionDataV1.MapContextId;
        public const uint FaultLever = 2103;            // adv_arieki_ligo_thunderhead_faultlever, a squad instance
        public const uint Friendly = ThunderheadSubstationNpcsV1.Friendly;
        public const uint HitPoints = ThunderheadSubstationNpcsV1.HitPoints, Armor = ThunderheadSubstationNpcsV1.Armor;
        public const uint Level = 47;

        public const uint Danners = 800051, DannersName = 10149;
        /// <summary>Danners runs and walks as every escort (set 7's Brown: Harris' 0/0 would leave him standing).</summary>
        public const uint RunSpeed = 7, WalkSpeed = 2;
        public const uint Zlinar = 800052, ZlinarName = 10171, ZlinarPool = 800053;
        public const uint BossRespawnTenths = Q.BossRespawnTenths;
        public const uint NextFreeId = 800054;

        public const uint PadClass = R.PadClass, LocalTeleporter = R.LocalTeleporter;
        public const uint ArrivalWestPad = 930, WestPad = 931, ArrivalEastPad = 932, EastPad = 933, ArrivalNorthPad = 934, NorthPad = 935;

        /// <summary>Map link 89's arrival (World DB).</summary>
        public static readonly (double X, double Y, double Z) ArrivalAt = (0.5, 325.75, 120);

        /// <summary>Danners in the arrival room by the cross (1766's start), on the client floor, seen from all four sides.</summary>
        public static readonly (double X, double Y, double Z) DannersAt = (-3, 325.61, 150);
        /// <summary>Danners inside the North station's entrance, 8 m north of its pad (1766, 1 done).</summary>
        public static readonly (double X, double Y, double Z) DannersNorthAt = (46, 345.61, 348);
        /// <summary>Zlinar on the West station's upper ring, east of the control room.</summary>
        public static readonly (double X, double Y, double Z) ZlinarAt = (-177, 359.59, 340);

        /// <summary>The pads: id, description (under 64), place. Each pair linked both ways.</summary>
        public static readonly (uint Id, string Description, (double X, double Y, double Z) At)[] Pads =
        {
            (ArrivalWestPad, "Local Teleporter: Fault Lever, to the West station", (-26, 325.61, 146)),
            (WestPad, "Local Teleporter: Fault Lever West station", (-294, 319.59, 143)),
            (ArrivalEastPad, "Local Teleporter: Fault Lever, to the East station", (27, 325.61, 146)),
            (EastPad, "Local Teleporter: Fault Lever East station", (260, 295.59, 35)),
            (ArrivalNorthPad, "Local Teleporter: Fault Lever, to the North station", (0, 325.61, 173)),
            (NorthPad, "Local Teleporter: Fault Lever North station", (46, 345.61, 340))
        };

        public static readonly (uint From, uint To)[] Links =
        {
            (ArrivalWestPad, WestPad), (WestPad, ArrivalWestPad),
            (ArrivalEastPad, EastPad), (EastPad, ArrivalEastPad),
            (ArrivalNorthPad, NorthPad), (NorthPad, ArrivalNorthPad)
        };

        public static (double X, double Y, double Z) PadAt(uint id) => Pads.Single(pad => pad.Id == id).At;

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Danners}, 'Engineer Danners - Fault Lever (1766)', class_id, {Friendly}, {Level}, {HitPoints}, {DannersName}, " +
                         $"{RunSpeed}, {WalkSpeed}, action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {Q.Harris};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Danners}, slot_id, Class_id, color FROM creature_appearance WHERE id = {Q.Harris};";
            yield return Stat(Danners, HitPoints, Armor);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Zlinar}, 'Zlinar - Fault Lever, hammer control technician (1764)', class_id, faction, {Level}, max_hp, " +
                         $"{ZlinarName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {Q.ThraxTechnician};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Zlinar}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {Q.ThraxTechnician};";
            yield return Pool(ZlinarPool, ZlinarAt.X, ZlinarAt.Y, ZlinarAt.Z, FaultLever, Zlinar, 1, 1, BossRespawnTenths, 0);

            foreach (var (id, description, at) in Pads)
                yield return "INSERT INTO teleporter (id, class_id, type, description, pos_x, pos_y, pos_z, rotation, map_context_id) " +
                             $"VALUES ({id}, {PadClass}, {LocalTeleporter}, '{description}', {F(at.X)}, {F(at.Y)}, {F(at.Z)}, 0, {FaultLever});";
            foreach (var (from, to) in Links)
                yield return $"INSERT INTO local_teleporter_link (from_teleporter_id, to_teleporter_id) VALUES ({from}, {to});";
        }

        public static IEnumerable<string> Down()
        {
            var pads = string.Join(", ", Pads.Select(pad => pad.Id));
            yield return $"DELETE FROM local_teleporter_link WHERE from_teleporter_id IN ({pads}) OR to_teleporter_id IN ({pads});";
            yield return $"DELETE FROM teleporter WHERE id IN ({pads}) AND map_context_id = {FaultLever};";
            yield return $"DELETE FROM spawnpool WHERE id = {ZlinarPool};";
            yield return $"DELETE FROM creature_stat WHERE id IN ({Danners}, {Zlinar});";
            yield return $"DELETE FROM creature_appearance WHERE id = {Danners};";
            yield return $"DELETE FROM creature WHERE id IN ({Danners}, {Zlinar});";
        }

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => new[] { Danners, Zlinar };

        private static string F(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
