using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Microsoft.EntityFrameworkCore.Storage;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.ClientData;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Marshes;
using Rasa.Structures;
using Rasa.Structures.World;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using N = AbyssIcarusNpcsV1;
    using F = MarshesClientFloorTests;

    /// <summary>
    /// The Marshes, Crucible, Ashen and Thunderhead playtest lessons held for Abyss set 1:
    ///  - every friendly NPC of the set (Walters new; Heard and Stanzler moved; Whitney and Perry upstream's) stands still,
    ///    outside every hostile automatic pool's circle by a creature's reach, with no floor over its head;
    ///  - the NPCs and every marker stand on a client floor, the markers on the navmesh too;
    ///  - the bosses stand 35 m or more outside every other hostile pool's circle (QUEST-RULES "bosses 35 m");
    ///  - each Abyss World migration's Up and Down are plain SQL, safe to run twice (#205).
    /// The client-floor walks giver -> objectives -> turn-in are the zone readiness run's (QUEST-RULES Zone flow step 2).
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssGuardTests
    {
        private const uint Map = AbyssMissionDataV1.MapContextId;
        private const float BossClearance = 35;

        private static readonly (uint Pool, (double X, double Y, double Z) At)[] Friends =
        {
            (N.Walters, N.WaltersAt), (N.Heard, N.HeardAt), (N.Stanzler, N.StanzlerAt), (N.Whitney, N.WhitneyAt), (N.Perry, N.PerryAt)
        };

        private static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

        /// <summary>
        /// Every friendly NPC of the set stands ReachClearance (an 18 m AggroRange and 2 m) outside every hostile automatic pool's
        /// circle on Abyss, never moves, has no floor over its head, and the start-up check names none of them.
        /// </summary>
        [TestMethod]
        public void TheNpcsStandStillAndClearOfEveryHostilePool()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = AbyssIcarusTests.EnterAbyss(harness);
            var hostiles = HostilePools(harness);
            Assert.IsGreaterThan(20, hostiles.Count, "Abyss's hostile pools");
            Assert.IsTrue(new[] { N.ColonyKingPool, N.MustangSallyPool }.All(pool => hostiles.Any(row => row.Id == pool)), "the bosses' pools among them");
            foreach (var (id, _) in Friends)
            {
                var npc = SpawnPoolManager.Instance.LoadedSpawnPools.Values.Single(pool => pool.DbId == id);
                Assert.AreEqual(Map, npc.MapContextId, $"pool {id} on Abyss");
                foreach (var hostile in hostiles)
                {
                    var gap = Vector2.Distance(new(npc.Position.X, npc.Position.Z), new((float)hostile.PosX, (float)hostile.PosZ)) - (float)hostile.Radius;
                    Assert.IsGreaterThanOrEqualTo(MarshesNpcsStandStillV1.ReachClearance, gap, $"NPC pool {id} and hostile pool {hostile.Id}");
                }
                foreach (var slot in npc.SpawnSlot)
                    Assert.IsTrue(BehaviorManager.NeverMoves(CreatureManager.Instance.LoadedCreatures[slot.CreatureId]), $"{slot.CreatureId} stands still");
                var over = abyss.NavMesh.GroundHeight(npc.Position + new Vector3(0, 2.5f, 0));
                Assert.IsNotNull(over, $"navmesh at {id}");
                Assert.IsLessThan(0.5f, over.Value - npc.Position.Y, $"{id} at {npc.Position}: no floor over its head ({over})");
            }
            var found = SpawnPoolManager.Instance.PoolsTooClose(new List<(uint, Vector3, string)>()).Select(entry => entry.Message).ToList();
            Assert.IsFalse(found.Any(message => message.Contains("of pool 810") || message.StartsWith("spawnpool 810") ||
                Friends.Any(friend => message.Contains($"of pool {friend.Pool}"))), string.Join("\n", found));
        }

        /// <summary>The Colony King and Mustang Sally: BossClearance outside every other hostile automatic pool's circle on Abyss.</summary>
        [TestMethod]
        public void TheBossesStandApartFromOtherHostilePools()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var hostiles = HostilePools(harness);
            foreach (var (pool, at) in new[] { (N.ColonyKingPool, N.ColonyKingAt), (N.MustangSallyPool, N.MustangSallyAt) })
                foreach (var hostile in hostiles.Where(row => row.Id != pool))
                {
                    var gap = Vector2.Distance(new((float)at.X, (float)at.Z), new((float)hostile.PosX, (float)hostile.PosZ)) - (float)hostile.Radius;
                    Assert.IsGreaterThanOrEqualTo(BossClearance, gap, $"boss pool {pool} and hostile pool {hostile.Id}");
                }
        }

        /// <summary>
        /// The NPCs and every marker on Abyss stand on a client floor (a walkable surface at most MaxOver under them, for a marker
        /// 2 m) with none just over them (the NPCs); the markers on the navmesh too.
        /// </summary>
        [TestMethod]
        public void EveryPlaceStandsOnAClientFloor()
        {
            const float MarkerHeight = 2;
            var dataDir = F.ClientData();
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = AbyssIcarusTests.EnterAbyss(harness);
            var places = Friends.Select(friend => ($"pool {friend.Pool}", V(friend.At.X, friend.At.Y, friend.At.Z), F.Walkable, F.MaxOver))
                .Concat(new[] { ("Colony King", V(N.ColonyKingAt.X, N.ColonyKingAt.Y, N.ColonyKingAt.Z), F.Walkable, MarkerHeight),
                    ("Mustang Sally", V(N.MustangSallyAt.X, N.MustangSallyAt.Y, N.MustangSallyAt.Z), F.Walkable, MarkerHeight) })
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == AbyssMissionDataV1.Revision).AsEnumerable()
                    .Select(entry => ($"marker {entry.MissionId}.{entry.ObjectiveId}/{entry.IndicatorId}", V(entry.PosX, entry.PosY, entry.PosZ), F.Walkable, MarkerHeight)))
                .ToList();
            Assert.HasCount(Friends.Length + 2 + AbyssMissionTests.Indicators, places);
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", MapName(harness)), meshes, 1);
            var (floors, ceilings) = F.Surfaces(geometry, places.Select(place => (place.Item2, place.Item3)).ToList());
            var failures = new List<string>();
            for (var i = 0; i < places.Count; i++)
            {
                var (label, at, _, most) = places[i];
                if (at.Y - floors[i] > most || most == F.MaxOver && !float.IsPositiveInfinity(ceilings[i]))
                    failures.Add(FormattableString.Invariant($"{label} at ({at.X}, {at.Y}, {at.Z}): floor {floors[i]}, ceiling {ceilings[i]}"));
                if (most == MarkerHeight && (abyss.NavMesh.GroundHeight(at + new Vector3(0, MarkerHeight, 0)) is not { } y || MathF.Abs(y - at.Y) > MarkerHeight))
                    failures.Add(FormattableString.Invariant($"{label} at ({at.X}, {at.Y}, {at.Z}): off the navmesh"));
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>
        /// #205: each Abyss World migration, in order: Up, Up again, and the tables it writes are the same; Down (to the migration
        /// before it) and they are as before the Up; Down again and they still are; Up, and they are as after the first Up. Its
        /// operations are all plain SQL (as ThunderheadGuardTests).
        /// </summary>
        [TestMethod]
        public void EachAbyssMigrationRunsUpTwiceAndDownTwice()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var assembly = world.GetService<IMigrationsAssembly>();
            var migrator = world.GetService<IMigrator>();
            var ids = assembly.Migrations.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList();
            var abyss = ids.Where(id => id.Contains("_Abyss_") && string.CompareOrdinal(id, "20271205000000") >= 0).ToList();
            Assert.IsGreaterThanOrEqualTo(1, abyss.Count, "the Abyss World migrations");

            migrator.Migrate(ids[ids.IndexOf(abyss[0]) - 1]);
            var written = abyss.SelectMany(id => Tables(assembly.CreateMigration(assembly.Migrations[id], world.Database.ProviderName)))
                .Distinct().OrderBy(table => table, StringComparer.Ordinal).ToList();
            using (var fresh = WildernessRuntimeTestHarness.Create(targetWorldMigration: ids[ids.IndexOf(abyss[0]) - 1]))
                AssertSame(Dump(fresh.World, written), Dump(world, written), "the Downs against a database migrated to before the Abyss migrations");
            foreach (var id in abyss)
            {
                var migration = assembly.CreateMigration(assembly.Migrations[id], world.Database.ProviderName);
                var operations = migration.UpOperations.Concat(migration.DownOperations).ToList();
                Assert.IsTrue(operations.All(operation => operation is SqlOperation), $"{id}: plain SQL only");
                var tables = Tables(migration);
                Assert.IsNotEmpty(tables, $"{id} writes rows");

                var before = Dump(world, tables);
                migrator.Migrate(id);
                var after = Dump(world, tables);
                Run(world, migration.UpOperations);
                AssertSame(after, Dump(world, tables), $"{id}: Up twice");
                migrator.Migrate(ids[ids.IndexOf(id) - 1]);
                AssertSame(before, Dump(world, tables), $"{id}: Down after Up");
                Run(world, migration.DownOperations);
                AssertSame(before, Dump(world, tables), $"{id}: Down twice");
                migrator.Migrate(id);
                AssertSame(after, Dump(world, tables), $"{id}: Up after Down");
            }
            migrator.Migrate(ids[^1]);
        }

        /// <summary>Abyss's automatic pools of a hostile creature (World DB), the set's own among them.</summary>
        internal static List<SpawnPoolEntry> HostilePools(WildernessRuntimeTestHarness harness) =>
            harness.World.SpawnPoolEntries.AsNoTracking().Where(row => row.MapContextId == Map && row.Mode == 0).AsEnumerable()
                .Where(row => new[] { row.Creature1Id, row.Creature2Id, row.Creature3Id, row.Creature4Id, row.Creature5Id, row.Creature6Id }
                    .Any(id => id != 0 && CreatureManager.Instance.LoadedCreatures.TryGetValue(id, out var creature) && creature.TargetCategory == TargetCategory.Hostile))
                .ToList();

        private static string MapName(WildernessRuntimeTestHarness harness) =>
            harness.World.MapInfoEntries.AsNoTracking().Single(map => map.Id == Map).MapName;

        /// <summary>The tables a migration's plain SQL writes (Up and Down).</summary>
        private static List<string> Tables(Migration migration) =>
            migration.UpOperations.Concat(migration.DownOperations).OfType<SqlOperation>()
                .SelectMany(operation => Regex.Matches(operation.Sql, @"\b(?:INSERT\s+INTO|UPDATE|DELETE\s+FROM)\s+(\w+)", RegexOptions.IgnoreCase))
                .Select(match => match.Groups[1].Value).Distinct().OrderBy(table => table, StringComparer.Ordinal).ToList();

        private static void Run(DbContext world, IReadOnlyList<MigrationOperation> operations)
        {
            var connection = world.GetService<IRelationalConnection>();
            foreach (var command in world.GetService<IMigrationsSqlGenerator>().Generate(operations))
                command.ExecuteNonQuery(connection);
        }

        /// <summary>Every row of each table, each value with its type, sorted (as ThunderheadGuardTests).</summary>
        private static Dictionary<string, string[]> Dump(DbContext world, IEnumerable<string> tables)
        {
            var connection = world.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
                connection.Open();
            var dump = new Dictionary<string, string[]>();
            foreach (var table in tables)
            {
                using var command = connection.CreateCommand();
                command.CommandText = $"SELECT * FROM {table}";
                using var reader = command.ExecuteReader();
                var rows = new List<string>();
                while (reader.Read())
                    rows.Add(string.Join("|", Enumerable.Range(0, reader.FieldCount).Select(i => reader.IsDBNull(i) ? "NULL" : reader.GetValue(i) switch
                    {
                        double number => "R:" + number.ToString("R", System.Globalization.CultureInfo.InvariantCulture),
                        byte[] bytes => "B:" + Convert.ToHexString(bytes),
                        string text => "T:" + text,
                        var value => value.GetType().Name + ":" + Convert.ToString(value, System.Globalization.CultureInfo.InvariantCulture)
                    })));
                rows.Sort(StringComparer.Ordinal);
                dump[table] = rows.ToArray();
            }
            return dump;
        }

        private static void AssertSame(Dictionary<string, string[]> expected, Dictionary<string, string[]> actual, string step)
        {
            foreach (var (table, rows) in expected)
            {
                var now = actual[table];
                Assert.IsTrue(rows.SequenceEqual(now),
                    $"{step}: {table} has {now.Length} rows, {rows.Length} expected; missing {string.Join(" ; ", rows.Except(now).Take(3))}; " +
                    $"extra {string.Join(" ; ", now.Except(rows).Take(3))}");
            }
        }
    }
}
