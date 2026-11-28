extern alias RasaGame;

using System;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Managers;
using Rasa.Services.Preloader.Missions.Pools;
using Rasa.Structures;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Pools
{
    using static PlateauCampResistanceTests;
    using V2 = PoolsRetreadCavesV2;

    /// <summary>
    /// The Retread Caves' second pass (PoolsRetreadCavesV2) in a copy of the caves, as a squad finds it: the camp's
    /// vendors and Retreads, each with their line, the Retreads fighting; the Mad Bomber who can be talked to; the
    /// Mox Lair's three Miasmas, spawned once in a copy; the supply crate; the Mad Bomber's mines.
    /// </summary>
    public partial class PoolsRetreadCavesTests
    {
        /// <summary>
        /// Every new Retread stands on the camp's ground with a way to Miles, friendly, with name, level and line;
        /// Doris sells what the Snakepit's weapons vendor does and Bratton its armour; the fighters and the four
        /// contacts carry a pistol and 20,000 hit points; the vendors carry nothing.
        /// </summary>
        [TestMethod]
        public void TheCampHasItsVendorsAndItsRetreadsEachWithTheirLine()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = IntoCaves(harness);
            var miles = Giver(copy, PoolsRetreadCavesNpcsV1.Miles);
            var loaded = harness.Creatures.LoadedCreatures;

            foreach (var person in V2.People)
            {
                var npc = Giver(copy, person.Id);
                var at = ToVector(person.At);
                Assert.AreEqual((person.NameId, V2.RetreadLevel, TargetCategory.Friendly), (npc.NameId, npc.Level, npc.TargetCategory), person.Comment);
                AssertOnTheGround(copy, at, person.Comment);
                AssertUnder("Retread Camp", at, person.Comment);
                AssertPath(copy, at, miles.Position, $"{person.Comment} to Miles");
                Assert.IsTrue(npc.AppearanceData.Count >= 5, $"{person.Comment}: dressed");

                if (person.Package != 0)
                {
                    Assert.IsNotNull(npc.Npc.Vendor, $"{person.Comment} sells");
                    Assert.AreEqual(loaded[person.GoodsFrom].Npc.Vendor.VendorItems.Count, npc.Npc.Vendor.VendorItems.Count, person.Comment);
                    Assert.IsTrue(Conversation(harness, npc).ContainsKey(ConversationType.Vending), $"{person.Comment} offers to trade");
                }
                else
                {
                    Assert.IsNull(npc.Npc.Vendor, person.Comment);
                    Assert.AreEqual((int)person.Greeting, Greeting(harness, npc), $"{person.Comment} says their line");
                }

                if (person.Fights)
                {
                    Assert.AreEqual((int)V2.RetreadHitPoints, (int)npc.Attributes[Attributes.Health].Current, person.Comment);
                    Assert.AreEqual(1, npc.Actions.Count, $"{person.Comment}: the pistol");
                }
                else
                    Assert.AreEqual(0, npc.Actions.Count, $"{person.Comment} does not fight");
            }

            Assert.AreEqual(V2.WeaponsPackage, loaded[V2.Doris].Npc.Vendor.VendorPackageId, "weapons");
            Assert.AreEqual(V2.ArmorPackage, loaded[V2.Bratton].Npc.Vendor.VendorPackageId, "armour");
            Assert.IsTrue(Vector3.Distance(ToVector(V2.People[0].At), miles.Position) < 20, "Doris next to Miles");

            foreach (var contact in V2.Contacts)
            {
                var npc = Giver(copy, contact);
                Assert.AreEqual((int)V2.RetreadHitPoints, (int)npc.Attributes[Attributes.Health].Current, $"contact {contact}");
                Assert.AreEqual(1, npc.Actions.Count, $"contact {contact}: the pistol");
                Assert.AreEqual(TargetCategory.Friendly, npc.TargetCategory);
            }
            Assert.AreEqual(V2.DoniusGreeting, Giver(copy, PoolsRetreadCavesNpcsV1.Donius).Npc.GreetingId, "Donius's line");
        }

        /// <summary>A Mox brought into the camp: the Retread by it turns on it, and is not killed by it.</summary>
        [TestMethod]
        public void ARetreadTurnsOnAMoxThatComesIntoTheCamp()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var copy = IntoCaves(harness);
            var allie = Giver(copy, V2.Allie);
            var mox = Pooled(harness, copy, V2.MoxPools[0].Id);
            harness.MoveTo(ToVector(PoolsRetreadCavesNpcsV1.MilesAt));
            harness.Drain();

            mox.Position = allie.Position + new Vector3(4, 0, 0);
            CreatureManager.Instance.CellUpdateLocation(copy, mox,
                (uint)(mox.Position.X / CellManager.CellSize + CellManager.CellBias), (uint)(mox.Position.Z / CellManager.CellSize + CellManager.CellBias));
            for (var second = 0; second < 5; second++)
                Tick(harness, copy, 1000);

            Assert.AreEqual(mox.EntityId, allie.Controller.ActionFighting.TargetEntityId, "Allie Marie fights the Mox");
            Assert.IsTrue(allie.State != CharacterState.Dead && allie.Attributes[Attributes.Health].Current > 0);
        }

        /// <summary>The Mad Bomber is an NPC now, in the light soldier's armour, and talked to says "I'm not crazy!"; he still fights.</summary>
        [TestMethod]
        public void TheMadBomberSaysHesNotCrazy()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Clearing, Smoke, Houses, Moxins, Mutations, Testing, Slaughter);
            var copy = IntoCaves(harness);
            Accept(harness, Giver(copy, PoolsRetreadCavesNpcsV1.Ellen), Bomber);
            Tick(harness, copy, 250);
            var bomber = SceneCreature(harness, copy, Bomber, PoolsMadBomberV1.BomberRole);

            Assert.AreEqual(V2.NpcMaleClass, (uint)bomber.EntityClass);
            Assert.IsNotNull(bomber.Npc, "he can be talked to");
            Assert.AreEqual(TargetCategory.Hostile, bomber.TargetCategory);
            Assert.AreEqual(1, bomber.Actions.Count, "his pistol");
            Assert.AreEqual(8, bomber.AppearanceData.Count, "the light soldier's seven pieces and his pistol");
            Assert.AreEqual((int)V2.BomberGreeting, Greeting(harness, bomber));
        }

        /// <summary>
        /// The Mox Lair's Thorium and Actinium Miasmas stand in the Lair; a cleared Miasma pool stays cleared in the copy
        /// past the squad's respawn time, unless someone in it still needs Miasma Mutations' samples, which drop from the
        /// Mutated ones only. A Mox pool comes back as before.
        /// </summary>
        [TestMethod]
        public void TheMiasmasSpawnOnceInACopyUnlessAMissionStillNeedsThem()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            SeedCompleted(harness, Clearing, Smoke, Houses, Moxins);
            var copy = IntoCaves(harness);
            // The copy outlives a test: the players of the tests before, on Miasma Mutations or not, are not in it now.
            copy.ClientList.RemoveAll(client => !ReferenceEquals(client, harness.Client));

            foreach (var (id, creature, to) in V2.LairPools)
            {
                var at = ToVector(to);
                AssertOnTheGround(copy, at, $"Lair pool {id}");
                AssertInPart(copy, Lair, at, $"Lair pool {id}");
                AssertUnder("Miasma Lair", at, $"Lair pool {id}");
                var miasma = Pooled(harness, copy, id);
                var name = creature == V2.ThoriumMiasma ? V2.ThoriumName : V2.ActiniumName;
                Assert.AreEqual((name, V2.LairMiasmaLevel, TargetCategory.Hostile), (miasma.NameId, miasma.Level, miasma.TargetCategory), $"pool {id}");
                Assert.AreEqual((int)V2.LairMiasmaHitPoints, (int)miasma.Attributes[Attributes.Health].Current);
            }

            CollectionAssert.AreEquivalent(new uint[] { 540005, 760235, 760236, 760237, 760238, 760411, 760412, 760413, 760414, 760415 },
                SpawnPoolManager.OncePerCopy.ToArray());
            var thorium = V2.LairPools[0].Id;
            var mutated = PoolsRetreadCavesNpcsV1.MutatedPools[0].Id;
            var mox = V2.MoxPools[0].Id;

            Assert.IsFalse(SpawnPoolManager.DropsForAnOpenMission(copy, Pool(copy, mutated)), "nobody on Miasma Mutations");
            foreach (var pool in new[] { thorium, mutated, mox })
                ClearLongAgo(harness, copy, pool);
            Assert.AreEqual(0, Alive(copy, thorium), "a Thorium pool stays dead");
            Assert.AreEqual(0, Alive(copy, mutated), "and a Mutated one");
            Assert.IsTrue(Alive(copy, mox) > 0, "a Mox pool is back");

            Accept(harness, Giver(copy, PoolsRetreadCavesNpcsV1.Donius), Mutations);
            Assert.IsTrue(SpawnPoolManager.DropsForAnOpenMission(copy, Pool(copy, mutated)), "the samples drop from it");
            Assert.IsFalse(SpawnPoolManager.DropsForAnOpenMission(copy, Pool(copy, thorium)), "not from a Thorium Miasma");
            Respawn(copy, thorium, mutated);
            Assert.AreEqual(0, Alive(copy, thorium), "the Thorium pool still");
            Assert.AreEqual((int)PoolsRetreadCavesNpcsV1.PerPool, Alive(copy, mutated), "back while the samples are wanted");

            // Not before the squad's respawn time, though.
            ClearLongAgo(harness, copy, mutated, minutesAgo: 10);
            Assert.AreEqual(0, Alive(copy, mutated), "ten minutes is not the respawn time");
        }

        /// <summary>
        /// The supply crate by the dead soldiers holds its three items; the seven mines stand on the Eastern Fringe's floor
        /// on the way to the Mad Bomber, each set off by a player stepping on it, once until the squad's respawn time.
        /// </summary>
        [TestMethod]
        public void TheCrateHoldsThreeItemsAndTheMinesGoOffUnderfoot()
        {
            using var harness = WildernessRuntimeTestHarness.Create();
            var roll = PlacedUsables.Roll;
            var clock = PlacedUsables.Now;
            var now = 10_000_000L;
            MapChannel copy = null;

            try
            {
                Assert.AreEqual(V2.Mines.Length, PlacedUsables.Load(harness.World.WorldUsableEntries.AsNoTracking().Where(row => row.MapContextId == Caves).ToList()));
                Assert.AreEqual(1, WorldContainers.Load(harness.World.WorldContainerEntries.AsNoTracking().Where(row => row.MapContextId == Caves).ToList(),
                    harness.World.WorldContainerItemEntries.AsNoTracking().ToList()));
                copy = IntoCaves(harness);
                PlacedUsables.Forget(copy);
                WorldContainers.Forget(copy);
                Assert.AreEqual(V2.Mines.Length, PlacedUsables.Place(copy));
                Assert.AreEqual(1, WorldContainers.Place(copy));

                var crate = WorldContainers.LiveOf(copy, V2.Crate);
                Assert.IsNotNull(crate, "the crate in the copy");
                Assert.AreEqual(V2.CrateClass, (uint)crate.Placement.ClassId);
                CollectionAssert.AreEquivalent(V2.CrateItems.Select(item => (item.Template, item.Quantity)).ToArray(), crate.Placement.Items.ToArray());
                Assert.AreEqual(V2.CrateResetSeconds * 1000L, crate.Placement.ResetMs);
                AssertOnTheGround(copy, crate.Object.Position, "the crate");

                PlacedUsables.Roll = (min, max) => min + (max - min) / 2;
                PlacedUsables.Now = () => now;
                var mines = V2.Mines.Select(mine => PlacedUsables.LiveOf(copy, mine.Id)).ToArray();
                foreach (var mine in mines)
                {
                    Assert.AreEqual((PlacedUsables.Kind.Mine, UseObjectState.TsState0), (mine.Placement.Kind, mine.State), $"mine {mine.Placement.Id}");
                    AssertOnTheGround(copy, mine.Object.Position, $"mine {mine.Placement.Id}");
                    AssertPath(copy, mine.Object.Position, ToVector(V2.BomberAt), $"mine {mine.Placement.Id} to the Mad Bomber");
                    Assert.IsTrue(Flat(mine.Object.Position, ToVector(V2.BomberAt)) < 90, $"mine {mine.Placement.Id} on the way to him");
                }

                var player = harness.Client.Player;
                var health = player.Attributes[Attributes.Health];
                health.Current = health.CurrentMax;
                harness.MoveTo(ToVector(V2.BomberAt));
                PlacedUsables.Worker(copy);
                Assert.IsTrue(mines.All(mine => mine.State == UseObjectState.TsState0), "none within 2.5 m of where he stands");

                var stepped = mines[4];
                harness.MoveTo(stepped.Object.Position + new Vector3(1.5f, 0, 0));
                harness.Drain();
                var before = health.Current;
                PlacedUsables.Worker(copy);
                Assert.AreEqual(UseObjectState.TsState1, stepped.State, "set off");
                Assert.IsTrue(before - health.Current is > 0 and <= (int)V2.MineDamageMax, $"hurt by it: {before - health.Current}");
                Assert.IsTrue(mines.Where(mine => mine != stepped).All(mine => mine.State == UseObjectState.TsState0), "the others still armed");

                before = health.Current;
                harness.MoveTo(stepped.Object.Position);
                now += V2.MineResetSeconds * 1000L - 1;
                PlacedUsables.Worker(copy);
                Assert.AreEqual(before, health.Current, "spent until the squad's respawn time");
                Assert.AreEqual(UseObjectState.TsState1, stepped.State);

                harness.MoveTo(ToVector(V2.BomberAt));
                now += 1;
                PlacedUsables.Worker(copy);
                Assert.AreEqual(UseObjectState.TsState0, stepped.State, "armed again");
                harness.MoveTo(stepped.Object.Position);
                PlacedUsables.Worker(copy);
                Assert.AreEqual(UseObjectState.TsState1, stepped.State, "and goes off again");
                Assert.IsTrue(health.Current < before);
            }
            finally
            {
                PlacedUsables.Roll = roll;
                PlacedUsables.Now = clock;
                if (copy != null)
                {
                    PlacedUsables.Forget(copy);
                    WorldContainers.Forget(copy);
                }
                PlacedUsables.Load(null);
                PlacedUsables.Reset();
                WorldContainers.Load(null, null);
                WorldContainers.Reset();
            }
        }

        /// <summary>What the NPC says when talked to with nothing else to talk about: its line.</summary>
        private static int Greeting(WildernessRuntimeTestHarness harness, Creature npc)
        {
            var conversation = Conversation(harness, npc);
            return conversation.TryGetValue(ConversationType.Greeting, out var greeting) || conversation.TryGetValue(ConversationType.ImportantGreering, out greeting)
                ? (int)greeting
                : -1;
        }

        private static SpawnPool Pool(MapChannel copy, uint id) => copy.SpawnPools.Single(pool => pool.DbId == id);

        private static int Alive(MapChannel copy, uint pool) =>
            Here(copy).Count(creature => creature.SpawnPool?.DbId == pool && creature.State != CharacterState.Dead);

        /// <summary>The pool's creatures killed, the last of them <paramref name="minutesAgo"/> ago, and the pool's turn come again.</summary>
        private static void ClearLongAgo(WildernessRuntimeTestHarness harness, MapChannel copy, uint pool, int minutesAgo = 46)
        {
            Pooled(harness, copy, pool);
            foreach (var creature in Here(copy).Where(creature => creature.SpawnPool?.DbId == pool && creature.State != CharacterState.Dead).ToList())
            {
                creature.Attributes[Attributes.Health].Current = 0;
                harness.Creatures.HandleCreatureKill(copy, creature, null);
            }
            harness.Drain();
            Assert.AreNotEqual(0L, Pool(copy, pool).ClearedAtUtcMs, $"pool {pool} cleared");
            Pool(copy, pool).ClearedAtUtcMs = (long)(harness.Maps.UtcNow() - DateTime.UnixEpoch).TotalMilliseconds - minutesAgo * 60_000L;
            Respawn(copy, pool);
        }

        private static void Respawn(MapChannel copy, params uint[] pools)
        {
            foreach (var id in pools)
                Pool(copy, id).UpdateTimer = 0;
            Spawn(copy, pools);
        }
    }
}
