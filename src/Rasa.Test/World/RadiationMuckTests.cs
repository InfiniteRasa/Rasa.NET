using System;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace Rasa.Test.World
{
    using Rasa.Data;
    using Rasa.Game;
    using Rasa.Managers;
    using Rasa.Packets;
    using Rasa.Packets.MapChannel.Server;
    using Rasa.Packets.Protocol;
    using Rasa.Structures;

    /// <summary>
    /// Ustor Yard's Bane goo (RadiationMuck): the lakes the yard places, and Radiation Poison on whoever wades in one.
    /// </summary>
    [TestClass]
    [DoNotParallelize]
    public class RadiationMuckTests
    {
        private const string Ustor = "adv_foreas_valverde_plateau_ustoryard";
        private long _now;
        private int _roll;

        [TestInitialize]
        public void Start()
        {
            _now = 1_000_000;
            _roll = 150;
            RadiationMuck.Now = () => _now;
            RadiationMuck.Roll = (min, max) => _roll;
        }

        [TestCleanup]
        public void End() => RadiationMuck.Reset();

        [TestMethod]
        public void TheYardPlacesSevenGooLakesEachASquareOfItsSize()
        {
            var lakes = MuckSurfaces.ByMap[Ustor];
            Assert.HasCount(7, lakes);
            CollectionAssert.AreEquivalent(new[] { 128f, 64f, 64f, 32f, 32f, 32f, 32f },
                lakes.Select(lake => MathF.Round(Vector2.Distance(new(lake.X1, lake.Z1), new(lake.X2, lake.Z2)))).ToArray());
            foreach (var lake in lakes)
                Assert.AreEqual(Vector2.Distance(new(lake.X1, lake.Z1), new(lake.X2, lake.Z2)),
                    Vector2.Distance(new(lake.X2, lake.Z2), new(lake.X3, lake.Z3)), 0.05f, "a square");
            Assert.IsFalse(MuckSurfaces.ByMap.Keys.Any(LavaSurfaces.ByMap.ContainsKey), "goo is not lava");
        }

        /// <summary>
        /// Wading: under the goo the navmesh is its bed (Waste Disposal's pool by the prisoner's rock, 174.94 under goo at
        /// 175.58); the ground about it, the prisoner's rock and her patrol's place are higher, and are not goo.
        /// </summary>
        [TestMethod]
        public void InTheGooIsOverALakeWithFeetBetweenItsBedAndItsSurface()
        {
            Assert.IsTrue(RadiationMuck.InMuck(Ustor, new Vector3(33, 174.94f, 118)), "on the waste pool's bed");
            Assert.IsTrue(RadiationMuck.InMuck(Ustor, new Vector3(33, 175.58f, 118)), "at its surface");
            Assert.IsTrue(RadiationMuck.InMuck(Ustor, new Vector3(290, 163.4f, -150)), "a lake by the station, on its bed");
            Assert.IsTrue(RadiationMuck.InMuck(Ustor, new Vector3(297, 168.5f, 137)), "the turned lake, on its bed");
            Assert.IsFalse(RadiationMuck.InMuck(Ustor, new Vector3(19, 178.15f, 121)), "the prisoner's rock");
            Assert.IsFalse(RadiationMuck.InMuck(Ustor, new Vector3(42, 177.42f, 104)), "her patrol's ground");
            Assert.IsFalse(RadiationMuck.InMuck(Ustor, new Vector3(100, 177.2f, 0)), "ground over the big lake's plane");
            Assert.IsFalse(RadiationMuck.InMuck(Ustor, new Vector3(33, 175.58f + RadiationMuck.Above + 0.05f, 118)), "the bank");
            Assert.IsFalse(RadiationMuck.InMuck(Ustor, new Vector3(33, 175.58f - RadiationMuck.Depth - 0.05f, 118)), "under it");
            Assert.IsFalse(RadiationMuck.InMuck(Ustor, new Vector3(358, 169.41f, -14)), "Rapp");
            Assert.IsFalse(RadiationMuck.InMuck("adv_foreas_valverde_plateau", new Vector3(33, 175f, 118)), "another map");
        }

        [TestMethod]
        public void WadingInPoisonsAtOnceAndEveryThreeSeconds()
        {
            using var world = Yard();
            var client = Stand(world, Wading, health: 5000);

            RadiationMuck.Worker(world.Map);

            var sent = Sent(client);
            var attached = sent.OfType<GameEffectAttachedPacket>().Single();
            Assert.AreEqual(RadiationMuck.EffectTypeId, attached.EffectTypeId);
            Assert.AreEqual(1u, attached.EffectLevel);
            Assert.AreEqual(0UL, attached.SourceId, "from nobody");
            Assert.IsTrue(attached.IsDebuff);
            var hit = sent.OfType<GameEffectTickPacket>().Single().Entries.Single();
            Assert.AreEqual(150, hit.Amount);
            Assert.AreEqual(DamageType.Environmental, hit.DamageType);
            Assert.AreEqual(5000 - 150, client.Player.Attributes[Attributes.Health].Current);
            Assert.IsTrue(RadiationMuck.PoisonOn(client.Player).Environmental);

            _now += RadiationMuck.IntervalMs - 1;
            RadiationMuck.Worker(world.Map);
            Assert.AreEqual(0, Ticks(client), "not before three seconds");
            _now += 1;
            RadiationMuck.OnMove(client);
            Assert.AreEqual(1, Ticks(client), "a move finds it as the worker does");
            Assert.AreEqual(5000 - 300, client.Player.Attributes[Attributes.Health].Current);
        }

        [TestMethod]
        public void ItComesOffASecondAfterWadingOut()
        {
            using var world = Yard();
            var client = Stand(world, Wading, health: 5000);
            RadiationMuck.Worker(world.Map);
            Sent(client);

            client.Player.Position = new Vector3(19, 178.15f, 121);
            _now += RadiationMuck.LeaveGraceMs - 1;
            RadiationMuck.Worker(world.Map);
            Assert.IsNotNull(RadiationMuck.PoisonOn(client.Player));
            _now += 1;
            RadiationMuck.Worker(world.Map);
            Assert.IsNull(RadiationMuck.PoisonOn(client.Player));
            Assert.HasCount(1, Sent(client).OfType<GameEffectDetachedPacket>().ToArray());
            _now += 10_000;
            RadiationMuck.Worker(world.Map);
            Assert.AreEqual(0, Ticks(client));
        }

        [TestMethod]
        public void TheDoseThatTakesTheLastHealthKills()
        {
            using var world = Yard();
            var client = Stand(world, Wading, health: 100);
            RadiationMuck.Worker(world.Map);
            var hit = Sent(client).OfType<GameEffectTickPacket>().Single().Entries.Single();
            Assert.IsTrue(hit.DeathBlow);
            Assert.AreEqual(0, client.Player.Attributes[Attributes.Health].Current);
        }

        [TestMethod]
        public void AMapWithNoGooIsLeftAlone()
        {
            using var world = new WorldTestContext();
            world.Map.MapInfo.MapName = "adv_foreas_valverde_plateau";
            var client = Stand(world, Wading);
            RadiationMuck.Worker(world.Map);
            Assert.IsEmpty(Sent(client));
            Assert.AreEqual(1000, client.Player.Attributes[Attributes.Health].Current);
        }

        private static readonly Vector3 Wading = new(33, 174.94f, 118);

        private static WorldTestContext Yard()
        {
            var world = new WorldTestContext();
            world.Map.MapInfo.MapName = Ustor;
            return world;
        }

        private static Client Stand(WorldTestContext world, Vector3 at, int health = 1000)
        {
            var client = world.CreateClient(at.X, at.Z);
            client.Player.Position = at;
            client.Player.State = CharacterState.Normal;
            client.Player.Attributes[Attributes.Health] = new ActorAttributes(Attributes.Health, health, health, health, 0, 0);
            client.Player.Attributes[Attributes.Armor] = new ActorAttributes(Attributes.Armor, 0, 0, 0, 0, 0);
            CellManager.Instance.AddToWorld(client);
            WorldTestContext.Drain(client);
            return client;
        }

        private static PythonPacket[] Sent(Client client) =>
            WorldTestContext.Drain(client).Select(packet => packet.Message).OfType<CallMethodMessage>()
                .Select(message => message.Packet).ToArray();

        private static int Ticks(Client client) => Sent(client).OfType<GameEffectTickPacket>().Count();
    }
}
