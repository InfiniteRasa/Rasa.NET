using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using static ThunderheadSubstationTests;
    using B = ThunderheadBaseNpcsV1;
    using N = ThunderheadSubstationNpcsV1;
    using Crew = ThunderheadCleaningCrewV1;
    using Waypoint = ThunderheadWarpedWaypointV1;
    using Pass = ThunderheadSupplyPassV1;
    using Translating = ThunderheadToughTranslatingV1;
    using Atta = ThunderheadAttaBoyV1;
    using E = MarshesEscortsTests;

    /// <summary>
    /// Thunderhead set 4 played through on the harness (Ligo Thunderhead 1911 as the server loads it): Thunderhead Base and Larai.
    /// Each mission offered only by its giver after its prerequisite, with its rewards; the kill counts (the squad's credit),
    /// the hidden tracker and the guide to Hank, Esoobac's matrix and the locked console, Eiserloh's two answers to the
    /// delivery, the quiz's pages (right, wrong and again), the glands' drop; a reload, an abandon, a full bag and a failed save;
    /// the reward once. The client's ids are pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadBaseTests
    {
        private const uint MissionItemFiller = 11519;      // as PlateauCampResistanceTests (inventory category 4)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)

        private static Vector3 At((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Cleaning Crew: Tonnes' (not Hank's, not Jacobs'), with the four armour pieces; the pools' creatures on the navmesh
        /// inside their markers; 8 Flaregashers and 12 Lashers (a Vashtar Pass Lasher is not one of them), kept at a reload;
        /// the guide to Hank opens only when both are done, the tracker never shows; a full bag waits, a failed save pays
        /// nothing; Hank pays once; Hank offers Warped Waypoint now.
        /// </summary>
        [TestMethod]
        public void CleaningCrewClearsTheWayToHank()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.TonnesAt));
            var tonnes = Npc(thunderhead, B.Tonnes);
            var hank = Npc(thunderhead, B.Hank);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, hank, Waypoint.MissionId), "not before Cleaning Crew");
            var offer = WildernessRanjaGorgeTests.Offer(harness, tonnes, Crew.MissionId);
            CollectionAssert.AreEquivalent(new[] { Crew.BioVest, Crew.MechLegs, Crew.GravitonVest, Crew.StealthVest },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            foreach (var other in new[] { hank, Npc(thunderhead, N.Jacobs) })
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, other, Crew.MissionId), $"not {other.DbId}'s to give");
            Accept(harness, tonnes, Crew.MissionId);
            var status = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Crew.MissionId];
            CollectionAssert.AreEquivalent(new[] { Crew.Flaregashers, Crew.Lashers }, status.ObjectivesList.Select(objective => objective.ObjectiveId).ToArray(),
                "1 and 4 shown; the tracker, the guide and the opener not");

            var flare = B.FlaregasherPools.Select(pool => pool.Pool).ToArray();
            var lash = B.BrimstoneLasherPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, flare.Concat(lash).Concat(B.VashtarLasherPools.Select(pool => pool.Pool)).ToArray());
            foreach (var (pool, at) in B.FlaregasherPools.Concat(B.BrimstoneLasherPools))
            {
                var creatures = Alive(thunderhead).Where(creature => creature.SpawnPool?.DbId == pool).ToArray();
                Assert.HasCount((int)B.PoolCount, creatures, $"pool {pool}'s three");
                foreach (var creature in creatures)
                {
                    Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(creature.Position), $"{pool}'s on the navmesh at {creature.Position}");
                    Assert.IsLessThanOrEqualTo((float)Crew.PoolMarkerRadius, Vector2.Distance(new((float)at.X, (float)at.Z), new(creature.Position.X, creature.Position.Z)), $"{pool}'s inside its marker");
                    Assert.AreEqual(TargetCategory.Hostile, CreatureManager.Instance.LoadedCreatures[creature.DbId].TargetCategory, $"{pool}'s hostile");
                }
            }
            Kill(harness, thunderhead, B.VashtarLasher);
            harness.Drain();
            Assert.AreEqual(0U, Kills(harness, Crew.MissionId, Crew.Lashers), "a Vashtar Pass Lasher is not one of the twelve");

            KillTo(harness, thunderhead, Crew.MissionId, Crew.Flaregashers, B.Flaregasher, Crew.FlaregasherKills, flare);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Crew.MissionId, Crew.ReportToHank), "the guide waits for the Lashers");
            Assert.IsFalse(harness.Client.Player.Missions[Crew.MissionId].Completeable, "not yet");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Crew.MissionId, Crew.Flaregashers), "kept at a reload");
            KillTo(harness, thunderhead, Crew.MissionId, Crew.Lashers, B.BrimstoneLasher, Crew.LasherKills, lash);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Crew.MissionId, Crew.Tracker), Objective(harness, Crew.MissionId, Crew.ReportToHank)), "both done: the guide opens");
            status = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Crew.MissionId];
            Assert.IsFalse(status.ObjectivesList.Any(objective => objective.ObjectiveId == Crew.Tracker || objective.ObjectiveId == Crew.Opens), "the tracker and the opener hidden");
            Assert.IsTrue(harness.Client.Player.Missions[Crew.MissionId].Completeable, "to be turned in");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, tonnes.EntityId, Crew.MissionId, 0), "not Tonnes' to take");

            FullBagWaits(harness, hank, Crew.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, hank, Crew.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, hank, Crew.MissionId, 0, Crew.Experience, Crew.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Crew.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the armour chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, tonnes, Crew.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, hank, Waypoint.MissionId), "Warped Waypoint now");
        }

        /// <summary>The patch note's group credit: a Flaregasher and a Lasher killed by the player count for a squad member on 1570 10 m off.</summary>
        [TestMethod]
        public void TheSquadSharesCleaningCrewsKills()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.TonnesAt));
            var tonnes = Npc(thunderhead, B.Tonnes);
            Accept(harness, tonnes, Crew.MissionId);
            using var mate = new SquadMate(harness, thunderhead, tonnes, Crew.MissionId, new uint[0]);
            Spawn(thunderhead, B.FlaregasherPools.Select(pool => pool.Pool).Concat(B.BrimstoneLasherPools.Select(pool => pool.Pool)).ToArray());
            foreach (var (kind, objective) in new[] { (B.Flaregasher, Crew.Flaregashers), (B.BrimstoneLasher, Crew.Lashers) })
            {
                var one = Alive(thunderhead).First(creature => creature.DbId == kind && creature.Npc == null && B.Pools.Contains(creature.SpawnPool?.DbId ?? 0));
                mate.Beside(one.Position + new Vector3(0, 0, 10));
                KillAndDeliver(harness, thunderhead, kind, mate.Client);
                Assert.AreEqual((1U, 1U), (Kills(harness, Crew.MissionId, objective), mate.Kills(Crew.MissionId, objective)), $"{kind}: both count it");
            }
        }

        /// <summary>
        /// Warped Waypoint: Hank's after Cleaning Crew, with its four items; Esoobac alone outside the facility, hostile, on the
        /// navmesh inside his marker; a kill is not the pickup; the matrix completes 1 and opens 2; the player's own console by
        /// waypoint 87 (the client's class, argument and name) is locked without the matrix; its use takes the matrix, turns it on,
        /// completes 2 once (a second use nothing); Hank pays once.
        /// </summary>
        [TestMethod]
        public void WarpedWaypointPutsTheMatrixBack()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Crew.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.HankAt));
            var hank = Npc(thunderhead, B.Hank);
            var offer = WildernessRanjaGorgeTests.Offer(harness, hank, Waypoint.MissionId);
            CollectionAssert.AreEquivalent(new[] { Waypoint.AreaRepairTool, Waypoint.Rifle, Waypoint.VirulentDisperser, Waypoint.EmpTorqueshell },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(thunderhead, B.Tonnes), Waypoint.MissionId), "not Tonnes'");
            Accept(harness, hank, Waypoint.MissionId);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Waypoint.MissionId, Waypoint.Replace), "2 waits for the matrix");

            var console = Console(harness, thunderhead);
            Use(harness, thunderhead, console, Waypoint.UseArgument, recovers: false);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Waypoint.MissionId, Waypoint.Replace), "no use before the matrix");

            Spawn(thunderhead, B.EsoobacPool);
            var esoobac = Alive(thunderhead).Single(creature => creature.DbId == B.Esoobac);
            Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(esoobac.Position), "on the navmesh");
            Assert.IsLessThanOrEqualTo((float)Waypoint.BossMarkerRadius, Vector2.Distance(new((float)B.EsoobacAt.X, (float)B.EsoobacAt.Z), new(esoobac.Position.X, esoobac.Position.Z)), "inside his marker");
            var loot = Kill(harness, thunderhead, B.Esoobac);
            Assert.IsTrue(Holds(loot, Waypoint.MatrixTemplate), "the corpse holds the matrix");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Waypoint.MissionId, Waypoint.Find), "a kill is not the pickup");
            PickUp(harness, loot);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Waypoint.MissionId, Waypoint.Find), Objective(harness, Waypoint.MissionId, Waypoint.Replace)), "the matrix: 1 done, 2 open");

            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, 1U),
                (Objective(harness, Waypoint.MissionId, Waypoint.Find), Objective(harness, Waypoint.MissionId, Waypoint.Replace),
                 WildernessRanjaGorgeTests.Held(harness, Waypoint.MatrixTemplate)), "kept at a reload");
            console = Console(harness, thunderhead);

            harness.MoveTo(console.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            // A save that fails at the use: the matrix stays, the console stays off and open, 2 stays open; the next use works.
            harness.Context.BeforeSave = _ => throw new Microsoft.EntityFrameworkCore.DbUpdateException("Injected 1571 console failure.");
            try
            {
                Use(harness, thunderhead, console, Waypoint.UseArgument, recovers: true);
                E.Tick(harness, thunderhead, 250);
            }
            finally
            {
                harness.Context.BeforeSave = null;
            }
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Incomplete, 1U), (Objective(harness, Waypoint.MissionId, Waypoint.Replace),
                WildernessRanjaGorgeTests.Held(harness, Waypoint.MatrixTemplate)), "a failed save: 2 open, the matrix kept");
            console = Console(harness, thunderhead);
            Use(harness, thunderhead, console, Waypoint.UseArgument, recovers: true);
            var packets = E.Tick(harness, thunderhead, 250).Cast<object>().ToList();
            packets.AddRange(harness.Drain());
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Waypoint.MissionId && packet.ObjectiveId == Waypoint.Replace), "2 once");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Waypoint.MatrixTemplate), "the console takes the matrix");
            Assert.AreEqual(((UseObjectState)Waypoint.OnState, false), (console.StateId, console.IsEnabled), "the console on and closed");
            Use(harness, thunderhead, console, Waypoint.UseArgument, recovers: false);

            FullBagWaits(harness, hank, Waypoint.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, hank, Waypoint.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, hank, Waypoint.MissionId, 0, Waypoint.Experience, Waypoint.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Waypoint.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the item chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, hank, Waypoint.MissionId), "done once");
        }

        /// <summary>An abandon keeps the matrix (the player's own); taken again, the held matrix completes 1 at once and opens 2.</summary>
        [TestMethod]
        public void WarpedWaypointAbandonedCountsTheHeldMatrix()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Crew.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.HankAt));
            var hank = Npc(thunderhead, B.Hank);
            Accept(harness, hank, Waypoint.MissionId);
            Spawn(thunderhead, B.EsoobacPool);
            PickUp(harness, Kill(harness, thunderhead, B.Esoobac));
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Waypoint.MissionId));
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Waypoint.MatrixTemplate), "kept at the abandon");
            Accept(harness, hank, Waypoint.MissionId);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Waypoint.MissionId, Waypoint.Find), Objective(harness, Waypoint.MissionId, Waypoint.Replace)), "the held matrix counts, 2 open");
        }

        /// <summary>
        /// Supply Pass, delivered first: Jacobs' (not Eiserloh's), the package at the accept; Eiserloh's variant 1 only (not 850)
        /// before the Lashers, it takes the package and completes 1; 12 Vashtar Pass Lashers (a Brimstone Lasher is not one); a
        /// failed save pays nothing; Eiserloh pays once; Eiserloh offers Tough Translating now.
        /// </summary>
        [TestMethod]
        public void SupplyPassDeliveredBeforeTheLashers()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.EiserlohAt));
            var jacobs = Npc(thunderhead, N.Jacobs);
            var eiserloh = Npc(thunderhead, B.Eiserloh);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, eiserloh, Translating.MissionId), "not before Supply Pass");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, eiserloh, Pass.MissionId), "not Eiserloh's to give");
            Assert.IsEmpty(WildernessRanjaGorgeTests.Offer(harness, jacobs, Pass.MissionId).SelectableReward, "no items (no source)");
            Accept(harness, jacobs, Pass.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Pass.PackageTemplate), "the package");

            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, eiserloh.EntityId, Pass.MissionId, Pass.Deliver, Pass.AfterVariant), "not 850 before the Lashers");
            AshenFormalComplaintsTestsSay(harness, eiserloh, Pass.MissionId, Pass.Deliver, Pass.BeforeVariant);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Pass.PackageTemplate), "Eiserloh takes the package");

            var pools = B.VashtarLasherPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools.Concat(B.BrimstoneLasherPools.Select(pool => pool.Pool)).ToArray());
            Kill(harness, thunderhead, B.BrimstoneLasher);
            harness.Drain();
            Assert.AreEqual(0U, Kills(harness, Pass.MissionId, Pass.Lashers), "a Brimstone Lasher is not one of the twelve");
            KillTo(harness, thunderhead, Pass.MissionId, Pass.Lashers, B.VashtarLasher, Pass.Kills, pools);
            Assert.IsTrue(harness.Client.Player.Missions[Pass.MissionId].Completeable, "to be turned in");

            FailedTurnInPaysNothing(harness, eiserloh, Pass.MissionId, null);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, eiserloh, Pass.MissionId, null, Pass.Experience, Pass.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Pass.MissionId), "MissionRewarded once");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, jacobs, Pass.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, eiserloh, Translating.MissionId), "Tough Translating now");
        }

        /// <summary>Supply Pass, the Lashers first: then Eiserloh's variant 850 only (not 1) takes the package; an abandon takes it away.</summary>
        [TestMethod]
        public void SupplyPassDeliveredAfterTheLashers()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.EiserlohAt));
            var jacobs = Npc(thunderhead, N.Jacobs);
            var eiserloh = Npc(thunderhead, B.Eiserloh);
            Accept(harness, jacobs, Pass.MissionId);
            var pools = B.VashtarLasherPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools);
            KillTo(harness, thunderhead, Pass.MissionId, Pass.Lashers, B.VashtarLasher, Pass.Kills, pools);
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, eiserloh.EntityId, Pass.MissionId, Pass.Deliver, Pass.BeforeVariant), "not 1 after the Lashers");
            AshenFormalComplaintsTestsSay(harness, eiserloh, Pass.MissionId, Pass.Deliver, Pass.AfterVariant);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Pass.PackageTemplate), "Eiserloh takes the package");
            Assert.IsTrue(harness.Client.Player.Missions[Pass.MissionId].Completeable, "to be turned in");

            using var other = WildernessRuntimeTestHarness.Create();
            var map = EnterThunderhead(other, At(B.EiserlohAt));
            Accept(other, Npc(map, N.Jacobs), Pass.MissionId);
            Assert.IsTrue(other.Manager.TryAbandon(other.Client, Pass.MissionId));
            other.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(other, Pass.PackageTemplate), "an abandon takes the package");
        }

        /// <summary>
        /// Tough Translating: after Supply Pass, Eiserloh's with its four items; 1 waits for the chamber; Eiserloh asks nothing
        /// before; the chamber's area (under the client's 384) opens 1; page 1 only at first; a wrong answer goes on to the next
        /// page and ends with 843 ("Let's try again."), back to page 1; six right answers end with 842, which completes 1; a
        /// reload keeps the page; Eiserloh pays once.
        /// </summary>
        [TestMethod]
        public void ToughTranslatingWorksTheObeliskOutWithEiserloh()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Pass.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.EiserlohAt));
            var eiserloh = Npc(thunderhead, B.Eiserloh);
            var offer = WildernessRanjaGorgeTests.Offer(harness, eiserloh, Translating.MissionId);
            CollectionAssert.AreEquivalent(new[] { Translating.AreaRepairTool, Translating.EmpTorqueshell, Translating.ElectricPistol, Translating.VirulentDisperser },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, eiserloh, Translating.MissionId);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Translating.MissionId, Translating.Translate), "1 waits for the chamber");
            Assert.IsEmpty(ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), "no page before the chamber");

            var chamber = At(Translating.ChamberAt);
            E.WalkTo(harness, thunderhead, chamber, new List<PythonPacket>());
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Translating.MissionId, Translating.EnterChamber), Objective(harness, Translating.MissionId, Translating.Translate)), "the chamber opens 1");

            // The right answers spell the obelisk's signs and the turn-in's line: Everyone (1), Plant (3), Love (3), Seeds (2), Or (1),
            // Disperse (1) (client variants 836-841).
            CollectionAssert.AreEqual(new[] { (836U, 1), (837U, 3), (838U, 3), (839U, 2), (840U, 1), (841U, 1) }, Translating.Quiz, "the right answers");
            // A wrong answer on page 3: the quiz goes on to the end, then starts again.
            for (var page = 1; page <= Translating.Pages; page++)
            {
                var (variant, right) = Translating.Quiz[page - 1];
                CollectionAssert.AreEqual(new[] { (Translating.Translate, variant) }, ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), $"page {page} only");
                ThunderheadViddiaCampTests.Choose(harness, eiserloh, Translating.MissionId, Translating.Translate, variant, (uint)(page == 3 ? right % 3 + 1 : right));
                if (page == 2)
                {
                    WildernessRanjaGorgeTests.Reload(harness);
                    harness.Drain();
                    eiserloh = Npc(thunderhead, B.Eiserloh);
                }
            }
            CollectionAssert.AreEqual(new[] { (Translating.Translate, Translating.TryAgain) }, ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), "a wrong answer: try again");
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, eiserloh.EntityId, Translating.MissionId, Translating.Translate, Translating.Translated), "not translated");
            ThunderheadViddiaCampTests.Choose(harness, eiserloh, Translating.MissionId, Translating.Translate, Translating.TryAgain, 1);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Translating.MissionId, Translating.Translate));

            foreach (var (variant, right) in Translating.Quiz)
            {
                CollectionAssert.AreEqual(new[] { (Translating.Translate, variant) }, ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), $"variant {variant} again");
                ThunderheadViddiaCampTests.Choose(harness, eiserloh, Translating.MissionId, Translating.Translate, variant, (uint)right);
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Translating.MissionId, Translating.Translate), "an answer leaves 1 open");
            }
            Assert.IsEmpty(ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), "no page after the sixth");
            AshenFormalComplaintsTestsSay(harness, eiserloh, Translating.MissionId, Translating.Translate, Translating.Translated);
            Assert.IsTrue(harness.Client.Player.Missions[Translating.MissionId].Completeable, "to be turned in");

            FullBagWaits(harness, eiserloh, Translating.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, eiserloh, Translating.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, eiserloh, Translating.MissionId, 0, Translating.Experience, Translating.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Translating.MissionId), "MissionRewarded once");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, eiserloh, Translating.MissionId), "done once");
        }

        /// <summary>
        /// Atta Boy: Bonree's with its four armour pieces; the Atta pools' creatures on the navmesh inside their markers; the glands
        /// a drop of the Atta while 1 is open (a kill is not the pickup), 15 complete 1; kept at a reload; Bonree takes the 15 and
        /// pays once; an abandon keeps the glands and they count at a retake.
        /// </summary>
        [TestMethod]
        public void AttaBoyBringsBonreeFifteenGlands()
        {
            using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (minimum, maximum) => minimum);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            var offer = WildernessRanjaGorgeTests.Offer(harness, bonree, Atta.MissionId);
            CollectionAssert.AreEquivalent(new[] { Atta.MechVest, Atta.MotorAssistLegs, Atta.HazmatLegs, Atta.ReflectiveLegs },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, bonree, Atta.MissionId);
            var pools = B.AttaPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools);
            foreach (var (pool, creature, at) in B.AttaPools)
            {
                var atta = Alive(thunderhead).Where(candidate => candidate.SpawnPool?.DbId == pool).ToArray();
                Assert.HasCount((int)B.PoolCount, atta, $"pool {pool}'s three");
                Assert.IsTrue(atta.All(one => one.DbId == creature && thunderhead.NavMesh.IsOnMesh(one.Position) &&
                    Vector2.Distance(new((float)at.X, (float)at.Z), new(one.Position.X, one.Position.Z)) <= Atta.PoolMarkerRadius), $"pool {pool} on the navmesh inside its marker");
            }

            var held = 0U;
            while (held < Atta.Glands)
            {
                if (!Alive(thunderhead).Any(creature => (creature.DbId == B.AttaSoldier || creature.DbId == B.AttaHarvester) && creature.Npc == null && pools.Contains(creature.SpawnPool?.DbId ?? 0)))
                    Respawn(thunderhead, pools);
                var one = Alive(thunderhead).First(creature => creature.Npc == null && pools.Contains(creature.SpawnPool?.DbId ?? 0));
                var loot = Kill(harness, thunderhead, one.DbId);
                Assert.IsTrue(Holds(loot, Atta.GlandTemplate), "a gland (the roll is 0)");
                Assert.AreEqual(held, WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate), "a kill is not the pickup");
                PickUp(harness, loot);
                harness.Drain();
                held++;
                Assert.AreEqual(held, WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate));
                Assert.AreEqual(held < Atta.Glands ? MissionObjectiveState.Incomplete : MissionObjectiveState.Completed, Objective(harness, Atta.MissionId, Atta.Collect), $"{held} glands");
                if (held == 7)
                {
                    WildernessRanjaGorgeTests.Reload(harness);
                    harness.Drain();
                }
            }
            Assert.IsTrue(harness.Client.Player.Missions[Atta.MissionId].Completeable, "to be turned in");
            FullBagWaits(harness, bonree, Atta.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, bonree, Atta.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, bonree, Atta.MissionId, 0, Atta.Experience, Atta.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Atta.MissionId), "MissionRewarded once");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate), "Bonree takes the fifteen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Atta.MissionId), "done once");
        }

        /// <summary>Cleaning Crew abandoned with kills on both counts: taken again, both counts start at 0 and the guide waits.</summary>
        [TestMethod]
        public void CleaningCrewAbandonedStartsTheCountsAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.TonnesAt));
            var tonnes = Npc(thunderhead, B.Tonnes);
            Accept(harness, tonnes, Crew.MissionId);
            Spawn(thunderhead, B.FlaregasherPools.Select(pool => pool.Pool).Concat(B.BrimstoneLasherPools.Select(pool => pool.Pool)).ToArray());
            Kill(harness, thunderhead, B.Flaregasher);
            Kill(harness, thunderhead, B.BrimstoneLasher);
            harness.Drain();
            Assert.AreEqual((1U, 1U), (Kills(harness, Crew.MissionId, Crew.Flaregashers), Kills(harness, Crew.MissionId, Crew.Lashers)), "one of each");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Crew.MissionId));
            harness.Drain();
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(Crew.MissionId), "abandoned");
            Accept(harness, tonnes, Crew.MissionId);
            harness.Drain();
            Assert.AreEqual((0U, 0U, MissionObjectiveState.Inactive), (Kills(harness, Crew.MissionId, Crew.Flaregashers), Kills(harness, Crew.MissionId, Crew.Lashers),
                Objective(harness, Crew.MissionId, Crew.ReportToHank)), "the counts start again, the guide waits");
        }

        /// <summary>
        /// 1570's objectives in the client's order (missionobjective 1, 2, 3, 4 = Flaregashers, Tracker, Report to Hank, Lashers; the
        /// set 4 follow-up): the ordinal is the objective's number less one, so the log lists 1, 3, 4; the hidden 5 last.
        /// </summary>
        [TestMethod]
        public void CleaningCrewsObjectivesComeInTheClientsOrder()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var ordinals = harness.World.Set<Rasa.Structures.World.MissionObjectiveDefinitionEntry>().AsNoTracking()
                .Where(row => row.MissionId == Crew.MissionId && row.ContentRevision == ThunderheadMissionDataV1.Revision)
                .OrderBy(row => row.ObjectiveId).AsEnumerable().Select(row => (row.ObjectiveId, row.Ordinal)).ToArray();
            CollectionAssert.AreEqual(new[] { (1U, 0U), (2U, 1U), (3U, 2U), (4U, 3U), (5U, 4U) }, ordinals, "1570's ordinals");
            var thunderhead = EnterThunderhead(harness, At(B.TonnesAt));
            Accept(harness, Npc(thunderhead, B.Tonnes), Crew.MissionId);
            Spawn(thunderhead, B.FlaregasherPools.Select(pool => pool.Pool).Concat(B.BrimstoneLasherPools.Select(pool => pool.Pool)).ToArray());
            KillTo(harness, thunderhead, Crew.MissionId, Crew.Flaregashers, B.Flaregasher, Crew.FlaregasherKills, B.FlaregasherPools.Select(pool => pool.Pool).ToArray());
            KillTo(harness, thunderhead, Crew.MissionId, Crew.Lashers, B.BrimstoneLasher, Crew.LasherKills, B.BrimstoneLasherPools.Select(pool => pool.Pool).ToArray());
            var shown = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Crew.MissionId].ObjectivesList.Select(objective => objective.ObjectiveId).ToArray();
            CollectionAssert.AreEqual(new[] { Crew.Flaregashers, Crew.ReportToHank, Crew.Lashers }, shown, "the log: 1, 3, 4");
        }

        /// <summary>
        /// The console's lock is the matrix's (KeyItemTemplateId): with 2 open and the matrix gone from the bag, a use is refused and
        /// changes nothing.
        /// </summary>
        [TestMethod]
        public void TheWaypointConsoleRefusesAUseWithoutTheMatrix()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Crew.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.HankAt));
            Accept(harness, Npc(thunderhead, B.Hank), Waypoint.MissionId);
            Spawn(thunderhead, B.EsoobacPool);
            PickUp(harness, Kill(harness, thunderhead, B.Esoobac));
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Waypoint.MissionId, Waypoint.Replace), "2 open");
            var console = Console(harness, thunderhead);
            Assert.AreEqual(Waypoint.MatrixTemplate, console.Lock?.KeyItemTemplateId ?? 0, "locked to the matrix");
            Assert.IsTrue(console.Lock.IsLockedIn(console.StateId), "locked in its off state");
            InventoryManager.Instance.RemoveItemsByClass(harness.Client, (EntityClasses)Waypoint.MatrixClass, 1);
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Waypoint.MatrixTemplate), "the matrix gone");
            harness.MoveTo(console.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, thunderhead, console, Waypoint.UseArgument, recovers: false);
            harness.Drain();
            Assert.AreEqual(((UseObjectState)Waypoint.OffState, true, MissionObjectiveState.Incomplete),
                (console.StateId, console.IsEnabled, Objective(harness, Waypoint.MissionId, Waypoint.Replace)), "refused without the matrix");
        }

        /// <summary>Supply Pass: with no room in the bag for the package the accept is refused and nothing is given; with one slot it goes.</summary>
        [TestMethod]
        public void SupplyPassWaitsForRoomForThePackage()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.EiserlohAt));
            var jacobs = Npc(thunderhead, N.Jacobs);
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(jacobs.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, jacobs.EntityId, Pass.MissionId), "no room for the package");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Pass.PackageTemplate), "none given");
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(Pass.MissionId), "not taken");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            Accept(harness, jacobs, Pass.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Pass.PackageTemplate), "the package");
        }

        /// <summary>The patch note's group credit for 1883: a Vashtar Pass Lasher killed by the player counts for a squad member on 1883 10 m off.</summary>
        [TestMethod]
        public void TheSquadSharesSupplyPassKills()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.EiserlohAt));
            var jacobs = Npc(thunderhead, N.Jacobs);
            Accept(harness, jacobs, Pass.MissionId);
            using var mate = new SquadMate(harness, thunderhead, jacobs, Pass.MissionId, new uint[0]);
            Spawn(thunderhead, B.VashtarLasherPools.Select(pool => pool.Pool).ToArray());
            var one = Alive(thunderhead).First(creature => creature.DbId == B.VashtarLasher && creature.Npc == null && B.Pools.Contains(creature.SpawnPool?.DbId ?? 0));
            mate.Beside(one.Position + new Vector3(0, 0, 10));
            KillAndDeliver(harness, thunderhead, B.VashtarLasher, mate.Client);
            Assert.AreEqual((1U, 1U), (Kills(harness, Pass.MissionId, Pass.Lashers), mate.Kills(Pass.MissionId, Pass.Lashers)), "both count it");
        }

        /// <summary>
        /// Tough Translating abandoned on page 2: taken again, the quiz's flags are reset at the accept, the chamber's area opens 1
        /// again, and Eiserloh starts at page 1.
        /// </summary>
        [TestMethod]
        public void ToughTranslatingAbandonedStartsTheQuizAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Pass.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.EiserlohAt));
            var eiserloh = Npc(thunderhead, B.Eiserloh);
            Accept(harness, eiserloh, Translating.MissionId);
            var chamber = At(Translating.ChamberAt);
            E.WalkTo(harness, thunderhead, chamber, new List<PythonPacket>());
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            var (first, right) = Translating.Quiz[0];
            ThunderheadViddiaCampTests.Choose(harness, eiserloh, Translating.MissionId, Translating.Translate, first, (uint)right);
            CollectionAssert.AreEqual(new[] { (Translating.Translate, Translating.Quiz[1].Variant) }, ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), "page 2");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Translating.MissionId));
            harness.Drain();
            Accept(harness, eiserloh, Translating.MissionId);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Translating.MissionId, Translating.Translate), "1 waits for the chamber again");
            Assert.IsEmpty(ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), "no page before the chamber");
            E.WalkTo(harness, thunderhead, new Vector3(901.2f, 438.2f, 307.9f), new List<PythonPacket>());   // out of the area, down the pass (ThunderheadGuardTests.Places)
            E.WalkTo(harness, thunderhead, chamber, new List<PythonPacket>());
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Translating.MissionId, Translating.Translate), "the chamber opens 1");
            CollectionAssert.AreEqual(new[] { (Translating.Translate, first) }, ThunderheadViddiaCampTests.Choices(harness, eiserloh, Translating.MissionId), "page 1 again");
        }

        /// <summary>
        /// Atta Boy abandoned with glands held: they stay (the player's own, Retain); taken again they count at once (5 of 15 held,
        /// 1 open), and ten more complete 1.
        /// </summary>
        [TestMethod]
        public void AttaBoyAbandonedKeepsTheGlandsAndCountsThemAtTheRetake()
        {
            using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (minimum, maximum) => minimum);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            Accept(harness, bonree, Atta.MissionId);
            var pools = B.AttaPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools);
            CollectGlands(harness, thunderhead, pools, 5);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Atta.MissionId));
            harness.Drain();
            Assert.AreEqual(5U, WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate), "kept at the abandon");
            Accept(harness, bonree, Atta.MissionId);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Atta.MissionId, Atta.Collect), "5 of 15: 1 open");
            CollectGlands(harness, thunderhead, pools, 10);
            Assert.AreEqual((15U, MissionObjectiveState.Completed), (WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate), Objective(harness, Atta.MissionId, Atta.Collect)),
                "the held five count: ten more complete 1");
        }

        /// <summary>The glands' 75 % drop on both sides of the boundary: a roll of 74 drops a gland, a roll of 75 none (QUEST-RULES Tests 5).</summary>
        [TestMethod]
        public void AttaBoysGlandDropsBelowSeventyFive()
        {
            foreach (var (roll, drops) in new[] { (Atta.Chance - 1, true), (Atta.Chance, false) })
            {
                using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (minimum, maximum) => maximum == 100 ? roll : minimum);
                var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
                Accept(harness, Npc(thunderhead, B.Bonree), Atta.MissionId);
                var pools = B.AttaPools.Select(pool => pool.Pool).ToArray();
                Spawn(thunderhead, pools);
                var one = Alive(thunderhead).First(creature => creature.Npc == null && pools.Contains(creature.SpawnPool?.DbId ?? 0));
                var loot = Kill(harness, thunderhead, one.DbId);
                Assert.AreEqual(drops, Holds(loot, Atta.GlandTemplate), $"roll {roll}");
            }
        }

        /// <summary>Kills Atta of the set's pools and picks up their glands until <paramref name="count"/> more are held.</summary>
        private static void CollectGlands(WildernessRuntimeTestHarness harness, MapChannel map, uint[] pools, uint count)
        {
            var start = WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate);
            while (WildernessRanjaGorgeTests.Held(harness, Atta.GlandTemplate) < start + count)
            {
                if (!Alive(map).Any(creature => creature.Npc == null && pools.Contains(creature.SpawnPool?.DbId ?? 0)))
                    Respawn(map, pools);
                var one = Alive(map).First(creature => creature.Npc == null && pools.Contains(creature.SpawnPool?.DbId ?? 0));
                PickUp(harness, Kill(harness, map, one.DbId));
                harness.Drain();
            }
        }

        /// <summary>The count on a kill objective's counter 0 (none yet: 0).</summary>
        private static uint Kills(WildernessRuntimeTestHarness harness, uint mission, uint objective) =>
            harness.Client.Player.Missions[mission].Objectives[objective].Counters.GetValueOrDefault(0U);

        /// <summary>Kills <paramref name="kind"/> from <paramref name="pools"/> (respawned when none is left) until the count is done, once.</summary>
        private static void KillTo(WildernessRuntimeTestHarness harness, MapChannel map, uint mission, uint objective, uint kind, uint count, uint[] pools)
        {
            var completed = 0;
            for (var kill = 1; kill <= count + 1; kill++)
            {
                if (kill <= count)
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, mission, objective), $"{mission}.{objective} open before kill {kill}");
                if (!Alive(map).Any(creature => creature.DbId == kind && creature.Npc == null))
                    Respawn(map, pools);
                Kill(harness, map, kind);
                completed += harness.Drain().OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == mission && packet.ObjectiveId == objective);
                if (kill == count)
                    Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, mission, objective), $"{mission}.{objective} done at kill {count}");
            }
            Assert.AreEqual((MissionObjectiveState.Completed, 1), (Objective(harness, mission, objective), completed), $"{mission}.{objective}: {count}, once");
        }

        /// <summary>The player's own waypoint console of 1571.</summary>
        private static DynamicObject Console(WildernessRuntimeTestHarness harness, MapChannel map)
        {
            harness.Manager.Scenes.Tick(map);
            var console = map.DynamicObjects.Single(obj => obj.SceneMissionId == Waypoint.MissionId && obj.SceneActorRole == Waypoint.ConsoleRole &&
                obj.SceneOwnerCharacterId == harness.Client.Player.Id && obj.IsInWorld);
            Assert.AreEqual((Waypoint.ConsoleClass, new Vector3(B.ConsoleAt.X, B.ConsoleAt.Y, B.ConsoleAt.Z), Waypoint.UseArgument, (UseObjectState)Waypoint.OffState, true),
                ((uint)console.EntityClassId, console.Position, console.MissionUseAction.ActionArgId, console.StateId, console.IsEnabled), "the console");
            return console;
        }

        /// <summary>A talk the NPC hears in this variant, done (AshenFormalComplaintsTests.Say).</summary>
        private static void AshenFormalComplaintsTestsSay(WildernessRuntimeTestHarness harness, Creature npc, uint mission, uint objective, uint variant) =>
            Ashen.AshenFormalComplaintsTests.Say(harness, npc, mission, objective, variant);
    }
}
