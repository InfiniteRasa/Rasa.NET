using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssCrossingNpcsV1;

    /// <summary>
    /// Joss and Maxwell hunt the same Mantas. Each assignment rolls its own item. The personal drop
    /// persists across abandonment, counts again on acceptance and is handed in only to its own giver.
    /// Neither hunt requires the other or Earhardt's Section Four chain.
    /// </summary>
    public static class AbyssMantaHuntsV1
    {
        public const uint MantaClaws = 1546, CardShark = 1930;
        public const uint BarbTemplate = 111196, CardTemplate = 121896;

        public static void Up(MigrationBuilder migration)
        {
            Hunt(MantaClaws, "Manta Claws", 13995, N.Joss, 14016, 14017, "hardened-barb", BarbTemplate, 26460, 10, 75,
                110000, 6600, new uint[] { 19435, 24235, 33362, 39489 },
                "Joss in the Tantalus tavern wants ten hardened Beam Manta barbs. Item 111196 is class 26460.");
            Hunt(CardShark, "Card Shark", 20111, N.Maxwell, 20118, 20119, "maxwell-id", CardTemplate, 29092, 1, 50,
                55000, 4400, new uint[] { 45068, 45448, 111020, 118900 },
                "A Beam Manta near Tantalus took Agent Maxwell's ID Card. The named card is class 29092, template 121896.");

            void Hunt(uint id, string name, uint title, uint giver, uint objectiveName, uint body, string key,
                uint template, uint itemClass, uint count, int chance, uint xp, uint credits, uint[] choices, string clue)
            {
                const uint collect = 1;
                var mission = new AbyssMissionDataV1(migration, id, name, title, giver, giver, 45);
                mission.Reward(xp, credits, choices);
                mission.Objective(collect, objectiveName, body, 0, MissionObjectiveState.Incomplete);
                mission.Transition(collect);
                mission.Progress(collect, MissionProgressEventKind.ItemAcquired, itemClass, count);
                mission.Action(collect, 1, MissionActionKind.GrantReward, reward: 1);
                var marker = 1U;
                foreach (var at in new[] { N.NorthAt, N.SouthAt })
                    mission.Indicator(collect, marker++, at.X, at.Y, at.Z, 15);

                mission.Evidence(1, MissionEvidenceSourceKind.Client, $"native:missionobjective/{id}",
                    $"Title {title}, objective {objectiveName}/{body} without a counter. {clue}");
                mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Tantalus_Base_mission_list",
                    id == MantaClaws ? "The Tantalus Base list puts Manta Claws under Labbna Trader Joss."
                        : "The Tantalus Base list puts Card Shark under Agent Maxwell.");
                mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssMantaHuntsV1",
                    $"ESTIMATE. Level 45, giver and receiver {giver} at the Pitchfork. Three Mantas per pool, 45 s respawn. " +
                    $"Personal {chance}% drops from 810026 only. Keep on abandon. {xp} XP, {credits} credits, one of {string.Join(", ", choices)}.", 0.3);

                mission.Enable(new MissionSceneDefinition
                {
                    ExistingFactObjectiveIds = new() { collect },
                    Items = new()
                    {
                        new MissionItemBinding(key, template, MissionItemScope.CharacterOwned, count,
                            MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                            TurnInQuantity: count,
                            Drop: new MissionItemDropDefinition(new[] { N.Manta }, collect, AbyssMissionDataV1.MapContextId, chance, 1))
                    }
                });
            }
        }

        public static void Down(MigrationBuilder migration)
        {
            AbyssMissionDataV1.Remove(migration, CardShark);
            AbyssMissionDataV1.Remove(migration, MantaClaws);
        }
    }
}
