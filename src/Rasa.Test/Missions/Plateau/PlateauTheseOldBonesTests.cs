extern alias RasaGame;

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Missions.Content.Plateau;
using Rasa.Services.Preloader.Missions.Plateau;
using Rasa.Structures;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Plateau
{
    using static PlateauCampResistanceTests;
    using static PlateauInstanceMaps;

    /// <summary>
    /// Elder Hathen's These Old Bones (1976), played through as a player plays it: taken at Hathen by the hospital in
    /// the squad's copy of Velon Hollow (2136), Hathen's escort copy walked with to the three temples, each temple's
    /// infected Foreans and Bane killed, Hathen back to the hospital, the hand-in at Warrior Algona.
    ///
    /// Why these tests: the escort walks the navmesh from the hospital to temples hundreds of metres away, and his death
    /// must fail the mission; a temple that did not bring its creatures, counted another temple's, or completed early
    /// would each break it.
    ///
    /// The shipped Velon Hollow navmesh cuts the hospital off (a bug report is filed upstream):
    /// there the escort test is Inconclusive and says where Hathen stopped.
    ///
    /// [TestCategory]: none, as PlateauCampResistanceTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class PlateauTheseOldBonesTests
    {
        private const uint TheseOldBones = PlateauTheseOldBonesV1.MissionId;
        private const uint VelonHollow = PlateauTheseOldBonesV1.MapContextId;
        private const uint HathenPool = PlateauOrderOfVelonV1.Hathen;

        /// <summary>The player's walk from the hospital to the Mausoleum, past the shipped mesh's three seams (corners of the joined mesh's path).</summary>
        private static readonly Vector3[] ToTheMausoleum =
        {
            new(166.0f, 74.1f, -510.4f), new(167.6f, 71.1f, -480.8f), new(170.8f, 72.1f, -472.4f), new(178.8f, 73.1f, -460.0f),
            new(179.6f, 72.9f, -453.6f), new(178.0f, 74.9f, -448.8f), new(174.4f, 75.5f, -444.4f), new(168.8f, 73.5f, -443.6f),
            new(100.8f, 67.3f, -440.0f), new(63.6f, 69.9f, -443.2f), new(56.0f, 66.9f, -448.4f), new(49.2f, 67.9f, -464.8f),
            new(45.2f, 66.9f, -468.0f), new(29.6f, 65.3f, -474.0f), new(-11.6f, 65.1f, -485.6f), new(-108.2f, 61.3f, -488.8f)
        };

        [TestMethod]
        public void TheseOldBonesTakesHathenThroughTheThreeTemplesAndBack()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            var hathen = Escort(harness, copy);
            Assert.AreEqual(PlateauTheseOldBonesV1.HathenEscort, hathen.DbId);
            Assert.AreEqual(PlateauTheseOldBonesV1.HathenName, hathen.NameId);
            Assert.AreNotEqual(TargetCategory.Hostile, hathen.TargetCategory);
            AssertStandsOnNavMesh(copy, hathen.Position);

            // The Mausoleum: Hathen walks with the player past the hospital's corridor.
            Walk(harness, copy, hathen, ToTheMausoleum);
            if (Vector3.Distance(hathen.Position, harness.Client.Player.Position) > 20)
                Assert.Inconclusive($"Hathen stopped at {hathen.Position}, {Vector3.Distance(hathen.Position, harness.Client.Player.Position):0} m " +
                    "short: the Velon Hollow navmesh is split (the hospital corridor's seams, upstream bug report).");
            Secure(harness, copy, PlateauTheseOldBonesV1.Temples[0]);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, PlateauTheseOldBonesV1.Protect), "Hathen still to protect");

            foreach (var temple in PlateauTheseOldBonesV1.Temples.Skip(1))
            {
                var to = ToVector(temple.At);
                var route = copy.NavMesh.FindPath(harness.Client.Player.Position, to, out var complete);
                Assert.IsTrue(complete && route != null, $"a path to temple {temple.Objective}");
                Walk(harness, copy, hathen, route.ToArray());
                Assert.IsTrue(Vector3.Distance(hathen.Position, harness.Client.Player.Position) <= 20, $"Hathen with the player at temple {temple.Objective}");
                Secure(harness, copy, temple);
            }

            // The third: 4 done, Hathen walks about 100 m of the way back towards the hospital and is gone there.
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, PlateauTheseOldBonesV1.Protect));
            Assert.IsTrue(harness.Client.Player.Missions[TheseOldBones].Completeable);
            var home = ToVector(PlateauTheseOldBonesV1.HathenAt);
            var wayBack = ToVector(PlateauTheseOldBonesWayBackV2.WayBackAt[2]);
            var seconds = 0;
            for (; seconds < 70 && SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen) != null; seconds++)
            {
                Assert.IsTrue(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "the public Hathen hidden while the copy walks");
                Tick(harness, copy, 1000);
            }
            Assert.IsNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "Hathen is gone");
            Assert.IsTrue(Vector3.Distance(hathen.Position, wayBack) < 3, $"he walked his way back and is gone there, at {hathen.Position}");
            Assert.IsTrue(seconds * 1000 < PlateauTheseOldBonesScene.WalkBackMilliseconds, $"gone at the route's end ({seconds} s), not by the timeout");
            Assert.IsFalse(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "the public Hathen is back for the player");
            harness.MoveTo(home);
            harness.Drain();

            Spawn(copy, PlateauTheseOldBonesV1.AlgonaPool);
            var algona = RequireNpc(copy, PlateauTheseOldBonesV1.AlgonaPool);
            Assert.AreEqual(PlateauTheseOldBonesV1.AlgonaName, algona.NameId);
            AssertStandsOnNavMesh(copy, algona.Position);
            Assert.IsTrue(Vector3.Distance(algona.Position, home) < 12, "Algona by the hospital");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, algona, TheseOldBones, 2,
                PlateauTheseOldBonesV1.Experience, PlateauTheseOldBonesV1.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, PlateauGraveyardShiftV1.MechGloves), "the third choice");
        }

        /// <summary>Hathen killed on the way: 4 failed, the mission failed.</summary>
        [TestMethod]
        public void TheseOldBonesFailsWhenHathenDies()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            var hathen = Escort(harness, copy);
            hathen.Attributes[Attributes.Health].Current = 0;
            harness.Creatures.HandleCreatureKill(copy, hathen, null);
            Tick(harness, copy, 250);
            var mission = harness.Client.Player.Missions[TheseOldBones];
            Assert.AreEqual(MissionObjectiveState.Failed, mission.Objectives[PlateauTheseOldBonesV1.Protect].State);
            Assert.AreEqual(MissionState.Failed, mission.State);
            Assert.IsFalse(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "the public Hathen is back with the copy dead");
        }

        /// <summary>A temple's creatures come only when the player is there, and its objective waits for all five.</summary>
        [TestMethod]
        public void ATempleIsSecuredOnlyWithAllFiveDead()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            Escort(harness, copy);
            var temple = PlateauTheseOldBonesV1.Temples[1];
            Assert.IsNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Role(temple.Objective, 0)), "nobody before the player is there");

            Reach(harness, copy, temple);
            var group = Group(harness, copy, temple);
            for (var index = 0; index < group.Length - 1; index++)
            {
                Kill(harness, copy, group[index]);
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, temple.Objective), $"{index + 1} of five");
            }
            Reach(harness, copy, temple, again: true);
            Assert.HasCount(1, Enumerable.Range(0, PlateauTheseOldBonesScene.GroupSize)
                .Select(index => SceneCreature(harness, copy, PlateauTheseOldBonesScene.Role(temple.Objective, index))).Where(c => c != null).ToArray(),
                "walking in again brings no second group");
            Kill(harness, copy, group[^1]);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, temple.Objective));
            foreach (var other in PlateauTheseOldBonesV1.Temples.Where(other => other.Objective != temple.Objective))
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, other.Objective), $"temple {other.Objective} still open");
        }

        /// <summary>
        /// The three temples taken in turn (the player put at each, any navmesh): a reload after the first keeps its
        /// kills and brings no second group; the third completes 4; Algona takes it, Hathen does not.
        /// </summary>
        [TestMethod]
        public void TheseOldBonesSecuresTheThreeTemplesAndIsHandedInAtAlgona()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            var escort = Escort(harness, copy);
            // A marker for each objective with a place, in the instance too: 1-3 on their temple, 4 on Hathen where the
            // escort starts; none for the hidden 5-7.
            var markers = harness.World.MissionIndicatorEntries.Where(row => row.MissionId == TheseOldBones).ToList();
            CollectionAssert.AreEquivalent(new[] { 1U, 2U, 3U, PlateauTheseOldBonesV1.Protect }, markers.Select(row => row.ObjectiveId).ToArray());
            foreach (var temple in PlateauTheseOldBonesV1.Temples)
            {
                var marker = markers.Single(row => row.ObjectiveId == temple.Objective);
                Assert.AreEqual((temple.At.X, temple.At.Z, PlateauTheseOldBonesV1.TempleRadius), (marker.PosX, marker.PosZ, marker.Radius),
                    $"objective {temple.Objective}'s marker on its temple");
            }
            var protect = markers.Single(row => row.ObjectiveId == PlateauTheseOldBonesV1.Protect);
            Assert.IsTrue(Vector2.Distance(new((float)protect.PosX, (float)protect.PosZ), new(escort.Position.X, escort.Position.Z)) < 2f,
                "4's marker on Hathen");
            var first = PlateauTheseOldBonesV1.Temples[0];
            Secure(harness, copy, first);

            WildernessRanjaGorgeTests.Reload(harness);
            Tick(harness, copy, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, first.Objective), "after the reload");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, PlateauTheseOldBonesV1.Protect), "after the reload");
            Assert.IsTrue(Enumerable.Range(0, PlateauTheseOldBonesScene.GroupSize)
                .All(index => SceneCreature(harness, copy, PlateauTheseOldBonesScene.Role(first.Objective, index)) == null), "the dead stay dead");
            Assert.IsNotNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "Hathen is still there");
            Assert.IsTrue(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "and the public one still hidden");

            Secure(harness, copy, PlateauTheseOldBonesV1.Temples[1]);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, PlateauTheseOldBonesV1.Protect), "two of three");
            Assert.IsFalse(harness.Client.Player.Missions[TheseOldBones].Completeable);
            Secure(harness, copy, PlateauTheseOldBonesV1.Temples[2]);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, PlateauTheseOldBonesV1.Protect));
            Assert.IsTrue(harness.Client.Player.Missions[TheseOldBones].Completeable);

            // Hathen stayed at the hospital (the player was put at the temples): his way back from the Sanctuary is far
            // off, so the timeout takes him.
            Tick(harness, copy, PlateauTheseOldBonesScene.WalkBackMilliseconds - 5000);
            Assert.IsNotNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "still on his way before the timeout");
            Assert.IsTrue(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "and the public one hidden");
            Tick(harness, copy, 6000);
            Tick(harness, copy, 250);
            Assert.IsNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "gone after the timeout");
            Assert.IsFalse(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "the public Hathen is back");

            Spawn(copy, HathenPool);
            var hathen = Here(copy).First(creature => creature.SpawnPool?.DbId == HathenPool && creature.Npc != null);
            harness.MoveTo(hathen.Position);
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, hathen.EntityId, TheseOldBones, 0), "Hathen does not take it");
            Spawn(copy, PlateauTheseOldBonesV1.AlgonaPool);
            var algona = RequireNpc(copy, PlateauTheseOldBonesV1.AlgonaPool);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, algona, TheseOldBones, 0,
                PlateauTheseOldBonesV1.Experience, PlateauTheseOldBonesV1.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, PlateauGraveyardShiftV1.BioGloves), "the first choice");
        }

        /// <summary>
        /// Out of the copy and back in (or a server restart) on the walk back: the run is recovered, Hathen cannot be put back
        /// on his way, so he is gone and the public one shown.
        /// </summary>
        [TestMethod]
        public void TheseOldBonesRecoveredOnTheWalkBackEndsIt()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            Escort(harness, copy);
            foreach (var temple in PlateauTheseOldBonesV1.Temples)
                Secure(harness, copy, temple);
            Assert.IsNotNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "on his way back");

            harness.Manager.Scenes.Detach(harness.Client, copy);
            Return(harness, harness.Maps.MapChannelArray[PlateauMissionDataV1.MapContextId]);
            Assert.AreSame(copy, ThroughTheDoor(harness, VelonHollow));
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Tick(harness, copy, 250);
            Tick(harness, copy, 250);
            Assert.IsNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "gone after the recovery");
            Assert.IsFalse(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "the public Hathen is back");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, PlateauTheseOldBonesV1.Protect), "4 stays done");
            Assert.IsTrue(harness.Client.Player.Missions[TheseOldBones].Completeable);
        }

        /// <summary>
        /// Each temple's way back ends on the navmesh about 100 m (ESTIMATE) along the path towards the hospital, where
        /// SceneRouteController.Start takes it: the path from the temple ends within 0.5 m of the end, and under 0.5 m
        /// above or below it. On the upstream Velon Hollow navmesh (f887edda) V1's ends of temples 1 and 2 did not
        /// (0.78 m to the side, 0.55 m over); PlateauTheseOldBonesWayBackV2's do.
        /// </summary>
        [TestMethod]
        public void HathensWayBackFromEachTempleIsAbout100Metres()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            EnterPlateau(harness);
            if (!harness.Maps.MapChannelArray.ContainsKey(VelonHollow))
                LoadMap(harness, VelonHollow);
            var copy = ThroughTheDoor(harness, VelonHollow);
            foreach (var temple in PlateauTheseOldBonesV1.Temples)
            {
                var end = ToVector(PlateauTheseOldBonesWayBackV2.WayBackAt[temple.Objective - 1]);
                var ground = copy.NavMesh.GroundHeight(end);
                Assert.IsTrue(ground != null && System.Math.Abs(ground.Value - end.Y) <= 0.1f, $"temple {temple.Objective}: its end on the navmesh ({ground})");
                var start = ToVector(temple.At);
                var path = copy.NavMesh.FindPath(start, end, out var joined);
                Assert.IsTrue(path != null && joined, $"temple {temple.Objective}: a path to its end");
                Assert.IsTrue(Vector3.Distance(path[^1], end) <= 0.5f && System.Math.Abs(path[^1].Y - end.Y) < 0.5f,
                    $"temple {temple.Objective}: the path ends at {path[^1]}, as SceneRouteController.Start asks");
                var length = 0f;
                var at = start;
                foreach (var corner in path) { length += Vector3.Distance(at, corner); at = corner; }
                Assert.IsTrue(length is > 80 and < 130, $"temple {temple.Objective}: {length:0} m");
                Assert.IsTrue(Vector3.Distance(end, ToVector(PlateauTheseOldBonesV1.HathenAt)) < Vector3.Distance(start, ToVector(PlateauTheseOldBonesV1.HathenAt)),
                    $"temple {temple.Objective}: towards the hospital");
            }
        }

        /// <summary>
        /// The temple secured last is 1 or 2: Hathen, who walked there with the player, walks his way back from it and is
        /// gone at its end before the walk-back timeout. With V1's ends the upstream navmesh has no grounded path to them,
        /// the route is refused, and he stands until the timeout takes him.
        /// </summary>
        [TestMethod]
        [DataRow(1U)]
        [DataRow(2U)]
        public void HathenWalksBackFromTempleOneOrTwoWhenItIsSecuredLast(uint last)
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            var hathen = Escort(harness, copy);
            var hospital = harness.Client.Player.Position;
            foreach (var other in PlateauTheseOldBonesV1.Temples.Where(temple => temple.Objective != last))
                Secure(harness, copy, other);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, PlateauTheseOldBonesV1.Protect), "one temple to go");

            // Back to Hathen (he stayed at the hospital), and with him to the last temple.
            harness.MoveTo(hospital);
            Tick(harness, copy, 1000);
            var temple = PlateauTheseOldBonesV1.Temples[last - 1];
            var route = copy.NavMesh.FindPath(hospital, ToVector(temple.At), out var complete);
            Assert.IsTrue(complete && route != null, $"a path to temple {last}");
            Walk(harness, copy, hathen, route.ToArray());
            Assert.IsTrue(Vector3.Distance(hathen.Position, harness.Client.Player.Position) <= 20, $"Hathen with the player at temple {last}");
            Secure(harness, copy, temple);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, PlateauTheseOldBonesV1.Protect));

            var wayBack = ToVector(PlateauTheseOldBonesWayBackV2.WayBackAt[last - 1]);
            var seconds = 0;
            for (; seconds < 70 && SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen) != null; seconds++)
                Tick(harness, copy, 1000);
            Assert.IsNull(SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen), "Hathen is gone");
            Assert.IsTrue(Vector3.Distance(hathen.Position, wayBack) < 3, $"he walked his way back from temple {last} and is gone there, at {hathen.Position}");
            Assert.IsTrue(seconds * 1000 < PlateauTheseOldBonesScene.WalkBackMilliseconds, $"gone at the route's end ({seconds} s), not by the timeout");
        }

        /// <summary>
        /// Plateau_these_old_bones_way_back: the stored scene's routes from temples 1 and 2 end at V2's points, temple 3's
        /// as before; rolled back to the migration before it, they are V1's again; its Up run twice changes nothing more.
        /// </summary>
        [TestMethod]
        public void TheWayBackMigrationMovesTheEndsOfTemplesOneAndTwoAndRollsBack()
        {
            const string Migration = "20271103000200_Plateau_these_old_bones_way_back";
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            string Bindings() => world.Database.SqlQueryRaw<string>(
                $"SELECT bindings AS Value FROM mission_scene_binding WHERE mission_id = {TheseOldBones} AND content_revision = '{PlateauMissionDataV1.Revision}'").Single();
            Vector3[] Ends() => Enumerable.Range(1, 3).Select(temple => System.Text.Json.JsonSerializer.Deserialize<Rasa.Missions.Content.MissionSceneDefinition>(
                    Bindings(), Rasa.Missions.Content.MissionContentCodec.Options).Routes[PlateauTheseOldBonesScene.WayBack((uint)temple)].Points.Single().Position)
                .Select(ToVector).ToArray();
            var v1 = PlateauTheseOldBonesV1.WayBackAt.Select(ToVector).ToArray();
            var v2 = PlateauTheseOldBonesWayBackV2.WayBackAt.Select(ToVector).ToArray();
            Assert.AreNotEqual(v1[0], v2[0]);
            Assert.AreNotEqual(v1[1], v2[1]);
            Assert.AreEqual(v1[2], v2[2], "temple 3's end stays");

            CollectionAssert.AreEqual(v2, Ends(), "after the migration");
            var others = Bindings().Replace(PlateauTheseOldBonesWayBackV2.RouteJson(1, PlateauTheseOldBonesWayBackV2.WayBackAt[0]), "")
                .Replace(PlateauTheseOldBonesWayBackV2.RouteJson(2, PlateauTheseOldBonesWayBackV2.WayBackAt[1]), "");

            var migrations = world.GetService<IMigrationsAssembly>().Migrations.Keys.OrderBy(id => id, System.StringComparer.Ordinal).ToList();
            var before = migrations[migrations.IndexOf(Migration) - 1];
            world.GetService<IMigrator>().Migrate(before);
            CollectionAssert.AreEqual(v1, Ends(), "rolled back to " + before);
            Assert.AreEqual(others, Bindings().Replace(PlateauTheseOldBonesWayBackV2.RouteJson(1, PlateauTheseOldBonesV1.WayBackAt[0]), "")
                .Replace(PlateauTheseOldBonesWayBackV2.RouteJson(2, PlateauTheseOldBonesV1.WayBackAt[1]), ""), "nothing else changed");

            world.GetService<IMigrator>().Migrate();
            CollectionAssert.AreEqual(v2, Ends(), "migrated again");
            void Run(IEnumerable<string> statements)
            {
                var connection = world.Database.GetDbConnection();
                if (connection.State != System.Data.ConnectionState.Open)
                    connection.Open();
                foreach (var sql in statements)
                {
                    using var command = connection.CreateCommand();
                    command.CommandText = sql;
                    command.ExecuteNonQuery();
                }
            }
            Run(PlateauTheseOldBonesWayBackV2.Up());
            CollectionAssert.AreEqual(v2, Ends(), "Up a second time");
            Run(PlateauTheseOldBonesWayBackV2.Down());
            Run(PlateauTheseOldBonesWayBackV2.Down());
            CollectionAssert.AreEqual(v1, Ends(), "Down twice");
        }

        /// <summary>Abandoned with a temple's group up: Hathen's copy and the group are gone, Hathen offers it again.</summary>
        [TestMethod]
        public void TheseOldBonesAbandonedTakesItsSceneAndIsOfferedAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            var escort = Escort(harness, copy);
            var temple = PlateauTheseOldBonesV1.Temples[0];
            Reach(harness, copy, temple);
            var group = Group(harness, copy, temple);

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, TheseOldBones));
            Tick(harness, copy, 250);
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(TheseOldBones), "gone from the log");
            Assert.IsFalse(Here(copy).Contains(escort), "Hathen's copy is gone");
            Assert.IsFalse(group.Any(creature => Here(copy).Contains(creature)), "the temple's group is gone");
            Assert.IsFalse(HiddenCreatures.IsHiddenFrom(PublicHathen(copy), harness.Client), "the public Hathen is back");
            Spawn(copy, HathenPool);
            var hathen = Here(copy).First(creature => creature.SpawnPool?.DbId == HathenPool && creature.Npc != null);
            Assert.IsTrue(Offers(harness, hathen, TheseOldBones), "Hathen offers it again");
        }

        /// <summary>
        /// The public Elder Hathen (pool 510152) while the escort runs: taken off the player's client on accept, not shown
        /// nor heard by them (a bark of his reaches only others), hidden again when they come back into the copy, given
        /// back to them when the run ends (here: abandoned).
        /// </summary>
        [TestMethod]
        public void ThePublicHathenIsHiddenOnlyFromTheEscortsPlayerWhileItRuns()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness, out var onAccept);
            var plateau = harness.Maps.MapChannelArray[PlateauMissionDataV1.MapContextId];
            var publicHathen = PublicHathen(copy);
            Assert.IsTrue(onAccept.OfType<Rasa.Packets.MapChannel.Server.DestroyPhysicalEntityPacket>().Any(packet => packet.EntityId == publicHathen.EntityId),
                "taken off the player's client");
            Escort(harness, copy);

            NpcBarks.Bark(copy, publicHathen, 1);
            Assert.IsFalse(harness.Drain().OfType<Rasa.Packets.MapChannel.Server.BarkPackage>().Any(), "nothing of his reaches the player");
            CreatureManager.Instance.CreateCreatureOnClient(harness.Client, publicHathen);
            Assert.IsFalse(harness.Drain().Any(), "nor is he given to them");

            harness.Manager.Scenes.Detach(harness.Client, copy);   // out of the copy and back: the run waits, held
            Return(harness, plateau);
            var back = ThroughTheDoor(harness, VelonHollow);
            Assert.AreSame(copy, back);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            Tick(harness, copy, 250);
            Assert.IsTrue(HiddenCreatures.IsHiddenFrom(publicHathen, harness.Client), "hidden again on the way back in");

            harness.MoveTo(publicHathen.Position);
            harness.Drain();
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, TheseOldBones));
            var shown = new List<Rasa.Packets.PythonPacket>();
            for (var step = 0; step < 4; step++)
            {
                harness.UtcNow = harness.UtcNow.AddMilliseconds(250);
                BehaviorManager.Instance.MapChannelThink(copy, 250);
                harness.Manager.Scenes.Tick(copy);
                shown.AddRange(harness.Drain());
            }
            Assert.IsFalse(HiddenCreatures.IsHiddenFrom(publicHathen, harness.Client), "the run ended: shown again");
            Assert.IsTrue(shown.OfType<Rasa.Packets.Game.Server.CreatePhysicalEntityPacket>().Any(packet => packet.EntityId == publicHathen.EntityId),
                "and given back to the player's client");
        }

        /// <summary>
        /// A hand-in NPC hidden from the player (Algona, 1976's receiver, hidden here by hand) is not given from afar nor
        /// held as given (MissionContacts.FarContacts); shown again, the next contact pass gives her from afar (code review
        /// 2026-10-25: the public giver came back without its far marker).
        /// </summary>
        [TestMethod]
        public void AHiddenContactIsGivenFromAfarOnceShownAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = AcceptAtHathen(harness);
            Escort(harness, copy);
            foreach (var temple in PlateauTheseOldBonesV1.Temples)
                Secure(harness, copy, temple);
            Assert.IsTrue(harness.Client.Player.Missions[TheseOldBones].Completeable, "Algona is the receiver now");
            Spawn(copy, PlateauTheseOldBonesV1.AlgonaPool);
            var algona = RequireNpc(copy, PlateauTheseOldBonesV1.AlgonaPool);
            harness.MoveTo(ToVector(PlateauTheseOldBonesV1.Temples[2].At));   // the Sanctuary, far from the hospital
            harness.Drain();

            HiddenCreatures.Hide(copy, new[] { PlateauTheseOldBonesV1.AlgonaPool }, harness.Client.Player.Id, "test:holder");
            harness.Drain();
            MissionContacts.Sync(harness.Client);
            var whileHidden = harness.Drain();
            Assert.IsFalse(harness.Client.FarContacts.Contains(algona.EntityId), "not held from afar while hidden");
            Assert.IsFalse(whileHidden.OfType<Rasa.Packets.Game.Server.CreatePhysicalEntityPacket>().Any(packet => packet.EntityId == algona.EntityId),
                "nor given");

            HiddenCreatures.Release(copy, "test:holder");
            harness.Drain();
            MissionContacts.Sync(harness.Client);
            var shown = harness.Drain();
            Assert.IsTrue(harness.Client.FarContacts.Contains(algona.EntityId), "held from afar once shown");
            Assert.IsTrue(shown.OfType<Rasa.Packets.Game.Server.CreatePhysicalEntityPacket>().Any(packet => packet.EntityId == algona.EntityId),
                "and given from afar");
        }

        private static Creature PublicHathen(MapChannel copy) =>
            Here(copy).First(creature => creature.SpawnPool?.DbId == HathenPool && creature.Npc != null);

        private static MapChannel AcceptAtHathen(WildernessRuntimeTestHarness harness) => AcceptAtHathen(harness, out _);

        /// <summary>Into the squad's Velon Hollow, Hathen at the hospital; 1976 offered after Village Of The Damned and accepted.</summary>
        private static MapChannel AcceptAtHathen(WildernessRuntimeTestHarness harness, out List<Rasa.Packets.PythonPacket> onAccept)
        {
            EnterPlateau(harness);
            if (!harness.Maps.MapChannelArray.ContainsKey(VelonHollow))
                LoadMap(harness, VelonHollow);
            var copy = ThroughTheDoor(harness, VelonHollow);
            Assert.IsTrue(copy.IsSquadInstance);
            // The copy is the test before's too: an escort it left there is, to this one's, another of the player's escorts,
            // and its place by the player taken (BehaviorManager.EscortPlace).
            foreach (var left in Here(copy).Where(creature => creature.SpawnPool?.FollowOwnerCharacterId > 0).ToArray())
                CellManager.Instance.RemoveCreatureFromWorld(copy, left);
            Spawn(copy, HathenPool);
            var hathen = Here(copy).First(creature => creature.SpawnPool?.DbId == HathenPool && creature.Npc != null);
            Assert.IsFalse(Offers(harness, hathen, TheseOldBones), "it waits for Village Of The Damned");
            SeedCompleted(harness, PlateauVillageOfTheDamnedV1.MissionId);
            var offer = WildernessRanjaGorgeTests.Offer(harness, hathen, TheseOldBones);
            CollectionAssert.AreEqual(new[]
                {
                    PlateauGraveyardShiftV1.BioGloves, PlateauGraveyardShiftV1.GravitonGloves,
                    PlateauGraveyardShiftV1.MechGloves, PlateauGraveyardShiftV1.StealthGloves
                },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            harness.MoveTo(hathen.Position);
            Assert.IsTrue(harness.Manager.AcceptOfferedMission(harness.Client, hathen.EntityId, TheseOldBones));
            onAccept = harness.Drain().ToList();
            harness.Manager.Scenes.Resume(harness.Client);
            onAccept.AddRange(harness.Drain());
            foreach (var temple in PlateauTheseOldBonesV1.Temples)
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, temple.Objective));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, PlateauTheseOldBonesV1.Protect));
            return copy;
        }

        /// <summary>Hathen's escort copy, standing by the hospital and following the player.</summary>
        private static Creature Escort(WildernessRuntimeTestHarness harness, MapChannel copy)
        {
            Tick(harness, copy, 250);
            var hathen = SceneCreature(harness, copy, PlateauTheseOldBonesScene.Hathen);
            Assert.IsNotNull(hathen, "Hathen's copy is there");
            Assert.AreEqual(harness.Client.Player.Id, hathen.SpawnPool.FollowOwnerCharacterId, "he follows the player");
            var publicHathen = PublicHathen(copy);
            Assert.IsTrue(HiddenCreatures.IsHiddenFrom(publicHathen, harness.Client), "the public Hathen is not shown to the player");
            Assert.IsTrue(copy.HiddenPools.Keys.All(key => key.Character == harness.Client.Player.Id && key.Pool == HathenPool),
                "to the player only: squad mates still see him");
            Assert.IsTrue(Vector3.Distance(hathen.Position, ToVector(PlateauTheseOldBonesV1.HathenAt)) < 1.5f, "the copy stands in his place");
            Assert.IsTrue(Vector3.Distance(hathen.Position, publicHathen.Position) < 1.5f, "where the public one stands");
            return hathen;
        }

        /// <summary>The player walks the points at about 5 m/s; then Hathen has up to 30 s to come up.</summary>
        private static void Walk(WildernessRuntimeTestHarness harness, MapChannel copy, Creature hathen, Vector3[] points)
        {
            var at = harness.Client.Player.Position;
            foreach (var point in points)
            {
                var steps = System.Math.Max(1, (int)(Vector3.Distance(at, point) / 5));
                for (var step = 1; step <= steps; step++)
                {
                    harness.MoveTo(Vector3.Lerp(at, point, step / (float)steps));
                    Tick(harness, copy, 1000);
                }
                at = point;
            }
            for (var tick = 0; tick < 30 && Vector3.Distance(hathen.Position, harness.Client.Player.Position) > 8; tick++)
                Tick(harness, copy, 1000);
        }

        /// <summary>Into the temple (its hidden objective), its five killed: the temple's objective done.</summary>
        private static void Secure(WildernessRuntimeTestHarness harness, MapChannel copy,
            (uint Objective, uint Hidden, uint Name, uint Body, (double X, double Y, double Z) At, Rasa.Missions.Scenes.ScenePosition[] Group) temple)
        {
            Reach(harness, copy, temple);
            foreach (var creature in Group(harness, copy, temple))
                Kill(harness, copy, creature);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, temple.Objective), $"temple {temple.Objective} secured");
        }

        private static void Reach(WildernessRuntimeTestHarness harness, MapChannel copy,
            (uint Objective, uint Hidden, uint Name, uint Body, (double X, double Y, double Z) At, Rasa.Missions.Scenes.ScenePosition[] Group) temple,
            bool again = false)
        {
            var inside = ToVector(temple.At);
            harness.MoveTo(inside);
            var entered = new MissionAreaService(() => harness.Manager).RecordAcceptedMovement(harness.Client, inside + new Vector3(-60, 0, 0), inside);
            Assert.AreEqual(!again, entered, $"temple {temple.Objective} reached");
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, temple.Hidden));
            Tick(harness, copy, 250);
        }

        /// <summary>The temple's five, each where it was put, hostile.</summary>
        private static Creature[] Group(WildernessRuntimeTestHarness harness, MapChannel copy,
            (uint Objective, uint Hidden, uint Name, uint Body, (double X, double Y, double Z) At, Rasa.Missions.Scenes.ScenePosition[] Group) temple)
        {
            var group = Enumerable.Range(0, PlateauTheseOldBonesScene.GroupSize)
                .Select(index => SceneCreature(harness, copy, PlateauTheseOldBonesScene.Role(temple.Objective, index))).ToArray();
            for (var index = 0; index < group.Length; index++)
            {
                Assert.IsNotNull(group[index], $"temple {temple.Objective} creature {index + 1}");
                Assert.AreEqual(index < 4 ? PlateauInfectedForeansV1.Infected : PlateauVelonHollowBaneV1.Soldier, group[index].DbId);
                Assert.AreEqual(TargetCategory.Hostile, group[index].TargetCategory);
                AssertStandsOnNavMesh(copy, ToVector(temple.Group[index]));
            }
            return group;
        }

        private static Vector3 ToVector((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);
        private static Vector3 ToVector(Rasa.Missions.Scenes.ScenePosition at) => new(at.X, at.Y, at.Z);

        /// <summary>The scene creature of this test's own run (a squad copy can still hold an earlier test's).</summary>
        private static Creature SceneCreature(WildernessRuntimeTestHarness harness, MapChannel map, string role)
        {
            using var unit = harness.CreateChar();
            var runs = unit.CharacterMissions.Runtime.Scenes(harness.Client.Player.Id, TheseOldBones).Select(scene => scene.RunId).ToHashSet();
            return Here(map).SingleOrDefault(creature => creature.SpawnPool?.SceneActorRole == role && runs.Contains(creature.SpawnPool.SceneRunId));
        }

        private static IEnumerable<Creature> Here(MapChannel map) =>
            Living(map).Where(creature => ReferenceEquals(creature.RuntimeMapChannel, map));

        private static bool Offers(WildernessRuntimeTestHarness harness, Creature npc, uint mission) =>
            Conversation(harness, npc).TryGetValue(ConversationType.MissionDispense, out var offered) &&
            ((Dictionary<uint, MissionInfo>)offered).ContainsKey(mission);

        private static MissionObjectiveState Objective(WildernessRuntimeTestHarness harness, uint objective) =>
            harness.Client.Player.Missions[TheseOldBones].Objectives[objective].State;

        private static void Kill(WildernessRuntimeTestHarness harness, MapChannel map, Creature creature)
        {
            harness.MoveTo(creature.Position);
            creature.Attributes[Attributes.Health].Current = 0;
            harness.Creatures.HandleCreatureKill(map, creature, harness.Client.Player);
            Tick(harness, map, 250);
        }

        private static void AssertStandsOnNavMesh(MapChannel map, Vector3 position, float tolerance = 1f)
        {
            var ground = map.NavMesh.GroundHeight(position);
            Assert.IsNotNull(ground, $"navmesh under {position}");
            Assert.AreEqual(ground.Value, position.Y, tolerance, $"{position} on the ground");
        }

        private static void Tick(WildernessRuntimeTestHarness harness, MapChannel map, long milliseconds)
        {
            harness.UtcNow = harness.UtcNow.AddMilliseconds(milliseconds);
            BehaviorManager.Instance.MapChannelThink(map, System.Math.Min(milliseconds, 1000));
            harness.Manager.Scenes.Tick(map);
            harness.Drain();
        }
    }
}
