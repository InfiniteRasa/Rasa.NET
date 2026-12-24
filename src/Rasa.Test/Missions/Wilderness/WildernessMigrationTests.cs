using System;
using System.IO;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Context.World;
using Rasa.Missions.Content;
using Rasa.Services.Preloader;
using Rasa.Services.Preloader.Missions;
using Rasa.Services.Preloader.Missions.Plateau;
using Rasa.Services.Preloader.Missions.Wilderness;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Database;

namespace Rasa.Test.Missions.Wilderness
{
    [TestClass]
    [DoNotParallelize]
    public class WildernessMigrationTests
    {
        private const string Pr105WorldBoundary = "20261103000000_Snowball_stacks_not_unique";
        private const string WildernessWorldBoundary = "20261104001600_WildernessEvidenceCapacity";

        /// <summary>Dated with the Wilderness migrations and not one of them: it runs before the first.</summary>
        private const string WreckCreatures = "20261104000000_Add_wreck_creatures";

        /// <summary>
        /// The battlefields' missions, enabled by migrations dated after the Wilderness ones: their
        /// Targets of Opportunity (TargetsOfOpportunitySeed, revision targets_1), fourteen, the
        /// fifteenth being the Wilderness missions' own 1449; the Plateau missions
        /// (PlateauMissionDataV1, revision plateau_1_16_5), the Valverde Pools missions (PoolsMissionDataV1,
        /// revision pools_1_16_5) and the Valverde Marshes missions (MarshesMissionDataV1, revision marshes_1_16_5)
        /// and the Ligo Crucible missions (CrucibleMissionDataV1, revision crucible_1_16_5) and the Ligo Ashen Desert missions
        /// (AshenMissionDataV1, revision ashen_1_16_5) and the Ligo Thunderhead missions (ThunderheadMissionDataV1, revision
        /// thunderhead_1_16_5) and the Abyss missions (AbyssMissionDataV1, revision abyss_1_16_5).
        /// </summary>
        private static readonly uint[] BattlefieldMissions =
            TargetsOfOpportunitySeed.Zones.Select(zone => zone.MissionId).Concat(PlateauMissionTests.MissionIds)
                .Concat(Rasa.Test.Missions.Pools.PoolsMissionTests.MissionIds)
                .Concat(Rasa.Test.Missions.Marshes.MarshesMissionTests.MissionIds)
                .Concat(Rasa.Test.Missions.Crucible.CrucibleMissionTests.MissionIds)
                .Concat(Rasa.Test.Missions.Ashen.AshenMissionTests.ActiveMissionIds)
                .Concat(Rasa.Test.Missions.Ashen.AshenMissionTests.OnCrucibleRevision)
                .Concat(Rasa.Test.Missions.Thunderhead.ThunderheadMissionTests.MissionIds)
                .Concat(Rasa.Test.Missions.Abyss.AbyssMissionTests.MissionIds).ToArray();

        /// <summary>
        /// Every mission enabled by a migration dated after the Wilderness ones: the
        /// battlefields', the Ojasa Atta Hive's five (Ojasa_hive), the Caves of Donn's six
        /// (Caves_of_donn), the Devil's Den's eight (Devils_den), Pravus Research's six
        /// (Pravus_research), Torcastra Prison's five (Torcastra_prison), Minos Caverns' four
        /// (Minos_caverns_missions), Crater Lake's ten (Crater_lake), the Energy Weapon Center's
        /// five (Energy_weapon_center), Timora Mines' six and Stolen History (Timora_mines),
        /// Magma Caverns' five (Magma_caverns), Warnet Caverns' eight (Warnet_caverns), the
        /// Kardash Atta Colony's ten (Kardash_atta_colony), the Phanin Research Facility's seven
        /// (Phanin_research), the Brann Water Refinery's five (Brann_water_refinery), the Treeback
        /// Camp's thirteen (Treeback_camp), Tahrendra Base's three (Tahrendra_base), Purgas Station's
        /// five (Purgas_station_level_one, Purgas_station_lower_levels), Guardian Prominence's four (Guardian_prominence) and
        /// the Bane Conscription Facility's six (Conscription_facility).
        /// </summary>
        private static readonly uint[] LaterMissions = BattlefieldMissions.Concat(OjasaHiveContent.Missions)
            .Concat(CavesOfDonnContent.Missions).Concat(DevilsDenContent.Missions).Concat(PravusResearchContent.Missions)
            .Concat(Rasa.Services.Preloader.Missions.Torcastra.TorcastraMissionsV1.Enabled).Concat(MinosCavernsMissions.Missions)
            .Concat(CraterLakeContent.Missions).Concat(EnergyWeaponCenterContent.Missions).Concat(Rasa.Services.Preloader.Missions.Timora.TimoraMinesMissionsV1.Enabled)
            .Concat(MagmaCavernsContent.Missions)
            .Concat(WarnetCavernsMissions.Missions)
            .Concat(KardashAttaColonyContent.Missions).Concat(PhaninResearchContent.Missions)
            .Concat(BrannWaterRefineryContent.Missions).Concat(TreebackCampContent.Missions).Concat(TahrendraBaseContent.Missions)
            .Concat(Rasa.Services.Preloader.Missions.Purgas.PurgasStationMissionsV1.All).Concat(Rasa.Services.Preloader.Missions.Purgas.PurgasStationDepthsMissionsV1.All)
            .Concat(GuardianProminenceContent.Missions).Concat(ConscriptionFacilityContent.Missions).ToArray();

        [TestMethod]
        [DataRow(typeof(SqliteWorldContext))]
        [DataRow(typeof(MySqlWorldContext))]
        public void WildernessMigrationPairsFollowPr105InTheirApprovedLogicalOrder(Type contextType)
        {
            var names = new[]
            {
                "WildernessOpeningWorld", "NativeMissionCategory", "WildernessAliaOpening",
                "WildernessHubWorld", "RelatedMissionFailureAction", "WildernessRewardEquipment",
                "WildernessAdditionalWorld", "WildernessSpawnStatistics", "WildernessAliaBranches",
                "WildernessSniperPlacement", "WildernessElohPinhole", "WildernessLandingZone",
                "WildernessSupportedRewards", "WildernessTwinPillars", "WildernessRanjaGorge",
                "WildernessDaghdasUrn", "WildernessEvidenceCapacity"
            };
            var expected = names.Select((name, minute) => $"2026110400{minute:D2}00_{name}").ToArray();
            using var context = PersistenceIntegrationTests.CreateContext(contextType, "unused");
            var migrations = context.Database.GetMigrations().ToArray();

            CollectionAssert.Contains(migrations, Pr105WorldBoundary);
            CollectionAssert.AreEqual(expected, migrations.Where(id =>
                names.Any(name => id.EndsWith("_" + name, StringComparison.Ordinal))).ToArray());
            Assert.IsTrue(expected.All(id => string.CompareOrdinal(id, Pr105WorldBoundary) > 0));
        }

