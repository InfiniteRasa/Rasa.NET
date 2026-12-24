using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;

    /// <summary>
    /// Enemy Of The State (native mission 1334), Abyss: Administrator Pearce sends the player to blackmail Corporal Cottman at
    /// Charon's Crossing, who leaks Penumbra's work to a General on Foreas; an optional report to General Perry.
    ///
    /// Native: texts 10922-10926 (missionconversation): title "Enemy Of The State", log 10923 ("Corporal Cottman at Charon's
    /// Crossing is spreading information about classified Penumbra activities ... Tell him the pictures are going to be posted
    /// on the AFS intranet if he doesn't retract his statements."), offer 10924 ("The key-logging software you planted
    /// intercepted a very suspicious email thread ..."), turn-in 10925 ("Cottman just emailed the General, saying that he made a
    /// mistake ..."), reminder 10926 "none". Objectives (missionobjective, no counters) 1 "Blackmail Corporal Cottman"
    /// 12619/12620, 2 "Return to Pearce" 13519/13520, 3 "[Optional] Report to General Perry" 14161/14162. Objective
    /// conversations (1334,1) package 1371 Cottman 12621 ("What? But... you can't release those pictures! ..."); (1334,2) package
    /// 1349 Pearce 13521 "Well, look who's back."; (1334,3) package 1364 Perry 14163 ("That's a new low, even for Penumbra. ...
    /// I'll contact General Bailey myself ..."), all variant 1.
    ///
    /// Sourced: TaRapedia Enemy Of The State (0.5): giver Penumbra Administrator Pearce, reward giver at Penumbra Headquarters;
    /// requirement Section Two; follow-ups Questioning Authority and Section Three; 110,000 XP, 6,600 credits; one of Wellcare
    /// Stealth Armor Helmet, ChiTech Mech Armor Helmet, Wellcare Graviton Armor Legs, Teleract Bio Armor Legs. Walkthrough: take
    /// the side mission Questioning Authority, or inform General Perry, or neither. TR MMO DB series: level 45.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45 (TR MMO DB); requires Section Two (1432). Giver and receiver Pearce (810007).
    ///  - 1 Cottman's talk opens 2 and 3 and sets the server flag 1334001 (Cottman blackmailed), which offers Questioning
    ///    Authority (1335). 2 Pearce's talk grants the reward; 3 is optional (Perry, moved into Tantalus High Command by this
    ///    set) and is lost once the mission is turned in. The flag stays after an abandon (as Calendar Girl's).
    ///  - Markers: 1 on Cottman, 2 on Pearce, 3 on Perry (r8).
    ///  - The armour by TaRapedia's kinds in the band of level 45, version ours (as 1319's): Stealth V03 Helmet 39747, Mech V03
    ///    Helmet 33620, Graviton V03 Legs 24623, Bio V03 Legs 19822; one to choose.
    /// </summary>
    public static class AbyssEnemyOfTheStateV1
    {
        public const uint MissionId = 1334;
        public const uint Level = 45;
        public const uint Variant = 1;
        public const uint Blackmail = 1, ReturnToPearce = 2, ReportToPerry = 3;
        /// <summary>Server flag (mission id × 1000 + 1, as ThunderheadSupplyPassV1's): Cottman blackmailed; value 1.</summary>
        public const uint BlackmailedFlag = 1334001, Set = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint StealthHelmet = 39747;        // Armor_T3_Stealth_V03_UNC_Helmet_45_to_49
        public const uint MechHelmet = 33620;           // Armor_T3_Mech_V03_UNC_Helmet_45_to_49
        public const uint GravitonLegs = 24623;         // Armor_T3_Graviton_V03_UNC_Legs_45_to_49
        public const uint BioLegs = 19822;              // Armor_T3_Bio_V03_UNC_Legs_45_to_49

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Enemy Of The State", 10922, P.Pearce, P.Pearce, Level);
            mission.Reward(Experience, Credits, new[] { StealthHelmet, MechHelmet, GravitonLegs, BioLegs });
            mission.Prerequisite(AbyssSectionTwoV1.MissionId);

            mission.Objective(Blackmail, 12619, 12620, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReturnToPearce, 13519, 13520, 1, MissionObjectiveState.Inactive);
            mission.Objective(ReportToPerry, 14161, 14162, 2, MissionObjectiveState.Inactive, required: false);

            mission.Transition(Blackmail);
            mission.Conversation(Blackmail, T.CottmanPackage, Variant);
            mission.Action(Blackmail, 1, MissionActionKind.SetPlayerFlag, playerFlag: BlackmailedFlag, playerFlagValue: Set);
            mission.Action(Blackmail, 2, MissionActionKind.RevealObjective, targetObjective: ReturnToPearce);
            mission.Action(Blackmail, 3, MissionActionKind.ActivateObjective, targetObjective: ReturnToPearce, state: MissionObjectiveState.Incomplete);
            mission.Action(Blackmail, 4, MissionActionKind.RevealObjective, targetObjective: ReportToPerry);
            mission.Action(Blackmail, 5, MissionActionKind.ActivateObjective, targetObjective: ReportToPerry, state: MissionObjectiveState.Incomplete);
            mission.Indicator(Blackmail, 1, T.CottmanAt.X, T.CottmanAt.Y, T.CottmanAt.Z, MarkerRadius);

            mission.Transition(ReturnToPearce);
            mission.Conversation(ReturnToPearce, P.PearcePackage, Variant);
            mission.Action(ReturnToPearce, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReturnToPearce, 1, P.PearceAt.X, P.PearceAt.Y, P.PearceAt.Z, MarkerRadius);

            mission.Transition(ReportToPerry);
            mission.Conversation(ReportToPerry, T.PerryPackage, Variant);
            mission.Indicator(ReportToPerry, 1, T.PerryAt.X, T.PerryAt.Y, T.PerryAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1334",
                "Native1 'Blackmail Corporal Cottman' 12619/12620, 2 'Return to Pearce' 13519/13520, 3 '[Optional] Report to General " +
                "Perry' 14161/14162; objectiveconversation 1334,1 pkg1371 12621, 1334,2 pkg1349 13521, 1334,3 pkg1364 14163. Texts " +
                "10922-10926.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Enemy_Of_The_State",
                "Giver Pearce (Penumbra HQ); requirement Section Two; follow-ups Questioning Authority, Section Three; 110000XP, 6600 " +
                "credits; Wellcare Stealth Helmet, ChiTech Mech Helmet, Wellcare Graviton Legs, Teleract Bio Legs.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssEnemyOfTheStateV1",
                "Level45 (TR MMO DB); requires 1432. Cottman's talk opens 2 and optional 3, sets server flag1334001 (offers 1335). " +
                "Pearce's talk rewards; 3 Perry (High Command). Markers on all three. Armour 39747, 33620, 24623, 19822.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
