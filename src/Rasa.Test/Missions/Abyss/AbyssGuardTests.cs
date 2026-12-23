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
using Rasa.Structures;
using Rasa.Structures.World;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using C = AbyssCrossingNpcsV1;
    using N = AbyssIcarusNpcsV1;
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;
    using R = AbyssPenumbraThreeNpcsV1;
    using F = MarshesClientFloorTests;

    /// <summary>
    /// The Marshes, Crucible, Ashen and Thunderhead playtest lessons held for Abyss sets 1 to 7:
    ///  - every friendly NPC of the sets (Walters, Alexander, Pearce, Hayes, Earhardt new; Heard, Stanzler, The Director, Perry,
    ///    Crawford moved; Whitney, Cottman and Monlo upstream's) stands still,
    ///    outside every hostile automatic pool's circle by a creature's reach, with no floor over its head;
    ///  - the NPCs, Robo's start, the four 1333 computers and every marker stand on a client floor, the markers on the navmesh too;
    ///  - the bosses stand 35 m or more outside every other hostile pool's circle (QUEST-RULES "bosses 35 m");
    ///  - each Abyss World migration's Up and Down are plain SQL, safe to run twice (#205).
    ///  - the play sheet's walks (Walks) go on the client floor with a player's width, both ways.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssGuardTests
    {
        private const uint Map = AbyssMissionDataV1.MapContextId;
        private const float BossClearance = 35;

        private static readonly (uint Pool, (double X, double Y, double Z) At)[] Friends =
        {
            (N.Walters, N.WaltersAt), (N.Heard, N.HeardAt), (N.Stanzler, N.StanzlerAt), (N.Whitney, R.WhitneyAt), (T.Perry, T.PerryAt),
            (P.Director, P.DirectorAt), (P.Alexander, P.AlexanderAt), (P.Pearce, P.PearceAt), (T.Crawford, T.CrawfordAt), (T.Cottman, AbyssFixAV1.CottmanAt),
            (R.Hayes, R.HayesAt), (R.Earhardt, R.EarhardtAt), (R.Monlo, R.MonloAt),
            (AbyssDybukkarNpcsV1.Ackroyd, AbyssDybukkarNpcsV1.AckroydAt), (AbyssSectionFiveNpcsV1.Chambers, AbyssSectionFiveNpcsV1.ChambersAt),
            (C.Joss, C.JossAt), (C.Maxwell, C.MaxwellAt), (C.Carr, C.CarrAt), (C.Bester, C.BesterAt), (C.Granger, C.GrangerAt),
            (810030, (356, 528.28, -112)), (810031, (350, 529.03, -104)), (810032, (342, 527.72, -114)),
            (510059, (346.3, 529.4, -110.1)), (810041, (-100, 555.47, 288)), (810042, (-97, 555.47, 291)),
            (810043, (-112, 554.34, 300))
        };

        private static Vector3 V(double x, double y, double z) => new((float)x, (float)y, (float)z);

        /// <summary>
        /// Every friendly NPC of the set stands at least 34 m outside every hostile automatic pool's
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
                    Assert.IsGreaterThanOrEqualTo(34f, gap, $"NPC pool {id} and hostile pool {hostile.Id}");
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

        [TestMethod]
        public void NeobotsAndBarbTicksHaveRoomToRefillAwayFromOtherGroups()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var hostiles = HostilePools(harness);
            foreach (var id in new uint[] { 810037, 810038, 810039, 810040, 810048 })
            {
                var spawn = hostiles.Single(row => row.Id == id);
                foreach (var other in hostiles.Where(row => row.Id != id))
                {
                    var gap = Vector2.Distance(new((float)spawn.PosX, (float)spawn.PosZ), new((float)other.PosX, (float)other.PosZ))
                        - (float)(spawn.Radius + other.Radius);
                    Assert.IsGreaterThanOrEqualTo(60f, gap, $"pool {id} and hostiles {other.Id}");
                }
            }
        }

        /// <summary>Each named boss keeps BossClearance from the edge of the nearest hostile pool.</summary>
        [TestMethod]
        public void TheBossesStandApartFromOtherHostilePools()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var hostiles = HostilePools(harness);
            foreach (var (pool, at) in new[] { (N.ColonyKingPool, N.ColonyKingAt), (N.MustangSallyPool, N.MustangSallyAt),
                         (AbyssSectionFiveNpcsV1.SuperSoldier, AbyssSectionFiveNpcsV1.SuperSoldierAt), (810036U, (X: 334d, Y: 536.64d, Z: -333d)),
                         (810044U, (X: -403d, Y: 527.65d, Z: 315d)), (810045U, (X: 138d, Y: 541.78d, Z: 271d)),
                         (810046U, (X: 237d, Y: 539.9d, Z: 364d)), (810047U, (X: -98d, Y: 555.09d, Z: 563d)) })
                foreach (var hostile in hostiles.Where(row => row.Id != pool))
                {
                    var gap = Vector2.Distance(new((float)at.X, (float)at.Z), new((float)hostile.PosX, (float)hostile.PosZ)) - (float)hostile.Radius;
                    Assert.IsGreaterThanOrEqualTo(BossClearance, gap, $"boss pool {pool} and hostile pool {hostile.Id}");
                }
        }

        /// <summary>A player's half width for the walks (as ThunderheadGuardTests).</summary>
        private const float HalfWidth = 0.5f;

        /// <summary>Each walk is also walked with its start moved this far along its first stretch (samples fall elsewhere).</summary>
        private static readonly float[] StartShifts = { 0, 0.13f, 0.27f, 0.4f };

        /// <summary>
        /// The play sheet's walks (docs/abyss-playtest.md, Set 1). The navmesh does not join Icarus Post and the Devil's Cauldron
        /// (its walk is by a pad), and its own walks there touch props at a player's width; these corners come from a grid search
        /// on the client floor (probe of 2026-12-05). Icarus to the Cauldron passes the ridge gap at (27, -497) .. (26, -490).
        /// Out of the hospital tent by its south side (to-fix row 2: the straight leg to (26, -532.4) stops at the tent's crates
        /// at (5.3, -534.5); the real client's walk of 2026-12-06 09:23).
        /// </summary>
        internal static readonly (string Label, Vector3[] Corners)[] Walks =
        {
            ("Stanzler to the Cauldron", new[]
            {
                V(-6.0, 535.87, -545.0), V(-10.0, 535.8, -547.0), V(-6.2, 535.3, -550.8), V(-0.4, 534.8, -551.9), V(7.4, 534.2, -550.1),
                V(14.7, 534.3, -546.1), V(20.7, 532.5, -540.2), V(25.7, 534.5, -532.8), V(30.0, 539.44, -508.0), V(30.0, 540.47, -503.0),
                V(27.0, 541.26, -497.0), V(26.0, 539.99, -490.0), V(28.0, 540.89, -484.0), V(31.8, 539.81, -474.0), V(38.5, 538.47, -468.8),
                V(46.0, 540.10, -448.0), V(44.0, 541.38, -440.0), V(46.0, 536.90, -419.7), V(46.2, 534.81, -400.2)
            }),
            ("Cauldron pool 540153 to 540152", new[]
            {
                V(46.2, 534.81, -400.2), V(18.5, 532.71, -380.0), V(9.5, 532.12, -377.0), V(2.0, 532.88, -374.0), V(-1.0, 532.23, -372.5),
                V(-10.0, 533.06, -365.0), V(-19.0, 533.95, -362.0), V(-24.8, 534.36, -357.5), V(-27.7, 536.28, -353.4)
            }),
            ("Cauldron to the Colony King", new[]
            {
                V(46.2, 534.81, -400.2), V(90.0, 536.36, -371.9), V(96.0, 537.8, -371.0), V(101.0, 539.0, -369.0), V(110.0, 541.2, -369.0),
                V(116.0, 541.21, -366.0), V(129.0, 539.78, -364.0), V(130.0, 539.27, -364.0), V(136.0, 539.51, -360.0), V(138.0, 539.98, -358.0),
                V(170.0, 545.61, -344.0), V(183.4, 549.51, -348.1)
            }),
            // Past the Shelf's step at (-136, -501) north of it (to-fix row 1: the real client stops at (-131..-134, 529.4, -503.4)
            // on the navmesh's line; route A, real client 2026-12-06 10:4x).
            ("Whitney to Mustang Sally", new[]
            {
                V(-2.0, 535.76, -545.0), V(-12.0, 535.91, -544.0), V(-27.2, 536.11, -539.2), V(-28.0, 535.91, -540.4),
                V(-29.2, 535.91, -541.6), V(-35.2, 535.91, -542.0), V(-36.8, 535.91, -542.0), V(-68.8, 530.91, -535.6), V(-73.6, 531.11, -534.4),
                V(-149.0, 532.11, -490.0), V(-166.8, 532.51, -489.2), V(-172.0, 533.21, -484.0),
                V(-184.0, 530.44, -490.0), V(-192.4, 529.71, -496.4), V(-206.4, 528.91, -495.2), V(-236.8, 526.51, -494.4), V(-239.2, 525.11, -494.4),
                V(-262.8, 521.51, -503.2), V(-314.8, 523.11, -530.0), V(-319.4, 524.91, -531.0)
            }),
            // Set 2 (navmesh corners, the HQ entered by its north door; probe of 2026-12-05). No walk Icarus to Tantalus (1420): upstream's
            // navmesh and the client floor are cut at the step (-289, -353) (NOTES-upstream-bugs).
            ("Tantalus to The Director", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-466.4, 536.1, -148.8), V(-467.6, 536.5, -149.2), V(-498.8, 535.76, -148.0), V(-506.8, 532.24, -147.6), V(-509.0, 532.11, -145.0), V(-520.4, 532.11, -139.2), V(-524.4, 532.1, -136.4), V(-529.2, 534.1, -137.2), V(-534.4, 534.1, -142.0), V(-537.8, 534.11, -152.5)
            }),
            ("Tantalus to Section One's pad", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-466.4, 536.1, -148.8), V(-467.6, 536.5, -149.2), V(-498.8, 535.76, -148.0), V(-506.8, 532.24, -147.6), V(-509.0, 532.11, -145.0), V(-520.4, 532.11, -139.2), V(-521.5, 532.1, -152.0), V(-520.8, 532.1, -165.6), V(-520.0, 532.3, -167.6), V(-513.2, 536.1, -168.8), V(-512.8, 536.1, -170.8), V(-520.0, 536.1, -172.4), V(-520.4, 536.1, -174.4), V(-512.8, 540.1, -176.4), V(-508.21094, 540.0039, -180.64453)
            }),
            ("Section One's pad to Alexander", new[]
            {
                V(-579.6133, 536.5039, -235.9414), V(-593.2, 536.5, -241.2), V(-601.4, 536.5, -256.5)
            }),
            ("Tantalus to Section Two's pad", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-466.4, 536.1, -148.8), V(-467.6, 536.5, -149.2), V(-498.8, 535.76, -148.0), V(-506.8, 532.24, -147.6), V(-509.0, 532.11, -145.0), V(-520.4, 532.11, -139.2), V(-520.8, 532.1, -138.4), V(-520.0, 532.3, -136.4), V(-513.2, 536.1, -135.2), V(-512.8, 536.1, -133.2), V(-521.2, 536.1, -131.6), V(-521.6, 536.1, -129.6), V(-514.0, 540.1, -127.6), V(-508.3086, 540.0039, -124.75781)
            }),
            ("Section Two's pad to Pearce", new[]
            {
                V(-575.6836, 537.5039, -64.0), V(-601.8, 537.5, -60.4)
            }),
            ("Tantalus to the High Command computer", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-449.2, 532.7, -161.6), V(-448.8, 533.7, -165.2), V(-446.8, 536.1, -181.6), V(-445.6, 544.1, -193.6), V(-444.8, 544.1, -195.2), V(-442.8, 544.1, -197.2), V(-442.8, 544.1, -230.8), V(-449.2, 544.1, -233.2), V(-449.2, 544.1, -242.8), V(-426.8, 544.1, -245.2), V(-426.8, 544.1, -260.8), V(-428.4, 544.1, -264.4), V(-431.2, 544.1, -265.6), V(-440.8, 544.1, -265.2), V(-441.6, 544.1, -260.8), V(-441.2, 544.1, -255.2), V(-438.0, 544.1, -253.0)
            }),
            ("Tantalus to the CID computer", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-426.4, 532.1, -172.8), V(-422.8, 537.9, -271.6), V(-422.8, 536.1, -278.4), V(-435.6, 536.1, -285.2), V(-435.2, 536.1, -287.2), V(-430.2, 536.1, -299.7)
            }),
            ("Charon to the Charon computer", new[]
            {
                V(-7.50297, 534.2578, -166.7337), V(-16.8, 534.1, -148.4), V(-16.8, 534.1, -145.6), V(-13.7, 534.3, -143.4)
            }),
            // Inside the tent by its west side to the computer's use point (to-fix row 10: the line north from Heard stops at
            // (-30.8, -540.2), and from the east side the client cannot see the computer; real client 2026-12-06).
            ("Icarus to the Icarus computer", new[]
            {
                V(-16.40338, 536.2628, -545.06109), V(-27.2, 536.1, -539.2), V(-28.0, 535.9, -540.4), V(-29.2, 535.9, -541.6), V(-30.4, 535.9, -541.6), V(-31.4, 535.9, -541.4), V(-33.0, 536.0, -538.5), V(-33.5, 536.1, -534.0), V(-33.0, 536.1, -530.0), V(-32.4, 536.1, -529.1)
            }),
            // Set 3 (navmesh corners, probe of 2026-12-06): Perry upstairs in High Command, past the High Command computer's walk;
            // Section Three's pad by the HQ's south ramp (the west ramp's step at (-547, -144) is in the way at knee height); Cottman
            // by Charon's east side (a step at (-43, -115) on the navmesh's own walk) and clear of a prop at (-89, -63); fix A's
            // Cottman (-73, -62) on the dry edge before the lava basin (all of the floor west of x -80 here burns).
            ("Tantalus to General Perry", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-449.2, 532.7, -161.6), V(-448.8, 533.7, -165.2), V(-446.8, 536.1, -181.6), V(-445.6, 544.1, -193.6), V(-444.8, 544.1, -195.2), V(-442.8, 544.1, -197.2), V(-442.8, 544.1, -230.8), V(-449.2, 544.1, -233.2), V(-449.2, 544.1, -242.8), V(-426.8, 544.1, -245.2), V(-426.8, 544.1, -260.8), V(-428.4, 544.1, -264.4), V(-429.2, 544.1, -265.2), V(-430.8, 544.1, -273.2), V(-438.0, 544.11, -276.0)
            }),
            ("Tantalus to Section Three's pad", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-466.4, 536.1, -148.8), V(-467.6, 536.5, -149.2), V(-498.8, 535.76, -148.0), V(-506.8, 532.24, -147.6), V(-509.0, 532.11, -145.0), V(-520.4, 532.11, -139.2), V(-521.5, 532.1, -152.0), V(-524.0, 532.1, -165.6), V(-524.4, 532.1, -167.6), V(-539.2, 535.7, -167.2), V(-541.2, 536.1, -166.8), V(-554.8, 536.1, -164.0), V(-556.0, 536.1, -164.4), V(-558.4, 540.1, -172.0), V(-562.66016, 540.0039, -178.80469)
            }),
            ("Section Three's pad to Crawford", new[]
            {
                V(-644.3906, 536.5039, -201.55078), V(-660.0, 536.51, -201.5)
            }),
            ("Charon to Cottman", new[]
            {
                V(-7.50297, 534.2578, -166.7337), V(-17.6, 534.1, -149.2), V(-24.0, 534.1, -140.0), V(-20.4, 534.1, -136.4), V(-20.0, 534.5, -134.8), V(-25.2, 534.5, -113.2), V(-25.6, 534.1, -112.0), V(-41.6, 533.9, -81.6), V(-42.8, 533.9, -80.0), V(-70.0, 532.81, -70.0), V(-73.0, 533.24, -62.0)
            }),
            // Set 4 (navmesh corners, probe of 2026-12-06): Hayes straight from the Tantalus waypoint; Section Four's pad A by the HQ's
            // north ramp; Monlo from the Tampeii Settlement waypoint 375; Agent Trent on the Cauldron's east rim, Stingers' walk from
            // Stanzler (Walks[0]) up to the top of the ramp, clear of the Cauldron's pools.
            ("Tantalus to Sergeant Hayes", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-430.0, 532.11, -150.0)
            }),
            ("Tantalus to Section Four's pad", new[]
            {
                V(-438.5695, 532.0664, -137.205), V(-466.4, 536.11, -148.8), V(-467.6, 536.51, -149.2), V(-493.6, 536.51, -148.4), V(-504.5, 532.95, -149.0), V(-510.5, 532.15, -144.5), V(-520.4, 532.11, -139.2), V(-524.4, 532.11, -136.4), V(-539.2, 535.71, -136.8), V(-541.2, 536.11, -137.2), V(-554.8, 536.11, -140.0), V(-556.0, 536.11, -139.6), V(-558.0, 540.11, -132.4), V(-560.71875, 540.0039, -123.97266)
            }),
            ("Section Four's pad to Earhardt", new[]
            {
                V(-667.0547, 544.5039, -23.761719), V(-667.0, 544.21, -40.0)
            }),
            ("Tampeii to Zupa Monlo", new[]
            {
                V(409.04688, 542.28125, -114.91016), V(407.6, 542.31, -118.0), V(406.8, 541.91, -119.6), V(404.4, 542.11, -121.6), V(403.2, 542.11, -122.0), V(382.4, 536.51, -118.4), V(380.0, 535.6, -117.0), V(375.2, 532.91, -118.0), V(350.0, 528.58, -110.1)
            }),
            ("Stanzler to Agent Trent", new[]
            {
                V(-6.0, 535.87, -545.0), V(-10.0, 535.8, -547.0), V(-6.2, 535.3, -550.8), V(-0.4, 534.8, -551.9), V(7.4, 534.2, -550.1),
                V(14.7, 534.3, -546.1), V(20.7, 532.5, -540.2), V(25.7, 534.5, -532.8), V(30.0, 539.44, -508.0), V(30.0, 540.47, -503.0),
                V(27.0, 541.26, -497.0), V(26.0, 539.99, -490.0), V(28.0, 540.89, -484.0), V(31.8, 539.81, -474.0), V(38.5, 538.47, -468.8),
                V(46.0, 540.10, -448.0)
            })
        };

        /// <summary>
        /// The play sheet's walks on the client's floor with a player's width, there and back, from the start and from the start
        /// moved StartShifts along its first stretch; each ends at its place (the walk's last corner is the NPC, pool or boss).
        /// </summary>
        [TestMethod]
        public void ThePlaySheetsWalksGoOnTheClientsFloor()
        {
            var dataDir = F.ClientData();
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.EnterAbyss(harness);
            using var meshes = new MeshLibrary(dataDir, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(dataDir, "maps", MapName(harness)), meshes, 1);
            var failures = new List<string>();
            var walked = 0;
            foreach (var (label, corners) in Walks)
                foreach (var (direction, way) in new[] { ("there", corners), ("back", corners.Reverse().ToArray()) })
                {
                    var first = Vector2.Distance(new(way[0].X, way[0].Z), new(way[1].X, way[1].Z));
                    foreach (var shift in StartShifts.Where(shift => shift == 0 || first > shift + 0.05f))
                    {
                        walked++;
                        var line = way.ToList();
                        line[0] = Vector3.Lerp(way[0], way[1], shift / first);
                        if (Ashen.AshenFixBTests.ClientFloorLine(geometry, line, line[^1], null, HalfWidth) is { } why)
                            failures.Add(FormattableString.Invariant($"{label} {direction} (start +{shift} m): {why}"));
                    }
                }
            var ends = new[]
            {
                (Walks[0].Corners[0], N.StanzlerAt), (Walks[2].Corners[^1], N.ColonyKingAt), (Walks[3].Corners[0], R.WhitneyAt), (Walks[3].Corners[^1], N.MustangSallyAt),
                (Walks[4].Corners[^1], P.DirectorAt), (Walks[6].Corners[^1], P.AlexanderAt), (Walks[8].Corners[^1], P.PearceAt),
                (Walks[13].Corners[^1], T.PerryAt), (Walks[15].Corners[^1], T.CrawfordAt), (Walks[16].Corners[^1], AbyssFixAV1.CottmanAt),
                (Walks[17].Corners[^1], R.HayesAt), (Walks[19].Corners[^1], R.EarhardtAt), (Walks[20].Corners[^1], R.MonloAt),
                (Walks[21].Corners[^1], (AbyssCaseInPointV1.TrentAt.X, AbyssCaseInPointV1.TrentAt.Y, AbyssCaseInPointV1.TrentAt.Z))
            };
            foreach (var (index, computer) in new[] { (9, AbyssHumanFactorV1.Computers[0]), (10, AbyssHumanFactorV1.Computers[1]), (11, AbyssHumanFactorV1.Computers[2]), (12, AbyssHumanFactorV1.Computers[3]) })
                // A walk ends where the player uses the computer: within 4 m (the real client used the Icarus one from 3.3 m;
                // the computer itself stands in the way of a closer walk).
                Assert.IsLessThan(4f, Vector2.Distance(new(Walks[index].Corners[^1].X, Walks[index].Corners[^1].Z), new(computer.At.X, computer.At.Z)), $"walk {index} ends by {computer.Role}");
            foreach (var (end, at) in ends)
                Assert.IsLessThan(0.5f, Vector2.Distance(new(end.X, end.Z), new((float)at.X, (float)at.Z)), $"walk end {end} at {at}");
            Assert.IsGreaterThanOrEqualTo(2 * Walks.Length, walked, "the walks are walked");
            Assert.IsEmpty(failures, $"{failures.Count}: " + string.Join("; ", failures));
        }

        // A waypoint journey separates Charon from Archeron. Start a new walk on arrival.
        // Each pair below follows the navmesh, including the bend north of the sandbags and
        // the passage to the foot of the falls. The tests use the actual mission endpoints.
        internal static IReadOnlyDictionary<string, Vector3[]> CrossingWalks()
        {
            static Vector3 Point((double X, double Y, double Z) at) => V(at.X, at.Y, at.Z);
            var gauges = AbyssStyxAndStonesV1.Sites.Select(at => V(at.X, at.Y, at.Z)).ToArray();
            var tunnel = AbyssCrossingGuardV1.At;
            var routes = new Dictionary<string, Vector3[]>
            {
                ["Tantalus north"] = new[] { AbyssIcarusTests.TantalusWaypoint, Point(C.NorthAt) },
                ["Tantalus south"] = new[] { AbyssIcarusTests.TantalusWaypoint, Point(C.SouthAt) },
                ["Joss"] = new[] { Point(C.NorthAt), Point(C.JossAt) },
                ["Maxwell"] = new[] { Point(C.NorthAt), Point(C.MaxwellAt) },
                ["Charon"] = new[] { V(-7.5, 534.26, -166.7), Point(C.BesterAt), Point(C.CarrAt) },
                ["East tunnel"] = new[] { Point(C.CarrAt), V(tunnel.X, tunnel.Y, tunnel.Z) },
                ["Archeron"] = new[] { V(-95.1, 555.41, 281.2), V(-125.6, 554.5, 352), gauges[0] },
                ["Styx bank"] = gauges,
                ["Brimstone Falls"] = new[] { gauges[^1], V(-173, 549.25, 503), V(-174, 550.88, 554), V(-166, 552.3, 574), Point(C.GrangerAt) }
            };
            return routes;
        }

        // The pad to Monlo is Walks[20]. The direct navmesh descent at x 381 hits a
        // high step on the client. Resume from Monlo for the village and from the pad
        // for the ruins, crossing the wall where the gate has fallen.
        internal static IReadOnlyDictionary<string, Vector3[]> SettlementWalks()
        {
            static Vector3 Point(Rasa.Missions.Scenes.ScenePosition at) => V(at.X, at.Y, at.Z);
            var bots = AbyssSettlementV1.Bots.Select(Point).ToArray();
            var gate = V(464, 556, -10);
            var village = V(350, 528.58, -110.1);
            var flares = AbyssPerimeterV1.Flares.Select(Point).ToArray();
            return new Dictionary<string, Vector3[]>
            {
                ["Tampeii"] = new[] { village, V(346.3, 529.4, -110.1), V(342, 527.72, -114), V(350, 529.03, -104), V(356, 528.28, -112) },
                ["Lair"] = new[] { village, V(344, 529, -248), Point(AbyssSettlementV1.Lair) },
                ["Gate"] = new[] { Walks[20].Corners[0], gate, flares[0] },
                ["Flares"] = flares,
                ["Stations"] = new[] { flares[0] }.Concat(AbyssPerimeterV1.Stations.Select(Point)).ToArray(),
                ["Reconstructors"] = new[] { gate, bots[0], flares[3], bots[1] },
                ["West Wardens"] = new[] { flares[1], bots[2], gate },
                ["East Wardens"] = new[] { gate, bots[3] }
            };
        }

        internal static IReadOnlyDictionary<string, Vector3[]> VillageApproach() =>
            new Dictionary<string, Vector3[]> { ["Waypoint to Monlo"] = Walks[20].Corners };

        internal static IReadOnlyDictionary<string, Vector3[]> ArcheronWalks()
        {
            static Vector3 Point(Rasa.Missions.Scenes.ScenePosition at) => V(at.X, at.Y, at.Z);
            var archeron = V(-95, 555, 281);
            var tunnel = V(285, 545, 156);
            var falls = V(C.GrangerAt.X, C.GrangerAt.Y, C.GrangerAt.Z);
            var cpu = AbyssArcheronV1.Clusters.Select(Point).ToArray();
            var routes = new Dictionary<string, Vector3[]>
            {
                ["Archeron Post"] = new[] { archeron, V(-100, 555.47, 288), V(-97, 555.47, 291), V(-112, 554.34, 300), archeron },
                ["Cave mouth"] = new[] { archeron, V(-240, 544, 240) },
                ["West bank"] = new[] { falls, Point(AbyssArcheronV1.TickAt) },
                ["East bank"] = new[] { falls, Point(AbyssArcheronV1.GnullAt) },
                // Walks[21] links Trent's location to Stanzler across the navmesh
                // break at the Icarus ramp. This way out works with both camps lost.
                ["Monlo to Agent Trent"] = new[]
                {
                    V(350, 528.58, -110.1), V(280, 549, -360), V(275, 548, -357), V(255, 549, -355),
                    V(232, 549, -352), V(225, 548, -350), V(209, 547, -351), V(201, 548, -345),
                    V(185, 549, -344), V(169, 545, -344), V(46, 540.1, -448)
                },
                ["Stanzler to Icarus"] = new[] { V(-6, 535.9, -545), V(-16.4, 536.3, -545.1) },
                ["Monlo to Dybukkar waypoint"] = new[] { V(350, 528.58, -110.1), V(240.8, 549.88, 463.8) },
                ["Dybukkar waypoint approach"] = new[]
                {
                    V(257, 540.84, 361), V(218, 538.5, 381), V(200.4, 540.5, 390.4),
                    V(186.4, 550.1, 412), V(240.8, 549.88, 463.8)
                },
                ["Tampeii to Bane tunnel"] = new[] { V(409, 542, -115), V(401, 538, -78), V(350, 550, 74), V(318, 542, 80), tunnel },
                ["Underground"] = new[] { tunnel, cpu[0], cpu[1], cpu[2], cpu[3] },
                ["Assembly hall"] = new[] { tunnel, cpu[0], cpu[1], cpu[2], cpu[4], cpu[5] },
                ["Dybukkar"] = new[] { tunnel, Point(AbyssArcheronV1.HoktulAt), tunnel, V(265, 538.03, 345), V(257, 540.84, 361), Point(AbyssArcheronV1.LagrotzAt) }
            };
            foreach (var (key, path) in CrossingWalks().Where(pair => pair.Key is "Archeron" or "Styx bank" or "Brimstone Falls"))
                routes.Add(key, path);
            return routes;
        }

        // Two navmesh components meet in the west cave. Check the actual footpath across
        // that seam, including half a metre on either side, all the way to the Jump shrine.
        internal static IReadOnlyDictionary<string, Vector3[]> GrimorWalk()
        {
            var points = new[]
            {
                V(-240, 544, 240), V(-285, 547.3, 240), V(-306, 548.68, 252), V(-312, 548.62, 246),
                V(-330, 542.41, 249), V(-336, 538.55, 243), V(-354, 537.09, 237), V(-366, 531.83, 240),
                V(-384, 532.32, 237), V(-402, 532.48, 243), V(-408, 532.77, 237), V(-420, 530.67, 240),
                V(-429, 532.23, 246), V(-426, 531.09, 252), V(-405, 533.4, 258), V(-390, 530.54, 288),
                V(-393, 529.2, 303), V(-403, 527.65, 315)
            };
            var walks = Enumerable.Range(1, points.Length - 1)
                .ToDictionary(i => $"Jump {i}", i => new[] { points[i - 1], points[i] });
            // Carry the stride through the bends too. Restarting at each point misses a ledge at X/Z -411/240.
            walks.Add("Cave mouth to Jump", points);
            return walks;
        }

        [TestMethod]
        public void BothDirectionsOfTheCrossingWalksHaveAClientFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var nav = AbyssIcarusTests.EnterAbyss(harness).NavMesh;
            var data = F.ClientData();
            using var meshes = new MeshLibrary(data, F.MeshCsv());
            var geometry = MapGeometry.Load(Path.Combine(data, "maps", MapName(harness)), meshes, 1);
            var failures = new List<string>();
            var mapName = MapName(harness);
            foreach (var (label, edge) in GrimorWalk())
                foreach (var line in new[] { edge, edge.Reverse().ToArray() })
                {
                    var track = new List<Vector3>();
                    if (Ashen.AshenFixBTests.ClientFloorLine(geometry, line, line[^1], halfWidth: HalfWidth, track: track) is { } why)
                        failures.Add($"{label} {line[0]} to {line[^1]}: {why}");
                    Assert.IsFalse(track.Any(p => LavaDamage.InLava(mapName, p)), label);
                }
            foreach (var (label, route) in CrossingWalks().Concat(SettlementWalks()).Concat(ArcheronWalks())
                .DistinctBy(pair => pair.Key))
            {
                var points = route.Select(at => nav.Nearest(at) ?? at).ToArray();
                for (var index = 1; index < points.Length; index++)
                {
                    var first = points[index - 1];
                    var last = points[index];
                    foreach (var (start, end) in new[] { (first, last), (last, first) })
                        if (Ashen.AshenFixBTests.ClientFloorWalk(nav, geometry, start, end) is { } why)
                            failures.Add($"{label} {start} to {end} failed because {why}");
                }
            }
            Assert.IsEmpty(failures, string.Join("\n", failures));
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
                    ("Mustang Sally", V(N.MustangSallyAt.X, N.MustangSallyAt.Y, N.MustangSallyAt.Z), F.Walkable, MarkerHeight),
                    ("Robo", V(P.RoboAt.X, P.RoboAt.Y, P.RoboAt.Z), F.Walkable, MarkerHeight),
                    ("Agent Trent", V(AbyssCaseInPointV1.TrentAt.X, AbyssCaseInPointV1.TrentAt.Y, AbyssCaseInPointV1.TrentAt.Z), F.Walkable, MarkerHeight) })
                .Concat(AbyssHumanFactorV1.Computers.Select(computer => (computer.Role, new Vector3(computer.At.X, computer.At.Y, computer.At.Z), F.Walkable, MarkerHeight)))
                .Concat(new[] { ("Super Soldier", V(AbyssSectionFiveNpcsV1.SuperSoldierAt.X, AbyssSectionFiveNpcsV1.SuperSoldierAt.Y, AbyssSectionFiveNpcsV1.SuperSoldierAt.Z), F.Walkable, MarkerHeight) })
                .Concat(AbyssSectionFiveNpcsV1.MachinaPools.Select(pool => ($"Machina pool {pool.Pool}", V(pool.At.X, pool.At.Y, pool.At.Z), F.Walkable, MarkerHeight)))
                .Concat(AbyssChambersOfHorrorV1.ChambersAt.Select((at, i) => (AbyssChambersOfHorrorV1.ChamberRole(i), new Vector3(at.X, at.Y, at.Z), F.Walkable, MarkerHeight)))
                .Concat(AbyssPenumbraStrainV1.Researchers.Select(one => (AbyssPenumbraStrainV1.Role(one.Name), new Vector3(one.At.X, one.At.Y, one.At.Z), F.Walkable, MarkerHeight)))
                .Concat(harness.World.MissionIndicatorEntries.AsNoTracking().Where(entry => entry.ContentRevision == AbyssMissionDataV1.Revision).AsEnumerable()
                    .Where(entry => AbyssMissionTests.ExpectedMap(entry.MissionId, entry.ObjectiveId) == Map)
                    .Select(entry => ($"marker {entry.MissionId}.{entry.ObjectiveId}/{entry.IndicatorId}", V(entry.PosX, entry.PosY, entry.PosZ), F.Walkable, MarkerHeight)))
                .ToList();
            Assert.HasCount(Friends.Length + 4 + AbyssHumanFactorV1.Computers.Length + 1 + AbyssSectionFiveNpcsV1.MachinaPools.Length +
                AbyssChambersOfHorrorV1.ChambersAt.Length + AbyssPenumbraStrainV1.Researchers.Length + AbyssMissionTests.OpenMapIndicators, places);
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

                // Include any upstream migrations between two Abyss sets in the rollback baseline.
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
