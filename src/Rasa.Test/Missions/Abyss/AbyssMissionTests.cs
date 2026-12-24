using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.Missions.Abyss
{
    using Rasa.Data;
    using Rasa.Managers;
    using Rasa.Services.Preloader.Missions.Thunderhead;
    using Rasa.Structures;
    using Rasa.Structures.World;
    using Rasa.Test.Missions.Wilderness;

    /// <summary>
    /// The Abyss missions (AbyssMissionDataV1, revision abyss_1_16_5): set 1, Icarus Post and the Abyssal Shelf, Lieutenant
    /// Walters' On The Edge (1332), Xenobiologist Stanzler's Stingers (1436) and The Scorpion King (1439) and Professor Whitney's
    /// Archaeologicus Interruptus (1915), with Walters, the Granitour Colony King and Mustang Sally new and Heard and Stanzler
    /// moved to Icarus Post (Abyss_icarus_post); set 2, Icarus Post to Penumbra, Private Heard's Robocrusty (1420), The Director's
    /// The Belly Of The Beast (1319) and Administrator Alexander's The Human Factor (1333) and Section Two (1432), with Alexander,
    /// Pearce and Robo new and The Director moved into Penumbra HQ (Abyss_penumbra_one); set 3, Penumbra two, Pearce's Enemy Of
    /// The State (1334) and Section Three (1515), Cottman's Questioning Authority (1335) and Perry's Double Agent (1341), with
    /// Perry moved into Tantalus High Command and Crawford into Section Three (Abyss_penumbra_two); set 4, Penumbra three,
    /// Crawford's The Goggles That Do Nothing (1524) and Section Four (1530), Monlo's Viral Marketing (1337), Hayes' The General
    /// Will See You Now (1517) and Walters' Case In Point (1916), with Hayes and Earhardt new (Abyss_penumbra_three).
    ///
    /// Why these tests: the client's text ids, packages, names and item classes are written out here from the client tables,
    /// not taken from the data classes, so a wrong id fails; the NPC rows, rewards, prerequisites and markers are pinned; the
    /// migration rolls back to the one directly before it.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssMissionTests
    {
        private const uint Map = 2028;
        internal const int OpenMapIndicators = ThroughTantalus + 18 + 11 + 1;

        // The briefing's door is outside. Its two speakers are on the squad copy.
        internal static uint ExpectedMap(uint mission, uint objective) => mission switch
        {
            1903 when objective == 2 => Map,
            1350 or 1365 or 1364 or 1362 or 1363 => 2155,
            1903 or 1511 or 1512 or 1513 or 1790 or 1822 or 1823 or 1987 => 2190,
            1943 or 1946 or 1948 or 1950 => 2203,
            _ => Map
        };
        private const string Revision = "abyss_1_16_5";
        private const string IcarusPost = "20271205000100_Abyss_icarus_post";
        private const string PenumbraOne = "20271205000200_Abyss_penumbra_one";
        private const string PenumbraTwo = "20271206000100_Abyss_penumbra_two";
        private const string PenumbraThree = "20271206000200_Abyss_penumbra_three";
        private const string FixA = "20271206000300_Abyss_fix_a";
        private const string Dybukkar = "20271206000400_Abyss_dybukkar";
        private const string FixB = "20271206000500_Abyss_fix_b";
        private const string SectionFive = "20271207000001_Abyss_section_five";
        private const string Tantalus = "20271214000100_Abyss_tantalus_and_styx";
        private const uint Joss = 510053, Maxwell = 510050, Carr = 810024, Bester = 810025;
        private const uint Walters = 810001, ColonyKing = 810002, MustangSally = 810004;
        private const uint Alexander = 810006, Pearce = 810007, Robo = 810008;
        private const uint Cottman = 510051, Crawford = 510055, Monlo = 510054;
        private const uint Hayes = 810009, Earhardt = 810010, Juggernaut = 810011, Ackroyd = 810012;
        private const uint Chambers = 810016, Berserk = 810017, SuperSoldier = 810018;
        private const uint Perry = 510052, Heard = 510056, Whitney = 510057, Director = 510060, Stanzler = 510061, Granitour = 540031;

        internal static readonly uint[] MissionIds = { 1332, 1436, 1439, 1915, 1420, 1319, 1333, 1432, 1334, 1335, 1341, 1515, 1524, 1337, 1517, 1530, 1916, 1509, 1510, 1514, 1342, 1338, 1508, 1344, 1507, 1345, 1546, 1930, 1477, 1506, 1340,
            1441, 1435, 1933, 1932, 1343, 1917, 1931, 1935, 1938, 1934,
            1903, 1511, 1512, 1513, 1790, 1822, 1823, 1987, 1350, 1365,
            1364, 1362, 1363, 1943, 1946, 1948, 1950 };

        /// <summary>
        /// The markers: set 1 1332's one, 1436's two, 1439's two, 1915's one; set 2 1420's two, 1319's one, 1333's four, 1432's two;
        /// set 3 1334's three, 1335's one, 1341's three (none on the hidden 8), 1515's two; set 4 one each; set 5 1509's two,
        /// 1510's two, 1514's one, 1342's two; set 6 1338's two, 1508's one, 1344's two, 1507's three, 1345's two.
        /// </summary>
        internal const int Indicators = ThroughTantalus + (4 + 6 + 5 + 2 + 1) + (1 + 2 + 1 + 1 + 6) + (3 + 6 + 8 + 4) + (15 + 18 + 8 + 11) + (8 + 7 + 9) + (7 + 20) + (5 + 7 + 2 + 2);
        private const int ThroughTantalus = 1 + 2 + 2 + 1 + 2 + 1 + 4 + 2 + PenumbraTwoIndicators + PenumbraThreeIndicators + DybukkarIndicators +
            SectionFiveIndicators + TantalusIndicators;

        // Two areas per hunt, the tunnel, the six gauge sites and both Granger objectives.
        private const int TantalusIndicators = 2 + 2 + 1 + 6 + 2;

        /// <summary>Set 6's markers: the corridors (1338), the Super Soldier (1508), the blocks (1344), the researchers (1507), Perry (1345).</summary>
        private const int SectionFiveIndicators = 2 + 1 + 2 + 3 + 2;

        /// <summary>Set 5's markers: the halls (1509, 1510), the Linker pool (1514), The Director and Ackroyd (1342).</summary>
        private const int DybukkarIndicators = 2 + 2 + 1 + 2;

        /// <summary>Set 3's markers.</summary>
        private const int PenumbraTwoIndicators = 3 + 1 + 3 + 2;

        /// <summary>Set 4's markers: Monlo (1524), Crawford (1337), Perry (1517), Earhardt (1530), Trent (1916).</summary>
        private const int PenumbraThreeIndicators = 1 + 1 + 1 + 1 + 1;

        /// <summary>Set 1's markers alone (after a roll back to Abyss_icarus_post).</summary>
        private const int IcarusIndicators = 1 + 2 + 2 + 1;

        [TestMethod]
        public void TheMissionsAreEnabledOperationalAndGivenByTheirNpcs()
        {
            // TaRapedia's givers and reward givers (1439: the client's 1439,2 talk at Stanzler); levels 44-45 (triage D7, ESTIMATE).
            var expected = new (uint Mission, uint? Giver, uint? Receiver, uint Level)[]
            {
                (1332, Walters, Perry, 44), (1436, Stanzler, Stanzler, 44), (1439, Stanzler, Stanzler, 45), (1915, Whitney, Whitney, 45),
                (1420, Heard, Director, 44), (1319, Director, Alexander, 44), (1333, Alexander, Alexander, 44), (1432, Alexander, Pearce, 44),
                (1334, Pearce, Pearce, 45), (1335, Cottman, Cottman, 45), (1341, Perry, Perry, 45), (1515, Pearce, Crawford, 45),
                (1524, Crawford, Monlo, 45), (1337, Monlo, Crawford, 45), (1517, Hayes, Perry, 45), (1530, Crawford, Earhardt, 45),
                (1916, Walters, Director, 45),
                (1509, Earhardt, Earhardt, 45), (1510, Earhardt, Earhardt, 45), (1514, Earhardt, Earhardt, 45), (1342, Earhardt, Ackroyd, 45),
                (1338, Ackroyd, Ackroyd, 46), (1508, Ackroyd, Ackroyd, 46), (1344, Chambers, Chambers, 46), (1507, Chambers, Chambers, 46),
                (1345, Director, Perry, 46),
                (1546, Joss, Joss, 45), (1930, Maxwell, Maxwell, 45), (1477, Carr, Carr, 45),
                (1506, Bester, Bester, 45), (1340, null, null, 46),
                (1441, 810030, 810030, 45), (1435, 810031, 810031, 45), (1933, 510054, 510054, 45),
                (1932, 510059, 510059, 45), (1343, 810032, 810032, 46), (1917, 810041, 810041, 46),
                (1931, 810041, 810041, 46), (1935, 810042, 810042, 46), (1938, 810042, 810042, 46),
                (1934, 810043, 810043, 46), (1903, 810043, null, 50), (1511, 810043, 810043, 50),
                (1512, 810043, 810043, 50), (1513, 810043, 810043, 50), (1790, 810050, null, 50),
                (1822, 810049, 810052, 50), (1823, 810049, 810049, 50), (1987, null, null, 50),
                (1350, 810059, 810062, 47), (1365, 810062, 810062, 48), (1364, 810061, 810063, 48),
                (1362, 810063, 810063, 48), (1363, 810060, 810060, 48), (1943, 810080, 810080, 50),
                (1946, 810081, 810081, 50), (1948, 810081, 810081, 50), (1950, null, 810082, 50)
            };
            using var harness = WildernessRuntimeTestHarness.Create();
            var enabled = harness.World.MissionContentDefinitionEntries.AsNoTracking()
                .Where(entry => entry.Enabled && entry.ContentRevision == Revision).ToArray();
            CollectionAssert.AreEquivalent(MissionIds, enabled.Select(entry => entry.MissionId).ToArray());
            CollectionAssert.AreEquivalent(MissionIds, expected.Select(row => row.Mission).ToArray());
            foreach (var (mission, giver, receiver, level) in expected)
            {
                var entry = enabled.Single(row => row.MissionId == mission);
                Assert.AreEqual<uint?>(giver, entry.GiverId, $"{mission} giver");
                Assert.AreEqual<uint?>(receiver, entry.ReceiverId, $"{mission} receiver");
                Assert.AreEqual<uint?>(level, entry.Level, $"{mission} level");
                Assert.AreEqual<uint?>(10000022U, entry.CategoryId, "Battlefield (Abyss), missioncategorylanguage 10000022");
                Assert.IsFalse(entry.Shareable, $"{mission} shareable");
                Assert.AreEqual(mission is 1340 or 1903 or 1790 or 1987, entry.RadioCompleteable, $"{mission} radio");
            }
            var report = harness.Manager.LoadMissions();
            Assert.IsFalse(report.BlocksReadiness);
            // An invalid radio follow-up logs an error without disabling the mission.
            var diagnostics = report.Diagnostics.Where(d => d.ContentRevision == Revision)
                .Select(d => d.ToOperatorMessage()).ToArray();
            Assert.IsEmpty(diagnostics, string.Join("\n", diagnostics));
            foreach (var id in MissionIds)
                Assert.IsTrue(harness.Manager.LoadedMissions[id].IsOperational,
                    $"{id}: {harness.Manager.LoadedMissions[id].OperationalDiagnostic}");
        }

        /// <summary>
        /// The new rows: Walters (creaturenamelanguage 9227, Heard's AFS class 3846 and look, no package), the Colony King (9850,
        /// Creature_Granitour_Adult_Boss 25620) and Mustang Sally (10437, Creature_Beam_Manta_Boss 10317), hostile, on the Abyss
        /// boss row's level, hit points and armour (520001: 46, 5100, 430), each alone in its pool; Heard and Stanzler at their
        /// TaRapedia places at Icarus Post; Perry (1364) and Stanzler (1706) keep the client's packages.
        /// </summary>
        [TestMethod]
        public void TheNpcsHaveTheClientsNamesAndPackages()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var walters = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Walters);
            Assert.AreEqual((9227U, 1U, 3846U), (walters.NameId, walters.Faction, walters.ClassId), "Walters");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Walters), "Walters: no package (he gives by id)");
            Assert.AreEqual(world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == Heard),
                world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == Walters), "Walters has Heard's look");
            Assert.IsGreaterThan(0, world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == Walters), "Walters has a look");

            foreach (var (id, name, cls) in new (uint, uint, uint)[] { (ColonyKing, 9850, 25620), (MustangSally, 10437, 10317) })
            {
                var boss = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((name, 46U, cls, 5100U), (boss.NameId, boss.Level, boss.ClassId, boss.MaxHitPoints), $"boss {id}");
                Assert.AreNotEqual(1U, boss.Faction, $"{id} is not friendly");
                var stat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((5100, 430), (stat.Health, stat.Armor), $"{id}'s stats");
                Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == id), $"{id}: no package");
            }
            Assert.AreEqual(0U, world.CreatureEntries.AsNoTracking().Single(row => row.Id == Granitour).NameId, "the Granitour keeps name 0 (D11)");

            foreach (var (pool, creature, x, y, z) in new (uint, uint, double, double, double)[]
            {
                (810001, Walters, -28.2, 535.96, -547.7), (810003, ColonyKing, 183.4, 549.51, -348.1), (810005, MustangSally, -319.4, 524.9, -531),
                (Heard, Heard, -30.8, 535.96, -542.1), (Stanzler, Stanzler, -6.0, 535.9, -545.0)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Map, creature, (byte)1, (byte)1), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount), $"pool {pool}");
                Assert.IsLessThan(0.02, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
            }

            var packages = world.NpcPackageEntries.AsNoTracking().Where(row => row.Id == Perry || row.Id == Stanzler || row.Id == Heard)
                .AsEnumerable().ToDictionary(row => row.Id, row => row.PackageId);
            Assert.AreEqual((1364U, 1706U, 1375U), (packages[Perry], packages[Stanzler], packages[Heard]));
        }

        /// <summary>
        /// Set 2's rows: Alexander (creaturenamelanguage 9231, package 1357) and Pearce (9232, 1349) with The Director's AFS class
        /// 3846 and look, each alone in his pool; Robo (9412 "Thraxus Machina", NPC_Bane_Thrax_Machina 25884), friendly, level 45,
        /// the escort stats, no pool (the scene makes him); The Director (package 1346) moved into Penumbra HQ.
        /// </summary>
        [TestMethod]
        public void ThePenumbraNpcsHaveTheClientsNamesPackagesAndPlaces()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var director = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Director);
            var packages = world.NpcPackageEntries.AsNoTracking().Where(row => row.Id == Director || row.Id == Alexander || row.Id == Pearce)
                .AsEnumerable().ToDictionary(row => row.Id, row => row.PackageId);
            Assert.AreEqual((1346U, 1357U, 1349U), (packages[Director], packages[Alexander], packages[Pearce]));
            foreach (var (id, name) in new (uint, uint)[] { (Alexander, 9231), (Pearce, 9232) })
            {
                var row = world.CreatureEntries.AsNoTracking().Single(entry => entry.Id == id);
                Assert.AreEqual((name, 1U, 3846U, director.Level), (row.NameId, row.Faction, row.ClassId, row.Level), $"{id}");
                Assert.AreEqual(world.CreatureAppearanceEntries.AsNoTracking().Count(entry => entry.Id == Director),
                    world.CreatureAppearanceEntries.AsNoTracking().Count(entry => entry.Id == id), $"{id} has The Director's look");
            }
            var robo = world.CreatureEntries.AsNoTracking().Single(row => row.Id == Robo);
            Assert.AreEqual((9412U, 1U, 25884U, 45U, 4000U), (robo.NameId, robo.Faction, robo.ClassId, robo.Level, robo.MaxHitPoints), "Robo");
            var stat = world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == Robo);
            Assert.AreEqual((4000, 300), (stat.Health, stat.Armor), "Robo's stats");
            Assert.IsFalse(world.SpawnPoolEntries.AsNoTracking().Any(row => row.Creature1Id == Robo), "Robo has no pool");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Robo), "Robo has no package");

            foreach (var (pool, creature, x, y, z) in new (uint, uint, double, double, double)[]
            {
                (Alexander, Alexander, -601.4, 536.51, -256.5), (Pearce, Pearce, -601.8, 537.51, -60.4), (Director, Director, -537.8, 534.11, -152.5)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Map, creature, (byte)1, (byte)1), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount), $"pool {pool}");
                Assert.IsLessThan(0.02, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
            }
        }

        /// <summary>
        /// The client's own texts: the ids are written out here from the client tables (missionconversation,
        /// missionobjective, objectiveconversation), not taken from the data classes.
        /// </summary>
        [TestMethod]
        public void TitlesObjectivesAndTalksUseTheClientsTexts()
        {
            var expected = new (uint Mission, uint Title, (uint Objective, uint Name, uint Body)[] Objectives)[]
            {
                (1332, 10912, new (uint, uint, uint)[] { (1, 11131, 11132) }),
                (1436, 12537, new (uint, uint, uint)[] { (1, 12564, 12565) }),
                (1439, 12574, new (uint, uint, uint)[] { (1, 12579, 12580), (2, 12611, 12612) }),
                (1915, 19930, new (uint, uint, uint)[] { (1, 20065, 20066) }),
                (1420, 12268, new (uint, uint, uint)[] { (1, 12307, 12308), (2, 12334, 12335) }),
                (1319, 10697, new (uint, uint, uint)[] { (3, 12276, 12277) }),
                (1333, 10917, new (uint, uint, uint)[] { (1, 12398, 12399), (2, 12402, 12403), (3, 12405, 12406), (4, 12408, 12409) }),
                (1432, 12487, new (uint, uint, uint)[] { (1, 12502, 12503), (2, 17182, 17183) }),
                (1334, 10922, new (uint, uint, uint)[] { (1, 12619, 12620), (2, 13519, 13520), (3, 14161, 14162) }),
                (1335, 10927, new (uint, uint, uint)[] { (1, 12622, 12623) }),
                (1341, 10957, new (uint, uint, uint)[] { (2, 12439, 12440), (6, 12454, 12455), (7, 12457, 12458), (8, 12459, 12460) }),
                (1515, 13499, new (uint, uint, uint)[] { (1, 13504, 13505), (2, 17179, 17180) }),
                (1524, 13596, new (uint, uint, uint)[] { (1, 13626, 13627) }),
                (1337, 10937, new (uint, uint, uint)[] { (1, 13674, 13675) }),
                (1517, 13531, new (uint, uint, uint)[] { (1, 13541, 13542) }),
                (1530, 13677, new (uint, uint, uint)[] { (1, 13682, 13683) }),
                (1916, 19935, new (uint, uint, uint)[] { (1, 20067, 20068) }),
                (1509, 13469, new (uint, uint, uint)[] { (1, 13706, 13707) }),
                (1510, 13474, new (uint, uint, uint)[] { (1, 13747, 13748) }),
                (1514, 13494, new (uint, uint, uint)[] { (1, 13802, 13803) }),
                (1342, 10962, new (uint, uint, uint)[] { (1, 13830, 13831), (4, 13889, 13890) }),
                (1338, 10942, new (uint, uint, uint)[] { (1, 13892, 13893) }),
                (1508, 13464, new (uint, uint, uint)[] { (1, 13957, 13958) }),
                (1344, 10972, new (uint, uint, uint)[] { (1, 13884, 13885) }),
                (1507, 13459, new (uint, uint, uint)[] { (1, 14121, 14122), (2, 14123, 14124), (3, 14125, 14126) }),
                (1345, 10977, new (uint, uint, uint)[] { (1, 13959, 13960), (2, 16236, 16237) }),
                (1546, 13995, new (uint, uint, uint)[] { (1, 14016, 14017) }),
                (1930, 20111, new (uint, uint, uint)[] { (1, 20118, 20119) }),
                // Server-only 1477.2 (arrival) and 1340.3 (patrol tally) reuse their visible objective's texts.
                (1477, 13156, new (uint, uint, uint)[] { (1, 13161, 13162), (2, 13161, 13162) }),
                (1506, 13442, new (uint, uint, uint)[] { (1, 13447, 13448), (2, 13449, 13450), (3, 13451, 13452),
                    (4, 13453, 13454), (5, 13455, 13456), (6, 13457, 13458) }),
                (1340, 10952, new (uint, uint, uint)[] { (1, 12995, 12996), (2, 12997, 12998), (3, 12997, 12998) }),
                (1441, 12606, new (uint, uint, uint)[] { (1, 13817, 13818) }),
                (1435, 12515, new (uint, uint, uint)[] { (1, 12520, 12521), (2, 12522, 12523), (3, 12524, 12525), (4, 12526, 12527),
                    (5, 12528, 12529), (6, 12530, 12531) }),
                (1933, 20177, new (uint, uint, uint)[] { (1, 20182, 20183), (2, 20184, 20185), (3, 20186, 20187), (4, 20188, 20189),
                    (5, 20190, 20191) }),
                (1932, 20132, new (uint, uint, uint)[] { (1, 20137, 20138) }),
                (1343, 10967, new (uint, uint, uint)[] { (1, 13336, 13337) }),
                (1917, 19940, new (uint, uint, uint)[] { (1, 20069, 20070) }),
                (1931, 20120, new (uint, uint, uint)[] { (1, 20128, 20129), (2, 20130, 20131) }),
                (1935, 20211, new (uint, uint, uint)[] { (2, 20218, 20219) }),
                (1938, 20230, new (uint, uint, uint)[] { (1, 20236, 20237) }),
                (1934, 20192, new (uint, uint, uint)[] { (1, 20197, 20198), (2, 20201, 20202), (3, 20203, 20204), (4, 20205, 20206),
                    (5, 20207, 20208), (6, 20209, 20210) }),
                (1903, 19624, new (uint, uint, uint)[] { (1, 21139, 21140), (2, 21137, 21138), (3, 21142, 21143) }),
                (1511, 13479, new (uint, uint, uint)[] { (1, 14048, 14049), (2, 14050, 14051), (3, 14052, 14053), (4, 14054, 14055),
                    (5, 14048, 14049), (6, 14050, 14051), (7, 14052, 14053), (8, 14054, 14055) }),
                (1512, 13484, new (uint, uint, uint)[] { (1, 14130, 14131) }),
                (1513, 13489, new (uint, uint, uint)[] { (1, 14138, 14139), (2, 14140, 14141), (3, 14142, 14143), (4, 14144, 14145),
                    (5, 14138, 14139), (6, 14140, 14141), (7, 14142, 14143), (8, 14144, 14145) }),
                (1790, 17891, new (uint, uint, uint)[] { (1, 20949, 20950), (2, 20951, 20952), (3, 20953, 20954), (4, 20955, 20956),
                    (5, 20963, 20964), (6, 20965, 20966), (7, 20967, 20968), (8, 20969, 20970),
                    (9, 20971, 20972), (10, 20982, 20983), (11, 20984, 20985), (12, 20986, 20987),
                    (13, 20988, 20989), (14, 20990, 20991), (15, 20992, 20993) }),
                (1822, 18504, new (uint, uint, uint)[] { (2, 18512, 18513), (3, 21014, 21015), (4, 21016, 21017), (5, 21019, 21020),
                    (6, 21021, 21022), (7, 21023, 21024), (8, 21025, 21026), (9, 21027, 21028),
                    (10, 21029, 21030), (11, 21031, 21032), (12, 21033, 21034), (13, 21035, 21036),
                    (14, 21038, 21039), (15, 21040, 21041), (16, 21042, 21043), (17, 21044, 21045),
                    (18, 21016, 21017) }),
                (1823, 18518, new (uint, uint, uint)[] { (1, 21129, 21130) }),
                (1987, 20995, new (uint, uint, uint)[] { (1, 21000, 21001), (2, 21002, 21003), (4, 21006, 21007), (5, 21008, 21009),
                    (6, 21010, 21011), (7, 21012, 21013), (8, 21124, 21125), (9, 21006, 21007),
                    (10, 21008, 21009) }),
                (1350, 11008, new (uint, uint, uint)[] { (3, 11097, 11098), (4, 11100, 11101), (5, 11164, 11165), (6, 11166, 11167),
                    (7, 11168, 11169), (8, 11171, 11172) }),
                (1365, 11250, new (uint, uint, uint)[] { (1, 11685, 11686), (2, 11687, 11688), (3, 11690, 11691), (4, 11697, 11698),
                    (5, 11700, 11701), (6, 20390, 20391) }),
                (1364, 11231, new (uint, uint, uint)[] { (1, 11349, 11350), (2, 11351, 11352), (4, 11248, 11249), (5, 11236, 11237),
                    (6, 11238, 11239), (7, 11240, 11241), (8, 11243, 11244), (9, 11836, 11837),
                    (10, 12238, 12239), (11, 11248, 11249) }),
                (1362, 11193, new (uint, uint, uint)[] { (1, 11269, 11270), (4, 11210, 11211), (5, 11198, 11199), (6, 20401, 20402),
                    (7, 20403, 20404), (8, 20405, 20406) }),
                (1363, 11212, new (uint, uint, uint)[] { (1, 11783, 11784), (2, 11773, 11774), (3, 11775, 11776), (4, 11777, 11778),
                    (5, 11779, 11780), (7, 11785, 11786), (8, 20175, 20176), (9, 20238, 20239),
                    (10, 20241, 20242), (11, 20243, 20244), (12, 20245, 20246), (13, 20247, 20248),
                    (14, 20335, 20336), (15, 20393, 20394), (16, 20395, 20396), (17, 20397, 20398),
                    (18, 20399, 20400), (19, 20175, 20176) }),
                (1943, 20354, new (uint, uint, uint)[] { (1, 20375, 20376), (2, 20378, 20379), (3, 20381, 20382), (4, 20384, 20385),
                    (5, 20387, 20388) }),
                (1946, 20411, new (uint, uint, uint)[] { (1, 20416, 20417), (2, 20418, 20419), (3, 20420, 20421), (4, 20422, 20423),
                    (5, 20424, 20425), (6, 21158, 21159), (7, 21160, 21161) }),
                (1948, 20438, new (uint, uint, uint)[] { (2, 20443, 20444), (3, 20446, 20447) }),
                (1950, 20455, new (uint, uint, uint)[] { (1, 20460, 20461), (2, 21145, 21146) })
            };
            using var harness = WildernessRuntimeTestHarness.Create();
            CollectionAssert.AreEquivalent(MissionIds, expected.Select(row => row.Mission).ToArray());
            foreach (var (mission, title, objectives) in expected)
            {
                Assert.AreEqual(title, harness.World.MissionContentDefinitionEntries.AsNoTracking()
                    .Single(entry => entry.MissionId == mission && entry.ContentRevision == Revision).ClientNameTextId, $"{mission} title");
                var actual = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking()
                    .Where(entry => entry.MissionId == mission && entry.ContentRevision == Revision).ToArray();
                CollectionAssert.AreEquivalent(objectives.Select(row => row.Objective).ToArray(), actual.Select(row => row.ObjectiveId).ToArray(), $"{mission} objectives");
                foreach (var (objective, name, body) in objectives)
                {
                    var row = actual.Single(entry => entry.ObjectiveId == objective);
                    // Native counter text slots are independent of the runtime progress keys.
                    var counter = (mission, objective) switch
                    {
                        (1344, 1) => 13886U,
                        (1441, 1) => 13819U,
                        (1512, 1) => 14132U,
                        (1822, 2) => 18517U,
                        (1822, 4) => 21018U,
                        (1823, 1) => 21131U,
                        (1350, 4) => 11684U,
                        (1350, 5) => 20374U,
                        (1350, 7) => 11170U,
                        (1364, 2) => 11834U,
                        (1364, 5) => 11839U,
                        (1364, 7) => 11242U,
                        (1362, 1) => 12096U,
                        (1362, 5) => 12098U,
                        (1363, 1) => 11792U,
                        (1363, 2) => 11789U,
                        (1363, 3) => 11787U,
                        (1363, 4) => 11790U,
                        (1363, 5) => 11788U,
                        _ => (uint?)null
                    };
                    Assert.AreEqual((name, body, counter), (row.ClientNameTextId, row.ClientBodyTextId, row.ClientCounter0TextId), $"{mission}.{objective}");
                    Assert.AreEqual((mission, objective) switch
                    {
                        (1363, 1) => 11791U,
                        _ => (uint?)null
                    }, row.ClientCounter1TextId, $"{mission}.{objective} counter1");
                    Assert.AreEqual((mission, objective) switch
                    {
                        (1363, 1) => 11793U,
                        _ => (uint?)null
                    }, row.ClientCounter2TextId, $"{mission}.{objective} counter2");
                }
            }

            // The talks at the client's packages, variant 1: 1332,1 Perry 1364; 1439,2 Stanzler 1706; 1319,3 Alexander 1357; 1333,1-4
            // the computers 1688, 1690, 1689, 1691; 1420,1 The Director 1346, 1420,2 Heard 1375; 1432,1 The Director 1346, 1432,2 Pearce 1349.
            // Set 3: 1334,1 Cottman 1371, 1334,2 Pearce 1349, 1334,3 Perry 1364; 1335,1 Cottman's choice (two ways); 1341,2 Perry's
            // choice (three ways), 1341,6 Perry in variants 342 and 343, 1341,7 Perry; 1515,1 The Director 1346, 1515,2 Crawford 1350.
            // Set 4: 1337,1 Crawford 1350; 1517,1 Perry 1364 in variants 1, 342 and 343; 1524,1 Monlo 1703; 1530,1 Earhardt 1344.
            // Set 5: 1342,1 The Director 1346, 1342,4 Ackroyd 1355. Set 6: 1345,1 Perry's choice (two ways, in variants 1 and 342) and plain talk in variant 373, 1345,2 Perry in variants 342 and 373.
            var talks = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.Conversation)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId, entry.NpcPackageId, entry.PlayerFlagId))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ThenBy(entry => entry.PlayerFlagId).ToArray();
            CollectionAssert.AreEqual(new (uint, uint, uint?, uint?)[]
            {
                (1319, 3, 1357, 1), (1332, 1, 1364, 1), (1333, 1, 1688, 1), (1333, 2, 1690, 1), (1333, 3, 1689, 1), (1333, 4, 1691, 1),
                (1334, 1, 1371, 1), (1334, 2, 1349, 1), (1334, 3, 1364, 1), (1335, 1, 1371, 1), (1335, 1, 1371, 1), (1337, 1, 1350, 1),
                (1340, 2, 1749, 1),
                (1341, 2, 1364, 1), (1341, 2, 1364, 1), (1341, 2, 1364, 1), (1341, 6, 1364, 342), (1341, 6, 1364, 343), (1341, 7, 1364, 1),
                (1342, 1, 1346, 1), (1342, 4, 1355, 1),
                (1345, 1, 1364, 1), (1345, 1, 1364, 1), (1345, 1, 1364, 342), (1345, 1, 1364, 342), (1345, 1, 1364, 373), (1345, 2, 1364, 342), (1345, 2, 1364, 373),
                (1420, 1, 1346, 1), (1420, 2, 1375, 1), (1432, 1, 1346, 1), (1432, 2, 1349, 1), (1439, 2, 1706, 1),
                (1515, 1, 1346, 1), (1515, 2, 1350, 1), (1517, 1, 1364, 1), (1517, 1, 1364, 342), (1517, 1, 1364, 343),
                (1524, 1, 1703, 1), (1530, 1, 1344, 1),
                (1903, 1, 2304, 1), (1903, 3, 2530, 1), (1790, 9, 2529, 1), (1790, 13, 2532, 1),
                (1822, 13, 2531, 1), (1350, 3, 1547, 1), (1365, 2, 1547, 1), (1365, 4, 1547, 1),
                (1365, 4, 1547, 880), (1365, 6, 1547, 1), (1364, 4, 1552, 1), (1364, 4, 1552, 881),
                (1364, 6, 1552, 1), (1364, 8, 1552, 1), (1364, 9, 1552, 1), (1364, 10, 1552, 1),
                (1943, 1, 2464, 1), (1943, 2, 2465, 1), (1943, 3, 2466, 1), (1943, 4, 2467, 1),
                (1943, 5, 2468, 1), (1948, 2, 2472, 1), (1950, 1, 2469, 1), (1950, 2, 2549, 1)
            }.OrderBy(row => row.Item1).ThenBy(row => row.Item2).ThenBy(row => row.Item4).ToArray(), talks);

            // 1436 six stingers (class 25912), 1439 the egg sac (25913), 1915 Mustang Sally, a one-off (no target: the client has no counter);
            // 1333's four computers fail on Double Agent's signal (scenario 9, step 1); 1916's Trent searched (scenario 1); set 5's
            // hunts: 3 Juggernaut CPUs (26418), 12 Amoeboid Pseudopods (26419), 15 Intact Linker Brainstems (26421).
            var acquired = (byte)MissionProgressEventKind.ItemAcquired;
            var killed = (byte)MissionProgressEventKind.CreatureKilled;
            var progress = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.ProgressEvent).AsEnumerable()
                .Select(entry => (entry.MissionId, entry.ObjectiveId, entry.EventKind, entry.SubjectId, entry.TargetValue))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ToArray();
            var scenario = (byte)MissionProgressEventKind.ScenarioEvent;
            // Set 6: 20 Thraxus Machina Control Chips (26440); any 20 of the 24 chambers (scenario events 1-24); the three
            // researchers' samples (scenario 1, steps 1-3); the Super Soldier, a one-off.
            CollectionAssert.AreEqual(new (uint, uint, byte?, uint?, uint?)[]
            {
                (1333, 1, scenario, 1, null), (1333, 2, scenario, 1, null), (1333, 3, scenario, 1, null), (1333, 4, scenario, 1, null),
                (1338, 1, acquired, 26440, 20),
                (1340, 3, scenario, 1, 3), (1340, 3, scenario, 2, 3), (1340, 3, scenario, 3, 3)
            }.Concat(Enumerable.Range(1, 24).Select(chamber => (1344U, 1U, (byte?)scenario, (uint?)chamber, (uint?)20)))
            .Concat(new (uint, uint, byte?, uint?, uint?)[]
            {
                (1436, 1, acquired, 25912, 6), (1439, 1, acquired, 25913, 1), (1477, 1, scenario, 1, null),
                (1506, 1, scenario, 1, null), (1506, 2, scenario, 2, null), (1506, 3, scenario, 3, null),
                (1506, 4, scenario, 4, null), (1506, 5, scenario, 5, null), (1506, 6, scenario, 6, null),
                (1507, 1, scenario, 1, null), (1507, 2, scenario, 2, null), (1507, 3, scenario, 3, null),
                (1508, 1, killed, SuperSoldier, null),
                (1509, 1, acquired, 26418, 3), (1510, 1, acquired, 26419, 12), (1514, 1, acquired, 26421, 15),
                (1546, 1, acquired, 26460, 10), (1915, 1, killed, MustangSally, null),
                (1916, 1, scenario, 1, null), (1930, 1, acquired, 29092, 1),
                (1343, 1, acquired, 26391, 1), (1435, 1, scenario, 1, null), (1435, 2, scenario, 2, null),
                (1435, 3, scenario, 3, null), (1435, 4, scenario, 4, null), (1435, 5, scenario, 5, null),
                (1435, 6, scenario, 6, null), (1441, 1, killed, 810033, 20), (1441, 1, killed, 810034, 20),
                (1932, 1, acquired, 29094, 5), (1933, 1, scenario, 1, null), (1933, 2, scenario, 2, null),
                (1933, 3, scenario, 3, null), (1933, 4, scenario, 4, null), (1933, 5, scenario, 5, null),
                (1917, 1, acquired, 29086, 1), (1931, 1, killed, 810045, null), (1931, 2, killed, 810046, null),
                (1934, 1, scenario, 1, null), (1934, 2, scenario, 2, null), (1934, 3, scenario, 3, null),
                (1934, 4, scenario, 4, null), (1934, 5, scenario, 5, null), (1934, 6, scenario, 6, null),
                (1935, 2, acquired, 29099, 12), (1938, 1, acquired, 29106, 1), (1511, 5, scenario, 1, 3),
                (1511, 5, scenario, 2, 3), (1511, 5, scenario, 3, 3), (1511, 6, scenario, 1, 3),
                (1511, 6, scenario, 2, 3), (1511, 6, scenario, 3, 3), (1511, 7, scenario, 1, 3),
                (1511, 7, scenario, 2, 3), (1511, 7, scenario, 3, 3), (1511, 8, scenario, 1, 3),
                (1511, 8, scenario, 2, 3), (1511, 8, scenario, 3, 3), (1512, 1, scenario, 1, 8),
                (1512, 1, scenario, 2, 8), (1512, 1, scenario, 3, 8), (1512, 1, scenario, 4, 8),
                (1512, 1, scenario, 5, 8), (1512, 1, scenario, 6, 8), (1512, 1, scenario, 7, 8),
                (1512, 1, scenario, 8, 8), (1513, 5, scenario, 1, 3), (1513, 5, scenario, 2, 3),
                (1513, 5, scenario, 3, 3), (1513, 6, scenario, 1, 3), (1513, 6, scenario, 2, 3),
                (1513, 6, scenario, 3, 3), (1513, 7, scenario, 1, 3), (1513, 7, scenario, 2, 3),
                (1513, 7, scenario, 3, 3), (1513, 8, scenario, 1, 3), (1513, 8, scenario, 2, 3),
                (1513, 8, scenario, 3, 3), (1790, 1, scenario, 1, null), (1790, 2, scenario, 2, null),
                (1790, 3, scenario, 3, null), (1790, 4, scenario, 4, null), (1790, 5, scenario, 5, null),
                (1790, 6, scenario, 6, null), (1790, 7, scenario, 7, null), (1790, 8, scenario, 8, null),
                (1790, 10, scenario, 10, null), (1790, 11, scenario, 11, null), (1790, 12, scenario, 12, null),
                (1790, 14, scenario, 14, null), (1790, 15, scenario, 15, null), (1822, 2, scenario, 1, 3),
                (1822, 2, scenario, 2, 3), (1822, 2, scenario, 3, 3), (1822, 5, (byte)MissionProgressEventKind.SpawnPoolCleared, 592335, null),
                (1822, 6, (byte)MissionProgressEventKind.SpawnPoolCleared, 592336, null), (1822, 7, (byte)MissionProgressEventKind.SpawnPoolCleared, 592334, null), (1822, 8, (byte)MissionProgressEventKind.SpawnPoolCleared, 592337, null),
                (1822, 11, scenario, 1, null), (1822, 12, scenario, 2, null), (1822, 15, scenario, 3, null),
                (1822, 17, scenario, 4, null), (1987, 2, scenario, 1, null), (1987, 7, scenario, 2, null),
                (1987, 8, (byte)MissionProgressEventKind.PlayerDetected, 810057, null), (1987, 9, scenario, 1, 3), (1987, 9, scenario, 2, 3),
                (1987, 9, scenario, 3, 3), (1987, 10, scenario, 1, 2), (1987, 10, scenario, 2, 2),
                (1987, 1, scenario, 3, null), (1350, 5, scenario, 1, 1), (1350, 6, scenario, 2, null),
                (1350, 7, scenario, 1, 3), (1350, 7, scenario, 2, 3), (1350, 7, scenario, 3, 3),
                (1350, 8, scenario, 3, null), (1350, 4, scenario, 1, 1), (1365, 5, acquired, 25659, 3),
                (1364, 2, scenario, 1, 1), (1364, 5, scenario, 1, 1), (1364, 7, acquired, 25676, 1),
                (1362, 1, killed, 810071, 6), (1362, 4, scenario, 4, null), (1362, 5, scenario, 1, 1),
                (1362, 6, scenario, 1, null), (1362, 7, scenario, 2, null), (1362, 8, scenario, 3, null),
                (1363, 2, scenario, 1, 1), (1363, 3, scenario, 1, 1), (1363, 4, scenario, 1, 1),
                (1363, 5, scenario, 1, 1), (1363, 1, scenario, 1, 2), (1363, 1, scenario, 2, 2),
                (1363, 9, scenario, 1, null), (1363, 10, scenario, 1, null), (1363, 11, scenario, 1, null),
                (1363, 12, scenario, 1, null), (1363, 13, scenario, 1, null), (1363, 15, scenario, 1, null),
                (1363, 16, scenario, 1, null), (1363, 17, scenario, 1, null), (1363, 18, scenario, 1, null),
                (1363, 19, scenario, 1, null), (1946, 1, scenario, 1, null), (1946, 2, scenario, 2, null),
                (1946, 3, scenario, 3, null), (1946, 4, scenario, 4, null), (1946, 5, scenario, 5, null),
                (1946, 6, scenario, 6, null), (1946, 7, scenario, 7, null), (1948, 3, scenario, 1, null)
            }).Concat(Enumerable.Range(1, 158).Select(piece => (1823U, 1U, (byte?)scenario, (uint?)piece, (uint?)100)))
                .OrderBy(row => row.Item1).ThenBy(row => row.Item2).ToArray(), progress);
        }

        /// <summary>
        /// The order: 1332, 1436 and 1915 none (1436's removed by the 2008-02-26 patch); 1439 after 1436. 1420 and 1319 none (1319's
        /// "(Robocrusty?)" on TaRapedia is a question); 1333 after 1319, 1432 after 1333, 1334 after 1432, 1515 after 1334 (TaRapedia).
        /// Set 4: 1524 after 1515 and from level 43 (research group 2), 1337 after 1524, 1517 and 1530 after 1337; 1916 none.
        /// 1335 and 1341 have scene requirements instead (pinned in TheSetThreeScenesHaveTheirChoicesAndRequirements).
        /// </summary>
        [TestMethod]
        public void TheChainFollowsTheClientsTexts()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var prerequisites = harness.World.MissionPrerequisiteEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.Kind, entry.RequiredMissionId, entry.RequiredMissionState))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.RequiredMissionId ?? 0).ToArray();
            CollectionAssert.AreEqual(new (uint, MissionPrerequisiteKind, uint?, byte?)[]
            {
                (1333, MissionPrerequisiteKind.MissionCompleted, 1319, (byte)MissionState.Completed),
                (1334, MissionPrerequisiteKind.MissionCompleted, 1432, (byte)MissionState.Completed),
                (1337, MissionPrerequisiteKind.MissionCompleted, 1524, (byte)MissionState.Completed),
                (1338, MissionPrerequisiteKind.MissionCompleted, 1342, (byte)MissionState.Completed),
                (1342, MissionPrerequisiteKind.MissionCompleted, 1509, (byte)MissionState.Completed),
                (1342, MissionPrerequisiteKind.MissionCompleted, 1510, (byte)MissionState.Completed),
                (1342, MissionPrerequisiteKind.MissionCompleted, 1514, (byte)MissionState.Completed),
                (1344, MissionPrerequisiteKind.MissionCompleted, 1342, (byte)MissionState.Completed),
                (1345, MissionPrerequisiteKind.MissionCompleted, 1507, (byte)MissionState.Completed),
                (1345, MissionPrerequisiteKind.MissionCompleted, 1508, (byte)MissionState.Completed),
                (1432, MissionPrerequisiteKind.MissionCompleted, 1333, (byte)MissionState.Completed),
                (1439, MissionPrerequisiteKind.MissionCompleted, 1436, (byte)MissionState.Completed),
                (1507, MissionPrerequisiteKind.MissionCompleted, 1344, (byte)MissionState.Completed),
                (1508, MissionPrerequisiteKind.MissionCompleted, 1338, (byte)MissionState.Completed),
                (1509, MissionPrerequisiteKind.MissionCompleted, 1530, (byte)MissionState.Completed),
                (1510, MissionPrerequisiteKind.MissionCompleted, 1530, (byte)MissionState.Completed),
                (1514, MissionPrerequisiteKind.MissionCompleted, 1530, (byte)MissionState.Completed),
                (1515, MissionPrerequisiteKind.MissionCompleted, 1334, (byte)MissionState.Completed),
                (1517, MissionPrerequisiteKind.MissionCompleted, 1337, (byte)MissionState.Completed),
                (1524, MissionPrerequisiteKind.PlayerLevelAtLeast, null, null),
                (1524, MissionPrerequisiteKind.MissionCompleted, 1515, (byte)MissionState.Completed),
                (1530, MissionPrerequisiteKind.MissionCompleted, 1337, (byte)MissionState.Completed),
                (1931, MissionPrerequisiteKind.MissionCompleted, 1917, (byte)MissionState.Completed),
                (1511, MissionPrerequisiteKind.MissionCompleted, 1934, (byte)MissionState.Completed),
                (1512, MissionPrerequisiteKind.MissionCompleted, 1511, (byte)MissionState.Completed),
                (1513, MissionPrerequisiteKind.MissionCompleted, 1511, (byte)MissionState.Completed),
                (1790, MissionPrerequisiteKind.MissionCompleted, 1903, (byte)MissionState.Completed),
                (1822, MissionPrerequisiteKind.MissionCompleted, 1903, (byte)MissionState.Completed),
                (1823, MissionPrerequisiteKind.MissionCompleted, 1903, (byte)MissionState.Completed),
                (1987, MissionPrerequisiteKind.MissionCompleted, 1790, (byte)MissionState.Completed),
                (1365, MissionPrerequisiteKind.MissionCompleted, 1350, (byte)MissionState.Completed),
                (1943, MissionPrerequisiteKind.MissionCompleted, 1342, (byte)MissionState.Completed),
                (1946, MissionPrerequisiteKind.MissionCompleted, 1342, (byte)MissionState.Completed),
                (1948, MissionPrerequisiteKind.MissionCompleted, 1342, (byte)MissionState.Completed),
                (1950, MissionPrerequisiteKind.MissionCompleted, 1948, (byte)MissionState.Completed)
            }.OrderBy(row => row.Item1).ThenBy(row => row.Item3 ?? 0).ToArray(), prerequisites);
            Assert.AreEqual(43U, harness.World.MissionPrerequisiteEntries.AsNoTracking()
                .Single(entry => entry.ContentRevision == Revision && entry.Kind == MissionPrerequisiteKind.PlayerLevelAtLeast).RequiredLevel, "1524 from level 43");
            Assert.IsFalse(harness.World.Set<MissionRepeatPolicyEntry>().AsNoTracking().Any(entry => entry.ContentRevision == Revision));
        }

        /// <summary>The missions' sources and how far each is trusted: the client 1.0, the fan sources 0.5, the reconstruction 0.3.</summary>
        [TestMethod]
        public void TheSourcesAreTrustedAsFarAsTheyGo()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var evidence = harness.World.MissionEvidenceEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).ToArray();
            // Keep the later notes for Fix A, Fix B, the chambers, the Garrison patrol and the Warhead launcher.
            foreach (var mission in MissionIds)
                CollectionAssert.AreEqual(new[]
                    {
                        (MissionEvidenceSourceKind.Client, 1.0), (MissionEvidenceSourceKind.Documentation, 0.5), (MissionEvidenceSourceKind.Reconstruction, 0.3)
                    }.Concat(mission is 1334 or 1335 or 1344 or 1364 or 1420 or 1511 or 1514 or 1903 or 1933 ? new[] { (MissionEvidenceSourceKind.Reconstruction, 0.3) } : []).ToArray(),
                    evidence.Where(entry => entry.MissionId == mission).OrderBy(entry => entry.EvidenceId)
                        .Select(entry => (entry.SourceKind, entry.Confidence)).ToArray(), $"{mission} evidence");
        }

        /// <summary>The rewards: XP and credits of TaRapedia (ESTIMATE where it gives none), the four items (or stacks) to choose one of.</summary>
        [TestMethod]
        public void TheRewardsAreTaRapediasWithOneItemToChoose()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            foreach (var (mission, experience, credits, items) in new (uint, uint, uint, (uint, uint)[])[]
            {
                // Class IX Advanced Med Pack 45068, Concussion Grenade 111020, Fragmentation Grenade 45448, Armor Charger 118900.
                (1332, 55000, 4400, new (uint, uint)[] { (45068, 2), (45448, 4), (111020, 4), (118900, 2) }),
                // The lowest template of TaRapedia's kind in the band (ESTIMATE version).
                (1436, 100000, 6600, new (uint, uint)[] { (21719, 1), (29267, 1), (33858, 1), (36957, 1) }),
                (1439, 110000, 6600, new (uint, uint)[] { (19435, 1), (24235, 1), (33362, 1), (39489, 1) }),
                (1915, 110000, 8800, new (uint, uint)[] { (19951, 1), (24752, 1), (33878, 1), (40005, 1) }),
                // Electric Net Gun 12131, Laser Pistol 11923, Endothermic Polarity Gun 12137, Chaingun 12017.
                (1420, 110000, 8800, new (uint, uint)[] { (11923, 1), (12017, 1), (12131, 1), (12137, 1) }),
                (1319, 110000, 6600, new (uint, uint)[] { (19435, 1), (24235, 1), (33362, 1), (39489, 1) }),
                // Pulse RPG Launcher 1134 (CMN 45-49), Electric Net Gun 12131, Electric Polarity Gun 12141, Electric Injector Gun 12149.
                (1333, 110000, 6500, new (uint, uint)[] { (1134, 1), (12131, 1), (12141, 1), (12149, 1) }),
                // Class VIII Standard Med Pack 45064 x3, Advanced Med Pack 45065 x2, EMP Grenade 111029 x3, Incendiary Grenade 111039 x3.
                (1432, 55000, 1980, new (uint, uint)[] { (45064, 3), (45065, 2), (111029, 3), (111039, 3) }),
                // Stealth V03 Helmet 39747, Mech V03 Helmet 33620, Graviton V03 Legs 24623, Bio V03 Legs 19822.
                (1334, 110000, 6600, new (uint, uint)[] { (19822, 1), (24623, 1), (33620, 1), (39747, 1) }),
                // No source: ESTIMATE, no items.
                (1335, 55000, 1980, new (uint, uint)[0]),
                // XP ESTIMATE. Cryogenic Shotgun 11973, Grenade Launcher 11993, Cryogenic Leech Gun 12059, Incendiary Net Gun 12125.
                (1341, 110000, 6600, new (uint, uint)[] { (11973, 1), (11993, 1), (12059, 1), (12125, 1) }),
                // Class VIII Basic Med Pack 45063 x6, Fragmentation Grenade 45447 x3, Res Trauma Kit 47600, Concussion Grenade 111019 x3.
                (1515, 55000, 1980, new (uint, uint)[] { (45063, 6), (45447, 3), (47600, 1), (111019, 3) }),
                // Set 4. Power 4 U-Field Amplifier 50385, Regen Health 4 Cellular Repair Unit 110809, Regen Armor 4 Shield Regenerator 110811.
                (1524, 110000, 6600, new (uint, uint)[] { (50385, 1), (110809, 1), (110811, 1) }),
                // Bio V03 Gloves 19564, Graviton V03 Helmet 24494, Mech V03 Gloves 33491, Stealth V03 Gloves 39618.
                (1337, 110000, 6600, new (uint, uint)[] { (19564, 1), (24494, 1), (33491, 1), (39618, 1) }),
                // Class VIII Standard Med Pack 45064 x3, Incendiary Grenade 111039 x3, Cryogenic Grenade 111049 x3, EMP Bomb 111233.
                (1517, 55000, 1980, new (uint, uint)[] { (45064, 3), (111039, 3), (111049, 3), (111233, 1) }),
                // Class IX Standard Med Pack 45067 x3, Fragmentation Grenade 45448 x3, Cryogenic Grenade 111050 x3, EMP Bomb 111234.
                (1530, 60000, 2025, new (uint, uint)[] { (45067, 3), (45448, 3), (111050, 3), (111234, 1) }),
                // Incendiary Shotgun 11967, Incendiary Staff 12039, Incendiary Blade 12099, Area Healing Disc 119094.
                (1916, 110000, 6600, new (uint, uint)[] { (11967, 1), (12039, 1), (12099, 1), (119094, 1) }),
                // Set 5. Pulse Rifle 11957, Pulse Grenade Launcher 12013, Incendiary Leech Gun 12057, Cryogenic Net Gun 12129.
                (1509, 120000, 6750, new (uint, uint)[] { (11957, 1), (12013, 1), (12057, 1), (12129, 1) }),
                // Pulse Shotgun 11987, Laser Chaingun 12023, Incendiary Net Gun 12125, Exothermic Polarity Gun 12135.
                (1510, 120000, 6750, new (uint, uint)[] { (11987, 1), (12023, 1), (12125, 1), (12135, 1) }),
                // Sonic Shotgun 11977, Virulent Disperser 12077, EMP Torqueshell Rifle 12117, Direct Repair Tool 18288.
                (1514, 130000, 6900, new (uint, uint)[] { (11977, 1), (12077, 1), (12117, 1), (18288, 1) }),
                // Class IX Advanced Med Pack 45068 x2, EMP Grenade 111030 x4, Incendiary Grenade 111040 x4, Adrenaline Booster 118816 x2.
                (1342, 65000, 4600, new (uint, uint)[] { (45068, 2), (111030, 4), (111040, 4), (118816, 2) }),
                // Set 6. Bio V03 Helmet 19693, Graviton V03 Gloves 24364, Mech V03 Legs 33749, Stealth V03 Legs 39876.
                (1338, 130000, 6900, new (uint, uint)[] { (19693, 1), (24364, 1), (33749, 1), (39876, 1) }),
                // Pulse Pistol 11933, Cryogenic Staff 12041, Virulent Leech Gun 12063, Laser Rocket Launcher 12087.
                (1508, 140000, 6900, new (uint, uint)[] { (11933, 1), (12041, 1), (12063, 1), (12087, 1) }),
                // Sonic Pistol 11917, Incendiary Grenade Launcher 11997, Electric Staff 12045, Incendiary Shotgun 122801.
                (1344, 130000, 6900, new (uint, uint)[] { (11917, 1), (11997, 1), (12045, 1), (122801, 1) }),
                // Electric Pistol 11927, Sonic Grenade Launcher 12007, Kinetic Staff 12035, Pulse Rocket Launcher 12093.
                (1507, 130000, 6900, new (uint, uint)[] { (11927, 1), (12007, 1), (12035, 1), (12093, 1) }),
                // Kinetic Pistol 11913, Virulent Staff 12051, Kinetic Leech Gun 12053, Sonic Rocket Launcher 12083.
                (1345, 130000, 6900, new (uint, uint)[] { (11913, 1), (12051, 1), (12053, 1), (12083, 1) }),
                // Set 7 rewards use the Abyss level band (ESTIMATE).
                (1546, 110000, 6600, new (uint, uint)[] { (19435, 1), (24235, 1), (33362, 1), (39489, 1) }),
                (1930, 55000, 4400, new (uint, uint)[] { (45068, 1), (45448, 1), (111020, 1), (118900, 1) }),
                (1477, 120000, 6750, new (uint, uint)[] { (11987, 1), (12023, 1), (12125, 1), (12135, 1) }),
                (1506, 110000, 6600, new (uint, uint)[] { (19822, 1), (24623, 1), (33620, 1), (39747, 1) }),
                (1340, 130000, 6900, new (uint, uint)[] { (19693, 1), (24364, 1), (33749, 1), (39876, 1) }),
                (1441, 110000, 6600, new (uint, uint)[] { (11917, 1), (11997, 1), (12045, 1), (122801, 1) }),
                (1435, 110000, 6600, new (uint, uint)[] { (19822, 1), (24623, 1), (33620, 1), (39747, 1) }),
                (1933, 110000, 6600, new (uint, uint)[] { (11917, 1), (11997, 1), (12045, 1), (122801, 1) }),
                (1932, 110000, 6600, new (uint, uint)[] { (19435, 1), (24235, 1), (33362, 1), (39489, 1) }),
                (1343, 120000, 6900, new (uint, uint)[] { (11957, 1), (12013, 1), (12057, 1), (12129, 1) }),
                (1917, 120000, 6900, new (uint, uint)[] { (11933, 1), (12041, 1), (12063, 1), (12087, 1) }),
                (1931, 130000, 6900, new (uint, uint)[] { (11927, 1), (12007, 1), (12035, 1), (12093, 1) }),
                (1935, 120000, 6900, new (uint, uint)[] { (19693, 1), (24364, 1), (33749, 1), (39876, 1) }),
                (1938, 120000, 6900, new (uint, uint)[] { (19693, 1), (24364, 1), (33749, 1), (39876, 1) }),
                (1934, 120000, 6900, new (uint, uint)[] { (11913, 1), (12051, 1), (12053, 1), (12083, 1) }),
                (1903, 110000, 5000, new (uint, uint)[] { (26809, 1), (26810, 1), (26864, 1), (26931, 1) }),
                (1511, 130000, 6900, new (uint, uint)[] { (48061, 1), (48161, 1), (50532, 1), (50563, 1) }),
                (1512, 120000, 6900, new (uint, uint)[] { (26809, 1), (26810, 1), (26864, 1), (26931, 1) }),
                (1513, 130000, 6900, new (uint, uint)[] { (26578, 1), (46103, 1), (46135, 1), (46167, 1) }),
                (1790, 140000, 12500, new (uint, uint)[] { (48061, 1), (48161, 1), (50532, 1), (50563, 1) }),
                (1822, 140000, 10000, new (uint, uint)[] { (48061, 1), (48161, 1), (50532, 1), (50563, 1) }),
                (1823, 130000, 10000, new (uint, uint)[] { (26578, 1), (46103, 1), (46135, 1), (46167, 1) }),
                (1987, 140000, 12500, new (uint, uint)[] { (26809, 1), (26810, 1), (26864, 1), (26931, 1) }),
                (1350, 110000, 8800, new (uint, uint)[] { (11690, 1), (31281, 1), (32846, 1), (46190, 1) }),
                (1365, 110000, 8800, new (uint, uint)[] { (11932, 1), (15355, 1), (48689, 1), (49625, 1) }),
                (1364, 110000, 8800, new (uint, uint)[] { (1117, 1), (14635, 1), (15176, 1), (48117, 1) }),
                (1362, 110000, 8800, new (uint, uint)[] { (12090, 1), (14842, 1), (48309, 1), (48405, 1) }),
                (1363, 110000, 8800, new (uint, uint)[] { (22167, 1), (25784, 1), (33104, 1), (36807, 1) }),
                (1943, 130000, 10000, new (uint, uint)[] { (46378, 1), (46418, 1), (46458, 1), (46498, 1) }),
                (1946, 130000, 10000, new (uint, uint)[] { (46362, 1), (46402, 1), (46442, 1), (46482, 1) }),
                (1948, 140000, 12500, new (uint, uint)[] { (46386, 1), (46426, 1), (46466, 1), (46506, 1) }),
                (1950, 140000, 12500, new (uint, uint)[] { (46394, 1), (46434, 1), (46474, 1), (46514, 1) })
            })
            {
                var reward = harness.World.Set<MissionRewardDefinitionEntry>().AsNoTracking()
                    .Single(entry => entry.MissionId == mission && entry.ContentRevision == Revision);
                Assert.AreEqual((experience, credits, (byte)(items.Length > 0 ? 1 : 0)), (reward.Experience, reward.Credits, reward.SelectionCount), $"{mission}");
                CollectionAssert.AreEqual(items, harness.World.MissionRewardItemEntries.AsNoTracking()
                    .Where(entry => entry.MissionId == mission && entry.ContentRevision == Revision).AsEnumerable()
                    .Select(entry => (entry.ItemTemplateId, entry.Quantity)).OrderBy(entry => entry.ItemTemplateId).ToArray(), $"{mission} items");
            }
        }

        /// <summary>Every visible objective has an Abyss marker. The six temperature gauges have client name 239.</summary>
        [TestMethod]
        public void EveryObjectiveHasAMarkerOnItsMap()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var indicators = harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).ToArray();
            Assert.HasCount(Indicators, indicators);
            var catalog = new MissionContentCatalog(harness, new Dictionary<uint, Mission>(), null);
            catalog.Load();
            CollectionAssert.AreEquivalent(new uint[] { 256, 257, 258, 259 },
                indicators.Where(r => r.MissionId == 1511 && r.IndicatorId < MissionIndicator.UnnamedFrom).Select(r => r.IndicatorId).ToArray());
            foreach (var row in indicators)
            {
                Assert.AreEqual(ExpectedMap(row.MissionId, row.ObjectiveId), MissionMarkerProjection.ResolveMap(catalog, row.MissionId, row.ObjectiveId,
                    new MissionIndicator { IndicatorId = row.IndicatorId }), $"mission {row.MissionId} objective {row.ObjectiveId}: marker map");
                if (row.MissionId == 1506)
                    Assert.AreEqual(239U, row.IndicatorId, $"temperature gauge {row.ObjectiveId}");
                else if (row.MissionId == 1511 && row.IndicatorId < MissionIndicator.UnnamedFrom)
                    Assert.AreEqual(255U + row.ObjectiveId, row.IndicatorId, $"Dybukkar Generator {row.ObjectiveId}");
                else if (row.MissionId == 1343)
                    Assert.AreEqual(233U, row.IndicatorId, "Nyogthu's Lair");
                else
                    Assert.IsGreaterThan(MissionIndicator.UnnamedFrom, row.IndicatorId, $"mission {row.MissionId} objective {row.ObjectiveId}");
            }
            var marked = indicators.Select(row => (row.MissionId, row.ObjectiveId)).ToHashSet();
            var objectives = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId)).ToArray();
            Assert.HasCount(1 + 1 + 2 + 1 + 2 + 1 + 4 + 2 + 3 + 1 + 4 + 2 + 5 + 1 + 1 + 1 + 2 + 8 + 13 + 149, objectives, "the objectives are read");
            var hidden = new[] { (1341U, 8U), (1340U, 3U), (1477U, 2U), (1511U, 5U), (1511U, 6U), (1511U, 7U), (1511U, 8U), (1513U, 5U), (1513U, 6U), (1513U, 7U), (1513U, 8U), (1822U, 18U), (1987U, 9U), (1987U, 10U), (1364U, 11U), (1363U, 19U) };
            CollectionAssert.AreEquivalent(hidden, objectives.Where(key => !marked.Contains(key)).ToArray());
            CollectionAssert.AreEquivalent(hidden, Scenes(harness).SelectMany(row =>
                (row.Scene.HiddenObjectiveIds ?? []).Select(id => (row.MissionId, id))).ToArray());
        }

        /// <summary>
        /// The scenes: 1436's stinger (client item class 25912, template 110890) a 75% drop of the Granitour 540031 while 1 is
        /// open, six at most, taken at the turn-in; 1439's egg sac (25913, 110891) the Colony King's 100% drop, one, taken at the
        /// turn-in. Both the player's own, kept at an abandon. 1332, 1915, 1319 and 1432 have no scene; 1420 and 1333 are pinned in
        /// TheSetTwoScenesUseTheClientsClassesAndPackages.
        /// </summary>
        [TestMethod]
        public void TheScenesUseTheClientsItems()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            CollectionAssert.AreEquivalent(new uint[] { 1436, 1439, 1420, 1333, 1335, 1341, 1524, 1337, 1517, 1916, 1509, 1510, 1514,
                1338, 1344, 1507, 1345, 1546, 1930, 1477, 1506, 1340,
                1441, 1435, 1933, 1932, 1343, 1917, 1931, 1935, 1938, 1934,
                1903, 1511, 1512, 1513, 1790, 1822, 1823, 1987, 1350, 1365,
                1364, 1362, 1363, 1943, 1946, 1948, 1950 }, scenes.Select(scene => scene.MissionId).ToArray(), "the scenes");
            foreach (var (mission, template, max, creature, chance) in new (uint, uint, uint, uint, int)[] { (1436, 110890, 6, Granitour, 75), (1439, 110891, 1, ColonyKing, 100),
                (1546, 111196, 10, 810026, 75), (1930, 121896, 1, 810026, 50) })
            {
                var item = scenes.Single(entry => entry.MissionId == mission).Scene.Items.Single();
                Assert.AreEqual((template, max, max, Rasa.Missions.Scenes.MissionItemScope.CharacterOwned),
                    (item.ItemTemplateId, item.MaximumQuantity, item.TurnInQuantity, item.Scope), $"{mission} item");
                Assert.AreEqual(Rasa.Missions.Definitions.MissionItemCleanupDisposition.Retain, item.Abandonment, $"{mission} kept at an abandon");
                CollectionAssert.AreEqual(new[] { creature }, item.Drop.CreatureIds.ToArray(), $"{mission} drop");
                Assert.AreEqual((1U, Map, chance), (item.Drop.ObjectiveId, item.Drop.MapContextId, item.Drop.ChancePercent), $"{mission} drop");
            }
        }

        /// <summary>
        /// 1420: the escort scene (marshes.escort), one leg of one Robo (810008) for objective 1, set out by sequence 1 (Heard's talk),
        /// taken away by sequence 2 (The Director's talk). 1333: the keylogging software (client class 25880, template 110883) the
        /// player's own from the accept, one, gone at the end either way; four talking workstations (21087), each with its
        /// objective's client package (1688, 1690, 1689, 1691), made at the scene's start.
        /// </summary>
        [TestMethod]
        public void TheSetTwoScenesUseTheClientsClassesAndPackages()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            var escort = scenes.Single(entry => entry.MissionId == 1420).Scene;
            Assert.AreEqual(("marshes.escort", Map), (escort.Script, escort.MapContextId));
            var robo = escort.Actors.Values.Single();
            Assert.AreEqual((Rasa.Missions.Content.Marshes.MarshesEscortScene.Role(1, 1), Robo), (robo.Role, robo.TemplateId));
            Assert.AreEqual((1U, 1U, 2U), (escort.Names[Rasa.Missions.Content.Marshes.MarshesEscortScene.Objective(1)],
                escort.Names[Rasa.Missions.Content.Marshes.MarshesEscortScene.Start(1)], escort.Names[Rasa.Missions.Content.Marshes.MarshesEscortScene.Arrived(1)]));

            var human = scenes.Single(entry => entry.MissionId == 1333).Scene;
            Assert.AreEqual(("data.sequence", Map), (human.Script, human.MapContextId));
            var software = human.Items.Single();
            Assert.AreEqual((110883U, 1U, Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued), (software.ItemTemplateId, software.MaximumQuantity, software.Scope));
            Assert.AreEqual((Rasa.Missions.Definitions.MissionItemCleanupDisposition.Remove, Rasa.Missions.Definitions.MissionItemCleanupDisposition.Remove,
                Rasa.Missions.Definitions.MissionItemCleanupDisposition.Remove), (software.Completion, software.Failure, software.Abandonment));
            var computers = human.Actors.Values.OrderBy(actor => actor.Conversation.ObjectiveId)
                .Select(actor => (actor.TemplateId, actor.Conversation.ObjectiveId, actor.Conversation.NpcPackageId)).ToArray();
            CollectionAssert.AreEqual(new (uint, uint, uint)[] { (21087, 1, 1688), (21087, 2, 1690), (21087, 3, 1689), (21087, 4, 1691) }, computers);
            Assert.HasCount(4, human.Sequences[0].World, "the four made at the start");
        }

        /// <summary>
        /// 1335: Cottman's choice on 1 (choice 1 tell him, 2 classified), offered while the server flag 1334001 is 1 and 1335001
        /// is not. 1341: Perry's choice on 2 (1 Information Technology, 2 the keylogger, 3 sworn to secrecy), 8 hidden, offered
        /// while 1333 is in the log or 1337 is done and the server flag 1341001 is not 1; its start signals 1333's scenario 9.
        /// </summary>
        [TestMethod]
        public void TheSetThreeScenesHaveTheirChoicesAndRequirements()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            var questioning = scenes.Single(entry => entry.MissionId == 1335).Scene;
            Assert.AreEqual(("data.sequence", Map), (questioning.Script, questioning.MapContextId));
            var choice = questioning.Dialogue.Single();
            Assert.AreEqual((1U, 1371U, 1U, Rasa.Missions.Definitions.MissionDialogueKind.Choice), (choice.ObjectiveId, choice.NpcPackageId, choice.PlayerFlagId, choice.Kind));
            CollectionAssert.AreEqual(new[] { (1, 1U), (2, 2U) }, choice.Choices.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)).ToArray());
            var gate = (Rasa.Missions.Runtime.AllRequirements)questioning.Requirement;
            Assert.AreEqual(new Rasa.Missions.Runtime.FlagRequirement(1334001, 1), gate.Items[0]);
            Assert.AreEqual(new Rasa.Missions.Runtime.NotRequirement(new Rasa.Missions.Runtime.FlagRequirement(1335001, 1)), gate.Items[1]);

            var agent = scenes.Single(entry => entry.MissionId == 1341).Scene;
            Assert.AreEqual(("data.sequence", Map), (agent.Script, agent.MapContextId));
            CollectionAssert.AreEqual(new uint[] { 8 }, agent.HiddenObjectiveIds.ToArray());
            var answer = agent.Dialogue.Single(topic => topic.Kind == Rasa.Missions.Definitions.MissionDialogueKind.Choice);
            CollectionAssert.AreEquivalent(new[] { (343U, 1U, 343U), (342U, 2U, 342U) }, agent.Dialogue
                .Where(topic => topic.Kind == Rasa.Missions.Definitions.MissionDialogueKind.Completion && topic.ObjectiveId == 6)
                .Select(topic => (topic.PlayerFlagId, topic.TransitionId.Value, ((Rasa.Missions.Runtime.FlagRequirement)topic.Requirement).FlagId)).ToArray(),
                "6's two reports, each asking for its flag");
            Assert.AreEqual((2U, 1364U, 1U, Rasa.Missions.Definitions.MissionDialogueKind.Choice), (answer.ObjectiveId, answer.NpcPackageId, answer.PlayerFlagId, answer.Kind));
            CollectionAssert.AreEqual(new[] { (1, 1U), (2, 2U), (3, 3U) }, answer.Choices.OrderBy(pair => pair.Key).Select(pair => (pair.Key, pair.Value)).ToArray());
            var offered = (Rasa.Missions.Runtime.AllRequirements)agent.Requirement;
            var either = (Rasa.Missions.Runtime.AnyRequirement)offered.Items[0];
            Assert.AreEqual(new Rasa.Missions.Runtime.MissionStateRequirement(1333, MissionState.Active, true), either.Items[0]);
            Assert.AreEqual(new Rasa.Missions.Runtime.MissionStateRequirement(1337), either.Items[1]);
            Assert.AreEqual(new Rasa.Missions.Runtime.NotRequirement(new Rasa.Missions.Runtime.FlagRequirement(1341001, 1)), offered.Items[1]);
            Assert.AreEqual(new Rasa.Missions.Scenes.SceneMissionSignal(1333, 9, 1), agent.Sequences[0].Signals.Single());
        }

        /// <summary>
        /// MySQL's column sizes: every objective, mission and marker comment and the new creatures' comments fit varchar(64)
        /// (creature.comment is text since 20270110000200, kept short all the same); the new npc_package comments fit its
        /// varchar(50) (20230119210541_Add_all_tables).
        /// </summary>
        [TestMethod]
        public void NamesAndCommentsFitSixtyFourCharacters()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var texts = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment)
                .Concat(harness.World.MissionContentDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.CreatureEntries.AsNoTracking().Where(entry => entry.Id >= 810001 && entry.Id <= 810999).AsEnumerable().Select(entry => entry.Comment))
                .ToArray();
            Assert.HasCount(55 + 149 + MissionIds.Length + Indicators + 65, texts, "the texts are read");
            foreach (var text in texts)
                Assert.IsLessThanOrEqualTo(64, text?.Length ?? 0, text);
            var packages = harness.World.NpcPackageEntries.AsNoTracking().Where(entry => entry.Id >= 810001 && entry.Id <= 810999)
                .AsEnumerable().Select(entry => entry.Comment).ToArray();
            Assert.HasCount(11, packages, "the npc_package comments are read");
            foreach (var text in packages)
                Assert.IsLessThanOrEqualTo(50, text?.Length ?? 0, text);
        }

        /// <summary>
        /// Abyss_icarus_post rolls back (with Abyss_penumbra_one after it): its four missions, Walters, the Colony King and Mustang
        /// Sally go, Heard and Stanzler go back to the wormhole; the Thunderhead missions stay. Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void IcarusPostRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Tantalus);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 810000 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id BETWEEN 810000 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 810000 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (510056, 510061) AND pos_x > 100"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (510056, 510061) AND pos_x < 0"));
            var appearances = Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001");
            Assert.IsGreaterThan(0, appearances);
            var up = (17, 8, 22, ThroughTantalus, 31, 0, 2);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(Rasa.Test.Missions.Crucible.CrucibleMissionTests.Previous(world, IcarusPost));
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 2, 0), All());
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001"));
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5'"), table);
            Assert.IsTrue(world.MissionContentDefinitionEntries.Any(entry => entry.MissionId == ThunderheadGetOutAndStayOutV1.MissionId &&
                entry.ContentRevision == ThunderheadMissionDataV1.Revision), "the Thunderhead missions stay");

            world.GetService<IMigrator>().Migrate(Tantalus);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510057 AND ABS(pos_x + 2.0) < 0.01 AND ABS(pos_z + 545.0) < 0.01"), "Whitney by the tent's south side");
            Assert.AreEqual(appearances, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001"));
        }

        /// <summary>
        /// Abyss_penumbra_one rolls back to Abyss_icarus_post: its four missions, Alexander, Pearce and Robo go, The Director goes
        /// back to the Tantalus waypoint; set 1 stays. Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void PenumbraOneRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Tantalus);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 810006 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id BETWEEN 810006 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 810006 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id BETWEEN 810006 AND 810999"),
                Count("SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510060 AND pos_x < -500"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510060 AND pos_x > -440 AND pos_x < -430"));
            var appearances = Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (810006, 810007)");
            Assert.IsGreaterThan(0, appearances);
            var up = (14, 6, 19, 4, ThroughTantalus, 31, 1, 0);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(IcarusPost);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, IcarusIndicators, 4, 0, 1), All());
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (810006, 810007)"));
            foreach (var mission in new[] { 1420, 1319, 1333, 1432, 1342, 1338, 1508, 1344, 1507, 1345 })
                foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite" })
                    Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5' AND mission_id = {mission}"), $"{table} {mission}");
            Assert.AreEqual(2, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (510056, 510061) AND pos_x < 0"), "set 1 stays");

            world.GetService<IMigrator>().Migrate(Tantalus);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510057 AND ABS(pos_x + 2.0) < 0.01 AND ABS(pos_z + 545.0) < 0.01"), "Whitney by the tent's south side");
            Assert.AreEqual(appearances, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (810006, 810007)"));
        }

        /// <summary>
        /// Abyss_penumbra_two rolls back to Abyss_penumbra_one: its four missions and the rows it gave The Human Factor go, Perry
        /// goes back to the Tantalus waypoint (and On The Edge's marker with him), Crawford back onto Section Three's pad A; sets 1
        /// and 2 stay. Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void PenumbraTwoRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Tantalus);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM mission_objective_transition WHERE content_revision = 'abyss_1_16_5' AND mission_id = 1333"),
                Count("SELECT COUNT(*) AS Value FROM mission_scenario WHERE content_revision = 'abyss_1_16_5' AND mission_id = 1333"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510052 AND pos_y > 544"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510055 AND pos_x < -650"),
                Count("SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'abyss_1_16_5' AND mission_id = 1332 AND pos_y > 544"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (510052, 510055) AND pos_y < 541 AND pos_x > -570"));
            var up = (31, ThroughTantalus, 8, 1, 1, 1, 1, 0);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(PenumbraOne);
            world.ChangeTracker.Clear();
            Assert.AreEqual((8, ThroughTantalus - PenumbraTwoIndicators - PenumbraThreeIndicators - DybukkarIndicators - SectionFiveIndicators - TantalusIndicators, 4, 0, 0, 0, 0, 2), All());
            foreach (var mission in new[] { 1334, 1335, 1341, 1515, 1524, 1337, 1517, 1530, 1916, 1509, 1510, 1514, 1342, 1338, 1508, 1344, 1507, 1345 })
                foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_action" })
                    Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5' AND mission_id = {mission}"), $"{table} {mission}");
            Assert.AreEqual(4, Count("SELECT COUNT(*) AS Value FROM mission_trigger WHERE content_revision = 'abyss_1_16_5' AND mission_id = 1333"), "1333's own talks stay");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510060 AND pos_x < -500"), "set 2 stays");

            world.GetService<IMigrator>().Migrate(Tantalus);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510057 AND ABS(pos_x + 2.0) < 0.01 AND ABS(pos_z + 545.0) < 0.01"), "Whitney by the tent's south side");
        }

        /// <summary>
        /// Set 4's rows: Hayes (creaturenamelanguage 9748, Heard's AFS class 3846 and look, no package: he gives 1517 by id) and
        /// Earhardt (9234, package 1344, The Director's class and look), friendly, each alone in his pool at his place; Monlo keeps
        /// upstream's package 1703 and place.
        /// </summary>
        [TestMethod]
        public void ThePenumbraThreeNpcsHaveTheClientsNamesPackagesAndPlaces()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            foreach (var (id, name, copy) in new (uint, uint, uint)[] { (Hayes, 9748, Heard), (Earhardt, 9234, Director) })
            {
                var row = world.CreatureEntries.AsNoTracking().Single(entry => entry.Id == id);
                var source = world.CreatureEntries.AsNoTracking().Single(entry => entry.Id == copy);
                Assert.AreEqual((name, 1U, 3846U, source.Level), (row.NameId, row.Faction, row.ClassId, row.Level), $"{id}");
                Assert.AreEqual(world.CreatureAppearanceEntries.AsNoTracking().Count(entry => entry.Id == copy),
                    world.CreatureAppearanceEntries.AsNoTracking().Count(entry => entry.Id == id), $"{id} has {copy}'s look");
                Assert.IsGreaterThan(0, world.CreatureAppearanceEntries.AsNoTracking().Count(entry => entry.Id == id), $"{id} has a look");
            }
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == Hayes), "Hayes: no package (he gives by id)");
            var packages = world.NpcPackageEntries.AsNoTracking().Where(row => row.Id == Earhardt || row.Id == Monlo)
                .AsEnumerable().ToDictionary(row => row.Id, row => row.PackageId);
            Assert.AreEqual((1344U, 1703U), (packages[Earhardt], packages[Monlo]));
            foreach (var (pool, x, y, z) in new (uint, double, double, double)[]
            {
                (Hayes, -430.0, 532.11, -150.0), (Earhardt, -667.0, 544.21, -40.0), (Monlo, 350.0, 528.58, -110.1), (510057, -2.0, 535.76, -545.0)
            })
            {
                var row = world.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                Assert.AreEqual((Map, pool, (byte)1, (byte)1), (row.MapContextId, row.Creature1Id, row.Creature1MinCount, row.Creature1MaxCount), $"pool {pool}");
                Assert.IsLessThan(0.02, System.Math.Abs(row.PosX - x) + System.Math.Abs(row.PosY - y) + System.Math.Abs(row.PosZ - z), $"pool {pool} at ({x}, {y}, {z})");
            }
        }

        /// <summary>
        /// Set 4's scenes: 1524's goggles (client class 26405, template 111148) and 1337's data sample (26414, 111150) issued at
        /// the accept, the mission's own, gone at the end either way. 1517: Perry's three completion topics on 1, variant 1 while
        /// neither flag 342 nor 343 is 1, 342 and 343 each asking for its flag; variant 1 clears the server flag 1341001. 1916: one
        /// personal human corpse (24995) named 308 "Penumbra Agent Trent", closed 200, used with argument 1, whose search issues
        /// the briefcase (29084, 121864; the mission's own) and signals scenario 1. 1530 has no scene.
        /// </summary>
        [TestMethod]
        public void TheSetFourScenesUseTheClientsItemsAndFlags()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            var remove = Rasa.Missions.Definitions.MissionItemCleanupDisposition.Remove;
            foreach (var (mission, template) in new (uint, uint)[] { (1524, 111148), (1337, 111150) })
            {
                var scene = scenes.Single(entry => entry.MissionId == mission).Scene;
                var item = scene.Items.Single();
                Assert.AreEqual((template, 1U, Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued), (item.ItemTemplateId, item.MaximumQuantity, item.Scope), $"{mission} item");
                Assert.AreEqual((remove, remove, remove), (item.Completion, item.Failure, item.Abandonment), $"{mission} gone at the end");
                var issued = (Rasa.Missions.Scenes.IssueMissionItemIntent)scene.AcceptanceItems.Single();
                Assert.AreEqual((template, 1U), (issued.ItemTemplateId, issued.Quantity), $"{mission} at the accept");
            }

            var general = scenes.Single(entry => entry.MissionId == 1517).Scene;
            var topics = general.Dialogue.OrderBy(topic => topic.TransitionId).ToArray();
            CollectionAssert.AreEqual(new[] { (1U, 1364U, 1U, 1U), (1U, 1364U, 342U, 2U), (1U, 1364U, 343U, 3U) },
                topics.Select(topic => (topic.ObjectiveId, topic.NpcPackageId, topic.PlayerFlagId, topic.TransitionId.Value)).ToArray());
            Assert.IsTrue(topics.All(topic => topic.Kind == Rasa.Missions.Definitions.MissionDialogueKind.Completion));
            var neither = (Rasa.Missions.Runtime.AnyRequirement)((Rasa.Missions.Runtime.NotRequirement)topics[0].Requirement).Item;
            CollectionAssert.AreEqual(new Rasa.Missions.Runtime.MissionRequirement[]
                { new Rasa.Missions.Runtime.FlagRequirement(342, 1), new Rasa.Missions.Runtime.FlagRequirement(343, 1) }, neither.Items.ToArray(), "variant 1: neither flag");
            Assert.AreEqual(new Rasa.Missions.Runtime.FlagRequirement(342, 1), topics[1].Requirement);
            Assert.AreEqual(new Rasa.Missions.Runtime.FlagRequirement(343, 1), topics[2].Requirement);
            var clears = harness.World.Set<MissionActionEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.MissionId == 1517 && entry.Kind == MissionActionKind.SetPlayerFlag)
                .AsEnumerable().Select(entry => (entry.TransitionId, entry.PlayerFlagId, entry.PlayerFlagValue)).ToArray();
            CollectionAssert.AreEqual(new (uint, uint?, uint?)[] { (1, 1341001, 0) }, clears, "variant 1 clears 1341001");

            var caseInPoint = scenes.Single(entry => entry.MissionId == 1916).Scene;
            var trent = caseInPoint.Actors.Values.Single();
            Assert.AreEqual((24995U, 308U, 200U, 1U), (trent.TemplateId, trent.NameOverrideId, trent.InitialObjectState, trent.UseAction.ActionArgId), "Trent");
            var briefcase = caseInPoint.Items.Single();
            Assert.AreEqual((121864U, 1U, Rasa.Missions.Scenes.MissionItemScope.AssignmentIssued), (briefcase.ItemTemplateId, briefcase.MaximumQuantity, briefcase.Scope));
            Assert.AreEqual((remove, remove, remove), (briefcase.Completion, briefcase.Failure, briefcase.Abandonment), "the briefcase gone at the end");
            var searched = caseInPoint.Sequences[1];
            Assert.AreEqual(121864U, searched.Character.OfType<Rasa.Missions.Scenes.IssueMissionItemIntent>().Single().ItemTemplateId, "the search issues the briefcase");
            Assert.AreEqual(new Rasa.Missions.Scenes.SceneMissionSignal(1916, 1, 1), searched.Signals.Single());
            Assert.IsFalse(scenes.Any(entry => entry.MissionId == 1530), "1530 has no scene");
        }

        /// <summary>
        /// Abyss_penumbra_three rolls back to Abyss_penumbra_two: its five missions, Hayes and Earhardt go; sets 1 to 3 stay. Up
        /// again, all of it is back.
        /// </summary>
        [TestMethod]
        public void PenumbraThreeRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Tantalus);
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'abyss_1_16_5'"),
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (810009, 810010)"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (810009, 810010)"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id = 810010"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (810009, 810010)"));
            var up = All();
            Assert.AreEqual((31, ThroughTantalus, 2, 2, 1), (up.Item1, up.Item2, up.Item3, up.Item4, up.Item5));
            Assert.IsGreaterThan(0, up.Item6);

            world.GetService<IMigrator>().Migrate(PenumbraTwo);
            world.ChangeTracker.Clear();
            Assert.AreEqual((12, ThroughTantalus - PenumbraThreeIndicators - DybukkarIndicators - SectionFiveIndicators - TantalusIndicators, 0, 0, 0, 0), All());
            foreach (var mission in new[] { 1524, 1337, 1517, 1530, 1916, 1509, 1510, 1514, 1342, 1338, 1508, 1344, 1507, 1345 })
                foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_action" })
                    Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5' AND mission_id = {mission}"), $"{table} {mission}");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510052 AND pos_y > 544"), "set 3 stays");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510057 AND ABS(pos_x + 0.5) < 0.01 AND ABS(pos_z + 535.1) < 0.01"), "Whitney back on Flynn's point");

            world.GetService<IMigrator>().Migrate(Tantalus);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 510057 AND ABS(pos_x + 2.0) < 0.01 AND ABS(pos_z + 545.0) < 0.01"), "Whitney by the tent's south side");
        }

        /// <summary>
        /// Fix A (to-fix rows 9 and 11): Cottman (510051) and his 1334 / 1335 markers at (-73, 533.24, -62), out of the server's
        /// lava basin on his spot and his talk rings; 1420's Robo comes up at (-37, 535.95, -550), off the west walk lane. Rolled
        /// back to Abyss_penumbra_three, all stand where they stood; up again, where fix A puts them.
        /// </summary>
        [TestMethod]
        public void FixAMovesCottmanOutOfTheLavaAndRoboOffTheLane()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            int At(string table, string where, double x, double z) => Count(System.FormattableString.Invariant(
                $"SELECT COUNT(*) AS Value FROM {table} WHERE {where} AND ABS(pos_x - {x}) < 0.01 AND ABS(pos_z - {z}) < 0.01"));
            System.Numerics.Vector3 Robo() => Scenes(harness).Single(scene => scene.MissionId == 1420).Scene.Actors.Values.Single().Position is var p
                ? new System.Numerics.Vector3(p.X, p.Y, p.Z) : default;
            void Check(double cx, double cz, float rx, float rz, string when)
            {
                world.ChangeTracker.Clear();
                Assert.AreEqual(1, At("spawnpool", "id = 510051 AND creature_1_Id = 510051", cx, cz), $"Cottman's pool {when}");
                Assert.AreEqual(1, At("mission_indicator", "mission_id = 1334 AND objective_id = 1 AND content_revision = 'abyss_1_16_5'", cx, cz), $"1334 marker {when}");
                Assert.AreEqual(1, At("mission_indicator", "mission_id = 1335 AND objective_id = 1 AND content_revision = 'abyss_1_16_5'", cx, cz), $"1335 marker {when}");
                var robo = Robo();
                Assert.AreEqual((rx, rz), (robo.X, robo.Z), $"Robo's start {when}");
            }

            Check(-73.0, -62.0, -37f, -550f, "after fix A");
            Assert.AreEqual(3, Count("SELECT COUNT(*) AS Value FROM mission_evidence WHERE content_revision = 'abyss_1_16_5' AND source_uri = 'repository:AbyssFixAV1'"));
            var lava = new System.Numerics.Vector3(-73.0f, 533.24f, -62.0f);
            Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", lava), "Cottman's spot");
            Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", lava - new System.Numerics.Vector3(0, 0.35f, 0)), "Cottman's spot, client floor");
            Assert.IsTrue(LavaDamage.InLava("adv_arieki_torden_abyss", new System.Numerics.Vector3(-104.8f, 531.87f, -45.5f)), "the old talk spot burns");

            world.GetService<IMigrator>().Migrate(PenumbraThree);
            Check(-105.5, -44.7, -33f, -544f, "rolled back");
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM mission_evidence WHERE source_uri = 'repository:AbyssFixAV1'"));

            world.GetService<IMigrator>().Migrate(FixA);
            Check(-73.0, -62.0, -37f, -550f, "up again");
        }

        /// <summary>
        /// Set 5 (Abyss_dybukkar): the Juggernaut copy at level 45 with the name 10757, Ackroyd (9242, package 1355) beyond Section
        /// Five's pad B, the halls' pools (a Juggernaut and three Amoeboids each) and the Linker pool of six; the hunts' item drops.
        /// Rolled back to Abyss_fix_a, all of it goes and fix A stays; up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void DybukkarAddsTheHuntsAndAckroyd()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (810011, 810012)"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id = 810011"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 810012 AND 810015"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id = 810012 AND package_id = 1355"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5' AND mission_id IN (1509, 1510, 1514, 1342)"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810012"));
            var up = All();
            Assert.AreEqual((2, 1, 4, 1, 4), (up.Item1, up.Item2, up.Item3, up.Item4, up.Item5));
            Assert.IsGreaterThan(0, up.Item6, "Ackroyd has Whitney's look");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 810011 AND level = 45 AND name_id = 10757 AND class_id = 7722 AND max_hp = 16700"));
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 810012 AND name_id = 9242"));
            Assert.AreEqual(2, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (810013, 810014) AND creature_1_Id = 810011 AND creature_1_max_count = 1 " +
                                     "AND creature_2_Id = 540033 AND creature_2_max_count = 3 AND pos_y < 504"), "the halls");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 810015 AND creature_1_Id = 531007 AND creature_1_max_count = 6"), "the Linkers");

            // The hunts' drops (Ashen Weapon Salvage's shape): item, creature, chance, count at the turn-in.
            var scenes = Scenes(harness).ToDictionary(entry => entry.MissionId, entry => entry.Scene);
            foreach (var (mission, template, creature, chance, count) in new (uint, uint, uint, int, uint)[]
                     { (1509, 111171, 810011, 100, 3), (1510, 111172, 540033, 75, 12), (1514, 111173, 531007, 75, 15) })
            {
                var item = scenes[mission].Items.Single();
                Assert.AreEqual(template, item.ItemTemplateId, $"{mission} item");
                Assert.AreEqual(count, item.TurnInQuantity, $"{mission} turn-in");
                Assert.AreEqual(creature, item.Drop!.CreatureIds.Single(), $"{mission} creature");
                Assert.AreEqual(chance, item.Drop.ChancePercent, $"{mission} chance");
            }

            world.GetService<IMigrator>().Migrate(FixA);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 0), All());
            foreach (var mission in new[] { 1509, 1510, 1514, 1342, 1338, 1508, 1344, 1507, 1345 })
                foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_action", "mission_indicator" })
                    Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5' AND mission_id = {mission}"), $"{table} {mission}");
            Assert.AreEqual(3, Count("SELECT COUNT(*) AS Value FROM mission_evidence WHERE source_uri = 'repository:AbyssFixAV1'"), "fix A stays");

            world.GetService<IMigrator>().Migrate(SectionFive);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
        }

        /// <summary>
        /// Fix B (to-fix row 14): the Linker pool 810015 and Hyper Links' marker on it at (136, 550.2, 457) on the north shelf, off
        /// the lava; set 5's three pools radius 0; one evidence row. Rolled back to Abyss_dybukkar, both stand at (224, 541.3, 345) again; up again, on the shelf.
        /// </summary>
        [TestMethod]
        public void FixBMovesTheLinkersToTheNorthShelf()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            void Check(double x, double z, string when)
            {
                world.ChangeTracker.Clear();
                Assert.AreEqual(1, Count($"SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 810015 AND creature_1_Id = 531007 AND creature_1_max_count = 6 " +
                                         $"AND ABS(pos_x - {x}) < 0.01 AND ABS(pos_z - {z}) < 0.01"), $"pool, {when}");
                Assert.AreEqual(1, Count($"SELECT COUNT(*) AS Value FROM mission_indicator WHERE content_revision = 'abyss_1_16_5' AND mission_id = 1514 " +
                                         $"AND ABS(pos_x - {x}) < 0.01 AND ABS(pos_z - {z}) < 0.01"), $"marker, {when}");
            }
            int Radii() => Count("SELECT COALESCE(SUM(radius), 0) AS Value FROM spawnpool WHERE id IN (810013, 810014, 810015)");

            Check(136.0, 457.0, "after fix B");
            Assert.AreEqual(0, Radii(), "set 5's pools: radius 0, a group on rings");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM mission_evidence WHERE content_revision = 'abyss_1_16_5' AND source_uri = 'repository:AbyssFixBV1' AND mission_id = 1514"));
            var shelf = new System.Numerics.Vector3(136.0f, 550.2f, 457.0f);
            Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", shelf), "the shelf");
            Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", shelf - new System.Numerics.Vector3(0, 0.35f, 0)), "the shelf, client floor");

            world.GetService<IMigrator>().Migrate(Dybukkar);
            Check(224.0, 345.0, "rolled back");
            Assert.AreEqual(6 + 6 + 8, Radii(), "the halls 6, the Linkers 8");
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM mission_evidence WHERE source_uri = 'repository:AbyssFixBV1'"));

            world.GetService<IMigrator>().Migrate(FixB);
            Check(136.0, 457.0, "up again");
            Assert.AreEqual(0, Radii(), "radius 0 again");
        }

        /// <summary>
        /// Set 6 (Abyss_section_five): Researcher Chambers (9243, Ackroyd's look, no package) by Ackroyd; the Berserk Thraxus
        /// Machina (class 23125, name 9735, level 45, 4000 hit points) in five pools of three, radius 0; Section Five's Super
        /// Soldier (520001's row, its own pool of one); 1338's chip drop; 1344's 24 chambers (26406, name 178); 1507's three
        /// researchers (names 180, 179, 181) each giving its sample; 1345's choice topics. Rolled back to Abyss_fix_b, all of it
        /// goes and set 5 stays; up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void SectionFiveAddsTheChambersAndTheMachina()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            (int, int, int, int, int, int) All() => (
                Count("SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 810016 AND 810018"),
                Count("SELECT COUNT(*) AS Value FROM creature_stat WHERE id BETWEEN 810016 AND 810018"),
                Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 810016 AND 810023"),
                Count("SELECT COUNT(*) AS Value FROM npc_package WHERE id BETWEEN 810016 AND 810023"),
                Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5' AND mission_id IN (1338, 1508, 1344, 1507, 1345)"),
                Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810016"));
            var up = All();
            Assert.AreEqual((3, 2, 7, 0, 5), (up.Item1, up.Item2, up.Item3, up.Item4, up.Item5));
            Assert.AreEqual(Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810012"), up.Item6, "Chambers has Ackroyd's look");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 810016 AND name_id = 9243 AND faction = 1"));
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 810017 AND name_id = 9735 AND class_id = 23125 AND level = 45 " +
                                     "AND max_hp = 4000 AND faction = 0 AND action1 = 70004 AND action2 = 810017 AND action3 = 0"));
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 810018 AND name_id = 9734 AND class_id = 24085 AND level = 46 AND max_hp = 5100"));
            Assert.AreEqual(5, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 810019 AND 810023 AND creature_1_Id = 810017 " +
                                     "AND creature_1_max_count = 3 AND radius = 0 AND map_context_id = 2028"), "the Machina pools");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 810018 AND creature_1_Id = 810018 AND map_context_id = 2028"), "the Super Soldier");
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 520001 AND map_context_id = 2190"), "Dybukkar Garrison's stays");

            var scenes = Scenes(harness).ToDictionary(entry => entry.MissionId, entry => entry.Scene);
            var chip = scenes[1338].Items.Single();
            Assert.AreEqual((111183U, 20U, 810017U, 75), (chip.ItemTemplateId, chip.TurnInQuantity, chip.Drop!.CreatureIds.Single(), chip.Drop.ChancePercent), "1338's chip");
            var chambers = scenes[1344].Actors.Values.ToArray();
            Assert.HasCount(24, chambers, "1344's chambers");
            Assert.IsTrue(chambers.All(actor => actor.TemplateId == 26406 && actor.NameOverrideId == 178 && actor.Destruction is { HitPoints: 800 }), "1344's chambers");
            CollectionAssert.AreEqual(new[] { (24995U, 180U, 111203U), (7865U, 179U, 111204U), (24989U, 181U, 111205U) },
                Rasa.Services.Preloader.Missions.Abyss.AbyssPenumbraStrainV1.Researchers.Select(researcher => (scenes[1507].Actors[Rasa.Services.Preloader.Missions.Abyss.AbyssPenumbraStrainV1.Role(researcher.Name)].TemplateId,
                    scenes[1507].Actors[Rasa.Services.Preloader.Missions.Abyss.AbyssPenumbraStrainV1.Role(researcher.Name)].NameOverrideId,
                    scenes[1507].Items.Single(item => item.ItemKey == researcher.Key).ItemTemplateId)).ToArray(), "1507's researchers");
            CollectionAssert.AreEqual(new[] { (1U, 373U), (1U, 342U), (1U, 1U), (2U, 342U), (2U, 373U) },
                scenes[1345].Dialogue.Select(topic => (topic.ObjectiveId, topic.PlayerFlagId)).ToArray(), "1345's talks");

            world.GetService<IMigrator>().Migrate(FixB);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 0), All());
            foreach (var mission in new[] { 1338, 1508, 1344, 1507, 1345 })
                foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite", "mission_action", "mission_indicator" })
                    Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5' AND mission_id = {mission}"), $"{table} {mission}");
            Assert.AreEqual(4, Count("SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = 'abyss_1_16_5' AND mission_id IN (1509, 1510, 1514, 1342)"), "set 5 stays");

            world.GetService<IMigrator>().Migrate(SectionFive);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
        }

        [TestMethod]
        public void TantalusAddsTheClientNpcsAndTwoMantaPoolsAndRestoresTheOriginalWorld()
        {
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: Tantalus);
            var world = harness.World;
            var expected = new (uint Id, uint Name, uint Faction, uint Class)[]
            {
                (510053, 9741, 1, 7776), (510050, 10460, 1, 3846), (510058, 9661, 1, 3846),
                (810024, 9225, 1, 3846), (810025, 9716, 1, 3848),
                (810026, 8027, 0, 6441), (810029, 9735, 0, 23125)
            };
            foreach (var (id, name, faction, cls) in expected)
            {
                var creature = world.CreatureEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((name, faction, cls), (creature.NameId, creature.Faction, creature.ClassId), $"creature {id}");
            }
            Assert.AreEqual(1749U, world.NpcPackageEntries.AsNoTracking().Single(row => row.Id == 510058).PackageId);
            void At(uint id, double x, double y, double z)
            {
                var pool = world.SpawnPoolEntries.AsNoTracking().Single(row => row.Id == id);
                Assert.AreEqual((Map, x, y, z), (pool.MapContextId, pool.PosX, pool.PosY, pool.PosZ), $"pool {id}");
            }
            void CheckSet()
            {
                At(510053, -316, 537.9, -44);
                At(510050, -314, 538, -40);
                At(510058, -158, 552, 582);
                At(810024, -2, 534.12, -157);
                At(810025, -14, 534.12, -157);
                At(810027, -345, 532.4, -80);
                At(810028, -330, 532.3, -200);
                foreach (var id in new uint[] { 810027, 810028 })
                {
                    var pool = world.SpawnPoolEntries.AsNoTracking().Single(row => row.Id == id);
                    Assert.AreEqual((810026U, (byte)3, (byte)3, 0d),
                        (pool.Creature1Id, pool.Creature1MinCount, pool.Creature1MaxCount, pool.Radius));
                }
                Assert.IsFalse(world.SpawnPoolEntries.Any(row => row.Creature1Id == 810029), "Granger's attackers are private");
                Assert.AreEqual(31, world.MissionContentDefinitionEntries.Count(row => row.ContentRevision == Revision));
            }
            CheckSet();
            var migrator = world.GetService<IMigrator>();
            migrator.Migrate(Rasa.Test.Missions.Crucible.CrucibleMissionTests.Previous(world, Tantalus));
            world.ChangeTracker.Clear();
            At(510053, -438.6000061035156, 532.03, -137.1999969482422);
            At(510050, -434.20001220703125, 532.03, -137.1999969482422);
            At(510058, -156.6999969482422, 574.73, 614.2000122070312);
            Assert.IsFalse(world.CreatureEntries.Any(row => row.Id >= 810024 && row.Id <= 810029));
            Assert.IsFalse(world.SpawnPoolEntries.Any(row => row.Id >= 810024 && row.Id <= 810029));
            Assert.AreEqual(26, world.MissionContentDefinitionEntries.Count(row => row.ContentRevision == Revision));
            migrator.Migrate(Tantalus);
            world.ChangeTracker.Clear();
            CheckSet();
        }

        internal static List<(uint MissionId, Rasa.Missions.Content.MissionSceneDefinition Scene)> Scenes(WildernessRuntimeTestHarness harness) =>
            harness.World.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .ToList().Select(entry => (entry.MissionId, System.Text.Json.JsonSerializer.Deserialize<Rasa.Missions.Content.MissionSceneDefinition>(
                    entry.Bindings, Rasa.Missions.Content.MissionContentCodec.Options))).ToList();
    }
}
