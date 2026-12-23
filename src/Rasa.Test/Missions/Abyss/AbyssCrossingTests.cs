using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.MapChannel.Client;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using E = MarshesEscortsTests;
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;
    using Mate = Thunderhead.ThunderheadRivasaSquadTests.RivasaMate;

    [TestClass]
    [DoNotParallelize]
    public class AbyssCrossingTests
    {
        private const uint Barbs = 1546, Card = 1930, Guard = 1477, Styx = 1506, Rescue = 1340;
        private const uint BarbItem = 111196, CardItem = 121896, Gauge = 111141;
        private const uint GearFiller = 3869, MissionFiller = 11519;
        private static readonly Vector3 Charon = new(-7.5f, 534.26f, -166.7f);
        private static readonly uint[] MantaPools = { 810027, 810028 };

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        [TestMethod]
        public void TheTwoMantaDropsRollSeparatelyAndOnlyTheRightTraderTakesEach()
        {
            var roll = 0;
            using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (min, max) => max == 100 ? roll : min);
            var map = EnterAbyss(harness, TantalusWaypoint);
            var joss = Npc(map, 510053);
            var maxwell = Npc(map, 510050);
            Spawn(map, MantaPools);
            foreach (var pool in MantaPools)
            {
                var mantas = Alive(map).Where(creature => creature.SpawnPool?.DbId == pool).ToArray();
                Assert.HasCount(3, mantas);
                Assert.IsTrue(mantas.All(one => one.DbId == 810026 && one.TargetCategory == TargetCategory.Hostile));
                var centre = pool == 810027 ? new Vector2(-345, -80) : new Vector2(-330, -200);
                foreach (var manta in mantas)
                {
                    Assert.IsTrue(map.NavMesh.IsOnMesh(manta.Position));
                    Assert.IsLessThan(10f, Vector2.Distance(centre, new(manta.Position.X, manta.Position.Z)), $"pool {pool} spread");
                    Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", manta.Position));
                    Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", manta.Position - 0.35f * Vector3.UnitY));
                }
            }
            var before = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
            Assert.IsFalse(Holds(before, BarbItem) || Holds(before, CardItem));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, joss, Card));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, maxwell, Barbs));
            var trade = R.Offer(harness, joss, Barbs);
            var agent = R.Offer(harness, maxwell, Card);
            Accept(harness, maxwell, Card);
            Accept(harness, joss, Barbs);
            Assert.IsEmpty(Topics(harness, joss, Barbs));
            Assert.IsEmpty(Topics(harness, maxwell, Card));
            foreach (var mission in new[] { Barbs, Card })
                Assert.HasCount(2, harness.Manager.BuildStatusSnapshot(harness.Client.Player)[mission].ObjectivesList.Single().IndicatorList);

            roll = 75;
            var miss = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
            Assert.IsFalse(Holds(miss, BarbItem) || Holds(miss, CardItem));
            roll = 74;
            var first = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
            Assert.IsTrue(Holds(first, BarbItem));
            Assert.IsFalse(Holds(first, CardItem));
            Assert.AreEqual(0U, R.Held(harness, BarbItem));
            WildernessAliaBranchesTests.FillCategory(harness, MissionFiller, 50);
            PickUp(harness, first);
            Assert.IsTrue(Holds(first, BarbItem), "full mission bag leaves it on the corpse");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionFiller);
            PickUp(harness, first);
            Assert.AreEqual(1U, R.Held(harness, BarbItem));

            roll = 50;
            var second = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
            Assert.IsFalse(Holds(second, CardItem));
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionFiller);
            PickUp(harness, second);
            Assert.AreEqual(2U, R.Held(harness, BarbItem));
            roll = 49;
            var both = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
            Assert.IsTrue(Holds(both, CardItem) && Holds(both, BarbItem));
            for (var i = 0; i < 10; i++)
                WildernessAliaBranchesTests.FreeOneSlot(harness, MissionFiller);
            harness.Drain();
            PickUp(harness, both);
            CheckCompletion(harness.Drain(), Card, 1);
            Assert.AreEqual(1U, R.Held(harness, CardItem));
            Assert.AreEqual(3U, R.Held(harness, BarbItem));
            AshenRuntime.Reload(harness);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Barbs));
            var capped = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
            Assert.IsFalse(Holds(capped, CardItem) || Holds(capped, BarbItem), "card complete and barbs abandoned");
            Assert.AreEqual(3U, R.Held(harness, BarbItem));
            Accept(harness, joss, Barbs);
            var packets = new List<PythonPacket>();
            for (var i = 4U; i <= 10; i++)
            {
                var next = AshenScavengerTests.Kill(harness, map, 810026, MantaPools);
                Assert.IsTrue(Holds(next, BarbItem));
                Assert.IsFalse(Holds(next, CardItem));
                PickUp(harness, next);
                packets.AddRange(harness.Drain());
                Assert.AreEqual(i, R.Held(harness, BarbItem));
            }
            CheckCompletion(packets, Barbs, 1);
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, map, 810026, MantaPools), BarbItem));
            harness.MoveTo(joss.Position);
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, joss.EntityId, Card, 0));
            FailedTurnInPaysNothing(harness, maxwell, Card, 0);
            Assert.AreEqual(1U, R.Held(harness, CardItem));
            TurnIn(harness, maxwell, Card, 55000, 4400);
            Assert.AreEqual(0U, R.Held(harness, CardItem));
            Assert.AreEqual(1U, R.Held(harness, agent.SelectableReward[0].ItemTemplateId));
            Assert.AreEqual(10U, R.Held(harness, BarbItem), "Maxwell leaves Joss's items alone");
            FullBagWaits(harness, joss, Barbs, 0, GearFiller);
            FailedTurnInPaysNothing(harness, joss, Barbs, 0);
            Assert.AreEqual(10U, R.Held(harness, BarbItem));
            TurnIn(harness, joss, Barbs, 110000, 6600);
            Assert.AreEqual(0U, R.Held(harness, BarbItem));
            Assert.AreEqual(1U, R.Held(harness, trade.SelectableReward[0].ItemTemplateId));
        }

        private static void CheckCompletion(IEnumerable<PythonPacket> packets, uint mission, uint objective)
        {
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet =>
                packet.MissionId == mission && packet.ObjectiveId == objective), $"{mission}.{objective} completed once");
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet =>
                packet.MissionId == mission && packet.IsCompleteable), $"{mission} now ready");
        }

        private static void TurnIn(WildernessRuntimeTestHarness harness, Creature npc, uint mission, uint xp, uint credits)
        {
            R.CompleteAndCheckReward(harness, npc, mission, 0, xp, credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == mission));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, npc, mission));
        }

        // Feed the area service the accepted walk in steps of at most a metre. The test clock
        // advances separately so the hold can be checked on both sides of the three-minute mark.
        private static void Walk(WildernessRuntimeTestHarness harness, MapChannel map, Vector3 to)
        {
            var from = harness.Client.Player.Position;
            var path = map.NavMesh.FindPath(from, to, out var complete);
            Assert.IsNotNull(path);
            Assert.IsTrue(complete, $"walk to {to}");
            var areas = new MissionAreaService(() => harness.Manager);
            foreach (var corner in path)
            {
                var count = Math.Max(1, (int)Math.Ceiling(Vector3.Distance(from, corner)));
                var start = from;
                for (var i = 1; i <= count; i++)
                {
                    var next = Vector3.Lerp(start, corner, i / (float)count);
                    harness.MoveTo(next);
                    areas.RecordAcceptedMovement(harness.Client, from, next);
                    from = next;
                }
            }
            harness.Manager.Scenes.Tick(map);
            harness.Drain();
        }

        [TestMethod]
        public void CarrPaysAtThreeMinutesWhileAnotherDefenceIsStillRunning()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(harness, Charon);
            var carr = Npc(map, 810024);
            using var mate = new Mate(harness, map, Charon);
            var offer = R.Offer(harness, carr, Guard);
            Assert.HasCount(4, offer.SelectableReward);
            Accept(harness, carr, Guard);
            harness.Manager.Scenes.Resume(harness.Client);
            mate.Accept(carr, Guard);
            harness.Manager.Scenes.Resume(mate.Client);
            E.Tick(harness, map, 181000);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Guard, 1));
            Assert.IsNull(E.SceneCreature(harness, map, Guard, "wave-1-1"), "the clock starts at the tunnel");
            var start = harness.UtcNow;
            Walk(harness, map, new Vector3(34, 515.3f, -186));
            var turret = E.SceneCreature(harness, map, Guard, "ward-1");
            Assert.IsNotNull(turret);
            Assert.AreEqual(550006U, turret.DbId);
            Assert.AreNotSame(turret, mate.SceneCreature(Guard, "ward-1"));
            Assert.HasCount(1, harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Guard].ObjectivesList);

            void Advance(int milliseconds)
            {
                var remaining = milliseconds - (int)(harness.UtcNow - start).TotalMilliseconds;
                Assert.IsGreaterThan(0, remaining);
                E.Tick(harness, map, remaining);
            }
            for (var wave = 1; wave <= 3; wave++)
            {
                if (wave > 1)
                {
                    Advance((wave - 1) * 60000 - 1);
                    Assert.IsNull(E.SceneCreature(harness, map, Guard, $"wave-{wave}-1"));
                    Advance((wave - 1) * 60000);
                }
                for (var member = 1; member <= 2; member++)
                {
                    var foe = E.SceneCreature(harness, map, Guard, $"wave-{wave}-{member}");
                    Assert.IsNotNull(foe, $"wave {wave}, soldier {member}");
                    Assert.AreEqual(531001U, foe.DbId);
                    Assert.IsTrue(foe.SceneAttackPastLeash);
                    Assert.IsTrue(map.NavMesh.FindPath(foe.Position, turret.Position, out var reached) != null && reached);
                    E.Die(harness, map, foe);
                }
                if (wave == 2)
                {
                    AshenRuntime.Reload(harness);
                    harness.Manager.Scenes.Resume(harness.Client);
                    Assert.IsNull(E.SceneCreature(harness, map, Guard, "wave-1-1"), "a dead attacker stays dead");
                }
            }
            // A second player arrives in the same tunnel just before the first hold ends.
            var approach = Enumerable.Range(0, 21).Select(i => new Vector3(44 - i * 0.5f, 513.3f + i * 0.1f, -186)).ToArray();
            mate.WalkAlong(map, approach);
            Assert.IsNotNull(mate.SceneCreature(Guard, "wave-1-1"));
            Advance(179999);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Guard, 1));
            var packets = E.Tick(harness, map, 1).ToList();
            packets.AddRange(E.Tick(harness, map, 250));
            CheckCompletion(packets, Guard, 1);
            Assert.IsNull(E.SceneCreature(harness, map, Guard, "ward-1"));
            Assert.AreEqual(MissionObjectiveState.Incomplete, mate.Of(Guard, 1));
            Assert.IsNotNull(mate.SceneCreature(Guard, "ward-1"));
            FullBagWaits(harness, carr, Guard, 0, GearFiller);
            FailedTurnInPaysNothing(harness, carr, Guard, 0);
            TurnIn(harness, carr, Guard, 120000, 6750);
            Assert.IsFalse(mate.Client.Player.Missions[Guard].Completeable);
            Assert.IsNotNull(mate.SceneCreature(Guard, "wave-1-1"), "Carr's payout leaves the other attack intact");
        }

        [TestMethod]
        public void LosingTheTunnelFailsTheHoldAndAbandoningCancelsTheWaves()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(harness, Charon);
            var carr = Npc(map, 810024);
            void Start()
            {
                Accept(harness, carr, Guard);
                harness.Manager.Scenes.Resume(harness.Client);
                Walk(harness, map, new Vector3(34, 515.3f, -186));
                E.Tick(harness, map, 250);
                Assert.IsNotNull(E.SceneCreature(harness, map, Guard, "wave-1-1"));
            }
            Start();
            E.Die(harness, map, E.SceneCreature(harness, map, Guard, "ward-1"));
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, Guard, 1));
            Assert.IsFalse(harness.Client.Player.Missions[Guard].Completeable);
            Assert.IsTrue(harness.Manager.TryClear(harness.Client, Guard));
            E.Tick(harness, map, 250);
            Start();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Guard));
            E.Tick(harness, map, 181000);
            Assert.IsFalse(Alive(map).Any(creature => creature.SpawnPool?.SceneActorRole?.StartsWith("wave-", StringComparison.Ordinal) == true));
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(Guard));
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, carr, Guard));
        }

        private static List<PythonPacket> Place(WildernessRuntimeTestHarness harness, MapChannel map, int site, uint argument = 1)
        {
            var device = P.SceneObject(harness, map, Styx, $"gauge-{site}");
            harness.MoveTo(device.Position + Vector3.UnitZ);
            harness.Drain();
            var before = map.PerformRecovery.Count;
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = device.EntityId, ActionId = ActionId.UseObject, ActionArgId = argument
            });
            if (map.PerformRecovery.Count > before)
            {
                var perform = map.PerformRecovery.Last();
                map.PerformRecovery.Remove(perform);
                ActorActionManager.Instance.PerformRecovery(map, perform);
            }
            var log = harness.Drain().ToList();
            for (var round = 0; round < 2; round++)
            {
                harness.Manager.Scenes.Tick(map);
                harness.Manager.Credit.Deliver(harness.Client);
                log.AddRange(harness.Drain());
            }
            return log;
        }

        [TestMethod]
        public void SixDifferentGaugesInAnyOrderUseExactlySixItems()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(harness, Charon);
            var bester = Npc(map, 810025);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(map, 810024), Styx));
            Assert.HasCount(4, R.Offer(harness, bester, Styx).SelectableReward);
            WildernessAliaBranchesTests.FillCategory(harness, MissionFiller, 50);
            harness.MoveTo(bester.Position);
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, bester.EntityId, Styx));
            Assert.AreEqual(0U, R.Held(harness, Gauge));
            for (var i = 0; i < 6; i++)
                WildernessAliaBranchesTests.FreeOneSlot(harness, MissionFiller);
            Accept(harness, bester, Styx);
            harness.Manager.Scenes.Resume(harness.Client);
            Assert.AreEqual(6U, R.Held(harness, Gauge));
            foreach (var site in Enumerable.Range(1, 6))
            {
                var device = P.SceneObject(harness, map, Styx, $"gauge-{site}");
                Assert.AreEqual((24925U, 163U, (UseObjectState)55, true),
                    ((uint)device.EntityClassId, device.NameOverrideId, device.StateId, device.IsEnabled));
            }
            Place(harness, map, 4, argument: 3);
            Assert.AreEqual(6U, R.Held(harness, Gauge), "wrong use argument");
            var log = new List<PythonPacket>();
            var remaining = 6U;
            var placedSites = new HashSet<int>();
            foreach (var site in new[] { 4, 1, 6, 5, 2, 3 })
            {
                log.AddRange(Place(harness, map, site));
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Styx, (uint)site));
                Assert.AreEqual(--remaining, R.Held(harness, Gauge), $"one item at site {site}");
                Assert.AreEqual(remaining == 0, harness.Client.Player.Missions[Styx].Completeable);
                placedSites.Add(site);
                if (remaining > 0)
                {
                    var placed = P.SceneObject(harness, map, Styx, $"gauge-{site}");
                    Assert.AreEqual(((UseObjectState)56, false), (placed.StateId, placed.IsEnabled));
                    log.AddRange(Place(harness, map, site));
                    Assert.AreEqual(remaining, R.Held(harness, Gauge), "using the same site twice");
                }

                // Recreate the scene from the saved effects, including the point just before turn-in.
                var original = map.DynamicObjects.Where(obj => obj.SceneMissionId == Styx).ToArray();
                AshenIndraFacilityTests.Restart(harness, map, Styx);
                Assert.IsFalse(original.Any(obj => obj.IsInWorld), "the previous objects were removed");
                Assert.AreEqual(remaining, R.Held(harness, Gauge));
                Assert.AreEqual(remaining == 0, harness.Client.Player.Missions[Styx].Completeable);
                foreach (var number in Enumerable.Range(1, 6))
                {
                    var done = placedSites.Contains(number);
                    Assert.AreEqual(done ? MissionObjectiveState.Completed : MissionObjectiveState.Incomplete,
                        Objective(harness, Styx, (uint)number), $"site {number} after restoring {site}");
                    if (remaining == 0)
                        continue;
                    var restored = P.SceneObject(harness, map, Styx, $"gauge-{number}");
                    Assert.AreEqual((done ? (UseObjectState)56 : (UseObjectState)55, !done),
                        (restored.StateId, restored.IsEnabled), $"gauge {number} after restoring {site}");
                }
            }
            CheckCompletion(log, Styx, 3);
            Assert.AreEqual(6, log.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Styx));
            FullBagWaits(harness, bester, Styx, 0, GearFiller);
            FailedTurnInPaysNothing(harness, bester, Styx, 0);
            TurnIn(harness, bester, Styx, 110000, 6600);
            E.Tick(harness, map, 250);
            Assert.IsFalse(map.DynamicObjects.Any(obj => obj.SceneMissionId == Styx && obj.IsInWorld));
        }

        [TestMethod]
        public void APartnerPlacesOneGaugeForBothNearbyPlayersButNotForADistantPlayer()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(harness, Charon);
            var bester = Npc(map, 810025);
            using var mate = new Mate(harness, map, Charon);
            Accept(harness, bester, Styx);
            harness.Manager.Scenes.Resume(harness.Client);
            mate.Accept(bester, Styx);
            harness.Manager.Scenes.Resume(mate.Client);
            var first = mate.SceneObject(Styx, "gauge-1");
            harness.MoveTo(first.Position + Vector3.UnitX);
            mate.Use(map, first, 1);
            mate.Settle(map);
            Assert.AreEqual((MissionObjectiveState.Completed, 5U), (mate.Of(Styx, 1), mate.Held(Gauge)));
            Assert.AreEqual((MissionObjectiveState.Completed, 5U), (Objective(harness, Styx, 1), R.Held(harness, Gauge)));
            Assert.IsFalse(P.SceneObject(harness, map, Styx, "gauge-1").IsEnabled, "my copy shows my partner's placement");
            mate.Beside(Charon);
            Place(harness, map, 2);
            mate.Settle(map);
            Assert.AreEqual(4U, R.Held(harness, Gauge));
            Assert.AreEqual((MissionObjectiveState.Incomplete, 5U), (mate.Of(Styx, 2), mate.Held(Gauge)));
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Styx));
            mate.Settle(map);
            Assert.AreEqual(0U, R.Held(harness, Gauge));
            Assert.AreEqual(5U, mate.Held(Gauge));
            Assert.IsTrue(mate.SceneObject(Styx, "gauge-2").IsEnabled);
            Accept(harness, bester, Styx);
            harness.Manager.Scenes.Resume(harness.Client);
            Assert.AreEqual(6U, R.Held(harness, Gauge));
            Assert.IsTrue(P.SceneObject(harness, map, Styx, "gauge-1").IsEnabled);
        }

        private static void TakeCall(WildernessRuntimeTestHarness harness)
        {
            harness.Manager.OfferArrivalMissions(harness.Client);
            Assert.AreEqual(1, harness.Drain().OfType<DispenseRadioMissionPacket>().Count(packet => packet.MissionId == Rescue));
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, Rescue));
            Assert.AreEqual(1, harness.Drain().OfType<MissionGainedPacket>().Count(packet => packet.MissionId == Rescue));
            harness.Manager.Scenes.Resume(harness.Client);
        }

        private static void StopPatrolMember(WildernessRuntimeTestHarness harness, MapChannel map, int member)
        {
            var actor = E.SceneCreature(harness, map, Rescue, $"patrol-{member}");
            Assert.IsNotNull(actor, $"patrol member {member}");
            Assert.AreEqual((810029U, TargetCategory.Hostile), (actor.DbId, actor.TargetCategory), "separate from Product Recall");
            AshenScavengerTests.KillForGood(harness, map, actor);
            E.Tick(harness, map, 250);
            E.Tick(harness, map, 250);
        }

        [TestMethod]
        public void OnlyTheWholePatrolUnlocksGrangerAndTheRescuePaysOnceByRadio()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            harness.Manager.OfferArrivalMissions(harness.Client);
            Assert.IsFalse(harness.Drain().OfType<DispenseRadioMissionPacket>().Any(packet => packet.MissionId == Rescue));
            var map = EnterAbyss(harness, new Vector3(-173, 549.25f, 503));
            TakeCall(harness);
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Rescue, 0, null));
            Assert.IsNull(E.SceneCreature(harness, map, Rescue, "patrol-1"));
            var granger = Npc(map, 510058);
            Assert.AreEqual(1749U, granger.Npc.NpcPackageId);
            Walk(harness, map, granger.Position);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Rescue, 1));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Rescue, 2));
            Assert.HasCount(2, harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Rescue].ObjectivesList);
            Assert.IsEmpty(Topics(harness, granger, Rescue), "cannot skip the fight");
            StopPatrolMember(harness, map, 2);
            AshenRuntime.Reload(harness);
            harness.Manager.Scenes.Resume(harness.Client);
            Assert.IsNull(E.SceneCreature(harness, map, Rescue, "patrol-2"));
            StopPatrolMember(harness, map, 3);
            Assert.IsEmpty(Topics(harness, granger, Rescue));
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, granger.EntityId, Rescue, 2, 1));
            StopPatrolMember(harness, map, 1);
            Assert.IsFalse(harness.Client.Player.Missions[Rescue].Completeable, "Granger still needs to speak");
            Talk(harness, granger, Rescue, 2);
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, granger.EntityId, Rescue, 0));
            WildernessAliaBranchesTests.FillCategory(harness, GearFiller, 50);
            harness.FillInbox();
            var full = harness.Context.ReadRewardTotals();
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Rescue, 0, null));
            Assert.AreEqual(full, harness.Context.ReadRewardTotals());
            WildernessAliaBranchesTests.FreeOneSlot(harness, GearFiller);
            var before = harness.Context.ReadRewardTotals();
            harness.Context.BeforeSave = _ => throw new DbUpdateException("Injected radio reward failure");
            try
            {
                Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Rescue, 0, null));
            }
            finally
            {
                harness.Context.BeforeSave = null;
            }
            Assert.AreEqual(before, harness.Context.ReadRewardTotals());
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Rescue, 0, null));
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Rescue));
            var paid = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + 130000U, before.Credits + 6900), (paid.Experience, paid.Credits));
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Rescue, 0, null));
        }

        [TestMethod]
        public void AbandoningAfterThePatrolDoesNotUnlockANewRescue()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var bank = new Vector3(-173, 549.25f, 503);
            var map = EnterAbyss(harness, bank);
            TakeCall(harness);
            var granger = Npc(map, 510058);
            Walk(harness, map, granger.Position);
            for (var member = 1; member <= 3; member++)
                StopPatrolMember(harness, map, member);
            Assert.IsNotEmpty(Topics(harness, granger, Rescue));
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Rescue));
            E.Tick(harness, map, 250);
            harness.MoveTo(bank);
            harness.Drain();
            TakeCall(harness);
            Walk(harness, map, granger.Position);
            Assert.IsNotNull(E.SceneCreature(harness, map, Rescue, "patrol-1"));
            Assert.IsEmpty(Topics(harness, granger, Rescue));
        }
    }
}