        [TestMethod]
        [DataRow(typeof(Rasa.Migrations.SqliteWorld.WildernessRewardEquipment))]
        [DataRow(typeof(Rasa.Migrations.MySqlWorld.WildernessRewardEquipment))]
        public void WildernessEquipmentMarkerDoesNotOwnPr105Armor(Type migrationType)
        {
            var migration = (Migration)Activator.CreateInstance(migrationType);
            Assert.IsEmpty(migration.UpOperations, "PR105 already owns the class-sourced armor rows.");
            Assert.IsEmpty(migration.DownOperations, "Removing Wilderness must not remove PR105 armor.");
        }

        [TestMethod]
        [DataRow(typeof(SqliteWorldContext))]
        [DataRow(typeof(MySqlWorldContext))]
        public void FirstWildernessRollbackGeneratesSqlWithoutPr105TailEntityMappings(Type contextType)
        {
            using var context = PersistenceIntegrationTests.CreateContext(contextType, "unused");
            var assembly = context.GetService<IMigrationsAssembly>();
            var prior = assembly.CreateMigration(assembly.Migrations[Pr105WorldBoundary], context.Database.ProviderName);
            var model = context.GetService<IModelRuntimeInitializer>().Initialize(prior.TargetModel, designTime: true);
            var opening = assembly.CreateMigration(
                assembly.Migrations["20261104000000_WildernessOpeningWorld"], context.Database.ProviderName);
            var commands = context.GetService<IMigrationsSqlGenerator>().Generate(opening.DownOperations, model);

            Assert.IsTrue(commands.Count > 0);
            var sql = string.Join(Environment.NewLine, commands.Select(command => command.CommandText));
            StringAssert.Contains(sql, "spawnpool");
            StringAssert.Contains(sql, "creature");
            StringAssert.Contains(sql, "npc_package");
            StringAssert.Contains(sql, "630001");
        }

        [TestMethod]
        [DataRow(typeof(SqliteWorldContext))]
        [DataRow(typeof(MySqlWorldContext))]
        public void EveryWildernessTargetModelRetainsPr105AndItsExactMissionSchemaPhase(Type contextType)
        {
            using var context = PersistenceIntegrationTests.CreateContext(contextType, "unused");
            var assembly = context.GetService<IMigrationsAssembly>();
            // The snapshot is the model after every migration: what is dated after the Wilderness
            // migrations (the control point tables, and whatever follows them) is in it and not in
            // theirs. Each of them is held to the last one's target model, and the snapshot must
            // still have all of that.
            var snapshot = assembly.ModelSnapshot.Model;
            var latest = assembly.CreateMigration(assembly.Migrations[WildernessWorldBoundary],
                context.Database.ProviderName).TargetModel;
            var expectedEntities = latest.GetEntityTypes().Select(entity => entity.Name).ToArray();
            var expectedProperties = latest.GetEntityTypes().SelectMany(entity =>
                entity.GetProperties().Select(property => entity.Name + "." + property.Name)).ToArray();
            // The action kinds the Wilderness migrations end with (1..13); a kind let in by a later
            // migration (TakeDownField, 14) is in the snapshot's constraint and not in theirs.
            var finalConstraint = latest.FindEntityType("Rasa.Structures.World.MissionActionEntry")
                .FindCheckConstraint("CK_mission_action_kind_parameter_set").Sql;
            StringAssert.Contains(finalConstraint, "(kind IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13))");
            var migrations = assembly.Migrations.Where(entry =>
                entry.Key.StartsWith("20261104", StringComparison.Ordinal) && entry.Key != WreckCreatures)
                .OrderBy(entry => entry.Key).ToArray();

            Assert.AreEqual(17, migrations.Length);
            Assert.AreEqual(66, expectedEntities.Length);
            Assert.AreEqual(550, expectedProperties.Length);
            CollectionAssert.IsSubsetOf(expectedEntities, snapshot.GetEntityTypes().Select(entity => entity.Name).ToArray());
            CollectionAssert.IsSubsetOf(expectedProperties, snapshot.GetEntityTypes().SelectMany(entity =>
                entity.GetProperties().Select(property => entity.Name + "." + property.Name)).ToArray());
            for (var index = 0; index < migrations.Length; index++)
            {
                var migration = assembly.CreateMigration(migrations[index].Value, context.Database.ProviderName);
                var model = context.GetService<IModelRuntimeInitializer>().Initialize(migration.TargetModel, designTime: true);
                CollectionAssert.AreEquivalent(expectedEntities, model.GetEntityTypes().Select(entity => entity.Name).ToArray(),
                    migrations[index].Key);
                CollectionAssert.AreEquivalent(expectedProperties, model.GetEntityTypes().SelectMany(entity =>
                    entity.GetProperties().Select(property => entity.Name + "." + property.Name)).ToArray(),
                    migrations[index].Key);

                var category = model.FindEntityType("Rasa.Structures.World.MissionContentDefinitionEntry")
                    .FindProperty("CategoryId");
                Assert.AreEqual(index == 0 ? typeof(byte) : typeof(uint), category.ClrType, migrations[index].Key);
                var categoryType = index == 0 ? "tinyint(3)" : "int(11)";
                if (contextType == typeof(MySqlWorldContext))
                    categoryType += " unsigned";
                Assert.AreEqual(categoryType, category.GetColumnType(), migrations[index].Key);
                var constraint = model.FindEntityType("Rasa.Structures.World.MissionActionEntry")
                    .FindCheckConstraint("CK_mission_action_kind_parameter_set").Sql;
                Assert.AreEqual(index < 4 ? finalConstraint.Replace(
                    "(kind IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12, 13))",
                    "(kind IN (1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12))") : finalConstraint,
                    constraint, migrations[index].Key);
                var evidence = model.FindEntityType("Rasa.Structures.World.MissionEvidenceEntry")
                    .FindProperty("ReconstructionNote");
                Assert.AreEqual(index < 8 ? "varchar(256)" : "text", evidence.GetColumnType(), migrations[index].Key);
                Assert.AreEqual(typeof(uint), model.FindEntityType("Rasa.Structures.World.CreatureActionEntry")
                    .FindProperty("DamageType").ClrType, migrations[index].Key);
                Assert.AreEqual(typeof(double), model.FindEntityType("Rasa.Structures.World.SpawnPoolEntry")
                    .FindProperty("Radius").ClrType, migrations[index].Key);
            }
        }

