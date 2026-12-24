using System;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Config;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Services.Preloader;
using Rasa.Structures;
using Rasa.Structures.World;
using Rasa.Test.Missions;
using Rasa.Test.Missions.Wilderness;
using Content = Rasa.Services.Preloader.AbyssDynamicDropshipsContent;

namespace Rasa.Test.World
{
    /// <summary>Torden Abyss's control points: AFS garrisons by dropship, timed Bane assaults, AFS relief and sorties.</summary>
    [TestClass, DoNotParallelize]
    public class AbyssDynamicDropshipsTests
    {
        private const string MapName = "adv_arieki_torden_abyss";
        private static readonly uint[] Points = { Content.Dybukkar, Content.Charon };
        private const float DropClearOfTurrets = 30f, DropClearOfMortars = 20f, ShipClear = 8f,
            PoolClearOfNpcs = 8f, ClearOfArrivals = 20f;

        private WildernessRuntimeTestHarness _world;
        private ControlPointConfig _config;
        private Func<long> _clock;
        private long _now;

        private static ControlPoints.Point Point(uint id) => ControlPoints.Instance.ById(id);
        private static float Flat(Vector3 a, Vector3 b) => new Vector2(a.X - b.X, a.Z - b.Z).Length();
        private static DynamicDropshipsContent.Assault Plan(uint point) => Content.Assaults.Single(a => a.PointId == point);
        private static bool IsTurretPool(uint id) => id is >= ControlPointTurrets.PoolIdMin and <= ControlPointTurrets.PoolIdMax;

        [TestInitialize]
        public void Start()
        {
            _config = ControlPoints.Instance.Config;
            _clock = LandingZoneAssaults.Now;
            _now = 1000;
            LandingZoneAssaults.Now = () => _now;
            ControlPoints.Instance.Config = new ControlPointConfig();
            _world = WildernessRuntimeTestHarness.Create(mapContextId: Content.MapId);
            using var db = _world.CreateWorld();
            ControlPoints.Instance.Load(db.ControlPoints.GetControlPoints().Where(p => p.MapContextId == Content.MapId),
                db.ControlPoints.GetLinks().Where(l => Points.Contains(l.ControlPointId)), null);
            ControlPoints.Instance.Place(_world.Map);
        }

        [TestCleanup]
        public void End()
        {
            ControlPoints.Instance.Config.ControlPointAssaultEnabled = false;
            foreach (var id in Points)
            {
                LandingZoneAssaults.Worker(_world.Map, Point(id));
                AfsSorties.Worker(_world.Map, Point(id));
            }
            ControlPoints.Instance.Load(Array.Empty<ControlPointEntry>(), Array.Empty<ControlPointLinkEntry>(), null);
            _world.Dispose();
            ControlPoints.Instance.Config = _config;
            LandingZoneAssaults.Now = _clock;
        }

        private SpawnPool[] Assaults(uint point) => _world.Map.SpawnPools.Where(p => p.IsControlPointAssault && p.AssaultPointId == point).ToArray();
        private SpawnPool[] Relief(uint point) => _world.Map.SpawnPools.Where(p => p.IsControlPointReinforcement && p.AssaultPointId == point).ToArray();
        private Creature[] Troops(uint point) => EntityManager.Instance.Creatures.Values
            .Where(c => Assaults(point).Contains(c.SpawnPool) && CreatureManager.IsLivingOnMap(_world.Map, c)).ToArray();
        private void Deliver() { for (var i = 0; i < 6; i++) DynamicObjectManager.Instance.DropshipsWorker(_world.Map, 60000); }
        private void Tick() => ControlPoints.Instance.Worker(_world.Map);

        private Vector3 Walk(Vector3 at, string what)
        {
            var ground = NavMeshManager.NearestWalkable(_world.Map, at);
            Assert.IsNotNull(ground, $"{what}: no ground");
            Assert.IsFalse(LavaDamage.InLava(MapName, ground.Value), $"{what} in lava");
            return ground.Value;
        }

