using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;
    using V = ThunderheadViddiaNpcsV1;

    /// <summary>
    /// Arming the Brann (native mission 1898), Ligo Thunderhead: Captain Jacobs at Thunderhead Base sends a crate of rocket
    /// launchers to the Brann allies; the Viddia have no use for them and send the player on to the Larai.
    ///
    /// Native: texts 19474-19478 (missionconversation): log "Captain Jacobs wants you do deliver a supply of armaments to the
    /// Brann.", offer "... Just take a crate of arms over to our Brann allies. ... Take it Sigal Swona over at the Viddia
    /// Outpost. ...", turn-in "We happy always to get help from our human allies. The Larai welcome you.", 19478 "none";
    /// objectives (missionobjective) 1 "Deliver Arms to Viddia" 19709/19710, 2 "Deliver Arms to Larai" 19712/19713, 3 "Item
    /// Tracker" 19715/19716, no counters; objective conversations (1898,1) package 2354 (Swona) variant 1, 19711 "What is this?
    /// ... You should take package to Sigal Cisra at Larai Outpost.", (1898,2) package 1390 (Cisra) variant 1, 19714 "What is
    /// this being? You bringing Viddia rocket launchers yes? This most excellent.". Item class 28653
    /// MisThunderheadItemBrannArms "Crate of Brann Weapons" (template 119010). Names 9197 Jacobs, 10317 Swona, 9193 Cisra.
    ///
    /// Sourced: TaRapedia Arming the Brann: giver Captain Jacobs (Thunderhead Base); 55,000 XP, 2,200 credits; Class IX Advanced
    /// Med Pack x2, Class IX Concussion Grenade x4, Class IX Armor Charger x2, Class IX Fragmentation Grenade x4. Items by
    /// their client names: 22551 Consumable_Medpack_09C_45 (template 45068), 26270 Consumable_Grenade_Sonic_09_45 (111020),
    /// 28491 Consumable_Restore_Armor_Kit_45_to_49 (118900), 22965 Consumable_Grenade_Physical_09_45 (45448).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). Receiver Cisra (the turn-in text is the Larai's welcome; TaRapedia names no reward giver).
    ///  - The crate at the accept; Swona's talk completes 1 and opens 2; Cisra's talk takes the crate. 3 "Item Tracker" left out
    ///    (no body text, no use source; D5).
    ///  - Cisra stands on the Larai tower deck (World DB), reached by the local teleporter 576 (upstream C31; the live server
    ///    has the local fix). Markers at Swona and Cisra. The four stacks one to choose.
    /// </summary>
    public static class ThunderheadArmingTheBrannV1
    {
        public const uint MissionId = 1898;
        public const uint Level = 42;
        public const uint Jacobs = N.Jacobs, Cisra = V.Cisra;
        public const uint ToViddia = 1, ToLarai = 2;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint CrateTemplate = 119010, CrateClass = 28653;
        public const string CrateKey = "brann-arms-crate";

        public const uint Experience = 55000;
        public const uint Credits = 2200;
        public const uint AdvancedMedPack = 45068, AdvancedMedPacks = 2;        // Class IX Advanced Med Pack (class 22551)
        public const uint ConcussionGrenade = 111020, ConcussionGrenades = 4;   // Class IX Concussion Grenade (class 26270)
        public const uint ArmorCharger = 118900, ArmorChargers = 2;             // Class IX Armor Charger (class 28491)
        public const uint FragGrenade = 45448, FragGrenades = 4;                // Class IX Fragmentation Grenade (class 22965)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Arming the Brann", 19474, Jacobs, Cisra, Level);
            mission.Reward(Experience, Credits,
                new[] { (AdvancedMedPack, AdvancedMedPacks), (ConcussionGrenade, ConcussionGrenades), (ArmorCharger, ArmorChargers), (FragGrenade, FragGrenades) },
                new (uint, uint)[0]);

            mission.Objective(ToViddia, 19709, 19710, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ToLarai, 19712, 19713, 1, MissionObjectiveState.Inactive);

            mission.Transition(ToViddia);
            mission.Conversation(ToViddia, V.SwonaPackage, Variant);
            mission.Action(ToViddia, 1, MissionActionKind.RevealObjective, targetObjective: ToLarai);
            mission.Action(ToViddia, 2, MissionActionKind.ActivateObjective, targetObjective: ToLarai, state: MissionObjectiveState.Incomplete);
            mission.Indicator(ToViddia, 1, V.SwonaAt.X, V.SwonaAt.Y, V.SwonaAt.Z, MarkerRadius);

            mission.Transition(ToLarai);
            mission.Conversation(ToLarai, V.CisraPackage, Variant);
            mission.Action(ToLarai, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("cisra-takes-the-arms", MissionId, CrateKey, 1, MissionItemScope.AssignmentIssued));
            mission.Action(ToLarai, 2, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ToLarai, 2, V.CisraAt.X, V.CisraAt.Y, V.CisraAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1898",
                "Native1 'Deliver Arms to Viddia' 19709/19710, 2 'Deliver Arms to Larai' 19712/19713, 3 'Item Tracker' 19715/19716, " +
                "no counters; objectiveconversation 1898,1 pkg2354 19711, 1898,2 pkg1390 19714. Texts 19474-19477, 19478 'none'. " +
                "Item class28653 Crate of Brann Weapons (template119010). Names 9197 Jacobs, 10317 Swona, 9193 Cisra.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Arming_the_Brann",
                "Giver Captain Jacobs (Thunderhead Base); 55000XP, 2200 credits; Class IX Advanced Med Pack x2, Concussion Grenade " +
                "x4, Armor Charger x2, Fragmentation Grenade x4.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadArmingTheBrannV1",
                "Level42 estimated. Receiver Cisra. The crate 119010 at the accept; Swona's talk opens 2; Cisra takes the crate. " +
                "'Item Tracker' left out. Markers at Swona and Cisra. Stacks 45068x2, 111020x4, 118900x2, 45448x4, one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The crate of arms at the accept.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Items = new()
                {
                    new MissionItemBinding(CrateKey, CrateTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("jacobs-gives-the-arms", MissionId, CrateKey, CrateTemplate, 1) }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
