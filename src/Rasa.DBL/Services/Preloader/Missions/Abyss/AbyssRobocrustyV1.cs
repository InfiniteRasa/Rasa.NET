using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;
using Rasa.Services.Preloader.Missions.Marshes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using I = AbyssIcarusNpcsV1;
    using P = AbyssPenumbraNpcsV1;

    /// <summary>
    /// Robocrusty (native mission 1420), Abyss: Private Heard at Icarus Post sends the malfunctioning Thraxus Machina "Robo" with
    /// the player to The Director of Penumbra HQ at Tantalus Base.
    ///
    /// Native: texts 12268-12272 (missionconversation): title "Robocrusty", log "Escort the malfunctioning Thraxus Machina to "The
    /// Director" of Penumbra HQ at Tantalus Base, in the large cavern to the northwest.", offer 12270 ("... Talk to me again when
    /// you're done with your business here at Icarus, and I'll send Robo with you."), turn-in 12271, reminder "none". Objectives
    /// (missionobjective) 1 "Escort Robo to Penumbra" 12307/12308, 2 "Tell Heard you're ready to go." 12334/12335, no counters.
    /// Objective conversations (1420,1) package 1346 The Director, 12337 "This unit is malfunctioning? How unfortunate."; (1420,2)
    /// package 1375 Private Heard, 12336 "Ready to go? Hey Robo, ... Follow him, will you?".
    ///
    /// Sourced: TaRapedia Robocrusty (0.5): giver Private Heard (Icarus Post), reward giver The Director (Penumbra Headquarters);
    /// requirement none; 110,000 XP, 8,800 credits; one of Animatics Electric Net Gun, Vitalius Laser Pistol, ChiTech Endothermic
    /// Polarity Gun, AccuMax Chaingun. Robo level 45, fragile, fights only when hit (research group 1); patch 2008-03-26: Robo
    /// despawns on fail or abandon.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (triage D7); no prerequisite. Giver Heard (510056), receiver The Director (510060, moved by set 2).
    ///  - 2 first (Incomplete, ordinal 0): Heard's talk reveals and opens 1 and sends Robo (sequence RoboSetsOut): the player's
    ///    own Robo (P.Robo) comes up beside Heard and follows him (MarshesEscortScene, one leg of one). 1 (Inactive, ordinal 1):
    ///    The Director's talk takes Robo away (sequence RoboArrived) and grants the reward. Robo's death fails 1. No deadline
    ///    (no source for one).
    ///  - The walk Icarus to Tantalus crosses a step at (-289, -353) that cuts upstream's navmesh (a little over its 0.9 m
    ///    climb; a mesh baked with climb 1.0 joins it) and the client floor as the tests read it (probe of 2026-12-05;
    ///    NOTES-upstream-bugs, triage N1). So The Director's talk completes 1 with Robo near or not: on upstream's mesh he stops
    ///    at the step, and the player goes on by the waypoint.
    ///  - Markers: 2 on Heard (r8), 1 on The Director (r8).
    ///  - The weapons by TaRapedia's kinds, the lowest template in the class whose band holds 44-45: 12131 Electric Net Gun
    ///    (41-45), 11923 Laser Pistol (45-49), 12137 Endothermic Polarity Gun (43-47), 12017 Chaingun (43-47); one to choose.
    /// </summary>
    public static class AbyssRobocrustyV1
    {
        public const uint MissionId = 1420;
        public const uint Level = 44;
        public const uint Variant = 1;
        public const uint Escort = 1, Ready = 2;
        /// <summary>Scenarios: Robo sets out (2's talk); Robo arrived (1's talk).</summary>
        public const uint RoboSetsOut = 1, RoboArrived = 2;
        public const double MarkerRadius = 8;

        public const uint Experience = 110000;
        public const uint Credits = 8800;
        public const uint ElectricNetGun = 12131;       // Weapon_Avatar_NetGun_Electric_UNC_41_to_45
        public const uint LaserPistol = 11923;          // Weapon_Avatar_Pistol_Laser_UNC_45_to_49
        public const uint EndothermicPolarityGun = 12137; // Weapon_Avatar_PolarityGun_Ice_UNC_43_to_47
        public const uint Chaingun = 12017;             // Weapon_Avatar_MachineGun_Physical_UNC_43_to_47

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Robocrusty", 12268, I.Heard, P.Director, Level);
            mission.Reward(Experience, Credits, new[] { ElectricNetGun, LaserPistol, EndothermicPolarityGun, Chaingun });

            mission.Objective(Ready, 12334, 12335, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Escort, 12307, 12308, 1, MissionObjectiveState.Inactive);
            mission.Scenario(RoboSetsOut, "Robo sets out", 0);
            mission.Scenario(RoboArrived, "Robo arrived", 0);

            mission.Transition(Ready);
            mission.Conversation(Ready, I.HeardPackage, Variant);
            mission.Action(Ready, 1, MissionActionKind.RevealObjective, targetObjective: Escort);
            mission.Action(Ready, 2, MissionActionKind.ActivateObjective, targetObjective: Escort, state: MissionObjectiveState.Incomplete);
            mission.Action(Ready, 3, MissionActionKind.StartScenario, scenario: RoboSetsOut);
            mission.Indicator(Ready, 1, I.HeardAt.X, I.HeardAt.Y, I.HeardAt.Z, MarkerRadius);

            mission.Transition(Escort);
            mission.Conversation(Escort, P.DirectorPackage, Variant);
            mission.Action(Escort, 1, MissionActionKind.StartScenario, scenario: RoboArrived);
            mission.Action(Escort, 2, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Escort, 1, P.DirectorAt.X, P.DirectorAt.Y, P.DirectorAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1420",
                "Native1 'Escort Robo to Penumbra' 12307/12308, 2 'Tell Heard you're ready to go.' 12334/12335; objectiveconversation " +
                "1420,1 pkg1346 12337 (The Director), 1420,2 pkg1375 12336 (Heard). Texts 12268-12272. Robo: name 9412 Thraxus Machina.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Robocrusty",
                "Giver Private Heard (Icarus Post), reward giver The Director (Penumbra HQ); requirement none; 110000XP, 8800 credits; " +
                "Animatics Electric Net Gun, Vitalius Laser Pistol, ChiTech Endothermic Polarity Gun, AccuMax Chaingun.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssRobocrustyV1",
                "Level44; no prerequisite. 2 first: Heard's talk opens 1 and sends the player's own Robo (810008, class 25884, L45, " +
                "4000HP) following him (marshes.escort, one leg). 1: The Director's talk (moved into Penumbra HQ) takes Robo away and " +
                "rewards; Robo's death fails 1. Markers on Heard and The Director. Weapons 12131, 11923, 12137, 12017, one to choose.", 0.3);

            mission.Enable(Scene(P.RoboAt));
        }

        /// <summary>The escort scene with Robo's start at <paramref name="roboAt"/> (set 2: P.RoboAt; fix A: AbyssFixAV1.RoboAt).</summary>
        public static MissionSceneDefinition Scene((double X, double Y, double Z) roboAt)
        {
            var scene = MarshesEscortsNpcsV1.Scene(MissionId, new MarshesEscortsNpcsV1.Leg(Escort, RoboSetsOut, RoboArrived, null, P.Robo,
                new[] { new ScenePosition((float)roboAt.X, (float)roboAt.Y, (float)roboAt.Z) }));
            scene.MapContextId = AbyssMissionDataV1.MapContextId;
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
