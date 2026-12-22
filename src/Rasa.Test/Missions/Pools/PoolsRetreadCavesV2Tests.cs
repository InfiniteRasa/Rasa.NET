using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Missions.Scenes;
using Rasa.Navigation;
using Rasa.Services.Preloader.Missions.Pools;
using Rasa.Test.Database;
using Rasa.Test.World;

namespace Rasa.Test.Missions.Pools
{
    using V1 = PoolsRetreadCavesNpcsV1;
    using V2 = PoolsRetreadCavesV2;

    /// <summary>The Retread Caves' second pass in the database (Retread_caves_v2, PoolsRetreadCavesV2), and on the caves' navmesh.</summary>
    [TestClass]
    [DoNotParallelize]
    public class PoolsRetreadCavesV2Tests
    {
        private const string Migration = "20271210000000_Retread_caves_v2";

        private static readonly string[] Tables =
        {
            "creature", "creature_stat", "creature_action", "creature_appearance", "npc_greeting", "npc_package", "vendor", "vendor_item",
            "spawnpool", "world_usable", "world_container", "world_container_item", "kraftwerks", "mission_indicator", "mission_scene_binding"
        };

        private static readonly uint[] Moved = { PoolsMoxOnBothOurHousesV1.MissionId, PoolsDeadlyMoxinsV1.MissionId, PoolsMadBomberV1.MissionId };

