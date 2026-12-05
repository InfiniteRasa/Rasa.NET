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
    /// moved to Icarus Post (Abyss_icarus_post).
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
        private const uint Walters = 810001, ColonyKing = 810002, MustangSally = 810004;
        private const uint Perry = 510052, Heard = 510056, Whitney = 510057, Stanzler = 510061, Granitour = 540031;

        internal static readonly uint[] MissionIds = { 1332, 1436, 1439, 1915 };

        /// <summary>The markers: 1332's one, 1436's two, 1439's two, 1915's one.</summary>
        internal const int Indicators = 1 + 2 + 2 + 1;

        [TestMethod]
        public void TheMissionsAreEnabledOperationalAndGivenByTheirNpcs()
        {
            // TaRapedia's givers and reward givers (1439: the client's 1439,2 talk at Stanzler); levels 44-45 (triage D7, ESTIMATE).
            var expected = new (uint Mission, uint Giver, uint Receiver, uint Level)[]
            {
                (1332, Walters, Perry, 44), (1436, Stanzler, Stanzler, 44), (1439, Stanzler, Stanzler, 45), (1915, Whitney, Whitney, 45)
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
                (1915, 19930, new (uint, uint, uint)[] { (1, 20065, 20066) })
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

            // The talks at the client's packages, variant 1: 1332,1 Perry 1364; 1439,2 Stanzler 1706.
            var talks = harness.World.Set<MissionTriggerEntry>().AsNoTracking()
                .Where(entry => entry.ContentRevision == Revision && entry.Kind == MissionTriggerKind.Conversation)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.ObjectiveId, entry.NpcPackageId, entry.PlayerFlagId))
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ObjectiveId).ToArray();
            CollectionAssert.AreEqual(new (uint, uint, uint?, uint?)[] { (1332, 1, 1364, 1), (1439, 2, 1706, 1) }, talks);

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

        /// <summary>The order: 1332, 1436 and 1915 none (1436's removed by the 2008-02-26 patch); 1439 after 1436.</summary>
        [TestMethod]
        public void TheChainFollowsTheClientsTexts()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var prerequisites = harness.World.MissionPrerequisiteEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .AsEnumerable().Select(entry => (entry.MissionId, entry.Kind, entry.RequiredMissionId, entry.RequiredMissionState)).ToArray();
            CollectionAssert.AreEqual(new (uint, MissionPrerequisiteKind, uint?, byte?)[]
            {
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
                (1915, 110000, 8800, new (uint, uint)[] { (19951, 1), (24752, 1), (33878, 1), (40005, 1) })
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
            Assert.HasCount(1 + 1 + 2 + 1, objectives, "the objectives are read");
            var missing = objectives.Where(key => !marked.Contains(key)).ToArray();
            Assert.IsEmpty(missing, string.Join(", ", missing));
        }

        /// <summary>
        /// The scenes: 1436's stinger (client item class 25912, template 110890) a 75% drop of the Granitour 540031 while 1 is
        /// open, six at most, taken at the turn-in; 1439's egg sac (25913, 110891) the Colony King's 100% drop, one, taken at the
        /// turn-in. Both the player's own, kept at an abandon. 1332 and 1915 have no scene.
        /// </summary>
        [TestMethod]
        public void TheScenesUseTheClientsItems()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scenes = Scenes(harness);
            CollectionAssert.AreEquivalent(new uint[] { 1436, 1439 }, scenes.Select(scene => scene.MissionId).ToArray(), "the scenes");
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

        /// <summary>MySQL's varchar(64): every objective, mission and marker comment and the new creatures' comments fit.</summary>
        [TestMethod]
        public void NamesAndCommentsFitSixtyFourCharacters()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var texts = harness.World.MissionObjectiveDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment)
                .Concat(harness.World.MissionContentDefinitionEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == Revision).AsEnumerable().Select(entry => entry.Comment))
                .Concat(harness.World.CreatureEntries.AsNoTracking().Where(entry => entry.Id >= 810001 && entry.Id <= 810005).AsEnumerable().Select(entry => entry.Comment))
                .ToArray();
            Assert.HasCount(5 + 4 + Indicators + 3, texts, "the texts are read");
            foreach (var text in texts)
                Assert.IsLessThanOrEqualTo(64, text?.Length ?? 0, text);
        }

        /// <summary>
        /// Abyss_icarus_post rolls back: its four missions, Walters, the Colony King and Mustang Sally go, Heard and Stanzler go back
        /// to the wormhole; the Thunderhead missions stay. Up again, all of it is back.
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
            var up = (3, 2, 3, Indicators, 4, 0, 2);
            Assert.AreEqual(up, All());

            world.GetService<IMigrator>().Migrate(Rasa.Test.Missions.Crucible.CrucibleMissionTests.Previous(world, IcarusPost));
            world.ChangeTracker.Clear();
            Assert.AreEqual((0, 0, 0, 0, 0, 2, 0), All());
            Assert.AreEqual(0, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001"));
            foreach (var table in new[] { "mission_evidence", "mission_reward_item", "mission_objective_definition", "mission_trigger", "mission_scene_binding", "mission_prerequisite" })
                Assert.AreEqual(0, Count($"SELECT COUNT(*) AS Value FROM {table} WHERE content_revision = 'abyss_1_16_5'"), table);
            Assert.IsTrue(world.MissionContentDefinitionEntries.Any(entry => entry.MissionId == ThunderheadGetOutAndStayOutV1.MissionId &&
                entry.ContentRevision == ThunderheadMissionDataV1.Revision), "the Thunderhead missions stay");

            world.GetService<IMigrator>().Migrate(IcarusPost);
            world.ChangeTracker.Clear();
            Assert.AreEqual(up, All());
            Assert.AreEqual(appearances, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 810001"));
        }

        internal static List<(uint MissionId, Rasa.Missions.Content.MissionSceneDefinition Scene)> Scenes(WildernessRuntimeTestHarness harness) =>
            harness.World.Set<MissionSceneBindingEntry>().AsNoTracking().Where(entry => entry.ContentRevision == Revision)
                .ToList().Select(entry => (entry.MissionId, System.Text.Json.JsonSerializer.Deserialize<Rasa.Missions.Content.MissionSceneDefinition>(
                    entry.Bindings, Rasa.Missions.Content.MissionContentCodec.Options))).ToList();
    }
}
