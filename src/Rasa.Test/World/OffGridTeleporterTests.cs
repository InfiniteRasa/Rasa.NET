using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Structures;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.World
{
    // Thunderhead's teleporter row 86 ("Waypoint: Outpost Aurora") has z -14538672, the decimal
    // point lost (MarkedTeleporters leaves it). It is off the cell grid. Put in the world, it threw
    // in CellManager.AddToWorld after it was registered, and on every tick after as a duplicate
    // key: the teleporters after it and the map's dropship pad ship were never put in the world.
    [TestClass]
    [DoNotParallelize]
    public class OffGridTeleporterTests
    {
        private const uint Thunderhead = 1911;
        private const uint OffGridRow = 86;

        [TestMethod]
        public void AnOffGridRowIsLeftOutAndTheMapsObjectsAllGoInTheWorld()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var map = harness.Maps.MapChannelArray.TryGetValue(Thunderhead, out var loaded) ? loaded : PlateauInstanceMaps.LoadMap(harness, Thunderhead);

            var row = harness.World.TeleporterEntries.AsNoTracking().Single(entry => entry.Id == OffGridRow);
            Assert.IsFalse(CellManager.TryGetCellCoordinates(row.Position, out _, out _), "row 86 is off the cell grid");

            // The loader as at start-up, with Thunderhead loaded.
            harness.Objects.Teleporters.Clear();
            foreach (var channel in harness.Maps.MapChannelArray.Values)
            {
                channel.Teleporters.Clear();
                channel.DynamicObjects.RemoveAll(obj => obj.DynamicObjectType == DynamicObjectType.DropshipPad && !obj.IsInWorld);
            }
            harness.Objects.InitTeleporters();

            Assert.IsFalse(map.Teleporters.ContainsKey(OffGridRow), "row 86 is not placed");
            Assert.IsTrue(map.Teleporters.Count > 20, "Thunderhead's other teleporters are");

            // Two worker ticks: the second used to throw the duplicate key.
            harness.Objects.DynamicObjectWorker(map, 1000);
            harness.Objects.DynamicObjectWorker(map, 1000);

            foreach (var teleporter in map.Teleporters.Values)
                Assert.IsTrue(teleporter.IsInWorld, $"teleporter {teleporter.Comment} is in the world");
            foreach (var obj in map.DynamicObjects.Where(obj => obj.DynamicObjectType == DynamicObjectType.DropshipPad))
                Assert.IsTrue(obj.IsInWorld, $"pad ship {obj.Comment} is in the world");
        }
    }
}
