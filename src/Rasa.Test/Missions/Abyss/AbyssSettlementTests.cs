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
using Rasa.Packets.MapChannel.Server;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static AbyssRuntime;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;
    using Mate = Thunderhead.ThunderheadRivasaSquadTests.RivasaMate;

    [TestClass, DoNotParallelize]
    public class AbyssSettlementTests
    {
        [TestInitialize] public void Clock() => PlateauGiantKillerSquadTests.UseClock();
        [TestCleanup] public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        private static readonly Vector3 Settlement = new(350, 528.58f, -110.1f);

        [TestMethod]
        public void WardensAndReconstructorsShareOneCounterAcrossRefills()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, Settlement);
            var tooflas = Npc(map, 810030);
            var parmo = Npc(map, 810031);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, parmo, 1441));
            Assert.HasCount(4, R.Offer(h, tooflas, 1441).SelectableReward);
            Accept(h, tooflas, 1441);
            Assert.HasCount(4, h.Manager.BuildStatusSnapshot(h.Client.Player)[1441].ObjectivesList.Single().IndicatorList);
            var logs = new List<PythonPacket>();
            Spawn(map, 810037, 810038, 810039, 810040);
            for (var kill = 1U; kill <= 20; kill++)
            {
                var bot = kill % 2 == 0 ? 810033U : 810034U;
                var corpse = AshenScavengerTests.Kill(h, map, bot, bot == 810033 ? [810039, 810040] : [810037, 810038]);
                Assert.IsFalse(Holds(corpse, 121897), "the bot is not the clone");
                h.Manager.Credit.Deliver(h.Client);
                logs.AddRange(h.Drain());
                var status = h.Client.Player.Missions[1441];
                Assert.AreEqual(kill == 20, status.Completeable);
                if (kill < 20)
                    Assert.AreEqual(kill, status.Objectives[1].Counters[0]);
                if (kill == 10)
                    AshenRuntime.Reload(h);
            }
            CheckCompletion(logs, 1441, 1);
            FailedTurnInPaysNothing(h, tooflas, 1441, 0);
            TurnIn(h, tooflas, 1441, 110000, 6600);
        }

        [TestMethod]
        public void AReconstructorScansItsTargetAndOnlyTheHostileCopyDropsDna()
        {
            using var h = WildernessRuntimeTestHarness.Create(lootRoll: (min, max) => max == 100 ? 99 : min);
            h.LoadAbilities();
            var map = EnterAbyss(h, Settlement);
            var dalton = Npc(map, 510059);
            var monlo = Npc(map, 510054);
            Assert.HasCount(4, R.Offer(h, dalton, 1932).SelectableReward);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, monlo, 1932));
            Accept(h, dalton, 1932);
            var player = h.Client.Player;
            player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, 10000000, 10000000, 10000000, 0, 0);
            Spawn(map, 810037);
            var bot = Alive(map).First(c => c.DbId == 810034);
            var copy = bot.Actions.Single(CreatureSummons.IsSummon);
            Assert.AreEqual((ActionId.CrReconstructorBotClone, 1U), (copy.ActionId, copy.ActionArgId));
            Assert.IsFalse(CreatureSummons.Perform(map, bot, copy, monlo), "no copying an NPC");
            // Drive the windup worker directly so all five combat calls can be exercised
            // without a minute of recharge per call. The action data retains its real delay.
            Assert.AreEqual(3000, (int)copy.WindupTime);
            Assert.AreEqual(60000, (int)copy.Cooldown);
            copy.WindupTime = 1;
            var log = new List<PythonPacket>();
            for (var sample = 1U; sample <= 5; sample++)
            {
                h.MoveTo(bot.Position + Vector3.UnitZ * 4);
                Assert.IsTrue(BehaviorManager.Instance.TrySetActionFighting(bot, player.EntityId));
                h.Drain();
                Assert.IsTrue(CreatureSummons.Perform(map, bot, copy, player));
                var windups = h.Drain().OfType<PerformWindupPacket>().Select(packet => packet.ActionId).ToArray();
                CollectionAssert.Contains(windups, ActionId.CrReconstructorBotScan);
                CollectionAssert.Contains(windups, ActionId.CrReconstructorBotClone);
                System.Threading.Thread.Sleep(20);
                CreatureWindups.Worker(map);
                var clone = Living(map).Single(c => c.MasterEntityId == bot.EntityId);
                Assert.AreEqual(810035U, clone.DbId);
                Assert.AreEqual(player.Name, clone.ActorName);
                Assert.AreNotSame(player.AppearanceData, clone.AppearanceData);
                Assert.AreEqual(player.EntityId, clone.Controller.ActionFighting.TargetEntityId);
                Assert.IsFalse(CreatureSummons.Perform(map, bot, copy, player), "one live copy at a time");
                h.MoveTo(clone.Position);
                AshenScavengerTests.KillForGood(h, map, clone);
                Assert.AreEqual(0, (int)clone.HarvestAttemptsLeft);
                var corpse = map.LootDispensers[clone.CorpseLootEntityId];
                Assert.HasCount(1, corpse.LootItems, "mission sample only");
                Assert.IsTrue(Holds(corpse, 121897));
                Assert.AreEqual(sample - 1, R.Held(h, 121897));
                PickUp(h, corpse);
                log.AddRange(h.Drain());
                Assert.AreEqual(sample, R.Held(h, 121897));
                Assert.AreEqual(sample == 5, player.Missions[1932].Completeable);
                if (sample == 2)
                {
                    Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1932));
                    Assert.AreEqual(2U, R.Held(h, 121897));
                    Accept(h, dalton, 1932);
                }
            }
            CheckCompletion(log, 1932, 1);
            h.MoveTo(monlo.Position);
            Assert.IsFalse(h.Manager.CompleteOfferedMission(h.Client, monlo.EntityId, 1932, 0));
            FailedTurnInPaysNothing(h, dalton, 1932, 0);
            Assert.AreEqual(5U, R.Held(h, 121897));
            TurnIn(h, dalton, 1932, 110000, 6600);
            Assert.AreEqual(0U, R.Held(h, 121897));
        }

        [TestMethod]
        public void MarzosTokenSurvivesAFullBagAndReload()
        {
            using var h = WildernessRuntimeTestHarness.Create(lootRoll: (min, max) => max == 100 ? 99 : min);
            var map = EnterAbyss(h, Settlement);
            var marzo = Npc(map, 810032);
            Assert.HasCount(4, R.Offer(h, marzo, 1343).SelectableReward);
            Accept(h, marzo, 1343);
            Spawn(map, 810036);
            Assert.AreEqual(9694U, Alive(map).Single(c => c.DbId == 810036).NameId);
            var token = AshenScavengerTests.Kill(h, map, 810036, [810036]);
            Assert.IsTrue(Holds(token, 111138));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1343, 1));
            WildernessAliaBranchesTests.FillCategory(h, 11519, 50);
            PickUp(h, token);
            Assert.IsTrue(Holds(token, 111138));
            WildernessAliaBranchesTests.FreeOneSlot(h, 11519);
            h.Drain();
            PickUp(h, token);
            CheckCompletion(h.Drain(), 1343, 1);
            AshenRuntime.Reload(h);
            FullBagWaits(h, marzo, 1343, 0, 3869);
            FailedTurnInPaysNothing(h, marzo, 1343, 0);
            Assert.AreEqual(1U, R.Held(h, 111138));
            TurnIn(h, marzo, 1343, 120000, 6900);
            Assert.AreEqual(0U, R.Held(h, 111138));
        }

        [TestMethod]
        public void SixFlaresAndFiveStationsRemainDistinctAndResumeInAnyOrder()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, Settlement);
            var parmo = Npc(map, 810031);
            var monlo = Npc(map, 510054);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, parmo, 1933));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, monlo, 1435));
            Assert.HasCount(4, R.Offer(h, monlo, 1933).SelectableReward);
            Assert.HasCount(4, R.Offer(h, parmo, 1435).SelectableReward);
            Accept(h, parmo, 1435);
            Accept(h, monlo, 1933);
            h.Manager.Scenes.Resume(h.Client);
            var log = new List<PythonPacket>();
            Use(h, map, 1435, "flare-2", 3);
            Assert.AreEqual(6U, R.Held(h, 110886));
            var left = 6U;
            foreach (var n in new[] { 2, 4, 6, 1, 3, 5 })
            {
                var role = $"flare-{n}";
                var flare = P.SceneObject(h, map, 1435, role);
                Assert.AreEqual((23150U, 142U, 119U), ((uint)flare.EntityClassId, flare.NameOverrideId, (uint)flare.StateId));
                log.AddRange(Use(h, map, 1435, role));
                if (--left > 0)
                {
                    Assert.AreEqual(121U, (uint)flare.StateId);
                    log.AddRange(Use(h, map, 1435, role));
                }
                Assert.AreEqual(left, R.Held(h, 110886));
                if (n <= 5)
                {
                    var station = P.SceneObject(h, map, 1933, $"station-{n}");
                    Assert.AreEqual((24050U, 306U, 800U), ((uint)station.EntityClassId, station.NameOverrideId, station.CurrentHitPoints));
                    log.AddRange(Shoot(h, map, station, 799));
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1933, (uint)n));
                    log.AddRange(Shoot(h, map, station, 1));
                    Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1933, (uint)n));
                }
                Assert.AreEqual(left == 0, h.Client.Player.Missions[1435].Completeable);
                Assert.AreEqual(left == 0, h.Client.Player.Missions[1933].Completeable);
                if (n == 6)
                {
                    AshenIndraFacilityTests.Restart(h, map, 1435);
                    Assert.IsFalse(P.SceneObject(h, map, 1435, "flare-4").IsEnabled);
                    Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1933, 2));
                    Assert.AreEqual(3U, R.Held(h, 110886));
                }
            }
            foreach (var mission in new uint[] { 1435, 1933 })
            {
                CheckCompletion(log, mission, 5);
                Assert.AreEqual(mission == 1435 ? 6 : 5, log.OfType<ObjectiveCompletedPacket>().Count(p => p.MissionId == mission));
                var receiver = mission == 1435 ? parmo : monlo;
                FailedTurnInPaysNothing(h, receiver, mission, 0);
                TurnIn(h, receiver, mission, 110000, 6600);
            }
        }

        [TestMethod]
        public void FlaresAreIssuedAndSpentPerAssignmentIncludingNearbyPartners()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, Settlement);
            var parmo = Npc(map, 810031);
            using var mate = new Mate(h, map, Settlement);
            Accept(h, parmo, 1435);
            h.Manager.Scenes.Resume(h.Client);
            mate.Accept(parmo, 1435);
            h.Manager.Scenes.Resume(mate.Client);
            var flare = mate.SceneObject(1435, "flare-4");
            h.MoveTo(flare.Position + Vector3.UnitX);
            mate.Use(map, flare, 1);
            mate.Settle(map);
            Assert.AreEqual((5U, 5U), (mate.Held(110886), R.Held(h, 110886)));
            mate.Beside(TantalusWaypoint);
            Use(h, map, 1435, "flare-1");
            mate.Settle(map);
            Assert.AreEqual((5U, 4U), (mate.Held(110886), R.Held(h, 110886)));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1435));
            mate.Settle(map);
            Assert.AreEqual((5U, 0U), (mate.Held(110886), R.Held(h, 110886)));
            Accept(h, parmo, 1435);
            Assert.AreEqual(6U, R.Held(h, 110886));
        }
    }
}
