using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;

    /// <summary>
    /// Showing Off (native mission 1565), Ligo Thunderhead: Captain Howry at E-104, put out by the player's kills, orders him to
    /// kill Juroaz, the squad leader of the Thrax outside the substation.
    ///
    /// Native: texts 14322-14326 (missionconversation): log "Captain Howery from E104 on Ligo Thunderhead wants you to kill the
    /// Thrax soldier named Juroaz who roams nearby.", offer "Why do you think you're so special ... Go kill the squad leader of
    /// those hateful Bane outside E104. Our reports say his name is Juroaz. ...", turn-in "You lived? I mean... you're back so
    /// soon? ...", reminder "Don't chicken out on me you receptive. ..."; objective (missionobjective) 1 "Kill Juroaz"
    /// 14327/14328, counter 14329 "Juroaz Killed". No objective conversation. Names 9198 Howry, 9756 Juroaz.
    ///
    /// Sourced: TaRapedia Showing Off (a stub): giver and reward giver Captain Howry (E-104); requires Feeling Pressure; follow-up
    /// Get Out and Stay Out; 90,000 XP, 6,150 credits; one of Prodigy Hazmat Armor Helmet (icon 1), Phoenix Motor Assist Armor
    /// Helmet (6), Teleract Mech Armor Vest (4), Prodigy Reflective Armor Helmet (2). Ellatha boss NPC Juroaz: Thrax Soldier,
    /// "Patrols west of AFS Substation E-104". Patch notes of 13 November 2007: "Killing Juroaz should now properly credit entire
    /// group in 'Showing Off'".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (decision D3).
    ///  - The kill: Juroaz (ThunderheadSubstationNpcsV1 800001, CreatureKilled, counter 0, 1), alone in his pool west of E-104.
    ///  - A marker (r20) on his pool.
    ///  - The items: TaRapedia's names read as kind, slot and version (the icon number), the lowest template of that version in
    ///    the band of level 42 (client entityclass names), as Ashen's Supply Logistics: Hazmat V01 Helmet 12904 (39-43, Common:
    ///    the version has only Common), Motor Assist V06 Helmet 30474 (38-42, Uncommon), Mech V04 Vest 34503 (40-44, Uncommon),
    ///    Reflective V02 Helmet 35889 (39-43, Uncommon); one to choose.
    /// </summary>
    public static class ThunderheadShowingOffV1
    {
        public const uint MissionId = 1565;
        public const uint Level = 42;
        public const uint Howry = N.Howry;
        public const uint Kill = 1;
        public const uint Juroaz = N.Juroaz;
        public const double MarkerRadius = 20;

        public const uint Experience = 90000;
        public const uint Credits = 6150;
        public const uint HazmatHelmet = 12904;         // Armor_T2_Hazmat_V01_CMN_Helmet_39_to_43
        public const uint MotorAssistHelmet = 30474;    // Armor_T1_MotorAssist_V06_UNC_Helmet_38_to_42
        public const uint MechVest = 34503;             // Armor_T3_Mech_V04_UNC_Vest_40_to_44
        public const uint ReflectiveHelmet = 35889;     // Armor_T2_Reflective_V02_UNC_Helmet_39_to_43

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Showing Off", 14322, Howry, Howry, Level);
            mission.Reward(Experience, Credits, new[] { HazmatHelmet, MotorAssistHelmet, MechVest, ReflectiveHelmet });
            mission.Prerequisite(ThunderheadFeelingPressureV1.MissionId);

            mission.Objective(Kill, 14327, 14328, 0, MissionObjectiveState.Incomplete, counterTextId: 14329);
            mission.Transition(Kill);
            mission.Progress(Kill, MissionProgressEventKind.CreatureKilled, Juroaz, 1, counter: 0);
            mission.Action(Kill, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Kill, 1, N.JuroazAt.X, N.JuroazAt.Y, N.JuroazAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1565",
                "Native1 'Kill Juroaz' 14327/14328, counter 14329 'Juroaz Killed'; no objectiveconversation. Texts 14322-14326 " +
                "(the Thrax named Juroaz who roams near E104). Names 9198 Howry, 9756 Juroaz.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Showing_Off",
                "Giver/reward giver Captain Howry (E-104); requires Feeling Pressure; follow-up Get Out and Stay Out; 90000XP, 6150 " +
                "credits; Prodigy Hazmat Armor Helmet 1, Phoenix Motor Assist Armor Helmet 6, Teleract Mech Armor Vest 4, Prodigy " +
                "Reflective Armor Helmet 2. Ellatha: Juroaz, Thrax Soldier, patrols west of E-104.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadShowingOffV1",
                "Level42 estimated. Juroaz 800001 new (class 10504, level 44, 4900 hp) alone in pool 800002 at (630, 525), 300 s; " +
                "no beat. A marker r20 on him. Items 12904, 30474, 34503, 35889 (the version of the icon, band of level 42), one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
