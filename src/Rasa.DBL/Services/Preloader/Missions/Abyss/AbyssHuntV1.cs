using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using F = AbyssPenumbraThreeNpcsV1;

    /// <summary>
    /// Agent Earhardt's three hunts of set 5 (Giants Of The Abyss 1509, Pathogen 1510, Hyper Links 1514): one objective, a
    /// mission item that drops off one kind of creature on Abyss while the objective is open (as Ashen's Weapon Salvage
    /// Recovery), taken at the turn-in to Earhardt. Each requires Section Four (1530).
    /// </summary>
    public static class AbyssHuntV1
    {
        public const uint Level = 45;
        public const uint Objective = 1;
        public const double MarkerRadius = 25;

        public sealed record Hunt(uint MissionId, string Name, uint TitleText, uint ObjectiveName, uint ObjectiveBody,
            uint ItemTemplate, uint ItemClass, string ItemKey, uint Count, uint[] Creatures, int Chance,
            IReadOnlyList<(double X, double Y, double Z)> Markers, uint Experience, uint Credits, uint[] Items,
            string ClientEvidence, string DocumentationUri, string DocumentationEvidence, string ReconstructionEvidence);

        public static void Up(MigrationBuilder migration, Hunt hunt) =>
            Up(migration, hunt, F.Earhardt, AbyssSectionFourV1.MissionId, Level);

        /// <summary>The hunt with its giver (who takes the items too), its one prerequisite and its level.</summary>
        public static void Up(MigrationBuilder migration, Hunt hunt, uint giver, uint prerequisite, uint level)
        {
            var mission = new AbyssMissionDataV1(migration, hunt.MissionId, hunt.Name, hunt.TitleText, giver, giver, level);
            mission.Reward(hunt.Experience, hunt.Credits, hunt.Items);
            mission.Prerequisite(prerequisite);

            mission.Objective(Objective, hunt.ObjectiveName, hunt.ObjectiveBody, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Objective);
            mission.Progress(Objective, MissionProgressEventKind.ItemAcquired, hunt.ItemClass, hunt.Count);
            mission.Action(Objective, 1, MissionActionKind.GrantReward, reward: 1);
            var marker = 1U;
            foreach (var at in hunt.Markers)
                mission.Indicator(Objective, marker++, at.X, at.Y, at.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, $"native:missionobjective/{hunt.MissionId}", hunt.ClientEvidence);
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, hunt.DocumentationUri, hunt.DocumentationEvidence);
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, $"repository:Abyss{hunt.Name.Replace(" ", "")}V1",
                hunt.ReconstructionEvidence, 0.3);

            mission.Enable(Scene(hunt));
        }

        /// <summary>The hunt's item: a personal drop off its creatures on Abyss while 1 is open, the count at most, taken at the turn-in.</summary>
        public static MissionSceneDefinition Scene(Hunt hunt) => new()
        {
            ExistingFactObjectiveIds = new() { Objective },
            Items = new()
            {
                new MissionItemBinding(hunt.ItemKey, hunt.ItemTemplate, MissionItemScope.CharacterOwned, hunt.Count,
                    MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                    TurnInQuantity: hunt.Count,
                    Drop: new MissionItemDropDefinition(hunt.Creatures, Objective, AbyssMissionDataV1.MapContextId, hunt.Chance, 1))
            }
        };

        public static void Down(MigrationBuilder migration, uint missionId) => AbyssMissionDataV1.Remove(migration, missionId);
    }
}
