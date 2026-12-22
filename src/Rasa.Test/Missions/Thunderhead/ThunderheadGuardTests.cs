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
    using B = ThunderheadBaseNpcsV1;
    using R = ThunderheadRimNpcsV1;
    using Stand = ThunderheadAttaStandstillV1;
    using Pills = ThunderheadTakingThePillsV1;
    using Q = ThunderheadQuassoNpcsV1;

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

        private static readonly uint[] Friends = { N.Jacobs, N.Howry, N.Dempster, N.MacGruber, VC.Yrun, VC.Irial, VC.Swona, VC.Cisra, Chain.Nuren, Chain.Dyro,
            B.Tonnes, B.Hank, B.Eiserloh, B.Bonree, Pills.Barnes, Q.Andrews };

        /// <summary>A friendly NPC's place: set 4's (ThunderheadBaseNpcsV1) or the earlier sets'.</summary>
        private static Vector3 At(uint pool)
        {
            var at = pool == Q.Andrews ? Q.AndrewsAt : pool == Pills.Barnes ? ThunderheadBarnesFloorV1.At : pool is B.Tonnes or B.Hank or B.Eiserloh or B.Bonree ? B.At(pool) : Chain.At(pool);
            return V(at.X, at.Y, at.Z);
        }

        /// <summary>The set's new hostile and friendly pools (sets 1 to 4).</summary>
        private static readonly uint[] SetPools = N.Pools.Concat(VC.Pools).Concat(Chain.Pools).Concat(B.Pools).ToArray();

        /// <summary>The set's objects on the ground: 1562's monitors, 1225's bodies, 1884's black box, 1228's terminal, 1571's console.</summary>
        private static IEnumerable<(string Label, Vector3 At)> Objects() =>
            Spy.Discs.Select(disc => ($"monitor {disc.Letter}", new Vector3(disc.At.X, disc.At.Y, disc.At.Z)))
                .Concat(Anklets.CorpsesAt.Select((at, index) => ($"body {index + 1}", new Vector3(at.X, at.Y, at.Z))))
                .Append(("the black box", new Vector3(Salvage.GiverAt.X, Salvage.GiverAt.Y, Salvage.GiverAt.Z)))
                .Append(("the Brann terminal", new Vector3(Core.TerminalAt.X, Core.TerminalAt.Y, Core.TerminalAt.Z)))
                .Append(("the waypoint console", new Vector3(B.ConsoleAt.X, B.ConsoleAt.Y, B.ConsoleAt.Z)))
                // Set 5: 1574's tame Tiamox, 1575's generator, device and the terminal's pad, 1886's five consoles.
                .Append(("the tame Tiamox", new Vector3(R.TameAt.X, R.TameAt.Y, R.TameAt.Z)))
                .Append(("the collector's generator", new Vector3(Stand.GeneratorAt.X, Stand.GeneratorAt.Y, Stand.GeneratorAt.Z)))
                .Append(("the detonation device", new Vector3(Stand.DeviceAt.X, Stand.DeviceAt.Y, Stand.DeviceAt.Z)))
                .Append(("the terminal's pad", V(R.PadAt.X, R.PadAt.Y, R.PadAt.Z)))
                .Concat(Pills.Pillboxes.Zip(ThunderheadSet6FollowUpV1.Consoles(true), (pillbox, at) => ($"the {pillbox.Sector} console", new Vector3(at.X, at.Y, at.Z))));

        private static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

        /// <summary>
        /// Set 5's objects that stand in a hostile pool's reach by design (documented breaks, docs/thunderhead-playtest.md): the
        /// collector's generator and device by upstream's Thrax pool 531697 (r30, centred 11 m from the collector 550, which the
        /// player steps on anyway); the terminal's pad by Painrox (1575's target); the Alpha and Lima consoles under upstream's
        /// mortars on their pillboxes (592270, 592260).
        /// </summary>
        private static readonly Dictionary<string, uint[]> ObjectsOwnPools = new()
        {
            ["the collector's generator"] = new uint[] { 531697 },
            ["the detonation device"] = new uint[] { 531697 },
            ["the terminal's pad"] = new[] { R.Painrox },
            ["the Alpha console"] = new uint[] { 592270 },
            ["the Lima console"] = new uint[] { 592260 }
        };

        internal static readonly Vector3 Entrance = V(906, 448.4, 480.3);   // E-104's door to the valley (the probe of 2026-11-15)
        /// <summary>The valley end of the navmesh's line through E-104's door (fix A, row 1 b): the valley's walks start and end here.</summary>
        internal static readonly Vector3 DoorLine = V(856, 447.4, 482);

        /// <summary>The Viddia hospital 172 (World DB).</summary>
        internal static readonly Vector3 ViddiaHospital = V(0.25381, 337.2181, -437.22839);

        /// <summary>The hospital east out of the camp and along the base road to (568, -424) (a client-floor A*, 2026-11-15).</summary>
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
        /// that are the leg's own (its targets). The corners are a client-floor search's (an A* probe of
        /// 2026-11-15; ESTIMATE of a player's line). Thunderhead Base to E-104 is one way: no mission sends the player back.
        /// </summary>
        internal static readonly (string Label, Vector3[] Corners, bool Back, uint[] Own)[] Places =
        {
            ("waypoint 85 to Jacobs", new[] { V(679.3, 339.2, -521.4), V(680, 339.2, -516), V(708, 339.2, -488), V(704, 339.25, -480), V(700, 339.27, -475) }, true, Array.Empty<uint>()),
            ("waypoint 178 to Howry", new[] { V(984.1, 436.22, 450.1), V(990, 436.2, 472), V(986, 437.7, 474), V(960, 440.6, 472), V(958, 440.6, 470), V(955.3, 440.6, 455.2) }, true, Array.Empty<uint>()),
            // Fix A (to-fix row 1 b, real client 2026-11-15): the valley's walks meet E-104 at DoorLine and go to Howry by the
            // navmesh's line through the door (z 474-482): the walks back to the door from north of that line stopped on the rock
            // at (883-900, 449, 483-491) (AshenFixBTests.RefusedSlopes). A client-floor A*, 2026-11-15.
            ("Howry to the door line", new[] { V(955.3, 440.6, 455.2), V(950, 440.6, 470), V(948, 440.6, 472), V(936, 443.95, 474), DoorLine }, true, Array.Empty<uint>()),
            ("the door line to monitor L", new[] { DoorLine, V(870, 442.49, 506), V(848, 433.51, 530), V(840, 427.66, 555) }, true, Array.Empty<uint>()),
            ("monitor L to M", new[] { V(840, 427.66, 555), V(810, 427.74, 600) }, true, Array.Empty<uint>()),
            ("monitor M to N", new[] { V(810, 427.74, 600), V(786, 421.79, 576), V(716, 415.57, 555) }, true, Array.Empty<uint>()),
            ("monitor N to O", new[] { V(716, 415.57, 555), V(765, 419.66, 515) }, true, Array.Empty<uint>()),
            ("monitor O to the door line", new[] { V(765, 419.66, 515), V(822, 431.08, 496), V(824, 435.96, 490), DoorLine }, true, Array.Empty<uint>()),
            // Fix A (to-fix row 2): pool 800003 moved off 1560's way to (840, 444.35, 360); its legs anew (a client-floor A*, 2026-11-15).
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
            // Set 2, the Viddia Syndicate Camp (a client-floor A*, 2026-11-15). The camp's waypoint 88 is never gained (class 0,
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
            // player to Viddia). 1230's ambush area is on it at (-268, -356). Set 4 (real client 2026-11-15, 3 of 3): set 3's (-393.2,
            // -293.7) -> (-398, -289.3) stopped at (-396.8, 359.4, -293.8) on the hump there (now a refused slope); round its foot
            // by (-395, 354.79, -287) and (-398, 355.7, -284) (navmesh corners on the client floor, both ways).
            ("the Viddia hospital to the Larai lift", new[]
            {
                ViddiaHospital, V(-6, 337.2, -434), V(-18, 337.2, -444), V(-38, 337, -444), V(-70, 339.5, -430), V(-156, 339.12, -428), V(-268, 337.13, -356),
                V(-308, 335.18, -296), V(-372, 343.55, -296), V(-392, 356.47, -308), V(-393.2, 356.4, -293.67), V(-395, 354.79, -287), V(-398, 355.7, -284), V(-412.4, 361, -288.87),
                V(-419.2, 363.6, -288.87), V(-424.4, 363.8, -289.27), V(-436, 364.94, -292),
                V(-484, 368.1, -304), V(-532, 365.52, -296), V(-532, 365.54, -248), V(-528, 366.22, -228), V(-536, 366.45, -216), V(-536, 367.2, -210),
                V(-536.0039, 367, -202.75781)
            }, true, null),
            // From the edge of lift 847's pad: the pad is an object (class 29648), the map's deck has a hole under it.
            // To-fix row 9 (real client 2026-11-15): Cisra is talked to from (-533.6, -205.0), not from the arrival (pm 274).
            ("the Larai deck to Cisra's talk spot", new[] { V(-536, 380.5, -202.6), V(-534.8, 380.5, -203.5), V(-533.57, 380.46, -205.08) }, true, Array.Empty<uint>()),
            // Set 3: from deck pad 847 (real client 2026-11-15: arrival (-536.0, 380.6, -202.6)) to Dyro.
            ("the Larai deck to Dyro", new[] { V(-536, 380.5, -202.6), V(-534.7, 380.45, -203.6), V(-533.9, 380.6, -206.4) }, true, Array.Empty<uint>()),
            // Set 3, 1227 / 1233: west of the camp past the bodies' field to the Abomination at TaRapedia's place (navmesh
            // corners checked on the client floor, 2026-11-15).
            ("the Viddia hospital to the Abomination", new[]
            {
                ViddiaHospital, V(-6, 337.2, -434), V(-18, 337.2, -444), V(-38, 337, -444), V(-70, 339.5, -430), V(-156, 339.12, -428),
                V(-277.2, 341, -409.27), V(-284.4, 340.8, -409.27), V(-311.6, 339.4, -415.27), V(-420, 350.68, -450)
            }, true, new[] { Chain.AbominationPool }),
            // Set 3, 1228, the way back down only (to-fix row 14, real client 2026-11-15): the climb west of the Abomination works
            // going down and stops the real client going up (the stops (-514.4, 391.1, -447.3), (-510.5, 386.5, -448.3); now a
            // refused slope, TheAbominationClimbIsRefusedGoingUp). The walk check had passed it: its 47-51 degree ground is under the
            // 55 degree rule and each rise under 1.1 m per metre. Two corners off the navmesh's line (a 1.11 m step at (-536.3,
            // -440.7), a 1.1 m climb at (-716.7, -471.1)); past upstream's Warden Bot pool 540001 at the facility's door (the
            // client text's "deep within the Warden Bot controlled territory"; a documented break) and the Flaregashers 540127 on
            // the rock 26 m over the corridor.
            ("the Brann terminal to the Abomination", new[]
            {
                V(-785, 411.45, -552), V(-783.6, 411.4, -494.47), V(-783.2, 411.4, -486.47), V(-745.6, 413, -480.07), V(-716, 411.81, -476),
                V(-596, 420.2, -433.67), V(-595.2, 420.6, -433.67), V(-579.2, 419.6, -434.07), V(-536, 400, -446), V(-507.2, 388.2, -445.27),
                V(-436.4, 353.8, -446.47), V(-420, 350.68, -450)
            }, false, new[] { Chain.AbominationPool, Chain.WardenBot, FacilityFlaregashers }),
            // 1228 going up (to-fix row 14): from the Larai tower's foot by the tester's route (real client 2026-11-15 16:53, PASS),
            // the ridge at (-742, -433) passed by (-739, 422.09, -440) and (-745, 422.7, -446) (TheFacilityRidgeStopIsRefused), the
            // 1.1 m drop at (-745.4, -479.4) by (-743.5, 417.43, -474.2), a knee-high rock at (-541.6, -294.9) by (-540.8, -293.5) and
            // (-542.5, -296.5). One way (the way back is the slope above). Navmesh corners on the client floor, 2026-11-15.
            ("the Larai foot to the Brann terminal", new[]
            {
                V(-532, 365.54, -248), V(-541, 365.84, -253), V(-541.2, 366.4, -289.7), V(-540.8, 366.41, -293.5), V(-542.5, 365.62, -296.5),
                V(-545.7, 366.58, -298.9), V(-550, 366.2, -295), V(-569.2, 366, -294.1), V(-579.2, 367.2, -287.7), V(-595, 371.41, -285),
                V(-607.6, 374, -280.9), V(-610.8, 375, -279.7), V(-612.8, 375.2, -278.1), V(-630, 375.39, -256), V(-636.8, 374.2, -244.9),
                V(-650.8, 374.4, -240.5), V(-656, 374.6, -238.9), V(-672, 379.93, -238), V(-679.2, 383.8, -237.7), V(-684, 385, -237.7),
                V(-698.4, 382.8, -245.7), V(-709, 388.97, -263), V(-712.4, 394, -268.9), V(-712.8, 394.6, -269.7), V(-714, 397.2, -274.9),
                V(-722, 410.33, -315), V(-733, 413.8, -370), V(-743, 424.8, -420), V(-739, 422.09, -440), V(-745, 422.7, -446),
                V(-743, 420.21, -467), V(-743.5, 417.43, -474.2), V(-746, 412.2, -481), V(-783, 411.4, -485), V(-785, 411.4, -538),
                V(-785, 411.45, -552)
            }, false, new[] { Chain.WardenBot, FacilityFlaregashers }),
            ("Jacobs to Howry", new[]
            {
                // Fix A (to-fix row 1, real client 2026-11-15): round the rock ridge by (760, 90) and (780, 85), through the slope
                // south of (772, 252) by (770, 234) and (769, 242), the client-floor heights; then (a client-floor A*) 45 m and more
                // from 1564's moved pool 800003 to the door line and on through the door to Howry (row 1 b).
                V(700, 339.27, -475), V(708, 339.25, -484), V(704, 339.2, -492), V(688, 339.26, -508), V(640, 340.62, -492), V(568, 343.33, -424), V(556, 345.62, -404),
                V(548, 343.14, -364), V(560, 348.11, -312), V(584, 353.43, -152), V(600, 344.13, 0), V(684, 354.93, 56), V(760, 369.3, 90), V(780, 375.3, 85),
                V(808, 389.18, 92), V(812, 395, 116), V(784, 394.55, 192), V(768, 397.82, 228), V(770, 398.72, 234), V(769, 400.4, 242), V(772, 402.77, 252),
                V(786, 431.47, 332), V(806, 437.41, 410), V(816, 442.59, 444), DoorLine, V(936, 443.95, 474), V(948, 440.6, 472), V(950, 440.6, 470), V(955.3, 440.6, 455.2)
            }, false, null),
            // Set 4 (navmesh corners on the client floor, 2026-11-15).
            // 1570: waypoint 85 west by the base road (Jacobs to Viddia's (568, -424), (544, -408), (500, -440)), then the navmesh's way
            // up the south-west climb to Tonnes at the Brimstone Cavern's mouth (its own corner (544.8, -411.7) has a knee-high rock).
            ("waypoint 85 to Tonnes", new[]
            {
                V(679.3, 339.2, -521.4), V(643.2, 339.2, -493.3), V(568, 343.33, -424), V(544, 343.64, -408), V(500, 345.74, -440), V(486, 348.4, -456.1), V(484, 350.4, -455.7),
                V(477.2, 355.8, -453.3), V(475.2, 357.2, -454.1), V(458, 364.4, -470.9), V(452, 364.6, -474.9), V(418.8, 372.2, -493.7), V(417.6, 373, -494.9),
                V(417.6, 373.4, -496.1), V(418.8, 374.6, -498.9), V(479.2, 375.4, -523.7), V(555.2, 371.4, -582.9), V(561.2, 370.4, -586.9), V(563.2, 370.4, -586.9),
                V(565.6, 369.6, -586.5), V(594, 368.4, -578.9), V(595.6, 368.4, -578.9), V(598, 368.4, -581.7), V(604.4, 368.8, -598.1), V(616, 369.08, -640)
            }, true, null),
            // 1570 / 1571: Tonnes through the cavern's passage and along the lake past the Flaregasher and Lasher pools (the client's
            // "blocking the passage": the leg's own, with upstream's Silver Barb Ticks 540124 and 540125 on the lake, a documented
            // break, and upstream's floating Flaregasher pool 540126), round the ABV box at (792, -748) where the real client's walk
            // stuck for good (scout 2026-11-15, at (794.9, 365.8, -747.5)) onto the ledge at y 369, along it to the ramps and up to
            // Hank on the walkway by waypoint 87 (its pad is not reached on the client floor). Four legs, each both ways.
            ("Tonnes to the lake", new[]
            {
                V(616, 369.08, -640), V(610.8, 369.2, -642.6), V(613, 369.27, -648), V(612.8, 370.8, -651.7), V(612, 369, -675.7), V(611.2, 365, -685.3),
                V(620, 366.2, -702.1), V(629.2, 365.4, -725.7), V(627.2, 365.4, -738.9), V(630.4, 367.4, -746.1), V(634, 367.2, -748.1), V(652.4, 363.6, -751.7),
                V(666.8, 366.4, -750.5)
            }, true, CavernPools),
            ("the lake to the ledge", new[]
            {
                V(666.8, 366.4, -750.5), V(720, 367.6, -749.8), V(780, 369.63, -749), V(790, 368.4, -760), V(786, 369.74, -753), V(790.7, 369.2, -749.1),
                V(796.8, 369.2, -748.9)
            }, true, CavernPools),
            ("the ledge to the ramps", new[] { V(796.8, 369.2, -748.9), V(882.4, 377.2, -747.7), V(896.4, 378.8, -746.9), V(897.6, 380.07, -746.3) }, true, CavernPools),
            // Up the ramps by their west bend (904.8, -720.5) to (904.8, -726.5): the straight line (902, -741.7) to (905.2, -714.5)
            // drops more than a step coming down at (904.7, -718.7).
            ("the ramps to Hank", new[]
            {
                V(897.6, 380.07, -746.3), V(898.8, 381.4, -745.7), V(902, 382.99, -741.7), V(904.8, 382.8, -726.5), V(904.8, 386.2, -720.5), V(905.2, 387.2, -714.5),
                V(906.4, 387.4, -713.3), V(918, 392.2, -711.3), V(921, 392.2, -710)
            }, true, CavernPools),
            // 1883: Jacobs to Eiserloh in Vashtar Pass, one
            // way: fix A's way to (808, 92), then the navmesh's (the tester's route ends so; 44.9 m and more from every pool).
            ("Jacobs to Eiserloh", new[]
            {
                V(700, 339.27, -475), V(708, 339.25, -484), V(704, 339.2, -492), V(688, 339.26, -508), V(640, 340.62, -492), V(568, 343.33, -424), V(556, 345.62, -404),
                V(548, 343.14, -364), V(560, 348.11, -312), V(584, 353.43, -152), V(600, 344.13, 0), V(684, 354.93, 56), V(760, 369.3, 90), V(780, 375.3, 85),
                V(808, 389.18, 92), V(771.2, 380.8, -46.1), V(770.8, 381.6, -51.7), V(771.2, 381, -54.5), V(773.6, 380.4, -56.9), V(779.6, 379.8, -58.9),
                V(788, 380.8, -58.9), V(796.8, 380.8, -56.5), V(802, 380.6, -54.9), V(842.4, 392.2, -32.9), V(856, 395.2, -24.9), V(856.4, 395.4, -24.1),
                V(856.8, 396.6, -22.1), V(873, 386.35, 73)
            }, false, null),
            // 1883 / 1882: Eiserloh up the pass past the three Vashtar Lasher pools (the leg's own) to 1882's area at the chamber
            // corridor's foot (920, 427.6, 262.3) r15; three legs (each passes both ways; as one line the carried floor height fails).
            // The corridor's last climb past x 928 fails (a 57 degree band at (951.6, 258.8)): the area is at its foot.
            ("Eiserloh to the pass's first bend", new[]
            {
                V(873, 386.35, 73), V(876.8, 390.8, 87.9), V(878.4, 392, 90.7), V(882, 393.8, 93.5), V(886.8, 394.4, 95.5), V(917.2, 397, 101.9),
                V(918.4, 397.8, 101.5), V(920.4, 398.6, 100.3), V(927.2, 400.8, 97.9), V(929.6, 402.6, 97.5), V(930.8, 403, 97.5), V(943.6, 405.8, 101.5),
                V(947.2, 404.6, 102.7), V(946.8, 404, 105.1), V(945.6, 405.4, 111.1), V(944.4, 404.8, 113.5), V(926.4, 410.6, 116.3), V(925.2, 411, 116.3),
                V(908.4, 412.2, 111.5), V(899.2, 413.4, 112.3), V(889.6, 413.4, 115.1), V(885.2, 415.6, 116.7), V(881.6, 418, 121.1), V(879.6, 418.2, 125.1),
                V(879.2, 418.4, 125.9), V(877.2, 420.6, 143.9), V(877.2, 420.4, 145.5), V(885.6, 420.6, 161.5), V(886, 421.6, 164.7), V(884, 422.4, 170.7),
                V(876, 421, 204.7), V(877.2, 427, 217.5), V(875.6, 429.8, 231.1), V(872.8, 431.4, 237.1), V(871.6, 431.4, 239.1), V(870.4, 431.6, 239.5),
                V(857.2, 429, 243.9), V(856.8, 430.27, 246.1), V(854.8, 429, 247.1), V(853.2, 428, 252.7), V(852.8, 428.4, 254.7), V(855.2, 429.2, 256.7),
                V(864.4, 430, 259.5), V(871.6, 431.4, 262.7), V(872.4, 431.4, 263.5), V(877.2, 435, 289.5), V(878, 437.6, 308.7), V(876, 438.4, 314.7)
            }, true, VashtarPools),
            // By (877.6, 438, 318.5): the navmesh's (875.4, 321.2) crosses a gap in the client floor at (875.7, 317.5).
            ("the pass's first bend to the second", new[] { V(876, 438.4, 314.7), V(877.6, 438, 318.5), V(876.8, 435.8, 327.5), V(878, 436.63, 331.1), V(880.8, 437.2, 333.5), V(883.2, 437.8, 335.5) }, true, VashtarPools),
            ("the pass's second bend to the chamber corridor's foot", new[]
            {
                V(883.2, 437.8, 335.5), V(884.4, 438.2, 335.5), V(888, 436.4, 333.1), V(890.4, 435.8, 327.9), V(891.2, 436, 325.9), V(901.2, 438.2, 307.9),
                V(909.2, 435, 289.5), V(909.2, 434.4, 288.3), V(908, 430.2, 278.3), V(910, 429.2, 270.7)
            }, true, VashtarPools),
            // 1571: Hank on the walkway by waypoint 87 down to the ramps' foot and Esoobac.
            ("Hank to Esoobac", new[]
            {
                V(921, 392.2, -710), V(918, 392.2, -711.3), V(906.4, 387.4, -713.3), V(905.2, 387.2, -714.5), V(904.8, 386.2, -720.5), V(904.8, 382.8, -726.5),
                V(906.4, 382.2, -726.9), V(910.7, 382.35, -720.8), V(916.4, 382.4, -716.1), V(912, 384.62, -695)
            }, true, new[] { B.EsoobacPool }),
            ("the ramps' foot to Esoobac", new[] { V(912, 384.62, -695), V(905, 383.43, -675) }, true, new[] { B.EsoobacPool }),
            // 1573: Bonree on the Larai deck, the lift down (the deck's pad 1510), the Larai lift walk back to (-372, -296), then south
            // up the rise to the Atta pools (the leg's own).
            ("the Larai lift to Atta pool 800027", new[]
            {
                V(-536.0039, 367, -202.75781), V(-536, 367.2, -210), V(-536, 366.45, -216), V(-528, 366.22, -228), V(-532, 365.54, -248), V(-532, 365.52, -296),
                V(-484, 368.1, -304), V(-436, 364.94, -292), V(-424.4, 363.8, -289.27), V(-419.2, 363.6, -288.87), V(-412.4, 361, -288.87), V(-398, 355.7, -284),
                V(-395, 354.79, -287), V(-393.2, 356.4, -293.67), V(-392, 356.47, -308), V(-372, 343.55, -296), V(-370, 339.48, -307.9), V(-370, 337.1, -320), V(-364.8, 343.44, -337.5), V(-356.4, 346.6, -336.5),
                V(-354.8, 347.6, -336.5), V(-353.2, 349.8, -340.1), V(-350, 355.74, -350)
            }, true, AttaPools),
            ("Atta pool 800027 to 800026", new[] { V(-350, 355.74, -350), V(-380, 355.7, -360) }, true, AttaPools),
            ("Atta pool 800027 to 800028", new[] { V(-350, 355.74, -350), V(-340, 352.24, -352), V(-330, 348.2, -350) }, true, AttaPools),
            // Set 5 (a navmesh grid A* off lava and 30 m off the hostile pools, cut to corners on the client
            // floor, 2026-11-15). 1574: the tame Tiamox to the four checkpoints in turn (30 m outside upstream's Tiamox pool 520064,
            // hidden from the player but fighting). One way: the lure goes on from each checkpoint; from 4 the player goes home.
            ("the tame Tiamox to checkpoint 1", new[] { V(-797, 391.8, 74), V(-789, 386.78, 72), V(-760, 377.94, 80) }, false, Array.Empty<uint>()),
            ("checkpoint 1 to 2", new[] { V(-760, 377.94, 80), V(-744, 377.8, 84), V(-720, 377.79, 80) }, false, Array.Empty<uint>()),
            ("checkpoint 2 to 3", new[] { V(-720, 377.79, 80), V(-714, 372.47, 45), V(-732, 369.81, 24), V(-740, 369.4, 20) }, false, Array.Empty<uint>()),
            ("checkpoint 3 to 4", new[] { V(-740, 369.4, 20), V(-762, 369.6, -45), V(-765, 369.6, -48) }, false, Array.Empty<uint>()),
            // 1575: the terminal's pad to Painrox (his pool the leg's own).
            ("the terminal's pad to Painrox", new[] { V(525, 391.64, 350), V(532.3, 392.16, 367.7) }, true, new[] { R.Painrox }),
            // 1886: the Foxtrot console to the Golf console.
            ("the Foxtrot console to the Golf console", new[] { V(157.9, 431.13, 549.1), V(153, 430.91, 549), V(102.4, 430.2, 518.7) }, true, Array.Empty<uint>())
        };

        /// <summary>1570's pools on the way from Tonnes to Hank, upstream's Silver Barb Ticks on the lake and its floating Flaregashers.</summary>
        private static uint[] CavernPools => B.FlaregasherPools.Select(pool => pool.Pool).Concat(B.BrimstoneLasherPools.Select(pool => pool.Pool))
            .Concat(new uint[] { 540124, 540125, 540126 }).ToArray();
        private static uint[] VashtarPools => B.VashtarLasherPools.Select(pool => pool.Pool).ToArray();
        private static uint[] AttaPools => B.AttaPools.Select(pool => pool.Pool).ToArray();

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
            Assert.IsTrue(N.Pools.Where(pool => pool != N.Jacobs).Append(VC.GrundranPool).Concat(B.HostilePools.Select(pool => pool.Pool)).All(pool => hostiles.Any(row => row.Id == pool)), "Juroaz's, the Thrax, Grundran's and set 4's pools among them");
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
                // Upstream's Eiserloh stands 0.73 m under the navmesh (386.35, its usual offset on a slope); his client floor is
                // EveryPlaceStandsOnAClientFloor's. Upstream's place, not moved.
                if (id == B.Eiserloh)
                    continue;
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
            var places = Friends.Select(id => ($"pool {id}", At(id), F.Walkable, F.MaxOver))
                .Concat(Objects().Select(item => (item.Label, item.At, F.NotVertical, F.MaxOver)))
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == ThunderheadMissionDataV1.Revision && entry.MissionId != 1566).AsEnumerable()
                    .Where(entry => !ThunderheadMissionTests.InQuasso(entry.MissionId, entry.IndicatorId) && !ThunderheadMissionTests.InRivasa(entry.MissionId)
                        && !ThunderheadMissionTests.InFaultLever(entry.MissionId))
                    .Select(entry => ($"marker {entry.MissionId}.{entry.ObjectiveId}/{entry.IndicatorId}", V(entry.PosX, entry.PosY, entry.PosZ), F.Walkable, MarkerHeight)))
                .ToList();
            // Set 6's nine markers in Quasso Station (2105) are ThunderheadQuassoTests', set 7's twenty ThunderheadQuassoChainTests',
            // set 8's in Rivasa Atta Colony (2112) ThunderheadRivasaTests', set 9's in the Fault Lever (2103) ThunderheadFaultLeverTests'.
            Assert.HasCount(Friends.Length + Objects().Count() + ThunderheadMissionTests.Indicators - 1 - 9 - 20 - ThunderheadMissionTests.RivasaIndicators
                - ThunderheadMissionTests.FaultIndicators, places);
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = WithControlPoints(harness, MapGeometry.Load(Path.Combine(dataDir, "maps", MapName(harness)), meshes, 1), meshes, Map);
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
        /// To-fix row 25 (real client, 2026-11-16): set 5's Golf console (102.4, 430.2, 518.7) refused the keyed use with pm 274
        /// ("You cannot see your target from here": the client's own sight test, MarshesClientFloorTests.ClientSees) from 4.3 m
        /// east, and the client's walks to its north, west and south stopped short. Each of 1886's five consoles as the World DB's
        /// scene places it, with the map's statics and the control point meshes: from 2 and 4 m north, south, east and west, where
        /// a player can stand (a client floor within 1.5 m and room for him), a male and a female avatar see it (ConsoleBody, an
        /// ESTIMATE of the console's body); Golf's eight spots all standable. Set 5's Golf place fails from 4 m east.
        /// </summary>
        [TestMethod]
        public void EveryTakingThePillsConsoleIsSeenFromRoundIt()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var scene = ThunderheadMissionTests.Scenes(harness).Single(entry => entry.MissionId == Pills.MissionId).Scene;
            var dataDir = F.ClientData();
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = WithControlPoints(harness, MapGeometry.Load(Path.Combine(dataDir, "maps", MapName(harness)), meshes, 1), meshes, Map);
            var body = new F.Capsule(0.3f, 0.6f);
            List<string> Unseen(Vector3 at, out int standable)
            {
                var near = F.Near(geometry, new List<Vector3> { at }, 12)[0];
                var unseen = new List<string>();
                standable = 0;
                foreach (var radius in new[] { 2f, 4f })
                    foreach (var (side, step) in new[] { ("north", Vector3.UnitZ), ("south", -Vector3.UnitZ), ("east", Vector3.UnitX), ("west", -Vector3.UnitX) })
                    {
                        var stand = at + step * radius;
                        if (F.FloorAt(near, stand, at.Y - 1.5f, at.Y + 1.5f) is not { } y)
                            continue;
                        var feet = stand with { Y = y };
                        if (!F.Clear(near, feet + new Vector3(0, 0.05f, 0), feet + new Vector3(0, F.HumanMale.Height, 0)))
                            continue;
                        standable++;
                        if (!F.ClientSees(near, feet, F.HumanMale, at, body, out _) || !F.ClientSees(near, feet, F.HumanFemale, at, body, out _))
                            unseen.Add($"{radius} m {side}");
                    }
                return unseen;
            }
            var failures = new List<string>();
            foreach (var pillbox in Pills.Pillboxes)
            {
                var place = scene.Actors[Pills.ConsoleRole(pillbox.Sector)].Position;
                var at = new Vector3(place.X, place.Y, place.Z);
                var unseen = Unseen(at, out var standable);
                Assert.IsGreaterThanOrEqualTo(6, standable, $"{pillbox.Sector}: room round it");
                if (unseen.Count > 0)
                    failures.Add($"{pillbox.Sector} unseen from {string.Join(", ", unseen)}");
                if (pillbox.Sector == "Golf")
                    Assert.AreEqual(8, standable, "Golf: all eight spots standable");
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
            var before = ThunderheadSet6FollowUpV1.GolfBefore;
            CollectionAssert.Contains(Unseen(new Vector3(before.X, before.Y, before.Z), out _), "4 m east", "set 5's Golf place: unseen from 4 m east (as the client)");
        }

        /// <summary>
        /// To-fix row 19 (real client, 2026-11-16): upstream's Field Sgt. Barnes (510043) stood 2.2 m under the Eastern Rim control
        /// point's floor, and the client answered every use on him with pm 274. The control point's mesh (control_point, class 3814) is
        /// a dynamic object, not in the client map's statics, so neither upstream's StandingHeights nor this set's floor checks saw it.
        /// Every giver and receiver of the Thunderhead missions, and every friendly NPC pool of sets 1-6 (Friends, Lacey, the
        /// prisoner), stands within NpcFloorGap of the client's floor: the highest walkable surface (the map's terrain and statics and
        /// the control points' meshes) at most NpcHeadRoom over the pool's point. Barnes is seen (MarshesClientFloorTests.ClientSees)
        /// from north, south, east and west at 2.5 m, as the tester stood.
        /// </summary>
        [TestMethod]
        public void TheGiversAndReceiversStandOnTheClientsFloor()
        {
            const float NpcFloorGap = 0.5f, NpcHeadRoom = 2.5f;
            var dataDir = F.ClientData();
            using var harness = WildernessRuntimeTestHarness.Create();
            var talkers = harness.World.MissionContentDefinitionEntries.AsNoTracking()
                .Where(entry => entry.ContentRevision == ThunderheadMissionDataV1.Revision).AsEnumerable()
                .SelectMany(entry => new[] { entry.GiverId, entry.ReceiverId }).Where(id => id.HasValue).Select(id => id.Value)
                .Concat(Friends).Append(Q.Lacey).Append(Q.Prisoner).Distinct().ToList();
            Assert.IsGreaterThanOrEqualTo(20, talkers.Count, "the givers, receivers and friends (19 and Nuren)");
            var pools = harness.World.SpawnPoolEntries.AsNoTracking().Where(pool => talkers.Contains(pool.Id)).ToList();
            CollectionAssert.AreEquivalent(talkers, pools.Select(pool => pool.Id).ToList(), "each a spawn pool of its own id");
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var failures = new List<string>();
            foreach (var onMap in pools.GroupBy(pool => pool.MapContextId))
            {
                var mapName = harness.World.MapInfoEntries.AsNoTracking().Single(map => map.Id == onMap.Key).MapName;
                var geometry = WithControlPoints(harness, MapGeometry.Load(Path.Combine(dataDir, "maps", mapName), meshes, 1), meshes, onMap.Key);
                var list = onMap.ToList();
                var near = F.Near(geometry, list.Select(pool => V(pool.PosX, pool.PosY, pool.PosZ)).ToList(), 1);
                for (var i = 0; i < list.Count; i++)
                {
                    var at = V(list[i].PosX, list[i].PosY, list[i].PosZ);
                    var floor = F.FloorAt(near[i], at, at.Y - 10, at.Y + NpcHeadRoom);
                    if (floor is not { } y || MathF.Abs(y - at.Y) > NpcFloorGap)
                        failures.Add(FormattableString.Invariant($"pool {list[i].Id} on map {onMap.Key} at ({at.X}, {at.Y}, {at.Z}): floor {floor}"));
                }
                if (onMap.Key != Map)
                    continue;
                var barnes = V(ThunderheadBarnesFloorV1.At.X, ThunderheadBarnesFloorV1.At.Y, ThunderheadBarnesFloorV1.At.Z);
                var round = F.Near(geometry, new List<Vector3> { barnes }, 6)[0];
                foreach (var (side, direction) in new[] { ("north", Vector3.UnitZ), ("south", -Vector3.UnitZ), ("east", Vector3.UnitX), ("west", -Vector3.UnitX) })
                {
                    var stand = barnes + direction * 2.5f;
                    if (F.FloorAt(round, stand with { Y = barnes.Y + 1 }, barnes.Y - 1.5f, barnes.Y + 1) is not { } standY ||
                        !F.ClientSees(round, stand with { Y = standY }, F.HumanMale, barnes, F.HumanMale, out _))
                        failures.Add($"Barnes not seen from the {side}");
                }
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>
        /// The map's client geometry with each control point's collision mesh (its class's, control_point) at its place: a dynamic
        /// object the map's statics leave out. The rotation is taken as an angle about y (ESTIMATE; the Eastern Rim's is 0).
        /// </summary>
        internal static MapGeometry WithControlPoints(WildernessRuntimeTestHarness harness, MapGeometry geometry, MeshLibrary meshes, uint map)
        {
            foreach (var point in harness.World.ControlPointEntries.AsNoTracking().Where(entry => entry.MapContextId == map).ToList())
            {
                var mesh = meshes.GetForClass((int)point.ClassId);
                if (mesh == null || !mesh.HasCollision)
                    continue;
                var turn = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)point.Rotation);
                var at = V(point.PosX, point.PosY, point.PosZ);
                var first = geometry.Vertices.Count / 3;
                foreach (var vertex in mesh.Vertices)
                {
                    var p = Vector3.Transform(vertex, turn) + at;
                    geometry.Vertices.Add(p.X);
                    geometry.Vertices.Add(p.Y);
                    geometry.Vertices.Add(p.Z);
                }
                foreach (var index in mesh.Triangles)
                    geometry.Triangles.Add(first + index);
            }
            return geometry;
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
            Assert.AreEqual(5, AshenFixBTests.RefusedSlopes.Count(entry => entry.Map == AshenFixBTests.Thunderhead), "Ligo Thunderhead's refused slopes (rows 1, 1 b, 14, the Larai hump)");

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
        /// To-fix row 14 (real client, 2026-11-15): set 3's 1228 climb west of the Warden Abomination fails going up and works
        /// down only: the leg (-507.2, 388.2, -445.27) to (-536, 400, -446) stopped at (-514.4, 391.1, -447.3) and (-510.5, 386.5,
        /// -448.3); the line (-518, 392.9, -444) to (-554, 408.6, -438) failed going up; (-554, -438) to (-483, -447) works down.
        /// The ground there is 47-51 degrees (under the 55 degree rule, each rise under 1.1 m per metre): the walk check passed the
        /// climb, as rows 1 and 10 (three passes of a climb the client refuses). Now a refused slope (AshenFixBTests.RefusedSlopes):
        /// both climbs are refused going up at the real client's stops, the way down still passes; the play sheet goes up by the
        /// Larai way (the tester's route) and comes back down the slope.
        /// </summary>
        [TestMethod]
        public void TheAbominationClimbIsRefusedGoingUp()
        {
            var dataDir = F.ClientData();
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", AshenFixBTests.Thunderhead), meshes, 1);
            var climb = new[] { V(-436.4, 353.8, -446.47), V(-507.2, 388.2, -445.27), V(-536, 400, -446), V(-579.2, 419.6, -434.07) };
            var why = AshenFixBTests.ClientFloorLine(geometry, climb, climb[^1], null, HalfWidth);
            StringAssert.Contains(why ?? "", "the real client does not climb it", $"set 3's climb up: {why}");
            var down = climb.Reverse().ToArray();
            Assert.IsNull(AshenFixBTests.ClientFloorLine(geometry, down, down[^1], null, HalfWidth), "the way down passes (it works in the real client)");
            foreach (var stop in new[] { V(-514.4, 391.1, -447.3), V(-510.5, 386.5, -448.3) })
                Assert.IsNotNull(AshenFixBTests.RefusedSlopeAt(AshenFixBTests.Thunderhead, stop), $"the real client's stop at {stop} in the entry");
        }

        /// <summary>
        /// To-fix row 11 (real-client scout, 2026-11-15): the navmesh's way from the Larai ground north-west to upstream's Atta pool
        /// 531693 goes down by (-638, 369.7, -229) and (-638, 362.8, -185) into a lava pocket at about (-644..-635, 359.8,
        /// -201..-189), by the lava fall (-618.7, 338, -198.9): fire damage every 3 s and no way out (7 replans, steps in 8
        /// directions). No play-sheet walk comes within LavaClearance (2D) of the pocket, and no Atta pool of 1573 is past it.
        /// </summary>
        [TestMethod]
        public void NoWalkGoesNearTheLavaPocket()
        {
            const float LavaClearance = 30;
            var (low, high) = (new Vector2(-644, -201), new Vector2(-635, -189));
            float Gap(Vector3 at) => Vector2.Distance(new(at.X, at.Z), Vector2.Clamp(new(at.X, at.Z), low, high));
            var failures = new List<string>();
            foreach (var (label, corners, _, _) in Places)
                for (var i = 1; i < corners.Length; i++)
                {
                    var steps = Math.Max(1, (int)Vector3.Distance(corners[i - 1], corners[i]));
                    for (var step = 0; step <= steps; step++)
                    {
                        var at = Vector3.Lerp(corners[i - 1], corners[i], step / (float)steps);
                        if (Gap(at) < LavaClearance)
                        {
                            failures.Add(FormattableString.Invariant($"{label}: {Gap(at):0.0} m from the pocket at ({at.X:0.0}, {at.Z:0.0})"));
                            break;
                        }
                    }
                }
            foreach (var (pool, _, at) in B.AttaPools)
                Assert.IsGreaterThan(LavaClearance * 4, Gap(V(at.X, at.Y, at.Z)), $"Atta pool {pool} far from the pocket");
            Assert.IsEmpty(failures, string.Join("; ", failures));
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
            Assert.IsTrue(N.Pools.Where(pool => pool != N.Jacobs).Append(VC.GrundranPool).Concat(B.HostilePools.Select(pool => pool.Pool)).All(ground.ContainsKey), "the set's hostile pools are drawn");
            var failures = new List<string>();
            var places = Friends.Select(id => ($"pool {id}", At(id)))
                .Concat(Objects());
            foreach (var (label, at) in places)
                foreach (var (pool, near, _) in AshenSpawnReach.Reach(new[] { at }, ground).Where(entry => entry.Near < AshenSpawnReach.Clearance &&
                    !(ObjectsOwnPools.TryGetValue(label, out var mine) && mine.Contains(entry.Pool))))
                    failures.Add(FormattableString.Invariant($"{label}: {near:0.0} m from pool {pool}'s ground"));
            foreach (var (label, corners, _, own) in Places.Where(place => place.Own != null))
            {
                var others = ground.Where(entry => !own.Contains(entry.Key)).ToDictionary(entry => entry.Key, entry => entry.Value);
                foreach (var (pool, near, at) in AshenSpawnReach.Reach(AshenSpawnReach.Samples(corners), others).Where(entry => entry.Near < AshenSpawnReach.Clearance))
                    failures.Add(FormattableString.Invariant($"{label}: {near:0.0} m from pool {pool}'s ground at ({at.X:0.0}, {at.Y:0.0}, {at.Z:0.0})"));
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));
        }

        /// <summary>The Ashen arrival of E-104's door (map link 86) to Karter at Shadow's Edge Post (1566), on Ashen Desert (a client-floor A*, 2026-11-15).</summary>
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
            using var harness = WildernessRuntimeTestHarness.Create(targetWorldMigration: "20271115000970_Thunderhead_ground_fixes");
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

                // Other zones can have migrations between the quests and dropships.
                // Compare each rollback with the database directly before this migration.
                var previous = ids[ids.IndexOf(id) - 1];
                migrator.Migrate(previous);
                var before = Dump(world, tables);
                migrator.Migrate(id);
                var after = Dump(world, tables);
                Run(world, migration.UpOperations);
                AssertSame(after, Dump(world, tables), $"{id}: Up twice");
                migrator.Migrate(previous);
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