        /// <summary>A whole path from <paramref name="from"/> to the point, at most 1.6 times the line (the tester's landing search).</summary>
        private void Reaches(Vector3 from, uint point, string what)
        {
            var start = Walk(from, what);
            var end = Walk(Point(point).Position, $"point {point}");
            var path = NavMeshManager.FindPathBounded(_world.Map, start, end, out var complete);
            Assert.IsTrue(complete && path?.Count > 0, $"{what} must reach point {point}");
            var length = 0f;
            var previous = start;
            foreach (var corner in path)
            {
                var segment = Vector3.Distance(previous, corner);
                for (var metre = 0; metre < segment; metre++)
                {
                    var sample = Vector3.Lerp(previous, corner, metre / segment);
                    var floor = Walk(sample, what);
                    Assert.IsFalse(LavaDamage.InLava(MapName, floor - 0.35f * Vector3.UnitY), $"{what} crosses lava at {floor}");
                }
                length += segment;
                previous = corner;
            }
            Assert.IsTrue(length <= 1.6f * Vector3.Distance(start, end) + 5f, $"{what}: the way to point {point} is {length:0} m for {Vector3.Distance(start, end):0} m");
        }

        private static string RepositoryRoot()
        {
            var directory = new DirectoryInfo(AppContext.BaseDirectory);
            while (directory != null && !Directory.Exists(Path.Combine(directory.FullName, "navmesh")))
                directory = directory.Parent;
            return directory?.FullName ?? AppContext.BaseDirectory;
        }

        private static Rasa.Navigation.CoverMesh CoverFile() =>
            Rasa.Navigation.CoverMesh.Read(Rasa.Navigation.CoverMesh.PathFor(Path.Combine(RepositoryRoot(), "navmesh"), MapName));

        /// <summary>
        /// The World DB's turret pools of a point (ControlPointTurrets' range, linked kind 1 or 2): where they stand after
        /// FenceTurretBases.
        /// </summary>
        private Vector3[] TurretsOf(uint point)
        {
            var ids = _world.World.ControlPointLinkEntries.AsNoTracking().Where(l => l.ControlPointId == point && (l.Kind == 1 || l.Kind == 2) &&
                l.ObjectId >= ControlPointTurrets.PoolIdMin && l.ObjectId <= ControlPointTurrets.PoolIdMax).Select(l => l.ObjectId).ToList();
            return _world.World.SpawnPoolEntries.AsNoTracking().Where(p => ids.Contains(p.Id)).AsEnumerable().Select(p => p.Position).ToArray();
        }

        [TestMethod]
        public void AbyssHasTwoControlPointsAllAfsAndEachHasItsOwnTimer()
        {
            Assert.AreEqual(2, ControlPoints.Instance.Points.Count(p => p.MapContextId == Content.MapId));
            foreach (var id in Points)
                Assert.AreEqual(ControlPoints.Afs, Point(id).Owner, $"point {id} is the AFS' at the start");
            Assert.AreEqual(2, Content.Assaults.Length);
            CollectionAssert.AreEquivalent(Points, Content.Assaults.Select(a => a.PointId).ToArray());
            Assert.IsTrue(Content.Assaults.All(a => a.Sortie.Length > 0), "each point has a sortie plan for when the Bane hold it");
            Assert.IsTrue(Content.Assaults.All(a => a.PeriodSeconds == 2700), "every point 45 min apart, as the Plateau's four");
            var first = Content.Assaults.Select(a => a.FirstDelaySeconds).OrderBy(s => s).ToArray();
            for (var i = 1; i < first.Length; i++)
                Assert.IsTrue(first[i] - first[i - 1] >= 600, "the first assaults 10 min and more apart, so that the zone's points are not attacked at once");
            Assert.IsTrue(Plan(Content.Charon).FirstDelaySeconds >= 1800, "the base by the quest hub has a quiet first half hour");
        }