        /// <summary>
        /// The Wilderness migrations leave the PR105 rows as they found them, going up and coming
        /// back down. What the rows are compared with is what they were when the Wilderness
        /// migrations were done (WildernessWorldBoundary), not the latest migration: a migration
        /// dated after them may change a PR105 row as content of its own - Family_abilities gives
        /// the Divide's Thrax Commander (530005) its thrax_kick in Action2 - and its Down puts the
        /// row back, so the row at the latest migration is not the one a rollback to PR105 comes
        /// back to.
        /// </summary>
        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void FreshAndExistingPr105WorldsPreserveUpstreamDataAndInstallWilderness(bool existingPr105)
        {
            WithDisposableWorld(context =>
            {
                var migrator = context.GetService<IMigrator>();
                string existingRows = null;
                if (existingPr105)
                {
                    migrator.Migrate(Pr105WorldBoundary);
                    Assert.AreEqual(Pr105WorldBoundary, context.Database.GetAppliedMigrations().Last());
                    existingRows = Pr105SeedRows(context);
                }

                migrator.Migrate(WildernessWorldBoundary);
                Assert.AreEqual(WildernessWorldBoundary, context.Database.GetAppliedMigrations().Last());
                var wildernessRows = Pr105SeedRows(context);
                if (existingRows != null)
                    Assert.AreEqual(existingRows, wildernessRows, "Wilderness must preserve PR105-owned World rows.");

                migrator.Migrate();
                AssertMergedWorld(context);
                var latestRows = Pr105SeedRows(context);

                migrator.Migrate(Pr105WorldBoundary);
                Assert.AreEqual(wildernessRows, Pr105SeedRows(context),
                    "Removing Wilderness must not delete or revert PR105 armor, Divide, or boss rows.");
                Assert.IsFalse(context.CreatureEntries.Any(row => row.Id >= 630001 && row.Id <= 630199));
                Assert.IsFalse(context.SpawnPoolEntries.Any(row => row.Id >= 630001 && row.Id <= 630199));

                migrator.Migrate();
                AssertMergedWorld(context);
                Assert.AreEqual(latestRows, Pr105SeedRows(context));
            });
        }

        private static void AssertMergedWorld(SqliteWorldContext context)
        {
            // The Wilderness migrations are applied, and so is everything dated after them.
            CollectionAssert.Contains(context.Database.GetAppliedMigrations().ToArray(), WildernessWorldBoundary);
            Assert.AreEqual(context.Database.GetMigrations().Last(), context.Database.GetAppliedMigrations().Last());
            Assert.IsFalse(context.Database.GetPendingMigrations().Any());

            var divide = context.CreatureEntries.AsNoTracking().Single(row => row.Id == 530001);
            Assert.AreEqual(20757U, divide.ClassId);
            Assert.AreEqual(0U, divide.Faction);
            Assert.AreEqual(15U, divide.Level);
            Assert.AreEqual(723U, divide.MaxHitPoints);
            Assert.AreEqual(70015U, divide.Action1);
            Assert.AreEqual(9, context.CreatureEntries.Count(row => row.Id >= 530001 && row.Id <= 530009));
            Assert.AreEqual(9, context.CreatureStatEntries.Count(row => row.Id >= 530001 && row.Id <= 530009));
            var divideStats = context.CreatureStatEntries.AsNoTracking().Single(row => row.Id == 530001);
            Assert.AreEqual(723, divideStats.Health);
            Assert.AreEqual(65, divideStats.Armor);
            var dividePools = context.SpawnPoolEntries.AsNoTracking()
                .Where(row => row.Id >= 530001 && row.Id <= 530079).ToArray();
            CollectionAssert.AreEquivalent(Enumerable.Range(530001, 79).Select(id => (uint)id).ToArray(),
                dividePools.Select(row => row.Id).ToArray());
            CollectionAssert.AreEquivalent(new uint[] { 1148, 1348, 1349, 1806 },
                dividePools.Select(row => row.MapContextId).Distinct().ToArray());
            Assert.AreEqual(1148U, dividePools.Single(row => row.Id == 530001).MapContextId);
            Assert.AreEqual(1349U, dividePools.Single(row => row.Id == 530070).MapContextId);

            var expectedCreatures = new uint[]
            {
                630001, 630010, 630040, 630043, 630046, 630070, 630071,
                630076, 630077, 630078, 630079, 630100, 630120, 630130
            };
            var creatures = context.CreatureEntries.AsNoTracking()
                .Where(row => row.Id >= 630001 && row.Id <= 630199).ToArray();
            CollectionAssert.AreEquivalent(expectedCreatures, creatures.Select(row => row.Id).ToArray());
            CollectionAssert.AreEquivalent(expectedCreatures, context.CreatureStatEntries.AsNoTracking()
                .Where(row => row.Id >= 630001 && row.Id <= 630199).Select(row => row.Id).ToArray());
            Assert.AreEqual(1U, creatures.Single(row => row.Id == 630001).Faction);
            Assert.AreEqual(600U, creatures.Single(row => row.Id == 630001).MaxHitPoints);
            Assert.AreEqual(630052U, creatures.Single(row => row.Id == 630046).Action1);
            Assert.AreEqual(630103U, creatures.Single(row => row.Id == 630100).Action1);
            CollectionAssert.AreEquivalent(new uint[] { 630052, 630103 }, context.CreatureActionEntries
                .Where(row => row.Id >= 630001 && row.Id <= 630199).Select(row => row.Id).ToArray());
            Assert.AreEqual(595U, context.NpcPackageEntries.Single(row => row.Id == 630130).PackageId);

            var expectedPools = new (uint Pool, uint Creature)[]
            {
                (630001, 630001), (630010, 630010),
                (630040, 630040), (630041, 630040), (630042, 630040),
                (630043, 630043), (630044, 630043), (630045, 630043),
                (630046, 630046), (630047, 630046), (630048, 630046),
                (630049, 630046), (630050, 630046), (630051, 630046),
                (630070, 630070), (630071, 630071), (630072, 630071),
                (630073, 630071), (630074, 630071),
                (630076, 630076), (630077, 630077), (630078, 630078), (630079, 630079),
                (630100, 630100), (630101, 630100), (630102, 630100),
                (630120, 630120), (630121, 630120), (630130, 630130)
            };
            var pools = context.SpawnPoolEntries.AsNoTracking()
                .Where(row => row.Id >= 630001 && row.Id <= 630199).ToDictionary(row => row.Id);
            CollectionAssert.AreEquivalent(expectedPools.Select(row => row.Pool).ToArray(), pools.Keys.ToArray());
            foreach (var (poolId, creatureId) in expectedPools)
            {
                Assert.AreEqual(1220U, pools[poolId].MapContextId, $"Mission pool {poolId} must stay in Wilderness.");
                Assert.AreEqual(creatureId, pools[poolId].Creature1Id);
                // Solis owns a ranger per assignment; its old shared pool must stay retired.
                var count = (byte)(poolId == WildernessOpeningWorldV1.RangerSpawnId ? 0 : 1);
                Assert.AreEqual(count, pools[poolId].Creature1MinCount, $"Pool {poolId}");
                Assert.AreEqual(count, pools[poolId].Creature1MaxCount, $"Pool {poolId}");
                if (poolId == WildernessOpeningWorldV1.RangerSpawnId)
                    Assert.AreEqual((byte)Rasa.Managers.SpawnPoolManager.ModeScripted, pools[poolId].Mode);
            }

            var expectedMissions = WildernessMissionCases.All
                .Where(row => row.Disposition == WildernessDisposition.OutdoorRelease)
                .Select(row => row.MissionId).Concat(WildernessMissionCases.ProtectedBootcampMissionIds)
                .Concat(LaterMissions).ToArray();
            var enabled = context.MissionContentDefinitionEntries.AsNoTracking().Where(row => row.Enabled).ToArray();
            Assert.AreEqual(69 + LaterMissions.Length, enabled.Length);
            CollectionAssert.AreEquivalent(expectedMissions, enabled.Select(row => row.MissionId).ToArray());
            Assert.IsTrue(enabled.Where(row => row.ContentRevision == WildernessMissionCases.ContentRevision)
                .All(row => row.CategoryId == 10000044));
            Assert.AreEqual<uint?>(630070U, enabled.Single(row => row.MissionId == 666).GiverId);
            Assert.IsTrue(context.MissionActionEntries.Any(row => (byte)row.Kind == 13));
            Assert.AreEqual("TEXT", context.Database.SqlQueryRaw<string>(
                "SELECT type AS Value FROM pragma_table_info('mission_evidence') WHERE name = 'reconstruction_note'")
                .Single().ToUpperInvariant());

            var expectedArmor = new (uint Template, int Value)[]
            {
                (20250, 71), (35486, 95), (26996, 54), (20697, 118), (20399, 47),
                (20846, 142), (20548, 95), (36083, 189), (12827, 91), (12855, 61),
                (11567, 84), (11568, 139), (12887, 188), (12831, 141), (12943, 281),
                (12915, 234), (13388, 250), (35784, 126), (35933, 158),
                (13744, 167), (28692, 67), (13739, 100),
                (13126, 47), (13156, 59), (13186, 70)
            };
            var templateIds = expectedArmor.Select(row => row.Template).ToArray();
            var armor = context.ItemTemplateArmorEntries.AsNoTracking()
                .Where(row => templateIds.Contains(row.Id)).ToDictionary(row => row.Id, row => row.ArmorValue);
            CollectionAssert.AreEquivalent(templateIds, armor.Keys.ToArray());
            foreach (var (template, value) in expectedArmor)
                Assert.AreEqual(value, armor[template], $"Template {template} must retain PR105's class-sourced armor.");
        }

