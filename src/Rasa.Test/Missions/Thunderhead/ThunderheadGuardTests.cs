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
using Rasa.Services.Preloader.Missions.Marshes;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Structures.World;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;
    using Spy = ThunderheadSpyOnSomethingV1;
    using VC = ThunderheadViddiaNpcsV1;
    using Anklets = ThunderheadTrackingAnkletsV1;
    using Salvage = ThunderheadScientificSalvageV1;
    using Chain = ThunderheadViddiaChainNpcsV1;
    using Core = ThunderheadCoreOfTheProblemV1;
    using F = MarshesClientFloorTests;

    /// <summary>
    /// The Marshes, Crucible and Ashen playtest lessons held for Ligo Thunderhead set 1:
    ///  - every friendly NPC of the set (Jacobs new; Howry, Dempster, MacGruber upstream's) stands still, outside every hostile
    ///    automatic pool's circle by a creature's reach, with no floor over its head, on a client floor;
    ///  - every marker on Ligo Thunderhead stands on the navmesh and a client floor; the monitors stand on a client floor;
    ///  - the walks of the play sheet (Places) go on the client's floor with a player's width (0.5 m each side) both ways, the
    ///    start moved 0.13, 0.27 and 0.4 m along the first stretch too, and keep 30 m outside every hostile pool that is not the leg's own;
    ///  - Thunderhead_substation_e104's Up and Down are plain SQL, safe to run twice (#205).
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadGuardTests
    {
        private const uint Map = ThunderheadMissionDataV1.MapContextId;
        private const float HalfWidth = 0.5f;
        private const float HostileClearance = 30;

        private static readonly uint[] Friends = { N.Jacobs, N.Howry, N.Dempster, N.MacGruber, VC.Yrun, VC.Irial, VC.Swona, VC.Cisra, Chain.Nuren, Chain.Dyro };

        /// <summary>The set's new hostile and friendly pools (sets 1 and 2).</summary>
        private static readonly uint[] SetPools = N.Pools.Concat(VC.Pools).Concat(Chain.Pools).ToArray();

        /// <summary>The set's objects on the ground: 1562's monitors, 1225's bodies, 1884's black box.</summary>
        private static IEnumerable<(string Label, Vector3 At)> Objects() =>
            Spy.Discs.Select(disc => ($"monitor {disc.Letter}", new Vector3(disc.At.X, disc.At.Y, disc.At.Z)))
                .Concat(Anklets.CorpsesAt.Select((at, index) => ($"body {index + 1}", new Vector3(at.X, at.Y, at.Z))))
                .Append(("the black box", new Vector3(Salvage.GiverAt.X, Salvage.GiverAt.Y, Salvage.GiverAt.Z)))
                .Append(("the Brann terminal", new Vector3(Core.TerminalAt.X, Core.TerminalAt.Y, Core.TerminalAt.Z)));

        private static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

        internal static readonly Vector3 Entrance = V(906, 448.4, 480.3);   // E-104's door to the valley (the probe of 2026-11-15)
        /// <summary>The valley end of the navmesh's line through E-104's door (fix A, row 1 b): the valley's walks start and end here.</summary>
        internal static readonly Vector3 DoorLine = V(856, 447.4, 482);

        /// <summary>The Viddia hospital 172 (World DB).</summary>
        internal static readonly Vector3 ViddiaHospital = V(0.25381, 337.2181, -437.22839);

        /// <summary>The hospital east out of the camp and along the base road to (568, -424) (ScratchFlood A*, 2026-11-15).</summary>
        internal static readonly Vector3[] ViddiaToBaseRoad =
        {
            V(0.25381, 337.2181, -437.22839), V(-6, 337.2, -434), V(-8, 337.2, -436), V(-10, 337.29, -444), V(-10, 337.57, -446), V(-4, 337.24, -450),
            V(8, 337.24, -448), V(12, 337.2, -446), V(24, 338.6, -446), V(40, 339.26, -440), V(36, 337.29, -420), V(40, 337.69, -416), V(92, 340.88, -428),
            V(117, 346.05, -451.6), V(124, 345.38, -444), V(272, 373.44, -432), V(400, 366.05, -454), V(408, 356.46, -440), V(500, 345.74, -440),
            V(544, 343.64, -408), V(568, 343.33, -424)
        };
        internal static readonly Vector3 AshenDoor = V(874.6, 427.16, 670.1);  // map link 86's arrival, to Ashen Desert

        /// <summary>
        /// The play sheet's walks: label, corners (start first, end last), whether the way back is walked too, the hostile pools
        /// that are the leg's own (its targets). The corners are a client-floor search's (ScratchFlood A*, the probe of
        /// 2026-11-15; ESTIMATE of a player's line). Thunderhead Base to E-104 is one way: no mission sends the player back.
        /// </summary>
        internal static readonly (string Label, Vector3[] Corners, bool Back, uint[] Own)[] Places =
        {
            ("waypoint 85 to Jacobs", new[] { V(679.3, 339.2, -521.4), V(680, 339.2, -516), V(708, 339.2, -488), V(704, 339.25, -480), V(700, 339.27, -475) }, true, Array.Empty<uint>()),
            ("waypoint 178 to Howry", new[] { V(984.1, 436.22, 450.1), V(990, 436.2, 472), V(986, 437.7, 474), V(960, 440.6, 472), V(958, 440.6, 470), V(955.3, 440.6, 455.2) }, true, Array.Empty<uint>()),
            // Fix A (to-fix row 1 b, real client 2026-11-15): the valley's walks meet E-104 at DoorLine and go to Howry by the
            // navmesh's line through the door (z 474-482): the walks back to the door from north of that line stopped on the rock
            // at (883-900, 449, 483-491) (AshenFixBTests.RefusedSlopes). ScratchFlood A*, 2026-11-15.
            ("Howry to the door line", new[] { V(955.3, 440.6, 455.2), V(950, 440.6, 470), V(948, 440.6, 472), V(936, 443.95, 474), DoorLine }, true, Array.Empty<uint>()),
            ("the door line to monitor L", new[] { DoorLine, V(870, 442.49, 506), V(848, 433.51, 530), V(840, 427.66, 555) }, true, Array.Empty<uint>()),
            ("monitor L to M", new[] { V(840, 427.66, 555), V(810, 427.74, 600) }, true, Array.Empty<uint>()),
            ("monitor M to N", new[] { V(810, 427.74, 600), V(786, 421.79, 576), V(716, 415.57, 555) }, true, Array.Empty<uint>()),
            ("monitor N to O", new[] { V(716, 415.57, 555), V(765, 419.66, 515) }, true, Array.Empty<uint>()),
            ("monitor O to the door line", new[] { V(765, 419.66, 515), V(822, 431.08, 496), V(824, 435.96, 490), DoorLine }, true, Array.Empty<uint>()),
            // Fix A (to-fix row 2): pool 800003 moved off 1560's way to (840, 444.35, 360); its legs anew (ScratchFlood A*, 2026-11-15).
            // To-fix row 10 (real client 2026-11-15): (856, 482) -> (842, 466) stopped at (849.0, 446.1, 474.8) twice; the real
            // client's working path (y: the navmesh's lower floor).
            ("the door line to Thrax pool 800003", new[] { DoorLine, V(854, 447.51, 482), V(849, 445.6, 478), V(844, 445.88, 473), V(839, 445.55, 468),
                V(833, 445.23, 463), V(828, 444.32, 457), V(822, 443.91, 452), V(821, 444.14, 446), V(822, 442.93, 439), V(823, 441.34, 431),
                V(824, 441.12, 424), V(824, 440.69, 420), V(840, 444.35, 360) }, true, Thrax),
            ("Thrax pool 800003 to 800005", new[] { V(840, 444.35, 360), V(798, 433.92, 388), V(718, 402.86, 404), V(690, 403.38, 405) }, true, Thrax),
            ("Thrax pool 800005 to 800004", new[] { V(690, 403.38, 405), V(698, 404.54, 422), V(720, 413.32, 465) }, true, Thrax),
            ("Thrax pool 800004 to the door line", new[] { V(720, 413.32, 465), V(800, 432.54, 478), DoorLine }, true, Thrax),
            // Fix A (row 1 a): the walk ends at (645, 525), 15 m east of Juroaz; (674, 524) was 44.5 m from him.
            ("the door line to Juroaz", new[] { DoorLine, V(822, 434.93, 490), V(834, 431.04, 500), V(754, 420.95, 520), V(674, 407.46, 524), V(645, 405.12, 525) }, true, Thrax.Append(N.JuroazPool).ToArray()),
            ("the door line to the Ashen door", new[] { DoorLine, V(874, 444, 516), V(888, 432.39, 582), V(884, 428.75, 586), V(878, 427.89, 660), AshenDoor }, true, Array.Empty<uint>()),
            // Set 2, the Viddia Syndicate Camp (ScratchFlood A*, 2026-11-15). The camp's waypoint 88 is never gained (class 0,
            // upstream C38, real client): the walks start at its hospital 172, where a player comes back, or at Jacobs.
            ("the Viddia hospital to Irial", new[] { ViddiaHospital, V(-6, 337.2, -434), V(-2, 337.42, -432), V(1.9, 337.46, -428.4) }, true, Array.Empty<uint>()),
            // Set 3 (to-fix row 7, real client 2026-11-15): Yrun moved to (-12, 337.25, -428), open ground west of the hut.
            ("the Viddia hospital to Yrun", new[] { ViddiaHospital, V(-8, 337.2, -434), V(-12, 337.25, -428) }, true, Array.Empty<uint>()),
            ("the Viddia hospital to Nuren", new[] { ViddiaHospital, V(-8, 337.2, -434), V(-14, 337.2, -436) }, true, Array.Empty<uint>()),
            ("Irial to body 1", new[] { V(1.9, 337.46, -428.4), V(-18, 337.2, -444), V(-38, 337, -444), V(-70, 339.5, -430) }, true, Array.Empty<uint>()),
            ("body 1 to 2", new[] { V(-70, 339.5, -430), V(-70, 339.45, -460) }, true, Array.Empty<uint>()),
            ("body 2 to 3", new[] { V(-70, 339.45, -460), V(-92, 342.54, -470), V(-100, 343.28, -470) }, true, Array.Empty<uint>()),
            ("body 3 to 4", new[] { V(-100, 343.28, -470), V(-110, 341.88, -440) }, true, Array.Empty<uint>()),
            ("body 4 to 5", new[] { V(-110, 341.88, -440), V(-140, 338.39, -430) }, true, Array.Empty<uint>()),
            // To-fix row 8 (real client 2026-11-15): the walk back from 6 stuck once at (-146, 339.5, -406.5); the navmesh's path.
            ("body 5 to 6", new[] { V(-140, 338.39, -430), V(-149.2, 338.6, -421.67), V(-150, 339.5, -400) }, true, Array.Empty<uint>()),
            // 6 and back: from 6 to 7 a rock stands at knee height by (-154, -399).
            ("body 5 to 7", new[] { V(-140, 338.39, -430), V(-180, 340.39, -430) }, true, Array.Empty<uint>()),
            ("body 7 to 9", new[] { V(-180, 340.39, -430), V(-160, 339.04, -450) }, true, Array.Empty<uint>()),
            ("body 9 to 8", new[] { V(-160, 339.04, -450), V(-174, 339.26, -446), V(-176, 339.6, -450), V(-176, 339.86, -454), V(-170, 339.4, -470) }, true, Array.Empty<uint>()),
            ("body 8 to 10", new[] { V(-170, 339.4, -470), V(-178, 340.04, -450), V(-156, 339.09, -436), V(-144, 338.2, -434), V(-114, 342.7, -448), V(-110, 342.55, -454), V(-110, 344.99, -510) }, true, Array.Empty<uint>()),
            ("body 10 to Irial", new[] { V(-110, 344.99, -510), V(-96, 343.39, -494), V(-68, 341.12, -486), V(-36, 337.13, -458), V(-30, 337.37, -458), V(-6, 337.2, -434), V(-2, 337.42, -432), V(1.9, 337.46, -428.4) }, true, Array.Empty<uint>()),
            ("the Viddia hospital to the black box", ViddiaToBaseRoad.Concat(new[] { V(556, 345.62, -404), V(548, 343.14, -364), V(560, 348.11, -312), V(584, 353.43, -152), V(572, 345.29, -95) }).ToArray(), true, new[] { VC.GrundranPool }),
            ("the black box to Grundran", new[] { V(572, 345.29, -95), V(535, 337.46, -95) }, true, new[] { VC.GrundranPool }),
            // A travel route, one way (1898: Jacobs sends the player to Swona): the base road west, by (400, 366, -454) and the gully
            // at (117, 345.6, -451.6) (real client: the base to Viddia walk stuck on the ridge at (125.7, 352.5, -463.2)).
            ("Jacobs to the Viddia hospital", new[] { V(700, 339.27, -475), V(708, 339.25, -484), V(704, 339.2, -492), V(688, 339.26, -508), V(640, 340.62, -492) }
                .Concat(ViddiaToBaseRoad.Reverse()).ToArray(), false, null),
            // A travel route (1898: Swona sends the player to Cisra; 1230: Yrun sends the player to Dyro): west to the Larai tower's
            // foot and onto lift 576 (real client 2026-11-15: lift 576 PASS both ways). Both ways since set 3 (1233: Dyro sends the
            // player to Viddia). 1230's ambush area is on it at (-268, -356).
            ("the Viddia hospital to the Larai lift", new[]
            {
                ViddiaHospital, V(-6, 337.2, -434), V(-18, 337.2, -444), V(-38, 337, -444), V(-70, 339.5, -430), V(-156, 339.12, -428), V(-268, 337.13, -356),
                V(-308, 335.18, -296), V(-372, 343.55, -296), V(-392, 356.47, -308), V(-393.2, 356.4, -293.67), V(-398, 356.6, -289.27), V(-412.4, 361, -288.87),
                V(-419.2, 363.6, -288.87), V(-424.4, 363.8, -289.27), V(-436, 364.94, -292),
                V(-484, 368.1, -304), V(-532, 365.52, -296), V(-532, 365.54, -248), V(-528, 366.22, -228), V(-536, 366.45, -216), V(-536, 367.2, -210),
                V(-536.0039, 367, -202.75781)
            }, true, null),
            // From the edge of lift 847's pad: the pad is an object (class 29648), the map's deck has a hole under it.
            // To-fix row 9 (real client 2026-11-15): Cisra is talked to from (-533.6, -205.0), not from the arrival (pm 274).
            ("the Larai deck to Cisra's talk spot", new[] { V(-536, 380.5, -202.6), V(-534.8, 380.5, -203.5), V(-533.57, 380.46, -205.08) }, true, Array.Empty<uint>()),
            // Set 3: from deck pad 847 (real client 2026-11-15: arrival (-536.0, 380.6, -202.6)) to Dyro.
            ("the Larai deck to Dyro", new[] { V(-536, 380.5, -202.6), V(-534.7, 380.45, -203.6), V(-533.9, 380.6, -206.4) }, true, Array.Empty<uint>()),
            // Set 3, 1227 / 1233: west of the camp past the bodies' field to the Abomination at TaRapedia's place (ScratchTh3Probe,
            // navmesh corners checked on the client floor, 2026-11-15).
            ("the Viddia hospital to the Abomination", new[]
            {
                ViddiaHospital, V(-6, 337.2, -434), V(-18, 337.2, -444), V(-38, 337, -444), V(-70, 339.5, -430), V(-156, 339.12, -428),
                V(-277.2, 341, -409.27), V(-284.4, 340.8, -409.27), V(-311.6, 339.4, -415.27), V(-420, 350.68, -450)
            }, true, new[] { Chain.AbominationPool }),
            // Set 3, 1228: on west and up to the Warden Bot facility (two corners moved off the navmesh's line: a 1.11 m step at
            // (-536.3, -440.7) and a 1.1 m climb at (-716.7, -471.1)), past upstream's Warden Bot pool 540001 at its door (the client
            // text's "deep within the Warden Bot controlled territory"; a documented break, docs/thunderhead-playtest.md) and the
            // Flaregashers 540127 on the rock 26 m over the corridor, into the east corridor to the terminal.
            ("the Abomination to the Brann terminal", new[]
            {
                V(-420, 350.68, -450), V(-436.4, 353.8, -446.47), V(-507.2, 388.2, -445.27), V(-536, 400, -446), V(-579.2, 419.6, -434.07),
                V(-595.2, 420.6, -433.67), V(-596, 420.2, -433.67), V(-716, 411.81, -476), V(-745.6, 413, -480.07), V(-783.2, 411.4, -486.47),
                V(-783.6, 411.4, -494.47), V(-785, 411.45, -552)
            }, true, new[] { Chain.AbominationPool, Chain.WardenBot, FacilityFlaregashers }),
            ("Jacobs to Howry", new[]
            {
                // Fix A (to-fix row 1, real client 2026-11-15): round the rock ridge by (760, 90) and (780, 85), through the slope
                // south of (772, 252) by (770, 234) and (769, 242), the client-floor heights; then (ScratchFlood A*) 45 m and more
                // from 1564's moved pool 800003 to the door line and on through the door to Howry (row 1 b).
                V(700, 339.27, -475), V(708, 339.25, -484), V(704, 339.2, -492), V(688, 339.26, -508), V(640, 340.62, -492), V(568, 343.33, -424), V(556, 345.62, -404),
                V(548, 343.14, -364), V(560, 348.11, -312), V(584, 353.43, -152), V(600, 344.13, 0), V(684, 354.93, 56), V(760, 369.3, 90), V(780, 375.3, 85),
                V(808, 389.18, 92), V(812, 395, 116), V(784, 394.55, 192), V(768, 397.82, 228), V(770, 398.72, 234), V(769, 400.4, 242), V(772, 402.77, 252),
                V(786, 431.47, 332), V(806, 437.41, 410), V(816, 442.59, 444), DoorLine, V(936, 443.95, 474), V(948, 440.6, 472), V(950, 440.6, 470), V(955.3, 440.6, 455.2)
            }, false, null)
        };

        private static readonly float[] StartShifts = { 0, 0.13f, 0.27f, 0.4f };

        /// <summary>Upstream's Flaregasher pool 540127 at (-810, 437, -530), on the rock over the Warden Bot facility.</summary>
        private const uint FacilityFlaregashers = 540127;

        private static uint[] Thrax => N.ThraxPools.Select(pool => pool.Pool).ToArray();

        /// <summary>
        /// Every friendly NPC of the set stands ReachClearance (an 18 m AggroRange and 2 m) outside every hostile automatic pool's
        /// circle on Ligo Thunderhead, never moves, has no floor over its head, and the start-up check names none of them.
        /// </summary>
        [TestMethod]
        public void TheNpcsStandStillAndClearOfEveryHostilePool()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness);
            var hostiles = HostilePools(harness);
            Assert.IsGreaterThan(20, hostiles.Count, "Ligo Thunderhead's hostile pools");
            Assert.IsTrue(N.Pools.Where(pool => pool != N.Jacobs).Append(VC.GrundranPool).All(pool => hostiles.Any(row => row.Id == pool)), "Juroaz's, the Thrax and Grundran's pools among them");
            foreach (var id in Friends)
            {
                var npc = SpawnPoolManager.Instance.LoadedSpawnPools.Values.Single(pool => pool.DbId == id);
                Assert.AreEqual(Map, npc.MapContextId, $"pool {id} on Ligo Thunderhead");
                foreach (var hostile in hostiles)
                {
                    var gap = Vector2.Distance(new(npc.Position.X, npc.Position.Z), new((float)hostile.PosX, (float)hostile.PosZ)) - (float)hostile.Radius;
                    Assert.IsGreaterThanOrEqualTo(MarshesNpcsStandStillV1.ReachClearance, gap, $"NPC pool {id} and hostile pool {hostile.Id}");
                }
                foreach (var slot in npc.SpawnSlot)
                    Assert.IsTrue(BehaviorManager.NeverMoves(CreatureManager.Instance.LoadedCreatures[slot.CreatureId]), $"{slot.CreatureId} stands still");
                var over = thunderhead.NavMesh.GroundHeight(npc.Position + new Vector3(0, 2.5f, 0));
                Assert.IsNotNull(over, $"navmesh at {id}");
                Assert.IsLessThan(0.5f, over.Value - npc.Position.Y, $"{id} at {npc.Position}: no floor over its head ({over})");
            }
            var found = SpawnPoolManager.Instance.PoolsTooClose(new List<(uint, Vector3, string)>()).Select(entry => entry.Message).ToList();
            Assert.IsFalse(found.Any(message => message.Contains("of pool 800") || message.StartsWith("spawnpool 800") ||
                Friends.Any(id => message.Contains($"of pool {id}"))), string.Join("\n", found));
        }

        /// <summary>
        /// The NPCs, the monitors and every marker on Ligo Thunderhead stand on a client floor (a walkable surface at most MaxOver
        /// under them, for a marker 2 m) with none just over them; the markers on the navmesh too.
        /// </summary>
        [TestMethod]
        public void EveryPlaceStandsOnAClientFloor()
        {
            const float MarkerHeight = 2;
            var dataDir = F.ClientData();
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness);
            var places = Friends.Select(id => ($"pool {id}", V(Chain.At(id).X, Chain.At(id).Y, Chain.At(id).Z), F.Walkable, F.MaxOver))
                .Concat(Objects().Select(item => (item.Label, item.At, F.NotVertical, F.MaxOver)))
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == ThunderheadMissionDataV1.Revision && entry.MissionId != 1566).AsEnumerable()
                    .Select(entry => ($"marker {entry.MissionId}.{entry.ObjectiveId}/{entry.IndicatorId}", V(entry.PosX, entry.PosY, entry.PosZ), F.Walkable, MarkerHeight)))
                .ToList();
            Assert.HasCount(Friends.Length + Objects().Count() + ThunderheadMissionTests.Indicators - 1, places);
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", MapName(harness)), meshes, 1);
            var (floors, ceilings) = F.Surfaces(geometry, places.Select(place => (place.Item2, place.Item3)).ToList());
            var failures = new List<string>();
            for (var i = 0; i < places.Count; i++)
            {
                var (label, at, _, most) = places[i];
                if (at.Y - floors[i] > most || most == F.MaxOver && !float.IsPositiveInfinity(ceilings[i]))
                    failures.Add(FormattableString.Invariant($"{label} at ({at.X}, {at.Y}, {at.Z}): floor {floors[i]}, ceiling {ceilings[i]}"));
                if (most == MarkerHeight && (thunderhead.NavMesh.GroundHeight(at + new Vector3(0, MarkerHeight, 0)) is not { } y || MathF.Abs(y - at.Y) > MarkerHeight))
                    failures.Add(FormattableString.Invariant($"{label} at ({at.X}, {at.Y}, {at.Z}): off the navmesh"));
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>
        /// The walks of the play sheet (Places) on the client's floor with a player's width, there and (but for the base to
        /// E-104) back, from the start and from the start moved StartShifts along its first stretch; each keeps HostileClearance (2D) outside every
        /// automatic hostile pool's circle that is not its own; the base to E-104 (a travel route past upstream's camps) outside the set's own pools.
        /// </summary>
        [TestMethod]
        public void ThePlaySheetsWalksGoOnTheClientsFloor()
        {
            var dataDir = F.ClientData();
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", MapName(harness)), meshes, 1);
            var hostile = HostilePools(harness);
            var failures = new List<string>();
            var walked = 0;
            foreach (var (label, corners, back, own) in Places)
            {
                var ways = new List<(string, Vector3[])> { ("there", corners) };
                if (back)
                    ways.Add(("back", corners.Reverse().ToArray()));
                foreach (var (direction, way) in ways)
                {
                    // As given and with its start moved StartShifts along its first stretch (as AshenAvernusOutpostTests): the
                    // samples fall elsewhere, so a step or a wall they happen to straddle is not missed.
                    var first = Vector2.Distance(new(way[0].X, way[0].Z), new(way[1].X, way[1].Z));
                    foreach (var shift in StartShifts.Where(shift => shift == 0 || first > shift + 0.05f))
                    {
                        walked++;
                        var line = way.ToList();
                        line[0] = Vector3.Lerp(way[0], way[1], shift / first);
                        if (AshenFixBTests.ClientFloorLine(geometry, line, line[^1], null, HalfWidth) is { } why)
                            failures.Add(FormattableString.Invariant($"{label} {direction} (start +{shift} m): {why}"));
                    }
                }
                // A travel route (own null) passes upstream's camps but keeps HostileClearance from the set's own new pools (fix A,
                // to-fix row 2: 1560's way ran past 1564's pool 800003).
                var others = own != null ? hostile.Where(row => !own.Contains(row.Id)).ToList() : hostile.Where(row => SetPools.Contains(row.Id)).ToList();
                if (AshenWhiteOasisTests.Clearance(corners.ToList(), others) is { } close)
                    failures.Add(FormattableString.Invariant($"{label}: {close.Gap:0.0} m outside hostile pool {close.Pool}'s circle at ({close.At.X:0.0}, {close.At.Y:0.0})"));
            }
            Assert.IsGreaterThanOrEqualTo(Places.Sum(place => place.Back ? 2 : 1), walked, "the walks are walked");
            Assert.IsEmpty(failures, $"{failures.Count}: " + string.Join("; ", failures));
        }

        /// <summary>
        /// To-fix row 9 (real client, 2026-11-15): on the Larai deck Sigal Cisra (upstream's (-533.9, 380.45, -199.4)) is talked
        /// to from (-533.6, 380.46, -205.0) (1898 PASS), and gives pm 274 from lift 847's arrival (-536.0, 380.6, -202.6) and from
        /// (-537.7, 380.5, -207.4); Zupar Dyro (-533.9, 380.6, -206.4) is seen from the arrival and from (-536.0, 380.48,
        /// -207.15). The client's sight rule (MarshesClientFloorTests.ClientSees) gives the same answer at all of them, so the play
        /// sheet's talk spots hold: Cisra from (-533.6, -205.0), Dyro from the arrival.
        /// </summary>
        [TestMethod]
        public void TheLaraiDeckTalkSpotsSeeCisraAndDyro()
        {
            var dataDir = F.ClientData();
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", AshenFixBTests.Thunderhead), meshes, 1);
            var cisra = V(VC.CisraAt.X, VC.CisraAt.Y, VC.CisraAt.Z);
            var dyro = V(Chain.DyroAt.X, Chain.DyroAt.Y, Chain.DyroAt.Z);
            var talk = V(-533.6, 380.46, -205.0);
            var arrival = V(-536.0, 380.6, -202.6);
            var far = V(-537.7, 380.5, -207.4);
            var south = V(-536.0, 380.48, -207.15);
            bool Sees(Vector3 stand, Vector3 target)
            {
                var near = F.Near(geometry, new List<Vector3> { stand, target }, 12)[0];
                return F.FloorAt(near, stand with { Y = stand.Y + 1 }, stand.Y - 1.5f, stand.Y + 1) is { } floor &&
                    F.ClientSees(near, stand with { Y = floor }, F.HumanMale, target, F.HumanMale, out _);
            }
            Assert.IsTrue(Sees(talk, cisra), "Cisra from the talk spot, as the real client");
            Assert.IsFalse(Sees(arrival, cisra), "Cisra not from the arrival, as the real client");
            Assert.IsFalse(Sees(far, cisra), "Cisra not from (-537.7, -207.4), as the real client");
            Assert.IsTrue(Sees(arrival, dyro), "Dyro from the arrival, as the real client");
            Assert.IsTrue(Sees(south, dyro), "Dyro from (-536.0, -207.15), as the real client");
        }

        /// <summary>
        /// To-fix row 7 (real client, 2026-11-15): Zupa Yrun at set 2's (-6, 337.2, -426) talked only from the west (-11, -426); from
        /// (-6, -421) and two places south and south-east the client said "You cannot see your target from here" (pm 274): a hut by
        /// him. Every NPC the Viddia missions add (Yrun at his new place, Nuren) is seen by the client's own sight rule
        /// (MarshesClientFloorTests.ClientSees: the five capsule lines; Brann NPC_Brann_Swapset_Male and the player both collision.pyo
        /// (3, 0.33, 1.12, 0.33)) from a client floor north, south, east and west of him at 2 m and 4 m. At the old place the
        /// rule fails from the north (the real client's (-6, -421)) and the ring with it; from the west it sees, as the client did.
        /// The rule passes two of the real client's three failed places south of the old spot (ESTIMATE: the client's test differs
        /// there), so a place counts only when it is seen from every side.
        /// </summary>
        [TestMethod]
        public void TheViddiaNpcsAreSeenFromEverySide()
        {
            var dataDir = F.ClientData();
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", AshenFixBTests.Thunderhead), meshes, 1);
            string Unseen(Vector3 at)
            {
                var near = F.Near(geometry, new List<Vector3> { at }, 6);
                var failures = new List<string>();
                foreach (var (side, direction) in new[] { ("north", new Vector3(0, 0, 1)), ("south", new Vector3(0, 0, -1)), ("east", new Vector3(1, 0, 0)), ("west", new Vector3(-1, 0, 0)) })
                    foreach (var range in new[] { 2f, 4f })
                    {
                        var stand = at + direction * range;
                        if (F.FloorAt(near[0], stand with { Y = at.Y + 1 }, at.Y - 1.5f, at.Y + 1) is not { } floor)
                            failures.Add($"{side} {range} m: no floor");
                        else if (!F.ClientSees(near[0], stand with { Y = floor }, F.HumanMale, at, F.HumanMale, out _))
                            failures.Add($"{side} {range} m: not seen");
                    }
                return failures.Count == 0 ? null : string.Join(", ", failures);
            }
            var npcs = new[] { ("Yrun", Chain.YrunNow), ("Nuren", Chain.NurenAt) };
            var unseen = npcs.Select(npc => (npc.Item1, Why: Unseen(V(npc.Item2.X, npc.Item2.Y, npc.Item2.Z)))).Where(npc => npc.Why != null).ToList();
            Assert.IsEmpty(unseen, string.Join("; ", unseen.Select(npc => $"{npc.Item1}: {npc.Why}")));

            var old = V(Chain.YrunBefore.X, Chain.YrunBefore.Y, Chain.YrunBefore.Z);
            StringAssert.Contains(Unseen(old) ?? "", "north 4 m: not seen", "set 2's place is not seen from the north");
            var near = F.Near(geometry, new List<Vector3> { old, V(-11, 337.11, -426), V(-6, 337.11, -421) }, 7);
            Assert.IsTrue(F.ClientSees(near[0], V(-11, 337.11, -426), F.HumanMale, old, F.HumanMale, out _), "from the west (-11, -426), as the real client");
            Assert.IsFalse(F.ClientSees(near[0], V(-6, 337.11, -421), F.HumanMale, old, F.HumanMale, out _), "not from (-6, -421), as the real client");
        }

        /// <summary>
        /// To-fix row 1 (real client, 2026-11-15): the set 1 play sheet's old legs that stopped the real client are refused by the
        /// client-floor check (AshenFixBTests.RefusedSlopes, fix A): (684, 56) to (808, 92) over the rock ridge (stop at (753.3,
        /// 363.5, 76.3)), and (812, 116) to (772, 252) through the slope (stop at (774.9, 401.8, 230.6)). Ligo Thunderhead's
        /// geometry is known as the map of the three Thunderhead entries, each stop stands in one, and the legs that replaced
        /// the old ones pass.
        /// </summary>
        [TestMethod]
        public void TheRealClientsStopsOnTheWayToE104AreRefused()
        {
            var dataDir = F.ClientData();
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", AshenFixBTests.Thunderhead), meshes, 1);
            Assert.AreEqual(AshenFixBTests.Thunderhead, AshenFixBTests.SlopeMapOf(geometry), "the walks' geometry is Ligo Thunderhead");
            Assert.AreEqual(3, AshenFixBTests.RefusedSlopes.Count(entry => entry.Map == AshenFixBTests.Thunderhead), "Ligo Thunderhead's refused slopes");

            var stops = new[]
            {
                ("the ridge leg (684, 56) to (808, 92)", new[] { V(684, 354.93, 56), V(808, 389.18, 92) }, V(753.3, 363.5, 76.3)),
                ("the slope leg (812, 116) to (772, 252)", new[] { V(812, 395, 116), V(772, 403.2, 252) }, V(774.9, 401.8, 230.6))
            };
            foreach (var (name, line, stop) in stops)
            {
                var why = AshenFixBTests.ClientFloorLine(geometry, line, line[^1], null, HalfWidth);
                StringAssert.Contains(why ?? "", "the real client does not climb it", $"{name}: {why}");
                Assert.IsNotNull(AshenFixBTests.RefusedSlopeAt(AshenFixBTests.Thunderhead, stop), $"{name}: the real client's stop at {stop} in an entry");
            }

            // The legs that replaced them (fix A: round the ridge by (760, 90) and (780, 85); through by (770, 234) and (769, 242)).
            var corners = Places.Single(place => place.Label == "Jacobs to Howry").Corners;
            var from = Array.FindIndex(corners, at => at.X == 684 && at.Z == 56);
            var to = Array.FindIndex(corners, at => at.X == 772 && at.Z == 252);
            Assert.IsTrue(from >= 0 && to > from, "fix A's legs in the play sheet");
            var now = corners[from..(to + 1)];
            Assert.IsNull(AshenFixBTests.ClientFloorLine(geometry, now, now[^1], null, HalfWidth), "fix A's legs from (684, 56) to (772, 252) pass");
        }

        /// <summary>
        /// Real-client scout of the Brann terminal (2026-11-15 15:0x): on the way up from Larai the leg (-742, 423.9, -433) to (-746,
        /// 428.5, -438) (4.6 m up in 6 m) stuck at (-743.0, 424.8, -436.1), five replans failed. The client-floor check refuses the
        /// leg there already (no floor within a step up at (-743.9, -435.3), 0.9 m from the stop): no refused-slope entry is needed,
        /// and no play-sheet leg crosses it.
        /// </summary>
        [TestMethod]
        public void TheFacilityRidgeStopIsRefused()
        {
            var dataDir = F.ClientData();
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", AshenFixBTests.Thunderhead), meshes, 1);
            var leg = new[] { V(-742, 423.9, -433), V(-746, 428.5, -438) };
            var why = AshenFixBTests.ClientFloorLine(geometry, leg, leg[^1], null, HalfWidth);
            Assert.IsNotNull(why, "the ridge leg is refused");
            var at = System.Text.RegularExpressions.Regex.Match(why, @"at \((-?[\d.]+), (-?[\d.]+)\)");
            Assert.IsTrue(at.Success, why);
            var stop = new Vector2(float.Parse(at.Groups[1].Value, System.Globalization.CultureInfo.InvariantCulture), float.Parse(at.Groups[2].Value, System.Globalization.CultureInfo.InvariantCulture));
            Assert.IsLessThan(2f, Vector2.Distance(stop, new Vector2(-743.0f, -436.1f)), $"refused near the real client's stop: {why}");
        }

        /// <summary>
        /// Spawn reach (AshenSpawnReach, fix K/M): where each hostile pool's creatures can stand on Ligo Thunderhead, drawn as its
        /// spawns draw. The set's NPCs and monitors keep AshenSpawnReach.Clearance (AggroRange and 2 m, 3D) from every pool's
        /// ground; each play-sheet walk but the travel route from the base keeps it from every pool's ground but its own.
        /// </summary>
        [TestMethod]
        public void NoPlaceOrWalkIsInAHostilePoolsReach()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness);
            var hostile = HostilePools(harness).Select(row => row.Id).ToHashSet();
            var ground = AshenSpawnReach.Ground(thunderhead, hostile);
            Assert.IsTrue(N.Pools.Where(pool => pool != N.Jacobs).Append(VC.GrundranPool).All(ground.ContainsKey), "the set's hostile pools are drawn");
            var failures = new List<string>();
            var places = Friends.Select(id => ($"pool {id}", V(Chain.At(id).X, Chain.At(id).Y, Chain.At(id).Z)))
                .Concat(Objects());
            foreach (var (label, at) in places)
                foreach (var (pool, near, _) in AshenSpawnReach.Reach(new[] { at }, ground).Where(entry => entry.Near < AshenSpawnReach.Clearance))
                    failures.Add(FormattableString.Invariant($"{label}: {near:0.0} m from pool {pool}'s ground"));
            foreach (var (label, corners, _, own) in Places.Where(place => place.Own != null))
            {
                var others = ground.Where(entry => !own.Contains(entry.Key)).ToDictionary(entry => entry.Key, entry => entry.Value);
                foreach (var (pool, near, at) in AshenSpawnReach.Reach(AshenSpawnReach.Samples(corners), others).Where(entry => entry.Near < AshenSpawnReach.Clearance))
                    failures.Add(FormattableString.Invariant($"{label}: {near:0.0} m from pool {pool}'s ground at ({at.X:0.0}, {at.Y:0.0}, {at.Z:0.0})"));
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>The Ashen arrival of E-104's door (map link 86) to Karter at Shadow's Edge Post (1566), on Ashen Desert (ScratchFlood A*, 2026-11-15).</summary>
        internal static readonly Vector3[] ArrivalToKarter =
        {
            V(80.7, 319.25, -955.7), V(96, 317.28, -948), V(132, 319.18, -948), V(141, 316.58, -945), V(162, 310.73, -927), V(168, 314.74, -897),
            V(150, 314.34, -828), V(156, 310.17, -813), V(126, 310.99, -789), V(111, 301.51, -738), V(99, 302.11, -735), V(63, 303.57, -732),
            V(57, 305.7, -738), V(-15, 296.23, -738), V(-112, 296.19, -748)
        };

        /// <summary>
        /// 1566's walk on Ashen Desert: from the arrival of E-104's door to Karter on the client's floor with a player's width
        /// (StartShifts too; one way: the walk back fails the 1.1 m step rule at (151, -832) with the start moved 0.27 m), HostileClearance outside every hostile Ashen pool's circle and AshenSpawnReach.Clearance from
        /// every pool's ground.
        /// </summary>
        [TestMethod]
        public void TheAshenArrivalIsWalkedToKarter()
        {
            var dataDir = F.ClientData();
            using var harness = WildernessRuntimeTestHarness.Create();
            var desert = AshenLeadInsTests.EnterAshen(harness);
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", harness.World.MapInfoEntries.AsNoTracking().Single(map => map.Id == N.AshenDesert).MapName), meshes, 1);
            var failures = new List<string>();
            // One way, as the base to E-104: the mission ends at Karter, on Ashen Desert; nothing sends the player back to the door.
            foreach (var (direction, way) in new[] { ("there", ArrivalToKarter) })
            {
                var first = Vector2.Distance(new(way[0].X, way[0].Z), new(way[1].X, way[1].Z));
                foreach (var shift in StartShifts.Where(shift => shift == 0 || first > shift + 0.05f))
                {
                    var line = way.ToList();
                    line[0] = Vector3.Lerp(way[0], way[1], shift / first);
                    if (AshenFixBTests.ClientFloorLine(geometry, line, line[^1], null, HalfWidth) is { } why)
                        failures.Add(FormattableString.Invariant($"{direction} (start +{shift} m): {why}"));
                }
            }
            var hostile = AshenWhiteOasisTests.HostilePools(harness);
            Assert.IsGreaterThan(50, hostile.Count, "the Ashen hostile pools are read");
            if (AshenWhiteOasisTests.Clearance(ArrivalToKarter.ToList(), hostile) is { } close)
                failures.Add(FormattableString.Invariant($"{close.Gap:0.0} m outside hostile pool {close.Pool}'s circle at ({close.At.X:0.0}, {close.At.Y:0.0})"));
            var ground = AshenSpawnReach.Ground(desert, hostile.Select(row => row.Id));
            foreach (var (pool, near, at) in AshenSpawnReach.Reach(AshenSpawnReach.Samples(ArrivalToKarter), ground).Where(entry => entry.Near < AshenSpawnReach.Clearance))
                failures.Add(FormattableString.Invariant($"{near:0.0} m from pool {pool}'s ground at ({at.X:0.0}, {at.Y:0.0}, {at.Z:0.0})"));
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>
        /// #205: each Thunderhead World migration, in order: Up, Up again, and the tables it writes are the same; Down (to the
        /// migration before it) and they are as before the Up; Down again and they still are; Up, and they are as after the first
        /// Up. Its operations are all plain SQL (as AshenGuardTests).
        /// </summary>
        [TestMethod]
        public void EachThunderheadMigrationRunsUpTwiceAndDownTwice()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var assembly = world.GetService<IMigrationsAssembly>();
            var migrator = world.GetService<IMigrator>();
            var ids = assembly.Migrations.Keys.OrderBy(id => id, StringComparer.Ordinal).ToList();
            var thunderhead = ids.Where(id => id.Contains("_Thunderhead_") && string.CompareOrdinal(id, "20271115000000") >= 0).ToList();
            Assert.IsGreaterThanOrEqualTo(1, thunderhead.Count, "the Thunderhead World migrations");

            migrator.Migrate(ids[ids.IndexOf(thunderhead[0]) - 1]);
            var written = thunderhead.SelectMany(id => Tables(assembly.CreateMigration(assembly.Migrations[id], world.Database.ProviderName)))
                .Distinct().OrderBy(table => table, StringComparer.Ordinal).ToList();
            using (var fresh = WildernessRuntimeTestHarness.Create(targetWorldMigration: ids[ids.IndexOf(thunderhead[0]) - 1]))
                AssertSame(Dump(fresh.World, written), Dump(world, written), "the Downs against a database migrated to before the Thunderhead migrations");
            foreach (var id in thunderhead)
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

        /// <summary>Ligo Thunderhead's automatic pools of a hostile creature (World DB), the set's own among them.</summary>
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

        /// <summary>Every row of each table, each value with its type, sorted (as AshenGuardTests).</summary>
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
