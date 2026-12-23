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
    /// Missing Troops (native mission 1414), Quasso Station (squad instance 2105): Headquarters has found the missing troops in
    /// the holding cells on the station's bottom floor: find them and do what can be done.
    ///
    /// Native: texts 12219-12223 (missionconversation; 12223 "none"): title "Missing Troops", offer 12221 ("I found them! ... some
    /// holding cells on the bottom floor of the station. ... Do what you can to get them out of there."), turn-in 12222 ("What a
    /// waste of life. The Bane really piss me off. Good attempt Soldier."). Objectives (missionobjective) 1 "Find Sandra"
    /// 12461/12462, 2 "Find Alex" 12463/12464, 3 "Find Lt. Brown" 12465/12466, 4 "Help Lt. Brown" 12467/12468, 5 "Kill Switch"
    /// 12469/12470, 6 "Open Cell" 12471/12472, 7 "Get Brown to Lacey" 12473/12474, 8 "should not be visible" 12483/12484; no
    /// objective conversation. Name 9601 "Lt. Brown" (none for Sandra or Alex). Use names 139 "Kill Switch", 140 "Cell Door
    /// Control" (usablenameoverride). Indicator names 206 "Quasso Station Prison", 207 "Medic Lacey".
    ///
    /// Sourced: TaRapedia Missing Troops (0.5): giver Headquarters, by radio, turned in by radio; requires Barracks Sweep; 120,000
    /// XP, 9,000 credits; one of Vextronics Torqueshell Rifle, Vextronics Pulse Staff, Phoenix Radial Repair Tool, Vextronics
    /// Incendiary Leech Gun; "All three prisoners are in the eastern bank of cells in the eastern section of the prison, directly
    /// below Lt. Brown. Choosing to save Lt. Brown results in a hideously long escort sequence and he doesn't survive anyway."
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 46. Offered by radio when 1413 is rewarded and again on arrival in the station; turned in by radio. Requires 1413.
    ///    Bound to the squad's copy.
    ///  - 1, 2: areas at Sandra's and Alex' cells in the east prison chunnel (they are found dead: 12222; no NPC is shown, the
    ///    client has no name for them: deviation). 3: the area at Brown's cell; Brown the member's own (OwnerOnly, 800042), in his
    ///    cell from the arrival. 3 opens 4, 5 and 6.
    ///  - 5 (not required): the member's own Kill Switch (7468 under name 139) by the cells: Brown falls (killed by nobody), 6 fails.
    ///    6 (not required): the member's own Cell Door Control (7468 under name 140): Brown follows the member, 7 opens, 5 fails.
    ///    7 (not required): the member at Lacey (an area, the player only: the follow has no catch-up over the station's levels,
    ///    D56): Brown falls ("he doesn't survive anyway"). 4 completes on 5 or on 7.
    ///  - Hidden 8 (the client's "should not be visible"): 1, 2 and 4 counted (an aggregation); hidden 9 (ours, 8's texts) follows
    ///    8: the reward.
    ///  - Markers: 206 "Quasso Station Prison" on the east chunnel (1), 2 and 3 the cells, 5 the Kill Switch, 6 the Cell Door
    ///    Control, 207 "Medic Lacey" (7); 4 Brown.
    ///  - The items by TaRapedia's names, the lowest Uncommon template of each in the band (client entityclass names; Radial =
    ///    Area, Pulse = EMP, Incendiary = Fire): Torqueshell Rifle Physical 12111 (43-47), Staff EMP 12047 (45-49), Field Repair Area
    ///    119102 (45-49), LeechGun Fire 12057 (44-48); one to choose.
    /// </summary>
    public static class ThunderheadMissingTroopsV1
    {
        public const uint MissionId = 1414;
        public const uint Level = 46;
        public const uint Quasso = Q.Quasso;
        public const uint FindSandra = 1, FindAlex = 2, FindBrown = 3, HelpBrown = 4, KillSwitch = 5, OpenCell = 6, ToLacey = 7,
            Found = 8, Rewarded = 9;    // 8 the client's hidden one; 9 server only
        public const uint SandraArea = 1, AlexArea = 2, BrownArea = 3, LaceyArea = 4;
        /// <summary>Scenarios: the Kill Switch used, the Cell Door Control used, the cell's choices usable (3 done), Brown falls (7 done).</summary>
        public const uint SwitchUsed = 1, CellOpened = 2, ChoicesReady = 3, BrownFalls = 4, KillSwitchFalls = 5;
        public const uint SwitchSequence = 11, CellSequence = 12;

        public const uint ObjectClass = ThunderheadBugEmV1.ConsoleClass;   // UsableTwoStateBaneConsoleSwitchV01
        public const uint KillSwitchName = 139, CellDoorName = 140;        // usablenameoverridelanguage
        public const uint OffState = ThunderheadBugEmV1.OffState, OnState = ThunderheadBugEmV1.OnState, UseArgument = 1;
        public const string BrownRole = "quasso-lt-brown", KillSwitchRole = "quasso-prison-kill-switch", CellDoorRole = "quasso-cell-door-control";
        public const uint PrisonMarker = 206, LaceyMarker = ThunderheadBugEmV1.LaceyMarker;
        public const double CellRadius = 4, CellHalfHeight = 4, LaceyRadius = 8, LaceyHalfHeight = 6;
        public const double PrisonMarkerRadius = 16, NpcMarkerRadius = 6, ObjectMarkerRadius = 4;
        public static readonly ScenePosition PrisonAt = new(-367.2f, -48.5f, 203.8f);

        public const uint Experience = 120000;
        public const uint Credits = 9000;
        public const uint TorqueshellRifle = 12111;     // Weapon_Avatar_Torqueshell_Rifle_Physical_UNC_43_to_47
        public const uint PulseStaff = 12047;           // Weapon_Avatar_Staff_EMP_UNC_45_to_49
        public const uint RadialRepairTool = 119102;    // Tool_Avatar_Field_Repair_Area_UNC_45_to_49
        public const uint IncendiaryLeechGun = 12057;   // Weapon_Avatar_LeechGun_Fire_UNC_44_to_48

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Missing Troops", 12219, null, null, Level);
            mission.RadioOfferAndCompletion(MissionOfferSourceDefinition.MissionRewarded(ThunderheadBarracksSweepV1.MissionId),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Quasso));
            mission.Reward(Experience, Credits, new[] { TorqueshellRifle, PulseStaff, RadialRepairTool, IncendiaryLeechGun });
            mission.Prerequisite(ThunderheadBarracksSweepV1.MissionId);
            mission.Scenario(SwitchUsed, "The prison's Kill Switch used", 1);
            mission.Scenario(CellOpened, "Brown's Cell Door Control used", 1);
            mission.Scenario(ChoicesReady, "The Kill Switch and the Cell Door Control usable (3 done)", 0);
            mission.Scenario(BrownFalls, "At Lacey: Brown falls (7 done)", 0);
            mission.Scenario(KillSwitchFalls, "The Kill Switch: Brown falls, the door goes (5 done)", 0);
            var sandra = C.SandraAt;
            var alex = C.AlexAt;
            var brown = C.BrownAt;
            var lacey = Q.LaceyAt;
            mission.Area(SandraArea, Quasso, sandra.X, sandra.Y, sandra.Z, CellRadius, CellHalfHeight);
            mission.Area(AlexArea, Quasso, alex.X, alex.Y, alex.Z, CellRadius, CellHalfHeight);
            mission.Area(BrownArea, Quasso, brown.X, brown.Y, brown.Z, CellRadius, CellHalfHeight);
            mission.Area(LaceyArea, Quasso, lacey.X, lacey.Y, lacey.Z, LaceyRadius, LaceyHalfHeight);

            mission.Objective(FindSandra, 12461, 12462, 0, MissionObjectiveState.Incomplete);
            mission.Objective(FindAlex, 12463, 12464, 1, MissionObjectiveState.Incomplete);
            mission.Objective(FindBrown, 12465, 12466, 2, MissionObjectiveState.Incomplete);
            mission.Objective(HelpBrown, 12467, 12468, 3, MissionObjectiveState.Inactive);
            mission.Objective(KillSwitch, 12469, 12470, 4, MissionObjectiveState.Inactive, required: false);
            mission.Objective(OpenCell, 12471, 12472, 5, MissionObjectiveState.Inactive, required: false);
            mission.Objective(ToLacey, 12473, 12474, 6, MissionObjectiveState.Inactive, required: false);
            mission.Objective(Found, 12483, 12484, 7, MissionObjectiveState.Incomplete, required: false);      // hidden
            mission.Objective(Rewarded, 12483, 12484, 8, MissionObjectiveState.Incomplete);                    // hidden

            // 1-3: the cells found.
            mission.Transition(FindSandra);
            mission.EnterArea(FindSandra, SandraArea);
            mission.Transition(FindAlex);
            mission.EnterArea(FindAlex, AlexArea);
            mission.Transition(FindBrown);
            mission.EnterArea(FindBrown, BrownArea);
            ThunderheadBugEmV1.Open(mission, FindBrown, 1, HelpBrown);
            ThunderheadBugEmV1.Open(mission, FindBrown, 3, KillSwitch);
            ThunderheadBugEmV1.Open(mission, FindBrown, 5, OpenCell);
            mission.Action(FindBrown, 7, MissionActionKind.StartScenario, scenario: ChoicesReady);

            // 4: Brown's end: by the Kill Switch (5) or at Lacey (7).
            mission.Transition(HelpBrown);
            mission.ObjectiveState(HelpBrown, KillSwitch, MissionObjectiveState.Completed);
            mission.Transition(HelpBrown, 2, 2);
            mission.ObjectiveState(HelpBrown, 2, ToLacey, MissionObjectiveState.Completed);

            // 5: the Kill Switch: Brown falls, the door's control goes. 6 done first fails it.
            mission.Transition(KillSwitch);
            mission.Progress(KillSwitch, MissionProgressEventKind.ScenarioEvent, 1, null, counter: SwitchUsed);
            mission.Action(KillSwitch, 1, MissionActionKind.StartScenario, scenario: KillSwitchFalls);
            mission.Transition(KillSwitch, 2, 2, MissionObjectiveState.Failed);
            mission.ObjectiveState(KillSwitch, 2, OpenCell, MissionObjectiveState.Completed);

            // 6: the cell open: Brown follows (the scene's step), 7 opens. 5 done first fails it.
            mission.Transition(OpenCell);
            mission.Progress(OpenCell, MissionProgressEventKind.ScenarioEvent, 1, null, counter: CellOpened);
            ThunderheadBugEmV1.Open(mission, OpenCell, 1, ToLacey);
            mission.Transition(OpenCell, 2, 2, MissionObjectiveState.Failed);
            mission.ObjectiveState(OpenCell, 2, KillSwitch, MissionObjectiveState.Completed);

            // 7: the member at Lacey: Brown falls.
            mission.Transition(ToLacey);
            mission.EnterArea(ToLacey, LaceyArea);
            mission.Action(ToLacey, 1, MissionActionKind.StartScenario, scenario: BrownFalls);

            // 9, hidden: 8 (1, 2, 4 counted) done: the reward (the turn-in by radio).
            mission.Transition(Rewarded);
            mission.ObjectiveState(Rewarded, Found, MissionObjectiveState.Completed);
            mission.Action(Rewarded, 1, MissionActionKind.GrantReward, reward: 1);

            mission.NamedIndicator(FindSandra, PrisonMarker, PrisonAt.X, PrisonAt.Y, PrisonAt.Z, PrisonMarkerRadius, Quasso);
            mission.Indicator(FindSandra, 1, sandra.X, sandra.Y, sandra.Z, CellRadius, Quasso);
            mission.Indicator(FindAlex, 2, alex.X, alex.Y, alex.Z, CellRadius, Quasso);
            mission.Indicator(FindBrown, 3, brown.X, brown.Y, brown.Z, CellRadius, Quasso);
            mission.Indicator(HelpBrown, 4, brown.X, brown.Y, brown.Z, NpcMarkerRadius, Quasso);
            mission.Indicator(KillSwitch, 5, C.KillSwitchAt.X, C.KillSwitchAt.Y, C.KillSwitchAt.Z, ObjectMarkerRadius, Quasso);
            mission.Indicator(OpenCell, 6, C.CellDoorAt.X, C.CellDoorAt.Y, C.CellDoorAt.Z, ObjectMarkerRadius, Quasso);
            mission.NamedIndicator(ToLacey, LaceyMarker, lacey.X, lacey.Y, lacey.Z, LaceyRadius, Quasso);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1414",
                "Native1 'Find Sandra' 12461/12462, 2 'Find Alex' 12463/12464, 3 'Find Lt. Brown' 12465/12466, 4 'Help Lt. Brown' " +
                "12467/12468, 5 'Kill Switch' 12469/12470, 6 'Open Cell' 12471/12472, 7 'Get Brown to Lacey' 12473/12474, 8 hidden " +
                "12483/12484; no objective conversation. Texts 12219-12223. Name 9601. Use names 139, 140. Indicator names 206, 207.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Missing_Troops",
                "Headquarters by radio; requires Barracks Sweep; 120000XP, 9000 credits; Vextronics Torqueshell Rifle, Pulse Staff, " +
                "Phoenix Radial Repair Tool, Vextronics Incendiary Leech Gun; all three in the eastern bank of cells, directly below " +
                "Lt. Brown; saving Brown is a long escort and he doesn't survive.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadMissingTroopsV1",
                "Level46; radio offer (1413 rewarded, arrival in 2105) and radio completion; requires 1413; bound to the squad's copy. " +
                "1-3 areas r4 at the east chunnel's cells; the member's own Brown 800042; 5 the member's own Kill Switch 7468 " +
                "(name139): Brown falls; 6 the member's own Cell Door Control 7468 (name140): Brown follows, 7 the member at Lacey r8: " +
                "Brown falls; 5 and 6 fail each other; 4 on 5 or 7; hidden 8 counts 1, 2, 4, hidden 9 the reward. Markers 206, the " +
                "cells, Brown, the switch, the door control, 207. Items 12111, 12047, 119102, 12057.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own Brown, Kill Switch and Cell Door Control, in the squad's copy.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso,
                HiddenObjectiveIds = new() { Found, Rewarded },
                ObjectiveAggregations = new()
                {
                    [Found] = new MissionObjectiveAggregation(new[] { FindSandra, FindAlex, HelpBrown }, 3)
                },
                DefeatSequences = new()
            };
            // Brown can fall (the Kill Switch, the end at Lacey): not invulnerable; the member's own.
            scene.Actors[BrownRole] = new SceneActorDefinition(BrownRole, SceneActorKind.Creature, C.Brown, C.BrownAt,
                FollowOffset: new ScenePosition(0f, 0f, -2.5f), OwnerOnly: true);
            scene.Actors[KillSwitchRole] = new SceneActorDefinition(KillSwitchRole, SceneActorKind.Object, ObjectClass, C.KillSwitchAt,
                InitiallyInteractable: false, InitialObjectState: OffState, NameOverrideId: KillSwitchName,
                UseAction: new SceneObjectAction(MissionId, KillSwitch, SwitchSequence, UseArgument));
            scene.Actors[CellDoorRole] = new SceneActorDefinition(CellDoorRole, SceneActorKind.Object, ObjectClass, C.CellDoorAt,
                InitiallyInteractable: false, InitialObjectState: OffState, NameOverrideId: CellDoorName,
                UseAction: new SceneObjectAction(MissionId, OpenCell, CellSequence, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                World =
                {
                    new EnsureActorIntent($"create-{BrownRole}", BrownRole),
                    new EnsureActorIntent($"create-{KillSwitchRole}", KillSwitchRole),
                    new EnsureActorIntent($"create-{CellDoorRole}", CellDoorRole)
                }
            };
            scene.Sequences[ChoicesReady] = new SceneSequenceDefinition
            {
                World =
                {
                    new SetInteractionIntent("kill-switch-usable", KillSwitchRole, true),
                    new SetInteractionIntent("cell-door-control-usable", CellDoorRole, true)
                }
            };
            scene.Sequences[SwitchSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("kill-switch-on", KillSwitchRole, OnState),
                    new SetInteractionIntent("kill-switch-done", KillSwitchRole, false)
                },
                Signals = { new SceneMissionSignal(MissionId, SwitchUsed, 1) }
            };
            scene.Sequences[KillSwitchFalls] = new SceneSequenceDefinition
            {
                World =
                {
                    new KillActorIntent("brown-falls-kill-switch", BrownRole),
                    new RemoveActorIntent("cell-door-control-goes", CellDoorRole)
                }
            };
            scene.Sequences[CellSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("cell-door-control-on", CellDoorRole, OnState),
                    new SetInteractionIntent("cell-door-control-done", CellDoorRole, false),
                    new RemoveActorIntent("kill-switch-goes", KillSwitchRole),
                    new FollowActorIntent("brown-follows", BrownRole, 0, Enabled: true)
                },
                Signals = { new SceneMissionSignal(MissionId, CellOpened, 1) }
            };
            scene.Sequences[BrownFalls] = new SceneSequenceDefinition
            {
                World =
                {
                    new FollowActorIntent("brown-stops", BrownRole, 0, Enabled: false),
                    new KillActorIntent("brown-falls-at-lacey", BrownRole)
                }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
