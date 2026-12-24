using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets.MapChannel.Client;
using Rasa.Packets.Mission.Server;
using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static AbyssRuntime;
    using static PlateauCampResistanceTests;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using FC = AshenFormalComplaintsTests;
    using D = AbyssDybukkarNpcsV1;
    using S = AbyssSectionFiveNpcsV1;
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;
    using Agent = AbyssDoubleAgentV1;
    using Recall = AbyssProductRecallV1;
    using Prototype = AbyssPrototypeV1;
    using Horror = AbyssChambersOfHorrorV1;
    using Strain = AbyssPenumbraStrainV1;
    using Looks = AbyssLooksIntoYouV1;

    /// <summary>
    /// Abyss set 6 played through on the harness (Abyss 2028 as the server loads it): Researcher Chambers by Ackroyd, the Berserk
    /// Thraxus Machina and Section Five's Super Soldier in Section Five's rooms; Ackroyd's Product Recall and Prototype,
    /// Chambers' Chambers Of Horror and The Penumbra Strain, and The Director's The Abyss Looks Into You (Perry's choice). The
    /// client's ids are pinned in AbyssMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssSectionFiveTests
    {
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)
        private const float SpreadLimit = 10f;

        /// <summary>Section Five's pad B (teleporter row 556, Ackroyd's side).</summary>
        private static readonly Vector3 SectionFiveB = new(-714.5703f, 544.5039f, -151.96094f);

        /// <summary>Penumbra's chain to Crisis In Section Five (1342) done.</summary>
        private static readonly uint[] ToCrisis = { 1319, 1333, 1432, 1334, 1515, 1524, 1337, 1530, 1509, 1510, 1514, 1342 };

        private static readonly uint[] MachinaPools = S.MachinaPools.Select(pool => pool.Pool).ToArray();

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Chambers by Ackroyd, on the ground, friendly, with no package, walked to from the pad. The five Machina pools' three
        /// each and the Super Soldier on the navmesh, near their points, out of the lava, each walked to from the pad.
        /// </summary>
        [TestMethod]
        public void TheSectionFiveRowsStandInTheirPlaces()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            harness.MoveTo(SectionFiveB);
            harness.Drain();
            var pad = abyss.NavMesh.Nearest(SectionFiveB) ?? SectionFiveB;
            var chambers = Npc(abyss, S.Chambers);
            Assert.IsLessThan(0.5f, Vector2.Distance(new(chambers.Position.X, chambers.Position.Z), new((float)S.ChambersAt.X, (float)S.ChambersAt.Z)), "Chambers at her place");
            AssertOnGround(abyss, chambers.Position, "Chambers");
            Assert.AreEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[chambers.DbId].TargetCategory, "Chambers friendly");
            Assert.IsTrue(abyss.NavMesh.FindPath(pad, chambers.Position, out var walked) != null && walked, "Chambers walked to from the pad");

            Spawn(abyss, MachinaPools.Append(S.SuperSoldier).ToArray());
            foreach (var (pool, kind, count, at) in S.MachinaPools.Select(pool => (pool.Pool, S.Berserk, (int)S.PoolMachina, pool.At))
                         .Append((S.SuperSoldier, S.SuperSoldier, 1, S.SuperSoldierAt)))
            {
                var spawned = Alive(abyss).Where(creature => creature.SpawnPool?.DbId == pool).ToArray();
                Assert.AreEqual(count, spawned.Count(creature => creature.DbId == kind), $"pool {pool}: {kind}");
                Assert.AreNotEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[kind].TargetCategory, $"{kind} hostile");
                foreach (var creature in spawned)
                {
                    Assert.IsTrue(abyss.NavMesh.IsOnMesh(creature.Position), $"pool {pool}'s {creature.DbId} on the navmesh at {creature.Position}");
                    var off = Vector2.Distance(new(creature.Position.X, creature.Position.Z), new((float)at.X, (float)at.Z));
                    Assert.IsLessThan(SpreadLimit, off, $"pool {pool}'s {creature.DbId} {off:0.0} m from its point, at {creature.Position}");
                    Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", creature.Position), $"pool {pool}'s {creature.DbId} not in lava");
                    Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", creature.Position - new Vector3(0, 0.35f, 0)), $"pool {pool}'s {creature.DbId} not in lava (client floor)");
                    Assert.IsTrue(abyss.NavMesh.FindPath(pad, creature.Position, out var reached) != null && reached, $"pool {pool}'s {creature.DbId} walked to from the pad");
                }
            }
        }

        /// <summary>
        /// Product Recall: after Crisis In Section Five only, Ackroyd's, with the four armour pieces. No chip before the accept;
        /// a marker on each corridor. At 75 the chip misses; under it each Machina drops one; 20 complete 1 once; one more kill
        /// drops none. A full bag waits, a failed save keeps them; Ackroyd takes the 20 and pays.
        /// </summary>
        [TestMethod]
        public void ProductRecallTakesTwentyControlChips()
        {
            var percentile = 0;
            using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (minimum, maximum) => maximum == 100 ? percentile : minimum);
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis.Take(ToCrisis.Length - 1).ToArray());
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var ackroyd = AtAckroyd(harness, abyss);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, ackroyd, Recall.MissionId), "not before Crisis In Section Five");
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis[^1]);
            ackroyd = AtAckroyd(harness, abyss);
            var offer = WildernessRanjaGorgeTests.Offer(harness, ackroyd, Recall.MissionId);
            CollectionAssert.AreEquivalent(new[] { Recall.MechLegs, Recall.GravitonGloves, Recall.StealthLegs, Recall.BioHelmet },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());

            Spawn(abyss, MachinaPools);
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, S.Berserk, MachinaPools), Recall.ChipTemplate), "no chip before the mission");
            ackroyd = AtAckroyd(harness, abyss);
            Accept(harness, ackroyd, Recall.MissionId);
            var markers = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Recall.MissionId].ObjectivesList.Single().IndicatorList;
            Assert.HasCount(2, markers, "a marker on each corridor");

            percentile = Recall.Chance;
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, S.Berserk, MachinaPools), Recall.ChipTemplate), "75 misses");
            percentile = 0;
            var packets = new List<object>();
            for (var count = 1U; count <= Recall.Count; count++)
            {
                var loot = AshenScavengerTests.Kill(harness, abyss, S.Berserk, MachinaPools);
                Assert.IsTrue(Holds(loot, Recall.ChipTemplate), $"chip {count} dropped");
                PickUp(harness, loot);
                packets.AddRange(harness.Drain());
            }
            Assert.AreEqual(Recall.Count, WildernessRanjaGorgeTests.Held(harness, Recall.ChipTemplate), "the count");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Recall.MissionId, AbyssHuntV1.Objective), "1 done");
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Recall.MissionId), "ObjectiveCompleted once");
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, S.Berserk, MachinaPools), Recall.ChipTemplate), "one more kill drops none");

            ackroyd = AtAckroyd(harness, abyss);
            FullBagWaits(harness, ackroyd, Recall.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, ackroyd, Recall.MissionId, 0);
            Assert.AreEqual(Recall.Count, WildernessRanjaGorgeTests.Held(harness, Recall.ChipTemplate), "kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, ackroyd, Recall.MissionId, 0, Recall.Experience, Recall.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Recall.MissionId), "MissionRewarded once");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, Recall.ChipTemplate), "Ackroyd takes them");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, ackroyd, Recall.MissionId), "done once");
        }

        /// <summary>
        /// Prototype: after Product Recall only, Ackroyd's. A marker on the Super Soldier; Dybukkar Garrison's 520001 is not it;
        /// Section Five's kill completes 1; Ackroyd pays the weapon chosen, once.
        /// </summary>
        [TestMethod]
        public void PrototypeEndsWithSectionFivesSuperSoldier()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var ackroyd = AtAckroyd(harness, abyss);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, ackroyd, Prototype.MissionId), "not before Product Recall");
            AbyssIcarusTests.SeedCompleted(harness, Recall.MissionId);
            ackroyd = AtAckroyd(harness, abyss);
            var offer = WildernessRanjaGorgeTests.Offer(harness, ackroyd, Prototype.MissionId);
            CollectionAssert.AreEquivalent(new[] { Prototype.PulsePistol, Prototype.CryogenicStaff, Prototype.LaserRocketLauncher, Prototype.VirulentLeechGun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, ackroyd, Prototype.MissionId);
            var marker = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[Prototype.MissionId].ObjectivesList.Single().IndicatorList.Single();
            Assert.AreEqual(D.MapContextId, marker.MapContextId, "on Abyss");

            Spawn(abyss, S.SuperSoldier);
            var boss = Alive(abyss).Single(creature => creature.DbId == S.SuperSoldier);
            MarshesPreoDasTests.Kill(harness, abyss, boss);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Prototype.MissionId, Prototype.Kill), "1 done");

            ackroyd = AtAckroyd(harness, abyss);
            FullBagWaits(harness, ackroyd, Prototype.MissionId, 1, GearFiller);
            FailedTurnInPaysNothing(harness, ackroyd, Prototype.MissionId, 1);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, ackroyd, Prototype.MissionId, 1, Prototype.Experience, Prototype.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[1].ItemTemplateId), "the weapon chosen");
        }

        [TestMethod]
        public void OnlyTheSpentTankDisappearsAndItStaysGoneAfterReconnect()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(h, ToCrisis);
            var abyss = EnterAbyss(h, TantalusWaypoint);
            void Start()
            {
                Accept(h, AtChambers(h, abyss), Horror.MissionId);
                h.Manager.Scenes.Resume(h.Client);
                h.Drain();
            }
            DynamicObject[] Visible() => abyss.DynamicObjects.Where(o => o.SceneMissionId == Horror.MissionId &&
                o.SceneOwnerCharacterId == h.Client.Player.Id && o.IsInWorld).ToArray();

            Start();
            var tank = Visible().Single(o => o.SceneActorRole == Horror.ChamberRole(17));
            Shoot(h, abyss, tank, (int)Horror.ChamberHitPoints - 1);
            Assert.AreEqual(1U, tank.CurrentHitPoints);
            Assert.HasCount(24, Visible());
            Shoot(h, abyss, tank, 1);
            Assert.IsFalse(tank.IsInWorld);
            Assert.IsFalse(PracticeTargetManager.TryGetTarget(abyss, tank.EntityId, out _));
            Assert.HasCount(23, Visible());
            AshenIndraFacilityTests.Restart(h, abyss, Horror.MissionId);
            var left = Visible();
            Assert.HasCount(23, left);
            Assert.IsFalse(left.Any(o => o.SceneActorRole == tank.SceneActorRole));
            Assert.IsTrue(left.All(o => o.CurrentHitPoints == Horror.ChamberHitPoints));
            Assert.AreEqual(1U, h.Client.Player.Missions[Horror.MissionId].Objectives[Horror.Destroy].Counters[0]);

            Assert.IsTrue(h.Manager.TryAbandon(h.Client, Horror.MissionId));
            Start();
            Assert.HasCount(24, Visible());
            Assert.AreEqual(Horror.ChamberHitPoints, Visible().Single(o => o.SceneActorRole == tank.SceneActorRole).CurrentHitPoints);
        }

        /// <summary>
        /// Chambers Of Horror: after Crisis In Section Five, Chambers'. Accepted, the player's own 24 chambers (26406, name 178)
        /// stand intact on the ground, each walked to from the pad; each one shot down counts once (a dead one shot again does
        /// not); the 20th completes 1 once; Chambers pays the weapon chosen.
        /// </summary>
        [TestMethod]
        public void ChambersOfHorrorTakesAnyTwentyChambers()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var chambers = AtChambers(harness, abyss);
            var offer = WildernessRanjaGorgeTests.Offer(harness, chambers, Horror.MissionId);
            CollectionAssert.AreEquivalent(new[] { Horror.ElectricStaff, Horror.IncendiaryGrenadeLauncher, Horror.SonicPistol, Horror.IncendiaryShotgun },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, chambers, Horror.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();

            var pad = abyss.NavMesh.Nearest(SectionFiveB) ?? SectionFiveB;
            var tanks = Enumerable.Range(0, Horror.ChambersAt.Length).Select(index => abyss.DynamicObjects.Single(obj =>
                obj.SceneMissionId == Horror.MissionId && obj.SceneActorRole == Horror.ChamberRole(index) && obj.IsInWorld)).ToArray();
            for (var index = 0; index < tanks.Length; index++)
            {
                var tank = tanks[index];
                Assert.AreEqual((Horror.ChamberClass, Horror.ChamberName, Horror.IntactState, Horror.ChamberHitPoints),
                    ((uint)tank.EntityClassId, tank.NameOverrideId, (uint)tank.StateId, tank.CurrentHitPoints), $"chamber {index + 1}");
                Assert.AreEqual(harness.Client.Player.Id, tank.SceneOwnerCharacterId, "the player's own");
                AssertOnGround(abyss, tank.Position, $"chamber {index + 1}");
                Assert.IsTrue(abyss.NavMesh.FindPath(pad, tank.Position, out var walked) != null && walked, $"chamber {index + 1} walked to from the pad");
            }

            var packets = new List<object>();
            for (var index = 0; index < Horror.Needed; index++)
            {
                packets.AddRange(Shoot(harness, abyss, tanks[index], (int)Horror.ChamberHitPoints));
                Assert.IsFalse(tanks[index].IsInWorld, $"spent tank {index + 1}");
                if (index == 0)
                {
                    packets.AddRange(Shoot(harness, abyss, tanks[0], 100));
                    Assert.AreEqual(1U, harness.Client.Player.Missions[Horror.MissionId].Objectives[Horror.Destroy].Counters[0], "a dead one counts once");
                }
                if (index < Horror.Needed - 1)
                    Assert.AreEqual((uint)index + 1, harness.Client.Player.Missions[Horror.MissionId].Objectives[Horror.Destroy].Counters[0], $"chamber {index + 1} counted");
            }
            Assert.AreEqual(Horror.DestroyedState, (uint)tanks[0].StateId, "destroyed");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Horror.MissionId, Horror.Destroy), "20 complete 1");
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == Horror.MissionId), "ObjectiveCompleted once");

            chambers = AtChambers(harness, abyss);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, chambers, Horror.MissionId, 2, Horror.Experience, Horror.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[2].ItemTemplateId), "the weapon chosen");
        }

        /// <summary>
        /// The Penumbra Strain: after Chambers Of Horror only, Chambers'. Accepted, the player's own three researchers lie in
        /// their rooms (the client's corpse classes and names), each walked to from the pad; a search gives that researcher's
        /// sample and completes his objective; a second gives nothing. Chambers takes the three and pays.
        /// </summary>
        [TestMethod]
        public void ThePenumbraStrainTakesThreeSamples()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var chambers = AtChambers(harness, abyss);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, chambers, Strain.MissionId), "not before Chambers Of Horror");
            AbyssIcarusTests.SeedCompleted(harness, Horror.MissionId);
            chambers = AtChambers(harness, abyss);
            var offer = WildernessRanjaGorgeTests.Offer(harness, chambers, Strain.MissionId);
            Accept(harness, chambers, Strain.MissionId);
            harness.Manager.Scenes.Resume(harness.Client);
            harness.Drain();

            var pad = abyss.NavMesh.Nearest(SectionFiveB) ?? SectionFiveB;
            foreach (var (objective, name, corpseClass, useName, at, template, _, _) in Strain.Researchers)
            {
                var body = abyss.DynamicObjects.Single(obj => obj.SceneMissionId == Strain.MissionId && obj.SceneActorRole == Strain.Role(name) && obj.IsInWorld);
                Assert.AreEqual((corpseClass, useName), ((uint)body.EntityClassId, body.NameOverrideId), name);
                AssertOnGround(abyss, body.Position, name);
                Assert.IsTrue(abyss.NavMesh.FindPath(pad, body.Position, out var walked) != null && walked, $"{name} walked to from the pad");
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Strain.MissionId, objective), $"{name} open");
                MarshesPreoDasTests.Use(harness, abyss, body, Strain.UseArgument);
                Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, template), $"{name}'s sample");
                Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, Strain.MissionId, objective), $"{name} done");
                MarshesPreoDasTests.Use(harness, abyss, body, Strain.UseArgument);
                Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, template), $"{name}: a second search gives nothing");
            }
            Assert.IsTrue(harness.Client.Player.Missions[Strain.MissionId].Completeable, "done");

            chambers = AtChambers(harness, abyss);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, chambers, Strain.MissionId, 3, Strain.Experience, Strain.Credits);
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[3].ItemTemplateId), "the weapon chosen");
            foreach (var researcher in Strain.Researchers)
                Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, researcher.Template), "Chambers takes them");
        }

        /// <summary>
        /// The Abyss Looks Into You with no loyalty flag: after Prototype and The Penumbra Strain only, The Director's. Perry's
        /// choice in variant 1; the truth sets 342 (and clears 343, 373), opens 2; Perry's response in variant 342 completes it
        /// (not in 373); Perry pays.
        /// </summary>
        [TestMethod]
        public void TheAbyssLooksIntoYouTellsPerryTheTruth()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis.Append(Recall.MissionId).Append(Horror.MissionId).Append(Prototype.MissionId).ToArray());
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            var director = Npc(abyss, P.Director);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, director, Looks.MissionId), "not before The Penumbra Strain");
            AbyssIcarusTests.SeedCompleted(harness, Strain.MissionId);
            director = Npc(abyss, P.Director);
            var offer = WildernessRanjaGorgeTests.Offer(harness, director, Looks.MissionId);
            CollectionAssert.AreEquivalent(new[] { Looks.VirulentStaff, Looks.KineticLeechGun, Looks.KineticPistol, Looks.SonicRocketLauncher },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, director, Looks.MissionId);
            Assert.AreEqual((MissionObjectiveState.Incomplete, MissionObjectiveState.Inactive),
                (Objective(harness, Looks.MissionId, Looks.Deliver), Objective(harness, Looks.MissionId, Looks.Response)), "1 open, 2 hidden");

            var perry = Npc(abyss, T.Perry);
            Choose(harness, perry, Looks.Deliver, Agent.Variant, Looks.Truth);
            Assert.AreEqual((1U, 0U, 0U), Flags(harness), "the truth: flag 342");
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Looks.MissionId, Looks.Response), "2 open");
            harness.MoveTo(perry.Position);
            harness.Drain();
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, perry.EntityId, Looks.MissionId, Looks.Response, Agent.RefusedFlag),
                "the loyal response (variant 373) is not offered");
            harness.Drain();
            FC.Say(harness, perry, Looks.MissionId, Looks.Response, Agent.ToldTruthFlag);
            Assert.IsTrue(harness.Client.Player.Missions[Looks.MissionId].Completeable, "done");

            FullBagWaits(harness, perry, Looks.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, perry, Looks.MissionId, 0);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, perry, Looks.MissionId, 0, Looks.Experience, Looks.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Looks.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the weapon chosen");
        }

        /// <summary>
        /// A player who told Perry the truth in Double Agent (342) gets the variant 342 choice; loyalty sets 373 and clears 342;
        /// Perry's response in variant 373 completes it.
        /// </summary>
        [TestMethod]
        public void TheAbyssLooksIntoYouPledgesLoyaltyAfterTheTruth()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var perry = Accepted(harness, Agent.ToldTruthFlag);
            Choose(harness, perry, Looks.Deliver, Agent.ToldTruthFlag, Looks.Loyal);
            Assert.AreEqual((0U, 0U, 1U), Flags(harness), "loyal: flag 373, 342 cleared");
            FC.Say(harness, perry, Looks.MissionId, Looks.Response, Agent.RefusedFlag);
            Assert.IsTrue(harness.Client.Player.Missions[Looks.MissionId].Completeable, "done");
        }

        /// <summary>
        /// A player sworn to secrecy in Double Agent (373) gets no choice: Perry's plain talk in variant 373 opens 2, his response in
        /// 373 completes it; the flags stay.
        /// </summary>
        [TestMethod]
        public void TheAbyssLooksIntoYouStillCoversForPenumbra()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var perry = Accepted(harness, Agent.RefusedFlag);
            Assert.IsFalse(harness.Manager.CompleteOfferedObjective(harness.Client, perry.EntityId, Looks.MissionId, Looks.Deliver, Agent.Variant),
                "no variant 1 talk");
            harness.Drain();
            FC.Say(harness, perry, Looks.MissionId, Looks.Deliver, Agent.RefusedFlag);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Looks.MissionId, Looks.Response), "2 open");
            FC.Say(harness, perry, Looks.MissionId, Looks.Response, Agent.RefusedFlag);
            Assert.AreEqual((0U, 0U, 1U), Flags(harness), "the flags stay");
            Assert.IsTrue(harness.Client.Player.Missions[Looks.MissionId].Completeable, "done");
        }

        /// <summary>The chain done, <paramref name="flag"/> set, The Abyss Looks Into You taken at The Director; Perry.</summary>
        private static Creature Accepted(WildernessRuntimeTestHarness harness, uint flag)
        {
            AbyssIcarusTests.SeedCompleted(harness, ToCrisis.Concat(new[] { Recall.MissionId, Horror.MissionId, Prototype.MissionId, Strain.MissionId }).ToArray());
            FC.SeedFlag(harness, flag, Agent.Chosen);
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            Accept(harness, Npc(abyss, P.Director), Looks.MissionId);
            return Npc(abyss, T.Perry);
        }

        /// <summary>The loyalty flags: told the truth (342), held back (343), sworn to secrecy (373).</summary>
        private static (uint, uint, uint) Flags(WildernessRuntimeTestHarness harness) =>
            (FC.Flag(harness, Agent.ToldTruthFlag), FC.Flag(harness, Agent.HeldBackFlag), FC.Flag(harness, Agent.RefusedFlag));

        /// <summary>Perry's choice on 1345's <paramref name="objective"/> in the variant <paramref name="flag"/>.</summary>
        private static void Choose(WildernessRuntimeTestHarness harness, Creature npc, uint objective, uint flag, uint choice)
        {
            var npcs = new NpcManager(harness, harness.Manager);
            harness.MoveTo(npc.Position);
            harness.Drain();
            npcs.RequestNpcConverse(harness.Client, new RequestNPCConversePacket { EntityId = npc.EntityId });
            npcs.PerformNPCChoice(harness.Client, new PerformNPCChoicePacket
            {
                EntityId = npc.EntityId, MissionId = Looks.MissionId, ObjectiveId = objective, PlayerFlagId = flag, ChoiceIdx = (int)choice
            });
            harness.Drain();
        }

        private static Creature AtAckroyd(WildernessRuntimeTestHarness harness, MapChannel abyss)
        {
            harness.MoveTo(SectionFiveB);
            harness.Drain();
            return Npc(abyss, D.Ackroyd);
        }

        private static Creature AtChambers(WildernessRuntimeTestHarness harness, MapChannel abyss)
        {
            harness.MoveTo(SectionFiveB);
            harness.Drain();
            return Npc(abyss, S.Chambers);
        }
    }
}
