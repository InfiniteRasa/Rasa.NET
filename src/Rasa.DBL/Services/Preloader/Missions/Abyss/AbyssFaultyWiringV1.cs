using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Services.Preloader.Missions.Plateau;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssCrossingNpcsV1;

    /// <summary>
    /// Granger's call reaches the player on arrival in the Abyss. The hidden tally counts
    /// only the patrol attacking this assignment. Reset the server flag on each approach so that
    /// abandoning after the fight cannot unlock the conversation on a new rescue.
    /// </summary>
    public static class AbyssFaultyWiringV1
    {
        public const uint MissionId = 1340;
        private const uint Locate = 1, Rescue = 2, Tally = 3, Falls = 1, Attack = 1, Defeated = 2;
        private const uint SafeFlag = 1340001;
        public static readonly ScenePosition[] Patrol =
        {
            new(-166, 552.3f, 574), new(-154, 551.3f, 578), new(-150, 551.0f, 574)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Faulty Wiring", 10952, null, null, 46);
            const uint map = AbyssMissionDataV1.MapContextId;
            mission.RadioOfferAndCompletion(
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, map));
            mission.Reward(130000, 6900, new uint[] { 33749, 24364, 39876, 19693 });
            mission.Scenario(Attack, "The patrol turns on Granger", 0);
            mission.Scenario(Defeated, "One of the patrol defeated", (uint)Patrol.Length);
            mission.Objective(Locate, 12995, 12996, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Rescue, 12997, 12998, 1, MissionObjectiveState.Inactive);
            mission.Objective(Tally, 12997, 12998, 2, MissionObjectiveState.Inactive, required: false);

            var at = N.GrangerAt;
            mission.Area(Falls, map, at.X, at.Y, at.Z, 15, 6);
            mission.Transition(Locate);
            mission.EnterArea(Locate, Falls);
            mission.Action(Locate, 1, MissionActionKind.SetPlayerFlag, playerFlag: SafeFlag, playerFlagValue: 0);
            mission.Action(Locate, 2, MissionActionKind.RevealObjective, targetObjective: Rescue);
            mission.Action(Locate, 3, MissionActionKind.ActivateObjective, targetObjective: Rescue, state: MissionObjectiveState.Incomplete);
            mission.Action(Locate, 4, MissionActionKind.RevealObjective, targetObjective: Tally);
            mission.Action(Locate, 5, MissionActionKind.ActivateObjective, targetObjective: Tally, state: MissionObjectiveState.Incomplete);
            mission.Action(Locate, 6, MissionActionKind.StartScenario, scenario: Attack);
            mission.Indicator(Locate, 1, at.X, at.Y, at.Z, 15);

            mission.Transition(Tally);
            for (var member = 1U; member <= Patrol.Length; member++)
                mission.Progress(Tally, MissionProgressEventKind.ScenarioEvent, member, (uint)Patrol.Length, counter: Defeated, trigger: member);
            mission.Action(Tally, 1, MissionActionKind.SetPlayerFlag, playerFlag: SafeFlag, playerFlagValue: 1);

            mission.Transition(Rescue);
            mission.Conversation(Rescue, N.GrangerPackage);
            mission.Action(Rescue, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Rescue, 2, at.X, at.Y, at.Z, 6);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1340",
                "Title 10952, distress call at Brimstone Falls. Locate 12995/12996, rescue 12997/12998. " +
                "Granger's conversation 12999 on 2 uses package 1749, flag 1. He mentions taking a control chip to The Director.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Updates/2008-02-26",
                "Patch notes list Faulty Wiring as radio completable.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssFaultyWiringV1",
                "ESTIMATE. Level 46, 130000 XP, 6900 credits and one armour piece. Offer on Abyss arrival. " +
                "Three personal Machina at the foot of the falls. Server flag 1340001 gates Granger. The chip handoff is in dialogue only.", 0.3);
            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { Tally },
                ObjectiveRequirements = { [Rescue] = new FlagRequirement(SafeFlag, 1) },
                DefeatSequences = new()
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            var attack = new SceneSequenceDefinition();
            scene.Sequences[Attack] = attack;
            for (var member = 1U; member <= Patrol.Length; member++)
            {
                var role = $"patrol-{member}";
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, N.Patrol, Patrol[member - 1],
                    GameplayPolicy: PlateauSilentButDeadlyV1.Hostile());
                attack.World.Add(new EnsureActorIntent($"{role}-comes", role));
                attack.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
                scene.DefeatSequences[role] = 100 + member;
                scene.Sequences[100 + member] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, Defeated, member) }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
