using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadRivasaNpcsV1;
    using Door = ThunderheadSlamTheDoorClosedV1;

    /// <summary>
    /// Destination Nowhere (native mission 1427), Rivasa Atta Colony (squad instance 2112): the Bane set up teleporters in the
    /// colony's tunnels; destroy the power canister near each and the teleporters shut down.
    ///
    /// Native: texts 12377-12381 (missionconversation; 12381 "none"): title "Destination Nowhere", log 12378 "Destroy the power
    /// generators near each of the eight teleporters the Bane have managed to set up.", offer 12379 ("... They've got a small
    /// goop cannister near each of the teleporters, they use it for some kind of power device. Destroy those cannisters and the
    /// teleporters will shut down. Make sure you get all of them."), turn-in 12380. Objectives (missionobjective) 1 "Shut Down
    /// the Teleporters" 12382/12383 counter 12411 "Teleporters Disabled"; 2-7 "Teleporter Alpha" .. "Teleporter Foxtrot"
    /// 17227-17238. No objective conversation. Indicator name 243 "Bane Generator".
    ///
    /// Sourced: TaRapedia Destination Nowhere (0.5): giver and reward giver Major Sharman; no requirement; 190,000 XP, 10,750
    /// credits; one of Luminar Reflective Vest 4, Luminar Hazmat Boots 5, Phoenix Reflective Helmet 3, CryoGen Motor Assist
    /// Boots 8.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42; giver and receiver Sharman (800044); bound to the squad's copy.
    ///  - Six sites (the client has six objectives; the log's "eight" is not built), one a teleporter objective: the member's own
    ///    Power Generator (20594, name 245; the client has no goop-canister generator) with a Detonation Device (7334) beside it,
    ///    as Slam the Door Closed; the device's use blows it (no shoot-down: not interactable, as 1425's). No teleporter prop stands (deviation). Along the
    ///    colony's west tunnels (Alpha-Charlie), the Burial route (Delta) and the Bane Incursion (Echo, Foxtrot).
    ///  - 1 counts n/6 and gives the reward (the turn-in at Sharman); 2-7 each its own site.
    ///  - Markers: 2-7 name 243 on its generator; 1 an unnamed marker on each generator.
    ///  - The items: the lowest Uncommon template of each kind in the band of level 42, the nearest icon number where the band
    ///    has none (Reflective V03 vest, Hazmat V03 boots, Motor Assist V07 boots).
    /// </summary>
    public static class ThunderheadDestinationNowhereV1
    {
        public const uint MissionId = 1427;
        public const uint Level = 42;
        public const uint Rivasa = N.Rivasa;
        public const uint ShutDown = 1;
        /// <summary>Scenario: a site's generator blown (one step each).</summary>
        public const uint Blown = 1;
        public const uint GeneratorSequence = 10;
        public const uint GeneratorMarker = Door.GeneratorMarker;
        public const double GeneratorMarkerRadius = 8;

        /// <summary>The sites: objective, client texts, generator, device.</summary>
        public static readonly (uint Objective, uint Name, uint Body, string Letter, ScenePosition Generator, ScenePosition Device)[] Sites =
        {
            (2, 17227, 17228, "alpha", new(14f, 136.68f, -240f), new(17f, 136.68f, -240f)),
            (3, 17229, 17230, "bravo", new(-49f, 121.43f, -177f), new(-46f, 121.43f, -177f)),
            (4, 17231, 17232, "charlie", new(-105f, 120.43f, -215f), new(-102f, 120.56f, -215f)),
            (5, 17233, 17234, "delta", new(8f, 65.93f, -52f), new(10f, 66.18f, -52f)),
            (6, 17235, 17236, "echo", new(-204f, 69.06f, 179f), new(-201f, 69.06f, 179f)),
            (7, 17237, 17238, "foxtrot", new(-168f, 105.06f, 122f), new(-165f, 104.81f, 123f))
        };

        public const uint Experience = 190000;
        public const uint Credits = 10750;
        public const uint ReflectiveVest = 36937;       // Armor_T2_Reflective_V03_UNC_Vest_39_to_43
        public const uint HazmatBoots = 21100;          // Armor_T2_Hazmat_V03_UNC_Boots_39_to_43
        public const uint ReflectiveHelmet = 36638;     // Armor_T2_Reflective_V03_UNC_Helmet_39_to_43
        public const uint MotorAssistBoots = 30935;     // Armor_T1_MotorAssist_V07_UNC_Boots_38_to_42

        public static string GeneratorRole(int index) => $"rivasa-teleporter-{Sites[index].Letter}-generator";
        public static string DeviceRole(int index) => $"rivasa-teleporter-{Sites[index].Letter}-detonator";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Destination Nowhere", 12377, N.Sharman, N.Sharman, Level);
            mission.Reward(Experience, Credits, new[] { ReflectiveVest, HazmatBoots, ReflectiveHelmet, MotorAssistBoots });
            mission.Scenario(Blown, "A teleporter's generator blown", (uint)Sites.Length);

            mission.Objective(ShutDown, 12382, 12383, 0, MissionObjectiveState.Incomplete, counterTextId: 12411);
            for (var index = 0; index < Sites.Length; index++)
                mission.Objective(Sites[index].Objective, Sites[index].Name, Sites[index].Body, 1 + (uint)index, MissionObjectiveState.Incomplete);

            mission.Transition(ShutDown);
            for (var site = 1U; site <= Sites.Length; site++)
                mission.Progress(ShutDown, MissionProgressEventKind.ScenarioEvent, site, (uint)Sites.Length, counter: Blown, trigger: site);
            mission.Action(ShutDown, 1, MissionActionKind.GrantReward, reward: 1);

            for (var index = 0; index < Sites.Length; index++)
            {
                var (objective, _, _, _, at, _) = Sites[index];
                mission.Transition(objective);
                mission.Progress(objective, MissionProgressEventKind.ScenarioEvent, (uint)index + 1, null, counter: Blown);
                mission.NamedIndicator(objective, GeneratorMarker, at.X, at.Y, at.Z, GeneratorMarkerRadius, Rivasa);
                mission.Indicator(ShutDown, (uint)index + 1, at.X, at.Y, at.Z, GeneratorMarkerRadius, Rivasa);
            }

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1427",
                "Native1 'Shut Down the Teleporters' 12382/12383 c12411 'Teleporters Disabled'; 2-7 'Teleporter Alpha'..'Foxtrot' " +
                "17227-17238; no objective conversation. Texts 12377-12381 (the log says eight). Indicator name 243. Name 9568.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Destination_Nowhere",
                "Giver/reward giver Major Sharman; no requirement; 190000XP, 10750 credits; Luminar Reflective Vest 4, Luminar Hazmat " +
                "Boots 5, Phoenix Reflective Helmet 3, CryoGen Motor Assist Boots 8.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadDestinationNowhereV1",
                "Level42; giver/receiver Sharman 800044; bound to the squad's copy of 2112. Six sites, each a generator 20594 " +
                "(name245) with a device 7334 (arg1); no teleporter prop; 1 counts n/6 and gives the reward. Items 36937, 21100, " +
                "36638, 30935.", 0.3);

            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Rivasa,
                MapContextId = Rivasa
            };
            var start = new SceneSequenceDefinition();
            for (var index = 0; index < Sites.Length; index++)
            {
                var (objective, _, _, _, at, deviceAt) = Sites[index];
                var generator = GeneratorRole(index);
                var device = DeviceRole(index);
                var sequence = GeneratorSequence + (uint)index;
                scene.Actors[generator] = new SceneActorDefinition(generator, SceneActorKind.Object, Door.GeneratorClass, at,
                    InitiallyInteractable: false, InitialObjectState: Door.IntactState, NameOverrideId: Door.GeneratorName,
                    Destruction: new SceneObjectDestruction(MissionId, objective, sequence, Door.GeneratorHitPoints, Door.DestroyedState));
                scene.Actors[device] = new SceneActorDefinition(device, SceneActorKind.Object, Door.DeviceClass, deviceAt,
                    InitialObjectState: Door.DeviceReadyState, UseAction: new SceneObjectAction(MissionId, objective, sequence, Door.UseArgument));
                start.World.Add(new EnsureActorIntent($"create-{generator}", generator));
                start.World.Add(new EnsureActorIntent($"create-{device}", device));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{device}-planted", device, Door.DevicePlantedState),
                        new SetInteractionIntent($"{device}-closed", device, false),
                        new TransitionObjectStateIntent($"{generator}-blown", generator, Door.DestroyedState)
                    },
                    Signals = { new SceneMissionSignal(MissionId, Blown, (uint)index + 1) }
                };
            }
            scene.Sequences[0] = start;
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
