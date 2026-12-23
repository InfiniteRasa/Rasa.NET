using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;


namespace Rasa.Services.Preloader.Missions.Abyss
{
    using T = AbyssTampeiiV1;

    /// <summary>Arizin can join before or after the fight. The conversation at the rack
    /// requires both Sundeen's death and Arizin's arrival on this assignment.</summary>
    internal static class AbyssWarheadV1
    {
        private const uint Mission = T.Warhead;
        private const uint SundeenDead = 1364001, AtRack = 1364002, Arrival = 11;
        private static readonly ScenePosition AtWarhead = new(-151, 7.18f, 114);

        public static void Add(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Mission, "The Warhead", 11231, T.Gervin, T.Arizin, 48);
            mission.Reward(110000, 8800, new uint[] { 48117, 14635, 115942, 15176 });
            mission.Scenario(1, "Sundeen defeated", 1);
            mission.Scenario(2, "Screwdriver found", 1);
            mission.Scenario(21, "Sundeen guards the missile rack", 0);
            mission.Scenario(22, "Arizin follows", 0);
            mission.Scenario(23, "Arizin works on the warhead", 0);
            mission.Objective(1, 11349, 11350, 0, MissionObjectiveState.Incomplete);
            mission.Objective(2, 11351, 11352, 1, MissionObjectiveState.Inactive, counterTextId: 11834);
            mission.Objective(4, 11248, 11249, 2, MissionObjectiveState.Inactive);
            mission.Objective(9, 11836, 11837, 3, MissionObjectiveState.Inactive);
            mission.Objective(5, 11236, 11237, 4, MissionObjectiveState.Inactive, counterTextId: 11839);
            mission.Objective(6, 11238, 11239, 5, MissionObjectiveState.Inactive);
            mission.Objective(10, 12238, 12239, 6, MissionObjectiveState.Inactive);
            mission.Objective(7, 11240, 11241, 7, MissionObjectiveState.Inactive, counterTextId: 11242);
            mission.Objective(8, 11243, 11244, 8, MissionObjectiveState.Inactive);
            mission.Objective(Arrival, 11248, 11249, 9, MissionObjectiveState.Inactive, required: false);
            foreach (var n in new uint[] { 1, 2, 4, 9, 5, 6, 10, 7, 8, Arrival })
                mission.Transition(n);
            mission.Transition(4, 2, 2);

            var scene = AbyssSquadV1.Scene(T.Map);
            var sundeen = new ScenePosition(-161, 8.3f, 112);
            mission.Reach(1, T.Map, T.Missile, 12);
            mission.Action(1, 1, MissionActionKind.SetPlayerFlag, playerFlag: SundeenDead, playerFlagValue: 0);
            mission.Action(1, 2, MissionActionKind.SetPlayerFlag, playerFlag: AtRack, playerFlagValue: 0);
            mission.Next(1, 2, 3);
            mission.Next(1, 4, 5);
            mission.Start(1, 21, 7);
            scene.Sequences[21] = new SceneSequenceDefinition();
            scene.Fight("sundeen", Mission, T.Sundeen, sundeen, 21, 2, 1);
            mission.Result(2, 1, 1);
            mission.Mark(2, sundeen, map: T.Map);
            mission.Action(2, 1, MissionActionKind.SetPlayerFlag, playerFlag: SundeenDead, playerFlagValue: 1);

            mission.Conversation(4, 1552);
            mission.Conversation(4, 1552, 881, 2);
            mission.Mark(4, T.ArizinAt, map: T.Map);
            foreach (var branch in new uint[] { 1, 2 })
            {
                mission.Next(4, 9, 1, branch);
                mission.Next(4, Arrival, 3, branch);
                mission.Action(4, 5, MissionActionKind.StartScenario, scenario: 22, transition: branch);
            }
            T.Escort(scene, "arizin-trail", T.Arizin, T.MobileArizin, T.ArizinAt, 22, follows: true);
            scene.HiddenObjectiveIds = new() { Arrival };
            mission.Area(Arrival, T.Map, T.Missile.X, T.Missile.Y, T.Missile.Z, 10);
            mission.EnterArea(Arrival, Arrival);
            mission.Action(Arrival, 1, MissionActionKind.SetPlayerFlag, playerFlag: AtRack, playerFlagValue: 1);
            mission.Start(Arrival, 23, 2);
            T.Escort(scene, "arizin-warhead", T.Arizin, T.Arizin, AtWarhead, 23, "arizin-trail");
            foreach (var n in new uint[] { 9, 6, 10, 8 })
            {
                mission.Conversation(n, 1552);
                mission.Mark(n, AtWarhead, map: T.Map);
            }
            mission.Next(9, 5);
            var tools = new ScenePosition(-117, 4.55f, 90);
            const string driver = "flat-head";
            scene.Issued(driver, 97534);
            scene.Device("toolbox", Mission, 5, 5, tools, 7934, 0, 200, 201, scenario: 2, step: 1)
                .Character.Add(new IssueMissionItemIntent("take-screwdriver", Mission, driver, 97534, 1));
            mission.Result(5, 1, 1, scenario: 2);
            mission.Mark(5, tools, map: T.Map);
            mission.Next(5, 6);
            mission.Spend(Mission, 6, driver);
            mission.Next(6, 10, 2);
            mission.Next(10, 7);
            mission.Progress(7, MissionProgressEventKind.ItemAcquired, 25676, 1);
            mission.Mark(7, T.ClayjoAt, map: T.Map);
            mission.Next(7, 8);
            mission.Pay(8);

            var clear = new FlagRequirement(SundeenDead, 1);
            scene.Dialogue = new()
            {
                new(4, 1552, 1, transitionId: 1, requirement: clear),
                new(4, 1552, 881, transitionId: 2, requirement: new NotRequirement(clear)),
                new(9, 1552, 1, transitionId: 1, requirement: new AllRequirements(new MissionRequirement[] { clear, new FlagRequirement(AtRack, 1) })),
                new(6, 1552, 1, transitionId: 1),
                new(10, 1552, 1, transitionId: 1),
                new(8, 1552, 1, transitionId: 1)
            };
            // He may have died before the chip was needed. Use his own respawn time in a squad copy.
            scene.Actors["clayjo"] = new SceneActorDefinition("clayjo", SceneActorKind.PublicSpawn, T.Clayjo);
            scene.Items.Add(AbyssObjectivesV1.Drop("safety-chip", 97544, 1, T.Clayjo, 7, T.Map));
            scene.ExistingFactObjectiveIds = new() { 7 };
            mission.Sources(Mission, "11231. Major Gervin 9436, Sundeen 9455, Arizin 9437/1552, Cla'yjo 9459. Variants 1 " +
                "and 881 on 4. Flat-head screwdriver 25660 and safety chip 25676. Objective 7 keeps the client's 11242 counter.",
                "The_Warhead", "Escort Arizin, find a screwdriver, recover the chip. 110000 XP, 8800 credits. Cryogenic " +
                "injector gun, rifle, sonic RPG launcher or pulse chaingun.",
                "Level 48, versions 48117, 14635, 115942 and 15176. Fight by the missile rack, escort and check for arrival, " +
                "tool chest and guaranteed personal chip drop, placement and combat values.");
            mission.Enable(scene);
        }
    }
}
