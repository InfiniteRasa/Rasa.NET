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
    /// Pearce and Robo new and The Director moved into Penumbra HQ (Abyss_penumbra_one).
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
        private const string Revision = "abyss_1_16_5";
        private const string IcarusPost = "20271205000100_Abyss_icarus_post";
        private const string PenumbraOne = "20271205000200_Abyss_penumbra_one";
        private const uint Walters = 810001, ColonyKing = 810002, MustangSally = 810004;
        private const uint Alexander = 810006, Pearce = 810007, Robo = 810008;
        private const uint Perry = 510052, Heard = 510056, Whitney = 510057, Director = 510060, Stanzler = 510061, Granitour = 540031;

        internal static readonly uint[] MissionIds = { 1332, 1436, 1439, 1915, 1420, 1319, 1333, 1432 };

        /// <summary>The markers: set 1 1332's one, 1436's two, 1439's two, 1915's one; set 2 1420's two, 1319's one, 1333's four, 1432's two.</summary>
        internal const int Indicators = 1 + 2 + 2 + 1 + 2 + 1 + 4 + 2;

        /// <summary>Set 1's markers alone (after a roll back to Abyss_icarus_post).</summary>
        private const int IcarusIndicators = 1 + 2 + 2 + 1;

        [TestMethod]
        public void TheMissionsAreEnabledOperationalAndGivenByTheirNpcs()
        {
            // TaRapedia's givers and reward givers (1439: the client's 1439,2 talk at Stanzler); levels 44-45 (triage D7, ESTIMATE).
            var expected = new (uint Mission, uint Giver, uint Receiver, uint Level)[]
            {
                (1332, Walters, Perry, 44), (1436, Stanzler, Stanzler, 44), (1439, Stanzler, Stanzler, 45), (1915, Whitney, Whitney, 45),
                (1420, Heard, Director, 44), (1319, Director, Alexander, 44), (1333, Alexander, Alexander, 44), (1432, Alexander, Pearce, 44)
            };
            using var harness = WildernessRuntimeTestHarness.Create();
            var enabled = harness.World.MissionContentDefinitionEntries.AsNoTracking()
                .Where(entry => entry.Enabled && entry.ContentRevision == Revision).ToArray();
            CollectionAssert.AreEquivalent(MissionIds, enabled.Select(entry => entry.MissionId).ToArray());
            foreach (var (mission, giver, receiver, level) in expected)
            {
                var entry = enabled.Single(row => row.MissionId == mission);
                Assert.AreEqual<uint?>(giver, entry.GiverId, $"{mission} giver");
                Assert.AreEqual<uint?>(receiver, entry.ReceiverId, $"{mission} receiver");
                Assert.AreEqual<uint?>(level, entry.Level, $"{mission} level");
                Assert.AreEqual<uint?>(10000022U, entry.CategoryId, "Battlefield (Abyss), missioncategorylanguage 10000022");
                Assert.IsFalse(entry.Shareable, $"{mission} shareable");
                Assert.IsFalse(entry.RadioCompleteable, $"{mission} radio");
            }
            Assert.IsFalse(harness.Manager.LoadMissions().BlocksReadiness);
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
                (1432, 12487, new (uint, uint, uint)[] { (1, 12502, 12503), (2, 17182, 17183) })
            };
            using var harness = WildernessRuntimeTestHarness.Create();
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
                    Assert.AreEqual((name, body, (uint?)null), (row.ClientNameTextId, row.ClientBodyTextId, row.ClientCounter0TextId), $"{mission}.{objective}");
                    Assert.IsNull(row.ClientCounter1TextId, $"{mission}.{objective} counter1");
                    Assert.IsNull(row.ClientCounter2TextId, $"{mission}.{objective} counter2");
                }
            }

            // The talks at the client's packages, variant 1: 1332,1 Perry 1364; 1439,2 Stanzler 1706; 1319,3 Alexander 1357; 1333,1-4
            // the computers 1688, 1690, 1689, 1691; 1420,1 The Director 1346, 1420,2 Heard 1375; 1432,1 The Director 1346, 1432,2 Pearce 1349.
            var talks = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.Conversation)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId, entry.NpcPackageId, entry.PlayerFlagId))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ToArray();
            CollectionAssert.AreEqual(new (uint, uint, uint?, uint?)[]
            {
                (1319, 3, 1357, 1), (1332, 1, 1364, 1), (1333, 1, 1688, 1), (1333, 2, 1690, 1), (1333, 3, 1689, 1), (1333, 4, 1691, 1),
                (1420, 1, 1346, 1), (1420, 2, 1375, 1), (1432, 1, 1346, 1), (1432, 2, 1349, 1), (1439, 2, 1706, 1)
            }, talks);

            // 1436 six stingers (class 25912), 1439 the egg sac (25913), 1915 Mustang Sally, a one-off (no target: the client has no counter).
            var acquired = (byte)MissionProgressEventKind.ItemAcquired;
            var killed = (byte)MissionProgressEventKind.CreatureKilled;
            var progress = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.ProgressEvent).AsEnumerable()
                .Select(entry => (entry.MissionId, entry.ObjectiveId, entry.EventKind, entry.SubjectId, entry.TargetValue))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ToArray();
            CollectionAssert.AreEqual(new (uint, uint, byte?, uint?, uint?)[]
            {
                (1436, 1, acquired, 25912, 6), (1439, 1, acquired, 25913, 1), (1915, 1, killed, MustangSally, null)
            }, progress);
        }

        /// <summary>
        /// The order: 1332, 1436 and 1915 none (1436's removed by the 2008-02-26 patch); 1439 after 1436. 1420 and 1319 none (1319's
        /// "(Robocrusty?)" on TaRapedia is a question); 1333 after 1319, 1432 after 1333 (TaRapedia).
        /// </summary>
        [TestMethod]
        public void TheChainFollowsTheClientsTexts()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var prerequisites = harness.World.MissionPrerequisiteEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.Kind, entry.RequiredMissionId, entry.RequiredMissionState))
                .OrderBy(entry => entry.MissionId).ToArray();
            CollectionAssert.AreEqual(new (uint, MissionPrerequisiteKind, uint?, byte?)[]
            {
                (1333, MissionPrerequisiteKind.MissionCompleted, 1319, (byte)MissionState.Completed),
                (1432, MissionPrerequisiteKind.MissionCompleted, 1333, (byte)MissionState.Completed),
                (1439, MissionPrerequisiteKind.MissionCompleted, 1436, (byte)MissionState.Completed)
            }, prerequisites);
            Assert.IsFalse(harness.World.Set<MissionRepeatPolicyEntry>().AsNoTracking().Any(entry => entry.ContentRevision == Revision));
        }

        /// <summary>The missions' sources and how far each is trusted: the client 1.0, the fan sources 0.5, the reconstruction 0.3.</summary>
        [TestMethod]
        public void TheSourcesAreTrustedAsFarAsTheyGo()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var evidence = harness.World.MissionEvidenceEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).ToArray();
            foreach (var mission in MissionIds)
                CollectionAssert.AreEqual(new[]
                    {
                        (MissionEvidenceSourceKind.Client, 1.0), (MissionEvidenceSourceKind.Documentation, 0.5), (MissionEvidenceSourceKind.Reconstruction, 0.3)
                    },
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
                (1432, 55000, 1980, new (uint, uint)[] { (45064, 3), (45065, 2), (111029, 3), (111039, 3) })
            })
            {
                var reward = harness.World.Set<MissionRewardDefinitionEntry>().AsNoTracking()
                    .Single(entry => entry.MissionId == mission && entry.ContentRevision == Revision);
                Assert.AreEqual((experience, credits, (byte)1), (reward.Experience, reward.Credits, reward.SelectionCount), $"{mission}");
                CollectionAssert.AreEqual(items, harness.World.MissionRewardItemEntries.AsNoTracking()
                    .Where(entry => entry.MissionId == mission && entry.ContentRevision == Revision).AsEnumerable()
                    .Select(entry => (entry.ItemTemplateId, entry.Quantity)).OrderBy(entry => entry.ItemTemplateId).ToArray(), $"{mission} items");
            }
        }

        /// <summary>The markers: all on Abyss, keyed above UnnamedFrom (the client has no names for them); every objective has one.</summary>
        [TestMethod]
        public void EveryObjectiveHasAMarkerOnItsMap()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var indicators = harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).ToArray();
            Assert.HasCount(Indicators, indicators);
            var catalog = new MissionContentCatalog(harness, new Dictionary<uint, Mission>(), null);
            catalog.Load();
            foreach (var row in indicators)
            {
                Assert.AreEqual(Map, MissionMarkerProjection.ResolveMap(catalog, row.MissionId, row.ObjectiveId,
                    new MissionIndicator { IndicatorId = row.IndicatorId }), $"mission {row.MissionId} objective {row.ObjectiveId}: on Abyss");
                Assert.IsGreaterThan(MissionIndicator.UnnamedFrom, row.IndicatorId, $"mission {row.MissionId} objective {row.ObjectiveId}");
            }
            var marked = indicators.Select(row => (row.MissionId, row.ObjectiveId)).ToHashSet();
            var objectives = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId)).ToArray();
            Assert.HasCount(1 + 1 + 2 + 1 + 2 + 1 + 4 + 2, objectives, "the objectives are read");
            var missing = objectives.Where(key => !marked.Contains(key)).ToArray();
            Assert.IsEmpty(missing, string.Join(", ", missing));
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
            CollectionAssert.AreEquivalent(new uint[] { 1436, 1439, 1420, 1333 }, scenes.Select(scene => scene.MissionId).ToArray(), "the scenes");
            foreach (var (mission, template, max, creature, chance) in new (uint, uint, uint, uint, int)[] { (1436, 110890, 6, Granitour, 75), (1439, 110891, 1, ColonyKing, 100) })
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
                .Concat(harness.World.CreatureEntries.AsNoTracking().Where(entry => entry.Id >= 810001 && entry.Id <= 810008).AsEnumerable().Select(entry => entry.Comment))
                .ToArray();
            Assert.HasCount(14 + 8 + Indicators + 6, texts, "the texts are read");
            foreach (var text in texts)
                Assert.IsLessThanOrEqualTo(64, text?.Length ?? 0, text);
            var packages = harness.World.NpcPackageEntries.AsNoTracking().Where(entry => entry.Id >= 810001 && entry.Id <= 810999)
                .AsEnumerable().Select(entry => entry.Comment).ToArray();
            Assert.HasCount(2, packages, "the npc_package comments are read");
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
            using var harness = WildernessRuntimeTestHarness.Create();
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
            var up = (6, 3, 5, Indicators, 8, 0, 2);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(Rasa.Test.Missions.Crucible.CrucibleMissionTests.Previous(world, IcarusPost));
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 2, 0), All());
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001"));
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5'"), table);
            Assert.IsTrue(world.MissionContentDefinitionEntries.Any(entry => entry.MissionId == ThunderheadGetOutAndStayOutV1.MissionId &&
                entry.ContentRevision == ThunderheadMissionDataV1.Revision), "the Thunderhead missions stay");

            world.GetService<IMigrator>().Migrate(PenumbraOne);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(appearances, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001"));
        }

        /// <summary>
        /// Abyss_penumbra_one rolls back to Abyss_icarus_post: its four missions, Alexander, Pearce and Robo go, The Director goes
        /// back to the Tantalus waypoint; set 1 stays. Up again, all of it is back.
        /// </summary>
        [TestMethod]
        public void PenumbraOneRollsBackWithItsMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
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
            var up = (3, 1, 2, 2, Indicators, 8, 1, 0);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(IcarusPost);
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, IcarusIndicators, 4, 0, 1), All());
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (810006, 810007)"));
            foreach (var mission in new[] { 1420, 1319, 1333, 1432 })
                foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite" })
                    Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5' AND mission_id = {mission}"), $"{table} {mission}");
            Assert.AreEqual(2, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (510056, 510061) AND pos_x < 0"), "set 1 stays");

            world.GetService<IMigrator>().Migrate(PenumbraOne);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(appearances, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id IN (810006, 810007)"));
        }

        internal static List<(uint MissionId, Rasa.Missions.Content.MissionSceneDefinition Scene)> Scenes(WildernessRuntimeTestHarness harness) =>
            harness.World.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .ToList().Select(entry => (entry.MissionId, System.Text.Json.JsonSerializer.Deserialize<Rasa.Missions.Content.MissionSceneDefinition>(
                    entry.Bindings, Rasa.Missions.Content.MissionContentCodec.Options))).ToList();
    }
}
