using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Services.Preloader.Missions.Plateau;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;
    using C = ThunderheadViddiaChainNpcsV1;

    /// <summary>
    /// Rotten to the Core (native mission 1230), Ligo Thunderhead: the core shows that Brann of both outposts gave the Bane Rein's
    /// patrol routes; Zupa Yrun sends the player on foot with the Decrypted Core to Zupar Dyro at the Larai Syndicate Camp.
    ///
    /// Native: texts 9773-9777 (missionconversation): log "Bring word to Zupa Dyro at the Larai Outpost in Palisades about the
    /// Brann spies working for the Bane. ... Using any sort of teleportation will fail this mission.", offer "... Please, go to
    /// Larai Outpost and bring the Decrypted Core to Zupa Dyro. ... you must not use any teleporters to reach Larai Outpost as it
    /// may arouse suspicions from traitors. ...", turn-in "This information you are brining to me is from Zupa Yrun yes? ...
    /// Take something for your troubles.", 9777 "none"; objectives (missionobjective) 1 "Speak with Zupa Dyro" 9781/9782 ("Reach
    /// Zupa Dyro in Larai Outpost safely without teleporting."), 2 "Track Core" 9784/9785 (no body text), 3 "Ambush Tracker"
    /// 9786/9787 counter 9788 "Ambushes"; objective conversation (1230,1) package 1380 (Dyro) variant 1, 9783. Item class 25296
    /// Decrypted Core (template 50717). Names 9189 Yrun, 9191 Zupar Dyro.
    ///
    /// Sourced: TaRapedia Rotten to the Core: giver Zupa Yrun, reward from Zupar Dyro; requires Core of the Problem; 120,000 XP,
    /// 6,750 credits; Chitech Photonic Blade, Vitalius Incendiary Staff, Voltrox Photonic Shotgun; objectives "Speak with Zupa
    /// Dyro: 5:00 Timer"; walkthrough "You must walk from Brann Viddia Camp to Brann Larai Camp without using the waypoints. Be
    /// quick because you only have five minutes to do so, and you'll likely run into several Beam Mantas on the way." (0.5).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). The Decrypted Core at the accept (Yrun took it at 1228's turn-in); Dyro's talk (1) takes it.
    ///  - 1 fails 300 s after the accept (TaRapedia's 5:00 timer; FailOnDeadline as Ashen's King of the Hill); the client shows
    ///    the time left. The teleport rule is not built: no mechanic sees a teleport (deviation D29).
    ///  - The ambush (TaRapedia's Beam Mantas): 2 and 3 hidden and not required (TaRapedia shows only 1). 2 "Track Core": the
    ///    player entering the ambush area on the walk west (r15 round AmbushArea) completes it and brings three personal Beam
    ///    Mantas (upstream 540040, Beam Manta - Thunderhead, level 40; hostile, attacking: as Crucible's Gene Machine ticks); 3
    ///    "Ambush Tracker" counts the three dead.
    ///  - Weapons by the client's classes in the band of level 42 (UNC): 12105 Weapon_Avatar_Blade_Laser_UNC_41_to_45 (Photonic
    ///    Blade), 49496 Weapon_Avatar_Staff_Fire_UNC_40_to_44, 11983 Weapon_Avatar_Shotgun_v1_Laser_UNC_42_to_46; one to choose.
    ///  - A marker at Dyro on the Larai tower's deck (r8).
    /// </summary>
    public static class ThunderheadRottenToTheCoreV1
    {
        public const uint MissionId = 1230;
        public const uint Level = 42;
        public const uint Yrun = V.Yrun, Dyro = C.Dyro;
        public const uint Speak = 1, TrackCore = 2, AmbushTracker = 3;
        public const uint Variant = 1;
        public const uint DeadlineSeconds = 300;        // TaRapedia's 5:00 timer

        public const uint CoreTemplate = ThunderheadCoreOfTheProblemV1.DecryptedTemplate, CoreClass = ThunderheadCoreOfTheProblemV1.DecryptedClass;
        public const string CoreKey = "decrypted-core-for-dyro";

        /// <summary>The ambush: the area on the walk west and the three Beam Mantas ahead of it (probe 2026-11-15).</summary>
        public const uint AmbushArea = 1;
        public static readonly (double X, double Y, double Z) AmbushAt = (-268, 337.13, -356);
        public const double AmbushRadius = 15;
        public const uint Manta = 540040;               // Beam Manta - Thunderhead, upstream, name 8023 "Beam Manta Pilot"
        public static readonly ScenePosition[] MantasAt = { new(-290f, 337.75f, -330f), new(-286f, 337.6f, -336f), new(-294f, 337.8f, -334f) };
        public const uint Ambush = 1, AmbushCounted = 2;            // scenarios: the ambush comes; a manta dead
        public static string MantaRole(int index) => $"ambush-manta-{index + 1}";
        public static uint MantaDown(int index) => 10 + (uint)index;

        public const double MarkerRadius = 8;

        public const uint Experience = 120000;
        public const uint Credits = 6750;
        public const uint PhotonicBlade = 12105;        // Weapon_Avatar_Blade_Laser_UNC_41_to_45
        public const uint IncendiaryStaff = 49496;      // Weapon_Avatar_Staff_Fire_UNC_40_to_44
        public const uint PhotonicShotgun = 11983;      // Weapon_Avatar_Shotgun_v1_Laser_UNC_42_to_46

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Rotten to the Core", 9773, Yrun, Dyro, Level);
            mission.Reward(Experience, Credits, new[] { PhotonicBlade, IncendiaryStaff, PhotonicShotgun });
            mission.Prerequisite(ThunderheadCoreOfTheProblemV1.MissionId);
            mission.Scenario(Ambush, "The core tracked: the Beam Mantas' ambush", 0);
            mission.Scenario(AmbushCounted, "A Beam Manta of the ambush dead", (uint)MantasAt.Length);

            mission.Objective(Speak, 9781, 9782, 0, MissionObjectiveState.Incomplete);
            mission.Objective(TrackCore, 9784, 9785, 1, MissionObjectiveState.Incomplete, required: false);                         // hidden
            mission.Objective(AmbushTracker, 9786, 9787, 2, MissionObjectiveState.Inactive, counterTextId: 9788, required: false);  // hidden

            mission.Transition(Speak);
            mission.Conversation(Speak, C.DyroPackage, Variant);
            mission.Action(Speak, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("dyro-takes-the-core", MissionId, CoreKey, 1, MissionItemScope.AssignmentIssued));
            mission.Action(Speak, 2, MissionActionKind.GrantReward, reward: 1);
            mission.FailOnDeadline(Speak, DeadlineSeconds, transition: 2);
            mission.Indicator(Speak, 1, C.DyroAt.X, C.DyroAt.Y, C.DyroAt.Z, MarkerRadius);

            mission.Area(AmbushArea, ThunderheadMissionDataV1.MapContextId, AmbushAt.X, AmbushAt.Y, AmbushAt.Z, AmbushRadius);
            mission.Transition(TrackCore);
            mission.EnterArea(TrackCore, AmbushArea);
            mission.Action(TrackCore, 1, MissionActionKind.RevealObjective, targetObjective: AmbushTracker);
            mission.Action(TrackCore, 2, MissionActionKind.ActivateObjective, targetObjective: AmbushTracker, state: MissionObjectiveState.Incomplete);
            mission.Action(TrackCore, 3, MissionActionKind.StartScenario, scenario: Ambush);

            mission.Transition(AmbushTracker);
            for (var manta = 1U; manta <= MantasAt.Length; manta++)
                mission.Progress(AmbushTracker, MissionProgressEventKind.ScenarioEvent, manta, (uint)MantasAt.Length, counter: AmbushCounted, trigger: manta);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1230",
                "Native1 'Speak with Zupa Dyro' 9781/9782, 2 'Track Core' 9784/9785, 3 'Ambush Tracker' 9786/9787 counter 9788 " +
                "'Ambushes'; objectiveconversation 1230,1 pkg1380 9783. Texts 9773-9776, 9777 'none' (no teleport). Item class25296 " +
                "Decrypted Core (template50717). Names 9189 Yrun, 9191 Dyro.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Rotten_to_the_Core",
                "Giver Zupa Yrun, reward from Zupar Dyro; requires Core of the Problem; 120000XP, 6750 credits; Chitech Photonic " +
                "Blade, Vitalius Incendiary Staff, Voltrox Photonic Shotgun; 'Speak with Zupa Dyro: 5:00 Timer'; walk, no waypoints, " +
                "several Beam Mantas on the way.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadRottenToTheCoreV1",
                "Level42 estimated. The Decrypted Core at the accept, Dyro's talk takes it; 1 fails at 300 s; the teleport rule not " +
                "built (no mechanic). Hidden 2: the area at (-268, -356) r15 on the walk west brings three personal Beam Mantas " +
                "540040 (hostile); hidden 3 counts them. Weapons 12105, 49496, 11983 (UNC, band 42), one to choose. A marker at Dyro.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The Decrypted Core at the accept; the Beam Mantas' ambush, each manta's death counted.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { TrackCore, AmbushTracker },
                DefeatSequences = new(),
                Items = new()
                {
                    new MissionItemBinding(CoreKey, CoreTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("yrun-gives-the-core", MissionId, CoreKey, CoreTemplate, 1) }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            var comes = new SceneSequenceDefinition();
            for (var index = 0; index < MantasAt.Length; index++)
            {
                var role = MantaRole(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, Manta, MantasAt[index],
                    GameplayPolicy: PlateauSilentButDeadlyV1.Hostile());
                comes.World.Add(new EnsureActorIntent($"{role}-comes", role));
                comes.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
                scene.DefeatSequences[role] = MantaDown(index);
                scene.Sequences[MantaDown(index)] = new SceneSequenceDefinition { Signals = { new SceneMissionSignal(MissionId, AmbushCounted, (uint)index + 1) } };
            }
            scene.Sequences[Ambush] = comes;
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
