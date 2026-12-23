using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.Mission.Server;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;
using Microsoft.EntityFrameworkCore;
using Rasa.Structures.World;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static AbyssRuntime;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;
    using static AbyssInstance;

    [TestClass, DoNotParallelize]
    public class AbyssGarrisonTests
    {
        [TestInitialize] public void Clock() => PlateauGiantKillerSquadTests.UseClock();
        [TestCleanup] public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        [TestMethod]
        public void EnteringTheSquadCopyOpensTheBriefingInClientOrder()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, new(-95, 555, 281));
            var captain = Npc(map, 810043);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, Npc(map, 810041), 1903));
            Assert.HasCount(4, R.Offer(h, captain, 1903).SelectableReward);
            Accept(h, captain, 1903);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1903, 2));
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, 1903, 0, null));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1903));
            Accept(h, captain, 1903);
            var copy = Enter(h, 2190);
            // The harness loads the map. Finish arrival as ManifestationManager.MissionArrival does.
            Assert.IsTrue(h.Client.MissionAreaService.RecordArrival(h.Client));
            Assert.AreEqual(1, h.Drain().OfType<ObjectiveCompletedPacket>().Count(p => p.MissionId == 1903 && p.ObjectiveId == 2));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1903, 2));
            var general = Npc(copy, 810049);
            var colonel = Npc(copy, 810050);
            Assert.AreEqual((10264U, 10531U), (general.NameId, colonel.NameId));
            Assert.IsEmpty(Topics(h, colonel, 1903));
            Assert.IsFalse(h.Manager.CompleteOfferedObjective(h.Client, colonel.EntityId, 1903, 1, 1));
            Talk(h, general, 1903, 1);
            AshenRuntime.Reload(h);
            Assert.IsEmpty(Topics(h, general, 1903));
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, 1903, 0, null));
            Talk(h, colonel, 1903, 3);
            Assert.IsFalse(h.Manager.CompleteOfferedMission(h.Client, colonel.EntityId, 1903, 0));
            RadioReward(h, 1903, 110000, 5000);
        }

        [TestMethod]
        [DataRow(1511U, "coupling", 400U)]
        [DataRow(1513U, "chair", 900U)]
        [DataRow(1512U, "camera", 2500U)]
        public void TheRightDistinctPiecesDisableEachInstallation(uint id, string prefix, uint health)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var map = EnterAbyss(h, new(-95, 555, 281));
            var captain = Npc(map, 810043);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, captain, id));
            AbyssIcarusTests.SeedCompleted(h, id == 1511 ? 1934U : 1511U);
            Assert.HasCount(4, R.Offer(h, captain, id).SelectableReward);
            Accept(h, captain, id);
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, id, 0, null));
            var copy = Enter(h, 2190);
            var log = new List<PythonPacket>();
            DynamicObject Piece(int number) => P.SceneObject(h, copy, id, $"{prefix}-{number}");
            var order = id == 1512 ? new[] { 8, 2, 1, 7, 5, 6, 4, 3 } : new[] { 1, 2, 4, 5, 9, 10, 11, 12, 8, 7, 6, 3 };
            var hits = new HashSet<int>();
            foreach (var number in order)
            {
                var obj = Piece(number);
                Assert.AreEqual(id switch { 1511 => number % 2 == 1 ? 20592U : 20593U, 1513 => 23173U, _ => 10290U }, (uint)obj.EntityClassId);
                Assert.AreEqual(id == 1511 ? 177U : 0U, obj.NameOverrideId);
                Assert.AreEqual(health, obj.CurrentHitPoints);
                if (hits.Count == 0)
                {
                    Assert.IsFalse(Shoot(h, copy, obj, (int)health - 1).OfType<ObjectiveCompletedPacket>().Any(p => p.MissionId == id));
                    Assert.AreEqual(1U, obj.CurrentHitPoints);
                }
                log.AddRange(Shoot(h, copy, obj, (int)health));
                hits.Add(number);
                Assert.IsFalse(obj.IsEnabled);
                if (hits.Count == 2)
                {
                    log.AddRange(Shoot(h, copy, obj, 9999));
                    AshenIndraFacilityTests.Restart(h, copy, id);
                    Assert.IsFalse(Piece(number).IsEnabled);
                }
                if (id != 1512)
                    for (int group = 1; group <= 4; group++)
                        Assert.AreEqual(Enumerable.Range(3 * group - 2, 3).All(hits.Contains),
                            Objective(h, id, (uint)group) == MissionObjectiveState.Completed, $"group {group}, piece {number}");
                Assert.AreEqual(hits.Count == order.Length, h.Client.Player.Missions[id].Completeable);
            }
            CheckCompletion(log, id, 1);
            Assert.AreEqual(id == 1512 ? 1 : 4, log.OfType<ObjectiveCompletedPacket>().Count(p => p.MissionId == id));
            captain = Npc(Leave(h, 2190), 810043);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, Npc(map, 810041), id));
            FullBagWaits(h, captain, id, 0, 3869);
            FailedTurnInPaysNothing(h, captain, id, 0);
            TurnIn(h, captain, id, id == 1512 ? 120000U : 130000U, 6900);
            if (id == 1511)
                foreach (uint next in new uint[] { 1512, 1513 })
                    Assert.IsTrue(PlateauRetreadCampTests.Offers(h, captain, next));
        }

        [TestMethod]
        public void BothRepairYardPassagesStayOnTheSquadCopy() =>
            CheckPassages(2190, (1001, 1002), (1003, 1004), (1004, 1003), (1002, 1001));

        internal static void CheckPassages(uint map, params (uint From, uint To)[] links)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Enter(h, map);
            foreach (var row in h.World.TeleporterEntries.AsNoTracking().Where(r => r.MapContextId == map && r.Type == 1))
            {
                Assert.AreEqual(29648U, row.ClassId);
                var pad = new DynamicObject
                {
                    Position = new Vector3((float)row.PosX, (float)row.PosY, (float)row.PosZ),
                    Rotation = row.Rotation, MapContextId = row.MapContextId, RuntimeMapChannel = copy,
                    EntityClassId = (EntityClasses)row.ClassId, Comment = row.Description,
                    ObjectData = new WaypointInfo(row.Id, false, WaypointType.LocalTeleporter),
                    DynamicObjectType = DynamicObjectType.LocalTeleporter
                };
                copy.Teleporters.TryAdd(row.Id, pad);
                h.Objects.Teleporters.TryAdd(row.Id, pad);
            }
            h.Objects.InitLocalTeleporters();
            h.Objects.DynamicObjectWorker(copy, 0);
            foreach (var (from, to) in links)
            {
                var pad = copy.Teleporters[from];
                var destination = copy.Teleporters[to];
                h.MoveTo(pad.Position + Vector3.UnitX * 4);
                h.Objects.DynamicObjectProximityWorker(copy, pad, 0);
                h.MoveTo(pad.Position);
                h.Drain();
                h.Objects.DynamicObjectProximityWorker(copy, pad, 0);
                Assert.IsNotNull(h.Client.PendingTransfer, $"pad {from}");
                System.Threading.Thread.Sleep(DynamicObjectManager.PassageHoldMs + 50);
                h.Objects.PassagesWorker(copy);
                h.Objects.TeleportAcknowledge(h.Client);
                Assert.IsNull(h.Client.PendingTransfer);
                Assert.AreSame(copy, h.Client.Player.MapChannel);
                Assert.IsLessThan(3f, Vector3.Distance(destination.Position, h.Client.Player.Position), $"arrival on {to}");
                h.Objects.DynamicObjectProximityWorker(copy, destination, 0);
                Assert.IsNull(h.Client.PendingTransfer, "no immediate return");
            }
        }
    }
}
