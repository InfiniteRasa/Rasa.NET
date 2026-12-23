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
        [DataRow(2190U, 72)]
        [DataRow(2155U, 51)]
        [DataRow(2203U, 16)]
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
            var enemies = pools.Where(p => new[] { p.Creature1Id, p.Creature2Id, p.Creature3Id, p.Creature4Id, p.Creature5Id, p.Creature6Id }
                .Any(id => id != 0 && CreatureManager.Instance.LoadedCreatures.TryGetValue(id, out var c) && c.TargetCategory == TargetCategory.Hostile))
                .ToArray();
            foreach (var pool in pools.Where(p => p.Id is >= 810000 and < 811000 || p.Id == 531021))
            {
                var point = V(pool.PosX, pool.PosY, pool.PosZ);
                points.Add(($"pool {pool.Id}", point, 0.5f));
                var hostile = enemies.Contains(pool);
                if (!hostile)
                    Assert.IsTrue(BehaviorManager.NeverMoves(CreatureManager.Instance.LoadedCreatures[pool.Creature1Id]));
                foreach (var enemy in enemies.Where(p => p.Id != pool.Id))
                {
                    var gap = Vector2.Distance(new(point.X, point.Z), new((float)enemy.PosX, (float)enemy.PosZ))
                        - (float)(pool.Radius + enemy.Radius);
                    Assert.IsGreaterThanOrEqualTo(hostile ? 60f : 34f, gap, $"pool {pool.Id} and hostiles {enemy.Id}");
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
            ["Braden's investigation"] = new[]
            {
                V(-54, 321.61, -567), V(-65, 321.61, -513), V(-90, 319.62, -512),
                V(-103, 320.8, -510), V(-99, 319.99, -493), V(-80, 329, -470),
                V(-79, 329, -455), V(-52, 321.61, -441), V(-44, 321.61, -439),
                V(-2, 329.59, -424), V(88, 329, -336), V(98, 320.73, -308),
                V(106, 320.13, -304), V(106, 320.61, -292), V(94, 320.61, -292),
                V(82, 329, -256), V(126, 329.59, -268), V(128, 329.6, -240),
                V(-22, 320.68, -176), V(4, 329.59, -90), V(32, 329.59, -63),
                V(24, 329.59, -65), V(40, 329.59, -67), V(32, 329.59, -69),
                V(132, 297.61, 72)
            },
            ["Harvesting chamber"] = new[]
            {
                V(126, 329.59, -268), V(152, 329, -233), V(152, 321, -214),
                V(152, 321, -202), V(150, 321.29, -194), V(128, 321.61, -201),
                V(128, 321.61, -194), V(124, 321.61, -168), V(142, 321.61, -156), V(156, 321.61, -154),
                V(168, 321, -136), V(172, 321.18, -132), V(170, 321.61, -148),
                V(190, 321.56, -134), V(192, 321, -168), V(190, 321.43, -171)
            },
            ["Lower batteries"] = new[]
            {
                V(91, 293.81, 67), V(-61, 279.55, -18), V(13, 293.84, 96),
                V(82, 294.81, 84)
            },
            ["Landing zone"] = new[]
            {
                V(69, 301.68, 228), V(67, 301.68, 250), V(55, 302.43, 274),
                V(61, 302.68, 290), V(19, 303.06, 334), V(17, 305.31, 344),
                V(9, 305.81, 358), V(-5, 303.06, 358)
            },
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

        // Winding approaches around the generator rims and across the bridges.
        internal static Dictionary<string, Vector3[]> GeneratorWalks() => new()
        {
            ["West battery"] = new[]
            {
                V(66, 305.68, 118), V(2, 305.06, 146), V(-64, 306.11, 150),
                V(-74, 305.68, 154), V(-78, 306.37, 158), V(-78, 306.06, 168)
            },
            ["East battery"] = new[]
            {
                V(66, 305.68, 118), V(78, 304.68, 132), V(100, 305.74, 152),
                V(112, 305.81, 158)
            },
            ["Crossing both bridges"] = new[]
            {
                V(66, 305.68, 118), V(70, 297.43, 182), V(69, 298.93, 196),
                V(69, 300.25, 200.5), V(69, 301.68, 228)
            },
            ["Across the generator ring"] = new[]
            {
                V(74, 305.43, 118), V(-18, 302.93, 154), V(-18.25, 302.19, 160),
                V(-24, 302.19, 162), V(-24, 302.19, 188), V(-26, 305.81, 196)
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
                V(-26, 305.81, 196), V(-16, 303.93, 178.5), V(-16, 303.81, 176),
                V(-13.5, 307, 173.5), V(-8.5, 310.56, 176), V(-23.5, 305.68, 216),
                V(-26, 305.78, 216)
            },
            ["Western slope"] = new[]
            {
                V(-36, 305.81, 200), V(-54, 302.19, 182), V(-56, 302.19, 177),
                V(-58.75, 302.76, 174), V(-69, 305.56, 149), V(-88, 309.06, 126),
                V(-94, 306.18, 120), V(-100, 306.31, 69), V(-116, 305.93, 16)
            },
            ["Generator 3 east"] = new[]
            {
                V(-116, 305.93, 16), V(-107, 305.56, 11), V(-104.55, 306.76, 11.14),
                V(-100, 305.93, 12)
            },
            ["Generator 3 north"] = new[]
            {
                V(-116, 305.93, 16), V(-106, 306.81, 26)
            },
            ["Southern slope"] = new[]
            {
                V(-116, 305.93, 16), V(-118, 306.84, 14.25), V(-118, 309.81, 8),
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

        internal static Dictionary<string, Vector3[]> GarrisonExit() => new()
        {
            ["Garrison to Tampeii waypoint"] = new[]
            {
                V(630.7, 537.61, 283.4), V(517, 504, 282), V(508, 503.6, 281.7),
                V(394.4, 503.62, 282), V(358, 505.61, 282), V(350, 505.76, 246),
                V(340, 505.61, 218), V(318, 509.62, 236), V(306, 513.61, 218),
                V(285, 545, 156), V(318, 542, 80), V(350, 550, 74),
                V(401, 538, -78), V(409, 542, -115)
            },
            ["Archeron waypoint to Melbourne"] = new[]
            {
                V(-95, 555.47, 281), V(-100, 555.47, 288), V(-97, 555.47, 291),
                V(-112, 554.34, 300)
            }
        };

        [TestMethod]
        public void TheRouteToAllFourGeneratorsCanBeWalkedBack() =>
            CheckRoutes(2190, GarrisonWalks(), GeneratorWalks());

        [TestMethod]
        public void BackToMelbourneByTheTwoKnownWaypoints() =>
            CheckRoutes(2028, GarrisonExit(), new());

        internal static Dictionary<string, Vector3[]> TampeiiWalks() => new()
        {
            ["Officers and storage"] = new[]
            {
                V(140.55, 56, 143.25), V(139, 56, 136), V(142, 56, 136),
                V(139, 56, 133), V(140.6, 56, 128), V(173, 48.5, 108),
                V(172, 48.5, 133), V(173, 48.5, 108), V(172, 48.5, 86),
                V(188, 48.5, 50)
            },
            ["Machinery and controls"] = new[]
            {
                V(188, 48.5, 50), V(188, 43, 24), V(188, 40.53, -5),
                V(183, 40.5, -26), V(164, 40.5, -23), V(147, 40.04, -24),
                V(128, 40.04, -26), V(116, 48.5, -87), V(114, 48.5, -123),
                V(116, 48.5, -87), V(128, 40.04, -26), V(110, 39.85, -23),
                V(75, 32.53, -24), V(40, 32.53, -24), V(19, 32.53, -24)
            },
            ["Scanner"] = new[]
            {
                V(128, 40.04, -26), V(122, 48.5, 63), V(74, 48.5, 29),
                V(118, 48.5, 45), V(116, 48.5, -87)
            },
            ["Patch's lair"] = new[]
            {
                V(-63, 1.28, 176), V(-64, 1.28, 184), V(-64, 1.24, 216),
                V(-64, 1.28, 248), V(-64, 1.03, 264), V(-64, 1.32, 314)
            },
            ["Warhead and tools"] = new[]
            {
                V(-151, 8.18, 120), V(-161, 8.3, 112), V(-151, 7.18, 114),
                V(-133, 3.93, 44), V(-149, 4.66, 58), V(-63, 0.15, 150),
                V(-63, 1.28, 176)
            },
            ["Guards"] = new[]
            {
                V(-63, 0.15, 150), V(-39, 3.18, 136), V(-63, 0.15, 150),
                V(-111, 4.18, 136), V(-85, 3.18, 126), V(-75, 4.3, 112),
                V(-71, 4.18, 86), V(-117, 4.55, 90), V(-151, 7.18, 114)
            },
            ["Nests and generator"] = new[]
            {
                V(-51, 3.8, 26), V(-49, 3.47, 30), V(-13, 3.8, 56),
                V(-11, 4.68, 70), V(-149, 4.66, 58), V(-153, 4.18, 8),
                V(-149, 1.3, -38), V(-153, 4.18, 8), V(-95, 4.18, 78),
                V(-149, 4.66, 58), V(-49, 3.47, 30), V(-51, 3.8, 26)
            },
            ["Patch defences"] = new[]
            {
                V(-64, 1.24, 242), V(-64, 0, 268), V(-64, 0, 278),
                V(-83, 0, 295), V(-83, 0.7, 326), V(-45, 0.7, 326),
                V(-45, 0, 295), V(-64, 1.32, 314), V(-64, 0, 268)
            }
        };

        internal static Dictionary<string, Vector3[]> TampeiiGround() => new()
        {
            ["Hall threshold"] = new[]
            {
                V(19, 32.53, -24), V(10, 32.02, -24), V(8.5, 32.34, -23.5),
                V(8, 32.33, -23), V(7, 32.33, -24), V(-3, 31.81, -24)
            },
            ["Down to the lava fields"] = new[]
            {
                V(-3, 31.81, -24), V(-1, 19.3, -60), V(-19, 7.68, -156),
                V(-29, 10.05, -166), V(-41, 12.55, -166), V(-55, 6.93, -160),
                V(-77, 2.97, -114), V(-81, 4.93, -96), V(-66.75, 6.19, -72),
                V(-63, 7.56, -70), V(-45, 2.68, -42), V(-47, 4.55, -30),
                V(-51, 3.8, 26), V(-53, 3.65, 28), V(-57, 3.37, 40),
                V(-55, 2.68, 46), V(-55, 3.05, 48), V(-75, 4.3, 112)
            },
            ["Under the gantry"] = new[]
            {
                V(-75, 4.3, 112), V(-63, 1.28, 176)
            },
            ["Missile rack"] = new[]
            {
                V(-75, 4.3, 112), V(-93, 6.3, 108), V(-103, 4.18, 102),
                V(-107, 4.18, 102), V(-115, 6.43, 106), V(-117, 5.93, 104),
                V(-119, 4.93, 104), V(-133.95, 4.86, 106.15), V(-135, 4.89, 106),
                V(-151, 4.18, 108), V(-153, 5.8, 110), V(-151, 8.18, 120)
            }
        };

        [TestMethod]
        public void TampeiiFromTheOfficersToTheLavaFieldsAndBack() => CheckRoutes(2155, TampeiiWalks(), TampeiiGround());

        internal static Dictionary<string, Vector3[]> ArcheronApproach() => new()
        {
            ["Charon to Archeron on foot"] = new[]
            {
                V(-7.5, 534.26, -166.7), V(-17, 534.09, -148), V(-17, 534.09, -142),
                V(-47, 531.47, -38), V(-41, 529.97, -32), V(-41, 529.56, 14),
                V(-39, 526.63, 18), V(-41, 521.56, 38), V(-39, 518.63, 42),
                V(-41, 516.04, 56), V(-39, 516.52, 64), V(-41, 516.74, 64),
                V(-46, 514.76, 72), V(-46, 517.48, 90), V(-47.5, 517.42, 92.5),
                V(-48, 516.59, 112.5), V(-50, 516.06, 115), V(-47, 515.3, 141),
                V(-48, 516.67, 144), V(-48, 516.88, 145), V(-60, 514.88, 161),
                V(-62, 518.99, 171), V(-61.75, 519.02, 171.05), V(-62, 520.34, 173),
                V(-70, 524.27, 177), V(-72, 525.64, 179), V(-66, 530.18, 185),
                V(-62, 537.39, 203), V(-66, 541.35, 221), V(-76, 540.06, 229),
                V(-90, 537.7, 229), V(-98, 538.22, 235), V(-104, 550.4, 263),
                V(-96, 556.22, 271), V(-95, 555.47, 281)
            }
        };

        internal static Dictionary<string, Vector3[]> RuinsApproach() => new()
        {
            ["Settlement waypoint to the dome"] = new[]
            {
                V(409.04688, 542.28, -114.91), V(464, 556, -10), V(528, 566.72, 0), V(546, 576.62, 44)
            }
        };

        // The Brann dome has the same ramp as Ashoka. Inside this one a flat terrain
        // sheet at 576.38 runs through it. Use the actual corridor mesh here only.
        // Origin and axis from the client's ramp 9771 and instance entrance 25230.
        internal static bool InDome(Vector3 at)
        {
            var x = at.X - 552.9536f;
            var z = at.Z - 60.4700f;
            var along = 0.7529f * x + 0.6581f * z;
            return along >= -2 && along <= 33 && Math.Abs(0.6581f * x - 0.7529f * z) <= 4;
        }

        internal static Dictionary<string, Vector3[]> DomeRamp() => new()
        {
            ["Brann ramp to Tampeii"] = new[]
            {
                V(546, 576.62, 44), V(544, 577.03, 50), V(544, 577.03, 52),
                V(552.95, 577, 60.47), V(573.58, 569.5, 78.59)
            }
        };

        [TestMethod]
        public void CharonToArcheronBeforeLearningTheWaypointAndTheRampToTampeii()
        {
            var paths = ArcheronApproach();
            foreach (var pair in DomeRamp())
                paths.Add(pair.Key, pair.Value);
            CheckRoutes(2028, RuinsApproach(), paths, InDome);
        }

        internal static Dictionary<string, Vector3[]> SectionFiveEntrance() => new()
        {
            ["From the Section Five pad to Omega Labs"] = new[]
            {
                V(-714.57, 544.5, -151.96), V(-748, 544.5, -115), V(-868, 544.5, -81.75)
            }
        };

        internal static Dictionary<string, Vector3[]> LabWalks() => new()
        {
            ["Agents and damaged corridor"] = new[]
            {
                V(0.08, 268.5, -490.3), V(-12, 268.5, -446), V(7, 268.5, -445),
                V(-12, 268.5, -446), V(-5, 268.5, -430), V(-33, 268.5, -391),
                V(-46, 268.81, -369), V(-32.22, 268.63, -341.22), V(-46, 260.1, -272)
            },
            ["Five departments"] = new[]
            {
                V(-50.5, 260, -272), V(-70, 256, -269), V(-63, 256, -280),
                V(-9, 244, -214), V(-8, 244, -212), V(-8, 244, -191),
                V(136, 240, -132), V(146, 240, -149), V(109, 226, -223),
                V(98, 226, -230), V(60, 220.5, -302), V(23, 220, -287),
                V(20, 220, -302)
            },
            ["Holding and missile control"] = new[]
            {
                V(20, 220, -302), V(-18, 244.5, -121), V(18, 188, -34),
                V(0, 188, -31), V(-12, 180.03, 38)
            },
            ["Silo scaffolding and Sandorf's quarters"] = new[]
            {
                V(-28, 188, 82), V(-30, 188, 60), V(-34, 188, 38),
                V(-45, 195.52, 46), V(-47, 195.51, 42), V(-46, 195.51, 48),
                V(-43, 195.53, 42), V(-43, 195.51, 49), V(-45, 195.52, 46)
            }
        };

        internal static Dictionary<string, Vector3[]> LabGround() => new()
        {
            ["Ward entrance"] = new[]
            {
                V(-46, 260.1, -272), V(-50, 260, -273), V(-50.5, 260, -272)
            }
        };

        [TestMethod]
        public void SectionFiveAndOmegaLabsFromTheAgentsToTheLaunchPlatform()
        {
            CheckRoutes(2028, SectionFiveEntrance(), new());
            CheckRoutes(2203, LabWalks(), LabGround());
        }

        private static void CheckRoutes(uint id, Dictionary<string, Vector3[]> byMesh, Dictionary<string, Vector3[]> byFloor,
            Func<Vector3, bool> meshFloorOnly = null)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = id == 2028 ? AbyssIcarusTests.EnterAbyss(h) : AbyssInstance.Enter(h, id);
            var nav = copy.NavMesh;
            var data = F.ClientData();
            var map = h.World.MapInfoEntries.AsNoTracking().Single(r => r.Id == id).MapName;
            using var meshes = new MeshLibrary(data, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(data, "maps", map), meshes, 1);
            var failures = new List<string>();
            foreach (var (label, path) in byMesh)
                foreach (var (a, b) in path.Zip(path.Skip(1)))
                    foreach (var (from, to) in new[] { (a, b), (b, a) })
                    {
                        var error = AshenFixBTests.ClientFloorWalk(nav, geometry, nav.NearestInColumn(from, 2) ?? from, nav.NearestInColumn(to, 2) ?? to);
                        if (error != null)
                            failures.Add($"{label} {from} -> {to}: {error}");
                    }
            foreach (var (label, path) in byFloor)
            {
                // In addition to single segments, keep the same stride through every corner.
                // Restarting at each point can miss a ledge when the player walks continuously.
                void Walk(Vector3[] route)
                {
                    var track = new List<Vector3>();
                    var error = AshenFixBTests.ClientFloorLine(geometry, route, route[^1], meshFloorOnly, halfWidth: 0.5f, track: track);
                    if (error != null || track.Any(p => LavaDamage.InLava(map, p)))
                        failures.Add($"{label} {route[0]} -> {route[^1]}: {error ?? "lava"}");
                }
                Walk(path);
                Walk(path.Reverse().ToArray());
                foreach (var (a, b) in path.Zip(path.Skip(1)))
                {
                    Walk(new[] { a, b });
                    Walk(new[] { b, a });
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
        }
    }
}