        [TestMethod]
        public void EveryDropPadReliefPadAndGarrisonPostStandsOnGroundThatReachesItsPoint()
        {
            foreach (var assault in Content.Assaults)
            {
                Assert.AreEqual(Content.MapId, assault.MapId, $"point {assault.PointId}");
                Assert.AreEqual(2, assault.Drops.Length, $"point {assault.PointId}: two Bane ships a wave");
                var turrets = TurretsOf(assault.PointId);
                Assert.AreEqual(assault.PointId == Content.Charon ? 12 : 0, turrets.Length, $"point {assault.PointId}: its turret pools (AFS and Bane)");
                for (var i = 0; i < assault.Drops.Length; i++)
                {
                    var drop = assault.Drops[i].Position;
                    Assert.IsTrue(Vector3.Distance(Walk(drop, "drop"), drop) < 2f, $"point {assault.PointId} drop {i + 1} on the ground");
                    Reaches(drop, assault.PointId, $"point {assault.PointId} drop {i + 1}");
                    var distance = Vector3.Distance(drop, Point(assault.PointId).Position);
                    // The second Dybukkar ship needs the far end of the dry bridge approach.
                    var limit = assault.PointId == Content.Dybukkar ? 140 : 125;
                    Assert.IsTrue(distance > 75 && distance < limit, $"point {assault.PointId} drop {i + 1} lands outside the walls, {distance:0} m");
                    foreach (var turret in turrets.Concat(ControlPointTurrets.Spots.Where(s => s.Point == assault.PointId).Select(s => new Vector3((float)s.X, (float)s.Y, (float)s.Z))))
                    {
                        var clear = Flat(drop, turret);
                        Assert.IsTrue(clear >= DropClearOfTurrets, $"point {assault.PointId} drop {i + 1} lands {clear:0} m from the turret at ({turret.X:0}, {turret.Z:0}): troops set down by a turret's mount stall against it");
                    }
                    foreach (var mortar in BaneMortars.Mortars.Where(m => m.Map == Content.MapId))
                    {
                        var clear = new Vector2(drop.X - (float)mortar.X, drop.Z - (float)mortar.Z).Length();
                        Assert.IsTrue(clear >= DropClearOfMortars, $"point {assault.PointId} drop {i + 1} lands {clear:0} m from the mortar at ({mortar.X:0}, {mortar.Z:0})");
                    }
                }
                Assert.IsTrue(Flat(assault.Drops[0].Position, assault.Drops[1].Position) >= 60f, $"point {assault.PointId}: the two ships land apart");
                Assert.IsTrue(Vector3.Distance(Walk(assault.ReliefPad.Position, "relief pad"), assault.ReliefPad.Position) < 2f, $"point {assault.PointId} relief pad on the ground");
                var pad = Flat(assault.ReliefPad.Position, Point(assault.PointId).Position);
                Assert.IsTrue(pad < 60, $"point {assault.PointId} relief pad {pad:0} m out: an assault goes for the relief where it lands (LandingZoneBreach.Order)");
                foreach (var mortar in BaneMortars.Mortars.Where(m => m.Map == Content.MapId))
                    Assert.IsTrue(Flat(assault.ReliefPad.Position, new Vector3((float)mortar.X, 0, (float)mortar.Z)) >= DropClearOfMortars, $"point {assault.PointId} relief pad by the mortar at ({mortar.X:0}, {mortar.Z:0})");
                foreach (var drop in assault.Drops)
                    Assert.IsTrue(Flat(assault.ReliefPad.Position, drop.Position) >= 20f, $"point {assault.PointId} relief pad clear of its drops");
                Reaches(assault.ReliefPad.Position, assault.PointId, $"point {assault.PointId} relief pad");
                Reaches(assault.ReliefPost, assault.PointId, $"point {assault.PointId} relief post");
            }
            foreach (var pool in Content.Garrison)
            {
                Assert.IsTrue(Vector3.Distance(Walk(pool.At, $"pool {pool.Id}"), pool.At) < 1.5f, $"pool {pool.Id} stands on the ground");
                Reaches(pool.At, pool.Point, $"pool {pool.Id}");
                Assert.IsTrue(Vector3.Distance(pool.At, Point(pool.Point).Position) < 60, $"pool {pool.Id} inside its point");
            }
        }

