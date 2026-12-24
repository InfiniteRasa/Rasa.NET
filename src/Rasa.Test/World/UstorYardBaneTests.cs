extern alias RasaGame;

using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.World
{
    using Rasa.Data;
    using Rasa.Managers;
    using Rasa.Packets;
    using Rasa.Packets.MapChannel.Server;
    using Rasa.Packets.Protocol;
    using Rasa.Services.Preloader;
    using Rasa.Structures;
    using Rasa.Test.Missions.Wilderness;

    /// <summary>
    /// Ustor Yard's Bane the walkthrough meets (UstorYardBane): the Sentinels and their call for reinforcements
    /// (CreatureSummons, CR_SENTINEL_SUMMON), the Juggernaut, the Predators, the Stalkers and the Bane Mox, each on the
    /// navmesh's ground, and the migration that puts them there rolls back.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class UstorYardBaneTests
    {
        private const string Before = "20271208000000_Ustor_walkthrough_missions";

        [TestMethod]
        public void TheYardHasItsBaneEachWhereTheWalkthroughMeetsThem()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            var creatures = world.CreatureEntries.AsNoTracking().ToDictionary(row => row.Id);

            Assert.AreEqual(UstorYardBane.SentinelClass, creatures[UstorYardBane.Sentinel].ClassId);
            Assert.AreEqual(UstorYardBane.JuggernautClass, creatures[UstorYardBane.Juggernaut].ClassId);
            Assert.AreEqual(UstorYardBane.PredatorClass, creatures[UstorYardBane.Predator].ClassId);
            Assert.AreEqual(UstorYardBane.BaneMoxClass, creatures[UstorYardBane.BaneMox].ClassId);
            Assert.AreEqual(UstorYardBane.ThraxClass, creatures[UstorYardBane.Reinforcement].ClassId);

            var pools = world.SpawnPoolEntries.AsNoTracking().Where(row => row.MapContextId == UstorYardBane.Ustor).ToList();
            foreach (var spot in UstorYardBane.Pools)
            {
                var pool = pools.Single(row => row.Id == spot.Id);
                Assert.AreEqual(spot.Creature, pool.Creature1Id, $"pool {spot.Id}");
            }
            Assert.IsTrue(UstorYardBane.MoxPools.All(id => pools.Single(row => row.Id == id).Creature1Id == UstorYardBane.BaneMox),
                "the yard's Mox are the Bane's");
            Assert.AreEqual(UstorYardBane.PlateauStalker, pools.Single(row => row.Id == UstorYardBane.FirstPool + 5).Creature1Id, "the Plateau's Stalkers");
            Assert.IsLessThan(1f, Vector2.Distance(new(161, 49), new(UstorYardBane.JuggernautAt.X, UstorYardBane.JuggernautAt.Z)),
                "the Juggernaut at the walkthrough's 161, 176, 49");
            Assert.IsTrue(UstorYardBane.PredatorsAt.Z > 100, "the Predators in the north of the yard");

            var yard = Rasa.Test.Missions.Plateau.PlateauInstanceMaps.LoadMap(harness, UstorYardBane.Ustor);
            foreach (var spot in UstorYardBane.Pools)
            {
                var ground = yard.NavMesh.GroundHeight(spot.At);
                Assert.IsNotNull(ground, $"pool {spot.Id}");
                Assert.AreEqual(ground.Value, spot.At.Y, 0.5f, $"pool {spot.Id} on the navmesh's ground");
                Assert.IsFalse(RadiationMuck.InMuck("adv_foreas_valverde_plateau_ustoryard", spot.At), $"pool {spot.Id} out of the goo");
            }

            foreach (var id in UstorYardBane.SurveillanceSentinels)
                Assert.AreEqual(UstorYardBane.SentinelSummonAction, creatures[id].Action2, $"Surveillance Sentinel {id} calls too");
        }

        [TestMethod]
        public void ASentinelCallsTwoThraxIntoItsFightOnceAtATime()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            harness.LoadAbilities();
            var player = harness.Client.Player;
            player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, 10000000, 10000000, 10000000, 0, 0);
            CellManager.Instance.AddToWorld(harness.Client);

            var sentinel = harness.Creatures.CreateCreature(UstorYardBane.Sentinel, null);
            var call = sentinel.Actions.Single(CreatureSummons.IsSummon);
            Assert.AreEqual(CreatureSummons.SentinelSummon, call.ActionId);
            harness.Creatures.SetLocation(sentinel, player.Position + new Vector3(15, 0, 0), 0, player.MapContextId);
            CellManager.Instance.AddToWorld(harness.Map, sentinel);
            Assert.IsTrue(BehaviorManager.Instance.TrySetActionFighting(sentinel, player.EntityId));
            WorldTestContext.Drain(harness.Client);

            call.WindupTime = 1;
            Assert.IsTrue(CreatureSummons.Perform(harness.Map, sentinel, call, player));
            Assert.IsTrue(Sent(harness).OfType<PerformWindupPacket>().Any(windup => windup.ActionId == CreatureSummons.SentinelSummon));
            System.Threading.Thread.Sleep(20);
            CreatureWindups.Worker(harness.Map);

            var called = Called(harness, sentinel);
            Assert.HasCount(CreatureSummons.SentinelCall, called, "two Thrax come");
            foreach (var thrax in called)
            {
                Assert.AreEqual((Rasa.Data.EntityClasses)UstorYardBane.ThraxClass, thrax.EntityClass);
                Assert.AreEqual(sentinel.Level, thrax.Level, "at the Sentinel's level");
                Assert.IsTrue(CreatureSummons.IsSummoned(thrax), "nobody's loot");
                Assert.AreEqual(player.EntityId, thrax.Controller.ActionFighting.TargetEntityId, "into its fight");
            }

            // Both up: the next call brings nobody.
            Assert.IsFalse(CreatureSummons.Perform(harness.Map, sentinel, call, player));

            foreach (var thrax in called)
                Remove(thrax);
            Remove(sentinel);
        }

        [TestMethod]
        public void TheBaneGoWithTheirMigration()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var world = harness.World;
            world.GetService<Microsoft.EntityFrameworkCore.Migrations.IMigrator>().Migrate(Before);

            var ids = UstorYardBane.Creatures.Select(c => c.Id).ToArray();
            Assert.IsFalse(world.CreatureEntries.AsNoTracking().Any(row => ids.Contains(row.Id)));
            Assert.IsFalse(world.SpawnPoolEntries.AsNoTracking().Any(row => row.Id >= UstorYardBane.FirstPool && row.Id <= UstorYardBane.LastPool));
            Assert.IsTrue(UstorYardBane.MoxPools.All(id => world.SpawnPoolEntries.AsNoTracking().Single(row => row.Id == id).Creature1Id == UstorYardBane.PlateauMox));
            Assert.IsTrue(UstorYardBane.SurveillanceSentinels.All(id => world.CreatureEntries.AsNoTracking().Single(row => row.Id == id).Action2 == 0));
        }

        private static List<PythonPacket> Sent(WildernessRuntimeTestHarness harness) =>
            WorldTestContext.Drain(harness.Client).Select(p => p.Message).OfType<CallMethodMessage>().Select(m => m.Packet).ToList();

        private static List<Creature> Called(WildernessRuntimeTestHarness harness, Creature sentinel) =>
            harness.Map.MapCellInfo.Cells.Values.SelectMany(cell => cell.CreatureList).Distinct()
                .Where(creature => creature.MasterEntityId == sentinel.EntityId && CreatureManager.IsLivingOnMap(harness.Map, creature)).ToList();

        private static void Remove(Creature creature)
        {
            CellManager.Instance.RemoveCreatureFromWorld(creature.RuntimeMapChannel, creature);
        }
    }
}
