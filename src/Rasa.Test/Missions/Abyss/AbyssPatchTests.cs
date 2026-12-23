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
    using static AbyssTampeiiTests;
    using E = MarshesEscortsTests;
    using I = AshenIndraFacilityTests;

    [TestClass, DoNotParallelize]
    public class AbyssPatchTests
    {
        [TestInitialize] public void Clock()
        {
            PlateauGiantKillerSquadTests.UseClock();
            PlacedDestructibles.Now = () => _now;
        }
        [TestCleanup] public void Restore()
        {
            PlacedDestructibles.Now = () => Environment.TickCount64;
            PlateauGiantKillerSquadTests.RestoreClock();
        }
        private long _now = 1000;

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ArizinGivesThreeFlaresAndTheGeneratorDoesNotStopCreditingKills(bool huntFirst)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Enter(h, 2155);
            var arizin = Npc(copy, 810063);
            Take(h, copy, arizin, 1362);
            Assert.AreEqual(3U, R.Held(h, 97520));
            Assert.AreEqual(0U, R.Held(h, 97517));
            Use(h, copy, 1362, "charge");
            Assert.AreEqual(113U, (uint)P.SceneObject(h, copy, 1362, "charge").StateId);
            Use(h, copy, 1362, "poison-1");
            Use(h, copy, 1362, "charge-crate");
            Assert.AreEqual(2U, R.Held(h, 97520));
            Assert.AreEqual(1U, R.Held(h, 97517));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1362));
            Assert.AreEqual(0U, R.Held(h, 97520));
            Assert.AreEqual(0U, R.Held(h, 97517));
            Take(h, copy, arizin, 1362);

            void Hunt()
            {
                Spawn(copy, 810071, 810072);
                var count = 0U;
                foreach (var pool in new[] { 810071U, 810072U })
                {
                    Assert.IsTrue(SpawnPoolManager.Instance.IsNamedPublicSpawn(pool));
                    var nest = Alive(copy).Where(c => c.SpawnPool?.DbId == pool).ToArray();
                    Assert.HasCount(3, nest);
                    foreach (var animal in nest)
                    {
                        h.MoveTo(animal.Position);
                        Assert.AreEqual(9458U, animal.NameId);
                        AshenScavengerTests.KillForGood(h, copy, animal);
                        h.Manager.Credit.Deliver(h.Client);
                        Assert.AreEqual(++count, h.Client.Player.Missions[1362].Objectives[1].Counters[0]);
                    }
                }
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1362, 1));
            }
            if (huntFirst)
                Hunt();
            Use(h, copy, 1362, "charge-crate");
            Assert.AreEqual(1U, R.Held(h, 97517));
            Use(h, copy, 1362, "poison-3");
            Use(h, copy, 1362, "poison-3");
            Assert.AreEqual(2U, R.Held(h, 97520));
            I.Restart(h, copy, 1362);
            Assert.IsNotNull(E.SceneCreature(h, copy, 1362, "feeding-1"));
            Use(h, copy, 1362, "charge");
            Assert.AreEqual(0U, R.Held(h, 97517));
            E.Tick(h, copy, 250);
            Assert.AreEqual(114U, (uint)P.SceneObject(h, copy, 1362, "charge").StateId);
            E.Tick(h, copy, 2000);
            E.Tick(h, copy, 250);
            Assert.AreEqual(115U, (uint)P.SceneObject(h, copy, 1362, "charge").StateId);
            Assert.IsNull(E.SceneCreature(h, copy, 1362, "feeding-1"));
            Assert.IsNull(E.SceneCreature(h, copy, 1362, "feeding-2"));
            foreach (var site in new[] { 2, 1 })
                Use(h, copy, 1362, $"poison-{site}");
            Assert.AreEqual(0U, R.Held(h, 97520));
            if (!huntFirst)
                Hunt();
            Assert.IsTrue(h.Client.Player.Missions[1362].Completeable);
            FailedTurnInPaysNothing(h, arizin, 1362, 0);
            TurnIn(h, arizin, 1362, 110000, 8800);
        }

        private static readonly Vector3 Arena = new(-64, 0, 268);

        private static MapChannel TakePatch(WildernessRuntimeTestHarness h, out Creature schayes)
        {
            var copy = Enter(h, 2155);
            schayes = Npc(copy, 810060);
            Take(h, copy, schayes, 1363);
            Doors(copy, "entry");
            AbyssIcarusTests.SeedCompleted(h, 1350, 1365);
            Doors(copy, "entry", "smoke", "monitors", "hall", "seal");
            Step(h, Arena, new(-64, 1.28f, 248));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1363, 7));
            TampeiiPatch.Worker(copy, h.Manager);
            return copy;
        }

        private static void Waves(WildernessRuntimeTestHarness h, MapChannel copy)
        {
            for (var n = 0U; n < 5; n++)
            {
                var boss = Alive(copy).Single(c => c.DbId is >= 810074 and <= 810078);
                Assert.AreEqual(810074 + n, boss.DbId);
                Assert.IsFalse(PlacedDestructibles.On(copy).Any(o => o.Object.NameOverrideId is 315 or 316));
                Assert.AreEqual(MissionObjectiveState.Inactive, Objective(h, 1363, 9));
                h.MoveTo(boss.Position);
                AshenScavengerTests.KillForGood(h, copy, boss);
                TampeiiPatch.Worker(copy, h.Manager);
                if (n < 4)
                    Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1363, 2 + n));
            }
            Assert.AreEqual(1U, h.Client.Player.Missions[1363].Objectives[1].Counters[1]);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1363, 1));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1363, 9));
        }

        private static uint? Left(WildernessRuntimeTestHarness h, uint objective) =>
            h.Manager.BuildStatusSnapshot(h.Client.Player)[1363].ObjectivesList.Single(o => o.ObjectiveId == objective).TimeRemaining;

        private static void ShootNext(WildernessRuntimeTestHarness h, MapChannel copy, bool processor)
        {
            var live = PlacedDestructibles.On(copy).Single(o => o.Object.NameOverrideId is 315 or 316 && !o.IsDown);
            var obj = live.Object;
            Assert.AreEqual(processor ? 316U : 315U, obj.NameOverrideId);
            Assert.AreEqual(processor ? 26027U : 25980U, (uint)obj.EntityClassId);
            Assert.AreEqual(processor ? 24000U : 7500U, obj.CurrentHitPoints);
            Shoot(h, copy, obj, (int)live.MaxHitPoints - 1);
            Assert.AreEqual(1U, obj.CurrentHitPoints);
            Assert.IsFalse(h.Client.Player.Missions[1363].Completeable);
            Shoot(h, copy, obj, 1);
            Assert.IsTrue(live.IsDown);
            TampeiiPatch.Worker(copy, h.Manager);
        }

        [TestMethod]
        public void OneSquadFightAndOneClockButEachMemberGetsTheirOwnJournalAndReward()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = TakePatch(h, out var schayes);
            using var mate = new I.SquadMate(h, copy, schayes, 1363, []);
            mate.Beside(Arena);
            Assert.IsTrue(mate.Client.MissionAreaService.RecordAcceptedMovement(mate.Client, new(-64, 0, 256), new(-64, 0, 257)));
            TampeiiPatch.Worker(copy, h.Manager);
            Waves(h, copy);
            Assert.AreEqual(120U, Left(h, 9));
            Assert.AreEqual(MissionObjectiveState.Incomplete, mate.Of(9));
            _now += 15000;
            R.Reload(h);
            Assert.AreEqual(105U, Left(h, 9));
            Assert.AreEqual(105U, TampeiiPatch.Remaining(mate.Client.Player, out var timed));
            Assert.AreEqual(9U, timed);
            for (var i = 0; i < 4; i++)
                ShootNext(h, copy, false);
            Assert.AreEqual(60U, Left(h, 9));
            Assert.IsTrue(Alive(copy).Any(c => c.DbId == 810079));
            ShootNext(h, copy, true);
            foreach (var n in new[] { 1U, 8U, 9U })
            {
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1363, n));
                Assert.AreEqual(MissionObjectiveState.Completed, mate.Of(n));
            }
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(h, 1363, 10));
            Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810079));
            Assert.IsFalse(PlacedDestructibles.On(copy).Any(o => o.Object.NameOverrideId is 315 or 316));
            Assert.IsTrue(mate.Client.Player.Missions[1363].Completeable);
            FailedTurnInPaysNothing(h, schayes, 1363, 0);
            TurnIn(h, schayes, 1363, 110000, 8800);
            mate.Beside(schayes.Position);
            Assert.IsTrue(h.Manager.CompleteOfferedMission(mate.Client, schayes.EntityId, 1363, 1));
            Assert.IsFalse(h.Manager.CompleteOfferedMission(mate.Client, schayes.EntityId, 1363, 1));
        }

        [TestMethod]
        public void FiveTimeoutsResetTheFirewallsAndLeaveAnUntimedWayToKillPatch()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = TakePatch(h, out var schayes);
            Waves(h, copy);
            for (var n = 9U; n <= 13; n++)
            {
                Assert.AreEqual(120U, Left(h, n));
                if (n == 9)
                    for (var i = 0; i < 4; i++)
                        ShootNext(h, copy, false);
                _now += n == 9 ? 59999 : 119999;
                TampeiiPatch.Worker(copy, h.Manager);
                Assert.AreEqual(1U, Left(h, n));
                _now++;
                TampeiiPatch.Worker(copy, h.Manager);
                Assert.AreEqual(MissionObjectiveState.Failed, Objective(h, 1363, n));
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1363, n + 1));
                Assert.IsFalse(h.Client.Player.Missions[1363].Completeable);
            }
            Assert.IsNull(Left(h, 14));
            _now += 600000;
            TampeiiPatch.Worker(copy, h.Manager);
            for (var n = 15U; n <= 18; n++)
            {
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1363, n));
                ShootNext(h, copy, false);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1363, n));
            }
            ShootNext(h, copy, true);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1363, 14));
            TurnIn(h, schayes, 1363, 110000, 8800);
        }

        [TestMethod]
        [DataRow(59999, true)]
        [DataRow(60000, false)]
        public void ProcessorWindowUsesTheLethalHitEvenWhenTheNextTickIsLate(int milliseconds, bool onTime)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = TakePatch(h, out _);
            Waves(h, copy);
            for (var n = 0; n < 4; n++)
                ShootNext(h, copy, false);
            var cpu = PlacedDestructibles.On(copy).Single(o => o.Object.NameOverrideId == 316);
            _now += milliseconds;
            Shoot(h, copy, cpu.Object, (int)cpu.MaxHitPoints);
            _now += 250;
            TampeiiPatch.Worker(copy, h.Manager);
            Assert.AreEqual(onTime, h.Client.Player.Missions[1363].Completeable);
            Assert.AreEqual(onTime ? MissionObjectiveState.Completed : MissionObjectiveState.Failed, Objective(h, 1363, 9));
            if (!onTime)
                Assert.AreEqual(120U, Left(h, 10));
        }

        [TestMethod]
        [DataRow(1)]
        [DataRow(5)]
        public void RebuildingTheFightKeepsTheJournalsRemainingWindow(int expired)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = TakePatch(h, out var schayes);
            Waves(h, copy);
            for (var window = 0; window < expired; window++)
            {
                _now += 120000;
                TampeiiPatch.Worker(copy, h.Manager);
            }
            var current = 9U + (uint)expired;
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1363, current));

            // Disconnect: discard the empty fight and restore the saved character.
            copy.ClientList.Remove(h.Client);
            TampeiiPatch.Worker(copy, h.Manager);
            copy.ClientList.Add(h.Client);
            R.Reload(h);
            TampeiiPatch.Worker(copy, h.Manager);
            for (var wave = 0U; wave < 5; wave++)
            {
                var boss = Alive(copy).Single(c => c.DbId == 810074 + wave);
                h.MoveTo(boss.Position);
                AshenScavengerTests.KillForGood(h, copy, boss);
                TampeiiPatch.Worker(copy, h.Manager);
            }
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(h, 1363, 9));
            if (expired < 5)
            {
                Assert.AreEqual(120U, Left(h, current));
                Assert.AreEqual(120U, TampeiiPatch.Remaining(h.Client.Player, out var timed));
                Assert.AreEqual(current, timed);
            }
            else
            {
                Assert.IsNull(TampeiiPatch.Remaining(h.Client.Player, out _));
                var lastChance = PlacedDestructibles.On(copy).Single(o => o.Object.NameOverrideId == 315 && !o.IsDown);
                _now += 240000;
                TampeiiPatch.Worker(copy, h.Manager);
                Assert.AreSame(lastChance, PlacedDestructibles.On(copy).Single(o => o.Object.NameOverrideId == 315 && !o.IsDown));
            }
            for (var i = 0; i < 4; i++)
                ShootNext(h, copy, false);
            ShootNext(h, copy, true);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1363, current));
            TurnIn(h, schayes, 1363, 110000, 8800);
        }

        [TestMethod]
        public void LeavingTheRoomEmptyEndsTheAttemptAndAllowsACleanRetry()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = TakePatch(h, out _);
            Assert.IsTrue(Alive(copy).Any(c => c.DbId == 810074));
            h.MoveTo(new(-64, 1.28f, 248));
            TampeiiPatch.Worker(copy, h.Manager);
            Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810074));
            Assert.AreEqual(MissionState.Failed, h.Client.Player.Missions[1363].State);
            var previous = h.Client.Player.Missions[1363].AssignmentId;
            Assert.IsTrue(h.Manager.TryClear(h.Client, 1363));
            Take(h, copy, Npc(copy, 810060), 1363);
            Assert.AreNotEqual(previous, h.Client.Player.Missions[1363].AssignmentId);
            Step(h, Arena, new(-64, 1.28f, 248));
            TampeiiPatch.Worker(copy, h.Manager);
            Assert.AreEqual(1, Alive(copy).Count(c => c.DbId == 810074));
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(h, 1363, 9));
        }
    }
}
