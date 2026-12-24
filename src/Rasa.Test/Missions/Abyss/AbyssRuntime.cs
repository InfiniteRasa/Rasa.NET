using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.MapChannel.Client;
using Rasa.Packets.Mission.Server;
using Rasa.Structures;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;

    internal static class AbyssRuntime
    {
        internal static void CheckCompletion(IEnumerable<PythonPacket> packets, uint mission, uint objective)
        {
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet =>
                packet.MissionId == mission && packet.ObjectiveId == objective), $"{mission}.{objective} completed once");
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet =>
                packet.MissionId == mission && packet.IsCompleteable), $"{mission} now ready");
        }

        internal static void TurnIn(WildernessRuntimeTestHarness harness, Creature npc, uint mission, uint xp, uint credits)
        {
            R.CompleteAndCheckReward(harness, npc, mission, 0, xp, credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == mission));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, npc, mission));
        }

        internal static void TryOtherFloor(WildernessRuntimeTestHarness h, MapChannel map, uint mission, string role)
        {
            var device = P.SceneObject(h, map, mission, role);
            var state = device.StateId;
            foreach (var dy in new[] { -3.5f, 3.5f })
            {
                h.MoveTo(device.Position + new Vector3(0, dy, 1));
                h.Drain();
                var before = map.PerformRecovery.Count;
                h.Objects.RequestUseObjectPacket(h.Client, new RequestUseObjectPacket
                {
                    EntityId = device.EntityId, ActionId = ActionId.UseObject, ActionArgId = 1
                });
                var refused = h.Drain().OfType<Rasa.Packets.MapChannel.Server.UserActionFailedPacket>().Single();
                Assert.AreEqual(PlayerMessage.PmTargetOutOfRange, refused.MsgId, $"{mission} {role}, offset {dy}");
                Assert.AreEqual(before, map.PerformRecovery.Count);
                Assert.AreEqual(state, device.StateId);
            }
        }

        internal static List<PythonPacket> Use(WildernessRuntimeTestHarness harness, MapChannel map, uint mission, string role, uint argument = 1)
        {
            var device = P.SceneObject(harness, map, mission, role);
            harness.MoveTo(device.Position + Vector3.UnitZ);
            harness.Drain();
            var before = map.PerformRecovery.Count;
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = device.EntityId, ActionId = ActionId.UseObject, ActionArgId = argument
            });
            if (map.PerformRecovery.Count > before)
            {
                var perform = map.PerformRecovery.Last();
                map.PerformRecovery.Remove(perform);
                ActorActionManager.Instance.PerformRecovery(map, perform);
            }
            var log = harness.Drain().ToList();
            for (var round = 0; round < 2; round++)
            {
                harness.Manager.Scenes.Tick(map);
                harness.Manager.Credit.Deliver(harness.Client);
                log.AddRange(harness.Drain());
            }
            return log;
        }

        /// <summary>A weapon hit of <paramref name="damage"/> on the object (MarshesRetreadCityTests.Shoot), the scene run on.</summary>
        internal static List<PythonPacket> Shoot(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject obj, int damage)
        {
            MarshesPreoDasTests.Steady(harness);
            harness.MoveTo(obj.Position + new Vector3(0, 0, 1));
            harness.Drain();
            var action = new ActionData(harness.Client.Player, ActionId.WeaponAttack, 133, 0) { TargetId = obj.EntityId };
            MissileManager.Instance.MissileLaunch(map, action, damage);
            MissileManager.Instance.DoWork(map, 1000);
            var packets = harness.Drain().ToList();
            harness.UtcNow = harness.UtcNow.AddMilliseconds(250);
            BehaviorManager.Instance.MapChannelThink(map, 250);
            harness.Manager.Scenes.Tick(map);
            packets.AddRange(harness.Drain());
            return packets;
        }
    }
}