        /// <summary>
        /// No Bane drop and no relief pad within 20 m of a waypoint, hospital or teleporter of the map (the World DB teleporter
        /// table, TeleporterPreloader) or of a map link, so that an
        /// assault does not fight where players arrive.
        /// </summary>
        [TestMethod]
        public void NoDropOrReliefPadLandsByAWaypointTeleporterOrMapLink()
        {
            var arrivals = _world.World.TeleporterEntries.AsNoTracking().Where(t => t.MapContextId == Content.MapId).AsEnumerable()
                .Where(t => t.PosX != 0 || t.PosY != 0 || t.PosZ != 0)
                .Select(t => (What: $"teleporter {t.Id} '{t.Description}'", At: new Vector3((float)t.PosX, (float)t.PosY, (float)t.PosZ))).ToList();
            Assert.IsTrue(arrivals.Any(a => a.What.StartsWith("teleporter 276 ")));
            var links = _world.World.MapLinkEntries.AsNoTracking().Where(l => l.MapContextId == Content.MapId).AsEnumerable()
                .Select(l => (What: $"map link {l.Id} '{l.Comment}'", At: new Vector3((float)l.PosX, (float)l.PosY, (float)l.PosZ))).ToList();
            Assert.IsTrue(links.Count > 0);
            var report = new System.Collections.Generic.List<string>();
            foreach (var assault in Content.Assaults)
                foreach (var (what, at) in assault.Drops.Select((d, i) => ($"drop {i + 1}", d.Position)).Append(("relief pad", assault.ReliefPad.Position)))
                    foreach (var arrival in arrivals.Concat(links))
                    {
                        var clear = Flat(at, arrival.At);
                        if (clear < ClearOfArrivals)
                            report.Add($"point {assault.PointId} {what} ({at.X:0}, {at.Z:0}): {clear:0.0} m from {arrival.What}");
                    }
            Assert.AreEqual(0, report.Count, string.Join("; ", report));
        }

        /// <summary>
        /// The map's collision (the cover file's triangles) round a spot: in how many of 16 directions a line from the
        /// spot out to <see cref="ShipClear"/> m meets it at knee, chest or 3 m height (the zone readiness pad-wall probe's
        /// heights, PadWalls, with a ship's reach), and whether anything hangs over the spot up to 30 m.
        /// </summary>
        private static (int Walled, bool Roof) Walls(Rasa.Navigation.CoverMesh cover, Vector3 ground)
        {
            var walled = 0;
            for (var k = 0; k < 16; k++)
            {
                var direction = new Vector3(MathF.Cos(k * MathF.PI / 8), 0, MathF.Sin(k * MathF.PI / 8));
                if (new[] { 0.5f, 1.2f, 3f }.Any(h => cover.GeometryBlocks(ground + new Vector3(0, h, 0), ground + new Vector3(0, h, 0) + direction * ShipClear)))
                    walled++;
            }
            return (walled, cover.GeometryBlocks(ground + new Vector3(0, 1, 0), ground + new Vector3(0, 30, 0)));
        }

        /// <summary>
        /// The ships land on open ground: no wall, fence or sandbag line within 8 m of a drop or a relief pad in any
        /// direction and nothing over it (the map's own collision probed, as the zone readiness pad-wall scan does). A
        /// garrison ship lands on its pool: no direction of 16 walled there either.
        /// </summary>
        [TestMethod]
        public void EveryShipLandsOnOpenGround()
        {
            var cover = CoverFile();
            var report = new System.Collections.Generic.List<string>();
            foreach (var assault in Content.Assaults)
                foreach (var (what, at) in assault.Drops.Select((d, i) => ($"point {assault.PointId} drop {i + 1}", d.Position)).Append(($"point {assault.PointId} relief pad", assault.ReliefPad.Position)))
                {
                    var (walled, roof) = Walls(cover, Walk(at, what));
                    if (walled > 0 || roof) report.Add($"{what}: {walled} of 16 walled within {ShipClear} m, roof {roof}");
                }
            foreach (var pool in Content.Garrison)
            {
                var (walled, roof) = Walls(cover, Walk(pool.At, $"pool {pool.Id}"));
                if (walled > 0 || roof) report.Add($"pool {pool.Id}: {walled} of 16 walled within {ShipClear} m, roof {roof}");
            }
            Assert.AreEqual(0, report.Count, string.Join("; ", report));
        }

