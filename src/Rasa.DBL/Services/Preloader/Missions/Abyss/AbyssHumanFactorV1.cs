using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using P = AbyssPenumbraNpcsV1;

    /// <summary>
    /// The Human Factor (native mission 1333), Abyss: Alexander has the player put Penumbra's keylogging software on four AFS
    /// computers: Tantalus Base High Command, C.I.D. Headquarters, the Charon Command Tent and the Icarus Outpost Command Tent.
    ///
    /// Native: texts 10917-10921 (missionconversation): title "The Human Factor", log 10918, offer 10919 ("... We need you to
    /// access several AFS data terminals in the area and install keylogging software that we can monitor. Just don't get
    /// caught. ..."), turn-in 10920 "We're already getting strong feeds from all four computers. ...". Objectives
    /// (missionobjective) 1 "Bug High Command." 12398/12399, 2 "Bug CID Headquarters." 12402/12403, 3 "Bug Charon Command Tent."
    /// 12405/12406, 4 "Bug Icarus Outpost." 12408/12409, no counters. Objective conversations (completion, variant 1): (1333,1)
    /// package 1688 12400, (1333,2) 1690 12404, (1333,3) 1689 12407, (1333,4) 1691 12410, each "//Uploading Keylogging
    /// Software... Upload Complete." (no World DB rows: the packages are the computers'). Item class 25880 "Penumbra Keylogging
    /// Software" (template 110883).
    ///
    /// Sourced: TaRapedia The Human Factor (0.5): giver and reward giver Penumbra Administrator Alexander; requirement The Belly
    /// Of The Beast; 110,000 XP, 6,500 credits; one of Vextronics Electric Injector Gun, Electric Polarity Gun, Electric Net Gun,
    /// Pulse RPG Launcher. A walkthrough (research group 1, 0.3): "4 computer workstations"; "If you accept Double Agent from
    /// General Perry you will fail this mission" (set 3).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (triage D7); requires 1319. The keylogging software (110883) comes at the accept, the player's own, gone at the
    ///    end either way.
    ///  - Four personal talking AFS workstations (class 21087 UsableNPCHumWorkstationV01, as Pools 1331's console; Marshes 1870's
    ///    talking-object pattern), one per objective, each with its client package; its talk completes its objective, any order;
    ///    all four done, the turn-in at Alexander. Places (client .map statics, triage D10): High Command at (-438, 544.11,
    ///    -253), between its monitor tables (y 544, z -247 / -259); C.I.D. HQ at (-430.2, 536.11, -299.7) by its monitor table
    ///    (-428.6, 536, -301.4); the Charon Command Tent (ArchHumTentCommunicationV01 (-15.4, -144.1)) at (-13.7, 534.31, -143.4),
    ///    2.6 m from upstream's own usable notebook (-12.5, 535.1, -141.1), which keeps its use; the Icarus Command Tent
    ///    (ArchHumTentCommunicationV01 (-32.9, -539.5)) at (-32.7, 536.22, -525.8), by its notebook static (-32.9, -528.8).
    ///  - Markers on the four (r8).
    ///  - The weapons by TaRapedia's kinds, the lowest template of the class whose band holds 44-45: 12149 Electric Injector Gun
    ///    (UNC 42-46), 12141 Electric Polarity Gun (43-47), 12131 Electric Net Gun (41-45), 1134 Pulse RPG Launcher (the client
    ///    name's class is CMN 45-49); one to choose.
    /// </summary>
    public static class AbyssHumanFactorV1
    {
        public const uint MissionId = 1333;
        public const uint Level = 44;
        public const uint Variant = 1;
        public const uint HighCommand = 1, CidHeadquarters = 2, CharonTent = 3, IcarusTent = 4;
        public const double MarkerRadius = 8;

        public const uint WorkstationClass = 21087;     // UsableNPCHumWorkstationV01
        public const uint SoftwareTemplate = 110883, SoftwareClass = 25880;   // Penumbra Keylogging Software
        public const string SoftwareKey = "penumbra-keylogging-software";

        public const uint Experience = 110000;
        public const uint Credits = 6500;
        public const uint ElectricInjectorGun = 12149;  // Weapon_Avatar_InjectionGun_Electric_UNC_42_to_46
        public const uint ElectricPolarityGun = 12141;  // Weapon_Avatar_PolarityGun_Electric_UNC_43_to_47
        public const uint ElectricNetGun = 12131;       // Weapon_Avatar_NetGun_Electric_UNC_41_to_45
        public const uint PulseRpgLauncher = 1134;      // Weapon_Avatar_GrenadeLauncher_EMP_CMN_45_to_49

        public sealed record Computer(uint Objective, uint Name, uint Body, uint Package, string Role, ScenePosition At);

        public static readonly Computer[] Computers =
        {
            new(HighCommand, 12398, 12399, 1688, "high-command-computer", new ScenePosition(-438f, 544.11f, -253f)),
            new(CidHeadquarters, 12402, 12403, 1690, "cid-headquarters-computer", new ScenePosition(-430.2f, 536.11f, -299.7f)),
            new(CharonTent, 12405, 12406, 1689, "charon-command-tent-computer", new ScenePosition(-13.7f, 534.31f, -143.4f)),
            new(IcarusTent, 12408, 12409, 1691, "icarus-command-tent-computer", new ScenePosition(-32.7f, 536.22f, -525.8f))
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The Human Factor", 10917, P.Alexander, P.Alexander, Level);
            mission.Reward(Experience, Credits, new[] { ElectricInjectorGun, ElectricPolarityGun, ElectricNetGun, PulseRpgLauncher });
            mission.Prerequisite(AbyssBellyOfTheBeastV1.MissionId);

            var dialogue = new List<MissionDialogueTopicDefinition>();
            for (var index = 0; index < Computers.Length; index++)
            {
                var computer = Computers[index];
                mission.Objective(computer.Objective, computer.Name, computer.Body, (uint)index, MissionObjectiveState.Incomplete);
                mission.Transition(computer.Objective);
                mission.Conversation(computer.Objective, computer.Package, Variant);
                // The reward each names is the one reward: the mission is done when all four are (MissionRuntime.IsComplete).
                mission.Action(computer.Objective, 1, MissionActionKind.GrantReward, reward: 1);
                mission.Indicator(computer.Objective, 1, computer.At.X, computer.At.Y, computer.At.Z, MarkerRadius);
                dialogue.Add(new(computer.Objective, computer.Package, Variant, transitionId: 1));
            }

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1333",
                "Native1-4 'Bug High Command / CID Headquarters / Charon Command Tent / Icarus Outpost' 12398/12399, 12402/12403, " +
                "12405/12406, 12408/12409; objectiveconversation 1333,1 pkg1688, 2 pkg1690, 3 pkg1689, 4 pkg1691 ('Upload " +
                "Complete'). Texts 10917-10921. Item 25880/110883 Penumbra Keylogging Software.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_Human_Factor",
                "Giver/reward giver Penumbra Administrator Alexander; requirement The Belly Of The Beast; 110000XP, 6500 credits; " +
                "Vextronics Electric Injector Gun, Electric Polarity Gun, Electric Net Gun, Pulse RPG Launcher.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssHumanFactorV1",
                "Level44; requires 1319. Software 110883 at the accept. Four personal talking AFS workstations 21087 with packages " +
                "1688-1691 at High Command, CID HQ, the Charon and Icarus command tents; each talk completes its objective. Markers " +
                "on the four. Weapons 12149, 12141, 12131, 1134, one to choose.", 0.3);

            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Dialogue = dialogue,
                Items = new()
                {
                    new MissionItemBinding(SoftwareKey, SoftwareTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("alexander-gives-the-software", MissionId, SoftwareKey, SoftwareTemplate, 1) }
            };
            var start = new SceneSequenceDefinition();
            foreach (var computer in Computers)
            {
                scene.Actors[computer.Role] = new SceneActorDefinition(computer.Role, SceneActorKind.Object, WorkstationClass, computer.At,
                    Orientation: 0, Conversation: new SceneObjectConversation(MissionId, computer.Objective, computer.Package, computer.Objective));
                start.World.Add(new EnsureActorIntent($"create-{computer.Role}", computer.Role));
            }
            scene.Sequences[0] = start;

            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
