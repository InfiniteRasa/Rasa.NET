using System.Collections.Generic;
using System.Linq;
using System.Numerics;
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
    using V = ThunderheadViddiaNpcsV1;
    using C = ThunderheadViddiaChainNpcsV1;
    using Anklets = ThunderheadTrackingAnkletsV1;
    using Bait = ThunderheadBaitAndDestroyV1;
    using Core = ThunderheadCoreOfTheProblemV1;
    using Rotten = ThunderheadRottenToTheCoreV1;
    using Rein = ThunderheadWheresReinV1;
    using E = MarshesEscortsTests;

    /// <summary>
    /// Thunderhead set 3 played through on the harness (Ligo Thunderhead 1911 as the server loads it): the rest of the Viddia /
    /// Larai chain. Each mission offered only by its giver after its prerequisite, with its rewards; the Abomination's drops (a
    /// kill is not the pickup), the Brann terminal, the talks in turn, 1230's deadline and ambush, 1233's clues in any order; a
    /// reload, an abandon, a full bag and a failed save; the reward once. The client's ids are pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadViddiaChainTests
    {
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)
        private const uint MissionItemFiller = 11519;      // as PlateauCampResistanceTests

        private static readonly Vector3 ViddiaHospital = ThunderheadViddiaCampTests.ViddiaHospital;

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Bait and Destroy: not before Tracking Anklets; Irial's (not Swona's, not Yrun's) with the four weapons; the Abomination
        /// alone in its pool at TaRapedia's place, hostile, on the navmesh inside its marker; its corpse holds the core, a kill is
        /// not the pickup; the pickup completes 1 once, kept at a reload; a full bag waits, a failed save pays nothing; Irial pays
        /// the weapon chosen and takes the core; done once, and Irial offers Core of the Problem now.
        /// </summary>
        [TestMethod]
        public void BaitAndDestroyTakesTheAbominationsCoreToIrial()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, irial, Bait.MissionId), "not before Tracking Anklets");
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId);
            var offer = WildernessRanjaGorgeTests.Offer(harness, irial, Bait.MissionId);
            CollectionAssert.AreEquivalent(new[] { Bait.PulseRifle, Bait.CryogenicRpgLauncher, Bait.LeechGun, Bait.CryogenicNetGun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            foreach (var other in new[] { Npc(thunderhead, V.Swona), Npc(thunderhead, V.Yrun) })
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, other, Bait.MissionId), $"not {other.DbId}'s to give");
            Accept(harness, irial, Bait.MissionId);
            Assert.IsEmpty(Topics(harness, irial, Bait.MissionId), "Irial hears no objective");

            var abomination = Abomination(harness, thunderhead);
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Bait.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.IsLessThanOrEqualTo((float)Bait.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(abomination.Position.X, abomination.Position.Z)), "inside its marker");

            var loot = Kill(harness, thunderhead, C.Abomination);
            Assert.IsTrue(loot.LootItems.Any(item => item.ItemTemplateId == Bait.CoreTemplate), "the corpse holds the core");
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Bait.CoreTemplate),
                Objective(harness, Bait.MissionId, Bait.Destroy)), "a kill is not the pickup");
            harness.Drain();
            PickUp(harness, loot);
            var packets = harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Bait.CoreTemplate), "the core");
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Bait.MissionId && packet.ObjectiveId == Bait.Destroy), "ObjectiveCompleted once");
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Bait.MissionId && packet.IsCompleteable), "MissionCompleteable once");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.IsTrue(harness.Client.Player.Missions[Bait.MissionId].Completeable, "kept at a reload");

            FullBagWaits(harness, irial, Bait.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, irial, Bait.MissionId, 0);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Bait.CoreTemplate), "the core kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, irial, Bait.MissionId, 0, Bait.Experience, Bait.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Bait.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the weapon chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Bait.CoreTemplate), "Irial takes the core");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, irial, Bait.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, irial, Core.MissionId), "Core of the Problem now");
        }

        /// <summary>An abandon keeps the core (the player's own, as the Ashen drops); taken again, the held core completes 1 at once.</summary>
        [TestMethod]
        public void BaitAndDestroyAbandonedCountsTheHeldCore()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            Accept(harness, irial, Bait.MissionId);
            Abomination(harness, thunderhead);
            PickUp(harness, Kill(harness, thunderhead, C.Abomination));
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Bait.MissionId));
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Bait.CoreTemplate), "kept at the abandon");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, irial, Bait.MissionId), "offered again");
            Accept(harness, irial, Bait.MissionId);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Bait.MissionId, Bait.Destroy), "the held core counts");
        }

        /// <summary>
        /// Core of the Problem: Irial's after Bait and Destroy; no room, no accept; the Encrypted Core at the accept; the player's
        /// own Brann terminal (the client's console class and argument, closed) on the ground in the facility under the "Brann
        /// Terminal" marker; Irial hears nothing before it; its use swaps the cores once (a second use nothing), completes 1 and
        /// opens 3 (kept at a reload); Irial's talk opens 4 and makes it done; not Irial's or Nuren's to take; a failed save pays
        /// nothing; Yrun pays and takes the Decrypted Core; Yrun offers Rotten to the Core now.
        /// </summary>
        [TestMethod]
        public void CoreOfTheProblemDecryptsTheCoreForYrun()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId, Bait.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            var yrun = Npc(thunderhead, V.Yrun);
            var nuren = Npc(thunderhead, C.Nuren);
            var offer = WildernessRanjaGorgeTests.Offer(harness, irial, Core.MissionId);
            Assert.IsEmpty(offer.SelectableReward, "no items (TaRapedia names none)");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, yrun, Core.MissionId), "not Yrun's to give");

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(irial.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, irial.EntityId, Core.MissionId), "no room for the core");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            Accept(harness, irial, Core.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Core.EncryptedTemplate), "the Encrypted Core at the accept");
            Assert.IsEmpty(Topics(harness, irial, Core.MissionId), "Irial hears nothing before the terminal");

            var terminal = Terminal(harness, thunderhead);
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Core.MissionId].ObjectivesList.Single(objective => objective.ObjectiveId == Core.Decrypt).IndicatorList.Single();
            Assert.AreEqual((Core.BrannTerminal, true), (marker.IndicatorId, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(terminal.Position.X, terminal.Position.Z)) < 0.1f),
                "the client's \"Brann Terminal\" at the terminal");
            harness.MoveTo(terminal.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, thunderhead, terminal, Core.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((0U, 1U), (WildernessRanjaGorgeTests.Held(harness, Core.EncryptedTemplate), WildernessRanjaGorgeTests.Held(harness, Core.DecryptedTemplate)), "the cores swapped");
            Assert.AreEqual(((UseObjectState)Core.OpenedState, false), (terminal.StateId, terminal.IsEnabled), "the terminal used and closed");
            // Set 3 audit, item 4: a second use does nothing (no recovery, the cores and objectives as they are).
            Use(harness, thunderhead, terminal, Core.UseArgument, recovers: false);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((0U, 1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (WildernessRanjaGorgeTests.Held(harness, Core.EncryptedTemplate), WildernessRanjaGorgeTests.Held(harness, Core.DecryptedTemplate),
                 Objective(harness, Core.MissionId, Core.Decrypt), Objective(harness, Core.MissionId, Core.ReturnToIrial)), "a second use: nothing");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Core.MissionId, Core.Decrypt), Objective(harness, Core.MissionId, Core.ReturnToIrial)), "1 done, 3 open");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Core.DecryptedTemplate),
                Objective(harness, Core.MissionId, Core.ReturnToIrial)), "kept at a reload");

            Talk(harness, irial, Core.MissionId, Core.ReturnToIrial);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Core.MissionId, Core.SpeakWithYrun), "4 open: the guide to Yrun");
            Assert.IsTrue(harness.Client.Player.Missions[Core.MissionId].Completeable, "done");
            var guide = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Core.MissionId].ObjectivesList.Single(objective => objective.ObjectiveId == Core.SpeakWithYrun).IndicatorList.Single();
            Assert.IsLessThan((float)Core.NpcMarkerRadius, Vector3.Distance(guide.Position, yrun.Position), "the guide's marker at Yrun");
            foreach (var other in new[] { irial, nuren })
                Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, other.EntityId, Core.MissionId, null), $"not {other.DbId}'s to take");

            FailedTurnInPaysNothing(harness, yrun, Core.MissionId, null);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, yrun, Core.MissionId, null, Core.Experience, Core.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Core.MissionId), "MissionRewarded once");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Core.DecryptedTemplate), "Yrun takes the Decrypted Core");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, yrun, Rotten.MissionId), "Rotten to the Core now");
        }

        /// <summary>An abandon after the terminal takes the Decrypted Core and the terminal; taken again, a new Encrypted Core and terminal.</summary>
        [TestMethod]
        public void CoreOfTheProblemAbandonedStartsOver()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId, Bait.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            Accept(harness, irial, Core.MissionId);
            var terminal = Terminal(harness, thunderhead);
            harness.MoveTo(terminal.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, thunderhead, terminal, Core.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Core.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.AreEqual((0U, 0U), (WildernessRanjaGorgeTests.Held(harness, Core.EncryptedTemplate), WildernessRanjaGorgeTests.Held(harness, Core.DecryptedTemplate)), "the cores go");
            Assert.IsFalse(thunderhead.DynamicObjects.Any(obj => obj.SceneMissionId == Core.MissionId && obj.IsInWorld), "the terminal goes");
            Accept(harness, irial, Core.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Core.EncryptedTemplate), "a new Encrypted Core");
            Assert.IsTrue(Terminal(harness, thunderhead).IsEnabled, "a new terminal");
        }

        /// <summary>
        /// Rotten to the Core: Yrun's after Core of the Problem, three weapons; the Decrypted Core at the accept; 1 shows the
        /// time left and fails past 300 s (at 290 s still open), the mission with it; cleared, offered again. Taken again: the walk
        /// west from the camp's hospital enters the ambush area: three Beam Mantas, hostile, the player's own; nothing of the
        /// hidden 2 and 3 goes to the client; the three dead complete 3; Dyro (not Yrun) takes the core and it is done once; a
        /// failed save pays nothing; Dyro pays the weapon chosen.
        /// </summary>
        [TestMethod]
        public void RottenToTheCoreRunsToDyroInFiveMinutes()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId, Bait.MissionId, Core.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var yrun = Npc(thunderhead, V.Yrun);
            var dyro = Npc(thunderhead, C.Dyro);
            var offer = WildernessRanjaGorgeTests.Offer(harness, yrun, Rotten.MissionId);
            CollectionAssert.AreEquivalent(new[] { Rotten.PhotonicBlade, Rotten.IncendiaryStaff, Rotten.PhotonicShotgun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, dyro, Rotten.MissionId), "not Dyro's to give");

            E.Begin(harness, thunderhead, yrun, Rotten.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate), "the Decrypted Core at the accept");
            var shown = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Rotten.MissionId].ObjectivesList;
            Assert.AreEqual(Rotten.Speak, shown.Single().ObjectiveId, "only 1 shows");
            Assert.IsNotNull(shown.Single().TimeRemaining, "the time left shows");
            for (var second = 0; second < 290; second += 10)
                E.Tick(harness, thunderhead, 10_000);
            harness.Manager.EvaluateDeadlines(harness.Client);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Rotten.MissionId, Rotten.Speak), "290 s: still open");
            E.Tick(harness, thunderhead, 15_000);
            harness.Manager.EvaluateDeadlines(harness.Client);
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual((MissionObjectiveState.Failed, MissionState.Failed),
                (Objective(harness, Rotten.MissionId, Rotten.Speak), harness.Client.Player.Missions[Rotten.MissionId].State), "past 300 s");
            Assert.IsTrue(harness.Manager.TryClear(harness.Client, Rotten.MissionId), "the failed mission cleared");
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate), "the core goes with it");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, yrun, Rotten.MissionId), "offered again");

            E.Begin(harness, thunderhead, yrun, Rotten.MissionId);
            var log = new List<PythonPacket>();
            harness.MoveTo(ViddiaHospital);
            harness.Drain();
            E.WalkTo(harness, thunderhead, new Vector3((float)Rotten.AmbushAt.X, (float)Rotten.AmbushAt.Y, (float)Rotten.AmbushAt.Z), log);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Rotten.MissionId, Rotten.TrackCore), "the ambush area entered");
            var mantas = Enumerable.Range(0, Rotten.MantasAt.Length).Select(index => E.SceneCreature(harness, thunderhead, Rotten.MissionId, Rotten.MantaRole(index))).ToArray();
            Assert.IsTrue(mantas.All(manta => manta != null && manta.DbId == Rotten.Manta), "three Beam Mantas");
            foreach (var manta in mantas)
            {
                Assert.AreEqual(harness.Client.Player.Id, manta.SpawnPool.ScenarioOwnerCharacterId, "the player's own");
                Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(manta.Position), $"on the navmesh at {manta.Position}");
            }
            foreach (var manta in mantas)
                log.AddRange(E.Die(harness, thunderhead, manta));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Rotten.MissionId, Rotten.AmbushTracker), "three dead");
            Assert.AreEqual(0, log.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Rotten.MissionId && packet.ObjectiveId != Rotten.Speak) +
                log.OfType<UpdateObjectiveCounterPacket>().Count(packet => packet.MissionId == Rotten.MissionId && packet.ObjectiveId != Rotten.Speak),
                "nothing of the hidden 2 and 3 goes to the client");
            Assert.IsFalse(harness.Client.Player.Missions[Rotten.MissionId].Completeable, "not done before Dyro");

            Assert.IsEmpty(Topics(harness, yrun, Rotten.MissionId), "not Yrun's talk");
            Talk(harness, dyro, Rotten.MissionId, Rotten.Speak);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate), "Dyro takes the core");
            Assert.IsTrue(harness.Client.Player.Missions[Rotten.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, yrun.EntityId, Rotten.MissionId, 1), "not Yrun's to take");
            FailedTurnInPaysNothing(harness, dyro, Rotten.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, dyro, Rotten.MissionId, 1, Rotten.Experience, Rotten.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Rotten.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the weapon chosen");
        }

        /// <summary>
        /// Where's Rein?: Dyro's with no prerequisite and no items; 1-4 open at the accept, 5 closed; the talks at Yrun, Nuren and
        /// Irial in any order (a reload halfway); 5 not before the anklet; the Abomination's corpse holds Rein's anklet (and not
        /// 1227's core, not taken), a kill is not the pickup; the pickup opens 5 once; Dyro's talk makes it done; a full bag
        /// waits, a failed save pays nothing; Dyro pays and takes the anklet. Abandoned before: offered again.
        /// </summary>
        [TestMethod]
        public void WheresReinFindsTheAnkletOnTheAbomination()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var dyro = Npc(thunderhead, C.Dyro);
            var yrun = Npc(thunderhead, V.Yrun);
            var nuren = Npc(thunderhead, C.Nuren);
            var irial = Npc(thunderhead, V.Irial);
            var offer = WildernessRanjaGorgeTests.Offer(harness, dyro, Rein.MissionId);
            Assert.IsEmpty(offer.SelectableReward, "no items (no source)");
            Accept(harness, dyro, Rein.MissionId);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Rein.MissionId), "abandoned");
            harness.Drain();
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, dyro, Rein.MissionId), "offered again");
            Accept(harness, dyro, Rein.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Rein.MissionId, Rein.Locate), Objective(harness, Rein.MissionId, Rein.AskYrun), Objective(harness, Rein.MissionId, Rein.AskNuren),
                 Objective(harness, Rein.MissionId, Rein.AskIrial), Objective(harness, Rein.MissionId, Rein.ReturnToDyro)), "1-4 open, 5 closed");
            Assert.IsEmpty(Topics(harness, dyro, Rein.MissionId), "Dyro hears nothing yet");

            Talk(harness, irial, Rein.MissionId, Rein.AskIrial);
            Talk(harness, nuren, Rein.MissionId, Rein.AskNuren);
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed),
                (Objective(harness, Rein.MissionId, Rein.AskIrial), Objective(harness, Rein.MissionId, Rein.AskNuren)), "kept at a reload");
            Talk(harness, yrun, Rein.MissionId, Rein.AskYrun);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Rein.MissionId, Rein.ReturnToDyro), "5 not before the anklet");

            Abomination(harness, thunderhead);
            var loot = Kill(harness, thunderhead, C.Abomination);
            Assert.IsTrue(loot.LootItems.Any(item => item.ItemTemplateId == Rein.AnkletTemplate), "the corpse holds Rein's anklet");
            Assert.IsFalse(loot.LootItems.Any(item => item.ItemTemplateId == Bait.CoreTemplate), "not 1227's core: not taken");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate), "a kill is not the pickup");
            harness.Drain();
            PickUp(harness, loot);
            var packets = harness.Drain().ToList();
            packets.AddRange(E.Tick(harness, thunderhead, 250));
            Assert.AreEqual((1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate), Objective(harness, Rein.MissionId, Rein.Locate), Objective(harness, Rein.MissionId, Rein.ReturnToDyro)),
                "the anklet: 1 done, 5 open");
            Assert.AreEqual(0, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Rein.MissionId && packet.ObjectiveId == Rein.Tally) +
                packets.OfType<UpdateObjectiveCounterPacket>().Count(packet => packet.MissionId == Rein.MissionId && packet.ObjectiveId == Rein.Tally),
                "nothing of the hidden 6 goes to the client");

            Talk(harness, dyro, Rein.MissionId, Rein.ReturnToDyro);
            Assert.IsTrue(harness.Client.Player.Missions[Rein.MissionId].Completeable, "done");
            FailedTurnInPaysNothing(harness, dyro, Rein.MissionId, null);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate), "kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, dyro, Rein.MissionId, null, Rein.Experience, Rein.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Rein.MissionId), "MissionRewarded once");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate), "Dyro takes the anklet");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, dyro, Rein.MissionId), "done once");
        }

        /// <summary>With Bait and Destroy and Where's Rein? both open, one Abomination's corpse holds the core and the anklet.</summary>
        [TestMethod]
        public void OneAbominationDropsForBothMissions()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            Accept(harness, Npc(thunderhead, V.Irial), Bait.MissionId);
            Accept(harness, Npc(thunderhead, C.Dyro), Rein.MissionId);
            Abomination(harness, thunderhead);
            var loot = Kill(harness, thunderhead, C.Abomination);
            CollectionAssert.IsSubsetOf(new[] { Bait.CoreTemplate, Rein.AnkletTemplate }, loot.LootItems.Select(item => item.ItemTemplateId).ToArray(), "both");
            PickUp(harness, loot);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed),
                (Objective(harness, Bait.MissionId, Bait.Destroy), Objective(harness, Rein.MissionId, Rein.Locate)), "both picked up");
        }

        /// <summary>
        /// Set 3 audit, item 1 (Thunderhead_set3_follow_up): a full bag leaves Rein's anklet on the corpse, one slot freed and it is
        /// picked up (1 done). Abandoned with the anklet held (the player's own: kept) and taken again: the accept goes through and
        /// the held anklet completes 1 at once (set 3's tally by scene results made that accept fail, "Scene input caller belongs to
        /// a different attempt", so 1233 could never be taken again); the hidden 6 (now an objective aggregation) counts it; the
        /// three talks in a second order (Nuren, Yrun, Irial) complete 6, the hidden 7 opens 5 (no soft-lock at 3 of 4); nothing of
        /// Dyro's talk makes it done and he takes the anklet.
        /// </summary>
        [TestMethod]
        public void WheresReinAbandonedWithTheAnkletOpensFiveOnTheRetake()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var dyro = Npc(thunderhead, C.Dyro);
            var yrun = Npc(thunderhead, V.Yrun);
            var nuren = Npc(thunderhead, C.Nuren);
            var irial = Npc(thunderhead, V.Irial);
            Accept(harness, dyro, Rein.MissionId);
            Abomination(harness, thunderhead);
            var loot = Kill(harness, thunderhead, C.Abomination);
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            PickUp(harness, loot);
            harness.Drain();
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate),
                Objective(harness, Rein.MissionId, Rein.Locate)), "a full bag leaves the anklet on the corpse");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            PickUp(harness, loot);
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual((1U, MissionObjectiveState.Completed), (WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate),
                Objective(harness, Rein.MissionId, Rein.Locate)), "picked up once there is room");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Rein.MissionId), "abandoned with the anklet held");
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate), "kept at the abandon (the player's own)");
            Accept(harness, dyro, Rein.MissionId);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Rein.MissionId, Rein.Locate), "the held anklet counts at the retake");

            Talk(harness, nuren, Rein.MissionId, Rein.AskNuren);
            Talk(harness, yrun, Rein.MissionId, Rein.AskYrun);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Rein.MissionId, Rein.ReturnToDyro), "5 closed at 3 of 4");
            Talk(harness, irial, Rein.MissionId, Rein.AskIrial);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Rein.MissionId, Rein.Tally), Objective(harness, Rein.MissionId, Rein.ReturnToDyro)), "6 counts all four, 5 open");
            Talk(harness, dyro, Rein.MissionId, Rein.ReturnToDyro);
            Assert.IsTrue(harness.Client.Player.Missions[Rein.MissionId].Completeable, "done");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, dyro, Rein.MissionId, null, Rein.Experience, Rein.Credits);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rein.AnkletTemplate), "Dyro takes the anklet");
        }

        /// <summary>
        /// Set 3 audit, item 2: Rotten to the Core. No room, no accept (the core); no Beam Manta before the ambush area; a reload
        /// halfway keeps the core and the timer; the mantas come at the area; an abandon takes the core (the living mantas stay
        /// on the open map: engine finding). Taken again, the mantas come and the deadline passes: failed, cleared, the core goes. Taken a third time:
        /// a full bag at the turn-in waits, one slot freed, Dyro pays.
        /// </summary>
        [TestMethod]
        public void RottenToTheCoreKeepsItsTimerAndClearsItsAmbush()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId, Bait.MissionId, Core.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var yrun = Npc(thunderhead, V.Yrun);
            var dyro = Npc(thunderhead, C.Dyro);
            var ambush = new Vector3((float)Rotten.AmbushAt.X, (float)Rotten.AmbushAt.Y, (float)Rotten.AmbushAt.Z);
            Creature[] Mantas() => Enumerable.Range(0, Rotten.MantasAt.Length).Select(index => E.SceneCreature(harness, thunderhead, Rotten.MissionId, Rotten.MantaRole(index))).ToArray();

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(yrun.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, yrun.EntityId, Rotten.MissionId), "no room for the core");
            harness.Manager.Scenes.Tick(thunderhead);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate), "none given");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);

            E.Begin(harness, thunderhead, yrun, Rotten.MissionId);
            Assert.IsTrue(Mantas().All(manta => manta == null), "no manta before the area");
            for (var second = 0; second < 120; second += 10)
                E.Tick(harness, thunderhead, 10_000);
            E.ReloadAndRecover(harness, thunderhead);
            harness.Manager.EvaluateDeadlines(harness.Client);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate),
                Objective(harness, Rotten.MissionId, Rotten.Speak)), "kept at a reload");
            var left = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Rotten.MissionId].ObjectivesList.Single().TimeRemaining;
            Assert.IsNotNull(left, "the timer kept at a reload");
            Assert.IsTrue(Mantas().All(manta => manta == null), "still none before the area");
            var log = new List<PythonPacket>();
            harness.MoveTo(ViddiaHospital);
            harness.Drain();
            E.WalkTo(harness, thunderhead, ambush, log);
            E.Tick(harness, thunderhead, 250);
            Assert.IsTrue(Mantas().All(manta => manta != null), "the mantas at the area");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Rotten.MissionId), "abandoned");
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate), "the core goes at the abandon");
            // Not asserted: the living mantas stay on the open map after the abandon (engine finding, reported 2026-11-15; they
            // fight on and go when killed). Kill them for the next run.
            foreach (var manta in Mantas().Where(manta => manta != null))
                E.Die(harness, thunderhead, manta);

            E.Begin(harness, thunderhead, yrun, Rotten.MissionId);
            harness.MoveTo(ViddiaHospital);
            harness.Drain();
            E.WalkTo(harness, thunderhead, ambush, log);
            E.Tick(harness, thunderhead, 250);
            Assert.IsTrue(Mantas().All(manta => manta != null), "the mantas came");
            for (var second = 0; second < 310; second += 10)
                E.Tick(harness, thunderhead, 10_000);
            harness.Manager.EvaluateDeadlines(harness.Client);
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(MissionState.Failed, harness.Client.Player.Missions[Rotten.MissionId].State, "failed after the mantas came");
            Assert.IsTrue(harness.Manager.TryClear(harness.Client, Rotten.MissionId), "cleared");
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Rotten.CoreTemplate), "the core goes with it");
            foreach (var manta in Mantas().Where(manta => manta != null))
                E.Die(harness, thunderhead, manta);

            E.Begin(harness, thunderhead, yrun, Rotten.MissionId);
            Talk(harness, dyro, Rotten.MissionId, Rotten.Speak);
            FullBagWaits(harness, dyro, Rotten.MissionId, 0, GearFiller);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, dyro, Rotten.MissionId, 0, Rotten.Experience, Rotten.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Rotten.MissionId), "MissionRewarded once");
        }

        /// <summary>Set 3 audit, item 6: Irial offers Core of the Problem only after Bait and Destroy, Yrun Rotten to the Core only after Core of the Problem.</summary>
        [TestMethod]
        public void TheChainWaitsForEachStep()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, ThunderheadHelpYouToHelpUsV1.MissionId, Anklets.MissionId);
            var thunderhead = EnterThunderhead(harness, ViddiaHospital);
            var irial = Npc(thunderhead, V.Irial);
            var yrun = Npc(thunderhead, V.Yrun);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, irial, Core.MissionId), "1228 not before 1227");
            ThunderheadSubstationTests.SeedCompleted(harness, Bait.MissionId);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, irial, Core.MissionId), "1228 after 1227");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, yrun, Rotten.MissionId), "1230 not before 1228");
            ThunderheadSubstationTests.SeedCompleted(harness, Core.MissionId);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, yrun, Rotten.MissionId), "1230 after 1228");
        }

        /// <summary>The Abomination alone in its pool at TaRapedia's place: hostile, on the navmesh.</summary>
        private static Creature Abomination(WildernessRuntimeTestHarness harness, MapChannel map)
        {
            Spawn(map, C.AbominationPool);
            var abomination = Alive(map).Single(creature => creature.DbId == C.Abomination);
            Assert.AreEqual(TargetCategory.Hostile, CreatureManager.Instance.LoadedCreatures[C.Abomination].TargetCategory, "hostile");
            Assert.IsTrue(map.NavMesh.IsOnMesh(abomination.Position), $"on the navmesh at {abomination.Position}");
            Assert.IsLessThan(1f, Vector2.Distance(new(abomination.Position.X, abomination.Position.Z), new((float)C.AbominationAt.X, (float)C.AbominationAt.Z)), "at its place");
            return abomination;
        }

        /// <summary>The player's Brann terminal in the facility: the client's console 24980, argument 1, closed (200), on the ground.</summary>
        private static DynamicObject Terminal(WildernessRuntimeTestHarness harness, MapChannel map)
        {
            harness.Manager.Scenes.Tick(map);
            var terminal = map.DynamicObjects.Single(obj => obj.SceneMissionId == Core.MissionId && obj.SceneActorRole == Core.TerminalRole &&
                obj.SceneOwnerCharacterId == harness.Client.Player.Id && obj.IsInWorld);
            var at = Core.TerminalAt;
            Assert.AreEqual((Core.TerminalClass, new Vector3(at.X, at.Y, at.Z), Core.UseArgument, (UseObjectState)Core.ClosedState, true),
                ((uint)terminal.EntityClassId, terminal.Position, terminal.MissionUseAction.ActionArgId, terminal.StateId, terminal.IsEnabled), "the terminal");
            AssertOnGround(map, terminal.Position, "the terminal");
            return terminal;
        }
    }
}