        [TestMethod]
        public void TroopsDisembarkOnDryGround()
        {
            var pads = Content.Assaults.SelectMany(a => a.Drops.Append(a.ReliefPad)).Select(d => d.Position)
                .Concat(Content.Garrison.Select(g => g.At));
            foreach (var pad in pads)
            foreach (var radius in new[] { 1.5f, 3f, 5f })
            for (var k = 0; k < 16; k++)
            {
                var angle = k * MathF.PI / 8;
                var at = pad + radius * new Vector3(MathF.Cos(angle), 0, MathF.Sin(angle));
                var floor = Walk(at, $"landing near {pad}");
                Assert.IsTrue(Vector3.Distance(at, floor) < 1.7f, $"drop-off beside {pad} at {at}");
                Assert.IsFalse(LavaDamage.InLava(MapName, floor - 0.35f * Vector3.UnitY), $"lava next to {pad}");
            }
        }

        [TestMethod]
        public void TheGarrisonStandsClearOfThePointsNpcsAndOfEachOther()
        {
            var links = _world.World.ControlPointLinkEntries.AsNoTracking()
                .Where(l => l.Kind == 2 && Points.Contains(l.ControlPointId) && (l.ObjectId < Content.IdMin || l.ObjectId > Content.IdMax)).ToList();
            var pools = _world.World.SpawnPoolEntries.AsNoTracking().Where(p => p.MapContextId == Content.MapId).ToList();
            var npcs = links.Select(l => (l.ControlPointId, Pool: pools.SingleOrDefault(p => p.Id == l.ObjectId)))
                .Where(n => n.Pool != null && !IsTurretPool(n.Pool.Id)).ToList();
            Assert.AreEqual(2, npcs.Count(n => n.ControlPointId == Content.Dybukkar), "Dybukkar's hospital and token banker");
            Assert.AreEqual(3, npcs.Count(n => n.ControlPointId == Content.Charon));
            foreach (var pool in Content.Garrison)
            {
                foreach (var npc in npcs.Where(n => n.ControlPointId == pool.Point))
                {
                    var clear = Flat(pool.At, new Vector3((float)npc.Pool.PosX, 0, (float)npc.Pool.PosZ));
                    Assert.IsTrue(clear >= PoolClearOfNpcs, $"pool {pool.Id} stands {clear:0.0} m from the point's NPC pool {npc.Pool.Id}");
                }
                Assert.IsTrue(Flat(pool.At, Point(pool.Point).Position) >= PoolClearOfNpcs, $"pool {pool.Id} off the point itself");
                foreach (var other in Content.Garrison.Where(g => g.Point == pool.Point && g.Id != pool.Id))
                    Assert.IsTrue(Flat(pool.At, other.At) >= 4.5f, $"pools {pool.Id} and {other.Id} apart");
            }
        }

        [TestMethod]
        public void MobileAfsDefendersUseTheReducedHealthAndDamage()
        {
            foreach (var (id, health, min, max) in new[]
            {
                (Content.Rifleman, 10956u, 254u, 378u),
                (Content.MachineGunner, 10956u, 156u, 254u),
                (Content.Mech, 46087u, 156u, 234u)
            })
            {
                var creature = _world.World.CreatureEntries.AsNoTracking().Single(c => c.Id == id);
                var action = _world.World.CreatureActionEntries.AsNoTracking().Single(a => a.Id == id);
                var stat = _world.World.Database.SqlQuery<int>($"SELECT health AS Value FROM creature_stat WHERE id = {id}").Single();
                Assert.AreEqual(health, creature.MaxHitPoints, $"creature {id}");
                Assert.AreEqual((int)health, stat, $"creature_stat {id}");
                Assert.AreEqual(min, action.MinDamage, $"minimum damage {id}");
                Assert.AreEqual(max, action.MaxDamage, $"maximum damage {id}");
            }
        }

