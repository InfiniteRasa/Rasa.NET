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
    /// Viral Marketing (native mission 1337), Abyss: Zupa Monlo gives the player a sample of his data on the Bane virus to take
    /// to Agent Crawford in Section Three.
    ///
    /// Native: texts 10937-10941 (missionconversation): title "Viral Marketing". Objective (missionobjective, no counter) 1
    /// "Deliver the data to Crawford." 13674/13675. Objective conversation (1337,1) package 1350 Crawford 13676 ("Monlo gave you
    /// a sample of the data? Let me have a look at it."), variant 1. Item class 26414 MisAbyssItemMonlosViralData "Bane Research
    /// Data Sample" (template 111150).
    ///
    /// Sourced: TaRapedia Viral Marketing (0.5): giver Zupa Monlo, reward giver Penumbra Agent Crawford; requirement The Goggles
    /// That Do Nothing; 110,000 XP, 6,600 credits; one of Dynamo Mech Gloves, Teleract Bio Gloves, Astra Graviton Helmet,
    /// Vitalius Stealth Gloves. Done, it also offers Double Agent (1341, TaRapedia).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires The Goggles That Do Nothing (1524).
    ///  - The data sample at the accept (the mission's own, gone at the end either way); Crawford's talk takes it and completes
    ///    1, and he gives the reward. A marker on Crawford (r8).
    ///  - The armour by TaRapedia's kinds, the V03 Uncommon pieces of the band 45-49 (as The Scorpion King's boots): Mech Gloves
    ///    33491, Bio Gloves 19564, Graviton Helmet 24494, Stealth Gloves 39618; one to choose.
    /// </summary>
    public static class AbyssViralMarketingV1
    {
        public const uint MissionId = 1337;
        public const uint Level = 45;
        public const uint Variant = 1;
        public const uint Deliver = 1;
        public const double MarkerRadius = 8;

        public const uint DataTemplate = 111150, DataClass = 26414;     // MisAbyssItemMonlosViralData
        public const string DataKey = "monlos-viral-data";

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint MechGloves = 33491;           // Armor_T3_Mech_V03_UNC_Gloves_45_to_49
        public const uint BioGloves = 19564;            // Armor_T3_Bio_V03_UNC_Gloves_45_to_49
        public const uint GravitonHelmet = 24494;       // Armor_T3_Graviton_V03_UNC_Helmet_45_to_49
        public const uint StealthGloves = 39618;        // Armor_T3_Stealth_V03_UNC_Gloves_45_to_49

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Viral Marketing", 10937, F.Monlo, T.Crawford, Level);
            mission.Reward(Experience, Credits, new[] { MechGloves, BioGloves, GravitonHelmet, StealthGloves });
            mission.Prerequisite(AbyssGogglesV1.MissionId);

            mission.Objective(Deliver, 13674, 13675, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Deliver);
            mission.Conversation(Deliver, T.CrawfordPackage, Variant);
            mission.Action(Deliver, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("crawford-takes-the-data", MissionId, DataKey, 1, MissionItemScope.AssignmentIssued));
            mission.Action(Deliver, 2, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Deliver, 1, T.CrawfordAt.X, T.CrawfordAt.Y, T.CrawfordAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1337",
                "Native1 'Deliver the data to Crawford.' 13674/13675, no counter; objectiveconversation 1337,1 pkg1350 13676. " +
                "Texts 10937-10941. Item class26414 Bane Research Data Sample (template111150).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Viral_Marketing",
                "Giver Zupa Monlo, reward giver Crawford; requirement The Goggles That Do Nothing; 110000XP, 6600 credits; " +
                "Dynamo Mech Gloves, Teleract Bio Gloves, Astra Graviton Helmet, Vitalius Stealth Gloves.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssViralMarketingV1",
                "Level45; requires 1524. The data 111150 at the accept, the mission's own; Crawford's talk (Section Three) takes " +
                "it, completes 1, pays. Marker on Crawford. Items 33491, 19564, 24494, 39618 (V03 UNC 45-49), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The data sample, issued at the accept.</summary>
        public static MissionSceneDefinition Scene() => new()
        {
            Script = "data.sequence",
            MapContextId = AbyssMissionDataV1.MapContextId,
            Items = new()
            {
                new MissionItemBinding(DataKey, DataTemplate, MissionItemScope.AssignmentIssued, 1,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
            },
            AcceptanceItems = new() { new IssueMissionItemIntent("monlo-gives-the-data", MissionId, DataKey, DataTemplate, 1) }
        };

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
