using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Managers;
using Rasa.Structures.World;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using Tints = Services.Preloader.Missions.Abyss.AbyssCreatureTintsV1;

    [TestClass, DoNotParallelize]
    public class AbyssCreatureTintsTests
    {
        private const uint Red = 4278192238, White = uint.MaxValue;
        private const string Before = "20271223000700_Abyss_omega_labs";
        private const string After = "20271223000800_Abyss_creature_tints";

        private static Dictionary<uint, (uint? Hue, uint? Hue2)> Read(DbContext db) =>
            db.Set<CreatureTintEntry>().AsNoTracking().ToDictionary(row => row.Id, row => (row.Hue, row.Hue2));

        [TestMethod]
        public void BothChannelsMatchThePlanOnTheActualSpawnedModels()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var expected = Tints.Rows.ToDictionary(row => row.Id);
            var original = new uint[] { 520001, 531001, 531002, 531003, 531004, 531005, 531006, 531007, 540031, 540032, 540033, 551012, 592013 };
            CollectionAssert.AreEquivalent(original, expected.Keys.Where(id => id < 810000).ToArray());
            CollectionAssert.AreEquivalent(new uint[] { 531001, 531002, 531003, 810057, 810058 },
                Tints.Rows.Where(row => row.Hue == Red).Select(row => row.Id).ToArray());
            CollectionAssert.AreEquivalent(new uint[] { 531005, 810044, 810045, 810046 },
                Tints.Rows.Where(row => row.Hue == White).Select(row => row.Id).ToArray());
            CollectionAssert.AreEquivalent(new uint[] { 810002, 810004, 810036, 810047, 810053, 810054, 810055, 810056 },
                Tints.Unconfirmed.Keys.ToArray());
            Assert.AreEqual(31, Tints.Rows.Count(row => row.Hue == null));
            Assert.HasCount(40, expected);

            var rows = Read(h.World);
            var actors = h.World.CreatureEntries.AsNoTracking().Where(c => c.Id >= 810000 && c.Id < 811000 || original.Contains(c.Id))
                .ToDictionary(c => c.Id);
            CollectionAssert.AreEquivalent(expected.Keys.Concat(Tints.Unconfirmed.Keys).ToArray(),
                actors.Values.Where(c => c.Faction != 1).Select(c => c.Id).ToArray());
            foreach (var (id, tint) in expected)
            {
                Assert.IsFalse(string.IsNullOrWhiteSpace(tint.Evidence), tint.Name);
                Assert.AreEqual(tint.ClassId, actors[id].ClassId, tint.Name);
                Assert.AreEqual(tint.Level, actors[id].Level, tint.Name);
                Assert.AreEqual((tint.Hue, tint.Hue), rows[id], tint.Name);
                var spawn = CreatureManager.Instance.CreateCreature(id, null);
                Assert.AreEqual(tint.Hue, spawn.Hue?.Hue, tint.Name);
                Assert.AreEqual(tint.Hue, spawn.Hue2?.Hue, tint.Name);
            }
            foreach (var (id, name) in Tints.Unconfirmed)
            {
                Assert.IsFalse(rows.ContainsKey(id), name);
                Assert.IsNull(CreatureManager.Instance.LoadedCreatures[id].RowTint, name);
            }
        }

        [TestMethod]
        public void ReturningToOmegaLabsPreservesEarlierMapsAndBothKindsOfLocalRecolour()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var world = h.World;
            var migrator = world.GetService<IMigrator>();
            // Inspect the historical rows without starting the current mission loader
            // against a revision that predates the Omega launch confirmation.
            migrator.Migrate(After);
            var before = Read(world);
            var ours = Tints.Rows.Select(row => row.Id).ToHashSet();
            // The Crucible's 531021 shares an id range, and Ashen already owns 531008.
            Assert.IsTrue(before.ContainsKey(531021) && before.ContainsKey(531008));
            world.Database.ExecuteSqlRaw("UPDATE creature_tint SET hue2 = 4278255360 WHERE id IN (531002, 810071);");
            migrator.Migrate(Before);
            var down = Read(world);
            Assert.AreEqual(before.Count - ours.Count + 2, down.Count);
            foreach (var (id, pair) in before.Where(row => !ours.Contains(row.Key)))
                Assert.AreEqual(pair, down[id], $"{id}");
            Assert.AreEqual(((uint?)Red, (uint?)4278255360), down[531002]);
            Assert.AreEqual(((uint?)null, (uint?)4278255360), down[810071]);

            migrator.Migrate(After);
            var again = Read(world);
            Assert.AreEqual(before.Count, again.Count);
            foreach (var (id, pair) in before)
                Assert.AreEqual(down.GetValueOrDefault(id, pair), again[id], $"{id}");

            migrator.Migrate();
            Assert.IsFalse(h.Manager.LoadMissions().BlocksReadiness);
        }
    }
}
