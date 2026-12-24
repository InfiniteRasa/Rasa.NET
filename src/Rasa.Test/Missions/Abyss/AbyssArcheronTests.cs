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

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static AbyssRuntime;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;

    [TestClass, DoNotParallelize]
    public class AbyssArcheronTests
    {
        [TestInitialize] public void Clock() => PlateauGiantKillerSquadTests.UseClock();
        [TestCleanup] public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        private static readonly Vector3 Outpost = new(-95, 555.41f, 281);

        [TestMethod]
        public void BuellerNeedsTheSchematicsBeforeBothCommandersCanCount()
        {
            using var h = WildernessRuntimeTestHarness.Create(lootRoll: (min, max) => max == 100 ? 99 : min);
            var map = EnterAbyss(h, Outpost);
            var bueller = Npc(map, 810041);
            var melbourne = Npc(map, 810043);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, bueller, 1931));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, melbourne, 1917));
            Assert.HasCount(4, R.Offer(h, bueller, 1917).SelectableReward);
            Accept(h, bueller, 1917);
            Spawn(map, 810044, 810045, 810046);
            foreach (var (id, name) in new[] { (810044U, 9181U), (810045U, 9854U), (810046U, 9853U) })
            {
                var boss = Alive(map).Single(c => c.DbId == id);
                Assert.AreEqual(name, boss.NameId);
                Assert.AreEqual(21882U, (uint)boss.EntityClass);
                Assert.IsTrue(map.NavMesh.IsOnMesh(boss.Position));
            }
            var plan = AshenScavengerTests.Kill(h, map, 810044, [810044]);
            Assert.IsTrue(Holds(plan, 121865));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1917, 1));
            h.Drain();
            PickUp(h, plan);
            CheckCompletion(h.Drain(), 1917, 1);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, bueller, 1931));
            FailedTurnInPaysNothing(h, bueller, 1917, 0);
            Assert.AreEqual(1U, R.Held(h, 121865));
            TurnIn(h, bueller, 1917, 120000, 6900);
            Assert.AreEqual(0U, R.Held(h, 121865));
            Assert.HasCount(4, R.Offer(h, bueller, 1931).SelectableReward);
            Accept(h, bueller, 1931);
            Assert.IsEmpty(Topics(h, bueller, 1931));
            AshenScavengerTests.Kill(h, map, 810046, [810046]);
            h.Manager.Credit.Deliver(h.Client);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1931, 2));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1931, 1));
            AshenRuntime.Reload(h);
            h.Drain();
            AshenScavengerTests.Kill(h, map, 810045, [810045]);
            h.Manager.Credit.Deliver(h.Client);
            CheckCompletion(h.Drain(), 1931, 1);
            FailedTurnInPaysNothing(h, bueller, 1931, 0);
            TurnIn(h, bueller, 1931, 130000, 6900);
        }

        [TestMethod]
        public void ErowidsBackpackAndTwelveGlandsHaveSeparateClaims()
        {
            var roll = 75;
            using var h = WildernessRuntimeTestHarness.Create(lootRoll: (min, max) => max == 100 ? roll : min);
            var map = EnterAbyss(h, Outpost);
            var trader = Npc(map, 810042);
            var bueller = Npc(map, 810041);
            foreach (var mission in new uint[] { 1935, 1938 })
            {
                Assert.HasCount(4, R.Offer(h, trader, mission).SelectableReward);
                Assert.IsFalse(PlateauRetreadCampTests.Offers(h, bueller, mission));
                Accept(h, trader, mission);
            }
            Spawn(map, 810047, 810048);
            Assert.AreEqual(9183U, Alive(map).Single(c => c.DbId == 810047).NameId);
            var pack = AshenScavengerTests.Kill(h, map, 810047, [810047]);
            Assert.IsTrue(Holds(pack, 121937));
            Assert.IsFalse(Holds(pack, 121933));
            Assert.IsFalse(h.Client.Player.Missions[1938].Completeable);
            h.Drain();
            PickUp(h, pack);
            CheckCompletion(h.Drain(), 1938, 1);
            LootDispenser Tick() => AshenScavengerTests.Kill(h, map, 810048, [810048]);
            Assert.IsFalse(Holds(Tick(), 121933));
            roll = 74;
            var packets = new List<PythonPacket>();
            for (var n = 1U; n <= 12; n++)
            {
                var tick = Tick();
                Assert.IsTrue(Holds(tick, 121933));
                Assert.AreEqual(n - 1, R.Held(h, 121933));
                PickUp(h, tick);
                packets.AddRange(h.Drain());
                if (n == 4)
                {
                    Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1935));
                    Assert.AreEqual(4U, R.Held(h, 121933));
                    Accept(h, trader, 1935);
                }
                Assert.AreEqual(n == 12, h.Client.Player.Missions[1935].Completeable);
            }
            CheckCompletion(packets, 1935, 2);
            Assert.IsFalse(Holds(Tick(), 121933));
            FailedTurnInPaysNothing(h, trader, 1938, 0);
            TurnIn(h, trader, 1938, 120000, 6900);
            Assert.AreEqual(0U, R.Held(h, 121937));
            Assert.AreEqual(12U, R.Held(h, 121933));
            FullBagWaits(h, trader, 1935, 0, 3869);
            FailedTurnInPaysNothing(h, trader, 1935, 0);
            TurnIn(h, trader, 1935, 120000, 6900);
            Assert.AreEqual(0U, R.Held(h, 121933));
        }

        [TestMethod]
        public void MelbourneCountsSixDistinctClustersOnTheLowerLevelOfTheOpenMap()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, Outpost);
            var captain = Npc(map, 810043);
            Assert.HasCount(4, R.Offer(h, captain, 1934).SelectableReward);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, Npc(map, 810042), 1934));
            Accept(h, captain, 1934);
            h.Manager.Scenes.Resume(h.Client);
            var log = new List<PythonPacket>();
            foreach (var site in new[] { 6, 3, 5, 1, 2, 4 })
            {
                var cpu = P.SceneObject(h, map, 1934, $"cpu-{site}");
                Assert.AreEqual((7502U, 312U, 900U), ((uint)cpu.EntityClassId, cpu.NameOverrideId, cpu.CurrentHitPoints));
                Assert.IsTrue(cpu.Position.Y is > 503 and < 515);
                log.AddRange(Shoot(h, map, cpu, 900));
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1934, (uint)site));
                Assert.AreEqual(site == 4, h.Client.Player.Missions[1934].Completeable);
                if (site == 3)
                {
                    log.AddRange(Shoot(h, map, cpu, 1000));
                    AshenIndraFacilityTests.Restart(h, map, 1934);
                    Assert.IsFalse(P.SceneObject(h, map, 1934, "cpu-6").IsEnabled);
                }
            }
            CheckCompletion(log, 1934, 4);
            Assert.AreEqual(6, log.OfType<ObjectiveCompletedPacket>().Count(p => p.MissionId == 1934));
            FailedTurnInPaysNothing(h, captain, 1934, 0);
            TurnIn(h, captain, 1934, 120000, 6900);
        }
    }
}
