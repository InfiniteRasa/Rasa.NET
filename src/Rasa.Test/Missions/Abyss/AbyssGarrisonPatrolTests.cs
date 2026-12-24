using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    [TestClass, DoNotParallelize]
    public class AbyssGarrisonPatrolTests
    {
        [TestMethod]
        public void ThePatrolMovesWithoutReplacingAWorldOwnersCustomPlacement()
        {
            const string before = "20271223000800_Abyss_creature_tints";
            const string after = "20271223000900_Abyss_garrison_patrol";
            using var h = WildernessRuntimeTestHarness.Create();
            var world = h.World;
            var migrator = world.GetService<IMigrator>();
            // Inspect the historical rows without starting the current mission loader
            // against a revision that predates the Omega launch confirmation.
            migrator.Migrate(before);
            void At(double x, double y, double z, double radius)
            {
                var spawn = world.SpawnPoolEntries.AsNoTracking().Single(p => p.Id == 531021);
                Assert.AreEqual(x, spawn.PosX, 0.001);
                Assert.AreEqual(y, spawn.PosY, 0.001);
                Assert.AreEqual(z, spawn.PosZ, 0.001);
                Assert.AreEqual(radius, spawn.Radius, 0.001);
                Assert.AreEqual(2190U, spawn.MapContextId);
                Assert.AreEqual(531001U, spawn.Creature1Id);
                Assert.AreEqual(531002U, spawn.Creature2Id);
            }
            At(-40, 321.66, -535, 5.9);
            migrator.Migrate(after);
            At(-13, 321.61, -511, 2);
            migrator.Migrate(before);
            At(-40, 321.66, -535, 5.9);
            world.Database.ExecuteSqlRaw("UPDATE spawnpool SET pos_x = -41 WHERE id = 531021;");
            migrator.Migrate(after);
            At(-41, 321.66, -535, 5.9);
            world.Database.ExecuteSqlRaw("UPDATE spawnpool SET pos_x = -13, pos_y = 321.61, pos_z = -511, radius = 1.5 WHERE id = 531021;");
            migrator.Migrate(before);
            At(-13, 321.61, -511, 1.5);

            migrator.Migrate();
            Assert.IsFalse(h.Manager.LoadMissions().BlocksReadiness);
        }
    }
}
