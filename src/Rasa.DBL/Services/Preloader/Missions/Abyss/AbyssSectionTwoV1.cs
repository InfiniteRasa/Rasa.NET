using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using P = AbyssPenumbraNpcsV1;

    /// <summary>
    /// Section Two (native mission 1432), Abyss: Alexander sends the player to The Director, who raises him to Security Level Two
    /// and sends him on to Administrator Pearce in Section Two.
    ///
    /// Native: texts 12487-12491 (missionconversation): title "Section Two", log "Report to The Director in the Penumbra
    /// Operations Center for your next assignment.", offer 12489 (Alexander: "I told The Director how well you did. He wants to
    /// see you immediately! ..."), turn-in 12490 (Pearce: "You're showing a lot of promise ..."). Objectives (missionobjective) 1
    /// "Speak to The Director." 12502/12503, 2 "Report to Administrator Pearce." 17182/17183, no counters. Objective
    /// conversations (1432,1) package 1346 The Director, 12504 ("... increase your clearance to Security Level Two. ... report to
    /// Administrator Pearce in Secton Two."); (1432,2) package 1349 Pearce, 17184 "Welcome to Section Two, agent. ...".
    ///
    /// Sourced: TaRapedia Section Two (0.5): giver Penumbra Administrator Alexander, reward giver Penumbra Administrator Pearce;
    /// requirement The Human Factor; 55,000 XP, 1,980 credits; one of 3x Class VIII Standard Med Pack, 2x Class VIII Advanced Med
    /// Pack, 3x Class VIII Incendiary Grenade, 3x Class VIII EMP Grenade.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (triage D7); requires The Human Factor (1333). 1 The Director's talk opens 2; 2 Pearce's talk (810007, Section
    ///    Two by its pad pair 554/559) grants the reward. Markers on The Director and Pearce (r8).
    ///  - The items by their client names: 22547 Standard Med Pack (template 45064), 22548 Advanced Med Pack (45065), 26289
    ///    Incendiary Grenade (111039), 26279 EMP Grenade (111029).
    /// </summary>
    public static class AbyssSectionTwoV1
    {
        public const uint MissionId = 1432;
        public const uint Level = 44;
        public const uint Variant = 1;
        public const uint SpeakToDirector = 1, ReportToPearce = 2;
        public const double MarkerRadius = 8;

        public const uint Experience = 55000;
        public const uint Credits = 1980;
        public const uint StandardMedPack = 45064, StandardMedPacks = 3;        // Class VIII Standard Med Pack (class 22547)
        public const uint AdvancedMedPack = 45065, AdvancedMedPacks = 2;        // Class VIII Advanced Med Pack (class 22548)
        public const uint IncendiaryGrenade = 111039, IncendiaryGrenades = 3;   // Class VIII Incendiary Grenade (class 26289)
        public const uint EmpGrenade = 111029, EmpGrenades = 3;                 // Class VIII EMP Grenade (class 26279)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Section Two", 12487, P.Alexander, P.Pearce, Level);
            mission.Reward(Experience, Credits,
                new[] { (StandardMedPack, StandardMedPacks), (AdvancedMedPack, AdvancedMedPacks), (IncendiaryGrenade, IncendiaryGrenades), (EmpGrenade, EmpGrenades) },
                new (uint, uint)[0]);
            mission.Prerequisite(AbyssHumanFactorV1.MissionId);

            mission.Objective(SpeakToDirector, 12502, 12503, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReportToPearce, 17182, 17183, 1, MissionObjectiveState.Inactive);

            mission.Transition(SpeakToDirector);
            mission.Conversation(SpeakToDirector, P.DirectorPackage, Variant);
            mission.Action(SpeakToDirector, 1, MissionActionKind.RevealObjective, targetObjective: ReportToPearce);
            mission.Action(SpeakToDirector, 2, MissionActionKind.ActivateObjective, targetObjective: ReportToPearce,
                state: MissionObjectiveState.Incomplete);
            mission.Indicator(SpeakToDirector, 1, P.DirectorAt.X, P.DirectorAt.Y, P.DirectorAt.Z, MarkerRadius);

            mission.Transition(ReportToPearce);
            mission.Conversation(ReportToPearce, P.PearcePackage, Variant);
            mission.Action(ReportToPearce, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReportToPearce, 1, P.PearceAt.X, P.PearceAt.Y, P.PearceAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1432",
                "Native1 'Speak to The Director.' 12502/12503, 2 'Report to Administrator Pearce.' 17182/17183; objectiveconversation " +
                "1432,1 pkg1346 12504, 1432,2 pkg1349 17184. Texts 12487-12491. Name 9232 Penumbra Administrator Pearce.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Section_Two",
                "Giver Alexander, reward giver Pearce (Penumbra HQ); requirement The Human Factor; 55000XP, 1980 credits; 3x Class " +
                "VIII Standard Med Pack, 2x Advanced Med Pack, 3x Incendiary Grenade, 3x EMP Grenade.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssSectionTwoV1",
                "Level44; requires 1333. The Director's talk opens 2; Pearce 810007 (package 1349) in Section Two completes it. " +
                "Markers on both. Items 45064x3, 45065x2, 111039x3, 111029x3, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
