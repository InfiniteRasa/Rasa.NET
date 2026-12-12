using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Navigation;
using Rasa.Packets.MapChannel.Client;
using Rasa.Services.Preloader.Missions.Pools;
using Rasa.Structures;
using Rasa.Structures.World;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions
{
    using R = Rasa.Services.Preloader.TurpisRefineryContent;

    /// <summary>
    /// The Turpis Refinery built out (TurpisRefineryContent, TurpisRefinery): its Bane at 34 to 36 in all three sections,
    /// Commander Splain at the pad, and the holding cells the experimentation control room's panel opens.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class TurpisRefineryTests
    {
        private const string Migration = "20271211000000_Turpis_refinery";
        private const string MapName = "adv_foreas_valverde_marshes_wetlandrefinery";

        [TestInitialize]
        public void Clean() => TurpisRefinery.Reset();

        [TestCleanup]
        public void Restore() => TurpisRefinery.Reset();

        [TestMethod]
        public void EveryPoolStandsOnTheGroundAndNoNpcInAnother()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            database.Context.GetService<IMigrator>().Migrate(Migration);
            var pools = database.Context.SpawnPoolEntries.AsNoTracking().Where(pool => pool.MapContextId == R.Refinery).ToList();
            var ours = R.Pools.Select(p => p.Id).ToHashSet();
            var navMesh = NavMesh();
            var landing = navMesh.Nearest(R.Pad).Value;

            Assert.HasCount(R.Pools.Length, pools.Where(pool => ours.Contains(pool.Id)).ToList());
            foreach (var pool in pools.Where(pool => ours.Contains(pool.Id)))
            {
                var at = new Vector3((float)pool.PosX, (float)pool.PosY, (float)pool.PosZ);
                var ground = navMesh.Nearest(at);
                Assert.IsTrue(ground.HasValue, $"{pool.Id} off the ground");
                Assert.IsLessThan(0.6f, Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(ground.Value.X, ground.Value.Z)), $"{pool.Id} over walkable ground");
                Assert.IsLessThan(1f, Math.Abs(ground.Value.Y - at.Y), $"{pool.Id}: the ground {ground.Value.Y - at.Y} m from it");
                Assert.IsTrue(navMesh.Connected(landing, ground.Value) == true, $"{pool.Id} walked to from the pad");
            }

            var npcs = pools.Where(pool => pool.Creature1Id is >= 500000 and < 520000 or >= 760000 and < 761000 || pool.Creature1Id == R.Splain).ToList();
            var splain = npcs.Single(pool => pool.Id == R.SplainPool);
            foreach (var other in npcs.Where(other => other.Id != splain.Id))
                Assert.IsFalse(Math.Sqrt(Math.Pow(splain.PosX - other.PosX, 2) + Math.Pow(splain.PosZ - other.PosZ, 2)) < 1.5 &&
                    Math.Abs(splain.PosY - other.PosY) < 3, $"Splain in {other.Id}");
            Assert.IsLessThan(12f, Vector3.Distance(R.SplainAt, R.Pad), "Splain at the pad");
        }

        /// <summary>The wiki's "34+", Ten Ton Hammer's "34-36": none of the Marshes' level 33 soldiers or grenadiers left, the technicians kept.</summary>
        [TestMethod]
        public void TheBaneAreLevel34To36InEverySection()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            database.Context.GetService<IMigrator>().Migrate(Migration);
            var creatures = database.Context.Set<CreatureEntry>().AsNoTracking().ToDictionary(c => c.Id);
            var pools = database.Context.SpawnPoolEntries.AsNoTracking().Where(pool => pool.MapContextId == R.Refinery).ToList();

            var slots = pools.SelectMany(Slots).Where(id => id != 0 && creatures[id].Faction == 0).ToList();
            CollectionAssert.DoesNotContain(slots, R.MarshesSoldier);
            CollectionAssert.DoesNotContain(slots, R.MarshesGrenadier);
            foreach (var id in slots.Distinct().Where(id => id != R.MarshesHunter))
                Assert.IsTrue(creatures[id].Level is >= 34 and <= 36, $"{creatures[id].Comment} level {creatures[id].Level}");
            Assert.AreEqual(34U, creatures[R.Soldier].Level);
            Assert.AreEqual(34U, creatures[R.Grenadier].Level);

            // Chemistry 101's samples come off the Marshes' technicians: still in seven of the old pools.
            Assert.IsGreaterThanOrEqualTo(7, pools.Count(pool => R.OldPools.Contains(pool.Id) && Slots(pool).Contains(PoolsChemistry101V1.Technician)));

            // The sections the server had nobody in: each mission's place there has Bane by it.
            var places = new List<(string What, Vector3 At)>
            {
                ("Hard Drive Bravo", At(PoolsHardCoreV1.DrivesAt[1].At)),
                ("Hard Drive Charlie", At(PoolsHardCoreV1.DrivesAt[2].At)),
                ("the Toxicologist", At(PoolsTheBadDoctorV1.ToxicologistAt)),
                ("the east arm's bomb", At(PoolsThingsThatBlowUpV1.BombsAt[4])),
                ("the Far Logos", new Vector3(40f, 111.8f, -224f))
            };
            foreach (var (what, at) in places)
                Assert.IsTrue(pools.Any(pool => Slots(pool).Any(id => id != 0 && creatures[id].Faction == 0) &&
                    Vector3.Distance(new Vector3((float)pool.PosX, (float)pool.PosY, (float)pool.PosZ), at) <= 70f), $"Bane by {what}");
        }

        [TestMethod]
        public void UpChangesOnlyWhatItFoundAndDownPutsItBack()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            var previous = Previous(database);
            migrator.Migrate(previous);
            var before = Pools(database);

            // Its ids are nobody else's: no other migration has put a row in the block.
            foreach (var table in new[] { "creature", "creature_stat", "creature_appearance", "spawnpool" })
                Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM {table} WHERE id BETWEEN 783000 AND 783999"), $"{table}: the block is free");

            // A slot changed by hand is left as it is, both ways.
            Exec(database, $"UPDATE spawnpool SET creature_1_Id = {R.MarshesCaretaker} WHERE id = {R.OldPools[0]}");

            migrator.Migrate(Migration);
            Assert.AreEqual($"{R.MarshesCaretaker}", Pools(database)[R.OldPools[0]].Split(' ')[0], "left alone");
            Assert.AreEqual(R.Creatures.Length, Count(database, "SELECT COUNT(*) AS Value FROM creature WHERE id BETWEEN 783000 AND 783999"));

            var once = Pools(database);
            foreach (var sql in R.Up())
                Exec(database, sql);
            CollectionAssert.AreEquivalent(once.ToList(), Pools(database).ToList(), "Up twice changes nothing");

            migrator.Migrate(previous);
            var after = Pools(database);
            CollectionAssert.AreEquivalent(before.Keys.ToList(), after.Keys.ToList());
            foreach (var (id, was) in before.Where(pool => pool.Key != R.OldPools[0]))
                Assert.AreEqual(was, after[id], $"pool {id}");
            Assert.AreEqual($"{R.MarshesCaretaker}", after[R.OldPools[0]].Split(' ')[0], "still as the hand left it");
            foreach (var table in new[] { "creature", "creature_stat", "creature_appearance", "spawnpool" })
                Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM {table} WHERE id BETWEEN 783000 AND 783999"), table);
        }

        /// <summary>The two Cost of Doing Business objects at the foot of the cells' ramps are behind the cells' fields.</summary>
        [TestMethod]
        public void TheCellsHoldTwoOfCostOfDoingBusinesssObjects()
        {
            var navMesh = NavMesh();
            var corridor = navMesh.Nearest(new Vector3(-60f, 100f, 224f)).Value;
            var field = ForceFields.ClassOf("baneminor");

            var behind = PoolsCostOfDoingBusinessV1.Objects.Select(o => At(o.At)).Where(at =>
            {
                var path = navMesh.FindPath(corridor, navMesh.Nearest(at).Value, out var complete);
                return complete && TurpisRefinery.Cells.Any(cell => path.Zip(path.Skip(1)).Any(leg =>
                    ForceFields.Crosses(field, cell.At, TurpisRefinery.CellYaw, leg.First + new Vector3(0, 0.5f, 0), leg.Second + new Vector3(0, 0.5f, 0))));
            }).ToList();
            Assert.HasCount(2, behind, "the lab table and the security machine");

            foreach (var cell in TurpisRefinery.Cells)
            {
                var path = navMesh.FindPath(corridor, navMesh.Nearest(cell.Inside).Value, out var complete);
                Assert.IsTrue(complete, cell.Name);
                Assert.IsTrue(path.Zip(path.Skip(1)).Any(leg => ForceFields.Crosses(field, cell.At, TurpisRefinery.CellYaw,
                    leg.First + new Vector3(0, 0.5f, 0), leg.Second + new Vector3(0, 0.5f, 0))), $"{cell.Name}: the way in is through its field");
            }
        }

        /// <summary>Shut, the cells stop a player; the panel, thrown once by anyone, opens all four for good.</summary>
        [TestMethod]
        public void ThePanelOpensTheHoldingCells()
        {
            using var harness = WildernessRuntimeTestHarness.Create(mapContextId: R.Refinery);
            TurpisRefinery.Worker(harness.Map);
            harness.Drain();

            var fields = TurpisRefinery.Fields(harness.Map);
            Assert.HasCount(4, fields);
            for (var i = 0; i < fields.Count; i++)
            {
                Assert.IsTrue(fields[i].Sealed, TurpisRefinery.Cells[i].Name);
                Assert.IsTrue(ForceFields.StopsPlayer(harness.Map, Outside(i), Inside(i)), $"{TurpisRefinery.Cells[i].Name} shut");
            }

            var panel = TurpisRefinery.Panel(harness.Map);
            Assert.IsNotNull(panel);
            Assert.AreEqual(UseObjectState.TsState0, panel.StateId);
            Assert.IsNull(TurpisRefinery.Refusal(harness.Client, panel), "anyone's to throw");

            harness.MoveTo(panel.Position + new Vector3(1, 0, 0));
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = panel.EntityId,
                ActionId = ActionId.UseObject,
                ActionArgId = DynamicObjectManager.FootlockerUseArgId
            });
            ActorActionManager.Instance.DoWork(harness.Map, 10000);
            harness.Drain();

            Assert.IsTrue(TurpisRefinery.CellsOpen(harness.Map));
            Assert.AreEqual(UseObjectState.TsState1, panel.StateId);
            for (var i = 0; i < fields.Count; i++)
            {
                Assert.IsTrue(fields[i].IsDestroyed, TurpisRefinery.Cells[i].Name);
                Assert.IsFalse(ForceFields.StopsPlayer(harness.Map, Outside(i), Inside(i)), $"{TurpisRefinery.Cells[i].Name} open");
            }
            Assert.AreEqual(PlayerMessage.PmUseObjectNotUsable, TurpisRefinery.Refusal(harness.Client, panel), "once");

            TurpisRefinery.Worker(harness.Map);
            Assert.IsTrue(fields.All(field => field.IsDestroyed), "and they stay open");
        }

        #region Helpers

        private static Vector3 Outside(int cell) => TurpisRefinery.Cells[cell].Mouth + new Vector3(0, 0.5f, cell < 2 ? 3f : -3f);

        private static Vector3 Inside(int cell) => TurpisRefinery.Cells[cell].Mouth + new Vector3(0, 0.5f, cell < 2 ? -3f : 3f);

        private static Vector3 At(Rasa.Missions.Scenes.ScenePosition at) => new(at.X, at.Y, at.Z);

        private static uint[] Slots(SpawnPoolEntry pool) =>
            new[] { pool.Creature1Id, pool.Creature2Id, pool.Creature3Id, pool.Creature4Id, pool.Creature5Id, pool.Creature6Id };

        private static Dictionary<uint, string> Pools(Rasa.Test.Database.OrdinaryLootTestDatabase database) =>
            database.Context.SpawnPoolEntries.AsNoTracking().Where(p => p.MapContextId == R.Refinery).ToList()
                .ToDictionary(p => p.Id, p => string.Join(" ", Slots(p)) + $" {p.PosX:F2} {p.PosY:F2} {p.PosZ:F2}");

        private static string Previous(Rasa.Test.Database.OrdinaryLootTestDatabase database)
        {
            var all = database.Context.Database.GetMigrations().ToList();
            return all[all.IndexOf(Migration) - 1];
        }

        private static long Count(Rasa.Test.Database.OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.SqlQueryRaw<long>(sql).ToArray().Single();

        private static void Exec(Rasa.Test.Database.OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.ExecuteSqlRaw(sql.Replace("{", "{{").Replace("}", "}}"));

        private static NavMeshQuery NavMesh()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "navmesh")))
                directory = directory.Parent;
            Assert.IsNotNull(directory, "navmesh not found");
            return TestNavMeshes.Query(NavMeshFile.PathFor(Path.Combine(directory.FullName, "navmesh"), MapName));
        }

        #endregion
    }
}
