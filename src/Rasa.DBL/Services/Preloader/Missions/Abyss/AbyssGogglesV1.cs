using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using T = AbyssPenumbraTwoNpcsV1;
    using F = AbyssPenumbraThreeNpcsV1;

    /// <summary>
    /// The Goggles That Do Nothing (native mission 1524), Abyss: Agent Crawford in Section Three sends the player with a pair of
    /// goggles to Zupa Monlo in Tampeii.
    ///
    /// Native: texts 13596-13600 (missionconversation): title "The Goggles That Do Nothing". Objective (missionobjective, no
    /// counter) 1 "Locate Zupa Monlo" 13626/13627. Objective conversation (1524,1) package 1703 Monlo 13628 ("Yes, what do
    /// want?"), variant 1. Item class 26405 MisAbyssItemTheGoggles (template 111148).
    ///
    /// Sourced: TaRapedia The Goggles That Do Nothing (0.5): giver Penumbra Agent Crawford, reward giver Zupa Monlo; requirement
    /// Section Three; 110,000 XP, 6,600 credits; one of Modification: Regen Health, Modification: Armor, Modification: Power Bonus
    /// (listed twice). Research group 2: Section Three's contact Crawford gives 1524, "and level 43 minimum".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires Section Three (1515) and level 43.
    ///  - The goggles at the accept (the mission's own, gone at the end either way); Monlo's talk takes them and completes 1, and
    ///    he gives the reward. A marker on Monlo (r8).
    ///  - The three items read as the item modification components of TaRapedia's kinds, the highest tier (4, ESTIMATE for level
    ///    45): Cellular Repair Unit 110809 (Component_Regen_Health_4), Shield Regenerator 110811 (Component_Regen_Armor_4),
    ///    U-Field Amplifier 50385 (Component_Power_4); one to choose.
    /// </summary>
    public static class AbyssGogglesV1
    {
        public const uint MissionId = 1524;
        public const uint Level = 45, MinimumLevel = 43;
        public const uint Variant = 1;
        public const uint Locate = 1;
        public const double MarkerRadius = 8;

        public const uint GogglesTemplate = 111148, GogglesClass = 26405;     // MisAbyssItemTheGoggles
        public const string GogglesKey = "the-goggles";

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint RegenHealth = 110809;         // Component_Regen_Health_4_Cellular_Repair_Unit
        public const uint RegenArmor = 110811;          // Component_Regen_Armor_4_Shield_Regenerator
        public const uint PowerBonus = 50385;           // Component_Power_4_U_Field_Amplifier

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The Goggles That Do Nothing", 13596, T.Crawford, F.Monlo, Level);
            mission.Reward(Experience, Credits, new[] { RegenHealth, RegenArmor, PowerBonus });
            mission.Prerequisite(AbyssSectionThreeV1.MissionId);
            mission.LevelPrerequisite(MinimumLevel, 2);

            mission.Objective(Locate, 13626, 13627, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Locate);
            mission.Conversation(Locate, F.MonloPackage, Variant);
            mission.Action(Locate, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("monlo-takes-the-goggles", MissionId, GogglesKey, 1, MissionItemScope.AssignmentIssued));
            mission.Action(Locate, 2, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Locate, 1, F.MonloAt.X, F.MonloAt.Y, F.MonloAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1524",
                "Native1 'Locate Zupa Monlo' 13626/13627, no counter; objectiveconversation 1524,1 pkg1703 13628. Texts " +
                "13596-13600. Item class26405 The Goggles (template111148).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_Goggles_That_Do_Nothing",
                "Giver Crawford, reward giver Zupa Monlo; requirement Section Three; 110000XP, 6600 credits; Modification: Regen " +
                "Health, Armor, Power Bonus. Penumbra notes: level 43 minimum for Section Four.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssGogglesV1",
                "Level45; requires 1515 and level43. The goggles 111148 at the accept, the mission's own; Monlo's (510054, " +
                "Tampeii) talk takes them, completes 1, pays. Marker on Monlo. Items 110809, 110811, 50385 (components, tier 4 " +
                "estimated), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The goggles, issued at the accept.</summary>
        public static MissionSceneDefinition Scene() => new()
        {
            Script = "data.sequence",
            MapContextId = AbyssMissionDataV1.MapContextId,
            Items = new()
            {
                new MissionItemBinding(GogglesKey, GogglesTemplate, MissionItemScope.AssignmentIssued, 1,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
            },
            AcceptanceItems = new() { new IssueMissionItemIntent("crawford-gives-the-goggles", MissionId, GogglesKey, GogglesTemplate, 1) }
        };

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
