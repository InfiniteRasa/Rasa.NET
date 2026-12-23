using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.ClientData;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Marshes;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using F = MarshesClientFloorTests;

    [TestClass, DoNotParallelize]
    public class AbyssInstanceMapTests
    {
        private static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

        [TestMethod]
        [DataRow(2190U, 20)]
        public void InstanceMarkersActorsAndPadsStandOnTheirOwnMap(uint map, int expectedMarkers)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = AbyssInstance.Enter(h, map);
            var markers = h.World.MissionIndicatorEntries.AsNoTracking().Where(r => r.ContentRevision == AbyssMissionDataV1.Revision)
                .AsEnumerable().Where(r => AbyssMissionTests.ExpectedMap(r.MissionId, r.ObjectiveId) == map).ToArray();
            Assert.HasCount(expectedMarkers, markers);
            var points = markers.Select(r => (Label: $"{r.MissionId}.{r.ObjectiveId}", At: V(r.PosX, r.PosY, r.PosZ), Max: 2f)).ToList();
            foreach (var (mission, scene) in AbyssMissionTests.Scenes(h).Where(pair => pair.Scene.MapContextId == map))
                foreach (var actor in scene.Actors.Values)
                    if (actor.Position is { } p)
                        points.Add(($"{mission} {actor.Role}", V(p.X, p.Y, p.Z), 2f));
            foreach (var pad in h.World.TeleporterEntries.AsNoTracking().Where(r => r.MapContextId == map && r.Type == 1 && r.Id >= 1001))
                points.Add(($"pad {pad.Id}", V(pad.PosX, pad.PosY, pad.PosZ), 0.3f));
            var pools = h.World.SpawnPoolEntries.AsNoTracking().Where(r => r.MapContextId == map && r.Mode == 0).ToArray();
            foreach (var pool in pools.Where(p => p.Id is >= 810000 and < 811000 || p.Id == 531021))
            {
                var point = V(pool.PosX, pool.PosY, pool.PosZ);
                points.Add(($"pool {pool.Id}", point, 0.5f));
                if (CreatureManager.Instance.LoadedCreatures[pool.Creature1Id].TargetCategory == TargetCategory.Hostile)
                    continue;
                Assert.IsTrue(BehaviorManager.NeverMoves(CreatureManager.Instance.LoadedCreatures[pool.Creature1Id]));
                foreach (var enemy in pools.Where(p => new[] { p.Creature1Id, p.Creature2Id, p.Creature3Id, p.Creature4Id, p.Creature5Id, p.Creature6Id }
                    .Any(id => id != 0 && CreatureManager.Instance.LoadedCreatures.TryGetValue(id, out var c) && c.TargetCategory == TargetCategory.Hostile)))
                {
                    var gap = Vector3.Distance(point, V(enemy.PosX, enemy.PosY, enemy.PosZ)) - (float)enemy.Radius;
                    Assert.IsGreaterThanOrEqualTo(MarshesNpcsStandStillV1.ReachClearance, gap, $"{pool.Id} and hostiles {enemy.Id}");
                }
            }

            var data = F.ClientData();
            var mapName = h.World.MapInfoEntries.AsNoTracking().Single(r => r.Id == map).MapName;
            using var meshes = new MeshLibrary(data, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(data, "maps", mapName), meshes, 1);
            var (floors, ceilings) = F.Surfaces(geometry, points.Select(p => (p.At, F.Walkable)).ToList());
            var failures = new List<string>();
            for (var index = 0; index < points.Count; index++)
            {
                var (label, at, max) = points[index];
                if (at.Y - floors[index] > max || ceilings[index] - at.Y < 1.8f || LavaDamage.InLava(mapName, at))
                    failures.Add($"{label} {at}, floor {floors[index]}, ceiling {ceilings[index]}");
                if (copy.NavMesh.NearestInColumn(at, 2) is not { } near || Vector3.Distance(at, near) > 2.25f)
                    failures.Add($"{label} {at} off mesh");
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }

        internal static Dictionary<string, Vector3[]> GarrisonWalks() => new()
        {
            ["Into Dybukkar"] = new[]
            {
                V(-65.75, 321.75, -568), V(-57, 321.64, -569), V(-54, 321.61, -567),
                V(-40, 321.66, -535), V(-104, 319.62, -502), V(-80, 329, -462),
                V(-2, 329.59, -424), V(2, 329.59, -328), V(126, 329.59, -268),
                V(128, 329.6, -240), V(-22, 320.68, -176), V(4, 329.59, -90),
                V(30, 329.59, -20), V(132, 297.61, 72)
            },
            ["Western maintenance camera"] = new[]
            {
                V(-104, 319.62, -502), V(-34, 321.61, -436), V(-2, 329.59, -424)
            },
            ["Incubation camera"] = new[]
            {
                V(126, 329.59, -268), V(62, 321.63, -314)
            },
            ["Trench"] = new[]
            {
                V(91, 293.81, 67), V(82, 294.81, 84)
            },
            ["Upper yard"] = new[]
            {
                V(66, 305.68, 118), V(74, 305.43, 118)
            }
        };

        // Individual client-floor segments avoid unwalkable corners of the baked path
        // around the generator rims. Check the corridor on both sides of each segment.
        internal static Dictionary<string, Vector3[]> GeneratorWalks() => new()
        {
            ["Across the generator ring"] = new[]
            {
                V(74, 305.43, 118), V(-19, 302.6, 154), V(-19, 302.19, 160),
                V(-25, 302.22, 163), V(-25, 302.19, 175), V(-22, 302.19, 178),
                V(-25, 301.59, 178), V(-25, 301.59, 181), V(-22, 302.19, 181),
                V(-26, 305.81, 196)
            },
            ["Generator 1 east"] = new[]
            {
                V(74, 305.43, 118), V(81.5, 306, 118), V(90, 305.18, 122)
            },
            ["Generator 1 north"] = new[]
            {
                V(74, 305.43, 118), V(72.5, 305.5, 119.5), V(72.5, 305.06, 122.5),
                V(74, 305.06, 132)
            },
            ["Generator 2 west"] = new[]
            {
                V(-26, 305.81, 196), V(-29, 306.3, 196), V(-36, 305.81, 200)
            },
            ["Generator 2 north"] = new[]
            {
                V(-26, 305.81, 196), V(-24.5, 304.5, 194.5), V(-21.5, 306.37, 197.5),
                V(-21.5, 307.37, 199), V(-21.5, 307.56, 203.5), V(-20, 308.56, 205),
                V(-26, 306.1, 214), V(-26, 305.78, 216)
            },
            ["Western slope"] = new[]
            {
                V(-36, 305.81, 200), V(-54, 302.19, 182), V(-56, 302.19, 176),
                V(-58, 302.75, 174), V(-58, 302.79, 172), V(-62, 303.43, 170),
                V(-62, 305.93, 160), V(-86, 310.18, 128), V(-94, 306.18, 120),
                V(-102, 305.06, 56), V(-116, 305.93, 16)
            },
            ["Generator 3 east"] = new[]
            {
                V(-116, 305.93, 16), V(-107, 305.56, 11), V(-100, 305.93, 12)
            },
            ["Generator 3 north"] = new[]
            {
                V(-116, 305.93, 16), V(-106, 306.81, 26)
            },
            ["Southern slope"] = new[]
            {
                V(-116, 305.93, 16), V(-118, 307.06, 14), V(-118, 309.81, 8),
                V(-130, 309.06, -24)
            },
            ["Generator 4 east"] = new[]
            {
                V(-130, 309.06, -24), V(-124, 308.93, -36)
            },
            ["Generator 4 north"] = new[]
            {
                V(-130, 309.06, -24), V(-131.5, 308.68, -22.5), V(-136, 309.18, -20)
            }
        };

        [TestMethod]
        public void TheRouteToAllFourGeneratorsCanBeWalkedBack()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = AbyssInstance.Enter(h, 2190);
            var nav = copy.NavMesh;
            var data = F.ClientData();
            var map = h.World.MapInfoEntries.AsNoTracking().Single(r => r.Id == 2190).MapName;
            using var meshes = new MeshLibrary(data, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(data, "maps", map), meshes, 1);
            var failures = new List<string>();
            void Check(Dictionary<string, Vector3[]> paths, bool followNav)
            {
                foreach (var (label, path) in paths)
                    foreach (var (a, b) in path.Zip(path.Skip(1)))
                        foreach (var (from, to) in new[] { (a, b), (b, a) })
                        {
                            var track = new List<Vector3>();
                            var error = followNav
                                ? AshenFixBTests.ClientFloorWalk(nav, geometry, nav.NearestInColumn(from, 2) ?? from, nav.NearestInColumn(to, 2) ?? to)
                                : AshenFixBTests.ClientFloorLine(geometry, new[] { from, to }, to, halfWidth: 0.5f, track: track);
                            if (error != null || track.Any(p => LavaDamage.InLava(map, p)))
                                failures.Add($"{label} {from} -> {to}: {error ?? "lava"}");
                        }
            }
            Check(GarrisonWalks(), true);
            Check(GeneratorWalks(), false);
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