        [TestMethod]
        public void BothGarrisonsArriveByAfsShip()
        {
            foreach (var id in Points)
            {
                var posts = Content.Garrison.Where(g => g.Point == id).ToArray();
                var pools = _world.Map.SpawnPools.Where(p => posts.Any(g => g.Id == p.DbId)).ToArray();
                Assert.AreEqual(posts.Length, pools.Length);
                Assert.IsTrue(pools.All(p => p.AnimType == 2 && Point(id).AfsPools.Contains(p.DbId)));
                Assert.AreEqual(id == Content.Charon ? 8 : 10, posts.Where(g => g.Troop.Creature == Content.Rifleman).Sum(g => g.Troop.Min));
                Assert.AreEqual(2, posts.Count(g => g.Troop.Creature == Content.MachineGunner));
                Assert.AreEqual(id == Content.Charon ? 2 : 4, posts.Count(g => g.Troop.Creature == Content.Mech));
            }
        }

        [TestMethod]
        public void CharonIsAttackedInThreeWavesOfTwoShipsWithTheCommanderInTheLast()
        {
            var charon = Plan(Content.Charon);
            _now += charon.FirstDelaySeconds * 1000L - 1;
            Tick();
            Assert.AreEqual(0, Assaults(Content.Charon).Length);
            _now++;
            Tick();
            Assert.AreEqual(2, Assaults(Content.Charon).Length);
            Deliver();
            _now += charon.WaveSeconds * 1000L;
            Tick();
            _now += charon.WaveSeconds * 1000L;
            Tick();
            Deliver();
            Assert.AreEqual(6, Assaults(Content.Charon).Length);
            var troops = Troops(Content.Charon);
            Assert.AreEqual(1, troops.Count(c => c.DbId == Content.ThraxCommander));
            Assert.IsTrue(troops.Length is >= 28 and <= 33, $"{troops.Length} Bane in the first assault");
            Assert.IsTrue(troops.All(c => c.Level is >= 43 and <= 46), "Howling Maw Thrax (43-44) and the Howling Maw's commander (46)");
            _now += charon.ReliefSeconds * 1000L - 2L * charon.WaveSeconds * 1000;
            Tick();
            Assert.AreEqual(1, Relief(Content.Charon).Length, "the AFS relief ship after the last wave");
            Deliver();
            var relief = EntityManager.Instance.Creatures.Values.Where(c => Relief(Content.Charon).Contains(c.SpawnPool)).ToArray();
            Assert.AreEqual(4, relief.Length);
            Assert.IsTrue(relief.All(c => c.DbId is Content.Rifleman or Content.MachineGunner));
        }

        [TestMethod]
        public void EachPointIsFirstAttackedAtItsOwnTime()
        {
            var order = Content.Assaults.OrderBy(a => a.FirstDelaySeconds).ToArray();
            Assert.AreEqual(Content.Dybukkar, order[0].PointId);
            var elapsed = 0L;
            foreach (var plan in order)
            {
                var wait = plan.FirstDelaySeconds * 1000L - elapsed;
                _now += wait - 1;
                Tick();
                Assert.AreEqual(0, Assaults(plan.PointId).Length, $"point {plan.PointId} not yet");
                _now++;
                Tick();
                Assert.AreEqual(2, Assaults(plan.PointId).Length, $"point {plan.PointId} at {plan.FirstDelaySeconds} s");
                foreach (var later in order.Where(p => p.FirstDelaySeconds > plan.FirstDelaySeconds))
                    Assert.AreEqual(0, Assaults(later.PointId).Length, $"point {later.PointId} has its own timer");
                elapsed = plan.FirstDelaySeconds * 1000L;
            }
        }

