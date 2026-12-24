using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using C = ThunderheadQuassoChainNpcsV1;
    using Q = ThunderheadQuassoNpcsV1;

    /// <summary>
    /// Stopping the Unstoppable (native mission 1412), Quasso Station (squad instance 2105): Headquarters calls after Explosive
    /// Reinforcements: the station has two construction and repair bays for the Juggernauts; destroy the Juggernauts in both.
    ///
    /// Native: texts 12209-12213 (missionconversation; 12213 "none"): title "Stopping the Unstoppable", log 12210 "Destroy the
    /// Juggernauts in the warehouse.", offer 12211 ("... two large construction and repair bays for the Juggernauts. If you can get
    /// in there and disrupt or destroy the Juggernauts that would greatly help our troops here on the surface. ..."), turn-in
    /// 12212 ("That should weaken the Bane's forces for some time, out here in Thunderhead. ..."). Objectives (missionobjective) 1
    /// "Destroy the Juggernauts in the first warehouse." 12286/12287, 2 "Destroy the Juggernauts in the second warehouse."
    /// 15924/15925 (15925 empty); no objective conversation. Indicator names 199 "Juggernaut Warehouse 01", 200 "Juggernaut
    /// Warehouse 02"; the client map's labels (uimapmarker staticmarkers, 2105) 537 "Juggernaut Warehouse 01" at (137.2, 15.5,
    /// 227.8) and 538 "Juggernaut Warehouse 02" at (-102.0, 15.5, 355.4), each round four ArchBaneGenObjJuggernautV01 frames. Use
    /// name 139 KILL_SWITCH "Kill Switch" (usablenameoverride, the Quasso block 119-140).
    ///
    /// Sourced: TaRapedia Stopping the Unstoppable (0.5, a stub): giver Headquarters, by radio; requires Explosive Reinforcements;
    /// follow-up Barracks Sweep; 9,000 credits, XP not given; one of Pulsar Mech Armor Legs (icon 6), Teleract Stealth Armor Vest
    /// (5), Pathogex Hazmat Armor Boots (3), Teleract Motor Assist Armor Boots (6); "Juggernauts and Thrax Technicians" in the bays;
    /// "a button in one of the side corridors that kills all Juggernauts in the bay"; "The 'Kill Switches' are located at {135,
    /// 308} and {-185, 353}" (Idaho, 2008-04-08; the map's (x, z): catwalk platforms at (136.4, 23.6, 305.2) and (-180.2, 23.6,
    /// 356.0), each by an overlook endcap, the client map).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45. Offered by radio when 1411 is rewarded and again on arrival in the station; turned in by radio (12212 is
    ///    Headquarters'). Requires 1411. Bound to the squad's copy.
    ///  - 1, 2: each warehouse's Juggernaut pool (ThunderheadQuassoChainNpcsV1 800039, 800040: two Juggernauts 800038 each, a
    ///    copy of Crucible's level-42 Juggernaut 770041 at level 45) dead at once in the squad's copy (SpawnPoolCleared). A pool
    ///    dead before the accept does not count (an objective with two ways cannot take existing facts, MissionObjectiveDefinition:
    ///    the player kills them when they are back; deviation). Upstream's Thrax pools in the bays stay as they are.
    ///  - Or each warehouse's own Kill Switch (7468 under the client's name 139, 55 to 56, argument 1) at TaRapedia's places: its
    ///    use completes that warehouse's objective (a second transition). The Juggernauts stay standing (deviation: no scene
    ///    intent kills a public pool's creatures).
    ///  - Hidden 3 (ours): 1 and 2 counted (an aggregation); hidden 4 (ours) follows 3: the reward. 3 and 4 use 1's texts.
    ///  - Markers: 199 and 200 on the warehouses (the labels), one on each Kill Switch.
    ///  - XP ESTIMATE 120,000 (Barracks Sweep's, TaRapedia gives none). The items by TaRapedia's names and icons at level 45
    ///    (client entityclass names; Mech V06 and Stealth V05 have only a Rare class there): Mech V06 Legs 46150, Stealth V05
    ///    Vest 41297, Hazmat V03 Boots 21120, Motor Assist V06 Boots 30187; one to choose.
    /// </summary>
    public static class ThunderheadStoppingTheUnstoppableV1
    {
        public const uint MissionId = 1412;
        public const uint Level = 45;
        public const uint Quasso = Q.Quasso;
        public const uint FirstWarehouse = 1, SecondWarehouse = 2, Cleared = 3, Rewarded = 4;    // 3, 4: server only, hidden
        /// <summary>Scenarios: the first and the second warehouse's Kill Switch used.</summary>
        public const uint FirstSwitchUsed = 1, SecondSwitchUsed = 2;
        public const uint FirstSwitchSequence = 11, SecondSwitchSequence = 12;

        public const uint SwitchClass = ThunderheadBugEmV1.ConsoleClass;   // UsableTwoStateBaneConsoleSwitchV01
        public const uint SwitchName = 139;             // usablenameoverridelanguage KILL_SWITCH
        public const uint OffState = ThunderheadBugEmV1.OffState, OnState = ThunderheadBugEmV1.OnState, UseArgument = 1;
        public const string FirstSwitchRole = "quasso-warehouse-1-kill-switch", SecondSwitchRole = "quasso-warehouse-2-kill-switch";
        public const uint FirstMarker = 199, SecondMarker = 200;       // missionobjectiveindicatorlanguage
        public const double WarehouseMarkerRadius = 25, ObjectMarkerRadius = 6;

        public const uint Experience = 120000;          // ESTIMATE (TaRapedia none)
        public const uint Credits = 9000;
        public const uint MechLegs = 46150;             // Armor_T3_Mech_V06_RAR_Legs_45_to_49
        public const uint StealthVest = 41297;          // Armor_T3_Stealth_V05_RAR_Vest_45_to_49
        public const uint HazmatBoots = 21120;          // Armor_T2_Hazmat_V03_UNC_Boots_44_to_48
        public const uint MotorAssistBoots = 30187;     // Armor_T1_MotorAssist_V06_UNC_Boots_43_to_47

        /// <summary>Each warehouse: its objective, pool, label, Kill Switch (role, place, scenario, sequence), marker.</summary>
        public static readonly (uint Objective, uint Pool, ScenePosition Label, string SwitchRole, ScenePosition SwitchAt, uint Used, uint Sequence, uint Marker)[] Warehouses =
        {
            (FirstWarehouse, C.FirstWarehousePool, C.FirstWarehouseAt, FirstSwitchRole, C.FirstKillSwitchAt, FirstSwitchUsed, FirstSwitchSequence, FirstMarker),
            (SecondWarehouse, C.SecondWarehousePool, C.SecondWarehouseAt, SecondSwitchRole, C.SecondKillSwitchAt, SecondSwitchUsed, SecondSwitchSequence, SecondMarker)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Stopping the Unstoppable", 12209, null, null, Level);
            mission.RadioOfferAndCompletion(MissionOfferSourceDefinition.MissionRewarded(ThunderheadExplosiveReinforcementsV1.MissionId),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Quasso));
            mission.Reward(Experience, Credits, new[] { MechLegs, StealthVest, HazmatBoots, MotorAssistBoots });
            mission.Prerequisite(ThunderheadExplosiveReinforcementsV1.MissionId);
            mission.Scenario(FirstSwitchUsed, "The first warehouse's Kill Switch used", 1);
            mission.Scenario(SecondSwitchUsed, "The second warehouse's Kill Switch used", 1);

            mission.Objective(FirstWarehouse, 12286, 12287, 0, MissionObjectiveState.Incomplete);
            mission.Objective(SecondWarehouse, 15924, 15925, 1, MissionObjectiveState.Incomplete);
            mission.Objective(Cleared, 12286, 12287, 2, MissionObjectiveState.Incomplete, required: false);    // hidden
            mission.Objective(Rewarded, 12286, 12287, 3, MissionObjectiveState.Incomplete);                    // hidden

            // Each: its Juggernaut pool dead in the squad's copy, or its Kill Switch used.
            foreach (var (objective, pool, label, role, at, used, _, marker) in Warehouses)
            {
                mission.Transition(objective);
                mission.Progress(objective, MissionProgressEventKind.SpawnPoolCleared, pool, null);
                mission.Transition(objective, 2, 2);
                mission.Progress(objective, 2, MissionProgressEventKind.ScenarioEvent, 1, null, counter: used);
                mission.NamedIndicator(objective, marker, label.X, label.Y, label.Z, WarehouseMarkerRadius, Quasso);
                mission.Indicator(objective, objective, at.X, at.Y, at.Z, ObjectMarkerRadius, Quasso);
            }

            // 4, hidden: 3 (1 and 2 counted) done: the reward (the turn-in by radio).
            mission.Transition(Rewarded);
            mission.ObjectiveState(Rewarded, Cleared, MissionObjectiveState.Completed);
            mission.Action(Rewarded, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1412",
                "Native1 'Destroy the Juggernauts in the first warehouse.' 12286/12287, 2 '... second warehouse.' 15924/15925, no " +
                "counters, no objective conversation. Texts 12209-12213. Indicator names 199, 200; map labels 537 (137.2,15.5,227.8), " +
                "538 (-102,15.5,355.4). Use name 139 Kill Switch.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Stopping_the_Unstoppable",
                "Headquarters by radio; requires Explosive Reinforcements; follow-up Barracks Sweep; 9000 credits, no XP; Pulsar Mech " +
                "Armor Legs 6, Teleract Stealth Armor Vest 5, Pathogex Hazmat Armor Boots 3, Teleract Motor Assist Armor Boots 6; Kill " +
                "Switches at {135, 308} and {-185, 353}.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadStoppingTheUnstoppableV1",
                "Level45; radio offer (1411 rewarded, arrival in 2105) and radio completion; requires 1411; bound to the squad's copy. " +
                "1/2 the warehouse's Juggernaut pool (800039/800040, 2x 800038) cleared; or its Kill Switch 7468 " +
                "(name139, 55->56, arg1) used (the Juggernauts stay); hidden 3 counts 1-2, hidden 4 the reward. Markers 199/200, the switches. XP 120000 ESTIMATE. Items 46150, " +
                "41297, 21120, 30187.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own two Kill Switches, in the squad's copy; 3 counts 1 and 2.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso,
                HiddenObjectiveIds = new() { Cleared, Rewarded },
                ObjectiveAggregations = new()
                {
                    [Cleared] = new MissionObjectiveAggregation(new[] { FirstWarehouse, SecondWarehouse }, 2)
                }
            };
            var arrival = new SceneSequenceDefinition();
            foreach (var (objective, _, _, role, at, used, sequence, _) in Warehouses)
            {
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, SwitchClass, at,
                    InitialObjectState: OffState, NameOverrideId: SwitchName,
                    UseAction: new SceneObjectAction(MissionId, objective, sequence, UseArgument));
                arrival.World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{role}-on", role, OnState),
                        new SetInteractionIntent($"{role}-done", role, false)
                    },
                    Signals = { new SceneMissionSignal(MissionId, used, 1) }
                };
            }
            scene.Sequences[0] = arrival;
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