        private static string Pr105SeedRows(SqliteWorldContext context) => JsonSerializer.Serialize(new
        {
            DivideCreatures = context.CreatureEntries.AsNoTracking()
                .Where(row => row.Id >= 530001 && row.Id <= 530009).OrderBy(row => row.Id).ToArray(),
            DivideStats = context.CreatureStatEntries.AsNoTracking()
                .Where(row => row.Id >= 530001 && row.Id <= 530009).OrderBy(row => row.Id).ToArray(),
            DividePools = context.SpawnPoolEntries.AsNoTracking()
                .Where(row => row.Id >= 530001 && row.Id <= 530079).OrderBy(row => row.Id).ToArray(),
            WildernessPools = context.SpawnPoolEntries.AsNoTracking()
                .Where(row => row.Id >= 580001 && row.Id <= 580075).OrderBy(row => row.Id).ToArray(),
            MovedBosses = context.SpawnPoolEntries.AsNoTracking()
                .Where(row => row.Id == 520020 || row.Id == 520023 || row.Id == 520038 ||
                    row.Id == 520048 || row.Id == 520062).OrderBy(row => row.Id).ToArray(),
            Armor = context.ItemTemplateArmorEntries.AsNoTracking().OrderBy(row => row.Id).ToArray()
        });

        private static void WithDisposableWorld(Action<SqliteWorldContext> action)
        {
            var directory = Path.Combine(AppContext.BaseDirectory, "TestDatabases", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            try
            {
                using var context = (SqliteWorldContext)PersistenceIntegrationTests.CreateContext(
                    typeof(SqliteWorldContext), Path.Combine(directory, "world"));
                action(context);
            }
            finally
            {
                Microsoft.Data.Sqlite.SqliteConnection.ClearAllPools();
                Directory.Delete(directory, true);
            }
        }

        [TestMethod]
        public void AuthoringFixtureLoadsAdditionalDataThroughTheRealCatalog()
        {
            using var harness = WildernessRuntimeTestHarness.Create(migration =>
                migration.UpdateData("mission_content_definition",
                    new[] { "mission_id", "content_revision" },
                    new object[] { 1407U, "wilderness_1_16_5" },
                    "comment", "Additional authoring fixture data"));
            Assert.AreEqual("Additional authoring fixture data", harness.Manager.LoadedMissions[1407].Name);
            Assert.IsTrue(harness.Manager.LoadedMissions[1407].IsOperational);
            Assert.AreEqual(10000044U, harness.Manager.LoadedMissions[1407].CategoryId);
        }

        [TestMethod]
        public void AuthoringFixturePreservesLiteralBracesInProviderGeneratedSql()
        {
            using var harness = WildernessRuntimeTestHarness.Create(migration =>
                migration.UpdateData("mission_content_definition",
                    new[] { "mission_id", "content_revision" },
                    new object[] { 1407U, "wilderness_1_16_5" },
                    "comment", "Literal {scene} braces, not format arguments"));

            Assert.AreEqual("Literal {scene} braces, not format arguments",
                harness.Manager.LoadedMissions[1407].Name);
        }

        [TestMethod]
        public void FirstHubMigrationsEnableExactlyBootcampAndTheFourOpeningMissions()
        {
            using var harness = WildernessRuntimeTestHarness.Create(
                targetWorldMigration: "20261104000200_WildernessAliaOpening");
            CollectionAssert.AreEquivalent(
                new uint[] { 1990, 1992, 1994, 1995, 2005, 1407, 1069, 479, 1449 },
                harness.World.MissionContentDefinitionEntries.Where(entry => entry.Enabled)
                    .Select(entry => entry.MissionId).ToArray());
        }

        [TestMethod]
        public void AliaBranchDataDownRemovesOnlyItsOwnDependencyGraph()
        {
            using var harness = WildernessRuntimeTestHarness.Create(migration =>
            {
                WildernessAliaBranchesV1.Up(migration);
                WildernessAliaBranchesV1.Down(migration);
            }, targetWorldMigration: "20261104000700_WildernessSpawnStatistics");

            CollectionAssert.AreEquivalent(
                new uint[] { 1990, 1992, 1994, 1995, 2005, 1407, 1069, 479, 1449 },
                harness.World.MissionContentDefinitionEntries.Where(entry => entry.Enabled)
                    .Select(entry => entry.MissionId).ToArray());
            Assert.IsTrue(harness.Manager.LoadedMissions[1407].IsOperational);
            Assert.IsTrue(harness.Manager.LoadedMissions[1449].IsOperational);
        }

        [TestMethod]
        public void WaveBProvidersActivateInOrderWithoutChangingTheWaveABoundary()
        {
            using var harness = WildernessRuntimeTestHarness.Create(
                targetWorldMigration: "20261104001100_WildernessLandingZone");
            var expected = harness.World.MissionContentDefinitionEntries.AsNoTracking()
                .Where(entry => entry.Enabled).Select(entry => entry.MissionId).ToHashSet();
            Assert.AreEqual(44, expected.Count);
            foreach (var (migration, missions) in new[]
            {
                ("WildernessTwinPillars", new uint[] { 442, 444, 623, 791, 570, 574, 912, 1634, 1635, 908 }),
                ("WildernessRanjaGorge", new uint[] { 425, 679, 451, 697, 860, 758, 787, 769 }),
                ("WildernessDaghdasUrn", new uint[] { 696, 682, 695, 698, 700, 820, 701 })
            })
            {
                harness.World.GetService<IMigrator>().Migrate(migration);
                Assert.IsFalse(harness.Manager.LoadMissions().BlocksReadiness);
                expected.UnionWith(missions);
                CollectionAssert.AreEquivalent(expected.ToArray(),
                    harness.World.MissionContentDefinitionEntries.AsNoTracking()
                        .Where(entry => entry.Enabled).Select(entry => entry.MissionId).ToArray());
                Assert.IsTrue(expected.All(id => harness.Manager.LoadedMissions[id].IsOperational),
                    $"{migration} must activate complete operational content, not just enabled rows.");
            }
            Assert.AreEqual(69, expected.Count);
            harness.World.Initialize();
            // Everything dated after the Wilderness migrations: the battlefields' missions, the
            // Ojasa hive's, the Caves of Donn's, the Devil's Den's, Pravus Research's, Torcastra's,
            // Minos Caverns' and Timora Mines' come with it.
            expected.UnionWith(LaterMissions);
            CollectionAssert.AreEquivalent(expected.ToArray(),
                harness.World.MissionContentDefinitionEntries.AsNoTracking()
                    .Where(entry => entry.Enabled).Select(entry => entry.MissionId).ToArray());
            Assert.IsFalse(harness.World.Database.GetPendingMigrations().Any());
        }

        [TestMethod]
        public void EvidenceCapacityPreservesFreshW1UpgradesAndEveryAuthoredNoteAcrossRollback()
        {
            using var harness = WildernessRuntimeTestHarness.Create(
                targetWorldMigration: "20261104000200_WildernessAliaOpening");
            var opening = EvidenceRows(harness);
            harness.World.GetService<IMigrator>().Migrate("WildernessAliaBranches");
            var waveA = EvidenceRows(harness);
            CollectionAssert.IsSubsetOf(opening, waveA);
            Assert.IsTrue(harness.World.MissionEvidenceEntries.AsNoTracking()
                .AsEnumerable().Any(entry => entry.ReconstructionNote.Length > 256));

            harness.World.Initialize();
            var latest = EvidenceRows(harness);
            CollectionAssert.IsSubsetOf(waveA, latest);
            Assert.AreEqual("TEXT", EvidenceColumnType(harness).ToUpperInvariant());
            harness.World.GetService<IMigrator>().Migrate("WildernessDaghdasUrn");
            CollectionAssert.AreEqual(latest, EvidenceRows(harness));
            Assert.AreEqual("TEXT", EvidenceColumnType(harness).ToUpperInvariant());
            harness.World.GetService<IMigrator>().Migrate("WildernessAliaOpening");
            CollectionAssert.AreEqual(opening, EvidenceRows(harness));
            harness.World.Initialize();
            CollectionAssert.AreEqual(latest, EvidenceRows(harness));
        }

        [TestMethod]
        public void HoldCaptivePierreOnlyMakesHerEncounterManualCombatAndRollsBackToTheSeededScene()
        {
            const string before = "20261116000000_Wilderness_targets_kill_rules";
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: before);
            string Scene(uint mission) => harness.World.Set<Rasa.Structures.World.MissionSceneBindingEntry>().AsNoTracking()
                .Single(row => row.MissionId == mission && row.ContentRevision == WildernessMissionDataV1.Revision).Bindings;
            string[] Others() => harness.World.Set<Rasa.Structures.World.MissionSceneBindingEntry>().AsNoTracking()
                .Where(row => row.MissionId != 666).OrderBy(row => row.MissionId).ThenBy(row => row.ContentRevision)
                .AsEnumerable().Select(row => $"{row.MissionId}/{row.ContentRevision}/{row.ScriptKey}/{row.StateVersion}/{row.Bindings}").ToArray();
            var seeded = Scene(666);
            var others = Others();
            var seededEncounter = JsonSerializer.Deserialize<MissionSceneDefinition>(seeded, MissionContentCodec.Options).PublicEncounter;
            Assert.IsFalse(seededEncounter.ManualCombat);
            Assert.IsFalse(seeded.Contains("manualCombat"));
            const string hold = "20261117000000_Hold_captive_pierre";
            Assert.AreEqual(hold, harness.World.Database.GetPendingMigrations().First());

            // That migration alone: the ones after it have their own bindings to write.
            harness.World.GetService<IMigrator>().Migrate(hold);

            var held = Scene(666);
            Assert.AreEqual(seededEncounter with { ManualCombat = true },
                JsonSerializer.Deserialize<MissionSceneDefinition>(held, MissionContentCodec.Options).PublicEncounter);
            Assert.AreEqual(seeded, held.Replace(",\"manualCombat\":true", ""),
                "Nothing of the scene but the encounter's combat gate may change.");
            CollectionAssert.AreEqual(others, Others());

            harness.World.GetService<IMigrator>().Migrate(before);

            Assert.AreEqual(seeded, Scene(666));
            CollectionAssert.AreEqual(others, Others());
        }

