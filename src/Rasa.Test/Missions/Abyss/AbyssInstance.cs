using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.MapChannel.Client;
using Rasa.Packets.MapChannel.Server;
using Rasa.Packets.Mission.Server;
using Rasa.Structures;
using Rasa.Structures.World;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    internal static class AbyssInstance
    {
        internal static MapChannel Enter(WildernessRuntimeTestHarness h, uint id)
        {
            if (!h.Maps.MapChannelArray.ContainsKey(2028))
                PlateauInstanceMaps.LoadMap(h, 2028);
            if (!h.Maps.MapChannelArray.ContainsKey(id))
                PlateauInstanceMaps.LoadMap(h, id);
            var copy = PlateauInstanceMaps.ThroughTheDoor(h, id);
            Assert.IsTrue(copy.IsSquadInstance);
            h.Manager.Scenes.Resume(h.Client);
            h.Drain();
            return copy;
        }

        internal static MapChannel Leave(WildernessRuntimeTestHarness h, uint id)
        {
            var door = h.World.MapLinkEntries.AsNoTracking().Single(row => row.MapContextId == id && row.DestMapContextId == 2028);
            Assert.IsTrue(h.Maps.EnterMap(h.Client, 2028, new((float)door.DestPosX, (float)door.DestPosY, (float)door.DestPosZ), (float)door.DestRotation));
            h.Maps.MapLoaded(h.Client);
            Assert.AreEqual(2028U, h.Client.Player.MapContextId);
            h.Drain();
            return h.Client.Player.MapChannel;
        }

        internal static void Step(WildernessRuntimeTestHarness h, Vector3 at, Vector3 from, params Vector3[] via)
        {
            // An arrival or a teleport inside the volume does not fire AreaEntered. Approach it
            // along the surveyed last leg using movement endpoints less than a metre apart.
            h.MoveTo(from);
            var entered = false;
            foreach (var end in via.Append(at))
            {
                var start = from;
                var steps = (int)Math.Ceiling(Vector3.Distance(start, end) / 0.9f);
                for (var n = 1; n <= steps; n++)
                {
                    var current = Vector3.Lerp(start, end, (float)n / steps);
                    h.MoveTo(current);
                    entered |= h.Client.MissionAreaService.RecordAcceptedMovement(h.Client, from, current);
                    from = current;
                }
            }
            Assert.IsTrue(entered, $"arrival at {at}");
            MarshesEscortsTests.Tick(h, h.Client.Player.MapChannel, 250);
            MarshesEscortsTests.Tick(h, h.Client.Player.MapChannel, 250);
        }

        internal static void Fight(WildernessRuntimeTestHarness h, MapChannel copy, uint id, string role, uint creature)
        {
            var actor = MarshesEscortsTests.SceneCreature(h, copy, id, role);
            Assert.IsNotNull(actor, role);
            Assert.AreEqual((creature, TargetCategory.Hostile), (actor.DbId, actor.TargetCategory), role);
            h.MoveTo(actor.Position + Vector3.UnitZ);
            AshenScavengerTests.KillForGood(h, copy, actor);
            MarshesEscortsTests.Tick(h, copy, 250);
            MarshesEscortsTests.Tick(h, copy, 250);
        }

        internal static void UseTerminal(WildernessRuntimeTestHarness h, MapChannel map, uint mission, string role,
            uint objective, uint flag = 1)
        {
            var terminal = MarshesPreoDasTests.SceneObject(h, map, mission, role);
            h.MoveTo(terminal.Position + Vector3.UnitZ);
            h.Drain();
            var npc = new NpcManager(h, h.Manager);
            npc.RequestNpcConverse(h.Client, new RequestNPCConversePacket
            {
                EntityId = terminal.EntityId, ActionId = ActionId.Converse, ActionArgId = 1
            });
            var talk = h.Drain().OfType<ConversePacket>().LastOrDefault();
            Assert.IsNotNull(talk, role);
            Assert.IsTrue(talk.ConvoDataDict.TryGetValue(ConversationType.ObjectiveComplete, out var topics), role);
            Assert.AreEqual(((int)mission, (int)objective, (int)flag),
                ((List<CompleteableObjectives>)topics).Select(t => (t.MissionId, t.ObjectiveId, t.PlayerFlagId)).Single());
            npc.CompleteNPCObjective(h.Client, new CompleteNPCObjectivePacket
            {
                EntityId = terminal.EntityId, MissionId = mission, ObjectiveId = objective, PlayerFlagId = flag
            });
            Assert.AreEqual(1, h.Drain().OfType<ObjectiveCompletedPacket>().Count(p => p.MissionId == mission && p.ObjectiveId == objective));
        }

        internal static void TakeCall(WildernessRuntimeTestHarness h, uint id)
        {
            h.Manager.OfferArrivalMissions(h.Client);
            Assert.AreEqual(1, h.Drain().OfType<DispenseRadioMissionPacket>().Count(p => p.MissionId == id));
            Assert.IsTrue(h.Manager.TryAcceptRadioMission(h.Client, id));
            Assert.AreEqual(1, h.Drain().OfType<MissionGainedPacket>().Count(p => p.MissionId == id));
            h.Manager.Scenes.Resume(h.Client);
        }

        internal static void RadioReward(WildernessRuntimeTestHarness h, uint mission, uint xp, uint credits)
        {
            WildernessAliaBranchesTests.FillCategory(h, 3869, 50);
            h.FillInbox();
            var full = h.Context.ReadRewardTotals();
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, mission, 0, null));
            Assert.AreEqual(full, h.Context.ReadRewardTotals());
            WildernessAliaBranchesTests.FreeOneSlot(h, 3869);
            var before = h.Context.ReadRewardTotals();
            h.Context.BeforeSave = _ => throw new DbUpdateException("Injected radio reward failure");
            try
            {
                Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, mission, 0, null));
            }
            finally
            {
                h.Context.BeforeSave = null;
            }
            Assert.AreEqual(before, h.Context.ReadRewardTotals());
            h.Drain();
            Assert.IsTrue(h.Manager.TryCompleteRadioMission(h.Client, mission, 0, null));
            Assert.AreEqual(1, h.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == mission));
            var paid = h.Context.ReadRewardTotals();
            Assert.AreEqual((before.Experience + xp, before.Credits + credits), (paid.Experience, paid.Credits));
            Assert.IsFalse(h.Manager.TryCompleteRadioMission(h.Client, mission, 0, null));
        }
    }
}
