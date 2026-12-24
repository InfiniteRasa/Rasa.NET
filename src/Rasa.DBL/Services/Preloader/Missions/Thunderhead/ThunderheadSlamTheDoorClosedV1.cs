using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadRivasaNpcsV1;
    using Ash = Ashen.AshenTurningOutTheLightsV1;

    /// <summary>
    /// Slam the Door Closed (native mission 1425), Rivasa Atta Colony (squad instance 2112): the Bane drilled a tunnel into the
    /// back of the hive; destroy the two generators that power its doors, then kill the technicians who come to fix them.
    ///
    /// Native: texts 12359-12363 (missionconversation; 12363 "none"): title "Slam the Door Closed", log 12360 "Find the Bane
    /// generators and destroy them. When they're gone, kill the technicians who come to fix them.", offer 12361 ("... you'll find
    /// a couple of generators, they use them to power the doors. Destroy the generators and when you've done so a group of
    /// technicians will show up to fix them. Kill the techs ..."), turn-in 12362. Objectives (missionobjective) 1 "Destroy the
    /// Generators" 17222/17223 counter 17224 "Generators Destroyed"; 2 "Kill the Technicians" 17225/17226. No objective
    /// conversation. Indicator name 243 "Bane Generator". Map label 859 "Bane Incursion" (-180.3, 107.5, 121.8).
    ///
    /// Sourced: TaRapedia Slam the Door Closed (0.5): giver and reward giver Lt. Colonel Kundla; no requirement; 180,000 XP,
    /// 10,250 credits; one of Sonic Torqueshell Rifle, Incendiary RPG Launcher, Sonic Cannon, Eclipse Photonic Shotgun; the
    /// walkthrough: two sets of technicians come, only the second counts.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 43; giver and receiver Kundla (800045); bound to the squad's copy.
    ///  - 1: the member's own two Power Generators (20594, name 245) in the Bane Incursion's chunnel, each with a Detonation
    ///    Device (7334) beside it (as Atta Standstill, 1575): the device's use blows its generator. The generator cannot be
    ///    shot down: not interactable, so the server drops a hit (as Ashen's 1500, the same class; its Destruction only holds
    ///    the blown state). Counter n/2.
    ///  - 2 opens with 1 done and the scene sends three Thrax Technicians (531103, hostile scene creatures) to the generators
    ///    at once; all three killed (hidden 3 counts them: the client's 2 has no counter text; 3 opens with 2, so another squad
    ///    member's technicians cannot fill it before this member's 2 is open) complete 2 and give the reward (the turn-in at Kundla). The walkthrough's first set of
    ///    technicians is not built (deviation): one set, the one that counts.
    ///  - Markers: 1 name 243 between the two generators (r15, both inside); 2 the technicians' place.
    /// </summary>
    public static class ThunderheadSlamTheDoorClosedV1
    {
        public const uint MissionId = 1425;
        public const uint Level = 43;
        public const uint Rivasa = N.Rivasa;
        public const uint DestroyTheGenerators = 1, KillTheTechnicians = 2, Tally = 3;
        /// <summary>Scenarios: a generator blown (one step each), a technician down (one step each), the technicians sent.</summary>
        public const uint Blown = 1, TechnicianDown = 2, TechniciansCome = 3;
        public const uint GeneratorSequence = 10, TechnicianSequence = 20;

        public const uint GeneratorClass = Ash.GeneratorClass;     // UsableInertDestBaneGeneratorSmallV01
        public const uint GeneratorName = Ash.GeneratorName;       // usablenameoverride POWER_GENERATOR "Power Generator"
        public const uint IntactState = Ash.IntactState, DestroyedState = Ash.DestroyedState, GeneratorHitPoints = Ash.GeneratorHitPoints;
        public const uint DeviceClass = Ash.DeviceClass;           // UsableItemAccHumBombV01 "Detonation Device"
        public const uint DeviceReadyState = Ash.DeviceReadyState, DevicePlantedState = Ash.DevicePlantedState;
        public const uint UseArgument = Ash.UseArgument;
        public const uint Technician = 531103;          // Thrax Technician - Thunderhead (World DB), level 41
        public const uint GeneratorMarker = 243;        // missionobjectiveindicatorlanguage "Bane Generator"
        public const double GeneratorMarkerRadius = 15, TechnicianMarkerRadius = 10;

        public static readonly ScenePosition[] GeneratorsAt = { new(-191f, 105.61f, 113f), new(-192f, 105.61f, 135f) };
        /// <summary>One marker (a client name is one marker an objective) between the two generators, 11 m from each.</summary>
        public static readonly (double X, double Y, double Z) GeneratorsMarkerAt = (-191.5, 105.61, 124);
        public static readonly ScenePosition[] DevicesAt = { new(-188f, 105.61f, 110f), new(-188f, 105.61f, 139f) };
        public static readonly ScenePosition[] TechniciansAt = { new(-187f, 105.78f, 103f), new(-190f, 105.61f, 101f), new(-185f, 105.61f, 101f) };

        public const uint Experience = 180000;
        public const uint Credits = 10250;
        public const uint SonicTorqueshell = 12119;     // Weapon_Avatar_Torqueshell_Rifle_Sonic_UNC_43_to_47
        public const uint IncendiaryRpgLauncher = 47916;   // Weapon_Avatar_GrenadeLauncher_Fire_UNC_40_to_44
        public const uint SonicCannon = 49172;          // Weapon_Avatar_RocketLauncher_Sonic_UNC_39_to_43
        public const uint PhotonicShotgun = 11983;      // Weapon_Avatar_Shotgun_v1_Laser_UNC_42_to_46

        public static string GeneratorRole(int index) => $"rivasa-door-generator-{index + 1}";
        public static string DeviceRole(int index) => $"rivasa-door-detonator-{index + 1}";
        public static string TechnicianRole(int index) => $"rivasa-technician-{index + 1}";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Slam the Door Closed", 12359, N.Kundla, N.Kundla, Level);
            mission.Reward(Experience, Credits, new[] { SonicTorqueshell, IncendiaryRpgLauncher, SonicCannon, PhotonicShotgun });
            mission.Scenario(Blown, "A door generator blown", (uint)GeneratorsAt.Length);
            mission.Scenario(TechnicianDown, "A technician killed", (uint)TechniciansAt.Length);
            mission.Scenario(TechniciansCome, "The technicians come (1 done)", 0);

            mission.Objective(DestroyTheGenerators, 17222, 17223, 0, MissionObjectiveState.Incomplete, counterTextId: 17224);
            mission.Objective(KillTheTechnicians, 17225, 17226, 1, MissionObjectiveState.Inactive);
            mission.Objective(Tally, 17225, 17226, 2, MissionObjectiveState.Inactive, required: false);         // hidden, opened with 2

            mission.Transition(DestroyTheGenerators);
            for (var generator = 1U; generator <= GeneratorsAt.Length; generator++)
                mission.Progress(DestroyTheGenerators, MissionProgressEventKind.ScenarioEvent, generator, (uint)GeneratorsAt.Length,
                    counter: Blown, trigger: generator);
            ThunderheadBugEmV1.Open(mission, DestroyTheGenerators, 1, KillTheTechnicians);
            mission.Action(DestroyTheGenerators, 3, MissionActionKind.StartScenario, scenario: TechniciansCome);
            // The tally opens with 2, not at the accept: in a squad's copy another member's technicians count for every member
            // with an open objective (GroupCreditService), and 2's ObjectiveState trigger fires only on the tally's change; a
            // tally done while 2 still waits (a late accept, a member off the copy) would leave 2 open for good (audit 2026-11-27).
            ThunderheadBugEmV1.Open(mission, DestroyTheGenerators, 4, Tally);     // actions 4 (reveal; hidden: no client row) and 5 (activate)

            // 2: hidden 3 counts the three technicians (the client has no counter text for 2); 3 done: 2 and the reward.
            mission.Transition(Tally);
            for (var technician = 1U; technician <= TechniciansAt.Length; technician++)
                mission.Progress(Tally, MissionProgressEventKind.ScenarioEvent, technician, (uint)TechniciansAt.Length,
                    counter: TechnicianDown, trigger: technician);
            mission.Transition(KillTheTechnicians);
            mission.ObjectiveState(KillTheTechnicians, Tally, MissionObjectiveState.Completed);
            mission.Action(KillTheTechnicians, 1, MissionActionKind.GrantReward, reward: 1);

            mission.NamedIndicator(DestroyTheGenerators, GeneratorMarker, GeneratorsMarkerAt.X, GeneratorsMarkerAt.Y, GeneratorsMarkerAt.Z,
                GeneratorMarkerRadius, Rivasa);
            mission.Indicator(KillTheTechnicians, 1, TechniciansAt[0].X, TechniciansAt[0].Y, TechniciansAt[0].Z, TechnicianMarkerRadius, Rivasa);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1425",
                "Native1 'Destroy the Generators' 17222/17223 c17224; 2 'Kill the Technicians' 17225/17226; no objective " +
                "conversation. Texts 12359-12363. Indicator name 243; map label 859 (-180.3,107.5,121.8). Name 9569 Kundla.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Slam_the_Door_Closed",
                "Giver/reward giver Lt. Colonel Kundla; no requirement; 180000XP, 10250 credits; Sonic Torqueshell Rifle, Incendiary " +
                "RPG Launcher, Sonic Cannon, Eclipse Photonic Shotgun; two sets of technicians, the second counts.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadSlamTheDoorClosedV1",
                "Level43; giver/receiver Kundla 800045; bound to the squad's copy of 2112. 1 two generators 20594 (name245) with " +
                "devices 7334 (arg1) in the chunnel; 2 three hostile 531103 sent at 1 done; one set only. Items 12119, 47916, 49172, " +
                "11983.", 0.3);

            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Rivasa,
                MapContextId = Rivasa,
                HiddenObjectiveIds = new() { Tally },
                DefeatSequences = new()
            };
            var start = new SceneSequenceDefinition();
            for (var index = 0; index < GeneratorsAt.Length; index++)
            {
                var generator = GeneratorRole(index);
                var device = DeviceRole(index);
                var sequence = GeneratorSequence + (uint)index;
                scene.Actors[generator] = new SceneActorDefinition(generator, SceneActorKind.Object, GeneratorClass, GeneratorsAt[index],
                    InitiallyInteractable: false, InitialObjectState: IntactState, NameOverrideId: GeneratorName,
                    Destruction: new SceneObjectDestruction(MissionId, DestroyTheGenerators, sequence, GeneratorHitPoints, DestroyedState));
                scene.Actors[device] = new SceneActorDefinition(device, SceneActorKind.Object, DeviceClass, DevicesAt[index],
                    InitialObjectState: DeviceReadyState, UseAction: new SceneObjectAction(MissionId, DestroyTheGenerators, sequence, UseArgument));
                start.World.Add(new EnsureActorIntent($"create-{generator}", generator));
                start.World.Add(new EnsureActorIntent($"create-{device}", device));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{device}-planted", device, DevicePlantedState),
                        new SetInteractionIntent($"{device}-closed", device, false),
                        new TransitionObjectStateIntent($"{generator}-blown", generator, DestroyedState)
                    },
                    Signals = { new SceneMissionSignal(MissionId, Blown, (uint)index + 1) }
                };
            }
            var come = new SceneSequenceDefinition();
            for (var index = 0; index < TechniciansAt.Length; index++)
            {
                var role = TechnicianRole(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, Technician, TechniciansAt[index],
                    Orientation: 1.5708, GameplayPolicy: Plateau.PlateauSilentButDeadlyV1.Hostile());
                come.World.Add(new EnsureActorIntent($"{role}-comes", role));
                come.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
                scene.DefeatSequences[role] = TechnicianSequence + (uint)index;
                scene.Sequences[TechnicianSequence + (uint)index] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, TechnicianDown, (uint)index + 1) }
                };
            }
            scene.Sequences[0] = start;
            scene.Sequences[TechniciansCome] = come;
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