        [TestMethod]
        public void ForwardCapacityMigrationPreservesAnAlreadyAppliedLateSchema()
        {
            using var harness = WildernessRuntimeTestHarness.Create(
                targetWorldMigration: "20261104001500_WildernessDaghdasUrn");
            var original = EvidenceRows(harness);
            var assembly = harness.World.GetService<IMigrationsAssembly>();
            var prior = assembly.CreateMigration(assembly.Migrations["20261104001500_WildernessDaghdasUrn"],
                harness.World.Database.ProviderName);
            var legacy = new MigrationBuilder(harness.World.Database.ProviderName);
            legacy.AlterColumn<string>("reconstruction_note", "mission_evidence",
                type: "varchar(256)", nullable: false, oldClrType: typeof(string), oldType: "text");
            // SQLite rebuilds from the target model, so the legacy fixture needs its own narrow-column model.
            var legacySnapshot = (ModelSnapshot)Activator.CreateInstance(assembly.ModelSnapshot.GetType(), nonPublic: true);
            var legacyDefinition = (IMutableModel)legacySnapshot.Model;
            legacyDefinition.FindEntityType("Rasa.Structures.World.MissionEvidenceEntry")
                .FindProperty("ReconstructionNote").SetColumnType("varchar(256)");
            var legacyModel = harness.World.GetService<IModelRuntimeInitializer>()
                .Initialize(legacyDefinition.FinalizeModel(), designTime: true);
            Assert.AreEqual("text", prior.TargetModel.FindEntityType("Rasa.Structures.World.MissionEvidenceEntry")
                .FindProperty("ReconstructionNote").GetColumnType(),
                "Constructing the legacy fixture must not change the real Daghda target model.");
            var commands = harness.World.GetService<IMigrationsSqlGenerator>().Generate(legacy.Operations, legacyModel);
            harness.World.Database.OpenConnection();
            try
            {
                foreach (var command in commands)
                    harness.World.Database.ExecuteSqlRaw(command.CommandText);
            }
            finally
            {
                harness.World.Database.CloseConnection();
            }
            Assert.AreEqual("VARCHAR(256)", EvidenceColumnType(harness).ToUpperInvariant());
            CollectionAssert.AreEqual(original, EvidenceRows(harness));
            // The one Wilderness migration left, and then what is dated after them.
            var pending = harness.World.Database.GetPendingMigrations().ToArray();
            Assert.AreEqual(WildernessWorldBoundary, pending[0]);
            Assert.IsTrue(pending.Skip(1).All(id => string.CompareOrdinal(id, WildernessWorldBoundary) > 0));
            Assert.IsTrue(pending.Any(id => id.EndsWith("_Wilderness_indicators_without_client_names", StringComparison.Ordinal)));

            harness.World.Initialize();

            Assert.AreEqual("TEXT", EvidenceColumnType(harness).ToUpperInvariant());
            CollectionAssert.AreEqual(original, EvidenceRows(harness));
            Assert.IsFalse(harness.World.Database.GetPendingMigrations().Any());
            harness.World.Initialize();
            CollectionAssert.AreEqual(original, EvidenceRows(harness));
        }

