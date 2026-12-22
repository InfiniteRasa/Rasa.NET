using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Services.Preloader;

namespace Rasa.Test.Database
{
    // The Treeback Camp's and Tahrendra Base's Hunters' shields (More_hunter_shields).
    [TestClass]
    public class MoreHunterShieldsTests
    {
        private const string Migration = "20271207000000_More_hunter_shields";
        private const string Previous = "20271206000000_Edmund_range_medics";

        [TestMethod]
        public void UpGivesTheHuntersTheirShieldsAndDownTakesThemOff()
        {
            using var database = new OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();

            migrator.Migrate(Previous);
            foreach (var hunter in MoreHunterShields.Hunters)
                Assert.AreEqual(0, Slot(database, hunter).Length, $"hunter {hunter}: put in without it");

            migrator.Migrate(Migration);
            foreach (var hunter in MoreHunterShields.Hunters)
                CollectionAssert.AreEqual(new long[] { HunterShields.Shield }, Slot(database, hunter), $"hunter {hunter}");

            foreach (var sql in MoreHunterShields.Up())
                database.Context.Database.ExecuteSqlRaw(sql);
            foreach (var hunter in MoreHunterShields.Hunters)
                CollectionAssert.AreEqual(new long[] { HunterShields.Shield }, Slot(database, hunter), $"hunter {hunter}: one shield, not two");

            migrator.Migrate(Previous);
            foreach (var hunter in MoreHunterShields.Hunters)
                Assert.AreEqual(0, Slot(database, hunter).Length, $"hunter {hunter}");
        }

        [TestMethod]
        public void AWeaponThereByHandIsLeftAloneBothWays()
        {
            using var database = new OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            var hunter = MoreHunterShields.Hunters[0];

            migrator.Migrate(Previous);
            database.Context.Database.ExecuteSqlRaw($"INSERT INTO creature_appearance (id, slot_id, Class_id, color) VALUES ({hunter}, 13, 3782, 7)");

            migrator.Migrate(Migration);
            CollectionAssert.AreEqual(new long[] { 3782 }, Slot(database, hunter));
            CollectionAssert.AreEqual(new long[] { HunterShields.Shield }, Slot(database, MoreHunterShields.Hunters[1]), "the other is given it");

            migrator.Migrate(Previous);
            CollectionAssert.AreEqual(new long[] { 3782 }, Slot(database, hunter));
        }

        [TestMethod]
        public void OnMySqlItIsTheSameStatements()
        {
            using var context = PersistenceIntegrationTests.CreateContext(typeof(Rasa.Context.World.MySqlWorldContext), "unused");
            var migrator = context.GetService<IMigrator>();
            var up = migrator.GenerateScript(Previous, Migration);
            var down = migrator.GenerateScript(Migration, Previous);

            foreach (var sql in MoreHunterShields.Up())
                StringAssert.Contains(up, sql);
            StringAssert.Contains(up, $"'{Migration}'");
            foreach (var sql in MoreHunterShields.Down())
                StringAssert.Contains(down, sql);
        }

        private static long[] Slot(OrdinaryLootTestDatabase database, uint id) =>
            Query(database, $"SELECT Class_id AS Value FROM creature_appearance WHERE id = {id} AND slot_id = 13");

        private static long[] Query(OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.SqlQueryRaw<long>(sql).ToArray();
    }
}
