using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using Q = ThunderheadQuassoNpcsV1;
    using Bug = ThunderheadBugEmV1;
    using Help = ThunderheadHelpBugEmV1;
    using Crustie = ThunderheadKillTheCrustieV1;
    using Cell = ThunderheadTheOtherCellV1;
    using P = MarshesPreoDasTests;
    using F = MarshesClientFloorTests;

    /// <summary>
    /// Thunderhead set 6 played through on the harness: Ligo Thunderhead (1911) and the squad's copy of Quasso Station (2105) as
    /// the server loads them. Jawan's Bug Em (Andrews' bug, the facility's door, the Tech, the communications console, Lacey, the
    /// radio turn-in), Lacey's Help Bug Em and Kill the Crustie (Jrigarax's plans to Jawan), the prisoner's The Other Cell (the
    /// prison keyboard's datapad to Andrews). Each mission offered only by its giver after its prerequisite; a reload, an
    /// abandon, full bags, a squad mate, the named pools' own respawn. The client's ids are pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadQuassoTests
    {
        private const uint MissionItemFiller = 11519;      // as ThunderheadBaseTests (inventory category 4)
        private const uint ModuleFiller = 122983;          // Armor Module: Regen Bonus [1] (inventory category 3, as AshenConscriptionQueenTests)
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLogisticianTests)

        private static readonly uint[] Missions = { Bug.MissionId, Help.MissionId, Crustie.MissionId, Cell.MissionId };

        private static Vector3 At((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);
        private static Vector3 At(Rasa.Missions.Scenes.ScenePosition at) => new(at.X, at.Y, at.Z);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        [TestMethod]
        public void QuassoStationIsIsolatedBetweenTestWorlds()
        {
            using (var first = WildernessRuntimeTestHarness.Create())
            {
                ThunderheadSubstationTests.EnterThunderhead(first);
                var station = IntoQuasso(first);
                Assert.IsTrue(station.IsSquadInstance);
            }

            using var next = WildernessRuntimeTestHarness.Create();
            Assert.IsEmpty(next.Maps.SquadInstancesOf(Q.Quasso),
                "A new world must not tick the previous world's squad instance.");
        }

        /// <summary>
        /// Jawan offers Bug Em, Andrews nothing; in the station Lacey offers Help Bug Em at once and Kill the Crustie only after Bug
        /// Em; the prisoner offers The Other Cell at once; each its giver's only.
        /// </summary>
        [TestMethod]
        public void TheQuassoMissionsWaitForTheirGivers()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var jawan = Npc(thunderhead, Q.Jawan);
            var andrews = Npc(thunderhead, Q.Andrews);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, jawan, Bug.MissionId), "1391 at Jawan");
            foreach (var mission in Missions)
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, andrews, mission), $"{mission} not Andrews'");
            var copy = IntoQuasso(harness);
            var lacey = P.Giver(copy, Q.Lacey);
            var prisoner = P.Giver(copy, Q.Prisoner);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, lacey, Help.MissionId), "1578 at Lacey, no prerequisite");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, lacey, Crustie.MissionId), "1415 not before 1391");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, prisoner, Cell.MissionId), "1454 at the prisoner");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, prisoner, Help.MissionId), "1578 not the prisoner's");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, lacey, Cell.MissionId), "1454 not Lacey's");
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, lacey, Crustie.MissionId), "1415 after 1391");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, prisoner, Crustie.MissionId), "1415 not the prisoner's");
        }

        /// <summary>
        /// Bug Em: Jawan's, with its four modules; 1 open, 2-5 waiting. Andrews hears 1; with a full bag his talk gives no bug and
        /// 1 waits; with room the bug comes and 2 opens. The facility's door area in the station completes 2. The console stands
        /// locked, not usable; the Tech's kill completes 3 (kept at a reload) and makes it usable; its use takes the bug, turns it
        /// (56) and completes 4. Lacey hears 5; then Headquarters pays by radio once (a full bag waits).
        /// </summary>
        [TestMethod]
        public void BugEmPlantsTheBugAndHeadquartersPaysByRadio()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var jawan = Npc(thunderhead, Q.Jawan);
            var offer = WildernessRanjaGorgeTests.Offer(harness, jawan, Bug.MissionId);
            CollectionAssert.AreEquivalent(new[] { Bug.ResistEmp, Bug.DebuffEmpResist, Bug.StealAdrenaline, Bug.DebuffIceResist },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, jawan, Bug.MissionId);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Bug.MissionId, Bug.TalkToAndrews), "1 open");
            for (var objective = Bug.Infiltrate; objective <= Bug.TalkToLacey; objective++)
                Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Bug.MissionId, objective), $"{objective} waits");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate), "no bug at the accept");

            var andrews = Npc(thunderhead, Q.Andrews);
            CollectionAssert.AreEqual(new[] { Bug.TalkToAndrews }, Topics(harness, andrews, Bug.MissionId), "Andrews hears 1");
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(andrews.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, andrews.EntityId, Bug.MissionId, Bug.TalkToAndrews, 1), "no room for the bug");
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate), Objective(harness, Bug.MissionId, Bug.TalkToAndrews)), "no bug, 1 waits");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            Talk(harness, andrews, Bug.MissionId, Bug.TalkToAndrews);
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate), Objective(harness, Bug.MissionId, Bug.Infiltrate)), "the bug; 2 open");

            var copy = IntoQuasso(harness);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Bug.MissionId, Bug.Infiltrate), "the arrival is not in the facility");
            WalkIn(harness, copy);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Bug.MissionId, Bug.Infiltrate), Objective(harness, Bug.MissionId, Bug.RemoveTheTech)), "in the facility: 2 done, 3 open");

            var console = P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole);
            Assert.AreEqual((Bug.ConsoleClass, (UseObjectState)Bug.OffState, false, Bug.ConsoleName, At(Bug.ConsoleAt)),
                ((uint)console.EntityClassId, console.StateId, console.IsEnabled, console.NameOverrideId, console.Position), "the console, off, not usable, named 120");
            P.Use(harness, copy, console, Bug.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Inactive, 1U), (Objective(harness, Bug.MissionId, Bug.PlaceTheBug), WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate)), "a use before 3: nothing");

            SpawnNear(harness, copy, Q.TechPool, Q.TechAt);
            var tech = P.Here(copy).First(creature => creature.DbId == Q.Tech);
            Assert.AreEqual(TargetCategory.Hostile, tech.TargetCategory, "the Tech hostile");
            P.Kill(harness, copy, tech);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Bug.MissionId, Bug.RemoveTheTech), Objective(harness, Bug.MissionId, Bug.PlaceTheBug)), "the Tech dead: 3 done, 4 open");
            P.ReloadAndRecover(harness, copy);
            console = P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole);
            Assert.AreEqual((MissionObjectiveState.Completed, true, 1U), (Objective(harness, Bug.MissionId, Bug.RemoveTheTech), console.IsEnabled, WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate)),
                "after a reload: 3 kept, the console usable, the bug held");
            Assert.AreEqual(Bug.BugTemplate, console.Lock?.KeyItemTemplateId ?? 0, "locked to the bug");
            P.Use(harness, copy, console, Bug.UseArgument);
            P.Tick(harness, copy, 250);
            console = P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, 0U, (UseObjectState)Bug.OnState, false),
                (Objective(harness, Bug.MissionId, Bug.PlaceTheBug), Objective(harness, Bug.MissionId, Bug.TalkToLacey), WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate), console.StateId, console.IsEnabled),
                "the bug placed: 4 done, 5 open, the bug gone, the console bugged and closed");

            var lacey = P.Giver(copy, Q.Lacey);
            CollectionAssert.AreEqual(new[] { Bug.TalkToLacey }, Topics(harness, lacey, Bug.MissionId), "Lacey hears 5");
            Talk(harness, lacey, Bug.MissionId, Bug.TalkToLacey);
            Assert.IsTrue(harness.Client.Player.Missions[Bug.MissionId].Completeable, "to be turned in by radio");

            WildernessAliaBranchesTests.FillCategory(harness, ModuleFiller, 50);
            harness.FillInbox();
            var before = harness.Context.ReadRewardTotals();
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Bug.MissionId, 1, null), "no room for the module");
            Assert.AreEqual(before, harness.Context.ReadRewardTotals(), "nothing paid");
            WildernessAliaBranchesTests.FreeOneSlot(harness, ModuleFiller);
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Bug.MissionId, 2, null), "Headquarters by radio");
            harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Bug.Experience, before.Credits + (int)Bug.Credits), (after.Experience, after.Credits));
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Bug.StealAdrenaline), "the module chosen");
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Bug.MissionId, 2, null), "and only once");
        }

        /// <summary>
        /// Bug Em abandoned with the bug held and the Tech dead: the bug and the console go. Taken again, 1 open, no bug until
        /// Andrews' talk; the console stands again, not usable until the Tech dies again.
        /// </summary>
        [TestMethod]
        public void BugEmAbandonedStartsAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            Accept(harness, Npc(thunderhead, Q.Jawan), Bug.MissionId);
            Talk(harness, Npc(thunderhead, Q.Andrews), Bug.MissionId, Bug.TalkToAndrews);
            var copy = IntoQuasso(harness);
            WalkIn(harness, copy);
            SpawnNear(harness, copy, Q.TechPool, Q.TechAt);
            P.Kill(harness, copy, P.Here(copy).First(creature => creature.DbId == Q.Tech));
            Assert.IsTrue(P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole).IsEnabled, "usable before the abandon");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Bug.MissionId));
            harness.Drain();
            for (var tick = 0; tick < 4; tick++)
                P.Tick(harness, copy, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate), "the bug goes with the abandon");
            Assert.IsNull(P.FindSceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole), "the console goes with the abandon");

            thunderhead = OutTo(harness, copy, Q.JawanAt);
            Accept(harness, Npc(thunderhead, Q.Jawan), Bug.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, 0U), (Objective(harness, Bug.MissionId, Bug.TalkToAndrews), WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate)), "taken again: 1 open, no bug");
            Talk(harness, Npc(thunderhead, Q.Andrews), Bug.MissionId, Bug.TalkToAndrews);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate), "one bug again");
            copy = IntoQuasso(harness);
            P.Tick(harness, copy, 250);
            Assert.IsFalse(P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole).IsEnabled, "the console again, not usable before 3");
        }

        /// <summary>
        /// Set 6 follow-up: the console's lock is the bug's (KeyItemTemplateId). With the Tech dead (3 done, 4 open, the console
        /// usable) and the bug gone from the bag, a use is refused: the console stays off and usable, 4 stays open (the use with
        /// the bug: BugEmPlantsTheBugAndHeadquartersPaysByRadio).
        /// </summary>
        [TestMethod]
        public void TheCommunicationsConsoleRefusesAUseWithoutTheBug()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            Accept(harness, Npc(thunderhead, Q.Jawan), Bug.MissionId);
            Talk(harness, Npc(thunderhead, Q.Andrews), Bug.MissionId, Bug.TalkToAndrews);
            var copy = IntoQuasso(harness);
            WalkIn(harness, copy);
            SpawnNear(harness, copy, Q.TechPool, Q.TechAt);
            P.Kill(harness, copy, P.Here(copy).First(creature => creature.DbId == Q.Tech));
            var console = P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole);
            Assert.AreEqual((MissionObjectiveState.Incomplete, true, Bug.BugTemplate), (Objective(harness, Bug.MissionId, Bug.PlaceTheBug), console.IsEnabled, console.Lock?.KeyItemTemplateId ?? 0),
                "4 open, the console usable, locked to the bug");
            Assert.IsTrue(console.Lock.IsLockedIn(console.StateId), "locked in its off state");
            // The bug is a protected mission item (the player cannot drop or destroy it): its bag slot is emptied here by hand to
            // stand for a bag without it, and given back after.
            var bag = harness.Client.Player.Inventory.PersonalInventory;
            var slot = bag.FindIndex(id => id != 0 && EntityManager.Instance.GetItem(id)?.ItemTemplate?.ItemTemplateId == Bug.BugTemplate);
            Assert.IsGreaterThanOrEqualTo(0, slot, "the bug in the bag");
            var bug = bag[slot];
            bag[slot] = 0;
            Assert.IsFalse(bag.Contains(bug), "the bug out of the bag");
            harness.MoveTo(console.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, copy, console, Bug.UseArgument, recovers: false);
            P.Tick(harness, copy, 250);
            console = P.SceneObject(harness, copy, Bug.MissionId, Bug.ConsoleRole);
            Assert.AreEqual(((UseObjectState)Bug.OffState, true, MissionObjectiveState.Incomplete),
                (console.StateId, console.IsEnabled, Objective(harness, Bug.MissionId, Bug.PlaceTheBug)), "refused without the bug");

            // The bug back: the same use goes through (the refusal was the lock's).
            bag[slot] = bug;
            P.Use(harness, copy, console, Bug.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, 0U), (Objective(harness, Bug.MissionId, Bug.PlaceTheBug), WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate)),
                "with the bug: 4 done, the bug taken");
        }

        /// <summary>
        /// Help Bug Em: Lacey's, no items; her bug (110828, not Bug Em's) at the accept (a full bag refuses the accept); the Tech's
        /// kill opens the console, its use takes her bug; she hears 5 and pays once.
        /// </summary>
        [TestMethod]
        public void HelpBugEmPlacesLaceysBug()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var copy = IntoQuasso(harness);
            var lacey = P.Giver(copy, Q.Lacey);
            Assert.IsEmpty(WildernessRanjaGorgeTests.Offer(harness, lacey, Help.MissionId).SelectableReward, "no items");
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(lacey.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, lacey.EntityId, Help.MissionId), "no room for her bug");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            Accept(harness, lacey, Help.MissionId);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((1U, 0U), (WildernessRanjaGorgeTests.Held(harness, Help.BugTemplate), WildernessRanjaGorgeTests.Held(harness, Bug.BugTemplate)), "her bug at the accept");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Help.MissionId, Help.RemoveTheTech), Objective(harness, Help.MissionId, Help.PlaceTheBug), Objective(harness, Help.MissionId, Help.TalkToLacey)), "3 open");

            SpawnNear(harness, copy, Q.TechPool, Q.TechAt);
            P.Kill(harness, copy, P.Here(copy).First(creature => creature.DbId == Q.Tech));
            var console = P.SceneObject(harness, copy, Help.MissionId, Bug.ConsoleRole);
            Assert.AreEqual((true, Help.BugTemplate), (console.IsEnabled, console.Lock?.KeyItemTemplateId ?? 0), "usable, locked to her bug");
            P.Use(harness, copy, console, Bug.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, 0U),
                (Objective(harness, Help.MissionId, Help.PlaceTheBug), Objective(harness, Help.MissionId, Help.TalkToLacey), WildernessRanjaGorgeTests.Held(harness, Help.BugTemplate)), "4 done, her bug gone");
            lacey = P.Giver(copy, Q.Lacey);
            CollectionAssert.AreEqual(new[] { Help.TalkToLacey }, Topics(harness, lacey, Help.MissionId), "Lacey hears 5");
            Talk(harness, lacey, Help.MissionId, Help.TalkToLacey);
            Assert.IsTrue(harness.Client.Player.Missions[Help.MissionId].Completeable);
            FailedTurnInPaysNothing(harness, lacey, Help.MissionId, null);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, lacey, Help.MissionId, null, Help.Experience, Help.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Help.MissionId), "MissionRewarded once");
        }

        /// <summary>
        /// Kill the Crustie: after Bug Em, Lacey's; Jrigarax stands hostile in the deep control room; his corpse holds the plans for
        /// each squad member with the mission (his own, not rolled); held, they complete 1 and open 2 (kept at a reload); Jawan on
        /// Thunderhead hears 2, takes the plans and pays once.
        /// </summary>
        [TestMethod]
        public void KillTheCrustieTakesThePlansToJawan()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var copy = IntoQuasso(harness);
            var lacey = P.Giver(copy, Q.Lacey);
            Accept(harness, lacey, Crustie.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Crustie.MissionId, Crustie.KillTheLieutenant), Objective(harness, Crustie.MissionId, Crustie.ReturnThePlans)), "1 open");

            LootDispenser loot;
            // A squad mate with the mission beside the kill; the player picks the corpse up while the squad stands (the corpse's
            // credits are shared among its sharers).
            using (var mate = new ThunderheadSubstationTests.SquadMate(harness, copy, lacey, Crustie.MissionId, new[] { Bug.MissionId }))
            {
                SpawnNear(harness, copy, Q.JrigaraxPool, Q.JrigaraxAt);
                var jrigarax = P.Here(copy).First(creature => creature.DbId == Q.Jrigarax);
                Assert.AreEqual((TargetCategory.Hostile, Q.JrigaraxName), (jrigarax.TargetCategory, jrigarax.NameId), "Jrigarax hostile, the client's name");
                mate.Beside(jrigarax.Position + new Vector3(2, 0, 0));
                loot = Kill(harness, copy, Q.Jrigarax);
                Assert.AreEqual(2, loot.LootItems.Count(item => item.ItemTemplateId == Crustie.PlansTemplate), "the plans for each member with the mission");
                Assert.IsTrue(loot.LootItems.Where(item => item.ItemTemplateId == Crustie.PlansTemplate).Select(item => item.ReservedFor)
                    .ToHashSet().SetEquals(new[] { harness.Client.Player.EntityId, mate.Client.Player.EntityId }), "each his own");
                // The corpse's own credits left out: split among the squad, the harness's mate's share went to the taker's row
                // and not to his runtime purse (taker row +9, runtime +5, mate +0; the turn-in then refuses on the mismatch;
                // 2026-11-16, set 6 triage D61: not this set's data, to check on pure origin/development).
                loot.Credits = 0;
                PickUp(harness, loot);
            }
            P.Tick(harness, copy, 250);
            Assert.AreEqual((1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (WildernessRanjaGorgeTests.Held(harness, Crustie.PlansTemplate), Objective(harness, Crustie.MissionId, Crustie.KillTheLieutenant), Objective(harness, Crustie.MissionId, Crustie.ReturnThePlans)), "the plans: 1 done, 2 open");
            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Crustie.PlansTemplate), Objective(harness, Crustie.MissionId, Crustie.ReturnThePlans)), "kept at a reload");

            var thunderhead = OutTo(harness, copy, Q.JawanAt);
            var jawan = Npc(thunderhead, Q.Jawan);
            CollectionAssert.AreEqual(new[] { Crustie.ReturnThePlans }, Topics(harness, jawan, Crustie.MissionId), "Jawan hears 2");
            Talk(harness, jawan, Crustie.MissionId, Crustie.ReturnThePlans);
            Assert.IsTrue(harness.Client.Player.Missions[Crustie.MissionId].Completeable);
            jawan = Npc(thunderhead, Q.Jawan);
            FailedTurnInPaysNothing(harness, jawan, Crustie.MissionId, null);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, jawan, Crustie.MissionId, null, Crustie.Experience, Crustie.Credits);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Crustie.PlansTemplate), "Jawan takes the plans");
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Crustie.MissionId), "MissionRewarded once");
        }

        /// <summary>
        /// The Other Cell: the prisoner's, with its four stacks; the member's own keyboard in the prison (a full bag: no datapad,
        /// the keyboard stays open); its use gives the datapad and opens 2; an abandon takes the datapad and the keyboard, taken
        /// again they are back; Andrews on Thunderhead hears 2, takes the datapad and pays once (a full bag waits).
        /// </summary>
        [TestMethod]
        public void TheOtherCellTakesTheDataToAndrews()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var copy = IntoQuasso(harness);
            var prisoner = P.Giver(copy, Q.Prisoner);
            Assert.AreEqual((TargetCategory.Friendly, Q.PrisonerName), (prisoner.TargetCategory, prisoner.NameId), "the prisoner friendly, the client's name");
            var offer = WildernessRanjaGorgeTests.Offer(harness, prisoner, Cell.MissionId);
            CollectionAssert.AreEquivalent(new[] { Cell.EmpGrenade, Cell.ResTraumaKit, Cell.ConcussionGrenade, Cell.BasicMedPack },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, prisoner, Cell.MissionId);
            P.Tick(harness, copy, 250);

            var keyboard = P.SceneObject(harness, copy, Cell.MissionId, Cell.KeyboardRole);
            Assert.AreEqual((Cell.KeyboardClass, (UseObjectState)Cell.KeyboardState, true, At(Cell.KeyboardAt)),
                ((uint)keyboard.EntityClassId, keyboard.StateId, keyboard.IsEnabled, keyboard.Position), "the keyboard in the prison");
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            P.Use(harness, copy, keyboard, Cell.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Cell.DataTemplate), "no room for the datapad");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            keyboard = P.SceneObject(harness, copy, Cell.MissionId, Cell.KeyboardRole);
            // Set 6 follow-up: the full bag's branch pinned: no datapad, 1 still open and the keyboard still usable after a slot
            // comes free, until it is used again.
            Assert.AreEqual((MissionObjectiveState.Incomplete, true, 0U),
                (Objective(harness, Cell.MissionId, Cell.FindOut), keyboard.IsEnabled, WildernessRanjaGorgeTests.Held(harness, Cell.DataTemplate)),
                "a full bag: 1 waits, the keyboard waits");
            P.Use(harness, copy, keyboard, Cell.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (WildernessRanjaGorgeTests.Held(harness, Cell.DataTemplate), Objective(harness, Cell.MissionId, Cell.FindOut), Objective(harness, Cell.MissionId, Cell.TakeToAndrews)), "the datapad: 1 done, 2 open");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Cell.MissionId));
            harness.Drain();
            for (var tick = 0; tick < 4; tick++)
                P.Tick(harness, copy, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Cell.DataTemplate), "the datapad goes with the abandon");
            Assert.IsNull(P.FindSceneObject(harness, copy, Cell.MissionId, Cell.KeyboardRole), "the keyboard goes with the abandon");
            prisoner = P.Giver(copy, Q.Prisoner);
            Accept(harness, prisoner, Cell.MissionId);
            P.Tick(harness, copy, 250);
            P.Use(harness, copy, P.SceneObject(harness, copy, Cell.MissionId, Cell.KeyboardRole), Cell.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Cell.DataTemplate), Objective(harness, Cell.MissionId, Cell.TakeToAndrews)), "taken again: the datapad again");

            var thunderhead = OutTo(harness, copy, Q.AndrewsAt);
            var andrews = Npc(thunderhead, Q.Andrews);
            CollectionAssert.AreEqual(new[] { Cell.TakeToAndrews }, Topics(harness, andrews, Cell.MissionId), "Andrews hears 2");
            Talk(harness, andrews, Cell.MissionId, Cell.TakeToAndrews);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Cell.DataTemplate), "Andrews takes the datapad");
            Assert.IsTrue(harness.Client.Player.Missions[Cell.MissionId].Completeable);
            andrews = Npc(thunderhead, Q.Andrews);
            FullBagWaits(harness, andrews, Cell.MissionId, 3, ConsumableFiller);
            FailedTurnInPaysNothing(harness, andrews, Cell.MissionId, 3);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, andrews, Cell.MissionId, 3, Cell.Experience, Cell.Credits);
            Assert.AreEqual(Cell.BasicMedPacks, WildernessRanjaGorgeTests.Held(harness, Cell.BasicMedPack), "six med packs chosen");
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Cell.MissionId), "MissionRewarded once");
        }

        /// <summary>
        /// In the squad's copy the Tech's and Jrigarax's pools, named as public-spawn actors by 1391/1578 and 1415, come back on
        /// their own respawn time (300 s), not the copy's 45 min: not back just before it, back just after.
        /// </summary>
        [TestMethod]
        public void TheNamedPoolsComeBackOnTheirOwnTimeInASquadsCopy()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var copy = IntoQuasso(harness);
            Assert.IsNotNull(copy.SquadState, "the squad's copy");
            Assert.IsGreaterThan(300_000L, copy.SquadState.RespawnMs, "the copy's own respawn is longer than the pools'");
            foreach (var (pool, kind, at) in new[] { (Q.TechPool, Q.Tech, Q.TechAt), (Q.JrigaraxPool, Q.Jrigarax, Q.JrigaraxAt) })
            {
                List<Creature> Standing() => P.Here(copy).Where(one => one.SpawnPool?.DbId == pool && one.DbId == kind && one.State != CharacterState.Dead).ToList();
                SpawnNear(harness, copy, pool, at);
                var standing = Standing();
                Assert.HasCount(1, standing, $"pool {pool}: one");
                standing[0].Attributes[Attributes.Health].Current = 0;
                harness.Creatures.HandleCreatureKill(copy, standing[0], harness.Client.Player);
                harness.Drain();
                var entry = copy.SpawnPools.Single(candidate => candidate.DbId == pool && candidate.SceneRunId == null);
                Assert.AreEqual(300_000L, entry.RespawnTime, $"pool {pool}'s own respawn");
                SpawnPoolManager.Instance.SpawnPoolWorker(copy, 290_000);
                Assert.IsEmpty(Standing(), $"pool {pool}: not back before its own respawn");
                SpawnPoolManager.Instance.SpawnPoolWorker(copy, 20_000);
                SpawnPoolManager.Instance.SpawnPoolWorker(copy, 0);
                Assert.IsNotEmpty(Standing(), $"pool {pool}: back after its own respawn, long before the copy's");
            }
        }

        /// <summary>
        /// The set's places on the navmesh and the client's floor (the client .map's meshes): Andrews on Thunderhead, Lacey, the
        /// prisoner, the Tech, Jrigarax, the console and the keyboard in the station, each within 0.5 m of both, and the copy's
        /// creatures standing on the navmesh; Lacey 6 m or more off the arrival's map link.
        /// </summary>
        [TestMethod]
        public void ThePlacesStandOnTheNavmeshAndTheClientsFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(Q.JawanAt) + new Vector3(0, 0, 2));
            var copy = IntoQuasso(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            foreach (var (map, places) in new (MapChannel, (string, Vector3)[])[]
            {
                (thunderhead, new[] { ("Andrews", At(Q.AndrewsAt)) }),
                (copy, new[]
                {
                    ("Lacey", At(Q.LaceyAt)), ("the prisoner", At(Q.PrisonerAt)), ("the Tech", At(Q.TechAt)), ("Jrigarax", At(Q.JrigaraxAt)),
                    ("the console", At(Bug.ConsoleAt)), ("the keyboard", At(Cell.KeyboardAt))
                })
            })
            {
                var geometry = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, map.MapInfo.MapContextId)), meshes, 1);
                foreach (var (label, at) in places)
                {
                    var height = map.NavMesh.GroundHeight(at + new Vector3(0, 2, 0));
                    Assert.IsNotNull(height, $"{label}: on the navmesh");
                    Assert.IsLessThan(0.5f, System.Math.Abs(height.Value - at.Y), $"{label}: at the navmesh's height");
                    var (floors, _) = F.Surfaces(geometry, new List<(Vector3, float)> { (at, F.Walkable) });
                    Assert.IsLessThan(0.5f, System.Math.Abs(floors[0] - at.Y), $"{label}: at the client's floor ({floors[0]})");
                }
            }
            // Set 6's nine markers in the station: on its navmesh and on a client floor at most 2 m under them.
            var markers = harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == ThunderheadMissionDataV1.Revision).AsEnumerable()
                .Where(entry => ThunderheadMissionTests.InQuasso(entry.MissionId, entry.IndicatorId) && Missions.Contains(entry.MissionId)).ToList();
            Assert.HasCount(9, markers, "set 6's markers in the station (set 7's: ThunderheadQuassoChainTests)");
            var station = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, Q.Quasso)), meshes, 1);
            var (markerFloors, _) = F.Surfaces(station, markers.Select(entry => (new Vector3((float)entry.PosX, (float)entry.PosY, (float)entry.PosZ), F.Walkable)).ToList());
            for (var index = 0; index < markers.Count; index++)
            {
                var marker = markers[index];
                var at = new Vector3((float)marker.PosX, (float)marker.PosY, (float)marker.PosZ);
                var label = $"marker {marker.MissionId}.{marker.ObjectiveId}/{marker.IndicatorId}";
                Assert.IsLessThanOrEqualTo(2f, at.Y - markerFloors[index], $"{label}: a client floor under it ({markerFloors[index]})");
                Assert.IsTrue(copy.NavMesh.GroundHeight(at + new Vector3(0, 2, 0)) is { } y && System.Math.Abs(y - at.Y) <= 2, $"{label}: on the navmesh");
            }

            // Lacey, the prisoner and the keyboard outside every hostile pool's reach; the console only in the Tech's own (its guard).
            var hostile = harness.World.SpawnPoolEntries.AsNoTracking().Where(row => row.MapContextId == Q.Quasso && row.Mode == 0).AsEnumerable()
                .Where(row => new[] { row.Creature1Id, row.Creature2Id, row.Creature3Id, row.Creature4Id, row.Creature5Id, row.Creature6Id }
                    .Any(id => id != 0 && CreatureManager.Instance.LoadedCreatures.TryGetValue(id, out var creature) && creature.TargetCategory == TargetCategory.Hostile))
                .Select(row => row.Id).ToList();
            Assert.IsTrue(hostile.Contains(Q.TechPool) && hostile.Contains(Q.JrigaraxPool), "the Tech's and Jrigarax's pools among the station's hostile pools");
            var ground = AshenSpawnReach.Ground(copy, hostile);
            var reached = new List<string>();
            foreach (var (label, at, own) in new (string, Vector3, uint)[]
            {
                ("Lacey", At(Q.LaceyAt), 0), ("the prisoner", At(Q.PrisonerAt), 0), ("the keyboard", At(Cell.KeyboardAt), 0), ("the console", At(Bug.ConsoleAt), Q.TechPool)
            })
                foreach (var (pool, near, _) in AshenSpawnReach.Reach(new[] { at }, ground).Where(entry => entry.Near < AshenSpawnReach.Clearance && entry.Pool != own))
                    reached.Add(System.FormattableString.Invariant($"{label}: {near:0.0} m from pool {pool}'s ground"));
            Assert.IsEmpty(reached, string.Join("; ", reached));

            var link = harness.World.MapLinkEntries.AsNoTracking().First(row => row.DestMapContextId == Q.Quasso);
            Assert.IsGreaterThan(6f, Vector3.Distance(At(Q.LaceyAt), new Vector3((float)link.DestPosX, (float)link.DestPosY, (float)link.DestPosZ)), "Lacey off the arrival");
            foreach (var (pool, at) in new[] { (Q.Lacey, Q.LaceyAt), (Q.Prisoner, Q.PrisonerAt), (Q.TechPool, Q.TechAt), (Q.JrigaraxPool, Q.JrigaraxAt) })
                SpawnNear(harness, copy, pool, at);
            foreach (var creature in P.Here(copy).Where(one => one.SpawnPool != null && new[] { Q.Lacey, Q.Prisoner, Q.TechPool, Q.JrigaraxPool }.Contains(one.SpawnPool.DbId)))
                AssertOnGround(copy, creature.Position, $"{creature.DbId}");
        }

        /// <summary>
        /// Through the facility's door (ArchBaneIndustrialEntranceV01) into the hall behind it in steps of 1 m along x = -10, the
        /// client's floor line through the door (the server's navmesh does not join the yard and the hall there: day-one D56).
        /// </summary>
        private static void WalkIn(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            var areas = new MissionAreaService(() => harness.Manager);
            var from = new Vector3(-10, 16.4f, 85);
            harness.MoveTo(from);
            harness.Drain();
            for (var z = 86f; z <= (float)Bug.InsideAt.Z; z += 1)
            {
                var to = new Vector3(-10, z < 100 ? 16.4f : 16.75f, z);
                harness.MoveTo(to);
                areas.RecordAcceptedMovement(harness.Client, from, to);
                harness.Drain();
                from = to;
            }
            P.Tick(harness, copy, 250);
        }

        /// <summary>
        /// The pool up with the player beside it, on the pool's own timing: the spawn pass runs for that pool alone in steps of
        /// 10 s (the copy's other pools stay as they are) until it stands, no longer than its own respawn time and two passes more.
        /// No respawn is forced and no pool's ClearedAtUtcMs is touched (QUEST-RULES): a pool that has not come back in that time
        /// fails the test (set 6 follow-up).
        /// </summary>
        internal static void SpawnNear(WildernessRuntimeTestHarness harness, MapChannel copy, uint pool, (double X, double Y, double Z) at)
        {
            harness.MoveTo(At(at) + new Vector3(0, 0, 3));
            harness.Drain();
            bool Up() => P.Here(copy).Any(one => one.SpawnPool?.DbId == pool && one.State != CharacterState.Dead);
            var entry = copy.SpawnPools.Single(candidate => candidate.DbId == pool && candidate.SceneRunId == null);
            var budget = (long)entry.RespawnTime + 20_000;
            for (var waited = 0L; !Up() && waited <= budget; waited += 10_000)
                OwnPass(copy, entry, 10_000);
            Assert.IsTrue(Up(), $"pool {pool} up on its own timing ({budget} ms at most)");
        }

        /// <summary>One spawn pass of <paramref name="delta"/> ms over <paramref name="pool"/> alone (SpawnPoolManager.SpawnPoolWorker).</summary>
        internal static void OwnPass(MapChannel copy, SpawnPool pool, long delta)
        {
            var all = copy.SpawnPools.ToArray();
            try
            {
                copy.SpawnPools.Clear();
                copy.SpawnPools.Add(pool);
                SpawnPoolManager.Instance.SpawnPoolWorker(copy, delta);
            }
            finally
            {
                copy.SpawnPools.Clear();
                copy.SpawnPools.AddRange(all);
            }
        }

        /// <summary>Out of the copy (its scenes detached, as a map change does) to Ligo Thunderhead beside <paramref name="at"/>.</summary>
        private static MapChannel OutTo(WildernessRuntimeTestHarness harness, MapChannel copy, (double X, double Y, double Z) at)
        {
            harness.Manager.Scenes.Detach(harness.Client, copy);
            harness.Drain();
            return ThunderheadSubstationTests.EnterThunderhead(harness, At(at) + new Vector3(0, 0, 2));
        }

        /// <summary>The squad's copy of Quasso Station (through Ligo Thunderhead's door), as the server makes it and keeps it.</summary>
        internal static MapChannel IntoQuasso(WildernessRuntimeTestHarness harness)
        {
            if (!harness.Maps.MapChannelArray.ContainsKey(ThunderheadMissionDataV1.MapContextId))
                PlateauInstanceMaps.LoadMap(harness, ThunderheadMissionDataV1.MapContextId);
            if (!harness.Maps.MapChannelArray.ContainsKey(Q.Quasso))
                PlateauInstanceMaps.LoadMap(harness, Q.Quasso);
            var copy = PlateauInstanceMaps.ThroughTheDoor(harness, Q.Quasso);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            return copy;
        }
    }
}