        [TestMethod]
        public void GeneratedSqliteUpgradeAndRollbackScriptsPreserveEvidenceThroughTableRebuilds()
        {
            const string openingMigration = "20261104000200_WildernessAliaOpening";
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: openingMigration);
            var migrator = harness.World.GetService<IMigrator>();
            var latestMigration = harness.World.Database.GetMigrations().Last();
            var opening = EvidenceRows(harness);
            var up = migrator.GenerateScript(openingMigration, latestMigration);
            var down = migrator.GenerateScript(latestMigration, openingMigration);

            Execute(up);

            var latest = EvidenceRows(harness);
            CollectionAssert.IsSubsetOf(opening, latest);
            Assert.AreEqual(69 + LaterMissions.Length,
                harness.World.MissionContentDefinitionEntries.Count(entry => entry.Enabled));
            Assert.AreEqual("TEXT", EvidenceColumnType(harness).ToUpperInvariant());
            // A deployed world upgrade restarts the mission runtime; it is not a live removal
            // of public encounter declarations from the previous runtime.
            var restarted = harness.CreateFreshMissionApplication();
            Assert.IsFalse(restarted.LoadMissions().BlocksReadiness);
            Assert.IsFalse(harness.World.Database.GetPendingMigrations().Any());

            Execute(down);

            CollectionAssert.AreEqual(opening, EvidenceRows(harness));
            Assert.AreEqual(9, harness.World.MissionContentDefinitionEntries.Count(entry => entry.Enabled));
            Assert.AreEqual(openingMigration, harness.World.Database.GetAppliedMigrations().Last());
            Execute(up);
            CollectionAssert.AreEqual(latest, EvidenceRows(harness));
            Assert.IsFalse(harness.World.Database.GetPendingMigrations().Any());

            void Execute(string script)
            {
                harness.World.Database.OpenConnection();
                try
                {
                    using var command = harness.World.Database.GetDbConnection().CreateCommand();
                    command.CommandText = script;
                    command.ExecuteNonQuery();
                }
                finally
                {
                    harness.World.Database.CloseConnection();
                }
            }
        }

        /// <summary>
        /// The evidence of Bootcamp and the Wilderness missions. The battlefields' missions, the
        /// Ojasa hive's, the Caves of Donn's, the Devil's Den's, Pravus Research's, Torcastra's,
        /// Minos Caverns', Crater Lake's, the Energy Weapon Center's, Timora Mines', Magma Caverns', Warnet Caverns', the Kardash Atta Colony's, the Phanin Research Facility's, the Brann Water Refinery's, the Treeback Camp's, Tahrendra Base's, Purgas Station's, Guardian Prominence's, the Bane Conscription Facility's and the Plateau's have theirs from migrations dated after these, which come and go with a
        /// rollback to one of them.
        /// </summary>
        private static string[] EvidenceRows(WildernessRuntimeTestHarness harness) =>
            harness.World.MissionEvidenceEntries.AsNoTracking().AsEnumerable()
                .Where(entry => entry.ContentRevision != TargetsOfOpportunitySeed.Revision &&
                    entry.ContentRevision != OjasaHiveContent.Revision && entry.ContentRevision != CavesOfDonnContent.Revision &&
                    entry.ContentRevision != DevilsDenContent.Revision && entry.ContentRevision != PravusResearchContent.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Torcastra.TorcastraMissionsV1.Revision &&
                    entry.ContentRevision != MinosCavernsMissions.Revision && entry.ContentRevision != CraterLakeContent.Revision &&
                    entry.ContentRevision != EnergyWeaponCenterContent.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Timora.TimoraMinesMissionsV1.Revision &&
                    entry.ContentRevision != MagmaCavernsContent.Revision &&
                    entry.ContentRevision != WarnetCavernsMissions.Revision &&
                    entry.ContentRevision != KardashAttaColonyContent.Revision &&
                    entry.ContentRevision != PhaninResearchContent.Revision &&
                    entry.ContentRevision != BrannWaterRefineryContent.Revision &&
                    entry.ContentRevision != TreebackCampContent.Revision &&
                    entry.ContentRevision != TahrendraBaseContent.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Purgas.PurgasStationMissionsV1.Revision &&
                    entry.ContentRevision != GuardianProminenceContent.Revision &&
                    entry.ContentRevision != ConscriptionFacilityContent.Revision &&
                    entry.ContentRevision != PlateauMissionDataV1.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Pools.PoolsMissionDataV1.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Marshes.MarshesMissionDataV1.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Crucible.CrucibleMissionDataV1.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Ashen.AshenMissionDataV1.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Thunderhead.ThunderheadMissionDataV1.Revision &&
                    entry.ContentRevision != Rasa.Services.Preloader.Missions.Abyss.AbyssMissionDataV1.Revision)
                // Wilderness_reward_consumables and Wilderness_reward_modules, dated after the
                // Wilderness migrations, add their own.
                .Where(entry => entry.SourceUri != "repository:WildernessRewardConsumables" &&
                    entry.SourceUri != "repository:WildernessRewardModules")
                .OrderBy(entry => entry.MissionId).ThenBy(entry => entry.ContentRevision).ThenBy(entry => entry.EvidenceId)
                .Select(entry => JsonSerializer.Serialize(new
                {
                    entry.MissionId, entry.ContentRevision, entry.EvidenceId, entry.OwnerKind, entry.OwnerId,
                    entry.SourceKind, entry.SourceUri, entry.LocalClientPath, entry.Confidence, entry.ReconstructionNote
                })).ToArray();

