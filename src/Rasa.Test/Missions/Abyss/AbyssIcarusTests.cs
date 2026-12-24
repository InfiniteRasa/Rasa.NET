using System;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Structures;
using Rasa.Structures.Char;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using N = AbyssIcarusNpcsV1;
    using Edge = AbyssOnTheEdgeV1;
    using Stingers = AbyssStingersV1;
    using King = AbyssScorpionKingV1;
    using Sally = AbyssArchaeologicusInterruptusV1;

    /// <summary>
    /// Abyss set 1 played through on the harness (Abyss 2028 as the server loads it): each mission offered only by its giver with
    /// its four rewards, the chain's order, the talks, the drops (a kill is not the pickup, the rate written out), the kills
    /// (only the right creature counts), a reload, an abandon, a full bag and a failed save, the reward once. The client's ids
    /// are pinned in AbyssMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssIcarusTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)
        private const uint MissionItemFiller = 11519;      // as PlateauCampResistanceTests

        /// <summary>Icarus Post's waypoint 372 and Tantalus Base's 373 (the World DB's teleporter rows).</summary>
        internal static readonly Vector3 IcarusWaypoint = new(-16.40338f, 536.2628f, -545.06109f);
        internal static readonly Vector3 TantalusWaypoint = new(-438.5695f, 532.0664f, -137.205f);

        private static readonly uint[] CauldronPools = N.CauldronGranitours.Select(pool => pool.Pool).ToArray();

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Walters, Heard and Stanzler stand at Icarus Post (TaRapedia's places), on the ground, walked to from the post's waypoint;
        /// Perry in Tantalus High Command (moved there by set 3), walked to from the Tantalus waypoint; each NPC of the set is friendly.
        /// </summary>
        [TestMethod]
        public void TheIcarusNpcsStandAtThePost()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            foreach (var (pool, at, from) in new (uint, (double X, double Y, double Z), Vector3)[]
            {
                (N.Walters, N.WaltersAt, IcarusWaypoint), (N.Heard, N.HeardAt, IcarusWaypoint), (N.Stanzler, N.StanzlerAt, IcarusWaypoint),
                (N.Whitney, AbyssPenumbraThreeNpcsV1.WhitneyAt, IcarusWaypoint), (N.Perry, AbyssPenumbraTwoNpcsV1.PerryAt, TantalusWaypoint)
            })
            {
                var npc = Npc(abyss, pool);
                Assert.IsLessThan(0.5f, Vector2.Distance(new(npc.Position.X, npc.Position.Z), new((float)at.X, (float)at.Z)), $"{pool} at its place");
                AssertOnGround(abyss, npc.Position, $"NPC {pool}");
                Assert.AreEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[npc.DbId].TargetCategory, $"{pool} friendly");
                Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(from) ?? from, npc.Position, out var walked) != null && walked,
                    $"{pool} walked to from its waypoint");
            }
        }

        /// <summary>
        /// On The Edge: Walters offers it (and nobody else) with the four stacks; Walters hears no objective; Perry at Tantalus Base
        /// hears its one talk (a reload before keeps it open); a full bag waits, a failed save pays nothing; Perry pays the stack
        /// chosen, once; it is not offered again.
        /// </summary>
        [TestMethod]
        public void OnTheEdgeReportsToPerry()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var walters = Npc(abyss, N.Walters);
            var offer = WildernessRanjaGorgeTests.Offer(harness, walters, Edge.MissionId);
            CollectionAssert.AreEquivalent(new[] { Edge.AdvancedMedPack, Edge.ArmorCharger, Edge.ConcussionGrenade, Edge.FragGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            foreach (var other in new[] { N.Heard, N.Stanzler, N.Whitney })
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, other), Edge.MissionId), $"not {other}'s to give");
            Accept(harness, walters, Edge.MissionId);
            Assert.IsEmpty(Topics(harness, walters, Edge.MissionId), "Walters hears no objective");
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Edge.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.AreEqual(N.MapContextId, marker.MapContextId, "the marker on Abyss");

            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Edge.MissionId, Edge.Report), "open after a reload");
            harness.MoveTo(TantalusWaypoint);
            harness.Drain();
            var perry = Npc(abyss, N.Perry);
            Assert.AreEqual(N.PerryPackage, perry.Npc.NpcPackageId, "Perry's package");
            Assert.IsLessThan((float)Edge.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(perry.Position.X, perry.Position.Z)), "the marker at Perry");
            Talk(harness, perry, Edge.MissionId, Edge.Report);
            Assert.IsTrue(harness.Client.Player.Missions[Edge.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, walters.EntityId, Edge.MissionId, 1), "not Walters' to take");

            FullBagWaits(harness, perry, Edge.MissionId, 1, ConsumableFiller);
            FailedTurnInPaysNothing(harness, perry, Edge.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, perry, Edge.MissionId, 1, Edge.Experience, Edge.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Edge.MissionId), "MissionRewarded once");
            var stacks = new System.Collections.Generic.Dictionary<uint, uint>
            {
                [Edge.AdvancedMedPack] = 2, [Edge.ArmorCharger] = 2, [Edge.ConcussionGrenade] = 4, [Edge.FragGrenade] = 4
            };
            var chosen = offer.SelectableReward[1].ItemTemplateId;
            Assert.AreEqual(stacks[chosen], WildernessRanjaGorgeTests.Held(harness, chosen), "the whole stack chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, walters, Edge.MissionId), "done once");
        }

        /// <summary>
        /// Stingers: Stanzler's, with the four vests; The Scorpion King not yet. No stinger drops before it. Accepted, Stanzler
        /// hears no objective; a marker on each Cauldron pool. A Granitour drops the stinger under 75 (75 misses, 74 drops); a death
        /// is not a pickup; a full bag leaves it on the corpse. Six stingers complete 1 once (a reload at three keeps the count, an
        /// abandon at four keeps the stingers and they count again); a seventh kill drops none. A full bag waits, a failed save
        /// pays nothing and keeps them; Stanzler takes the six and pays the vest chosen, once; then he offers The Scorpion King.
        /// </summary>
        [TestMethod]
        public void StingersComeOffTheCauldronGranitours()
        {
            var percentile = 0;
            using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (minimum, maximum) => maximum == 100 ? percentile : minimum);
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var stanzler = Npc(abyss, N.Stanzler);
            Spawn(abyss, CauldronPools);
            foreach (var (pool, at) in N.CauldronGranitours)
                foreach (var granitour in Alive(abyss).Where(creature => creature.SpawnPool?.DbId == pool))
                {
                    Assert.AreEqual(N.Granitour, granitour.DbId, $"pool {pool}'s Granitour");
                    Assert.IsTrue(abyss.NavMesh.IsOnMesh(granitour.Position), $"{pool}'s Granitour on the navmesh at {granitour.Position}");
                }

            var offer = WildernessRanjaGorgeTests.Offer(harness, stanzler, Stingers.MissionId);
            CollectionAssert.AreEquivalent(new[] { Stingers.ReflectiveVest, Stingers.HazmatVest, Stingers.MotorAssistVest, Stingers.MechVest },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, stanzler, King.MissionId), "The Scorpion King after Stingers");
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools), Stingers.StingerTemplate), "no stinger before the mission");

            Accept(harness, stanzler, Stingers.MissionId);
            Assert.IsEmpty(Topics(harness, stanzler, Stingers.MissionId), "Stanzler hears no objective: the stingers count as they are picked up");
            var markers = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Stingers.MissionId].ObjectivesList.Single().IndicatorList;
            Assert.HasCount(CauldronPools.Length, markers, "a marker on each Cauldron pool");
            Assert.IsTrue(markers.All(marker => marker.MapContextId == N.MapContextId), "on Abyss");

            percentile = 75;                                  // the rate written out (ESTIMATE 75 %)
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools), Stingers.StingerTemplate), "75 misses");
            percentile = 74;
            var first = AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools);
            Assert.IsTrue(Holds(first, Stingers.StingerTemplate), "74: the stinger drops");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "a death is not a pickup");
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            PickUp(harness, first);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "no room");
            Assert.IsTrue(Holds(first, Stingers.StingerTemplate), "still on the corpse");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            PickUp(harness, first);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "picked up once there is room");

            percentile = 0;
            var packets = harness.Drain().Cast<object>().ToList();
            for (var count = 2; count <= Stingers.Count; count++)
            {
                WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
                var loot = AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools);
                Assert.IsTrue(Holds(loot, Stingers.StingerTemplate), $"stinger {count} dropped");
                PickUp(harness, loot);
                packets.AddRange(harness.Drain());
                if (count == 3)
                {
                    AshenRuntime.Reload(harness);
                    harness.Drain();
                    Assert.AreEqual(3U, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "kept at a reload");
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Stingers.MissionId, Stingers.Collect), "three of six");
                }
                if (count == 4)
                {
                    Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Stingers.MissionId));
                    harness.Drain();
                    Assert.AreEqual(4U, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "kept at an abandon");
                    Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools), Stingers.StingerTemplate), "no stinger while it is dropped");
                    Accept(harness, stanzler, Stingers.MissionId);
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Stingers.MissionId, Stingers.Collect), "four held count again, two to go");
                    packets = harness.Drain().Cast<object>().ToList();
                }
            }
            Assert.AreEqual(Stingers.Count, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "six stingers");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Stingers.MissionId, Stingers.Collect), "1 done");
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Stingers.MissionId && packet.ObjectiveId == Stingers.Collect), "ObjectiveCompleted once");
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Stingers.MissionId && packet.IsCompleteable), "MissionCompleteable once");
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools), Stingers.StingerTemplate), "a seventh kill drops none");

            FullBagWaits(harness, stanzler, Stingers.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, stanzler, Stingers.MissionId, 0);
            Assert.AreEqual(Stingers.Count, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, stanzler, Stingers.MissionId, 0, Stingers.Experience, Stingers.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Stingers.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the vest chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Stingers.StingerTemplate), "Stanzler takes the six");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, stanzler, Stingers.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, stanzler, King.MissionId), "The Scorpion King now");
        }

        /// <summary>
        /// The Scorpion King: after Stingers, Stanzler's, with the four boots. The Colony King alone in his pool, hostile, on the
        /// navmesh inside his marker; a Granitour drops no egg sac; his corpse holds it, a kill is not the pickup; the pickup
        /// completes 1 once and opens 2 (Stanzler hears it, not before); a reload keeps it; a full bag waits, a failed save pays
        /// nothing; Stanzler takes the sac and pays the boots chosen, once.
        /// </summary>
        [TestMethod]
        public void TheScorpionKingsEggSacGoesToStanzler()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var stanzler = Npc(abyss, N.Stanzler);
            SeedCompleted(harness, Stingers.MissionId);
            var offer = WildernessRanjaGorgeTests.Offer(harness, stanzler, King.MissionId);
            CollectionAssert.AreEquivalent(new[] { King.BioBoots, King.MechBoots, King.GravitonBoots, King.StealthBoots },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, N.Whitney), King.MissionId), "not Whitney's to give");
            Accept(harness, stanzler, King.MissionId);
            Assert.IsEmpty(Topics(harness, stanzler, King.MissionId), "Stanzler does not hear 2 before the egg sac");

            var king = Boss(harness, abyss, N.ColonyKingPool, N.ColonyKing, N.ColonyKingAt);
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[King.MissionId].ObjectivesList.Single(entry => entry.ObjectiveId == King.Acquire).IndicatorList.Single();
            Assert.IsLessThanOrEqualTo((float)King.BossMarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(king.Position.X, king.Position.Z)), "inside his marker");
            Spawn(abyss, CauldronPools);
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, N.Granitour, CauldronPools), King.EggSacTemplate), "a Granitour drops no egg sac");

            var loot = Kill(harness, abyss, N.ColonyKing);
            Assert.IsTrue(Holds(loot, King.EggSacTemplate), "the corpse holds the egg sac");
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, King.EggSacTemplate),
                Objective(harness, King.MissionId, King.Acquire)), "a kill is not the pickup");
            harness.Drain();
            PickUp(harness, loot);
            var packets = harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, King.EggSacTemplate), "the egg sac");
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == King.MissionId && packet.ObjectiveId == King.Acquire), "ObjectiveCompleted once");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, King.MissionId, King.Acquire), Objective(harness, King.MissionId, King.Return)), "kept at a reload");

            harness.MoveTo(IcarusWaypoint);
            harness.Drain();
            Talk(harness, stanzler, King.MissionId, King.Return);
            Assert.IsTrue(harness.Client.Player.Missions[King.MissionId].Completeable, "done");
            FullBagWaits(harness, stanzler, King.MissionId, 1, GearFiller);
            FailedTurnInPaysNothing(harness, stanzler, King.MissionId, 1);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, King.EggSacTemplate), "the egg sac kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, stanzler, King.MissionId, 1, King.Experience, King.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == King.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the boots chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, King.EggSacTemplate), "Stanzler takes the egg sac");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, stanzler, King.MissionId), "done once");
        }

        /// <summary>An abandon keeps the egg sac (the player's own); taken again, the held sac completes 1 at once and opens 2.</summary>
        [TestMethod]
        public void TheScorpionKingAbandonedCountsTheHeldEggSac()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Stingers.MissionId);
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var stanzler = Npc(abyss, N.Stanzler);
            Accept(harness, stanzler, King.MissionId);
            Boss(harness, abyss, N.ColonyKingPool, N.ColonyKing, N.ColonyKingAt);
            PickUp(harness, Kill(harness, abyss, N.ColonyKing));
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, King.MissionId));
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, King.EggSacTemplate), "kept at the abandon");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, stanzler, King.MissionId), "offered again");
            Accept(harness, stanzler, King.MissionId);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, King.MissionId, King.Acquire), Objective(harness, King.MissionId, King.Return)), "the held egg sac counts");
        }

        /// <summary>
        /// Archaeologicus Interruptus: Whitney's (not Stanzler's), with the four vests. Mustang Sally alone in her pool by the
        /// obelisks, hostile, on the navmesh inside her marker; a Granitour is not her; her kill completes it once (kept at a
        /// reload); a full bag waits, a failed save pays nothing; Whitney pays the vest chosen, once; an abandon before drops it.
        /// </summary>
        [TestMethod]
        public void MustangSallyLeavesTheObelisks()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var whitney = Npc(abyss, N.Whitney);
            var offer = WildernessRanjaGorgeTests.Offer(harness, whitney, Sally.MissionId);
            CollectionAssert.AreEquivalent(new[] { Sally.BioVest, Sally.MechVest, Sally.GravitonVest, Sally.StealthVest },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, N.Stanzler), Sally.MissionId), "not Stanzler's to give");
            Accept(harness, whitney, Sally.MissionId);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Sally.MissionId), "an abandon");
            harness.Drain();
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, whitney, Sally.MissionId), "offered again");
            Accept(harness, whitney, Sally.MissionId);
            Assert.IsEmpty(Topics(harness, whitney, Sally.MissionId), "Whitney hears no objective");

            var sally = Boss(harness, abyss, N.MustangSallyPool, N.MustangSally, N.MustangSallyAt);
            var obelisk = new Vector2(-341, -535);
            Assert.IsLessThan(30f, Vector2.Distance(obelisk, new(sally.Position.X, sally.Position.Z)), "by the obelisks");
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Sally.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.IsLessThanOrEqualTo((float)Sally.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(sally.Position.X, sally.Position.Z)), "inside her marker");
            Spawn(abyss, CauldronPools);
            Kill(harness, abyss, N.Granitour);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Sally.MissionId, Sally.Kill), "a Granitour is not Mustang Sally");

            Kill(harness, abyss, N.MustangSally);
            var packets = harness.Drain();
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Sally.MissionId && packet.ObjectiveId == Sally.Kill), "ObjectiveCompleted once");
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Sally.MissionId && packet.IsCompleteable), "MissionCompleteable once");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.IsTrue(harness.Client.Player.Missions[Sally.MissionId].Completeable, "kept at a reload");

            harness.MoveTo(IcarusWaypoint);
            harness.Drain();
            FullBagWaits(harness, whitney, Sally.MissionId, 2, GearFiller);
            FailedTurnInPaysNothing(harness, whitney, Sally.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, whitney, Sally.MissionId, 2, Sally.Experience, Sally.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Sally.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the vest chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, whitney, Sally.MissionId), "done once");
        }

        /// <summary>A boss alone in its pool at its place: hostile, on the navmesh.</summary>
        private static Creature Boss(WildernessRuntimeTestHarness harness, MapChannel map, uint pool, uint id, (double X, double Y, double Z) at)
        {
            Spawn(map, pool);
            var boss = Alive(map).Where(creature => creature.DbId == id).ToArray();
            Assert.HasCount(1, boss, $"{id} alone");
            Assert.AreEqual(pool, boss[0].SpawnPool?.DbId, $"{id} in its pool");
            Assert.AreEqual(TargetCategory.Hostile, CreatureManager.Instance.LoadedCreatures[id].TargetCategory, $"{id} hostile");
            Assert.IsTrue(map.NavMesh.IsOnMesh(boss[0].Position), $"{id} on the navmesh at {boss[0].Position}");
            Assert.IsLessThan(1f, Vector2.Distance(new(boss[0].Position.X, boss[0].Position.Z), new((float)at.X, (float)at.Z)), $"{id} at its place");
            return boss[0];
        }

        /// <summary>Completed Abyss missions in the character's history (as ThunderheadSubstationTests.SeedCompleted), then a reload.</summary>
        internal static void SeedCompleted(WildernessRuntimeTestHarness harness, params uint[] completed)
        {
            using (var unit = harness.CreateChar())
                unit.ExecuteTransaction(() =>
                {
                    foreach (var mission in completed)
                        unit.CharacterMissions.Runtime.Add(new CharacterMissionHistoryEntry
                        {
                            CharacterId = harness.Client.Player.Id,
                            MissionId = mission,
                            AssignmentId = Guid.NewGuid().ToString("N"),
                            AssignmentGeneration = 1,
                            ContentRevision = AbyssMissionDataV1.Revision,
                            CompletedAtUtc = harness.UtcNow,
                            RewardedAtUtc = harness.UtcNow,
                            Outcome = (uint)MissionState.Completed,
                            Rewarded = true
                        });
                });
            AshenRuntime.Reload(harness);
        }

        /// <summary>Abyss as the server loads it (as ThunderheadSubstationTests.EnterThunderhead), the player at <paramref name="at"/>.</summary>
        internal static MapChannel EnterAbyss(WildernessRuntimeTestHarness harness, Vector3? at = null)
        {
            var map = harness.Maps.MapChannelArray.TryGetValue(AbyssMissionDataV1.MapContextId, out var loaded)
                ? loaded
                : PlateauInstanceMaps.LoadMap(harness, AbyssMissionDataV1.MapContextId);
            var client = harness.Client;
            CellManager.Instance.RemoveFromWorld(client);
            client.Player.MapChannel.ClientList.Remove(client);
            client.Player.MapChannel = map;
            client.Player.RuntimeMapChannel = map;
            client.Player.MapContextId = AbyssMissionDataV1.MapContextId;
            map.ClientList.Add(client);
            harness.MoveTo(at ?? IcarusWaypoint);
            CellManager.Instance.AddToWorld(client);
            harness.Drain();
            return map;
        }
    }
}
