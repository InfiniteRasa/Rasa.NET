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
using Rasa.Structures;
using Rasa.Structures.Char;
using Rasa.Structures.World;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Pools
{
    using A = Rasa.Services.Preloader.Missions.Pools.PoolsLamnaArmoryNpcsV1;
    using L = Rasa.Services.Preloader.LamnaArmoryContent;
    using O = Rasa.Services.Preloader.Missions.Pools.PoolsOperationOverlordV1;

    /// <summary>
    /// The Lamna Armory built out (LamnaArmoryContent, LamnaArmory): its garrison in every room on the
    /// walkthrough's way, the laser gate on the north passage and the Level 1 terminal that opens it, the
    /// Overlord's laser door, Vanduahl and his Kael in their chamber, Kwel staying dead, the Lamna Security
    /// Cards, Herring as a blue-tinted Brann, the stasis chamber, and the launchers and the crate outside.
    /// Operation Overlord played through to Vanduahl's death is PoolsLamnaArmoryTests'.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class LamnaArmoryTests
    {
        private const string Migration = "20271210000000_Lamna_armory_garrison", Previous = "20271209000000_Ustor_yard_bane";
        private const string ArmoryMap = "adv_foreas_valverde_pools_test_weapons_center", PoolsMap = "adv_foreas_valverde_pools";

        /// <summary>Gaite's command room and the Operations Overlook, which a ramp from it climbs to: the givers' side.</summary>
        private static readonly uint[] BeforeTheGate = { 789101, 789109 };

        private static readonly Vector3 Door = new((float)A.DoorArrival.X, (float)A.DoorArrival.Y, (float)A.DoorArrival.Z);

        [TestInitialize]
        public void Clean() => LamnaArmory.Reset();

        [TestCleanup]
        public void Restore() => LamnaArmory.Reset();

        /// <summary>
        /// Two or three Bane of levels 33 to 36 in every room on the way, some fifty in all; each group on
        /// the ground, clear of the walls and walked to from the door - all but two past the north gate.
        /// </summary>
        [TestMethod]
        public void TheGarrisonStandsInEveryRoomOnTheWay()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            database.Context.GetService<IMigrator>().Migrate(Migration);
            var creatures = database.Context.Set<CreatureEntry>().AsNoTracking().ToDictionary(c => c.Id);
            var pools = database.Context.SpawnPoolEntries.AsNoTracking().ToDictionary(p => p.Id);
            var armory = TestNavMeshes.Query(NavMeshFile.PathFor(NavmeshDirectory(), ArmoryMap));
            var gate = ForceFields.ClassOf("baneminor");

            var total = 0U;
            var crowded = new List<string>();
            foreach (var group in L.Garrison)
            {
                Assert.IsTrue(pools.TryGetValue(group.Id, out var pool), $"{group.Where}: pool {group.Id}");
                Assert.AreEqual(L.Armory, pool.MapContextId);
                Assert.IsTrue(group.Slots.Sum(s => s.Count) is >= 2 and <= 3, $"{group.Where}: two or three");

                foreach (var (creature, count) in group.Slots)
                {
                    var row = creatures[creature];
                    Assert.IsTrue(row.Level is >= 33 and <= 36, $"{group.Where}: {row.Comment} level {row.Level}");
                    Assert.AreEqual(0U, row.Faction, $"{row.Comment} hostile");
                    total += count;
                }

                var at = group.At;
                var ground = armory.Nearest(at);
                Assert.IsTrue(ground.HasValue, $"{group.Where} off the navmesh");
                Assert.IsLessThan(0.5f, Vector2.Distance(new Vector2(at.X, at.Z), new Vector2(ground.Value.X, ground.Value.Z)), $"{group.Where} over walkable ground");
                Assert.IsLessThan(1f, Math.Abs(ground.Value.Y - at.Y), $"{group.Where}: the ground {ground.Value.Y - at.Y} m from it");
                var wall = armory.DistanceToWall(at, 10f) ?? 0f;
                Console.WriteLine($"{group.Id} {group.Where}: {wall:F2} m to the wall, spread {group.Radius}");
                if (wall < group.Radius)
                    crowded.Add($"{group.Where}: {wall:F2} m to the wall, spread {group.Radius}");

                var path = armory.FindPath(Door, at, out var complete);
                Assert.IsTrue(complete, $"{group.Where} is walked to from the door");
                var throughTheGate = path.Zip(path.Skip(1)).Any(step => ForceFields.Crosses(gate, L.NorthGateAt, L.NorthGateYaw, step.First, step.Second));
                Assert.AreEqual(!BeforeTheGate.Contains(group.Id), throughTheGate, $"{group.Where}: {(throughTheGate ? "past" : "before")} the north gate");
            }

            Assert.IsEmpty(crowded, string.Join("; ", crowded));

            var old = pools[L.OldThraxPool];
            Assert.AreEqual(L.Soldier35, old.Creature1Id, "the old Thrax pool has the Descent's soldier");
            total += old.Creature1MaxCount;
            Assert.IsTrue(total is >= 40 and <= 55, $"{total} Bane");

            foreach (var (pool, creature, at) in new[] { (L.VanduahlPool, A.Vanduahl, L.VanduahlAt), (L.KaelPool, A.Kael, L.KaelAt) })
            {
                Assert.AreEqual(creature, pools[pool].Creature1Id);
                var path = armory.FindPath(Door, at, out var complete);
                Assert.IsTrue(complete, $"{creature} is walked to");
                Assert.IsTrue(path.Zip(path.Skip(1)).Any(step => ForceFields.Crosses(gate, L.OverlordDoorAt, L.OverlordDoorYaw, step.First, step.Second)),
                    $"{creature} behind the Overlord's door");
            }

            // The Distance logos is behind the Overlord's door too.
            var logos = new Vector3(36.65f, 12.35f, -16f);
            var toLogos = armory.FindPath(Door, armory.Nearest(logos).Value, out var reached);
            Assert.IsTrue(reached);
            Assert.IsTrue(toLogos.Zip(toLogos.Skip(1)).Any(step => ForceFields.Crosses(gate, L.OverlordDoorAt, L.OverlordDoorYaw, step.First, step.Second)));

            // The terminal is on the givers' side, before the gate.
            var toTerminal = armory.FindPath(Door, armory.Nearest(L.TerminalAt).Value, out var terminalReached);
            Assert.IsTrue(terminalReached, "the terminal is walked to");
            Assert.IsFalse(toTerminal.Zip(toTerminal.Skip(1)).Any(step => ForceFields.Crosses(gate, L.NorthGateAt, L.NorthGateYaw, step.First, step.Second)));

            // Outside: the launchers and the crate on the Pools' ground by the tunnel mouth.
            var pools1304 = TestNavMeshes.Query(NavMeshFile.PathFor(NavmeshDirectory(), PoolsMap));
            foreach (var spot in L.Launchers.Select(l => l.At).Append(L.CrateAt))
            {
                var g = pools1304.Nearest(spot);
                Assert.IsTrue(g.HasValue && Vector2.Distance(new Vector2(spot.X, spot.Z), new Vector2(g.Value.X, g.Value.Z)) < 0.5f &&
                    Math.Abs(g.Value.Y - spot.Y) < 0.5f, $"{spot} off the ground");
                Assert.IsLessThan(40f, Vector3.Distance(spot, new Vector3(-212f, 684f, -288f)), $"{spot} by the tunnel mouth");
            }
        }

        [TestMethod]
        public void TheMigrationGoesInOnceAndDownPutsEverythingBack()
        {
            using var database = new Rasa.Test.Database.OrdinaryLootTestDatabase();
            var migrator = database.Context.GetService<IMigrator>();
            migrator.Migrate(Previous);
            var herringLook = Look(database, L.Herring);
            Assert.AreEqual(A.MaleClass, Value(database, $"SELECT class_id AS Value FROM creature WHERE id = {L.Herring}"));
            Assert.AreEqual(1, Count(database, OverlordInTheSwitch()), "the switch sets the pair down");

            migrator.Migrate(Migration);
            Assert.AreEqual(1, Count(database, $"SELECT COUNT(*) AS Value FROM creature WHERE id = {L.Lightbender}"));
            Assert.AreEqual(L.Garrison.Length + 2, Count(database, "SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 789100 AND 789199"));
            Assert.AreEqual(L.Soldier35, Value(database, $"SELECT creature_1_Id AS Value FROM spawnpool WHERE id = {L.OldThraxPool}"));
            Assert.AreEqual(0, Count(database, OverlordInTheSwitch()), "the switch sets nobody down");
            Assert.AreEqual(1, Count(database, $"SELECT COUNT(*) AS Value FROM mission_scene_binding WHERE mission_id = {O.MissionId} AND bindings LIKE '%switch-done%'"));
            Assert.AreEqual(L.BrannMaleClass, Value(database, $"SELECT class_id AS Value FROM creature WHERE id = {L.Herring}"));
            CollectionAssert.AreEquivalent(L.HerringLook.Select(s => $"{s.Id}:{s.ClassId}:{s.Color}").ToArray(), Look(database, L.Herring));
            Assert.AreEqual(L.HerringBlue, Value(database, $"SELECT hue AS Value FROM creature_tint WHERE id = {L.Herring}"));
            Assert.AreEqual(2, Count(database, $"SELECT COUNT(*) AS Value FROM world_destructible WHERE map_context_id = {L.Pools} AND class_id = {L.LauncherClass} AND id BETWEEN 789200 AND 789299"));
            Assert.AreEqual(1, Count(database, $"SELECT COUNT(*) AS Value FROM world_container WHERE id = {L.Crate} AND map_context_id = {L.Pools} AND class_id = {L.CrateClass}"));
            Assert.AreEqual(L.CrateWeapons.Length, Count(database, $"SELECT COUNT(*) AS Value FROM world_container_item WHERE container_id = {L.Crate}"));

            // Guarded: again, nothing more.
            foreach (var sql in L.Up())
                database.Context.Database.ExecuteSqlRaw(sql.Replace("{", "{{").Replace("}", "}}"));
            Assert.AreEqual(L.Garrison.Length + 2, Count(database, "SELECT COUNT(*) AS Value FROM spawnpool WHERE id BETWEEN 789100 AND 789199"));
            Assert.AreEqual(L.HerringLook.Length, Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {L.Herring}"));
            Assert.AreEqual(1, Count(database, $"SELECT COUNT(*) AS Value FROM creature_appearance WHERE id = {L.Lightbender}"));
            Assert.AreEqual(L.CrateWeapons.Length, Count(database, $"SELECT COUNT(*) AS Value FROM world_container_item WHERE container_id = {L.Crate}"));

            migrator.Migrate(Previous);
            foreach (var table in new[] { "creature", "creature_stat", "creature_appearance", "spawnpool", "world_destructible", "world_container" })
                Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM {table} WHERE id BETWEEN 789000 AND 789999"), table);
            Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM world_container_item WHERE container_id = {L.Crate}"));
            Assert.AreEqual(L.OldThrax, Value(database, $"SELECT creature_1_Id AS Value FROM spawnpool WHERE id = {L.OldThraxPool}"));
            Assert.AreEqual(1, Count(database, OverlordInTheSwitch()), "the switch's pair back");
            Assert.AreEqual(A.MaleClass, Value(database, $"SELECT class_id AS Value FROM creature WHERE id = {L.Herring}"));
            CollectionAssert.AreEquivalent(herringLook, Look(database, L.Herring), "his uniform back");
            Assert.AreEqual(0, Count(database, $"SELECT COUNT(*) AS Value FROM creature_tint WHERE id = {L.Herring}"));

            migrator.Migrate(Migration);
            Assert.AreEqual(0, Count(database, OverlordInTheSwitch()));
        }

        [TestMethod]
        public void OnMySqlTheMigrationGoesInAndComesOut()
        {
            using var context = Rasa.Test.Database.PersistenceIntegrationTests.CreateContext(typeof(Rasa.Context.World.MySqlWorldContext), "unused");
            var migrator = context.GetService<IMigrator>();
            var up = migrator.GenerateScript(Previous, Migration);
            var down = migrator.GenerateScript(Migration, Previous);

            StringAssert.Contains(up, "'Lightbender - Lamna Armory'");
            StringAssert.Contains(up, "INSERT INTO world_container_item");
            StringAssert.Contains(up, "create-overlord");
            StringAssert.Contains(down, "DELETE FROM world_container");
        }

        /// <summary>The crate holds grey weapons: the lowest grade (CMN) whose bands hold levels 33 to 36.</summary>
        [TestMethod]
        public void TheCrateHoldsGreyWeapons()
        {
            using var harness = WildernessRuntimeTestHarness.Create(mapContextId: L.Armory);
            var templates = harness.World.Set<ItemTemplateEntry>().AsNoTracking().ToDictionary(row => row.Id);
            var links = harness.World.Set<ItemTemplateItemClassEntry>().AsNoTracking().ToDictionary(row => row.ItemTemplateId, row => row.ItemClass);
            var held = harness.World.Database.SqlQueryRaw<long>(
                $"SELECT item_template_id AS Value FROM world_container_item WHERE container_id = {L.Crate}").ToArray();
            CollectionAssert.AreEquivalent(L.CrateWeapons.Select(w => (long)w.Template).ToArray(), held);
            foreach (var (template, name) in L.CrateWeapons)
            {
                Assert.AreEqual((byte)2, templates[template].QualityId, $"{name}: CMN");
                var band = name.Split('_').TakeLast(3).ToArray();
                Assert.IsTrue(uint.Parse(band[0]) <= 36 && uint.Parse(band[2]) >= 33, $"{name} holds the Armory's levels");
                Assert.IsTrue(EntityClassManager.Instance.LoadedEntityClasses.ContainsKey((EntityClasses)links[template]), $"{name}: its class");
            }
        }

        /// <summary>The north gate stops a player, takes nothing from shots, and goes down for the copy at the terminal.</summary>
        [TestMethod]
        public void TheLevelOneTerminalTakesTheNorthGateDown()
        {
            using var harness = WildernessRuntimeTestHarness.Create(mapContextId: L.Armory);
            Work(harness);

            var gate = LamnaArmory.NorthGate(harness.Map);
            Assert.IsNotNull(gate);
            Assert.IsTrue(gate.Sealed, "shots do nothing to it");
            Assert.AreEqual(L.GateName, gate.Object.NameOverrideId);
            var hall = L.NorthGateAt + new Vector3(0f, 0.8f, -3f);
            var passage = L.NorthGateAt + new Vector3(0f, 0.8f, 3f);
            Assert.IsTrue(ForceFields.StopsPlayer(harness.Map, hall, passage), "shut");
            Assert.IsTrue(ForceFields.StopsPlayer(harness.Map, hall + new Vector3(-1.5f, 0, 0), passage + new Vector3(1.5f, 0, 0)), "wall to wall");

            var door = LamnaArmory.OverlordDoor(harness.Map);
            var east = L.OverlordDoorAt + new Vector3(3f, 0.8f, -2.4f);
            var west = L.OverlordDoorAt + new Vector3(-3f, 0.8f, -2.4f);
            Assert.IsTrue(ForceFields.StopsPlayer(harness.Map, east, west), "the Overlord's door shut");

            var terminal = LamnaArmory.Terminal(harness.Map);
            Assert.IsNotNull(terminal);
            Assert.AreEqual(L.TerminalName, terminal.NameOverrideId);
            Assert.AreEqual(UseObjectState.TsState0, terminal.StateId);

            Use(harness, terminal);
            Assert.IsTrue(LamnaArmory.NorthOpen(harness.Map), "the terminal opens it");
            Assert.IsTrue(gate.IsDestroyed);
            Assert.IsFalse(ForceFields.StopsPlayer(harness.Map, hall, passage), "open");
            Assert.AreEqual(UseObjectState.TsState1, terminal.StateId);
            Assert.AreEqual(PlayerMessage.PmUseObjectNotUsable, LamnaArmory.Refusal(harness.Client, terminal), "used once a copy");
            Assert.IsTrue(ForceFields.StopsPlayer(harness.Map, east, west), "the Overlord's door is not the terminal's");

            Work(harness);
            Assert.IsTrue(LamnaArmory.NorthOpen(harness.Map), "and it stays open");
            Assert.AreSame(door, LamnaArmory.OverlordDoor(harness.Map), "put down once");
        }

        /// <summary>One who has done Operation Overlord opens the Overlord's door coming to it; nobody else does.</summary>
        [TestMethod]
        public void OneWhoHasDoneOperationOverlordOpensTheOverlordsDoor()
        {
            using var harness = WildernessRuntimeTestHarness.Create(mapContextId: L.Armory);
            harness.MoveTo(L.OverlordDoorAt + new Vector3(4f, 0.5f, -2.4f));
            Work(harness);
            Assert.IsFalse(LamnaArmory.OverlordOpen(harness.Map), "nobody who has thrown the switch");

            Completed(harness, O.MissionId);
            harness.MoveTo(L.OverlordDoorAt + new Vector3(30f, 0.5f, -2.4f));
            Work(harness);
            Assert.IsFalse(LamnaArmory.OverlordOpen(harness.Map), "too far");

            harness.MoveTo(L.OverlordDoorAt + new Vector3(4f, 0.5f, -2.4f));
            Work(harness);
            Assert.IsTrue(LamnaArmory.OverlordOpen(harness.Map));
            Assert.IsTrue(LamnaArmory.OverlordDoor(harness.Map).IsDestroyed);
        }

        /// <summary>Kwel killed stays dead in the copy; his corpse, and every Armory Bane's, has a Lamna Security Card.</summary>
        [TestMethod]
        public void KwelStaysDeadAndEveryBaneLeavesASecurityCard()
        {
            using var harness = WildernessRuntimeTestHarness.Create(mapContextId: L.Armory);
            var kwelPool = new SpawnPool { DbId = A.Kwel, MapContextId = L.Armory };
            var gaitePool = new SpawnPool { DbId = A.Gaite, MapContextId = L.Armory };
            harness.Map.SpawnPools.Add(kwelPool);
            harness.Map.SpawnPools.Add(gaitePool);
            Work(harness);
            Assert.IsFalse(kwelPool.Quieted);

            var kwel = Put(harness, A.Kwel, new Vector3((float)A.KwelAt.X, (float)A.KwelAt.Y, (float)A.KwelAt.Z));
            var corpse = Kill(harness, kwel);
            Assert.IsNotNull(corpse);
            Assert.IsTrue(corpse.LootItems.Any(item => item.ItemTemplateId == L.SecurityCardTemplate), "Kwel's card");

            Work(harness);
            Assert.IsTrue(LamnaArmory.KwelDead(harness.Map));
            Assert.IsTrue(kwelPool.Quieted, "his pool brings him back no more");
            Assert.IsFalse(gaitePool.Quieted, "Gaite's still does");

            foreach (var creature in new[] { L.Lightbender, L.Soldier33, L.Hunter36 })
            {
                var bane = Put(harness, creature, L.Garrison[10].At);
                var loot = Kill(harness, bane);
                Assert.IsNotNull(loot, $"{creature} leaves a corpse");
                Assert.AreEqual(1, loot.LootItems.Count(item => item.ItemTemplateId == L.SecurityCardTemplate), $"{creature}: one card");
            }

            CollectionAssert.AreEqual(new[] { (L.SecurityCardTemplate, 1U) }, LamnaArmory.Cards(L.Armory, L.Soldier36).ToArray());
            Assert.IsFalse(LamnaArmory.Cards(L.Pools, L.Soldier36).Any(), "not outside");
            Assert.IsFalse(LamnaArmory.Cards(L.Armory, A.Bromfield).Any(), "not from the givers");

            // Some fifty Bane and the bosses: about sixty cards a run.
            var perRun = L.Garrison.Sum(g => g.Slots.Sum(s => (int)s.Count)) + 4 + 5;
            Assert.IsTrue(perRun is >= 50 and <= 70, $"{perRun} cards a run");
        }

        /// <summary>Colonel Herring a Brann, blue-tinted; the stasis chamber the .map's own destroyable.</summary>
        [TestMethod]
        public void HerringIsABlueBrannAndTheStasisChamberCanBeDestroyed()
        {
            using var harness = WildernessRuntimeTestHarness.Create(mapContextId: L.Armory);
            var herring = Put(harness, L.Herring, new Vector3((float)A.HerringAt.X, (float)A.HerringAt.Y, (float)A.HerringAt.Z));
            Assert.AreEqual(L.BrannMaleClass, (uint)herring.EntityClass);
            Assert.AreEqual(A.HerringName, herring.NameId);
            Assert.IsNotNull(herring.Npc, "still a giver");
            Assert.AreEqual(((uint?)L.HerringBlue, (uint?)L.HerringBlue), herring.RowTint);
            var boots = herring.AppearanceData.Values.Single(a => (int)a.SlotId == 2);
            Assert.AreEqual(L.Black, boots.Color.Hue, "black boots");

            var chamber = WorldDestructibles.OnMap(L.Armory).SingleOrDefault(d => d.Usable.ClassId == 7197);
            Assert.IsNotNull(chamber, "the stasis chamber is a destroyable");
            Assert.AreEqual(280f, chamber.Usable.Position.X, 0.1f);
            Assert.AreEqual(24f, chamber.Usable.Position.Z, 0.1f);
        }

        #region Helpers

        private static string OverlordInTheSwitch() =>
            $"SELECT COUNT(*) AS Value FROM mission_scene_binding WHERE mission_id = {O.MissionId} AND bindings LIKE '%create-overlord%'";

        private static long Count(Rasa.Test.Database.OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.SqlQueryRaw<long>(sql).ToArray().Single();

        private static long Value(Rasa.Test.Database.OrdinaryLootTestDatabase database, string sql) =>
            database.Context.Database.SqlQueryRaw<long>(sql).ToArray().Single();

        private static string[] Look(Rasa.Test.Database.OrdinaryLootTestDatabase database, uint creature) =>
            database.Context.Database.SqlQueryRaw<string>(
                $"SELECT CAST(slot_id AS TEXT) || ':' || CAST(Class_id AS TEXT) || ':' || CAST(color AS TEXT) AS Value FROM creature_appearance WHERE id = {creature}").ToArray();

        private static void Work(WildernessRuntimeTestHarness harness)
        {
            LamnaArmory.Worker(harness.Map);
            harness.Drain();
        }

        private static Creature Put(WildernessRuntimeTestHarness harness, uint dbId, Vector3 position)
        {
            var creature = CreatureManager.Instance.CreateCreature(dbId, null);
            Assert.IsNotNull(creature, $"creature {dbId}");
            CreatureManager.Instance.SetLocation(creature, NavMeshManager.SnapToGround(harness.Map, position), 0, harness.Map.MapInfo.MapContextId);
            CellManager.Instance.AddToWorld(harness.Map, creature);
            return creature;
        }

        private static LootDispenser Kill(WildernessRuntimeTestHarness harness, Creature creature)
        {
            harness.MoveTo(creature.Position);
            creature.Attributes[Attributes.Health].Current = 0;
            harness.Creatures.HandleCreatureKill(harness.Map, creature, harness.Client.Player);
            harness.Drain();
            return harness.Map.LootDispensers.TryGetValue(creature.CorpseLootEntityId, out var loot) ? loot : null;
        }

        /// <summary>A use of the object from where it stands, and its recovery (PoolsLamnaArmoryTests.Use).</summary>
        private static void Use(WildernessRuntimeTestHarness harness, DynamicObject obj)
        {
            var map = harness.Map;
            harness.MoveTo(obj.Position + new Vector3(0, 0, -1));
            harness.Drain();
            var count = map.PerformRecovery.Count;
            harness.Objects.RequestUseObjectPacket(harness.Client, new RequestUseObjectPacket
            {
                EntityId = obj.EntityId, ActionId = ActionId.UseObject, ActionArgId = 1
            });
            Assert.IsGreaterThan(count, map.PerformRecovery.Count, "the use starts");
            var recovery = map.PerformRecovery.Last();
            map.PerformRecovery.Remove(recovery);
            ActorActionManager.Instance.PerformRecovery(map, recovery);
            harness.Drain();
        }

        private static void Completed(WildernessRuntimeTestHarness harness, uint missionId)
        {
            using var unit = harness.CreateChar();
            unit.ExecuteTransaction(() => unit.CharacterMissions.Runtime.Archive(
                new CharacterMissionEntry(harness.Client.Player.Id, missionId, (uint)MissionState.Completed)
                {
                    AssignmentId = Guid.NewGuid().ToString("N"),
                    Generation = 1,
                    ContentRevision = Rasa.Services.Preloader.Missions.Pools.PoolsMissionDataV1.Revision
                }, harness.UtcNow));
            harness.Client.Player.MissionHistory[missionId] = MissionState.Completed;
            harness.Client.Player.MissionSuccessHistory.Add(missionId);
        }

        private static string NavmeshDirectory()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);

            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "navmesh")))
                directory = directory.Parent;

            Assert.IsNotNull(directory, "navmesh not found");
            return Path.Combine(directory.FullName, "navmesh");
        }

        #endregion
    }
}