        [TestMethod]
        public void OnlyIndicatorsKeyedByTheClientsIdsAreSentWithAName()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            // The Ojasa hive's, the Caves of Donn's, the Devil's Den's, Pravus Research's and
            // Torcastra's are keyed by the client's ids where it has one (OjasaHiveTests,
            // CavesOfDonnTests, DevilsDenTests, PravusResearchTests, TorcastraPrisonTests). Minos
            // Caverns' too (MinosCavernsMissionsTests), Crater Lake's (CraterLakeTests), the Energy
            // Weapon Center's (EnergyWeaponCenterTests), Timora Mines' (TimoraMinesTests), Magma Caverns'
            // (MagmaCavernsTests), Warnet Caverns' (WarnetCavernsTests), the Kardash Atta Colony's
            // (KardashAttaColonyTests), the Phanin Research Facility's (PhaninResearchTests), the Brann Water
            // Refinery's (BrannWaterRefineryTests), the Treeback Camp's (TreebackCampTests), Tahrendra Base's
            // (TahrendraBaseTests), Purgas Station's (PurgasStationTests, PurgasStationDepthsTests),
            // Guardian Prominence's (GuardianProminenceTests) and the Bane Conscription Facility's (ConscriptionFacilityTests).
            var rows = harness.World.MissionIndicatorEntries.AsNoTracking().AsEnumerable()
                .Where(row => row.ContentRevision != OjasaHiveContent.Revision && row.ContentRevision != CavesOfDonnContent.Revision &&
                    row.ContentRevision != DevilsDenContent.Revision && row.ContentRevision != PravusResearchContent.Revision &&
                    row.ContentRevision != Rasa.Services.Preloader.Missions.Torcastra.TorcastraMissionsV1.Revision &&
                    row.ContentRevision != MinosCavernsMissions.Revision && row.ContentRevision != CraterLakeContent.Revision &&
                    row.ContentRevision != EnergyWeaponCenterContent.Revision &&
                    row.ContentRevision != Rasa.Services.Preloader.Missions.Timora.TimoraMinesMissionsV1.Revision &&
                    row.ContentRevision != MagmaCavernsContent.Revision &&
                    row.ContentRevision != WarnetCavernsMissions.Revision &&
                    row.ContentRevision != KardashAttaColonyContent.Revision &&
                    row.ContentRevision != PhaninResearchContent.Revision &&
                    row.ContentRevision != BrannWaterRefineryContent.Revision &&
                    row.ContentRevision != TreebackCampContent.Revision &&
                    row.ContentRevision != TahrendraBaseContent.Revision &&
                    row.ContentRevision != Rasa.Services.Preloader.Missions.Purgas.PurgasStationMissionsV1.Revision &&
                    row.ContentRevision != GuardianProminenceContent.Revision &&
                    row.ContentRevision != ConscriptionFacilityContent.Revision).ToArray();
            var bootcamp = rows.Where(row => row.ContentRevision == "deployment_11").ToArray();
            var wilderness = rows.Where(row => row.ContentRevision == WildernessMissionDataV1.Revision).ToArray();
            var plateau = rows.Where(row => row.ContentRevision == PlateauMissionDataV1.Revision).ToArray();
            var pools = rows.Where(row => row.ContentRevision == Rasa.Services.Preloader.Missions.Pools.PoolsMissionDataV1.Revision).ToArray();
            var marshes = rows.Where(row => row.ContentRevision == Rasa.Services.Preloader.Missions.Marshes.MarshesMissionDataV1.Revision).ToArray();
            // Echoes in the Sand (1736), an Ashen Desert mission on the Crucible's revision (the 1218 chain): counted with Ashen's.
            bool Echoes(Rasa.Structures.World.MissionIndicatorEntry row) => row.ContentRevision == Rasa.Services.Preloader.Missions.Crucible.CrucibleMissionDataV1.Revision &&
                Rasa.Test.Missions.Ashen.AshenMissionTests.OnCrucibleRevision.Contains(row.MissionId);
            var crucible = rows.Where(row => row.ContentRevision == Rasa.Services.Preloader.Missions.Crucible.CrucibleMissionDataV1.Revision && !Echoes(row)).ToArray();
            var ashen = rows.Where(row => row.ContentRevision == Rasa.Services.Preloader.Missions.Ashen.AshenMissionDataV1.Revision || Echoes(row)).ToArray();
            var thunderhead = rows.Where(row => row.ContentRevision == Rasa.Services.Preloader.Missions.Thunderhead.ThunderheadMissionDataV1.Revision).ToArray();
            var abyss = rows.Where(row => row.ContentRevision == Rasa.Services.Preloader.Missions.Abyss.AbyssMissionDataV1.Revision).ToArray();

