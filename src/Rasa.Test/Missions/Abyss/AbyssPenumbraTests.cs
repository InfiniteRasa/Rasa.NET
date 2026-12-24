using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Missions.Content.Marshes;
using Rasa.Packets;
using Rasa.Packets.MapChannel.Client;
using Rasa.Packets.MapChannel.Server;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Structures;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static MarshesEscortsTests;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using I = AbyssIcarusNpcsV1;
    using P = AbyssPenumbraNpcsV1;
    using Robocrusty = AbyssRobocrustyV1;
    using Belly = AbyssBellyOfTheBeastV1;
    using Human = AbyssHumanFactorV1;
    using Two = AbyssSectionTwoV1;

    /// <summary>
    /// Abyss set 2 played through on the harness (Abyss 2028 as the server loads it): each mission offered only by its giver with
    /// its four rewards, the chain's order (1319 → 1333 → 1432), Robo's escort (he sets out at Heard's talk, follows, dies or is
    /// abandoned, is taken away at The Director), the four keylogged computers, a reload, a full bag and a failed save, the
    /// reward once. The client's ids are pinned in AbyssMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssPenumbraTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)

        /// <summary>Charon's Crossing's waypoint 276 (the World DB's teleporter row).</summary>
        private static readonly Vector3 CharonWaypoint = new(-7.50297f, 534.2578f, -166.7337f);

        /// <summary>The Penumbra section pads (teleporter rows 551/560 Section One, 554/559 Section Two; pad A by the HQ, B inside).</summary>
        private static readonly Vector3 SectionOneA = new(-508.21094f, 540.0039f, -180.64453f), SectionOneB = new(-579.6133f, 536.5039f, -235.9414f);
        private static readonly Vector3 SectionTwoA = new(-508.3086f, 540.0039f, -124.75781f), SectionTwoB = new(-575.6836f, 537.5039f, -64.0f);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// The Director in Penumbra HQ (walked to from the Tantalus waypoint), Alexander in Section One and Pearce in Section Two
        /// (each walked to from his section's pad B; pad A walked to from the waypoint); on the ground, friendly.
        /// </summary>
        [TestMethod]
        public void ThePenumbraNpcsStandInTheirRooms()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            foreach (var pad in new[] { SectionOneA, SectionTwoA })
                Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(TantalusWaypoint) ?? TantalusWaypoint, pad, out var toPad) != null && toPad,
                    $"pad {pad} walked to from the waypoint");
            foreach (var (pool, at, from) in new (uint, (double X, double Y, double Z), Vector3)[]
            {
                (P.Director, P.DirectorAt, TantalusWaypoint), (P.Alexander, P.AlexanderAt, SectionOneB), (P.Pearce, P.PearceAt, SectionTwoB)
            })
            {
                var npc = Npc(abyss, pool);
                Assert.IsLessThan(0.5f, Vector2.Distance(new(npc.Position.X, npc.Position.Z), new((float)at.X, (float)at.Z)), $"{pool} at its place");
                AssertOnGround(abyss, npc.Position, $"NPC {pool}");
                Assert.AreEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[npc.DbId].TargetCategory, $"{pool} friendly");
                Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(from) ?? from, npc.Position, out var walked) != null && walked,
                    $"{pool} walked to from {from}");
            }
        }

        /// <summary>
        /// Robocrusty: Heard's (not Stanzler's), with the four weapons. Accepted, 2 is open and 1 hidden; no Robo yet. Heard hears
        /// 2: 1 opens and the player's own Robo (810008, friendly, 4000 hit points) comes up beside Heard and follows; a reload
        /// keeps him following; he keeps up on a walk to the Icarus waypoint. The Director hears 1: it is done once and Robo is
        /// taken away. Not Heard's to take; a full bag waits, a failed save pays nothing; The Director pays the weapon chosen, once.
        /// </summary>
        [TestMethod]
        public void RobocrustyFollowsThePlayerToTheDirector()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var heard = Npc(abyss, I.Heard);
            var offer = WildernessRanjaGorgeTests.Offer(harness, heard, Robocrusty.MissionId);
            CollectionAssert.AreEquivalent(new[] { Robocrusty.ElectricNetGun, Robocrusty.LaserPistol, Robocrusty.EndothermicPolarityGun, Robocrusty.Chaingun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, Npc(abyss, I.Stanzler), Robocrusty.MissionId), "not Stanzler's to give");
            Begin(harness, abyss, heard);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Robocrusty.MissionId, Robocrusty.Ready), Objective(harness, Robocrusty.MissionId, Robocrusty.Escort)), "2 first, 1 hidden");
            var role = MarshesEscortScene.Role(1, 1);
            Assert.IsNull(SceneCreature(harness, abyss, Robocrusty.MissionId, role), "no Robo before Heard's talk");
            Assert.IsEmpty(Topics(harness, Npc(abyss, P.Director), Robocrusty.MissionId), "The Director hears nothing before Heard's talk");

            Talk(harness, heard, Robocrusty.MissionId, Robocrusty.Ready);
            Tick(harness, abyss, 250);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Robocrusty.MissionId, Robocrusty.Escort), "1 open");
            var robo = Follower(harness, abyss, Robocrusty.MissionId, role);
            Assert.AreEqual((P.Robo, P.RoboName), (robo.DbId, robo.NameId), "Robo");
            Assert.AreNotEqual(TargetCategory.Hostile, robo.TargetCategory, "Robo is no enemy");
            Assert.AreEqual(4000, (int)robo.Attributes[Attributes.Health].NormalMax, "the escort's hit points");
            // Fix A: south of the west walk lane, 10.3 m from Heard (the navmesh has no floor nearer to him off the lane).
            Assert.IsLessThan(11f, Vector3.Distance(robo.Position, heard.Position), "near Heard");
            AssertOnGround(abyss, robo.Position, "Robo");

            ReloadAndRecover(harness, abyss);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Robocrusty.MissionId, Robocrusty.Escort), "kept at a reload");
            robo = Follower(harness, abyss, Robocrusty.MissionId, role);
            var log = new List<PythonPacket>();
            WalkTo(harness, abyss, abyss.NavMesh.Nearest(IcarusWaypoint) ?? IcarusWaypoint, log, followers: new[] { robo });

            harness.MoveTo(TantalusWaypoint);
            harness.Drain();
            var director = Npc(abyss, P.Director);
            Assert.AreEqual(P.DirectorPackage, director.Npc.NpcPackageId, "The Director's package");
            Talk(harness, director, Robocrusty.MissionId, Robocrusty.Escort);
            Assert.IsTrue(harness.Client.Player.Missions[Robocrusty.MissionId].Completeable, "done");
            Tick(harness, abyss, 250);
            Assert.IsNull(SceneCreature(harness, abyss, Robocrusty.MissionId, role), "Robo taken away");

            harness.MoveTo(heard.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, heard.EntityId, Robocrusty.MissionId, 1), "not Heard's to take");
            FullBagWaits(harness, director, Robocrusty.MissionId, 1, GearFiller);
            FailedTurnInPaysNothing(harness, director, Robocrusty.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, director, Robocrusty.MissionId, 1, Robocrusty.Experience, Robocrusty.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Robocrusty.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the weapon chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, heard, Robocrusty.MissionId), "done once");
        }

        /// <summary>Robo killed on the way fails 1 and the mission; cleared, Heard offers it again; abandoned while he follows, he is gone.</summary>
        [TestMethod]
        public void RobocrustyFailsWithRoboDeadAndCanBeAbandoned()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, IcarusWaypoint);
            var heard = Npc(abyss, I.Heard);
            var role = MarshesEscortScene.Role(1, 1);
            Begin(harness, abyss, heard);
            Talk(harness, heard, Robocrusty.MissionId, Robocrusty.Ready);
            Tick(harness, abyss, 250);
            Die(harness, abyss, Follower(harness, abyss, Robocrusty.MissionId, role));
            Assert.AreEqual(MissionObjectiveState.Failed, Objective(harness, Robocrusty.MissionId, Robocrusty.Escort), "Robo lost");
            Assert.AreEqual(MissionState.Failed, harness.Client.Player.Missions[Robocrusty.MissionId].State);

            Assert.IsTrue(harness.Manager.TryClear(harness.Client, Robocrusty.MissionId), "the failed mission cleared");
            Tick(harness, abyss, 250);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, heard, Robocrusty.MissionId), "offered again");
            Begin(harness, abyss, heard);
            Talk(harness, heard, Robocrusty.MissionId, Robocrusty.Ready);
            Tick(harness, abyss, 250);
            Assert.IsNotNull(Follower(harness, abyss, Robocrusty.MissionId, role), "a new Robo");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Robocrusty.MissionId), "abandoned with Robo following");
            Tick(harness, abyss, 250);
            Tick(harness, abyss, 250);
            Assert.IsNull(SceneCreature(harness, abyss, Robocrusty.MissionId, role), "Robo is gone");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, heard, Robocrusty.MissionId), "offered again");
        }

        /// <summary>
        /// The Belly Of The Beast: The Director's (no prerequisite, not Alexander's), with the four boots; The Human Factor not yet.
        /// Accepted, The Director hears nothing; Alexander hears 3 (a reload before keeps it open); a full bag waits, a failed save
        /// pays nothing; Alexander pays the boots chosen, once; then he offers The Human Factor.
        /// </summary>
        [TestMethod]
        public void TheBellyOfTheBeastSignsThePlayerOnWithAlexander()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var director = Npc(abyss, P.Director);
            var alexander = Npc(abyss, P.Alexander);
            var offer = WildernessRanjaGorgeTests.Offer(harness, director, Belly.MissionId);
            CollectionAssert.AreEquivalent(new[] { Belly.StealthBoots, Belly.GravitonBoots, Belly.BioBoots, Belly.MechBoots },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, alexander, Belly.MissionId), "not Alexander's to give");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, alexander, Human.MissionId), "The Human Factor after The Belly Of The Beast");
            Accept(harness, director, Belly.MissionId);
            Assert.IsEmpty(Topics(harness, director, Belly.MissionId), "The Director hears no objective");
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Belly.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.IsLessThan((float)Belly.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(alexander.Position.X, alexander.Position.Z)), "the marker at Alexander");

            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Belly.MissionId, Belly.Speak), "open after a reload");
            Talk(harness, alexander, Belly.MissionId, Belly.Speak);
            Assert.IsTrue(harness.Client.Player.Missions[Belly.MissionId].Completeable, "done");
            harness.MoveTo(director.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, director.EntityId, Belly.MissionId, 1), "not The Director's to take");

            FullBagWaits(harness, alexander, Belly.MissionId, 2, GearFiller);
            FailedTurnInPaysNothing(harness, alexander, Belly.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, alexander, Belly.MissionId, 2, Belly.Experience, Belly.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Belly.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the boots chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, director, Belly.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, alexander, Human.MissionId), "The Human Factor now");
        }

        /// <summary>
        /// The Human Factor: after 1319, Alexander's, with the four weapons; Section Two not yet. The accept gives the keylogging
        /// software (one). Four workstations, the player's own, of their class, each talking with its objective's client package,
        /// on the ground, walked to from the nearest waypoint, each inside its marker. Each talk completes its objective once (any
        /// order); a reload after two keeps them; a done one has nothing more to say; all four done, the mission is. A full bag
        /// waits, a failed save pays nothing; Alexander pays the weapon chosen, once, and the software is gone; then he offers
        /// Section Two.
        /// </summary>
        [TestMethod]
        public void TheHumanFactorBugsTheFourComputers()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, Belly.MissionId);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var alexander = Npc(abyss, P.Alexander);
            var offer = WildernessRanjaGorgeTests.Offer(harness, alexander, Human.MissionId);
            CollectionAssert.AreEquivalent(new[] { Human.ElectricInjectorGun, Human.ElectricPolarityGun, Human.ElectricNetGun, Human.PulseRpgLauncher },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, alexander, Two.MissionId), "Section Two after The Human Factor");
            StartScene(harness, abyss, alexander, Human.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the keylogging software");
            Assert.IsEmpty(Topics(harness, alexander, Human.MissionId), "Alexander hears no objective: the computers do");

            var markers = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Human.MissionId].ObjectivesList
                .ToDictionary(entry => (uint)entry.ObjectiveId, entry => entry.IndicatorList.Single());
            var froms = new Dictionary<uint, Vector3>
            {
                [Human.HighCommand] = TantalusWaypoint, [Human.CidHeadquarters] = TantalusWaypoint, [Human.CharonTent] = CharonWaypoint, [Human.IcarusTent] = IcarusWaypoint
            };
            foreach (var computer in Human.Computers)
            {
                var obj = Computer(harness, abyss, computer);
                AssertOnGround(abyss, obj.Position, computer.Role);
                var from = froms[computer.Objective];
                Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(from) ?? from, obj.Position, out var walked) != null && walked,
                    $"{computer.Role} walked to from {from}");
                var marker = markers[computer.Objective];
                Assert.AreEqual(I.MapContextId, marker.MapContextId, $"{computer.Role}'s marker on Abyss");
                Assert.IsLessThan((float)Human.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(obj.Position.X, obj.Position.Z)), $"{computer.Role} in its marker");
            }

            var totals = harness.Context.ReadRewardTotals();
            var order = new[] { Human.Computers[3], Human.Computers[2], Human.Computers[0], Human.Computers[1] };
            for (var index = 0; index < order.Length; index++)
            {
                var computer = order[index];
                Bug(harness, Computer(harness, abyss, computer), computer.Objective, last: index == order.Length - 1);
                if (index == 1)
                {
                    ReloadAndRecover(harness, abyss);
                    Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                        (Objective(harness, Human.MissionId, Human.IcarusTent), Objective(harness, Human.MissionId, Human.CharonTent),
                            Objective(harness, Human.MissionId, Human.HighCommand)), "kept at a reload");
                    Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the software kept at a reload");
                    Assert.IsNull(Open(harness, Computer(harness, abyss, Human.Computers[3])), "a bugged computer has nothing more");
                }
            }
            Assert.IsTrue(harness.Client.Player.Missions[Human.MissionId].Completeable, "all four bugged");
            Assert.AreEqual(totals, harness.Context.ReadRewardTotals(), "nothing paid before the turn-in");

            FullBagWaits(harness, alexander, Human.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, alexander, Human.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, alexander, Human.MissionId, 0, Human.Experience, Human.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Human.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the weapon chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the software gone at the end");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, alexander, Human.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, alexander, Two.MissionId), "Section Two now");
        }

        /// <summary>An abandon takes the software and the computers away; taken again, the software and four new computers come back.</summary>
        [TestMethod]
        public void TheHumanFactorAbandonedTakesTheSoftware()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, Belly.MissionId);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var alexander = Npc(abyss, P.Alexander);
            StartScene(harness, abyss, alexander, Human.MissionId);
            Bug(harness, Computer(harness, abyss, Human.Computers[0]), Human.HighCommand, last: false);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Human.MissionId), "abandoned");
            Tick(harness, abyss, 250);
            Tick(harness, abyss, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the software gone");
            Assert.IsFalse(abyss.DynamicObjects.Any(obj => obj.SceneMissionId == Human.MissionId && obj.IsInWorld), "the computers gone");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, alexander, Human.MissionId), "offered again");
            StartScene(harness, abyss, alexander, Human.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Human.SoftwareTemplate), "the software again");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Human.MissionId, Human.HighCommand), "to bug again");
            Assert.IsNotNull(Open(harness, Computer(harness, abyss, Human.Computers[0])), "a new High Command computer talks");
        }

        /// <summary>
        /// Section Two: after 1333, Alexander's (not Pearce's), with the four stacks. Pearce hears nothing before The Director's
        /// talk; The Director hears 1 (it opens 2); Pearce hears 2 (a reload before keeps it open); a full bag waits, a failed save
        /// pays nothing; Pearce pays the stack chosen, once.
        /// </summary>
        [TestMethod]
        public void SectionTwoGoesThroughTheDirectorToPearce()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, Belly.MissionId, Human.MissionId);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var alexander = Npc(abyss, P.Alexander);
            var director = Npc(abyss, P.Director);
            var pearce = Npc(abyss, P.Pearce);
            Assert.AreEqual(P.PearcePackage, pearce.Npc.NpcPackageId, "Pearce's package");
            var offer = WildernessRanjaGorgeTests.Offer(harness, alexander, Two.MissionId);
            CollectionAssert.AreEquivalent(new[] { Two.StandardMedPack, Two.AdvancedMedPack, Two.IncendiaryGrenade, Two.EmpGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, pearce, Two.MissionId), "not Pearce's to give");
            Accept(harness, alexander, Two.MissionId);
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Two.MissionId, Two.ReportToPearce), "2 hidden");
            Assert.IsEmpty(Topics(harness, pearce, Two.MissionId), "Pearce hears nothing before The Director");

            Talk(harness, director, Two.MissionId, Two.SpeakToDirector);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Two.MissionId, Two.ReportToPearce), "2 open");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Two.MissionId, Two.ReportToPearce), "kept at a reload");
            Talk(harness, pearce, Two.MissionId, Two.ReportToPearce);
            Assert.IsTrue(harness.Client.Player.Missions[Two.MissionId].Completeable, "done");
            harness.MoveTo(alexander.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, alexander.EntityId, Two.MissionId, 1), "not Alexander's to take");

            FullBagWaits(harness, pearce, Two.MissionId, 3, ConsumableFiller);
            FailedTurnInPaysNothing(harness, pearce, Two.MissionId, 3);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, pearce, Two.MissionId, 3, Two.Experience, Two.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Two.MissionId), "MissionRewarded once");
            var stacks = new Dictionary<uint, uint>
            {
                [Two.StandardMedPack] = Two.StandardMedPacks, [Two.AdvancedMedPack] = Two.AdvancedMedPacks,
                [Two.IncendiaryGrenade] = Two.IncendiaryGrenades, [Two.EmpGrenade] = Two.EmpGrenades
            };
            var chosen = offer.SelectableReward[3].ItemTemplateId;
            Assert.AreEqual(stacks[chosen], WildernessRanjaGorgeTests.Held(harness, chosen), "the whole stack chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, alexander, Two.MissionId), "done once");
        }

        /// <summary>Robocrusty accepted at Heard, its scene started (2 open, as MarshesEscortsTests.Begin without its check of 1).</summary>
        private static void Begin(WildernessRuntimeTestHarness harness, MapChannel abyss, Creature heard) =>
            StartScene(harness, abyss, heard, Robocrusty.MissionId);

        private static void StartScene(WildernessRuntimeTestHarness harness, MapChannel abyss, Creature giver, uint mission)
        {
            Accept(harness, giver, mission);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Tick(harness, abyss, 250);
        }

        /// <summary>The computer of <paramref name="computer"/>: the player's own, of its class, talking with its client package, at its place.</summary>
        private static DynamicObject Computer(WildernessRuntimeTestHarness harness, MapChannel abyss, Human.Computer computer)
        {
            var obj = abyss.DynamicObjects.Single(entry => entry.SceneMissionId == Human.MissionId && entry.SceneActorRole == computer.Role && entry.IsInWorld);
            Assert.AreEqual(Human.WorkstationClass, (uint)obj.EntityClassId, computer.Role);
            Assert.AreEqual(new Vector3(computer.At.X, computer.At.Y, computer.At.Z), obj.Position, computer.Role);
            Assert.AreEqual(computer.Package, obj.MissionConversation.NpcPackageId, $"{computer.Role}'s package");
            Assert.AreEqual(harness.Client.Player.Id, obj.SceneOwnerCharacterId, $"{computer.Role}: the player's own");
            return obj;
        }

        /// <summary>The computer's conversation (as MarshesSentryTowerTwoTests.OpenTerminal); null when it has nothing to say.</summary>
        private static ConversePacket Open(WildernessRuntimeTestHarness harness, DynamicObject computer)
        {
            harness.MoveTo(computer.Position + new Vector3(0, 0, 1));
            harness.Drain();
            new NpcManager(harness, harness.Manager).RequestNpcConverse(harness.Client,
                new RequestNPCConversePacket { EntityId = computer.EntityId, ActionId = ActionId.Converse, ActionArgId = 1 });
            return harness.Drain().OfType<ConversePacket>().LastOrDefault();
        }

        /// <summary>The computer offers its objective (only that one); its talk completes it once.</summary>
        private static void Bug(WildernessRuntimeTestHarness harness, DynamicObject computer, uint objective, bool last)
        {
            var talk = Open(harness, computer);
            Assert.IsNotNull(talk, $"computer {objective} talks");
            Assert.IsTrue(talk.ConvoDataDict.TryGetValue(ConversationType.ObjectiveComplete, out var topics));
            Assert.AreEqual(((int)Human.MissionId, (int)objective, 1),
                ((List<CompleteableObjectives>)topics).Select(topic => (topic.MissionId, topic.ObjectiveId, topic.PlayerFlagId)).Single());
            new NpcManager(harness, harness.Manager).CompleteNPCObjective(harness.Client, new CompleteNPCObjectivePacket
            {
                EntityId = computer.EntityId, MissionId = Human.MissionId, ObjectiveId = objective, PlayerFlagId = 1
            });
            var packets = harness.Drain();
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Human.MissionId && packet.ObjectiveId == objective),
                $"{objective} ObjectiveCompleted once");
            Assert.AreEqual(last ? 1 : 0, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Human.MissionId && packet.IsCompleteable),
                last ? "MissionCompleteable at the fourth" : "not completeable before the fourth");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Human.MissionId, objective));
        }
    }
}
