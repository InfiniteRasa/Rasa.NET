using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadRivasaNpcsV1;

    /// <summary>
    /// Operation Sledgehammer (native mission 1424), Rivasa Atta Colony (squad instance 2112): Colonel Pfund's Black Cat squadron
    /// takes out the colony; find the Queen's Chamber and kill everyone inside it that is not AFS.
    ///
    /// Native: texts 12346-12350 (missionconversation; 12350 "none"): title "Operation Sledgehammer", log 12347 "Find the Queen's
    /// Chamber and kill everyone inside it that isn't AFS approved.", offer 12348 ("... Take some of my girls with you and find the
    /// Queen's chamber. The Bane have already killed her ... that's where their making their last stand ..."), turn-in 12349.
    /// Objectives (missionobjective) 1 "Find the Queen's Chamber" 12351/12352; 2 "Kill the Atta Imperial Guard" 12353/12354 counter
    /// 12355 "Atta Imperial Guard Killed"; 3 "Kill the Bane General" 12356/12357 counter 12390 "General Zothgar Killed". No
    /// objective conversation. Indicator name 123 "Queen Chamber"; map label 143 "Queen's Chamber" (-62.6, 64.6, 395.2).
    ///
    /// Sourced: TaRapedia Operation Sledgehammer (0.5): giver and reward giver Colonel Pfund (Rivasa Atta Colony); no
    /// requirement; 190,000 XP, 10,750 credits; one of Vextronics Endothermic Polarity Gun, ChiTech Cryogenic Net Gun,
    /// Vextronics Laser Cannon, Vextronics Electric Pistol.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (Zothgar's and the Guard's); giver and receiver Pfund (ThunderheadRivasaNpcsV1 800043); bound to the squad's copy.
    ///  - 1: an area (r25, the chamber's floor) at the label; 2 and 3 open with it. 2: the colony's own Imperial Guard (800047,
    ///    alone in pool 800048 before the throne) killed; 3: General Zothgar (800049, pool 800050 at the chamber's north end)
    ///    killed. Both pools named in the scene (PublicSpawn), so each comes back on its own 300 s in the copy. Hidden 4 counts 2
    ///    and 3 (any order); hidden 5 the reward (the turn-in at Pfund).
    ///  - Pfund's "girls" (the Black Cat escort) are not built (deviation): the player goes alone.
    ///  - Markers: 1 name 123 on the chamber; 2 the Guard, 3 Zothgar; Pfund's turn-in is the client's own (the receiver).
    ///  - The items: the lowest Uncommon template of each kind in the band of level 44 (the nearest band where 44 has none).
    /// </summary>
    public static class ThunderheadOperationSledgehammerV1
    {
        public const uint MissionId = 1424;
        public const uint Level = 44;
        public const uint Rivasa = N.Rivasa;
        public const uint FindTheChamber = 1, KillTheGuard = 2, KillTheGeneral = 3, Cleared = 4, Rewarded = 5;
        public const uint ChamberArea = 1;
        public const uint ChamberMarker = 123;          // missionobjectiveindicatorlanguage "Queen Chamber"
        public const double ChamberRadius = 25, ChamberHalfHeight = 12, BossMarkerRadius = 10;
        public const string GuardPoolRole = "rivasa-imperial-guard-pool", ZothgarPoolRole = "rivasa-zothgar-pool";

        /// <summary>Map label 143 "Queen's Chamber" (uimapmarker staticmarkers, 2112).</summary>
        public static readonly (double X, double Y, double Z) ChamberAt = (-62.6, 64.6, 395.2);

        public const uint Experience = 190000;
        public const uint Credits = 10750;
        public const uint EndothermicPolarityGun = 12137;  // Weapon_Avatar_PolarityGun_Ice_UNC_43_to_47
        public const uint CryogenicNetGun = 12129;      // Weapon_Avatar_NetGun_Ice_UNC_41_to_45
        public const uint LaserCannon = 12087;          // Weapon_Avatar_RocketLauncher_Laser_UNC_44_to_48
        public const uint ElectricPistol = 14534;       // Weapon_Avatar_Pistol_Electric_UNC_40_to_44

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Operation Sledgehammer", 12346, N.Pfund, N.Pfund, Level);
            mission.Reward(Experience, Credits, new[] { EndothermicPolarityGun, CryogenicNetGun, LaserCannon, ElectricPistol });

            mission.Objective(FindTheChamber, 12351, 12352, 0, MissionObjectiveState.Incomplete);
            mission.Objective(KillTheGuard, 12353, 12354, 1, MissionObjectiveState.Inactive, counterTextId: 12355);
            mission.Objective(KillTheGeneral, 12356, 12357, 2, MissionObjectiveState.Inactive, counterTextId: 12390);
            mission.Objective(Cleared, 12351, 12352, 3, MissionObjectiveState.Incomplete, required: false);    // hidden
            mission.Objective(Rewarded, 12351, 12352, 4, MissionObjectiveState.Incomplete);                    // hidden

            mission.Area(ChamberArea, Rivasa, ChamberAt.X, ChamberAt.Y, ChamberAt.Z, ChamberRadius, ChamberHalfHeight);
            mission.Transition(FindTheChamber);
            mission.EnterArea(FindTheChamber, ChamberArea);
            ThunderheadBugEmV1.Open(mission, FindTheChamber, 1, KillTheGuard);
            ThunderheadBugEmV1.Open(mission, FindTheChamber, 3, KillTheGeneral);

            mission.Transition(KillTheGuard);
            mission.Progress(KillTheGuard, MissionProgressEventKind.CreatureKilled, N.Guard, 1, counter: 0);
            mission.Transition(KillTheGeneral);
            mission.Progress(KillTheGeneral, MissionProgressEventKind.CreatureKilled, N.Zothgar, 1, counter: 0);

            // 5, hidden: 4 (2 and 3 counted) done: the reward (the turn-in at Pfund).
            mission.Transition(Rewarded);
            mission.ObjectiveState(Rewarded, Cleared, MissionObjectiveState.Completed);
            mission.Action(Rewarded, 1, MissionActionKind.GrantReward, reward: 1);

            mission.NamedIndicator(FindTheChamber, ChamberMarker, ChamberAt.X, ChamberAt.Y, ChamberAt.Z, ChamberRadius, Rivasa);
            mission.Indicator(KillTheGuard, 1, N.GuardAt.X, N.GuardAt.Y, N.GuardAt.Z, BossMarkerRadius, Rivasa);
            mission.Indicator(KillTheGeneral, 2, N.ZothgarAt.X, N.ZothgarAt.Y, N.ZothgarAt.Z, BossMarkerRadius, Rivasa);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1424",
                "Native1 'Find the Queen's Chamber' 12351/12352; 2 'Kill the Atta Imperial Guard' 12353/12354 c12355; 3 'Kill the " +
                "Bane General' 12356/12357 c12390 'General Zothgar Killed'; no objective conversation. Texts 12346-12350. Indicator " +
                "name 123; map label 143 (-62.6,64.6,395.2). Names 9567 Pfund, 9952, 9949.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Operation_Sledgehammer",
                "Giver/reward giver Colonel Pfund (Rivasa Atta Colony); no requirement; 190000XP, 10750 credits; Vextronics " +
                "Endothermic Polarity Gun, ChiTech Cryogenic Net Gun, Vextronics Laser Cannon, Vextronics Electric Pistol.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadOperationSledgehammerV1",
                "Level44; giver/receiver Pfund 800043; bound to the squad's copy of 2112. 1 area r25 at the label; 2 Guard 800047 " +
                "(pool 800048), 3 Zothgar 800049 (pool 800050), both named (own respawn); hidden 4 counts 2-3, hidden 5 the reward. " +
                "No Black Cat escort. Items 12137, 12129, 12087, 14534.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The Guard's and Zothgar's pools, on their own respawn time in the squad's copy.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Rivasa,
                MapContextId = Rivasa,
                HiddenObjectiveIds = new() { Cleared, Rewarded },
                ObjectiveAggregations = new()
                {
                    [Cleared] = new MissionObjectiveAggregation(new[] { KillTheGuard, KillTheGeneral }, 2)
                }
            };
            scene.Actors[GuardPoolRole] = new SceneActorDefinition(GuardPoolRole, SceneActorKind.PublicSpawn, N.GuardPool);
            scene.Actors[ZothgarPoolRole] = new SceneActorDefinition(ZothgarPoolRole, SceneActorKind.PublicSpawn, N.ZothgarPool);
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
