using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using B = ThunderheadBaseNpcsV1;
    using R = ThunderheadRimNpcsV1;
    using Ash = Ashen.AshenTurningOutTheLightsV1;

    /// <summary>
    /// Atta Standstill (native mission 1575), Ligo Thunderhead: the Fault Lever's noise drives the Atta into the Bane's Atta
    /// Collectors; Enforcer Bonree wants the generator that powers them destroyed and the head of the Bane who collects the Atta.
    ///
    /// Native: texts 14375-14379 (missionconversation): log "Enforcer Bonree from Larai Outpost on Thunderhead wants you do destroy
    /// the genertor powering the Atta Collectors on Thunderhead while they are active. She also wants you to bring her the head of
    /// the Bane in charge of the Conscription Transport Terminal.", offer "... The noise just drives them into the Collectors. ...
    /// Maybe next time they turn them on you could destroy the generator that powers them. Do not be stopping there! Kill whoever is
    /// collecting the Atta. Bring me his head! ...", turn-in "I will be keeping this head as a trophy. ...", reminder "Arggh! These
    /// headaches. Have you destroyed the generator and killed bad Bane guy for me?"; objectives (missionobjective) 1 "Destroy
    /// Generator" 15161/15162 ("Destroy the Generator powering the Atta Collectors while they are activated."), 2 "Kill Painrox"
    /// 15163/15164 ("Collect the head of Painrox"), no counters; no objective conversation. Item class 26515 "Head of Painrox"
    /// (template 111224). Marker names 286 "Atta Collector", 287 "Conscription Transport Terminal". Names 9784 Bonree, 9809 Painrox.
    ///
    /// Sourced: TaRapedia Atta Standstill (0.5): giver and reward giver Enforcer Bonree; requires Up and Atta 'em; 120,000 XP, 6,750
    /// credits; one of an Animatics Sonic Cannon, a Teleract Incendiary Injector Gun, a Vextronics Electric Rifle, a Vextronics
    /// Electric Chaingun; walkthrough: "getting round the back on high to the terminal makes it much easier to pick off the troops
    /// inside the fortification before you take down the forcefield". Ellatha Painrox (0.5): "Inside the Conscription Transport
    /// Terminal, use teleport at 550, 350"; TaRapedia Painrox (0.5): "inside the walls of the Conscription Transport Terminal".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); requires 1574. 1 and 2 open at the accept, any order.
    ///  - 1: the player's own Bane generator (20594 UsableInertDestBaneGeneratorSmallV01, named 245 "Power Generator", as
    ///    Turning Out the Lights': the outpost generator 3857 is 17 by 27 m and would cover the collector's pad) GeneratorAt beside
    ///    the Atta Collector (the World DB's local teleporter 550) and a Detonation Device (7334) DeviceAt beside it: the device's
    ///    use blows the generator and completes 1 (no explosive item: the client gives 1575 none). The collectors' "while they are activated"
    ///    (a timed state) is not built: the generator can be blown at any time (deviation).
    ///  - 2: the World DB's Painrox (520063, pool 520063, upstream's place on the open ground) drops the head (100 %, while 2 is
    ///    open; the killer's on the open map, CharacterOwned, kept at an abandon: a held head completes 2 at a retake); held, it
    ///    completes 2; Bonree takes it at the turn-in. The collector now takes the player to the Conscription Transport Terminal's
    ///    pad by Painrox (ThunderheadRimNpcsV1: the World DB's 550 had no link) and the pad back; the walls, troops and forcefield of
    ///    TaRapedia's terminal are not on the map (deviation).
    ///  - Markers: 286 on the generator, 287 on Painrox.
    ///  - The items: TaRapedia's four by kind, the lowest Uncommon template in the band of level 42 (client entityclass names), as
    ///    the other zones' Sonic Cannon and Electric Chaingun: Sonic Rocket Launcher 49172 (39-43), Fire Injection Gun 12143 (42-46),
    ///    Electric Rifle 11953 (41-45), Electric Machine Gun 15111 (38-42); one to choose.
    /// </summary>
    public static class ThunderheadAttaStandstillV1
    {
        public const uint MissionId = 1575;
        public const uint Level = 42;
        public const uint Bonree = B.Bonree;
        public const uint Destroy = 1, KillPainrox = 2;
        public const uint Blown = 1;                    // the scenario (and scene sequence) of the generator's blow

        public const uint HeadTemplate = 111224, HeadClass = 26515;        // MisThunderheadItemPainroxhead
        public const string HeadKey = "head-of-painrox";
        public const int HeadChance = 100;

        public const uint GeneratorClass = Ash.GeneratorClass;     // UsableInertDestBaneGeneratorSmallV01
        public const uint GeneratorName = Ash.GeneratorName;       // usablenameoverride POWER_GENERATOR "Power Generator"
        public const uint IntactState = Ash.IntactState, DestroyedState = Ash.DestroyedState, GeneratorHitPoints = Ash.GeneratorHitPoints;
        public const uint DeviceClass = Ash.DeviceClass;           // UsableItemAccHumBombV01 "Detonation Device"
        public const uint DeviceReadyState = Ash.DeviceReadyState, DevicePlantedState = Ash.DevicePlantedState;
        public const uint UseArgument = Ash.UseArgument;
        public const string GeneratorRole = "collector-generator", DeviceRole = "collector-detonator";
        /// <summary>The generator 10 m east of the collector's pad, the device 7.2 m from it and 6.4 m from the pad (probe 2026-11-15:
        /// the navmesh and the client floor within 0.3 m, nothing over them).</summary>
        public static readonly ScenePosition GeneratorAt = new(-553.5f, 383.96f, 340.2f);
        public static readonly ScenePosition DeviceAt = new(-559.3f, 384.13f, 344.4f);
        public const uint CollectorMarker = 286, TerminalMarker = 287;   // missionobjectiveindicatorlanguage
        public const double GeneratorMarkerRadius = 10, BossMarkerRadius = 30;

        public const uint Experience = 120000;
        public const uint Credits = 6750;
        public const uint SonicCannon = 49172;          // Weapon_Avatar_RocketLauncher_Sonic_UNC_39_to_43
        public const uint IncendiaryInjector = 12143;   // Weapon_Avatar_InjectionGun_Fire_UNC_42_to_46
        public const uint ElectricRifle = 11953;        // Weapon_Avatar_Rifle_Electric_UNC_41_to_45
        public const uint ElectricChaingun = 15111;     // Weapon_Avatar_MachineGun_Electric_UNC_38_to_42

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Atta Standstill", 14375, Bonree, Bonree, Level);
            mission.Reward(Experience, Credits, new[] { SonicCannon, IncendiaryInjector, ElectricRifle, ElectricChaingun });
            mission.Prerequisite(ThunderheadUpAndAttaEmV1.MissionId);
            mission.Scenario(Blown, "The Atta Collectors' generator blown", 1);

            mission.Objective(Destroy, 15161, 15162, 0, MissionObjectiveState.Incomplete);
            mission.Objective(KillPainrox, 15163, 15164, 1, MissionObjectiveState.Incomplete);

            mission.Transition(Destroy);
            mission.Progress(Destroy, MissionProgressEventKind.ScenarioEvent, 1, null, counter: Blown);
            mission.Action(Destroy, 1, MissionActionKind.GrantReward, reward: 1);
            mission.NamedIndicator(Destroy, CollectorMarker, GeneratorAt.X, GeneratorAt.Y, GeneratorAt.Z, GeneratorMarkerRadius);

            mission.Transition(KillPainrox);
            mission.Progress(KillPainrox, MissionProgressEventKind.ItemAcquired, HeadClass, 1);
            mission.NamedIndicator(KillPainrox, TerminalMarker, R.PainroxAt.X, R.PainroxAt.Y, R.PainroxAt.Z, BossMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1575",
                "Native1 'Destroy Generator' 15161/15162, 2 'Kill Painrox' 15163/15164 ('Collect the head of Painrox'), no counters; " +
                "no objectiveconversation. Texts 14375-14379. Item class26515 Head of Painrox (template111224). Indicator names 286 " +
                "Atta Collector, 287 Conscription Transport Terminal. Names 9784 Bonree, 9809 Painrox.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Atta_Standstill",
                "Giver/reward giver Enforcer Bonree; requires Up and Atta 'em; 120000XP, 6750 credits; an Animatics Sonic Cannon, " +
                "a Teleract Incendiary Injector Gun, a Vextronics Electric Rifle, a Vextronics Electric Chaingun. Ellatha Painrox: " +
                "inside the Conscription Transport Terminal, use teleport at 550, 350.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadAttaStandstillV1",
                "Level42 estimated; requires 1574; 1 and 2 any order. 1: the player's own generator 20594 (name 245) and detonation device 7334 (arg1) by " +
                "the Atta Collector (teleporter 550); the device blows it (the 'while activated' state not built). 2: upstream's " +
                "Painrox 520063 drops the head (100% while 2 is open, the killer's, kept at an abandon); collector 550 linked to " +
                "a new pad 800030 by Painrox and back. Markers 286, 287. Items 49172, 12143, 11953, 15111, one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The head's drop; the player's own generator and charge by the collector.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                ExistingFactObjectiveIds = new() { KillPainrox },
                Items = new()
                {
                    new MissionItemBinding(HeadKey, HeadTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: 1,
                        Drop: new MissionItemDropDefinition(new[] { R.Painrox }, KillPainrox, ThunderheadMissionDataV1.MapContextId, HeadChance, 1))
                }
            };
            scene.Actors[GeneratorRole] = new SceneActorDefinition(GeneratorRole, SceneActorKind.Object, GeneratorClass, GeneratorAt,
                InitiallyInteractable: false, InitialObjectState: IntactState, NameOverrideId: GeneratorName,
                Destruction: new SceneObjectDestruction(MissionId, Destroy, Blown, GeneratorHitPoints, DestroyedState));
            scene.Actors[DeviceRole] = new SceneActorDefinition(DeviceRole, SceneActorKind.Object, DeviceClass, DeviceAt,
                InitialObjectState: DeviceReadyState, UseAction: new SceneObjectAction(MissionId, Destroy, Blown, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                World = { new EnsureActorIntent("create-generator", GeneratorRole), new EnsureActorIntent("create-detonator", DeviceRole) }
            };
            scene.Sequences[Blown] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("detonator-planted", DeviceRole, DevicePlantedState),
                    new SetInteractionIntent("detonator-closed", DeviceRole, false),
                    new TransitionObjectStateIntent("generator-blown", GeneratorRole, DestroyedState)
                },
                Signals = { new SceneMissionSignal(MissionId, Blown, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
