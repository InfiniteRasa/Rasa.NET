using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Services.Preloader.Missions.Plateau;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>Reusable interactions for the three squad maps. Every result has its own sequence
    /// and is recorded once for the current assignment, including across instance changes.</summary>
    internal static class AbyssSquadV1
    {
        public static MissionSceneDefinition Scene(uint map)
        {
            var scene = AbyssObjectivesV1.Sequence(map);
            scene.BoundMapContextId = map;
            return scene;
        }

        public static void Issued(this MissionSceneDefinition scene, string key, uint template, uint count = 1)
        {
            scene.Items ??= new();
            scene.Items.Add(new MissionItemBinding(key, template, MissionItemScope.AssignmentIssued, count,
                MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove));
        }

        public static void Supply(this MissionSceneDefinition scene, uint mission, string key, uint template, uint count = 1)
        {
            scene.Issued(key, template, count);
            scene.AcceptanceItems ??= new();
            scene.AcceptanceItems.Add(new IssueMissionItemIntent($"supply-{key}", mission, key, template, count));
        }

        public static void Spend(this AbyssMissionDataV1 mission, uint id, uint objective, string key,
            uint count = 1, uint action = 1, MissionItemScope scope = MissionItemScope.AssignmentIssued) =>
            mission.Action(objective, action, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent($"spend-{key}-{objective}", id, key, count, scope));

        public static void Start(this AbyssMissionDataV1 mission, uint objective, uint scenario, uint action = 1) =>
            mission.Action(objective, action, MissionActionKind.StartScenario, scenario: scenario);

        public static SceneSequenceDefinition Device(this MissionSceneDefinition scene, string role, uint id, uint objective, uint sequence,
            ScenePosition at, uint template, uint name, uint initial = 55, uint? used = 56, uint argument = 1,
            uint key = 0, uint scenario = 1, uint? step = null, uint create = 0, bool signal = true)
        {
            scene.AddObject(new SceneActorDefinition(role, SceneActorKind.Object, template, at,
                InitialObjectState: initial, NameOverrideId: name, KeyItemTemplateId: key,
                UseAction: new SceneObjectAction(id, objective, sequence, argument, MaxUseHeight: 3)), create);
            var result = used.HasValue ? AbyssObjectivesV1.Switch(role, used.Value) : new SceneSequenceDefinition
            {
                World = { new RemoveActorIntent($"remove-{role}", role) }
            };
            if (signal)
                result.Signals.Add(new SceneMissionSignal(id, scenario, step ?? sequence));
            scene.Sequences.Add(sequence, result);
            return result;
        }

        public static void Terminal(this MissionSceneDefinition scene, string role, uint id, uint objective,
            ScenePosition at, uint template, uint package, uint name = 0, uint create = 0)
        {
            scene.Dialogue ??= new();
            scene.Dialogue.Add(new MissionDialogueTopicDefinition(objective, package, 1, transitionId: 1));
            scene.AddObject(new SceneActorDefinition(role, SceneActorKind.Object, template, at,
                NameOverrideId: name, Conversation: new SceneObjectConversation(id, objective, package, objective)), create);
        }

        public static void Fight(this MissionSceneDefinition scene, string role, uint id, uint creature, ScenePosition at,
            uint create, uint defeated, uint step, uint scenario = 1, bool attacks = true)
        {
            scene.Actors.Add(role, new SceneActorDefinition(role, SceneActorKind.Creature, creature, at,
                GameplayPolicy: PlateauSilentButDeadlyV1.Hostile()));
            var entrance = scene.Sequences[create];
            entrance.World.Add(new EnsureActorIntent($"{role}-enters", role));
            if (attacks)
                entrance.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
            scene.DefeatSequences ??= new();
            scene.DefeatSequences.Add(role, defeated);
            scene.Sequences.Add(defeated, new SceneSequenceDefinition { Signals = { new SceneMissionSignal(id, scenario, step) } });
        }

        // There is no client text for a counter on these steps. Only the native objective
        // changes in the log after all of the distinct scene results have been seen.
        public static void Tally(this AbyssMissionDataV1 mission, MissionSceneDefinition scene, uint objective, uint tally,
            uint label, uint body, uint ordinal, uint count, uint scenario, string title, bool active = false)
        {
            scene.HiddenObjectiveIds ??= new();
            scene.HiddenObjectiveIds.Add(tally);
            mission.Objective(tally, label, body, ordinal, active ? MissionObjectiveState.Incomplete : MissionObjectiveState.Inactive, required: false);
            mission.ObjectiveState(objective, tally, MissionObjectiveState.Completed);
            mission.Scenario(scenario, title, count);
            mission.Transition(tally);
            for (var member = 1U; member <= count; member++)
                mission.Result(tally, member, count, member, scenario);
        }
    }
}
