using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Navigation;
using Rasa.Packets.MapChannel.Client;
using Rasa.Structures;
using Rasa.Structures.Char;
using Rasa.Structures.World;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions
{
    using Lead = Rasa.Services.Preloader.Missions.Ashen.AshenLeadInNpcsV1;
    using Queen = Rasa.Services.Preloader.Missions.Ashen.AshenConscriptionQueenNpcsV1;
    using C = Rasa.Services.Preloader.ConscriptionFacilityContent;
    using static Wilderness.WildernessTwinPillarsTests;

    /// <summary>
    /// The Bane Conscription Facility as the design document and the wiki tell it
    /// (ConscriptionFacilityContent, ConscriptionFacility): its rows and six missions, the front
    /// field and the terminal, the bio material, the teleporter, Slocombe and the laboratory, the
    /// Atta Observatory's show, the laboratory's queen, and the Enslaver, the queen and her egg.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ConscriptionFacilityTests
    {
        private const string Migration = "20271206000000_Conscription_facility";
        private const string Previous = "20271205000000_Edmund_range_defenses";
        private const string MapName = "adv_arieki_ligo_ashendesert_baneconscriptfacility";

        private long _now = 1_000_000;

        [TestInitialize]
        public void Clock()
        {
            ConscriptionFacility.Reset();
            ConscriptionFacility.Now = () => _now;
            ConscriptionFacility.Roll = (min, max) => min;
            PlacedDestructibles.Now = () => _now;
            PlacedUsables.Now = () => _now;
        }

        [TestCleanup]
        public void Restore()
        {
            ConscriptionFacility.Reset();
            ConscriptionFacility.Now = () => Environment.TickCount64;
            ConscriptionFacility.Roll = (min, max) => Random.Shared.NextInt64(min, max + 1);
            PlacedDestructibles.Now = () => Environment.TickCount64;
            PlacedUsables.Now = () => Environment.TickCount64;
            PlacedUsables.Reset();
        }

        [TestMethod]
        public void TheFacilityHasItsPeopleItsBaneAndItsSixMissions()
        {
            using var harness = Create();
            var world = harness.World;

            foreach (var missionId in C.Missions)
            {
                Assert.IsTrue(harness.Manager.TryGetOperationalMission(missionId, out var mission), $"mission {missionId}");
                Assert.AreEqual(C.Category, mission.CategoryId);
            }

            var definitions = world.MissionContentDefinitionEntries.AsNoTracking().Where(row => row.ContentRevision == C.Revision).ToList();
            Assert.AreEqual(C.Missions.Length, definitions.Count(row => row.Enabled));
            Assert.IsTrue(definitions.Single(row => row.MissionId == C.Raid).RadioCompleteable, "radioed in");
            Assert.AreEqual(Lead.Yamamoto, definitions.Single(row => row.MissionId == C.Lockdown).GiverId);
            Assert.AreEqual(C.Peacock, definitions.Single(row => row.MissionId == C.Lockdown).ReceiverId);
            Assert.AreEqual(Lead.Yamamoto, definitions.Single(row => row.MissionId == C.WhatMakesThemTick).ReceiverId);
            Assert.AreEqual(Queen.Jawan, definitions.Single(row => row.MissionId == C.SaveTheQueen).ReceiverId);

            // Into the Lion's Den: five minutes to the arena, or the first objective fails.
            var timer = world.Set<MissionTriggerEntry>().AsNoTracking()
                .Single(row => row.ContentRevision == C.Revision && row.MissionId == C.LionsDen && row.Kind == MissionTriggerKind.TimerElapsed);
            Assert.AreEqual(C.GetToArena, timer.ObjectiveId);
            Assert.AreEqual(C.ArenaSeconds, timer.DurationSeconds);

            var packages = world.Set<NpcPackageEntry>().AsNoTracking().ToDictionary(row => row.Id, row => row.PackageId);
            foreach (var (creature, package, _) in C.Packages)
            {
                var id = creature switch { C.Yamamoto => Lead.Yamamoto, C.Jawan => Queen.Jawan, _ => creature };
                Assert.AreEqual(package, packages[id], $"creature {id}");
                if (id != creature)
                    Assert.IsFalse(packages.ContainsKey(creature), $"duplicate package on {creature}");
            }

            var creatures = world.Set<CreatureEntry>().AsNoTracking().ToDictionary(c => c.Id);
            Assert.HasCount(C.Creatures.Length, creatures.Keys.Where(id => id is >= 788000 and <= 788999).ToList());
            Assert.AreEqual(9303U, creatures[C.Yamamoto].NameId);
            Assert.AreEqual(9525U, creatures[C.Jawan].NameId);
            Assert.AreEqual(9740U, creatures[C.Peacock].NameId);
            Assert.AreEqual(9708U, creatures[C.Enslaver].NameId);
            foreach (var c in C.Creatures.Where(c => c.Faction == C.TargetCategoryRow.Hostile))
                Assert.IsTrue(creatures[c.Id].Level is >= 42 and <= 45, $"{c.Comment} level {creatures[c.Id].Level}");

            // The people's pools, two of them outside: Yamamoto in the Ashen Desert, Jawan in Thunderhead.
            var pools = world.Set<SpawnPoolEntry>().AsNoTracking().Where(pool => pool.Id >= 788000 && pool.Id <= 788999).ToList();
            Assert.HasCount(C.Pools.Length - 2, pools);
            Assert.IsFalse(pools.Any(p => p.Id == C.YamamotoPool || p.Id == C.JawanPool));
            Assert.AreEqual(C.AshenDesert, world.Set<SpawnPoolEntry>().Single(p => p.Id == Lead.Yamamoto).MapContextId);
            Assert.AreEqual(C.Thunderhead, world.Set<SpawnPoolEntry>().Single(p => p.Id == Queen.Jawan).MapContextId);
            Assert.AreEqual(C.Facility, pools.Single(pool => pool.Id == C.PeacockPool).MapContextId);

            // The seed's pools with the facility's Bane in them instead of the Ashen Desert's.
            var seeds = C.Recast.Select(r => r.Seed).ToHashSet();
            foreach (var pool in world.Set<SpawnPoolEntry>().AsNoTracking().Where(pool => C.SeedPools.Contains(pool.Id)).ToList())
                foreach (var creature in new[] { pool.Creature1Id, pool.Creature2Id, pool.Creature3Id, pool.Creature4Id, pool.Creature5Id, pool.Creature6Id })
                    Assert.IsFalse(seeds.Contains(creature), $"pool {pool.Id} still has {creature}");

            var rewards = world.Set<MissionRewardItemEntry>().AsNoTracking().Where(item => item.ContentRevision == C.Revision).ToList();
            CollectionAssert.AreEquivalent(new[] { C.ShotgunPhysical, C.PropellantFire, C.InjectionElectric, C.ShotgunEmp },
                rewards.Where(item => item.MissionId == C.BlastTheBiolab).Select(item => item.ItemTemplateId).ToArray());
            CollectionAssert.AreEquivalent(new[] { C.QueenVestV08, C.QueenVestV11, C.PolarityElectric, C.TorqueshellLaser },
                rewards.Where(item => item.MissionId == C.SaveTheQueen).Select(item => item.ItemTemplateId).ToArray());

            var markers = world.Set<MissionIndicatorEntry>().AsNoTracking().Where(row => row.ContentRevision == C.Revision).ToList();
            Assert.IsTrue(markers.All(row => row.IndicatorId > MissionIndicator.UnnamedFrom));
        }

        [TestMethod]
        public void EveryPoolAndSpotStandsOnTheGround()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            database.Context.GetService<IMigrator>().Migrate(Migration);
            var pools = database.Context.SpawnPoolEntries.AsNoTracking().Where(pool => pool.Id >= 788000 && pool.Id <= 788999).ToList();
            var meshes = new Dictionary<uint, NavMeshQuery>
            {
                [C.Facility] = TestNavMeshes.Query(NavMeshFile.PathFor(NavmeshDirectory(), MapName)),
                [C.AshenDesert] = TestNavMeshes.Query(NavMeshFile.PathFor(NavmeshDirectory(), "adv_arieki_ligo_ashendesert")),
                [C.Thunderhead] = TestNavMeshes.Query(NavMeshFile.PathFor(NavmeshDirectory(), "adv_arieki_ligo_thunderhead"))
            };

            foreach (var pool in pools)
                OnTheGround(meshes[pool.MapContextId], new Vector3((float)pool.PosX, (float)pool.PosY, (float)pool.PosZ), $"pool {pool.Id}");

            var spots = C.Canisters.Concat(C.PitDoors).Concat(C.BrannSpots).Concat(new[]
            {
                C.Arrival, C.PeacockAt, C.FieldBombAt, C.Yard, C.Terminal, C.SentientConditioning, C.BaneTeleporter, C.SlocombeAt,
                C.LabBombAt, C.AttaQueenAt, C.ArenaMark, C.PitCenter, C.SupervisorAt, C.Hall, C.EnslaverAt, C.QueenVoice, C.EggAt
            });
            foreach (var spot in spots)
                OnTheGround(meshes[C.Facility], spot, $"{spot}");

            OnTheGround(meshes[C.AshenDesert], C.YamamotoAt, "Yamamoto");
            OnTheGround(meshes[C.Thunderhead], C.JawanAt, "Jawan");
        }

        /// <summary>The front field fills the HQ's front door: the wall stands either side of its sheet, and it is open before and behind.</summary>
        [TestMethod]
        public void TheFrontFieldFillsTheDoor()
        {
            var cover = CoverMesh.Read(CoverMesh.PathFor(NavmeshDirectory(), MapName));
            var field = ForceFields.ClassOf("humgate");
            var turn = Quaternion.CreateFromYawPitchRoll(C.FrontDoorYaw, 0f, 0f);
            var chest = C.FrontDoor + new Vector3(0, 4.5f, 0);

            foreach (var side in new[] { -1f, 1f })
                Assert.IsTrue(cover.GeometryBlocks(chest, chest + Vector3.Transform(new Vector3(side * (field.Max.X + 0.6f), 0, 0), turn)),
                    $"open past the field's {(side < 0 ? "left" : "right")} edge");

            Assert.IsFalse(cover.GeometryBlocks(chest + Vector3.Transform(new Vector3(0, 0, 4f), turn), chest), "shut in front");
            Assert.IsFalse(cover.GeometryBlocks(chest + Vector3.Transform(new Vector3(0, 0, -4f), turn), chest), "shut behind");
        }

        [TestMethod]
        public void UpgradingAnAshenWorldLeavesOneFacilityAndRollbackRestoresTheOriginal()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            var ids = string.Join(", ", C.Missions);
            var active = $"SELECT COUNT(*) AS Value FROM mission_content_definition WHERE enabled = 1 AND mission_id IN ({ids})";
            const string pools = "SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (788202,788203,790003,790671)";

            for (var pass = 0; pass < 2; pass++)
            {
                migrator.Migrate(Previous);
                Assert.AreEqual(6, Count(database, active));
                Assert.AreEqual(6, Count(database, active + $" AND content_revision = '{Rasa.Services.Preloader.Missions.Ashen.AshenMissionDataV1.Revision}'"));
                Assert.AreEqual(2, Count(database, pools));

                migrator.Migrate();
                Assert.AreEqual(6, Count(database, active));
                Assert.AreEqual(6, Count(database, active + $" AND content_revision = '{C.Revision}'"));
                Assert.AreEqual(2, Count(database, pools));
                Assert.AreEqual(0, Count(database, "SELECT COUNT(*) AS Value FROM creature WHERE id IN (790662,790664,790666)"));
            }
        }

        [TestMethod]
        public void TheMigrationGoesInOnceAndDownPutsEverythingBack()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            migrator.Migrate(Previous);
            var poolsBefore = Pools(database);

            migrator.Migrate(Migration);
            Assert.AreEqual(C.Missions.Length, Count(database, $"SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = '{C.Revision}' AND enabled = 1"));
            var rows = Count(database, "SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 788000 AND 788999");
            Assert.AreEqual(C.Creatures.Length, rows);
            Assert.AreEqual(C.Pools.Length, Count(database, "SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 788000 AND 788999"));
            Assert.AreEqual(C.Actions.Length, Count(database, "SELECT COUNT(*) AS Value FROM creature_action WHERE id BETWEEN 788000 AND 788999"));
            Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN ({string.Join(", ", C.SeedPools)}) AND creature_1_Id IN " +
                $"({string.Join(", ", C.Recast.Select(r => r.Seed))})"), "the seed's Bane recast");

            foreach (var sql in C.Up().Where(sql => !sql.StartsWith("INSERT INTO mission") && !sql.StartsWith("UPDATE mission")))
                database.Context.Database.ExecuteSqlRaw(sql);
            Assert.AreEqual(rows, Count(database, "SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 788000 AND 788999"), "guarded");

            migrator.Migrate(Previous);
            foreach (var table in new[] { "creature", "creature_action", "creature_stat", "creature_appearance", "spawnpool", "npc_package" })
                Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM {table} WHERE id BETWEEN 788000 AND 788999"), table);
            Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = '{C.Revision}'"));
            var poolsAfter = Pools(database);
            CollectionAssert.AreEquivalent(poolsBefore.Keys.ToList(), poolsAfter.Keys.ToList());
            foreach (var (id, before) in poolsBefore)
                Assert.AreEqual(before, poolsAfter[id], $"pool {id}");

            migrator.Migrate(Migration);
            Assert.AreEqual(C.Missions.Length, Count(database, $"SELECT COUNT(*) AS Value FROM mission_content_definition WHERE content_revision = '{C.Revision}' AND enabled = 1"));
        }

        /// <summary>Yamamoto sends a player to Peacock; Peacock's Detonator takes the front field down; the terminal; radioed in.</summary>
        [TestMethod]
        public void PeacocksDetonatorTakesTheFieldDownAndTheTerminalStandsTheAlarmDown()
        {
            using var harness = Create();
            var yamamoto = Put(harness, Lead.Yamamoto, C.PeacockAt + new Vector3(6, 0, 0));
            Accept(harness, yamamoto, C.Lockdown);
            var peacock = Put(harness, C.Peacock, C.PeacockAt);
            Talk(harness, peacock, C.Lockdown, C.Rendezvous);
            Reward(harness, peacock, C.Lockdown, null, null, C.LockdownExperience, (int)C.LockdownCredits);

            Work(harness);
            var field = ConscriptionFacility.FieldOf(harness.Map);
            Assert.IsNotNull(field);
            Assert.IsTrue(field.Sealed && !field.IsDestroyed);
            Assert.IsTrue(ForceFields.StopsPlayer(harness.Map, C.FrontDoor + new Vector3(0, 1.5f, -3f), C.FrontDoor + new Vector3(0, 1.5f, 3f)), "shut");

            Accept(harness, peacock, C.Raid);
            Work(harness);
            Assert.AreEqual(1U, Count(harness, C.DetonatorClass), "Peacock hands one over");
            Work(harness);
            Assert.AreEqual(1U, Count(harness, C.DetonatorClass), "once");

            var bomb = ConscriptionFacility.FieldBombOf(harness.Map);
            Use(harness, bomb.Object);
            Assert.AreEqual(0U, Count(harness, C.DetonatorClass), "the bomb takes it");
            Assert.AreEqual(UseObjectState.BombStateArmed, bomb.State);
            _now += 10_000;
            PlacedUsables.Worker(harness.Map);
            Work(harness);
            Assert.IsTrue(ConscriptionFacility.FieldDown(harness.Map));
            Assert.IsTrue(field.IsDestroyed);
            Assert.IsFalse(ForceFields.StopsPlayer(harness.Map, C.FrontDoor + new Vector3(0, 1.5f, -3f), C.FrontDoor + new Vector3(0, 1.5f, 3f)), "open");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.Raid, C.BombField));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, C.Raid, C.HackTerminal));

            var terminal = harness.Map.DynamicObjects.Single(obj => (uint)obj.EntityClassId == C.KeyboardClass);
            Assert.AreEqual(C.TerminalPackage, terminal.MissionConversation.NpcPackageId);
            Converse(harness, terminal, C.Raid, C.HackTerminal);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.Raid, C.HackTerminal));
            Assert.IsTrue(harness.Client.Player.Missions[C.Raid].Completeable);
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, C.Raid, null, null), "radioed in");
            harness.Drain();

            // A new copy: the field is down for a member who has done it.
            ConscriptionFacility.Reset();
            Work(harness);
            Assert.IsTrue(ConscriptionFacility.FieldDown(harness.Map));
        }

        /// <summary>By radio: the materials, the teleporter and Slocombe, his bomb in the Atta Laboratory; radioed in.</summary>
        [TestMethod]
        public void SlocombesBombBlastsTheBiolab()
        {
            using var harness = Create();
            Completed(harness, C.Lockdown);
            Completed(harness, C.Raid);
            harness.Manager.OfferAfterTurnIn(harness.Client, C.Raid);
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, C.BlastTheBiolab), "Blast the Biolab by radio");
            harness.Drain();
            Work(harness);
            Assert.IsTrue(ConscriptionFacility.FieldDown(harness.Map), "Raid done: the field is down");

            var teleporter = harness.Map.DynamicObjects.Single(obj => (uint)obj.EntityClassId == C.TeleporterClass);
            Assert.AreEqual(PlayerMessage.PmMissingReqItem, ConscriptionFacility.Refusal(harness.Client, teleporter), "for after the materials");

            for (var i = 0; i < C.BioWanted; i++)
                Give(harness, C.BioTemplate);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.BlastTheBiolab, C.BioMaterials));
            Assert.AreEqual(PlayerMessage.PmMissingReqItem, ConscriptionFacility.Refusal(harness.Client, teleporter), "the parts too");
            for (var i = 0; i < C.PartsWanted; i++)
                Give(harness, C.PartsTemplate);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.BlastTheBiolab, C.MachineParts));
            Assert.IsNull(ConscriptionFacility.Refusal(harness.Client, teleporter));

            Use(harness, teleporter);
            Work(harness);
            Assert.IsTrue(ConscriptionFacility.TeleporterOn(harness.Map));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.BlastTheBiolab, C.Teleporter));
            var slocombe = ConscriptionFacility.SlocombeOf(harness.Map);
            Assert.IsNotNull(slocombe);
            Assert.IsTrue(slocombe.ImmuneToAllDamage);
            Assert.AreEqual(PlayerMessage.PmUseObjectNotUsable, ConscriptionFacility.Refusal(harness.Client, teleporter), "once");

            Talk(harness, slocombe, C.BlastTheBiolab, C.GiveMaterials);
            Assert.AreEqual(0U, Count(harness, C.BioClass), "Slocombe has them");
            Assert.AreEqual(0U, Count(harness, C.PartsClass));
            Work(harness);
            Assert.AreEqual(1U, Count(harness, C.DetonatorClass), "and hands his bomb over");

            var canisters = ConscriptionFacility.CanistersOf(harness.Map);
            Assert.HasCount(C.Canisters.Length, canisters);
            Use(harness, ConscriptionFacility.LabBombOf(harness.Map).Object);
            _now += 10_000;
            PlacedUsables.Worker(harness.Map);
            Work(harness);
            Assert.IsTrue(ConscriptionFacility.LabDestroyed(harness.Map));
            Assert.IsTrue(canisters.All(canister => canister.IsDown));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.BlastTheBiolab, C.BlastLab));
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, C.BlastTheBiolab, 0, null), "radioed in");
            harness.Drain();
            Assert.AreEqual(1L, Held(harness, C.ShotgunPhysical));

            // Long after, the canisters are still down.
            _now += 3_600_000;
            PlacedDestructibles.Worker(harness.Map);
            Work(harness);
            Assert.IsTrue(canisters.All(canister => canister.IsDown));
        }

        /// <summary>By radio: the Observatory reached; the pit's Atta dead saves Humphries, the Brann lost to the clock; Humphries heard; radioed in.</summary>
        [TestMethod]
        public void HumphriesSavedTheBrannLost()
        {
            using var harness = LionsDen();
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Show.Waiting, ConscriptionFacility.ShowOf(harness.Map), "nobody there yet");

            harness.MoveTo(C.ArenaMark);
            Work(harness);
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Show.Running, ConscriptionFacility.ShowOf(harness.Map));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.LionsDen, C.GetToArena));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, C.LionsDen, C.Master), "the hidden master objective");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, C.LionsDen, C.HelpHumphries));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, C.LionsDen, C.HelpBrann));

            var humphries = ConscriptionFacility.HumphriesOf(harness.Map);
            Assert.IsNotNull(humphries);
            Assert.IsTrue(humphries.ImmuneToAllDamage);
            Assert.HasCount(C.PitDoors.Length, ConscriptionFacility.PitAttaOf(harness.Map));
            Assert.HasCount(3, ConscriptionFacility.GuardsOf(harness.Map));
            Assert.HasCount(C.BrannSpots.Length - 1, ConscriptionFacility.BrannOf(harness.Map));
            Assert.IsNotNull(ConscriptionFacility.LukazOf(harness.Map));

            KillAll(harness, ConscriptionFacility.PitAttaOf(harness.Map));
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Outcome.Saved, ConscriptionFacility.OutcomesOf(harness.Map).Humphries);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.LionsDen, C.HelpHumphries));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, C.LionsDen, C.SpeakHumphries));

            Work(harness, ConscriptionFacility.ShowMs);
            Assert.AreEqual(ConscriptionFacility.Outcome.Lost, ConscriptionFacility.OutcomesOf(harness.Map).Brann);
            Assert.AreEqual(ConscriptionFacility.Show.Over, ConscriptionFacility.ShowOf(harness.Map));
            Assert.IsNull(ConscriptionFacility.LukazOf(harness.Map), "taken away");
            Assert.HasCount(0, ConscriptionFacility.BrannOf(harness.Map));
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, C.LionsDen, C.HelpBrann));
            Assert.AreEqual(MissionState.Active, harness.Client.Player.Missions[C.LionsDen].State, "one lost is not the mission lost");

            Talk(harness, humphries, C.LionsDen, C.SpeakHumphries);
            Work(harness);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.LionsDen, C.Master));
            Assert.IsTrue(harness.Client.Player.Missions[C.LionsDen].Completeable);
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, C.LionsDen, 0, null), "radioed in");
            harness.Drain();
            Assert.AreEqual(1L, Held(harness, C.MotorAssistHelmet));
        }

        /// <summary>The Brann's guards dead saves them; Lukaz heard, three of his men follow and fight; Humphries lost.</summary>
        [TestMethod]
        public void TheBrannSavedAndThreeFollow()
        {
            using var harness = LionsDen();
            harness.MoveTo(C.BrannCorridor + new Vector3(0, 0, 4));
            Work(harness);
            Work(harness);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.LionsDen, C.GetToArena), "the corridor is the arena too");

            KillAll(harness, ConscriptionFacility.GuardsOf(harness.Map));
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Outcome.Saved, ConscriptionFacility.OutcomesOf(harness.Map).Brann);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.LionsDen, C.HelpBrann));

            Work(harness, ConscriptionFacility.ShowMs);
            Assert.AreEqual(ConscriptionFacility.Outcome.Lost, ConscriptionFacility.OutcomesOf(harness.Map).Humphries);
            Assert.IsNull(ConscriptionFacility.HumphriesOf(harness.Map));
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, C.LionsDen, C.HelpHumphries));

            Talk(harness, ConscriptionFacility.LukazOf(harness.Map), C.LionsDen, C.SpeakLukaz);
            Work(harness);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.LionsDen, C.Master));
            var following = ConscriptionFacility.FollowingOf(harness.Map);
            Assert.HasCount(ConscriptionFacility.Followers, following);
            Assert.IsTrue(following.All(brann => brann.MasterEntityId == harness.Client.Player.EntityId && !brann.ImmuneToAllDamage));
            Assert.IsTrue(ConscriptionFacility.BrannOf(harness.Map).Except(following).All(brann => brann.ImmuneToAllDamage), "the rest stay out of it");
        }

        /// <summary>Both groups lost fails the hidden master objective, and the mission.</summary>
        [TestMethod]
        public void BothLostFailsTheMission()
        {
            using var harness = LionsDen();
            harness.MoveTo(C.ArenaMark);
            Work(harness);
            Work(harness, ConscriptionFacility.ShowMs);
            Work(harness);
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, C.LionsDen, C.HelpHumphries));
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, C.LionsDen, C.HelpBrann));
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, C.LionsDen, C.Master));
            Assert.AreNotEqual(MissionState.Active, harness.Client.Player.Missions.TryGetValue(C.LionsDen, out var log) ? log.State : MissionState.Failed);
        }

        /// <summary>By radio: eight Enraged Atta, the laboratory's queen dead and her DNA taken from her body; Yamamoto takes it.</summary>
        [TestMethod]
        public void TheLaboratorysQueenAndHerDna()
        {
            using var harness = Create();
            CompletedUpTo(harness, C.LionsDen);
            harness.Manager.OfferAfterTurnIn(harness.Client, C.LionsDen);
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, C.WhatMakesThemTick), "What Makes Them Tick by radio");
            harness.Drain();
            Work(harness);

            for (var i = 0; i < C.EnragedAttaWanted; i++)
                WildernessDaghdasUrnTests.Kill(harness, Put(harness, C.EnragedAtta, C.Laboratory + new Vector3(i, 0, 0)));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.WhatMakesThemTick, C.KillEnragedAtta));

            var sample = ConscriptionFacility.SampleOf(harness.Map);
            Assert.IsNotNull(sample);
            Assert.IsFalse(sample.IsEnabled, "nothing to take while she has not been seen");
            var queen = Put(harness, C.AttaQueen, C.AttaQueenAt);
            Work(harness);
            Assert.IsFalse(sample.IsEnabled, "she lives");
            WildernessDaghdasUrnTests.Kill(harness, queen);
            Work(harness);
            Assert.IsTrue(sample.IsEnabled);
            Assert.AreEqual(C.QueenPackage, sample.MissionConversation.NpcPackageId);
            Converse(harness, sample, C.WhatMakesThemTick, C.KillAttaQueen);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.WhatMakesThemTick, C.KillAttaQueen));
            Assert.IsTrue(harness.Client.Player.Missions[C.WhatMakesThemTick].Completeable);

            var yamamoto = Put(harness, Lead.Yamamoto, C.Laboratory + new Vector3(6, 0, 6));
            Reward(harness, yamamoto, C.WhatMakesThemTick, null, null, C.TickExperience, (int)C.TickCredits);
        }

        /// <summary>
        /// By radio: Information Extraction brings Xahn; his lightning on the unguarded egg, none
        /// while it is guarded; dead, the queen heard and released, the egg secured; Yamamoto, then
        /// Jawan, who takes it.
        /// </summary>
        [TestMethod]
        public void TheEnslaverTheQueenAndHerEgg()
        {
            using var harness = SaveTheQueen();
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Fight.Idle, ConscriptionFacility.FightOf(harness.Map));
            var device = ConscriptionFacility.DeviceOf(harness.Map);
            Assert.AreEqual(ConscriptionFacility.DeviceRaised, device.StateId);
            Assert.IsFalse(ConscriptionFacility.QueenVoiceOf(harness.Map).IsEnabled);

            harness.MoveTo(C.EggAt + new Vector3(2, 0, 0));
            Work(harness);
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Fight.Fighting, ConscriptionFacility.FightOf(harness.Map));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.SaveTheQueen, C.GoToExtraction));
            var enslaver = ConscriptionFacility.EnslaverOf(harness.Map);
            Assert.IsNotNull(enslaver);
            var egg = ConscriptionFacility.EggOf(harness.Map);
            Assert.IsNotNull(egg);
            var whole = egg.HitPoints;

            // Guarded, the egg takes nothing; left, it does.
            Work(harness, ConscriptionFacility.EggHitEveryMs);
            Assert.AreEqual(whole, egg.HitPoints, "guarded");
            harness.MoveTo(C.EnslaverAt);
            Work(harness, ConscriptionFacility.EggHitEveryMs);
            Assert.IsLessThan(whole, egg.HitPoints, "struck");

            // One member alone is never caged.
            Work(harness, ConscriptionFacility.CageEveryMs);
            Assert.IsTrue(ConscriptionFacility.CaptivesOf(harness.Map).All(captive => captive == 0));

            WildernessDaghdasUrnTests.Kill(harness, enslaver);
            Work(harness);
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Fight.Won, ConscriptionFacility.FightOf(harness.Map));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.SaveTheQueen, C.ProtectEgg));
            Assert.AreEqual(ConscriptionFacility.DeviceLowered, device.StateId);

            Assert.AreEqual(PlayerMessage.PmUseObjectNotUsable, ConscriptionFacility.Refusal(harness.Client, device), "heard first");
            var voice = ConscriptionFacility.QueenVoiceOf(harness.Map);
            Assert.IsTrue(voice.IsEnabled);
            Converse(harness, voice, C.SaveTheQueen, C.InteractQueen);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.SaveTheQueen, C.InteractQueen));

            Assert.IsNull(ConscriptionFacility.Refusal(harness.Client, device));
            Use(harness, device, C.QueenVoice);
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Fight.Released, ConscriptionFacility.FightOf(harness.Map));
            Assert.AreEqual(ConscriptionFacility.DeviceDead, device.StateId);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.SaveTheQueen, C.EndSuffering));

            var eggVoice = ConscriptionFacility.EggVoiceOf(harness.Map);
            Assert.IsTrue(eggVoice.IsEnabled);
            Converse(harness, eggVoice, C.SaveTheQueen, C.SecureEgg);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, C.SaveTheQueen, C.SecureEgg));

            var yamamoto = Put(harness, Lead.Yamamoto, C.Hall + new Vector3(4, 0, 0));
            Talk(harness, yamamoto, C.SaveTheQueen, C.ToYamamoto);
            var jawan = Put(harness, Queen.Jawan, C.Hall + new Vector3(-4, 0, 0));
            Talk(harness, jawan, C.SaveTheQueen, C.ToJawan);
            Assert.IsTrue(harness.Client.Player.Missions[C.SaveTheQueen].Completeable);
            Reward(harness, jawan, C.SaveTheQueen, 0, C.QueenVestV08, C.QueenExperience, (int)C.QueenCredits);
        }

        /// <summary>The egg broken fails the objective; Xahn withdraws; a minute later the egg is whole and the hall waits again.</summary>
        [TestMethod]
        public void TheEggBrokenFailsItAndTheHallIsSetAgain()
        {
            using var harness = SaveTheQueen();
            harness.MoveTo(C.EnslaverAt);
            Work(harness);
            Work(harness);
            var enslaver = ConscriptionFacility.EnslaverOf(harness.Map);
            Assert.IsNotNull(enslaver);
            var egg = ConscriptionFacility.EggOf(harness.Map);

            for (var i = 0; i < ConscriptionFacility.EggHits && !egg.IsDown; i++)
                Work(harness, ConscriptionFacility.EggHitEveryMs);
            Assert.IsTrue(egg.IsDown, "broken");
            Work(harness);
            Assert.AreEqual(ConscriptionFacility.Fight.Idle, ConscriptionFacility.FightOf(harness.Map));
            Assert.IsNull(ConscriptionFacility.EnslaverOf(harness.Map), "withdrawn");
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, C.SaveTheQueen, C.ProtectEgg));

            Work(harness, ConscriptionFacility.ResetMs);
            Assert.IsFalse(egg.IsDown, "whole again");
        }

        #region Helpers

        private static void OnTheGround(NavMeshQuery mesh, Vector3 at, string what)
        {
            var ground = mesh.Nearest(at);
            Assert.IsTrue(ground.HasValue, $"{what} off the ground");
            Assert.IsLessThan(0.6f, Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(ground.Value.X, ground.Value.Z)), $"{what} over walkable ground");
            Assert.IsLessThan(1.2f, Math.Abs(ground.Value.Y - at.Y), $"{what}: the ground {ground.Value.Y - at.Y} m from it");
        }

        private static long Count(Rasa.Test.Database.OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.SqlQueryRaw<long>(sql).ToArray().Single();

        private static uint Count(WildernessRuntimeTestHarness harness, uint classId) =>
            InventoryManager.Instance.CountItemsByClass(harness.Client, (EntityClasses)classId, includeMissionItems: true);

        private static Dictionary<uint, string> Pools(Rasa.Test.Database.OrdinaryLootTestDatabase database) =>
            database.Context.SpawnPoolEntries.AsNoTracking().Where(p => p.MapContextId == C.Facility).ToList()
                .ToDictionary(p => p.Id, p => $"{p.PosX:F2} {p.PosY:F2} {p.PosZ:F2} {p.Rotation:F2} {p.Creature1Id} {p.Creature2Id} " +
                    $"{p.Creature3Id} {p.Creature4Id} {p.Creature5Id} {p.Creature6Id}");

        private static WildernessRuntimeTestHarness Create()
        {
            var harness = WildernessRuntimeTestHarness.Create(mapContextId: C.Facility);
            try
            {
                using (var unit = harness.CreateChar())
                    unit.ExecuteTransaction(() => unit.CharacterStartingExperience.Add(
                        new CharacterStartingExperienceEntry(harness.Client.Player.Id, C.Revision, CharacterStartingExperienceState.Skipped)));
                harness.Client.Player.StartingExperienceCompleted = true;
                harness.Drain();
                harness.MoveTo(C.Arrival);
                return harness;
            }
            catch
            {
                harness.Dispose();
                throw;
            }
        }

        private WildernessRuntimeTestHarness LionsDen()
        {
            var harness = Create();
            CompletedUpTo(harness, C.BlastTheBiolab);
            harness.Manager.OfferAfterTurnIn(harness.Client, C.BlastTheBiolab);
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, C.LionsDen), "Into the Lion's Den by radio");
            harness.Drain();
            return harness;
        }

        private WildernessRuntimeTestHarness SaveTheQueen()
        {
            var harness = Create();
            CompletedUpTo(harness, C.LionsDen);
            harness.Manager.OfferAfterTurnIn(harness.Client, C.LionsDen);
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, C.SaveTheQueen), "Save the Queen by radio");
            harness.Drain();
            return harness;
        }

        /// <summary>The missions before and including this one, in their order, done.</summary>
        private static void CompletedUpTo(WildernessRuntimeTestHarness harness, uint last)
        {
            foreach (var missionId in new[] { C.Lockdown, C.Raid, C.BlastTheBiolab, C.LionsDen })
            {
                Completed(harness, missionId);
                if (missionId == last)
                    return;
            }
        }

        private static MissionObjectiveState Objective(WildernessRuntimeTestHarness harness, uint missionId, uint objectiveId) =>
            harness.Client.Player.Missions.TryGetValue(missionId, out var log) && log.Objectives.TryGetValue(objectiveId, out var objective)
                ? objective.State
                : MissionObjectiveState.NotAssigned;

        private static Creature Put(WildernessRuntimeTestHarness harness, uint dbId, Vector3 position)
        {
            var creature = CreatureManager.Instance.CreateCreature(dbId, null);
            CreatureManager.Instance.SetLocation(creature, NavMeshManager.SnapToGround(harness.Map, position), 0, harness.Map.MapInfo.MapContextId);
            CellManager.Instance.AddToWorld(harness.Map, creature);
            return creature;
        }

        private void Work(WildernessRuntimeTestHarness harness, long milliseconds = 100)
        {
            _now += milliseconds;
            ConscriptionFacility.Worker(harness.Map);
            harness.Drain();
        }

        private static void KillAll(WildernessRuntimeTestHarness harness, IEnumerable<Creature> creatures)
        {
            var at = harness.Client.Player.Position;

            foreach (var creature in creatures.ToList())
                WildernessDaghdasUrnTests.Kill(harness, creature);

            harness.MoveTo(at);
        }

        private static void Give(WildernessRuntimeTestHarness harness, uint template)
        {
            var item = ItemManager.Instance.CreateFromTemplateId(template, 1);
            Assert.IsNotNull(InventoryManager.Instance.GrantItemToInventory(harness.Client, item), $"template {template}");
            harness.Drain();
        }

        private static void Use(WildernessRuntimeTestHarness harness, DynamicObject obj, Vector3? from = null)
        {
            harness.MoveTo(from ?? obj.Position + new Vector3(1, 0, 0));
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = obj.EntityId,
                ActionId = ActionId.UseObject,
                ActionArgId = DynamicObjectManager.FootlockerUseArgId
            });
            ActorActionManager.Instance.DoWork(harness.Map, 10000);
            harness.Drain();
        }

        /// <summary>An object's conversation opened and its objective done, as the client asks it.</summary>
        private static void Converse(WildernessRuntimeTestHarness harness, DynamicObject obj, uint missionId, uint objectiveId)
        {
            var npcs = new NpcManager(harness, harness.Manager);
            harness.MoveTo(obj.Position + new Vector3(2, 0, 0));
            harness.Drain();
            npcs.RequestNpcConverse(harness.Client, new RequestNPCConversePacket { EntityId = obj.EntityId, ActionId = ActionId.Converse, ActionArgId = 1 });
            npcs.CompleteNPCObjective(harness.Client, new CompleteNPCObjectivePacket
            {
                EntityId = obj.EntityId, MissionId = missionId, ObjectiveId = objectiveId, PlayerFlagId = 1
            });
            harness.Drain();
        }

        private static void Completed(WildernessRuntimeTestHarness harness, uint missionId)
        {
            using var unit = harness.CreateChar();
            unit.ExecuteTransaction(() => unit.CharacterMissions.Runtime.Archive(
                new CharacterMissionEntry(harness.Client.Player.Id, missionId, (uint)MissionState.Completed)
                {
                    AssignmentId = Guid.NewGuid().ToString("N"),
                    Generation = 1,
                    ContentRevision = C.Revision
                }, harness.UtcNow));
            harness.Client.Player.MissionHistory[missionId] = MissionState.Completed;
            harness.Client.Player.MissionSuccessHistory.Add(missionId);
        }

        private static string NavmeshDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "navmesh")))
                directory = directory.Parent;

            Assert.IsNotNull(directory, "navmesh not found");
            return Path.Combine(directory.FullName, "navmesh");
        }

        #endregion
    }
}
