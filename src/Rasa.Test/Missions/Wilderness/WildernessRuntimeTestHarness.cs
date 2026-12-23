using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Reflection;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage;
using Rasa.Context.World;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Navigation;
using Rasa.Packets;
using Rasa.Repositories.Char;
using Rasa.Repositories.UnitOfWork;
using Rasa.Repositories.World;
using Rasa.Services.DbContext;
using Rasa.Structures;
using Rasa.Test.Database;

namespace Rasa.Test.Missions.Wilderness
{
    internal sealed class WildernessRuntimeTestHarness : IGameUnitOfWorkFactory, IDisposable
    {
        private readonly string _directory;
        private readonly List<Action> _restoreServices = new();
        private readonly HashSet<ulong> _originalCreatures = EntityManager.Instance.Creatures.Keys.ToHashSet();
        private bool _disposed;

        /// <summary>
        /// The Wilderness navmesh, read once for the test run: read for every harness, each
        /// one's stayed reachable after Dispose, about 50 MB a test. A harness has its own
        /// NavMeshQuery over this one's mesh - a query is not thread safe, the mesh is only read.
        /// </summary>
        private static readonly Lazy<NavMeshQuery> WildernessNavMesh = new(() => new NavMeshQuery(NavMeshFile.Read(
            NavMeshFile.PathFor(Path.Combine(RepositoryRoot(), "navmesh"), "adv_foreas_concordia_wilderness"))));

