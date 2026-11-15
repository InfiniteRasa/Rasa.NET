using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Structures.Char;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using N = ThunderheadSubstationNpcsV1;
    using Babysitting = ThunderheadBabysittingV1;
    using Pressure = ThunderheadFeelingPressureV1;
    using ShowingOff = ThunderheadShowingOffV1;
    using Spy = ThunderheadSpyOnSomethingV1;
    using GetOut = ThunderheadGetOutAndStayOutV1;
    using E = MarshesEscortsTests;

    /// <summary>
    /// Thunderhead set 1 played through on the harness (Ligo Thunderhead 1911 as the server loads it, Ashen Desert 1734 for
    /// 1566's turn-in): each mission offered only by its giver with its four rewards, the chain's order, the talks in turn, the
    /// kills (only the right creature counts), the monitors' uses, a reload, an abandon, a full bag and a failed save, the
    /// reward once. The client's packages, names and use argument are pinned in ThunderheadMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadSubstationTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)
        private const uint MissionItemFiller = 11519;      // as PlateauCampResistanceTests

        /// <summary>Thunderhead Base's waypoint 85 and E-104's waypoint 178 (the World DB's teleporter rows).</summary>
        internal static readonly Vector3 BaseWaypoint = new(679.27f, 339.2f, -521.45f);
        internal static readonly Vector3 SubstationWaypoint = new(984.1f, 436.22f, 450.1f);

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Babysitting: Jacobs offers it (and nobody else); the crate at the accept; Howry, then Dempster, then MacGruber hear
        /// their talk only in turn; a reload keeps the order; MacGruber takes the crate and the mission is done once; a full
        /// bag waits, a failed save pays nothing; MacGruber pays the stack chosen; it is not offered again, and Dempster and
        /// Howry offer the follow-ups only now.
        /// </summary>
        [TestMethod]
        public void BabysittingTakesTheCrateRoundTheSubstation()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, BaseWaypoint);
            var jacobs = Npc(thunderhead, N.Jacobs);
            Assert.IsTrue(thunderhead.NavMesh.FindPath(thunderhead.NavMesh.Nearest(BaseWaypoint) ?? BaseWaypoint, jacobs.Position, out var walked) != null && walked,
                "Jacobs walked to from the base's waypoint");
            var howry = Npc(thunderhead, N.Howry);
            var dempster = Npc(thunderhead, N.Dempster);
            var macgruber = Npc(thunderhead, N.MacGruber);

            var offer = WildernessRanjaGorgeTests.Offer(harness, jacobs, Babysitting.MissionId);
            CollectionAssert.AreEquivalent(new[] { Babysitting.ResTraumaKit, Babysitting.ConcussionGrenade, Babysitting.BasicMedPack, Babysitting.FragGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            foreach (var other in new[] { howry, dempster, macgruber })
                Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, other, Babysitting.MissionId), $"not {other.DbId}'s to give");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, dempster, Pressure.MissionId), "Feeling Pressure after Babysitting");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, howry, Spy.MissionId), "Spy On Something after Babysitting");

            Accept(harness, jacobs, Babysitting.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Babysitting.SuppliesTemplate), "the crate at the accept");
            Assert.IsEmpty(Topics(harness, jacobs, Babysitting.MissionId), "Jacobs hears no objective");
            Assert.IsEmpty(Topics(harness, dempster, Babysitting.MissionId), "Dempster not before Howry");
            Assert.IsEmpty(Topics(harness, macgruber, Babysitting.MissionId), "MacGruber not before Howry");

            Talk(harness, howry, Babysitting.MissionId, Babysitting.ToHowry);
            Assert.IsEmpty(Topics(harness, macgruber, Babysitting.MissionId), "MacGruber not before Dempster");
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Babysitting.MissionId, Babysitting.ToHowry), Objective(harness, Babysitting.MissionId, Babysitting.ToDempster),
                    Objective(harness, Babysitting.MissionId, Babysitting.ToMacGruber)), "kept at a reload");
            Talk(harness, dempster, Babysitting.MissionId, Babysitting.ToDempster);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Babysitting.SuppliesTemplate), "the crate still held");
            Talk(harness, macgruber, Babysitting.MissionId, Babysitting.ToMacGruber);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Babysitting.SuppliesTemplate), "MacGruber takes the crate");
            Assert.IsTrue(harness.Client.Player.Missions[Babysitting.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, jacobs.EntityId, Babysitting.MissionId, 1), "not Jacobs' to take");

            FullBagWaits(harness, macgruber, Babysitting.MissionId, 1, ConsumableFiller);
            FailedTurnInPaysNothing(harness, macgruber, Babysitting.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, macgruber, Babysitting.MissionId, 1, Babysitting.Experience, Babysitting.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Babysitting.MissionId), "MissionRewarded once");
            Assert.IsGreaterThanOrEqualTo(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the stack chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, jacobs, Babysitting.MissionId), "done once");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, dempster, Pressure.MissionId), "Feeling Pressure now");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, howry, Spy.MissionId), "Spy On Something now");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, howry, ShowingOff.MissionId), "Showing Off after Feeling Pressure");
        }

        /// <summary>An abandon takes the crate; taken again, Howry's talk is open again and the crate given again.</summary>
        [TestMethod]
        public void BabysittingAbandonedStartsOver()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = EnterThunderhead(harness, BaseWaypoint);
            var jacobs = Npc(thunderhead, N.Jacobs);
            var howry = Npc(thunderhead, N.Howry);
            Accept(harness, jacobs, Babysitting.MissionId);
            Talk(harness, howry, Babysitting.MissionId, Babysitting.ToHowry);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Babysitting.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Babysitting.SuppliesTemplate), "the crate goes with the abandon");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, jacobs, Babysitting.MissionId), "offered again");
            Accept(harness, jacobs, Babysitting.MissionId);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, Babysitting.SuppliesTemplate), "one crate again");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Babysitting.MissionId, Babysitting.ToHowry), "Howry again");
        }

        /// <summary>
        /// Feeling Pressure: after Babysitting, Dempster's; the three Thrax pools stand round E-104 with their Thrax on the
        /// navmesh inside their markers; Juroaz is no Thrax for it; twelve Thrax Soldier Mark VI (a reload at six) complete
        /// it once; Dempster pays.
        /// </summary>
        [TestMethod]
        public void FeelingPressureKillsTwelveThrax()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var dempster = Npc(thunderhead, N.Dempster);
            var offer = WildernessRanjaGorgeTests.Offer(harness, dempster, Pressure.MissionId);
            CollectionAssert.AreEquivalent(new[] { Pressure.LaserChaingun, Pressure.LaserPistol, Pressure.ElectricNetGun, Pressure.EndothermicPolarityGun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, dempster, Pressure.MissionId);

            var markers = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Pressure.MissionId].ObjectivesList.Single().IndicatorList;
            Assert.HasCount(N.ThraxPools.Length, markers, "a marker per pool");
            var pools = N.ThraxPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools);
            foreach (var (poolId, at) in ThunderheadFixAV1.ThraxPools)   // 800003 moved by fix A
            {
                var thrax = Alive(thunderhead).Where(creature => creature.SpawnPool?.DbId == poolId).ToArray();
                Assert.HasCount(3, thrax, $"pool {poolId}'s three Thrax");
                foreach (var creature in thrax)
                {
                    Assert.AreEqual(N.Thrax, creature.DbId);
                    Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(creature.Position), $"{poolId}'s Thrax on the navmesh at {creature.Position}");
                    Assert.IsLessThanOrEqualTo((float)Pressure.MarkerRadius, Vector2.Distance(new((float)at.X, (float)at.Z), new(creature.Position.X, creature.Position.Z)),
                        $"{poolId}'s Thrax inside its marker");
                }
            }
            Spawn(thunderhead, N.JuroazPool);
            Kill(harness, thunderhead, N.Juroaz);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Pressure.MissionId, Pressure.Eliminate), "Juroaz is not one of the twelve");

            var completed = 0;
            var completeable = 0;
            for (var kill = 1; kill <= Pressure.Kills + 1; kill++)
            {
                if (kill == 6)
                {
                    WildernessRanjaGorgeTests.Reload(harness);
                    harness.Drain();
                }
                if (kill <= Pressure.Kills)
                    Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Pressure.MissionId, Pressure.Eliminate), $"open before kill {kill}");
                if (!Alive(thunderhead).Any(creature => creature.DbId == N.Thrax && creature.Npc == null))
                    Respawn(thunderhead, pools);
                Kill(harness, thunderhead, N.Thrax);
                var drained = harness.Drain();
                completed += drained.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Pressure.MissionId);
                completeable += drained.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Pressure.MissionId && packet.IsCompleteable);
            }
            Assert.AreEqual((MissionObjectiveState.Completed, 1, 1), (Objective(harness, Pressure.MissionId, Pressure.Eliminate), completed, completeable), "twelve, once");

            FullBagWaits(harness, dempster, Pressure.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, dempster, Pressure.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, dempster, Pressure.MissionId, 0, Pressure.Experience, Pressure.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the weapon chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, dempster, Pressure.MissionId), "done once");
        }

        /// <summary>
        /// Showing Off: after Feeling Pressure, Howry's, with its four rewards (Get Out and Stay Out not yet); Juroaz alone in his
        /// pool west of E-104, on the navmesh inside his marker, hostile; a Thrax is not Juroaz; his kill makes it done once; a
        /// reload keeps it; a full bag waits, a failed save pays nothing; Howry pays the armour chosen; it is not offered again.
        /// </summary>
        [TestMethod]
        public void ShowingOffKillsJuroaz()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId, Pressure.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var howry = Npc(thunderhead, N.Howry);
            var offer = WildernessRanjaGorgeTests.Offer(harness, howry, ShowingOff.MissionId);
            CollectionAssert.AreEquivalent(new[] { ShowingOff.HazmatHelmet, ShowingOff.MotorAssistHelmet, ShowingOff.MechVest, ShowingOff.ReflectiveHelmet },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, howry, GetOut.MissionId), "Get Out and Stay Out after Spy On Something too");
            Accept(harness, howry, ShowingOff.MissionId);

            Spawn(thunderhead, N.JuroazPool);
            var juroaz = Alive(thunderhead).Single(creature => creature.DbId == N.Juroaz);
            Assert.IsTrue(thunderhead.NavMesh.IsOnMesh(juroaz.Position), $"Juroaz on the navmesh at {juroaz.Position}");
            Assert.IsLessThanOrEqualTo((float)ShowingOff.MarkerRadius, Vector2.Distance(new((float)N.JuroazAt.X, (float)N.JuroazAt.Z), new(juroaz.Position.X, juroaz.Position.Z)));
            Assert.AreEqual(TargetCategory.Hostile, CreatureManager.Instance.LoadedCreatures[N.Juroaz].TargetCategory, "Juroaz is hostile");

            Spawn(thunderhead, N.ThraxPools[0].Pool);
            Kill(harness, thunderhead, N.Thrax);
            harness.Drain();
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, ShowingOff.MissionId, ShowingOff.Kill), "a Thrax is not Juroaz");
            Kill(harness, thunderhead, N.Juroaz);
            var packets = harness.Drain();
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == ShowingOff.MissionId && packet.IsCompleteable), "Juroaz, once");
            WildernessRanjaGorgeTests.Reload(harness);
            Assert.IsTrue(harness.Client.Player.Missions[ShowingOff.MissionId].Completeable, "kept at a reload");

            FullBagWaits(harness, howry, ShowingOff.MissionId, 2, GearFiller);
            FailedTurnInPaysNothing(harness, howry, ShowingOff.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, howry, ShowingOff.MissionId, 2, ShowingOff.Experience, ShowingOff.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the armour chosen");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, howry, ShowingOff.MissionId), "done once");
        }

        /// <summary>
        /// Feeling Pressure abandoned at five kills: the count goes with it; offered again by Dempster, taken again it starts at 0,
        /// and the next Thrax counts 1.
        /// </summary>
        [TestMethod]
        public void FeelingPressureAbandonedStartsAtNoKills()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var dempster = Npc(thunderhead, N.Dempster);
            Accept(harness, dempster, Pressure.MissionId);
            var pools = N.ThraxPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools);
            for (var kill = 0; kill < 5; kill++)
                Kill(harness, thunderhead, N.Thrax);
            harness.Drain();
            Assert.AreEqual(5U, Kills(harness, Pressure.MissionId, Pressure.Eliminate), "five before the abandon");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Pressure.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.IsFalse(harness.Client.Player.Missions.ContainsKey(Pressure.MissionId) &&
                harness.Client.Player.Missions[Pressure.MissionId].State == MissionState.Active, "gone from the log");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, dempster, Pressure.MissionId), "offered again");
            Accept(harness, dempster, Pressure.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, 0U), (Objective(harness, Pressure.MissionId, Pressure.Eliminate),
                Kills(harness, Pressure.MissionId, Pressure.Eliminate)), "taken again: no kills");
            Kill(harness, thunderhead, N.Thrax);
            harness.Drain();
            Assert.AreEqual(1U, Kills(harness, Pressure.MissionId, Pressure.Eliminate), "the next Thrax counts 1");
        }

        /// <summary>
        /// Showing Off abandoned with Juroaz alive: offered again by Howry; taken again, Juroaz's kill makes it done once.
        /// </summary>
        [TestMethod]
        public void ShowingOffAbandonedIsTakenAgain()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId, Pressure.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var howry = Npc(thunderhead, N.Howry);
            Accept(harness, howry, ShowingOff.MissionId);
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, ShowingOff.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, howry, ShowingOff.MissionId), "offered again");
            Accept(harness, howry, ShowingOff.MissionId);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, ShowingOff.MissionId, ShowingOff.Kill), "Juroaz to kill again");
            Spawn(thunderhead, N.JuroazPool);
            Kill(harness, thunderhead, N.Juroaz);
            var packets = harness.Drain();
            Assert.AreEqual(1, packets.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == ShowingOff.MissionId && packet.IsCompleteable), "Juroaz, once");
        }

        /// <summary>
        /// Get Out and Stay Out: a reload on Ligo Thunderhead keeps it active; abandoned, Howry offers it again; taken again, its
        /// marker is on Ashen Desert and Karter's talk there makes it done.
        /// </summary>
        [TestMethod]
        public void GetOutAndStayOutSurvivesAReloadAndAnAbandon()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId, Pressure.MissionId, ShowingOff.MissionId, Spy.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var howry = Npc(thunderhead, N.Howry);
            Accept(harness, howry, GetOut.MissionId);
            WildernessRanjaGorgeTests.Reload(harness);
            harness.Drain();
            Assert.AreEqual((MissionState.Active, MissionObjectiveState.Incomplete),
                (harness.Client.Player.Missions[GetOut.MissionId].State, Objective(harness, GetOut.MissionId, GetOut.Report)), "kept at a reload");

            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, GetOut.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.IsTrue(PlateauRetreadCampTests.Offers(harness, howry, GetOut.MissionId), "offered again");
            Accept(harness, howry, GetOut.MissionId);
            var desert = AshenLeadInsTests.EnterAshen(harness);
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[GetOut.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.AreEqual(N.AshenDesert, marker.MapContextId, "the marker on Ashen Desert");
            Talk(harness, Npc(desert, N.Karter), GetOut.MissionId, GetOut.Report);
            Assert.IsTrue(harness.Client.Player.Missions[GetOut.MissionId].Completeable, "done after the abandon");
        }

        /// <summary>
        /// Fix A, the squad credit (patch notes of 13 November 2007: the whole group gets the kills): with a second member of the
        /// player's squad on 1564, a Thrax killed by the player counts for the member too (10 m off, within 200 m of the kill:
        /// NearbyParty); a Thrax killed while the member stands 250 m off counts for the player only; a member out of the squad
        /// gets nothing.
        /// </summary>
        [TestMethod]
        public void TheSquadSharesFeelingPressuresKills()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var dempster = Npc(thunderhead, N.Dempster);
            Accept(harness, dempster, Pressure.MissionId);
            using var mate = new SquadMate(harness, thunderhead, dempster, Pressure.MissionId, new[] { Babysitting.MissionId });
            var pools = N.ThraxPools.Select(pool => pool.Pool).ToArray();
            Spawn(thunderhead, pools);

            var thrax = Alive(thunderhead).First(creature => creature.DbId == N.Thrax && creature.Npc == null);
            mate.Beside(thrax.Position + new Vector3(0, 0, 10));
            KillAndDeliver(harness, thunderhead, N.Thrax, mate.Client);
            Assert.AreEqual((1U, 1U), (Kills(harness, Pressure.MissionId, Pressure.Eliminate), mate.Kills(Pressure.MissionId, Pressure.Eliminate)),
                "one Thrax: both count it");

            thrax = Alive(thunderhead).First(creature => creature.DbId == N.Thrax && creature.Npc == null);
            mate.Beside(thrax.Position + new Vector3(0, 0, 250));
            KillAndDeliver(harness, thunderhead, N.Thrax, mate.Client);
            Assert.AreEqual((2U, 1U), (Kills(harness, Pressure.MissionId, Pressure.Eliminate), mate.Kills(Pressure.MissionId, Pressure.Eliminate)),
                "250 m off: the member does not count it");

            mate.Leave();
            thrax = Alive(thunderhead).First(creature => creature.DbId == N.Thrax && creature.Npc == null);
            mate.Beside(thrax.Position + new Vector3(0, 0, 10));
            KillAndDeliver(harness, thunderhead, N.Thrax, mate.Client);
            Assert.AreEqual((3U, 1U), (Kills(harness, Pressure.MissionId, Pressure.Eliminate), mate.Kills(Pressure.MissionId, Pressure.Eliminate)),
                "out of the squad: nothing for the member");
        }

        /// <summary>Fix A for Showing Off: Juroaz killed by the player completes the squad member's 1565 too (10 m off).</summary>
        [TestMethod]
        public void TheSquadSharesJuroazsKill()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId, Pressure.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var howry = Npc(thunderhead, N.Howry);
            Accept(harness, howry, ShowingOff.MissionId);
            using var mate = new SquadMate(harness, thunderhead, howry, ShowingOff.MissionId, new[] { Babysitting.MissionId, Pressure.MissionId });
            Spawn(thunderhead, N.JuroazPool);
            var juroaz = Alive(thunderhead).Single(creature => creature.DbId == N.Juroaz);
            mate.Beside(juroaz.Position + new Vector3(0, 0, 10));
            KillAndDeliver(harness, thunderhead, N.Juroaz, mate.Client);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Completed),
                (Objective(harness, ShowingOff.MissionId, ShowingOff.Kill), mate.Of(ShowingOff.MissionId, ShowingOff.Kill)), "Juroaz: both");
            Assert.IsTrue(mate.Client.Player.Missions[ShowingOff.MissionId].Completeable, "the member's done too");
        }

        /// <summary>The count on a kill objective's counter 0 (none yet: 0).</summary>
        private static uint Kills(WildernessRuntimeTestHarness harness, uint mission, uint objective) =>
            harness.Client.Player.Missions[mission].Objectives[objective].Counters.GetValueOrDefault(0U);

        /// <summary>The player kills a <paramref name="kind"/>; the squad credit is delivered to <paramref name="member"/> too.</summary>
        internal static void KillAndDeliver(WildernessRuntimeTestHarness harness, MapChannel map, uint kind, Client member)
        {
            var at = member.Player.Position;
            Kill(harness, map, kind);
            member.SetWorldPosition(at, 0);     // Kill moved only the player; the member keeps its place
            harness.Manager.Credit.Deliver(member);
            harness.Manager.Credit.Deliver(harness.Client);
            E.Tick(harness, map, 250);
            harness.Drain();
        }

        /// <summary>
        /// A second member of the player's squad on Ligo Thunderhead (as AshenIndraFacilityTests.SquadMate): alive, with
        /// <c>done</c> in its history, on <c>mission</c> taken from <c>giver</c>. Disposed: out of the squad and off the map.
        /// </summary>
        internal sealed class SquadMate : IDisposable
        {
            private readonly WildernessRuntimeTestHarness _harness;
            private readonly MapChannel _map;
            private readonly uint _partyId;
            internal Client Client { get; }

            internal SquadMate(WildernessRuntimeTestHarness harness, MapChannel map, Creature giver, uint mission, uint[] done)
            {
                (_harness, _map) = (harness, map);
                var member = Client = harness.Context.CreateAdditionalClient(2, manager: harness.Manager);
                // The stats a share of a kill's experience updates (as AshenIndraFacilityTests.SquadMate).
                foreach (var attribute in new[] { Attributes.Body, Attributes.Mind, Attributes.Spirit, Attributes.Chi, Attributes.Aware, Attributes.Speed, Attributes.Regen })
                    member.Player.Attributes[attribute] = new ActorAttributes(attribute, 10, 10, 10, 0, 0);
                member.Player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, 1000, 1000, 1000, 0, 0);
                member.Player.Attributes[Attributes.Armor] = new ActorAttributes(Attributes.Armor, 100, 100, 100, 0, 0);
                member.Player.Attributes[Attributes.Power] = new ActorAttributes(Attributes.Power, 50, 50, 50, 0, 0);
                _partyId = PartyManager.Instance.GetPartyId;
                PartyManager.Instance.Parties.Add(_partyId, new Party(_partyId, harness.Client.AccountEntry.Id, new List<PartyMember> { new(harness.Client), new(member) })
                {
                    LootMethod = PartyLootMethod.FreeForAll, LootThreshold = PartyLootThreshold.Prototype
                });
                harness.Client.Player.PartyId = _partyId;
                member.Player.PartyId = _partyId;
                CellManager.Instance.RemoveFromWorld(member);
                member.Player.MapChannel?.ClientList.Remove(member);
                member.Player.MapChannel = map;
                member.Player.RuntimeMapChannel = map;
                member.Player.MapContextId = map.MapInfo.MapContextId;
                map.ClientList.Add(member);
                member.SetWorldPosition(giver.Position + new Vector3(0, 0, 1), 0);
                CellManager.Instance.AddToWorld(member);
                lock (Server.Clients)
                    Server.Clients.Add(member);
                Seed(done);
                Accept(giver, mission);
            }

            internal void Seed(params uint[] done)
            {
                using (var unit = _harness.CreateChar())
                    unit.ExecuteTransaction(() =>
                    {
                        foreach (var history in done)
                            unit.CharacterMissions.Runtime.Add(new CharacterMissionHistoryEntry
                            {
                                CharacterId = Client.Player.Id,
                                MissionId = history,
                                AssignmentId = Guid.NewGuid().ToString("N"),
                                AssignmentGeneration = 1,
                                ContentRevision = ThunderheadMissionDataV1.Revision,
                                CompletedAtUtc = _harness.UtcNow,
                                RewardedAtUtc = _harness.UtcNow,
                                Outcome = (uint)MissionState.Completed,
                                Rewarded = true
                            });
                    });
                using var reader = _harness.CreateChar();
                MissionJournalAdapter.ApplyHistory(Client.Player, reader.CharacterMissions.Runtime.History(Client.Player.Id));
            }

            internal void Accept(Creature giver, uint mission)
            {
                Beside(giver.Position + new Vector3(0, 0, 1));
                Assert.IsTrue(_harness.Manager.AcceptOfferedMission(Client, giver.EntityId, mission), $"the member takes {mission}");
                _harness.Drain();
            }

            internal void Beside(Vector3 at)
            {
                Client.SetWorldPosition(at, 0);
                _harness.Drain();
            }

            internal uint Kills(uint mission, uint objective) => Client.Player.Missions[mission].Objectives[objective].Counters.GetValueOrDefault(0U);

            internal MissionObjectiveState Of(uint mission, uint objective) => Client.Player.Missions[mission].Objectives[objective].State;

            /// <summary>Templates of <paramref name="template"/> the member holds.</summary>
            internal uint Held(uint template) => AshenIndraFacilityTests.HeldBy(_harness, Client, template);

            /// <summary>The member's own living scene creature of <paramref name="role"/> (of his run of <paramref name="mission"/>).</summary>
            internal Creature SceneCreature(uint mission, string role)
            {
                using var unit = _harness.CreateChar();
                var runs = unit.CharacterMissions.Runtime.Scenes(Client.Player.Id, mission).Select(scene => scene.RunId).ToHashSet();
                return MarshesPaludosTests.Alive(_map).SingleOrDefault(creature => creature.SpawnPool?.SceneActorRole == role &&
                    runs.Contains(creature.SpawnPool.SceneRunId));
            }

            /// <summary>Out of the squad (still on the map).</summary>
            internal void Leave()
            {
                PartyManager.Instance.Parties[_partyId].Members.RemoveAll(entry => entry.EntityId == Client.Player.EntityId);
                Client.Player.PartyId = 0;
            }

            public void Dispose()
            {
                _harness.Manager.Scenes.Detach(Client, _map);
                lock (Server.Clients)
                    Server.Clients.Remove(Client);
                Client.Player.PartyId = 0;
                _harness.Client.Player.PartyId = 0;
                PartyManager.Instance.Parties.Remove(_partyId);
                PartyManager.Instance.FreePartyId(_partyId);
                CellManager.Instance.RemoveFromWorld(Client);
                _map.ClientList.Remove(Client);
            }
        }

        /// <summary>
        /// Spy On Something: after Babysitting, Howry's; no room, no accept and no blanks; four blanks at the accept (no room for a
        /// data disc: a use swaps nothing) and the player's own four monitors (the client's class, names and use argument) on
        /// the ground; an abandon takes blanks and monitors; taken again, the monitors used in the order N, L, O, M each take one blank, give their letter's data
        /// disc, turn on and close, and complete their letter's objective and one of 2's four; a used monitor gives nothing
        /// again; a reload keeps it; the fourth makes it done once; Howry takes the discs and pays.
        /// </summary>
        [TestMethod]
        public void SpyOnSomethingSwapsTheFourDiscs()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var howry = Npc(thunderhead, N.Howry);
            var offer = WildernessRanjaGorgeTests.Offer(harness, howry, Spy.MissionId);
            CollectionAssert.AreEquivalent(new[] { Spy.MechVest, Spy.StealthBoots, Spy.HazmatVest, Spy.ReflectiveGloves },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());

            WildernessAliaBranchesTests.FillCategory(harness, MissionItemFiller, 50);
            harness.MoveTo(howry.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.AcceptOfferedMission(harness.Client, howry.EntityId, Spy.MissionId), "no room for the blanks");
            harness.Manager.Scenes.Tick(thunderhead);
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), "none given");
            Assert.IsFalse(thunderhead.DynamicObjects.Any(obj => obj.SceneMissionId == Spy.MissionId && obj.IsInWorld), "no monitor");
            WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);

            Accept(harness, howry, Spy.MissionId);
            Assert.AreEqual(Spy.Monitors, WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), "four blanks at the accept");
            var monitors = Monitors(harness, thunderhead);
            // The bag still full but for the blanks: no room for a data disc, and the use leaves blank, disc and monitor as they were.
            Swap(harness, thunderhead, monitors[0]);
            Assert.AreEqual((Spy.Monitors, 0U), (WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), WildernessRanjaGorgeTests.Held(harness, Spy.Discs[0].Template)),
                "no room: nothing swapped");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Spy.MissionId, Spy.Discs[0].Objective), "no room: L still open");
            monitors = Monitors(harness, thunderhead);
            for (var slot = 0; slot < Spy.Discs.Length + 1; slot++)
                WildernessAliaBranchesTests.FreeOneSlot(harness, MissionItemFiller);
            Swap(harness, thunderhead, monitors[0]);
            Assert.AreEqual((Spy.Monitors - 1, 1U), (WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), WildernessRanjaGorgeTests.Held(harness, Spy.Discs[0].Template)), "L swapped");
            Assert.IsTrue(harness.Manager.TryAbandon(harness.Client, Spy.MissionId));
            harness.Manager.Scenes.Tick(thunderhead);
            harness.Drain();
            Assert.AreEqual((0U, 0U), (WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), WildernessRanjaGorgeTests.Held(harness, Spy.Discs[0].Template)),
                "blanks and discs go with the abandon");
            Assert.IsFalse(thunderhead.DynamicObjects.Any(obj => obj.SceneMissionId == Spy.MissionId && obj.IsInWorld), "the monitors go with the abandon");

            Accept(harness, howry, Spy.MissionId);
            Assert.IsEmpty(Topics(harness, howry, Spy.MissionId), "Howry hears no objective");
            var snapshot = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Spy.MissionId].ObjectivesList;
            foreach (var disc in Spy.Discs)
            {
                var marker = snapshot.Single(objective => objective.ObjectiveId == disc.Objective).IndicatorList.Single();
                Assert.IsLessThan(0.1f, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(disc.At.X, disc.At.Z)), $"{disc.Letter}'s marker on its monitor");
            }
            monitors = Monitors(harness, thunderhead);
            var log = new List<object>();
            var done = new List<int>();
            foreach (var index in new[] { 2, 0, 3, 1 })
            {
                var disc = Spy.Discs[index];
                var monitor = monitors[index];
                harness.MoveTo(monitor.Position + new Vector3(0, 0, 1));
                harness.Drain();
                Use(harness, thunderhead, monitor, 1, recovers: true);
                var packets = harness.Drain().Cast<object>().Concat(E.Tick(harness, thunderhead, 250)).ToList();
                log.AddRange(packets);
                done.Add(index);
                Assert.AreEqual(Spy.Monitors - (uint)done.Count, WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), $"{disc.Letter} takes one blank");
                Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, disc.Template), $"{disc.Letter}'s data disc");
                Assert.AreEqual(((UseObjectState)Spy.OnState, false), (monitor.StateId, monitor.IsEnabled), $"{disc.Letter} on and closed");
                Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Spy.MissionId && packet.ObjectiveId == disc.Objective),
                    $"{disc.Letter}: its objective, once");
                Assert.AreEqual(done.Count, Spy.Discs.Count(other => Objective(harness, Spy.MissionId, other.Objective) == MissionObjectiveState.Completed), $"{disc.Letter}: only its own");
                if (index == 2)
                {
                    TryUse(harness, thunderhead, monitor);
                    Assert.AreEqual((Spy.Monitors - 1, 1U), (WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), WildernessRanjaGorgeTests.Held(harness, disc.Template)),
                        "a used monitor gives nothing again");
                    MarshesPreoDasTests.ReloadAndRecover(harness, thunderhead);
                    Assert.AreEqual((Spy.Monitors - 1, 1U), (WildernessRanjaGorgeTests.Held(harness, Spy.BlankTemplate), WildernessRanjaGorgeTests.Held(harness, disc.Template)), "kept at a reload");
                    monitors = Monitors(harness, thunderhead, done: new[] { 2 });
                }
                if (done.Count < Spy.Discs.Length)
                    Assert.IsFalse(harness.Client.Player.Missions[Spy.MissionId].Completeable, $"{done.Count} of 4: not done");
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Spy.MissionId, Spy.Replace), "four replaced");
            Assert.IsTrue(harness.Client.Player.Missions[Spy.MissionId].Completeable);
            Assert.AreEqual(1, log.OfType<MissionCompleteablePacket>().Count(packet => packet.MissionId == Spy.MissionId && packet.IsCompleteable), "MissionCompleteable once");

            FullBagWaits(harness, howry, Spy.MissionId, 3, GearFiller);
            FailedTurnInPaysNothing(harness, howry, Spy.MissionId, 3);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, howry, Spy.MissionId, 3, Spy.Experience, Spy.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[3].ItemTemplateId), "the armour chosen");
            foreach (var disc in Spy.Discs)
                Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, disc.Template), $"Howry takes {disc.Letter}'s disc");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, howry, Spy.MissionId), "done once");
        }

        /// <summary>
        /// Get Out and Stay Out: after Showing Off and Spy On Something, Howry's (on Ligo Thunderhead); Karter (Ashen Desert,
        /// the client's package 1413) hears its one talk, with the marker on her map; she pays the stack chosen.
        /// </summary>
        [TestMethod]
        public void GetOutAndStayOutReportsToKarterOnAshenDesert()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Babysitting.MissionId, Pressure.MissionId, ShowingOff.MissionId);
            var thunderhead = EnterThunderhead(harness);
            var howry = Npc(thunderhead, N.Howry);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, howry, GetOut.MissionId), "not before Spy On Something");
            SeedCompleted(harness, Spy.MissionId);
            var offer = WildernessRanjaGorgeTests.Offer(harness, howry, GetOut.MissionId);
            CollectionAssert.AreEquivalent(new[] { GetOut.ConcussionGrenade, GetOut.BasicMedPack, GetOut.FragGrenade, GetOut.EmpBomb },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, howry, GetOut.MissionId);
            Assert.IsEmpty(Topics(harness, howry, GetOut.MissionId), "Howry hears no objective");

            var desert = AshenLeadInsTests.EnterAshen(harness);
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[GetOut.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.AreEqual(N.AshenDesert, marker.MapContextId, "the marker on Ashen Desert");
            var karter = Npc(desert, N.Karter);
            Assert.AreEqual(N.KarterPackage, karter.Npc.NpcPackageId, "Karter's package");
            Assert.IsLessThan((float)GetOut.MarkerRadius, Vector2.Distance(new(marker.Position.X, marker.Position.Z), new(karter.Position.X, karter.Position.Z)), "the marker at Karter");
            Talk(harness, karter, GetOut.MissionId, GetOut.Report);
            Assert.IsTrue(harness.Client.Player.Missions[GetOut.MissionId].Completeable);
            FullBagWaits(harness, karter, GetOut.MissionId, 3, ConsumableFiller);
            FailedTurnInPaysNothing(harness, karter, GetOut.MissionId, 3);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, karter, GetOut.MissionId, 3, GetOut.Experience, GetOut.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == GetOut.MissionId), "MissionRewarded once");
            Assert.IsGreaterThanOrEqualTo(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[3].ItemTemplateId), "the stack chosen");
        }

        /// <summary>The four monitors: the player's own, the client's class 9478 named 182-185, use argument 1, at their places on the ground; off and open (or, for <paramref name="done"/>, on and closed).</summary>
        private static DynamicObject[] Monitors(WildernessRuntimeTestHarness harness, MapChannel map, int[] done = null)
        {
            harness.Manager.Scenes.Tick(map);
            var monitors = new DynamicObject[Spy.Discs.Length];
            for (var index = 0; index < monitors.Length; index++)
            {
                var disc = Spy.Discs[index];
                var isDone = done?.Contains(index) == true;
                var monitor = map.DynamicObjects.Single(obj => obj.SceneMissionId == Spy.MissionId && obj.SceneActorRole == Spy.MonitorRole(disc.Letter) && obj.IsInWorld);
                Assert.AreEqual((9478U, 182U + (uint)index, new Vector3(disc.At.X, disc.At.Y, disc.At.Z), 1U),
                    ((uint)monitor.EntityClassId, monitor.NameOverrideId, monitor.Position, monitor.MissionUseAction.ActionArgId), $"monitor {disc.Letter}");
                Assert.AreEqual((isDone ? (UseObjectState)Spy.OnState : (UseObjectState)Spy.OffState, !isDone), (monitor.StateId, monitor.IsEnabled), $"monitor {disc.Letter} state");
                Assert.AreEqual(harness.Client.Player.Id, monitor.SceneOwnerCharacterId, "the player's own");
                AssertOnGround(map, monitor.Position, monitor.SceneActorRole);
                monitors[index] = monitor;
            }
            return monitors;
        }

        private static void Swap(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject monitor)
        {
            harness.MoveTo(monitor.Position + new Vector3(0, 0, 1));
            harness.Drain();
            Use(harness, map, monitor, 1, recovers: true);
            E.Tick(harness, map, 250);
            harness.Drain();
        }

        /// <summary>A use the server may refuse at once or after its recovery (as AshenMurkyWatersTests): the caller checks that nothing came of it.</summary>
        private static void TryUse(WildernessRuntimeTestHarness harness, MapChannel map, DynamicObject obj)
        {
            harness.MoveTo(obj.Position + new Vector3(0, 0, 1));
            harness.Drain();
            var count = map.PerformRecovery.Count;
            harness.Objects.RequestUseObjectPacket(harness.Client, new Rasa.Packets.MapChannel.Client.RequestUseObjectPacket
            {
                EntityId = obj.EntityId, ActionId = ActionId.UseObject, ActionArgId = obj.MissionUseAction.ActionArgId
            });
            if (map.PerformRecovery.Count > count)
            {
                var recovery = map.PerformRecovery.Last();
                map.PerformRecovery.Remove(recovery);
                ActorActionManager.Instance.PerformRecovery(map, recovery);
            }
            E.Tick(harness, map, 250);
            harness.Drain();
        }

        /// <summary>Completed Thunderhead missions in the character's history (as AshenRuntime.SeedCompleted), then a reload.</summary>
        internal static void SeedCompleted(WildernessRuntimeTestHarness harness, params uint[] completed)
        {
            using (var unit = harness.CreateChar())
                unit.ExecuteTransaction(() =>
                {
                    foreach (var mission in completed)
                        unit.CharacterMissions.Runtime.Add(new CharacterMissionHistoryEntry
                        {
                            CharacterId = harness.Client.Player.Id,
                            MissionId = mission,
                            AssignmentId = Guid.NewGuid().ToString("N"),
                            AssignmentGeneration = 1,
                            ContentRevision = ThunderheadMissionDataV1.Revision,
                            CompletedAtUtc = harness.UtcNow,
                            RewardedAtUtc = harness.UtcNow,
                            Outcome = (uint)MissionState.Completed,
                            Rewarded = true
                        });
                });
            AshenRuntime.Reload(harness);
        }

        /// <summary>Ligo Thunderhead as the server loads it (as AshenLeadInsTests.EnterAshen), the player at <paramref name="at"/> (E-104's waypoint).</summary>
        internal static MapChannel EnterThunderhead(WildernessRuntimeTestHarness harness, Vector3? at = null)
        {
            var map = harness.Maps.MapChannelArray.TryGetValue(ThunderheadMissionDataV1.MapContextId, out var loaded)
                ? loaded
                : PlateauInstanceMaps.LoadMap(harness, ThunderheadMissionDataV1.MapContextId);
            var client = harness.Client;
            CellManager.Instance.RemoveFromWorld(client);
            client.Player.MapChannel.ClientList.Remove(client);
            client.Player.MapChannel = map;
            client.Player.RuntimeMapChannel = map;
            client.Player.MapContextId = ThunderheadMissionDataV1.MapContextId;
            map.ClientList.Add(client);
            harness.MoveTo(at ?? SubstationWaypoint);
            CellManager.Instance.AddToWorld(client);
            harness.Drain();
            return map;
        }
    }
}
