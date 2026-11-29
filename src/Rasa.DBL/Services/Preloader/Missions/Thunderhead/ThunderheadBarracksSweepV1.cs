using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using C = ThunderheadQuassoChainNpcsV1;
    using Q = ThunderheadQuassoNpcsV1;

    /// <summary>
    /// Barracks Sweep (native mission 1413), Quasso Station (squad instance 2105): Headquarters calls after Stopping the
    /// Unstoppable: four battalion barracks on the station's barracks level; kill them all, room by room or with the poison.
    ///
    /// Native: texts 12214-12218 (missionconversation; 12218 "none"): title "Barracks Sweep", log 12215, offer 12216 ("... there
    /// are four battalion barracks located on the floor that you are on. ... Find some way to kill them all. ..."), turn-in 12217
    /// ("That does it for those crusties, great work!"). Objectives (missionobjective) 1-4 "Barracks Chamber 1-4" 12428/12429
    /// (counter 12430, empty), 12431/12432, 12433/12434, 12435/12436; 5 "Find_poison" 12700/12701; 6 "Poison?" 12702/12703; no
    /// objective conversation. Use names 124 EXPERIMENTAL_BANE_POISON "Experimental Bane Poison", 125 "Ventilation Control
    /// Receptor" (usablenameoverride). Item class 25674 MisQuassoExperimentalBanePoison, templates 97542, 97543 (itemtemplate).
    /// Indicator names 202-205 "Bane Stasis Room 01-04". The client map: labels 533-536 the stasis rooms (01 SE, 02 SW, 03 NW, 04
    /// NE), 540 Quasso Infirmary (-447.2, -9.4, 147.6); the service tunnels below Room 04 (ArchBaneIndustrialServiceTee32mV02 at
    /// (-375.2, -25, 316), ArchBaneIndustrialServiceRoom16m16mV01 at (-407.2, -25, 332)).
    ///
    /// Sourced: TaRapedia Barracks Sweep (0.5): giver Headquarters, by radio; requires Stopping the Unstoppable; follow-up Missing
    /// Troops; 120,000 XP, 9,000 credits; one of Vextronics Filament Blade, Dynamo Conical Repair Tool, Vitalius Endothermic
    /// Polarity Gun, Vextronics Rocket Launcher; "Destroy the Bane Stasis chambers and kill the Thrax in the barracks"; "head north
    /// a bit to enter the infirmary and pick up a poison cannister. Head to the tunnels below the northeast barracks room and use
    /// the poison cannister. Alternatively, simply enter each barracks room and kill the swarms of Thrax". PlanetTR patch notes
    /// (2008): the poison could be used before it was found (fixed): the receptor needs the poison.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45. Offered by radio when 1412 is rewarded and again on arrival in the station (TaRapedia's offer at the spiral
    ///    ramp is not built: deviation); turned in by radio. Requires 1412. Bound to the squad's copy.
    ///  - 1-4: each room's pool dead at once in the squad's copy (SpawnPoolCleared): Room 01 upstream's 531756, 02 531755, 03
    ///    531754, 04 the new 800041 (ThunderheadQuassoChainNpcsV1). A room cleared before the accept does not count (two ways to
    ///    complete: no existing facts; deviation). The stasis chambers stay (map statics).
    ///  - 5 (not required): the member's own Experimental Bane Poison (UsableTwoStateBaneConsoleSwitchV01 7468 under name 124, 55
    ///    to 56, argument 1) in the infirmary; its use gives the poison 97542 (a mission item, removed at the end).
    ///  - 6 (not required, opens on 5): the member's own Ventilation Control Receptor (7468 under name 125) in the tunnels below
    ///    Room 04, locked to the poison; its use takes it, completes 6, and with it 1-4 (each a second transition on 6's state).
    ///    The Thrax stay standing (deviation: no scene intent kills a public pool's creatures).
    ///  - Hidden 7 (ours): 1-4 counted (an aggregation); hidden 8 (ours) follows 7: the reward. 7 and 8 use 1's texts.
    ///  - Markers: 202-205 on the rooms' labels; 5 the poison; 6 the receptor.
    ///  - The items by TaRapedia's names, the lowest Uncommon template of each in the band (client entityclass names; Conical =
    ///    Direct, Endothermic = Ice): Blade Physical 12095 (41-45), Field Repair Direct 18288 (45-49), PolarityGun Ice 12137 (43-47),
    ///    RocketLauncher Physical 12081 (44-48); one to choose.
    /// </summary>
    public static class ThunderheadBarracksSweepV1
    {
        public const uint MissionId = 1413;
        public const uint Level = 45;
        public const uint Quasso = Q.Quasso;
        public const uint Room1 = 1, Room2 = 2, Room3 = 3, Room4 = 4, FindThePoison = 5, UseThePoison = 6, Swept = 7, Rewarded = 8;
        /// <summary>Scenarios: the poison taken, the receptor used, the receptor usable (5 done).</summary>
        public const uint PoisonTaken = 1, ReceptorUsed = 2, ReceptorReady = 3;
        public const uint PoisonSequence = 11, ReceptorSequence = 12;

        public const uint ObjectClass = ThunderheadBugEmV1.ConsoleClass;   // UsableTwoStateBaneConsoleSwitchV01
        public const uint PoisonName = 124, ReceptorName = 125;            // usablenameoverridelanguage
        public const uint OffState = ThunderheadBugEmV1.OffState, OnState = ThunderheadBugEmV1.OnState, UseArgument = 1;
        public const string PoisonRole = "quasso-experimental-bane-poison", ReceptorRole = "quasso-ventilation-control-receptor";
        public const string PoisonKey = "experimental-bane-poison";
        public const uint PoisonTemplate = 97542;       // MisQuassoExperimentalBanePoison (item class 25674)
        public const uint FirstRoomMarker = 202;        // 202-205 Bane Stasis Room 01-04
        public const double RoomMarkerRadius = 15, ObjectMarkerRadius = 6;

        public static readonly uint[] Rooms = { Room1, Room2, Room3, Room4 };
        public static readonly uint[] RoomPools = { C.StasisRoom1Pool, C.StasisRoom2Pool, C.StasisRoom3Pool, C.StasisRoom4Pool };
        public static readonly (uint Name, uint Body)[] RoomTexts = { (12428, 12429), (12431, 12432), (12433, 12434), (12435, 12436) };

        public const uint Experience = 120000;
        public const uint Credits = 9000;
        public const uint FilamentBlade = 12095;        // Weapon_Avatar_Blade_Physical_UNC_41_to_45
        public const uint ConicalRepairTool = 18288;    // Tool_Avatar_Field_Repair_Direct_UNC_45_to_49
        public const uint EndothermicPolarityGun = 12137;   // Weapon_Avatar_PolarityGun_Ice_UNC_43_to_47
        public const uint RocketLauncher = 12081;       // Weapon_Avatar_RocketLauncher_Physical_UNC_44_to_48

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Barracks Sweep", 12214, null, null, Level);
            mission.RadioOfferAndCompletion(MissionOfferSourceDefinition.MissionRewarded(ThunderheadStoppingTheUnstoppableV1.MissionId),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Quasso));
            mission.Reward(Experience, Credits, new[] { FilamentBlade, ConicalRepairTool, EndothermicPolarityGun, RocketLauncher });
            mission.Prerequisite(ThunderheadStoppingTheUnstoppableV1.MissionId);
            mission.Scenario(PoisonTaken, "The Experimental Bane Poison taken", 1);
            mission.Scenario(ReceptorUsed, "The Ventilation Control Receptor used", 1);
            mission.Scenario(ReceptorReady, "The Ventilation Control Receptor usable (5 done)", 0);

            for (var i = 0; i < Rooms.Length; i++)
                mission.Objective(Rooms[i], RoomTexts[i].Name, RoomTexts[i].Body, (uint)i, MissionObjectiveState.Incomplete);
            mission.Objective(FindThePoison, 12700, 12701, 4, MissionObjectiveState.Incomplete, required: false);
            mission.Objective(UseThePoison, 12702, 12703, 5, MissionObjectiveState.Inactive, required: false);
            mission.Objective(Swept, 12428, 12429, 6, MissionObjectiveState.Incomplete, required: false);       // hidden
            mission.Objective(Rewarded, 12428, 12429, 7, MissionObjectiveState.Incomplete);                     // hidden

            // 1-4: the room's pool dead at once, or the poison in the vents (6 done).
            for (var i = 0; i < Rooms.Length; i++)
            {
                mission.Transition(Rooms[i]);
                mission.Progress(Rooms[i], MissionProgressEventKind.SpawnPoolCleared, RoomPools[i], null);
                mission.Transition(Rooms[i], 2, 2);
                mission.ObjectiveState(Rooms[i], 2, UseThePoison, MissionObjectiveState.Completed);
                var at = C.StasisRoomsAt[i];
                mission.NamedIndicator(Rooms[i], FirstRoomMarker + (uint)i, at.X, at.Y, at.Z, RoomMarkerRadius, Quasso);
            }

            // 5: the poison taken: the member's own canister; 6 opens, the receptor usable.
            mission.Transition(FindThePoison);
            mission.Progress(FindThePoison, MissionProgressEventKind.ScenarioEvent, 1, null, counter: PoisonTaken);
            mission.Action(FindThePoison, 1, MissionActionKind.IssueMissionItem,
                itemIntent: new IssueMissionItemIntent("the-canister-gives-the-poison", MissionId, PoisonKey, PoisonTemplate, 1));
            ThunderheadBugEmV1.Open(mission, FindThePoison, 2, UseThePoison);
            mission.Action(FindThePoison, 4, MissionActionKind.StartScenario, scenario: ReceptorReady);

            // 6: the receptor used: it takes the poison; 1-4 follow.
            mission.Transition(UseThePoison);
            mission.Progress(UseThePoison, MissionProgressEventKind.ScenarioEvent, 1, null, counter: ReceptorUsed);
            mission.Action(UseThePoison, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("the-receptor-takes-the-poison", MissionId, PoisonKey, 1, MissionItemScope.AssignmentIssued));

            // 8, hidden: 7 (1-4 counted) done: the reward (the turn-in by radio).
            mission.Transition(Rewarded);
            mission.ObjectiveState(Rewarded, Swept, MissionObjectiveState.Completed);
            mission.Action(Rewarded, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Indicator(FindThePoison, 1, C.PoisonAt.X, C.PoisonAt.Y, C.PoisonAt.Z, ObjectMarkerRadius, Quasso);
            mission.Indicator(UseThePoison, 2, C.ReceptorAt.X, C.ReceptorAt.Y, C.ReceptorAt.Z, ObjectMarkerRadius, Quasso);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1413",
                "Native1-4 'Barracks Chamber 1-4' 12428/12429 c12430, 12431/12432, 12433/12434, 12435/12436; 5 'Find_poison' " +
                "12700/12701; 6 'Poison?' 12702/12703; no objective conversation. Texts 12214-12218. Use names 124, 125. Item class " +
                "25674 (97542, 97543). Indicator names 202-205; map labels 533-536, 540.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Barracks_Sweep",
                "Headquarters by radio; requires Stopping the Unstoppable; follow-up Missing Troops; 120000XP, 9000 credits; Vextronics " +
                "Filament Blade, Dynamo Conical Repair Tool, Vitalius Endothermic Polarity Gun, Vextronics Rocket Launcher; the poison " +
                "canister in the infirmary, used in the tunnels below the northeast barracks room, or kill the Thrax in each room.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadBarracksSweepV1",
                "Level45; radio offer (1412 rewarded, arrival in 2105) and radio completion; requires 1412; bound to the squad's copy. " +
                "1-4 the rooms' pools 531756, 531755, 531754, 800041 cleared, or 6 done; 5 the member's own poison " +
                "7468 (name124) gives 97542; 6 the member's own receptor 7468 (name125), locked to 97542, takes it; hidden 7 counts " +
                "1-4, hidden 8 the reward. Markers 202-205, the poison, the receptor. Items 12095, 18288, 12137, 12081.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own poison and receptor, the poison item, in the squad's copy; 7 counts 1-4.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso,
                HiddenObjectiveIds = new() { Swept, Rewarded },
                ObjectiveAggregations = new()
                {
                    [Swept] = new MissionObjectiveAggregation(Rooms, (uint)Rooms.Length)
                },
                Items = new()
                {
                    new MissionItemBinding(PoisonKey, PoisonTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                }
            };
            scene.Actors[PoisonRole] = new SceneActorDefinition(PoisonRole, SceneActorKind.Object, ObjectClass, C.PoisonAt,
                InitialObjectState: OffState, NameOverrideId: PoisonName,
                UseAction: new SceneObjectAction(MissionId, FindThePoison, PoisonSequence, UseArgument));
            scene.Actors[ReceptorRole] = new SceneActorDefinition(ReceptorRole, SceneActorKind.Object, ObjectClass, C.ReceptorAt,
                InitiallyInteractable: false, InitialObjectState: OffState, NameOverrideId: ReceptorName,
                UseAction: new SceneObjectAction(MissionId, UseThePoison, ReceptorSequence, UseArgument), KeyItemTemplateId: PoisonTemplate);
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                World = { new EnsureActorIntent($"create-{PoisonRole}", PoisonRole), new EnsureActorIntent($"create-{ReceptorRole}", ReceptorRole) }
            };
            scene.Sequences[PoisonSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("poison-taken", PoisonRole, OnState),
                    new SetInteractionIntent("poison-done", PoisonRole, false)
                },
                Signals = { new SceneMissionSignal(MissionId, PoisonTaken, 1) }
            };
            scene.Sequences[ReceptorReady] = new SceneSequenceDefinition
            {
                World = { new SetInteractionIntent("receptor-usable", ReceptorRole, true) }
            };
            scene.Sequences[ReceptorSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("receptor-poisoned", ReceptorRole, OnState),
                    new SetInteractionIntent("receptor-done", ReceptorRole, false)
                },
                Signals = { new SceneMissionSignal(MissionId, ReceptorUsed, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