            Assert.AreEqual(12, bootcamp.Length);
            // 97 from the Wilderness migrations, and Kill Proctor Fulgor's (427/6) from
            // Wilderness_fulgor_indicator, dated after them.
            Assert.AreEqual(98, wilderness.Length);
            Assert.AreEqual(PlateauMissionTests.Indicators, plateau.Length);
            Assert.AreEqual(Rasa.Test.Missions.Pools.PoolsMissionTests.Indicators, pools.Length);
            Assert.AreEqual(Rasa.Test.Missions.Marshes.MarshesMissionTests.Indicators, marshes.Length);
            Assert.AreEqual(Rasa.Test.Missions.Crucible.CrucibleMissionTests.Indicators, crucible.Length);
            Assert.AreEqual(Rasa.Test.Missions.Ashen.AshenMissionTests.Indicators + Rasa.Test.Missions.Ashen.AshenMissionTests.EchoesIndicators +
                Rasa.Test.Missions.Ashen.AshenMissionTests.CavernsIndicators + Rasa.Test.Missions.Ashen.AshenMissionTests.OutpostIndicators +
                Rasa.Test.Missions.Ashen.AshenMissionTests.HiveIndicators, ashen.Length);
            Assert.AreEqual(Rasa.Test.Missions.Thunderhead.ThunderheadMissionTests.Indicators, thunderhead.Length);
            Assert.AreEqual(Rasa.Test.Missions.Abyss.AbyssMissionTests.Indicators, abyss.Length);
            Assert.AreEqual(rows.Length, bootcamp.Length + wilderness.Length + plateau.Length + pools.Length + marshes.Length + crucible.Length + ashen.Length +
                thunderhead.Length + abyss.Length);
            // Bootcamp's keys are missionobjectiveindicatorlanguage ids: 430 "Eloh Approach" to 439
            // "Cave-in Location".
            foreach (var row in bootcamp)
                Assert.IsTrue(row.IndicatorId >= 430 && row.IndicatorId <= 439,
                    $"mission {row.MissionId} objective {row.ObjectiveId} indicator {row.IndicatorId}");
            // The Wilderness rows were keyed 1, 2, 3.. within a mission; as client ids those are other
            // missions' names (1 "Bane Base", 3 "Possible Food Crate Location"). A Wilderness
            // indicator that is to carry a client name is keyed by that name's id, below UnnamedFrom.
            // The client has no names for the Plateau missions' indicators either. The Marshes' are keyed above
            // UnnamedFrom but for those keyed by the client's names: What's that Gas?'s fern marker 5 "Calla Ferns", the
            // harvester fields' 106 "Bane Harvester" and Beware: Buried Gas Lines' 138 "Pipeline Supply Point"
            // (MarshesMissionTests.NamedMarker).
            // The Crucible's are all keyed above UnnamedFrom: the client has no names for them. Ashen Desert's too, but Eyes on
            // the Ground's five beacon points 155-159 "Atta Beacon Point 1" .. "5" (AshenMissionTests.NamedMarker).
            foreach (var row in wilderness.Concat(plateau).Concat(pools).Concat(crucible)
                .Concat(ashen.Where(row => Rasa.Test.Missions.Ashen.AshenMissionTests.NamedMarker(row.MissionId, row.ObjectiveId) == null))
                .Concat(marshes.Where(row => Rasa.Test.Missions.Marshes.MarshesMissionTests.NamedMarker(row.MissionId, row.ObjectiveId) == null))
                // Ligo Thunderhead's too, but Spy On Something's four monitors 262-265 "Surveillance Monitor 'L'" .. "'O'", Tracking
                // Anklets' 148 "Dead Brann Soldier", Scientific Salvage's 388 "Downed Dropship", Core of the Problem's 149 "Brann
                // Terminal", Cleaning Crew's 268 "Brimstone Water Treatment Facility", Warped Waypoint's 321 "Broken Console" and Tough
                // Translating's 384 "Eloh Chamber"; set 5's Up and Atta 'em 269-273 (Tiamox, the four checkpoints), Atta Standstill's
                // 286 "Atta Collector" and 287 "Conscription Transport Terminal", Taking the Pills' 398-402 "Pillbox Alpha" .. "Lima"; set 6's
                // 198 "Bane Communications Center" and 207 "Medic Lacey" (1391, 1578), 208 "Thrax Lieutenant" (1415), 206 "Quasso
                // Station Prison" (1454); set 7's 210 "Bane Landing Pad" (1411), 199/200 "Juggernaut Warehouse 01/02" (1412), 202-205
                // "Bane Stasis Room 01-04" (1413), 206 and 207 (1414) beside their unnamed markers; set 8's 123 "Queen Chamber" (1424),
                // 243 "Bane Generator" (1425's generators, 1427's six teleporters) beside their unnamed markers; set 9's 151 and 154 (the
                // hammer consoles), 97 and 332 "Power Conduit" (1764) beside their unnamed markers.
                .Concat(thunderhead.Where(row => (row.MissionId != 1562 || row.ObjectiveId == 2) &&
                    (row.MissionId, row.ObjectiveId) is not (1225, 1) and not (1884, 2) and not (1228, 1) and not (1570, 3) and not (1571, 2)
                    and not (1882, 9) && row.MissionId != 1575 && (row.MissionId != 1574 || row.ObjectiveId == 3) && (row.MissionId != 1886 || row.ObjectiveId == 2) &&
                    (row.MissionId, row.ObjectiveId) is not (1391, 4) and not (1391, 5) and not (1578, 4) and not (1578, 5) and not (1415, 1) and not (1454, 1)
                    && !(row.MissionId is 1411 or 1412 or 1413 or 1414 or 1424 or 1425 or 1427 or 1764 && row.IndicatorId < Rasa.Structures.MissionIndicator.UnnamedFrom)))
                // Native names for the gauges, Nyogthu's lair and Dybukkar generators.
                .Concat(abyss.Where(row => (row.MissionId, row.IndicatorId) is not (1506, 239) and not (1343, 233) &&
                    (row.MissionId != 1511 || row.IndicatorId != 255 + row.ObjectiveId))))
                Assert.IsTrue(row.IndicatorId > Rasa.Structures.MissionIndicator.UnnamedFrom,
                    $"mission {row.MissionId} objective {row.ObjectiveId} indicator {row.IndicatorId}");

            Assert.IsFalse(harness.Manager.LoadMissions().BlocksReadiness);
        }

        [TestMethod]
        public void UnnamedIndicatorKeysRollBackToTheirWildernessKeysAndForwardAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var migrator = harness.World.GetService<IMigrator>();
            var latest = IndicatorRows(harness);

            migrator.Migrate(WildernessWorldBoundary);

            var rolledBack = harness.World.MissionIndicatorEntries.AsNoTracking()
                .Where(row => row.ContentRevision == WildernessMissionDataV1.Revision).ToArray();
            Assert.AreEqual(97, rolledBack.Length);
            Assert.IsTrue(rolledBack.All(row => row.IndicatorId >= 1 && row.IndicatorId <= 12));
            Assert.AreEqual(4, rolledBack.Count(row => row.MissionId == 430 && row.IndicatorId == row.ObjectiveId));

            migrator.Migrate();
            migrator.Migrate();

            CollectionAssert.AreEqual(latest, IndicatorRows(harness));
            Assert.IsFalse(harness.World.Database.GetPendingMigrations().Any());
        }

        private static string[] IndicatorRows(WildernessRuntimeTestHarness harness) =>
            harness.World.MissionIndicatorEntries.AsNoTracking().AsEnumerable()
                .OrderBy(row => row.MissionId).ThenBy(row => row.ContentRevision, StringComparer.Ordinal)
                .ThenBy(row => row.ObjectiveId).ThenBy(row => row.IndicatorId)
                .Select(row => JsonSerializer.Serialize(new
                {
                    row.MissionId, row.ContentRevision, row.ObjectiveId, row.IndicatorId,
                    row.Requirement, row.PosX, row.PosY, row.PosZ, row.Radius, row.Show3DEffect, row.Comment
                })).ToArray();

        private static string EvidenceColumnType(WildernessRuntimeTestHarness harness) =>
            harness.World.Database.SqlQueryRaw<string>(
                "SELECT type AS Value FROM pragma_table_info('mission_evidence') WHERE name = 'reconstruction_note'").Single();

        [TestMethod]
        [DataRow(false)]
        [DataRow(true)]
        public void AbsentProgressMetadataDoesNotRewriteFrozenBootcampScenePayloads(bool useContentCodec)
        {
            var json = JsonSerializer.Serialize(BootcampMissionDataV1.Mission1990(),
                useContentCodec ? MissionContentCodec.Options : null);
            using var document = JsonDocument.Parse(json);
            foreach (var name in new[]
            {
                "ObjectiveAggregations", "objectiveAggregations",
                "HiddenObjectiveIds", "hiddenObjectiveIds",
                "ExistingFactObjectiveIds", "existingFactObjectiveIds"
            })
                Assert.IsFalse(document.RootElement.TryGetProperty(name, out _),
                    $"Default metadata {name} changes the output of a previously fixed migration.");
        }
    }
}
