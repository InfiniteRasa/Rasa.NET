using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Data;
using Rasa.Game;
using Rasa.Managers;
using Rasa.Packets;
using Rasa.Packets.Mission.Server;
using Rasa.Structures;
using Rasa.Test.Missions.Ashen;
using Rasa.Test.Missions.Marshes;
using Rasa.Test.Missions.Plateau;
using Rasa.Test.Missions.Wilderness;
using Rasa.Structures.World;

namespace Rasa.Test.Missions.Abyss
{
    using static AbyssIcarusTests;
    using static AbyssRuntime;
    using static MarshesFalconHoldTests;
    using static MarshesPaludosTests;
    using static PlateauCampResistanceTests;
    using P = MarshesPreoDasTests;
    using R = WildernessRanjaGorgeTests;
    using static AbyssInstance;
    using E = MarshesEscortsTests;
    using I = AshenIndraFacilityTests;

    [TestClass, DoNotParallelize]
    public class AbyssTampeiiTests
    {
        [TestInitialize] public void Clock() => PlateauGiantKillerSquadTests.UseClock();
        [TestCleanup] public void Restore() => PlateauGiantKillerSquadTests.RestoreClock();

        internal static void Doors(MapChannel copy, params string[] open)
        {
            TampeiiDoors.Worker(copy);
            var all = copy.DynamicObjects.Where(o => o.ScenarioKey?.StartsWith("tampeii-", StringComparison.Ordinal) == true).ToArray();
            Assert.HasCount(5, all);
            foreach (var name in new[] { "entry", "smoke", "monitors", "hall", "seal" })
            {
                var door = all.Single(o => o.ScenarioKey == $"tampeii-{name}");
                Assert.AreEqual(open.Contains(name) ? UseObjectState.DoorStateOpen : UseObjectState.DoorStateClosed, door.StateId, name);
                Assert.IsTrue(door.IsInWorld);
            }
        }

        internal static void Take(WildernessRuntimeTestHarness h, MapChannel copy, Creature giver, uint id)
        {
            Assert.HasCount(4, R.Offer(h, giver, id).SelectableReward);
            Accept(h, giver, id);
            h.Manager.Scenes.Resume(h.Client);
            Tick(h, copy);
        }

        private static void Tick(WildernessRuntimeTestHarness h, MapChannel copy)
        {
            E.Tick(h, copy, 250);
            E.Tick(h, copy, 250);
        }

