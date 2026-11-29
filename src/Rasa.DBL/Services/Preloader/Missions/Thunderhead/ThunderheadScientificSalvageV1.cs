using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Runtime;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;

    /// <summary>
    /// Scientific Salvage (native mission 1884), Ligo Thunderhead: Sigal Swona at the Viddia camp saw a big Juggernaut, Grundran,
    /// shoot down an AFS dropship; he wants it dead and the dropship's sensor data brought to Scientist Irial.
    ///
    /// Native: texts 19289-19293 (missionconversation): log "Sigal Swona from the Viddia Outpost on Thunderhead wants you to
    /// destroy the Juggernaut named Grundran near a downed dropship to the north of the outpost. He also wants you to collect
    /// the sensor data from the downed dropship and bring it to Scientist Irial at Viddia Outpost.", offer "... Very big
    /// Juggernaut in field to north shoot it down. ... Grundran must be near dropship. While you out killing big bad Grundran,
    /// you bring me sensor data from dropship. ... You bring it to Scientist Irial. ...", turn-in "It is being very good to see
    /// you back here with same amount of limbs you left with. Big Grundran not be coming back to bother us again yes? This data
    /// you bring to Irial will be helping. Very good.", 19293 "none"; objectives (missionobjective) 1 "Kill Grundran"
    /// 19457/19458 counter 19459 "Grundran Killed", 2 "Collect Sensor Data" 19460/19461, 3 "Deliver Sensor Data" 19462/19463, 4
    /// "ItemTracker" 19464/19465; objective conversation (1884,3) package 1379 (Irial) variant 851: choice body 19466 "This
    /// being sensor data Sigal Swona be wanting yes? ...", choice 1 19467 "Deliver Data", choices 2, 3 empty; variant 1: choice
    /// body 19470 "Do you be having sensor data from dropship?", choice 1 19471 "I lost it.". Items class 28652
    /// MisThunderheadItemSensorData "Dropship Sensor Data" (template 119009). Object 22105 UsableItemDispBlackBox (usabledata
    /// None: the client sends 1), usable name 287 "Black Box" (usablenameoverride THUNDERHEAD_SENSOR_DATA). Indicator name 388 "Downed Dropship" (missionobjectiveindicatorlanguage). Names 10317 Swona,
    /// 10308 Grundran.
    ///
    /// Sourced: TaRapedia Viddia Camp mission list: Scientific Salvage under Sigal Swona (0.5); the January 2008 patch notes list
    /// it as new. No reward source.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). Receiver Swona (the turn-in text speaks of Irial in the third person and of the player's coming back).
    ///  - 1: a kill of Grundran (ThunderheadViddiaNpcsV1, 800007), counter 0, 1; the whole squad near him counts it, as
    ///    Showing Off's Juroaz (MissionCreditPolicy NearbyParty, 200 m; D13). 2: one personal black box giver (22105, states 81
    ///    -> 82, as Marshes' Under the Radar) at the wreck north-east of the camp; its use gives the data and completes 2, which
    ///    opens 3. 1 and 2 in any order. 3: Irial's choice "Deliver Data" (variant 851, the variant the client gives the
    ///    delivery; the server's choice topics need two choices, so both lead to the one delivery, as Poison Canisters) takes
    ///    the data. Variant 1's "I lost it." (a new box) is not built: the data is a mission item that cannot be dropped. 4
    ///    "ItemTracker" left out (D5).
    ///  - Markers: Grundran (r20), the box under the client's "Downed Dropship" (r15), Irial (r8).
    ///  - The reward: 90,000 XP and 6,150 credits (Feeling Pressure's and Showing Off's, the zone's kill missions), no items.
    /// </summary>
    public static class ThunderheadScientificSalvageV1
    {
        public const uint MissionId = 1884;
        public const uint Level = 42;
        public const uint Swona = V.Swona;
        public const uint Kill = 1, Collect = 2, Deliver = 3;
        public const uint DeliverVariant = 851;         // objectiveconversation (1884,3) 1379 851: the delivery choice
        public const uint Grundran = V.Grundran;
        public const float SquadRadius = ThunderheadFixAV1.SquadRadius;

        public const uint DataTemplate = 119009, DataClass = 28652;
        public const string DataKey = "dropship-sensor-data";
        public const uint GiverClass = 22105;           // UsableItemDispBlackBox
        public const uint UseArgument = 1;              // usabledata lookup[22105][0] is None: the client sends 1
        public const uint ReadyState = 81, TakenState = 82;     // ESTIMATE: as Marshes' Under the Radar
        public const string GiverRole = "sensor-data-box";
        public const uint BoxName = 287;                // usablenameoverride THUNDERHEAD_SENSOR_DATA "Black Box"
        public const uint DownedDropship = 388;         // missionobjectiveindicatorlanguage "Downed Dropship"
        public static readonly ScenePosition GiverAt = new(572f, 345.11f, -95f);
        public const double KillMarkerRadius = 20, BoxMarkerRadius = 15, IrialMarkerRadius = 8;

        public const uint Experience = 90000;           // ESTIMATE, no source
        public const uint Credits = 6150;               // ESTIMATE, no source

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Scientific Salvage", 19289, Swona, Swona, Level);
            mission.Reward(Experience, Credits, new uint[0]);

            mission.Objective(Kill, 19457, 19458, 0, MissionObjectiveState.Incomplete, counterTextId: 19459);
            mission.Objective(Collect, 19460, 19461, 1, MissionObjectiveState.Incomplete);
            mission.Objective(Deliver, 19462, 19463, 2, MissionObjectiveState.Inactive);
            mission.Scenario(1, "Take the sensor data from the downed dropship", 1);

            mission.Transition(Kill);
            mission.Progress(Kill, MissionProgressEventKind.CreatureKilled, Grundran, 1, counter: 0);
            mission.Action(Kill, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Kill, 1, V.GrundranAt.X, V.GrundranAt.Y, V.GrundranAt.Z, KillMarkerRadius);

            mission.Transition(Collect);
            mission.Progress(Collect, MissionProgressEventKind.ScenarioEvent, 1, null, counter: 1);
            mission.Action(Collect, 1, MissionActionKind.RevealObjective, targetObjective: Deliver);
            mission.Action(Collect, 2, MissionActionKind.ActivateObjective, targetObjective: Deliver, state: MissionObjectiveState.Incomplete);
            mission.NamedIndicator(Collect, DownedDropship, GiverAt.X, GiverAt.Y, GiverAt.Z, BoxMarkerRadius);

            mission.Transition(Deliver);
            mission.Conversation(Deliver, V.IrialPackage, DeliverVariant);
            mission.Action(Deliver, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("irial-takes-the-sensor-data", MissionId, DataKey, 1, MissionItemScope.AssignmentIssued));
            mission.Indicator(Deliver, 2, V.IrialAt.X, V.IrialAt.Y, V.IrialAt.Z, IrialMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1884",
                "Native1 'Kill Grundran' 19457/19458 counter 19459, 2 'Collect Sensor Data' 19460/19461, 3 'Deliver Sensor Data' " +
                "19462/19463, 4 'ItemTracker' 19464/19465; objectiveconversation 1884,3 pkg1379 variant851 body19466 choice19467 " +
                "'Deliver Data', variant1 body19470 choice19471 'I lost it.'. Texts 19289-19292, 19293 'none'. Item class28652 " +
                "Dropship Sensor Data (template119009). Giver 22105 (arg1), usable name 287 'Black Box'. Indicator name 388 'Downed Dropship'. Names 10317, 10308.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Viddia_Camp_mission_list",
                "Scientific Salvage under Sigal Swona at Viddia Camp; new in the January 2008 patch notes. No reward source.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadScientificSalvageV1",
                "Level42 estimated; receiver Swona. Grundran 800007 new (class 24555, level 44, 16700 hp) alone in pool 800008 at " +
                "(535, -95), 300 s; squad credit (NearbyParty 200 m). One personal giver 22105 (arg1, 81/82) at (572, 345.11, -95) " +
                "by the wreck; its use issues the data 119009 and opens 3. Irial's choice (variant 851, both choices) takes it. " +
                "'I lost it.' and 'ItemTracker' left out. Markers Grundran r20, box 388 r15, Irial r8. Reward 90000XP, 6150 credits " +
                "estimated, no items.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The squad's credit for Grundran; the box at the wreck; Irial's delivery choice.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Credit = new Dictionary<uint, MissionCreditPolicy> { [Kill] = new(MissionCreditMode.NearbyParty, SquadRadius) },
                Items = new()
                {
                    new MissionItemBinding(DataKey, DataTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                Dialogue = new List<MissionDialogueTopicDefinition>
                {
                    new(Deliver, V.IrialPackage, DeliverVariant, MissionDialogueKind.Choice,
                        choices: new Dictionary<int, uint> { [1] = 1, [2] = 1 })
                }
            };
            scene.Actors[GiverRole] = new SceneActorDefinition(GiverRole, SceneActorKind.Object, GiverClass, GiverAt,
                InitialObjectState: ReadyState, NameOverrideId: BoxName, UseAction: new SceneObjectAction(MissionId, Collect, 1, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{GiverRole}", GiverRole) } };
            scene.Sequences[1] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("take-sensor-data", GiverRole, TakenState),
                    new SetInteractionIntent($"close-{GiverRole}", GiverRole, false)
                },
                Character = { new IssueMissionItemIntent("sensor-data-from-wreck", MissionId, DataKey, DataTemplate, 1) },
                Signals = { new SceneMissionSignal(MissionId, 1, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
