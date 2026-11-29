using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.World
{
    using Rasa.Services.Preloader;
    using Rasa.Test.Database;

    using G = Rasa.Services.Preloader.EdmundRangeMedicGoods;

    /// <summary>
    /// Edmund Range's medics' health and stock (Edmund_range_medic_goods, EdmundRangeMedicGoods): the
    /// points' two still level 48, five minutes back and their points', with <see cref="G.MedicHealth"/>;
    /// the five selling the range's level of medical goods and the Personal Waypoint items, and not
    /// the low-level seven; Up again changing nothing, and Down putting it back.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class EdmundRangeMedicGoodsTests
    {
        private const string Migration = "20271212000000_Edmund_range_medic_goods", Previous = "20271211000000_Turpis_refinery";

        [TestMethod]
        public void ThePointsMedicsAreHardToKillAndTheRangesMedicsSellItsLevelsMedicalGoods()
        {
            using var database = new OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            long Count(string sql) => database.Context.Database.SqlQueryRaw<long>(sql).ToArray().Single();
            List<uint> Sold(uint medic) => database.Context.Database
                .SqlQueryRaw<long>($"SELECT item_template_id AS Value FROM vendor_item WHERE id = {medic} ORDER BY item_template_id")
                .ToList().Select(t => (uint)t).ToList();
            Dictionary<uint, List<uint>> Stocks() => G.Medics.ToDictionary(m => m, Sold);
            string Medics(uint health) => string.Join("; ", EdmundRangeMedics.PointMedics.Select(p =>
                Count($"SELECT COUNT(*) AS Value FROM creature c JOIN spawnpool s ON s.id = c.id " +
                      $"JOIN control_point_link l ON l.object_id = s.id AND l.kind = 7 AND l.control_point_id = {p.Point} " +
                      $"WHERE c.id = {p.Medic} AND c.level = 48 AND c.max_hp = {health} AND s.mode = 1 AND s.respown_time = 3000").ToString()));

            migrator.Migrate(Previous);
            var before = Stocks();
            Assert.AreEqual("1; 1", Medics(50454), "a turret's health");
            foreach (var medic in G.Medics)
                CollectionAssert.IsSubsetOf(G.WasStock, before[medic], $"{medic}: the seven");

            migrator.Migrate(Migration);
            void After()
            {
                Assert.AreEqual("1; 1", Medics(G.MedicHealth), "still their points', killable and five minutes back");
                Assert.AreEqual(2L, Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (500314, 500316) AND level = 5 AND max_hp = 555"),
                    "the bases' are nobody's to fight");
                foreach (var medic in G.Medics)
                {
                    var expected = G.Stock.Select(s => s.Template).Concat(PersonalWaypointStock.Items.Select(t => (uint)t)).OrderBy(t => t).ToList();
                    CollectionAssert.AreEqual(expected, Sold(medic), $"{medic}: the range's level, and the waypoint items");
                }
            }
            After();

            // What they sell is the game's: each template is there.
            foreach (var (template, what) in G.Stock)
                Assert.AreEqual(1L, Count($"SELECT COUNT(*) AS Value FROM itemtemplate WHERE id = {template}"), what);

            foreach (var sql in G.Up())
                database.Context.Database.ExecuteSqlRaw(sql);
            After();

            migrator.Migrate(Previous);
            Assert.AreEqual("1; 1", Medics(50454), "Down");
            foreach (var medic in G.Medics)
                CollectionAssert.AreEqual(before[medic], Sold(medic), $"{medic}: Down");
        }

        [TestMethod]
        public void OnMySqlTheRowsGoInAndComeOut()
        {
            using var context = PersistenceIntegrationTests.CreateContext(typeof(Rasa.Context.World.MySqlWorldContext), "unused");
            var migrator = context.GetService<IMigrator>();
            var up = migrator.GenerateScript(Previous, Migration);
            var down = migrator.GenerateScript(Migration, Previous);

            foreach (var sql in G.Up())
                StringAssert.Contains(up, sql);
            foreach (var sql in G.Down())
                StringAssert.Contains(down, sql);

            // A DELETE counts its own table through a derived table, as MySQL wants (error 1093).
            foreach (var sql in G.Up().Concat(G.Down()).Where(sql => sql.StartsWith("DELETE")))
                StringAssert.Contains(sql, ") AS sold)");
        }
    }
}
