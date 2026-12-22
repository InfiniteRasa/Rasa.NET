using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.Missions.Thunderhead
{
    using Rasa.Data;
    using Rasa.Managers;
    using Rasa.Services.Preloader.Missions.Ashen;
    using Rasa.Services.Preloader.Missions.Thunderhead;
    using Rasa.Structures;
    using Rasa.Structures.World;
    using Rasa.Test.Missions.Wilderness;
    using N = Rasa.Services.Preloader.Missions.Thunderhead.ThunderheadSubstationNpcsV1;

    /// <summary>
    /// The Ligo Thunderhead missions (ThunderheadMissionDataV1, revision thunderhead_1_16_5): set 1, Substation E-104, Captain
    /// Jacobs' Babysitting (1560), Sergeant Dempster's Feeling Pressure (1564), Captain Howry's Showing Off (1565), Spy On
    /// Something (1562) and Get Out and Stay Out (1566), with Jacobs, Juroaz and three Thrax pools new and Captain Sera Karter
    /// (Ashen Desert) on the client's package 1413 (Thunderhead_substation_e104); set 2, the Viddia Syndicate Camp, Zupa Yrun's
    /// Help You to Help Us (1226), Scientist Irial's Tracking Anklets (1225), Jacobs' Arming the Brann (1898) and Sigal Swona's
    /// Scientific Salvage (1884), with Yrun and Grundran new (Thunderhead_viddia_camp).
    ///
    /// Why these tests: the client's text ids, packages, names and the use argument are written out here from the client
    /// tables, not taken from the data classes, so a wrong id fails; the NPC rows, rewards, prerequisites and markers are
    /// pinned; the migration rolls back to the one directly before it.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadMissionTests
    {
        private const uint Map = 1911;
        private const uint Ashen = 1734;
        private const string Revision = "thunderhead_1_16_5";
        private const string Substation = "20271115000001_Thunderhead_substation_e104";
        private const string FixA = "20271115000100_Thunderhead_fix_a";
        private const string ViddiaCamp = "20271115000200_Thunderhead_viddia_camp";
        private const string ViddiaChain = "20271115000300_Thunderhead_viddia_chain";
        private const string BaseAndLarai = "20271115000400_Thunderhead_base_and_larai";
        private const string Set4FollowUp = "20271115000450_Thunderhead_set4_follow_up";
        private const string RimAndAtta = "20271115000500_Thunderhead_rim_and_atta";
        private const string BarnesFloor = "20271115000550_Thunderhead_barnes_floor";
        private const string QuassoStation = "20271115000600_Thunderhead_quasso_station";
        private const string SetSixFollowUp = "20271115000650_Thunderhead_set6_follow_up";
        private const string QuassoChain = "20271115000700_Thunderhead_quasso_chain";
        private const string SetSevenFollowUp = "20271115000750_Thunderhead_set7_follow_up";
        private const string RivasaColony = "20271115000800_Thunderhead_rivasa_colony";
        private const string FaultLeverSet = "20271115000900_Thunderhead_fault_lever";
        private const string PlayFollowUp = "20271115000950_Thunderhead_play_follow_up";
        private const string DannersStays = "20271115000960_Thunderhead_1766_danners_stays";
        private const string GroundFixes = "20271115000970_Thunderhead_ground_fixes";
        private const string GrundranAttacks = "20271115000980_Thunderhead_grundran_attacks";
        internal const string Latest = GrundranAttacks;

        private const uint Jacobs = 800000, Juroaz = 800001, Howry = 510039, MacGruber = 510041, Dempster = 510046, Karter = 790042;
        private const uint Yrun = 800006, Grundran = 800007, Irial = 510045, Swona = 510048, Cisra = 510047;
        private const uint Nuren = 800009, Abomination = 800010, Dyro = 510049;
        private const uint Tonnes = 800012, Hank = 800013, BrimstoneLasher = 800014, VashtarLasher = 800015, Esoobac = 800016, Eiserloh = 510044, Bonree = 510042;
        // TerminalPad: set 5's id of the pad (000500); 929 since the set 6 follow-up (to-fix row 21).
        private const uint Barnes = 510043, TameTiamox = 800029, TerminalPad = 800030, Pad = 929;
        private const uint Jawan = 790671, Andrews = 800031, Lacey = 800032, Prisoner = 800033, Tech = 800034, Jrigarax = 800036;
        private const uint Quasso = 2105;
        private const uint Juggernaut = 800038, Brown = 800042;
        private const uint Rivasa = 2112;
        private const uint Pfund = 800043, Sharman = 800044, Kundla = 800045, Westhead = 800046, ImperialGuard = 800047, Zothgar = 800049;
        private const uint FaultLever = 2103, Darren = 510040;

        internal static readonly uint[] MissionIds = { 1560, 1562, 1564, 1565, 1566, 1225, 1226, 1884, 1898, 1227, 1228, 1230, 1233, 1570, 1571, 1883, 1882, 1573, 1574, 1575, 1886, 1391, 1578, 1415, 1454, 1411, 1412, 1413, 1414, 1424, 1425, 1426, 1427, 1764, 1765, 1766 };

        /// <summary>
        /// The markers: 1560's three, 1564's three, 1565's one, 1562's five, 1566's one (on Ashen Desert); 1226's one, 1225's one,
        /// 1898's two, 1884's three; 1227's one, 1228's three, 1230's one, 1233's five; 1570's six, 1571's two, 1883's four, 1882's
        /// two, 1573's three; 1574's six, 1575's two, 1886's six; 1391's six, 1578's three, 1415's two, 1454's two; 1411's two, 1412's
        /// four, 1413's six, 1414's eight; 1424's three, 1425's two, 1426's twenty-three, 1427's twelve.
        /// </summary>
        internal const int Indicators = 3 + 3 + 1 + 5 + 1 + 1 + 1 + 2 + 3 + 1 + 3 + 1 + 5 + 6 + 2 + 4 + 2 + 3 + 6 + 2 + 6 + 6 + 3 + 2 + 2 + 2 + 4 + 6 + 8 + RivasaIndicators + FaultIndicators;

        /// <summary>Set 8's markers, all in Rivasa Atta Colony (2112): 1424's three, 1425's two, 1426's twenty-three, 1427's twelve.</summary>
        internal const int RivasaIndicators = 3 + 2 + 23 + 12;

        /// <summary>Set 9's markers, all in the Fault Lever (2103): 1764's thirteen, 1765's four, 1766's five.</summary>
        internal const int FaultIndicators = 13 + 4 + 5;

        [TestMethod]
        public void TheMissionsAreEnabledOperationalAndGivenByTheirNpcs()
        {
            // TaRapedia's givers and reward givers; level 42 for all (triage D3, ESTIMATE).
            var expected = new (uint Mission, uint Giver, uint Receiver)[]
            {
                (1560, Jacobs, MacGruber), (1564, Dempster, Dempster), (1565, Howry, Howry), (1562, Howry, Howry), (1566, Howry, Karter),
                // Set 2: TaRapedia's givers; the receivers of 1226, 1898 and 1884 by their turn-in texts (ESTIMATE).
                (1226, Yrun, Irial), (1225, Irial, Irial), (1898, Jacobs, Cisra), (1884, Swona, Swona),
                // Set 3: TaRapedia's givers and reward givers; 1233's receiver by its turn-in text (ESTIMATE).
                (1227, Irial, Irial), (1228, Irial, Yrun), (1230, Yrun, Dyro), (1233, Dyro, Dyro),
                // Set 4: TaRapedia's givers and reward givers; 1883's receiver by its texts (Eiserloh takes the supplies).
                (1570, Tonnes, Hank), (1571, Hank, Hank), (1883, Jacobs, Eiserloh), (1882, Eiserloh, Eiserloh), (1573, Bonree, Bonree),
                // Set 5: TaRapedia's givers and reward givers; 1886's receiver by its turn-in text (Barnes takes the data).
                (1574, Bonree, Bonree), (1575, Bonree, Bonree), (1886, Barnes, Barnes),
                // Set 6: 1391 TaRapedia's Jawan, turned in by radio (11936, no receiver); 1578 Lacey (her texts); 1415 TaRapedia's
                // Lacey, Jawan by the objective conversation (1415,2 package 1648); 1454 the prisoner, Andrews by 1454,2 (1647).
                (1391, Jawan, 0), (1578, Lacey, Lacey), (1415, Lacey, Jawan), (1454, Prisoner, Andrews),
                // Set 7: Headquarters' radio chain (TaRapedia): offered and turned in by radio, no giver, no receiver.
                (1411, 0, 0), (1412, 0, 0), (1413, 0, 0), (1414, 0, 0),
                // Set 8: TaRapedia's givers and reward givers, the Black Cat officers in Rivasa Atta Colony.
                (1424, Pfund, Pfund), (1425, Kundla, Kundla), (1426, Westhead, Westhead), (1427, Sharman, Sharman),
                // Set 9: 1764 TaRapedia's Commander Darren, turned in by radio; 1765 and 1766 Darren's transmissions both ways.
                (1764, Darren, 0), (1765, 0, 0), (1766, 0, 0)
            };
            // Level 42 (D3) but set 6's and 7's: the station's band 44-46 (client gamecontext), Jrigarax's 45 for 1415 (ESTIMATE).
            var levels = new Dictionary<uint, uint> { [1391] = 44, [1578] = 44, [1415] = 45, [1454] = 44, [1411] = 44, [1412] = 45, [1413] = 45, [1414] = 46,
                // Set 8: the colony's band 41-44 (client gamecontext); 1424 Zothgar's 44 (ESTIMATE).
                [1424] = 44, [1425] = 43, [1426] = 43, [1427] = 42,
                // Set 9: TaRapedia's required level 47 for all three.
                [1764] = 47, [1765] = 47, [1766] = 47 };
            using var harness = WildernessRuntimeTestHarness.Create();
            var enabled = harness.World.MissionContentDefinitionEntries.AsNoTracking()
                .Where(entry => entry.Enabled && entry.ContentRevision == Revision).ToArray();
            CollectionAssert.AreEquivalent(MissionIds, enabled.Select(entry => entry.MissionId).ToArray());
            foreach (var (mission, giver, receiver) in expected)
            {
                var entry = enabled.Single(row => row.MissionId == mission);
                Assert.AreEqual<uint?>(giver == 0 ? null : giver, entry.GiverId, $"{mission} giver");
                Assert.AreEqual<uint?>(receiver == 0 ? null : receiver, entry.ReceiverId, $"{mission} receiver");
                Assert.AreEqual<uint?>(levels.GetValueOrDefault(mission, 42U), entry.Level, $"{mission} level");
                Assert.AreEqual<uint?>(10000021U, entry.CategoryId, "Battlefield (Thunderhead), missioncategorylanguage 10000021");
                Assert.IsFalse(entry.Shareable, $"{mission} shareable");
            }
            Assert.IsFalse(harness.Manager.LoadMissions().BlocksReadiness);
            foreach (var id in MissionIds)
                Assert.IsTrue(harness.Manager.LoadedMissions[id].IsOperational,
                    $"{id}: {harness.Manager.LoadedMissions[id].OperationalDiagnostic}");
        }

        /// <summary>
        /// The new rows: Jacobs (creaturenamelanguage 9197, Harris' AFS class 3846, TaRapedia's level 45, package server-only),
        /// Juroaz (9756, the Thrax boss class 10504, hostile, level 44), the three Thrax pools of 531101 (three each) on Ligo
        /// Thunderhead; the E-104 NPCs keep upstream's rows and the client's packages (objectiveconversation 1560: 1395 Howry,
        /// 1396 Dempster, 1393 MacGruber); Karter has the client's 1413 (1566,1).
        /// </summary>
        [TestMethod]
        public void TheNpcsHaveTheClientsNamesAndPackages()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var jacobs = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Jacobs);
            Assert.AreEqual((9197U, 45U, 1U, 3846U, 0U, 0U), (jacobs.NameId, jacobs.Level, jacobs.Faction, jacobs.ClassId, jacobs.RunSpeed, jacobs.WalkSpeed), "Jacobs");
            Assert.AreEqual(800000U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Jacobs).PackageId, "Jacobs' package");
            var stat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Jacobs);
            Assert.AreEqual((4500, 300), (stat.Health, stat.Armor), "Jacobs' stats");
            Assert.IsTrue(world.CreatureAppearanceEntries.AsNoTracking().Any(row => row.Id == Jacobs), "Jacobs has a look");

            var juroaz = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Juroaz);
            Assert.AreEqual((9756U, 44U, 10504U), (juroaz.NameId, juroaz.Level, juroaz.ClassId), "Juroaz");
            Assert.AreNotEqual(1U, juroaz.Faction, "Juroaz is not friendly");
            var juroazStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Juroaz);
            Assert.AreEqual((4900, 420), (juroazStat.Health, juroazStat.Armor), "Juroaz's stats");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Juroaz), "Juroaz: no package");

            foreach (var (pool, creature, count, x, y, z) in new (uint, uint, byte, double, double, double)[]
            {
                (800000, Jacobs, 1, 700, 339.27, -475), (800002, Juroaz, 1, 630, 407.9, 525),
                (800003, 531101, 3, 840, 444.35, 360), (800004, 531101, 3, 720, 413.32, 465), (800005, 531101, 3, 690, 403.38, 405)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Map, creature, count, count), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount), $"pool {pool}");
                Assert.IsLessThan(0.01, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
            }
            Assert.IsFalse(world.Set<SpawnPoolPatrolEntry>().AsNoTracking().Any(entry => entry.PoolId >= 800000 && entry.PoolId <= 800999), "no beat (D4)");

            var packages = world.NpcPackageEntries.AsNoTracking().Where(row => row.Id == Howry || row.Id == Dempster || row.Id == MacGruber || row.Id == Karter)
                .AsEnumerable().ToDictionary(row => row.Id, row => row.PackageId);
            Assert.AreEqual((1395U, 1396U, 1393U, 1413U), (packages[Howry], packages[Dempster], packages[MacGruber], packages[Karter]));
            Assert.AreEqual(1, world.NpcPackageEntries.AsNoTracking().Count(row => row.PackageId == 1413), "only Karter has 1413");

            // Set 2: Yrun (creaturenamelanguage 9189) a copy of Irial's row (class 7776, level 10, friendly), package server-only;
            // Grundran (10308) the client's Juggernaut boss class 24555, hostile, level 44; Irial, Swona and Cisra keep upstream's
            // rows with the client's packages (objectiveconversation 1226,1 / 1884,3: 1379; 1898,1: 2354; 1898,2: 1390).
            var yrun = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Yrun);
            Assert.AreEqual((9189U, 10U, 1U, 7776U, 0U, 0U), (yrun.NameId, yrun.Level, yrun.Faction, yrun.ClassId, yrun.RunSpeed, yrun.WalkSpeed), "Yrun");
            // Set 3 (Thunderhead_viddia_chain): Yrun on the client's package 1378 (objectiveconversation 1233,2).
            Assert.AreEqual(1378U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Yrun).PackageId, "Yrun's package");
            Assert.AreEqual(5, world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == Yrun), "Yrun has Irial's look");
            Assert.IsFalse(world.CreatureStatEntries.AsNoTracking().Any(row => row.Id == Yrun), "Yrun: no stats, as Irial");
            var grundran = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Grundran);
            Assert.AreEqual((10308U, 44U, 24555U, 16700U), (grundran.NameId, grundran.Level, grundran.ClassId, grundran.MaxHitPoints), "Grundran");
            Assert.AreNotEqual(1U, grundran.Faction, "Grundran is not friendly");
            Assert.AreEqual((750027U, 790001U, 790002U), (grundran.Action1, grundran.Action2, grundran.Action3), "Grundran's gun, mortars and blackhole");
            var grundranStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Grundran);
            Assert.AreEqual((16700, 300), (grundranStat.Health, grundranStat.Armor), "Grundran's stats");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Grundran), "Grundran: no package");
            foreach (var (pool, creature, x, y, z, respawn) in new (uint, uint, double, double, double, int)[]
            {
                // Yrun moved by set 3 (to-fix row 7); Nuren and the Abomination set 3's.
                (800006, Yrun, -12, 337.25, -428, 20), (800008, Grundran, 535, 337.46, -95, 3000),
                (800009, Nuren, -14, 337.2, -436, 20), (800011, Abomination, -420, 350.68, -450, 3000)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Map, creature, (byte)1, (byte)1), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount), $"pool {pool}");
                Assert.IsLessThan(0.01, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
                Assert.AreEqual(respawn, (int)row.RespawnTime, $"pool {pool} respawn (tenths)");
            }
            var brann = world.NpcPackageEntries.AsNoTracking().Where(row => row.Id == Irial || row.Id == Swona || row.Id == Cisra)
                .AsEnumerable().ToDictionary(row => row.Id, row => row.PackageId);
            Assert.AreEqual((1379U, 2354U, 1390U), (brann[Irial], brann[Swona], brann[Cisra]));

            // Set 3: Nuren (creaturenamelanguage 9188) a copy of Irial's row, the client's package 1377 (objectiveconversation
            // 1233,3); the Abomination (6770) the client's Warden Bot boss class 10315, hostile, level 44; Dyro keeps upstream's row
            // and the client's 1380 (1230,1 / 1233,5).
            var nuren = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Nuren);
            Assert.AreEqual((9188U, 10U, 1U, 7776U), (nuren.NameId, nuren.Level, nuren.Faction, nuren.ClassId), "Nuren");
            Assert.AreEqual(1377U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Nuren).PackageId, "Nuren's package");
            Assert.AreEqual(5, world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == Nuren), "Nuren has Irial's look");
            var abomination = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Abomination);
            Assert.AreEqual((6770U, 44U, 10315U, 16700U), (abomination.NameId, abomination.Level, abomination.ClassId, abomination.MaxHitPoints), "the Abomination");
            Assert.AreNotEqual(1U, abomination.Faction, "the Abomination is not friendly");
            var abominationStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Abomination);
            Assert.AreEqual((16700, 300), (abominationStat.Health, abominationStat.Armor), "the Abomination's stats");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Abomination), "the Abomination: no package");
            Assert.AreEqual(1380U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Dyro).PackageId, "Dyro's package");
            // Set 3 audit, item 3: each of the client's packages 1378 (Yrun) and 1377 (Nuren) on one NPC only.
            Assert.AreEqual(Yrun, world.NpcPackageEntries.AsNoTracking().Single(row => row.PackageId == 1378).Id, "only Yrun has 1378");
            Assert.AreEqual(Nuren, world.NpcPackageEntries.AsNoTracking().Single(row => row.PackageId == 1377).Id, "only Nuren has 1377");

            // Set 4: Tonnes (creaturenamelanguage 9757) and Hank (9780) copies of Harris' AFS row as Jacobs, packages server-only;
            // the Lashers copies of the Crucible's 770008 (class 7477, level 40), one row per area; Esoobac (9758) the client's
            // Lasher boss class 10331, hostile, level 44; Eiserloh keeps upstream's row and the client's 2350 (1882,1 / 1883,1).
            foreach (var (id, name) in new[] { (Tonnes, 9757U), (Hank, 9780U) })
            {
                var npc = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((name, 45U, 1U, 3846U, 0U, 0U), (npc.NameId, npc.Level, npc.Faction, npc.ClassId, npc.RunSpeed, npc.WalkSpeed), $"{id}");
                Assert.AreEqual(id, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == id).PackageId, $"{id}'s package");
                var npcStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((4500, 300), (npcStat.Health, npcStat.Armor), $"{id}'s stats");
                Assert.IsTrue(world.CreatureAppearanceEntries.AsNoTracking().Any(row => row.Id == id), $"{id} has a look");
            }
            foreach (var id in new[] { BrimstoneLasher, VashtarLasher })
            {
                var lasher = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((7477U, 40U, 8470U), (lasher.ClassId, lasher.Level, lasher.MaxHitPoints), $"Lasher {id}");
                Assert.AreNotEqual(1U, lasher.Faction, $"Lasher {id} is not friendly");
            }
            var esoobac = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Esoobac);
            Assert.AreEqual((9758U, 44U, 10331U, 12000U), (esoobac.NameId, esoobac.Level, esoobac.ClassId, esoobac.MaxHitPoints), "Esoobac");
            Assert.AreNotEqual(1U, esoobac.Faction, "Esoobac is not friendly");
            var esoobacStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Esoobac);
            Assert.AreEqual((12000, 300), (esoobacStat.Health, esoobacStat.Armor), "Esoobac's stats");
            Assert.AreEqual(2350U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Eiserloh).PackageId, "Eiserloh's package");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Bonree), "Bonree: no package (upstream)");
            foreach (var (pool, creature, count, respawn) in new (uint, uint, byte, int)[]
            {
                (800012, Tonnes, 1, 20), (800013, Hank, 1, 20), (800017, Esoobac, 1, 3000),
                (800018, 540029, 3, 1200), (800019, 540029, 3, 1200),
                (800020, BrimstoneLasher, 3, 1200), (800021, BrimstoneLasher, 3, 1200), (800022, BrimstoneLasher, 3, 1200),
                (800023, VashtarLasher, 3, 1200), (800024, VashtarLasher, 3, 1200), (800025, VashtarLasher, 3, 1200),
                (800026, 531098, 3, 1200), (800027, 531099, 3, 1200), (800028, 531098, 3, 1200)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Map, creature, count, count, respawn), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount, (int)row.RespawnTime), $"pool {pool}");
            }
            var tonnesPool = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == 800012);
            Assert.IsLessThan(0.01, System.Math.Abs(tonnesPool.PosX - 616) + System.Math.Abs(tonnesPool.PosY - 369.08) + System.Math.Abs(tonnesPool.PosZ + 640), "Tonnes at TaRapedia's (616, 369, -640)");

            // Set 6: Andrews (creaturenamelanguage 9526) a copy of Harris' AFS row on the client's package 1647 (1391,1 / 1454,2);
            // Lacey (9558) of Ida Hayner's (class 3848) on 1676 (1391,5 / 1578,5); the Dying Forean Prisoner (9729) of Caves of
            // Donn's Dying Forean (class 7035), package server-only; the Bane Communications Tech (9527) of the level-44 Thrax
            // Technician (class 7043, 11892 hp); Jrigarax (9555) the Thrax boss class 10504, level 45. Jawan keeps 1648 (1415,2).
            foreach (var (id, name, level, classId, package, look) in new (uint, uint, uint, uint, uint, bool)[]
            {
                (Andrews, 9526, 45, 3846, 1647, true), (Lacey, 9558, 44, 3848, 1676, true), (Prisoner, 9729, 44, 7035, 800033, false)
            })
            {
                var npc = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((name, level, 1U, classId, 0U, 0U), (npc.NameId, npc.Level, npc.Faction, npc.ClassId, npc.RunSpeed, npc.WalkSpeed), $"{id}");
                Assert.AreEqual(package, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == id).PackageId, $"{id}'s package");
                Assert.AreEqual(id, world.NpcPackageEntries.AsNoTracking().Single(row => row.PackageId == package).Id, $"only {id} has {package}");
                var npcStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((4500, 300), (npcStat.Health, npcStat.Armor), $"{id}'s stats");
                Assert.AreEqual(look, world.CreatureAppearanceEntries.AsNoTracking().Any(row => row.Id == id), $"{id}'s look");
            }
            Assert.AreEqual(1648U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Jawan).PackageId, "Jawan's package");
            foreach (var (id, name, level, classId, hitPoints, armor) in new (uint, uint, uint, uint, uint, int)[]
            {
                (Tech, 9527, 44, 7043, 11892, 315), (Jrigarax, 9555, 45, 10504, 4900, 420)
            })
            {
                var foe = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((name, level, classId, hitPoints), (foe.NameId, foe.Level, foe.ClassId, foe.MaxHitPoints), $"{id}");
                Assert.AreNotEqual(1U, foe.Faction, $"{id} is not friendly");
                var foeStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual(((int)hitPoints, armor), (foeStat.Health, foeStat.Armor), $"{id}'s stats");
                Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == id), $"{id}: no package");
            }
            foreach (var (pool, creature, map, x, y, z, respawn) in new (uint, uint, uint, double, double, double, int)[]
            {
                (Andrews, Andrews, Map, 668, 339, -527, 20), (Lacey, Lacey, Quasso, 10.4, 46.17, -165, 20), (Prisoner, Prisoner, Quasso, -479.2, -47.06, 172, 20),
                (800035, Tech, Quasso, -162, 24.77, 318, 3000), (800037, Jrigarax, Quasso, -424.5, -49.23, 193, 3000)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((map, creature, (byte)1, (byte)1, respawn), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount, (int)row.RespawnTime), $"pool {pool}");
                Assert.IsLessThan(0.01, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
            }
            // Set 7: the Juggernaut a copy of the Crucible's 770041 (class 7722, 16700 hp) at level 45, two in each warehouse pool;
            // Room 04's pool a copy of Room 03's (531754: the Thunderhead Thrax Soldier 531101 2-3, 120 s); Lt. Brown
            // (creaturenamelanguage 9601) a copy of Harris' AFS row and look, level 45, no package.
            var juggernaut = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Juggernaut);
            Assert.AreEqual((0U, 45U, 7722U, 16700U), (juggernaut.NameId, juggernaut.Level, juggernaut.ClassId, juggernaut.MaxHitPoints), "the Juggernaut");
            Assert.AreNotEqual(1U, juggernaut.Faction, "the Juggernaut is not friendly");
            var juggernautStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Juggernaut);
            var crucibleStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == 770041);
            Assert.AreEqual((crucibleStat.Health, crucibleStat.Armor), (juggernautStat.Health, juggernautStat.Armor), "the Juggernaut's stats: 770041's");
            var brown = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Brown);
            Assert.AreEqual((9601U, 45U, 1U, 3846U), (brown.NameId, brown.Level, brown.Faction, brown.ClassId), "Lt. Brown");
            var brownStat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Brown);
            Assert.AreEqual((4500, 300), (brownStat.Health, brownStat.Armor), "Brown's stats");
            Assert.AreEqual(world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == 510008), world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == Brown), "Brown has Harris' look");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Juggernaut || row.Id == Brown), "set 7: no package");
            Assert.IsFalse(world.SpawnPoolEntries.AsNoTracking().Any(row => row.Id == Brown || row.Id == Juggernaut), "Brown a scene actor; the Juggernaut's id no pool");
            foreach (var (pool, creature, min, max, x, y, z, respawn, radius) in new (uint, uint, byte, byte, double, double, double, int, double)[]
            {
                (800039, Juggernaut, 2, 2, 137.2, 15.53, 227.8, 3000, 6), (800040, Juggernaut, 2, 2, -102, 15.53, 355.4, 3000, 6),
                // Room 04's pool 1.41 m onto the navmesh since the ground fixes (20271115000970: set 7's (-376, -17.33, 309)).
                (800041, 531101, 2, 3, -377, -17.33, 308, 1200, 15.3)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Quasso, creature, min, max, respawn), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount, (int)row.RespawnTime), $"pool {pool}");
                Assert.IsLessThan(0.01, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
                Assert.IsLessThan(0.01, System.Math.Abs(row.Radius - radius), $"pool {pool} radius");
            }
            var room4 = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == 800041);
            var room3 = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == 531754);
            Assert.AreEqual((room3.Creature2Id, room3.Creature2MaxCount, room3.Creature3Id, room3.Creature3MaxCount), (room4.Creature2Id, room4.Creature2MaxCount, room4.Creature3Id, room4.Creature3MaxCount), "Room 04: Room 03's");
            // Set 8: the four Black Cat officers (creaturenamelanguage 9567-9570) copies of Ida Hayner's (Pfund, Westhead) and Harris'
            // (Sharman, Kundla) rows and looks, level 44, friendly, each its own server-only package and pool (20) in the colony; the
            // Imperial Guard a copy of 520002 (9952, class 22627, 4900 hp, level 44); Zothgar (9949) Mitecht's Thrax boss class 10504,
            // level 44, 4900 hp, armour 420; each alone in his pool (300 s) in the Queen's Chamber; no package.
            foreach (var (id, name, copy, x, y, z) in new (uint, uint, uint, double, double, double)[]
            {
                // Pfund and Kundla on the north step since the play follow-up (row 28: set 8's (31, 152.5, -461), (41, 152.5, -461)).
                (Pfund, 9567, 510011, 33.5, 154.9, -441), (Sharman, 9568, 510008, 31, 154.43, -444), (Kundla, 9569, 510008, 40.5, 155, -441), (Westhead, 9570, 510011, 41, 154.43, -444)
            })
            {
                var officer = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                var original = world.CreatureEntries.AsNoTracking().Single(row => row.Id == copy);
                Assert.AreEqual((name, 44U, 1U, original.ClassId), (officer.NameId, officer.Level, officer.Faction, officer.ClassId), $"officer {id}");
                Assert.AreEqual(world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == copy), world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == id), $"officer {id}: {copy}'s look");
                Assert.AreEqual(id, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == id).PackageId, $"officer {id}: a server-only package");
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == id);
                Assert.AreEqual((Rivasa, id, (byte)1, (byte)1, 20), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount, (int)row.RespawnTime), $"pool {id}");
                Assert.IsLessThan(0.01, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {id} at ({x}, {y}, {z})");
            }
            var imperial = world.CreatureEntries.AsNoTracking().Single(row => row.Id == ImperialGuard);
            Assert.AreEqual((9952U, 44U, 22627U, 4900U), (imperial.NameId, imperial.Level, imperial.ClassId, imperial.MaxHitPoints), "the Imperial Guard");
            var zothgar = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Zothgar);
            Assert.AreEqual((9949U, 44U, 10504U, 4900U), (zothgar.NameId, zothgar.Level, zothgar.ClassId, zothgar.MaxHitPoints), "General Zothgar");
            Assert.AreEqual((4900, 420), (world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Zothgar).Health, world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Zothgar).Armor), "Zothgar's stats");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == ImperialGuard || row.Id == Zothgar), "the foes: no package");
            foreach (var (pool, creature, x, y, z) in new (uint, uint, double, double, double)[] { (800048, ImperialGuard, -48, 67.05, 402), (800050, Zothgar, -56, 66.93, 416) })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Rivasa, creature, (byte)1, (byte)1, 3000), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount, (int)row.RespawnTime), $"pool {pool}");
                Assert.IsLessThan(0.01, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
            }
            // Set 9 (ThunderheadFaultLeverTests pins its rows): Danners 800051, Zlinar 800052 and his pool 800053.
            Assert.IsFalse(world.CreatureEntries.AsNoTracking().Any(row => row.Id >= 800054 && row.Id <= 800999), "set 9 ends at 800053");
        }

        /// <summary>
        /// The client's own texts: the ids are written out here from the client tables (missionconversation,
        /// missionobjective, objectiveconversation), not taken from the data classes.
        /// </summary>
        [TestMethod]
        public void TitlesObjectivesAndTalksUseTheClientsTexts()
        {
            var expected = new (uint Mission, uint Title, (uint Objective, uint Name, uint Body, uint? Counter)[] Objectives)[]
            {
                // 1560's 3 "Item Tracker" (14202/14203) is left out (D5).
                (1560, 14176, new (uint, uint, uint, uint?)[] { (1, 14194, 14195, null), (2, 14200, 14201, null), (4, 14197, 14198, null) }),
                (1564, 14314, new (uint, uint, uint, uint?)[] { (1, 14319, 14320, 14321) }),
                (1565, 14322, new (uint, uint, uint, uint?)[] { (1, 14327, 14328, 14329) }),
                (1562, 14221, new (uint, uint, uint, uint?)[]
                {
                    (1, 14289, 14290, null), (2, 14297, 14298, 14299), (3, 14291, 14292, null), (4, 14293, 14294, null), (5, 14295, 14296, null)
                }),
                (1566, 14330, new (uint, uint, uint, uint?)[] { (1, 14382, 14383, null) }),
                (1226, 9684, new (uint, uint, uint, uint?)[] { (1, 9691, 9692, null) }),
                // 1225's 2 is server-only and hidden (the count of the ten bodies), with 1's texts.
                (1225, 9679, new (uint, uint, uint, uint?)[] { (1, 9700, 9701, null), (2, 9700, 9701, null) }),
                // 1898's 3 "Item Tracker" (19715/19716) and 1884's 4 "ItemTracker" (19464/19465) are left out (D5).
                (1898, 19474, new (uint, uint, uint, uint?)[] { (1, 19709, 19710, null), (2, 19712, 19713, null) }),
                (1884, 19289, new (uint, uint, uint, uint?)[] { (1, 19457, 19458, 19459), (2, 19460, 19461, null), (3, 19462, 19463, null) }),
                (1227, 9702, new (uint, uint, uint, uint?)[] { (1, 9707, 9708, null) }),
                // 1228 has no objective 2 in the client.
                (1228, 9709, new (uint, uint, uint, uint?)[] { (1, 9714, 9715, null), (3, 9716, 9717, null), (4, 17096, 17097, null) }),
                (1230, 9773, new (uint, uint, uint, uint?)[] { (1, 9781, 9782, null), (2, 9784, 9785, null), (3, 9786, 9787, 9788) }),
                // 1233's 6 is server-only and hidden (the count of the four clues), with 1's texts.
                (1233, 9815, new (uint, uint, uint, uint?)[]
                {
                    (1, 9822, 9823, null), (2, 9824, 9825, null), (3, 9827, 9828, null), (4, 9830, 9831, null), (5, 18514, 18515, null), (6, 9822, 9823, null),
                    // The set 3 follow-up's hidden 7 (server only, 1's texts): 6 done opens 5.
                    (7, 9822, 9823, null)
                }),
                // Set 4. 1570's 2 (the client's tracker) and its server-only 5 (2's texts) hidden.
                (1570, 14350, new (uint, uint, uint, uint?)[]
                {
                    (1, 14485, 14486, 14487), (2, 14488, 14489, 14490), (3, 14491, 14492, null), (4, 14493, 14494, 14495), (5, 14488, 14489, null)
                }),
                (1571, 14355, new (uint, uint, uint, uint?)[] { (1, 14496, 14497, null), (2, 14498, 14499, null) }),
                // 1883's 3 "Tracker" (19455/19456) and 1882's 2-8 (the client's page counters) are left out.
                (1883, 19284, new (uint, uint, uint, uint?)[] { (1, 19448, 19449, null), (2, 19452, 19453, 19454) }),
                (1882, 19233, new (uint, uint, uint, uint?)[] { (1, 19238, 19239, 19240), (9, 19407, 19408, null) }),
                (1573, 14365, new (uint, uint, uint, uint?)[] { (1, 14645, 14646, null) }),
                // Set 5. 1574's 4 "Tracker" (14903/14904) and 1886's 7 "KeyTracker" (19730/19731) are left out; 1886's server-only
                // 8-12 (the guards' areas) hidden with 7's texts.
                (1574, 14370, new (uint, uint, uint, uint?)[]
                {
                    (1, 14809, 14810, null), (2, 14811, 14812, null), (3, 14813, 14814, null), (5, 14897, 14898, null), (6, 14899, 14900, null), (7, 14901, 14902, null)
                }),
                (1575, 14375, new (uint, uint, uint, uint?)[] { (1, 15161, 15162, null), (2, 15163, 15164, null) }),
                (1886, 19299, new (uint, uint, uint, uint?)[]
                {
                    (1, 19717, 19718, null), (2, 19719, 19720, null), (3, 19722, 19723, null), (4, 19724, 19725, null), (5, 19726, 19727, null), (6, 19728, 19729, null),
                    (8, 19730, 19731, null), (9, 19730, 19731, null), (10, 19730, 19731, null), (11, 19730, 19731, null), (12, 19730, 19731, null)
                }),
                // Set 6. 1578 is the client's 3-5 of 1391 (no 1 and 2).
                (1391, 11933, new (uint, uint, uint, uint?)[]
                {
                    (1, 11940, 11941, null), (2, 11943, 11944, null), (3, 11945, 11946, 11947), (4, 11948, 11949, null), (5, 12280, 12281, null)
                }),
                (1578, 14500, new (uint, uint, uint, uint?)[] { (3, 14505, 14506, 14507), (4, 14508, 14509, null), (5, 14510, 14511, null) }),
                (1415, 12224, new (uint, uint, uint, uint?)[] { (1, 12591, 12592, null), (2, 12593, 12594, null) }),
                (1454, 12944, new (uint, uint, uint, uint?)[] { (1, 12949, 12950, null), (2, 12951, 12952, null) }),
                // Set 7. 1412's 3 and 4, 1413's 7 and 8 server only and hidden (1's texts), 1414's 8 the client's hidden one and its
                // server-only 9 (8's texts). 1413's 1 without the client's empty counter 12430.
                (1411, 12204, new (uint, uint, uint, uint?)[] { (1, 12278, 12279, null) }),
                (1412, 12209, new (uint, uint, uint, uint?)[] { (1, 12286, 12287, null), (2, 15924, 15925, null), (3, 12286, 12287, null), (4, 12286, 12287, null) }),
                (1413, 12214, new (uint, uint, uint, uint?)[]
                {
                    (1, 12428, 12429, null), (2, 12431, 12432, null), (3, 12433, 12434, null), (4, 12435, 12436, null), (5, 12700, 12701, null), (6, 12702, 12703, null),
                    (7, 12428, 12429, null), (8, 12428, 12429, null)
                }),
                (1414, 12219, new (uint, uint, uint, uint?)[]
                {
                    (1, 12461, 12462, null), (2, 12463, 12464, null), (3, 12465, 12466, null), (4, 12467, 12468, null), (5, 12469, 12470, null), (6, 12471, 12472, null),
                    (7, 12473, 12474, null), (8, 12483, 12484, null), (9, 12483, 12484, null)
                }),
                // Set 8 (missionobjective): 1424 1-3 (12355 Atta Imperial Guard Killed, 12390 General Zothgar Killed), hidden 4, 5;
                // 1425 1 (17224 Generators Destroyed), 2, hidden 3; 1426 1, 2 (12373 Guards Killed), 3 (12401 Flares Placed), 4-13
                // Strategic Location #8, #1-#7, #9, #10, hidden 14; 1427 1 (12411 Teleporters Disabled), 2-7 Teleporter Alpha-Foxtrot.
                (1424, 12346, new (uint, uint, uint, uint?)[] { (1, 12351, 12352, null), (2, 12353, 12354, 12355), (3, 12356, 12357, 12390), (4, 12351, 12352, null), (5, 12351, 12352, null) }),
                (1425, 12359, new (uint, uint, uint, uint?)[] { (1, 17222, 17223, 17224), (2, 17225, 17226, null), (3, 17225, 17226, null) }),
                (1426, 12364, new (uint, uint, uint, uint?)[]
                {
                    (1, 12369, 12370, null), (2, 12371, 12372, 12373), (3, 12374, 12375, 12401), (4, 16140, 16141, null), (5, 16142, 16143, null),
                    (6, 16144, 16145, null), (7, 16146, 16147, null), (8, 16148, 16149, null), (9, 16150, 16151, null), (10, 16152, 16153, null),
                    (11, 16154, 16155, null), (12, 16156, 16157, null), (13, 16158, 16159, null), (14, 12369, 12370, null)
                }),
                (1427, 12377, new (uint, uint, uint, uint?)[]
                {
                    (1, 12382, 12383, 12411), (2, 17227, 17228, null), (3, 17229, 17230, null), (4, 17231, 17232, null), (5, 17233, 17234, null),
                    (6, 17235, 17236, null), (7, 17237, 17238, null)
                }),
                // Set 9 (missionobjective): 1764 2-10 but 7 "Power Conduit View" (17604/17605, left out), 2's counter 17538 left out,
                // 5 and 10 "Hammer Power Conduit" 17545/17629; 1765 1, 2, hidden 3 (1's texts); 1766 1-3, hidden 4 (2's texts), 5 (1's).
                (1764, 17520, new (uint, uint, uint, uint?)[]
                {
                    (2, 17536, 17537, null), (3, 17539, 17540, null), (4, 17541, 17542, null), (5, 17543, 17544, 17545), (6, 17602, 17603, null),
                    (8, 17623, 17624, null), (9, 17625, 17626, null), (10, 17627, 17628, 17629)
                }),
                (1765, 17608, new (uint, uint, uint, uint?)[] { (1, 17633, 17634, null), (2, 17649, 17650, null), (3, 17633, 17634, null) }),
                (1766, 17613, new (uint, uint, uint, uint?)[] { (1, 17635, 17636, null), (2, 17637, 17638, null), (3, 17651, 17652, null), (4, 17637, 17638, null), (5, 17635, 17636, null) })
            };
            using var harness = WildernessRuntimeTestHarness.Create();
            foreach (var (mission, title, objectives) in expected)
            {
                Assert.AreEqual(title, harness.World.MissionContentDefinitionEntries.AsNoTracking()
                    .Single(entry => entry.MissionId == mission && entry.ContentRevision == Revision).ClientNameTextId, $"{mission} title");
                var actual = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking()
                    .Where(entry => entry.MissionId == mission && entry.ContentRevision == Revision).ToArray();
                CollectionAssert.AreEquivalent(objectives.Select(row => row.Objective).ToArray(), actual.Select(row => row.ObjectiveId).ToArray(), $"{mission} objectives");
                foreach (var (objective, name, body, counter) in objectives)
                {
                    var row = actual.Single(entry => entry.ObjectiveId == objective);
                    Assert.AreEqual((name, body, counter), (row.ClientNameTextId, row.ClientBodyTextId, row.ClientCounter0TextId), $"{mission}.{objective}");
                    Assert.IsNull(row.ClientCounter1TextId, $"{mission}.{objective} counter1");
                    Assert.IsNull(row.ClientCounter2TextId, $"{mission}.{objective} counter2");
                }
            }

            // The talks at the client's packages, variant 1: 1560,1 Howry 1395, 1560,4 Dempster 1396, 1560,2 MacGruber 1393; 1566,1
            // Karter 1413; 1226,1 Irial 1379; 1898,1 Swona 2354, 1898,2 Cisra 1390; 1884,3 Irial 1379 variant 851 (the delivery choice).
            var talks = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.Conversation)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId, entry.NpcPackageId, entry.PlayerFlagId))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.PlayerFlagId).ToArray();
            // Set 4: 1882,1 Eiserloh 2350, each quiz page 836-841 twice (the right and the wrong answers), 842 and 843; 1883,1
            // Eiserloh 2350 variants 1 and 850.
            var quiz = Enumerable.Range(836, 6).SelectMany(variant => new (uint, uint, uint?, uint?)[] { (1882, 1, 2350, (uint)variant), (1882, 1, 2350, (uint)variant) })
                .Concat(new (uint, uint, uint?, uint?)[] { (1882, 1, 2350, 842), (1882, 1, 2350, 843), (1883, 1, 2350, 1), (1883, 1, 2350, 850) });
            CollectionAssert.AreEqual(new (uint, uint, uint?, uint?)[]
            {
                (1226, 1, 1379, 1), (1228, 3, 1379, 1), (1230, 1, 1380, 1), (1233, 2, 1378, 1), (1233, 3, 1377, 1), (1233, 4, 1379, 1),
                (1233, 5, 1380, 1),
                // Set 6: 1391,1 Andrews 1647, 1391,5 Lacey 1676, 1415,2 Jawan 1648, 1454,2 Andrews 1647 (variant 1 each).
                (1391, 1, 1647, 1), (1391, 5, 1676, 1), (1415, 2, 1648, 1), (1454, 2, 1647, 1),
                (1560, 1, 1395, 1), (1560, 2, 1393, 1), (1560, 4, 1396, 1), (1566, 1, 1413, 1),
                // Set 6: 1578,5 Lacey 1676.
                (1578, 5, 1676, 1)
            }.Concat(quiz).Concat(new (uint, uint, uint?, uint?)[]
            {
                // Set 5: 1886,2 Barnes 2363 variant 1.
                (1884, 3, 1379, 851), (1886, 2, 2363, 1), (1898, 1, 2354, 1), (1898, 2, 1390, 1)
            }).ToArray(), talks);

            // The kills (CreatureKilled, counter 0): 1564 twelve Thrax Soldier Mark VI 531101, 1565 Juroaz once. 1562's monitors:
            // each letter its own scene result of scenario 1, 2 all four (counter 1). 1225's hidden 2: ten bodies' results (counter
            // 1), 10. 1884: Grundran once; 2 the box's result.
            var killed = (byte)MissionProgressEventKind.CreatureKilled;
            var held = (byte)MissionProgressEventKind.ItemAcquired;
            var scene = (byte)MissionProgressEventKind.ScenarioEvent;
            var cleared = (byte)MissionProgressEventKind.SpawnPoolCleared;
            var progress = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.ProgressEvent).AsEnumerable()
                .Select(entry => (entry.MissionId, entry.ObjectiveId, entry.EventKind, entry.SubjectId, entry.CounterId, entry.TargetValue))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.SubjectId).ToArray();
            // Set 3: 1227 the Abomination Core held (class 25293); 1228 the terminal's result; 1230's hidden 3 the three mantas
            // (counter 2); 1233 Rein's anklet held (25318), its hidden 6 the four clues' results (counter 1).
            CollectionAssert.AreEqual(Enumerable.Range(1, 10).Select(body => ((uint)1225, (uint)2, (byte?)scene, (uint?)body, (uint?)1, (uint?)10)).Concat(new (uint, uint, byte?, uint?, uint?, uint?)[]
            {
                (1227, 1, held, 25293, null, 1), (1228, 1, scene, 1, 1, null),
                (1230, 3, scene, 1, 2, 3), (1230, 3, scene, 2, 2, 3), (1230, 3, scene, 3, 2, 3),
                // 1233's hidden 6 an objective aggregation of 1-4 since the set 3 follow-up: no progress rule of its own.
                (1233, 1, held, 25318, null, 1),
                // Set 6: 1391 and 1578 the Tech once and the console's result; 1415 the Bane Battle Plans held (25915); 1454 the
                // keyboard's result.
                (1391, 3, killed, Tech, 0, 1), (1391, 4, scene, 1, 1, null),
                // Set 7: 1411 the panel's result; 1412 each warehouse's pool cleared or its switch's result; 1413 each room's pool
                // cleared, the poison's and the receptor's results; 1414 the Kill Switch's and the Cell Door Control's.
                (1411, 1, scene, 1, 1, null), (1412, 1, scene, 1, 1, null), (1412, 1, cleared, 800039, null, null), (1412, 2, scene, 1, 2, null), (1412, 2, cleared, 800040, null, null),
                (1413, 1, cleared, 531756, null, null), (1413, 2, cleared, 531755, null, null), (1413, 3, cleared, 531754, null, null), (1413, 4, cleared, 800041, null, null),
                (1413, 5, scene, 1, 1, null), (1413, 6, scene, 1, 2, null), (1414, 5, scene, 1, 1, null), (1414, 6, scene, 1, 2, null),
                (1415, 1, held, 25915, null, 1),
                // Set 8: 1424 the Guard and Zothgar once; 1425 each generator's result (2), its hidden 3 each technician's (3); 1426
                // each guard's (3), 3 each flare's (10), each location its own flare's, hidden 14 each body's (2); 1427 1 each site's (6),
                // each teleporter its own.
                (1424, 2, killed, ImperialGuard, 0, 1), (1424, 3, killed, Zothgar, 0, 1),
                (1425, 1, scene, 1, 1, 2), (1425, 1, scene, 2, 1, 2), (1425, 3, scene, 1, 2, 3), (1425, 3, scene, 2, 2, 3), (1425, 3, scene, 3, 2, 3),
                (1426, 2, scene, 1, 1, 3), (1426, 2, scene, 2, 1, 3), (1426, 2, scene, 3, 1, 3), (1426, 3, scene, 1, 3, 10), (1426, 3, scene, 2, 3, 10), (1426, 3, scene, 3, 3, 10), (1426, 3, scene, 4, 3, 10),
                (1426, 3, scene, 5, 3, 10), (1426, 3, scene, 6, 3, 10), (1426, 3, scene, 7, 3, 10), (1426, 3, scene, 8, 3, 10), (1426, 3, scene, 9, 3, 10), (1426, 3, scene, 10, 3, 10), (1426, 4, scene, 8, 3, null),
                (1426, 5, scene, 1, 3, null), (1426, 6, scene, 2, 3, null), (1426, 7, scene, 3, 3, null), (1426, 8, scene, 4, 3, null), (1426, 9, scene, 5, 3, null), (1426, 10, scene, 6, 3, null), (1426, 11, scene, 7, 3, null),
                (1426, 12, scene, 9, 3, null), (1426, 13, scene, 10, 3, null), (1426, 14, scene, 1, 2, 2), (1426, 14, scene, 2, 2, 2),
                (1427, 1, scene, 1, 1, 6), (1427, 1, scene, 2, 1, 6), (1427, 1, scene, 3, 1, 6), (1427, 1, scene, 4, 1, 6), (1427, 1, scene, 5, 1, 6), (1427, 1, scene, 6, 1, 6),
                (1427, 2, scene, 1, 1, null), (1427, 3, scene, 2, 1, null), (1427, 4, scene, 3, 1, null), (1427, 5, scene, 4, 1, null), (1427, 6, scene, 5, 1, null), (1427, 7, scene, 6, 1, null),
                (1454, 1, scene, 1, 1, null),
                (1562, 1, scene, 1, 1, null), (1562, 2, scene, 1, 1, 4), (1562, 2, scene, 2, 1, 4), (1562, 2, scene, 3, 1, 4), (1562, 2, scene, 4, 1, 4),
                (1562, 3, scene, 2, 1, null), (1562, 4, scene, 3, 1, null), (1562, 5, scene, 4, 1, null),
                (1564, 1, killed, 531101, 0, 12), (1565, 1, killed, Juroaz, 0, 1),
                // Set 4: 1570 eight Flaregashers 540029 and twelve Brimstone Lashers; 1571 the Telemetry Matrix held (26479), 2 the
                // console's result; 1573 fifteen Male Atta Glands held (26488); 1883 twelve Vashtar Pass Lashers.
                (1570, 1, killed, 540029, 0, 8), (1570, 4, killed, BrimstoneLasher, 0, 12),
                (1571, 1, held, 26479, null, 1), (1571, 2, scene, 1, 1, null), (1573, 1, held, 26488, null, 15),
                // Set 5: 1575 the device's result and Painrox's head held (26515); 1886 each console's result of scenario 20.
                (1575, 1, scene, 1, 1, null), (1575, 2, held, 26515, null, 1),
                (1578, 3, killed, Tech, 0, 1), (1578, 4, scene, 1, 1, null),
                // Set 9: 1764 the lock's (1), console A's (2), each West conduit's (3), the Yankee Key held (25327), the security
                // console's (4), each East conduit's (5); 1765's hidden 3 ten Atta (531098-531100); 1766 the generator's (5), hidden 5
                // each Bane's (1).
                (1764, 3, scene, 1, 1, null), (1764, 4, scene, 1, 2, null), (1764, 5, scene, 1, 3, 2), (1764, 5, scene, 2, 3, 2), (1764, 6, held, 25327, null, 1),
                (1764, 9, scene, 1, 4, null), (1764, 10, scene, 1, 5, 2), (1764, 10, scene, 2, 5, 2),
                (1765, 3, killed, 531098, 0, 10), (1765, 3, killed, 531099, 0, 10), (1765, 3, killed, 531100, 0, 10),
                (1766, 3, scene, 1, 5, null), (1766, 5, scene, 1, 1, 4), (1766, 5, scene, 2, 1, 4), (1766, 5, scene, 3, 1, 4), (1766, 5, scene, 4, 1, 4),
                (1883, 2, killed, VashtarLasher, 0, 12),
                (1884, 1, killed, Grundran, 0, 1), (1884, 2, scene, 1, 1, null),
                (1886, 1, scene, 1, 20, null), (1886, 3, scene, 2, 20, null), (1886, 4, scene, 3, 20, null), (1886, 5, scene, 4, 20, null), (1886, 6, scene, 5, 20, null)
            }).ToArray(), progress);
        }

        /// <summary>
        /// The order (TaRapedia): 1560 none; 1564 and 1562 after 1560; 1565 after 1564; 1566 after 1565 and 1562; 1225 after 1226;
        /// 1226, 1898 and 1884 none.
        /// </summary>
        [TestMethod]
        public void TheChainFollowsTaRapedia()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var prerequisites = harness.World.MissionPrerequisiteEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.Kind, entry.RequiredMissionId, entry.RequiredMissionState))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.RequiredMissionId).ToArray();
            var done = (byte)MissionState.Completed;
            var kind = MissionPrerequisiteKind.MissionCompleted;
            CollectionAssert.AreEqual(new (uint, MissionPrerequisiteKind, uint?, byte?)[]
            {
                (1225, kind, 1226, done), (1227, kind, 1225, done), (1228, kind, 1227, done), (1230, kind, 1228, done),
                // Set 6: 1415 after 1391 (TaRapedia); 1391, 1578 and 1454 none.
                // Set 7: Headquarters' chain, each after the one before (TaRapedia); 1411 after Bug Em.
                (1411, kind, 1391, done), (1412, kind, 1411, done), (1413, kind, 1412, done), (1414, kind, 1413, done),
                (1415, kind, 1391, done), (1562, kind, 1560, done), (1564, kind, 1560, done), (1565, kind, 1564, done), (1566, kind, 1562, done), (1566, kind, 1565, done),
                (1571, kind, 1570, done), (1574, kind, 1573, done), (1575, kind, 1574, done),
                // Set 9: 1764 and 1765 level 47 (TaRapedia); 1766 after 1764.
                (1764, MissionPrerequisiteKind.PlayerLevelAtLeast, null, null), (1765, MissionPrerequisiteKind.PlayerLevelAtLeast, null, null), (1766, kind, 1764, done),
                (1882, kind, 1883, done)
            }, prerequisites);
            Assert.IsFalse(harness.World.Set<MissionRepeatPolicyEntry>().AsNoTracking().Any(entry => entry.ContentRevision == Revision));
        }

        /// <summary>The missions' sources and how far each is trusted: the client 1.0, TaRapedia 0.5, the reconstruction 0.3.</summary>
        [TestMethod]
        public void TheSourcesAreTrustedAsFarAsTheyGo()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var evidence = harness.World.MissionEvidenceEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).ToArray();
            // 1578: TaRapedia has no page of its own (an alternate-title match on Bug Em's): 0.3.
            foreach (var mission in MissionIds)
                CollectionAssert.AreEqual(new[]
                    {
                        (MissionEvidenceSourceKind.Client, 1.0), (MissionEvidenceSourceKind.Documentation, mission == 1578 ? 0.3 : 0.5), (MissionEvidenceSourceKind.Reconstruction, 0.3)
                    },
                    evidence.Where(entry => entry.MissionId == mission).OrderBy(entry => entry.EvidenceId)
                        .Select(entry => (entry.SourceKind, entry.Confidence)).ToArray(), $"{mission} evidence");
        }

        /// <summary>The rewards: XP and credits of TaRapedia, the four items (or stacks) to choose one of (written out here).</summary>
        [TestMethod]
        public void TheRewardsAreTaRapediasWithOneItemToChoose()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            foreach (var (mission, experience, credits, items) in new (uint, uint, uint, (uint, uint)[])[]
            {
                // The stacks by the client's names: Class VIII Res Trauma Kit 47600, Concussion Grenade 111019, Basic Med Pack
                // 45063, Fragmentation Grenade 45447, EMP Bomb 111233.
                (1560, 42500, 4000, new (uint, uint)[] { (45063, 6), (45447, 3), (47600, 1), (111019, 3) }),
                // The lowest template of TaRapedia's kind and version in the band of level 42 (ESTIMATE).
                (1564, 90000, 6150, new (uint, uint)[] { (12131, 1), (14492, 1), (45762, 1), (48712, 1) }),
                (1565, 90000, 6150, new (uint, uint)[] { (12904, 1), (30474, 1), (34503, 1), (35889, 1) }),
                (1562, 90000, 6150, new (uint, uint)[] { (23191, 1), (35149, 1), (35740, 1), (40114, 1) }),
                (1566, 45000, 4100, new (uint, uint)[] { (45063, 6), (45447, 3), (111019, 3), (111233, 1) }),
                // Class VIII EMP Grenade 111029, Incendiary Grenade 111039, EMP Bomb 111233, Armor Charger 118899.
                (1226, 50000, 4300, new (uint, uint)[] { (111029, 4), (111039, 4), (111233, 2), (118899, 2) }),
                // The version of TaRapedia's icons in the band of level 42: Graviton V04 Helmet, Mech V04, Stealth V02, Bio V04 Gloves.
                (1225, 100000, 6450, new (uint, uint)[] { (25119, 1), (34116, 1), (38952, 1), (46013, 1) }),
                // Class IX Advanced Med Pack 45068, Fragmentation Grenade 45448, Concussion Grenade 111020, Armor Charger 118900.
                (1898, 55000, 2200, new (uint, uint)[] { (45068, 2), (45448, 4), (111020, 4), (118900, 2) }),
                // UNC weapons of TaRapedia's kinds in the band of level 42: Pulse Rifle (Rifle_EMP 41-45), Cryogenic Net Gun (NetGun_Ice
                // 41-45), Leech Gun (LeechGun_Physical 39-43), Cryogenic RPG Launcher (GrenadeLauncher_Ice 40-44).
                (1227, 100000, 6450, new (uint, uint)[] { (11957, 1), (12129, 1), (45763, 1), (47948, 1) }),
                // Photonic Shotgun (Shotgun_v1_Laser 42-46), Photonic Blade (Blade_Laser 41-45), Incendiary Staff (Staff_Fire 40-44).
                (1230, 120000, 6750, new (uint, uint)[] { (11983, 1), (12105, 1), (49496, 1) }),
                // Set 4, the lowest template of TaRapedia's kind and version in the band of level 42 (ESTIMATE): Graviton V02 Vest,
                // Mech V04 Legs, Stealth V02 Vest, Bio V04 Vest.
                (1570, 90000, 6150, new (uint, uint)[] { (24086, 1), (34374, 1), (39340, 1), (46037, 1) }),
                // Rifle Physical 41-45, Virulent Disperser 42-46, EMP Torqueshell 38-42, Area Repair Tool 40-44 (all Uncommon).
                (1571, 90000, 6150, new (uint, uint)[] { (11937, 1), (12077, 1), (49596, 1), (119334, 1) }),
                // Hazmat V01 Legs and Reflective V01 Legs (Common: the version's only), Motor Assist V06 Legs, Mech V04 Vest.
                (1573, 120000, 6750, new (uint, uint)[] { (12932, 1), (13433, 1), (30628, 1), (34503, 1) }),
                // Virulent Disperser, Electric Pistol 40-44, EMP Torqueshell, Area Repair Tool.
                (1882, 90000, 6150, new (uint, uint)[] { (12077, 1), (14534, 1), (49596, 1), (119334, 1) }),
                // Set 5: TaRapedia's kinds, the lowest Uncommon template in the band of level 42 (ESTIMATE): Electric Pistol 40-44,
                // Area Repair Tool 40-44, Cryogenic Disperser 42-46, Electric Torqueshell 38-42; Electric Rifle 41-45, Fire Injection
                // Gun 42-46, Electric Machine Gun 38-42, Sonic Rocket Launcher 39-43.
                (1574, 240000, 6750, new (uint, uint)[] { (12069, 1), (14534, 1), (49576, 1), (119334, 1) }),
                (1575, 120000, 6750, new (uint, uint)[] { (11953, 1), (12143, 1), (15111, 1), (49172, 1) }),
                // Set 6, TaRapedia's names, grade 4: Armor Module: Resist EMP 123021, Weapon Module: Debuff EMP Resist 123171, Steal
                // Adrenaline 123261, Debuff Ice Resist 123181; Class IX Basic Med Pack 45066, Res Trauma Kit 47601, Concussion Grenade
                // 111020, EMP Grenade 111030.
                (1391, 120000, 9000, new (uint, uint)[] { (123021, 1), (123171, 1), (123181, 1), (123261, 1) }),
                (1454, 60000, 6750, new (uint, uint)[] { (45066, 6), (47601, 1), (111020, 3), (111030, 3) }),
                // Set 7, TaRapedia's names and counts: Class VIII Basic Med Pack (Consumable_Medpack_08A_40) 45063, Fragmentation
                // Grenade 45447, Cryogenic Grenade 111049, EMP Bomb 111233; Mech V06 Legs 46150 and Stealth V05 Vest 41297 (Rare, the
                // versions' only class at 45), Hazmat V03 Boots 21120, Motor Assist V06 Boots 30187 (1412's XP ESTIMATE); Blade
                // Physical 12095, Field Repair Direct 18288 (Conical), Polarity Gun Ice 12137 (Endothermic), Rocket Launcher 12081;
                // Staff EMP 12047 (Pulse), Leech Gun Fire 12057 (Incendiary), Torqueshell Rifle 12111, Field Repair Area 119102 (Radial).
                (1411, 55000, 6600, new (uint, uint)[] { (45063, 6), (45447, 3), (111049, 3), (111233, 1) }),
                (1412, 120000, 9000, new (uint, uint)[] { (21120, 1), (30187, 1), (41297, 1), (46150, 1) }),
                (1413, 120000, 9000, new (uint, uint)[] { (12081, 1), (12095, 1), (12137, 1), (18288, 1) }),
                (1414, 120000, 9000, new (uint, uint)[] { (12047, 1), (12057, 1), (12111, 1), (119102, 1) }),
                // Set 8, TaRapedia's kinds, the lowest Uncommon template in the mission's band (ESTIMATE): Polarity Gun Ice 43-47, Net Gun
                // Ice 41-45, Rocket Launcher Laser 44-48 (Laser Cannon), Pistol Electric 40-44; Torqueshell Sonic 43-47, Grenade Launcher
                // Fire 40-44 (Incendiary RPG), Rocket Launcher Sonic 39-43 (Sonic Cannon), Shotgun Laser 42-46 (Photonic); Torqueshell
                // EMP 43-47, Grenade Launcher Fire, Leech Gun 39-43, Machine Gun Electric 43-47 (Chaingun); Reflective V03 Vest,
                // Hazmat V03 Boots (39-43), Reflective V03 Helmet 39-43, Motor Assist V07 Boots 38-42 (the nearest versions).
                (1424, 190000, 10750, new (uint, uint)[] { (12087, 1), (12129, 1), (12137, 1), (14534, 1) }),
                (1425, 180000, 10250, new (uint, uint)[] { (11983, 1), (12119, 1), (47916, 1), (49172, 1) }),
                (1426, 190000, 10750, new (uint, uint)[] { (12027, 1), (12117, 1), (45763, 1), (47916, 1) }),
                (1427, 190000, 10750, new (uint, uint)[] { (21100, 1), (30935, 1), (36638, 1), (36937, 1) }),
                // Set 9, TaRapedia's items (Rare), the lowest template of each class: Graviton V06 Legs, Stealth V06 Boots, Mech V06
                // Gloves, Bio V06 Helmet; MotorAssist V11 Legs and Gloves, Reflective V05 Vest, Hazmat V05 Helmet; Sonic Rocket Launcher,
                // Electric Rifle, Fire Injection Gun, Electric Machine Gun (RAR 50).
                (1764, 300000, 10000, new (uint, uint)[] { (26578, 1), (46103, 1), (46135, 1), (46167, 1) }),
                (1765, 150000, 10000, new (uint, uint)[] { (26809, 1), (26810, 1), (26864, 1), (26931, 1) }),
                (1766, 300000, 12500, new (uint, uint)[] { (48061, 1), (48161, 1), (50532, 1), (50563, 1) })
            })
            {
                var reward = harness.World.Set<MissionRewardDefinitionEntry>().AsNoTracking()
                    .Single(entry => entry.MissionId == mission && entry.ContentRevision == Revision);
                Assert.AreEqual((experience, credits, (byte)1), (reward.Experience, reward.Credits, reward.SelectionCount), $"{mission}");
                CollectionAssert.AreEqual(items, harness.World.MissionRewardItemEntries.AsNoTracking()
                    .Where(entry => entry.MissionId == mission && entry.ContentRevision == Revision).AsEnumerable()
                    .Select(entry => (entry.ItemTemplateId, entry.Quantity)).OrderBy(entry => entry.ItemTemplateId).ToArray(), $"{mission} items");
            }
            // 1884: no source (ESTIMATE: Feeling Pressure's and Showing Off's XP and credits), no items.
            var salvage = harness.World.Set<MissionRewardDefinitionEntry>().AsNoTracking().Single(entry => entry.MissionId == 1884 && entry.ContentRevision == Revision);
            Assert.AreEqual((90000U, 6150U, (byte)0), (salvage.Experience, salvage.Credits, salvage.SelectionCount), "1884");
            Assert.IsFalse(harness.World.MissionRewardItemEntries.AsNoTracking().Any(entry => entry.MissionId == 1884 && entry.ContentRevision == Revision), "1884 items");
            // 1228: TaRapedia's XP and credits, no items; 1233: no source (ESTIMATE: Bait and Destroy's), no items; 1883: no source (as 1884).
            foreach (var (mission, experience, credits) in new (uint, uint, uint)[] { (1228, 240000, 9000), (1233, 100000, 6450), (1883, 90000, 6150), (1886, 90000, 6150),
                // Set 6: 1415 TaRapedia's, no items; 1578 no source (ESTIMATE: Bug Em's).
                (1415, 220000, 11750), (1578, 120000, 9000) })
            {
                var reward = harness.World.Set<MissionRewardDefinitionEntry>().AsNoTracking().Single(entry => entry.MissionId == mission && entry.ContentRevision == Revision);
                Assert.AreEqual((experience, credits, (byte)0), (reward.Experience, reward.Credits, reward.SelectionCount), $"{mission}");
                Assert.IsFalse(harness.World.MissionRewardItemEntries.AsNoTracking().Any(entry => entry.MissionId == mission && entry.ContentRevision == Revision), $"{mission} items");
            }
        }

        /// <summary>
        /// The markers: all on Ligo Thunderhead but 1566's (Karter, Ashen Desert) (MissionMarkerProjection); keyed above
        /// UnnamedFrom but 1562's four, the client's names 262-265 "Surveillance Monitor 'L'" .. "'O'", 1225's 148 "Dead Brann
        /// Soldier" and 1884's 388 "Downed Dropship" (missionobjectiveindicatorlanguage); every objective but 1225's hidden 2 has one.
        /// </summary>
        [TestMethod]
        public void EveryObjectiveHasAMarkerOnItsMap()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var indicators = harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).ToArray();
            Assert.HasCount(Indicators, indicators);
            var catalog = new MissionContentCatalog(harness, new Dictionary<uint, Mission>(), null);
            catalog.Load();
            var named = new Dictionary<(uint, uint), uint> { [(1562, 1)] = 262, [(1562, 3)] = 263, [(1562, 4)] = 264, [(1562, 5)] = 265, [(1225, 1)] = 148, [(1884, 2)] = 388, [(1228, 1)] = 149, [(1570, 3)] = 268, [(1571, 2)] = 321, [(1882, 9)] = 384,
                [(1574, 1)] = 269, [(1574, 2)] = 270, [(1574, 5)] = 271, [(1574, 6)] = 272, [(1574, 7)] = 273, [(1575, 1)] = 286, [(1575, 2)] = 287,
                [(1886, 1)] = 398, [(1886, 3)] = 399, [(1886, 4)] = 400, [(1886, 5)] = 401, [(1886, 6)] = 402,
                // Set 6: 198 "Bane Communications Center", 207 "Medic Lacey", 208 "Thrax Lieutenant", 206 "Quasso Station Prison".
                [(1391, 4)] = 198, [(1391, 5)] = 207, [(1578, 4)] = 198, [(1578, 5)] = 207, [(1415, 1)] = 208, [(1454, 1)] = 206,
                // Set 7: 210 "Bane Landing Pad", 199/200 "Juggernaut Warehouse 01/02", 202-205 "Bane Stasis Room 01-04", 206, 207.
                // 1411's 1, 1412's 1 and 2 and 1414's 1 have an unnamed marker beside the named one (the panel, the switches, the cell).
                [(1411, 1)] = 210, [(1412, 1)] = 199, [(1412, 2)] = 200, [(1413, 1)] = 202, [(1413, 2)] = 203, [(1413, 3)] = 204, [(1413, 4)] = 205,
                [(1414, 1)] = 206, [(1414, 7)] = 207,
                // Set 8: 123 "Queen Chamber", 243 "Bane Generator" (1425's one between its two generators, 1427's on each site).
                [(1424, 1)] = 123, [(1425, 1)] = 243, [(1427, 2)] = 243, [(1427, 3)] = 243, [(1427, 4)] = 243, [(1427, 5)] = 243, [(1427, 6)] = 243, [(1427, 7)] = 243 };
            // Set 6's markers in Quasso Station (2105) but Andrews', Jawan's and the station's door on Ligo Thunderhead (1391's
            // markers 1 and 2, 1415's and 1454's 1).
            // Set 9: 151 and 154 the hammer consoles (1764's 4 and 9); 1764's 5 and 10 each 97 and 332 "Power Conduit" (below).
            named[(1764, 4)] = 151;
            named[(1764, 9)] = 154;
            var conduits = new[] { (1764U, 5U), (1764U, 10U) };
            uint MapOf(Rasa.Structures.World.MissionIndicatorEntry row) => row.MissionId == 1566 ? Ashen : InQuasso(row.MissionId, row.IndicatorId) ? Quasso : InRivasa(row.MissionId) ? Rivasa : InFaultLever(row.MissionId) ? FaultLever : Map;
            Assert.AreEqual(9 + 20, indicators.Count(row => MapOf(row) == Quasso), "set 6: 1391's four, 1578's three, 1415's one, 1454's one in the station; set 7's twenty");
            Assert.AreEqual(RivasaIndicators, indicators.Count(row => MapOf(row) == Rivasa), "set 8's in the colony");
            Assert.AreEqual(FaultIndicators, indicators.Count(row => MapOf(row) == FaultLever), "set 9's in the Fault Lever");
            foreach (var key in conduits)
                CollectionAssert.AreEquivalent(new uint[] { 97, 332 }, indicators.Where(row => (row.MissionId, row.ObjectiveId) == key).Select(row => row.IndicatorId).ToArray(), $"{key}: the two conduits");
            foreach (var row in indicators)
            {
                if (conduits.Contains((row.MissionId, row.ObjectiveId)))
                    continue;
                Assert.AreEqual(MapOf(row), MissionMarkerProjection.ResolveMap(catalog, row.MissionId, row.ObjectiveId,
                    new MissionIndicator { IndicatorId = row.IndicatorId }), $"mission {row.MissionId} objective {row.ObjectiveId}: on its map");
                if (named.TryGetValue((row.MissionId, row.ObjectiveId), out var name) && row.IndicatorId < MissionIndicator.UnnamedFrom)
                    Assert.AreEqual(name, row.IndicatorId, $"mission {row.MissionId} objective {row.ObjectiveId}: the client's name");
                else
                    Assert.IsGreaterThan(MissionIndicator.UnnamedFrom, row.IndicatorId, $"mission {row.MissionId} objective {row.ObjectiveId}");
            }
            foreach (var ((mission, objective), name) in named)
                Assert.IsTrue(indicators.Any(row => row.MissionId == mission && row.ObjectiveId == objective && row.IndicatorId == name), $"{mission}.{objective}: the client's name {name}");
            // Set 7: the unnamed marker beside a named one (written out).
            foreach (var key in new[] { (1411U, 1U), (1412U, 1U), (1412U, 2U), (1414U, 1U) })
                Assert.AreEqual(2, indicators.Count(row => (row.MissionId, row.ObjectiveId) == key), $"{key}: a named and an unnamed marker");
            var marked = indicators.Select(row => (row.MissionId, row.ObjectiveId)).ToHashSet();
            var objectives = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId)).ToArray();
            Assert.HasCount(3 + 1 + 1 + 5 + 1 + 1 + 2 + 2 + 3 + 1 + 3 + 3 + 7 + 5 + 2 + 2 + 2 + 1 + 6 + 2 + 11 + 5 + 3 + 2 + 2 + 1 + 4 + 8 + 9 + 5 + 3 + 14 + 7 + 8 + 3 + 5, objectives, "the objectives are read");
            // Not marked: the hidden ones (1225's 2, 1230's 2 and 3, 1233's 6 and 7, 1570's 2 and 5; set 7's 1412's 3 and 4, 1413's 7
            // and 8, 1414's 8 and 9).
            var missing = objectives.Where(key => !marked.Contains(key) && key is not (1225, 2) and not (1230, 2) and not (1230, 3) and not (1233, 6) and not (1233, 7)
                and not (1570, 2) and not (1570, 5) && !(key.MissionId == 1886 && key.ObjectiveId >= 8)
                && key is not (1412, 3) and not (1412, 4) and not (1413, 7) and not (1413, 8) and not (1414, 8) and not (1414, 9)
                && key is not (1424, 4) and not (1424, 5) and not (1425, 3) and not (1426, 14)
                && key is not (1765, 3) and not (1766, 4) and not (1766, 5)).ToArray();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        /// <summary>
        /// The scenes: 1560's crate (E104 Supplies, client item class 26469, template 111206) at the accept; 1562's four blanks
        /// (Blank Surveillance Disk, 26476, 111213) at the accept and its four monitors, each the client's human monitor
        /// UsableTwoStateHumComputerV01V06 (class 9478; usabledata lookup[9478][0] = 1, the argument the client sends; off 55,
        /// on 56) under the client's names 182-185 (usablenameoverride THUNDERHEAD_SURVEILANCE_MONITOR_L .. _O), each giving its
        /// letter's data disc (26472-26475, templates 111209-111212) on its objective's counter.
        /// </summary>
        [TestMethod]
        public void TheScenesUseTheClientsItemsAndMonitor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            CollectionAssert.AreEquivalent(new uint[] { 1560, 1562, 1564, 1565, 1566, 1225, 1884, 1898, 1227, 1228, 1230, 1233, 1570, 1571, 1883, 1882, 1573, 1574, 1575, 1886, 1391, 1578, 1415, 1454, 1411, 1412, 1413, 1414, 1424, 1425, 1426, 1427, 1764, 1765, 1766 },
                scenes.Select(scene => scene.MissionId).ToArray(), "the scenes (1564 and 1565: fix A's squad credit; 1226 none)");
            // 1566's scene holds only its marker's map: Karter's marker on Ashen Desert (ThunderheadMissionDataV1.Enable).
            var report = scenes.Single(entry => entry.MissionId == 1566).Scene;
            Assert.IsEmpty(report.Items ?? new());
            Assert.IsEmpty(report.Actors);
            Assert.AreEqual(Ashen, report.IndicatorMaps[1].Values.Single(), "1566's marker on Ashen Desert");

            var crate = scenes.Single(entry => entry.MissionId == 1560).Scene;
            Assert.AreEqual((Map, 111206U, 1U), (crate.MapContextId, crate.Items.Single().ItemTemplateId, crate.Items.Single().MaximumQuantity), "the crate");
            var given = (Rasa.Missions.Scenes.IssueMissionItemIntent)crate.AcceptanceItems.Single();
            Assert.AreEqual((111206U, 1U), (given.ItemTemplateId, given.Quantity), "1560: the crate at the accept");

            var spy = scenes.Single(entry => entry.MissionId == 1562).Scene;
            Assert.AreEqual(Map, spy.MapContextId);
            var blanks = (Rasa.Missions.Scenes.IssueMissionItemIntent)spy.AcceptanceItems.Single();
            Assert.AreEqual((111213U, 4U), (blanks.ItemTemplateId, blanks.Quantity), "1562: four blanks at the accept");
            Assert.AreEqual(Rasa.Missions.Definitions.MissionItemCleanupDisposition.Remove, spy.Items.Single(item => item.ItemTemplateId == 111213).Abandonment);
            foreach (var (objective, name, template, sequence) in new (uint, uint, uint, uint)[] { (1, 182, 111209, 1), (3, 183, 111210, 2), (4, 184, 111211, 3), (5, 185, 111212, 4) })
            {
                var monitor = spy.Actors.Values.Single(actor => actor.UseAction?.ObjectiveId == objective);
                Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, 9478U, 55U, name, 1U, 1562U, sequence),
                    (monitor.Kind, monitor.TemplateId, monitor.InitialObjectState, monitor.NameOverrideId, monitor.UseAction.ActionArgId, monitor.UseAction.MissionId, monitor.UseAction.SequenceId),
                    $"monitor {name}");
                var steps = spy.Sequences[sequence];
                Assert.AreEqual(56U, steps.World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>().Single().State, $"monitor {name} on");
                Assert.IsFalse(steps.World.OfType<Rasa.Missions.Scenes.SetInteractionIntent>().Single().Enabled, $"monitor {name} closed");
                var take = steps.Character.OfType<Rasa.Missions.Scenes.ConsumeMissionItemIntent>().Single();
                Assert.AreEqual((111213U, 1U), (spy.Items.Single(item => item.ItemKey == take.ItemKey).ItemTemplateId, take.Quantity), $"monitor {name} takes a blank");
                var disc = steps.Character.OfType<Rasa.Missions.Scenes.IssueMissionItemIntent>().Single();
                var binding = spy.Items.Single(item => item.ItemKey == disc.ItemKey);
                Assert.AreEqual((template, 1U, (uint?)objective), (binding.ItemTemplateId, disc.Quantity, binding.CounterObjectiveId), $"monitor {name} gives its disc");
                var signal = steps.Signals.Single();
                Assert.AreEqual((1562U, 1U, sequence), (signal.MissionId, signal.SequenceId, signal.EventId), $"monitor {name}'s result");
            }
        }

        /// <summary>MySQL's varchar(64): every scenario name and comment, scenario step, objective, mission and marker comment fits.</summary>
        [TestMethod]
        public void NamesAndCommentsFitSixtyFourCharacters()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var texts = harness.World.Set<MissionScenarioEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable()
                .SelectMany(entry => new[] { entry.Name, entry.Comment })
                .Concat(harness.World.Set<MissionScenarioStepEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.MissionObjectiveDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.MissionContentDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .ToArray();
            // The set 3 follow-up: 1233's five scenarios (2 texts each) and four steps out, its objective 7 in.
            // Set 4: 1571's scenario (2 texts) and its step, twelve objectives, five missions. Set 5: nine scenarios (1574's two,
            // 1575's one, 1886's six) and six steps (1575's one, 1886's five), nineteen objectives, three missions. Set 6: five
            // scenarios (1391's two, 1578's two, 1454's one) and three steps, twelve objectives, four missions. Set 7: eleven
            // scenarios (1411's one, 1412's two, 1413's three, 1414's five) and seven steps, twenty-two objectives, four missions. Set
            // 8: nineteen scenarios (1425's three, 1426's fifteen, 1427's one) and twenty-six steps (5, 15, 6), twenty-nine
            // objectives, four missions.
            Assert.HasCount(2 * (3 + 8) + (4 + 10 + 1 + 1 + 3 + 4) + (11 + 8 + 13) + 13 + Indicators - 2 * 5 - 4 + 1 + 2 * 1 + 1 + 12 + 5 + 2 * 9 + 6 + 19 + 3 + 2 * 5 + 3 + 12 + 4
                + 2 * 11 + 7 + 22 + 4 + 2 * 19 + 26 + 29 + 4
                // Set 9: ten scenarios (1764's five, 1766's five) and twelve steps (1764's 1, 1, 2, 1, 2; 1766's 4 and 1), sixteen
                // objectives, three missions.
                + 2 * 10 + 12 + 16 + 3, texts, "the texts are read");
            foreach (var text in texts)
                Assert.IsLessThanOrEqualTo(64, text?.Length ?? 0, text);
        }

        /// <summary>
        /// Thunderhead_substation_e104 rolls back (with the later Thunderhead migrations): its five missions, Jacobs, Juroaz and
        /// the Thrax pools go, Karter gets her package 790042 back (Ashen set 2); the Ashen missions stay. Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void TheSubstationRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (800000, 800001)"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id IN (800000, 800001)"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id IN (800000, 800001)"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 800000 AND 800999"),
                Count("SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'thunderhead_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5'"),
                (int)world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Karter).PackageId);
            var appearances = Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (800000, 800001)");
            Assert.IsGreaterThan(0, appearances);
            var up = (2, 2, 1, 38, Indicators, 36, 1413);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(Rasa.Test.Missions.Crucible.CrucibleMissionTests.Previous(world, Substation));
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 0, 790042), All());
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (800000, 800001)"));
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'thunderhead_1_16_5'"), table);
            Assert.IsTrue(world.MissionContentDefinitionEntries.Any(entry => entry.MissionId == AshenEyesOnTheGroundV1.MissionId &&
                entry.ContentRevision == AshenMissionDataV1.Revision), "the Ashen missions stay");

            world.GetService<IMigrator>().Migrate(Latest);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(appearances, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (800000, 800001)"));
        }

        /// <summary>
        /// Fix A (Thunderhead_fix_a): 1564's and 1565's scenes hold only the squad credit of their kill objective 1, NearbyParty
        /// within 200 m (upstream's TargetsOfOpportunitySeed.SquadRadius; patch notes of 13 November 2007), and the loaded
        /// missions carry it; so does 1884's Grundran kill (set 2, D13); every other Thunderhead objective is Personal.
        /// </summary>
        [TestMethod]
        public void FeelingPressureAndShowingOffCreditTheSquad()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            foreach (var mission in new uint[] { 1564, 1565 })
            {
                var scene = scenes.Single(entry => entry.MissionId == mission).Scene;
                Assert.AreEqual((null, 0, 0), (scene.Script, scene.Actors.Count, scene.Sequences.Count), $"{mission}: no script, actors or sequences");
                var credit = scene.Credit.Single();
                Assert.AreEqual((1U, Rasa.Missions.Runtime.MissionCreditMode.NearbyParty, 200f), (credit.Key, credit.Value.Mode, credit.Value.Radius), $"{mission}'s credit");
            }
            var loaded = harness.Manager.LoadedMissions;
            foreach (var id in MissionIds)
                foreach (var objective in loaded[id].Objectives.Values)
                    Assert.AreEqual(id is 1564 or 1565 or 1884 && objective.ObjectiveId == 1 || id == 1570 && objective.ObjectiveId is 1 or 4 || id == 1883 && objective.ObjectiveId == 2 ? Rasa.Missions.Runtime.MissionCreditMode.NearbyParty : Rasa.Missions.Runtime.MissionCreditMode.Personal,
                        objective.CreditPolicy.Mode, $"{id}.{objective.ObjectiveId}");
            Assert.AreEqual(200f, loaded[1564].Objectives[1].CreditPolicy.Radius);
            var salvage = scenes.Single(entry => entry.MissionId == 1884).Scene.Credit.Single();
            Assert.AreEqual((1U, Rasa.Missions.Runtime.MissionCreditMode.NearbyParty, 200f), (salvage.Key, salvage.Value.Mode, salvage.Value.Radius), "1884's credit");
        }

        /// <summary>
        /// Thunderhead_fix_a rolls back to Thunderhead_substation_e104: the two scenes go (the kills personal again), pool 800003 and
        /// 1564's marker on it go back to set 1's place; Up again, all back.
        /// </summary>
        [TestMethod]
        public void FixARollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Scenes() => world.Database.SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM mission_scene_binding WHERE content_revision = 'thunderhead_1_16_5' " +
                "AND mission_id IN (1564, 1565)").AsEnumerable().Single();
            (double, double, double) Pool() => world.SpawnPoolEntries.AsNoTracking().Where(row => row.Id == 800003).AsEnumerable()
                .Select(row => (System.Math.Round(row.PosX, 2), System.Math.Round(row.PosY, 2), System.Math.Round(row.PosZ, 2))).Single();
            (double, double, double) Marker() => world.MissionIndicatorEntries.AsNoTracking()
                .Where(row => row.MissionId == 1564 && row.ContentRevision == Revision && row.ObjectiveId == 1 && row.IndicatorId == MissionIndicator.UnnamedFrom + 1).AsEnumerable()
                .Select(row => (System.Math.Round(row.PosX, 2), System.Math.Round(row.PosY, 2), System.Math.Round(row.PosZ, 2))).Single();
            Assert.AreEqual(2, Scenes());
            Assert.AreEqual(((840.0, 444.35, 360.0), (840.0, 444.35, 360.0)), (Pool(), Marker()), "800003 and its marker moved (row 2)");
            world.GetService<IMigrator>().Migrate(Substation);
            world.ChangeTracker.Clear();
            Assert.AreEqual(0, Scenes());
            Assert.AreEqual(((795.0, 432.94, 420.0), (795.0, 432.94, 420.0)), (Pool(), Marker()), "set 1's place back");
            Assert.AreEqual(5, world.MissionContentDefinitionEntries.AsNoTracking().Count(entry => entry.ContentRevision == Revision), "set 1 stays (set 2 goes with it)");
            world.GetService<IMigrator>().Migrate(FixA);
            world.ChangeTracker.Clear();
            Assert.AreEqual(2, Scenes());
            Assert.AreEqual(((840.0, 444.35, 360.0), (840.0, 444.35, 360.0)), (Pool(), Marker()), "moved again");
        }

        /// <summary>
        /// Set 2's scenes: 1225's Anklet Tracker (client item class 25250, template 50709) at the accept and its ten bodies, the
        /// client's UsableTreasureDispBrannCorpseMaleV01 7928 and FemaleV01 24886 in turn (usabledata None: the client sends 1;
        /// closed 200, opened 201), each giving one Tracking Anklet (25251, 50710) on 1's counter and its own result of scenario
        /// 1; 1898's crate (Crate of Brann Weapons 28653, 119010) at the accept; 1884's black box (UsableItemDispBlackBox 22105,
        /// argument 1, 81 -> 82; the client's name 287 "Black Box", usablenameoverride THUNDERHEAD_SENSOR_DATA) giving the Dropship Sensor Data (28652, 119009), and Irial's delivery choice at package 1379,
        /// variant 851, both choices the one transition.
        /// </summary>
        [TestMethod]
        public void TheViddiaScenesUseTheClientsItemsAndObjects()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            var anklets = scenes.Single(entry => entry.MissionId == 1225).Scene;
            Assert.AreEqual(Map, anklets.MapContextId);
            var tracker = (Rasa.Missions.Scenes.IssueMissionItemIntent)anklets.AcceptanceItems.Single();
            Assert.AreEqual((50709U, 1U), (tracker.ItemTemplateId, tracker.Quantity), "1225: the tracker at the accept");
            CollectionAssert.AreEqual(new uint[] { 2 }, anklets.HiddenObjectiveIds.ToArray(), "1225: 2 hidden");
            var bodies = anklets.Actors.Values.OrderBy(actor => actor.UseAction.SequenceId).ToArray();
            Assert.HasCount(10, bodies);
            for (var index = 0; index < bodies.Length; index++)
            {
                var body = bodies[index];
                var sequence = (uint)index + 1;
                Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, index % 2 == 0 ? 7928U : 24886U, 200U, 1U, 1225U, 1U, sequence),
                    (body.Kind, body.TemplateId, body.InitialObjectState, body.UseAction.ActionArgId, body.UseAction.MissionId, body.UseAction.ObjectiveId, body.UseAction.SequenceId),
                    $"body {sequence}");
                var steps = anklets.Sequences[sequence];
                Assert.AreEqual(201U, steps.World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>().Single().State, $"body {sequence} opened");
                Assert.IsFalse(steps.World.OfType<Rasa.Missions.Scenes.SetInteractionIntent>().Single().Enabled, $"body {sequence} closed");
                var anklet = steps.Character.OfType<Rasa.Missions.Scenes.IssueMissionItemIntent>().Single();
                var binding = anklets.Items.Single(item => item.ItemKey == anklet.ItemKey);
                Assert.AreEqual((50710U, 1U, (uint?)1, 10U), (binding.ItemTemplateId, anklet.Quantity, binding.CounterObjectiveId, binding.MaximumQuantity), $"body {sequence}'s anklet");
                var signal = steps.Signals.Single();
                Assert.AreEqual((1225U, 1U, sequence), (signal.MissionId, signal.SequenceId, signal.EventId), $"body {sequence}'s result");
            }
            Assert.AreEqual(10, bodies.Select(body => (body.Position.X, body.Position.Z)).Distinct().Count(), "ten places");

            var arms = scenes.Single(entry => entry.MissionId == 1898).Scene;
            var crate = (Rasa.Missions.Scenes.IssueMissionItemIntent)arms.AcceptanceItems.Single();
            Assert.AreEqual((119010U, 1U, 119010U), (crate.ItemTemplateId, crate.Quantity, arms.Items.Single().ItemTemplateId), "1898: the crate at the accept");

            var salvage = scenes.Single(entry => entry.MissionId == 1884).Scene;
            var box = salvage.Actors.Values.Single();
            Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, 22105U, 81U, 287U, 1U, 1884U, 2U, 1U),
                (box.Kind, box.TemplateId, box.InitialObjectState, box.NameOverrideId, box.UseAction.ActionArgId, box.UseAction.MissionId, box.UseAction.ObjectiveId, box.UseAction.SequenceId), "the box");
            Assert.AreEqual(82U, salvage.Sequences[1].World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>().Single().State, "the box taken");
            var data = salvage.Sequences[1].Character.OfType<Rasa.Missions.Scenes.IssueMissionItemIntent>().Single();
            Assert.AreEqual((119009U, 1U), (salvage.Items.Single(item => item.ItemKey == data.ItemKey).ItemTemplateId, data.Quantity), "the sensor data");
            var topic = salvage.Dialogue.Single();
            Assert.AreEqual((3U, 1379U, 851U, Rasa.Missions.Definitions.MissionDialogueKind.Choice), (topic.ObjectiveId, topic.NpcPackageId, topic.PlayerFlagId, topic.Kind), "Irial's choice");
            CollectionAssert.AreEquivalent(new[] { new KeyValuePair<int, uint>(1, 1), new KeyValuePair<int, uint>(2, 1) }, topic.Choices.ToArray(), "both choices deliver");
        }

        [TestMethod]
        public void GrundranGainsThePrototypeAttacksOnlyInTheOriginalEmptySlots()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: GroundFixes);
            var world = harness.World;
            var migrator = world.GetService<IMigrator>();
            (uint, uint) Slots()
            {
                var row = world.CreatureEntries.AsNoTracking().Single(c => c.Id == Grundran);
                return (row.Action2, row.Action3);
            }

            Assert.AreEqual((0U, 0U), Slots());
            migrator.Migrate(GrundranAttacks);
            Assert.AreEqual((790001U, 790002U), Slots());
            migrator.Migrate(GroundFixes);
            Assert.AreEqual((0U, 0U), Slots());

            world.Database.ExecuteSqlRaw("UPDATE creature SET action2 = 750027 WHERE id = 800007");
            migrator.Migrate(GrundranAttacks);
            Assert.AreEqual((750027U, 0U), Slots());
            migrator.Migrate(GroundFixes);
            Assert.AreEqual((750027U, 0U), Slots());
        }

        /// <summary>
        /// Thunderhead_viddia_camp rolls back to Thunderhead_fix_a: its four missions, Yrun and Grundran (rows, look, stats,
        /// package, pools) go; set 1 and Irial, Swona and Cisra stay. Up again, all back.
        /// </summary>
        [TestMethod]
        public void TheViddiaCampRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (800006, 800007)"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (800006, 800007)"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id IN (800006, 800007)"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id IN (800006, 800007)"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (800006, 800007, 800008)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1225, 1226, 1884, 1898)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5'"));
            var up = (2, 5, 1, 1, 2, 4, 36);
            Assert.AreEqual(up, All());
            world.GetService<IMigrator>().Migrate(FixA);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 0, 5), All());
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_indicator", "mission_scenario" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1225, 1226, 1884, 1898)"), table);
            Assert.AreEqual(3, Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (510045, 510047, 510048)"), "Irial, Cisra and Swona stay");
            world.GetService<IMigrator>().Migrate(Latest);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
        }

        /// <summary>
        /// Set 3's scenes: 1227's Abomination Core (client item class 25293, template 50715) and 1233's Enforcer Rein's Tracking
        /// Anklet (25318, 97390) 100 % drops of the Abomination 800010 while their objective 1 is open, each taken at the turn-in;
        /// 1228's Encrypted Core (25295, 50716) at the accept and its terminal, the client's Brann console UsableTreasureDispBrannConsoleV01
        /// (24980; usabledata None: the client sends 1; closed 200, opened 201), whose use takes the Encrypted Core and gives the
        /// Decrypted Core (25296, 50717); 1230's Decrypted Core at the accept, its hidden 2 and 3 and three hostile Beam Mantas
        /// (upstream 540040) that attack, each death its own result of scenario 2; 1233's hidden 6.
        /// </summary>
        [TestMethod]
        public void TheChainScenesUseTheClientsItemsAndObjects()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            foreach (var (mission, template, objective) in new (uint, uint, uint)[] { (1227, 50715, 1), (1233, 97390, 1) })
            {
                var drop = scenes.Single(entry => entry.MissionId == mission).Scene.Items.Single();
                Assert.AreEqual((template, Rasa.Missions.Scenes.MissionItemScope.CharacterOwned, 1U, 1U),
                    (drop.ItemTemplateId, drop.Scope, drop.MaximumQuantity, drop.TurnInQuantity), $"{mission}'s drop");
                CollectionAssert.AreEqual(new uint[] { Abomination }, drop.Drop.CreatureIds.ToArray(), $"{mission}: the Abomination's");
                Assert.AreEqual((objective, Map, 100, 1U), (drop.Drop.ObjectiveId, drop.Drop.MapContextId, drop.Drop.ChancePercent, drop.Drop.Quantity), $"{mission}'s drop");
            }

            var core = scenes.Single(entry => entry.MissionId == 1228).Scene;
            var encrypted = (Rasa.Missions.Scenes.IssueMissionItemIntent)core.AcceptanceItems.Single();
            Assert.AreEqual((50716U, 1U), (encrypted.ItemTemplateId, encrypted.Quantity), "1228: the Encrypted Core at the accept");
            var terminal = core.Actors.Values.Single();
            Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, 24980U, 200U, 1U, 1228U, 1U, 1U),
                (terminal.Kind, terminal.TemplateId, terminal.InitialObjectState, terminal.UseAction.ActionArgId, terminal.UseAction.MissionId, terminal.UseAction.ObjectiveId, terminal.UseAction.SequenceId), "the terminal");
            // Set 3 audit, item 5: the terminal's place and 1230's ambush area, written out.
            Assert.AreEqual((-785f, 411.4f, -558f), (terminal.Position.X, terminal.Position.Y, terminal.Position.Z), "the terminal in the facility's east corridor");
            var area = harness.World.Set<MissionAreaEntry>().AsNoTracking().Single(entry => entry.MissionId == 1230 && entry.ContentRevision == Revision);
            Assert.AreEqual((1U, Map, -268.0, 337.13, -356.0, (double?)15), (area.AreaId, area.MapContextId, System.Math.Round(area.PosX, 2),
                System.Math.Round(area.PosY, 2), System.Math.Round(area.PosZ, 2), area.Radius), "1230's ambush area");
            var used = core.Sequences[1];
            Assert.AreEqual(201U, used.World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>().Single().State, "the terminal opened");
            var take = used.Character.OfType<Rasa.Missions.Scenes.ConsumeMissionItemIntent>().Single();
            var give = used.Character.OfType<Rasa.Missions.Scenes.IssueMissionItemIntent>().Single();
            Assert.AreEqual((50716U, 50717U), (core.Items.Single(item => item.ItemKey == take.ItemKey).ItemTemplateId, give.ItemTemplateId), "the cores swapped");

            var rotten = scenes.Single(entry => entry.MissionId == 1230).Scene;
            var decrypted = (Rasa.Missions.Scenes.IssueMissionItemIntent)rotten.AcceptanceItems.Single();
            Assert.AreEqual((50717U, 1U), (decrypted.ItemTemplateId, decrypted.Quantity), "1230: the Decrypted Core at the accept");
            CollectionAssert.AreEquivalent(new uint[] { 2, 3 }, rotten.HiddenObjectiveIds.ToArray(), "1230: 2 and 3 hidden");
            var mantas = rotten.Actors.Values.ToArray();
            Assert.HasCount(3, mantas);
            Assert.IsTrue(mantas.All(actor => actor.Kind == Rasa.Missions.Scenes.SceneActorKind.Creature && actor.TemplateId == 540040), "three Beam Mantas 540040");
            foreach (var manta in mantas)
            {
                var signal = rotten.Sequences[rotten.DefeatSequences[manta.Role]].Signals.Single();
                Assert.AreEqual((1230U, 2U), (signal.MissionId, signal.SequenceId), $"{manta.Role}'s death counted");
            }
            Assert.AreEqual(3, rotten.Sequences[1].World.OfType<Rasa.Missions.Scenes.EnsureActorIntent>().Count(), "the ambush brings the three");

            var rein = scenes.Single(entry => entry.MissionId == 1233).Scene;
            CollectionAssert.AreEqual(new uint[] { 6, 7 }, rein.HiddenObjectiveIds.ToArray(), "1233: 6 and 7 hidden");
            // The set 3 follow-up: 6 the aggregation of the four clues 1-4 (target 4), no clue sequences (no scene start at the accept).
            var tally = rein.ObjectiveAggregations.Single();
            Assert.AreEqual((6U, 4U), (tally.Key, tally.Value.TargetCount), "1233: 6 counts four");
            CollectionAssert.AreEqual(new uint[] { 1, 2, 3, 4 }, tally.Value.ChildObjectiveIds.ToArray(), "1233: of 1-4");
            CollectionAssert.AreEqual(new uint[] { 0 }, rein.Sequences.Keys.ToArray(), "1233: no clue sequences");
            Assert.AreEqual<uint?>(300U, harness.World.Set<MissionTriggerEntry>().AsNoTracking().Single(entry => entry.MissionId == 1230 &&
                entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.TimerElapsed).DurationSeconds, "1230: TaRapedia's 5:00 timer");
        }

        /// <summary>
        /// Thunderhead_viddia_chain rolls back to Thunderhead_viddia_camp: its four missions, Nuren and the Abomination (rows, look,
        /// stats, package, pools) go, Yrun is back on package 800006 at (-6, 337.2, -426); set 2 stays. Up again, all back.
        /// </summary>
        [TestMethod]
        public void TheViddiaChainRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int, uint, (double, double, double)) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (800009, 800010)"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (800009, 800010)"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id IN (800009, 800010)"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id IN (800009, 800010)"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (800009, 800010, 800011)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1227, 1228, 1230, 1233)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5'"),
                world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == Yrun).PackageId,
                world.SpawnPoolEntries.AsNoTracking().Where(row => row.Id == Yrun).AsEnumerable()
                    .Select(row => (System.Math.Round(row.PosX, 2), System.Math.Round(row.PosY, 2), System.Math.Round(row.PosZ, 2))).Single());
            var up = (2, 5, 1, 1, 2, 4, 36, 1378U, (-12.0, 337.25, -428.0));
            Assert.AreEqual(up, All());
            world.GetService<IMigrator>().Migrate(ViddiaCamp);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 0, 9, 800006U, (-6.0, 337.2, -426.0)), All());
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_indicator", "mission_scenario", "mission_area" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1227, 1228, 1230, 1233)"), table);
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 510049"), "Dyro stays");
            world.GetService<IMigrator>().Migrate(Latest);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
        }

        private const string Set3FollowUp = "20271115000350_Thunderhead_set3_follow_up";

        /// <summary>
        /// SHA-256 of 1233's mission_scene_binding.bindings as set 3 wrote it, read from the live World DB (server-ashen38, migrated to
        /// 20271115000300, 2026-11-15): the follow-up's UPDATE is guarded on this text, so a change to ThunderheadWheresReinV1.Scene()
        /// would make the Up a silent no-op on the live DB.
        /// </summary>
        private const string Set3ReinSceneSha256 = "36d4e22d6665488fe8d1826986c781b8928d6fdfa94d1ff813a859f24f59c4e6";

        /// <summary>1886's scene JSON as set 5 (20271115000500) wrote it, the text the live DB holds (row 25 audit).</summary>
        private const string Set5PillsSceneSha256 = "8348e093afa402bd1cb73d64ea4736c6dfa8023c64eb331591eb9ead7a2a35cf";

        private static string PillsScene(Microsoft.EntityFrameworkCore.DbContext world) => world.Set<MissionSceneBindingEntry>().AsNoTracking()
            .Single(entry => entry.MissionId == 1886 && entry.ContentRevision == Revision).Bindings;

        private static string Sha256(string text) =>
            System.Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(text))).ToLowerInvariant();

        private static string ReinScene(Microsoft.EntityFrameworkCore.DbContext world) => world.Set<MissionSceneBindingEntry>().AsNoTracking()
            .Single(entry => entry.MissionId == 1233 && entry.ContentRevision == Revision).Bindings;

        /// <summary>
        /// 1233's scene JSON pinned: the stored scene is the follow-up's (SceneNow); set 3's (SceneBefore) is the live DB's text (its
        /// hash); and the two differ only in what the follow-up names: hidden 6 and 7, 6 the aggregation of 1-4, no clue sequences 11-14.
        /// </summary>
        [TestMethod]
        public void TheSet3FollowUpPinsWheresReinsScene()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var stored = ReinScene(harness.World);
            Assert.AreEqual(ThunderheadSet3FollowUpV1.SceneNow(), stored, "the follow-up's scene");
            Assert.AreEqual(Set3ReinSceneSha256, Sha256(ThunderheadSet3FollowUpV1.SceneBefore()), "set 3's scene, as the live DB holds it");
            var scene = System.Text.Json.JsonSerializer.Deserialize<Rasa.Missions.Content.MissionSceneDefinition>(stored, Rasa.Missions.Content.MissionContentCodec.Options);
            CollectionAssert.AreEquivalent(new uint[] { 6, 7 }, scene.HiddenObjectiveIds.ToArray(), "6 and 7 hidden");
            var aggregation = scene.ObjectiveAggregations[6];
            CollectionAssert.AreEqual(new uint[] { 1, 2, 3, 4 }, aggregation.ChildObjectiveIds.ToArray(), "6 counts 1-4");
            Assert.AreEqual(4U, aggregation.TargetCount, "all four");
            Assert.IsFalse(scene.Sequences.Keys.Any(id => id is >= 11 and <= 14), "no clue sequences");

            scene.HiddenObjectiveIds = new() { 6 };
            scene.ObjectiveAggregations = null;
            foreach (var clue in new uint[] { 1, 2, 3, 4 })
                scene.Sequences[10 + clue] = new Rasa.Missions.Content.SceneSequenceDefinition { Signals = { new Rasa.Missions.Scenes.SceneMissionSignal(1233, 1, clue) } };
            Assert.AreEqual(ThunderheadSet3FollowUpV1.SceneBefore(), System.Text.Json.JsonSerializer.Serialize(scene, Rasa.Missions.Content.MissionContentCodec.Options),
                "set 3's but the follow-up's three changes");
        }

        /// <summary>
        /// 20271115000350 alone, baselined at its own migration: Down gives back set 3's 1233 (its scene, scenarios 1 and 11-14, the
        /// four StartScenario actions, 6's transition and four triggers, no objective 7) and nothing else; Up again, the follow-up's.
        /// </summary>
        [TestMethod]
        public void TheSet3FollowUpRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Set3FollowUp);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            const string Where = "content_revision = 'thunderhead_1_16_5' AND mission_id = 1233";
            (string, int, int, int, int, int, int, int) All() => (
                Sha256(ReinScene(world)),
                Count($"SELECT COUNT(*) AS Value FROM mission_scenario WHERE {Where}"),
                Count($"SELECT COUNT(*) AS Value FROM mission_scenario_step WHERE {Where}"),
                Count($"SELECT COUNT(*) AS Value FROM mission_action WHERE {Where} AND kind = {(byte)MissionActionKind.StartScenario}"),
                Count($"SELECT COUNT(*) AS Value FROM mission_trigger WHERE {Where} AND objective_id = 6"),
                Count($"SELECT COUNT(*) AS Value FROM mission_objective_definition WHERE {Where} AND objective_id = 7"),
                Count($"SELECT COUNT(*) AS Value FROM mission_trigger WHERE {Where} AND objective_id = 7"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5'"));
            var others = Count("SELECT COUNT(*) AS Value FROM mission_trigger WHERE content_revision = 'thunderhead_1_16_5' AND mission_id <> 1233");
            var now = (Sha256(ThunderheadSet3FollowUpV1.SceneNow()), 0, 0, 0, 0, 1, 1, 13);
            Assert.AreEqual(now, All(), "the follow-up's 1233");
            world.GetService<IMigrator>().Migrate(ViddiaChain);
            world.ChangeTracker.Clear();
            Assert.AreEqual((Set3ReinSceneSha256, 5, 4, 4, 4, 0, 0, 13), All(), "set 3's 1233");
            Assert.AreEqual(others, Count("SELECT COUNT(*) AS Value FROM mission_trigger WHERE content_revision = 'thunderhead_1_16_5' AND mission_id <> 1233"), "the other missions untouched");
            world.GetService<IMigrator>().Migrate(Set3FollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual(now, All(), "Up again");
        }

        /// <summary>The set 4 follow-up rolls back alone: 1570's ordinals 0, 2, 3, 1, 4 (set 4's) and back to 0, 1, 2, 3, 4.</summary>
        [TestMethod]
        public void TheSet4FollowUpRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Set4FollowUp);
            var world = harness.World;
            string Ordinals() => string.Join(",", world.Set<MissionObjectiveDefinitionEntry>().AsNoTracking()
                .Where(row => row.MissionId == 1570 && row.ContentRevision == Revision).OrderBy(row => row.ObjectiveId).Select(row => row.Ordinal).ToList());
            Assert.AreEqual("0,1,2,3,4", Ordinals());
            world.GetService<IMigrator>().Migrate(BaseAndLarai);
            world.ChangeTracker.Clear();
            Assert.AreEqual("0,2,3,1,4", Ordinals(), "set 4's");
            world.GetService<IMigrator>().Migrate(Set4FollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual("0,1,2,3,4", Ordinals(), "Up again");
        }

        /// <summary>
        /// 20271115000500 alone: the tame Tiamox (800029, a friendly copy of 520064 with its stats), the terminal's pad 800030 and
        /// the links 550 to 800030 and back, waypoint 325 at the client floor (346.5, to-fix row 5) and the three missions; Down
        /// (to the set 4 follow-up) takes them out and puts 325 back at upstream's 369.4125; Up again, all back.
        /// </summary>
        [TestMethod]
        public void TheRimAndAttaRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: RimAndAtta);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, double) All() => (
                Count($"SELECT COUNT(*) AS Value FROM creature WHERE id = {TameTiamox} AND faction = 1 AND class_id = 22627 AND name_id = 9787"),
                Count($"SELECT COUNT(*) AS Value FROM creature_stat WHERE id = {TameTiamox}"),
                Count($"SELECT COUNT(*) AS Value FROM teleporter WHERE id = {TerminalPad} AND type = 1 AND class_id = 29648 AND map_context_id = 1911"),
                Count($"SELECT COUNT(*) AS Value FROM local_teleporter_link WHERE (from_teleporter_id = 550 AND to_teleporter_id = {TerminalPad}) OR (from_teleporter_id = {TerminalPad} AND to_teleporter_id = 550)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1574, 1575, 1886)"),
                System.Math.Round(world.TeleporterEntries.AsNoTracking().Single(row => row.Id == 325).PosY, 4));
            var up = (1, 1, 1, 2, 3, 346.5);
            Assert.AreEqual(up, All());
            var links = Count("SELECT COUNT(*) AS Value FROM local_teleporter_link");
            world.GetService<IMigrator>().Migrate(Set4FollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 369.4125), All(), "set 4's");
            Assert.AreEqual(links - 2, Count("SELECT COUNT(*) AS Value FROM local_teleporter_link"), "only the two links go");
            world.GetService<IMigrator>().Migrate(RimAndAtta);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All(), "Up again");
        }

        /// <summary>
        /// Set 5 audit item 1: the set 5 scenes against the client's literals, not the data constants. 1574: the Atta Musk (template
        /// 111218, class 26490 "Atta Musk") at the accept; the tame Tiamox the friendly copy 800029, the player's own, invulnerable,
        /// hiding upstream's 520064 while present. 1575: the generator UsableInertDestBaneGeneratorSmallV01 (20594 "Small
        /// Generator"; usabledata None, no use) intact 110, blown 2, named 245 "Power Generator" (usablenameoverride), not
        /// interactable; the device UsableItemAccHumBombV01 (7334 "Detonation Device"; usabledata lookup[7334] (1, 0, 0, 0, 0.0):
        /// argument 1) ready 119, planted 121; Painrox's head (111224, class 26515) 100 % from 520063 while 2 is open. 1886: each
        /// console UsableTwoStateBaneConsoleSwitchV01 (7468 "Switch"; lookup[7468] (1, 0, 0, 0, 0.0): argument 1), 55 then 56,
        /// named 290-294 "Sector Alpha Data" .. "Sector Lima Data", locked to its key 121303-121307 (classes 28688-28692 "Bane
        /// Console Key Alpha" .. "Lima"); the data 121298-121302 (28682-28686 "Bane Deployment Data Alpha" .. "Lima") counted on
        /// its sector; each guard the Thunderhead Thrax 531101. And every usable scene object of the zone sends the client's argument.
        /// </summary>
        [TestMethod]
        public void TheRimScenesUseTheClientsItemsAndObjects()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            var up = scenes.Single(entry => entry.MissionId == 1574).Scene;
            var musk = up.Items.Single();
            Assert.AreEqual((111218U, Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued, 1U), (musk.ItemTemplateId, musk.Scope, musk.MaximumQuantity), "1574: the musk");
            var given = (Rasa.Missions.Scenes.IssueMissionItemIntent)up.AcceptanceItems.Single();
            Assert.AreEqual((111218U, 1U), (given.ItemTemplateId, given.Quantity), "1574: the musk at the accept");
            var tame = up.Actors.Values.Single();
            Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Creature, 800029U, true, 520064U, true, true),
                (tame.Kind, tame.TemplateId, tame.OwnerOnly, tame.ReplacesPublicSpawnId, tame.ReplaceWhilePresent, tame.GameplayPolicy.Invulnerable), "1574: the tame Tiamox");

            var stand = scenes.Single(entry => entry.MissionId == 1575).Scene;
            var generator = stand.Actors.Values.Single(actor => actor.TemplateId == 20594);
            Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, 110U, 245U, false, 2U, (Rasa.Missions.Scenes.SceneObjectAction)null),
                (generator.Kind, generator.InitialObjectState, generator.NameOverrideId, generator.InitiallyInteractable, generator.Destruction.DestroyedState, generator.UseAction), "1575: the generator");
            var device = stand.Actors.Values.Single(actor => actor.TemplateId == 7334);
            Assert.AreEqual((119U, 1U, 1575U, 1U, 0U), (device.InitialObjectState, device.UseAction.ActionArgId, device.UseAction.MissionId, device.UseAction.ObjectiveId, device.NameOverrideId), "1575: the device");
            Assert.AreEqual(121U, stand.Sequences[device.UseAction.SequenceId].World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>()
                .Single(intent => intent.Role == device.Role).State, "1575: the device planted");
            var head = stand.Items.Single();
            Assert.AreEqual((111224U, Rasa.Missions.Scenes.MissionItemScope.CharacterOwned, 2U, 100, Map), (head.ItemTemplateId, head.Scope, head.Drop.ObjectiveId, head.Drop.ChancePercent, head.Drop.MapContextId), "1575: the head");
            CollectionAssert.AreEqual(new uint[] { 520063 }, head.Drop.CreatureIds.ToArray(), "1575: Painrox's");

            var pills = scenes.Single(entry => entry.MissionId == 1886).Scene;
            foreach (var (objective, name, key, data) in new (uint, uint, uint, uint)[] { (1, 290, 121303, 121298), (3, 291, 121304, 121299), (4, 292, 121305, 121300), (5, 293, 121306, 121301), (6, 294, 121307, 121302) })
            {
                var console = pills.Actors.Values.Single(actor => actor.UseAction?.ObjectiveId == objective);
                Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, 7468U, 55U, name, key, 1U),
                    (console.Kind, console.TemplateId, console.InitialObjectState, console.NameOverrideId, console.KeyItemTemplateId, console.UseAction.ActionArgId), $"1886 {objective}: the console");
                Assert.AreEqual(56U, pills.Sequences[console.UseAction.SequenceId].World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>().Single().State, $"1886 {objective}: turned");
                Assert.AreEqual(Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued, pills.Items.Single(item => item.ItemTemplateId == key).Scope, $"1886 {objective}: the key");
                Assert.AreEqual(objective, pills.Items.Single(item => item.ItemTemplateId == data).CounterObjectiveId, $"1886 {objective}: the data on its sector");
            }
            Assert.AreEqual(5, pills.Actors.Values.Count(actor => actor.Kind == Rasa.Missions.Scenes.SceneActorKind.Creature && actor.TemplateId == 531101), "1886: five guards 531101");

            // The client's use argument of every usable scene object of the zone (usabledata lookup[class][0], 1 if None:
            // Usable.__init__): 9478, 7928, 24886, 22105, 24980 None; 7334, 7468 (1, 0, 0, 0, 0.0); 20631 (set 6) None.
            var clientUseArguments = new Dictionary<uint, uint> { [9478] = 1, [7928] = 1, [24886] = 1, [22105] = 1, [24980] = 1, [7334] = 1, [7468] = 1, [20631] = 1, [24995] = 1, [24991] = 1, [23150] = 1,
                // Set 9: the Bane crate 7904 and the Eloh Reliquary 10308 (lookup[class][0] None: 1).
                [7904] = 1, [10308] = 1 };
            var used = 0;
            foreach (var (mission, scene) in scenes)
                foreach (var actor in scene.Actors.Values.Where(actor => actor.UseAction != null))
                {
                    used++;
                    Assert.IsTrue(clientUseArguments.TryGetValue(actor.TemplateId, out var argument), $"{mission} {actor.Role}: class {actor.TemplateId} has no pinned client use argument");
                    Assert.AreEqual(argument, actor.UseAction.ActionArgId, $"{mission} {actor.Role}: the client's argument");
                }
            Assert.IsGreaterThanOrEqualTo(4 + 10 + 1 + 1 + 1 + 1 + 5 + 3, used, "1562's four monitors, 1225's ten bodies, 1884's box, 1228's terminal, 1571's console, 1575's device, 1886's five consoles, set 6's two consoles and keyboard");
        }

        /// <summary>
        /// The set 6 scenes against the client's literals: each bound to the squad's copy of Quasso Station (2105). 1391: the
        /// Communications Bug (template 110827, class 25794) given at Andrews' talk (1), the member's own; the console
        /// UsableTwoStateBaneConsoleSwitchV01 (7468; lookup[7468] (1, 0, 0, 0, 0.0): argument 1) 55 then 56, named 120
        /// (usablenameoverride COMMUNICATIONS_TERMINAL), locked to the bug, closed until 3 is done; the Tech's pool 800035 named.
        /// 1578: the same with the class's other template 110828, at the accept. 1415: the Bane Battle Plans (110892, class 25915)
        /// 100 % from Jrigarax (800036) while 1 is open, kept at an abandon; his pool 800037 named. 1454: the keyboard
        /// UsableStatelessBaneConsoleKeyboard (20631, state 44, argument 1) gives the Bane Datapad (42418) on 1.
        /// </summary>
        [TestMethod]
        public void TheQuassoScenesUseTheClientsItemsAndObjects()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            foreach (var mission in new uint[] { 1391, 1578, 1415, 1454 })
            {
                var scene = scenes.Single(entry => entry.MissionId == mission).Scene;
                Assert.AreEqual(((uint?)Quasso, Quasso), (scene.BoundMapContextId, scene.MapContextId), $"{mission}: bound to the station");
            }
            foreach (var (mission, bug, place) in new (uint, uint, uint)[] { (1391, 110827, 4), (1578, 110828, 4) })
            {
                var scene = scenes.Single(entry => entry.MissionId == mission).Scene;
                var item = scene.Items.Single();
                Assert.AreEqual((bug, Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued, Rasa.Missions.Definitions.MissionItemCleanupDisposition.Remove),
                    (item.ItemTemplateId, item.Scope, item.Abandonment), $"{mission}: the bug");
                var console = scene.Actors.Values.Single(actor => actor.Kind == Rasa.Missions.Scenes.SceneActorKind.Object);
                Assert.AreEqual((7468U, 55U, 120U, bug, 1U, mission, place, false),
                    (console.TemplateId, console.InitialObjectState, console.NameOverrideId, console.KeyItemTemplateId, console.UseAction.ActionArgId,
                        console.UseAction.MissionId, console.UseAction.ObjectiveId, console.InitiallyInteractable), $"{mission}: the console");
                Assert.AreEqual(56U, scene.Sequences[console.UseAction.SequenceId].World.OfType<Rasa.Missions.Scenes.TransitionObjectStateIntent>().Single().State, $"{mission}: bugged");
                Assert.AreEqual(800035U, scene.Actors.Values.Single(actor => actor.Kind == Rasa.Missions.Scenes.SceneActorKind.PublicSpawn).TemplateId, $"{mission}: the Tech's pool");
            }
            Assert.IsEmpty(scenes.Single(entry => entry.MissionId == 1391).Scene.AcceptanceItems ?? new(), "1391: the bug at Andrews', not at the accept");
            var laceys = (Rasa.Missions.Scenes.IssueMissionItemIntent)scenes.Single(entry => entry.MissionId == 1578).Scene.AcceptanceItems.Single();
            Assert.AreEqual((110828U, 1U), (laceys.ItemTemplateId, laceys.Quantity), "1578: Lacey's bug at the accept");
            var andrews = harness.World.Set<MissionActionEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.MissionId == 1391 && entry.ObjectiveId == 1 && entry.Kind == MissionActionKind.IssueMissionItem).ToArray();
            Assert.HasCount(1, andrews, "1391: Andrews' talk gives the bug");

            var crustie = scenes.Single(entry => entry.MissionId == 1415).Scene;
            var plans = crustie.Items.Single();
            Assert.AreEqual((110892U, Rasa.Missions.Scenes.MissionItemScope.CharacterOwned, 1U, 100, Quasso, Rasa.Missions.Definitions.MissionItemCleanupDisposition.Retain),
                (plans.ItemTemplateId, plans.Scope, plans.Drop.ObjectiveId, plans.Drop.ChancePercent, plans.Drop.MapContextId, plans.Abandonment), "1415: the plans");
            CollectionAssert.AreEqual(new[] { Jrigarax }, plans.Drop.CreatureIds.ToArray(), "1415: Jrigarax's");
            Assert.AreEqual(800037U, crustie.Actors.Values.Single().TemplateId, "1415: Jrigarax's pool");

            var cell = scenes.Single(entry => entry.MissionId == 1454).Scene;
            var keyboard = cell.Actors.Values.Single();
            Assert.AreEqual((Rasa.Missions.Scenes.SceneActorKind.Object, 20631U, 44U, 1U, 1454U, 1U),
                (keyboard.Kind, keyboard.TemplateId, keyboard.InitialObjectState, keyboard.UseAction.ActionArgId, keyboard.UseAction.MissionId, keyboard.UseAction.ObjectiveId), "1454: the keyboard");
            Assert.AreEqual((42418U, Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued), (cell.Items.Single().ItemTemplateId, cell.Items.Single().Scope), "1454: the datapad");
        }

        /// <summary>
        /// 20271115000600 alone: Andrews, Lacey, the prisoner, the Tech and Jrigarax (creatures, stats, packages, looks, pools
        /// 800031-800037) and the four missions; Down (to 20271115000550) takes them out and nothing else of the zone; Up again,
        /// all back; Jawan's row stays.
        /// </summary>
        [TestMethod]
        public void TheQuassoStationRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: QuassoStation);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 800031 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id BETWEEN 800031 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id BETWEEN 800031 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 800031 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id BETWEEN 800031 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1391, 1578, 1415, 1454)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5'"));
            // The looks: every row of Harris' (Andrews) and of Ida Hayner's (Lacey), the prisoner none (set 6 follow-up: the row
            // count, not only that there is one).
            var looks = Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (510008, 510011)");
            Assert.IsGreaterThan(1, looks, "Harris' and Ida Hayner's looks");
            Assert.AreEqual(Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 510008"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 800031"), "Andrews' look: Harris' rows");
            Assert.AreEqual(Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 510011"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 800032"), "Lacey's look: Ida Hayner's rows");
            var up = (5, 5, 3, 5, looks, 4, 25);
            Assert.AreEqual(up, All());
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 790671"), "Jawan");
            world.GetService<IMigrator>().Migrate(BarnesFloor);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 0, 21), All(), "set 5's");
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_indicator", "mission_area", "mission_action", "mission_channel_policy" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1391, 1578, 1415, 1454)"), table);
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 790671"), "Jawan stays");
            world.GetService<IMigrator>().Migrate(QuassoStation);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All(), "Up again");
        }

        /// <summary>
        /// 20271115000550 alone (to-fix row 19): upstream's Barnes (pool 510043) from 369.85 up to the control point's floor 372.05,
        /// x and z kept; Down (to 20271115000500) puts him back at upstream's 369.85 and changes no other pool; Up again, 372.05.
        /// </summary>
        [TestMethod]
        public void TheBarnesFloorRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: BarnesFloor);
            var world = harness.World;
            (double, double, double) Place()
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(pool => pool.Id == Barnes);
                return (System.Math.Round(row.PosX, 2), System.Math.Round(row.PosY, 2), System.Math.Round(row.PosZ, 2));
            }
            string Others() => string.Join(";", world.SpawnPoolEntries.AsNoTracking().Where(pool => pool.Id != Barnes).OrderBy(pool => pool.Id)
                .Select(pool => pool.Id + ":" + pool.PosY).ToList());
            Assert.AreEqual((678.0, 372.05, 201.2), Place(), "on the control point's floor");
            var others = Others();
            world.GetService<IMigrator>().Migrate(RimAndAtta);
            world.ChangeTracker.Clear();
            Assert.AreEqual((678.0, 369.85, 201.2), Place(), "upstream's");
            Assert.AreEqual(others, Others(), "no other pool");
            world.GetService<IMigrator>().Migrate(BarnesFloor);
            world.ChangeTracker.Clear();
            Assert.AreEqual((678.0, 372.05, 201.2), Place(), "Up again");
        }

        /// <summary>
        /// 20271115000650 alone (set 6 follow-up): 1886's "Return to Field Sgt Barnes" marker (objective 2) from set 5's 369.85 up to
        /// Barnes' 372.05 (his pool since row 19), x, z and radius kept (Up and Down twice: ThunderheadGuardTests.EachThunderheadMigrationRunsUpTwiceAndDownTwice); Down (to 20271115000600)
        /// puts it back at 369.85 and moves no other marker; Up again, 372.05.
        /// </summary>
        [TestMethod]
        public void TheSetSixFollowUpRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: SetSixFollowUp);
            var world = harness.World;
            (double, double, double, double) Marker()
            {
                var row = world.MissionIndicatorEntries.AsNoTracking().Single(entry => entry.ContentRevision == Revision && entry.MissionId == 1886 && entry.ObjectiveId == 2);
                return (System.Math.Round(row.PosX, 2), System.Math.Round(row.PosY, 2), System.Math.Round(row.PosZ, 2), System.Math.Round(row.Radius, 2));
            }
            string Others() => string.Join(";", world.MissionIndicatorEntries.AsNoTracking().Where(entry => !(entry.MissionId == 1886 && (entry.ObjectiveId == 2 || entry.ObjectiveId == 4)))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.IndicatorId)
                .Select(entry => entry.MissionId + "." + entry.ObjectiveId + "." + entry.IndicatorId + ":" + entry.PosY).ToList());
            var barnes = world.SpawnPoolEntries.AsNoTracking().Single(pool => pool.Id == Barnes);
            // Row 20: 1574's close area 16 m (set 5's 6 m).
            double Close() => System.Math.Round(world.Set<MissionAreaEntry>().AsNoTracking().Single(entry => entry.ContentRevision == Revision && entry.MissionId == 1574 && entry.AreaId == 1).Radius ?? 0, 2);
            Assert.AreEqual(16.0, Close(), "1574's close area");
            // Row 21: the pad 929 (not 800030), its row and its two links to and from the Atta Collector 550; row 23: at (475, 392.62,
            // 350), off the way to Painrox (Down: 800030 at set 5's (525, 391.64, 350)).
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int) Pads() => (
                Count($"SELECT COUNT(*) AS Value FROM teleporter WHERE id = {Pad} AND type = 1 AND class_id = 29648 AND map_context_id = 1911 AND ABS(pos_x - 475) < 0.01 AND ABS(pos_y - 392.62) < 0.01 AND ABS(pos_z - 350) < 0.01 AND description = 'Local Teleporter: Conscription Transport Terminal (1575)'"),
                Count($"SELECT COUNT(*) AS Value FROM local_teleporter_link WHERE (from_teleporter_id = 550 AND to_teleporter_id = {Pad}) OR (from_teleporter_id = {Pad} AND to_teleporter_id = 550)"),
                Count($"SELECT COUNT(*) AS Value FROM teleporter WHERE id = {TerminalPad} AND ABS(pos_x - 525) < 0.01 AND ABS(pos_y - 391.64) < 0.01 AND ABS(pos_z - 350) < 0.01"),
                Count($"SELECT COUNT(*) AS Value FROM local_teleporter_link WHERE from_teleporter_id = {TerminalPad} OR to_teleporter_id = {TerminalPad}"));
            var teleporters = Count("SELECT COUNT(*) AS Value FROM teleporter");
            var links = Count("SELECT COUNT(*) AS Value FROM local_teleporter_link");
            Assert.AreEqual((1, 2, 0, 0), Pads(), "the pad 929 and its links");
            // Row 25: 1886's Golf console (scene), its guard area and its marker 400 at (99.4, 429.91, 513.7); Down: set 5's.
            string Golf()
            {
                static string P(double x, double y, double z) => System.FormattableString.Invariant($"({x:0.00}, {y:0.00}, {z:0.00})");
                var scene = Scenes(harness).Single(entry => entry.MissionId == 1886).Scene.Actors["data-console-golf"].Position;
                var area = world.Set<MissionAreaEntry>().AsNoTracking().Single(entry => entry.ContentRevision == Revision && entry.MissionId == 1886 && entry.AreaId == 3);
                var marker = world.MissionIndicatorEntries.AsNoTracking().Single(entry => entry.ContentRevision == Revision && entry.MissionId == 1886 && entry.ObjectiveId == 4 && entry.IndicatorId == 400);
                return P(scene.X, scene.Y, scene.Z) + " " + P(area.PosX, area.PosY, area.PosZ) + " " + P(marker.PosX, marker.PosY, marker.PosZ);
            }
            const string GolfNow = "(99.40, 429.91, 513.70) (99.40, 429.91, 513.70) (99.40, 429.91, 513.70)";
            const string GolfBefore = "(102.40, 430.20, 518.70) (102.40, 430.20, 518.70) (102.40, 430.20, 518.70)";
            Assert.AreEqual(GolfNow, Golf(), "Golf's console, area and marker moved");
            // Row 25 audit: the Golf swap is guarded on set 5's exact scene JSON; a change to ThunderheadTakingThePillsV1.Scene()
            // would make it a silent no-op on the live DB. Pinned: set 5's text (its hash) and the follow-up's.
            Assert.AreEqual(Set5PillsSceneSha256, Sha256(ThunderheadSet6FollowUpV1.SceneBefore()), "set 5's 1886 scene, as the live DB holds it");
            Assert.AreEqual(ThunderheadSet6FollowUpV1.SceneNow(), PillsScene(world), "the follow-up's 1886 scene stored");
            Assert.IsLessThan(1000, Count("SELECT MAX(id) AS Value FROM teleporter WHERE map_context_id <> 0"), "every map teleporter under 1000"); 
            Assert.AreEqual((678.0, 372.05, 201.2, 8.0), Marker(), "on Barnes, on the control point's floor");
            Assert.IsLessThan(0.01, System.Math.Abs(barnes.PosY - Marker().Item2), "the marker at Barnes' height");
            var others = Others();
            world.GetService<IMigrator>().Migrate(QuassoStation);
            world.ChangeTracker.Clear();
            Assert.AreEqual((678.0, 369.85, 201.2, 8.0), Marker(), "set 5's");
            Assert.AreEqual(6.0, Close(), "set 5's close area");
            Assert.AreEqual((0, 0, 1, 2), (Count($"SELECT COUNT(*) AS Value FROM teleporter WHERE id = {Pad}"), Count($"SELECT COUNT(*) AS Value FROM local_teleporter_link WHERE from_teleporter_id = {Pad} OR to_teleporter_id = {Pad}"),
                Pads().Item3, Pads().Item4), "set 5's pad 800030 and its links back");
            Assert.AreEqual((teleporters, links), (Count("SELECT COUNT(*) AS Value FROM teleporter"), Count("SELECT COUNT(*) AS Value FROM local_teleporter_link")), "no other row");
            Assert.AreEqual(others, Others(), "no other marker");
            Assert.AreEqual(GolfBefore, Golf(), "set 5's Golf place");
            Assert.AreEqual(Set5PillsSceneSha256, Sha256(PillsScene(world)), "Down: set 5's 1886 scene, as the live DB holds it");
            world.GetService<IMigrator>().Migrate(SetSixFollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual((678.0, 372.05, 201.2, 8.0), Marker(), "Up again");
            Assert.AreEqual(16.0, Close(), "Up again: 16 m");
            Assert.AreEqual((1, 2, 0, 0), Pads(), "Up again: 929");
            Assert.AreEqual(GolfNow, Golf(), "Up again: Golf moved");
        }

        /// <summary>
        /// 20271115000700 alone (set 7): the Juggernaut and Lt. Brown (creatures, stats, Brown's look: every row of Harris'), the
        /// pools 800039-800041 and the four missions 1411-1414; Down (to 20271115000650) takes them out and nothing else of the
        /// zone (set 6's rows and the follow-up's pad stay); Up again, all back.
        /// </summary>
        [TestMethod]
        public void TheQuassoChainRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: QuassoChain);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 800038 AND 800042"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id BETWEEN 800038 AND 800042"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 800038 AND 800042"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id BETWEEN 800038 AND 800042"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1411, 1412, 1413, 1414)"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'thunderhead_1_16_5'"));
            string Before() => string.Join(";",
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 800000 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 800000 AND 800037"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id BETWEEN 800000 AND 800037"),
                Count($"SELECT COUNT(*) AS Value FROM teleporter WHERE id = {Pad}"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (531749, 531751, 531754, 531755, 531756)"));
            var looks = Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 510008");
            Assert.IsGreaterThan(1, looks, "Harris' look");
            var up = (2, 2, 3, looks, 4, 29);
            Assert.AreEqual(up, All());
            var before = Before();
            world.GetService<IMigrator>().Migrate(SetSixFollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 25), All(), "the follow-up's");
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_indicator", "mission_area", "mission_action", "mission_channel_policy" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'thunderhead_1_16_5' AND mission_id IN (1411, 1412, 1413, 1414)"), table);
            Assert.AreEqual(before, Before(), "sets 1-6, the follow-up's pad and upstream's Quasso pools stay");
            world.GetService<IMigrator>().Migrate(QuassoChain);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All(), "Up again");
        }

        /// <summary>
        /// 20271115000750 alone (set 7 follow-up): 1412's and 1413's scenes name their pools (PublicSpawn: 800039, 800040; 531756,
        /// 531755, 531754, 800041) and 1414's Cell Door Control stands at (-364, -47.39, 195), each scene as the follow-up writes
        /// it; 1414's door marker moves with it; the Juggernaut's comment is under 50 characters. Down (to 20271115000700) puts set
        /// 7's exact scenes, marker and comment back and changes no other scene or marker; Up again, the follow-up's.
        /// </summary>
        [TestMethod]
        public void TheSetSevenFollowUpRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: SetSevenFollowUp);
            var world = harness.World;
            string Bindings(uint mission) => world.Set<MissionSceneBindingEntry>().AsNoTracking()
                .Single(entry => entry.ContentRevision == Revision && entry.MissionId == mission && entry.ScriptKey == "data.sequence").Bindings;
            string Door()
            {
                var marker = world.MissionIndicatorEntries.AsNoTracking().Single(entry => entry.ContentRevision == Revision && entry.MissionId == 1414 &&
                    entry.ObjectiveId == ThunderheadMissingTroopsV1.OpenCell && entry.IndicatorId == ThunderheadSet7FollowUpV1.CellDoorIndicator);
                return System.FormattableString.Invariant($"({marker.PosX:0.00}, {marker.PosY:0.00}, {marker.PosZ:0.00})");
            }
            string Comment() => world.Database.SqlQueryRaw<string>("SELECT comment AS Value FROM creature WHERE id = 800038").AsEnumerable().Single();
            string Others() => string.Join(";", world.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.MissionId != 1412 && entry.MissionId != 1413 && entry.MissionId != 1414)
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision).Select(entry => entry.MissionId + ":" + entry.Bindings.Length).ToList()) + "|" +
                string.Join(";", world.MissionIndicatorEntries.AsNoTracking().Where(entry => !(entry.MissionId == 1414 && entry.ObjectiveId == ThunderheadMissingTroopsV1.OpenCell))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.IndicatorId).Select(entry => entry.MissionId + "." + entry.IndicatorId + ":" + entry.PosX).ToList());
            var scenes = ThunderheadSet7FollowUpV1.Scenes();
            foreach (var (mission, _, now) in scenes)
                Assert.AreEqual(now, Bindings(mission), $"{mission}: the follow-up's scene stored");
            var named = Scenes(harness).Where(entry => entry.MissionId is 1412 or 1413).SelectMany(entry => entry.Scene.Actors.Values)
                .Where(actor => actor.Kind == Rasa.Missions.Scenes.SceneActorKind.PublicSpawn).Select(actor => actor.TemplateId).OrderBy(id => id).ToArray();
            CollectionAssert.AreEqual(new uint[] { 531754, 531755, 531756, 800039, 800040, 800041 }, named, "the six pools named");
            Assert.AreEqual("(-364.00, -47.39, 195.00)", Door(), "the door marker moved");
            Assert.AreEqual(ThunderheadSet7FollowUpV1.JuggernautComment, Comment());
            Assert.IsLessThan(50, Comment().Length, "the comment under 50 characters");
            var others = Others();
            world.GetService<IMigrator>().Migrate(QuassoChain);
            world.ChangeTracker.Clear();
            foreach (var (mission, before, _) in scenes)
                Assert.AreEqual(before, Bindings(mission), $"{mission}: Down, set 7's scene");
            Assert.AreEqual("(-362.00, -47.39, 198.00)", Door(), "Down: set 7's door marker");
            Assert.AreEqual(ThunderheadSet7FollowUpV1.OldJuggernautComment, Comment(), "Down: set 7's comment");
            Assert.AreEqual(others, Others(), "no other scene or marker");
            world.GetService<IMigrator>().Migrate(SetSevenFollowUp);
            world.ChangeTracker.Clear();
            foreach (var (mission, _, now) in scenes)
                Assert.AreEqual(now, Bindings(mission), $"{mission}: Up again");
            Assert.AreEqual("(-364.00, -47.39, 195.00)", Door(), "Up again");
        }

        /// <summary>
        /// 20271115000800 alone (set 8): the four missions, the officers, the Imperial Guard and Zothgar (creatures, stats, looks,
        /// packages, pools) and their scenes. Down (to 20271115000750) takes exactly those away and leaves every other mission,
        /// scene, marker, creature and pool as it was; Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void TheRivasaColonyRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: RivasaColony);
            var world = harness.World;
            var set8 = new uint[] { 1424, 1425, 1426, 1427 };
            var rows = new uint[] { 800043, 800044, 800045, 800046, 800047, 800048, 800049, 800050 };
            string State(bool mine) => string.Join(";", world.MissionContentDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable()
                    .Where(entry => set8.Contains(entry.MissionId) == mine).OrderBy(entry => entry.MissionId).Select(entry => entry.MissionId + ":" + entry.Enabled)) + "|" +
                string.Join(";", world.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable()
                    .Where(entry => set8.Contains(entry.MissionId) == mine).OrderBy(entry => entry.MissionId).Select(entry => entry.MissionId + ":" + entry.Bindings.Length)) + "|" +
                world.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Count(entry => set8.Contains(entry.MissionId) == mine) + "|" +
                world.CreatureEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.CreatureStatEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.CreatureAppearanceEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.NpcPackageEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.SpawnPoolEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine);
            var others = State(false);
            var mine = State(true);
            Assert.AreEqual("1424:True;1425:True;1426:True;1427:True", mine.Split('|')[0], "set 8's missions");
            Assert.AreEqual(RivasaIndicators.ToString(), mine.Split('|')[2], "set 8's markers");
            Assert.AreEqual(("6", "6", "4", "6"), (mine.Split('|')[3], mine.Split('|')[4], mine.Split('|')[6], mine.Split('|')[7]), "the six creatures, their stats, four packages, six pools");
            world.GetService<IMigrator>().Migrate(SetSevenFollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual("||0|0|0|0|0|0", State(true), "Down: none of set 8 left");
            Assert.AreEqual(others, State(false), "Down: the rest as it was");
            world.GetService<IMigrator>().Migrate(RivasaColony);
            world.ChangeTracker.Clear();
            Assert.AreEqual(mine, State(true), "Up again: set 8 back");
            Assert.AreEqual(others, State(false), "Up again: the rest as it was");
        }

        /// <summary>
        /// 20271115000900 alone (set 9): the three missions, Danners, Zlinar and his pool, the six pads and their links, and the
        /// scenes. Down (to 20271115000800) takes exactly those away and leaves every other mission, scene, marker, creature, pool,
        /// teleporter and link as it was; Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void TheFaultLeverRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: FaultLeverSet);
            var world = harness.World;
            var set9 = new uint[] { 1764, 1765, 1766 };
            var rows = new uint[] { 800051, 800052, 800053 };
            var pads = new uint[] { 930, 931, 932, 933, 934, 935 };
            string State(bool mine) => string.Join(";", world.MissionContentDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable()
                    .Where(entry => set9.Contains(entry.MissionId) == mine).OrderBy(entry => entry.MissionId).Select(entry => entry.MissionId + ":" + entry.Enabled)) + "|" +
                string.Join(";", world.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable()
                    .Where(entry => set9.Contains(entry.MissionId) == mine).OrderBy(entry => entry.MissionId).Select(entry => entry.MissionId + ":" + entry.Bindings.Length)) + "|" +
                world.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Count(entry => set9.Contains(entry.MissionId) == mine) + "|" +
                world.CreatureEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.CreatureStatEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.CreatureAppearanceEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.NpcPackageEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.SpawnPoolEntries.AsNoTracking().AsEnumerable().Count(row => rows.Contains(row.Id) == mine) + "|" +
                world.TeleporterEntries.AsNoTracking().AsEnumerable().Count(row => pads.Contains(row.Id) == mine) + "|" +
                world.LocalTeleporterLinkEntries.AsNoTracking().AsEnumerable().Count(row => (pads.Contains(row.FromTeleporterId) || pads.Contains(row.ToTeleporterId)) == mine);
            var others = State(false);
            var mine = State(true);
            Assert.AreEqual("1764:True;1765:True;1766:True", mine.Split('|')[0], "set 9's missions");
            Assert.AreEqual(FaultIndicators.ToString(), mine.Split('|')[2], "set 9's markers");
            Assert.AreEqual(("2", "2", "0", "1", "6", "6"), (mine.Split('|')[3], mine.Split('|')[4], mine.Split('|')[6], mine.Split('|')[7], mine.Split('|')[8], mine.Split('|')[9]),
                "the two creatures, their stats, no package, one pool, six pads, six links");
            world.GetService<IMigrator>().Migrate(RivasaColony);
            world.ChangeTracker.Clear();
            Assert.AreEqual("||0|0|0|0|0|0|0|0", State(true), "Down: none of set 9 left");
            Assert.AreEqual(others, State(false), "Down: the rest as it was");
            world.GetService<IMigrator>().Migrate(FaultLeverSet);
            world.ChangeTracker.Clear();
            Assert.AreEqual(mine, State(true), "Up again: set 9 back");
            Assert.AreEqual(others, State(false), "Up again: the rest as it was");
        }

        /// <summary>
        /// 20271115000950 alone (play follow-up, to-fix rows 27, 28 and 31): 1414's scene gives Lt. Brown's role a defeat sequence
        /// (no intent: his death stops the follow); Pfund's and Kundla's pools stand on the colony's north step; 1425's three
        /// technicians stand in the chunnel (their roles' places only) and Kill the Technicians' marker with technician 1. Down (to
        /// 20271115000900) puts the set 7 follow-up's exact 1414 scene (000750's, as deployed), set 8's exact 1425 scene and
        /// marker and set 8's two places back and changes no other scene, marker, mission or pool row; Up again, the play
        /// follow-up's.
        /// </summary>
        [TestMethod]
        public void ThePlayFollowUpRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: PlayFollowUp);
            var world = harness.World;
            string Bindings(uint mission = 1414) => world.Set<MissionSceneBindingEntry>().AsNoTracking()
                .Single(entry => entry.ContentRevision == Revision && entry.MissionId == mission && entry.ScriptKey == "data.sequence").Bindings;
            var doorMarker = ThunderheadPlayFollowUpV1.TechnicianMarker;
            string Marker() => world.MissionIndicatorEntries.AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.MissionId == 1425 && entry.ObjectiveId == ThunderheadSlamTheDoorClosedV1.KillTheTechnicians && entry.IndicatorId == doorMarker)
                .AsEnumerable().Select(entry => System.FormattableString.Invariant($"({entry.PosX:0.00}, {entry.PosY:0.00}, {entry.PosZ:0.00}) r{entry.Radius:0}")).Single();
            string Others() => string.Join(";", world.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.MissionId != 1414 && entry.MissionId != 1425)
                    .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision).Select(entry => entry.MissionId + ":" + entry.Bindings).ToList()) + "|" +
                string.Join(";", world.MissionIndicatorEntries.AsNoTracking().Where(entry => !(entry.MissionId == 1425 && entry.IndicatorId == doorMarker))
                    .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.IndicatorId)
                    .Select(entry => entry.MissionId + "." + entry.IndicatorId + ":" + entry.PosX + "," + entry.PosY + "," + entry.PosZ).ToList()) + "|" +
                string.Join(";", world.MissionContentDefinitionEntries.AsNoTracking().OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision)
                    .Select(entry => entry.MissionId + ":" + entry.Enabled).ToList()) + "|" +
                string.Join(";", world.SpawnPoolEntries.AsNoTracking().Where(entry => entry.Id != Pfund && entry.Id != Kundla).OrderBy(entry => entry.Id)
                    .Select(entry => entry.Id + ":" + entry.PosX + "," + entry.PosY + "," + entry.PosZ).ToList());
            string Officers() => string.Join("; ", world.SpawnPoolEntries.AsNoTracking().Where(entry => entry.Id == Pfund || entry.Id == Kundla).OrderBy(entry => entry.Id).AsEnumerable()
                .Select(entry => System.FormattableString.Invariant($"{entry.Id} ({entry.PosX:0.00}, {entry.PosY:0.00}, {entry.PosZ:0.00})")));
            Assert.AreEqual("800043 (33.50, 154.90, -441.00); 800045 (40.50, 155.00, -441.00)", Officers(), "Pfund and Kundla on the north step");
            var now = ThunderheadSet7FollowUpV1.Json(ThunderheadPlayFollowUpV1.TroopsScene());
            var deployed = ThunderheadSet7FollowUpV1.Scenes().Single(entry => entry.Mission == 1414).Now;
            Assert.AreEqual(deployed, ThunderheadSet7FollowUpV1.Json(ThunderheadPlayFollowUpV1.TroopsSceneBefore()), "before: 000750's scene");
            Assert.AreEqual(now, Bindings(), "the follow-up's scene stored");
            var scene = Scenes(harness).Single(entry => entry.MissionId == 1414).Scene;
            Assert.AreEqual(ThunderheadPlayFollowUpV1.BrownDownSequence, scene.DefeatSequences[ThunderheadMissingTroopsV1.BrownRole], "Brown's defeat sequence");
            var down = scene.Sequences[ThunderheadPlayFollowUpV1.BrownDownSequence];
            Assert.AreEqual((0, 0, 0, 0), (down.World.Count, down.Character.Count, down.Signals.Count, down.Timers.Count), "the defeat only: no intent, signal or timer");
            Assert.AreEqual(scene.Sequences.Count - 1, ThunderheadSet7FollowUpV1.TroopsScene().Sequences.Count, "one sequence more, nothing else");

            // 1425 (row 31): set 8's scene as deployed is ThunderheadSlamTheDoorClosedV1.Scene's JSON; since, the technicians' places only.
            var doorBefore = ThunderheadSet7FollowUpV1.Json(ThunderheadSlamTheDoorClosedV1.Scene());
            var doorNow = ThunderheadSet7FollowUpV1.Json(ThunderheadPlayFollowUpV1.DoorScene());
            Assert.AreEqual(doorBefore, ThunderheadSet7FollowUpV1.Json(ThunderheadPlayFollowUpV1.DoorSceneBefore()), "before: 000800's scene");
            Assert.AreEqual(doorNow, Bindings(1425), "1425: the follow-up's scene stored");
            var door = Scenes(harness).Single(entry => entry.MissionId == 1425).Scene;
            var setEight = ThunderheadSlamTheDoorClosedV1.Scene();
            for (var index = 0; index < ThunderheadPlayFollowUpV1.TechniciansNow.Length; index++)
            {
                var role = ThunderheadSlamTheDoorClosedV1.TechnicianRole(index);
                Assert.AreEqual(ThunderheadPlayFollowUpV1.TechniciansNow[index], door.Actors[role].Position, $"technician {index + 1}'s place");
                door.Actors[role] = setEight.Actors[role];
            }
            Assert.AreEqual(doorBefore, ThunderheadSet7FollowUpV1.Json(door), "1425: nothing else in its scene");
            Assert.AreEqual("(-188.00, 105.78, 116.00) r10", Marker(), "1425's marker on technician 1");
            var others = Others();
            world.GetService<IMigrator>().Migrate(FaultLeverSet);
            world.ChangeTracker.Clear();
            Assert.AreEqual(deployed, Bindings(), "Down: 000750's exact scene");
            Assert.AreEqual(doorBefore, Bindings(1425), "Down: 000800's exact 1425 scene");
            Assert.AreEqual("(-187.00, 105.78, 103.00) r10", Marker(), "Down: 1425's marker at set 8's technician 1");
            Assert.AreEqual("800043 (31.00, 152.50, -461.00); 800045 (41.00, 152.50, -461.00)", Officers(), "Down: set 8's places");
            Assert.AreEqual(others, Others(), "Down: no other scene, marker or mission");
            world.GetService<IMigrator>().Migrate(PlayFollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual(now, Bindings(), "Up again");
            Assert.AreEqual(doorNow, Bindings(1425), "Up again: 1425's");
            Assert.AreEqual("(-188.00, 105.78, 116.00) r10", Marker(), "Up again: 1425's marker");
            Assert.AreEqual("800043 (33.50, 154.90, -441.00); 800045 (40.50, 155.00, -441.00)", Officers(), "Up again: the north step");
            Assert.AreEqual(others, Others(), "Up again: the rest as it was");
        }

        /// <summary>
        /// 20271115000960 alone (to-fix row 33): 1766's scene gets Danners' control room role (the follower's, at RoomAt, no
        /// follow offset) and sequence 4 turns the follow off, removes the follower and ensures the control room role. Down (to
        /// 20271115000950) puts set 9's exact 1766 scene back and changes no other scene, marker, mission or pool row; Up
        /// again, the follow-up's.
        /// </summary>
        [TestMethod]
        public void TheDannersStaysFollowUpRollsBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: DannersStays);
            var world = harness.World;
            var proof = ThunderheadProofOfAssuranceV1.MissionId;
            string Bindings() => world.Set<MissionSceneBindingEntry>().AsNoTracking()
                .Single(entry => entry.ContentRevision == Revision && entry.MissionId == proof && entry.ScriptKey == "data.sequence").Bindings;
            string Others() => string.Join(";", world.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.MissionId != proof)
                    .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision).Select(entry => entry.MissionId + ":" + entry.Bindings).ToList()) + "|" +
                string.Join(";", world.MissionIndicatorEntries.AsNoTracking().OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.IndicatorId)
                    .Select(entry => entry.MissionId + "." + entry.IndicatorId + ":" + entry.PosX + "," + entry.PosY + "," + entry.PosZ).ToList()) + "|" +
                string.Join(";", world.MissionContentDefinitionEntries.AsNoTracking().OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision)
                    .Select(entry => entry.MissionId + ":" + entry.Enabled).ToList()) + "|" +
                string.Join(";", world.SpawnPoolEntries.AsNoTracking().OrderBy(entry => entry.Id)
                    .Select(entry => entry.Id + ":" + entry.PosX + "," + entry.PosY + "," + entry.PosZ).ToList());
            var deployed = ThunderheadSet7FollowUpV1.Json(ThunderheadProofOfAssuranceV1.Scene());
            var now = ThunderheadSet7FollowUpV1.Json(ThunderheadDannersStaysV1.Scene());
            Assert.AreEqual(deployed, ThunderheadSet7FollowUpV1.Json(ThunderheadDannersStaysV1.SceneBefore()), "before: 000900's scene");
            Assert.AreEqual(now, Bindings(), "the follow-up's scene stored");

            var scene = Scenes(harness).Single(entry => entry.MissionId == proof).Scene;
            var setNine = ThunderheadProofOfAssuranceV1.Scene();
            var room = scene.Actors[ThunderheadDannersStaysV1.RoomRole];
            string ActorJson(Rasa.Missions.Scenes.SceneActorDefinition actor) => System.Text.Json.JsonSerializer.Serialize(actor, Rasa.Missions.Content.MissionContentCodec.Options);
            Assert.AreEqual(ActorJson(setNine.Actors[ThunderheadProofOfAssuranceV1.DannersNorthRole] with { Role = ThunderheadDannersStaysV1.RoomRole, Position = ThunderheadDannersStaysV1.RoomAt, FollowOffset = null }),
                ActorJson(room), "the control room role: the follower's, at RoomAt, no follow offset");
            Assert.AreEqual((800051U, true, true), (room.TemplateId, room.OwnerOnly, room.GameplayPolicy.Invulnerable), "Danners, the member's own, unhurt");
            var stays = scene.Sequences[ThunderheadProofOfAssuranceV1.DannersStays].World;
            Assert.AreEqual("follow fault-danners-north False; remove fault-danners-north; ensure fault-danners-room",
                string.Join("; ", stays.Select(intent => intent switch
                {
                    Rasa.Missions.Scenes.FollowActorIntent follow => $"follow {follow.Role} {follow.Enabled}",
                    Rasa.Missions.Scenes.RemoveActorIntent remove => $"remove {remove.Role}",
                    Rasa.Missions.Scenes.EnsureActorIntent ensure => $"ensure {ensure.Role}",
                    _ => intent.GetType().Name
                })), "sequence 4: the follow off, the follower out, the control room Danners in");
            scene.Actors.Remove(ThunderheadDannersStaysV1.RoomRole);
            scene.Sequences[ThunderheadProofOfAssuranceV1.DannersStays] = setNine.Sequences[ThunderheadProofOfAssuranceV1.DannersStays];
            Assert.AreEqual(deployed, ThunderheadSet7FollowUpV1.Json(scene), "nothing else in the scene");

            var others = Others();
            world.GetService<IMigrator>().Migrate(PlayFollowUp);
            world.ChangeTracker.Clear();
            Assert.AreEqual(deployed, Bindings(), "Down: 000900's exact scene");
            Assert.AreEqual(others, Others(), "Down: no other scene, marker, mission or pool");
            world.GetService<IMigrator>().Migrate(DannersStays);
            world.ChangeTracker.Clear();
            Assert.AreEqual(now, Bindings(), "Up again");
            Assert.AreEqual(others, Others(), "Up again: the rest as it was");
        }

        /// <summary>
        /// 20271115000970 alone (MissionGroundTests on the upstream meshes): 1230's second Beam Manta on the client's floor (height
        /// only) and Room 04's pool (800041) 1.41 m onto the navmesh. Down (to 20271115000960) puts set 3's exact 1230 scene and set
        /// 7's pool place back and changes no other scene, marker, mission or pool row; Up again, the fixes'.
        /// </summary>
        [TestMethod]
        public void TheGroundFixesRollBackAlone()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: GroundFixes);
            var world = harness.World;
            var rotten = ThunderheadRottenToTheCoreV1.MissionId;
            const uint Room4 = ThunderheadQuassoChainNpcsV1.StasisRoom4Pool;
            string Bindings() => world.Set<MissionSceneBindingEntry>().AsNoTracking()
                .Single(entry => entry.ContentRevision == Revision && entry.MissionId == rotten && entry.ScriptKey == "data.sequence").Bindings;
            string Pool() => world.SpawnPoolEntries.AsNoTracking().Where(entry => entry.Id == Room4).AsEnumerable()
                .Select(entry => string.Format(System.Globalization.CultureInfo.InvariantCulture, "({0:0.00}, {1:0.00}, {2:0.00}) r{3:0.0} map {4}",
                    entry.PosX, entry.PosY, entry.PosZ, entry.Radius, entry.MapContextId)).Single();
            string Others() => string.Join(";", world.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.MissionId != rotten)
                    .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision).Select(entry => entry.MissionId + ":" + entry.Bindings).ToList()) + "|" +
                string.Join(";", world.MissionIndicatorEntries.AsNoTracking().OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.IndicatorId)
                    .Select(entry => entry.MissionId + "." + entry.IndicatorId + ":" + entry.PosX + "," + entry.PosY + "," + entry.PosZ).ToList()) + "|" +
                string.Join(";", world.MissionContentDefinitionEntries.AsNoTracking().OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision)
                    .Select(entry => entry.MissionId + ":" + entry.Enabled).ToList()) + "|" +
                string.Join(";", world.SpawnPoolEntries.AsNoTracking().Where(entry => entry.Id != Room4).OrderBy(entry => entry.Id)
                    .Select(entry => entry.Id + ":" + entry.PosX + "," + entry.PosY + "," + entry.PosZ).ToList());
            var deployed = ThunderheadSet7FollowUpV1.Json(ThunderheadRottenToTheCoreV1.Scene());
            var now = ThunderheadSet7FollowUpV1.Json(ThunderheadGroundFixesV1.Scene());
            Assert.AreEqual(deployed, ThunderheadSet7FollowUpV1.Json(ThunderheadGroundFixesV1.SceneBefore()), "before: 000300's scene");
            Assert.AreEqual(now, Bindings(), "the fixes' scene stored");
            Assert.AreEqual("(-377.00, -17.33, 308.00) r15.3 map 2105", Pool(), "Room 04's pool onto the navmesh");

            var scene = Scenes(harness).Single(entry => entry.MissionId == rotten).Scene;
            var manta = ThunderheadRottenToTheCoreV1.MantaRole(ThunderheadGroundFixesV1.MantaIndex);
            Assert.AreEqual("ambush-manta-2", manta);
            var at = scene.Actors[manta].Position;
            Assert.AreEqual((-286f, 338.36f, -336f), (at.X, at.Y, at.Z), "the second manta on the client's floor");
            var setThree = ThunderheadRottenToTheCoreV1.Scene();
            scene.Actors[manta] = scene.Actors[manta] with { Position = setThree.Actors[manta].Position };
            Assert.AreEqual(deployed, ThunderheadSet7FollowUpV1.Json(scene), "nothing else in the scene");

            var others = Others();
            world.GetService<IMigrator>().Migrate(DannersStays);
            world.ChangeTracker.Clear();
            Assert.AreEqual(deployed, Bindings(), "Down: 000300's exact scene");
            Assert.AreEqual("(-376.00, -17.33, 309.00) r15.3 map 2105", Pool(), "Down: set 7's place");
            Assert.AreEqual(others, Others(), "Down: no other scene, marker, mission or pool");
            world.GetService<IMigrator>().Migrate(GroundFixes);
            world.ChangeTracker.Clear();
            Assert.AreEqual(now, Bindings(), "Up again");
            Assert.AreEqual("(-377.00, -17.33, 308.00) r15.3 map 2105", Pool(), "Up again: the pool");
            Assert.AreEqual(others, Others(), "Up again: the rest as it was");
        }

        /// <summary>Whether a marker is in Rivasa Atta Colony: set 8's all.</summary>
        internal static bool InRivasa(uint mission) => mission is 1424 or 1425 or 1426 or 1427;

        /// <summary>Whether a marker is in the Fault Lever: set 9's all.</summary>
        internal static bool InFaultLever(uint mission) => mission is 1764 or 1765 or 1766;

        /// <summary>
        /// Whether a set 6 or set 7 marker is in Quasso Station: set 6's all but Andrews', Jawan's and the station's door (1391's
        /// markers 1 and 2, 1415's and 1454's 1); set 7's all.
        /// </summary>
        internal static bool InQuasso(uint mission, uint indicator) =>
            mission is 1411 or 1412 or 1413 or 1414 ||
            mission is 1391 or 1578 or 1415 or 1454 && !(mission == 1391 && indicator is MissionIndicator.UnnamedFrom + 1 or MissionIndicator.UnnamedFrom + 2)
                && !(mission is 1415 or 1454 && indicator == MissionIndicator.UnnamedFrom + 1);

        internal static List<(uint MissionId, Rasa.Missions.Content.MissionSceneDefinition Scene)> Scenes(WildernessRuntimeTestHarness harness) =>
            harness.World.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .ToList().Select(entry => (entry.MissionId, System.Text.Json.JsonSerializer.Deserialize<Rasa.Missions.Content.MissionSceneDefinition>(
                    entry.Bindings, Rasa.Missions.Content.MissionContentCodec.Options))).ToList();
    }
}