        private WildernessRuntimeTestHarness()
        {
            _directory = Path.Combine(AppContext.BaseDirectory, "TestDatabases", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(_directory);
        }

        /// <summary>
        /// The maps other than the Wilderness a harness can stand on: name, version, and where a
        /// player is put on it.
        /// </summary>
        private static readonly Dictionary<uint, (string Name, uint Version, Vector3 Start)> OtherMaps = new()
        {
            [1865] = ("adv_arieki_torden_incline_ojasaattahive", 222, new Vector3(553.7f, 88.6f, 146.5f)),
            [1506] = ("adv_foreas_concordia_wilderness_cavesofdonn02", 535, new Vector3(-275.6f, 24.08f, -360f)),
            [1394] = ("adv_foreas_concordia_palisades_devilsden", 327, new Vector3(16.7733f, 122.6238f, -398.1859f)),
            [1430] = ("adv_foreas_concordia_wilderness_pravusresearch", 555, new Vector3(-193.5236f, 9.9638f, -257.405f)),
            [1349] = ("adv_foreas_concordia_divide_torcastraprison", 468, new Vector3(-262f, 13.7f, 310f)),
            [1347] = ("adv_foreas_concordia_divide_minoscaverns", 293, new Vector3(-15.8f, 29.5f, 122.6f)),
            [1721] = ("adv_foreas_concordia_wilderness_clrf", 290, new Vector3(8.5096f, 140.14f, 158.2927f)),
            [2107] = ("adv_arieki_torden_mires_energyweaponcenter", 214, new Vector3(346.8038f, 97.781f, -0.0524f)),
            [1348] = ("adv_foreas_concordia_divide_timoramines", 288, new Vector3(-120.049f, 205.74f, 546.935f)),
            [1977] = ("adv_arieki_ligo_burningsteps_magmacaverns", 195, new Vector3(-368.1f, 206.6f, -441.9f)),
            [1384] = ("adv_foreas_concordia_palisades_warnetcaverns", 203, new Vector3(-132.2f, 101.7f, 42.0f)),
            [1773] = ("adv_arieki_torden_plains_attacolony", 274, new Vector3(-25.749f, 312.4597f, 184.0261f)),
            [2034] = ("adv_arieki_torden_plains_penalresearch", 230, new Vector3(24.1922f, 0.5697f, -0.0818f)),
            [1497] = ("adv_foreas_valverde_plateau", 1556, new Vector3(-191.7f, 423.2f, 869.5f)),
            [1304] = ("adv_foreas_valverde_pools", 520, new Vector3(201.46f, 867.5f, 332.048f)),
            [1454] = ("adv_foreas_valverde_marshes", 663, new Vector3(-321.1f, 217.066f, -312.847f)),
            [2093] = ("adv_arieki_torden_plains_brannwaterrefinery", 209, new Vector3(-34.0558f, 423.6f, -78.5776f)),
            [1397] = ("adv_foreas_concordia_palisades_treebackcamp", 286, new Vector3(-337.4749f, 103.7221f, 398.6607f)),
            [1429] = ("adv_foreas_valverde_marshes_wetlandrefinery", 306, new Vector3(-211.8138f, 106.7688f, -219.0292f)),
            [2125] = ("adv_arieki_torden_mires_tahrendrabase", 96, new Vector3(196f, 120.6f, 10.5f)),
            [1806] = ("adv_foreas_concordia_divide_purgasstation2", 298, new Vector3(87.8f, 65.93f, 221.6f)),
            [1416] = ("adv_foreas_concordia_wilderness_guardianprom", 232, new Vector3(163.4648f, 314.3326f, 200.2778f)),
            [1988] = ("adv_arieki_ligo_ashendesert_baneconscriptfacility", 254, new Vector3(7.25f, 153.67f, -669.6f)),
            [1465] = ("adv_foreas_valverde_pools_test_weapons_center", 133, new Vector3(409.1057f, 9.5831f, -15.9087f))
        };

        private uint _mapContextId = 1220;

        private void Initialize(Action<MigrationBuilder> additionalContent, string targetWorldMigration,
            Func<int, int, int> lootRoll, Action<Item> beforeItemPublication,
            Action<LootDispenser> beforeCorpsePublication)
        {
            Context = MissionTestContext.WithCustomDefinitions(new Dictionary<uint, Mission>());
            World = OpenWorld();
            if (targetWorldMigration == null)
                MigratedDatabaseTemplates.Migrate(World, World.Initialize);
            else
                World.GetService<IMigrator>().Migrate(targetWorldMigration);
            if (additionalContent != null)
            {
                var migration = new MigrationBuilder(World.Database.ProviderName);
                additionalContent(migration);
                var commands = World.GetService<IMigrationsSqlGenerator>().Generate(migration.Operations, World.Model);
                using var transaction = World.Database.BeginTransaction();
                foreach (var generated in commands)
                {
                    using var command = World.Database.GetDbConnection().CreateCommand();
                    command.Transaction = transaction.GetDbTransaction();
                    command.CommandText = generated.CommandText;
                    try
                    {
                        command.ExecuteNonQuery();
                    }
                    catch (System.Data.Common.DbException error)
                    {
                        var sql = command.CommandText.Length <= 1800
                            ? command.CommandText : command.CommandText.Substring(0, 1800);
                        throw new InvalidOperationException($"Additional mission data failed for generated SQL: {sql}", error);
                    }
                }
                transaction.Commit();
                World.ChangeTracker.Clear();
            }
            Func<uint, uint, Rasa.Loot.OrdinaryLootProfile> historicalLoot = null;
            if (World.Database.GetAppliedMigrations().Contains("20261203000100_Add_ordinary_loot_tables"))
            {
                using var world = CreateWorld();
                var catalog = new Rasa.Test.Gameplay.OrdinaryLootCatalogScope(world);
                _restoreServices.Add(catalog.Dispose);
            }
            else if (targetWorldMigration != null)
            {
                // Explicitly stopped before the loot schema; never hide failures loading migrated content.
                historicalLoot = (map, creature) => map == 1220 ? null :
                    throw new InvalidOperationException($"Historical Wilderness fixture has no loot scope for map {map}.");
            }
            else
                throw new InvalidOperationException("Fully migrated Wilderness fixture is missing the ordinary loot schema.");
            Map = Context.Map;
            var mapName = "adv_foreas_concordia_wilderness";
            if (OtherMaps.TryGetValue(_mapContextId, out var other))
            {
                mapName = other.Name;
                Map.MapInfo = new MapInfo(_mapContextId, other.Name, other.Version, 0);
                Client.Player.MapContextId = _mapContextId;
            }
            Map.NavMesh = TestNavMeshes.Query(
                NavMeshFile.PathFor(Path.Combine(RepositoryRoot(), "navmesh"), mapName));

            var manifestations = new ManifestationManager(this);
            // Each world needs its own squad copies, even when two fixtures use the same character id.
            Maps = new MapChannelManager(this, refreshStats: (_, _) => { }, assignPlayer: _ => { },
                enterMapChannels: _ => { }, privateInstances: new PrivateMapInstanceService());
            Maps.MapChannelArray.Add(_mapContextId, Map);
            Manager = new MissionApplication(this, new Dictionary<uint, Mission>(),
                new Dictionary<uint, MissionRewardDefinition>(), manifestations, utcNow: () => UtcNow);
            Creatures = new CreatureManager(this, manifestations, Manager);
            Objects = new DynamicObjectManager(this, Maps, missionManager: Manager);
            // Hospitals caches the hospitals it read from the DynamicObjectManager it found first; this
            // harness's world has its own teleporters, so a cache from an earlier harness must not be kept.
            Hospitals.Reset();
            Install(Maps);
            Install(Manager);
            Install(Creatures);
            Install(Objects);
            Install(manifestations);
            Install(new CharacterManager(this));
            Install(new NpcManager(this, Manager));
            Install(CreateService<LogosManager>());
            Install(CreateService<ToolActionManager>());
            Install(new InventoryManager(this, Manager));
            Install(new SpawnPoolManager(this));
            Install(new LootDispenserManager(this, missionManager: Manager,
                beforeItemPublication: beforeItemPublication, lootRoll: lootRoll,
                ordinaryLootResolver: historicalLoot, beforeCorpsePublication: beforeCorpsePublication));
            Install(CreateService<ItemManager>());
            Install(CreateService<EntityClassManager>());
            Install(CreateService<ClanManager>());
            Install(CreateService<SocialManager>());
            Install(new AuctionHouseManager(this, Manager));

            EntityClassManager.Instance.LoadEntityClasses();
            var report = Manager.LoadMissions();
            if (report.BlocksReadiness)
                throw new InvalidOperationException(string.Join("; ", report.Diagnostics.Select(item => item.Message)));
            Creatures.CreatureInit();
            SpawnPoolManager.Instance.SpawnPoolInit();
            Objects.InitTeleporters();
            LogosManager.Instance.LogosInit();
            Objects.DynamicObjectWorker(Map, 0);
            ConfigurePlayer();
        }

        internal static WildernessRuntimeTestHarness Create(Action<MigrationBuilder> additionalContent = null,
            string targetWorldMigration = null, Func<int, int, int> lootRoll = null,
            Action<Item> beforeItemPublication = null, Action<LootDispenser> beforeCorpsePublication = null,
            uint mapContextId = 1220)
        {
            if (mapContextId != 1220 && !OtherMaps.ContainsKey(mapContextId))
                throw new ArgumentException($"No harness for map {mapContextId}.", nameof(mapContextId));
            var harness = new WildernessRuntimeTestHarness { _mapContextId = mapContextId };
            try
            {
                harness.Initialize(additionalContent, targetWorldMigration, lootRoll,
                    beforeItemPublication, beforeCorpsePublication);
                return harness;
            }
            catch
            {
                harness.Dispose();
                throw;
            }
        }

        internal MissionTestContext Context { get; private set; }
        internal SqliteWorldContext World { get; private set; }
        internal MapChannel Map { get; private set; }
        internal MapChannelManager Maps { get; private set; }
        internal MissionApplication Manager { get; private set; }
        internal CreatureManager Creatures { get; private set; }
        internal DynamicObjectManager Objects { get; private set; }
        internal Client Client => Context.Client;
        internal DateTime UtcNow { get; set; } = new(2026, 9, 28, 12, 0, 0, DateTimeKind.Utc);

        internal void SpawnWorld(params uint[] spawnIds) => SpawnWorldAfter(0, spawnIds);

        internal void SpawnWorldAfter(long milliseconds, params uint[] spawnIds)
        {
            var pools = Map.SpawnPools.ToArray();
            try
            {
                if (spawnIds.Length != 0)
                {
                    var selected = pools.Where(pool => spawnIds.Contains(pool.DbId)).ToArray();
                    if (selected.Length != spawnIds.Distinct().Count())
                        throw new InvalidOperationException("A requested migrated spawn pool is absent.");
                    Map.SpawnPools.Clear();
                    Map.SpawnPools.AddRange(selected);
                }
                SpawnPoolManager.Instance.SpawnPoolWorker(Map, milliseconds);
            }
            finally
            {
                Map.SpawnPools.Clear();
                Map.SpawnPools.AddRange(pools);
            }
        }

        internal void Tick(long milliseconds = 250)
        {
            UtcNow = UtcNow.AddMilliseconds(milliseconds);
            BehaviorManager.Instance.MapChannelThink(Map, milliseconds);
            Manager.Scenes.Tick(Map);
        }

        internal MissionApplication CreateFreshMissionApplication() => new(this,
            new Dictionary<uint, Mission>(), new Dictionary<uint, MissionRewardDefinition>(),
            new ManifestationManager(this), utcNow: () => UtcNow);

        internal Creature SpawnAssignedSolisRanger()
        {
            SpawnWorld(100);
            var rogers = Npc(100);
            MoveTo(rogers.Position);
            if (!Manager.AcceptOfferedMission(Client, rogers.EntityId, 1407))
                throw new InvalidOperationException("The Solis stats fixture could not accept the escort mission.");
            return EntityManager.Instance.Creatures.Values.Single(creature =>
                creature.SpawnPool?.SceneActorRole == "ranger" && creature.SpawnPool.ScenarioMissionId == 1407 &&
                creature.SpawnPool.ScenarioOwnerCharacterId == Client.Player.Id &&
                CreatureManager.IsLivingOnMap(Map, creature));
        }

        internal Creature Npc(uint spawnId) => Map.MapCellInfo.Cells.Values
            .SelectMany(cell => cell.CreatureList)
            .Distinct()
            .SingleOrDefault(creature => creature.SpawnPool?.DbId == spawnId && creature.Npc != null &&
                CreatureManager.IsLivingOnMap(Map, creature));

        internal void MoveTo(Vector3 position)
        {
            Client.SetWorldPosition(position, Client.Player.Rotation);
            CellManager.Instance.UpdateVisibility(Client);
        }

        internal IReadOnlyList<PythonPacket> Drain() => MissionTestContext.Drain(Client);

        /// <summary>A consumable no Wilderness reward or turn-in involves, to fill an inbox with.</summary>
        internal const uint InboxFillerTemplateId = 44921;

        /// <summary>
        /// Every inbox slot taken, as rows (an inbox filled while the player was away): a reward
        /// that does not fit the backpack has nowhere else to go, and is refused whole. Since
        /// 71d0ef6a a mission reward that does not fit the backpack goes to the inbox
        /// (InventoryManager.Inbox), so a full backpack alone no longer refuses a turn-in.
        /// </summary>
        internal void FillInbox()
        {
            var template = ItemManager.Instance.GetItemTemplateById(InboxFillerTemplateId);
            using var unit = CreateChar();

            for (uint slot = 0; slot < Inventory.MaxInboxItems; slot++)
            {
                var item = ItemManager.StageItem(template, 1, "");
                item.OwnerId = Client.Player.Id;
                item.OwnerSlotId = slot;
                item.Id = unit.Items.CreateItem(item);
                unit.CharacterInventories.AddInvItem(Client.AccountEntry.Id, Client.Player.Id,
                    (uint)InventoryType.InboxInventory, slot, item.Id);
            }
        }

        internal AbilityManager LoadAbilities()
        {
            var abilities = CreateService<AbilityManager>();
            Install(abilities);
            abilities.AbilityInit();
            return abilities;
        }

        public ICharUnitOfWork CreateChar() => Context.CreateChar();

        public IWorldUnitOfWork CreateWorld()
        {
            var context = OpenWorld();
            return new WorldUnitOfWork(context,
                new ActionRepository(context), new EquipmentRepository(context), new CreaturesOfThisWorld(context),
                new EntityClassRepository(context), new FootlockerRepository(context), new LogosRepository(context),
                new MapInfoRepository(context), new MapLinkRepository(context), new KraftwerksRepository(context),
                new MapRegionRepository(context), new MapMarkerRepository(context),
                new MapEmitterRepository(context), new SpawnPoolArrivalRepository(context), new RecipeRepository(context),
                new NpcMissionRepository(context), new NpcMissionRewardRepository(context),
                new Rasa.Test.Missions.MissionContentOfThisWorld(context), new OrdinaryLootRepository(context), new NpcPackageRepository(context),
                new PlayerRandomNameRepository(context), new SpawnpoolsOfThisWorld(context), new TeleporterRepository(context));
        }


        /// <summary>
        /// The creature rows of this harness's World, which a test can stop at an earlier
        /// migration (targetWorldMigration). CreatureInit reads every NPC's greeting, and the
        /// table of them is Add_npc_greetings': a World stopped before that migration has no
        /// such table, where a server's World, migrated to the end, always has. A World without
        /// the table has no greetings, as one with the table and no rows has none.
        ///
        /// A table a later migration adds, read as the harness starts, needs the same. So does a
        /// column: a World stopped between Add_npc_greetings and Add_npc_greeting_important has
        /// the lines and no column for the mark, and its lines are read as not marked.
        /// </summary>
        private sealed class CreaturesOfThisWorld : CreatureRepository, ICreatureRepository
        {
            private readonly SqliteWorldContext _context;

            internal CreaturesOfThisWorld(SqliteWorldContext context) : base(context) => _context = context;

            List<Rasa.Structures.World.NpcGreetingEntry> ICreatureRepository.GetNpcGreetings()
            {
                if (!HasTable(Rasa.Structures.World.NpcGreetingEntry.TableName))
                    return new List<Rasa.Structures.World.NpcGreetingEntry>();

                return HasColumn(Rasa.Structures.World.NpcGreetingEntry.TableName, "important")
                    ? GetNpcGreetings()
                    : _context.NpcGreetingEntries
                        .FromSqlRaw($"SELECT id, greeting_id, 0 AS important FROM {Rasa.Structures.World.NpcGreetingEntry.TableName}")
                        .AsNoTracking().ToList();
            }

            List<Rasa.Structures.World.CreatureBattlecryEntry> ICreatureRepository.GetBattlecries() =>
                HasTable(Rasa.Structures.World.CreatureBattlecryEntry.TableName)
                    ? GetBattlecries()
                    : new List<Rasa.Structures.World.CreatureBattlecryEntry>();

            List<Rasa.Structures.World.NpcBarkEntry> ICreatureRepository.GetNpcBarks() =>
                HasTable(Rasa.Structures.World.NpcBarkEntry.TableName)
                    ? GetNpcBarks()
                    : new List<Rasa.Structures.World.NpcBarkEntry>();

            List<Rasa.Structures.World.CreatureScaleEntry> ICreatureRepository.GetScales() =>
                HasTable(Rasa.Structures.World.CreatureScaleEntry.TableName)
                    ? GetScales()
                    : new List<Rasa.Structures.World.CreatureScaleEntry>();

            List<Rasa.Structures.World.CreatureTintEntry> ICreatureRepository.GetTints() =>
                HasTable(Rasa.Structures.World.CreatureTintEntry.TableName)
                    ? GetTints()
                    : new List<Rasa.Structures.World.CreatureTintEntry>();

            private bool HasTable(string name) => _context.Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = {0}", name)
                .AsEnumerable().Single() > 0;

            private bool HasColumn(string table, string name) => _context.Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM pragma_table_info({0}) WHERE name = {1}", table, name)
                .AsEnumerable().Single() > 0;
        }

        /// <summary>
        /// The same for the pools' poses, the table of which is Add_npc_poses': a World stopped
        /// before that migration has no pool with a pose. And for their patrols, Add_npc_patrols', and
        /// their draws, Proving_grounds_front_squads'.
        /// </summary>
        private sealed class SpawnpoolsOfThisWorld : SpawnpoolRepository, ISpawnpoolRepository
        {
            private readonly SqliteWorldContext _context;

            internal SpawnpoolsOfThisWorld(SqliteWorldContext context) : base(context) => _context = context;

            List<Rasa.Structures.World.SpawnPoolPoseEntry> ISpawnpoolRepository.GetPoses() =>
                HasTable(Rasa.Structures.World.SpawnPoolPoseEntry.TableName)
                    ? GetPoses()
                    : new List<Rasa.Structures.World.SpawnPoolPoseEntry>();

            List<Rasa.Structures.World.SpawnPoolDrawEntry> ISpawnpoolRepository.GetDraws() =>
                HasTable(Rasa.Structures.World.SpawnPoolDrawEntry.TableName)
                    ? GetDraws()
                    : new List<Rasa.Structures.World.SpawnPoolDrawEntry>();

            List<Rasa.Structures.World.SpawnPoolPatrolEntry> ISpawnpoolRepository.GetPatrols() =>
                HasTable(Rasa.Structures.World.SpawnPoolPatrolEntry.TableName)
                    ? GetPatrols()
                    : new List<Rasa.Structures.World.SpawnPoolPatrolEntry>();

            private bool HasTable(string name) => _context.Database
                .SqlQueryRaw<int>("SELECT COUNT(*) AS Value FROM sqlite_master WHERE type = 'table' AND name = {0}", name)
                .AsEnumerable().Single() > 0;
        }

        private SqliteWorldContext OpenWorld() =>
            (SqliteWorldContext)PersistenceIntegrationTests.CreateContext(
                typeof(SqliteWorldContext), Path.Combine(_directory, "world"));

        private T CreateService<T>() where T : class =>
            (T)Activator.CreateInstance(typeof(T), BindingFlags.Instance | BindingFlags.NonPublic,
                binder: null, args: new object[] { this }, culture: null);

        private void Install<T>(T service)
        {
            var field = typeof(T).GetField("_instance", BindingFlags.Static | BindingFlags.NonPublic)
                ?? throw new InvalidOperationException($"{typeof(T).Name} has no test-replaceable singleton.");
            var previous = field.GetValue(null);
            _restoreServices.Add(() => field.SetValue(null, previous));
            field.SetValue(null, service);
        }

        private void ConfigurePlayer()
        {
            Client.Player.RuntimeMapChannel = Map;
            Client.MissionAreaService = new MissionAreaService(() => Manager);
            Client.Player.Race = Race.Human;
            Client.Player.Class = (uint)CharacterClass.Recruit;
            foreach (var (kind, value) in new[]
            {
                (Attributes.Body, 10), (Attributes.Mind, 10), (Attributes.Spirit, 10),
                (Attributes.Health, 100), (Attributes.Chi, 100), (Attributes.Power, 100),
                (Attributes.Regen, 0), (Attributes.Armor, 0)
            })
                Client.Player.Attributes[kind] = new ActorAttributes(kind, value, value, value, 0, 0);
            MoveTo(OtherMaps.TryGetValue(_mapContextId, out var other) ? other.Start : new Vector3(884.11f, 305.8f, 347.81f));
            Drain();
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !File.Exists(Path.Combine(directory.FullName, "Rasa.NET.sln")))
                directory = directory.Parent;
            return directory?.FullName ?? throw new DirectoryNotFoundException("Repository root not found.");
        }

        public void Dispose()
        {
            if (_disposed)
                return;
            _disposed = true;
            foreach (var creature in EntityManager.Instance.Creatures.Values
                         .Where(creature => !_originalCreatures.Contains(creature.EntityId) &&
                             Map != null && ReferenceEquals(creature.RuntimeMapChannel, Map)).ToArray())
                CellManager.Instance.RemoveCreatureFromWorld(Map, creature);
            foreach (var restore in _restoreServices.AsEnumerable().Reverse())
                restore();
            Hospitals.Reset();
            World?.Dispose();
            Context?.Dispose();
            SqliteConnection.ClearAllPools();
            Directory.Delete(_directory, true);
        }
    }
}
