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
    using E = MarshesEscortsTests;

    [TestClass, DoNotParallelize]
    public class AbyssInvestigationTests
    {
        [TestInitialize] public void Clock() => PlateauGiantKillerSquadTests.UseClock();
        [TestCleanup] public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        private static MapChannel Take(WildernessRuntimeTestHarness h, params uint[] missions)
        {
            var copy = Enter(h, 2190);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, Npc(copy, 810049), 1822));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, Npc(copy, 810050), 1790));
            Assert.IsFalse(h.Manager.TryAcceptRadioMission(h.Client, 1987));
            AbyssIcarusTests.SeedCompleted(h, 1903);
            foreach (var id in missions)
            {
                var contact = Npc(copy, id == 1790 ? 810050U : 810049U);
                Assert.HasCount(4, R.Offer(h, contact, id).SelectableReward);
                Accept(h, contact, id);
            }
            h.Manager.Scenes.Resume(h.Client);
            E.Tick(h, copy, 250);
            E.Tick(h, copy, 250);
            h.Drain();
            return copy;
        }

        private static uint Pieces(WildernessRuntimeTestHarness h)
        {
            h.Manager.Credit.Deliver(h.Client);
            return h.Client.Player.Missions[1823].Objectives[1].Counters.GetValueOrDefault(0U);
        }

        [TestMethod]
        public void TwoSecurityKeysTheBossesThorpAndTheComputerLeadToHeadquarters()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Take(h, 1790, 1823);
            void Open(uint n, string role)
            {
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1790, n), role);
                TryOtherFloor(h, copy, 1790, role);
                Use(h, copy, 1790, role);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1790, n), role);
            }
            Assert.IsNull(E.SceneCreature(h, copy, 1790, "lethazee"));
            Use(h, copy, 1790, "security-override");
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(h, 1790, 2));
            Open(1, "override-crate");
            Assert.AreEqual(1U, R.Held(h, 118802));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1790));
            Assert.AreEqual(0U, R.Held(h, 118802));
            Accept(h, Npc(copy, 810050), 1790);
            h.Manager.Scenes.Resume(h.Client);
            Open(1, "override-crate");
            Open(2, "security-override");
            Assert.AreEqual(0U, R.Held(h, 118802));
            Assert.AreEqual(0U, Pieces(h));
            Open(3, "planet-scan");
            Assert.AreEqual(1U, Pieces(h));
            Open(4, "security-door-1");
            Fight(h, copy, 1790, "lethazee", 810053);
            Open(6, "key-crate");
            Assert.AreEqual(1U, R.Held(h, 118818));
            Fight(h, copy, 1790, "illthar", 810054);
            AshenIndraFacilityTests.Restart(h, copy, 1790);
            Assert.IsNull(E.SceneCreature(h, copy, 1790, "lethazee"));
            Assert.IsNull(E.SceneCreature(h, copy, 1790, "illthar"));
            Open(8, "security-door-2");
            Assert.AreEqual(0U, R.Held(h, 118818));
            Talk(h, Npc(copy, 810051), 1790, 9);
            Open(10, "bane-teleporter");
            Assert.AreEqual(2U, Pieces(h));
            Open(11, "security-monitor-1");
            Open(12, "hack");
            UseTerminal(h, copy, 1790, "download", 13);
            Open(14, "security-monitor-2");
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, 1790, 0, null));
            Open(15, "contact-hq");
            Assert.IsFalse(h.Manager.TryAcceptRadioMission(h.Client, 1987));
            RadioReward(h, 1790, 140000, 12500);
            Assert.IsTrue(h.Manager.TryAcceptRadioMission(h.Client, 1987), "Headquarters called back");
        }

        [TestMethod]
        public void AnyHundredPiecesCountOnceWithoutOtherAssignments()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Take(h, 1823);
            var log = new List<PythonPacket>();
            for (var n = 1U; n <= 100; n++)
            {
                var role = $"equipment-{113 - n}";
                var obj = P.SceneObject(h, copy, 1823, role);
                Assert.AreEqual(550U, obj.CurrentHitPoints);
                log.AddRange(Shoot(h, copy, obj, 550));
                if (n == 30)
                {
                    Shoot(h, copy, obj, 550);
                    AshenIndraFacilityTests.Restart(h, copy, 1823);
                    Assert.IsFalse(P.SceneObject(h, copy, 1823, role).IsEnabled);
                }
                Assert.AreEqual(n, Pieces(h), role);
                log.AddRange(h.Drain());
                Assert.AreEqual(n == 100, h.Client.Player.Missions[1823].Completeable);
            }
            CheckCompletion(log, 1823, 1);
            var general = Npc(copy, 810049);
            FullBagWaits(h, general, 1823, 0, 3869);
            FailedTurnInPaysNothing(h, general, 1823, 0);
            TurnIn(h, general, 1823, 130000, 10000);
        }

        [TestMethod]
        public void AnArcheronAssignmentSharesTheQuotaOnlyWhileDemolitionIsActive()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, new(-95, 555, 281));
            AbyssIcarusTests.SeedCompleted(h, 1903, 1934);
            Accept(h, Npc(map, 810043), 1511);
            var copy = Enter(h, 2190);
            void Destroy(int piece) => Shoot(h, copy, P.SceneObject(h, copy, 1511, $"coupling-{piece}"), 400);
            Destroy(1);
            Accept(h, Npc(copy, 810049), 1823);
            h.Manager.Scenes.Resume(h.Client);
            Assert.AreEqual(0U, Pieces(h));
            Destroy(2);
            Destroy(2);
            Destroy(3);
            Assert.AreEqual(2U, Pieces(h));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1511, 1));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1823));
            Destroy(4);
            Assert.AreEqual(1U, h.Client.Player.Missions[1511].Objectives[6].Counters[0]);
        }

        [TestMethod]
        public void EachTurretTheAirstrikeAndTheTowerOpenInOrder()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Take(h, 1822, 1823);
            DynamicObject Device(string role) => P.SceneObject(h, copy, 1822, role);
            Assert.AreEqual((1U, 1U), (R.Held(h, 122712), R.Held(h, 122713)));
            Use(h, copy, 1822, "flare-site");
            Assert.AreEqual(1U, R.Held(h, 122713));
            foreach (var n in new[] { 1, 3, 1, 2 })
                Shoot(h, copy, Device($"brain-{n}"), 800);
            Assert.AreEqual(3U, Pieces(h));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1822, 2));
            var original = SpawnPoolClearedProgress.Missions;
            try
            {
                SpawnPoolClearedProgress.Missions = () => h.Manager;
                Step(h, new(91, 293.81f, 67), new(82, 294.81f, 84));
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1822, 4));
                Spawn(copy, 592334, 592335, 592336, 592337);
                var count = 0U;
                foreach (var (pool, objective) in new[] { (592336U, 6U), (592335U, 5U), (592337U, 8U), (592334U, 7U) })
                {
                    var turret = Living(copy).Single(c => c.SpawnPool?.DbId == pool);
                    Assert.AreEqual(592013U, turret.DbId);
                    h.MoveTo(turret.Position);
                    AshenScavengerTests.KillForGood(h, copy, turret);
                    SpawnPoolManager.Instance.SpawnPoolWorker(copy, 0);
                    h.Manager.Credit.Deliver(h.Client);
                    E.Tick(h, copy, 250);
                    Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1822, objective), $"pool {pool}");
                    count++;
                    Assert.AreEqual(count, h.Client.Player.Missions[1822].Objectives[4].Counters[0]);
                    Assert.AreEqual(count == 4, Objective(h, 1822, 9) == MissionObjectiveState.Incomplete);
                }
            }
            finally
            {
                SpawnPoolClearedProgress.Missions = original;
            }
            Assert.AreEqual(7U, Pieces(h));
            Step(h, new(69, 298.93f, 196), new(70, 297.43f, 182));
            Step(h, new(69, 301.68f, 228), new(69, 300.25f, 200.5f));
            Use(h, copy, 1822, "beacon-site");
            Assert.AreEqual((0U, 1U), (R.Held(h, 122712), R.Held(h, 122713)));
            AshenIndraFacilityTests.Restart(h, copy, 1822);
            Assert.AreEqual(110U, (uint)Device("west-launcher").StateId);
            Use(h, copy, 1822, "flare-site");
            Assert.AreEqual(0U, R.Held(h, 122713));
            Assert.AreEqual((2U, 2U), ((uint)Device("west-launcher").StateId, (uint)Device("east-launcher").StateId));
            Assert.AreEqual(9U, Pieces(h));
            var jedron = Npc(copy, 810052);
            Talk(h, jedron, 1822, 13);
            Assert.IsNull(E.SceneCreature(h, copy, 1822, "bravak"));
            Step(h, new(19, 303.06f, 334), new(61, 302.68f, 290));
            Fight(h, copy, 1822, "bravak", 810055);
            Step(h, new(9, 305.81f, 358), new(17, 305.31f, 344));
            Assert.AreEqual(55U, (uint)Device("dock").StateId);
            CheckCompletion(Use(h, copy, 1822, "locks"), 1822, 17);
            Assert.IsFalse(h.Manager.CompleteOfferedMission(h.Client, Npc(copy, 810049).EntityId, 1822, 0));
            TurnIn(h, jedron, 1822, 140000, 10000);
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void OnlyTheOptionalMazeObjectiveIsLostWhenSpotted(bool seen)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Take(h, 1823);
            AbyssIcarusTests.SeedCompleted(h, 1790);
            TakeCall(h, 1987);
            Spawn(copy, 810057);
            var guard = Living(copy).Single(c => c.SpawnPool?.DbId == 810057);
            void Detect()
            {
                var original = PlayerDetection.Missions;
                try
                {
                    PlayerDetection.Missions = () => h.Manager;
                    h.MoveTo(guard.Position);
                    PlayerDetection.Fighting(copy, guard, h.Client.Player.EntityId);
                    h.Manager.Credit.Deliver(h.Client);
                }
                finally
                {
                    PlayerDetection.Missions = original;
                }
            }
            if (seen)
                Detect();
            Use(h, copy, 1987, "production-lock");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1987, 1));
            Use(h, copy, 1987, "production-crate");
            Use(h, copy, 1987, "production-crate");
            Assert.AreEqual(1U, R.Held(h, 118808));
            Use(h, copy, 1987, "production-lock");
            Assert.AreEqual(0U, R.Held(h, 118808));
            Detect();
            Assert.AreEqual(seen ? MissionObjectiveState.Failed : MissionObjectiveState.Completed, Objective(h, 1987, 8));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1987, 2));
            Use(h, copy, 1987, "overload");
            Assert.AreEqual(2U, (uint)P.SceneObject(h, copy, 1987, "tank").StateId);
            Fight(h, copy, 1987, "enhanced-1", 810058);
            Fight(h, copy, 1987, "enhanced-3", 810058);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1987, 4));
            Fight(h, copy, 1987, "enhanced-2", 810058);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1987, 4));
            Shoot(h, copy, P.SceneObject(h, copy, 1987, "cultivation-2"), 1200);
            AshenIndraFacilityTests.Restart(h, copy, 1987);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1987, 5));
            Shoot(h, copy, P.SceneObject(h, copy, 1987, "cultivation-1"), 1200);
            Assert.AreEqual(3U, Pieces(h));
            Step(h, new(192, 321, -168), new(190, 321.56f, -134));
            Fight(h, copy, 1987, "darkthresh", 810056);
            Assert.IsTrue(h.Client.Player.Missions[1987].Completeable);
            RadioReward(h, 1987, 140000, 12500);
        }
    }
}
