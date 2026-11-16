using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using static ThunderheadSubstationTests;
    using B = ThunderheadBaseNpcsV1;
    using R = ThunderheadRimNpcsV1;
    using Atta = ThunderheadAttaBoyV1;
    using Up = ThunderheadUpAndAttaEmV1;
    using Stand = ThunderheadAttaStandstillV1;
    using Pills = ThunderheadTakingThePillsV1;
    using E = MarshesEscortsTests;

    /// <summary>
    /// Thunderhead set 5 played through on the harness (Ligo Thunderhead 1911 as the server loads it): Bonree's Up and Atta 'em
    /// (the tame Tiamox to the four checkpoints) and Atta Standstill (the generator, the collector's pad, Painrox's head), Barnes'
    /// Taking the Pills (the five pillboxes' guards, keys and consoles). Each mission offered only by its giver after its
    /// prerequisite, with its rewards; a reload, an abandon, a full bag and a failed save; the reward once. The client's ids are
    /// pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadRimTests
    {
        private const uint MissionItemFiller = 11519;      // as ThunderheadBaseTests (inventory category 4)
        private const uint GearFiller = 3869;              // inventory category 1

        private static Vector3 At((double X, double Y, double Z) at) => new((float)at.X, (float)at.Y, (float)at.Z);
        private static Vector2 Flat(Vector3 at) => new(at.X, at.Z);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>Up and Atta 'em only after Atta Boy, Atta Standstill only after Up and Atta 'em; Taking the Pills at once; each its giver's only.</summary>
        [TestMethod]
        public void TheRimMissionsWaitForTheirPrerequisites()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            var barnes = Npc(thunderhead, Pills.Barnes);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Up.MissionId), "1574 not before 1573");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Stand.MissionId), "1575 not before 1574");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, barnes, Pills.MissionId), "1886: no prerequisite");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Pills.MissionId), "1886 not Bonree's");
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, bonree, Up.MissionId), "1574 after 1573");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, barnes, Up.MissionId), "1574 not Barnes'");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Stand.MissionId), "1575 still not");
            ThunderheadSubstationTests.SeedCompleted(harness, Up.MissionId);
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, bonree, Stand.MissionId), "1575 after 1574");
        }

        /// <summary>
        /// Up and Atta 'em: Bonree's with its four items; the musk at the accept; the player's own tame Tiamox (friendly, unhurt by
        /// anything) at its place, the public Tiamox hidden from the player while it lives; 1 within 16 m of its place (row 20), then it follows; each
        /// checkpoint in turn (the next waits), kept at a reload; the fourth sends it off (the public one shown again) and opens the
        /// guide to Bonree; a full bag waits, a failed save pays nothing; Bonree pays once and takes the musk; Atta Standstill now.
        /// </summary>
        [TestMethod]
        public void UpAndAttaEmLeadsTiamoxPastTheFourCheckpoints()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            var offer = WildernessRanjaGorgeTests.Offer(harness, bonree, Up.MissionId);
            CollectionAssert.AreEquivalent(new[] { Up.ElectricPistol, Up.AreaRepairTool, Up.CryogenicDisperser, Up.ElectricTorqueshell },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Spawn(thunderhead, R.Tiamox);
            var wild = Alive(thunderhead).Single(creature => creature.SpawnPool?.DbId == R.Tiamox);
            Assert.AreEqual(TargetCategory.Hostile, wild.TargetCategory, "the public Tiamox hostile");
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(harness.Client, wild), "the public Tiamox before the accept");

            Accept(harness, bonree, Up.MissionId);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Up.MuskTemplate), "the musk");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive, MissionObjectiveState.Inactive),
                (Objective(harness, Up.MissionId, Up.GetClose), Objective(harness, Up.MissionId, Up.Checkpoint1), Objective(harness, Up.MissionId, Up.ReturnToBonree)), "1 open");
            var tame = E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole);
            Assert.IsNotNull(tame, "the tame Tiamox");
            Assert.AreEqual((R.TameTiamox, TargetCategory.Friendly), (tame.DbId, tame.TargetCategory), "a friendly copy");
            Assert.IsTrue(Rasa.Game.Missions.World.CreatureGameplayRules.IsInvulnerable(tame), "unhurt by anything");
            Assert.IsLessThan(1f, Vector2.Distance(Flat(tame.Position), Flat(E.ToVector(R.TameAt))), "at its place");
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(harness.Client, tame), "shown to the player");
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(harness.Client, wild), "the public Tiamox hidden while the tame one lives");

            var log = new List<PythonPacket>();
            harness.MoveTo(Ground(thunderhead, R.TameAt.X + 20, R.TameAt.Y, R.TameAt.Z));
            harness.Drain();
            // Set 5 audit item 4: every area of 1574 entered in steps of 1 m or less (QUEST-RULES), not 5 m.
            E.WalkTo(harness, thunderhead, E.ToVector(R.TameAt) + new Vector3(2, 0, 0), log, stride: 1);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Up.MissionId, Up.GetClose), Objective(harness, Up.MissionId, Up.Checkpoint1), Objective(harness, Up.MissionId, Up.Checkpoint2)), "close: 1 done, 2 open");
            tame = E.Follower(harness, thunderhead, Up.MissionId, Up.TiamoxRole);

            for (var index = 0; index < Up.Checkpoints.Length; index++)
            {
                var (objective, _, _, at) = Up.Checkpoints[index];
                E.WalkTo(harness, thunderhead, E.ToVector(at), log, new[] { tame }, arrival: Up.CheckpointRadius, stride: 1);
                E.Tick(harness, thunderhead, 250);
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Up.MissionId, objective), $"checkpoint {index + 1}");
                if (index + 1 < Up.Checkpoints.Length)
                {
                    var next = Up.Checkpoints[index + 1].Objective;
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Up.MissionId, next), $"checkpoint {index + 2} open");
                    Assert.IsFalse(harness.Client.Player.Missions[Up.MissionId].Completeable, "not yet");
                }
                if (index == 0)
                {
                    E.ReloadAndRecover(harness, thunderhead);
                    Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                        (Objective(harness, Up.MissionId, Up.Checkpoint1), Objective(harness, Up.MissionId, Up.Checkpoint2)), "kept at a reload");
                    tame = E.Follower(harness, thunderhead, Up.MissionId, Up.TiamoxRole);
                    Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Up.MuskTemplate), "the musk kept");
                }
            }
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(1, log.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Up.MissionId && packet.ObjectiveId == Up.Checkpoint4), "4 once");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Up.MissionId, Up.ReturnToBonree), "the guide to Bonree");
            Assert.IsNull(E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole), "the tame Tiamox goes");
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(harness.Client, wild), "the public Tiamox shown again");
            Assert.IsTrue(harness.Client.Player.Missions[Up.MissionId].Completeable, "to be turned in");
            // Set 5 audit item 4: a reload after checkpoint 4 brings no tame Tiamox back (sequence 2 ran: it is gone for good).
            E.ReloadAndRecover(harness, thunderhead);
            E.Tick(harness, thunderhead, 250);
            Assert.IsNull(E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole), "the tame Tiamox stays gone at a reload");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, true),
                (Objective(harness, Up.MissionId, Up.Checkpoint4), Objective(harness, Up.MissionId, Up.ReturnToBonree),
                 harness.Client.Player.Missions[Up.MissionId].Completeable), "4 kept, still to be turned in");
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(harness.Client, wild), "the public Tiamox still shown");
            bonree = Npc(thunderhead, B.Bonree);

            FullBagWaits(harness, bonree, Up.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, bonree, Up.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, bonree, Up.MissionId, 0, Up.Experience, Up.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Up.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the item chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Up.MuskTemplate), "the musk taken");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Up.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, bonree, Stand.MissionId), "Atta Standstill now");
        }

        /// <summary>
        /// To-fix row 20 (real client, 2026-11-16): the tame Tiamox strolls off his place, and "Get Close to Tiamox" still completes
        /// near him. He is put where the client saw him, (-790.7, 72.3), 6.5 m off TameAt (inside his 10 m stroll zone,
        /// BehaviorManager.WanderZoneFallbackRadius, pinned to the follow-up's StrollRadius); the player walks in from 18.5 m off
        /// TameAt, on the line through him, in steps of 1 m, to 3.2 m from him and 9.7 m from TameAt (the client's miss): 1 is
        /// done there (the area's 16 m, ThunderheadSet6FollowUpV1), not before 16 m; with set 5's 6 m it was not.
        /// </summary>
        [TestMethod]
        public void UpAndAttaEmIsCloseToTiamoxOffHisPlace()
        {
            Assert.AreEqual(Rasa.Managers.BehaviorManager.WanderZoneFallbackRadius, (float)ThunderheadSet6FollowUpV1.StrollRadius, "his stroll zone");
            Assert.AreEqual(16.0, ThunderheadSet6FollowUpV1.CloseRadius, "10 m and 6 m");
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            Accept(harness, bonree, Up.MissionId);
            E.Tick(harness, thunderhead, 250);
            var area = harness.World.Set<Rasa.Structures.World.MissionAreaEntry>().AsNoTracking().Single(entry => entry.MissionId == Up.MissionId && entry.ContentRevision == ThunderheadMissionDataV1.Revision && entry.AreaId == Up.CloseArea);
            Assert.AreEqual((16.0, -797.0, 74.0), (System.Math.Round(area.Radius ?? 0, 2), System.Math.Round(area.PosX, 2), System.Math.Round(area.PosZ, 2)), "the close area: 16 m at TameAt");

            var tame = E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole);
            var place = new Vector2(R.TameAt.X, R.TameAt.Z);
            var seen = new Vector2(-790.7f, 72.3f);
            var away = Vector2.Normalize(seen - place);
            tame.Position = Ground(thunderhead, seen.X, R.TameAt.Y, seen.Y);
            harness.Drain();
            Assert.IsGreaterThan(6f, Vector2.Distance(Flat(tame.Position), place), "off his place, past set 5's 6 m");
            var start = seen + away * 12;
            var end = seen + away * 3.2f;
            harness.MoveTo(Ground(thunderhead, start.X, R.TameAt.Y, start.Y));
            harness.Drain();
            Assert.IsGreaterThan(16f, Vector2.Distance(Flat(harness.Client.Player.Position), place), "the walk starts outside");
            var areas = new MissionAreaService(() => harness.Manager);
            var at = harness.Client.Player.Position;
            var steps = (int)System.MathF.Ceiling(Vector2.Distance(start, end));
            var doneAt = -1f;
            for (var step = 1; step <= steps; step++)
            {
                var flat = Vector2.Lerp(start, end, step / (float)steps);
                var next = Ground(thunderhead, flat.X, at.Y, flat.Y);
                harness.MoveTo(next);
                areas.RecordAcceptedMovement(harness.Client, at, next);
                harness.Drain();
                at = next;
                if (doneAt < 0 && Objective(harness, Up.MissionId, Up.GetClose) == MissionObjectiveState.Completed)
                    doneAt = Vector2.Distance(flat, place);
            }
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Up.MissionId, Up.GetClose), "close to him off his place: 1 done");
            Assert.IsLessThanOrEqualTo(16f, doneAt, $"done within 16 m of his place ({doneAt:0.0} m)");
            Assert.IsGreaterThan(9.5f, doneAt, $"done before the client's miss at 9.7 m ({doneAt:0.0} m)");
            Assert.IsLessThan(4f, Vector2.Distance(Flat(at), Flat(tame.Position)), "the walk ends beside him");
        }

        /// <summary>
        /// Up and Atta 'em: no room for the musk, no accept. Abandoned with Tiamox following: the musk and the tame Tiamox go, the
        /// public one is shown; taken again, the tame Tiamox stands at its place and 1 is open.
        /// </summary>
        [TestMethod]
        public void UpAndAttaEmAbandonedSendsTiamoxBack()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            Spawn(thunderhead, R.Tiamox);
            var wild = Alive(thunderhead).Single(creature => creature.SpawnPool?.DbId == R.Tiamox);
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(bonree.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, bonree.EntityId, Up.MissionId), "no room for the musk");
            harness.Manager.Scenes.Tick(thunderhead);
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(Up.MissionId), "not taken");
            Assert.IsNull(E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole), "no tame Tiamox");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);

            Accept(harness, bonree, Up.MissionId);
            E.Tick(harness, thunderhead, 250);
            harness.MoveTo(Ground(thunderhead, R.TameAt.X + 20, R.TameAt.Y, R.TameAt.Z));
            harness.Drain();
            E.WalkTo(harness, thunderhead, E.ToVector(R.TameAt) + new Vector3(2, 0, 0), new List<PythonPacket>());
            E.Tick(harness, thunderhead, 250);
            E.Follower(harness, thunderhead, Up.MissionId, Up.TiamoxRole);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Up.MissionId));
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Up.MuskTemplate), "the musk goes with the abandon");
            Assert.IsNull(E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole), "the tame Tiamox goes");
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(harness.Client, wild), "the public Tiamox shown again");

            Accept(harness, bonree, Up.MissionId);
            E.Tick(harness, thunderhead, 250);
            var tame = E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole);
            Assert.IsNotNull(tame, "the tame Tiamox again");
            Assert.IsLessThan(1f, Vector2.Distance(Flat(tame.Position), Flat(E.ToVector(R.TameAt))), "at its place");
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Up.MissionId, Up.GetClose), Objective(harness, Up.MissionId, Up.Checkpoint1)), "1 open again");
        }

        /// <summary>
        /// Atta Standstill: Bonree's after 1574 with its four items; 1 and 2 open; the player's own generator and detonation device
        /// by the Atta Collector (the client's classes, states, name and argument); a failed save at the device's use changes
        /// nothing; the use blows the generator and completes 1 once (a second use nothing); the collector takes the player to
        /// the terminal's pad by Painrox; Painrox (upstream's) on the navmesh inside his marker drops the head (a kill is not the
        /// pickup); held, it completes 2, kept at a reload; the pad takes the player back to the collector; a full bag waits, a
        /// failed save pays nothing; Bonree pays once and takes the head.
        /// </summary>
        [TestMethod]
        public void AttaStandstillBlowsTheGeneratorAndTakesPainroxsHead()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId, Up.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            var offer = WildernessRanjaGorgeTests.Offer(harness, bonree, Stand.MissionId);
            CollectionAssert.AreEquivalent(new[] { Stand.SonicCannon, Stand.IncendiaryInjector, Stand.ElectricRifle, Stand.ElectricChaingun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, bonree, Stand.MissionId);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (Objective(harness, Stand.MissionId, Stand.Destroy), Objective(harness, Stand.MissionId, Stand.KillPainrox)), "1 and 2 open");

            var generator = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.GeneratorRole);
            var device = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.DeviceRole);
            // The client's literals (set 5 audit item 1): UsableInertDestBaneGeneratorSmallV01 20594 "Small Generator", intact 110,
            // named 245 "Power Generator" (usablenameoverride); UsableItemAccHumBombV01 7334 "Detonation Device", ready 119, argument
            // 1 (usabledata lookup[7334] (1, 0, 0, 0, 0.0)).
            Assert.AreEqual((20594U, new Vector3(-553.5f, 383.96f, 340.2f), (UseObjectState)110, 245U),
                ((uint)generator.EntityClassId, generator.Position, generator.StateId, generator.NameOverrideId), "the generator");
            Assert.AreEqual((7334U, new Vector3(-559.3f, 384.13f, 344.4f), (UseObjectState)119, 1U, true),
                ((uint)device.EntityClassId, device.Position, device.StateId, device.MissionUseAction.ActionArgId, device.IsEnabled), "the device");

            harness.MoveTo(device.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            harness.Context.BeforeSave = _ => throw new DbUpdateException("Injected 1575 device failure.");
            try
            {
                Use(harness, thunderhead, device, Stand.UseArgument, recovers: true);
                E.Tick(harness, thunderhead, 250);
            }
            finally
            {
                harness.Context.BeforeSave = null;
            }
            harness.Drain();
            generator = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.GeneratorRole);
            Assert.AreEqual((MissionObjectiveState.Incomplete, (UseObjectState)Stand.IntactState),
                (Objective(harness, Stand.MissionId, Stand.Destroy), generator.StateId), "a failed save: 1 open, the generator stands");
            device = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.DeviceRole);
            Use(harness, thunderhead, device, Stand.UseArgument, recovers: true);
            var packets = E.Tick(harness, thunderhead, 250).Cast<object>().ToList();
            packets.AddRange(harness.Drain());
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Stand.MissionId && packet.ObjectiveId == Stand.Destroy), "1 once");
            generator = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.GeneratorRole);
            Assert.AreEqual((UseObjectState)2, generator.StateId, "the generator blown (2)");
            Assert.AreEqual(((UseObjectState)121, false), (device.StateId, device.IsEnabled), "the device planted (121) and closed");
            Use(harness, thunderhead, device, Stand.UseArgument, recovers: false);

            Pads(harness, thunderhead);
            AshenAvernusOutpostTests.Teleport(harness, thunderhead, thunderhead.Teleporters[R.Collector]);
            Assert.IsLessThan(3f, Vector3.Distance(harness.Client.Player.Position, At(R.PadAt)), $"at the terminal's pad: {harness.Client.Player.Position}");

            Spawn(thunderhead, R.Painrox);
            var painrox = Alive(thunderhead).Single(creature => creature.SpawnPool?.DbId == R.Painrox);
            Assert.AreEqual((R.Painrox, TargetCategory.Hostile), (painrox.DbId, painrox.TargetCategory), "Painrox");
            Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(painrox.Position), "on the navmesh");
            Assert.IsLessThanOrEqualTo((float)Stand.BossMarkerRadius, Vector2.Distance(Flat(At(R.PainroxAt)), Flat(painrox.Position)), "inside his marker");
            var loot = Kill(harness, thunderhead, R.Painrox);
            Assert.IsTrue(Holds(loot, Stand.HeadTemplate), "the corpse holds the head");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Stand.MissionId, Stand.KillPainrox), "a kill is not the pickup");
            // Set 5 audit item 4: a full bag leaves the head (111224, class 26515 "Head of Painrox") on the corpse.
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            PickUp(harness, loot);
            harness.Drain();
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, 111224),
                Objective(harness, Stand.MissionId, Stand.KillPainrox)), "a full bag leaves the head on the corpse");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            PickUp(harness, loot);
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Completed), (WildernessRanjaGorgeTests.Held(harness, 111224),
                Objective(harness, Stand.MissionId, Stand.KillPainrox)), "the head: 2 done");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed, 1U),
                (Objective(harness, Stand.MissionId, Stand.Destroy), Objective(harness, Stand.MissionId, Stand.KillPainrox),
                 WildernessRanjaGorgeTests.Held(harness, Stand.HeadTemplate)), "kept at a reload");
            Assert.IsTrue(harness.Client.Player.Missions[Stand.MissionId].Completeable, "to be turned in");

            AshenAvernusOutpostTests.Teleport(harness, thunderhead, thunderhead.Teleporters[R.TerminalPad]);
            Assert.IsLessThan(3f, Vector3.Distance(harness.Client.Player.Position, At(R.CollectorAt)), $"back at the collector: {harness.Client.Player.Position}");

            FullBagWaits(harness, bonree, Stand.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, bonree, Stand.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, bonree, Stand.MissionId, 0, Stand.Experience, Stand.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Stand.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the item chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Stand.HeadTemplate), "Bonree takes the head");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, bonree, Stand.MissionId), "done once");
        }

        /// <summary>
        /// Atta Standstill abandoned with the generator blown and the head held: the head stays (the player's own); taken again, the
        /// generator stands again with 1 open, and the held head completes 2 at once. Without the mission Painrox drops no head.
        /// </summary>
        [TestMethod]
        public void AttaStandstillAbandonedKeepsTheHeadAndBuildsTheGeneratorAgain()
        {
            using (var other = WildernessRuntimeTestHarness.Create())
            {
                var map = EnterThunderhead(other, At(R.PadAt));
                Spawn(map, R.Painrox);
                Assert.IsFalse(Holds(Kill(other, map, R.Painrox), Stand.HeadTemplate), "no head without the mission");
            }

            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId, Up.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            Accept(harness, bonree, Stand.MissionId);
            E.Tick(harness, thunderhead, 250);
            var device = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.DeviceRole);
            harness.MoveTo(device.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, thunderhead, device, Stand.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.MoveTo(At(R.PadAt));
            harness.Drain();
            Spawn(thunderhead, R.Painrox);
            PickUp(harness, Kill(harness, thunderhead, R.Painrox));
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed),
                (Objective(harness, Stand.MissionId, Stand.Destroy), Objective(harness, Stand.MissionId, Stand.KillPainrox)), "both done");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Stand.MissionId));
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Stand.HeadTemplate), "kept at the abandon");
            Assert.IsNull(MarshesPreoDasTests.FindSceneObject(harness, thunderhead, Stand.MissionId, Stand.GeneratorRole), "the player's generator goes");
            Accept(harness, bonree, Stand.MissionId);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            var generator = MarshesPreoDasTests.SceneObject(harness, thunderhead, Stand.MissionId, Stand.GeneratorRole);
            Assert.AreEqual(((UseObjectState)Stand.IntactState, MissionObjectiveState.Incomplete, MissionObjectiveState.Completed),
                (generator.StateId, Objective(harness, Stand.MissionId, Stand.Destroy), Objective(harness, Stand.MissionId, Stand.KillPainrox)),
                "the generator again, 1 open; the held head counts");
        }

        /// <summary>
        /// Taking the Pills: Barnes' (no items); 1 open, 2-6 wait, the guards' 8-12 hidden; the five consoles from the accept, each
        /// the client's Bane console under the sector's name, locked to its pillbox's key (a use without it refused); no guard before
        /// its area. Alpha: the area brings the guard, hostile, at the player; its death gives the key; the console takes the key,
        /// gives the data, turns and closes; 1 done opens 2; Barnes' talk opens 3-6 and their guards' areas; kept at a reload. Each
        /// other pillbox the same; all five done, Barnes takes the five data and pays once.
        /// </summary>
        [TestMethod]
        public void TakingThePillsStealsTheFiveSectorsData()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(Pills.BarnesAt));
            var barnes = Npc(thunderhead, Pills.Barnes);
            Assert.IsEmpty(WildernessRanjaGorgeTests.Offer(harness, barnes, Pills.MissionId).SelectableReward, "no items (no source)");
            Accept(harness, barnes, Pills.MissionId);
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Pills.MissionId, Pills.Alpha), "1 open");
            foreach (var objective in new[] { Pills.ReturnToBarnes, Pills.Foxtrot, Pills.Golf, Pills.Hotel, Pills.Lima })
                Assert.AreEqual(MissionObjectiveState.Inactive, Objective(harness, Pills.MissionId, objective), $"{objective} waits");
            var shown = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Pills.MissionId].ObjectivesList.Select(objective => objective.ObjectiveId).ToArray();
            Assert.IsFalse(Pills.Pillboxes.Any(pillbox => shown.Contains(pillbox.GuardObjective)), "the guards' objectives hidden");

            foreach (var pillbox in Pills.Pillboxes)
            {
                var console = ConsoleOf(harness, thunderhead, pillbox.Sector);
                // The client's literals (set 5 audit item 1): UsableTwoStateBaneConsoleSwitchV01 7468, ready 55, argument 1 (usabledata
                // lookup[7468] (1, 0, 0, 0, 0.0)), the sector's use name (usablenameoverride 290-294) and key (121303-121307).
                var literal = ClientConsoles[pillbox.Sector];
                var place = ThunderheadSet6FollowUpV1.Consoles(true)[System.Array.IndexOf(Pills.Pillboxes, pillbox)];
                Assert.AreEqual((7468U, new Vector3(place.X, place.Y, place.Z), (UseObjectState)55,
                    literal.UseName, literal.Key, 1U),
                    ((uint)console.EntityClassId, console.Position, console.StateId, console.NameOverrideId, console.Lock?.KeyItemTemplateId ?? 0, console.MissionUseAction.ActionArgId), $"{pillbox.Sector}'s console");
                Assert.IsTrue(console.Lock.IsLockedIn(console.StateId), $"{pillbox.Sector}'s console locked");
                Assert.IsNull(E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole(pillbox.Sector)), $"no {pillbox.Sector} guard yet");
            }
            var alpha = ConsoleOf(harness, thunderhead, "Alpha");
            harness.MoveTo(alpha.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, thunderhead, alpha, Pills.UseArgument, recovers: false);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Pills.MissionId, Pills.Alpha), "refused without the key");

            for (var index = 0; index < Pills.Pillboxes.Length; index++)
            {
                var pillbox = Pills.Pillboxes[index];
                Steal(harness, thunderhead, index);
                if (index == 0)
                {
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Pills.MissionId, Pills.ReturnToBarnes), "1 done: 2 open");
                    Assert.IsNull(E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole("Foxtrot")), "no Foxtrot guard before Barnes");
                    WildernessRanjaGorgeTests.Reload(harness);
                    harness.Drain();
                    Assert.AreEqual((MissionObjectiveState.Completed, 1U), (Objective(harness, Pills.MissionId, Pills.Alpha),
                        WildernessRanjaGorgeTests.Held(harness, pillbox.DataTemplate)), "kept at a reload");
                    barnes = Npc(thunderhead, Pills.Barnes);
                    Ashen.AshenFormalComplaintsTests.Say(harness, barnes, Pills.MissionId, Pills.ReturnToBarnes, Pills.Variant);
                    E.Tick(harness, thunderhead, 250);
                    foreach (var other in Pills.Pillboxes.Skip(1))
                        Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                            (Objective(harness, Pills.MissionId, other.Objective), Objective(harness, Pills.MissionId, other.GuardObjective)), $"{other.Sector} open");
                }
                else
                    Assert.AreEqual(index < Pills.Pillboxes.Length - 1, !harness.Client.Player.Missions[Pills.MissionId].Completeable, $"after {pillbox.Sector}");
            }
            foreach (var pillbox in Pills.Pillboxes)
                Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, pillbox.DataTemplate), $"{pillbox.Sector}'s data held");
            Assert.IsTrue(harness.Client.Player.Missions[Pills.MissionId].Completeable, "to be turned in");

            barnes = Npc(thunderhead, Pills.Barnes);
            FailedTurnInPaysNothing(harness, barnes, Pills.MissionId, null);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, barnes, Pills.MissionId, null, Pills.Experience, Pills.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Pills.MissionId), "MissionRewarded once");
            foreach (var pillbox in Pills.Pillboxes)
                Assert.AreEqual((0U, 0U), (WildernessRanjaGorgeTests.Held(harness, pillbox.DataTemplate), WildernessRanjaGorgeTests.Held(harness, pillbox.KeyTemplate)),
                    $"{pillbox.Sector}'s data taken");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, barnes, Pills.MissionId), "done once");
        }

        /// <summary>
        /// Taking the Pills: with a full bag the guard's key waits (none lost: given when there is room); a failed save at the
        /// console's use keeps the key and 1 open; the use with the bag still full gives the data in the key's place. Abandoned, keys, data, consoles and guards go;
        /// taken again, the consoles stand ready and 1 is open.
        /// </summary>
        [TestMethod]
        public void TakingThePillsKeepsTheKeyThroughAFullBagAndAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(Pills.BarnesAt));
            var barnes = Npc(thunderhead, Pills.Barnes);
            Accept(harness, barnes, Pills.MissionId);
            E.Tick(harness, thunderhead, 250);
            var alpha = Pills.Pillboxes[0];
            EnterGuardArea(harness, thunderhead, 0);
            var guard = E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole(alpha.Sector));
            Assert.IsNotNull(guard, "the guard comes");
            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            KillGuard(harness, thunderhead, guard);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, alpha.KeyTemplate), "no room: no key yet");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            harness.Manager.Scenes.Resume(harness.Client);
            E.Tick(harness, thunderhead, 250);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, alpha.KeyTemplate), "the key once there is room");

            var console = ConsoleOf(harness, thunderhead, alpha.Sector);
            harness.MoveTo(console.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            harness.Context.BeforeSave = _ => throw new DbUpdateException("Injected 1886 console failure.");
            try
            {
                Use(harness, thunderhead, console, Pills.UseArgument, recovers: true);
                E.Tick(harness, thunderhead, 250);
            }
            finally
            {
                harness.Context.BeforeSave = null;
            }
            harness.Drain();
            Assert.AreEqual((1U, MissionObjectiveState.Incomplete), (WildernessRanjaGorgeTests.Held(harness, alpha.KeyTemplate),
                Objective(harness, Pills.MissionId, Pills.Alpha)), "a failed save: the key kept, 1 open");
            Use(harness, thunderhead, ConsoleOf(harness, thunderhead, alpha.Sector), Pills.UseArgument, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((0U, 1U, MissionObjectiveState.Completed), (WildernessRanjaGorgeTests.Held(harness, alpha.KeyTemplate),
                WildernessRanjaGorgeTests.Held(harness, alpha.DataTemplate), Objective(harness, Pills.MissionId, Pills.Alpha)), "the bag still full: the key's place takes the data");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Pills.MissionId));
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, alpha.DataTemplate), "the data goes with the abandon");
            Assert.IsNull(MarshesPreoDasTests.FindSceneObject(harness, thunderhead, Pills.MissionId, Pills.ConsoleRole(alpha.Sector)), "the consoles go");
            Accept(harness, barnes, Pills.MissionId);
            E.Tick(harness, thunderhead, 250);
            console = ConsoleOf(harness, thunderhead, alpha.Sector);
            Assert.AreEqual(((UseObjectState)Pills.ReadyState, true, MissionObjectiveState.Incomplete),
                (console.StateId, console.IsEnabled, Objective(harness, Pills.MissionId, Pills.Alpha)), "ready again, 1 open");
            Assert.IsNull(E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole(alpha.Sector)), "no guard before the area again");
        }

        /// <summary>
        /// Set 5 audit item 2: Taking the Pills abandoned with the Alpha guard ALIVE (hostile, fighting: QuestSceneIntents.Attack, not
        /// OwnerOnly). The abandon gives no key, and the consoles go. Not asserted: whether the old guard goes (a hostile scene creature
        /// on the open map, as 1230's mantas, to-fix row 13; the harness, 2026-11-15, shows it gone, the real client not yet seen);
        /// the test writes what it sees to the log. Taken again
        /// while still inside the guard's area (20 m), no guard comes: the area entry needs a fresh walk out and in. After that
        /// walk the new run's own guard comes, its death gives the key, and the console takes it.
        /// </summary>
        [TestMethod]
        public void TakingThePillsAbandonedWithTheGuardAliveStartsAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(Pills.BarnesAt));
            var barnes = Npc(thunderhead, Pills.Barnes);
            Accept(harness, barnes, Pills.MissionId);
            E.Tick(harness, thunderhead, 250);
            EnterGuardArea(harness, thunderhead, 0);
            var first = E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole("Alpha"));
            Assert.IsNotNull(first, "the guard comes");
            Assert.AreEqual((531101U, TargetCategory.Hostile), (first.DbId, first.TargetCategory), "a hostile Thrax Soldier (531101)");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Pills.MissionId), "abandoned with the guard alive");
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, 121303), "no key at the abandon");
            Assert.IsNull(MarshesPreoDasTests.FindSceneObject(harness, thunderhead, Pills.MissionId, Pills.ConsoleRole("Alpha")), "the consoles go");
            var oldAlive = Alive(thunderhead).Contains(first);
            System.Console.WriteLine($"1886 abandon: the old Alpha guard alive {oldAlive} (not asserted: to-fix row 13 kind)");

            var console = Pills.Pillboxes[0].Console;
            harness.MoveTo(new Vector3(console.X, console.Y, console.Z) + new Vector3(0, 0, 1.5f));
            harness.Drain();
            barnes = Npc(thunderhead, Pills.Barnes);
            harness.Client.SetWorldPosition(barnes.Position + new Vector3(0, 0, 1), 0);
            Accept(harness, barnes, Pills.MissionId);
            harness.MoveTo(new Vector3(console.X, console.Y, console.Z) + new Vector3(0, 0, 1.5f));
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            E.Tick(harness, thunderhead, 250);
            Assert.IsNull(E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole("Alpha")), "a move inside the area is no entry: no guard yet");

            EnterGuardArea(harness, thunderhead, 0);
            var second = E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole("Alpha"));
            Assert.IsNotNull(second, "out and in again: the new run's guard comes");
            Assert.AreNotSame(first, second, "the new run's own guard");
            KillGuard(harness, thunderhead, second);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, 121303), "its death gives the Alpha key (121303)");
            var alpha = ConsoleOf(harness, thunderhead, "Alpha");
            harness.MoveTo(alpha.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, thunderhead, alpha, 1, recovers: true);
            E.Tick(harness, thunderhead, 250);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, 1U), (Objective(harness, Pills.MissionId, Pills.Alpha),
                WildernessRanjaGorgeTests.Held(harness, 121298)), "the console takes the key, gives the Alpha data (121298)");
        }

        /// <summary>
        /// Set 5 audit item 3, squads (two members on the open map). 1574: each member has his own tame Tiamox, shown to him only.
        /// 1886: each member's guard comes only at his own area entry; its death gives the key to that member alone.
        /// </summary>
        [TestMethod]
        public void EachSquadMemberHasHisOwnTiamoxGuardAndKey()
        {
            using (var harness = WildernessRuntimeTestHarness.Create())
            {
                ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId);
                var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
                var bonree = Npc(thunderhead, B.Bonree);
                Accept(harness, bonree, Up.MissionId);
                using var mate = new SquadMate(harness, thunderhead, bonree, Up.MissionId, new[] { Atta.MissionId });
                E.Tick(harness, thunderhead, 250);
                var mine = E.SceneCreature(harness, thunderhead, Up.MissionId, Up.TiamoxRole);
                var his = mate.SceneCreature(Up.MissionId, Up.TiamoxRole);
                Assert.IsNotNull(mine, "the player's tame Tiamox");
                Assert.IsNotNull(his, "the mate's tame Tiamox");
                Assert.AreNotSame(mine, his, "two tame Tiamoxes");
                Assert.AreEqual((800029U, 800029U), (mine.DbId, his.DbId), "both the tame copy 800029");
                Assert.AreEqual((true, false, true, false),
                    (MissionNpcVisibility.IsShownTo(harness.Client, mine), MissionNpcVisibility.IsShownTo(harness.Client, his),
                     MissionNpcVisibility.IsShownTo(mate.Client, his), MissionNpcVisibility.IsShownTo(mate.Client, mine)), "each shown to its owner only");
            }

            using (var harness = WildernessRuntimeTestHarness.Create())
            {
                var thunderhead = EnterThunderhead(harness, At(Pills.BarnesAt));
                var barnes = Npc(thunderhead, Pills.Barnes);
                Accept(harness, barnes, Pills.MissionId);
                using var mate = new SquadMate(harness, thunderhead, barnes, Pills.MissionId, new uint[0]);
                E.Tick(harness, thunderhead, 250);
                EnterGuardArea(harness, thunderhead, 0);
                var mine = E.SceneCreature(harness, thunderhead, Pills.MissionId, Pills.GuardRole("Alpha"));
                Assert.IsNotNull(mine, "the player's guard");
                Assert.IsNull(mate.SceneCreature(Pills.MissionId, Pills.GuardRole("Alpha")), "no guard of the mate's before his own entry");
                KillGuard(harness, thunderhead, mine);
                Assert.AreEqual((1U, 0U), (WildernessRanjaGorgeTests.Held(harness, 121303), mate.Held(121303)), "the key to the player only");

                EnterGuardArea(harness, thunderhead, 0, mate.Client);
                var his = mate.SceneCreature(Pills.MissionId, Pills.GuardRole("Alpha"));
                Assert.IsNotNull(his, "the mate's own guard at his entry");
                KillGuard(harness, thunderhead, his, mate.Client);
                Assert.AreEqual((1U, 1U), (WildernessRanjaGorgeTests.Held(harness, 121303), mate.Held(121303)), "the mate's own key");
            }
        }

        /// <summary>
        /// Set 5 audit item 3: Painrox's head on the open map is the killer's only (a listed deviation: docs/thunderhead-playtest.md).
        /// A mate on 1575 beside the kill gets no head and keeps 2 open.
        /// </summary>
        [TestMethod]
        public void PainroxsHeadIsTheKillersOnly()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.SeedCompleted(harness, Atta.MissionId, Up.MissionId);
            var thunderhead = EnterThunderhead(harness, At(B.BonreeAt));
            var bonree = Npc(thunderhead, B.Bonree);
            Accept(harness, bonree, Stand.MissionId);
            using var mate = new SquadMate(harness, thunderhead, bonree, Stand.MissionId, new[] { Atta.MissionId, Up.MissionId });
            harness.MoveTo(At(R.PadAt));
            harness.Drain();
            mate.Beside(At(R.PadAt) + new Vector3(2, 0, 0));
            Spawn(thunderhead, R.Painrox);
            var loot = Kill(harness, thunderhead, R.Painrox);
            Assert.IsTrue(Holds(loot, 111224), "the killer's corpse loot holds the head");
            PickUp(harness, loot);
            harness.Drain();
            E.Tick(harness, thunderhead, 250);
            Assert.AreEqual((1U, MissionObjectiveState.Completed), (WildernessRanjaGorgeTests.Held(harness, 111224), Objective(harness, Stand.MissionId, Stand.KillPainrox)), "the killer's 2");
            Assert.AreEqual((0U, MissionObjectiveState.Incomplete), (mate.Held(111224), mate.Of(Stand.MissionId, Stand.KillPainrox)), "the mate: no head, 2 open");
        }

        /// <summary>The client's literals per pillbox: usablenameoverride 290-294 "Sector Alpha Data" .. "Sector Lima Data", the key
        /// templates 121303-121307 (classes 28688-28692 "Bane Console Key Alpha" .. "Lima"), the data 121298-121302 (28682-28686).</summary>
        private static readonly Dictionary<string, (uint UseName, uint Key, uint Data)> ClientConsoles = new()
        {
            ["Alpha"] = (290, 121303, 121298), ["Foxtrot"] = (291, 121304, 121299), ["Golf"] = (292, 121305, 121300),
            ["Hotel"] = (293, 121306, 121301), ["Lima"] = (294, 121307, 121302)
        };

        /// <summary>Pillbox <paramref name="index"/>: into its guard's area, the guard killed, the key used at its console; the sector's objective done once.</summary>
        private static void Steal(WildernessRuntimeTestHarness harness, MapChannel map, int index)
        {
            var pillbox = Pills.Pillboxes[index];
            EnterGuardArea(harness, map, index);
            var guard = E.SceneCreature(harness, map, Pills.MissionId, Pills.GuardRole(pillbox.Sector));
            Assert.IsNotNull(guard, $"{pillbox.Sector}'s guard comes");
            Assert.AreEqual((Pills.Guard, TargetCategory.Hostile), (guard.DbId, guard.TargetCategory), $"{pillbox.Sector}'s guard");
            var literal = ClientConsoles[pillbox.Sector];
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, literal.Key), "no key before the guard's death");
            harness.Drain();
            guard.Attributes[Attributes.Health].Current = 0;
            harness.Creatures.HandleCreatureKill(map, guard, harness.Client.Player);
            var given = harness.Drain().Cast<object>().ToList();
            given.AddRange(E.Tick(harness, map, 250));
            given.AddRange(E.Tick(harness, map, 250));
            given.AddRange(harness.Drain());
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, literal.Key), $"{pillbox.Sector}'s key");
            // To-fix row 24: the key reaches the client's bag (its entity and slot); the chat's "You received" line comes only
            // from GotLoot (a corpse's loot or a vendor's sale), which a scene's item does not send (none, as every scene item).
            var keyEntity = RuntimeItems(harness, literal.Key).Single();
            Assert.IsTrue(given.OfType<Rasa.Packets.Inventory.Server.InventoryAddItemPacket>().Any(packet => packet.EntityId == keyEntity), $"{pillbox.Sector}'s key sent");
            var console = ConsoleOf(harness, map, pillbox.Sector);
            harness.MoveTo(console.Position + new Vector3(0, 0, 1.5f));
            harness.Drain();
            Use(harness, map, console, Pills.UseArgument, recovers: true);
            var packets = E.Tick(harness, map, 250).Cast<object>().ToList();
            packets.AddRange(harness.Drain());
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Pills.MissionId && packet.ObjectiveId == pillbox.Objective), $"{pillbox.Sector} once");
            Assert.AreEqual((0U, 1U), (WildernessRanjaGorgeTests.Held(harness, literal.Key), WildernessRanjaGorgeTests.Held(harness, literal.Data)), "the key for the data");
            // To-fix row 24: the console takes the key from the bag the client shows too: out of the runtime pack, its removal sent.
            Assert.IsEmpty(RuntimeItems(harness, literal.Key), $"{pillbox.Sector}'s key out of the pack");
            Assert.AreEqual(1, packets.OfType<Rasa.Packets.Inventory.Server.InventoryRemoveItemPacket>().Count(packet => packet.EntityId == keyEntity), $"{pillbox.Sector}'s key removal sent");
            Assert.AreEqual(((UseObjectState)56, false), (console.StateId, console.IsEnabled), $"{pillbox.Sector}'s console turned (56) and closed");
            // Row 24 update (Hotel: the key seen gone only after three more tries): the completing use takes it; the tries after,
            // from four sides, are refused (closed) and change nothing.
            foreach (var side in new[] { new Vector3(1.5f, 0, 0), new Vector3(0, 0, 1.5f), new Vector3(-1.5f, 0, 0), new Vector3(0, 0, -1.5f) })
            {
                harness.MoveTo(console.Position + side);
                harness.Drain();
                Use(harness, map, console, Pills.UseArgument, recovers: false);
                var after = E.Tick(harness, map, 250).Cast<object>().Concat(harness.Drain()).ToList();
                Assert.IsFalse(after.OfType<Rasa.Packets.Inventory.Server.InventoryRemoveItemPacket>().Any() ||
                    after.OfType<ObjectiveCompletedPacket>().Any(), $"{pillbox.Sector}: a try after the use does nothing");
            }
            Assert.AreEqual((0U, 1U), (WildernessRanjaGorgeTests.Held(harness, literal.Key), WildernessRanjaGorgeTests.Held(harness, literal.Data)), $"{pillbox.Sector}: still the data, no key");
        }

        /// <summary>The entity ids of the items of <paramref name="template"/> in the player's runtime pack (what the client is sent).</summary>
        private static List<ulong> RuntimeItems(WildernessRuntimeTestHarness harness, uint template) =>
            harness.Client.Player.Inventory.PersonalInventory.Where(id => id != 0 &&
                Rasa.Managers.EntityManager.Instance.GetItem(id)?.ItemTemplate?.ItemTemplateId == template).ToList();

        /// <summary>
        /// A walk on the navmesh in steps of 1 m or less from 26 m out (the first side with a complete path) to pillbox
        /// <paramref name="index"/>'s console, each step a recorded movement.
        /// </summary>
        private static void EnterGuardArea(WildernessRuntimeTestHarness harness, MapChannel map, int index, Client walker = null)
        {
            walker ??= harness.Client;
            var console = ThunderheadSet6FollowUpV1.Consoles(true)[index];
            var to = new Vector3(console.X, console.Y, console.Z);
            List<Vector3> path = null;
            for (var side = 0; side < 16 && path == null; side++)
            {
                var angle = side * System.MathF.PI / 8;
                var x = console.X + 26 * System.MathF.Cos(angle);
                var z = console.Z + 26 * System.MathF.Sin(angle);
                if (map.NavMesh.GroundHeight(new Vector3(x, console.Y + 6, z)) is not { } y)
                    continue;
                var found = map.NavMesh.FindPath(new Vector3(x, y, z), to, out var complete);
                if (found != null && complete)
                    path = new[] { new Vector3(x, y, z) }.Concat(found).ToList();
            }
            Assert.IsNotNull(path, $"a way to {Pills.Pillboxes[index].Sector}'s console");
            Move(harness, walker, path[0]);
            var areas = new MissionAreaService(() => harness.Manager);
            var at = path[0];
            foreach (var point in path.Skip(1))
            {
                var steps = System.Math.Max(1, (int)System.MathF.Ceiling(Vector3.Distance(at, point)));
                var from = at;
                for (var step = 1; step <= steps; step++)
                {
                    var next = Vector3.Lerp(from, point, step / (float)steps);
                    Move(harness, walker, next);
                    areas.RecordAcceptedMovement(walker, at, next);
                    harness.Drain();
                    at = next;
                }
            }
            E.Tick(harness, map, 250);
            E.Tick(harness, map, 250);
        }

        /// <summary>The player (or <paramref name="walker"/>) at <paramref name="at"/>.</summary>
        private static void Move(WildernessRuntimeTestHarness harness, Client walker, Vector3 at)
        {
            if (ReferenceEquals(walker, harness.Client))
                harness.MoveTo(at);
            else
                walker.SetWorldPosition(at, 0);
            harness.Drain();
        }

        /// <summary>The guard dies at the player's (or <paramref name="killer"/>'s) hand and the scene runs on.</summary>
        private static void KillGuard(WildernessRuntimeTestHarness harness, MapChannel map, Creature guard, Client killer = null)
        {
            guard.Attributes[Attributes.Health].Current = 0;
            harness.Creatures.HandleCreatureKill(map, guard, (killer ?? harness.Client).Player);
            harness.Drain();
            E.Tick(harness, map, 250);
            E.Tick(harness, map, 250);
            harness.Drain();
        }

        /// <summary>The player's own console of the sector.</summary>
        private static DynamicObject ConsoleOf(WildernessRuntimeTestHarness harness, MapChannel map, string sector)
        {
            harness.Manager.Scenes.Tick(map);
            return MarshesPreoDasTests.SceneObject(harness, map, Pills.MissionId, Pills.ConsoleRole(sector));
        }

        /// <summary>The navmesh's ground at (x, z).</summary>
        private static Vector3 Ground(MapChannel map, float x, float near, float z)
        {
            var y = map.NavMesh.GroundHeight(new Vector3(x, near + 4, z));
            Assert.IsNotNull(y, $"navmesh at ({x}, {z})");
            return new Vector3(x, y.Value, z);
        }

        /// <summary>
        /// To-fix row 23 (real client, 2026-11-16): the walk from the terminal's pad (the arrival from the Atta Collector) to Painrox,
        /// and from his pool to any spot he can fall on (his stroll zone and the 60 m he can be chased, BehaviorManager.MaxChaseDistance;
        /// 24 directions at 5, 10, 30 and 60 m, each on the navmesh), in steps of 1 m along the navmesh's way, never comes back within
        /// 3 m of the pad once off it (its trigger is 2 m), and the pad's worker takes nobody on the way (no transfer pending).
        /// </summary>
        [TestMethod]
        public void TheWalkFromThePadToPainroxAndHisCorpseNeverCrossesThePad()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, At(R.CollectorAt) + new Vector3(4, 0, 0));
            Pads(harness, thunderhead);
            AshenAvernusOutpostTests.Teleport(harness, thunderhead, thunderhead.Teleporters[R.Collector]);
            var pad = thunderhead.Teleporters[R.TerminalPad].Position;
            Assert.IsLessThan(3f, Vector3.Distance(harness.Client.Player.Position, pad), "at the terminal's pad");
            Assert.IsGreaterThanOrEqualTo(Rasa.Managers.BehaviorManager.MaxChaseDistance + 15f, Vector2.Distance(Flat(pad), Flat(At(R.PainroxAt))), "15 m outside his chase");
            var home = Ground(thunderhead, (float)R.PainroxAt.X, (float)R.PainroxAt.Y, (float)R.PainroxAt.Z);
            var off = false;
            var steps = 0;
            void WalkAlong(Vector3 from, Vector3 to, string label)
            {
                var path = thunderhead.NavMesh.FindPath(from, to, out var complete);
                Assert.IsTrue(path != null && complete, $"{label}: a way");
                var at = from;
                foreach (var corner in path)
                {
                    var legSteps = System.Math.Max(1, (int)System.MathF.Ceiling(Vector3.Distance(at, corner)));
                    var start = at;
                    for (var step = 1; step <= legSteps; step++)
                    {
                        var next = Vector3.Lerp(start, corner, step / (float)legSteps);
                        harness.MoveTo(next);
                        harness.Drain();
                        harness.Objects.DynamicObjectWorker(thunderhead, 0);
                        harness.Drain();
                        steps++;
                        var near = Vector3.Distance(next, pad);
                        if (near > 3f)
                            off = true;
                        else if (off)
                            Assert.Fail(System.FormattableString.Invariant($"{label}: back at {near:0.0} m from the pad at ({next.X:0.0}, {next.Y:0.0}, {next.Z:0.0})"));
                        Assert.IsNull(harness.Client.PendingTransfer, $"{label}: no passage on the way");
                        at = next;
                    }
                }
            }
            WalkAlong(harness.Client.Player.Position, home, "the pad to Painrox");
            var spots = 0;
            foreach (var distance in new[] { 5f, 10f, 30f, 60f })
                for (var side = 0; side < 24; side++)
                {
                    var angle = side * System.MathF.PI / 12;
                    var x = home.X + distance * System.MathF.Cos(angle);
                    var z = home.Z + distance * System.MathF.Sin(angle);
                    if (thunderhead.NavMesh.GroundHeight(new Vector3(x, home.Y + 10, z)) is not { } y)
                        continue;
                    var spot = new Vector3(x, y, z);
                    var way = thunderhead.NavMesh.FindPath(home, spot, out var reached);
                    if (way == null || !reached)
                        continue;
                    spots++;
                    harness.MoveTo(home);
                    harness.Drain();
                    WalkAlong(home, spot, System.FormattableString.Invariant($"Painrox to his corpse {distance} m at {side * 15} degrees"));
                }
            Assert.IsGreaterThanOrEqualTo(48, spots, "corpse spots walked to");
            Assert.IsGreaterThan(100, steps);
        }

        /// <summary>The collector's and the terminal's pads on the test's Ligo Thunderhead channel (as AshenAvernusOutpostTests.Pads), and the links.</summary>
        private static void Pads(WildernessRuntimeTestHarness harness, MapChannel map)
        {
            var ids = new[] { R.Collector, R.TerminalPad };
            foreach (var row in harness.World.TeleporterEntries.AsNoTracking().Where(row => ids.Contains(row.Id)).ToList())
            {
                if (map.Teleporters.TryGetValue(row.Id, out var standing))
                {
                    standing.TriggeredByPlayers.Clear();
                    harness.Objects.Teleporters.TryAdd(row.Id, standing);
                    continue;
                }
                var loaded = new DynamicObject
                {
                    Position = new Vector3((float)row.PosX, (float)row.PosY, (float)row.PosZ),
                    Rotation = row.Rotation,
                    MapContextId = row.MapContextId,
                    RuntimeMapChannel = map,
                    EntityClassId = (EntityClasses)row.ClassId,
                    Comment = row.Description,
                    ObjectData = new WaypointInfo(row.Id, false, WaypointType.LocalTeleporter),
                    DynamicObjectType = DynamicObjectType.LocalTeleporter
                };
                map.Teleporters.TryAdd(row.Id, loaded);
                harness.Objects.Teleporters.TryAdd(row.Id, loaded);
            }
            harness.Objects.InitLocalTeleporters();
            harness.Objects.DynamicObjectWorker(map, 0);
        }
    }
}
