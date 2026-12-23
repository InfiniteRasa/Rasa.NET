using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.MapChannel.Client;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesPaludosTests;
    using N = ThunderheadRivasaNpcsV1;
    using Hammer = ThunderheadOperationSledgehammerV1;
    using Door = ThunderheadSlamTheDoorClosedV1;
    using Ants = ThunderheadAnthillExterminatorV1;
    using Nowhere = ThunderheadDestinationNowhereV1;
    using P = MarshesPreoDasTests;
    using QT = ThunderheadQuassoTests;
    using R = ThunderheadRivasaTests;

    /// <summary>
    /// Thunderhead set 8 in a squad's copy of Rivasa (audit 2026-11-27): a member's kills and scene events count for every member
    /// of the squad on the copy who has the mission (GroupCreditService.SharedInSquadInstance). A member who takes the mission
    /// late, or was off the copy while the other played, must still be able to finish it: no hidden tally may be completed by
    /// the other member's events while the gate objective that reads it is not open yet (an ObjectiveState trigger fires
    /// only on the tally's change). Each test: the second member finishes with their own play, and the first member too.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadRivasaSquadTests
    {
        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Slam the Door Closed, a late accept: the player blows both generators (1 done, 2 open, the technicians come); the
        /// mate takes 1425 only now (1 open, 2 waiting, the hidden tally not open); the player kills the three technicians: the
        /// player's 2 done, the mate's tally untouched. The mate blows the mate's own generators and kills the mate's own three
        /// technicians: the mate's 2 done, to be turned in.
        /// </summary>
        [TestMethod]
        public void SlamTheDoorClosedLateMemberFinishesWithTheirOwnTechnicians()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var kundla = P.Giver(copy, N.Kundla);
            Accept(harness, kundla, Door.MissionId);
            using var mate = new RivasaMate(harness, copy, kundla.Position + new Vector3(0, 0, 2));
            BlowTheGenerators(harness, copy, mate);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Door.MissionId, Door.KillTheTechnicians), "the player's 2 open");

            mate.Accept(kundla, Door.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (mate.Of(Door.MissionId, Door.DestroyTheGenerators), mate.Of(Door.MissionId, Door.KillTheTechnicians), mate.Of(Door.MissionId, Door.Tally)),
                "the late mate: 1 open, 2 and the tally waiting");
            KillThePlayersTechnicians(harness, copy, mate);
            Assert.IsTrue(harness.Client.Player.Missions[Door.MissionId].Completeable, "the player's done");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (mate.Of(Door.MissionId, Door.DestroyTheGenerators), mate.Of(Door.MissionId, Door.KillTheTechnicians), mate.Of(Door.MissionId, Door.Tally)),
                "the player's technicians: nothing for the mate's tally while the mate's 2 waits");

            MateFinishesSlamTheDoor(harness, copy, mate);
        }

        /// <summary>
        /// Slam the Door Closed, a member off the copy: both take 1425; the mate leaves the copy; the player blows both
        /// generators (the mate's 1 untouched); the mate comes back; the player kills the technicians (the mate's tally
        /// untouched, the mate's 2 still waiting); the mate's own generators and technicians finish the mate's 1425.
        /// </summary>
        [TestMethod]
        public void SlamTheDoorClosedMemberOffTheCopyFinishesWithTheirOwnTechnicians()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var kundla = P.Giver(copy, N.Kundla);
            Accept(harness, kundla, Door.MissionId);
            using var mate = new RivasaMate(harness, copy, kundla.Position + new Vector3(0, 0, 2));
            mate.Accept(kundla, Door.MissionId);

            mate.OffTheCopy();
            BlowTheGenerators(harness, copy, mate);
            mate.BackInTheCopy(kundla.Position + new Vector3(0, 0, 2));
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (mate.Of(Door.MissionId, Door.DestroyTheGenerators), mate.Of(Door.MissionId, Door.KillTheTechnicians)), "off the copy: the mate's 1 untouched");
            KillThePlayersTechnicians(harness, copy, mate);
            Assert.AreEqual((MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (mate.Of(Door.MissionId, Door.KillTheTechnicians), mate.Of(Door.MissionId, Door.Tally)), "the player's technicians: the mate's tally untouched");

            MateFinishesSlamTheDoor(harness, copy, mate);
        }

        /// <summary>
        /// Slam the Door Closed together: the player's generators count for both (both 1 done, both members' technicians come);
        /// the player's technicians count for both: both 2 done (the shared play still works with the tally opened by 1).
        /// </summary>
        [TestMethod]
        public void SlamTheDoorClosedTogetherCountsForBoth()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var kundla = P.Giver(copy, N.Kundla);
            Accept(harness, kundla, Door.MissionId);
            using var mate = new RivasaMate(harness, copy, kundla.Position + new Vector3(0, 0, 2));
            mate.Accept(kundla, Door.MissionId);
            BlowTheGenerators(harness, copy, mate);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (mate.Of(Door.MissionId, Door.DestroyTheGenerators), mate.Of(Door.MissionId, Door.KillTheTechnicians), mate.Of(Door.MissionId, Door.Tally)),
                "the player's generators: the mate's 1 done, 2 and the tally open");
            Assert.IsNotNull(mate.SceneCreature(Door.MissionId, Door.TechnicianRole(0)), "the mate's technicians come too");
            KillThePlayersTechnicians(harness, copy, mate);
            Assert.AreEqual((true, MissionObjectiveState.Completed, true),
                (harness.Client.Player.Missions[Door.MissionId].Completeable, mate.Of(Door.MissionId, Door.KillTheTechnicians),
                    mate.Client.Player.Missions[Door.MissionId].Completeable), "the player's technicians: both done");
        }

        /// <summary>
        /// Anthill Exterminator, a late accept: the player kills the three burial guards (2 done); the mate takes 1426 only now;
        /// the player searches both bodies (the player's ten flares, 1 done): the mate's hidden tally untouched, no flares for
        /// the mate. The mate kills the mate's own guards (2 done, the tally opens), searches the mate's own bodies: the mate's
        /// ten flares, 1 done, #1 usable; the mate's ten spots finish the mate's 1426.
        /// </summary>
        [TestMethod]
        public void AnthillExterminatorLateMemberFinishesWithTheirOwnBodies()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var westhead = P.Giver(copy, N.Westhead);
            Accept(harness, westhead, Ants.MissionId);
            using var mate = new RivasaMate(harness, copy, westhead.Position + new Vector3(0, 0, 2));
            KillThePlayersGuards(harness, copy, mate);

            mate.Accept(westhead, Ants.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (mate.Of(Ants.MissionId, Ants.FindTheCorpses), mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.Of(Ants.MissionId, Ants.BodiesTally)),
                "the late mate: 2 open, 1 and the tally waiting");
            SearchThePlayersBodies(harness, copy, mate);
            Assert.AreEqual((MissionObjectiveState.Inactive, MissionObjectiveState.Inactive, 0U),
                (mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.Of(Ants.MissionId, Ants.BodiesTally), mate.Held(Ants.FlareTemplate)),
                "the player's bodies: nothing for the mate's tally while the mate's 1 waits");

            MateFinishesAnthill(harness, copy, mate);
        }

        /// <summary>
        /// Anthill Exterminator, a member off the copy: both take 1426; the mate leaves; the player kills the guards; the mate
        /// comes back (2 still open); the player searches the bodies (the mate's tally untouched); the mate's own guards, bodies
        /// and spots finish the mate's 1426.
        /// </summary>
        [TestMethod]
        public void AnthillExterminatorMemberOffTheCopyFinishesWithTheirOwnBodies()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var westhead = P.Giver(copy, N.Westhead);
            Accept(harness, westhead, Ants.MissionId);
            using var mate = new RivasaMate(harness, copy, westhead.Position + new Vector3(0, 0, 2));
            mate.Accept(westhead, Ants.MissionId);

            mate.OffTheCopy();
            KillThePlayersGuards(harness, copy, mate);
            mate.BackInTheCopy(westhead.Position + new Vector3(0, 0, 2));
            Assert.AreEqual(MissionObjectiveState.Incomplete, mate.Of(Ants.MissionId, Ants.FindTheCorpses), "off the copy: the mate's 2 untouched");
            SearchThePlayersBodies(harness, copy, mate);
            Assert.AreEqual((MissionObjectiveState.Inactive, MissionObjectiveState.Inactive, 0U),
                (mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.Of(Ants.MissionId, Ants.BodiesTally), mate.Held(Ants.FlareTemplate)),
                "the player's bodies: the mate's tally untouched");

            MateFinishesAnthill(harness, copy, mate);
        }

        /// <summary>
        /// Anthill Exterminator together: the player's guards count for both (both 2 done, the tallies open); the player's two
        /// searches count for both: both get their own ten flares, both 1 done, each member's own #1 usable.
        /// </summary>
        [TestMethod]
        public void AnthillExterminatorTogetherGivesBothTheirFlares()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var westhead = P.Giver(copy, N.Westhead);
            Accept(harness, westhead, Ants.MissionId);
            using var mate = new RivasaMate(harness, copy, westhead.Position + new Vector3(0, 0, 2));
            mate.Accept(westhead, Ants.MissionId);
            KillThePlayersGuards(harness, copy, mate);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (mate.Of(Ants.MissionId, Ants.FindTheCorpses), mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.Of(Ants.MissionId, Ants.BodiesTally)),
                "the player's guards: the mate's 2 done, 1 and the tally open");
            SearchThePlayersBodies(harness, copy, mate);
            Assert.AreEqual((Ants.Flares, MissionObjectiveState.Completed, Ants.Flares, MissionObjectiveState.Completed, true),
                (WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.GetTheFlares),
                    mate.Held(Ants.FlareTemplate), mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.SceneObject(Ants.MissionId, Ants.SpotRole(1)).IsEnabled),
                "the player's searches: ten flares each, both 1 done, the mate's #1 usable");
        }

        /// <summary>
        /// Anthill Exterminator in a squad with the player's mission item bag full (D85): the second search is a scene event
        /// shared with the squad, so it goes by the credit delivery: the scene's world change commits first (the body opened,
        /// not usable) while the flares wait in the player's pending credit, retried each second (an error line each time):
        /// no flares, 1 open. A slot freed, the scenes' next tick after the second retries it (no explicit delivery) and gives
        /// the ten flares: 1 done, #1 usable; the mission goes on to the
        /// end. The mate (bag not full) has their flares at once.
        /// </summary>
        [TestMethod]
        public void AnthillExterminatorInASquadWithAFullBagGetsTheFlaresWhenASlotIsFreed()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var westhead = P.Giver(copy, N.Westhead);
            Accept(harness, westhead, Ants.MissionId);
            using var mate = new RivasaMate(harness, copy, westhead.Position + new Vector3(0, 0, 2));
            mate.Accept(westhead, Ants.MissionId);
            KillThePlayersGuards(harness, copy, mate);
            P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(0)), Ants.BodyUseArgument);
            mate.Settle(copy);

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(1)), Ants.BodyUseArgument);
            mate.Settle(copy);
            for (var second = 0; second < 3; second++)
            {
                P.Tick(harness, copy, 1000);
                mate.Settle(copy);
            }
            var body = P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(1));
            Assert.AreEqual(((UseObjectState)Ants.OpenedState, false, 0U, MissionObjectiveState.Incomplete, false),
                (body.StateId, body.IsEnabled, WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.GetTheFlares),
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1)).IsEnabled),
                "a full bag in a squad: the body opened, the flares waiting, 1 open, #1 not usable");
            Assert.AreEqual((Ants.Flares, MissionObjectiveState.Completed), (mate.Held(Ants.FlareTemplate), mate.Of(Ants.MissionId, Ants.GetTheFlares)),
                "the mate's flares at once");

            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            // No explicit delivery: the scenes' tick retries the pending credit once its second (wall clock) is up.
            System.Threading.Thread.Sleep(1100);
            P.Tick(harness, copy, 1000);
            Assert.AreEqual((Ants.Flares, MissionObjectiveState.Completed, true),
                (WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.GetTheFlares),
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1)).IsEnabled),
                "a slot freed: the waiting credit gives the ten flares, 1 done, #1 usable");
            for (var number = 1; number <= Ants.Locations; number++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(number)), Ants.SpotUseArgument);
                mate.Settle(copy);
            }
            Assert.IsTrue(harness.Client.Player.Missions[Ants.MissionId].Completeable, "the player's 1426 to be turned in");
        }

        /// <summary>
        /// Operation Sledgehammer, a late accept and a kill before the mate's chamber: the player walks into the Queen's Chamber
        /// and kills Zothgar; the mate takes 1424 only then: the mate's 2 and 3 wait for the mate's own entry, nothing counted.
        /// The mate walks in (2 and 3 open); the player's Guard kill counts for both (both 2 done); Zothgar back on his own 300 s,
        /// the mate's kill: the mate's 3 done, the mate's 1424 to be turned in (hidden 4/5 by the aggregate, no tally gate).
        /// </summary>
        [TestMethod]
        public void OperationSledgehammerLateMemberFinishesAfterTheirOwnEntry()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var pfund = P.Giver(copy, N.Pfund);
            Accept(harness, pfund, Hammer.MissionId);
            using var mate = new RivasaMate(harness, copy, pfund.Position + new Vector3(0, 0, 2));
            R.WalkTheLeg(harness, copy, R.ChamberLeg);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Hammer.MissionId, Hammer.FindTheChamber), "the player in the chamber");
            QT.SpawnNear(harness, copy, N.ZothgarPool, N.ZothgarAt);
            Kill(harness, copy, N.Zothgar);
            mate.Settle(copy);

            mate.Accept(pfund, Hammer.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (mate.Of(Hammer.MissionId, Hammer.FindTheChamber), mate.Of(Hammer.MissionId, Hammer.KillTheGuard), mate.Of(Hammer.MissionId, Hammer.KillTheGeneral)),
                "the late mate: 1 open");
            mate.WalkAlong(copy, R.Steps(R.Leg(R.ChamberLeg)));
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (mate.Of(Hammer.MissionId, Hammer.FindTheChamber), mate.Of(Hammer.MissionId, Hammer.KillTheGuard), mate.Of(Hammer.MissionId, Hammer.KillTheGeneral)),
                "the mate in the chamber: 2 and 3 open, the earlier Zothgar kill not counted");

            QT.SpawnNear(harness, copy, N.GuardPool, N.GuardAt);
            Kill(harness, copy, N.Guard);
            mate.Settle(copy);
            Assert.AreEqual((true, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (harness.Client.Player.Missions[Hammer.MissionId].Completeable, mate.Of(Hammer.MissionId, Hammer.KillTheGuard), mate.Of(Hammer.MissionId, Hammer.KillTheGeneral)),
                "the player's Guard kill: the player done, the mate's 2 done");

            var dead = copy.SpawnPools.Single(candidate => candidate.DbId == N.ZothgarPool && candidate.SceneRunId == null);
            QT.OwnPass(copy, dead, 310_000);
            QT.OwnPass(copy, dead, 0);
            var zothgar = P.Here(copy).First(creature => creature.DbId == N.Zothgar && creature.State != CharacterState.Dead);
            mate.Kill(copy, zothgar);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, true),
                (mate.Of(Hammer.MissionId, Hammer.KillTheGeneral), mate.Of(Hammer.MissionId, Hammer.Rewarded), mate.Client.Player.Missions[Hammer.MissionId].Completeable),
                "the mate's own Zothgar kill: 3 done, the mate's 1424 to be turned in");
        }

        /// <summary>
        /// Destination Nowhere, a late accept: the player blows Alpha, Bravo, Charlie; the mate takes 1427 only then (all open);
        /// the player blows Delta, Echo, Foxtrot: the mate's Delta-Foxtrot done, the mate's 1 at 3/6. The mate blows the mate's
        /// own Alpha-Charlie: the mate's 1427 to be turned in (no gate, no tally).
        /// </summary>
        [TestMethod]
        public void DestinationNowhereLateMemberFinishesWithTheirOwnSites()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = R.IntoRivasa(harness);
            var sharman = P.Giver(copy, N.Sharman);
            Accept(harness, sharman, Nowhere.MissionId);
            using var mate = new RivasaMate(harness, copy, sharman.Position + new Vector3(0, 0, 2));
            for (var index = 0; index < 3; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)), Door.UseArgument);
                mate.Settle(copy);
            }
            mate.Accept(sharman, Nowhere.MissionId);
            Assert.IsTrue(Nowhere.Sites.All(site => mate.Of(Nowhere.MissionId, site.Objective) == MissionObjectiveState.Incomplete), "the late mate: all open");
            for (var index = 3; index < Nowhere.Sites.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)), Door.UseArgument);
                mate.Settle(copy);
            }
            Assert.IsTrue(harness.Client.Player.Missions[Nowhere.MissionId].Completeable, "the player's done");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Completed),
                (mate.Of(Nowhere.MissionId, Nowhere.Sites[0].Objective), mate.Of(Nowhere.MissionId, Nowhere.Sites[5].Objective)), "the mate: Delta-Foxtrot by the player's");
            for (var index = 0; index < 3; index++)
                mate.Use(copy, mate.SceneObject(Nowhere.MissionId, Nowhere.DeviceRole(index)), Door.UseArgument);
            Assert.AreEqual((MissionObjectiveState.Completed, true),
                (mate.Of(Nowhere.MissionId, Nowhere.ShutDown), mate.Client.Player.Missions[Nowhere.MissionId].Completeable), "the mate's own Alpha-Charlie: done");
        }

        private const uint MissionItemFiller = 11519;      // as ThunderheadRivasaTests

        private static void BlowTheGenerators(WildernessRuntimeTestHarness harness, MapChannel copy, RivasaMate mate)
        {
            for (var index = 0; index < Door.GeneratorsAt.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(index)), Door.UseArgument);
                mate.Settle(copy);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Door.MissionId, Door.DestroyTheGenerators), "the player's generators");
        }

        private static void KillThePlayersTechnicians(WildernessRuntimeTestHarness harness, MapChannel copy, RivasaMate mate)
        {
            for (var index = 0; index < Door.TechniciansAt.Length; index++)
            {
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(index)));
                mate.Settle(copy);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Door.MissionId, Door.KillTheTechnicians), "the player's technicians");
        }

        private static void MateFinishesSlamTheDoor(WildernessRuntimeTestHarness harness, MapChannel copy, RivasaMate mate)
        {
            for (var index = 0; index < Door.GeneratorsAt.Length; index++)
                mate.Use(copy, mate.SceneObject(Door.MissionId, Door.DeviceRole(index)), Door.UseArgument);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (mate.Of(Door.MissionId, Door.DestroyTheGenerators), mate.Of(Door.MissionId, Door.KillTheTechnicians), mate.Of(Door.MissionId, Door.Tally)),
                "the mate's own generators: 1 done, 2 and the tally open");
            for (var index = 0; index < Door.TechniciansAt.Length; index++)
            {
                var technician = mate.SceneCreature(Door.MissionId, Door.TechnicianRole(index));
                Assert.IsNotNull(technician, $"the mate's technician {index + 1} came");
                mate.Kill(copy, technician);
            }
            Assert.AreEqual((MissionObjectiveState.Completed, true),
                (mate.Of(Door.MissionId, Door.KillTheTechnicians), mate.Client.Player.Missions[Door.MissionId].Completeable),
                "the mate's own technicians: 2 done, to be turned in");
        }

        private static void KillThePlayersGuards(WildernessRuntimeTestHarness harness, MapChannel copy, RivasaMate mate)
        {
            for (var index = 0; index < Ants.GuardsAt.Length; index++)
            {
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Ants.MissionId, Ants.GuardRole(index)));
                mate.Settle(copy);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Ants.MissionId, Ants.FindTheCorpses), "the player's guards");
        }

        private static void SearchThePlayersBodies(WildernessRuntimeTestHarness harness, MapChannel copy, RivasaMate mate)
        {
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index)), Ants.BodyUseArgument);
                mate.Settle(copy);
            }
            Assert.AreEqual((Ants.Flares, MissionObjectiveState.Completed),
                (WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.GetTheFlares)), "the player's flares");
        }

        private static void MateFinishesAnthill(WildernessRuntimeTestHarness harness, MapChannel copy, RivasaMate mate)
        {
            for (var index = 0; index < Ants.GuardsAt.Length; index++)
            {
                var guard = mate.SceneCreature(Ants.MissionId, Ants.GuardRole(index));
                Assert.IsNotNull(guard, $"the mate's guard {index + 1} stands");
                mate.Kill(copy, guard);
            }
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (mate.Of(Ants.MissionId, Ants.FindTheCorpses), mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.Of(Ants.MissionId, Ants.BodiesTally)),
                "the mate's own guards: 2 done, 1 and the tally open");
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
            {
                var body = mate.SceneObject(Ants.MissionId, Ants.BodyRole(index));
                Assert.IsTrue(body.IsEnabled, $"the mate's body {index + 1} usable");
                mate.Use(copy, body, Ants.BodyUseArgument);
            }
            Assert.AreEqual((Ants.Flares, MissionObjectiveState.Completed, true),
                (mate.Held(Ants.FlareTemplate), mate.Of(Ants.MissionId, Ants.GetTheFlares), mate.SceneObject(Ants.MissionId, Ants.SpotRole(1)).IsEnabled),
                "the mate's own bodies: ten flares, 1 done, the mate's #1 usable");
            for (var number = 1; number <= Ants.Locations; number++)
                mate.Use(copy, mate.SceneObject(Ants.MissionId, Ants.SpotRole(number)), Ants.SpotUseArgument);
            Assert.AreEqual((0U, true), (mate.Held(Ants.FlareTemplate), mate.Client.Player.Missions[Ants.MissionId].Completeable),
                "the mate's ten spots: to be turned in");
        }

        /// <summary>
        /// A second member of the player's squad in the squad's copy of Rivasa (as CrucibleBloodFireSteelTests.SquadMate): alive,
        /// resumed as one who came in by the door. It can leave the copy (detached, on Ligo Thunderhead) and come back. Disposed:
        /// out of the squad and the copy.
        /// </summary>
        internal sealed class RivasaMate : IDisposable
        {
            private readonly WildernessRuntimeTestHarness _harness;
            private readonly MapChannel _copy;
            private readonly uint _partyId;
            internal Client Client { get; }

            internal RivasaMate(WildernessRuntimeTestHarness harness, MapChannel copy, Vector3 at)
            {
                (_harness, _copy) = (harness, copy);
                // The squad's copy outlives a test: an earlier test's client of the player's character would take the
                // player's frozen credit (GroupCreditService.Tick finds the first client of the character on the map).
                copy.ClientList.RemoveAll(client => !ReferenceEquals(client, harness.Client) && client.Player?.Id == harness.Client.Player.Id);
                var member = Client = harness.Context.CreateAdditionalClient(2, manager: harness.Manager);
                foreach (var attribute in new[] { Attributes.Body, Attributes.Mind, Attributes.Spirit, Attributes.Chi, Attributes.Aware, Attributes.Speed, Attributes.Regen })
                    member.Player.Attributes[attribute] = new ActorAttributes(attribute, 10, 10, 10, 0, 0);
                member.Player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, 100000, 100000, 100000, 0, 0);
                member.Player.Attributes[Attributes.Armor] = new ActorAttributes(Attributes.Armor, 100, 100, 100, 0, 0);
                member.Player.Attributes[Attributes.Power] = new ActorAttributes(Attributes.Power, 50, 50, 50, 0, 0);
                _partyId = PartyManager.Instance.GetPartyId;
                var party = new Party(_partyId, harness.Client.AccountEntry.Id, new List<PartyMember> { new(harness.Client), new(member) })
                {
                    LootMethod = PartyLootMethod.FreeForAll, LootThreshold = PartyLootThreshold.Prototype
                };
                PartyManager.Instance.Parties.Add(_partyId, party);
                harness.Client.Player.PartyId = _partyId;
                member.Player.PartyId = _partyId;
                lock (Server.Clients)
                    Server.Clients.Add(member);
                Into(copy, at);
            }

            private void Into(MapChannel map, Vector3 at)
            {
                CellManager.Instance.RemoveFromWorld(Client);
                Client.Player.MapChannel?.ClientList.Remove(Client);
                Client.Player.MapChannel = map;
                Client.Player.RuntimeMapChannel = map;
                Client.Player.MapContextId = map.MapInfo.MapContextId;
                map.ClientList.Add(Client);
                Client.SetWorldPosition(at, 0);
                CellManager.Instance.AddToWorld(Client);
                _harness.Manager.Scenes.Resume(Client);
                _harness.Drain();
            }

            /// <summary>Out of the copy: detached from it, on Ligo Thunderhead (still in the squad).</summary>
            internal void OffTheCopy()
            {
                _harness.Manager.Scenes.Detach(Client, _copy);
                Into(_harness.Maps.MapChannelArray[ThunderheadMissionDataV1.MapContextId], new Vector3(0, 0, 0));
            }

            /// <summary>Back in the copy by its door, resumed there.</summary>
            internal void BackInTheCopy(Vector3 at)
            {
                Into(_copy, at);
                Settle(_copy);
            }

            internal void Accept(Creature giver, uint mission)
            {
                Beside(giver.Position + new Vector3(0, 0, 1));
                Assert.IsTrue(_harness.Manager.AcceptOfferedMission(Client, giver.EntityId, mission), $"the mate takes {mission}");
                _harness.Drain();
                Settle(_copy);
            }

            internal void Beside(Vector3 at)
            {
                Client.SetWorldPosition(at, 0);
                _harness.Drain();
            }

            internal MissionObjectiveState Of(uint mission, uint objective) => Client.Player.Missions[mission].Objectives[objective].State;

            internal uint Held(uint template) => AshenIndraFacilityTests.HeldBy(_harness, Client, template);

            private HashSet<string> Runs(uint mission)
            {
                using var unit = _harness.CreateChar();
                return unit.CharacterMissions.Runtime.Scenes(Client.Player.Id, mission).Select(scene => scene.RunId).ToHashSet();
            }

            /// <summary>The mate's own scene object of <paramref name="role"/>.</summary>
            internal DynamicObject SceneObject(uint mission, string role)
            {
                var runs = Runs(mission);
                var obj = _copy.DynamicObjects.SingleOrDefault(candidate => candidate.SceneMissionId == mission && candidate.SceneActorRole == role &&
                    candidate.SceneOwnerCharacterId == Client.Player.Id && candidate.IsInWorld && runs.Contains(candidate.SceneRunId));
                Assert.IsNotNull(obj, $"the mate's {role} is there");
                return obj;
            }

            /// <summary>The mate's own living scene creature of <paramref name="role"/>.</summary>
            internal Creature SceneCreature(uint mission, string role)
            {
                var runs = Runs(mission);
                return P.Here(_copy).SingleOrDefault(creature => creature.SpawnPool?.SceneActorRole == role && runs.Contains(creature.SpawnPool.SceneRunId) &&
                    creature.State != CharacterState.Dead);
            }

            /// <summary>The mate's use of the object from beside it, and its recovery if one is due.</summary>
            internal void Use(MapChannel map, DynamicObject obj, uint argument)
            {
                Beside(obj.Position + new Vector3(0, 0, 1));
                var count = map.PerformRecovery.Count;
                _harness.Objects.RequestUseObjectPacket(Client, new RequestUseObjectPacket
                {
                    EntityId = obj.EntityId, ActionId = ActionId.UseObject, ActionArgId = argument
                });
                if (map.PerformRecovery.Count > count)
                {
                    var recovery = map.PerformRecovery.Last();
                    map.PerformRecovery.Remove(recovery);
                    ActorActionManager.Instance.PerformRecovery(map, recovery);
                }
                _harness.Drain();
                Settle(map);
            }

            /// <summary>The mate's kill of the creature, from beside it.</summary>
            internal void Kill(MapChannel map, Creature creature)
            {
                Assert.IsNotNull(creature);
                Beside(creature.Position + new Vector3(0, 0, 2));
                creature.Attributes[Attributes.Health].Current = 0;
                _harness.Creatures.HandleCreatureKill(map, creature, Client.Player);
                _harness.Drain();
                Settle(map);
            }

            /// <summary>The mate's walk over <paramref name="steps"/> (1 m or less apart), each an accepted movement.</summary>
            internal void WalkAlong(MapChannel map, IReadOnlyList<Vector3> steps)
            {
                var areas = new MissionAreaService(() => _harness.Manager);
                Beside(steps[0]);
                for (var step = 1; step < steps.Count; step++)
                {
                    Client.SetWorldPosition(steps[step], 0);
                    areas.RecordAcceptedMovement(Client, steps[step - 1], steps[step]);
                    _harness.Drain();
                }
                Settle(map);
            }

            /// <summary>The scenes run on and the squad's pending credit delivered to both members.</summary>
            internal void Settle(MapChannel map)
            {
                for (var round = 0; round < 2; round++)
                {
                    _harness.Manager.Scenes.Tick(map);
                    _harness.Drain();
                    _harness.Manager.Credit.Deliver(Client);
                    _harness.Manager.Credit.Deliver(_harness.Client);
                    _harness.Manager.Scenes.Tick(map);
                    _harness.Drain();
                }
            }

            public void Dispose()
            {
                _harness.Manager.Scenes.Detach(Client, Client.Player.MapChannel);
                lock (Server.Clients)
                    Server.Clients.Remove(Client);
                Client.Player.PartyId = 0;
                _harness.Client.Player.PartyId = 0;
                PartyManager.Instance.Parties.Remove(_partyId);
                PartyManager.Instance.FreePartyId(_partyId);
                CellManager.Instance.RemoveFromWorld(Client);
                Client.Player.MapChannel?.ClientList.Remove(Client);
            }
        }
    }
}
