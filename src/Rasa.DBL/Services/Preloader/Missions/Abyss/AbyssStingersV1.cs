using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssIcarusNpcsV1;

    /// <summary>
    /// Stingers (native mission 1436), Abyss: Xenobiologist Stanzler at Icarus Post wants six Granitour Stingers from the Devil's
    /// Cauldron.
    ///
    /// Native: texts 12537-12541 (missionconversation): title "Stingers", log "Hunt Granitours at The Devil's Cauldron, to the
    /// northeast of The Abyssal Shelf, and bring six of Granitour Stingers to Xenobiologist Stanzler at Icarus Outpost.", offer
    /// "... I need at least a half dozen stingers ... There's a large colony not far from here, in the cavern we call The
    /// Devil's Cauldron. ...", turn-in "Yes, these are fine specimans. ...", reminder "I need six Granitour Stingers ...";
    /// objective (missionobjective) 1 "Collect 6 Stingers" 12564/12565, no counter; no objectiveconversation (the turn-in is the
    /// giver's). Item class 25912 MisAbyssItemGranitourStinger (World DB template 110890). Name 9623 Xenobiologist Stanzler.
    ///
    /// Sourced: TaRapedia Stingers: giver and reward giver Xenobiologist Stanzler (Icarus Post); 6,600 credits (XP not given);
    /// Titan Reflective Armour Vest, Astra Hazmat Armour Vest, Titan Motor Assist Armour Vest, Phoenix Mech Armour Vest; the
    /// objective "Granitour Stinger 0 / 6". TaRapedia patch notes 2008-02-26: its prerequisites removed (research group 1).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (triage D7); no prerequisite (the 2008-02-26 patch); 100,000 XP (TaRapedia gives none; the band's kill
    ///    missions).
    ///  - The stinger a personal 75% drop of the Abyss Granitour 540031 on Abyss while 1 is open (as Ashen's carapace), six at
    ///    most; taken at the turn-in, kept at an abandon. Markers r20 on the two Cauldron pools (540152, 540153).
    ///  - The vests: TaRapedia's kinds in the band of level 44 (client entityclass names), the lowest template, version ours:
    ///    Reflective V03 44-48 36957, Hazmat V03 44-48 21719, Motor Assist V04 43-47 29267, Mech V03 40-44 33858; one to choose.
    /// </summary>
    public static class AbyssStingersV1
    {
        public const uint MissionId = 1436;
        public const uint Level = 44;
        public const uint Collect = 1;
        public const uint Count = 6;
        public const int Chance = 75;
        public const uint StingerTemplate = 110890, StingerClass = 25912;   // MisAbyssItemGranitourStinger
        public const string StingerKey = "granitour-stinger";
        public const double MarkerRadius = 20;

        public const uint Experience = 100000;
        public const uint Credits = 6600;
        public const uint ReflectiveVest = 36957;       // Armor_T2_Reflective_V03_UNC_Vest_44_to_48
        public const uint HazmatVest = 21719;           // Armor_T2_Hazmat_V03_UNC_Vest_44_to_48
        public const uint MotorAssistVest = 29267;      // Armor_T1_MotorAssist_V04_UNC_Vest_43_to_47
        public const uint MechVest = 33858;             // Armor_T3_Mech_V03_UNC_Vest_40_to_44

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Stingers", 12537, N.Stanzler, N.Stanzler, Level);
            mission.Reward(Experience, Credits, new[] { ReflectiveVest, HazmatVest, MotorAssistVest, MechVest });

            mission.Objective(Collect, 12564, 12565, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Collect);
            mission.Progress(Collect, MissionProgressEventKind.ItemAcquired, StingerClass, Count);
            mission.Action(Collect, 1, MissionActionKind.GrantReward, reward: 1);
            var marker = 1U;
            foreach (var (_, at) in N.CauldronGranitours)
                mission.Indicator(Collect, marker++, at.X, at.Y, at.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1436",
                "Native1 'Collect 6 Stingers' 12564/12565, no counter; no objectiveconversation. Texts 12537-12541 (the Devil's " +
                "Cauldron). Item class25912 Granitour Stinger (template110890). Name 9623 Xenobiologist Stanzler.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Stingers",
                "Giver/reward giver Xenobiologist Stanzler (Icarus Post); 6600 credits; Titan Reflective, Astra Hazmat, Titan Motor " +
                "Assist, Phoenix Mech Armour Vest; Granitour Stinger 0/6. Patch 2008-02-26: prerequisites removed.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssStingersV1",
                "Level44, 100000XP estimated; no prerequisite. Stinger a personal 75% drop of Granitour 540031 on Abyss, 6 at " +
                "most; taken at the turn-in, kept at an abandon. Markers r20 on pools 540152, 540153. Vests 36957, 21719, 29267, " +
                "33858, one to choose.", 0.3);

            var scene = new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { Collect },
                Items = new()
                {
                    new MissionItemBinding(StingerKey, StingerTemplate, MissionItemScope.CharacterOwned, Count,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: Count,
                        Drop: new MissionItemDropDefinition(new[] { N.Granitour }, Collect, AbyssMissionDataV1.MapContextId, Chance, 1))
                }
            };
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
