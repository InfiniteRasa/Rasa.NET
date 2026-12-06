using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using T = AbyssPenumbraTwoNpcsV1;
    using F = AbyssPenumbraThreeNpcsV1;

    /// <summary>
    /// Section Four (native mission 1530), Abyss: Agent Crawford sends the player on to Agent Earhardt, head of Section Four.
    ///
    /// Native: texts 13677-13681 (missionconversation): title "Section Four". Objective (missionobjective, no counter) 1 "Report
    /// to Earhardt." 13682/13683. Objective conversation (1530,1) package 1344 Earhardt 13684 ("Welcome to Section Four."),
    /// variant 1. Name 9234 Earhardt.
    ///
    /// Sourced: TaRapedia Section Four (0.5): giver Penumbra Agent Crawford, reward giver Agent Earhardt; requirement Viral
    /// Marketing; 60,000 XP, 2,025 credits; one of Class IX Fragmentation Grenade x3, Class IX Cryogenic Grenade x3, Class IX EMP
    /// Bomb, Class IX Standard Med Pack x3.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires Viral Marketing (1337). Earhardt (810010, new) in Section Four, by its pad B (558).
    ///  - 1 completes in Earhardt's talk, and he gives the reward. A marker on Earhardt (r8).
    ///  - The stacks by their client names: 22965 Fragmentation Grenade (template 45448), 26300 Cryogenic Grenade (111050), 26544
    ///    EMP Bomb (111234), 22550 Standard Med Pack (45067).
    /// </summary>
    public static class AbyssSectionFourV1
    {
        public const uint MissionId = 1530;
        public const uint Level = 45;
        public const uint Variant = 1;
        public const uint ReportToEarhardt = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 60000;
        public const uint Credits = 2025;
        public const uint FragGrenade = 45448, FragGrenades = 3;                // Class IX Fragmentation Grenade (class 22965)
        public const uint CryogenicGrenade = 111050, CryogenicGrenades = 3;     // Class IX Cryogenic Grenade (class 26300)
        public const uint EmpBomb = 111234, EmpBombs = 1;                       // Class IX EMP Bomb (class 26544)
        public const uint StandardMedPack = 45067, StandardMedPacks = 3;        // Class IX Standard Med Pack (class 22550)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Section Four", 13677, T.Crawford, F.Earhardt, Level);
            mission.Reward(Experience, Credits,
                new[] { (FragGrenade, FragGrenades), (CryogenicGrenade, CryogenicGrenades), (EmpBomb, EmpBombs), (StandardMedPack, StandardMedPacks) },
                new (uint, uint)[0]);
            mission.Prerequisite(AbyssViralMarketingV1.MissionId);

            mission.Objective(ReportToEarhardt, 13682, 13683, 0, MissionObjectiveState.Incomplete);
            mission.Transition(ReportToEarhardt);
            mission.Conversation(ReportToEarhardt, F.EarhardtPackage, Variant);
            mission.Action(ReportToEarhardt, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReportToEarhardt, 1, F.EarhardtAt.X, F.EarhardtAt.Y, F.EarhardtAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1530",
                "Native1 'Report to Earhardt.' 13682/13683, no counter; objectiveconversation 1530,1 pkg1344 13684. Texts " +
                "13677-13681. Name 9234 Earhardt.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Section_Four",
                "Giver Crawford, reward giver Agent Earhardt; requirement Viral Marketing; 60000XP, 2025 credits; Class IX " +
                "Fragmentation Grenade x3, Cryogenic Grenade x3, EMP Bomb, Standard Med Pack x3.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssSectionFourV1",
                "Level45; requires 1337. Earhardt 810010 new in Section Four (pad B 558); his talk completes 1 and pays. Marker " +
                "on him. Items 45448x3, 111050x3, 111234x1, 45067x3, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
