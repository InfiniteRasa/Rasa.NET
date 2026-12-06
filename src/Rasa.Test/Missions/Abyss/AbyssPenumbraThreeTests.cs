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
    using N = AbyssIcarusNpcsV1;
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;
    using R = AbyssPenumbraThreeNpcsV1;
    using Agent = AbyssDoubleAgentV1;
    using Goggles = AbyssGogglesV1;
    using Viral = AbyssViralMarketingV1;
    using General = AbyssGeneralWillSeeYouV1;
    using Four = AbyssSectionFourV1;
    using Case = AbyssCaseInPointV1;

    /// <summary>
    /// Abyss set 4 played through on the harness (Abyss 2028 as the server loads it): Hayes at Tantalus Base, Earhardt in Section
    /// Four, Monlo (upstream's) at Tampeii; The Goggles That Do Nothing (Crawford's goggles to Monlo), Viral Marketing (Monlo's
    /// data to Crawford), The General Will See You Now (Perry's answer by the Double Agent flag held; a refusal is cleared),
    /// Section Four (Earhardt) and Case In Point (Agent Trent's briefcase to The Director). The client's ids are pinned in
    /// AbyssMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssPenumbraThreeTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint ModuleFiller = 122983;          // Armor Module: Regen Bonus [1] (inventory category 3, as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)

        /// <summary>The Tampeii Settlement waypoint 375 (the World DB's teleporter row).</summary>
        private static readonly Vector3 TampeiiWaypoint = new(409.04688f, 542.28125f, -114.91016f);

        /// <summary>The Section Four pads (teleporter rows 553 A by the HQ, 558 B inside).</summary>
        private static readonly Vector3 SectionFourA = new(-560.71875f, 540.0039f, -123.97266f), SectionFourB = new(-667.0547f, 544.5039f, -23.761719f);

        /// <summary>The missions before set 4 in Penumbra's chain.</summary>
        private static readonly uint[] PenumbraChain = { 1319, 1333, 1432, 1334, 1515 };

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Hayes at Tantalus Base (walked to from the waypoint), Earhardt in Section Four (from its pad B; pad A walked to from the
        /// waypoint), Monlo at Tampeii (from its waypoint); on the ground, friendly, Earhardt and Monlo with the client's packages.
        /// </summary>
        [TestMethod]
        public void ThePenumbraThreeNpcsStandInTheirPlaces()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(TantalusWaypoint) ?? TantalusWaypoint, SectionFourA, out var toPad) != null && toPad,
                "Section Four's pad A walked to from the waypoint");
            foreach (var (pool, package, at, from) in new (uint, uint?, (double X, double Y, double Z), Vector3)[]
            {
                (R.Hayes, null, R.HayesAt, TantalusWaypoint), (R.Earhardt, R.EarhardtPackage, R.EarhardtAt, SectionFourB),
                (R.Monlo, R.MonloPackage, R.MonloAt, TampeiiWaypoint)
            })
            {
                harness.MoveTo(from);
                harness.Drain();
                var npc = Npc(abyss, pool);
                Assert.IsLessThan(0.5f, Vector2.Distance(new(npc.Position.X, npc.Position.Z), new((float)at.X, (float)at.Z)), $"{pool} at its place");
                AssertOnGround(abyss, npc.Position, $"NPC {pool}");
                if (package is { } own)
                    Assert.AreEqual(own, npc.Npc.NpcPackageId, $"{pool}'s package");
                Assert.AreEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[npc.DbId].TargetCategory, $"{pool} friendly");
                Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(from) ?? from, npc.Position, out var walked) != null && walked,
                    $"{pool} walked to from {from}");
            }
        }

        /// <summary>
        /// The Goggles That Do Nothing: after Section Three, Crawford's (not before), with the three components. Accepted, the
        /// goggles come at once; Monlo hears 1, takes them, done; a full bag waits, a failed save pays nothing; Monlo pays the
        /// component chosen, once. Viral Marketing is offered next (Monlo's): the data at the accept, Crawford hears it, takes it,
        /// pays the piece chosen. Then Crawford offers Section Four, Hayes The General Will See You Now and Perry Double Agent.
        /// </summary>
        [TestMethod]
        public void TheGogglesGoToMonloAndHisDataToCrawford()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, T.Crawford), Goggles.MissionId), "not before Section Three");
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain);
            abyss = EnterAbyss(harness, TantalusWaypoint);
            var crawford = Npc(abyss, T.Crawford);
            SetLevel(harness, (byte)(Goggles.MinimumLevel - 1));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, crawford, Goggles.MissionId), "not below level 43");
            SetLevel(harness, (byte)Goggles.Level);
            var offer = WildernessRanjaGorgeTests.Offer(harness, crawford, Goggles.MissionId);
            CollectionAssert.AreEquivalent(new[] { Goggles.RegenHealth, Goggles.RegenArmor, Goggles.PowerBonus },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, crawford, Goggles.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Goggles.GogglesTemplate), "the goggles at the accept");

            harness.MoveTo(TampeiiWaypoint);
            harness.Drain();
            var monlo = Npc(abyss, R.Monlo);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, monlo, Viral.MissionId), "Viral Marketing not before the goggles");
            Talk(harness, monlo, Goggles.MissionId, Goggles.Locate);
            Assert.IsTrue(harness.Client.Player.Missions[Goggles.MissionId].Completeable, "done");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Goggles.GogglesTemplate), "Monlo takes the goggles");
            FullBagWaits(harness, monlo, Goggles.MissionId, 2, ModuleFiller);
            FailedTurnInPaysNothing(harness, monlo, Goggles.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, monlo, Goggles.MissionId, 2, Goggles.Experience, Goggles.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Goggles.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the component chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, T.Crawford), Goggles.MissionId), "done once");

            var viral = WildernessRanjaGorgeTests.Offer(harness, monlo, Viral.MissionId);
            CollectionAssert.AreEquivalent(new[] { Viral.MechGloves, Viral.BioGloves, Viral.GravitonHelmet, Viral.StealthGloves },
                viral.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, monlo, Viral.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Viral.DataTemplate), "the data at the accept");
            Assert.IsEmpty(Topics(harness, monlo, Viral.MissionId), "Monlo hears nothing of it");

            harness.MoveTo(TantalusWaypoint);
            harness.Drain();
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, R.Hayes), General.MissionId), "Hayes not before Viral Marketing");
            Talk(harness, crawford, Viral.MissionId, Viral.Deliver);
            Assert.IsTrue(harness.Client.Player.Missions[Viral.MissionId].Completeable, "done");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Viral.DataTemplate), "Crawford takes the data");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, Npc(abyss, R.Monlo).EntityId, Viral.MissionId, 1), "not Monlo's to take");
            FullBagWaits(harness, crawford, Viral.MissionId, 1, GearFiller);
            FailedTurnInPaysNothing(harness, crawford, Viral.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, crawford, Viral.MissionId, 1, Viral.Experience, Viral.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, viral.SelectableReward[1].ItemTemplateId), "the piece chosen");

            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, crawford, Four.MissionId), "Section Four next");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, Npc(abyss, R.Hayes), General.MissionId), "Hayes' mission next");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, Npc(abyss, T.Perry), Agent.MissionId), "Double Agent, Viral Marketing done");
        }

        /// <summary>
        /// The goggles' mission abandoned: the goggles go; taken again, they come again.
        /// </summary>
        [TestMethod]
        public void TheGogglesGoAtAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            SetLevel(harness, (byte)Goggles.Level);
            var crawford = Npc(abyss, T.Crawford);
            Accept(harness, crawford, Goggles.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Goggles.MissionId));
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Goggles.GogglesTemplate), "gone at the abandon");
            Accept(harness, crawford, Goggles.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Goggles.GogglesTemplate), "again at the accept");
        }

        /// <summary>
        /// The General Will See You Now after a truthful Double Agent (flag 342): Hayes', with the four stacks; Perry offers only
        /// the answer in variant 342 (not 1, not 343); done; a full bag waits, a failed save pays nothing; Perry pays the stack
        /// chosen, once.
        /// </summary>
        [TestMethod]
        public void PerryAnswersTheTruthfulAgent()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain.Concat(new uint[] { Goggles.MissionId, Viral.MissionId }).ToArray());
            FC.SeedFlag(harness, Agent.ToldTruthFlag, Agent.Chosen);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var hayes = Npc(abyss, R.Hayes);
            var offer = WildernessRanjaGorgeTests.Offer(harness, hayes, General.MissionId);
            CollectionAssert.AreEquivalent(new[] { General.EmpBomb, General.StandardMedPack, General.CryogenicGrenade, General.IncendiaryGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, hayes, General.MissionId);
            var perry = Npc(abyss, T.Perry);
            harness.MoveTo(perry.Position);
            harness.Drain();
            foreach (var flag in new[] { General.Variant, Agent.HeldBackFlag })
            {
                Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, perry.EntityId, General.MissionId, General.Report, flag),
                    $"variant {flag} is not offered");
                harness.Drain();
            }
            FC.Say(harness, perry, General.MissionId, General.Report, Agent.ToldTruthFlag);
            Assert.IsTrue(harness.Client.Player.Missions[General.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, hayes.EntityId, General.MissionId, 1), "not Hayes' to take");

            FullBagWaits(harness, perry, General.MissionId, 0, ConsumableFiller);
            FailedTurnInPaysNothing(harness, perry, General.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, perry, General.MissionId, 0, General.Experience, General.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == General.MissionId), "MissionRewarded once");
            var stacks = new Dictionary<uint, uint>
            {
                [General.EmpBomb] = General.EmpBombs, [General.StandardMedPack] = General.StandardMedPacks,
                [General.CryogenicGrenade] = General.CryogenicGrenades, [General.IncendiaryGrenade] = General.IncendiaryGrenades
            };
            var chosen = offer.SelectableReward[0].ItemTemplateId;
            Assert.AreEqual(stacks[chosen], WildernessRanjaGorgeTests.Held(harness, chosen), "the whole stack chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, hayes, General.MissionId), "done once");
        }

        /// <summary>
        /// The General Will See You Now after a refused Double Agent (flags 373 and 1341001): Perry offers no Double Agent before
        /// it; he answers in variant 1 (not 342 or 343), the server flag 1341001 is cleared, and Perry offers Double Agent again.
        /// </summary>
        [TestMethod]
        public void PerryForgivesTheRefusal()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain.Concat(new uint[] { Goggles.MissionId, Viral.MissionId }).ToArray());
            FC.SeedFlag(harness, Agent.RefusedFlag, Agent.Chosen);
            FC.SeedFlag(harness, Agent.RefusedServerFlag, Agent.Chosen);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var perry = Npc(abyss, T.Perry);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, perry, Agent.MissionId), "no Double Agent after the refusal");
            Accept(harness, Npc(abyss, R.Hayes), General.MissionId);
            harness.MoveTo(perry.Position);
            harness.Drain();
            foreach (var flag in new[] { Agent.ToldTruthFlag, Agent.HeldBackFlag })
            {
                Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, perry.EntityId, General.MissionId, General.Report, flag),
                    $"variant {flag} is not offered");
                harness.Drain();
            }
            FC.Say(harness, perry, General.MissionId, General.Report, General.Variant);
            Assert.IsTrue(harness.Client.Player.Missions[General.MissionId].Completeable, "done");
            Assert.AreEqual(0U, FC.Flag(harness, Agent.RefusedServerFlag), "1341001 cleared");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, perry, General.MissionId, 1, General.Experience, General.Credits);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, perry, Agent.MissionId), "Perry offers Double Agent again");
        }

        /// <summary>
        /// Section Four: after Viral Marketing, Crawford's (not Earhardt's), with the four stacks. Earhardt in Section Four hears 1:
        /// done; a full bag waits, a failed save pays nothing; Earhardt pays the stack chosen, once.
        /// </summary>
        [TestMethod]
        public void SectionFourEndsAtEarhardt()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain.Concat(new uint[] { Goggles.MissionId, Viral.MissionId }).ToArray());
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var crawford = Npc(abyss, T.Crawford);
            var offer = WildernessRanjaGorgeTests.Offer(harness, crawford, Four.MissionId);
            CollectionAssert.AreEquivalent(new[] { Four.FragGrenade, Four.CryogenicGrenade, Four.EmpBomb, Four.StandardMedPack },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, crawford, Four.MissionId);
            harness.MoveTo(SectionFourB);
            harness.Drain();
            var earhardt = Npc(abyss, R.Earhardt);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, earhardt, Four.MissionId), "not Earhardt's to give");
            Talk(harness, earhardt, Four.MissionId, Four.ReportToEarhardt);
            Assert.IsTrue(harness.Client.Player.Missions[Four.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, crawford.EntityId, Four.MissionId, 1), "not Crawford's to take");

            FullBagWaits(harness, earhardt, Four.MissionId, 3, ConsumableFiller);
            FailedTurnInPaysNothing(harness, earhardt, Four.MissionId, 3);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, earhardt, Four.MissionId, 3, Four.Experience, Four.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Four.MissionId), "MissionRewarded once");
            var stacks = new Dictionary<uint, uint>
            {
                [Four.FragGrenade] = Four.FragGrenades, [Four.CryogenicGrenade] = Four.CryogenicGrenades,
                [Four.EmpBomb] = Four.EmpBombs, [Four.StandardMedPack] = Four.StandardMedPacks
            };
            var chosen = offer.SelectableReward[3].ItemTemplateId;
            Assert.AreEqual(stacks[chosen], WildernessRanjaGorgeTests.Held(harness, chosen), "the whole stack chosen");
        }

        /// <summary>
        /// Case In Point: Walters', no requirement, with the four items. Accepted, the player's own Trent lies on the Cauldron's rim
        /// (the client's corpse class, usable name 308, closed); The Director hears nothing of it. The search issues the briefcase
        /// and completes 1; a second search gives nothing. Abandoned, the briefcase goes and Trent is whole again; taken again and
        /// searched, The Director takes the briefcase and pays the item chosen, once.
        /// </summary>
        [TestMethod]
        public void CaseInPointTakesTrentsBriefcaseToTheDirector()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var walters = Npc(abyss, N.Walters);
            var offer = WildernessRanjaGorgeTests.Offer(harness, walters, Case.MissionId);
            CollectionAssert.AreEquivalent(new[] { Case.HealingDisc, Case.IncendiaryStaff, Case.IncendiaryShotgun, Case.IncendiaryBlade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, walters, Case.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();

            var trent = Trent(harness, abyss);
            Search(harness, abyss, trent);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Case.BriefcaseTemplate), "the briefcase");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Case.MissionId, Case.Recover), "1 done");
            Assert.IsTrue(harness.Client.Player.Missions[Case.MissionId].Completeable, "done");
            Assert.AreEqual(((UseObjectState)Case.OpenedState, false), (trent.StateId, trent.IsEnabled), "searched once");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Case.MissionId));
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Case.BriefcaseTemplate), "the briefcase goes at the abandon");
            Accept(harness, walters, Case.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            trent = Trent(harness, abyss);
            Assert.IsTrue(trent.IsEnabled, "Trent whole again");
            Search(harness, abyss, trent);
            Assert.IsTrue(harness.Client.Player.Missions[Case.MissionId].Completeable, "done again");

            harness.MoveTo(TantalusWaypoint);
            harness.Drain();
            var director = Npc(abyss, P.Director);
            Assert.IsEmpty(Topics(harness, director, Case.MissionId), "The Director hears no objective");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, walters.EntityId, Case.MissionId, 1), "not Walters' to take");
            FullBagWaits(harness, director, Case.MissionId, 1, GearFiller);
            FailedTurnInPaysNothing(harness, director, Case.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, director, Case.MissionId, 1, Case.Experience, Case.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Case.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the item chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Case.BriefcaseTemplate), "The Director takes the briefcase");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, walters, Case.MissionId), "done once");
        }

        /// <summary>The character's level, saved and in play (as CrucibleHybridArcTests.SetLevel).</summary>
        private static void SetLevel(WildernessRuntimeTestHarness harness, byte level)
        {
            using (var unit = harness.CreateChar())
                unit.Characters.UpdateCharacterProgression(harness.Client.Player.Id, harness.Client.Player.Experience, level);
            harness.Client.Player.Level = level;
            harness.Drain();
        }

        /// <summary>The player's own Trent: the client's corpse class and usable name, at his place, on the ground.</summary>
        private static DynamicObject Trent(WildernessRuntimeTestHarness harness, MapChannel abyss)
        {
            harness.Manager.Scenes.Tick(abyss);
            var trent = abyss.DynamicObjects.Single(obj => obj.SceneMissionId == Case.MissionId && obj.SceneActorRole == Case.TrentRole && obj.IsInWorld);
            Assert.AreEqual((24995U, 308U, new Vector3(Case.TrentAt.X, Case.TrentAt.Y, Case.TrentAt.Z), 1U),
                ((uint)trent.EntityClassId, trent.NameOverrideId, trent.Position, trent.MissionUseAction.ActionArgId), "Trent");
            Assert.AreEqual(harness.Client.Player.Id, trent.SceneOwnerCharacterId, "the player's own");
            AssertOnGround(abyss, trent.Position, "Trent");
            return trent;
        }

        /// <summary>A search of Trent by a player beside him, with its recovery and a tick.</summary>
        private static void Search(WildernessRuntimeTestHarness harness, MapChannel abyss, DynamicObject trent)
        {
            harness.MoveTo(trent.Position + new Vector3(0, 0, 1));
            harness.Drain();
            Use(harness, abyss, trent, Case.UseArgument, recovers: true);
            Tick(harness, abyss, 250);
            harness.Drain();
        }
    }
}
