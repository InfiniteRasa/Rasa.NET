using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.World
{
    using Rasa.Navigation;
    using Rasa.Services.Preloader;
    using Rasa.Test.Database;

    using M = Rasa.Services.Preloader.EdmundRangeMedics;

    /// <summary>
    /// Edmund Range's medics (Edmund_range_medics, EdmundRangeMedics): the range's own names on the
    /// four, Whiskey's and Echo's linked to their points with a control point's pool and a
    /// fighter's health, and Medical Supplier Oshiro in the staging area as the Blue base medic
    /// is; Up again changing nothing, and Down putting it all back.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class EdmundRangeMedicsTests
    {
        private const string Migration = "20271206000000_Edmund_range_medics", Previous = "20271205000000_Edmund_range_defenses";

        [TestMethod]
        public void UpNamesAndLinksTheMedicsAndPutsOshiroInAndDownPutsItBack()
        {
            using var database = new OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            long Count(string sql) => database.Context.Database.SqlQueryRaw<long>(sql).ToArray().Single();
            string Snapshot() => string.Join("; ", new[]
            {
                "SELECT COUNT(*) AS Value FROM creature WHERE id IN (500314, 500315, 500316, 500317) AND level = 5 AND max_hp = 555",
                "SELECT COUNT(*) AS Value FROM creature WHERE id = 500314 AND name_id = 9743",
                "SELECT COUNT(*) AS Value FROM creature WHERE id = 500315 AND name_id = 9750",
                "SELECT COUNT(*) AS Value FROM creature WHERE id = 500316 AND name_id = 9751",
                "SELECT COUNT(*) AS Value FROM creature WHERE id = 500317 AND name_id = 9794",
                "SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (500315, 500317) AND mode = 0 AND respown_time = 20",
                "SELECT COUNT(*) AS Value FROM control_point_link WHERE kind = 7 AND control_point_id BETWEEN 101 AND 103",
                "SELECT COUNT(*) AS Value FROM creature WHERE id = 595011",
                "SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 595011"
            }.Select(sql => Count(sql).ToString()));

            migrator.Migrate(Previous);
            var before = Snapshot();
            Assert.AreEqual("4; 1; 1; 1; 1; 2; 0; 0; 0", before, "as the service NPCs were given");
            var appearance = Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 500314");
            var stock = Count("SELECT COUNT(*) AS Value FROM vendor_item WHERE id = 500314");
            Assert.IsGreaterThan(0L, appearance);
            Assert.IsGreaterThan(0L, stock);

            migrator.Migrate(Migration);
            void After()
            {
                foreach (var r in M.Names)
                    Assert.AreEqual(1L, Count($"SELECT COUNT(*) AS Value FROM creature WHERE id = {r.Creature} AND name_id = {r.To}"), r.Name);
                Assert.AreEqual(2L, Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (500315, 500317) AND level = 48 AND max_hp = 50454"));
                Assert.AreEqual(2L, Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (500314, 500316) AND level = 5 AND max_hp = 555"), "the bases' are nobody's to fight");
                Assert.AreEqual(2L, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id IN (500315, 500317) AND mode = 1 AND respown_time = 3000"));
                Assert.AreEqual(1L, Count("SELECT COUNT(*) AS Value FROM control_point_link WHERE kind = 7 AND control_point_id = 101 AND object_id = 500317"), "Whiskey's");
                Assert.AreEqual(1L, Count("SELECT COUNT(*) AS Value FROM control_point_link WHERE kind = 7 AND control_point_id = 103 AND object_id = 500315"), "Echo's");
                Assert.AreEqual(0L, Count("SELECT COUNT(*) AS Value FROM control_point_link WHERE kind = 7 AND control_point_id = 102"), "Charlie has no hospital");

                Assert.AreEqual(1L, Count("SELECT COUNT(*) AS Value FROM creature o JOIN creature b ON b.id = 500314 WHERE o.id = 595011 " +
                    "AND o.name_id = 10717 AND o.class_id = b.class_id AND o.faction = b.faction AND o.level = b.level AND o.max_hp = b.max_hp"));
                Assert.AreEqual(appearance, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 595011"));
                Assert.AreEqual(stock, Count("SELECT COUNT(*) AS Value FROM vendor_item WHERE id = 595011"));
                Assert.AreEqual(1L, Count("SELECT COUNT(*) AS Value FROM vendor o JOIN vendor b ON b.id = 500314 WHERE o.id = 595011 AND o.package_id = b.package_id"));
                Assert.AreEqual(1L, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 595011 AND creature_1_Id = 595011 AND map_context_id = 2374 AND mode = 0"));
                Assert.AreEqual(0L, Count("SELECT COUNT(*) AS Value FROM control_point_link WHERE object_id = 595011"), "no point's: no hospital");
            }
            After();

            foreach (var sql in M.Up())
                database.Context.Database.ExecuteSqlRaw(sql);
            After();
            Assert.AreEqual(1L, Count("SELECT COUNT(*) AS Value FROM spawnpool WHERE id = 595011"), "Up again");
            Assert.AreEqual(stock, Count("SELECT COUNT(*) AS Value FROM vendor_item WHERE id = 595011"));

            migrator.Migrate(Previous);
            Assert.AreEqual(before, Snapshot(), "Down");
            Assert.AreEqual(0L, Count("SELECT COUNT(*) AS Value FROM vendor_item WHERE id = 595011"));
            Assert.AreEqual(0L, Count("SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = 595011"));
        }

        [TestMethod]
        public void OshiroStandsOnTheStagingFloorByTheWayIn()
        {
            var nav = new NavMeshQuery(NavMeshFile.Read(NavMeshFile.PathFor(NavMeshDirectory(), "adv_wargame_edmundrange2")));
            var at = new Vector3((float)M.OshiroX, (float)M.OshiroY, (float)M.OshiroZ);
            var ground = nav.GroundHeight(at + new Vector3(0, 1, 0));

            Assert.IsNotNull(ground);
            Assert.IsLessThan(0.2f, Math.Abs(ground.Value - at.Y));
            Assert.IsLessThan(400f, at.Y, "the staging area is below 400 m (Battlegrounds.EdmundRange)");
            Assert.AreEqual(true, nav.Reachable(new Vector3(-62.5f, 364.2f, -412f), new Vector3(at.X, ground.Value, at.Z)), "walked to from the way in");
        }

        [TestMethod]
        public void OnMySqlTheRowsGoInAndComeOut()
        {
            using var context = PersistenceIntegrationTests.CreateContext(typeof(Rasa.Context.World.MySqlWorldContext), "unused");
            var migrator = context.GetService<IMigrator>();
            var up = migrator.GenerateScript(Previous, Migration);
            var down = migrator.GenerateScript(Migration, Previous);

            foreach (var sql in M.Up())
                StringAssert.Contains(up, sql);
            foreach (var sql in M.Down())
                StringAssert.Contains(down, sql);
        }

        private static string NavMeshDirectory()
        {
            for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir != null; dir = dir.Parent)
            {
                var navmesh = Path.Combine(dir.FullName, "navmesh");
                if (Directory.Exists(navmesh))
                    return navmesh;
            }

            throw new DirectoryNotFoundException("navmesh");
        }
    }
}
