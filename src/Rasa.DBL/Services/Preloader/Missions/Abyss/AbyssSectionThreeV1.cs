using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;

    /// <summary>
    /// Section Three (native mission 1515), Abyss: Pearce sends the player to The Director, who raises him to Level Three
    /// Clearance and sends him on to Agent Crawford in Section Three.
    ///
    /// Native: texts 13499-13503 (missionconversation): title "Section Three", log 13500 "Report to The Director in the
    /// Penumbra Operations Center for your next assignment.", offer 13501 (Pearce: "The Director wants to see you, operative.
    /// ..."), turn-in 13502 ("You're showing a lot of promise, from what The Director says. ..."), reminder 13503 (empty).
    /// Objectives (missionobjective, no counters) 1 "Speak to The Director." 13504/13505, 2 "Report to Agent Crawford"
    /// 17179/17180. Objective conversations (1515,1) package 1346 The Director 13506 ("According to Pearce, you're ready for
    /// Level Three Clearance. ... Agent Crawford is waiting for you in Section Three."); (1515,2) package 1350 Crawford 17181
    /// "Welcome to Section Three, agent.", both variant 1.
    ///
    /// Sourced: TaRapedia Section Three (0.5): giver Penumbra Administrator Pearce, reward giver Penumbra Agent Crawford
    /// (Penumbra Headquarters); requirement Enemy Of The State; 55,000 XP, 1,980 credits; one of Class VIII Res Trauma Kit, Class
    /// VIII Basic Med Pack x6, Class VIII Concussion Grenade x3, Class VIII Fragmentation Grenade x3. TR MMO DB series: level 45.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires Enemy Of The State (1334). 1 The Director's talk opens 2; 2 Crawford's talk (510055, moved into
    ///    Section Three by this set, by its pad pair 552/557) grants the reward. Markers on The Director and Crawford (r8).
    ///  - The items by their client names (as Formal Complaints' and On The Edge's): 23924 Res Trauma Kit (template 47600), 22546
    ///    Basic Med Pack (45063), 26269 Concussion Grenade (111019), 22964 Fragmentation Grenade (45447).
    /// </summary>
    public static class AbyssSectionThreeV1
    {
        public const uint MissionId = 1515;
        public const uint Level = 45;
        public const uint Variant = 1;
        public const uint SpeakToDirector = 1, ReportToCrawford = 2;
        public const double MarkerRadius = 8;

        public const uint Experience = 55000;
        public const uint Credits = 1980;
        public const uint ResTraumaKit = 47600, ResTraumaKits = 1;              // Class VIII Res Trauma Kit (class 23924)
        public const uint BasicMedPack = 45063, BasicMedPacks = 6;              // Class VIII Basic Med Pack (class 22546)
        public const uint ConcussionGrenade = 111019, ConcussionGrenades = 3;   // Class VIII Concussion Grenade (class 26269)
        public const uint FragGrenade = 45447, FragGrenades = 3;                // Class VIII Fragmentation Grenade (class 22964)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Section Three", 13499, P.Pearce, T.Crawford, Level);
            mission.Reward(Experience, Credits,
                new[] { (ResTraumaKit, ResTraumaKits), (BasicMedPack, BasicMedPacks), (ConcussionGrenade, ConcussionGrenades), (FragGrenade, FragGrenades) },
                new (uint, uint)[0]);
            mission.Prerequisite(AbyssEnemyOfTheStateV1.MissionId);

            mission.Objective(SpeakToDirector, 13504, 13505, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReportToCrawford, 17179, 17180, 1, MissionObjectiveState.Inactive);

            mission.Transition(SpeakToDirector);
            mission.Conversation(SpeakToDirector, P.DirectorPackage, Variant);
            mission.Action(SpeakToDirector, 1, MissionActionKind.RevealObjective, targetObjective: ReportToCrawford);
            mission.Action(SpeakToDirector, 2, MissionActionKind.ActivateObjective, targetObjective: ReportToCrawford,
                state: MissionObjectiveState.Incomplete);
            mission.Indicator(SpeakToDirector, 1, P.DirectorAt.X, P.DirectorAt.Y, P.DirectorAt.Z, MarkerRadius);

            mission.Transition(ReportToCrawford);
            mission.Conversation(ReportToCrawford, T.CrawfordPackage, Variant);
            mission.Action(ReportToCrawford, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReportToCrawford, 1, T.CrawfordAt.X, T.CrawfordAt.Y, T.CrawfordAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1515",
                "Native1 'Speak to The Director.' 13504/13505, 2 'Report to Agent Crawford' 17179/17180; objectiveconversation " +
                "1515,1 pkg1346 13506, 1515,2 pkg1350 17181. Texts 13499-13503.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Section_Three",
                "Giver Pearce, reward giver Crawford (Penumbra HQ); requirement Enemy Of The State; 55000XP, 1980 credits; Class " +
                "VIII Res Trauma Kit, Basic Med Pack x6, Concussion Grenade x3, Fragmentation Grenade x3.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssSectionThreeV1",
                "Level45 (TR MMO DB); requires 1334. The Director's talk opens 2; Crawford 510055 (moved into Section Three) " +
                "completes it. Markers on both. Items 47600x1, 45063x6, 111019x3, 45447x3, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
