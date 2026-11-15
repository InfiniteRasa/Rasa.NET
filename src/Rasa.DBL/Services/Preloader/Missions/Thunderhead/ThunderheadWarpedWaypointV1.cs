using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using B = ThunderheadBaseNpcsV1;

    /// <summary>
    /// Warped Waypoint (native mission 1571), Ligo Thunderhead: a creature ate the Telemetry Matrix of the Brimstone water
    /// treatment facility's waypoint console; Handyman Hank wants it found and the console fixed.
    ///
    /// Native: texts 14355-14359 (missionconversation): log "Handyman Hank wants you to find the missing Telemetry Matrix to fix
    /// the Waypoint Control Console.", offer "I don't know if you noticed but my Waypoint here is on the fritz. ... one of them
    /// creatures got in here and started chewing on the console over there. The thing actually ate the Telemetry Matrix ...",
    /// turn-in "That is just great that you got that thing fixed. ...", 14359; objectives (missionobjective) 1 "Find the
    /// Telemetry Matrix" 14496/14497 ("Find the missing Telemetry Matrix located on one of the creatures near the Brimstone
    /// Facility"), 2 "Replace the Telemetry Matrix" 14498/14499 ("Fix the broken Console with the Telemetry Matrix"), no
    /// counters; no objective conversation. Item class 26479 "Telemetry Matrix" (template 111216). Usable name 187 "Brimstone
    /// Lake Waypoint Control"; marker name 321 "Broken Console". Names 9780 Hank, 9758 Esoobac.
    ///
    /// Sourced: TaRapedia Warped Waypoint (0.5): giver and reward giver Handyman Hank; requires Cleaning Crew; 90,000 XP, 6,150
    /// credits; one of an Area Repair Tool, a Rifle, a Virulent Disperser, an EMP Torqueshell Rifle. Esoobac "hovering on the
    /// ramps just outside the water refinery" (TaRapedia, 0.5), a Lasher boss "purple colored" (NOTES-mob-skins.md section 3,
    /// 0.5). PlanetTR / PlayTR EU patch notes of 13 November 2007: the Warped Waypoint item drops for the whole group (0.5).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). Esoobac new (ThunderheadBaseNpcsV1) outside the facility; while 1 is open he drops the matrix (100 %),
    ///    the killer's on the open map (MissionLootSharers shares mission loot only in a squad's instance; the patch note's
    ///    drop for the whole group is a deviation, as 1227's, D26). Held, the matrix completes 1 (also at a retake: the item is
    ///    the player's and stays at an abandon) and opens 2.
    ///  - 2: the player's own console (the client's human computer 9478, use argument 1, off 55 / on 56, as 1562's monitors)
    ///    beside waypoint 87 under the client's 187, locked to the matrix: its use takes the matrix, turns the console on and
    ///    closes it, and completes 2.
    ///  - Markers: Esoobac (r30), the console (321, r10).
    ///  - The items: the lowest Uncommon template of each kind in the band of level 42 (client entityclass names): Area Repair
    ///    Tool 119334 (40-44), Rifle Physical 11937 (41-45), Virulent Disperser 12077 (42-46), EMP Torqueshell Rifle 49596
    ///    (38-42); one to choose.
    /// </summary>
    public static class ThunderheadWarpedWaypointV1
    {
        public const uint MissionId = 1571;
        public const uint Level = 42;
        public const uint Hank = B.Hank;
        public const uint Find = 1, Replace = 2;
        public const uint Replaced = 1;                 // the scenario of the console's use

        public const uint MatrixTemplate = 111216, MatrixClass = 26479;     // MisThunderheadItemTelemetryMatrix
        public const string MatrixKey = "telemetry-matrix";
        public const int MatrixChance = 100;

        public const uint ConsoleClass = 9478;          // UsableTwoStateHumComputerV01V06
        public const uint UseArgument = 1;              // usabledata lookup[9478][0]: 1
        public const uint OffState = 55, OnState = 56;
        public const uint ConsoleName = 187;            // usablenameoverridelanguage "Brimstone Lake Waypoint Control"
        public const uint ConsoleMarker = 321;          // missionobjectiveindicatorlanguage "Broken Console"
        public const string ConsoleRole = "waypoint-console";
        public const double ConsoleMarkerRadius = 10, BossMarkerRadius = 30;

        public const uint Experience = 90000;
        public const uint Credits = 6150;
        public const uint AreaRepairTool = 119334;      // Tool_Avatar_Field_Repair_Area_UNC_40_to_44
        public const uint Rifle = 11937;                // Weapon_Avatar_Rifle_Physical_UNC_41_to_45
        public const uint VirulentDisperser = 12077;    // Weapon_Avatar_PropellantGun_Virulent_UNC_42_to_46
        public const uint EmpTorqueshell = 49596;       // Weapon_Avatar_Torqueshell_Rifle_EMP_UNC_38_to_42

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Warped Waypoint", 14355, Hank, Hank, Level);
            mission.Reward(Experience, Credits, new[] { AreaRepairTool, Rifle, VirulentDisperser, EmpTorqueshell });
            mission.Prerequisite(ThunderheadCleaningCrewV1.MissionId);
            mission.Scenario(Replaced, "The matrix back in the waypoint console", 1);

            mission.Objective(Find, 14496, 14497, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Replace, 14498, 14499, 1, MissionObjectiveState.Inactive);

            mission.Transition(Find);
            mission.Progress(Find, MissionProgressEventKind.ItemAcquired, MatrixClass, 1);
            mission.Action(Find, 1, MissionActionKind.RevealObjective, targetObjective: Replace);
            mission.Action(Find, 2, MissionActionKind.ActivateObjective, targetObjective: Replace, state: MissionObjectiveState.Incomplete);
            mission.Indicator(Find, 1, B.EsoobacAt.X, B.EsoobacAt.Y, B.EsoobacAt.Z, BossMarkerRadius);

            mission.Transition(Replace);
            mission.Progress(Replace, MissionProgressEventKind.ScenarioEvent, 1, null, counter: Replaced);
            mission.Action(Replace, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("console-takes-the-matrix", MissionId, MatrixKey, 1, MissionItemScope.CharacterOwned));
            mission.Action(Replace, 2, MissionActionKind.GrantReward, reward: 1);
            mission.NamedIndicator(Replace, ConsoleMarker, B.ConsoleAt.X, B.ConsoleAt.Y, B.ConsoleAt.Z, ConsoleMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1571",
                "Native1 'Find the Telemetry Matrix' 14496/14497, 2 'Replace the Telemetry Matrix' 14498/14499, no counters; no " +
                "objectiveconversation. Texts 14355-14359. Item class26479 Telemetry Matrix (template111216). Usable name 187 " +
                "'Brimstone Lake Waypoint Control'; indicator name 321 'Broken Console'. Names 9780 Hank, 9758 Esoobac.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Warped_Waypoint",
                "Giver/reward giver Handyman Hank; requires Cleaning Crew; 90000XP, 6150 credits; an Area Repair Tool, a Rifle, a " +
                "Virulent Disperser, an EMP Torqueshell Rifle. Esoobac hovers on the ramps just outside the water refinery. Patch " +
                "notes 13 Nov 2007: the item drops for the whole group.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadWarpedWaypointV1",
                "Level42 estimated; requires 1570. Esoobac 800016 new (Lasher boss class 10331, level 44) alone in pool 800017 " +
                "outside the facility; the matrix a 100% drop while 1 is open, the killer's on the open map (deviation: not the " +
                "group's); held completes 1, opens 2. One personal console 9478 (arg1, 55->56, name187) by waypoint 87, locked to " +
                "the matrix: its use takes it, completes 2. Markers Esoobac r30, console 321 r10. Items 119334, 11937, 12077, " +
                "49596 (lowest Uncommon, band 42), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The matrix's drop; the player's own waypoint console, locked to the matrix, used once.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                ExistingFactObjectiveIds = new() { Find },
                Items = new()
                {
                    new MissionItemBinding(MatrixKey, MatrixTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        Drop: new MissionItemDropDefinition(new[] { B.Esoobac }, Find, ThunderheadMissionDataV1.MapContextId, MatrixChance, 1))
                }
            };
            scene.Actors[ConsoleRole] = new SceneActorDefinition(ConsoleRole, SceneActorKind.Object, ConsoleClass, B.ConsoleAt,
                Orientation: B.ConsoleOrientation, InitialObjectState: OffState, NameOverrideId: ConsoleName,
                UseAction: new SceneObjectAction(MissionId, Replace, 1, UseArgument), KeyItemTemplateId: MatrixTemplate);
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{ConsoleRole}", ConsoleRole) } };
            scene.Sequences[1] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("console-fixed", ConsoleRole, OnState),
                    new SetInteractionIntent($"close-{ConsoleRole}", ConsoleRole, false)
                },
                Signals = { new SceneMissionSignal(MissionId, Replaced, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
