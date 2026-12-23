using System;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.Mission.Server;
using Rasa.Structures;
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
