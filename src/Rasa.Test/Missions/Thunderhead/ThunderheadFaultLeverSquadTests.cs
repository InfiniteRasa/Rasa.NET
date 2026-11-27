using System;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Services.Preloader.Missions.Thunderhead;
using Rasa.Structures;
using Rasa.Structures.Char;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Thunderhead
{
    using static MarshesPaludosTests;
    using N = ThunderheadFaultLeverNpcsV1;
    using Wrench = ThunderheadWrenchInTheGearsV1;
    using Elim = ThunderheadProcessOfEliminationV1;
    using Proof = ThunderheadProofOfAssuranceV1;
    using P = MarshesPreoDasTests;
    using QT = ThunderheadQuassoTests;
    using R = ThunderheadRivasaTests;
    using FL = ThunderheadFaultLeverTests;
    using Mate = ThunderheadRivasaSquadTests.RivasaMate;

    /// <summary>
    /// Thunderhead set 9 in a squad's copy of the Fault Lever (as ThunderheadRivasaSquadTests): a member's kills and scene events
    /// count for every member of the squad on the copy who has the mission (GroupCreditService.SharedInSquadInstance). A member
    /// who takes a mission late, or was off the copy while the other played, must still be able to finish it with their own
    /// play: Proof of Assurance's tally is open from the accept (as its 1), Zlinar's key drops for each member whose 6 is open
    /// and he comes back on his own respawn time for a late member.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class ThunderheadFaultLeverSquadTests
    {
        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Proof of Assurance, a late accept: the player kills the player's four (the player's 1 done); the mate takes 1766 only now:
        /// the mate's 1 and tally open, nothing counted, the mate's own four at the end cap and the mate's own Danners in the room.
        /// The mate kills them: the mate's 1 done, the mate's Danners in the North station; the mate by him, at the control room,
        /// the reliquary and the explosive: to be radioed in.
        /// </summary>
        [TestMethod]
        public void ProofOfAssuranceLateMemberFinishesWithTheirOwnBane()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            FL.AtLevel(harness, 47);
            ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
            var copy = FL.IntoFaultLever(harness);
            FL.TakeByRadio(harness, Proof.MissionId);
            using var mate = new Mate(harness, copy, FL.At(N.ArrivalAt));
            Ready(harness, mate, Wrench.MissionId);
            KillThePlayersBane(harness, copy, mate);

            TakeByRadio(harness, mate, copy, Proof.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (mate.Of(Proof.MissionId, Proof.KeepClear), mate.Of(Proof.MissionId, Proof.Tally), mate.Of(Proof.MissionId, Proof.GuardDanners)), "the late mate: 1 and the tally open");
            Assert.IsNotNull(mate.SceneCreature(Proof.MissionId, Proof.DannersRole), "the mate's own Danners in the room");
            MateFinishesProof(harness, copy, mate);
        }

        /// <summary>
        /// Proof of Assurance, a member off the copy: both take 1766; the mate leaves; the player kills the player's four (the
        /// mate's 1 untouched); back, the mate's own four and Danners finish the mate's 1766.
        /// </summary>
        [TestMethod]
        public void ProofOfAssuranceMemberOffTheCopyFinishesWithTheirOwnBane()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            FL.AtLevel(harness, 47);
            ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
            var copy = FL.IntoFaultLever(harness);
            FL.TakeByRadio(harness, Proof.MissionId);
            using var mate = new Mate(harness, copy, FL.At(N.ArrivalAt));
            Ready(harness, mate, Wrench.MissionId);
            TakeByRadio(harness, mate, copy, Proof.MissionId);

            mate.OffTheCopy();
            KillThePlayersBane(harness, copy, mate);
            mate.BackInTheCopy(FL.At(N.ArrivalAt));
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Incomplete),
                (mate.Of(Proof.MissionId, Proof.KeepClear), mate.Of(Proof.MissionId, Proof.Tally)), "off the copy: the mate's 1 untouched");
            MateFinishesProof(harness, copy, mate);
        }

        /// <summary>
        /// Proof of Assurance together: the player's four count for both (both 1 done, both Danners go north); the mate's own four
        /// still stand (killed, nothing more counts); the mate goes on alone.
        /// </summary>
        [TestMethod]
        public void ProofOfAssuranceTogetherCountsForBoth()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            FL.AtLevel(harness, 47);
            ThunderheadSubstationTests.SeedCompleted(harness, Wrench.MissionId);
            var copy = FL.IntoFaultLever(harness);
            FL.TakeByRadio(harness, Proof.MissionId);
            using var mate = new Mate(harness, copy, FL.At(N.ArrivalAt));
            Ready(harness, mate, Wrench.MissionId);
            TakeByRadio(harness, mate, copy, Proof.MissionId);
            KillThePlayersBane(harness, copy, mate);
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete),
                (mate.Of(Proof.MissionId, Proof.KeepClear), mate.Of(Proof.MissionId, Proof.GuardDanners)), "the player's four: the mate's 1 done, 2 open");
            Assert.IsNotNull(mate.SceneCreature(Proof.MissionId, Proof.DannersNorthRole), "the mate's Danners in the North station");
            for (var index = 0; index < Proof.Wave.Length; index++)
                if (mate.SceneCreature(Proof.MissionId, Proof.BaneRole(index)) is { } bane)
                    mate.Kill(copy, bane);
            Assert.AreEqual(MissionObjectiveState.Completed, mate.Of(Proof.MissionId, Proof.KeepClear), "the mate's own four: nothing more");
            MateGoesNorth(harness, copy, mate);
        }

        /// <summary>
        /// Wrench in the Gears, a late member: the player at 6 kills Zlinar while the mate's 1764 is still at 2: one key, the
        /// player's. The mate plays 2-4; Zlinar is back on his own time (300 s, not the copy's 45 min); the mate's kill: the mate's
        /// key on the corpse.
        /// </summary>
        [TestMethod]
        public void WrenchInTheGearsZlinarComesBackForALateMember()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var thunderhead = ThunderheadSubstationTests.EnterThunderhead(harness, FL.At((651.1, 339.13, -493.6)) + new Vector3(0, 0, 2));
            FL.AtLevel(harness, 47);
            var darren = P.Giver(thunderhead, Wrench.Darren);
            Accept(harness, darren, Wrench.MissionId);
            var copy = FL.IntoFaultLever(harness);
            using var mate = new Mate(harness, copy, FL.At(N.ArrivalAt));
            Ready(harness, mate);
            ToTheTechnician(harness, copy, null);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Wrench.MissionId, Wrench.Technician), "the player's 6 open");

            // The mate takes 1764 at Darren (on Thunderhead) and comes back into the copy.
            mate.OffTheCopy();
            MateAtDarren(harness, mate, darren);
            mate.BackInTheCopy(FL.At(N.ArrivalAt));
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive), (mate.Of(Wrench.MissionId, Wrench.EnterWest), mate.Of(Wrench.MissionId, Wrench.Technician)), "the late mate: 2 open");

            QT.SpawnNear(harness, copy, N.ZlinarPool, N.ZlinarAt);
            mate.Beside(FL.At(N.ZlinarAt) + new Vector3(2, 0, 0));
            var loot = Kill(harness, copy, N.Zlinar);
            Assert.AreEqual(1, loot.LootItems.Count(item => item.ItemTemplateId == Wrench.YankeeTemplate), "one key: the player's (the mate's 6 waits)");
            Assert.AreEqual(harness.Client.Player.EntityId, loot.LootItems.Single(item => item.ItemTemplateId == Wrench.YankeeTemplate).ReservedFor, "the player's");

            ToTheTechnician(harness, copy, mate);
            Assert.AreEqual(MissionObjectiveState.Incomplete, mate.Of(Wrench.MissionId, Wrench.Technician), "the mate's 6 open");
            var entry = copy.SpawnPools.Single(candidate => candidate.DbId == N.ZlinarPool && candidate.SceneRunId == null);
            Assert.AreEqual(300_000L, entry.RespawnTime, "Zlinar's own respawn");
            QT.SpawnNear(harness, copy, N.ZlinarPool, N.ZlinarAt);
            var zlinar = P.Here(copy).First(creature => creature.DbId == N.Zlinar && creature.State != CharacterState.Dead);
            mate.Kill(copy, zlinar);
            var corpse = copy.LootDispensers.Values.Last(dispenser => dispenser.LootItems.Any(item => item.ItemTemplateId == Wrench.YankeeTemplate));
            Assert.IsTrue(corpse.LootItems.Any(item => item.ItemTemplateId == Wrench.YankeeTemplate && item.ReservedFor == mate.Client.Player.EntityId), "the mate's key");
        }

        /// <summary>
        /// Process of Elimination, a member off the copy: both take 1765; the mate leaves; the player's ten kills complete the
        /// player's 1, not the mate's; back, the mate's own ten complete the mate's 1.
        /// </summary>
        [TestMethod]
        public void ProcessOfEliminationMemberOffTheCopyFinishesWithTheirOwnKills()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            ThunderheadSubstationTests.EnterThunderhead(harness);
            FL.AtLevel(harness, 47);
            var copy = FL.IntoFaultLever(harness);
            FL.TakeByRadio(harness, Elim.MissionId);
            using var mate = new Mate(harness, copy, FL.At(N.ArrivalAt));
            Ready(harness, mate);
            TakeByRadio(harness, mate, copy, Elim.MissionId);
            mate.OffTheCopy();
            FL.KillAtta(harness, copy, (int)Elim.Kills);
            mate.BackInTheCopy(FL.At(N.ArrivalAt));
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (Objective(harness, Elim.MissionId, Elim.KillTheAtta), mate.Of(Elim.MissionId, Elim.KillTheAtta)),
                "the player's ten: the player's 1 done, the mate's open");
            var kinds = new[] { Elim.AttaSoldier, Elim.AttaHarvester, Elim.AttaGrub };
            var killed = 0;
            foreach (var pool in Elim.AttaPools)
            {
                var row = harness.World.SpawnPoolEntries.Single(candidate => candidate.Id == pool);
                if (!P.Here(copy).Any(creature => creature.SpawnPool?.DbId == pool && creature.State != CharacterState.Dead))
                    QT.SpawnNear(harness, copy, pool, (row.PosX, row.PosY, row.PosZ));
                foreach (var atta in P.Here(copy).Where(creature => creature.SpawnPool?.DbId == pool && kinds.Contains(creature.DbId) && creature.State != CharacterState.Dead).ToList())
                {
                    if (killed == (int)Elim.Kills)
                        break;
                    mate.Kill(copy, atta);
                    killed++;
                }
                if (killed == (int)Elim.Kills)
                    break;
            }
            Assert.AreEqual((int)Elim.Kills, killed, "the mate's ten");
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (mate.Of(Elim.MissionId, Elim.KillTheAtta), mate.Of(Elim.MissionId, Elim.FindTheRoom)), "the mate's own ten: 1 done, 2 open");
        }

        private static void KillThePlayersBane(WildernessRuntimeTestHarness harness, MapChannel copy, Mate mate)
        {
            for (var index = 0; index < Proof.Wave.Length; index++)
            {
                P.Kill(harness, copy, P.SceneCreature(harness, copy, Proof.MissionId, Proof.BaneRole(index)));
                mate.Settle(copy);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Proof.MissionId, Proof.KeepClear), "the player's four");
        }

        private static void MateFinishesProof(WildernessRuntimeTestHarness harness, MapChannel copy, Mate mate)
        {
            for (var index = 0; index < Proof.Wave.Length; index++)
            {
                var bane = mate.SceneCreature(Proof.MissionId, Proof.BaneRole(index));
                Assert.IsNotNull(bane, $"the mate's Bane {index + 1} stands");
                mate.Kill(copy, bane);
            }
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (mate.Of(Proof.MissionId, Proof.KeepClear), mate.Of(Proof.MissionId, Proof.GuardDanners)),
                "the mate's own four: 1 done, 2 open");
            Assert.IsNull(mate.SceneCreature(Proof.MissionId, Proof.DannersRole), "the mate's Danners gone from the room");
            MateGoesNorth(harness, copy, mate);
        }

        private static void MateGoesNorth(WildernessRuntimeTestHarness harness, MapChannel copy, Mate mate)
        {
            Assert.IsNotNull(mate.SceneCreature(Proof.MissionId, Proof.DannersNorthRole), "the mate's Danners in the North station");
            mate.WalkAlong(copy, R.Steps(Leg("the north pad to Danners north")));
            Assert.AreEqual(MissionObjectiveState.Completed, mate.Of(Proof.MissionId, Proof.MetDanners), "the mate by him: 4 done");
            mate.WalkAlong(copy, R.Steps(Leg("Danners north to the control room")));
            Assert.AreEqual((MissionObjectiveState.Completed, MissionObjectiveState.Incomplete), (mate.Of(Proof.MissionId, Proof.GuardDanners), mate.Of(Proof.MissionId, Proof.Interrupt)),
                "the mate at the control room: 2 done, 3 open");
            mate.Use(copy, mate.SceneObject(Proof.MissionId, Proof.ReliquaryRole), Proof.UseArgument);
            Assert.AreEqual(1U, mate.Held(Proof.BombTemplate), "the mate's bomb");
            mate.Use(copy, mate.SceneObject(Proof.MissionId, Proof.ExplosiveRole), Proof.UseArgument);
            Assert.AreEqual((MissionObjectiveState.Completed, true), (mate.Of(Proof.MissionId, Proof.Interrupt), mate.Client.Player.Missions[Proof.MissionId].Completeable),
                "the mate's generator: to be radioed in");
        }

        /// <summary>2-4 of Wrench in the Gears played by the player (<paramref name="mate"/> null) or by the mate.</summary>
        private static void ToTheTechnician(WildernessRuntimeTestHarness harness, MapChannel copy, Mate mate)
        {
            if (mate == null)
            {
                FL.Walk(harness, copy, "the west pad to the West entrance");
                foreach (var role in new[] { Wrench.CrateRole, Wrench.LockRole, Wrench.ConsoleARole })
                {
                    P.Use(harness, copy, P.SceneObject(harness, copy, Wrench.MissionId, role), Wrench.UseArgument);
                    P.Tick(harness, copy, 250);
                }
                return;
            }
            mate.WalkAlong(copy, R.Steps(Leg("the west pad to the West entrance")));
            foreach (var role in new[] { Wrench.CrateRole, Wrench.LockRole, Wrench.ConsoleARole })
                mate.Use(copy, mate.SceneObject(Wrench.MissionId, role), Wrench.UseArgument);
        }

        private static Vector3[] Leg(string label) => FL.Walks.Single(walk => walk.Label == label).Corners;

        /// <summary>The mate at level 47 with <paramref name="done"/> in the mate's history.</summary>
        private static void Ready(WildernessRuntimeTestHarness harness, Mate mate, params uint[] done)
        {
            using (var unit = harness.Context.CreateChar())
                unit.Characters.UpdateCharacterLevel(mate.Client.Player.Id, 47);
            mate.Client.Player.Level = 47;
            using (var unit = harness.CreateChar())
                unit.ExecuteTransaction(() =>
                {
                    foreach (var history in done)
                        unit.CharacterMissions.Runtime.Add(new CharacterMissionHistoryEntry
                        {
                            CharacterId = mate.Client.Player.Id,
                            MissionId = history,
                            AssignmentId = Guid.NewGuid().ToString("N"),
                            AssignmentGeneration = 1,
                            ContentRevision = ThunderheadMissionDataV1.Revision,
                            CompletedAtUtc = harness.UtcNow,
                            RewardedAtUtc = harness.UtcNow,
                            Outcome = (uint)MissionState.Completed,
                            Rewarded = true
                        });
                });
            using var reader = harness.CreateChar();
            MissionJournalAdapter.ApplyHistory(mate.Client.Player, reader.CharacterMissions.Runtime.History(mate.Client.Player.Id));
        }

        /// <summary>The mission offered to the mate on arrival and taken by radio.</summary>
        private static void TakeByRadio(WildernessRuntimeTestHarness harness, Mate mate, MapChannel copy, uint mission)
        {
            harness.Manager.OfferArrivalMissions(mate.Client);
            Assert.IsTrue(MissionTestContext.Drain(mate.Client).OfType<Rasa.Packets.Mission.Server.DispenseRadioMissionPacket>().Any(packet => packet.MissionId == mission), $"{mission} offered to the mate");
            Assert.IsTrue(harness.Manager.TryAcceptRadioMission(mate.Client, mission), $"the mate takes {mission} by radio");
            harness.Drain();
            mate.Settle(copy);
        }

        /// <summary>The mate takes 1764 at Darren on Ligo Thunderhead.</summary>
        private static void MateAtDarren(WildernessRuntimeTestHarness harness, Mate mate, Creature darren)
        {
            mate.Beside(darren.Position + new Vector3(0, 0, 1));
            Assert.IsTrue(harness.Manager.AcceptOfferedMission(mate.Client, darren.EntityId, Wrench.MissionId), "the mate takes 1764");
            harness.Drain();
        }
    }
}
