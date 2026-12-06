using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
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
    using static MarshesEscortsTests;
    using static PlateauCampResistanceTests;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using FC = AshenFormalComplaintsTests;
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;
    using Human = AbyssHumanFactorV1;
    using Two = AbyssSectionTwoV1;
    using Enemy = AbyssEnemyOfTheStateV1;
    using Questioning = AbyssQuestioningAuthorityV1;
    using Agent = AbyssDoubleAgentV1;
    using Three = AbyssSectionThreeV1;

    /// <summary>
    /// Abyss set 3 played through on the harness (Abyss 2028 as the server loads it): Perry in Tantalus High Command, Crawford in
    /// Section Three; Enemy Of The State (Cottman's blackmail, Perry optional, Pearce's turn-in), Questioning Authority offered
    /// by the blackmail (tell him and finish, or keep it classified and fail, then never again), Double Agent (offered with The
    /// Human Factor in the log, its accept fails it; each of Perry's three answers sets its flags; the refusal fails the
    /// mission and closes it), Section Three (The Director, then Crawford). The client's ids are pinned in AbyssMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssPenumbraTwoTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)

        /// <summary>Charon's Crossing's waypoint 276 (the World DB's teleporter row).</summary>
        private static readonly Vector3 CharonWaypoint = new(-7.50297f, 534.2578f, -166.7337f);

        /// <summary>The Section Three pads (teleporter rows 552 A by the HQ, 557 B inside).</summary>
        private static readonly Vector3 SectionThreeA = new(-562.66016f, 540.0039f, -178.80469f), SectionThreeB = new(-644.3906f, 536.5039f, -201.55078f);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Perry in Tantalus High Command (walked to from the Tantalus waypoint), Crawford in Section Three (from its pad B; pad A
        /// walked to from the waypoint), Cottman at Charon's Crossing (from its waypoint); on the ground, friendly, with the
        /// client's packages.
        /// </summary>
        [TestMethod]
        public void ThePenumbraTwoNpcsStandInTheirPlaces()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(TantalusWaypoint) ?? TantalusWaypoint, SectionThreeA, out var toPad) != null && toPad,
                "Section Three's pad A walked to from the waypoint");
            foreach (var (pool, package, at, from) in new (uint, uint, (double X, double Y, double Z), Vector3)[]
            {
                (T.Perry, T.PerryPackage, T.PerryAt, TantalusWaypoint), (T.Crawford, T.CrawfordPackage, T.CrawfordAt, SectionThreeB),
                (T.Cottman, T.CottmanPackage, AbyssFixAV1.CottmanAt, CharonWaypoint)
            })
            {
                harness.MoveTo(from);
                harness.Drain();
                var npc = Npc(abyss, pool);
                Assert.IsLessThan(0.5f, Vector2.Distance(new(npc.Position.X, npc.Position.Z), new((float)at.X, (float)at.Z)), $"{pool} at its place");
                AssertOnGround(abyss, npc.Position, $"NPC {pool}");
                Assert.AreEqual(package, npc.Npc.NpcPackageId, $"{pool}'s package");
                Assert.AreEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[npc.DbId].TargetCategory, $"{pool} friendly");
                Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(from) ?? from, npc.Position, out var walked) != null && walked,
                    $"{pool} walked to from {from}");
            }
        }

        /// <summary>
        /// Enemy Of The State: after Section Two, Pearce's, with the four armour pieces; Cottman does not offer Questioning
        /// Authority yet. Accepted, 1 is open, 2 and 3 hidden. Cottman hears 1: the server flag 1334001 is set, 2 and 3 open, and
        /// Cottman now offers 1335. Perry (High Command) hears the optional 3; a reload keeps 2 open; Pearce hears 2: done. Not
        /// Cottman's to take; a full bag waits, a failed save pays nothing; Pearce pays the piece chosen, once; Section Three is
        /// offered next.
        /// </summary>
        [TestMethod]
        public void EnemyOfTheStateBlackmailsCottman()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var pearce = Npc(abyss, P.Pearce);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, pearce, Enemy.MissionId), "not before Section Two");
            AbyssIcarusTests.SeedCompleted(harness, 1319, Human.MissionId, Two.MissionId);
            abyss = EnterAbyss(harness, TantalusWaypoint);
            pearce = Npc(abyss, P.Pearce);
            var offer = WildernessRanjaGorgeTests.Offer(harness, pearce, Enemy.MissionId);
            CollectionAssert.AreEquivalent(new[] { Enemy.StealthHelmet, Enemy.MechHelmet, Enemy.GravitonLegs, Enemy.BioLegs },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, pearce, Three.MissionId), "Section Three not before 1334");
            Accept(harness, pearce, Enemy.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Enemy.MissionId, Enemy.Blackmail), Objective(harness, Enemy.MissionId, Enemy.ReturnToPearce),
                 Objective(harness, Enemy.MissionId, Enemy.ReportToPerry)), "1 open, 2 and 3 hidden");
            Assert.IsEmpty(Topics(harness, pearce, Enemy.MissionId), "Pearce hears nothing before the blackmail");

            harness.MoveTo(CharonWaypoint);
            harness.Drain();
            var cottman = Npc(abyss, T.Cottman);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, cottman, Questioning.MissionId), "1335 not before the blackmail");
            Talk(harness, cottman, Enemy.MissionId, Enemy.Blackmail);
            Assert.AreEqual(1U, FC.Flag(harness, Enemy.BlackmailedFlag), "flag 1334001: blackmailed");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Enemy.MissionId, Enemy.ReturnToPearce), Objective(harness, Enemy.MissionId, Enemy.ReportToPerry)), "2 and 3 open");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, cottman, Questioning.MissionId), "Cottman offers 1335 now");

            harness.MoveTo(TantalusWaypoint);
            harness.Drain();
            Talk(harness, Npc(abyss, T.Perry), Enemy.MissionId, Enemy.ReportToPerry);
            Assert.IsFalse(harness.Client.Player.Missions[Enemy.MissionId].Completeable, "3 is optional: not done yet");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Enemy.MissionId, Enemy.ReturnToPearce), "kept at a reload");
            Talk(harness, pearce, Enemy.MissionId, Enemy.ReturnToPearce);
            Assert.IsTrue(harness.Client.Player.Missions[Enemy.MissionId].Completeable, "done");

            harness.MoveTo(CharonWaypoint);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, cottman.EntityId, Enemy.MissionId, 1), "not Cottman's to take");
            FullBagWaits(harness, pearce, Enemy.MissionId, 2, GearFiller);
            FailedTurnInPaysNothing(harness, pearce, Enemy.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, pearce, Enemy.MissionId, 2, Enemy.Experience, Enemy.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Enemy.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the piece chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, pearce, Enemy.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, pearce, Three.MissionId), "Section Three next");
        }

        /// <summary>
        /// Questioning Authority, offered by the blackmail flag (Cottman's, no items to choose). Choice 1 (tell him): done, Cottman
        /// pays XP and credits once. Choice 2 is QuestioningAuthorityFailsWhenItIsClassified.
        /// </summary>
        [TestMethod]
        public void QuestioningAuthorityEndsByCottmansChoice()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            FC.SeedFlag(harness, Enemy.BlackmailedFlag, Enemy.Set);
            var abyss = EnterAbyss(harness, CharonWaypoint);
            var cottman = Npc(abyss, T.Cottman);
            var offer = WildernessRanjaGorgeTests.Offer(harness, cottman, Questioning.MissionId);
            Assert.IsEmpty(offer.SelectableReward, "no items");
            Accept(harness, cottman, Questioning.MissionId);
            FC.Choose(harness, cottman, Questioning.MissionId, Questioning.Decide, Questioning.TellHim);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Questioning.MissionId, Questioning.Decide), "choice 1: told him");
            Assert.IsTrue(harness.Client.Player.Missions[Questioning.MissionId].Completeable, "done");
            Assert.AreEqual(0U, FC.Flag(harness, Questioning.TurnedDownFlag), "not turned down");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, cottman, Questioning.MissionId, null, Questioning.Experience, Questioning.Credits);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, cottman, Questioning.MissionId), "done once");
        }

        /// <summary>Questioning Authority's choice 2 (classified) fails it and closes it for good.</summary>
        [TestMethod]
        public void QuestioningAuthorityFailsWhenItIsClassified()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            FC.SeedFlag(harness, Enemy.BlackmailedFlag, Enemy.Set);
            var abyss = EnterAbyss(harness, CharonWaypoint);
            var cottman = Npc(abyss, T.Cottman);
            Accept(harness, cottman, Questioning.MissionId);
            FC.Choose(harness, cottman, Questioning.MissionId, Questioning.Decide, Questioning.Classified);
            Assert.AreEqual(MissionState.Failed, harness.Client.Player.Missions[Questioning.MissionId].State, "classified: it fails");
            Assert.AreEqual(1U, FC.Flag(harness, Questioning.TurnedDownFlag), "flag 1335001: turned down");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, cottman, Questioning.MissionId), "not offered again");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            abyss = EnterAbyss(harness, CharonWaypoint);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, T.Cottman), Questioning.MissionId), "nor after a reload");
        }

        /// <summary>
        /// Double Agent: Perry offers it only while The Human Factor is in the log (with the four weapons). Its accept fails the
        /// open 1333 (the software goes). Choice 2 (the keylogger): flag 342 set, 343 and 373 0; 6 opens and Perry hears it in
        /// variant 342; done; a full bag waits, a failed save pays nothing; Perry pays the weapon chosen, once.
        /// </summary>
        [TestMethod]
        public void DoubleAgentFailsTheHumanFactorAndRewardsTheTruth()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, 1319);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var perry = Npc(abyss, T.Perry);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, perry, Agent.MissionId), "not without The Human Factor in the log");
            Accept(harness, Npc(abyss, P.Alexander), Human.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the software");
            var offer = WildernessRanjaGorgeTests.Offer(harness, perry, Agent.MissionId);
            CollectionAssert.AreEquivalent(new[] { Agent.CryogenicShotgun, Agent.GrenadeLauncher, Agent.IncendiaryNetGun, Agent.CryogenicLeechGun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());

            Accept(harness, perry, Agent.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Tick(harness, abyss, 250);
            Assert.AreEqual(MissionState.Failed, harness.Client.Player.Missions[Human.MissionId].State, "The Human Factor fails at the accept");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the software goes");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Agent.MissionId, Agent.Answer), Objective(harness, Agent.MissionId, Agent.Report),
                 Objective(harness, Agent.MissionId, Agent.Refused)), "2 open, 6 and 7 hidden");

            FC.Choose(harness, perry, Agent.MissionId, Agent.Answer, Agent.TellTruth);
            Assert.AreEqual((1U, 0U, 0U), (FC.Flag(harness, Agent.ToldTruthFlag), FC.Flag(harness, Agent.HeldBackFlag), FC.Flag(harness, Agent.RefusedFlag)),
                "choice 2: flag 342");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Agent.MissionId, Agent.Report), Objective(harness, Agent.MissionId, Agent.Refused)), "6 open, 7 hidden");
            harness.MoveTo(perry.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, perry.EntityId, Agent.MissionId, Agent.Report, Agent.HeldBackFlag),
                "the report of the other answer (variant 343) is not offered");
            harness.Drain();
            FC.Say(harness, perry, Agent.MissionId, Agent.Report, Agent.ToldTruthFlag);
            Assert.IsTrue(harness.Client.Player.Missions[Agent.MissionId].Completeable, "done");

            FullBagWaits(harness, perry, Agent.MissionId, 1, GearFiller);
            FailedTurnInPaysNothing(harness, perry, Agent.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, perry, Agent.MissionId, 1, Agent.Experience, Agent.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Agent.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the weapon chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, perry, Agent.MissionId), "done once");
        }

        /// <summary>
        /// Double Agent's choice 1 (Information Technology): flag 343, report in variant 343, done; abandoned, it is not offered
        /// while the failed 1333 is all the log had, and is after 1333 is taken again. Choice 3 (sworn to secrecy): flags 373
        /// and 1341001, 7 opens, Perry's answer fails the mission, and Perry does not offer it again (nor after a reload).
        /// </summary>
        [TestMethod]
        public void DoubleAgentsOtherAnswers()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, 1319);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var perry = Npc(abyss, T.Perry);
            Accept(harness, Npc(abyss, P.Alexander), Human.MissionId);
            Accept(harness, perry, Agent.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            FC.Choose(harness, perry, Agent.MissionId, Agent.Answer, Agent.HoldBack);
            Assert.AreEqual((0U, 1U, 0U), (FC.Flag(harness, Agent.ToldTruthFlag), FC.Flag(harness, Agent.HeldBackFlag), FC.Flag(harness, Agent.RefusedFlag)),
                "choice 1: flag 343");
            FC.Say(harness, perry, Agent.MissionId, Agent.Report, Agent.HeldBackFlag);
            Assert.IsTrue(harness.Client.Player.Missions[Agent.MissionId].Completeable, "choice 1: done");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Agent.MissionId));
            harness.Drain();
            Assert.AreEqual(1U, FC.Flag(harness, Agent.HeldBackFlag), "the flag stays at an abandon");

            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, perry, Agent.MissionId), "a failed 1333 is not in the log: not offered");
            Accept(harness, Npc(abyss, P.Alexander), Human.MissionId);
            Accept(harness, perry, Agent.MissionId);
            FC.Choose(harness, perry, Agent.MissionId, Agent.Answer, Agent.SwornToSecrecy);
            Assert.AreEqual((0U, 0U, 1U, 1U), (FC.Flag(harness, Agent.ToldTruthFlag), FC.Flag(harness, Agent.HeldBackFlag),
                FC.Flag(harness, Agent.RefusedFlag), FC.Flag(harness, Agent.RefusedServerFlag)), "choice 3: flag 373 and 1341001");
            Assert.AreEqual((MissionObjectiveState.Inactive, MissionObjectiveState.Incomplete),
                (Objective(harness, Agent.MissionId, Agent.Report), Objective(harness, Agent.MissionId, Agent.Refused)), "7 open, 6 hidden");
            Talk(harness, perry, Agent.MissionId, Agent.Refused);
            Assert.AreEqual(MissionState.Failed, harness.Client.Player.Missions[Agent.MissionId].State, "refused: it fails");
            Assert.AreEqual(0, harness.Drain().OfType<MissionRewardedPacket>().Count(), "no reward");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, perry, Agent.MissionId), "not offered again");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            abyss = EnterAbyss(harness, TantalusWaypoint);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, T.Perry), Agent.MissionId), "nor after a reload");
        }

        /// <summary>
        /// Section Three: after 1334, Pearce's (not Crawford's), with the four stacks. Crawford hears nothing before The Director;
        /// The Director hears 1 (it opens 2); Crawford hears 2 in Section Three; a full bag waits, a failed save pays nothing;
        /// Crawford pays the stack chosen, once.
        /// </summary>
        [TestMethod]
        public void SectionThreeGoesThroughTheDirectorToCrawford()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, 1319, Human.MissionId, Two.MissionId, Enemy.MissionId);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var pearce = Npc(abyss, P.Pearce);
            var director = Npc(abyss, P.Director);
            var crawford = Npc(abyss, T.Crawford);
            var offer = WildernessRanjaGorgeTests.Offer(harness, pearce, Three.MissionId);
            CollectionAssert.AreEquivalent(new[] { Three.ResTraumaKit, Three.BasicMedPack, Three.ConcussionGrenade, Three.FragGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, crawford, Three.MissionId), "not Crawford's to give");
            Accept(harness, pearce, Three.MissionId);
            Assert.IsEmpty(Topics(harness, crawford, Three.MissionId), "Crawford hears nothing before The Director");
            Talk(harness, director, Three.MissionId, Three.SpeakToDirector);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Three.MissionId, Three.ReportToCrawford), "2 open");
            Talk(harness, crawford, Three.MissionId, Three.ReportToCrawford);
            Assert.IsTrue(harness.Client.Player.Missions[Three.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, pearce.EntityId, Three.MissionId, 1), "not Pearce's to take");

            FullBagWaits(harness, crawford, Three.MissionId, 0, ConsumableFiller);
            FailedTurnInPaysNothing(harness, crawford, Three.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, crawford, Three.MissionId, 0, Three.Experience, Three.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Three.MissionId), "MissionRewarded once");
            var stacks = new Dictionary<uint, uint>
            {
                [Three.ResTraumaKit] = Three.ResTraumaKits, [Three.BasicMedPack] = Three.BasicMedPacks,
                [Three.ConcussionGrenade] = Three.ConcussionGrenades, [Three.FragGrenade] = Three.FragGrenades
            };
            var chosen = offer.SelectableReward[0].ItemTemplateId;
            Assert.AreEqual(stacks[chosen], WildernessRanjaGorgeTests.Held(harness, chosen), "the whole stack chosen");
        }
    }
}
