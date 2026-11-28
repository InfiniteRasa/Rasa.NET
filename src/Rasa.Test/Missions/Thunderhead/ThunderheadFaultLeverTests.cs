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
    using static PlateauCampResistanceTests;
    using N = ThunderheadFaultLeverNpcsV1;
    using Wrench = ThunderheadWrenchInTheGearsV1;
    using Elim = ThunderheadProcessOfEliminationV1;
    using Proof = ThunderheadProofOfAssuranceV1;
    using Stays = ThunderheadDannersStaysV1;
    using P = MarshesPreoDasTests;
    using E = MarshesEscortsTests;
    using F = MarshesClientFloorTests;
    using QT = ThunderheadQuassoTests;
    using R = ThunderheadRivasaTests;

    /// <summary>
    /// Thunderhead set 9 played through on the harness, in the squad's copy of the Fault Lever (2103): Darren's Wrench in the
    /// Gears (the West and East hammer stations), the radio's Process of Elimination (the Atta, the secure room) and Proof of
    /// Assurance (the entrance, Danners to the Lever Control Room, the Eloh Bomb on the generator). The pads, the places and the
    /// walks on the client's floor. The client's ids are pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadFaultLeverTests
    {
        private const float HalfWidth = 0.5f;
        private static readonly float[] StartShifts = { 0, 0.37f, 0.71f };
        private const uint MissionItemFiller = 11519;      // as ThunderheadRivasaTests (inventory category 4, the keys' and the bomb's too)
        private static readonly (double X, double Y, double Z) DarrenAt = (651.1, 339.13, -493.6);

        internal static Vector3 At((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);
        internal static Vector3 At(Rasa.Missions.Scenes.ScenePosition at) => new(at.X, at.Y, at.Z);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// The new rows: Danners (creaturenamelanguage 10149) a copy of Harris' row and look, friendly, level 47, run 7 and walk 2,
        /// no package, no pool; Zlinar (10171) a copy of the Thrax Technician 531031 at level 47, hostile, alone in pool 800053
        /// (300 s) on the West station's upper ring. The six pads (class 29648, local) on 2103, each pair linked both ways.
        /// </summary>
        [TestMethod]
        public void TheNewRowsHaveTheClientsNamesAndThePadsAreLinkedInPairs()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var danners = world.CreatureEntries.AsNoTracking().Single(row => row.Id == N.Danners);
            var harris = world.CreatureEntries.AsNoTracking().Single(row => row.Id == 510008);
            Assert.AreEqual((10149U, 47U, 1U, harris.ClassId, 7U, 2U), (danners.NameId, danners.Level, danners.Faction, danners.ClassId, danners.RunSpeed, danners.WalkSpeed), "Danners");
            Assert.AreEqual(world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == 510008), world.CreatureAppearanceEntries.AsNoTracking().Count(row => row.Id == N.Danners), "Harris' look");
            Assert.AreEqual((4500, 300), (world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == N.Danners).Health, world.CreatureStatEntries.AsNoTracking().Single(row => row.Id == N.Danners).Armor), "Danners' stats");
            Assert.IsFalse(world.NpcPackageEntries.AsNoTracking().Any(row => row.Id == N.Danners || row.Id == N.Zlinar), "no package");
            Assert.IsFalse(world.SpawnPoolEntries.AsNoTracking().Any(row => row.Id == N.Danners), "Danners a scene actor");

            var zlinar = world.CreatureEntries.AsNoTracking().Single(row => row.Id == N.Zlinar);
            var technician = world.CreatureEntries.AsNoTracking().Single(row => row.Id == 531031);
            Assert.AreEqual((10171U, 47U, technician.ClassId, technician.MaxHitPoints), (zlinar.NameId, zlinar.Level, zlinar.ClassId, zlinar.MaxHitPoints), "Zlinar");
            Assert.AreNotEqual(1U, zlinar.Faction, "Zlinar is not friendly");
            var pool = world.SpawnPoolEntries.AsNoTracking().Single(row => row.Id == N.ZlinarPool);
            Assert.AreEqual((N.FaultLever, N.Zlinar, (byte)1, (byte)1, 3000), (pool.MapContextId, pool.Creature1Id, pool.Creature1MinCount, pool.Creature1MaxCount, (int)pool.RespawnTime), "Zlinar's pool");
            Assert.IsLessThan(0.01, System.Math.Abs(pool.PosX + 177) + System.Math.Abs(pool.PosY - 359.59) + System.Math.Abs(pool.PosZ - 340), "Zlinar on the upper ring");

            var pads = world.TeleporterEntries.AsNoTracking().Where(row => row.Id >= 930 && row.Id <= 945).OrderBy(row => row.Id).ToList();
            CollectionAssert.AreEqual(new uint[] { 930, 931, 932, 933, 934, 935 }, pads.Select(row => row.Id).ToArray(), "the six pads, 936-945 still free");
            foreach (var row in pads)
                Assert.AreEqual((29648U, (byte)1, N.FaultLever), (row.ClassId, row.Type, row.MapContextId), $"pad {row.Id}");
            var links = world.LocalTeleporterLinkEntries.AsNoTracking().Where(row => row.FromTeleporterId >= 930 && row.FromTeleporterId <= 945).AsEnumerable()
                .Select(row => (row.FromTeleporterId, row.ToTeleporterId)).OrderBy(row => row.FromTeleporterId).ToArray();
            CollectionAssert.AreEqual(new (uint, uint)[] { (930, 931), (931, 930), (932, 933), (933, 932), (934, 935), (935, 934) }, links, "the pairs, both ways");
        }

        /// <summary>
        /// The pads in the squad's copy: each arrival-room pad takes the player to its station's pad (a metre up) and that one
        /// back; set down, the player is not sent straight back (the far pad's list).
        /// </summary>
        [TestMethod]
        public void ThePadsTakeThePlayerToTheStationsAndBack()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoFaultLever(harness);
            LoadPads(harness, copy);
            foreach (var (from, to) in N.Links)
            {
                Teleport(harness, copy, copy.Teleporters[from]);
                Assert.IsLessThan(1.5f, Vector3.Distance(harness.Client.Player.Position, At(N.PadAt(to)) + new Vector3(0, 1, 0)), $"{from} to {to}");
                harness.Objects.DynamicObjectProximityWorker(copy, copy.Teleporters[to], 0);
                Assert.IsNull(harness.Client.PendingTransfer, $"set down on {to}: not sent straight back");
            }
        }

        /// <summary>
        /// Wrench in the Gears: Darren's on Thunderhead (not below level 47); 2 open, the rest waiting. Into the West station's
        /// entrance on the declared leg: 2 done, 3 open. The Whiskey Lock refuses a use without the key; the crate gives the key
        /// (closed after); the lock takes it: 3 done, the key gone. Console A: 4 done, 6 open. Zlinar killed: his Yankee Key, 6
        /// done, 5 open; each West Power Conduit Explosive blows its conduit (5 1/2, 2/2): 8 open. Into the East station: 8 done;
        /// the security console: 9 done; the East conduits: 10 done, to be radioed in. A failed save pays nothing; Darren pays
        /// once by radio, the key goes, and the radio offers Proof of Assurance.
        /// </summary>
        [TestMethod]
        public void WrenchInTheGearsShutsDownBothStations()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(DarrenAt) + new Vector3(0, 0, 2));
            var darren = P.Giver(thunderhead, Wrench.Darren);
            AtLevel(harness, 46);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, darren, Wrench.MissionId), "not below level 47");
            AtLevel(harness, 47);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, darren, Wrench.MissionId), "Darren offers it at 47");
            Accept(harness, darren, Wrench.MissionId);
            var copy = IntoFaultLever(harness);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Wrench.MissionId, Wrench.EnterWest), Objective(harness, Wrench.MissionId, Wrench.ControlRoom), Objective(harness, Wrench.MissionId, Wrench.MonitoringB)), "2 open");

            var entered = Walk(harness, copy, "the west pad to the West entrance", () => Objective(harness, Wrench.MissionId, Wrench.EnterWest) == MissionObjectiveState.Completed);
            Assert.IsNotNull(entered, "the leg enters the West station's area");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Wrench.MissionId, Wrench.ControlRoom), "3 open");

            var lockObject = P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole);
            Assert.AreEqual((Wrench.ConsoleClass, (UseObjectState)Wrench.OffState, Wrench.WhiskeyLockName, Wrench.WhiskeyTemplate), ((uint)lockObject.EntityClassId, lockObject.StateId, lockObject.NameOverrideId, lockObject.Lock?.KeyItemTemplateId ?? 0U), "the Whiskey Lock, off, locked to the Whiskey Key");
            Assert.IsTrue(lockObject.Lock.IsLockedIn(lockObject.StateId), "locked in its off state");
            P.Use(harness, copy, lockObject, Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(((UseObjectState)Wrench.OffState, MissionObjectiveState.Incomplete),
                (P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole).StateId, Objective(harness, Wrench.MissionId, Wrench.ControlRoom)), "no key: refused");
            var crate = P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole);
            Assert.AreEqual((Wrench.CrateClass, (UseObjectState)Wrench.ClosedState, true), ((uint)crate.EntityClassId, crate.StateId, crate.IsEnabled), "the crate, closed");
            P.Use(harness, copy, crate, Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            crate = P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole);
            Assert.AreEqual((1U, (UseObjectState)Wrench.OpenedState, false), (WildernessRanjaGorgeTests.Held(harness, Wrench.WhiskeyTemplate), crate.StateId, crate.IsEnabled), "the crate: the Whiskey Key");
            P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole), Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, 0U, (UseObjectState)Wrench.OnState),
                (Objective(harness, Wrench.MissionId, Wrench.ControlRoom), Objective(harness, Wrench.MissionId, Wrench.MonitoringA),
                    WildernessRanjaGorgeTests.Held(harness, Wrench.WhiskeyTemplate), P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole).StateId), "the lock: 3 done, the key taken");

            UseConsole(harness, copy, Wrench.ConsoleARole, Wrench.WhiskeyConsoleName);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Wrench.MissionId, Wrench.MonitoringA), Objective(harness, Wrench.MissionId, Wrench.Technician)), "console A: 4 done, 6 open");

            var explosive = P.SceneObject(harness, copy, Wrench.MissionId, Wrench.WestDeviceRole(0));
            Assert.AreEqual(Wrench.YankeeTemplate, explosive.Lock?.KeyItemTemplateId ?? 0U, "the West explosives locked to the Yankee Key");
            Assert.IsNull(P.SceneObject(harness, copy, Wrench.MissionId, Wrench.EastDeviceRole(0)).Lock, "the East ones not locked");
            P.Use(harness, copy, explosive, Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((UseObjectState)Wrench.DeviceReadyState, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.WestDeviceRole(0)).StateId, "the explosive refuses without the Yankee Key");
            KillZlinar(harness, copy);
            Assert.AreEqual((1U, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (WildernessRanjaGorgeTests.Held(harness, Wrench.YankeeTemplate), Objective(harness, Wrench.MissionId, Wrench.Technician), Objective(harness, Wrench.MissionId, Wrench.WestPower)), "Zlinar's key: 6 done, 5 open");

            BlowConduits(harness, copy, Wrench.WestDeviceRole, Wrench.WestConduitRole, Wrench.WestPower);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Wrench.MissionId, Wrench.EnterEast), "8 open");
            entered = Walk(harness, copy, "the east pad to the East entrance", () => Objective(harness, Wrench.MissionId, Wrench.EnterEast) == MissionObjectiveState.Completed);
            Assert.IsNotNull(entered, "the leg enters the East station's area");
            UseConsole(harness, copy, Wrench.SecurityRole, Wrench.ZuluConsoleName);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Wrench.MissionId, Wrench.Security), Objective(harness, Wrench.MissionId, Wrench.MonitoringB)), "the security console: 9 done, 10 open");
            BlowConduits(harness, copy, Wrench.EastDeviceRole, Wrench.EastConduitRole, Wrench.MonitoringB);
            Assert.IsTrue(harness.Client.Player.Missions[Wrench.MissionId].Completeable, "to be radioed in");

            var before = harness.Context.ReadRewardTotals();
            harness.Context.BeforeSave = _ => throw new DbUpdateException("Injected 1764 radio turn-in failure.");
            try
            {
                Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Wrench.MissionId, 0, null), "the save fails");
            }
            finally
            {
                harness.Context.BeforeSave = null;
            }
            harness.Drain();
            Assert.AreEqual(before, harness.Context.ReadRewardTotals(), "nothing paid");
            Assert.IsTrue(harness.Client.Player.Missions[Wrench.MissionId].Completeable, "still to be radioed in");
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Wrench.MissionId, 0, null), "Darren by radio");
            var rewarded = harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Wrench.Experience, before.Credits + (int)Wrench.Credits), (after.Experience, after.Credits));
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Wrench.GravitonLegs), "the first item chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Wrench.YankeeTemplate), "the key goes with the mission");
            Assert.AreEqual(1, rewarded.OfType<DispenseRadioMissionPacket>().Count(packet => packet.MissionId == Proof.MissionId), "1766 by radio");
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Wrench.MissionId, 0, null), "and only once");
        }

        /// <summary>
        /// Wrench in the Gears with a full bag, a reload and an abandon: the crate refuses on a full bag (no key, still closed and
        /// usable); a slot freed, the key. After the lock and Zlinar's key a reload keeps 3, 4 and 6 done, 5 open and the key; the
        /// abandon keeps Zlinar's key (it is the character's) and takes the rest: taken again 2 open, the crate closed, the lock
        /// off; 2-4 again: 6 completes as it opens (the key held) and 5 opens.
        /// </summary>
        [TestMethod]
        public void WrenchInTheGearsWithAFullBagAReloadAndAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, At(DarrenAt) + new Vector3(0, 0, 2));
            AtLevel(harness, 47);
            Accept(harness, P.Giver(thunderhead, Wrench.Darren), Wrench.MissionId);
            var copy = IntoFaultLever(harness);
            Walk(harness, copy, "the west pad to the West entrance");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Wrench.MissionId, Wrench.EnterWest));

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole), Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            var crate = P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole);
            Assert.AreEqual((0U, (UseObjectState)Wrench.ClosedState, true), (WildernessRanjaGorgeTests.Held(harness, Wrench.WhiskeyTemplate), crate.StateId, crate.IsEnabled),
                "a full bag: no key, the crate still closed and usable");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole), Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Wrench.WhiskeyTemplate), "a slot freed: the key");
            P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole), Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Wrench.MissionId, Wrench.ControlRoom), "the lock: 3 done");
            UseConsole(harness, copy, Wrench.ConsoleARole, Wrench.WhiskeyConsoleName);
            KillZlinar(harness, copy);

            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, 1U),
                (Objective(harness, Wrench.MissionId, Wrench.ControlRoom), Objective(harness, Wrench.MissionId, Wrench.MonitoringA), Objective(harness, Wrench.MissionId, Wrench.Technician),
                    Objective(harness, Wrench.MissionId, Wrench.WestPower), WildernessRanjaGorgeTests.Held(harness, Wrench.YankeeTemplate)), "after a reload: 3, 4, 6 done, 5 open, the key held");
            Assert.AreEqual((UseObjectState)Wrench.OnState, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole).StateId, "after a reload: the lock stays on");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Wrench.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Wrench.YankeeTemplate), "the abandon keeps Zlinar's key (the character's)");
            // The bag is full again (the filler and Zlinar's key): one more slot for the crate's key.
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            thunderhead = OutToThunderhead(harness, copy);
            Accept(harness, P.Giver(thunderhead, Wrench.Darren), Wrench.MissionId);
            copy = IntoFaultLever(harness);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Wrench.MissionId, Wrench.EnterWest), Objective(harness, Wrench.MissionId, Wrench.ControlRoom), Objective(harness, Wrench.MissionId, Wrench.Technician)), "taken again: 2 open");
            Assert.AreEqual(((UseObjectState)Wrench.ClosedState, (UseObjectState)Wrench.OffState),
                (P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole).StateId, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole).StateId), "taken again: the crate closed, the lock off");
            Walk(harness, copy, "the west pad to the West entrance");
            P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.CrateRole), Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Wrench.MissionId, Wrench.EnterWest), "taken again: 2 done");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Wrench.WhiskeyTemplate), "taken again: the crate's key");
            P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, Wrench.LockRole), Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Wrench.MissionId, Wrench.ControlRoom), "taken again: the lock, 3 done");
            UseConsole(harness, copy, Wrench.ConsoleARole, Wrench.WhiskeyConsoleName);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Wrench.MissionId, Wrench.Technician), Objective(harness, Wrench.MissionId, Wrench.WestPower)), "the key held: 6 done as it opens, 5 open");
            BlowConduits(harness, copy, Wrench.WestDeviceRole, Wrench.WestConduitRole, Wrench.WestPower);
        }

        /// <summary>
        /// Process of Elimination: offered by radio on arriving in the Fault Lever (not below level 47); 1 open, 2 waiting, the
        /// hidden tally counting. Nine Atta: 1 still open; the tenth: 1 done, 2 open (kept at a reload). The secure room on the
        /// declared leg: 2 done, to be radioed in; Darren pays once.
        /// </summary>
        [TestMethod]
        public void ProcessOfEliminationKillsTheAttaAndFindsTheRoom()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            AtLevel(harness, 46);
            var copy = IntoFaultLever(harness);
            Assert.IsFalse(Offered(harness).Contains(Elim.MissionId), "not below level 47");
            AtLevel(harness, 47);
            TakeByRadio(harness, Elim.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Incomplete),
                (Objective(harness, Elim.MissionId, Elim.KillTheAtta), Objective(harness, Elim.MissionId, Elim.FindTheRoom), Objective(harness, Elim.MissionId, Elim.Tally)), "1 and the tally open");
            var visible = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Elim.MissionId].ObjectivesList.Select(objective => objective.ObjectiveId).ToArray();
            Assert.IsFalse(visible.Contains(Elim.Tally), "the tally hidden");

            KillAtta(harness, copy, 9);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Elim.MissionId, Elim.KillTheAtta), "nine: 1 open");
            KillAtta(harness, copy, 1);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (Objective(harness, Elim.MissionId, Elim.KillTheAtta), Objective(harness, Elim.MissionId, Elim.FindTheRoom)), "ten: 1 done, 2 open");
            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (Objective(harness, Elim.MissionId, Elim.KillTheAtta), Objective(harness, Elim.MissionId, Elim.FindTheRoom)), "kept at a reload");

            var entered = Walk(harness, copy, "the west pad to the secure room", () => Objective(harness, Elim.MissionId, Elim.FindTheRoom) == MissionObjectiveState.Completed);
            Assert.IsNotNull(entered, "the leg enters the room");
            Assert.IsTrue(harness.Client.Player.Missions[Elim.MissionId].Completeable, "to be radioed in");
            var before = harness.Context.ReadRewardTotals();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Elim.MissionId, 0, null), "Darren by radio");
            harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Elim.Experience, before.Credits + (int)Elim.Credits), (after.Experience, after.Credits));
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Elim.MissionId, 0, null), "and only once");
        }

        /// <summary>
        /// Process of Elimination, an abandon: five Atta killed, abandoned and taken again: the tally starts again at none.
        /// </summary>
        [TestMethod]
        public void ProcessOfEliminationStartsAgainAfterAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            AtLevel(harness, 47);
            var copy = IntoFaultLever(harness);
            TakeByRadio(harness, Elim.MissionId);
            KillAtta(harness, copy, 5);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Elim.MissionId));
            harness.Drain();
            TakeByRadio(harness, Elim.MissionId);
            KillAtta(harness, copy, (int)Elim.Kills - 1);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Elim.MissionId, Elim.KillTheAtta), "taken again: nine more are not enough");
            KillAtta(harness, copy, 1);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Elim.MissionId, Elim.KillTheAtta), "ten after the retake");
        }

        /// <summary>
        /// Proof of Assurance: not offered before Wrench in the Gears; after it, by radio on arrival. Danners (the client's name,
        /// unhurt, the player's own) stands in the arrival room, four hostile Bane at the north end cap. Three killed: 1 open; the
        /// fourth: 1 done, 2 opens, Danners gone from the room and inside the North station. The player by him: he follows. The
        /// control room on the declared leg: 2 done, 3 open, he stands in the control room (row 33). The explosive refuses without the bomb; the reliquary gives
        /// it; the explosive takes it and blows the generator: 3 done, to be radioed in; Darren pays once.
        /// </summary>
        [TestMethod]
        public void ProofOfAssuranceTakesDannersToTheControlRoom()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            AtLevel(harness, 47);
            var copy = IntoFaultLever(harness);
            Assert.IsFalse(Offered(harness).Contains(Proof.MissionId), "not before 1764");
            ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
            TakeByRadio(harness, Proof.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Proof.MissionId, Proof.KeepClear), Objective(harness, Proof.MissionId, Proof.GuardDanners), Objective(harness, Proof.MissionId, Proof.Interrupt),
                    Objective(harness, Proof.MissionId, Proof.MetDanners)), "1 open");
            var danners = E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersRole);
            Assert.IsNotNull(danners, "Danners in the arrival room");
            Assert.AreEqual((N.Danners, N.DannersName, TargetCategory.Friendly, true), (danners.DbId, danners.NameId, danners.TargetCategory, Rasa.Game.Missions.World.CreatureGameplayRules.IsInvulnerable(danners)),
                "Danners, the client's name, unhurt");
            for (var index = 0; index < Proof.Wave.Length; index++)
            {
                var bane = P.SceneCreature(harness, copy, Proof.MissionId, Proof.BaneRole(index));
                Assert.IsNotNull(bane, $"Bane {index + 1} at the end cap");
                Assert.AreEqual((Proof.Wave[index].Creature, TargetCategory.Hostile), (bane.DbId, bane.TargetCategory), $"Bane {index + 1} hostile");
                P.Kill(harness, copy, bane);
                if (index + 1 < Proof.Wave.Length)
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Proof.MissionId, Proof.KeepClear), $"{index + 1} killed: 1 open");
            }
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Proof.MissionId, Proof.KeepClear), Objective(harness, Proof.MissionId, Proof.GuardDanners), Objective(harness, Proof.MissionId, Proof.MetDanners)), "four: 1 done, 2 open");
            Assert.IsNull(E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersRole), "Danners gone from the room");
            var north = E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersNorthRole);
            Assert.IsNotNull(north, "Danners inside the North station");
            Assert.IsLessThan(2f, Vector3.Distance(north.Position, At(Proof.DannersNorthAt)), "at his place");

            Walk(harness, copy, "the north pad to Danners north");
            P.Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Proof.MissionId, Proof.MetDanners), "by him: 4 done");
            E.Follower(harness, copy, Proof.MissionId, Proof.DannersNorthRole);

            var explosive = P.SceneObject(harness, copy, Proof.MissionId, Proof.ExplosiveRole);
            var entered = Walk(harness, copy, "Danners north to the control room", () => Objective(harness, Proof.MissionId, Proof.GuardDanners) == MissionObjectiveState.Completed);
            Assert.IsNotNull(entered, "the leg enters the control room");
            P.Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Proof.MissionId, Proof.Interrupt), "2 done: 3 open");
            AssertDannersInTheControlRoom(harness, copy, "2 done");

            Assert.AreEqual(Proof.BombTemplate, P.SceneObject(harness, copy, Proof.MissionId, Proof.ExplosiveRole).Lock?.KeyItemTemplateId ?? 0U, "the explosive locked to the bomb");
            P.Use(harness, copy, P.SceneObject(harness, copy, Proof.MissionId, Proof.ExplosiveRole), Proof.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(((UseObjectState)Wrench.DeviceReadyState, MissionObjectiveState.Incomplete),
                (P.SceneObject(harness, copy, Proof.MissionId, Proof.ExplosiveRole).StateId, Objective(harness, Proof.MissionId, Proof.Interrupt)), "no bomb: refused");
            var reliquary = P.SceneObject(harness, copy, Proof.MissionId, Proof.ReliquaryRole);
            Assert.AreEqual((Proof.ReliquaryClass, (UseObjectState)Proof.ClosedState), ((uint)reliquary.EntityClassId, reliquary.StateId), "the reliquary, closed");
            P.Use(harness, copy, reliquary, Proof.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((1U, (UseObjectState)Proof.OpenedState), (WildernessRanjaGorgeTests.Held(harness, Proof.BombTemplate), P.SceneObject(harness, copy, Proof.MissionId, Proof.ReliquaryRole).StateId), "the Eloh Bomb");
            P.Use(harness, copy, P.SceneObject(harness, copy, Proof.MissionId, Proof.ExplosiveRole), Proof.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, 0U, (UseObjectState)Wrench.DestroyedState, true),
                (Objective(harness, Proof.MissionId, Proof.Interrupt), WildernessRanjaGorgeTests.Held(harness, Proof.BombTemplate),
                    P.SceneObject(harness, copy, Proof.MissionId, Proof.GeneratorRole).StateId, harness.Client.Player.Missions[Proof.MissionId].Completeable), "the bomb: the generator blown, 3 done");
            var before = harness.Context.ReadRewardTotals();
            Assert.IsTrue(harness.Manager.TryCompleteRadioMission(harness.Client, Proof.MissionId, 0, null), "Darren by radio");
            harness.Drain();
            var after = harness.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + Proof.Experience, before.Credits + (int)Proof.Credits), (after.Experience, after.Credits));
            Assert.IsFalse(harness.Manager.TryCompleteRadioMission(harness.Client, Proof.MissionId, 0, null), "and only once");
        }

        /// <summary>
        /// Proof of Assurance with a full bag, a reload and an abandon: the four killed and the control room reached, the reliquary
        /// refuses on a full bag (no bomb, still closed and usable); a slot freed, the bomb; a reload keeps 1 and 2 done, 3 open, the
        /// bomb and Danners in the control room (row 33). Abandoned: the bomb goes; taken again: Danners back in the arrival room, the
        /// four back at the end cap, the reliquary closed, 1 open.
        /// </summary>
        [TestMethod]
        public void ProofOfAssuranceWithAFullBagAReloadAndAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            AtLevel(harness, 47);
            ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
            var copy = IntoFaultLever(harness);
            TakeByRadio(harness, Proof.MissionId);
            for (var index = 0; index < Proof.Wave.Length; index++)
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Proof.MissionId, Proof.BaneRole(index)));
            P.Tick(harness, copy, 250);
            Walk(harness, copy, "the north pad to Danners north");
            Walk(harness, copy, "Danners north to the control room");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Proof.MissionId, Proof.Interrupt), "3 open");

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            P.Use(harness, copy, P.SceneObject(harness, copy, Proof.MissionId, Proof.ReliquaryRole), Proof.UseArgument);
            P.Tick(harness, copy, 250);
            var reliquary = P.SceneObject(harness, copy, Proof.MissionId, Proof.ReliquaryRole);
            Assert.AreEqual((0U, (UseObjectState)Proof.ClosedState, true), (WildernessRanjaGorgeTests.Held(harness, Proof.BombTemplate), reliquary.StateId, reliquary.IsEnabled), "a full bag: no bomb, still closed and usable");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            P.Use(harness, copy, P.SceneObject(harness, copy, Proof.MissionId, Proof.ReliquaryRole), Proof.UseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Proof.BombTemplate), "a slot freed: the bomb");

            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, 1U),
                (Objective(harness, Proof.MissionId, Proof.KeepClear), Objective(harness, Proof.MissionId, Proof.GuardDanners), Objective(harness, Proof.MissionId, Proof.Interrupt),
                    WildernessRanjaGorgeTests.Held(harness, Proof.BombTemplate)), "after a reload: 1, 2 done, 3 open, the bomb held");
            AssertDannersInTheControlRoom(harness, copy, "after a reload", inView: false);         // the member at the reliquary, 70 m off
            Assert.IsNull(E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersRole), "after a reload: not in the arrival room");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Proof.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Proof.BombTemplate), "the bomb goes with the abandon");
            TakeByRadio(harness, Proof.MissionId);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Proof.MissionId, Proof.KeepClear), Objective(harness, Proof.MissionId, Proof.GuardDanners), Objective(harness, Proof.MissionId, Proof.Interrupt)), "taken again: 1 open");
            Assert.IsNotNull(E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersRole), "taken again: Danners in the arrival room");
            Assert.IsNull(E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersNorthRole), "taken again: not in the North station");
            Assert.IsNull(E.SceneCreature(harness, copy, Proof.MissionId, Stays.RoomRole), "taken again: not in the control room");
            for (var index = 0; index < Proof.Wave.Length; index++)
                Assert.IsNotNull(P.SceneCreature(harness, copy, Proof.MissionId, Proof.BaneRole(index)), $"taken again: Bane {index + 1} back");
            Assert.AreEqual((UseObjectState)Proof.ClosedState, P.SceneObject(harness, copy, Proof.MissionId, Proof.ReliquaryRole).StateId, "taken again: the reliquary closed");
        }

        /// <summary>
        /// Row 33 (real client 2026-11-28, 20271115000960): Danners follows the member at the member's run speed (4.5 m/s, the
        /// declared leg in 1 m steps with the clock running) and walks (2 m/s) until he is 20 m behind, so at 2 done he lags. Set 9
        /// anchored him there, in the corridor; since, on 2 done the follower goes (the client told) and his own Danners stands in
        /// the control room at RoomAt, sent to the client, and is still there 10 s on. The same when he is left far behind (the leg
        /// walked with no clock: the follower still at the North station, 100 m and more back).
        /// </summary>
        [TestMethod]
        public void DannersStandsInTheControlRoomHoweverFarHeLags()
        {
            foreach (var clock in new[] { true, false })
            {
                var label = clock ? "following at run speed" : "left at the North station";
                using var harness = WildernessRuntimeTestHarness.Create();
                ThunderheadSubstationTests.EnterThunderhead(harness);
                AtLevel(harness, 47);
                ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
                var copy = IntoFaultLever(harness);
                TakeByRadio(harness, Proof.MissionId);
                for (var index = 0; index < Proof.Wave.Length; index++)
                    P.Kill(harness, copy, P.SceneCreature(harness, copy, Proof.MissionId, Proof.BaneRole(index)));
                P.Tick(harness, copy, 250);
                Walk(harness, copy, "the north pad to Danners north");
                P.Tick(harness, copy, 250);
                var follower = E.Follower(harness, copy, Proof.MissionId, Proof.DannersNorthRole);
                var followerId = follower.EntityId;

                var areas = new MissionAreaService(() => harness.Manager);
                var steps = R.Steps(Walks.Single(walk => walk.Label == "Danners north to the control room").Corners);
                var packets = new List<Rasa.Packets.PythonPacket>();
                Vector3? lagAt = null;
                for (var step = 1; step < steps.Count && Objective(harness, Proof.MissionId, Proof.GuardDanners) != MissionObjectiveState.Completed; step++)
                {
                    var last = follower.Position;
                    harness.MoveTo(steps[step]);
                    areas.RecordAcceptedMovement(harness.Client, steps[step - 1], steps[step]);
                    packets.AddRange(harness.Drain());
                    if (clock && Objective(harness, Proof.MissionId, Proof.GuardDanners) != MissionObjectiveState.Completed)
                        packets.AddRange(E.Tick(harness, copy, 220));
                    if (Objective(harness, Proof.MissionId, Proof.GuardDanners) == MissionObjectiveState.Completed)
                        lagAt = last;
                }
                Assert.IsNotNull(lagAt, $"{label}: the leg enters the control room");
                if (!clock)
                    Assert.IsGreaterThan(100f, Vector3.Distance(lagAt.Value, At(Proof.ControlRoomAt)), $"{label}: he lagged far behind");
                for (var tick = 0; tick < 4; tick++)
                    packets.AddRange(E.Tick(harness, copy, 250));
                Assert.IsTrue(packets.OfType<Rasa.Packets.MapChannel.Server.DestroyPhysicalEntityPacket>().Any(packet => packet.EntityId == followerId),
                    $"{label}: the follower gone from the client");
                var room = AssertDannersInTheControlRoom(harness, copy, label);
                Assert.IsTrue(packets.OfType<Rasa.Packets.Game.Server.CreatePhysicalEntityPacket>().Any(packet => packet.EntityId == room.EntityId),
                    $"{label}: his control room self sent to the client");
                for (var tick = 0; tick < 10; tick++)
                    P.Tick(harness, copy, 1000);
                Assert.AreSame(room, AssertDannersInTheControlRoom(harness, copy, $"{label}, 10 s on"), $"{label}: the same Danners, 10 s on");
            }
        }

        /// <summary>Since row 33: the member's own Danners in the control room at RoomAt (inside 2's area), not following, unhurt,
        /// seen by the member (when in view); the follower gone.</summary>
        internal static Creature AssertDannersInTheControlRoom(WildernessRuntimeTestHarness harness, MapChannel copy, string label, bool inView = true)
        {
            Assert.IsNull(E.SceneCreature(harness, copy, Proof.MissionId, Proof.DannersNorthRole), $"{label}: the follower gone");
            var room = E.SceneCreature(harness, copy, Proof.MissionId, Stays.RoomRole);
            Assert.IsNotNull(room, $"{label}: Danners in the control room");
            Assert.IsLessThan(1f, Vector3.Distance(room.Position, At(Stays.RoomAt)), $"{label}: at his place ({room.Position})");
            Assert.IsLessThan((float)Proof.ControlRadius, Vector2.Distance(new Vector2(room.Position.X, room.Position.Z),
                new Vector2((float)Proof.ControlRoomAt.X, (float)Proof.ControlRoomAt.Z)), $"{label}: inside the control room's area");
            Assert.AreEqual((N.Danners, harness.Client.Player.Id, 0U, true),
                (room.DbId, room.SpawnPool.ScenarioOwnerCharacterId, room.SpawnPool.FollowOwnerCharacterId, Rasa.Game.Missions.World.CreatureGameplayRules.IsInvulnerable(room)),
                $"{label}: Danners, the member's own, not following, unhurt");
            if (inView)
                Assert.IsTrue(harness.Client.VisibleMissionNpcs.Contains(room.EntityId), $"{label}: seen by the member");
            return room;
        }

        /// <summary>
        /// In the squad's copy Zlinar's pool (named by 1764's scene) and the Atta pools (named by 1765's) come back on their own
        /// respawn time, not the copy's 45 min.
        /// </summary>
        [TestMethod]
        public void ThePoolsComeBackOnTheirOwnTimeInASquadsCopy()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoFaultLever(harness);
            Assert.IsNotNull(copy.SquadState, "the squad's copy");
            var atta = harness.World.SpawnPoolEntries.AsNoTracking().Single(row => row.Id == 531728);
            foreach (var (pool, at) in new[] { (N.ZlinarPool, N.ZlinarAt), (531728U, (atta.PosX, atta.PosY, atta.PosZ)) })
            {
                List<Creature> Standing() => P.Here(copy).Where(one => one.SpawnPool?.DbId == pool && one.State != CharacterState.Dead).ToList();
                QT.SpawnNear(harness, copy, pool, at);
                var entry = copy.SpawnPools.Single(candidate => candidate.DbId == pool && candidate.SceneRunId == null);
                Assert.IsGreaterThan(entry.RespawnTime, copy.SquadState.RespawnMs, $"pool {pool}: the copy's own respawn is longer");
                foreach (var one in Standing())
                {
                    one.Attributes[Attributes.Health].Current = 0;
                    harness.Creatures.HandleCreatureKill(copy, one, harness.Client.Player);
                }
                harness.Drain();
                QT.OwnPass(copy, entry, entry.RespawnTime - 10_000);
                Assert.IsEmpty(Standing(), $"pool {pool}: not back before its own respawn");
                QT.OwnPass(copy, entry, 20_000);
                QT.OwnPass(copy, entry, 0);
                Assert.IsNotEmpty(Standing(), $"pool {pool}: back after its own respawn, long before the copy's");
            }
        }

        /// <summary>
        /// The set's places in the copy, each within 0.5 m of the navmesh and the client's floor (the client .map's meshes; the
        /// navmesh the local rebake, ThunderheadReadinessZone): the pads, Danners' two places, Zlinar, the four Bane, 1765's secure room, the crate,
        /// the lock, the consoles, the explosives and conduits, the reliquary, the generator. Danners and each usable object seen
        /// by the client's sight rule from every standable spot 2 and 4 m round it (at least three standable).
        /// </summary>
        [TestMethod]
        public void ThePlacesStandOnTheNavmeshAndTheClientsFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoFaultLever(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var geometry = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, N.FaultLever)), meshes, 1);
            var failures = new List<string>();
            Assert.AreEqual(3 + 4 + 4 + 2, Places().Count(place => place.Seen), "Danners thrice (row 33: the control room); the crate, the lock, two consoles; four explosives; the reliquary and 1766's explosive");
            foreach (var (label, at, sight) in Places())
            {
                var height = copy.NavMesh.GroundHeight(at + new Vector3(0, 2, 0));
                if (height == null || System.Math.Abs(height.Value - at.Y) >= 0.5f)
                    failures.Add($"{label}: navmesh {height}");
                var (floors, _) = F.Surfaces(geometry, new List<(Vector3, float)> { (at + new Vector3(0, 0.3f, 0), F.Walkable) });
                if (System.Math.Abs(floors[0] - at.Y) >= 0.5f)
                    failures.Add($"{label}: client floor {floors[0]}");
                if (!sight)
                    continue;
                var unseen = ThunderheadQuassoChainTests.Unseen(geometry, at, out var standable);
                if (standable < 3 || unseen.Count > 0)
                    failures.Add($"{label}: {standable} standable, unseen from [{string.Join(", ", unseen)}]");
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
            QT.SpawnNear(harness, copy, N.ZlinarPool, N.ZlinarAt);
            foreach (var creature in P.Here(copy).Where(one => one.SpawnPool?.DbId == N.ZlinarPool))
                AssertOnGround(copy, creature.Position, "Zlinar");
        }

        /// <summary>
        /// The play sheet's walks in the copy on the client's floor with a player's width (Walks), there and back, from the start
        /// and from the start moved StartShifts along its first stretch. The stations are separate floors joined by the pads:
        /// every leg stays on one floor, and each leg's ends are the set's places, pads, entrances or Atta pools.
        /// </summary>
        [TestMethod]
        public void TheWalksGoOnTheClientsFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            IntoFaultLever(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var geometry = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, N.FaultLever)), meshes, 1);
            var failures = new List<string>();
            var walked = 0;
            foreach (var (label, corners) in Walks.Where(walk => !WestLegsRefused.Contains(walk.Label)))
                foreach (var (direction, way) in new[] { ("there", corners), ("back", corners.Reverse().ToArray()) })
                {
                    var first = Vector2.Distance(new(way[0].X, way[0].Z), new(way[1].X, way[1].Z));
                    foreach (var shift in StartShifts.Where(shift => shift == 0 || first > shift + 0.05f))
                    {
                        walked++;
                        var line = way.ToList();
                        line[0] = Vector3.Lerp(way[0], way[1], shift / first);
                        if (AshenFixBTests.ClientFloorLine(geometry, line, line[^1], null, HalfWidth) is { } why)
                            failures.Add(System.FormattableString.Invariant($"{label} {direction} (start +{shift} m): {why}"));
                    }
                }
            Assert.IsGreaterThanOrEqualTo(2 * (Walks.Length - WestLegsRefused.Length), walked, "the walks are walked");
            Assert.IsEmpty(failures, $"{failures.Count}: " + string.Join("; ", failures));
            var ends = Walks.Where(walk => !WestLegsRefused.Contains(walk.Label)).SelectMany(walk => new[] { walk.Corners[0], walk.Corners[^1] }).ToList();
            foreach (var (label, at, _) in Places().Where(place => !place.Label.Contains("conduit") && !place.Label.Contains("Bane") && !place.Label.Contains("generator")
                && !OnlyOnRefusedLegs.Contains(place.Label)))
                Assert.IsTrue(ends.Any(end => Vector3.Distance(end, at) < 3f), $"{label}: a walk reaches it");
        }

        /// <summary>
        /// 1766's "met Danners" area (hidden 4, D97; audit 2026-11-27): the North pad sits in a dead-end corridor (probe
        /// 2026-11-27: walkable x 44-50, props at x 42-44 and 50-52) and every way out runs north past Danners. The area (r6 round
        /// him) leaves the pad's arrival outside: the arrival through pad 934 does not meet him. Each way out of the corridor (the
        /// declared leg and the corridor's west and east lanes, on the client's floor) walked in steps of 1 m meets him.
        /// </summary>
        [TestMethod]
        public void EveryWayOutOfTheNorthPadMeetsDanners()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            AtLevel(harness, 47);
            ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
            var copy = IntoFaultLever(harness);
            LoadPads(harness, copy);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var geometry = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, N.FaultLever)), meshes, 1);
            var danners = new Vector2((float)Proof.DannersNorthAt.X, (float)Proof.DannersNorthAt.Z);
            var pad = At(N.PadAt(N.NorthPad));
            Assert.IsGreaterThan((float)Proof.DannersRadius + 1.5f, Vector2.Distance(new Vector2(pad.X, pad.Z), danners), "the pad's arrival (within 1.5 m of the pad) outside the area");

            var legs = new[]
            {
                ("declared", Walks.Single(walk => walk.Label == "the north pad to Danners north").Corners.Concat(Walks.Single(walk => walk.Label == "Danners north to the control room").Corners.Skip(1)).ToArray()),
                ("west lane", new Vector3[] { pad, new(48f, 345.61f, 342f), new(48f, 345.61f, 361f), new(30f, 345.61f, 372f) }),
                ("east lane", new Vector3[] { pad, new(49f, 345.61f, 342f), new(49f, 345.61f, 361f), new(60f, 345.61f, 372f) }),
            };
            var first = true;
            foreach (var (label, corners) in legs)
            {
                Assert.IsNull(AshenFixBTests.ClientFloorLine(geometry, corners.ToList(), corners[^1], null, HalfWidth), $"{label}: on the client's floor");
                if (!first)
                {
                    Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Proof.MissionId));
                    harness.Drain();
                    P.Tick(harness, copy, 250);
                }
                TakeByRadio(harness, Proof.MissionId);
                P.Tick(harness, copy, 250);
                for (var index = 0; index < Proof.Wave.Length; index++)
                    P.Kill(harness, copy, P.SceneCreature(harness, copy, Proof.MissionId, Proof.BaneRole(index)));
                P.Tick(harness, copy, 250);
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Proof.MissionId, Proof.MetDanners), $"{label}: 4 open");
                if (first)
                {
                    Teleport(harness, copy, copy.Teleporters[N.ArrivalNorthPad]);
                    P.Tick(harness, copy, 250);
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Proof.MissionId, Proof.MetDanners), "the pad's arrival does not meet him");
                }
                first = false;
                var areas = new MissionAreaService(() => harness.Manager);
                var steps = R.Steps(corners);
                harness.MoveTo(steps[0]);
                harness.Drain();
                Vector3? met = null;
                for (var step = 1; step < steps.Count && met == null; step++)
                {
                    harness.MoveTo(steps[step]);
                    areas.RecordAcceptedMovement(harness.Client, steps[step - 1], steps[step]);
                    harness.Drain();
                    if (Objective(harness, Proof.MissionId, Proof.MetDanners) == MissionObjectiveState.Completed)
                        met = steps[step];
                }
                Assert.IsNotNull(met, $"{label}: meets Danners");
                Assert.IsLessThan((float)Proof.DannersRadius + 0.01f, Vector2.Distance(new Vector2(met.Value.X, met.Value.Z), danners), $"{label}: met inside his area");
            }
        }

        /// <summary>The set's places; Seen: Danners or a usable object, checked from round it.</summary>
        internal static IEnumerable<(string Label, Vector3 At, bool Seen)> Places()
        {
            foreach (var (id, description, at) in N.Pads)
                yield return ($"pad {id}", At(at), false);
            yield return ("Danners in the arrival room", At(N.DannersAt), true);
            yield return ("Danners in the North station", At(N.DannersNorthAt), true);
            yield return ("Danners in the control room (row 33)", At(Stays.RoomAt), true);
            yield return ("Zlinar", At(N.ZlinarAt), false);
            for (var index = 0; index < Proof.Wave.Length; index++)
                yield return ($"1766 Bane {index + 1}", At(Proof.Wave[index].At), false);
            yield return ("1765 secure room", At(Elim.RoomAt), false);
            yield return ("1764 crate", At(Wrench.CrateAt), true);
            yield return ("1764 Whiskey Lock", At(Wrench.LockAt), true);
            yield return ("1764 console A", At(Wrench.ConsoleAAt), true);
            yield return ("1764 security console", At(Wrench.SecurityAt), true);
            for (var index = 0; index < Wrench.WestDevicesAt.Length; index++)
            {
                yield return ($"1764 West explosive {index + 1}", At(Wrench.WestDevicesAt[index]), true);
                yield return ($"1764 West conduit {index + 1}", At(Wrench.WestConduitsAt[index]), false);
            }
            for (var index = 0; index < Wrench.EastDevicesAt.Length; index++)
            {
                yield return ($"1764 East explosive {index + 1}", At(Wrench.EastDevicesAt[index]), true);
                yield return ($"1764 East conduit {index + 1}", At(Wrench.EastConduitsAt[index]), false);
            }
            yield return ("1766 reliquary", At(Proof.ReliquaryAt), true);
            yield return ("1766 explosive", At(Proof.ExplosiveAt), true);
            yield return ("1766 generator", At(Proof.GeneratorAt), false);
        }

        /// <summary>The play sheet's legs as lines of corners on the client's floor (probe 2026-11-27: a 1 m client-floor grid route, shortened and checked with ClientFloorLine both ways and from the shifted starts; F1, 2026-11-27: seven West legs repaired corner by corner round each failing spot with the same check; real client 2026-11-28: the three West legs to the crate, the Whiskey Lock and the secure room, see their comments and WestLegsRefused). The Atta pool legs end on the floor at the pool's point (531727's point lies 8.8 m under the ground, 531729's, 531728's and 531731's over it), 531727's leg starts on 531731's floor 1.3 m from its point.</summary>
        internal static readonly (string Label, Vector3[] Corners)[] Walks =
        {
            ("the arrival to Danners", new Vector3[] { new(0.5f, 325.75f, 120f), new(-3f, 325.61f, 150f) }),
            ("the arrival to the west pad", new Vector3[] { new(0.5f, 325.75f, 120f), new(-4f, 325.61f, 146f), new(-26f, 325.61f, 146f) }),
            ("the arrival to the east pad", new Vector3[] { new(0.5f, 325.75f, 120f), new(5f, 325.61f, 143f), new(27f, 325.61f, 146f) }),
            ("Danners to the north pad", new Vector3[] { new(-3f, 325.61f, 150f), new(0f, 325.61f, 173f) }),
            ("the west pad to the West entrance", new Vector3[] { new(-294f, 319.59f, 143f), new(-294f, 319.59f, 168f) }),
            // Real-client walked 2026-11-28 (tools/mission-crossref/leg-crate-part2.txt, leg-crate-part3.txt): the x -175 floor north to
            // (-174, 348.83, 262), the climb by (-174, 350.31, 265) (-177, 351.27, 274) (-184, 351.52, 276) (the navmesh corner (-174.8, 350.23,
            // 264.4) stalls 1 m low), the z 276 stair up to the 359 walkway, north on x -206, east and south on x -190, down the z 308
            // stair to the 351.8 floor, round by z 369 to the crate. On the 311.6 floor (-335.7, 311.6, 270.1): the straight line
            // x -331..-332 meets a client collision at (-331.2, 311.6, 269.9).
            ("the West entrance to the crate", new Vector3[] { new(-294f, 319.59f, 168f), new(-296f, 319.59f, 179f), new(-296f, 319.6f, 180f), new(-297f, 319.6f, 181f), new(-297f, 319.6f, 182f), new(-297f, 319.6f, 183f), new(-297f, 319.59f, 193f), new(-297f, 319.63f, 194f), new(-297f, 319.63f, 195f), new(-297f, 319.63f, 196f), new(-297f, 319.63f, 197f), new(-301f, 319.59f, 224f), new(-302f, 319.59f, 225f), new(-303f, 319.63f, 226f), new(-304f, 319.64f, 227f), new(-304f, 319.64f, 228f), new(-304f, 319.5f, 229f), new(-304f, 319.31f, 230f), new(-305f, 318.9f, 231f), new(-306f, 317.9f, 232f), new(-307f, 316.9f, 233f), new(-308f, 315.91f, 233f), new(-309f, 315.11f, 234f), new(-310f, 315.11f, 234f), new(-311f, 314.85f, 235f), new(-312f, 313.44f, 236f), new(-313f, 312.03f, 237f), new(-315f, 311.61f, 239f), new(-316f, 311.61f, 240f), new(-317f, 311.61f, 240f), new(-318f, 311.61f, 240f), new(-319f, 311.61f, 240f), new(-320f, 311.61f, 241f), new(-321f, 311.61f, 242f), new(-332f, 311.61f, 246f), new(-335.7f, 311.6f, 270.1f), new(-331f, 311.61f, 275f), new(-309f, 319f, 290f), new(-309f, 319f, 291f), new(-309f, 319f, 292f), new(-309f, 318.99f, 293f), new(-309f, 318.99f, 294f), new(-309f, 318.99f, 295f), new(-309f, 318.99f, 296f), new(-309f, 318.99f, 297f), new(-309f, 318.99f, 298f), new(-309f, 318.99f, 299f), new(-310f, 319.52f, 302f), new(-310f, 320.09f, 303f), new(-310f, 320.78f, 304f), new(-310f, 321.49f, 305f), new(-310f, 322.22f, 306f), new(-310f, 322.94f, 307f), new(-310f, 323.63f, 308f), new(-310f, 324.26f, 309f), new(-310f, 324.83f, 310f), new(-308f, 327.27f, 321f), new(-301f, 327f, 323f), new(-287f, 326.75f, 322f), new(-286f, 326.74f, 322f), new(-285f, 326.74f, 322f), new(-284f, 326.84f, 322f), new(-283f, 326.96f, 322f), new(-282f, 327.07f, 321f), new(-281f, 327.28f, 320f), new(-280f, 326.96f, 319f), new(-279f, 327.5f, 314f), new(-279f, 328.05f, 313f), new(-279f, 328.71f, 312f), new(-279f, 329.39f, 311f), new(-279f, 330.15f, 310f), new(-279f, 330.9f, 309f), new(-279f, 331.62f, 308f), new(-279f, 332.26f, 307f), new(-279f, 332.83f, 306f), new(-279f, 333.38f, 305f), new(-279f, 333.86f, 304f), new(-278f, 335.3f, 295f), new(-278f, 335.37f, 294f), new(-278f, 335.38f, 293f), new(-278f, 335.37f, 292f), new(-278f, 335.36f, 291f), new(-278f, 335.36f, 290f), new(-278f, 335.31f, 289f), new(-278f, 335.23f, 288f), new(-280f, 335.61f, 271f), new(-295f, 335.61f, 267f), new(-302f, 336.36f, 258f), new(-302f, 336.64f, 257f), new(-302f, 336.91f, 256f), new(-302f, 337.19f, 255f), new(-302f, 337.21f, 249f), new(-301f, 337.76f, 248f), new(-300f, 338.28f, 247f), new(-299f, 338.14f, 246f), new(-298f, 337.73f, 245f), new(-297f, 337.19f, 244f), new(-297f, 336.4f, 243f), new(-297f, 335.61f, 242f), new(-296f, 335.61f, 241f), new(-294f, 335.61f, 240f), new(-293f, 335.61f, 240f), new(-292f, 335.61f, 240f), new(-291f, 335.61f, 240f), new(-290f, 335.61f, 240f), new(-289f, 335.61f, 240f), new(-288f, 335.61f, 240f), new(-287f, 335.61f, 240f), new(-286f, 335.61f, 240f), new(-285f, 335.61f, 240f), new(-284f, 335.61f, 239f), new(-283f, 335.61f, 238f), new(-282f, 335.61f, 237f), new(-281f, 335.61f, 237f), new(-280f, 335.61f, 237f), new(-279f, 335.61f, 237f), new(-278f, 335.61f, 237f), new(-277f, 335.61f, 237f), new(-271f, 335.93f, 231f), new(-268f, 335.61f, 207f), new(-200f, 335.61f, 204f), new(-188f, 335.61f, 206f), new(-187f, 336.11f, 206f), new(-186f, 336.78f, 206f), new(-185f, 337.45f, 206f), new(-184f, 338.12f, 206f), new(-183f, 338.79f, 206f), new(-182f, 339.46f, 206f), new(-181f, 340.13f, 206f), new(-180f, 340.8f, 206f), new(-179f, 341.47f, 206f), new(-178f, 342.35f, 207f), new(-177f, 342.81f, 208f), new(-176f, 343.11f, 209f), new(-175f, 343f, 210f), new(-175f, 342.99f, 221f), new(-175f, 342.99f, 222f), new(-175f, 342.99f, 223f), new(-175f, 342.99f, 224f), new(-175f, 342.99f, 225f), new(-175f, 342.99f, 226f), new(-175f, 342.99f, 227f), new(-175f, 343f, 228f), new(-175f, 343f, 229f), new(-174f, 343.52f, 254f), new(-174f, 344.09f, 255f), new(-174f, 344.78f, 256f), new(-174f, 345.49f, 257f), new(-174f, 346.22f, 258f), new(-174f, 346.94f, 259f), new(-174f, 347.63f, 260f), new(-174f, 348.26f, 261f), new(-174f, 348.83f, 262f), new(-174f, 350.31f, 265f), new(-177f, 351.27f, 274f), new(-184f, 351.52f, 276f), new(-185.36f, 352.17f, 276.13f), new(-188.7f, 354.73f, 276.4f), new(-192.04f, 356.84f, 276.4f), new(-195.38f, 358.45f, 277.14f), new(-198.7f, 359.2f, 277.05f), new(-201.16f, 359.27f, 277.27f), new(-203.29f, 359.42f, 279f), new(-204.76f, 359.11f, 282.75f), new(-204.69f, 359.27f, 286.61f), new(-204.62f, 359.25f, 290.47f), new(-206f, 359.37f, 294.69f), new(-206.12f, 359f, 299.16f), new(-205.86f, 359f, 302.1f), new(-205.92f, 359.23f, 306f), new(-205.99f, 359.29f, 309.91f), new(-206f, 359f, 313.83f), new(-206f, 359f, 317.74f), new(-206f, 359.09f, 321.6f), new(-204.8f, 359f, 323.6f), new(-204.27f, 359.51f, 325.8f), new(-205.4f, 360f, 328.8f), new(-203.2f, 359.6f, 331.4f), new(-199.45f, 359.6f, 330.34f), new(-196.49f, 359.6f, 330.43f), new(-194.37f, 359.6f, 331.4f), new(-190.76f, 359.83f, 329.4f), new(-191.06f, 359.61f, 326.05f), new(-190.47f, 359f, 322.84f), new(-190.14f, 359.15f, 319.39f), new(-189.51f, 359.13f, 317.46f), new(-190f, 359.2f, 313.76f), new(-190f, 359.2f, 310f), new(-188.72f, 359.2f, 308.03f), new(-186.34f, 358.27f, 307.6f), new(-183.43f, 356.4f, 307.6f), new(-180.51f, 354.58f, 307.6f), new(-176.49f, 351.92f, 308.35f), new(-177.07f, 351.86f, 310.99f), new(-174.9f, 352.3f, 313.75f), new(-173.1f, 352.1f, 317.05f), new(-171.3f, 351.9f, 320.35f), new(-169.2f, 351.86f, 323.99f), new(-169.53f, 351.8f, 326.15f), new(-170.4f, 351.8f, 327.97f), new(-170.4f, 351.8f, 331.94f), new(-170.4f, 351.8f, 335.92f), new(-169.79f, 353.61f, 339.74f), new(-170.08f, 353.24f, 342.02f), new(-170.4f, 351.8f, 345.87f), new(-170.4f, 351.8f, 349.84f), new(-169.2f, 351.8f, 355.81f), new(-171.71f, 352.04f, 359.8f), new(-174.34f, 351.8f, 361.83f), new(-176.97f, 351.8f, 364.51f), new(-178.4f, 351.87f, 367.26f), new(-179.99f, 351.8f, 368.97f), new(-183.63f, 352.53f, 368.99f), new(-187.27f, 351.95f, 368.91f), new(-190.91f, 351.84f, 368.83f), new(-194.56f, 351.8f, 368.8f), new(-196.55f, 351.8f, 368.98f), new(-198.78f, 351.8f, 369.88f), new(-202.32f, 351.66f, 368.8f), new(-206.15f, 351.68f, 368.71f), new(-209.98f, 351.7f, 368.62f), new(-213.8f, 351.72f, 368.52f), new(-217.63f, 351.74f, 368.43f), new(-221.56f, 351.8f, 369.2f), new(-225.25f, 351.8f, 369.33f), new(-227.27f, 351.8f, 369.4f), new(-230.47f, 351.8f, 369.2f), new(-233.6f, 351.89f, 367.07f), new(-235.24f, 351.8f, 364.24f), new(-238.09f, 351.8f, 361.49f), new(-240.98f, 352f, 359.6f), new(-242.8f, 351.8f, 357.36f), new(-246.3f, 351.8f, 355.07f), new(-248f, 351.81f, 351.83f), new(-250.8f, 351.82f, 349.07f), new(-253.6f, 351.82f, 346.3f), new(-256.4f, 351.83f, 343.53f), new(-259.2f, 351.84f, 340.77f), new(-262f, 351.85f, 338f) }),
            // Real-client walked 2026-11-28 (tools/mission-crossref/leg-crate-lock.txt: its first walk to (-199.93, 351.8, 369.55), then its
            // second from (-198.72, 351.8, 369.9)): the crate leg's z 369 part back and the z 308 stair up, north on x -190 to the lock.
            ("the crate to the Whiskey Lock", new Vector3[] { new(-259f, 351.62f, 342.33f), new(-256.2f, 351.64f, 344.93f), new(-253.4f, 351.66f, 347.52f), new(-250.6f, 351.68f, 350.12f), new(-247.8f, 351.7f, 352.72f), new(-245f, 351.8f, 355.8f), new(-242.8f, 351.8f, 357.91f), new(-240.82f, 352.05f, 359.61f), new(-238f, 351.76f, 361.81f), new(-235.2f, 351.78f, 364.4f), new(-233.6f, 351.89f, 367.07f), new(-231.94f, 351.8f, 368.57f), new(-228.87f, 351.8f, 369.3f), new(-225.23f, 351.8f, 369.33f), new(-221.03f, 351.8f, 369.06f), new(-217.53f, 351.8f, 368.4f), new(-213.67f, 351.8f, 368.48f), new(-209.8f, 351.8f, 368.56f), new(-205.93f, 351.8f, 368.64f), new(-202.07f, 351.8f, 368.72f), new(-199.93f, 351.8f, 369.55f), new(-198.72f, 351.8f, 369.9f), new(-196.69f, 351.65f, 369.27f), new(-192.97f, 351.69f, 369.15f), new(-189.25f, 351.72f, 369.03f), new(-185.52f, 352.02f, 368.95f), new(-181.09f, 351.8f, 369.77f), new(-178.4f, 351.87f, 367.26f), new(-176.97f, 351.8f, 364.51f), new(-174.34f, 351.8f, 361.83f), new(-171.71f, 352.04f, 359.8f), new(-169.2f, 351.8f, 357.8f), new(-170.26f, 351.84f, 352.81f), new(-170.4f, 351.8f, 349.84f), new(-170.4f, 351.8f, 345.87f), new(-170.08f, 353.24f, 342.02f), new(-169.79f, 353.61f, 339.74f), new(-170.4f, 351.8f, 335.92f), new(-170.4f, 351.8f, 331.94f), new(-170.4f, 351.8f, 327.97f), new(-169.53f, 351.8f, 326.15f), new(-169.2f, 351.86f, 323.99f), new(-170.23f, 351.91f, 320.81f), new(-172.2f, 352f, 318.7f), new(-174f, 352.2f, 315.4f), new(-175.8f, 352.4f, 312.1f), new(-176.49f, 351.92f, 308.35f), new(-179.06f, 353.72f, 307.6f), new(-181.97f, 355.46f, 307.6f), new(-184.89f, 357.33f, 307.6f), new(-188.72f, 359.2f, 308.03f), new(-190f, 359.2f, 310f), new(-190f, 359.2f, 313.2f), new(-190f, 359.19f, 316.4f), new(-190f, 359.16f, 318f), new(-190.13f, 359.14f, 319.58f), new(-190.73f, 359.06f, 322.5f), new(-191.06f, 359.61f, 326.05f), new(-190.76f, 359.83f, 329.4f), new(-192.6f, 359.6f, 331.4f), new(-193.12f, 359.76f, 334.32f), new(-194f, 359.6f, 338f) }),
            ("the Whiskey Lock to console A", new Vector3[] { new(-194f, 359.59f, 340f), new(-231f, 359.59f, 346f), new(-234f, 359.59f, 342f) }),
            ("console A to Zlinar", new Vector3[] { new(-234f, 359.59f, 342f), new(-228f, 359.59f, 346f), new(-178f, 359.59f, 344f), new(-177f, 359.59f, 340f) }),
            ("Zlinar to West conduit 1", new Vector3[] { new(-177f, 359.59f, 340f), new(-181f, 359.59f, 333f), new(-205f, 359.6f, 331f), new(-206f, 359.26f, 326f), new(-206f, 359f, 298f), new(-204f, 359.29f, 278f), new(-192f, 356.83f, 276f), new(-191f, 356.26f, 276f), new(-190f, 355.63f, 276f), new(-189f, 354.94f, 276f), new(-188f, 354.22f, 276f), new(-187f, 353.49f, 276f), new(-186f, 352.78f, 276f), new(-185f, 352.09f, 276f), new(-184f, 351.52f, 276f), new(-177f, 351.27f, 274f), new(-174f, 350.31f, 265f), new(-174f, 348.83f, 262f), new(-174f, 348.26f, 261f), new(-174f, 347.63f, 260f), new(-174f, 346.94f, 259f), new(-174f, 346.22f, 258f), new(-174f, 345.49f, 257f), new(-174f, 344.78f, 256f), new(-174f, 344.09f, 255f), new(-174f, 343.52f, 254f), new(-174f, 343f, 211f), new(-175f, 343f, 210f), new(-175.93f, 343.11f, 208.57f), new(-177f, 342.81f, 208f), new(-178f, 342.35f, 207f), new(-179f, 341.47f, 206f), new(-180f, 340.8f, 206f), new(-181f, 340.13f, 206f), new(-182f, 339.46f, 206f), new(-183f, 338.79f, 206f), new(-184f, 338.12f, 206f), new(-185f, 337.45f, 206f), new(-186f, 336.78f, 206f), new(-187f, 336.11f, 206f), new(-188f, 335.61f, 206f), new(-235f, 335.61f, 204f), new(-268f, 335.61f, 207f), new(-272f, 335.61f, 233f), new(-294f, 335.61f, 239f), new(-305f, 335.61f, 241f), new(-306f, 335.61f, 250.09f), new(-305f, 335.61f, 264f), new(-296f, 335.61f, 266f), new(-289f, 335.61f, 269f), new(-280f, 335.61f, 271f), new(-278f, 335.23f, 288f), new(-278f, 335.31f, 289f), new(-278f, 335.36f, 290f), new(-278f, 335.36f, 291f), new(-278f, 335.37f, 292f), new(-278f, 335.38f, 293f), new(-278f, 335.37f, 294f), new(-278f, 335.3f, 295f), new(-279f, 333.86f, 304f), new(-279f, 333.38f, 305f), new(-279f, 332.83f, 306f), new(-279f, 332.26f, 307f), new(-279f, 331.62f, 308f), new(-279f, 330.9f, 309f), new(-279f, 330.15f, 310f), new(-279f, 329.39f, 311f), new(-279f, 328.71f, 312f), new(-279f, 328.05f, 313f), new(-279f, 327.5f, 314f), new(-280f, 326.96f, 319f), new(-281f, 327.28f, 320f), new(-282f, 327.07f, 321f), new(-283f, 326.96f, 322f), new(-284f, 326.84f, 322f), new(-285f, 326.74f, 322f), new(-286f, 326.74f, 322f), new(-287f, 326.75f, 322f), new(-306f, 327.19f, 323f), new(-310f, 327f, 317f), new(-310f, 324.83f, 310f), new(-310f, 324.26f, 309f), new(-310f, 323.63f, 308f), new(-310f, 322.94f, 307f), new(-310f, 322.22f, 306f), new(-310f, 321.49f, 305f), new(-310f, 320.78f, 304f), new(-310f, 320.09f, 303f), new(-310f, 319.52f, 302f), new(-310f, 319f, 299f), new(-310f, 319.1f, 280f), new(-307.3f, 318.9f, 280f), new(-295f, 311.61f, 280f), new(-296.98f, 311.61f, 282.36f), new(-299f, 311.61f, 283f), new(-320f, 311.61f, 283f), new(-331f, 311.61f, 274f), new(-332f, 311.61f, 270.22f), new(-331f, 311.61f, 245f), new(-313f, 312.03f, 237f), new(-312f, 313.44f, 236f), new(-311f, 314.85f, 235f), new(-310f, 315.11f, 234f), new(-309f, 315.11f, 234f), new(-308f, 315.91f, 233f), new(-307f, 316.9f, 233f), new(-298.78f, 319.63f, 228.62f), new(-298.88f, 319.63f, 225.93f), new(-301.37f, 319.59f, 225.1f), new(-301f, 319.59f, 224f), new(-284f, 319.6f, 180f), new(-272f, 316.83f, 180f), new(-271f, 316.26f, 180f), new(-270f, 315.63f, 180f), new(-269f, 314.94f, 180f), new(-268f, 314.22f, 180f), new(-267f, 313.49f, 180f), new(-266f, 312.78f, 180f), new(-265f, 312.09f, 180f), new(-264f, 311.52f, 180f), new(-255f, 311.26f, 177f), new(-252f, 311.17f, 168f), new(-252.41f, 311.13f, 163.59f), new(-242f, 311.17f, 166f), new(-237.32f, 311.2f, 176.22f), new(-223.45f, 311.7f, 182.74f), new(-222f, 312.27f, 181f), new(-219f, 314.05f, 183f), new(-218f, 314.5f, 183f), new(-217f, 314.5f, 184f), new(-211f, 314.5f, 218f), new(-211f, 314.5f, 219f), new(-211f, 314.5f, 220f), new(-211f, 314.5f, 221f), new(-211f, 314.5f, 222f), new(-211f, 314.5f, 226f), new(-211f, 314.5f, 227f), new(-211f, 314.5f, 228f), new(-211f, 314.5f, 229f), new(-211f, 314.5f, 230f), new(-211f, 314.5f, 234f), new(-211f, 314.5f, 235f), new(-211f, 314.5f, 236f), new(-211f, 314.5f, 237f), new(-211f, 314.5f, 238f), new(-211f, 314.5f, 242f), new(-211f, 314.5f, 243f), new(-211f, 314.5f, 244f), new(-211f, 314.5f, 245f), new(-211f, 314.5f, 246f), new(-211f, 314.5f, 250f), new(-211f, 314.5f, 251f), new(-211f, 314.5f, 252f), new(-210f, 314.5f, 255f), new(-210f, 314.5f, 256f), new(-209f, 314.05f, 257f), new(-208f, 313.19f, 257f), new(-207f, 312.4f, 258f), new(-206f, 312.23f, 258f), new(-203f, 311.37f, 259f), new(-188f, 311f, 260f) }),
            ("West conduit 1 to West conduit 2", new Vector3[] { new(-188f, 311f, 260f), new(-203f, 311.37f, 260f), new(-204f, 311.61f, 258f), new(-207f, 312.41f, 259f), new(-206f, 312.27f, 259f), new(-208f, 313.19f, 258f), new(-209f, 314.05f, 257f), new(-210f, 314.5f, 256f), new(-211f, 314.5f, 255f), new(-216f, 314.5f, 236f), new(-216f, 314.5f, 185f), new(-217f, 314.5f, 184f), new(-218f, 314.5f, 183f), new(-220f, 313.19f, 182f), new(-223.71f, 311.79f, 181.71f), new(-225f, 311.37f, 181f), new(-236f, 311.27f, 177f), new(-240f, 311.17f, 168f), new(-243f, 311.12f, 165f), new(-249f, 311.12f, 165f), new(-254f, 311.05f, 170f), new(-257f, 311.26f, 179f), new(-264f, 311.52f, 180f), new(-265f, 312.09f, 180f), new(-266f, 312.78f, 180f), new(-267f, 313.49f, 180f), new(-268f, 314.22f, 180f), new(-269f, 314.94f, 180f), new(-270f, 315.63f, 180f), new(-271f, 316.26f, 180f), new(-272f, 316.83f, 180f), new(-289f, 319.6f, 179f), new(-305f, 319.78f, 164f), new(-312f, 319.52f, 164f), new(-313f, 320.09f, 164f), new(-314f, 320.78f, 164f), new(-315f, 321.49f, 164f), new(-316f, 322.22f, 164f), new(-317f, 322.94f, 164f), new(-318f, 323.63f, 164f), new(-319f, 324.26f, 164f), new(-320f, 324.83f, 164f), new(-328f, 327.52f, 164f), new(-329f, 328.09f, 164f), new(-330f, 328.78f, 164f), new(-331f, 329.49f, 164f), new(-332f, 330.22f, 164f), new(-333f, 330.94f, 164f), new(-334f, 331.63f, 164f), new(-335f, 332.26f, 164f), new(-336f, 332.83f, 164f), new(-347f, 335.27f, 166f), new(-350f, 335.52f, 174f), new(-350f, 336.09f, 175f), new(-350f, 336.78f, 176f), new(-350f, 337.49f, 177f), new(-350f, 338.22f, 178f), new(-350f, 338.94f, 179f), new(-350f, 339.63f, 180f), new(-350f, 340.26f, 181f), new(-350f, 340.83f, 182f), new(-351f, 343.19f, 192f), new(-357f, 343f, 196f), new(-363f, 343.37f, 197f), new(-363.59f, 343.37f, 198.41f), new(-366f, 344.27f, 197f), new(-368f, 345.19f, 198f), new(-369f, 346.05f, 199f), new(-370f, 346.5f, 199f), new(-371f, 346.5f, 200f), new(-375f, 346.5f, 219f), new(-376f, 346.5f, 271f), new(-377f, 346.5f, 272f), new(-378f, 346.5f, 273f), new(-377.59f, 346.5f, 271.59f), new(-380f, 345.19f, 274f), new(-384.41f, 343.37f, 273.59f), new(-384f, 343.73f, 275f), new(-385f, 343.37f, 275f), new(-404f, 343f, 275f), new(-405f, 343f, 274f) }),
            ("West conduit 2 to the west pad", new Vector3[] { new(-405f, 343f, 274f), new(-399f, 343f, 276f), new(-385f, 343.37f, 275f), new(-384f, 343.73f, 275f), new(-384.41f, 343.37f, 273.59f), new(-382f, 344.27f, 275f), new(-380f, 345.19f, 274f), new(-379f, 346.05f, 273f), new(-378f, 346.5f, 273f), new(-377f, 346.5f, 272f), new(-373f, 346.5f, 253f), new(-372f, 346.5f, 201f), new(-371f, 346.5f, 200f), new(-370f, 346.5f, 199f), new(-368f, 345.19f, 198f), new(-363.59f, 343.37f, 198.41f), new(-363f, 343.37f, 197f), new(-353f, 343.27f, 194f), new(-350f, 342.31f, 185f), new(-350f, 340.83f, 182f), new(-350f, 340.26f, 181f), new(-350f, 339.63f, 180f), new(-350f, 338.94f, 179f), new(-350f, 338.22f, 178f), new(-350f, 337.49f, 177f), new(-350f, 336.78f, 176f), new(-350f, 336.09f, 175f), new(-350f, 335.52f, 174f), new(-347f, 335.27f, 166f), new(-336f, 332.83f, 164f), new(-335f, 332.26f, 164f), new(-334f, 331.63f, 164f), new(-333f, 330.94f, 164f), new(-332f, 330.22f, 164f), new(-331f, 329.49f, 164f), new(-330f, 328.78f, 164f), new(-329f, 328.09f, 164f), new(-328f, 327.52f, 164f), new(-320f, 324.83f, 164f), new(-319f, 324.26f, 164f), new(-318f, 323.63f, 164f), new(-317f, 322.94f, 164f), new(-316f, 322.22f, 164f), new(-315f, 321.49f, 164f), new(-314f, 320.78f, 164f), new(-313f, 320.09f, 164f), new(-312f, 319.52f, 164f), new(-303f, 319.6f, 163f), new(-294f, 319.59f, 143f) }),
            // Real-client walked 2026-11-28: the West entrance leg's corners (the deck corners (-302, 337.21, 249) .. (-294, 335.61, 240):
            // the navmesh corner (-299.75, 336.03, 240.55) never passes; the same climb and 311.6 corner), the crate floor as walked
            // (/tmp/tf/sec3.txt) to (-270.55, 351.8, 342.72), then (-274, 351.8, 343), the walk's (-276.58, 352.19, 345.44) (-276.91, 351.43, 351.09)
            // (the straight line to (-277, 351.8, 354) has no client floor at (-275.8, 349.7)), (-277, 351.8, 354) (-278, 351.5, 364) and
            // the walk's last point (-278, 351.25, 371) in the room's r5.
            ("the west pad to the secure room", new Vector3[] { new(-294f, 319.59f, 143f), new(-300f, 319.59f, 173f), new(-300f, 319.59f, 192f), new(-300f, 319.59f, 193f), new(-300f, 319.63f, 194f), new(-301f, 319.63f, 195f), new(-301f, 319.63f, 196f), new(-301f, 319.63f, 197f), new(-301f, 319.63f, 198f), new(-301f, 319.59f, 224f), new(-302f, 319.59f, 225f), new(-303f, 319.63f, 226f), new(-304f, 319.64f, 227f), new(-304f, 319.64f, 228f), new(-304f, 319.5f, 229f), new(-304f, 319.31f, 230f), new(-305f, 318.9f, 231f), new(-306f, 317.9f, 232f), new(-307f, 316.9f, 233f), new(-308f, 315.91f, 233f), new(-309f, 315.11f, 234f), new(-310f, 315.11f, 234f), new(-311f, 314.85f, 235f), new(-312f, 313.44f, 236f), new(-313f, 312.03f, 237f), new(-315f, 311.61f, 239f), new(-316f, 311.61f, 240f), new(-317f, 311.61f, 240f), new(-318f, 311.61f, 240f), new(-319f, 311.61f, 240f), new(-320f, 311.61f, 241f), new(-321f, 311.61f, 242f), new(-332f, 311.61f, 246f), new(-335.7f, 311.6f, 270.1f), new(-331f, 311.61f, 275f), new(-309f, 319f, 290f), new(-309f, 319f, 291f), new(-309f, 319f, 292f), new(-309f, 318.99f, 293f), new(-309f, 318.99f, 294f), new(-309f, 318.99f, 295f), new(-309f, 318.99f, 296f), new(-309f, 318.99f, 297f), new(-309f, 318.99f, 298f), new(-309f, 318.99f, 299f), new(-310f, 319.52f, 302f), new(-310f, 320.09f, 303f), new(-310f, 320.78f, 304f), new(-310f, 321.49f, 305f), new(-310f, 322.22f, 306f), new(-310f, 322.94f, 307f), new(-310f, 323.63f, 308f), new(-310f, 324.26f, 309f), new(-310f, 324.83f, 310f), new(-308f, 327.27f, 321f), new(-301f, 327f, 323f), new(-287f, 326.75f, 322f), new(-286f, 326.74f, 322f), new(-285f, 326.74f, 322f), new(-284f, 326.84f, 322f), new(-283f, 326.96f, 322f), new(-282f, 327.07f, 321f), new(-281f, 327.28f, 320f), new(-280f, 326.96f, 319f), new(-279f, 327.5f, 314f), new(-279f, 328.05f, 313f), new(-279f, 328.71f, 312f), new(-279f, 329.39f, 311f), new(-279f, 330.15f, 310f), new(-279f, 330.9f, 309f), new(-279f, 331.62f, 308f), new(-279f, 332.26f, 307f), new(-279f, 332.83f, 306f), new(-279f, 333.38f, 305f), new(-279f, 333.86f, 304f), new(-278f, 335.3f, 295f), new(-278f, 335.37f, 294f), new(-278f, 335.38f, 293f), new(-278f, 335.37f, 292f), new(-278f, 335.36f, 291f), new(-278f, 335.36f, 290f), new(-278f, 335.31f, 289f), new(-278f, 335.23f, 288f), new(-280f, 335.61f, 271f), new(-295f, 335.61f, 267f), new(-302f, 336.36f, 258f), new(-302f, 336.64f, 257f), new(-302f, 336.91f, 256f), new(-302f, 337.19f, 255f), new(-302f, 337.21f, 249f), new(-301f, 337.76f, 248f), new(-300f, 338.28f, 247f), new(-299f, 338.14f, 246f), new(-298f, 337.73f, 245f), new(-297f, 337.19f, 244f), new(-297f, 336.4f, 243f), new(-297f, 335.61f, 242f), new(-296f, 335.61f, 241f), new(-294f, 335.61f, 240f), new(-293f, 335.61f, 240f), new(-292f, 335.61f, 240f), new(-291f, 335.61f, 240f), new(-290f, 335.61f, 240f), new(-289f, 335.61f, 240f), new(-288f, 335.61f, 240f), new(-287f, 335.61f, 240f), new(-286f, 335.61f, 240f), new(-285f, 335.61f, 240f), new(-284f, 335.61f, 239f), new(-283f, 335.61f, 238f), new(-282f, 335.61f, 237f), new(-281f, 335.61f, 237f), new(-280f, 335.61f, 237f), new(-279f, 335.61f, 237f), new(-278f, 335.61f, 237f), new(-277f, 335.61f, 237f), new(-271f, 335.93f, 231f), new(-268f, 335.61f, 207f), new(-200f, 335.61f, 204f), new(-188f, 335.61f, 206f), new(-187f, 336.11f, 206f), new(-186f, 336.78f, 206f), new(-185f, 337.45f, 206f), new(-184f, 338.12f, 206f), new(-183f, 338.79f, 206f), new(-182f, 339.46f, 206f), new(-181f, 340.13f, 206f), new(-180f, 340.8f, 206f), new(-179f, 341.47f, 206f), new(-178f, 342.35f, 207f), new(-177f, 342.81f, 208f), new(-176f, 343.11f, 209f), new(-175f, 343f, 210f), new(-175f, 342.99f, 221f), new(-175f, 342.99f, 222f), new(-175f, 342.99f, 223f), new(-175f, 342.99f, 224f), new(-175f, 342.99f, 225f), new(-175f, 342.99f, 226f), new(-175f, 342.99f, 227f), new(-175f, 343f, 228f), new(-175f, 343f, 229f), new(-174f, 343.52f, 254f), new(-174f, 344.09f, 255f), new(-174f, 344.78f, 256f), new(-174f, 345.49f, 257f), new(-174f, 346.22f, 258f), new(-174f, 346.94f, 259f), new(-174f, 347.63f, 260f), new(-174f, 348.26f, 261f), new(-174f, 348.83f, 262f), new(-174f, 350.31f, 265f), new(-177f, 351.27f, 274f), new(-184f, 351.52f, 276f), new(-185.52f, 352.25f, 276.19f), new(-188.83f, 354.8f, 276.4f), new(-192.13f, 356.9f, 276.4f), new(-195.43f, 358.47f, 277.14f), new(-198.72f, 359.2f, 277.05f), new(-201.16f, 359.27f, 277.27f), new(-203.29f, 359.42f, 279f), new(-204.76f, 359.11f, 282.75f), new(-204.69f, 359.27f, 286.61f), new(-204.62f, 359.25f, 290.47f), new(-206f, 359.37f, 294.69f), new(-206.12f, 359f, 299.16f), new(-205.86f, 359f, 302.1f), new(-205.92f, 359.23f, 306f), new(-205.99f, 359.29f, 309.91f), new(-206f, 359f, 313.83f), new(-206f, 359f, 317.74f), new(-206f, 359.09f, 321.6f), new(-204.8f, 359f, 323.6f), new(-204.27f, 359.51f, 325.8f), new(-205.4f, 360f, 328.8f), new(-203.2f, 359.6f, 331.4f), new(-199.45f, 359.6f, 330.34f), new(-196.49f, 359.6f, 330.43f), new(-194.37f, 359.6f, 331.4f), new(-190.76f, 359.83f, 329.4f), new(-191.06f, 359.61f, 326.05f), new(-190.47f, 359f, 322.84f), new(-190.14f, 359.15f, 319.39f), new(-189.51f, 359.13f, 317.46f), new(-190f, 359.2f, 313.76f), new(-190f, 359.2f, 310f), new(-188.72f, 359.2f, 308.03f), new(-186.34f, 358.27f, 307.6f), new(-183.43f, 356.4f, 307.6f), new(-180.51f, 354.58f, 307.6f), new(-176.49f, 351.92f, 308.35f), new(-177.07f, 351.86f, 310.99f), new(-174.9f, 352.3f, 313.75f), new(-173.1f, 352.1f, 317.05f), new(-171.3f, 351.9f, 320.35f), new(-169.2f, 351.86f, 323.99f), new(-169.53f, 351.8f, 326.15f), new(-170.4f, 351.8f, 327.97f), new(-170.4f, 351.8f, 331.94f), new(-170.4f, 351.8f, 335.92f), new(-169.79f, 353.61f, 339.74f), new(-170.08f, 353.24f, 342.02f), new(-170.4f, 351.8f, 345.87f), new(-170.4f, 351.8f, 349.84f), new(-169.2f, 351.8f, 355.81f), new(-171.71f, 352.04f, 359.8f), new(-174.34f, 351.8f, 361.83f), new(-176.97f, 351.8f, 364.51f), new(-178.4f, 351.87f, 367.26f), new(-179.99f, 351.8f, 368.97f), new(-183.63f, 352.53f, 368.99f), new(-187.27f, 351.95f, 368.91f), new(-190.91f, 351.84f, 368.83f), new(-194.56f, 351.8f, 368.8f), new(-197.43f, 351.8f, 369.72f), new(-199.93f, 351.8f, 369.55f), new(-202.07f, 351.8f, 368.72f), new(-205.93f, 351.8f, 368.64f), new(-209.8f, 351.8f, 368.56f), new(-213.67f, 351.8f, 368.48f), new(-217.53f, 351.8f, 368.4f), new(-221.03f, 351.8f, 369.06f), new(-223.3f, 351.8f, 369.26f), new(-227.27f, 351.8f, 369.4f), new(-230.47f, 351.8f, 369.2f), new(-233.6f, 351.89f, 367.07f), new(-235.47f, 351.8f, 364.49f), new(-238.53f, 351.8f, 361.98f), new(-241.6f, 351.8f, 359.47f), new(-244.67f, 351.8f, 356.96f), new(-247.73f, 351.8f, 354.44f), new(-250.8f, 351.8f, 351.93f), new(-253.87f, 351.8f, 349.42f), new(-256.93f, 351.8f, 346.91f), new(-259.86f, 351.87f, 343.21f), new(-263.19f, 351.8f, 342.81f), new(-266.87f, 351.8f, 342.64f), new(-270.55f, 351.8f, 342.72f), new(-274f, 351.8f, 343f), new(-276.58f, 352.19f, 345.44f), new(-276.91f, 351.43f, 351.09f), new(-277f, 351.8f, 354f), new(-278f, 351.5f, 364f), new(-278f, 351.25f, 371f) }),
            ("the west pad to Atta pool 531729", new Vector3[] { new(-294f, 319.59f, 143f), new(-300f, 319.59f, 173f), new(-300f, 319.59f, 192f), new(-300f, 319.59f, 193f), new(-302.06f, 319.63f, 194.94f), new(-301f, 319.63f, 197f), new(-301f, 319.63f, 198f), new(-301f, 319.59f, 224f), new(-301.37f, 319.59f, 225.1f), new(-298.88f, 319.63f, 225.93f), new(-298.78f, 319.63f, 228.62f), new(-307f, 316.9f, 233f), new(-308f, 315.91f, 233f), new(-309f, 315.11f, 234f), new(-310f, 315.11f, 234f), new(-311f, 314.85f, 235f), new(-312f, 313.44f, 236f), new(-313f, 312.03f, 237f), new(-315f, 311.61f, 239f), new(-317.62f, 311.61f, 239.58f), new(-332f, 311.61f, 246f), new(-333f, 311.61f, 275f), new(-320f, 311.61f, 283f), new(-299f, 311.61f, 283f), new(-296.98f, 311.61f, 282.36f), new(-295f, 311.61f, 280f), new(-307.3f, 318.9f, 280f), new(-310f, 319.1f, 280f), new(-310f, 319f, 299f), new(-309f, 318.99f, 299f), new(-310f, 319.52f, 302f), new(-310f, 320.09f, 303f), new(-310f, 320.78f, 304f), new(-310f, 321.49f, 305f), new(-310f, 322.22f, 306f), new(-310f, 322.94f, 307f), new(-310f, 323.63f, 308f), new(-310f, 324.26f, 309f), new(-310f, 324.83f, 310f), new(-308f, 327.27f, 321f), new(-301f, 327f, 323f), new(-287f, 326.75f, 322f), new(-286f, 326.74f, 322f), new(-285f, 326.74f, 322f), new(-284f, 326.84f, 322f), new(-283f, 326.96f, 322f), new(-282f, 327.07f, 321f), new(-281f, 327.28f, 320f), new(-280f, 326.96f, 319f), new(-279f, 327.5f, 314f), new(-279f, 328.05f, 313f), new(-279f, 328.71f, 312f), new(-279f, 329.39f, 311f), new(-279f, 330.15f, 310f), new(-279f, 330.9f, 309f), new(-279f, 331.62f, 308f), new(-279f, 332.26f, 307f), new(-279f, 332.83f, 306f), new(-279f, 333.38f, 305f), new(-279f, 333.86f, 304f), new(-278f, 335.3f, 295f), new(-278f, 335.37f, 294f), new(-278f, 335.38f, 293f), new(-278f, 335.37f, 292f), new(-278f, 335.36f, 291f), new(-278f, 335.36f, 290f), new(-278f, 335.31f, 289f), new(-278f, 335.23f, 288f), new(-280f, 335.61f, 271f), new(-295f, 335.61f, 267f), new(-305f, 335.61f, 264f), new(-306f, 335.61f, 253.71f), new(-305f, 335.61f, 241f), new(-294f, 335.61f, 239f), new(-271f, 335.64f, 232f), new(-268f, 335.61f, 207f), new(-248f, 335.61f, 201f), new(-246f, 334.89f, 190f), new(-246f, 334.27f, 189f), new(-246f, 333.38f, 188f), new(-246f, 332.36f, 187f), new(-246f, 331.62f, 186f), new(-246f, 330f, 182f), new(-246f, 329.4f, 181f), new(-246f, 328.8f, 180f), new(-246f, 327.75f, 178f), new(-246f, 327.53f, 177f), new(-246.2f, 327.16f, 175.4f) }),
            ("the west pad to Atta pool 531728", new Vector3[] { new(-294f, 319.59f, 143f), new(-287f, 319.6f, 167f), new(-287f, 319.59f, 221f), new(-289f, 319.63f, 227f), new(-288f, 319.63f, 228f), new(-287f, 319.63f, 229f), new(-286f, 319.63f, 229f), new(-285f, 319.36f, 230f), new(-284f, 319.1f, 231f), new(-283f, 318.9f, 232f), new(-282f, 317.9f, 233f), new(-281f, 316.9f, 233f), new(-280f, 315.91f, 233f), new(-277.59f, 315.11f, 231.24f), new(-275f, 314.14f, 234f), new(-275f, 312.73f, 236f), new(-257f, 311.61f, 240f), new(-248f, 311.61f, 246f), new(-248f, 311.61f, 247f), new(-250f, 311.61f, 248f), new(-248f, 311.61f, 249f), new(-248f, 311.61f, 250f), new(-249.41f, 311.61f, 249.59f), new(-249f, 311.61f, 273f), new(-250f, 311.61f, 274f), new(-250.65f, 311.61f, 275f), new(-252f, 311.61f, 276f), new(-278f, 312.26f, 292f), new(-279f, 312f, 294f), new(-279f, 310.58f, 301f), new(-279f, 310.18f, 302f), new(-279f, 309.51f, 303f), new(-279f, 308.53f, 304f), new(-279f, 307.56f, 305f), new(-279f, 306.72f, 306f), new(-279f, 306.29f, 307f), new(-285f, 302.04f, 320f), new(-285f, 302.04f, 321f), new(-285f, 302.04f, 322f), new(-285f, 302.04f, 323f), new(-285f, 302.04f, 324f), new(-297f, 303.52f, 337.8f) }),
            ("the secure room to Atta pool 531731", new Vector3[] { new(-278f, 351f, 372f), new(-277f, 351.64f, 344f), new(-271f, 351.61f, 342f), new(-258f, 351.61f, 343f), new(-227f, 351.61f, 374f), new(-217f, 351.61f, 376f), new(-215.06f, 352.52f, 379.06f), new(-209f, 352.37f, 381f), new(-207f, 351.16f, 386f), new(-207f, 350.31f, 387f), new(-207f, 349.39f, 388f), new(-207f, 348.4f, 389f), new(-207f, 347.66f, 390f), new(-207f, 346.05f, 394f), new(-207f, 345.45f, 395f), new(-207f, 344.84f, 396f), new(-208f, 342.47f, 405f), new(-208f, 342.34f, 406f), new(-208.71f, 342.15f, 407.71f), new(-208f, 342.08f, 409f), new(-208f, 342.08f, 410f), new(-220f, 342.42f, 434f), new(-242f, 343.11f, 436f), new(-243f, 344.04f, 436f), new(-244f, 344.99f, 436f), new(-245f, 345.93f, 436f), new(-246f, 346.89f, 436f), new(-247f, 347.71f, 436f), new(-248f, 348.54f, 436f), new(-249f, 349.38f, 436f), new(-250f, 350.21f, 436f), new(-272f, 350.78f, 436f), new(-272.17f, 350.33f, 438.02f), new(-274.43f, 349.29f, 438.8f), new(-273.3f, 351.39f, 436.1f) }),
            ("Atta pool 531731 to Atta pool 531727", new Vector3[] { new(-272f, 350.78f, 436f), new(-264f, 352.56f, 436f), new(-251f, 352.96f, 450f), new(-246f, 355.73f, 453f), new(-245f, 356.31f, 454f), new(-244f, 356.86f, 455.35f), new(-243f, 357.47f, 456f), new(-242f, 358.14f, 456f), new(-241f, 358.81f, 456f), new(-240f, 359.48f, 456f), new(-239f, 360.15f, 456f), new(-238f, 360.83f, 456f), new(-237f, 361.89f, 456f), new(-236f, 362.96f, 456f), new(-235f, 364.02f, 456f), new(-234f, 365.09f, 456f), new(-233f, 365.69f, 456f), new(-237.66f, 360.94f, 461.66f), new(-224f, 366.35f, 455f), new(-221.6f, 367.1f, 451.9f) }),
            ("the east pad to the East entrance", new Vector3[] { new(260f, 295.59f, 35f), new(260f, 295.59f, 50f) }),
            ("the East entrance to the security console", new Vector3[] { new(260f, 295.59f, 50f), new(260f, 295.59f, 68f) }),
            ("the security console to East conduit 1", new Vector3[] { new(260f, 295.59f, 68f), new(248f, 295.81f, 56f), new(215f, 287.08f, 60f), new(198f, 287.01f, 89f), new(185f, 290.05f, 91f), new(183f, 290.5f, 95f), new(179f, 290.5f, 155f), new(176f, 290.5f, 165f), new(153f, 287f, 168f), new(152f, 287f, 167f) }),
            ("East conduit 1 to East conduit 2", new Vector3[] { new(152f, 287f, 167f), new(173f, 288.4f, 166f), new(179f, 290.5f, 162f), new(183f, 290.5f, 102f), new(183f, 290.5f, 95f), new(185f, 290.05f, 91f), new(202f, 287.27f, 85f), new(212f, 287.06f, 63f), new(227f, 287.02f, 56f), new(253f, 295.6f, 58f), new(273f, 295.69f, 72f), new(299f, 287.26f, 75f), new(305f, 287.11f, 88f), new(330f, 287.61f, 90f), new(337f, 290.5f, 92f), new(341f, 290.5f, 152f), new(344f, 290.5f, 165f), new(367f, 287f, 168f), new(368f, 287f, 167f) }),
            ("East conduit 2 to the east pad", new Vector3[] { new(368f, 287f, 167f), new(347f, 288.4f, 166f), new(341f, 290.5f, 162f), new(338f, 290.5f, 102f), new(336f, 290.5f, 91f), new(303f, 287.27f, 86f), new(295f, 287.11f, 72f), new(268f, 295.6f, 70f), new(260f, 295.59f, 35f) }),
            ("the north pad to Danners north", new Vector3[] { new(46f, 345.61f, 340f), new(46f, 345.61f, 348f) }),
            ("Danners north to the control room", new Vector3[] { new(46f, 345.61f, 348f), new(45f, 345.61f, 359f), new(19f, 345.61f, 372f), new(-9f, 345.64f, 374f), new(-11f, 353f, 434f), new(-10f, 353.6f, 480f) }),
            ("the control room to Danners (row 33)", new Vector3[] { new(-10f, 353.6f, 480f), new(-8f, 353.6f, 477f) }),
            ("the control room to the reliquary", new Vector3[] { new(-10f, 353.6f, 480f), new(-9f, 353f, 420f), new(-8f, 345.61f, 373f), new(3f, 345.61f, 375f), new(12f, 345.61f, 387f), new(17f, 345.61f, 406f), new(30f, 345.61f, 419f), new(59f, 345.61f, 421f), new(62f, 345.34f, 431f), new(66f, 336.27f, 454f), new(65f, 336.12f, 455f), new(66f, 336.41f, 465f) }),
            ("the reliquary to the generator explosive", new Vector3[] { new(66f, 336.41f, 465f), new(65f, 336.12f, 455f), new(66f, 336.48f, 452f), new(60f, 345.61f, 422f), new(49f, 345.61f, 420f), new(37f, 345.65f, 420f), new(26f, 345.61f, 420f), new(23f, 345.61f, 417f), new(20f, 345.61f, 415f), new(14f, 345.61f, 415f), new(-46f, 345.61f, 420f), new(-58f, 345.61f, 425f), new(-69f, 345.54f, 446f) }),
            ("the generator explosive to the north pad", new Vector3[] { new(-69f, 345.54f, 446f), new(-58f, 345.61f, 425f), new(-46f, 345.61f, 420f), new(2f, 345.61f, 415f), new(12f, 345.61f, 401f), new(17f, 345.61f, 382f), new(47f, 345.61f, 354f), new(46f, 345.61f, 340f) }),
        };

        /// <summary>
        /// The West legs the real client walked on 2026-11-28 (the West entrance to the crate, the crate to the Whiskey Lock, pad 931
        /// to the secure room; corners in Walks) that ClientFloorLine with the player's half width still refuses (first refusal per
        /// direction and start shift, 2026-11-28): the entrance room at (-296, 319.6, 180) (head height beside the line); pad 931's
        /// start at (-300..-301, 319.63, 194-195) (knee height); the 335.6 deck at (-232, 335.61, 205.4) (knee height); the ramp top
        /// at (-176.4, 343.1, 208.6) (no client floor within 1.1 m up); the 351.8 floor along z 369 at x -182..-186 (knee height, all
        /// three legs; every real-client track there, z 368.2-369.8, is refused too). The client walked them: the rule is not bent,
        /// they stay out of TheWalksGoOnTheClientsFloor's assertion (their ends too) until the rule and the client agree there.
        /// </summary>
        internal static readonly string[] WestLegsRefused =
        {
            "the West entrance to the crate",
            "the crate to the Whiskey Lock",
            "the west pad to the secure room",
        };

        /// <summary>The places only the refused West legs reach (WestLegsRefused).</summary>
        private static readonly string[] OnlyOnRefusedLegs = { "1764 crate" };

        /// <summary>The squad's copy of the Fault Lever (through Ligo Thunderhead's door), as the server makes it and keeps it.</summary>
        internal static MapChannel IntoFaultLever(WildernessRuntimeTestHarness harness)
        {
            if (!harness.Maps.MapChannelArray.ContainsKey(ThunderheadMissionDataV1.MapContextId))
                PlateauInstanceMaps.LoadMap(harness, ThunderheadMissionDataV1.MapContextId);
            if (!harness.Maps.MapChannelArray.ContainsKey(N.FaultLever))
                PlateauInstanceMaps.LoadMap(harness, N.FaultLever);
            var copy = PlateauInstanceMaps.ThroughTheDoor(harness, N.FaultLever);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            return copy;
        }

        /// <summary>Out of the copy to Darren on Ligo Thunderhead.</summary>
        internal static MapChannel OutToThunderhead(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            harness.Manager.Scenes.Detach(harness.Client, copy);
            return ThunderheadSubstationTests.EnterThunderhead(harness, At(DarrenAt) + new Vector3(0, 0, 2));
        }

        /// <summary>The player walks the declared leg in steps of 1 m or less; the first step at which <paramref name="done"/> holds.</summary>
        internal static Vector3? Walk(WildernessRuntimeTestHarness harness, MapChannel copy, string label, System.Func<bool> done = null)
        {
            var areas = new MissionAreaService(() => harness.Manager);
            var steps = R.Steps(Walks.Single(walk => walk.Label == label).Corners);
            harness.MoveTo(steps[0]);
            harness.Drain();
            Vector3? first = null;
            for (var step = 1; step < steps.Count; step++)
            {
                harness.MoveTo(steps[step]);
                areas.RecordAcceptedMovement(harness.Client, steps[step - 1], steps[step]);
                harness.Drain();
                if (first == null && done != null && done())
                    first = steps[step];
            }
            P.Tick(harness, copy, 250);
            return first;
        }

        /// <summary>The player at the level, live and durable (an accept checks the character row).</summary>
        internal static void AtLevel(WildernessRuntimeTestHarness harness, uint level)
        {
            using (var unit = harness.Context.CreateChar())
                unit.Characters.UpdateCharacterLevel(harness.Client.Player.Id, (byte)level);
            harness.Client.Player.Level = (byte)level;
        }

        internal static uint[] Offered(WildernessRuntimeTestHarness harness)
        {
            harness.Manager.OfferArrivalMissions(harness.Client);
            return harness.Drain().OfType<DispenseRadioMissionPacket>().Select(packet => packet.MissionId).Distinct().ToArray();
        }

        /// <summary>The mission offered on arrival and taken by radio.</summary>
        internal static void TakeByRadio(WildernessRuntimeTestHarness harness, uint mission)
        {
            Assert.IsTrue(Offered(harness).Contains(mission), $"{mission} on arrival");
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(harness.Client, mission), $"{mission} taken by radio");
            harness.Drain();
        }

        /// <summary>The console used: turned on, closed.</summary>
        private static void UseConsole(WildernessRuntimeTestHarness harness, MapChannel copy, string role, uint name)
        {
            var console = P.SceneObject(harness, copy, Wrench.MissionId, role);
            Assert.AreEqual((Wrench.ConsoleClass, (UseObjectState)Wrench.OffState, true, name), ((uint)console.EntityClassId, console.StateId, console.IsEnabled, console.NameOverrideId), $"{role}: off, usable");
            P.Use(harness, copy, console, Wrench.UseArgument);
            P.Tick(harness, copy, 250);
            console = P.SceneObject(harness, copy, Wrench.MissionId, role);
            Assert.AreEqual(((UseObjectState)Wrench.OnState, false), (console.StateId, console.IsEnabled), $"{role}: on, closed");
        }

        /// <summary>Zlinar killed (hostile, the client's name); his corpse picked up: the Yankee Key.</summary>
        internal static void KillZlinar(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            QT.SpawnNear(harness, copy, N.ZlinarPool, N.ZlinarAt);
            var zlinar = P.Here(copy).First(creature => creature.DbId == N.Zlinar && creature.State != CharacterState.Dead);
            Assert.AreEqual((TargetCategory.Hostile, N.ZlinarName), (zlinar.TargetCategory, zlinar.NameId), "Zlinar hostile, the client's name");
            var loot = Kill(harness, copy, N.Zlinar);
            Assert.AreEqual(1, loot.LootItems.Count(item => item.ItemTemplateId == Wrench.YankeeTemplate), "the Yankee Key on his corpse");
            loot.Credits = 0;
            PickUp(harness, loot);
            P.Tick(harness, copy, 250);
        }

        /// <summary>Each explosive's use blows its conduit (n/2, then the objective done).</summary>
        private static void BlowConduits(WildernessRuntimeTestHarness harness, MapChannel copy, System.Func<int, string> device, System.Func<int, string> conduit, uint objective)
        {
            for (var index = 0; index < 2; index++)
            {
                var standing = P.SceneObject(harness, copy, Wrench.MissionId, conduit(index));
                Assert.AreEqual((Wrench.GeneratorClass, (UseObjectState)Wrench.IntactState, false, Wrench.ConduitName),
                    ((uint)standing.EntityClassId, standing.StateId, standing.IsEnabled, standing.NameOverrideId), $"{conduit(index)}: intact, named 240, not usable");
                var explosive = P.SceneObject(harness, copy, Wrench.MissionId, device(index));
                Assert.AreEqual((Wrench.DeviceClass, Wrench.ExplosiveName), ((uint)explosive.EntityClassId, explosive.NameOverrideId), $"{device(index)}: named 311");
                P.Use(harness, copy, explosive, Wrench.UseArgument);
                P.Tick(harness, copy, 250);
                Assert.AreEqual((UseObjectState)Wrench.DestroyedState, P.SceneObject(harness, copy, Wrench.MissionId, conduit(index)).StateId, $"{conduit(index)} blown");
                Assert.AreEqual(index == 0 ? MissionObjectiveState.Incomplete : MissionObjectiveState.Completed, Objective(harness, Wrench.MissionId, objective), $"{objective}: {index + 1}/2");
            }
        }

        /// <summary><paramref name="count"/> Atta of the Fault Lever's kinds killed, the pools spawned as needed.</summary>
        internal static void KillAtta(WildernessRuntimeTestHarness harness, MapChannel copy, int count)
        {
            var kinds = new[] { Elim.AttaSoldier, Elim.AttaHarvester, Elim.AttaGrub };
            var killed = 0;
            foreach (var pool in Elim.AttaPools)
            {
                var row = harness.World.SpawnPoolEntries.AsNoTracking().Single(entry => entry.Id == pool);
                while (killed < count)
                {
                    var alive = P.Here(copy).FirstOrDefault(creature => creature.SpawnPool?.DbId == pool && kinds.Contains(creature.DbId) && creature.State != CharacterState.Dead);
                    if (alive == null)
                    {
                        if (P.Here(copy).Any(creature => creature.SpawnPool?.DbId == pool))
                            break;
                        QT.SpawnNear(harness, copy, pool, (row.PosX, row.PosY, row.PosZ));
                        continue;
                    }
                    harness.MoveTo(alive.Position + new Vector3(0, 0, 2));
                    harness.Drain();
                    alive.Attributes[Attributes.Health].Current = 0;
                    harness.Creatures.HandleCreatureKill(copy, alive, harness.Client.Player);
                    harness.Drain();
                    killed++;
                }
                if (killed >= count)
                    break;
            }
            Assert.AreEqual(count, killed, "enough Atta");
            P.Tick(harness, copy, 250);
        }

        /// <summary>The set's pad rows on the copy, as InitTeleporters puts them on a loaded map, and the links (as AshenConscriptionQueenTests).</summary>
        internal static void LoadPads(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            var ids = N.Pads.Select(pad => pad.Id).ToArray();
            foreach (var row in harness.World.TeleporterEntries.AsNoTracking().Where(row => ids.Contains(row.Id)).ToList())
            {
                if (copy.Teleporters.TryGetValue(row.Id, out var standing))
                {
                    standing.TriggeredByPlayers.Clear();
                    harness.Objects.Teleporters.TryAdd(row.Id, standing);
                    continue;
                }
                var loaded = new DynamicObject
                {
                    Position = new Vector3((float)row.PosX, (float)row.PosY, (float)row.PosZ),
                    Rotation = row.Rotation,
                    MapContextId = row.MapContextId,
                    RuntimeMapChannel = copy,
                    EntityClassId = (EntityClasses)row.ClassId,
                    Comment = row.Description,
                    ObjectData = new WaypointInfo(row.Id, false, WaypointType.LocalTeleporter),
                    DynamicObjectType = DynamicObjectType.LocalTeleporter
                };
                copy.Teleporters.TryAdd(row.Id, loaded);
                harness.Objects.Teleporters.TryAdd(row.Id, loaded);
            }
            harness.Objects.InitLocalTeleporters();
            harness.Objects.DynamicObjectWorker(copy, 0);
        }

        /// <summary>Through the pad onto the far one.</summary>
        internal static void Teleport(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject pad)
        {
            harness.MoveTo(pad.Position + new Vector3(0, 0, 4));
            harness.Drain();
            harness.Objects.DynamicObjectProximityWorker(map, pad, 0);
            harness.MoveTo(pad.Position);
            harness.Drain();
            harness.Objects.DynamicObjectProximityWorker(map, pad, 0);
            Assert.IsNotNull(harness.Client.PendingTransfer, "taken by the pad");
            System.Threading.Thread.Sleep(DynamicObjectManager.PassageHoldMs + 50);
            harness.Objects.PassagesWorker(map);
            harness.Objects.TeleportAcknowledge(harness.Client);
            harness.Drain();
            Assert.IsNull(harness.Client.PendingTransfer);
        }
    }
}
