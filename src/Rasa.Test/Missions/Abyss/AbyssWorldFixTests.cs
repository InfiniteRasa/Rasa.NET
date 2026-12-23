using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Rasa.Managers;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Test.Missions.Wilderness;

namespace Rasa.Test.Missions.Abyss
{
    [TestClass, DoNotParallelize]
    public class AbyssWorldFixTests
    {
        [TestMethod]
        public void ConfirmationRequiresExactlyOneExplicitResponseAtIndexOne()
        {
            var fixture = MissionContentFixture.CreateValid();
            var mission = new MissionContentLoader().Load(fixture.CreateRepository()).Definitions[321].Mission;
            var choices = new Dictionary<int, uint> { [1] = 20 };
            var topic = new MissionDialogueTopicDefinition(10, 77, 11, MissionDialogueKind.Choice,
                choices: choices, singleAnswer: true);
            var decoded = JsonSerializer.Deserialize<MissionDialogueTopicDefinition>(
                JsonSerializer.Serialize(topic, MissionContentCodec.Options), MissionContentCodec.Options);
            Assert.IsTrue(decoded.SingleAnswer);
            Assert.IsTrue(mission.WithDialogue(new[] { decoded }).IsOperational);

            void Invalid(MissionDialogueTopicDefinition bad) =>
                Assert.IsFalse(mission.WithDialogue(new[] { bad }).IsOperational);
            Invalid(new(10, 77, 11, MissionDialogueKind.Choice, choices: choices));
            Invalid(new(10, 77, 11, MissionDialogueKind.Reminder, singleAnswer: true));
            Invalid(new(10, 77, 11, transitionId: 20, singleAnswer: true));
            choices[2] = 20;
            Invalid(new(10, 77, 11, MissionDialogueKind.Choice, choices: choices, singleAnswer: true));
            choices.Remove(1);
            Invalid(new(10, 77, 11, MissionDialogueKind.Choice, choices: choices, singleAnswer: true));
        }

        [TestMethod]
        public void ExistingWorldUpgradesAndRollsBackWithoutResettingPlacementOrOtherSlots()
        {
            const string first = "20271223001000_Abyss_warhead_launcher";
            using var h = WildernessRuntimeTestHarness.Create();
            var world = h.World;
            var migrator = world.GetService<IMigrator>();
            int Count(string sql) => world.Database.SqlQueryRaw<int>(sql).AsEnumerable().Single();
            void Verify(bool upgraded)
            {
                var min = upgraded ? 891 : 1001;
                Assert.AreEqual(6, Count("SELECT COUNT(*) AS Value FROM teleporter a JOIN local_teleporter_link l " +
                    "ON a.id = l.from_teleporter_id JOIN teleporter b ON b.id = l.to_teleporter_id " +
                    $"WHERE a.id BETWEEN {min} AND {min + 5} AND b.id BETWEEN {min} AND {min + 5} " +
                    "AND a.map_context_id = b.map_context_id AND a.type = 1 AND b.type = 1 AND ABS(a.id - b.id) = 1"));
                Assert.AreEqual(1, Count($"SELECT COUNT(*) AS Value FROM teleporter WHERE id = {min} AND rotation = 17"));
                Assert.AreEqual(1, Count($"SELECT COUNT(*) AS Value FROM creature WHERE id = 810002 AND action2 = {(upgraded ? 810002 : 55049)}"));
                Assert.AreEqual(2, Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (810017,810029) " +
                    $"AND action1 = 70004 AND action2 = {(upgraded ? 810017 : 68055)}"));
                Assert.AreEqual(3, Count("SELECT COUNT(*) AS Value FROM creature WHERE id IN (810065,810066,810067) " +
                    $"AND action1 = {(upgraded ? 810065 : 53001)} AND action2 = 53002"));
                Assert.AreEqual(upgraded ? 3 : 0, Count("SELECT COUNT(*) AS Value FROM creature_action WHERE " +
                    "(id = 810002 AND action_id = 470 AND action_arg_id = 1 AND damage_type = 2) OR " +
                    "(id = 810017 AND action_id = 174 AND action_arg_id = 50 AND range_max = 3) OR " +
                    "(id = 810065 AND action_id = 452 AND action_arg_id = 1 AND damage_type = 13)"));
                Assert.AreEqual(upgraded ? 1 : 0, Count("SELECT COUNT(*) AS Value FROM mission_scene_binding " +
                    "WHERE mission_id = 1950 AND bindings LIKE '%\"singleAnswer\":true%'"));
            }

            migrator.Migrate(first);
            world.Database.ExecuteSqlRaw("UPDATE teleporter SET rotation = 17 WHERE id = 1001");
            Verify(false);
            migrator.Migrate();
            Verify(true);
            Assert.IsFalse(h.Manager.LoadMissions().BlocksReadiness);
            migrator.Migrate(first);
            Verify(false);
            world.Database.ExecuteSqlRaw("UPDATE creature SET action2 = 0 WHERE id = 810017");
            migrator.Migrate();
            Assert.AreEqual(1, Count("SELECT COUNT(*) AS Value FROM creature WHERE id = 810017 AND action2 = 0"));
        }
    }
}