        [TestMethod]
        [DataRow(Content.Dybukkar)]
        [DataRow(Content.Charon)]
        public void TheCommanderTakesTheDefeatedPointAndAnAfsSortieFollows(uint id)
        {
            var point = Point(id);
            Assert.IsTrue(LandingZoneAssaults.TryStart(_world.Map, point));
            _now += 360000;
            Tick();
            Deliver();
            var defenders = _world.Map.SpawnPools.Where(p => point.AfsPools.Contains(p.DbId) || p.IsControlPointReinforcement).ToList();
            ControlPoints.TakeOffLiving(_world.Map, defenders);
            foreach (var pool in defenders)
            {
                pool.Suspended |= pool.IsControlPointReinforcement;
                pool.HasSpawned = true; pool.AliveCreatures = 0; pool.QueuedCreatures = 0; pool.DropshipQueue = 0;
            }
            var commander = Troops(point.Id).Single(c => c.DbId == Content.ThraxCommander);
            commander.Position = Walk(point.Position, "point");
            Tick();
            Assert.AreSame(commander, point.Object.UsedBy);
            _now += 10000;
            Tick();
            Assert.AreEqual(ControlPoints.Bane, point.Owner);
            Assert.AreEqual(0, Assaults(point.Id).Length);

            var plan = Plan(point.Id);
            _now += plan.SortieFirstDelaySeconds * 1000L;
            Tick();
            Assert.AreEqual(1, DynamicObjectManager.Instance.Dropships.Values.Count(s => s.SpawnPool?.AssaultPointId == point.Id && s.SpawnPool.AnimType == 2),
                "an AFS sortie ship at the fallen point");
        }

        [TestMethod]
        public void LandingSitesStayClearOfCharonQuestGivers()
        {
            // Both the original Cottman pool and the Abyss quest placements (Fix A, Crossing NPCs).
            Vector3[] speakers = { new(-105.5f, 531.86f, -44.7f), new(-73, 533.24f, -62),
                new(-2, 534.12f, -157), new(-14, 534.12f, -157) };
            var plan = Plan(Content.Charon);
            foreach (var npc in speakers)
            {
                foreach (var drop in plan.Drops)
                    Assert.IsTrue(Flat(drop.Position, npc) >= 60f, $"drop by {npc}");
                foreach (var pool in Content.Garrison.Where(g => g.Point == Content.Charon))
                    Assert.IsTrue(Flat(pool.At, npc) >= 12f, $"pool {pool.Id} by {npc}");
                Assert.IsTrue(Flat(plan.ReliefPad.Position, npc) >= 20f);
            }
        }

        [TestMethod]
        public void ASortieWaitsRoundThePointNotOnIt()
        {
            foreach (var plan in Content.Assaults)
            {
                var point = Point(plan.PointId);
                for (ulong id = 0; id < 8; id++)
                {
                    var post = AfsSorties.Post(_world.Map, point, new Creature { EntityId = 1000 + id });
                    var from = new Vector2(post.X - point.Position.X, post.Z - point.Position.Z).Length();
                    Assert.IsTrue(from >= AfsSorties.PostRadius / 2 && from <= AfsSorties.PostRadius + 3, $"point {point.Id} slot {id}: post {from:0.0} m out");
                }
            }
        }

        [TestMethod]
        [DataRow(Content.Dybukkar)]
        [DataRow(Content.Charon)]
        public void RetakingRestoresTheGarrisonAndRestartsTheAssaultTimer(uint id)
        {
            var point = Point(id);
            var plan = Plan(point.Id);
            ControlPoints.Instance.SetOwner(point, ControlPoints.Bane, null);
            Tick();
            Assert.IsTrue(_world.Map.SpawnPools.Where(p => point.BanePools.Contains(p.DbId)).All(p => !p.Suspended), "the Bane garrison and mortars while the Bane hold it");
            _now += 600000;
            ControlPoints.Instance.SetOwner(point, ControlPoints.Afs, null);
            Tick();
            var garrison = _world.Map.SpawnPools.Where(p => Content.Garrison.Any(g => g.Id == p.DbId && g.Point == point.Id)).ToArray();
            Assert.AreEqual(Content.Garrison.Count(g => g.Point == id), garrison.Length);
            Assert.IsTrue(garrison.All(p => !p.Suspended && p.AnimType == 2));
            Assert.IsTrue(_world.Map.SpawnPools.Where(p => point.BanePools.Contains(p.DbId)).All(p => p.Suspended), "no Bane garrison or mortars while the AFS hold it");
            _now += plan.FirstDelaySeconds * 1000L - 1;
            Tick();
            Assert.AreEqual(0, Assaults(point.Id).Length);
            _now++;
            Tick();
            Assert.AreEqual(2, Assaults(point.Id).Length, "the next Bane assault its first delay after the retake");
        }

    }
}
