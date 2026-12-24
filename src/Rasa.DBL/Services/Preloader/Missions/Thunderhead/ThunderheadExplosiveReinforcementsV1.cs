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
    /// Explosive Reinforcements (native mission 1411), Quasso Station (squad instance 2105): Headquarters calls once the bug is
    /// on the communications terminal (Bug Em): a transport brings fresh Bane troops to the station's landing pads every few
    /// minutes; disable them.
    ///
    /// Native: texts 12204-12208 (missionconversation; 12208 "none"): title "Explosive Reinforcements", log 12205 "Find a way to
    /// disable to bane dropships from landing and replenishing their troops.", offer 12206 ("Excellent! I have a good signal to you
    /// now. ... every few minutes or so there is a transport that flies in and exchanges exhausted bane troops for fresh ones.
    /// See if you can find a way to disable their ability to pick up new troops."), turn-in 12207 ("Great job! We saw evidence of
    /// an explosion from out here. ... Head further in, we still have troops to find."). Objective (missionobjective) 1 "Disable
    /// Bane Landing Pads" 12278/12279; no objective conversation. Use name 119 GENERATOR_CONTROL_PANEL "Generator Control Panel"
    /// (usablenameoverride, beside 1391's 120). Indicator name 210 "Bane Landing Pad". The client map: the station's three Bane
    /// landing pads in the yard (ArchBaneObjLandingpadv02 at (8.4, 9.8, 13.4), (63.4, 9.5, 56.8), (-36.9, 9.5, 50.5)), and the
    /// observation room (ArchBaneIndustrialRoomControl24mV07 at (10.6, 44.4, -93.4)) on the arrival level, north of the arrival
    /// tunnel, its window (11, 52, -53) over the pads (QuassoStationRegionSweep).
    ///
    /// Sourced: TaRapedia Explosive Reinforcements (0.5): giver Headquarters, by radio; requires Bug Em; follow-up Stopping the
    /// Unstoppable; 55,000 XP, 6,600 credits; one of Class VIII Basic Med Pack (6), Class VIII Fragmentation Grenade (3), Class
    /// VIII EMP Bomb, Class VIII Cryogenic Grenade (3); "Head directly north through the communications room to find the console
    /// to use."; bug note (2008-04): "Do not activate the Generator Control Panel prior to beginning this mission."
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (the station's band 44-46, client gamecontext). Offered by radio when Bug Em is rewarded and again on arrival in
    ///    the station (as Ashen 1498's); turned in by radio (12207 is Headquarters'). Requires 1391. Bound to the squad's copy.
    ///  - 1: the member's own Generator Control Panel (UsableTwoStateBaneConsoleSwitchV01 7468 under the client's name 119, 55 to
    ///    56, argument 1) at the north end of the observation room, by its window over the pads (TaRapedia's "north through the
    ///    communications room": the room north of the arrival). Its use completes 1; the reward. The explosion and the pads' end
    ///    are not shown (the pads are the map's statics; deviation), and the dropships' troop exchange is not built (no transport
    ///    lands in the station on the server).
    ///  - Markers: 1 the panel, and 210 "Bane Landing Pad" on the middle pad.
    ///  - The items by TaRapedia's names and counts: Class VIII Basic Med Pack 45063, Fragmentation Grenade 45447, EMP Bomb 111233,
    ///    Cryogenic Grenade 111049; one to choose.
    /// </summary>
    public static class ThunderheadExplosiveReinforcementsV1
    {
        public const uint MissionId = 1411;
        public const uint Level = 44;
        public const uint Quasso = Q.Quasso;
        public const uint DisableThePads = 1;
        public const uint PanelUsed = 1;
        public const uint PanelSequence = 11;

        public const uint PanelClass = ThunderheadBugEmV1.ConsoleClass;    // UsableTwoStateBaneConsoleSwitchV01
        public const uint PanelName = 119;              // usablenameoverridelanguage GENERATOR_CONTROL_PANEL
        public const uint OffState = ThunderheadBugEmV1.OffState, OnState = ThunderheadBugEmV1.OnState, UseArgument = 1;
        public const string PanelRole = "quasso-generator-control-panel";
        public const uint PadMarker = 210;              // missionobjectiveindicatorlanguage "Bane Landing Pad"
        public static readonly ScenePosition PanelAt = C.GeneratorPanelAt;
        public const double ObjectMarkerRadius = 6, PadMarkerRadius = 15;

        public const uint Experience = 55000;
        public const uint Credits = 6600;
        public const uint BasicMedPack = 45063, BasicMedPacks = 6;     // Consumable_Medpack_08A_40, Class VIII Basic Med Pack
        public const uint FragGrenade = 45447, FragGrenades = 3;       // Class VIII Fragmentation Grenade
        public const uint EmpBomb = 111233, EmpBombs = 1;              // Class VIII EMP Bomb
        public const uint CryoGrenade = 111049, CryoGrenades = 3;      // Class VIII Cryogenic Grenade

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Explosive Reinforcements", 12204, null, null, Level);
            mission.RadioOfferAndCompletion(MissionOfferSourceDefinition.MissionRewarded(ThunderheadBugEmV1.MissionId),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Quasso));
            mission.Reward(Experience, Credits,
                new[] { (BasicMedPack, BasicMedPacks), (FragGrenade, FragGrenades), (EmpBomb, EmpBombs), (CryoGrenade, CryoGrenades) },
                new (uint, uint)[0]);
            mission.Prerequisite(ThunderheadBugEmV1.MissionId);
            mission.Scenario(PanelUsed, "The Generator Control Panel used", 1);

            mission.Objective(DisableThePads, 12278, 12279, 0, MissionObjectiveState.Incomplete);
            mission.Transition(DisableThePads);
            mission.Progress(DisableThePads, MissionProgressEventKind.ScenarioEvent, 1, null, counter: PanelUsed);
            mission.Action(DisableThePads, 1, MissionActionKind.GrantReward, reward: 1);

            var pad = C.MiddlePadAt;
            mission.Indicator(DisableThePads, 1, PanelAt.X, PanelAt.Y, PanelAt.Z, ObjectMarkerRadius, Quasso);
            mission.NamedIndicator(DisableThePads, PadMarker, pad.X, pad.Y, pad.Z, PadMarkerRadius, Quasso);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1411",
                "Native1 'Disable Bane Landing Pads' 12278/12279, no counter, no objective conversation. Texts 12204-12208. Use name " +
                "119 Generator Control Panel. Indicator name 210 Bane Landing Pad. Map: three ArchBaneObjLandingpadv02 in the yard, the " +
                "observation room ArchBaneIndustrialRoomControl24mV07 (10.6,44.4,-93.4).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Explosive_Reinforcements",
                "Headquarters by radio; requires Bug Em; follow-up Stopping the Unstoppable; 55000XP, 6600 credits; Class VIII Basic " +
                "Med Pack (6), Fragmentation Grenade (3), EMP Bomb, Cryogenic Grenade (3); north through the communications room to " +
                "the console; the Generator Control Panel (bug note 2008-04).");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadExplosiveReinforcementsV1",
                "Level44; radio offer (1391 rewarded, arrival in 2105) and radio completion; requires 1391; bound to the squad's " +
                "copy. 1 the member's own panel 7468 (name119, 55->56, arg1) at the observation room's north end; no explosion shown. " +
                "Markers the panel, 210 on the middle pad. Items 45063x6, 45447x3, 111233x1, 111049x3.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own Generator Control Panel, in the squad's copy.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso
            };
            scene.Actors[PanelRole] = new SceneActorDefinition(PanelRole, SceneActorKind.Object, PanelClass, PanelAt,
                InitialObjectState: OffState, NameOverrideId: PanelName,
                UseAction: new SceneObjectAction(MissionId, DisableThePads, PanelSequence, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{PanelRole}", PanelRole) } };
            scene.Sequences[PanelSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("generator-panel-on", PanelRole, OnState),
                    new SetInteractionIntent("generator-panel-done", PanelRole, false)
                },
                Signals = { new SceneMissionSignal(MissionId, PanelUsed, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
