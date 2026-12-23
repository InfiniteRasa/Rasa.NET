using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesPaludosTests;
    using N = ThunderheadRivasaNpcsV1;
    using Hammer = ThunderheadOperationSledgehammerV1;
    using Door = ThunderheadSlamTheDoorClosedV1;
    using Ants = ThunderheadAnthillExterminatorV1;
    using Nowhere = ThunderheadDestinationNowhereV1;
    using P = MarshesPreoDasTests;
    using F = MarshesClientFloorTests;
    using QT = ThunderheadQuassoTests;

    /// <summary>
    /// Thunderhead set 8 played through on the harness, in the squad's copy of Rivasa Atta Colony (2112): the four Black Cat
    /// officers' missions, each taken and turned in at its officer in the arrival room: Operation Sledgehammer (the Queen's
    /// Chamber, the Imperial Guard and General Zothgar), Slam the Door Closed (the door generators, then the technicians),
    /// Anthill Exterminator (the bodies' guards, the flares, the ten strategic locations in order), Destination Nowhere (the
    /// six teleporters' generators). The places and walks on the client's floor. The client's ids are pinned in
    /// ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadRivasaTests
    {
        private const float HalfWidth = 0.5f;
        private static readonly float[] StartShifts = { 0, 0.37f, 0.71f };

        private static Vector3 At((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);
        private static Vector3 At(Rasa.Missions.Scenes.ScenePosition at) => new(at.X, at.Y, at.Z);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Operation Sledgehammer: Pfund's, in the arrival room; 1 open, 2 and 3 waiting, 4 and 5 hidden. Into the Queen's Chamber:
        /// 1 done, 2 and 3 open. Zothgar (hostile, the client's name 9949) killed first: 3 done, 2 still open (any order); the Guard
        /// (9952) killed: 2 done, the hidden 4 and 5 follow; Pfund pays 190,000 XP and 10,750 credits once.
        /// </summary>
        [TestMethod]
        public void OperationSledgehammerClearsTheQueensChamber()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            var pfund = P.Giver(copy, N.Pfund);
            Assert.AreEqual(N.PfundName, pfund.NameId, "Pfund, the client's name");
            Accept(harness, pfund, Hammer.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Hammer.MissionId, Hammer.FindTheChamber), Objective(harness, Hammer.MissionId, Hammer.KillTheGuard),
                    Objective(harness, Hammer.MissionId, Hammer.KillTheGeneral)), "1 open");
            var visible = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Hammer.MissionId].ObjectivesList.Select(objective => objective.ObjectiveId).ToArray();
            Assert.IsFalse(visible.Contains(Hammer.Cleared) || visible.Contains(Hammer.Rewarded), "4, 5 hidden");

            // The area entry on the play sheet's declared leg into the chamber (QUEST-RULES: real legs in steps of 1 m or less).
            var entered = WalkTheLeg(harness, copy, ChamberLeg,
                () => Objective(harness, Hammer.MissionId, Hammer.FindTheChamber) == MissionObjectiveState.Completed);
            Assert.IsNotNull(entered, "the declared leg enters the chamber's area");
            Assert.IsLessThanOrEqualTo((float)Hammer.ChamberRadius + 1f,
                Vector2.Distance(new(entered.Value.X, entered.Value.Z), new((float)Hammer.ChamberAt.X, (float)Hammer.ChamberAt.Z)), "entered at the area's edge, not before");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Hammer.MissionId, Hammer.FindTheChamber), Objective(harness, Hammer.MissionId, Hammer.KillTheGuard),
                    Objective(harness, Hammer.MissionId, Hammer.KillTheGeneral)), "in the chamber: 1 done, 2 and 3 open");

            QT.SpawnNear(harness, copy, N.ZothgarPool, N.ZothgarAt);
            var zothgar = P.Here(copy).First(creature => creature.DbId == N.Zothgar);
            Assert.AreEqual((TargetCategory.Hostile, N.ZothgarName, N.ZothgarLevel), (zothgar.TargetCategory, zothgar.NameId, (uint)zothgar.Level), "Zothgar hostile, the client's name");
            Kill(harness, copy, N.Zothgar);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Completed),
                (Objective(harness, Hammer.MissionId, Hammer.KillTheGuard), Objective(harness, Hammer.MissionId, Hammer.KillTheGeneral)), "Zothgar first: 3 done, 2 open");
            Assert.IsFalse(harness.Client.Player.Missions[Hammer.MissionId].Completeable, "not yet");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Hammer.MissionId, Hammer.Cleared), Objective(harness, Hammer.MissionId, Hammer.Rewarded)), "hidden 4 and 5 wait for the Guard too");

            QT.SpawnNear(harness, copy, N.GuardPool, N.GuardAt);
            var guard = P.Here(copy).First(creature => creature.DbId == N.Guard);
            Assert.AreEqual((TargetCategory.Hostile, N.GuardName), (guard.TargetCategory, guard.NameId), "the Guard hostile, the client's name");
            Kill(harness, copy, N.Guard);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, true), (Objective(harness, Hammer.MissionId, Hammer.KillTheGuard), harness.Client.Player.Missions[Hammer.MissionId].Completeable), "both: to be turned in");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Hammer.MissionId, Hammer.Cleared), "both: hidden 4 done");

            pfund = P.Giver(copy, N.Pfund);
            FailedTurnInPaysNothing(harness, pfund, Hammer.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, pfund, Hammer.MissionId, 0, Hammer.Experience, Hammer.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Hammer.EndothermicPolarityGun), "the first item chosen");
        }

        /// <summary>
        /// Slam the Door Closed: Kundla's; 1 open with its counter, 2 waiting. The member's own two generators stand intact under
        /// name 245, not usable; each Detonation Device's use blows its generator: 1/2, then 2/2: 1 done, 2 opens and three Thrax
        /// Technicians (hostile) come; two killed: 2 still open; the third: 2 done; Kundla pays once.
        /// </summary>
        [TestMethod]
        public void SlamTheDoorClosedBlowsTheGeneratorsAndKillsTheTechnicians()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            var kundla = P.Giver(copy, N.Kundla);
            Accept(harness, kundla, Door.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Door.MissionId, Door.DestroyTheGenerators), Objective(harness, Door.MissionId, Door.KillTheTechnicians)), "1 open");
            Assert.IsNull(P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(0)), "no technician yet");
            for (var index = 0; index < Door.GeneratorsAt.Length; index++)
            {
                var generator = P.SceneObject(harness, copy, Door.MissionId, Door.GeneratorRole(index));
                Assert.AreEqual((Door.GeneratorClass, (UseObjectState)Door.IntactState, false, Door.GeneratorName),
                    ((uint)generator.EntityClassId, generator.StateId, generator.IsEnabled, generator.NameOverrideId), $"generator {index + 1}: intact, named 245");
                P.Use(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(index)), Door.UseArgument);
                P.Tick(harness, copy, 250);
                generator = P.SceneObject(harness, copy, Door.MissionId, Door.GeneratorRole(index));
                Assert.AreEqual((UseObjectState)Door.DestroyedState, generator.StateId, $"generator {index + 1} blown");
                if (index == 0)
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Door.MissionId, Door.DestroyTheGenerators), "1/2");
            }
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Door.MissionId, Door.DestroyTheGenerators), Objective(harness, Door.MissionId, Door.KillTheTechnicians)), "2/2: 1 done, 2 open");
            for (var index = 0; index < Door.TechniciansAt.Length; index++)
            {
                var technician = P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(index));
                Assert.IsNotNull(technician, $"technician {index + 1} came");
                Assert.AreEqual((Door.Technician, TargetCategory.Hostile), (technician.DbId, technician.TargetCategory), $"technician {index + 1}: a hostile Thrax Technician");
                P.Kill(harness, copy, technician);
                Assert.AreEqual(index + 1 < Door.TechniciansAt.Length ? MissionObjectiveState.Incomplete : MissionObjectiveState.Completed,
                    Objective(harness, Door.MissionId, Door.KillTheTechnicians), $"{index + 1} killed");
            }
            Assert.IsTrue(harness.Client.Player.Missions[Door.MissionId].Completeable);
            kundla = P.Giver(copy, N.Kundla);
            FailedTurnInPaysNothing(harness, kundla, Door.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, kundla, Door.MissionId, 0, Door.Experience, Door.Credits);
        }

        /// <summary>
        /// Play follow-up (to-fix row 31, real client 2026-11-28): set 8 stood 1425's technicians south of the chunnel's closed
        /// south bulkhead door (client entity 134419591464525, its collision plane at z 104.5), on a 13.6 m2 navmesh island: they
        /// stayed there, did not attack, and every shot was "wholly behind cover" (Cover.MinModifier) even from 3 m. Since, the
        /// three come at their places in the chunnel (ThunderheadPlayFollowUpV1.TechniciansNow; within 3 m: they set out at once),
        /// the places 2 m or more apart, each on the
        /// player's navmesh region with a whole path to device 1 and to the player's stand there; from every navmesh spot 2 and
        /// 4 m north, south, east and west of each (at least six of the eight) a player's shot gets more than Cover.MinModifier
        /// through and the technician sees the player (BehaviorManager.Sees, its attack's sight test). Set 8's places, the same
        /// technicians moved there: no region, no path, and from the play's stand 3 m north of them a shot gets the floor only.
        /// </summary>
        [TestMethod]
        public void SlamTheDoorClosedsTechniciansStandInTheChunnelInSightAndReach()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            // The harness loads no cover; the server reads the map's navmesh/<map>.cover (NavMeshManager.LoadFiles).
            copy.Cover ??= Rasa.Navigation.CoverMesh.Read(Rasa.Navigation.CoverMesh.PathFor(System.IO.Path.Combine(F.RepositoryRoot(), "navmesh"), "adv_arieki_ligo_thunderhead_rivasaattacolony"));
            Accept(harness, P.Giver(copy, N.Kundla), Door.MissionId);
            for (var index = 0; index < Door.DevicesAt.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(index)), Door.UseArgument);
                P.Tick(harness, copy, 250);
            }
            var technicians = Enumerable.Range(0, Door.TechniciansAt.Length).Select(index => P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(index))).ToList();
            Assert.IsTrue(technicians.All(technician => technician != null), "the three came");
            var device = At(Door.DevicesAt[0]);
            var stand = new Vector3(-188f, 105.75f, 113.5f);   // the play sheet's stand at device 1, from the north (3.5 m)
            var player = harness.Client.Player;
            var failures = new List<string>();
            for (var index = 0; index < technicians.Count; index++)
            {
                var technician = technicians[index];
                var label = $"technician {index + 1}";
                var place = At(ThunderheadPlayFollowUpV1.TechnicianAt(index));
                // Each came at its place and is already on its way to the member (the attack): within 3 m of it.
                if (Vector2.Distance(new(technician.Position.X, technician.Position.Z), new(place.X, place.Z)) > 3f)
                    failures.Add($"{label}: came at {technician.Position}");
                for (var other = index + 1; other < technicians.Count; other++)
                    if (Vector3.Distance(place, At(ThunderheadPlayFollowUpV1.TechnicianAt(other))) < 2f)
                        failures.Add($"{label} and {other + 1} stacked");
                technician.Position = place;
                if (copy.NavMesh.Connected(technician.Position, device) != true)
                    failures.Add($"{label}: not on the player's region");
                foreach (var (to, what) in new[] { (device, "device 1"), (stand, "the stand at device 1") })
                {
                    copy.NavMesh.FindPath(technician.Position, to, out var complete);
                    if (!complete)
                        failures.Add($"{label}: no whole path to {what}");
                }
                var spots = 0;
                foreach (var radius in new[] { 2f, 4f })
                    foreach (var (side, step) in new[] { ("north", Vector3.UnitZ), ("south", -Vector3.UnitZ), ("east", Vector3.UnitX), ("west", -Vector3.UnitX) })
                    {
                        var at = technician.Position + step * radius;
                        if (copy.NavMesh.GroundHeight(at + new Vector3(0, 2, 0)) is not { } y || System.Math.Abs(y - at.Y) > 1.5f || copy.NavMesh.Connected(at with { Y = y }, device) != true)
                            continue;
                        spots++;
                        player.Position = at with { Y = y };
                        var modifier = Cover.Modifier(copy, player, technician);
                        if (modifier <= Cover.MinModifier)
                            failures.Add(System.FormattableString.Invariant($"{label}: shot from {radius} m {side} gets {modifier:0.00}"));
                        if (!BehaviorManager.Sees(copy.Cover, technician, player))
                            failures.Add($"{label}: does not see the player {radius} m {side}");
                    }
                if (spots < 6)
                    failures.Add($"{label}: {spots} spots round it on the player's region");
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));

            // Set 8's places (behind the south door): the same technicians there.
            var play = new Vector3(-187.97f, 105.8f, 106.97f);   // the real client's stand, 3 m from technician 2534 (2026-11-28 04:07)
            for (var index = 0; index < technicians.Count; index++)
            {
                var technician = technicians[index];
                technician.Position = At(Door.TechniciansAt[index]);
                Assert.AreNotEqual(true, copy.NavMesh.Connected(technician.Position, device), $"set 8's technician {index + 1}: off the player's region");
                copy.NavMesh.FindPath(technician.Position, device, out var complete);
                Assert.IsFalse(complete, $"set 8's technician {index + 1}: no path");
                player.Position = play;
                Assert.AreEqual(Cover.MinModifier, Cover.Modifier(copy, player, technician), 1e-9, $"set 8's technician {index + 1}: wholly behind cover");
                Assert.IsFalse(BehaviorManager.Sees(copy.Cover, technician, player), $"set 8's technician {index + 1}: does not see the player");
            }
        }

        /// <summary>
        /// Anthill Exterminator: Westhead's; 2 open (counter Guards Killed), 1 and 3-13 waiting. The bodies lie closed and not
        /// usable, the ten spots not usable, three Atta Soldiers (hostile) guard them; the three killed: 2 done, 1 opens, the
        /// bodies usable. Both searched: 1 done, ten flares, 3 and #1 open, #1's spot only usable. In order, each spot's use takes
        /// a flare, shows it placed, opens the next; #10: Westhead pays once, and no flare is left.
        /// </summary>
        [TestMethod]
        public void AnthillExterminatorPlacesTheFlaresInOrder()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            var westhead = P.Giver(copy, N.Westhead);
            Accept(harness, westhead, Ants.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Ants.MissionId, Ants.FindTheCorpses), Objective(harness, Ants.MissionId, Ants.GetTheFlares), Objective(harness, Ants.MissionId, Ants.PlaceTheFlares)), "2 open");
            for (var number = 1; number <= Ants.Locations; number++)
                Assert.IsFalse(P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(number)).IsEnabled, $"spot {number} not usable yet");
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
                Assert.AreEqual(((UseObjectState)Ants.ClosedState, false), (P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index)).StateId,
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index)).IsEnabled), $"body {index + 1}: closed, not usable yet");

            for (var index = 0; index < Ants.GuardsAt.Length; index++)
            {
                var guard = P.SceneCreature(harness, copy, Ants.MissionId, Ants.GuardRole(index));
                Assert.IsNotNull(guard, $"guard {index + 1} stands");
                Assert.AreEqual((Ants.Guard, TargetCategory.Hostile), (guard.DbId, guard.TargetCategory), $"guard {index + 1}: a hostile Atta Soldier");
                P.Kill(harness, copy, guard);
            }
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Ants.MissionId, Ants.FindTheCorpses), Objective(harness, Ants.MissionId, Ants.GetTheFlares)), "the guards: 2 done, 1 open");
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
            {
                var body = P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index));
                Assert.IsTrue(body.IsEnabled, $"body {index + 1} usable");
                P.Use(harness, copy, body, Ants.BodyUseArgument);
                P.Tick(harness, copy, 250);
                body = P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index));
                Assert.AreEqual(((UseObjectState)Ants.OpenedState, false), (body.StateId, body.IsEnabled), $"body {index + 1} searched");
                if (index == 0)
                    Assert.AreEqual((MissionObjectiveState.Incomplete, 0U), (Objective(harness, Ants.MissionId, Ants.GetTheFlares), WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate)), "one body: 1 open");
            }
            Assert.AreEqual((MissionObjectiveState.Completed, Ants.Flares, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Ants.MissionId, Ants.GetTheFlares), WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate),
                    Objective(harness, Ants.MissionId, Ants.PlaceTheFlares), Objective(harness, Ants.MissionId, Ants.Location(1))), "both: ten flares, 3 and #1 open");

            for (var number = 1; number <= Ants.Locations; number++)
            {
                var spot = P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(number));
                Assert.AreEqual((Ants.SpotClass, (UseObjectState)Ants.SpotReadyState, true, Ants.FlareTemplate),
                    ((uint)spot.EntityClassId, spot.StateId, spot.IsEnabled, spot.Lock?.KeyItemTemplateId ?? 0), $"#{number}: ready, usable, locked to the flares");
                if (number < Ants.Locations)
                    Assert.AreEqual((false, MissionObjectiveState.Inactive), (P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(number + 1)).IsEnabled,
                        Objective(harness, Ants.MissionId, Ants.Location(number + 1))), $"#{number + 1} not before #{number}");
                P.Use(harness, copy, spot, Ants.SpotUseArgument);
                P.Tick(harness, copy, 250);
                spot = P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(number));
                Assert.AreEqual(((UseObjectState)Ants.SpotPlacedState, false, MissionObjectiveState.Completed, Ants.Flares - (uint)number),
                    (spot.StateId, spot.IsEnabled, Objective(harness, Ants.MissionId, Ants.Location(number)), WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate)),
                    $"#{number} placed, a flare taken");
            }
            Assert.AreEqual((MissionObjectiveState.Completed, true), (Objective(harness, Ants.MissionId, Ants.PlaceTheFlares), harness.Client.Player.Missions[Ants.MissionId].Completeable), "ten: 3 done");
            westhead = P.Giver(copy, N.Westhead);
            FailedTurnInPaysNothing(harness, westhead, Ants.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, westhead, Ants.MissionId, 0, Ants.Experience, Ants.Credits);
        }

        /// <summary>
        /// The flare spots' lock is the flares' (KeyItemTemplateId): #1 usable with the flares; the flares out of the bag (their
        /// slot emptied by hand), its use is refused (no recovery, still ready, #1 open); back, the same use places it.
        /// </summary>
        [TestMethod]
        public void TheFirstSpotRefusesAUseWithoutTheFlares()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            Accept(harness, P.Giver(copy, N.Westhead), Ants.MissionId);
            for (var index = 0; index < Ants.GuardsAt.Length; index++)
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Ants.MissionId, Ants.GuardRole(index)));
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index)), Ants.BodyUseArgument);
                P.Tick(harness, copy, 250);
            }
            var spot = P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1));
            Assert.IsTrue(spot.IsEnabled && spot.Lock.IsLockedIn(spot.StateId), "#1 usable, locked in its ready state");
            var bag = harness.Client.Player.Inventory.PersonalInventory;
            var slot = bag.FindIndex(id => id != 0 && EntityManager.Instance.GetItem(id)?.ItemTemplate?.ItemTemplateId == Ants.FlareTemplate);
            Assert.IsGreaterThanOrEqualTo(0, slot, "the flares in the bag");
            var flares = bag[slot];
            bag[slot] = 0;
            harness.MoveTo(spot.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, copy, spot, Ants.SpotUseArgument, recovers: false);
            P.Tick(harness, copy, 250);
            spot = P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1));
            Assert.AreEqual(((UseObjectState)Ants.SpotReadyState, true, MissionObjectiveState.Incomplete), (spot.StateId, spot.IsEnabled, Objective(harness, Ants.MissionId, Ants.Location(1))), "refused without the flares");
            bag[slot] = flares;
            P.Use(harness, copy, spot, Ants.SpotUseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, Ants.Flares - 1), (Objective(harness, Ants.MissionId, Ants.Location(1)), WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate)), "with the flares: placed");
        }

        /// <summary>
        /// Anthill Exterminator's flares and the bags: with the mission item bag full the second body's search is refused as a
        /// whole (no flares, the body still closed and usable, 1 open, #1's spot not usable); a slot freed, the same search gives
        /// the ten flares. A reload after #1: the nine flares held, #2's spot usable, #3's not. An abandon takes the flares; taken
        /// again, the bodies are closed and not usable and no spot is usable.
        /// </summary>
        [TestMethod]
        public void AnthillExterminatorsFlaresWithAFullBagAReloadAndAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            Accept(harness, P.Giver(copy, N.Westhead), Ants.MissionId);
            for (var index = 0; index < Ants.GuardsAt.Length; index++)
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Ants.MissionId, Ants.GuardRole(index)));
            P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(0)), Ants.BodyUseArgument);
            P.Tick(harness, copy, 250);

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(1)), Ants.BodyUseArgument);
            P.Tick(harness, copy, 250);
            var body = P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(1));
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete, (UseObjectState)Ants.ClosedState, true, false),
                (WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.GetTheFlares), body.StateId, body.IsEnabled,
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1)).IsEnabled), "a full bag: no flares, the body still closed and usable, 1 open");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Drain();
            P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(1)), Ants.BodyUseArgument);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((Ants.Flares, MissionObjectiveState.Completed, true),
                (WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.GetTheFlares),
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1)).IsEnabled), "a slot freed: the ten flares, 1 done, #1 usable");

            P.Use(harness, copy, P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(1)), Ants.SpotUseArgument);
            P.Tick(harness, copy, 250);
            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((Ants.Flares - 1, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, true, false),
                (WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), Objective(harness, Ants.MissionId, Ants.Location(1)), Objective(harness, Ants.MissionId, Ants.Location(2)),
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(2)).IsEnabled, P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(3)).IsEnabled),
                "after a reload: nine flares, #1 done, #2 open and usable, #3 not");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Ants.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Ants.FlareTemplate), "the flares go with the abandon");
            Accept(harness, P.Giver(copy, N.Westhead), Ants.MissionId);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Ants.MissionId, Ants.FindTheCorpses), Objective(harness, Ants.MissionId, Ants.GetTheFlares), Objective(harness, Ants.MissionId, Ants.BodiesTally)),
                "taken again: 2 open, 1 and the tally waiting");
            for (var index = 0; index < Ants.GuardsAt.Length; index++)
            {
                var guard = P.SceneCreature(harness, copy, Ants.MissionId, Ants.GuardRole(index));
                Assert.IsNotNull(guard, $"taken again: guard {index + 1} stands again");
                Assert.AreEqual((Ants.Guard, TargetCategory.Hostile), (guard.DbId, guard.TargetCategory), $"taken again: guard {index + 1} a hostile Atta Soldier");
            }
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
                Assert.AreEqual(((UseObjectState)Ants.ClosedState, false), (P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index)).StateId,
                    P.SceneObject(harness, copy, Ants.MissionId, Ants.BodyRole(index)).IsEnabled), $"taken again: body {index + 1} closed, not usable");
            for (var number = 1; number <= Ants.Locations; number++)
                Assert.IsFalse(P.SceneObject(harness, copy, Ants.MissionId, Ants.SpotRole(number)).IsEnabled, $"taken again: spot {number} not usable");
        }

        private const uint MissionItemFiller = 11519;      // as ThunderheadQuassoTests (inventory category 4, the flares' too)

        /// <summary>
        /// Operation Sledgehammer halfway: in the chamber (on the declared leg) and Zothgar killed; a reload keeps 1 and 3 done,
        /// 2 open and the hidden 4/5 waiting. An abandon and a retake: 1 open again, 2 and 3 waiting, nothing counted; the
        /// chamber walked again: 1 done; both bosses: to be turned in.
        /// </summary>
        [TestMethod]
        public void OperationSledgehammerKeepsItsStepsAtAReloadAndStartsAgainAfterAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            Accept(harness, P.Giver(copy, N.Pfund), Hammer.MissionId);
            WalkTheLeg(harness, copy, ChamberLeg);
            QT.SpawnNear(harness, copy, N.ZothgarPool, N.ZothgarAt);
            Kill(harness, copy, N.Zothgar);
            P.Tick(harness, copy, 250);

            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Hammer.MissionId, Hammer.FindTheChamber), Objective(harness, Hammer.MissionId, Hammer.KillTheGuard), Objective(harness, Hammer.MissionId, Hammer.KillTheGeneral),
                    Objective(harness, Hammer.MissionId, Hammer.Cleared), Objective(harness, Hammer.MissionId, Hammer.Rewarded)), "after a reload: 1 and 3 done, 2 open, 4/5 waiting");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Hammer.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Accept(harness, P.Giver(copy, N.Pfund), Hammer.MissionId);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive, MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Hammer.MissionId, Hammer.FindTheChamber), Objective(harness, Hammer.MissionId, Hammer.KillTheGuard), Objective(harness, Hammer.MissionId, Hammer.KillTheGeneral),
                    Objective(harness, Hammer.MissionId, Hammer.Cleared), Objective(harness, Hammer.MissionId, Hammer.Rewarded)), "taken again: 1 open, 2 and 3 waiting");
            WalkTheLeg(harness, copy, ChamberLeg);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Hammer.MissionId, Hammer.FindTheChamber), "the chamber again: 1 done");
            QT.SpawnNear(harness, copy, N.GuardPool, N.GuardAt);
            Kill(harness, copy, N.Guard);
            var dead = copy.SpawnPools.Single(candidate => candidate.DbId == N.ZothgarPool && candidate.SceneRunId == null);
            QT.OwnPass(copy, dead, 310_000);
            QT.OwnPass(copy, dead, 0);
            Kill(harness, copy, N.Zothgar);
            P.Tick(harness, copy, 250);
            Assert.IsTrue(harness.Client.Player.Missions[Hammer.MissionId].Completeable, "both bosses after the retake: to be turned in");
        }

        /// <summary>
        /// Slam the Door Closed halfway, and no shoot-down: generator 1 blown by its device (1 open); a reload keeps it blown,
        /// its device planted and closed, generator 2 intact and its device usable. A hit on generator 2 (twice its hit points)
        /// does nothing: it is not interactable, so no weapon reaches it (as Ashen's 1500 generators, the same class 20594); its
        /// device blows it: 1 done, the technicians come; one killed, a reload: 2 open, the two others still standing. An
        /// abandon and a retake: both generators intact, both devices ready and usable, no technician, 1 open, 2 and the tally
        /// waiting; both devices, the three technicians: to be turned in.
        /// </summary>
        [TestMethod]
        public void SlamTheDoorClosedKeepsItsStepsAtAReloadAndStartsAgainAfterAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            Accept(harness, P.Giver(copy, N.Kundla), Door.MissionId);
            P.Use(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(0)), Door.UseArgument);
            P.Tick(harness, copy, 250);

            P.ReloadAndRecover(harness, copy);
            AssertGenerator(harness, copy, 0, blown: true);
            AssertGenerator(harness, copy, 1, blown: false);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Door.MissionId, Door.DestroyTheGenerators), "after a reload: 1 still open");

            Shoot(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.GeneratorRole(1)), (int)Door.GeneratorHitPoints * 2);
            P.Tick(harness, copy, 250);
            AssertGenerator(harness, copy, 1, blown: false);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Door.MissionId, Door.DestroyTheGenerators), "a hit does nothing: 1 open");
            P.Use(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(1)), Door.UseArgument);
            P.Tick(harness, copy, 250);
            AssertGenerator(harness, copy, 1, blown: true);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (Objective(harness, Door.MissionId, Door.DestroyTheGenerators), Objective(harness, Door.MissionId, Door.KillTheTechnicians)), "its device: 1 done, 2 open");
            P.Kill(harness, copy, P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(0)));

            P.ReloadAndRecover(harness, copy);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Door.MissionId, Door.KillTheTechnicians), Objective(harness, Door.MissionId, Door.Tally)), "after a reload: 2 and the tally open");
            Assert.AreEqual((false, true, true), (P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(0)) != null,
                P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(1)) != null, P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(2)) != null),
                "after a reload: the killed technician stays dead, the two others stand");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Door.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Accept(harness, P.Giver(copy, N.Kundla), Door.MissionId);
            P.Tick(harness, copy, 250);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Door.MissionId, Door.DestroyTheGenerators), Objective(harness, Door.MissionId, Door.KillTheTechnicians), Objective(harness, Door.MissionId, Door.Tally)),
                "taken again: 1 open, 2 and the tally waiting");
            for (var index = 0; index < Door.GeneratorsAt.Length; index++)
            {
                AssertGenerator(harness, copy, index, blown: false);
                Assert.IsNull(P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(index)), $"taken again: no technician {index + 1}");
            }
            for (var index = 0; index < Door.GeneratorsAt.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(index)), Door.UseArgument);
                P.Tick(harness, copy, 250);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Door.MissionId, Door.DestroyTheGenerators), "both devices again: 1 done");
            for (var index = 0; index < Door.TechniciansAt.Length; index++)
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Door.MissionId, Door.TechnicianRole(index)));
            Assert.IsTrue(harness.Client.Player.Missions[Door.MissionId].Completeable, "after the retake: to be turned in");
        }

        /// <summary>1425's generator <paramref name="index"/>: blown with its device planted and closed, or intact with its device ready and usable.</summary>
        private static void AssertGenerator(WildernessRuntimeTestHarness harness, MapChannel copy, int index, bool blown)
        {
            var generator = P.SceneObject(harness, copy, Door.MissionId, Door.GeneratorRole(index));
            var device = P.SceneObject(harness, copy, Door.MissionId, Door.DeviceRole(index));
            Assert.AreEqual(blown
                    ? ((UseObjectState)Door.DestroyedState, (UseObjectState)Door.DevicePlantedState, false)
                    : ((UseObjectState)Door.IntactState, (UseObjectState)Door.DeviceReadyState, true),
                (generator.StateId, device.StateId, device.IsEnabled), $"generator {index + 1} {(blown ? "blown" : "intact")}");
        }

        /// <summary>
        /// Destination Nowhere halfway, and no shoot-down: Alpha blown by its device; a hit on Bravo's generator (twice its hit
        /// points) does nothing (not interactable, as Slam the Door Closed's); Bravo's device blows it: both done, 1 at 2/6; a
        /// reload keeps both done and their generators blown, Charlie-Foxtrot intact. An abandon and a retake: all six open,
        /// every generator intact and every device ready and usable; all six devices: to be turned in.
        /// </summary>
        [TestMethod]
        public void DestinationNowhereKeepsItsStepsAtAReloadAndStartsAgainAfterAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            Accept(harness, P.Giver(copy, N.Sharman), Nowhere.MissionId);
            P.Use(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(0)), Door.UseArgument);
            P.Tick(harness, copy, 250);
            Shoot(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.GeneratorRole(1)), (int)Door.GeneratorHitPoints * 2);
            P.Tick(harness, copy, 250);
            Assert.AreEqual(((UseObjectState)Door.IntactState, true, MissionObjectiveState.Incomplete), (P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.GeneratorRole(1)).StateId,
                P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(1)).IsEnabled, Objective(harness, Nowhere.MissionId, Nowhere.Sites[1].Objective)),
                "a hit on Bravo's generator does nothing: intact, its device usable, Bravo open");
            P.Use(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(1)), Door.UseArgument);
            P.Tick(harness, copy, 250);

            P.ReloadAndRecover(harness, copy);
            for (var index = 0; index < Nowhere.Sites.Length; index++)
                Assert.AreEqual(index < 2
                        ? (MissionObjectiveState.Completed, (UseObjectState)Door.DestroyedState, false)
                        : (MissionObjectiveState.Incomplete, (UseObjectState)Door.IntactState, true),
                    (Objective(harness, Nowhere.MissionId, Nowhere.Sites[index].Objective), P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.GeneratorRole(index)).StateId,
                        P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)).IsEnabled), $"after a reload: {Nowhere.Sites[index].Letter}");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Nowhere.MissionId, Nowhere.ShutDown), "after a reload: 1 open");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Nowhere.MissionId));
            harness.Drain();
            P.Tick(harness, copy, 250);
            Accept(harness, P.Giver(copy, N.Sharman), Nowhere.MissionId);
            P.Tick(harness, copy, 250);
            for (var index = 0; index < Nowhere.Sites.Length; index++)
                Assert.AreEqual((MissionObjectiveState.Incomplete, (UseObjectState)Door.IntactState, (UseObjectState)Door.DeviceReadyState, true),
                    (Objective(harness, Nowhere.MissionId, Nowhere.Sites[index].Objective), P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.GeneratorRole(index)).StateId,
                        P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)).StateId, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)).IsEnabled),
                    $"taken again: {Nowhere.Sites[index].Letter} open, intact, its device ready");
            for (var index = 0; index < Nowhere.Sites.Length; index++)
            {
                P.Use(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)), Door.UseArgument);
                P.Tick(harness, copy, 250);
            }
            Assert.IsTrue(harness.Client.Player.Missions[Nowhere.MissionId].Completeable, "all six after the retake: to be turned in");
        }

        /// <summary>A weapon hit on the object (AshenAvernusOutpostTests.Shoot): a missile launched at it and flown.</summary>
        private static void Shoot(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject obj, int damage)
        {
            P.Steady(harness);
            harness.MoveTo(obj.Position + new Vector3(0, 0, 3));
            var action = new ActionData(harness.Client.Player, ActionId.WeaponAttack, 133, 0) { TargetId = obj.EntityId };
            MissileManager.Instance.MissileLaunch(map, action, damage);
            MissileManager.Instance.DoWork(map, 1000);
            harness.Manager.Scenes.Tick(map);
            harness.Drain();
        }

        /// <summary>
        /// Destination Nowhere: Sharman's; 1 (Teleporters Disabled) and 2-7 open. Each site's device blows its generator and
        /// completes its own teleporter objective only; the sixth completes 1: Sharman pays once.
        /// </summary>
        [TestMethod]
        public void DestinationNowhereShutsDownTheSixTeleporters()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            var sharman = P.Giver(copy, N.Sharman);
            Accept(harness, sharman, Nowhere.MissionId);
            Assert.IsTrue(Nowhere.Sites.All(site => Objective(harness, Nowhere.MissionId, site.Objective) == MissionObjectiveState.Incomplete), "2-7 open");
            for (var index = 0; index < Nowhere.Sites.Length; index++)
            {
                var generator = P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.GeneratorRole(index));
                Assert.AreEqual(((UseObjectState)Door.IntactState, Door.GeneratorName), (generator.StateId, generator.NameOverrideId), $"{Nowhere.Sites[index].Letter}: intact");
                P.Use(harness, copy, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.DeviceRole(index)), Door.UseArgument);
                P.Tick(harness, copy, 250);
                Assert.AreEqual((UseObjectState)Door.DestroyedState, P.SceneObject(harness, copy, Nowhere.MissionId, Nowhere.GeneratorRole(index)).StateId, $"{Nowhere.Sites[index].Letter} blown");
                for (var other = 0; other < Nowhere.Sites.Length; other++)
                    Assert.AreEqual(other <= index ? MissionObjectiveState.Completed : MissionObjectiveState.Incomplete,
                        Objective(harness, Nowhere.MissionId, Nowhere.Sites[other].Objective), $"after {Nowhere.Sites[index].Letter}: {Nowhere.Sites[other].Letter}");
                Assert.AreEqual(index + 1 < Nowhere.Sites.Length ? MissionObjectiveState.Incomplete : MissionObjectiveState.Completed,
                    Objective(harness, Nowhere.MissionId, Nowhere.ShutDown), $"1 after {index + 1}");
            }
            sharman = P.Giver(copy, N.Sharman);
            FailedTurnInPaysNothing(harness, sharman, Nowhere.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, sharman, Nowhere.MissionId, 0, Nowhere.Experience, Nowhere.Credits);
        }

        /// <summary>
        /// In the squad's copy the Guard's and Zothgar's pools, named by 1424's scene, come back on their own respawn time (300 s),
        /// not the copy's 45 min: not back just before it, back just after.
        /// </summary>
        [TestMethod]
        public void TheChambersPoolsComeBackOnTheirOwnTimeInASquadsCopy()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            Assert.IsNotNull(copy.SquadState, "the squad's copy");
            Assert.IsGreaterThan(300_000L, copy.SquadState.RespawnMs, "the copy's own respawn is longer than the pools'");
            foreach (var (pool, kind, at) in new[] { (N.GuardPool, N.Guard, N.GuardAt), (N.ZothgarPool, N.Zothgar, N.ZothgarAt) })
            {
                List<Creature> Standing() => P.Here(copy).Where(one => one.SpawnPool?.DbId == pool && one.DbId == kind && one.State != CharacterState.Dead).ToList();
                QT.SpawnNear(harness, copy, pool, at);
                var standing = Standing();
                Assert.HasCount(1, standing, $"pool {pool}: one");
                standing[0].Attributes[Attributes.Health].Current = 0;
                harness.Creatures.HandleCreatureKill(copy, standing[0], harness.Client.Player);
                harness.Drain();
                var entry = copy.SpawnPools.Single(candidate => candidate.DbId == pool && candidate.SceneRunId == null);
                Assert.AreEqual(300_000L, entry.RespawnTime, $"pool {pool}'s own respawn");
                QT.OwnPass(copy, entry, 290_000);
                Assert.IsEmpty(Standing(), $"pool {pool}: not back before its own respawn");
                QT.OwnPass(copy, entry, 20_000);
                QT.OwnPass(copy, entry, 0);
                Assert.IsNotEmpty(Standing(), $"pool {pool}: back after its own respawn, long before the copy's");
            }
        }

        /// <summary>
        /// The set's places in the copy, each within 0.5 m of the navmesh and the client's floor (the client .map's meshes): the
        /// officers, the Guard, Zothgar, the generators, devices, bodies, guards, technicians and flare spots; the officers 6 m or
        /// more off the arrival. Each officer, each usable object (devices, bodies, spots) and 1425's technicians (to-fix row 31)
        /// seen by the client's sight rule from
        /// every standable spot 2 and 4 m north, south, east and west (male and female avatar), at least three of them standable.
        /// The copy's creatures standing on the navmesh.
        /// </summary>
        [TestMethod]
        public void ThePlacesStandOnTheNavmeshAndTheClientsFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var geometry = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, N.Rivasa)), meshes, 1);
            var failures = new List<string>();
            var seen = Places().Where(place => place.Seen).ToList();
            Assert.AreEqual(4 + 2 + 3 + 2 + (int)Ants.Locations + 6, seen.Count, "the officers, 1425's devices and technicians, the bodies, the spots, 1427's devices");
            foreach (var (label, at, sight) in Places())
            {
                var height = copy.NavMesh.GroundHeight(at + new Vector3(0, 2, 0));
                if (height == null || System.Math.Abs(height.Value - at.Y) >= 0.5f)
                    failures.Add($"{label}: navmesh {height}");
                var (floors, _) = F.Surfaces(geometry, new List<(Vector3, float)> { (at, F.Walkable) });
                if (System.Math.Abs(floors[0] - at.Y) >= 0.5f)
                    failures.Add($"{label}: client floor {floors[0]}");
                if (!sight)
                    continue;
                var unseen = ThunderheadQuassoChainTests.Unseen(geometry, at, out var standable);
                if (standable < 3 || unseen.Count > 0)
                    failures.Add($"{label}: {standable} standable, unseen from [{string.Join(", ", unseen)}]");
            }
            Assert.IsEmpty(failures, string.Join("; ", failures));

            var link = harness.World.MapLinkEntries.AsNoTracking().First(row => row.DestMapContextId == N.Rivasa);
            var arrival = new Vector3((float)link.DestPosX, (float)link.DestPosY, (float)link.DestPosZ);
            foreach (var officer in N.Officers)
                Assert.IsGreaterThan(6f, Vector3.Distance(At(ThunderheadPlayFollowUpV1.OfficerAt(officer.Id)), arrival), $"{officer.Comment} off the arrival");
            foreach (var pool in N.Pools)
                QT.SpawnNear(harness, copy, pool, ThunderheadPlayFollowUpV1.OfficerAt(pool));
            foreach (var creature in P.Here(copy).Where(one => one.SpawnPool != null && N.Pools.Contains(one.SpawnPool.DbId)))
                AssertOnGround(copy, creature.Position, $"{creature.DbId}");
        }

        /// <summary>
        /// The play sheet's walks in the copy on the client's floor with a player's width (Walks), there and back, from the start
        /// and from the start moved StartShifts along its first stretch. The navmesh does not join the arrival's side and the deep
        /// colony (day-one: the seam at (-59.6, 102.9, 56.4) / (-58.4, 98.5, 60.8)): every leg is a declared line of corners.
        /// </summary>
        [TestMethod]
        public void TheWalksGoOnTheClientsFloor()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            var copy = IntoRivasa(harness);
            var dataDir = F.ClientData();
            using var meshes = new Rasa.ClientData.MeshLibrary(dataDir, F.MeshCsv());
            var geometry = Rasa.ClientData.MapGeometry.Load(System.IO.Path.Combine(dataDir, "maps", AshenIndraFacilityTests.MapName(harness, N.Rivasa)), meshes, 1);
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
                        if (AshenFixBTests.ClientFloorLine(geometry, line, line[^1], null, HalfWidth) is { } why)
                            failures.Add(System.FormattableString.Invariant($"{label} {direction} (start +{shift} m): {why}"));
                    }
                }
            Assert.IsGreaterThanOrEqualTo(2 * Walks.Length, walked, "the walks are walked");
            Assert.IsEmpty(failures, $"{failures.Count}: " + string.Join("; ", failures));
            // Each leg's ends are the set's places: the walks reach every one.
            var ends = Walks.SelectMany(walk => new[] { walk.Corners[0], walk.Corners[^1] }).ToList();
            foreach (var (label, at, _) in Places().Where(place => !place.Label.Contains("generator") && !place.Label.Contains("technician") && !place.Label.Contains("guard ")))
                Assert.IsTrue(ends.Any(end => Vector3.Distance(end, at) < 3f), $"{label}: a walk reaches it");
        }

        /// <summary>
        /// Play follow-up (to-fix row 28, real client 2026-11-27): the arrival is the exit map link 120 itself (the World DB's row:
        /// its centre and radius; the link fires on entering its radius, 2D, MapLinkManager). No straight walk between two
        /// officers, and none from an officer to the colony way's first corner (42, 157.56, -394), comes within the radius + 1 m
        /// of the centre; a straight walk from the arrival to an officer leaves that circle once and does not come back. Set 8's
        /// places fail it (Kundla to Westhead crossed the circle and sent the player to Ligo Thunderhead).
        /// </summary>
        [TestMethod]
        public void NoOfficerWalkEntersTheExitLink()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var link = harness.World.MapLinkEntries.AsNoTracking().Single(row => row.MapContextId == N.Rivasa && row.DestMapContextId == ThunderheadMissionDataV1.MapContextId);
            Assert.AreEqual(120u, link.Id, "the colony's exit link");
            var centre = new Vector2((float)link.PosX, (float)link.PosZ);
            var keep = (float)link.Radius + 1f;
            var arrival = harness.World.MapLinkEntries.AsNoTracking().Single(row => row.DestMapContextId == N.Rivasa);
            Assert.IsLessThan(0.01f, Vector2.Distance(centre, new Vector2((float)arrival.DestPosX, (float)arrival.DestPosZ)), "the arrival is the link's centre");
            var way = Leg("the arrival to the seam top")[1];
            List<string> Crossings(System.Func<uint, (double X, double Y, double Z)> at)
            {
                var crossings = new List<string>();
                Vector2 Flat((double X, double Y, double Z) place) => new((float)place.X, (float)place.Z);
                bool Enters(Vector2 from, Vector2 to, bool fromInside)
                {
                    var outside = !fromInside;
                    for (var step = 0; step <= 1000; step++)
                    {
                        var inside = Vector2.Distance(Vector2.Lerp(from, to, step / 1000f), centre) < keep;
                        if (inside && outside)
                            return true;
                        outside |= !inside;
                    }
                    return false;
                }
                foreach (var one in N.Officers)
                {
                    foreach (var other in N.Officers.Where(other => other.Id != one.Id))
                        if (Enters(Flat(at(one.Id)), Flat(at(other.Id)), false))
                            crossings.Add($"{one.Comment} to {other.Comment}");
                    if (Enters(Flat(at(one.Id)), new Vector2(way.X, way.Z), false))
                        crossings.Add($"{one.Comment} to the colony way");
                    if (Enters(centre, Flat(at(one.Id)), true))
                        crossings.Add($"the arrival to {one.Comment}");
                }
                return crossings;
            }
            var now = Crossings(ThunderheadPlayFollowUpV1.OfficerAt);
            Assert.IsEmpty(now, string.Join("; ", now));
            var before = Crossings(N.At);
            CollectionAssert.Contains(before, "Lt. Colonel Kundla - Rivasa (1425) to Captain Westhead - Rivasa (1426)", "set 8's places: Kundla to Westhead crossed it");
        }

        /// <summary>The set's places in the copy; Seen: an officer, a usable object or a technician, checked from round it.</summary>
        internal static IEnumerable<(string Label, Vector3 At, bool Seen)> Places()
        {
            foreach (var officer in N.Officers)
                yield return (officer.Comment, At(ThunderheadPlayFollowUpV1.OfficerAt(officer.Id)), true);
            yield return ("the Imperial Guard", At(N.GuardAt), false);
            yield return ("General Zothgar", At(N.ZothgarAt), false);
            for (var index = 0; index < Door.GeneratorsAt.Length; index++)
            {
                yield return ($"1425 generator {index + 1}", At(Door.GeneratorsAt[index]), false);
                yield return ($"1425 device {index + 1}", At(Door.DevicesAt[index]), true);
            }
            for (var index = 0; index < Door.TechniciansAt.Length; index++)
                yield return ($"1425 technician {index + 1}", At(ThunderheadPlayFollowUpV1.TechnicianAt(index)), true);
            for (var index = 0; index < Ants.BodiesAt.Length; index++)
                yield return ($"1426 body {index + 1}", At(Ants.BodiesAt[index]), true);
            for (var index = 0; index < Ants.GuardsAt.Length; index++)
                yield return ($"1426 guard {index + 1}", At(Ants.GuardsAt[index]), false);
            for (var number = 1; number <= Ants.Locations; number++)
                yield return ($"1426 spot #{number}", At(Ants.SpotsAt[number - 1]), true);
            foreach (var site in Nowhere.Sites)
            {
                yield return ($"1427 {site.Letter} generator", At(site.Generator), false);
                yield return ($"1427 {site.Letter} device", At(site.Device), true);
            }
        }

        /// <summary>
        /// The play sheet's legs as lines of corners on the client's floor (probe 2026-11-27: the navmesh's path where it holds,
        /// moved off the walls where the client's floor check stopped it; elsewhere a path over the client-floor flood, each 1 m
        /// step checked with ClientFloorLine and then shortened to corners). The seam foot (-50, 92.5, 70.8) and top (-83.6,
        /// 118.9, 9.6) join the arrival's navmesh region and the deep colony's (D76). Body 2 leaves the Burial Chamber by its ramp
        /// at (63, 29.06, -43), as body 1 does.
        /// </summary>
        internal static readonly (string Label, Vector3[] Corners)[] Walks =
        {
            ("the arrival to Pfund", new Vector3[] { new(36.82f, 152.14f, -453.94f), new(33.5f, 154.9f, -441f) }),
            ("the arrival to Kundla", new Vector3[] { new(36.82f, 152.14f, -453.94f), new(40.5f, 155f, -441f) }),
            ("the arrival to Sharman", new Vector3[] { new(36.82f, 152.14f, -453.94f), new(31f, 154.43f, -444f) }),
            ("the arrival to Westhead", new Vector3[] { new(36.82f, 152.14f, -453.94f), new(41f, 154.43f, -444f) }),
            ("the arrival to the seam top", new Vector3[] { new(36.82f, 152.14f, -453.94f), new(42f, 157.56f, -394f), new(33f, 147.87f, -356f), new(29f, 146.13f, -349f), new(14f, 142.01f, -333f), new(8f, 137.41f, -312f), new(2f, 136.52f, -300f), new(-13f, 134.06f, -244f), new(-67f, 119.56f, -184f), new(-87f, 121.31f, -146f), new(-86f, 120.59f, -123f), new(-84f, 121.54f, -111f), new(-83f, 122.86f, -105f), new(-83f, 123.17f, -102f), new(-83f, 123.31f, -101f), new(-83f, 123.45f, -100f), new(-83f, 124f, -99f), new(-80f, 122.71f, -95f), new(-80f, 122.52f, -91f), new(-77f, 122.77f, -87f), new(-77f, 122.94f, -83f), new(-77f, 122.07f, -72f), new(-85f, 120.98f, -12f), new(-83.6f, 118.9f, 9.6f) }),
            ("the seam foot to the seam top", new Vector3[] { new(-50f, 92.5f, 70.8f), new(-83.6f, 118.9f, 9.6f) }),
            ("the seam foot to the Queen's Chamber", new Vector3[] { new(-50f, 92.5f, 70.8f), new(-58.39f, 93.68f, 102.4f), new(-58f, 93.81f, 104f), new(-63.99f, 88.48f, 179.6f), new(-128.79f, 77.08f, 274.4f), new(-202.39f, 56.08f, 316.8f), new(-206.79f, 57.08f, 321.2f), new(-217.59f, 57.48f, 350.8f), new(-203.19f, 49.28f, 384f), new(-199.99f, 48.08f, 387.2f), new(-62.6f, 64.6f, 395.2f) }),
            ("the Queen's Chamber to the Imperial Guard", new Vector3[] { new(-62.6f, 64.6f, 395.2f), new(-48f, 67.05f, 402f) }),
            ("the Imperial Guard to Zothgar", new Vector3[] { new(-48f, 67.05f, 402f), new(-51f, 67.43f, 409f), new(-56f, 66.93f, 416f) }),
            ("Zothgar to the seam foot", new Vector3[] { new(-56f, 66.93f, 416f), new(-73f, 65.68f, 411f), new(-98.79f, 62.48f, 412.4f), new(-116.79f, 56.88f, 409.6f), new(-160.79f, 49.48f, 381.2f), new(-177.19f, 48.48f, 387.6f), new(-199.99f, 48.08f, 387.2f), new(-203.19f, 49.28f, 384f), new(-217.59f, 57.48f, 350.8f), new(-206.79f, 57.08f, 321.2f), new(-202.39f, 56.08f, 316.8f), new(-128.79f, 77.08f, 274.4f), new(-63.99f, 88.48f, 179.6f), new(-58f, 93.81f, 104f), new(-58.39f, 93.68f, 102.4f), new(-50f, 92.5f, 70.8f) }),
            ("the seam foot to 1425's device 1", new Vector3[] { new(-50f, 92.5f, 70.8f), new(-58.39f, 93.68f, 102.4f), new(-58f, 93.81f, 104f), new(-63.99f, 88.48f, 179.6f), new(-71.19f, 84.88f, 190.4f), new(-102.39f, 80.08f, 234.4f), new(-112.39f, 77.68f, 238.4f), new(-151.59f, 67.88f, 197.6f), new(-155.99f, 70.88f, 188f), new(-154.39f, 70.88f, 184.4f), new(-136.39f, 79.48f, 161.6f), new(-136f, 80.68f, 159f), new(-135f, 84.06f, 154f), new(-134.39f, 85.88f, 149.2f), new(-136.79f, 94.68f, 134f), new(-180.79f, 106.88f, 116f), new(-188f, 105.61f, 110f) }),
            ("1425's device 1 to 1425's device 2", new Vector3[] { new(-188f, 105.61f, 110f), new(-188f, 105.61f, 139f) }),
            ("1425's device 2 to the seam foot", new Vector3[] { new(-188f, 105.61f, 139f), new(-182f, 105.86f, 131f), new(-171.59f, 105.68f, 124.4f), new(-139.19f, 96.48f, 132f), new(-135.99f, 92.08f, 136.8f), new(-134.39f, 85.88f, 149.2f), new(-135f, 84.06f, 154f), new(-136f, 80.68f, 159f), new(-136.39f, 79.48f, 161.6f), new(-154.39f, 70.88f, 184.4f), new(-155.99f, 70.88f, 188f), new(-151.59f, 67.88f, 197.6f), new(-110.79f, 78.28f, 238.8f), new(-100.79f, 80.08f, 232.8f), new(-63.99f, 88.48f, 179.6f), new(-58f, 93.81f, 104f), new(-58.39f, 93.68f, 102.4f), new(-50f, 92.5f, 70.8f) }),
            ("the seam foot to body 1", new Vector3[] { new(-50f, 92.5f, 70.8f), new(-48f, 91.43f, 69f), new(-45.19f, 89.68f, 64.4f), new(-42f, 83.43f, 54f), new(-41.19f, 80.48f, 49.6f), new(-35.99f, 81.68f, 26f), new(-41f, 80.32f, -10f), new(-46f, 80.54f, -33f), new(-45.99f, 73.08f, -59.6f), new(40.01f, 64.68f, -83.2f), new(50.81f, 64.08f, -77.2f), new(62.41f, 61.48f, -52.4f), new(76.01f, 59.08f, -31.6f), new(92.81f, 59.08f, -24f), new(112.41f, 55.88f, -21.6f), new(146.01f, 54.08f, -26f), new(157.61f, 53.48f, -29.6f), new(163.21f, 51.88f, -36.8f), new(166.81f, 50.28f, -44.4f), new(166.01f, 48.48f, -60.8f), new(164.01f, 46.68f, -71.2f), new(149.61f, 45.88f, -72.4f), new(142.41f, 46.28f, -71.6f), new(81.21f, 34.68f, -52.8f), new(63.61f, 30.08f, -45.2f), new(63f, 29.06f, -43f), new(66.81f, 29.68f, -22.4f), new(69.61f, 29.68f, -17.2f), new(81f, 29.18f, -8f) }),
            ("body 1 to body 2", new Vector3[] { new(81f, 29.18f, -8f), new(84f, 29.31f, -18f), new(85f, 29.18f, -18f), new(85.61f, 29.48f, -21.2f), new(79.21f, 29.28f, -58f), new(81f, 29.18f, -69f) }),
            ("body 2 to the seam foot", new Vector3[] { new(81f, 29.18f, -69f), new(75f, 29.18f, -51f), new(72f, 28.93f, -46f), new(63f, 29.06f, -43f), new(63f, 29.72f, -45f), new(120f, 45.19f, -66f), new(158f, 46.56f, -74f), new(166f, 46.68f, -70f), new(167f, 50.06f, -45f), new(158f, 53.06f, -28f), new(104f, 57.5f, -20f), new(76f, 59.01f, -32f), new(62f, 62.01f, -55f), new(49f, 63.9f, -81f), new(42f, 63.7f, -84f), new(34f, 64.18f, -84f), new(-26f, 64.66f, -64f), new(-45f, 74.06f, -57f), new(-45f, 74.93f, -56f), new(-46f, 75.66f, -56f), new(-43f, 80.96f, 4f), new(-36f, 81.43f, 27f), new(-44f, 88.68f, 65f), new(-50f, 92.5f, 70.8f) }),
            ("the seam foot to #1", new Vector3[] { new(-50f, 92.5f, 70.8f), new(-60f, 92.06f, 108f), new(-61f, 90.56f, 109f), new(-62f, 89.93f, 124f) }),
            ("#1 to #2", new Vector3[] { new(-62f, 89.93f, 124f), new(-60f, 89.93f, 151f), new(-64f, 87.51f, 182f), new(-70f, 82.89f, 193f) }),
            ("#2 to #3", new Vector3[] { new(-70f, 82.89f, 193f), new(-106f, 77.68f, 238f), new(-135f, 75.31f, 256f) }),
            ("#3 to #4", new Vector3[] { new(-135f, 75.31f, 256f), new(-184f, 69.93f, 222f), new(-189.19f, 70.28f, 219.6f), new(-192.79f, 71.28f, 223.6f), new(-216f, 68.81f, 262f) }),
            ("#4 to #5", new Vector3[] { new(-216f, 68.81f, 262f), new(-235f, 63.89f, 271f), new(-239f, 62.75f, 272f), new(-241f, 62.13f, 275f), new(-241.19f, 62.08f, 273.2f), new(-285f, 56.95f, 276f), new(-288f, 57f, 276f), new(-300f, 56.68f, 277f) }),
            ("#5 to #6", new Vector3[] { new(-300f, 56.68f, 277f), new(-332f, 57.18f, 291f), new(-348.39f, 57.28f, 296.8f), new(-365f, 49.93f, 297f) }),
            ("#6 to #7", new Vector3[] { new(-365f, 49.93f, 297f), new(-398f, 41.68f, 280f) }),
            ("#7 to #8", new Vector3[] { new(-398f, 41.68f, 280f), new(-356.79f, 53.88f, 296.4f), new(-338.39f, 57.68f, 294.4f), new(-299.59f, 57.88f, 284.8f), new(-243f, 60.45f, 276f), new(-240f, 62.13f, 274f), new(-219.19f, 69.08f, 262.8f), new(-214f, 69.93f, 259f), new(-191.59f, 71.08f, 222f), new(-186.79f, 69.28f, 219.6f), new(-129.19f, 76.88f, 268.4f), new(-127.19f, 76.88f, 272f), new(-128.79f, 77.08f, 274.4f), new(-202.39f, 56.08f, 316.8f), new(-206.79f, 57.08f, 321.2f), new(-217.59f, 57.48f, 350.8f), new(-203.19f, 49.28f, 384f), new(-199.99f, 48.08f, 387.2f), new(-159f, 48.13f, 392f) }),
            ("#8 to #9", new Vector3[] { new(-159f, 48.13f, 392f), new(-115f, 56.06f, 403f) }),
            ("#9 to #10", new Vector3[] { new(-115f, 56.06f, 403f), new(-107f, 58.18f, 402f), new(-98f, 59.81f, 399f) }),
            ("#10 to the seam foot", new Vector3[] { new(-98f, 59.81f, 399f), new(-107f, 58.18f, 402f), new(-115f, 56.06f, 403f), new(-159f, 48.13f, 392f), new(-199.99f, 48.08f, 387.2f), new(-203.19f, 49.28f, 384f), new(-217.59f, 57.48f, 350.8f), new(-206.79f, 57.08f, 321.2f), new(-202.39f, 56.08f, 316.8f), new(-128.79f, 77.08f, 274.4f), new(-63.99f, 88.48f, 179.6f), new(-58f, 93.81f, 104f), new(-58.39f, 93.68f, 102.4f), new(-50f, 92.5f, 70.8f) }),
            ("the arrival to Alpha", new Vector3[] { new(36.82f, 152.14f, -453.94f), new(42f, 157.56f, -394f), new(33f, 147.87f, -356f), new(29f, 146.13f, -349f), new(14f, 142.01f, -333f), new(8f, 137.41f, -312f), new(2f, 136.52f, -300f), new(6f, 136.68f, -259f), new(11f, 136.68f, -249f), new(17f, 136.68f, -240f) }),
            ("Alpha to Bravo", new Vector3[] { new(17f, 136.68f, -240f), new(11f, 136.68f, -249f), new(7.21f, 136.48f, -255.2f), new(4.81f, 136.88f, -255.2f), new(-48.79f, 123.28f, -203.2f), new(-48.39f, 124.28f, -198.4f), new(-45.19f, 121.68f, -179.2f), new(-46f, 121.43f, -177f) }),
            ("Bravo to Charlie", new Vector3[] { new(-46f, 121.43f, -177f), new(-59.59f, 120.68f, -173.2f), new(-93.19f, 121.08f, -192f), new(-93.99f, 124.48f, -204.8f), new(-96.79f, 121.48f, -213.2f), new(-102f, 120.56f, -215f) }),
            ("Charlie to the seam top", new Vector3[] { new(-102f, 120.56f, -215f), new(-96f, 121.81f, -212f), new(-93.99f, 124.48f, -204.8f), new(-93.19f, 121.08f, -192f), new(-87.19f, 122.48f, -183.2f), new(-82.39f, 119.48f, -168.4f), new(-86.39f, 121.08f, -137.2f), new(-85.19f, 121.08f, -123.6f), new(-78f, 123.3f, -95f), new(-76.79f, 123.48f, -83.6f), new(-83.59f, 122.88f, -4f), new(-83f, 122.75f, -2f), new(-84f, 121.34f, 1f), new(-83.6f, 118.9f, 9.6f) }),
            ("the seam foot to Delta", new Vector3[] { new(-50f, 92.5f, 70.8f), new(-48f, 91.43f, 69f), new(-45.19f, 89.68f, 64.4f), new(-42f, 83.43f, 54f), new(-41.19f, 80.48f, 49.6f), new(-35.99f, 81.68f, 26f), new(-41f, 80.32f, -10f), new(-46f, 80.54f, -33f), new(-45.99f, 73.08f, -59.6f), new(-0.79f, 64.68f, -64.8f), new(10f, 66.18f, -52f) }),
            ("Delta to Echo", new Vector3[] { new(10f, 66.18f, -52f), new(0f, 64.67f, -64f), new(-3.59f, 64.48f, -64.8f), new(-45.99f, 73.08f, -59.6f), new(-46f, 80.54f, -33f), new(-41f, 80.32f, -10f), new(-35.99f, 81.68f, 26f), new(-35.99f, 95.68f, 108.4f), new(-50.39f, 90.48f, 129.2f), new(-63.99f, 88.48f, 179.6f), new(-71.19f, 84.88f, 190.4f), new(-102.39f, 80.08f, 234.4f), new(-112.39f, 77.68f, 238.4f), new(-147f, 69.93f, 212f), new(-156.39f, 68.88f, 205.6f), new(-186.39f, 67.08f, 198.4f), new(-197.19f, 69.08f, 186f), new(-201f, 69.06f, 179f) }),
            ("Echo to Foxtrot", new Vector3[] { new(-201f, 69.06f, 179f), new(-197.19f, 69.08f, 186f), new(-183.19f, 66.88f, 198.8f), new(-136.39f, 79.48f, 161.6f), new(-136f, 80.68f, 159f), new(-135f, 84.06f, 154f), new(-134.39f, 85.88f, 149.2f), new(-136.79f, 94.68f, 134f), new(-165f, 104.81f, 123f) }),
            ("Foxtrot to the seam foot", new Vector3[] { new(-165f, 104.81f, 123f), new(-136.79f, 94.68f, 134f), new(-134.39f, 85.88f, 149.2f), new(-135f, 84.06f, 154f), new(-136f, 80.68f, 159f), new(-136.39f, 79.48f, 161.6f), new(-154.39f, 70.88f, 184.4f), new(-155.99f, 70.88f, 188f), new(-151.59f, 67.88f, 197.6f), new(-110.79f, 78.28f, 238.8f), new(-100.79f, 80.08f, 232.8f), new(-63.99f, 88.48f, 179.6f), new(-58f, 93.81f, 104f), new(-58.39f, 93.68f, 102.4f), new(-50f, 92.5f, 70.8f) })
        };

        /// <summary>The squad's copy of Rivasa Atta Colony (through Ligo Thunderhead's door), as the server makes it and keeps it.</summary>
        internal static MapChannel IntoRivasa(WildernessRuntimeTestHarness harness)
        {
            if (!harness.Maps.MapChannelArray.ContainsKey(ThunderheadMissionDataV1.MapContextId))
                PlateauInstanceMaps.LoadMap(harness, ThunderheadMissionDataV1.MapContextId);
            if (!harness.Maps.MapChannelArray.ContainsKey(N.Rivasa))
                PlateauInstanceMaps.LoadMap(harness, N.Rivasa);
            var copy = PlateauInstanceMaps.ThroughTheDoor(harness, N.Rivasa);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();
            return copy;
        }

        /// <summary>The play sheet's leg into the Queen's Chamber (1424's area entry is walked on it).</summary>
        internal const string ChamberLeg = "the seam foot to the Queen's Chamber";

        internal static Vector3[] Leg(string label) => Walks.Single(walk => walk.Label == label).Corners;

        /// <summary>The leg's corners cut into steps of 1 m or less (the first corner included).</summary>
        internal static IReadOnlyList<Vector3> Steps(Vector3[] corners)
        {
            var steps = new List<Vector3> { corners[0] };
            for (var index = 1; index < corners.Length; index++)
            {
                var count = System.Math.Max(1, (int)System.MathF.Ceiling(Vector3.Distance(corners[index - 1], corners[index])));
                for (var step = 1; step <= count; step++)
                    steps.Add(Vector3.Lerp(corners[index - 1], corners[index], step / (float)count));
            }
            return steps;
        }

        /// <summary>
        /// The player walks the declared leg <paramref name="label"/> in steps of 1 m or less, each an accepted movement; the
        /// first step at which <paramref name="done"/> holds (null: never, or no check).
        /// </summary>
        internal static Vector3? WalkTheLeg(WildernessRuntimeTestHarness harness, MapChannel copy, string label, System.Func<bool> done = null)
        {
            var areas = new MissionAreaService(() => harness.Manager);
            var steps = Steps(Leg(label));
            harness.MoveTo(steps[0]);
            harness.Drain();
            Vector3? first = null;
            for (var step = 1; step < steps.Count; step++)
            {
                harness.MoveTo(steps[step]);
                areas.RecordAcceptedMovement(harness.Client, steps[step - 1], steps[step]);
                harness.Drain();
                if (first == null && done != null && done())
                    first = steps[step];
            }
            P.Tick(harness, copy, 250);
            return first;
        }
    }
}