        [TestMethod]
        public void KeysToTheCityOpensEachDoorOnceAndDanaherWithholdsTheLastKeyUntilTheSweeperFalls()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Enter(h, 2155);
            Doors(copy);
            var mikan = Npc(copy, 810059);
            var danaher = Npc(copy, 810062);
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, danaher, 1365));
            Take(h, copy, mikan, 1350);
            Doors(copy, "entry");
            Use(h, copy, 1350, "smoke");
            Assert.AreEqual(MissionObjectiveState.Inactive, Objective(h, 1350, 6));
            TryOtherFloor(h, copy, 1350, "storage");
            Use(h, copy, 1350, "storage");
            Assert.AreEqual(1U, R.Held(h, 97515));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1350));
            Assert.AreEqual(0U, R.Held(h, 97515));
            Doors(copy, "entry");
            Take(h, copy, mikan, 1350);
            Use(h, copy, 1350, "storage");
            I.Restart(h, copy, 1350);
            Use(h, copy, 1350, "smoke");
            Assert.AreEqual(0U, R.Held(h, 97515));
            Tick(h, copy);
            Assert.AreEqual(56U, (uint)P.SceneObject(h, copy, 1350, "alarm").StateId);
            Assert.AreEqual(121U, (uint)P.SceneObject(h, copy, 1350, "smoke").StateId);
            Doors(copy, "entry", "smoke");
            foreach (var n in new[] { 3, 1, 2 })
            {
                var obj = P.SceneObject(h, copy, 1350, $"security-{n}");
                Assert.AreEqual(900U, obj.CurrentHitPoints);
                Shoot(h, copy, obj, 899);
                Assert.AreEqual(1U, obj.CurrentHitPoints);
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1350, 7));
                Shoot(h, copy, obj, 1);
            }
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1350, 7));
            Use(h, copy, 1350, "monitor");
            Doors(copy, "entry", "smoke", "monitors");
            Assert.IsNull(E.SceneCreature(h, copy, 1350, "sweeper"));
            Talk(h, danaher, 1350, 3);
            Tick(h, copy);
            Fight(h, copy, 1350, "sweeper", 810064);
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1350, 4));
            FailedTurnInPaysNothing(h, danaher, 1350, 0);
            TurnIn(h, danaher, 1350, 110000, 8800);
            Doors(copy, "entry", "smoke", "monitors", "hall");
            Assert.IsTrue(PlateauRetreadCampTests.Offers(h, danaher, 1365));
        }

        private static Creature Stage(WildernessRuntimeTestHarness h, MapChannel copy, Creature contact, uint id, string role)
        {
            Tick(h, copy);
            var actor = E.SceneCreature(h, copy, id, role);
            Assert.IsNotNull(actor, role);
            Assert.IsFalse(MissionNpcVisibility.IsShownTo(h.Client, contact, h.Manager), role);
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, actor, h.Manager), role);
            return actor;
        }

        // The speaking escort is removed by the reward. A new conversation is possible only
        // with the public contact, who must not offer this mission or pay for it again.
        private static void PayEscort(WildernessRuntimeTestHarness h, Creature escort, Creature contact, uint mission, int choice = 0)
        {
            R.CompleteAndCheckReward(h, escort, mission, choice, 110000, 8800);
            Assert.AreEqual(1, h.Drain().OfType<MissionRewardedPacket>().Count(packet => packet.MissionId == mission));
            Tick(h, h.Client.Player.MapChannel);
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, contact, h.Manager));
            Assert.IsNull(E.SceneCreature(h, h.Client.Player.MapChannel, mission, escort.SpawnPool.SceneActorRole));
            Assert.IsFalse(PlateauRetreadCampTests.Offers(h, contact, mission));
            var after = h.Context.ReadRewardTotals();
            Assert.IsFalse(h.Manager.CompleteOfferedMission(h.Client, contact.EntityId, mission, 0));
            Assert.AreEqual(after, h.Context.ReadRewardTotals());
        }

        private static void Reply(WildernessRuntimeTestHarness h, Creature npc, uint mission, uint objective, uint flag)
        {
            var topics = (List<CompleteableObjectives>)Conversation(h, npc)[ConversationType.ObjectiveComplete];
            Assert.AreEqual(((int)mission, (int)objective, (int)flag),
                topics.Select(t => (t.MissionId, t.ObjectiveId, t.PlayerFlagId)).Single());
            Assert.IsFalse(h.Manager.CompleteOfferedObjective(h.Client, npc.EntityId, mission, objective, flag == 1 ? 881U : 1U));
            Assert.IsTrue(h.Manager.CompleteOfferedObjective(h.Client, npc.EntityId, mission, objective, flag));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, mission, objective));
        }

        private static void Reminder(WildernessRuntimeTestHarness h, Creature danaher, int objective, int flag)
        {
            var topics = (List<AmbientObjectives>)Conversation(h, danaher)[ConversationType.ObjectiveAmbient];
            Assert.AreEqual((1365, objective, flag), topics.Select(t => (t.MissionId, t.ObjectiveId, t.PlayerFlagId)).Single());
            foreach (var variant in new[] { 1U, 880U, (uint)flag })
                Assert.IsFalse(h.Manager.CompleteOfferedObjective(h.Client, danaher.EntityId, 1365, (uint)objective, variant));
            Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1365, (uint)objective));
        }

        [TestMethod]
        public void DanaherFollowsOnlyTheOwnerAndChecksBothOtherJobsBeforeOpeningTheSeal()
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Enter(h, 2155);
            AbyssIcarusTests.SeedCompleted(h, 1350);
            Doors(copy, "entry", "smoke", "monitors", "hall");
            var contact = Npc(copy, 810062);
            Take(h, copy, contact, 1365);
            var guide = Stage(h, copy, contact, 1365, "danaher-leading");
            Assert.AreEqual(h.Client.Player.Id, guide.SpawnPool.FollowOwnerCharacterId);
            using (var mate = new I.SquadMate(h, copy, contact, 0, []))
            {
                Assert.IsTrue(MissionNpcVisibility.IsShownTo(mate.Client, contact, h.Manager));
                Assert.IsFalse(MissionNpcVisibility.IsShownTo(mate.Client, guide, h.Manager));
            }
            var start = guide.Position;
            h.MoveTo(start + Vector3.UnitZ * 10);
            for (var n = 0; n < 12; n++)
                E.Tick(h, copy, 250);
            Assert.IsGreaterThan(1f, Vector3.Distance(start, guide.Position));
            Assert.IsTrue(h.Manager.TryAbandon(h.Client, 1365));
            Tick(h, copy);
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, contact, h.Manager));
            Take(h, copy, contact, 1365);
            Step(h, new(75, 32.53f, -24), new(110, 39.85f, -23));
            var hall = Stage(h, copy, contact, 1365, "danaher-hall");
            Assert.IsNull(E.SceneCreature(h, copy, 1365, "danaher-leading"));
            Talk(h, hall, 1365, 2);
            var fields = Stage(h, copy, contact, 1365, "danaher-fields");
            Assert.AreEqual(h.Client.Player.Id, fields.SpawnPool.FollowOwnerCharacterId);
            Step(h, new(-63, 1.28f, 176), new(-63, 0.15f, 150));
            I.Restart(h, copy, 1365);
            var door = Stage(h, copy, contact, 1365, "danaher-seal");
            Reminder(h, door, 4, 879);
            AbyssIcarusTests.SeedCompleted(h, 1362);
            Reply(h, door, 1365, 4, 880);
            Assert.IsTrue(SpawnPoolManager.Instance.IsNamedPublicSpawn(810067));
            Assert.IsTrue(SpawnPoolManager.Instance.IsNamedPublicSpawn(810070));
            Spawn(copy, 810067, 810070);
            foreach (var pool in new[] { 810067U, 810070U, 810067U })
            {
                if (R.Held(h, 97533) == 2)
                {
                    Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810067));
                    SpawnPoolManager.Instance.SpawnPoolWorker(copy, 34999);
                    Assert.IsFalse(Alive(copy).Any(c => c.DbId == 810067));
                    SpawnPoolManager.Instance.SpawnPoolWorker(copy, 1);
                    Assert.AreEqual(2, Alive(copy).Count(c => c.DbId == 810067));
                }
                Assert.IsTrue(Alive(copy).Any(c => c.DbId == 810067 && c.SpawnPool?.DbId == pool));
                var loot = AshenScavengerTests.Kill(h, copy, 810067, [pool]);
                Assert.IsTrue(Holds(loot, 97533));
                Assert.AreEqual(MissionObjectiveState.Incomplete, Objective(h, 1365, 5));
                PickUp(h, loot);
            }
            Assert.AreEqual(3U, R.Held(h, 97533));
            Assert.AreEqual(MissionObjectiveState.Completed, Objective(h, 1365, 5));
            Reminder(h, door, 6, 887);
            Doors(copy, "entry", "smoke", "monitors", "hall");
            AbyssIcarusTests.SeedCompleted(h, 1364);
            Talk(h, door, 1365, 6);
            FailedTurnInPaysNothing(h, door, 1365, 0);
            Assert.AreEqual(3U, R.Held(h, 97533));
            PayEscort(h, door, contact, 1365);
            Assert.AreEqual(0U, R.Held(h, 97533));
            Doors(copy, "entry", "smoke", "monitors", "hall", "seal");
            Tick(h, copy);
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, contact, h.Manager));
        }

        [TestMethod]
        [DataRow(true)]
        [DataRow(false)]
        public void ArizinWaitsForSundeenAtTheRackThenTakesTheToolAndTheRecoveredSafetyChip(bool killFirst)
        {
            using var h = WildernessRuntimeTestHarness.Create();
            var copy = Enter(h, 2155);
            var contact = Npc(copy, 810063);
            var giver = Npc(copy, 810061);
            var third = R.Offer(h, giver, 1364).SelectableReward[2].ItemTemplateId;
            Assert.AreEqual(1117U, third);
            var itemClass = h.World.ItemTemplateItemClassEntries.Single(t => t.ItemTemplateId == third).ItemClass;
            Assert.AreEqual(8451U, itemClass, "The client calls this class Sonic RPG Launcher.");
            Assert.AreEqual("Weapon_Avatar_GrenadeLauncher_Sonic_CMN_45_to_49",
                h.World.EntityClassEntries.Single(e => e.Id == itemClass).ClassName);
            Take(h, copy, giver, 1364);
            Doors(copy, "entry");
            var rack = new Vector3(-151, 8.18f, 120);
            Step(h, rack, new(-135, 4.89f, 106), new(-151, 4.18f, 108), new(-153, 5.8f, 110));
            if (killFirst)
                Fight(h, copy, 1364, "sundeen", 810065);
            Reply(h, contact, 1364, 4, killFirst ? 1U : 881U);
            var guide = Stage(h, copy, contact, 1364, "arizin-trail");
            Assert.AreEqual(h.Client.Player.Id, guide.SpawnPool.FollowOwnerCharacterId);
            Assert.IsEmpty(Topics(h, guide, 1364));
            Step(h, rack, new(-135, 4.89f, 106), new(-151, 4.18f, 108), new(-153, 5.8f, 110));
            var arizin = Stage(h, copy, contact, 1364, "arizin-warhead");
            if (!killFirst)
            {
                Assert.IsEmpty(Topics(h, arizin, 1364));
                Fight(h, copy, 1364, "sundeen", 810065);
            }
            Talk(h, arizin, 1364, 9);
            Use(h, copy, 1364, "toolbox");
            Assert.AreEqual(1U, R.Held(h, 97534));
            I.Restart(h, copy, 1364);
            arizin = Stage(h, copy, contact, 1364, "arizin-warhead");
            Talk(h, arizin, 1364, 6);
            Assert.AreEqual(0U, R.Held(h, 97534));
            Talk(h, arizin, 1364, 10);
            Assert.IsTrue(SpawnPoolManager.Instance.IsNamedPublicSpawn(810066));
            Spawn(copy, 810066);
            var chip = AshenScavengerTests.Kill(h, copy, 810066, [810066]);
            Assert.IsTrue(Holds(chip, 97544));
            PickUp(h, chip);
            Talk(h, arizin, 1364, 8);
            FailedTurnInPaysNothing(h, arizin, 1364, 0);
            Assert.AreEqual(1U, R.Held(h, 97544));
            PayEscort(h, arizin, contact, 1364, killFirst ? 2 : 0);
            Assert.AreEqual(killFirst ? 1U : 0U, R.Held(h, third));
            Assert.AreEqual(0U, R.Held(h, 115942));
            Assert.AreEqual(0U, R.Held(h, 97544));
            Tick(h, copy);
            Assert.IsTrue(MissionNpcVisibility.IsShownTo(h.Client, contact, h.Manager));
        }
    }
}
