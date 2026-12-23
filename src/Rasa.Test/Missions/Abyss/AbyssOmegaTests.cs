using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.Mission.Server;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;
using Microsoft.EntityFrameworkCore;
using Rasa.Game.Missions.Content;
using Rasa.Missions.Runtime;
using Rasa.Packets.MapChannel.Client;
using Rasa.Packets.MapChannel.Server;
using Rasa.Structures.World;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static AbyssRuntime;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;
    using static AbyssInstance;
    using E = MarshesEscortsTests;
    using I = AshenIndraFacilityTests;

    [TestClass, DoNotParallelize]
    public class AbyssOmegaTests
    {
        [TestInitialize] public void Clock() => PlateauGiantKillerSquadTests.UseClock();
        [TestCleanup] public void Restore()
        {
            PlacedUsables.Reset();
            PlateauGiantKillerSquadTests.RestoreClock();
        }

        [TestMethod]
        public void SiloLiftStaysInTheSquadCopyBothWays() =>
            AbyssGarrisonTests.CheckPassages(2203, (895, 896), (896, 895));

        private static MapChannel ClearedLabs(WildernessRuntimeTestHarness h)
        {
            AbyssIcarusTests.SeedCompleted(h, 1342);
            return Enter(h, 2203);
        }

        private static Creature Take(WildernessRuntimeTestHarness h, MapChannel copy, uint giver, uint id)
        {
            var npc = Npc(copy, giver);
            Assert.HasCount(4, R.Offer(h, npc, id).SelectableReward);
            Accept(h, npc, id);
            h.Manager.Scenes.Resume(h.Client);
            Tick(h, copy);
            return npc;
        }

        private static void Tick(WildernessRuntimeTestHarness h, MapChannel map)
        {
            E.Tick(h, map, 250);
            E.Tick(h, map, 250);
            OmegaLabs.Worker(map, h.Manager);
        }

        [TestMethod]
        public void SectionFiveControlsTheEntranceAndTheThreeOffersButNeverTheExit()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            h.Client.AccountEntry.Level = 0;
            Assert.IsFalse(OmegaLabs.Cleared(h.Client.Player));
            Assert.IsFalse(OmegaLabs.MayEnter(h.Client, 2203));
            Assert.IsTrue(OmegaLabs.MayEnter(h.Client, 2028));
            Assert.IsTrue(OmegaLabs.MayEnter(h.Client, 2155));
            h.Client.AccountEntry.Level = (byte)GmLevel.GameMaster;
            Assert.IsTrue(OmegaLabs.MayEnter(h.Client, 2203));
            var copy = Enter(h, 2203);
            h.Client.AccountEntry.Level = 0;
            var rudoy = Npc(copy, 810080);
            var garrett = Npc(copy, 810081);
            void Offers(bool cleared)
            {
                Assert.AreEqual(cleared, PlateauRetreadCampTests.Offers(h, rudoy, 1943));
                Assert.AreEqual(cleared, PlateauRetreadCampTests.Offers(h, garrett, 1946));
                Assert.AreEqual(cleared, PlateauRetreadCampTests.Offers(h, garrett, 1948));
                Assert.IsFalse(PlateauRetreadCampTests.Offers(h, garrett, 1950));
                Assert.IsFalse(h.Manager.TryAcceptRadioMission(h.Client, 1950));
            }
            Offers(false);
            AbyssIcarusTests.SeedCompleted(h, 1342);
            Assert.IsTrue(OmegaLabs.MayEnter(h.Client, 2203));
            Offers(true);
            Assert.AreEqual(2028U, Leave(h, 2203).MapInfo.MapContextId);
        }

        [TestMethod]
        public void FiveDifferentDatabasesMayBeReadInAnyOrderAndRemainReadAfterReconnect()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            var rudoy = Take(h, copy, 810080, 1943);
            foreach (var n in new[] { 4U, 1U, 5U, 2U, 3U })
            {
                Assert.IsFalse(h.Client.Player.Missions[1943].Completeable);
                var role = $"database-{n}";
                var terminal = P.SceneObject(h, copy, 1943, role);
                Assert.AreEqual(11143U, (uint)terminal.EntityClassId);
                Assert.AreEqual(330U, terminal.NameOverrideId);
                UseTerminal(h, copy, 1943, role, n);
                if (n == 1)
                    I.Restart(h, copy, 1943);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1943, n));
            }
            Assert.IsTrue(h.Client.Player.Missions[1943].Completeable);
            FailedTurnInPaysNothing(h, rudoy, 1943, 0);
            TurnIn(h, rudoy, 1943, 130000, 10000);
        }

        [TestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(true, true)]
        public void WaysAndMeansOnlyPaysForRebootsSavedOnThisAssignment(bool holding, bool silo)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            var garrett = Take(h, copy, 810081, 1946);
            var before = h.Context.ReadRewardTotals();
            var expected = 10000U;
            uint Preview() => h.Manager.BuildStatusSnapshot(h.Client.Player)[1946].MissionConstantData
                .RewardInfo.FixedReward.Credits[CurencyType.Credits];
            void Reboot(uint n)
            {
                var role = $"network-{n}";
                var computer = P.SceneObject(h, copy, 1946, role);
                Assert.AreEqual(332U, computer.NameOverrideId);
                Assert.AreEqual(UseObjectState.TsState0, computer.StateId);
                TryOtherFloor(h, copy, 1946, role);
                Use(h, copy, 1946, role);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1946, n));
                Assert.AreEqual(UseObjectState.TsState1, P.SceneObject(h, copy, 1946, role).StateId);
                if (n > 5)
                    expected += 50000;
                Assert.AreEqual(expected, Preview());
                Assert.AreEqual(before, h.Context.ReadRewardTotals());
            }
            Assert.AreEqual(10000U, Preview());
            if (holding)
            {
                Reboot(6);
                I.Restart(h, copy, 1946);
                Assert.AreEqual(60000U, Preview());
                Use(h, copy, 1946, "network-6");
                Assert.AreEqual(60000U, Preview(), "duplicate reboot");
            }
            foreach (var n in new[] { 5U, 1U, 4U, 2U, 3U })
            {
                Assert.IsFalse(h.Client.Player.Missions[1946].Completeable);
                Reboot(n);
            }
            Assert.IsTrue(h.Client.Player.Missions[1946].Completeable);
            if (silo)
                Reboot(7);
            Assert.IsTrue(h.Manager.TryGetRewardInfo(1946, out var original));
            Assert.AreEqual(10000U, original.FixedReward.Credits[CurencyType.Credits], "shared catalogue reward");
            Assert.IsTrue(h.Manager.TryGetRewardInfo(1946, out var earned, h.Client.Player.Missions[1946]));
            Assert.AreEqual(expected, earned.FixedReward.Credits[CurencyType.Credits]);
            FailedTurnInPaysNothing(h, garrett, 1946, 0);
            Assert.AreEqual(expected, Preview());
            TurnIn(h, garrett, 1946, 130000, expected);
        }

        [TestMethod]
        public void ReacceptingWaysAndMeansDoesNotCarryOverPreviousBonuses()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            Take(h, copy, 810081, 1946);
            Use(h, copy, 1946, "network-7");
            var old = h.Client.Player.Missions[1946].AssignmentId;
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1946));
            Tick(h, copy);
            var garrett = Take(h, copy, 810081, 1946);
            Assert.AreNotEqual(old, h.Client.Player.Missions[1946].AssignmentId);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1946, 7));
            foreach (var n in Enumerable.Range(1, 5))
                Use(h, copy, 1946, $"network-{n}");
            TurnIn(h, garrett, 1946, 130000, 10000);
        }

        [TestMethod]
        public void BonusMetadataRequiresVisibleOptionalObjectivesAndABoundedTotal()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var scene = AbyssMissionTests.Scenes(h).Single(pair => pair.MissionId == 1946).Scene;
            Assert.IsTrue(h.Manager.TryGetOperationalMission(1946, out var mission));
            var reward = new MissionRewardDefinition(1, new Dictionary<CurencyType, int> { [CurencyType.Credits] = 10000 }, [], []);
            void Check() => MissionSceneValidation.ValidateCreditBonuses(mission, scene, reward);
            Check();
            foreach (var (id, amount) in new[] { (1U, 1U), (8U, 1U), (6U, 0U), (7U, (uint)int.MaxValue - 9999) })
            {
                scene.ObjectiveCreditBonuses = new() { [id] = amount };
                Assert.ThrowsExactly<MissionRuleException>(Check);
            }
            scene.ObjectiveCreditBonuses = new() { [6] = 100U };
            scene.HiddenObjectiveIds = [6];
            Assert.ThrowsExactly<MissionRuleException>(Check);
        }

        private static void Kill(WildernessRuntimeTestHarness h, MapChannel copy, Creature enemy)
        {
            h.MoveTo(enemy.Position + Vector3.UnitZ);
            AshenScavengerTests.KillForGood(h, copy, enemy);
            Tick(h, copy);
        }

        [TestMethod]
        public void SquadMembersShareTheOfficeFightOnlyAfterTheirOwnConversation()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            var garrett = Take(h, copy, 810081, 1948);
            using var mate = new I.SquadMate(h, copy, garrett, 1948, [1342]);
            using var visitor = new I.SquadMate(h, copy, garrett, 1948, [1342], 3);
            var doctor = Npc(copy, 510062);
            Talk(h, doctor, 1948, 2);
            Tick(h, copy);
            var mutant = Alive(copy).Single(c => c.DbId == 810083);
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(h.Client, doctor, h.Manager));
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(mate.Client, doctor, h.Manager));
            mate.Beside(doctor.Position);
            visitor.Beside(doctor.Position);
            Assert.IsTrue(h.Manager.CompleteOfferedObjective(mate.Client, doctor.EntityId, 1948, 2, 1));
            Tick(h, copy);
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(mate.Client, doctor, h.Manager));
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(visitor.Client, doctor, h.Manager));
            Assert.AreSame(mutant, Alive(copy).Single(c => c.DbId == 810083));
            Assert.AreEqual(4, Alive(copy).Count(c => c.DbId == 810084));
            Kill(h, copy, mutant);
            Assert.IsTrue(h.Client.Player.Missions[1948].Completeable);
            Assert.IsTrue(mate.Client.Player.Missions[1948].Completeable);
            Assert.AreEqual(MissionObjectiveState.Incomplete, visitor.Of(2));
            Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810084));
            Assert.IsTrue(h.Manager.CompleteOfferedObjective(visitor.Client, doctor.EntityId, 1948, 2, 1));
            Tick(h, copy);
            Assert.IsFalse(visitor.Client.Player.Missions[1948].Completeable);
            Assert.AreNotSame(mutant, Alive(copy).Single(c => c.DbId == 810083));
        }

        [TestMethod]
        public void AFailedVictorySaveRetriesWithoutSpawningAnotherDoctor()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            Take(h, copy, 810081, 1948);
            Talk(h, Npc(copy, 510062), 1948, 2);
            Tick(h, copy);
            var mutant = Alive(copy).Single(c => c.DbId == 810083);
            AshenScavengerTests.KillForGood(h, copy, mutant);
            var attempted = false;
            h.Context.BeforeSave = _ =>
            {
                attempted = true;
                throw new DbUpdateException("Injected office victory save failure.");
            };
            try
            {
                OmegaLabs.Worker(copy, h.Manager);
            }
            finally
            {
                h.Context.BeforeSave = null;
            }
            Assert.IsTrue(attempted);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1948, 3));
            Assert.IsFalse(Alive(copy).Any(c => c.DbId is 810083 or 810084));
            Tick(h, copy);
            Assert.IsTrue(h.Client.Player.Missions[1948].Completeable);
            Assert.IsFalse(Alive(copy).Any(c => c.DbId is 810083 or 810084));
        }

        [TestMethod]
        public void LeavingAnEmptyOfficeDespawnsTheFightAndReentryRestartsIt()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            Take(h, copy, 810081, 1948);
            var doctor = Npc(copy, 510062);
            Talk(h, doctor, 1948, 2);
            Tick(h, copy);
            var first = Alive(copy).Single(c => c.DbId == 810083);
            h.MoveTo(new(-30, 188, 60));
            Tick(h, copy);
            Assert.IsFalse(Alive(copy).Any(c => c.DbId is 810083 or 810084));
            h.MoveTo(doctor.Position);
            Tick(h, copy);
            Assert.AreNotSame(first, Alive(copy).Single(c => c.DbId == 810083));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1948));
            Tick(h, copy);
            Assert.IsFalse(Alive(copy).Any(c => c.DbId is 810083 or 810084));
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, doctor, h.Manager));
        }

        [TestMethod]
        public void OnlyMembersInTheCopyEarnEachSharedRebootBonus()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            var garrett = Take(h, copy, 810081, 1946);
            using var mate = new I.SquadMate(h, copy, garrett, 1946, [1342]);
            mate.Away();
            Use(h, copy, 1946, "network-6");
            mate.Back();
            Assert.AreEqual(MissionObjectiveState.Incomplete, mate.Of(6));
            Assert.AreEqual(10000U, h.Manager.BuildStatusSnapshot(mate.Client.Player)[1946].MissionConstantData
                .RewardInfo.FixedReward.Credits[CurencyType.Credits]);
            mate.Use(mate.Door("network-7"));
            Tick(h, copy);
            Assert.AreEqual(MissionObjectiveState.Completed, mate.Of(7));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1946, 7));
            Assert.AreEqual(110000U, h.Manager.BuildStatusSnapshot(h.Client.Player)[1946].MissionConstantData
                .RewardInfo.FixedReward.Credits[CurencyType.Credits]);
            Assert.AreEqual(60000U, h.Manager.BuildStatusSnapshot(mate.Client.Player)[1946].MissionConstantData
                .RewardInfo.FixedReward.Credits[CurencyType.Credits]);
        }

        private static void ConfigureMissile(WildernessRuntimeTestHarness h, MapChannel copy)
        {
            PlacedUsables.Load(h.World.Set<WorldUsableEntry>().AsNoTracking().Where(r => r.MapContextId == 2203).ToList());
            PlacedUsables.Place(copy);
            var missile = PlacedUsables.LiveOf(copy, 10501);
            Assert.IsNotNull(missile);
            Assert.AreEqual(29109U, (uint)missile.Object.EntityClassId);
            Assert.AreEqual(UseObjectState.TsState0, missile.State);
        }

        private static void SetTrajectory(WildernessRuntimeTestHarness h, MapChannel copy, int response, bool committed = true)
        {
            var terminal = P.SceneObject(h, copy, 1950, "override");
            h.MoveTo(terminal.Position + Vector3.UnitZ);
            h.Drain();
            var npc = new NpcManager(h, h.Manager);
            npc.RequestNpcConverse(h.Client, new RequestNPCConversePacket
            {
                EntityId = terminal.EntityId, ActionId = ActionId.Converse, ActionArgId = 1
            });
            var talk = h.Drain().OfType<ConversePacket>().Single();
            Assert.IsTrue(talk.ConvoDataDict.TryGetValue(ConversationType.ObjectiveChoice, out var topics));
            Assert.AreEqual(new ChoiceObjectives(1950, 1, 1), ((List<ChoiceObjectives>)topics).Single());
            npc.PerformNPCChoice(h.Client, new PerformNPCChoicePacket
            {
                EntityId = terminal.EntityId, MissionId = 1950, ObjectiveId = 1, PlayerFlagId = 1, ChoiceIdx = response
            });
            var events = h.Drain().OfType<ObjectiveCompletedPacket>().Count(p => p.MissionId == 1950 && p.ObjectiveId == 1);
            Assert.AreEqual(response == 1 && committed ? 1 : 0, events);
            Tick(h, copy);
            Assert.AreEqual(response == 1 && committed ? UseObjectState.TsState1 : UseObjectState.TsState0, PlacedUsables.LiveOf(copy, 10501).State);
        }

        [TestMethod]
        public void TheDoctorTransformsInHisOfficeAndTheDirectorCallsForTheMissileOverride()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = ClearedLabs(h);
            ConfigureMissile(h, copy);
            var garrett = Take(h, copy, 810081, 1948);
            var doctor = Npc(copy, 510062);
            Assert.IsLessThan(0.6f, Vector3.Distance(new(-45, 195.52f, 46), doctor.Position));
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, doctor, h.Manager));
            Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810083));
            Talk(h, doctor, 1948, 2);
            Tick(h, copy);
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(h.Client, doctor, h.Manager));
            var mutant = Alive(copy).Single(c => c.DbId == 810083);
            Assert.IsNotNull(mutant);
            Assert.AreEqual(2d, mutant.Scale);
            Assert.AreEqual(29779U, mutant.AppearanceData[(EquipmentData)17].Class);
            Assert.AreEqual(29943U, mutant.AppearanceData[(EquipmentData)13].Class);
            var blade = mutant.Actions.Single();
            Assert.AreEqual((418U, 5U), ((uint)blade.ActionId, blade.ActionArgId));
            var guards = Alive(copy).Where(c => c.DbId == 810084).ToArray();
            Assert.HasCount(4, guards);
            Assert.IsTrue(guards.All(c => c.TargetCategory == TargetCategory.Hostile));
            Kill(h, copy, guards[0]);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1948, 3));
            I.Restart(h, copy, 1948);
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(h.Client, doctor, h.Manager));
            Assert.AreSame(mutant, Alive(copy).Single(c => c.DbId == 810083));
            Kill(h, copy, mutant);
            Assert.IsTrue(h.Client.Player.Missions[1948].Completeable);
            Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810084));
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(h.Client, doctor, h.Manager));
            Assert.IsFalse(h.Manager.TryAcceptRadioMission(h.Client, 1950));
            FailedTurnInPaysNothing(h, garrett, 1948, 0);
            R.CompleteAndCheckReward(h, garrett, 1948, 0, 140000, 12500);
            Assert.AreEqual(1, h.Drain().OfType<DispenseRadioMissionPacket>().Count(p => p.MissionId == 1950));
            Assert.IsTrue(h.Manager.TryAcceptRadioMission(h.Client, 1950));
            h.Manager.Scenes.Resume(h.Client);
            Tick(h, copy);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(h, 1950, 2));
            SetTrajectory(h, copy, 2);
            SetTrajectory(h, copy, 3);
            SetTrajectory(h, copy, 1);
            I.Restart(h, copy, 1950);
            Tick(h, copy);
            Assert.AreEqual(UseObjectState.TsState1, PlacedUsables.LiveOf(copy, 10501).State);
            var director = Npc(copy, 810082);
            Talk(h, director, 1950, 2);
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, 1950, 0, null));
            FailedTurnInPaysNothing(h, director, 1950, 0);
            TurnIn(h, director, 1950, 140000, 12500);
        }

        [TestMethod]
        public void TheCallIsAvailableOnReentryAndTheMissileOnlyLaunchesAfterACommittedChoice()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(h, 1342, 1948);
            var copy = Enter(h, 2203);
            ConfigureMissile(h, copy);
            TakeCall(h, 1950);
            Tick(h, copy);
            Assert.AreEqual(UseObjectState.TsState0, PlacedUsables.LiveOf(copy, 10501).State);
            h.Context.BeforeSave = _ => throw new DbUpdateException("Injected trajectory save failure.");
            try
            {
                SetTrajectory(h, copy, 1, committed: false);
            }
            finally
            {
                h.Context.BeforeSave = null;
            }
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1950, 1));
            SetTrajectory(h, copy, 1);
            Leave(h, 2203);
            var second = Enter(h, 2203);
            if (!ReferenceEquals(second, copy))
                ConfigureMissile(h, second);
            Tick(h, second);
            Assert.AreEqual(UseObjectState.TsState1, PlacedUsables.LiveOf(second, 10501).State);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1950, 2));
        }
    }
}
