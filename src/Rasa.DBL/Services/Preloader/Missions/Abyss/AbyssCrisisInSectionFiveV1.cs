using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;
    using F = AbyssPenumbraThreeNpcsV1;
    using P = AbyssPenumbraNpcsV1;

    /// <summary>
    /// Crisis In Section Five (native mission 1342), Abyss: Agent Earhardt calls every operative to The Director; The Director
    /// raises the player's clearance and sends him through the Section Five teleporter to Researcher Ackroyd.
    ///
    /// Native: texts 10962-10966 (missionconversation): title "Crisis In Section Five", log 10963 ("Respond to an emergency
    /// situation by reporting to The Director in the Penumbra Command Center immediately!"), offer 10964, turn-in 10965
    /// ("Section Five contain the Special Projects labs. ... Some kind of viral agent escaped ..."). Objectives
    /// (missionobjective, no counters) 1 "Report to The Director!" 13830/13831, 4 "Report to Ackroyd" 13889/13890.
    /// Objective conversations: (1342,1) package 1346 The Director 13832 ("... I'm increasing your security clearance ... Use the
    /// Section Five teleporter. Ackroyd ... will be waiting for you on the other side!"), (1342,4) package 1355 Ackroyd 13891,
    /// variant 1 each. Name 9242 "Penumbra Researcher Ackroyd".
    ///
    /// Sourced: TaRapedia Crisis In Section Five (0.5): giver Penumbra Agent Earhardt, reward giver Penumbra Researcher Ackroyd;
    /// requirement Hyper Links, Giants Of The Abyss, Pathogen; follow-up Product Recall; 65,000 XP, 4,600 credits; the title
    /// "Abyss Special Agent"; one of Class IX Advanced Med Pack x2, Class IX Adrenaline Booster x2, Class IX Incendiary Grenade
    /// x4, Class IX EMP Grenade x4.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires 1509, 1510 and 1514 done.
    ///  - 1 completes in The Director's talk and opens 4; 4 completes in Ackroyd's talk, and he gives the reward. Markers on The
    ///    Director and Ackroyd (r8).
    ///  - Ackroyd (810012, new) beyond the Section Five pad B (556).
    ///  - The title is not given: the server has no mission title reward (deviation, NOTES-playtest).
    ///  - The stacks by their client names: 22551 Class IX Advanced Med Pack (template 45068), 28470 Class IX Adrenaline Booster
    ///    (118816), 26290 Class IX Incendiary Grenade (111040), 26280 Class IX EMP Grenade (111030).
    /// </summary>
    public static class AbyssCrisisInSectionFiveV1
    {
        public const uint MissionId = 1342;
        public const uint Level = 45;
        public const uint Variant = 1;
        public const uint ReportToDirector = 1, ReportToAckroyd = 4;
        public const double MarkerRadius = 8;

        public const uint Experience = 65000;
        public const uint Credits = 4600;
        public const uint AdvancedMedPack = 45068, AdvancedMedPacks = 2;        // Class IX Advanced Med Pack (class 22551)
        public const uint AdrenalineBooster = 118816, AdrenalineBoosters = 2;   // Class IX Adrenaline Booster (class 28470)
        public const uint IncendiaryGrenade = 111040, IncendiaryGrenades = 4;   // Class IX Incendiary Grenade (class 26290)
        public const uint EmpGrenade = 111030, EmpGrenades = 4;                 // Class IX EMP Grenade (class 26280)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Crisis In Section Five", 10962, F.Earhardt, D.Ackroyd, Level);
            mission.Reward(Experience, Credits,
                new[] { (AdvancedMedPack, AdvancedMedPacks), (AdrenalineBooster, AdrenalineBoosters), (IncendiaryGrenade, IncendiaryGrenades), (EmpGrenade, EmpGrenades) },
                new (uint, uint)[0]);
            mission.Prerequisite(AbyssGiantsOfTheAbyssV1.MissionId, 1);
            mission.Prerequisite(AbyssPathogenV1.MissionId, 2);
            mission.Prerequisite(AbyssHyperLinksV1.MissionId, 3);

            mission.Objective(ReportToDirector, 13830, 13831, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReportToAckroyd, 13889, 13890, 1, MissionObjectiveState.Inactive);

            mission.Transition(ReportToDirector);
            mission.Conversation(ReportToDirector, P.DirectorPackage, Variant);
            mission.Action(ReportToDirector, 1, MissionActionKind.RevealObjective, targetObjective: ReportToAckroyd);
            mission.Action(ReportToDirector, 2, MissionActionKind.ActivateObjective, targetObjective: ReportToAckroyd,
                state: MissionObjectiveState.Incomplete);
            mission.Indicator(ReportToDirector, 1, P.DirectorAt.X, P.DirectorAt.Y, P.DirectorAt.Z, MarkerRadius);

            mission.Transition(ReportToAckroyd);
            mission.Conversation(ReportToAckroyd, D.AckroydPackage, Variant);
            mission.Action(ReportToAckroyd, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReportToAckroyd, 1, D.AckroydAt.X, D.AckroydAt.Y, D.AckroydAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1342",
                "Native1 'Report to The Director!' 13830/13831, 4 'Report to Ackroyd' 13889/13890, no counters; objectiveconversation " +
                "1342,1 pkg1346 13832, 1342,4 pkg1355 13891. Texts 10962-10966. Name 9242 Penumbra Researcher Ackroyd.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Crisis_In_Section_Five",
                "Giver Penumbra Agent Earhardt, reward giver Penumbra Researcher Ackroyd; requirement Hyper Links, Giants Of The Abyss, " +
                "Pathogen; follow-up Product Recall; 65000XP, 4600 credits; title Abyss Special Agent; Class IX Advanced Med Pack x2, " +
                "Adrenaline Booster x2, Incendiary Grenade x4, EMP Grenade x4.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssCrisisInSectionFiveV1",
                "Level45; requires 1509, 1510, 1514. The Director's talk completes 1 and opens 4; Ackroyd 810012 (new, beyond Section " +
                "Five pad B 556) completes 4 and pays. Markers on both. Title not given (no server mechanic). Items 45068x2, " +
                "118816x2, 111040x4, 111030x4, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