        [TestMethod]
        public void TheMigrationMovesAndAddsEverythingOnceAndDownPutsItBack()
        {
            using var database = new OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            var all = database.Context.Database.GetMigrations().ToList();
            var previous = all[all.IndexOf(Migration) - 1];
            migrator.Migrate(previous);
            var before = Snapshot(database);
            var others = Others(database);
            foreach (var (mission, from, _) in V2.ScenePositions)
                StringAssert.Contains(Bindings(database, mission), V2.Json(from), $"{mission}: the position as it is stored");
            Assert.AreEqual(0L, Count(database, "SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 760400 AND 760459"), "the creature ids free");
            Assert.AreEqual(0L, Count(database, "SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 760400 AND 760459"), "the pool ids free");
            Assert.AreEqual(0L, Count(database, "SELECT COUNT(*) AS Value FROM world_usable WHERE id BETWEEN 760400 AND 760459"));
            Assert.AreEqual(0L, Count(database, "SELECT COUNT(*) AS Value FROM world_container WHERE id BETWEEN 760400 AND 760459"));
            Assert.AreEqual(0L, Count(database, $"SELECT COUNT(*) AS Value FROM kraftwerks WHERE id = {V2.CraftingStation}"));
            Assert.AreEqual(0L, Count(database, $"SELECT COUNT(*) AS Value FROM creature_action WHERE id = {V2.RetreadPistol}"));

            migrator.Migrate(Migration);

            // The swap.
            foreach (var (id, _, to) in V2.MoxPools)
                Assert.AreEqual(1L, Count(database, $"SELECT COUNT(*) AS Value FROM spawnpool WHERE id = {id} AND {At(to)}"), $"Mox pool {id} in the Grotto");
            foreach (var mission in Moved)
            {
                var bindings = Bindings(database, mission);
                foreach (var (_, from, to) in V2.ScenePositions.Where(position => position.MissionId == mission))
                {
                    StringAssert.Contains(bindings, V2.Json(to), $"{mission}: moved");
                    Assert.IsFalse(bindings.Contains(V2.Json(from)), $"{mission}: nothing left at {V2.Json(from)}");
                }
            }
            CollectionAssert.AreEqual(others, Others(database), "no other mission's scene changes");
            foreach (var (mission, objective, indicator, _, to) in V2.Indicators)
                Assert.AreEqual(1L, Count(database, $"SELECT COUNT(*) AS Value FROM mission_indicator WHERE mission_id = {mission} AND objective_id = {objective} " +
                    $"AND indicator_id = {indicator} AND {At(to)}"), $"{mission}.{objective} indicator {indicator}");

            // The camp.
            foreach (var p in V2.People)
            {
                Assert.AreEqual((long)p.NameId, Count(database, $"SELECT name_id AS Value FROM creature WHERE id = {p.Id} AND class_id = {p.ClassId} AND faction = 1 " +
                    $"AND level = {V2.RetreadLevel} AND action1 = {(p.Fights ? V2.RetreadPistol : 0)} AND max_hp = {(p.Fights ? V2.RetreadHitPoints : 1000)}"), p.Comment);
                Assert.AreEqual(Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {p.Look} AND slot_id <> 13") + (p.Fights ? 1 : 0),
                    Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {p.Id}"), $"{p.Comment}: dressed");
                Assert.AreEqual(p.Fights ? 1L : 0L, Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {p.Id} AND slot_id = 13 AND Class_id = {V2.Pistol}"));
                Assert.AreEqual((long)p.Id, Count(database, $"SELECT creature_1_Id AS Value FROM spawnpool WHERE id = {p.Id} AND map_context_id = {V2.Map} AND {At(p.At)}"), p.Comment);
                Assert.AreEqual((long)p.Greeting, Count(database, $"SELECT COALESCE(MAX(greeting_id), 0) AS Value FROM npc_greeting WHERE id = {p.Id}"), p.Comment);
                Assert.AreEqual((long)p.Package, Count(database, $"SELECT COALESCE(MAX(package_id), 0) AS Value FROM vendor WHERE id = {p.Id}"), p.Comment);
                if (p.Package != 0)
                    Assert.AreEqual(Count(database, $"SELECT COUNT(*) AS Value FROM vendor_item WHERE id = {p.GoodsFrom}"),
                        Count(database, $"SELECT COUNT(*) AS Value FROM vendor_item WHERE id = {p.Id}"), $"{p.Comment}'s stock");
            }
            Assert.AreEqual(34L, Count(database, $"SELECT COUNT(*) AS Value FROM vendor_item WHERE id = {V2.Doris}"), "the weapons");
            foreach (var contact in V2.Contacts)
            {
                Assert.AreEqual((long)V2.RetreadPistol, Count(database, $"SELECT action1 AS Value FROM creature WHERE id = {contact} AND max_hp = {V2.RetreadHitPoints} AND run_speed = 9"));
                Assert.AreEqual((long)V2.RetreadHitPoints, Count(database, $"SELECT health AS Value FROM creature_stat WHERE id = {contact}"));
                Assert.AreEqual(1L, Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {contact} AND slot_id = 13 AND Class_id = {V2.Pistol}"));
            }
            Assert.AreEqual((long)V2.DoniusGreeting, Count(database, $"SELECT greeting_id AS Value FROM npc_greeting WHERE id = {V1.Donius}"));
            Assert.AreEqual((long)V2.NpcMaleClass, Count(database, $"SELECT class_id AS Value FROM creature WHERE id = {V1.MadBomber}"));
            Assert.AreEqual(8L, Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {V1.MadBomber}"), "the light soldier's armour and his pistol");
            Assert.AreEqual((long)V2.BomberGreeting, Count(database, $"SELECT greeting_id AS Value FROM npc_greeting WHERE id = {V1.MadBomber}"));
            Assert.AreEqual((long)V2.CraftingClass, Count(database, $"SELECT class_id AS Value FROM kraftwerks WHERE id = {V2.CraftingStation} AND map_context_id = {V2.Map}"));
            Assert.AreEqual((long)V2.CrateClass, Count(database, $"SELECT class_id AS Value FROM world_container WHERE id = {V2.Crate} AND map_context_id = {V2.Map} AND loot_profile_key IS NULL"));
            foreach (var (template, quantity) in V2.CrateItems)
                Assert.AreEqual((long)quantity, Count(database, $"SELECT quantity AS Value FROM world_container_item WHERE container_id = {V2.Crate} AND item_template_id = {template}"));

            // The Lair and the mines.
            foreach (var (id, name) in new[] { (V2.ThoriumMiasma, V2.ThoriumName), (V2.ActiniumMiasma, V2.ActiniumName) })
            {
                Assert.AreEqual((long)name, Count(database, $"SELECT name_id AS Value FROM creature WHERE id = {id} AND class_id = {V1.MiasmaClass} AND faction = 0 AND level = {V2.LairMiasmaLevel}"));
                Assert.AreEqual((long)V2.LairMiasmaHitPoints, Count(database, $"SELECT health AS Value FROM creature_stat WHERE id = {id}"));
            }
            foreach (var (id, creature, at) in V2.LairPools)
                Assert.AreEqual((long)creature, Count(database, $"SELECT creature_1_Id AS Value FROM spawnpool WHERE id = {id} AND map_context_id = {V2.Map} AND creature_1_max_count = 3 AND {At(at)}"));
            foreach (var (id, at) in V2.Mines)
                Assert.AreEqual((long)V2.MineClass, Count(database, $"SELECT class_id AS Value FROM world_usable WHERE id = {id} AND map_context_id = {V2.Map} AND usable = 0 " +
                    $"AND reset_seconds = {V2.MineResetSeconds} AND damage_min = {V2.MineDamageMin} AND damage_max = {V2.MineDamageMax} AND action_arg = {V2.MineAction} AND {At(at)}"));

            var once = Snapshot(database);
            foreach (var sql in V2.Up())
                Exec(database, sql);
            CollectionAssert.AreEqual(once, Snapshot(database), "twice is once");

            migrator.Migrate(previous);
            var after = Snapshot(database);
            Assert.AreEqual("", string.Join("\n", before.Except(after).Select(row => "- " + row).Concat(after.Except(before).Select(row => "+ " + row))),
                "Down puts back what it changed");
            CollectionAssert.AreEqual(before, after, "Down puts back what it changed");
        }

        /// <summary>A row someone has moved or changed since is left as it is, both ways.</summary>
        [TestMethod]
        public void ARowChangedSinceIsLeftAlone()
        {
            using var database = new OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            var all = database.Context.Database.GetMigrations().ToList();
            var previous = all[all.IndexOf(Migration) - 1];
            migrator.Migrate(previous);
            var (moved, _, _) = V2.MoxPools[0];
            Exec(database, $"UPDATE spawnpool SET pos_x = 1, pos_y = 2, pos_z = 3 WHERE id = {moved};");
            Exec(database, $"UPDATE creature SET class_id = 29765 WHERE id = {V1.MadBomber};");

            migrator.Migrate(Migration);
            Assert.AreEqual(1L, Count(database, $"SELECT COUNT(*) AS Value FROM spawnpool WHERE id = {moved} AND pos_x = 1 AND pos_y = 2 AND pos_z = 3"));
            Assert.AreEqual(29765L, Count(database, $"SELECT class_id AS Value FROM creature WHERE id = {V1.MadBomber}"));
            Assert.AreEqual(1L, Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {V1.MadBomber}"), "not dressed on another's body");

            migrator.Migrate(previous);
            Assert.AreEqual(1L, Count(database, $"SELECT COUNT(*) AS Value FROM spawnpool WHERE id = {moved} AND pos_x = 1 AND pos_y = 2 AND pos_z = 3"));
            Assert.AreEqual(29765L, Count(database, $"SELECT class_id AS Value FROM creature WHERE id = {V1.MadBomber}"));
        }

        [TestMethod]
        public void OnMySqlTheChangesGoInAndComeOut()
        {
            using var context = PersistenceIntegrationTests.CreateContext(typeof(Rasa.Context.World.MySqlWorldContext), "unused");
            var migrator = context.GetService<IMigrator>();
            var all = context.Database.GetMigrations().ToList();
            var previous = all[all.IndexOf(Migration) - 1];
            var up = migrator.GenerateScript(previous, Migration);
            var down = migrator.GenerateScript(Migration, previous);

            foreach (var sql in V2.Up())
                StringAssert.Contains(up, sql);
            StringAssert.Contains(up, $"'{Migration}'");
            foreach (var sql in V2.Down())
                StringAssert.Contains(down, sql);
        }

        /// <summary>Everything stands on the caves' walkable ground at its floor's height; the mines and the Lair on the way to what they guard.</summary>
        [TestMethod]
        public void EverythingStandsOnTheCavesNavmesh()
        {
            var caves = TestNavMeshes.Query(NavMeshFile.PathFor(Path.Combine(RepositoryRoot(), "navmesh"), "adv_foreas_valverde_pools_retread_caves"));

            var spots = new List<(string Who, ScenePosition At)>();
            spots.AddRange(V2.MoxPools.Select(pool => ($"Mox pool {pool.Id}", pool.To)));
            spots.Add(("the burner", V2.BurnerAt));
            spots.Add(("the Alpha", V2.AlphaAt));
            spots.AddRange(V2.Spots.Select((at, i) => ($"flare spot {i + 1}", at)));
            spots.AddRange(V2.MoxAt.Select((at, i) => ($"last Mox {i + 1}", at)));
            spots.Add(("the Mad Bomber", V2.BomberAt));
            spots.AddRange(V2.People.Select(p => (p.Comment, p.At)));
            spots.Add(("the crafting station", V2.CraftingAt));
            spots.Add(("the crate", V2.CrateAt));
            spots.AddRange(V2.LairPools.Select(pool => ($"Lair pool {pool.Id}", pool.At)));
            spots.AddRange(V2.Mines.Select(mine => ($"mine {mine.Id}", mine.At)));

            foreach (var (who, spot) in spots)
            {
                var at = new Vector3(spot.X, spot.Y, spot.Z);
                var ground = caves.Nearest(at + new Vector3(0, 0.2f, 0));

                Assert.IsTrue(ground.HasValue, $"{who} off the navmesh");
                Assert.IsTrue(new Vector2(ground.Value.X - at.X, ground.Value.Z - at.Z).Length() < 0.6f, $"{who} at {at}, nearest walkable {ground}");
                Assert.AreEqual(ground.Value.Y, at.Y, 0.5f, $"{who}: its floor");
            }

            var bomber = new Vector3(V2.BomberAt.X, V2.BomberAt.Y, V2.BomberAt.Z);
            foreach (var (id, at) in V2.Mines)
            {
                var path = caves.FindPath(new Vector3(at.X, at.Y, at.Z), bomber, out var complete);
                Assert.IsTrue(complete && path.Count > 0, $"mine {id} to the Mad Bomber");
            }
            var crafting = new Vector3(V2.CraftingAt.X, V2.CraftingAt.Y, V2.CraftingAt.Z);
            var miles = new Vector3((float)V1.MilesAt.X, (float)V1.MilesAt.Y, (float)V1.MilesAt.Z);
            Assert.IsTrue(caves.FindPath(crafting, miles, out var reached).Count > 0 && reached, "the station on Miles's floor");
            Assert.IsTrue(Vector3.Distance(crafting, miles) < 15, "by the fire pit");
        }

        private static string At(ScenePosition at) =>
            $"ABS(pos_x - {at.X.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}) < 0.01 " +
            $"AND ABS(pos_y - {at.Y.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}) < 0.01 " +
            $"AND ABS(pos_z - {at.Z.ToString("R", System.Globalization.CultureInfo.InvariantCulture)}) < 0.01";

        private static string Bindings(OrdinaryLootTestDatabase database, uint mission) =>
            database.Context.Database.SqlQueryRaw<string>(
                    $"SELECT bindings AS Value FROM mission_scene_binding WHERE mission_id = {mission} AND content_revision = '{V2.Revision}'")
                .AsEnumerable().Single();

        private static string[] Others(OrdinaryLootTestDatabase database) =>
            database.Context.Database.SqlQueryRaw<string>(
                    $"SELECT bindings AS Value FROM mission_scene_binding WHERE mission_id NOT IN ({string.Join(", ", Moved)}) ORDER BY mission_id, content_revision")
                .AsEnumerable().ToArray();

        private static long Count(OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.SqlQueryRaw<long>(sql).AsEnumerable().Single();

        private static void Exec(OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.ExecuteSqlRaw(sql.Replace("{", "{{").Replace("}", "}}"));

        private static List<string> Snapshot(OrdinaryLootTestDatabase database)
        {
            var rows = new List<string>();
            foreach (var table in Tables)
            {
                using var command = database.Context.Database.GetDbConnection().CreateCommand();
                command.CommandText = $"SELECT * FROM {table}";
                database.Context.Database.OpenConnection();
                using var reader = command.ExecuteReader();
                while (reader.Read())
                    rows.Add(table + ":" + string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? "" : Convert.ToString(reader.GetValue(i), System.Globalization.CultureInfo.InvariantCulture))));
            }
            rows.Sort(StringComparer.Ordinal);
            return rows;
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "navmesh")))
                directory = directory.Parent;
            return directory?.FullName ?? AppContext.BaseDirectory;
        }
    }
}
