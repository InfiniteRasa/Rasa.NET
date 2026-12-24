using System.Collections.Generic;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>Repeated parts of the open-world hunts and the squad instance sequences.</summary>
    internal static class AbyssObjectivesV1
    {
        internal static MissionSceneDefinition Sequence(uint map) => new()
        {
            Script = "data.sequence",
            MapContextId = map,
            Sequences = { [0] = new SceneSequenceDefinition() }
        };

        // A drop is credit for the pickup, never the kill. The owner can abandon, keep it and
        // resume from their bag. The reward transaction takes exactly that person's stack.
        internal static MissionItemBinding Drop(string key, uint template, uint count, uint creature,
            uint objective = 1, uint map = AbyssMissionDataV1.MapContextId, int chance = 100) =>
            new(key, template, MissionItemScope.CharacterOwned, count,
                MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                TurnInQuantity: count, Drop: new MissionItemDropDefinition(new[] { creature }, objective, map, chance, 1));

        internal static void Mark(this AbyssMissionDataV1 mission, uint objective, ScenePosition at,
            uint id = 1, double radius = 6, uint map = AbyssMissionDataV1.MapContextId) =>
            mission.Indicator(objective, id, at.X, at.Y, at.Z, radius, map);

        internal static void Sources(this AbyssMissionDataV1 mission, uint id, string client,
            string page, string documentation, string estimate)
        {
            mission.Evidence(1, MissionEvidenceSourceKind.Client, $"native:missionobjective/{id}", client);
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation,
                $"https://tabularasa.fandom.com/wiki/{page}", documentation);
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, $"repository:abyss/{id}", "ESTIMATE. " + estimate, 0.3);
        }

        internal static void AddObject(this MissionSceneDefinition scene, SceneActorDefinition actor, uint create = 0)
        {
            scene.Actors.Add(actor.Role, actor);
            scene.Sequences[create].World.Add(new EnsureActorIntent($"create-{actor.Role}", actor.Role));
        }

        internal static SceneSequenceDefinition Switch(string role, uint state) => new()
        {
            World =
            {
                new TransitionObjectStateIntent($"switch-{role}", role, state),
                new SetInteractionIntent($"disable-{role}", role, false)
            }
        };

        // The sequence that fires on destruction is unique even where many objects count
        // towards one objective. A restored broken object cannot be hit for a second result.
        internal static void Target(this MissionSceneDefinition scene, string role, uint mission, uint objective,
            uint sequence, ScenePosition at, uint template, uint name, uint hitPoints,
            uint scenario = 1, uint? step = null, uint intact = 110, uint broken = 2, uint create = 0)
        {
            scene.AddObject(new SceneActorDefinition(role, SceneActorKind.Object, template, at,
                InitialObjectState: intact, NameOverrideId: name,
                Destruction: new SceneObjectDestruction(mission, objective, sequence, hitPoints, broken)), create);
            var result = Switch(role, broken);
            result.Signals.Add(new SceneMissionSignal(mission, scenario, step ?? sequence));
            scene.Sequences.Add(sequence, result);
        }

        internal static void CountKills(this AbyssMissionDataV1 mission, uint objective, uint count, params uint[] creatures)
        {
            var trigger = 1U;
            foreach (var creature in creatures)
                mission.Progress(objective, MissionProgressEventKind.CreatureKilled, creature, count, counter: 0, trigger: trigger++);
        }
    }
}
