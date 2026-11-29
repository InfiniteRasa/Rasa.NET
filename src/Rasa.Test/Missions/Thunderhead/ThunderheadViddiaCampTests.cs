using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.MapChannel.Client;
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
    using N = ThunderheadSubstationNpcsV1;
    using V = ThunderheadViddiaNpcsV1;
    using Help = ThunderheadHelpYouToHelpUsV1;
    using Anklets = ThunderheadTrackingAnkletsV1;
    using Arming = ThunderheadArmingTheBrannV1;
    using Salvage = ThunderheadScientificSalvageV1;
    using E = MarshesEscortsTests;

    /// <summary>
    /// Thunderhead set 2 played through on the harness (Ligo Thunderhead 1911 as the server loads it): the Viddia Syndicate
    /// Camp's missions, each offered only by its giver with its rewards, the talks in turn, the bodies' and the black box's uses,
    /// Grundran's kill (only he counts, the squad shares it), Irial's delivery choice, a reload, an abandon, a full bag and a
    /// failed save, the reward once. The client's packages, names, classes and use arguments are pinned in
    /// ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadViddiaCampTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)
        private const uint MissionItemFiller = 11519;      // as PlateauCampResistanceTests

        /// <summary>
        /// The Viddia Syndicate Camp's hospital 172 (the World DB's teleporter row), where a player of the camp comes back. Not its
        /// waypoint 88: class 0, the client shows only a static pad and the waypoint is never gained (upstream C38, real client
        /// 2026-11-15).
        /// </summary>
        internal static readonly Vector3 ViddiaHospital = new(0.25381f, 337.2181f, -437.22839f);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Help You to Help Us: Yrun offers it (not Irial, not Swona), walked to from the camp's hospital; Yrun hears no objective;
        /// Irial's talk makes it done once, kept at a reload; not Yrun's to take; a full bag waits, a failed save pays nothing;
        /// Irial pays the stack chosen; it is not offered again, and Irial offers Tracking Anklets only now.
        /// </summary>
        [TestMethod]
        public void HelpYouToHelpUsSendsThePlayerToIrial()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var yrun = Npc(thunderhead, V.Yrun);
            var irial = Npc(thunderhead, V.Irial);
            var swona = Npc(thunderhead, V.Swona);
            Assert.IsTrue(thunderhead.NavMesh.FindPath(thunderhead.NavMesh.Nearest(ViddiaHospital) ?? ViddiaHospital, yrun.Position, out var walked) != null && walked,
                "Yrun walked to from the camp's hospital");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, irial, Anklets.MissionId), "Tracking Anklets after Help You to Help Us");

            var offer = WildernessRanjaGorgeTests.Offer(harness, yrun, Help.MissionId);
            CollectionAssert.AreEquivalent(new[] { Help.EmpBomb, Help.IncendiaryGrenade, Help.ArmorCharger, Help.EmpGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            foreach (var other in new[] { irial, swona })
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, other, Help.MissionId), $"not {other.DbId}'s to give");
            Accept(harness, yrun, Help.MissionId);
            Assert.IsEmpty(Topics(harness, yrun, Help.MissionId), "Yrun hears no objective");
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Help.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.IsLessThan((float)Help.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(irial.Position.X, irial.Position.Z)), "the marker at Irial");

            Talk(harness, irial, Help.MissionId, Help.Speak);
            Assert.IsTrue(harness.Client.Player.Missions[Help.MissionId].Completeable, "done");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.IsTrue(harness.Client.Player.Missions[Help.MissionId].Completeable, "kept at a reload");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, yrun.EntityId, Help.MissionId, 1), "not Yrun's to take");

            FullBagWaits(harness, irial, Help.MissionId, 1, ConsumableFiller);
            FailedTurnInPaysNothing(harness, irial, Help.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, irial, Help.MissionId, 1, Help.Experience, Help.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Help.MissionId), "MissionRewarded once");
            Assert.IsGreaterThanOrEqualTo(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the stack chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, yrun, Help.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, irial, Anklets.MissionId), "Tracking Anklets now");
        }

        /// <summary>
        /// Tracking Anklets: after Help You to Help Us, Irial's; no room, no accept and no tracker; the tracker at the accept and the
        /// player's own ten dead Brann (the client's classes, in turn) on the ground inside the "Dead Brann Soldier" marker, walked
        /// to from the camp's hospital; no room for an anklet, the body waits; each body gives one anklet (a second use nothing), a
        /// reload at four keeps them; the tenth completes 1 once; nothing of the hidden 2 goes to the client; a full bag waits, a
        /// failed save keeps the anklets; Irial pays the armour chosen and takes the anklets and the tracker.
        /// </summary>
        [TestMethod]
        public void TrackingAnkletsTakesTenAnkletsToIrial()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var log = new List<object>();
            IReadOnlyList<object> Drain()
            {
                var drained = harness.Drain();
                log.AddRange(drained);
                return drained;
            }
            ThunderheadSubstationTests.SeedCompleted(harness, Help.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            var offer = WildernessRanjaGorgeTests.Offer(harness, irial, Anklets.MissionId);
            CollectionAssert.AreEquivalent(new[] { Anklets.BioGloves, Anklets.MechGloves, Anklets.StealthGloves, Anklets.GravitonHelmet },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(thunderhead.DynamicObjects.Any(obj => obj.SceneMissionId == Anklets.MissionId), "no bodies before the mission");

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(irial.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, irial.EntityId, Anklets.MissionId), "no room for the tracker");
            harness.Manager.Scenes.Tick(thunderhead);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Anklets.TrackerTemplate), "none given");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            Accept(harness, irial, Anklets.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Anklets.TrackerTemplate), "the tracker at the accept");
            Assert.IsEmpty(Topics(harness, irial, Anklets.MissionId), "Irial hears no objective");
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Anklets.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.AreEqual(ThunderheadMissionDataV1.MapContextId, marker.MapContextId, "on Ligo Thunderhead");

            var bodies = Bodies(harness, thunderhead);
            foreach (var body in bodies)
                Assert.IsLessThanOrEqualTo((float)Anklets.FieldRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(body.Position.X, body.Position.Z)),
                    $"{body.SceneActorRole} inside the marker");
            Search(harness, thunderhead, bodies[0], log);
            Assert.AreEqual(0U, Held(harness), "no room");
            Assert.IsTrue(bodies[0].IsEnabled, "the body waits");
            Assert.AreEqual((UseObjectState)Anklets.ClosedState, bodies[0].StateId);
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);

            var completed = 0;
            var completeable = 0;
            for (var index = 0; index < Anklets.Anklets; index++)
            {
                if (index == 4)
                {
                    WildernessRanjaGorgeTests.Reload(harness);
                    Drain();
                    Assert.AreEqual(4U, Held(harness), "kept at a reload");
                    bodies = Bodies(harness, thunderhead);
                    Assert.IsFalse(bodies[3].IsEnabled, "a searched body stays searched");
                }
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Anklets.MissionId, Anklets.Collect), $"open before anklet {index + 1}");
                Search(harness, thunderhead, bodies[index], log);
                Assert.AreEqual((uint)index + 1, Held(harness), $"anklet {index + 1}");
                Assert.AreEqual(((UseObjectState)Anklets.OpenedState, false), (bodies[index].StateId, bodies[index].IsEnabled), "searched once");
                if (index == 0)
                {
                    TrySearch(harness, thunderhead, bodies[0], log);
                    Assert.AreEqual(1U, Held(harness), "a body gives one anklet");
                }
                var drained = Drain();
                completed += drained.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Anklets.MissionId && packet.ObjectiveId == Anklets.Collect);
                completeable += drained.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Anklets.MissionId && packet.IsCompleteable);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Anklets.MissionId, Anklets.Collect), "ten anklets");
            Assert.AreEqual((1, 1), (completed, completeable), "ObjectiveCompleted and MissionCompleteable once");

            Drain();
            FullBagWaits(harness, irial, Anklets.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, irial, Anklets.MissionId, 0);
            Assert.AreEqual(Anklets.Anklets, Held(harness), "kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, irial, Anklets.MissionId, 0, Anklets.Experience, Anklets.Credits);
            Assert.AreEqual(1, Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Anklets.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the armour chosen");
            Assert.AreEqual((0U, 0U), (Held(harness), WildernessRanjaGorgeTests.Held(harness, Anklets.TrackerTemplate)), "Irial takes the anklets and the tracker");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, irial, Anklets.MissionId), "done once");
            Assert.AreEqual(0, log.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Anklets.MissionId && packet.ObjectiveId == Anklets.Tally) +
                log.OfType<UpdateObjectiveCounterPacket>().Count(packet => packet.MissionId == Anklets.MissionId && packet.ObjectiveId == Anklets.Tally) +
                log.OfType<UpdateObjectiveItemCounterPacket>().Count(packet => packet.MissionId == Anklets.MissionId && packet.ObjectiveId == Anklets.Tally),
                "nothing of the hidden objective 2 goes to the client");
        }

        /// <summary>An abandon takes the anklets, the tracker and the bodies; taken again, ten whole bodies, one tracker and no anklet.</summary>
        [TestMethod]
        public void TrackingAnkletsAbandonedTakesTheAnkletsAndTheBodies()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Help.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            Accept(harness, irial, Anklets.MissionId);
            var bodies = Bodies(harness, thunderhead);
            Search(harness, thunderhead, bodies[0]);
            Search(harness, thunderhead, bodies[1]);
            Assert.AreEqual(2U, Held(harness));

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Anklets.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.AreEqual((0U, 0U), (Held(harness), WildernessRanjaGorgeTests.Held(harness, Anklets.TrackerTemplate)), "the anklets and the tracker go");
            Assert.IsFalse(thunderhead.DynamicObjects.Any(obj => obj.SceneMissionId == Anklets.MissionId && obj.IsInWorld), "the bodies go");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, irial, Anklets.MissionId), "offered again after an abandon");
            Accept(harness, irial, Anklets.MissionId);
            Assert.IsTrue(Bodies(harness, thunderhead).All(body => body.IsEnabled), "ten whole bodies");
            Assert.AreEqual((0U, 1U), (Held(harness), WildernessRanjaGorgeTests.Held(harness, Anklets.TrackerTemplate)), "no anklet, one tracker");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Anklets.MissionId, Anklets.Collect));
        }

        /// <summary>
        /// Arming the Brann: Jacobs offers it (not Swona, not Cisra); the crate at the accept; Cisra not before Swona; Swona's talk
        /// opens 2 (kept at a reload); Cisra (on the Larai tower deck) takes the crate and it is done once; not Swona's to take; a
        /// full bag waits, a failed save pays nothing; Cisra pays the stack chosen; it is not offered again.
        /// </summary>
        [TestMethod]
        public void ArmingTheBrannTakesTheCrateToSwonaThenCisra()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, BaseWaypoint);
            var jacobs = Npc(thunderhead, N.Jacobs);
            var swona = Npc(thunderhead, V.Swona);
            var cisra = Npc(thunderhead, V.Cisra);
            var offer = WildernessRanjaGorgeTests.Offer(harness, jacobs, Arming.MissionId);
            CollectionAssert.AreEquivalent(new[] { Arming.AdvancedMedPack, Arming.ConcussionGrenade, Arming.ArmorCharger, Arming.FragGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            foreach (var other in new[] { swona, cisra })
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, other, Arming.MissionId), $"not {other.DbId}'s to give");

            Accept(harness, jacobs, Arming.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "the crate at the accept");
            Assert.IsEmpty(Topics(harness, cisra, Arming.MissionId), "Cisra not before Swona");
            Talk(harness, swona, Arming.MissionId, Arming.ToViddia);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "Swona keeps nothing");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Arming.MissionId, Arming.ToViddia), Objective(harness, Arming.MissionId, Arming.ToLarai)), "kept at a reload");
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Arming.MissionId].ObjectivesList
                .Single(objective => objective.ObjectiveId == Arming.ToLarai).IndicatorList.Single();
            Assert.IsLessThan((float)Arming.MarkerRadius, Vector3.Distance(marker.Position, cisra.Position), "the marker at Cisra, on the deck");
            Talk(harness, cisra, Arming.MissionId, Arming.ToLarai);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "Cisra takes the crate");
            Assert.IsTrue(harness.Client.Player.Missions[Arming.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, swona.EntityId, Arming.MissionId, 1), "not Swona's to take");

            FullBagWaits(harness, cisra, Arming.MissionId, 2, ConsumableFiller);
            FailedTurnInPaysNothing(harness, cisra, Arming.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, cisra, Arming.MissionId, 2, Arming.Experience, Arming.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Arming.MissionId), "MissionRewarded once");
            Assert.IsGreaterThanOrEqualTo(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the stack chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, jacobs, Arming.MissionId), "done once");
        }

        /// <summary>An abandon after Swona takes the crate; taken again, Swona's talk is open again and one crate given again.</summary>
        [TestMethod]
        public void ArmingTheBrannAbandonedStartsOver()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, BaseWaypoint);
            var jacobs = Npc(thunderhead, N.Jacobs);
            var swona = Npc(thunderhead, V.Swona);
            Accept(harness, jacobs, Arming.MissionId);
            Talk(harness, swona, Arming.MissionId, Arming.ToViddia);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Arming.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "the crate goes with the abandon");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, jacobs, Arming.MissionId), "offered again");
            Accept(harness, jacobs, Arming.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "one crate again");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Arming.MissionId, Arming.ToViddia), Objective(harness, Arming.MissionId, Arming.ToLarai)), "Swona again");
        }

        /// <summary>
        /// Scientific Salvage: Swona offers it (not Irial), with no items; Irial offers no delivery before the data; Grundran alone
        /// in his pool by the wreck, on the navmesh inside his marker, hostile; the player's own black box (the client's class
        /// and argument) on the ground under the "Downed Dropship" marker; its use gives the data once and opens 3 (kept at a
        /// reload); Irial's choice (objective 3, variant 851) takes the data; not done before Grundran; a Thrax is not Grundran;
        /// his kill makes it done once; not Irial's to take; a failed save pays nothing; Swona pays.
        /// </summary>
        [TestMethod]
        public void ScientificSalvageKillsGrundranAndDeliversTheData()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var swona = Npc(thunderhead, V.Swona);
            var irial = Npc(thunderhead, V.Irial);
            var offer = WildernessRanjaGorgeTests.Offer(harness, swona, Salvage.MissionId);
            Assert.IsEmpty(offer.SelectableReward, "no items (no source)");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, irial, Salvage.MissionId), "not Irial's to give");
            Accept(harness, swona, Salvage.MissionId);
            Assert.IsEmpty(Topics(harness, swona, Salvage.MissionId), "Swona hears no objective");
            Assert.IsEmpty(Choices(harness, irial, Salvage.MissionId), "no delivery before the data");

            Spawn(thunderhead, V.GrundranPool);
            var grundran = Alive(thunderhead).Single(creature => creature.DbId == V.Grundran);
            Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(grundran.Position), $"Grundran on the navmesh at {grundran.Position}");
            Assert.AreEqual(TargetCategory.Hostile, CreatureManager.Instance.LoadedCreatures[V.Grundran].TargetCategory, "Grundran is hostile");
            var snapshot = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Salvage.MissionId].ObjectivesList;
            var killMarker = snapshot.Single(objective => objective.ObjectiveId == Salvage.Kill).IndicatorList.Single();
            Assert.IsLessThanOrEqualTo((float)Salvage.KillMarkerRadius, Vector2.Distance(new(killMarker.Position.X, killMarker.Position.Z), new(grundran.Position.X, grundran.Position.Z)), "Grundran inside his marker");

            var box = Box(harness, thunderhead);
            var boxMarker = snapshot.Single(objective => objective.ObjectiveId == Salvage.Collect).IndicatorList.Single();
            Assert.AreEqual(Salvage.DownedDropship, boxMarker.IndicatorId, "the client's \"Downed Dropship\"");
            Assert.IsLessThan(0.1f, Vector2.Distance(new(boxMarker.Position.X, boxMarker.Position.Z), new(box.Position.X, box.Position.Z)), "the marker at the box");
            harness.MoveTo(box.Position + new Vector3(0, 0, 1));
            harness.Drain();
            Use(harness, thunderhead, box, Salvage.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate), "the sensor data");
            Assert.AreEqual(((UseObjectState)Salvage.TakenState, false), (box.StateId, box.IsEnabled), "the box taken and closed");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Salvage.MissionId, Salvage.Collect), Objective(harness, Salvage.MissionId, Salvage.Deliver)), "2 done, 3 open");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate),
                Objective(harness, Salvage.MissionId, Salvage.Deliver)), "kept at a reload");

            CollectionAssert.AreEqual(new[] { (Salvage.Deliver, Salvage.DeliverVariant) }, Choices(harness, irial, Salvage.MissionId), "Irial's delivery, variant 851");
            Choose(harness, irial, Salvage.MissionId, Salvage.Deliver, Salvage.DeliverVariant, 1);
            Assert.AreEqual((0U, MissionObjectiveState.Completed), (WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate),
                Objective(harness, Salvage.MissionId, Salvage.Deliver)), "Irial takes the data");
            Assert.IsFalse(harness.Client.Player.Missions[Salvage.MissionId].Completeable, "not done before Grundran");

            Spawn(thunderhead, N.ThraxPools[0].Pool);
            Kill(harness, thunderhead, N.Thrax);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Salvage.MissionId, Salvage.Kill), "a Thrax is not Grundran");
            Kill(harness, thunderhead, V.Grundran);
            var packets = harness.Drain();
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Salvage.MissionId && packet.IsCompleteable), "Grundran, once");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, irial.EntityId, Salvage.MissionId, null), "not Irial's to take");

            FailedTurnInPaysNothing(harness, swona, Salvage.MissionId, null);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, swona, Salvage.MissionId, null, Salvage.Experience, Salvage.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Salvage.MissionId), "MissionRewarded once");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, swona, Salvage.MissionId), "done once");
        }

        /// <summary>
        /// Scientific Salvage abandoned with the data held: the data and the box go; taken again, a new box gives the data once
        /// more and 3 is closed until then.
        /// </summary>
        [TestMethod]
        public void ScientificSalvageAbandonedTakesTheDataAndTheBox()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var swona = Npc(thunderhead, V.Swona);
            Accept(harness, swona, Salvage.MissionId);
            var box = Box(harness, thunderhead);
            harness.MoveTo(box.Position + new Vector3(0, 0, 1));
            harness.Drain();
            Use(harness, thunderhead, box, Salvage.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate));

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Salvage.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate), "the data goes");
            Assert.IsFalse(thunderhead.DynamicObjects.Any(obj => obj.SceneMissionId == Salvage.MissionId && obj.IsInWorld), "the box goes");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, swona, Salvage.MissionId), "offered again");
            Accept(harness, swona, Salvage.MissionId);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Salvage.MissionId, Salvage.Deliver), "3 closed again");
            box = Box(harness, thunderhead);
            harness.MoveTo(box.Position + new Vector3(0, 0, 1));
            harness.Drain();
            Use(harness, thunderhead, box, Salvage.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate),
                Objective(harness, Salvage.MissionId, Salvage.Deliver)), "the data once more");
        }

        /// <summary>
        /// Scientific Salvage played solo the other way round: Grundran first (1 done, 3 still closed, not done), then the black
        /// box (the data, 3 open), then Irial's delivery: done once; Swona pays.
        /// </summary>
        [TestMethod]
        public void ScientificSalvageSoloGrundranFirstThenTheBox()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var swona = Npc(thunderhead, V.Swona);
            var irial = Npc(thunderhead, V.Irial);
            Accept(harness, swona, Salvage.MissionId);

            Spawn(thunderhead, V.GrundranPool);
            Kill(harness, thunderhead, V.Grundran);
            var packets = harness.Drain();
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Salvage.MissionId && packet.ObjectiveId == Salvage.Kill), "Grundran, once");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Salvage.MissionId, Salvage.Kill), Objective(harness, Salvage.MissionId, Salvage.Collect), Objective(harness, Salvage.MissionId, Salvage.Deliver)),
                "1 done, 2 open, 3 closed");
            Assert.IsFalse(harness.Client.Player.Missions[Salvage.MissionId].Completeable, "not done before the data");
            Assert.IsEmpty(Choices(harness, irial, Salvage.MissionId), "no delivery before the data");

            var box = Box(harness, thunderhead);
            harness.MoveTo(box.Position + new Vector3(0, 0, 1));
            harness.Drain();
            Use(harness, thunderhead, box, Salvage.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate),
                Objective(harness, Salvage.MissionId, Salvage.Deliver)), "the data, 3 open");
            Assert.IsFalse(harness.Client.Player.Missions[Salvage.MissionId].Completeable, "not done before the delivery");

            Choose(harness, irial, Salvage.MissionId, Salvage.Deliver, Salvage.DeliverVariant, 1);
            packets = harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate), "Irial takes the data");
            Assert.IsTrue(harness.Client.Player.Missions[Salvage.MissionId].Completeable, "done");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, swona, Salvage.MissionId, null, Salvage.Experience, Salvage.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Salvage.MissionId), "MissionRewarded once");
        }

        /// <summary>
        /// Scientific Salvage with a full bag: the black box's use gives no data, the box stays ready and open to use and 2 open;
        /// with one slot free its use gives the data once.
        /// </summary>
        [TestMethod]
        public void ScientificSalvageBoxWaitsForRoom()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var swona = Npc(thunderhead, V.Swona);
            Accept(harness, swona, Salvage.MissionId);
            var box = Box(harness, thunderhead);

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(box.Position + new Vector3(0, 0, 1));
            harness.Drain();
            var count = thunderhead.PerformRecovery.Count;
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = box.EntityId, ActionId = ActionId.UseObject, ActionArgId = Salvage.UseArgument
            });
            if (thunderhead.PerformRecovery.Count > count)
            {
                var recovery = thunderhead.PerformRecovery.Last();
                thunderhead.PerformRecovery.Remove(recovery);
                ActorActionManager.Instance.PerformRecovery(thunderhead, recovery);
            }
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate), "no room, no data");
            Assert.AreEqual(((UseObjectState)Salvage.ReadyState, true), (box.StateId, box.IsEnabled), "the box waits");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Salvage.MissionId, Salvage.Collect), Objective(harness, Salvage.MissionId, Salvage.Deliver)), "2 open, 3 closed");

            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            Use(harness, thunderhead, box, Salvage.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Salvage.DataTemplate),
                Objective(harness, Salvage.MissionId, Salvage.Collect), Objective(harness, Salvage.MissionId, Salvage.Deliver)), "the data with room, 3 open");
            Assert.AreEqual(((UseObjectState)Salvage.TakenState, false), (box.StateId, box.IsEnabled), "the box taken and closed");
        }

        /// <summary>Arming the Brann with a full bag: no accept and no crate; with one slot free the accept gives the crate once.</summary>
        [TestMethod]
        public void ArmingTheBrannNeedsRoomForTheCrate()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, BaseWaypoint);
            var jacobs = Npc(thunderhead, N.Jacobs);
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(jacobs.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, jacobs.EntityId, Arming.MissionId), "no room for the crate");
            harness.Manager.Scenes.Tick(thunderhead);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "none given");
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(Arming.MissionId), "not taken");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            Accept(harness, jacobs, Arming.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Arming.CrateTemplate), "the crate at the accept");
        }

        /// <summary>
        /// The squad shares Grundran (D13, as Showing Off's Juroaz): killed by the player, he completes a squad member's 1 too (10
        /// m off); the member's own box still gives the member the data.
        /// </summary>
        [TestMethod]
        public void TheSquadSharesGrundransKill()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var swona = Npc(thunderhead, V.Swona);
            Accept(harness, swona, Salvage.MissionId);
            using var mate = new SquadMate(harness, thunderhead, swona, Salvage.MissionId, new uint[0]);
            Spawn(thunderhead, V.GrundranPool);
            var grundran = Alive(thunderhead).Single(creature => creature.DbId == V.Grundran);
            mate.Beside(grundran.Position + new Vector3(0, 0, 10));
            KillAndDeliver(harness, thunderhead, V.Grundran, mate.Client);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed),
                (Objective(harness, Salvage.MissionId, Salvage.Kill), mate.Of(Salvage.MissionId, Salvage.Kill)), "Grundran: both");
            Assert.AreEqual(MissionObjectiveState.Incomplete, mate.Of(Salvage.MissionId, Salvage.Collect), "the member's data still to take");
            harness.Manager.Scenes.Tick(thunderhead);
            Assert.AreEqual(2, thunderhead.DynamicObjects.Count(obj => obj.SceneMissionId == Salvage.MissionId && obj.SceneActorRole == Salvage.GiverRole && obj.IsInWorld),
                "a box of each member's own");
        }

        private static uint Held(WildernessRuntimeTestHarness harness) => WildernessRanjaGorgeTests.Held(harness, Anklets.AnkletTemplate);

        /// <summary>The ten bodies, in their order: the player's own, of their classes, on the ground, walked to from the camp's hospital.</summary>
        private static DynamicObject[] Bodies(WildernessRuntimeTestHarness harness, MapChannel map)
        {
            harness.Manager.Scenes.Tick(map);
            var bodies = new DynamicObject[Anklets.CorpsesAt.Length];
            for (var index = 0; index < bodies.Length; index++)
            {
                var body = map.DynamicObjects.Single(obj => obj.SceneMissionId == Anklets.MissionId && obj.SceneActorRole == Anklets.CorpseRole(index) && obj.IsInWorld);
                var at = Anklets.CorpsesAt[index];
                Assert.AreEqual((Anklets.CorpseClasses[index % Anklets.CorpseClasses.Length], new Vector3(at.X, at.Y, at.Z), Anklets.UseArgument),
                    ((uint)body.EntityClassId, body.Position, body.MissionUseAction.ActionArgId), $"body {index + 1}");
                Assert.AreEqual(harness.Client.Player.Id, body.SceneOwnerCharacterId, "the player's own");
                AssertOnGround(map, body.Position, $"body {index + 1}");
                Assert.IsTrue(map.NavMesh.FindPath(map.NavMesh.Nearest(ViddiaHospital) ?? ViddiaHospital, body.Position, out var complete) != null && complete,
                    $"body {index + 1} is walked to");
                bodies[index] = body;
            }
            return bodies;
        }

        /// <summary>The player's black box at the wreck: the client's class 22105 named 287 "Black Box", argument 1, ready (81), on the ground.</summary>
        private static DynamicObject Box(WildernessRuntimeTestHarness harness, MapChannel map)
        {
            harness.Manager.Scenes.Tick(map);
            var box = map.DynamicObjects.Single(obj => obj.SceneMissionId == Salvage.MissionId && obj.SceneActorRole == Salvage.GiverRole &&
                obj.SceneOwnerCharacterId == harness.Client.Player.Id && obj.IsInWorld);
            var at = Salvage.GiverAt;
            Assert.AreEqual((Salvage.GiverClass, 287U, new Vector3(at.X, at.Y, at.Z), Salvage.UseArgument, (UseObjectState)Salvage.ReadyState, true),
                ((uint)box.EntityClassId, box.NameOverrideId, box.Position, box.MissionUseAction.ActionArgId, box.StateId, box.IsEnabled), "the box");
            AssertOnGround(map, box.Position, "the box");
            return box;
        }

        private static void Search(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject body, List<object> log = null)
        {
            harness.MoveTo(body.Position + new Vector3(0, 0, 1));
            log?.AddRange(harness.Drain());
            Use(harness, map, body, Anklets.UseArgument, recovers: true);
        }

        /// <summary>A use the server may refuse at once or after its recovery: the caller checks that nothing came of it.</summary>
        private static void TrySearch(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject body, List<object> log = null)
        {
            harness.MoveTo(body.Position + new Vector3(0, 0, 1));
            log?.AddRange(harness.Drain());
            var count = map.PerformRecovery.Count;
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = body.EntityId, ActionId = ActionId.UseObject, ActionArgId = Anklets.UseArgument
            });
            if (map.PerformRecovery.Count > count)
            {
                var recovery = map.PerformRecovery.Last();
                map.PerformRecovery.Remove(recovery);
                ActorActionManager.Instance.PerformRecovery(map, recovery);
            }
            log?.AddRange(harness.Drain());
        }

        /// <summary>Choice <paramref name="choice"/> of the topic (objective, variant <paramref name="flag"/>) at <paramref name="npc"/> (as CrucibleHybridArcTests).</summary>
        internal static void Choose(WildernessRuntimeTestHarness harness, Creature npc, uint mission, uint objective, uint flag, uint choice)
        {
            var npcs = new NpcManager(harness, harness.Manager);
            harness.MoveTo(npc.Position + new Vector3(2, 0, 0));
            harness.Drain();
            npcs.RequestNpcConverse(harness.Client, new RequestNPCConversePacket { EntityId = npc.EntityId });
            npcs.PerformNPCChoice(harness.Client, new PerformNPCChoicePacket
            {
                EntityId = npc.EntityId, MissionId = mission, ObjectiveId = objective, PlayerFlagId = flag, ChoiceIdx = (int)choice
            });
            harness.Drain();
        }

        /// <summary>The choice topics (objective, variant) of <paramref name="mission"/> that <paramref name="npc"/> offers now.</summary>
        internal static (uint, uint)[] Choices(WildernessRuntimeTestHarness harness, Creature npc, uint mission)
        {
            harness.MoveTo(npc.Position + new Vector3(2, 0, 0));
            harness.Drain();
            return Conversation(harness, npc).TryGetValue(ConversationType.ObjectiveChoice, out var value)
                ? ((List<ChoiceObjectives>)value).Where(topic => topic.MissionId == mission)
                    .Select(topic => ((uint)topic.ObjectiveId, (uint)topic.PlayerFlagId)).ToArray()
                : System.Array.Empty<(uint, uint)>();
        }
    }
}
