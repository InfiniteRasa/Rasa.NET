using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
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
    using static PlateauCampResistanceTests;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using D = AbyssDybukkarNpcsV1;
    using P = AbyssPenumbraNpcsV1;
    using R = AbyssPenumbraThreeNpcsV1;
    using Giants = AbyssGiantsOfTheAbyssV1;
    using Pathogen = AbyssPathogenV1;
    using Links = AbyssHyperLinksV1;
    using Crisis = AbyssCrisisInSectionFiveV1;

    /// <summary>
    /// Abyss set 5 played through on the harness (Abyss 2028 as the server loads it): the Bane in Dybukkar Underground's halls,
    /// the Linkers in Dybukkar Cavern, Ackroyd beyond Section Five's pad B; Earhardt's three hunts (Giants Of The Abyss,
    /// Pathogen, Hyper Links) and Crisis In Section Five (The Director, then Ackroyd). The client's ids are pinned in
    /// AbyssMissionTests.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class AbyssDybukkarTests
    {
        private const uint ConsumableFiller = 45060;       // Class VII Basic Med Pack: fills the consumables bag (as AshenLeadInsTests)
        private const uint GearFiller = 3869;              // inventory category 1, the weapons' and armour's (quest-test-pattern)

        /// <summary>The Section Four pad B (teleporter row 558, inside) and Section Five's pad B (556, Ackroyd's side).</summary>
        private static readonly Vector3 SectionFourB = new(-667.0547f, 544.5039f, -23.761719f), SectionFiveB = new(-714.5703f, 544.5039f, -151.96094f);

        /// <summary>The missions before set 5 in Penumbra's chain, Section Four (1530) the last.</summary>
        private static readonly uint[] PenumbraChain = { 1319, 1333, 1432, 1334, 1515, 1524, 1337, 1530 };

        private static readonly uint[] HallPools = D.Halls.Select(hall => hall.Pool).ToArray();
        private static readonly uint[] LinkerPools = D.LinkerPools.Select(pool => pool.Pool).ToArray();

        /// <summary>How far from its pool's point a creature may stand: the pools' places were client-walked over 16 m squares.</summary>
        private const float SpreadLimit = 10f;

        /// <summary>A pool's point in the migrated world (fix B moves the Linkers).</summary>
        private static (double X, double Y, double Z) Pools(uint pool) =>
            pool == AbyssFixBV1.Linkers ? AbyssFixBV1.LinkersAt : D.Halls.Single(entry => entry.Pool == pool).At;

        [TestInitialize]
        public void Clock() => PlateauGiantKillerSquadTests.UseClock();

        [TestCleanup]
        public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        /// <summary>
        /// Ackroyd beyond Section Five's pad B, on the ground, friendly, with the client's package, walked to from the pad. The
        /// halls' Juggernaut and three Amoeboids, and the Linker pool's six, on the navmesh near their pools.
        /// </summary>
        [TestMethod]
        public void TheDybukkarRowsStandInTheirPlaces()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            harness.MoveTo(SectionFiveB);
            harness.Drain();
            var ackroyd = Npc(abyss, D.Ackroyd);
            Assert.IsLessThan(0.5f, Vector2.Distance(new(ackroyd.Position.X, ackroyd.Position.Z), new((float)D.AckroydAt.X, (float)D.AckroydAt.Z)), "Ackroyd at his place");
            AssertOnGround(abyss, ackroyd.Position, "Ackroyd");
            Assert.AreEqual(D.AckroydPackage, ackroyd.Npc.NpcPackageId, "Ackroyd's package");
            Assert.AreEqual(TargetCategory.Friendly, CreatureManager.Instance.LoadedCreatures[ackroyd.DbId].TargetCategory, "Ackroyd friendly");
            Assert.IsTrue(abyss.NavMesh.FindPath(abyss.NavMesh.Nearest(SectionFiveB) ?? SectionFiveB, ackroyd.Position, out var walked) != null && walked,
                "Ackroyd walked to from Section Five's pad B");

            Spawn(abyss, HallPools.Concat(LinkerPools).ToArray());
            foreach (var (pool, kinds) in new (uint Pool, (uint Kind, int Count)[] Kinds)[]
            {
                (D.WestHall, new[] { (D.Juggernaut, 1), (D.Amoeboid, 3) }), (D.EastHall, new[] { (D.Juggernaut, 1), (D.Amoeboid, 3) }),
                (D.LinkersSouth, new[] { (D.Linker, 6) })
            })
            {
                var spawned = Alive(abyss).Where(creature => creature.SpawnPool?.DbId == pool).ToArray();
                foreach (var (kind, count) in kinds)
                    Assert.AreEqual(count, spawned.Count(creature => creature.DbId == kind), $"pool {pool}: {kind}");
                var centre = Pools(pool);
                foreach (var creature in spawned)
                {
                    Assert.IsTrue(abyss.NavMesh.IsOnMesh(creature.Position), $"pool {pool}'s {creature.DbId} on the navmesh at {creature.Position}");
                    var off = Vector2.Distance(new(creature.Position.X, creature.Position.Z), new((float)centre.X, (float)centre.Z));
                    Assert.IsLessThan(SpreadLimit, off, $"pool {pool}'s {creature.DbId} {off:0.0} m from its point, at {creature.Position}");
                    Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", creature.Position), $"pool {pool}'s {creature.DbId} not in lava at {creature.Position}");
                    Assert.IsFalse(LavaDamage.InLava("adv_arieki_torden_abyss", creature.Position - new Vector3(0, 0.35f, 0)), $"pool {pool}'s {creature.DbId} not in lava (client floor) at {creature.Position}");
                }
            }
        }

        /// <summary>
        /// Giants Of The Abyss: after Section Four, Earhardt's (not before), with the four weapons. No CPU before the mission; a
        /// marker on each hall. Each Juggernaut drops a CPU (a sure drop); three complete 1; a fourth kill drops none. A full bag
        /// waits, a failed save pays nothing and keeps them; Earhardt takes the three and pays the weapon chosen, once.
        /// </summary>
        [TestMethod]
        public void GiantsOfTheAbyssTakesThreeJuggernautCpus() =>
            Hunt(Giants.Hunt, D.Juggernaut, HallPools, new[] { Giants.CryogenicNetGun, Giants.IncendiaryLeechGun, Giants.PulseGrenadeLauncher, Giants.PulseRifle });

        /// <summary>Pathogen: the same shape, twelve pseudopods off the halls' Amoeboids under 75.</summary>
        [TestMethod]
        public void PathogenTakesTwelveAmoeboidPseudopods() =>
            Hunt(Pathogen.Hunt, D.Amoeboid, HallPools, new[] { Pathogen.ExothermicPolarityGun, Pathogen.LaserChaingun, Pathogen.PulseShotgun, Pathogen.IncendiaryNetGun });

        /// <summary>Hyper Links: the same shape, fifteen brainstems off the new Linker pool under 75.</summary>
        [TestMethod]
        public void HyperLinksTakesFifteenLinkerBrainstems() =>
            Hunt(Links.Hunt, D.Linker, LinkerPools, new[] { Links.DirectRepairTool, Links.EmpTorqueshellRifle, Links.SonicShotgun, Links.VirulentDisperser });

        /// <summary>
        /// Crisis In Section Five: only after all three hunts (not with two), Earhardt's, with the four stacks. Ackroyd hears
        /// nothing before The Director; The Director's talk opens 4; Ackroyd beyond Section Five's pad B hears 4: done; not
        /// Earhardt's to take. A full bag waits, a failed save pays nothing; Ackroyd pays the stack chosen, once.
        /// </summary>
        [TestMethod]
        public void CrisisInSectionFiveEndsAtAckroyd()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain.Concat(new uint[] { Giants.MissionId, Pathogen.MissionId }).ToArray());
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            harness.MoveTo(SectionFourB);
            harness.Drain();
            var earhardt = Npc(abyss, R.Earhardt);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, earhardt, Crisis.MissionId), "not before Hyper Links");
            AbyssIcarusTests.SeedCompleted(harness, Links.MissionId);
            harness.MoveTo(SectionFourB);
            harness.Drain();
            earhardt = Npc(abyss, R.Earhardt);
            var offer = WildernessRanjaGorgeTests.Offer(harness, earhardt, Crisis.MissionId);
            CollectionAssert.AreEquivalent(new[] { Crisis.AdvancedMedPack, Crisis.AdrenalineBooster, Crisis.IncendiaryGrenade, Crisis.EmpGrenade },
                offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());
            Accept(harness, earhardt, Crisis.MissionId);

            harness.MoveTo(SectionFiveB);
            harness.Drain();
            var ackroyd = Npc(abyss, D.Ackroyd);
            Assert.IsEmpty(Topics(harness, ackroyd, Crisis.MissionId), "Ackroyd: The Director first");

            harness.MoveTo(TantalusWaypoint);
            harness.Drain();
            Talk(harness, Npc(abyss, P.Director), Crisis.MissionId, Crisis.ReportToDirector);
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(harness, Crisis.MissionId, Crisis.ReportToAckroyd), "4 open");

            harness.MoveTo(SectionFiveB);
            harness.Drain();
            Talk(harness, ackroyd, Crisis.MissionId, Crisis.ReportToAckroyd);
            Assert.IsTrue(harness.Client.Player.Missions[Crisis.MissionId].Completeable, "done");
            Assert.IsFalse(harness.Manager.CompleteOfferedMission(harness.Client, earhardt.EntityId, Crisis.MissionId, 1), "not Earhardt's to take");

            FullBagWaits(harness, ackroyd, Crisis.MissionId, 2, ConsumableFiller);
            FailedTurnInPaysNothing(harness, ackroyd, Crisis.MissionId, 2);
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, ackroyd, Crisis.MissionId, 2, Crisis.Experience, Crisis.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == Crisis.MissionId), "MissionRewarded once");
            var stacks = new Dictionary<uint, uint>
            {
                [Crisis.AdvancedMedPack] = Crisis.AdvancedMedPacks, [Crisis.AdrenalineBooster] = Crisis.AdrenalineBoosters,
                [Crisis.IncendiaryGrenade] = Crisis.IncendiaryGrenades, [Crisis.EmpGrenade] = Crisis.EmpGrenades
            };
            var chosen = offer.SelectableReward[2].ItemTemplateId;
            Assert.AreEqual(stacks[chosen], WildernessRanjaGorgeTests.Held(harness, chosen), "the whole stack chosen");
        }

        /// <summary>
        /// A hunt of set 5: offered after Section Four only, Earhardt's, with its four items. No item before the accept; a marker on
        /// each of its places, on Abyss. Under the chance the item drops (at the chance, below 100, it misses); the count completes
        /// 1 once; one more kill drops none. A full bag waits, a failed save keeps the items; Earhardt takes them and pays.
        /// </summary>
        private static void Hunt(AbyssHuntV1.Hunt hunt, uint kind, uint[] pools, uint[] items)
        {
            var percentile = 0;
            using var harness = WildernessRuntimeTestHarness.Create(lootRoll: (minimum, maximum) => maximum == 100 ? percentile : minimum);
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain.Take(PenumbraChain.Length - 1).ToArray());
            var abyss = EnterAbyss(harness, TantalusWaypoint);
            harness.MoveTo(SectionFourB);
            harness.Drain();
            var earhardt = Npc(abyss, R.Earhardt);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, earhardt, hunt.MissionId), "not before Section Four");
            AbyssIcarusTests.SeedCompleted(harness, PenumbraChain[^1]);
            harness.MoveTo(SectionFourB);
            harness.Drain();
            earhardt = Npc(abyss, R.Earhardt);
            var offer = WildernessRanjaGorgeTests.Offer(harness, earhardt, hunt.MissionId);
            CollectionAssert.AreEquivalent(items, offer.SelectableReward.Select(item => item.ItemTemplateId).ToArray());

            Spawn(abyss, pools);
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, kind, pools), hunt.ItemTemplate), "no item before the mission");
            harness.MoveTo(SectionFourB);
            harness.Drain();
            Accept(harness, earhardt, hunt.MissionId);
            var markers = harness.Manager.BuildStatusSnapshot(harness.Client.Player)[hunt.MissionId].ObjectivesList.Single().IndicatorList;
            Assert.HasCount(hunt.Markers.Count, markers, "a marker on each place");
            Assert.IsTrue(markers.All(marker => marker.MapContextId == D.MapContextId), "on Abyss");

            if (hunt.Chance < 100)
            {
                percentile = hunt.Chance;
                Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, kind, pools), hunt.ItemTemplate), $"{hunt.Chance} misses");
            }
            percentile = 0;
            var packets = new List<object>();
            for (var count = 1U; count <= hunt.Count; count++)
            {
                var loot = AshenScavengerTests.Kill(harness, abyss, kind, pools);
                Assert.IsTrue(Holds(loot, hunt.ItemTemplate), $"item {count} dropped");
                PickUp(harness, loot);
                packets.AddRange(harness.Drain());
            }
            Assert.AreEqual(hunt.Count, WildernessRanjaGorgeTests.Held(harness, hunt.ItemTemplate), "the count");
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(harness, hunt.MissionId, AbyssHuntV1.Objective), "1 done");
            Assert.AreEqual(1, packets.OfType<ObjectiveCompletedPacket>().Count(packet => packet.MissionId == hunt.MissionId && packet.ObjectiveId == AbyssHuntV1.Objective), "ObjectiveCompleted once");
            Assert.IsFalse(Holds(AshenScavengerTests.Kill(harness, abyss, kind, pools), hunt.ItemTemplate), "one more kill drops none");

            harness.MoveTo(SectionFourB);
            harness.Drain();
            FullBagWaits(harness, earhardt, hunt.MissionId, 0, GearFiller);
            FailedTurnInPaysNothing(harness, earhardt, hunt.MissionId, 0);
            Assert.AreEqual(hunt.Count, WildernessRanjaGorgeTests.Held(harness, hunt.ItemTemplate), "kept at the failed turn-in");
            WildernessRanjaGorgeTests.CompleteAndCheckReward(harness, earhardt, hunt.MissionId, 0, hunt.Experience, hunt.Credits);
            Assert.AreEqual(1, harness.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == hunt.MissionId), "MissionRewarded once");
            Assert.AreEqual(1U, WildernessRanjaGorgeTests.Held(harness, offer.SelectableReward[0].ItemTemplateId), "the item chosen");
            Assert.AreEqual(0U, WildernessRanjaGorgeTests.Held(harness, hunt.ItemTemplate), "Earhardt takes them");
            Assert.IsFalse(PlateauRetreadCampTests.Offers(harness, earhardt, hunt.MissionId), "done once");
        }
    }
}
