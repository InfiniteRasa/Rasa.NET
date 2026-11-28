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
    using static MarshesPaludosTests;
    using C = ThunderheadQuassoChainNpcsV1;
    using Q = ThunderheadQuassoNpcsV1;
    using Bug = ThunderheadBugEmV1;
    using Help = ThunderheadHelpBugEmV1;
    using Pads = ThunderheadExplosiveReinforcementsV1;
    using Jugs = ThunderheadStoppingTheUnstoppableV1;
    using Sweep = ThunderheadBarracksSweepV1;
    using Troops = ThunderheadMissingTroopsV1;
    using P = MarshesPreoDasTests;
    using E = MarshesEscortsTests;
    using F = MarshesClientFloorTests;
    using QT = ThunderheadQuassoTests;

    /// <summary>
    /// Thunderhead set 7 played through on the harness, in the squad's copy of Quasso Station (2105): Headquarters' radio chain
    /// after Bug Em, each offered by radio on arrival once the one before is done and on the one before's reward, and turned in
    /// by radio: Explosive Reinforcements (the Generator Control Panel), Stopping the Unstoppable (the warehouses' Juggernauts or
    /// their Kill Switches), Barracks Sweep (the four stasis rooms, or the poison in the vents), Missing Troops (the cells, Lt.
    /// Brown's Kill Switch or his escort to Lacey). The client's ids are pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadQuassoChainTests
    {
        private const uint MissionItemFiller = 11519;      // as ThunderheadQuassoTests (inventory category 4)

        private static readonly uint[] Chain = { Pads.MissionId, Jugs.MissionId, Sweep.MissionId, Troops.MissionId };

        private static Vector3 At((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);
        private static Vector3 At(Rasa.Missions.Scenes.ScenePosition at) => new(at.X, at.Y, at.Z);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// On arrival in the station the radio offers none of the chain before Bug Em; after Bug Em 1411 only; after each, the next
        /// only. Help Bug Em (1578) alone does not open it (1411 requires 1391: a deviation, D67).
        /// </summary>
        [TestMethod]
        public void TheChainIsOfferedByRadioOneAfterAnother()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            QT.IntoQuasso(harness);
            CollectionAssert.AreEquivalent(new uint[0], Offered(harness), "nothing before Bug Em");
            ThunderheadSubstationTests.SeedCompleted(harness, Help.MissionId);
            CollectionAssert.AreEquivalent(new uint[0], Offered(harness), "not after Help Bug Em alone");
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId);
            CollectionAssert.AreEquivalent(new[] { Pads.MissionId }, Offered(harness), "1411 after Bug Em");
            for (var index = 0; index + 1 < Chain.Length; index++)
            {
                ThunderheadSubstationTests.SeedCompleted(harness, Chain[index]);
                CollectionAssert.AreEquivalent(new[] { Chain[index + 1] }, Offered(harness), $"{Chain[index + 1]} after {Chain[index]}");
            }
            ThunderheadSubstationTests.SeedCompleted(harness, Troops.MissionId);
            CollectionAssert.AreEquivalent(new uint[0], Offered(harness), "the chain done");
        }

        /// <summary>
        /// Explosive Reinforcements: taken by radio after Bug Em; 1 open. The member's own Generator Control Panel stands off (55),
        /// usable, under the client's name 119, by the observation room's window; its use turns it (56), closes it and completes 1:
        /// to be radioed in. A full bag waits; Headquarters pays 55,000 XP, 6,600 credits and the stack chosen once, and the radio
        /// offers Stopping the Unstoppable at once.
        /// </summary>
        [TestMethod]
        public void ExplosiveReinforcementsTurnsTheGeneratorPanel()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Pads.MissionId);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Pads.MissionId, Pads.DisableThePads), "1 open");
            var panel = P.SceneObject(harness, copy, Pads.MissionId, Pads.PanelRole);
            Assert.AreEqual((Pads.PanelClass, (UseObjectState)Pads.OffState, true, Pads.PanelName, At(Pads.PanelAt)),
                ((uint)panel.EntityClassId, panel.StateId, panel.IsEnabled, panel.NameOverrideId, panel.Position), "the panel, off, usable, named 119");
            P.Use(harness, copy, panel, Pads.UseArgument);
            P.Tick(harness, copy, 250);
            panel = P.SceneObject(harness, copy, Pads.MissionId, Pads.PanelRole);
            Assert.AreEqual((MissionObjectiveState.Completed, (UseObjectState)Pads.OnState, false, true),
                (Objective(harness, Pads.MissionId, Pads.DisableThePads), panel.StateId, panel.IsEnabled, harness.Client.Player.Missions[Pads.MissionId].Completeable),
                "the panel used: 1 done, turned and closed, to be radioed in");

            WildernessAliaBranchesTests.FillCategory(harness, 45060, 50);
            harness.FillInbox();
            var before = harness.Context.ReadRewardTotals();
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Pads.MissionId, 0, null), "no room for the stack");
            Assert.AreEqual(before, harness.Context.ReadRewardTotals(), "nothing paid");
            WildernessAliaBranchesTests.FreeOneSlot(harness, 45060);
            WildernessAliaBranchesTests.FreeOneSlot(harness, 45060);
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Pads.MissionId, 0, null), "Headquarters by radio");
            var rewarded = harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Pads.Experience, before.Credits + (int)Pads.Credits), (after.Experience, after.Credits));
            Assert.AreEqual(Pads.BasicMedPacks, WildernessRanjaGorgeTests.Held(harness, Pads.BasicMedPack), "six med packs");
            Assert.AreEqual(1, rewarded.OfType<DispenseRadioMissionPacket>().Count(packet => packet.MissionId == Jugs.MissionId), "1412 by radio");
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Pads.MissionId, 0, null), "and only once");
        }

        /// <summary>
        /// Stopping the Unstoppable: the first warehouse's two Juggernauts (pool 800039, hostile, level 45) killed: 1 done, kept at
        /// a reload; the second warehouse's Kill Switch (name 139) used: 2 done, its Juggernauts still standing (D69); the hidden 3
        /// and 4 follow: to be radioed in, and Headquarters pays once.
        /// </summary>
        [TestMethod]
        public void StoppingTheUnstoppableByTheKillsAndByTheSwitch()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId, Pads.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Jugs.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Jugs.MissionId, Jugs.FirstWarehouse), Objective(harness, Jugs.MissionId, Jugs.SecondWarehouse)), "1, 2 open");
            var visible = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Jugs.MissionId].ObjectivesList.Select(objective => objective.ObjectiveId).ToArray();
            Assert.IsFalse(visible.Contains(Jugs.Cleared) || visible.Contains(Jugs.Rewarded), "3, 4 hidden");

            QT.SpawnNear(harness, copy, C.FirstWarehousePool, C.FirstJuggernautsAt);
            var first = PoolCreatures(copy, C.FirstWarehousePool);
            Assert.HasCount((int)C.JuggernautsEach, first, "two Juggernauts in the first warehouse");
            Assert.IsTrue(first.All(one => one.DbId == C.Juggernaut && one.TargetCategory == TargetCategory.Hostile), "hostile Juggernauts 800038");
            P.Kill(harness, copy, first[0]);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Jugs.MissionId, Jugs.FirstWarehouse), "one of two: 1 open");
            P.Kill(harness, copy, first[1]);
            Cleared(harness, copy);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Jugs.MissionId, Jugs.FirstWarehouse), "both dead: 1 done");
            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Jugs.MissionId, Jugs.FirstWarehouse), "kept at a reload");
            Assert.IsFalse(harness.Client.Player.Missions[Jugs.MissionId].Completeable, "not yet");

            QT.SpawnNear(harness, copy, C.SecondWarehousePool, C.SecondJuggernautsAt);
            var kill = P.SceneObject(harness, copy, Jugs.MissionId, Jugs.SecondSwitchRole);
            Assert.AreEqual((Jugs.SwitchClass, (UseObjectState)Jugs.OffState, true, Jugs.SwitchName, At(C.SecondKillSwitchAt)),
                ((uint)kill.EntityClassId, kill.StateId, kill.IsEnabled, kill.NameOverrideId, kill.Position), "the second Kill Switch");
            P.Use(harness, copy, kill, Jugs.UseArgument);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Completed, true),
                (Objective(harness, Jugs.MissionId, Jugs.SecondWarehouse), Objective(harness, Jugs.MissionId, Jugs.Cleared), Objective(harness, Jugs.MissionId, Jugs.Rewarded),
                    harness.Client.Player.Missions[Jugs.MissionId].Completeable), "the switch: 2 done, 3 and 4 follow, to be radioed in");
            Assert.HasCount((int)C.JuggernautsEach, PoolCreatures(copy, C.SecondWarehousePool), "the second warehouse's Juggernauts still stand (D69)");
            var before = harness.Context.ReadRewardTotals();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Jugs.MissionId, 0, null), "Headquarters by radio");
            harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Jugs.Experience, before.Credits + (int)Jugs.Credits), (after.Experience, after.Credits));
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Jugs.MechLegs), "the legs chosen");
        }

        /// <summary>
        /// Barracks Sweep, room by room: 1-4 open, 5 open (not required), 6 waiting, 7 and 8 hidden; the receptor stands closed.
        /// Each room's pool (Room 01-03 upstream's 531756, 531755, 531754, Room 04 the new 800041) dead at once completes its room;
        /// three rooms leave the mission open; the fourth completes 7 and 8: to be radioed in, without the poison.
        /// </summary>
        [TestMethod]
        public void BarracksSweepKillsTheFourRooms()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId, Pads.MissionId, Jugs.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Sweep.MissionId);
            foreach (var room in Sweep.Rooms.Append(Sweep.FindThePoison))
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Sweep.MissionId, room), $"{room} open");
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Sweep.MissionId, Sweep.UseThePoison), "6 waits");
            var receptor = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.ReceptorRole);
            Assert.AreEqual((false, Sweep.PoisonTemplate, Sweep.ReceptorName), (receptor.IsEnabled, receptor.Lock?.KeyItemTemplateId ?? 0, receptor.NameOverrideId), "the receptor closed, locked to the poison");
            for (var index = 0; index < Sweep.Rooms.Length; index++)
            {
                var pool = Sweep.RoomPools[index];
                var entry = copy.SpawnPools.Single(candidate => candidate.DbId == pool && candidate.SceneRunId == null);
                QT.SpawnNear(harness, copy, pool, (entry.Position.X, entry.Position.Y, entry.Position.Z));
                var guards = PoolCreatures(copy, pool);
                Assert.IsNotEmpty(guards, $"room {index + 1}'s Thrax");
                foreach (var guard in guards)
                    P.Kill(harness, copy, guard);
                Cleared(harness, copy);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Sweep.MissionId, Sweep.Rooms[index]), $"room {index + 1} done");
                if (index + 1 < Sweep.Rooms.Length)
                    Assert.IsFalse(harness.Client.Player.Missions[Sweep.MissionId].Completeable, "not yet");
            }
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, true),
                (Objective(harness, Sweep.MissionId, Sweep.Swept), Objective(harness, Sweep.MissionId, Sweep.Rewarded), harness.Client.Player.Missions[Sweep.MissionId].Completeable),
                "the four rooms: 7 and 8 done, to be radioed in");
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Sweep.MissionId, 0, null), "Headquarters by radio");
        }

        /// <summary>
        /// Set 7 follow-up: in the squad's copy the warehouses' and the stasis rooms' pools, named by 1412's and 1413's scenes, come
        /// back on their own respawn time, not the copy's 45 min: a room cleared before the accept (set 6's 1415 route clears rooms
        /// 01 and 02) is back for the mission. Each pool killed out: not back just before its own respawn time, back just after.
        /// </summary>
        [TestMethod]
        public void TheRoomPoolsComeBackOnTheirOwnTimeInASquadsCopy()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            Assert.IsGreaterThan(1_200_000L, copy.SquadState.RespawnMs, "the copy's own respawn is longer than the pools'");
            foreach (var pool in Sweep.RoomPools.Concat(new[] { C.FirstWarehousePool, C.SecondWarehousePool }))
            {
                var entry = copy.SpawnPools.Single(candidate => candidate.DbId == pool && candidate.SceneRunId == null);
                QT.SpawnNear(harness, copy, pool, (entry.Position.X, entry.Position.Y, entry.Position.Z));
                foreach (var one in PoolCreatures(copy, pool))
                {
                    one.Attributes[Attributes.Health].Current = 0;
                    harness.Creatures.HandleCreatureKill(copy, one, harness.Client.Player);
                }
                harness.Drain();
                Assert.IsEmpty(PoolCreatures(copy, pool), $"pool {pool} killed out");
                Assert.IsLessThan(copy.SquadState.RespawnMs, (long)entry.RespawnTime, $"pool {pool}'s own respawn under the copy's");
                QT.OwnPass(copy, entry, (long)entry.RespawnTime - 10_000);
                Assert.IsEmpty(PoolCreatures(copy, pool), $"pool {pool}: not back before its own respawn");
                QT.OwnPass(copy, entry, 20_000);
                QT.OwnPass(copy, entry, 0);
                Assert.IsNotEmpty(PoolCreatures(copy, pool), $"pool {pool}: back after its own respawn, long before the copy's");
            }
        }

        /// <summary>
        /// Set 7 follow-up: the receptor's lock is the poison's (KeyItemTemplateId). With the poison taken (5 done, 6 open, the
        /// receptor usable) and then gone from the bag, a use is refused: the receptor stays off and usable, 6 stays open; the
        /// poison back, the same use goes through (the refusal was the lock's).
        /// </summary>
        [TestMethod]
        public void TheReceptorRefusesAUseWithoutThePoison()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId, Pads.MissionId, Jugs.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Sweep.MissionId);
            P.Use(harness, copy, P.SceneObject(harness, copy, Sweep.MissionId, Sweep.PoisonRole), Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            var receptor = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.ReceptorRole);
            Assert.AreEqual((MissionObjectiveState.Incomplete, true, Sweep.PoisonTemplate), (Objective(harness, Sweep.MissionId, Sweep.UseThePoison), receptor.IsEnabled, receptor.Lock?.KeyItemTemplateId ?? 0),
                "6 open, the receptor usable, locked to the poison");
            Assert.IsTrue(receptor.Lock.IsLockedIn(receptor.StateId), "locked in its off state");
            // The poison is a protected mission item: its bag slot is emptied by hand to stand for a bag without it, given back after.
            var bag = harness.Client.Player.Inventory.PersonalInventory;
            var slot = bag.FindIndex(id => id != 0 && EntityManager.Instance.GetItem(id)?.ItemTemplate?.ItemTemplateId == Sweep.PoisonTemplate);
            Assert.IsGreaterThanOrEqualTo(0, slot, "the poison in the bag");
            var poison = bag[slot];
            bag[slot] = 0;
            harness.MoveTo(receptor.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, copy, receptor, Sweep.UseArgument, recovers: false);
            P.Tick(harness, copy, 250);
            receptor = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.ReceptorRole);
            Assert.AreEqual(((UseObjectState)Sweep.OffState, true, MissionObjectiveState.Incomplete),
                (receptor.StateId, receptor.IsEnabled, Objective(harness, Sweep.MissionId, Sweep.UseThePoison)), "refused without the poison");
            bag[slot] = poison;
            P.Use(harness, copy, receptor, Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, 0U), (Objective(harness, Sweep.MissionId, Sweep.UseThePoison), WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate)),
                "with the poison: 6 done, the poison taken");
        }

        /// <summary>The copy's spawn pass tells its players the pools that died since the last (SpawnPoolClearedProgress.Announce).</summary>
        private static void Cleared(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            Rasa.Managers.SpawnPoolClearedProgress.Announce(copy);
            harness.Drain();
        }

        /// <summary>
        /// Barracks Sweep, by the poison: the receptor refuses a use before the poison (closed); the infirmary's Experimental Bane
        /// Poison (name 124) gives 97542 (a full bag refuses it), completes 5 and opens 6, the receptor usable; its use in the
        /// tunnels takes the poison, completes 6 and with it 1-4, 7 and 8: to be radioed in, no Thrax killed. An abandon with the
        /// poison held takes it.
        /// </summary>
        [TestMethod]
        public void BarracksSweepPoisonsTheVents()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId, Pads.MissionId, Jugs.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Sweep.MissionId);
            var receptor = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.ReceptorRole);
            P.Use(harness, copy, receptor, Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Inactive, MissionObjectiveState.Incomplete), (Objective(harness, Sweep.MissionId, Sweep.UseThePoison), Objective(harness, Sweep.MissionId, Sweep.Room1)),
                "a use before the poison: nothing");

            var poison = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.PoisonRole);
            Assert.AreEqual((Sweep.ObjectClass, (UseObjectState)Sweep.OffState, true, Sweep.PoisonName, At(C.PoisonAt)),
                ((uint)poison.EntityClassId, poison.StateId, poison.IsEnabled, poison.NameOverrideId, poison.Position), "the poison, usable, named 124");
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            P.Use(harness, copy, poison, Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate), Objective(harness, Sweep.MissionId, Sweep.FindThePoison)),
                "a full bag: no poison, 5 open");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            poison = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.PoisonRole);
            P.Use(harness, copy, poison, Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            receptor = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.ReceptorRole);
            Assert.AreEqual((1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, true),
                (WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate), Objective(harness, Sweep.MissionId, Sweep.FindThePoison), Objective(harness, Sweep.MissionId, Sweep.UseThePoison), receptor.IsEnabled),
                "the poison: 5 done, 6 open, the receptor usable");
            P.ReloadAndRecover(harness, copy);
            receptor = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.ReceptorRole);
            Assert.AreEqual((1U, true), (WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate), receptor.IsEnabled), "after a reload: the poison held, the receptor usable");
            P.Use(harness, copy, receptor, Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            foreach (var room in Sweep.Rooms)
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Sweep.MissionId, room), $"room {room} by the poison");
            Assert.AreEqual((MissionObjectiveState.Completed, 0U, true),
                (Objective(harness, Sweep.MissionId, Sweep.UseThePoison), WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate), harness.Client.Player.Missions[Sweep.MissionId].Completeable),
                "the vents poisoned: 6 done, the poison taken, to be radioed in");
            var before = harness.Context.ReadRewardTotals();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Sweep.MissionId, 0, null), "Headquarters by radio");
            harness.Drain();
            Assert.AreEqual(before.Experience + Sweep.Experience, harness.Context.ReadRewardTotals().Experience);
        }

        /// <summary>Barracks Sweep abandoned with the poison held: the poison goes; taken again, the poison stands again.</summary>
        [TestMethod]
        public void BarracksSweepAbandonedTakesThePoison()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId, Pads.MissionId, Jugs.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Sweep.MissionId);
            P.Use(harness, copy, P.SceneObject(harness, copy, Sweep.MissionId, Sweep.PoisonRole), Sweep.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate), "the poison");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Sweep.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Sweep.PoisonTemplate), "the poison goes with the abandon");
            TakeByRadio(harness, Sweep.MissionId);
            P.Tick(harness, copy, 250);
            var poison = P.SceneObject(harness, copy, Sweep.MissionId, Sweep.PoisonRole);
            Assert.AreEqual(((UseObjectState)Sweep.OffState, true, MissionObjectiveState.Incomplete),
                (poison.StateId, poison.IsEnabled, Objective(harness, Sweep.MissionId, Sweep.FindThePoison)), "taken again: the poison stands, 5 open");
        }

        /// <summary>
        /// Missing Troops, the Kill Switch: 1-3 open, 4-7 waiting, 8 and 9 hidden; the member's own Lt. Brown (800042, friendly) in
        /// his cell, the Kill Switch and the Cell Door Control closed. The cells' areas, walked in steps of 1 m, complete 1, 2, 3; 3
        /// opens 4, 5 and 6 and makes both usable. The Kill Switch: 5 and 4 done, Brown falls (killed by nobody), 6 fails, the door
        /// control goes; 8 and 9 follow: to be radioed in, and Headquarters pays once.
        /// </summary>
        [TestMethod]
        public void MissingTroopsEndsLtBrownAtTheKillSwitch()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = IntoTheCells(harness);
            var kill = P.SceneObject(harness, copy, Troops.MissionId, Troops.KillSwitchRole);
            Assert.AreEqual((Troops.ObjectClass, (UseObjectState)Troops.OffState, true, Troops.KillSwitchName), ((uint)kill.EntityClassId, kill.StateId, kill.IsEnabled, kill.NameOverrideId), "the Kill Switch usable");
            P.Use(harness, copy, kill, Troops.UseArgument);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Failed, MissionObjectiveState.Inactive),
                (Objective(harness, Troops.MissionId, Troops.KillSwitch), Objective(harness, Troops.MissionId, Troops.HelpBrown), Objective(harness, Troops.MissionId, Troops.OpenCell),
                    Objective(harness, Troops.MissionId, Troops.ToLacey)), "the switch: 5 and 4 done, 6 failed, 7 waits");
            Assert.IsNull(E.SceneCreature(harness, copy, Troops.MissionId, Troops.BrownRole), "Brown falls");
            Assert.IsNull(P.FindSceneObject(harness, copy, Troops.MissionId, Troops.CellDoorRole), "the door control goes");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, true),
                (Objective(harness, Troops.MissionId, Troops.Found), Objective(harness, Troops.MissionId, Troops.Rewarded), harness.Client.Player.Missions[Troops.MissionId].Completeable),
                "8 and 9 follow: to be radioed in");
            var before = harness.Context.ReadRewardTotals();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Troops.MissionId, 0, null), "Headquarters by radio");
            harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Troops.Experience, before.Credits + (int)Troops.Credits), (after.Experience, after.Credits));
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Troops.MissionId, 0, null), "and only once");
        }

        /// <summary>
        /// Missing Troops, the escort: the Cell Door Control opens the cell: 6 done, 5 fails, the Kill Switch goes, Brown follows the
        /// player, 7 opens; 4 still open. The player at Lacey (her area, in steps of 1 m from the arrival tunnel): 7 and 4 done,
        /// Brown falls; 8 and 9 follow: to be radioed in.
        /// </summary>
        [TestMethod]
        public void MissingTroopsTakesLtBrownToLacey()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = IntoTheCells(harness);
            var door = P.SceneObject(harness, copy, Troops.MissionId, Troops.CellDoorRole);
            Assert.AreEqual((Troops.ObjectClass, true, Troops.CellDoorName), ((uint)door.EntityClassId, door.IsEnabled, door.NameOverrideId), "the Cell Door Control usable");
            P.Use(harness, copy, door, Troops.UseArgument);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Failed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Troops.MissionId, Troops.OpenCell), Objective(harness, Troops.MissionId, Troops.KillSwitch), Objective(harness, Troops.MissionId, Troops.ToLacey),
                    Objective(harness, Troops.MissionId, Troops.HelpBrown)), "the cell open: 6 done, 5 failed, 7 open, 4 open");
            Assert.IsNull(P.FindSceneObject(harness, copy, Troops.MissionId, Troops.KillSwitchRole), "the Kill Switch goes");
            var brown = E.Follower(harness, copy, Troops.MissionId, Troops.BrownRole);
            Assert.AreEqual((C.Brown, TargetCategory.Friendly), (brown.DbId, brown.TargetCategory), "Brown follows");
            Assert.AreEqual((7f, 2f), (brown.RunSpeed, brown.WalkSpeed), "Brown runs and walks as every escort (Harris' 0/0 would stop him short)");
            Assert.IsFalse(harness.Client.Player.Missions[Troops.MissionId].Completeable, "not yet");

            var lacey = At(Q.LaceyAt);
            Step(harness, copy, lacey + new Vector3(0, 0, -(float)Troops.LaceyRadius - 6), lacey);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, true),
                (Objective(harness, Troops.MissionId, Troops.ToLacey), Objective(harness, Troops.MissionId, Troops.HelpBrown), harness.Client.Player.Missions[Troops.MissionId].Completeable),
                "at Lacey: 7 and 4 done, to be radioed in");
            Assert.IsNull(E.SceneCreature(harness, copy, Troops.MissionId, Troops.BrownRole), "Brown falls (he does not survive anyway)");
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Troops.MissionId, 0, null), "Headquarters by radio");
        }

        /// <summary>
        /// Play follow-up (to-fix row 27): Missing Troops, the escort, Brown killed on the way by one of the station's foes (a
        /// Juggernaut): his defeat is the scene's (a defeated-quasso-lt-brown message, handled, its defeat sequence), no living Brown
        /// follows; nothing else changes: 7 and 4 stay open, the mission is not yet to be radioed in.
        /// </summary>
        [TestMethod]
        public void MissingTroopsLtBrownKilledOnTheWayIsTheScenesDefeat()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = IntoTheCells(harness);
            BrownKilledOnTheWay(harness, copy);
        }

        /// <summary>
        /// Play follow-up (to-fix row 27): after Brown fell on the way, the player walks on to Lacey (her area, in steps of 1 m, his
        /// body gone): 7 and 4 done, 8 and 9 follow, to be radioed in; Headquarters pays once.
        /// </summary>
        [TestMethod]
        public void MissingTroopsWalksOnToLaceyAfterLtBrownFell()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = IntoTheCells(harness);
            BrownKilledOnTheWay(harness, copy);
            P.Tick(harness, copy, 1000);
            P.Tick(harness, copy, 1000);

            var lacey = At(Q.LaceyAt);
            Step(harness, copy, lacey + new Vector3(0, 0, -(float)Troops.LaceyRadius - 6), lacey);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Completed, true),
                (Objective(harness, Troops.MissionId, Troops.ToLacey), Objective(harness, Troops.MissionId, Troops.HelpBrown), Objective(harness, Troops.MissionId, Troops.Found),
                    Objective(harness, Troops.MissionId, Troops.Rewarded), harness.Client.Player.Missions[Troops.MissionId].Completeable),
                "at Lacey: 7 and 4 done, 8 and 9 follow, to be radioed in");
            var before = harness.Context.ReadRewardTotals();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Troops.MissionId, 0, null), "Headquarters by radio");
            harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Troops.Experience, before.Credits + (int)Troops.Credits), (after.Experience, after.Credits));
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Troops.MissionId, 0, null), "and only once");
        }

        /// <summary>The cell opened, Brown following, a few metres on the way; then a Juggernaut kills him.</summary>
        private static void BrownKilledOnTheWay(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            var door = P.SceneObject(harness, copy, Troops.MissionId, Troops.CellDoorRole);
            P.Use(harness, copy, door, Troops.UseArgument);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Troops.MissionId, Troops.ToLacey), "7 open");
            var brown = E.Follower(harness, copy, Troops.MissionId, Troops.BrownRole);
            Step(harness, copy, At(C.BrownAt), At(Troops.PrisonAt));
            P.Tick(harness, copy, 250);

            var foe = harness.Creatures.CreateCreature(C.Juggernaut, null);
            Assert.IsNotNull(foe, "a Juggernaut");
            Assert.AreEqual(TargetCategory.Hostile, foe.TargetCategory, "a foe");
            brown.Attributes[Attributes.Health].Current = 0;
            harness.Creatures.HandleCreatureKill(copy, brown, foe);
            P.Tick(harness, copy, 250);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(CharacterState.Dead, brown.State, "Brown killed");

            using (var unit = harness.Context.CreateChar())
            {
                var run = unit.CharacterMissions.Runtime.Scenes(harness.Client.Player.Id, Troops.MissionId).Single();
                var messages = unit.CharacterMissions.Runtime.Messages(run.RunId).Where(message => message.OperationKey == $"defeated-{Troops.BrownRole}").ToList();
                Assert.AreEqual("Handled", messages.SingleOrDefault()?.Status, "his defeat is the scene's: defeated-quasso-lt-brown handled");
                Assert.AreEqual(ThunderheadPlayFollowUpV1.BrownDownSequence, messages.Single().SequenceId, "his defeat sequence");
                Assert.AreEqual("Defeated", unit.CharacterMissions.Runtime.ActorStates(run.RunId).Single(actor => actor.ActorRole == Troops.BrownRole).Outcome, "Brown defeated");
            }
            Assert.IsNull(E.SceneCreature(harness, copy, Troops.MissionId, Troops.BrownRole), "no living Brown follows");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete, MissionObjectiveState.Completed, MissionObjectiveState.Failed),
                (Objective(harness, Troops.MissionId, Troops.ToLacey), Objective(harness, Troops.MissionId, Troops.HelpBrown), Objective(harness, Troops.MissionId, Troops.OpenCell),
                    Objective(harness, Troops.MissionId, Troops.KillSwitch)), "7 and 4 still open, 6 done, 5 failed");
            Assert.IsFalse(harness.Client.Player.Missions[Troops.MissionId].Completeable, "not yet");
        }

        /// <summary>
        /// The set's places on the navmesh and the client's floor (the client .map's meshes) in the station, each within 0.5 m of
        /// both: the panel, the four Kill Switches and controls, the poison, the receptor, Brown, the cells, the Juggernauts' and
        /// Room 04's pools; set 7's twenty markers on the navmesh and over a client floor at most 2 m under them; the objects
        /// outside every hostile pool's reach but the one they guard (none for the cells' controls and the panel).
        /// </summary>
        [TestMethod]
        public void ThePlacesStandOnTheNavmeshAndTheClientsFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var station = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, Q.Quasso)), meshes, 1);
            var places = Places();
            foreach (var (label, at, _) in places)
            {
                var height = copy.NavMesh.GroundHeight(at + new Vector3(0, 2, 0));
                Assert.IsNotNull(height, $"{label}: on the navmesh");
                Assert.IsLessThan(0.5f, System.Math.Abs(height.Value - at.Y), $"{label}: at the navmesh's height ({height})");
                var (floors, _) = F.Surfaces(station, new List<(Vector3, float)> { (at, F.Walkable) });
                Assert.IsLessThan(0.5f, System.Math.Abs(floors[0] - at.Y), $"{label}: at the client's floor ({floors[0]})");
            }
            var markers = harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == ThunderheadMissionDataV1.Revision && Chain.Contains(entry.MissionId)).ToList();
            Assert.HasCount(20, markers, "set 7's markers");
            Assert.IsTrue(markers.All(entry => ThunderheadMissionTests.InQuasso(entry.MissionId, entry.IndicatorId)), "all in the station");
            var (markerFloors, _) = F.Surfaces(station, markers.Select(entry => (new Vector3((float)entry.PosX, (float)entry.PosY, (float)entry.PosZ), F.Walkable)).ToList());
            for (var index = 0; index < markers.Count; index++)
            {
                var marker = markers[index];
                var at = new Vector3((float)marker.PosX, (float)marker.PosY, (float)marker.PosZ);
                var label = $"marker {marker.MissionId}.{marker.ObjectiveId}/{marker.IndicatorId}";
                Assert.IsLessThanOrEqualTo(2f, at.Y - markerFloors[index], $"{label}: a client floor under it ({markerFloors[index]})");
                Assert.IsTrue(copy.NavMesh.GroundHeight(at + new Vector3(0, 2, 0)) is { } y && System.Math.Abs(y - at.Y) <= 2, $"{label}: on the navmesh");
            }

            var hostile = harness.World.SpawnPoolEntries.AsNoTracking().Where(row => row.MapContextId == Q.Quasso && row.Mode == 0).AsEnumerable()
                .Where(row => new[] { row.Creature1Id, row.Creature2Id, row.Creature3Id, row.Creature4Id, row.Creature5Id, row.Creature6Id }
                    .Any(id => id != 0 && CreatureManager.Instance.LoadedCreatures.TryGetValue(id, out var creature) && creature.TargetCategory == TargetCategory.Hostile))
                .Select(row => row.Id).ToList();
            Assert.IsTrue(C.Pools.All(hostile.Contains), "set 7's pools among the station's hostile pools");
            var ground = AshenSpawnReach.Ground(copy, hostile);
            var reached = new List<string>();
            foreach (var (label, at, own) in places.Where(place => place.Own != null))
                foreach (var (pool, near, _) in AshenSpawnReach.Reach(new[] { at }, ground).Where(entry => entry.Near < AshenSpawnReach.Clearance && !own.Contains(entry.Pool)))
                    reached.Add(System.FormattableString.Invariant($"{label}: {near:0.0} m from pool {pool}'s ground"));
            Assert.IsEmpty(reached, string.Join("; ", reached));
        }

        /// <summary>
        /// Set 7 follow-up (set 7 audit; to-fix rows 19 and 25's lesson): each of set 7's seven usable objects (the Generator
        /// Control Panel, the two warehouses' Kill Switches, the poison, the receptor, the prison's Kill Switch and Cell Door
        /// Control) as the World DB's scenes place them is seen by the client's own sight rule (MarshesClientFloorTests.ClientSees,
        /// with the station's statics) by a male and a female avatar from 2 and 4 m north, south, east and west, wherever a player
        /// can stand there (a client floor within 1.5 m, room for him); at least StandableSpots of the eight are standable.
        /// </summary>
        [TestMethod]
        public void EverySetSevenObjectIsSeenFromRoundIt()
        {
            const int StandableSpots = 3;
            using var harness = WildernessRuntimeTestHarness.Create();
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var station = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, Q.Quasso)), meshes, 1);
            var scenes = ThunderheadMissionTests.Scenes(harness).ToDictionary(entry => entry.MissionId, entry => entry.Scene);
            var objects = new (string Label, uint Mission, string Role)[]
            {
                ("the receptor", Sweep.MissionId, Sweep.ReceptorRole),
                ("the first warehouse's Kill Switch", Jugs.MissionId, Jugs.FirstSwitchRole), ("the second warehouse's Kill Switch", Jugs.MissionId, Jugs.SecondSwitchRole),
                ("the Generator Control Panel", Pads.MissionId, Pads.PanelRole), ("the poison", Sweep.MissionId, Sweep.PoisonRole),
                ("the prison's Kill Switch", Troops.MissionId, Troops.KillSwitchRole), ("the Cell Door Control", Troops.MissionId, Troops.CellDoorRole)
            };
            var failures = new List<string>();
            foreach (var (label, mission, role) in objects)
            {
                var place = scenes[mission].Actors[role].Position;
                var unseen = Unseen(station, new Vector3(place.X, place.Y, place.Z), out var standable);
                System.Console.WriteLine($"{label} at ({place.X}, {place.Y}, {place.Z}): {standable} standable, unseen from [{string.Join(", ", unseen)}]");
                if (standable < StandableSpots)
                    failures.Add($"{label}: only {standable} standable spots round it");
                if (unseen.Count > 0)
                    failures.Add($"{label} unseen from {string.Join(", ", unseen)}");
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>
        /// Where a male or a female avatar standing 2 or 4 m north, south, east or west of <paramref name="at"/> (on a client floor
        /// within 1.5 m, with room for him) does not see a console's body there (MarshesClientFloorTests.ClientSees; the body
        /// Capsule(0.3, 0.6) an ESTIMATE, as ThunderheadGuardTests.EveryTakingThePillsConsoleIsSeenFromRoundIt).
        /// </summary>
        internal static List<string> Unseen(Rasa.ClientData.MapGeometry geometry, Vector3 at, out int standable)
        {
            var body = new F.Capsule(0.3f, 0.6f);
            var near = F.Near(geometry, new List<Vector3> { at }, 12)[0];
            var unseen = new List<string>();
            standable = 0;
            foreach (var radius in new[] { 2f, 4f })
                foreach (var (side, step) in new[] { ("north", Vector3.UnitZ), ("south", -Vector3.UnitZ), ("east", Vector3.UnitX), ("west", -Vector3.UnitX) })
                {
                    var stand = at + step * radius;
                    if (F.FloorAt(near, stand, at.Y - 1.5f, at.Y + 1.5f) is not { } y)
                        continue;
                    var feet = stand with { Y = y };
                    if (!F.Clear(near, feet + new Vector3(0, 0.05f, 0), feet + new Vector3(0, F.HumanMale.Height, 0)))
                        continue;
                    standable++;
                    if (!F.ClientSees(near, feet, F.HumanMale, at, body, out _) || !F.ClientSees(near, feet, F.HumanFemale, at, body, out _))
                        unseen.Add($"{radius} m {side}");
                }
            return unseen;
        }

        /// <summary>
        /// Set 7 follow-up (set 7 audit): the walk from the top floor's console room (set 6's Tech, (-162, 24.77, 318)) to the
        /// second warehouse's Kill Switch on its catwalk platform and back, on the client's floor (AshenFixBTests.ClientFloorWalk:
        /// the navmesh's walk one metre at a time with the client's step and slope limits, nothing in the way).
        /// </summary>
        [TestMethod]
        public void TheConsoleRoomWalksToTheSecondKillSwitch()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var station = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, Q.Quasso)), meshes, 1);
            var there = AshenFixBTests.ClientFloorWalk(copy.NavMesh, station, At(Q.TechAt), At(C.SecondKillSwitchAt));
            var back = AshenFixBTests.ClientFloorWalk(copy.NavMesh, station, At(C.SecondKillSwitchAt), At(Q.TechAt));
            Assert.AreEqual(((string)null, (string)null), (there, back), "the console room to the second Kill Switch and back");
        }

        /// <summary>
        /// Play follow-up (real client, 2026-11-27): the play sheet's lines on the client's floor (AshenFixBTests.ClientFloorLine,
        /// half width 0.5 m), both ways. 1391's walk back down from the top floor's ramp: the line (-8, 150) -> (-10, 140) passes (the
        /// real client walked it; the corner (-10.44, 16.75, 144.48) was not reachable there from (-11.5, 16.8, 153.3), a stop the
        /// check does not reproduce). 1414's way to Brown's cell: (-361.3, 189.9) -> (-360.5, 195) -> (-359.2, 200) passes; the
        /// straight line from Sandra's cell (-359, 188) to Brown's (-359, 200) is refused within 1 m of the real client's stop at
        /// (-359.2, 190.6).
        /// </summary>
        [TestMethod]
        public void ThePlaySheetLinesPassOnTheClientsFloor()
        {
            const float HalfWidth = 0.5f;
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            using var harness = WildernessRuntimeTestHarness.Create();
            var station = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, Q.Quasso)), meshes, 1);
            Vector3 Floor(float x, float y, float z)
            {
                var at = new Vector3(x, y, z);
                var floor = F.FloorAt(F.Near(station, new List<Vector3> { at }, 3)[0], at, y - 3, y + 3);
                Assert.IsNotNull(floor, $"a client floor at {at}");
                return at with { Y = floor.Value };
            }
            string Line(params Vector3[] corners) => AshenFixBTests.ClientFloorLine(station, corners, corners[^1], null, HalfWidth);
            var down = new[] { Floor(-8f, 16.75f, 150f), Floor(-10f, 16.75f, 140f) };
            var cell = new[] { Floor(-361.3f, -47.39f, 189.9f), Floor(-360.5f, -46.8f, 195f), Floor(-359.2f, -45.51f, 200f) };
            Assert.AreEqual(((string)null, (string)null), (Line(down), Line(down.Reverse().ToArray())), "1391: (-8, 150) -> (-10, 140) and back");
            Assert.AreEqual(((string)null, (string)null), (Line(cell), Line(cell.Reverse().ToArray())), "1414: the line to Brown's cell and back");
            var straight = Line(At(C.SandraAt), At(C.BrownAt));
            Assert.IsNotNull(straight, "1414: the straight line from Sandra's cell to Brown's is refused");
            var stop = System.Text.RegularExpressions.Regex.Match(straight, @"from \((-?[\d.]+), (-?[\d.]+), (-?[\d.]+)\)");
            Assert.IsTrue(stop.Success, straight);
            var at = new Vector2(float.Parse(stop.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(stop.Groups[3].Value, System.Globalization.CultureInfo.InvariantCulture));
            Assert.IsLessThan(1f, Vector2.Distance(at, new Vector2(-359.2f, 190.6f)), $"refused near the real client's stop: {straight}");
        }

        /// <summary>
        /// Set 7's places: label, place, the hostile pools it may stand in (none: a pool's own place, not checked for reach). The
        /// poison stands in the infirmary its Thrax keep (531751); the receptor in the tunnel its Thrax keep (531749), which Room
        /// 04's Thrax also reach (800041: the navmesh's draws go through the room's floor to the tunnel 7 m below).
        /// </summary>
        private static List<(string Label, Vector3 At, uint[] Own)> Places() => new()
        {
            ("the Generator Control Panel", At(C.GeneratorPanelAt), new uint[0]),
            ("the first Kill Switch", At(C.FirstKillSwitchAt), new uint[0]), ("the second Kill Switch", At(C.SecondKillSwitchAt), new uint[0]),
            ("the poison", At(C.PoisonAt), new[] { C.PoisonGuardPool }), ("the receptor", At(C.ReceptorAt), new[] { C.ReceptorGuardPool, C.StasisRoom4Pool }),
            ("Sandra's cell", At(C.SandraAt), new uint[0]), ("Alex' cell", At(C.AlexAt), new uint[0]), ("Brown", At(C.BrownAt), new uint[0]),
            ("the prison's Kill Switch", At(C.KillSwitchAt), new uint[0]), ("the Cell Door Control", At(ThunderheadSet7FollowUpV1.CellDoorNow), new uint[0]),
            ("the first warehouse's Juggernauts", At(C.FirstJuggernautsAt), null), ("the second warehouse's Juggernauts", At(C.SecondJuggernautsAt), null),
            ("Room 04's pool", At(C.StasisRoom4PoolAt), null)
        };

        /// <summary>Missing Troops taken by radio after the chain, and the three cells walked into in steps of 1 m: 1-3 done.</summary>
        private static MapChannel IntoTheCells(WildernessRuntimeTestHarness harness)
        {
            ThunderheadSubstationTests.SeedCompleted(harness, Bug.MissionId, Pads.MissionId, Jugs.MissionId, Sweep.MissionId);
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = QT.IntoQuasso(harness);
            TakeByRadio(harness, Troops.MissionId);
            P.Tick(harness, copy, 250);
            foreach (var objective in new[] { Troops.FindSandra, Troops.FindAlex, Troops.FindBrown })
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Troops.MissionId, objective), $"{objective} open");
            foreach (var objective in new[] { Troops.HelpBrown, Troops.KillSwitch, Troops.OpenCell, Troops.ToLacey })
                Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Troops.MissionId, objective), $"{objective} waits");
            var visible = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Troops.MissionId].ObjectivesList.Select(objective => objective.ObjectiveId).ToArray();
            Assert.IsFalse(visible.Contains(Troops.Found) || visible.Contains(Troops.Rewarded), "8, 9 hidden");
            var brown = E.SceneCreature(harness, copy, Troops.MissionId, Troops.BrownRole);
            Assert.IsNotNull(brown, "Brown in his cell");
            Assert.AreEqual((C.Brown, TargetCategory.Friendly, harness.Client.Player.Id), (brown.DbId, brown.TargetCategory, brown.SpawnPool.ScenarioOwnerCharacterId), "the member's own Brown");
            foreach (var role in new[] { Troops.KillSwitchRole, Troops.CellDoorRole })
                Assert.IsFalse(P.SceneObject(harness, copy, Troops.MissionId, role).IsEnabled, $"{role} closed before 3");

            var prison = At(Troops.PrisonAt);
            foreach (var (objective, cell) in new[] { (Troops.FindSandra, At(C.SandraAt)), (Troops.FindAlex, At(C.AlexAt)), (Troops.FindBrown, At(C.BrownAt)) })
            {
                Step(harness, copy, prison, cell);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Troops.MissionId, objective), $"{objective}: at the cell");
            }
            foreach (var objective in new[] { Troops.HelpBrown, Troops.KillSwitch, Troops.OpenCell })
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Troops.MissionId, objective), $"3 done: {objective} open");
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Troops.MissionId, Troops.ToLacey), "7 waits");
            foreach (var role in new[] { Troops.KillSwitchRole, Troops.CellDoorRole })
                Assert.IsTrue(P.SceneObject(harness, copy, Troops.MissionId, role).IsEnabled, $"{role} usable after 3");
            return copy;
        }

        /// <summary>From <paramref name="from"/> to <paramref name="to"/> in steps of 1 m, each an accepted movement (MissionAreaService).</summary>
        private static void Step(WildernessRuntimeTestHarness harness, MapChannel copy, Vector3 from, Vector3 to)
        {
            var areas = new MissionAreaService(() => harness.Manager);
            harness.MoveTo(from);
            harness.Drain();
            var steps = System.Math.Max(1, (int)System.MathF.Ceiling(Vector3.Distance(from, to)));
            var at = from;
            for (var step = 1; step <= steps; step++)
            {
                var next = Vector3.Lerp(from, to, step / (float)steps);
                harness.MoveTo(next);
                areas.RecordAcceptedMovement(harness.Client, at, next);
                harness.Drain();
                at = next;
            }
            P.Tick(harness, copy, 250);
        }

        /// <summary>The living creatures of a pool in the copy (not a scene's).</summary>
        private static List<Creature> PoolCreatures(MapChannel copy, uint pool) =>
            P.Here(copy).Where(one => one.SpawnPool?.DbId == pool && one.SpawnPool.SceneRunId == null && one.State != CharacterState.Dead).ToList();

        /// <summary>The chain's missions the radio offers on arrival.</summary>
        private static uint[] Offered(WildernessRuntimeTestHarness harness)
        {
            harness.Manager.OfferArrivalMissions(harness.Client);
            return harness.Drain().OfType<DispenseRadioMissionPacket>().Select(packet => packet.MissionId).Where(Chain.Contains).Distinct().ToArray();
        }

        /// <summary>The mission offered on arrival and taken by radio (as AshenConscriptionQueenTests.TakeByRadio).</summary>
        private static void TakeByRadio(WildernessRuntimeTestHarness harness, uint mission)
        {
            Assert.IsTrue(Offered(harness).Contains(mission), $"{mission} on arrival");
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, mission), $"{mission} taken by radio");
            harness.Drain();
        }
    }
}
