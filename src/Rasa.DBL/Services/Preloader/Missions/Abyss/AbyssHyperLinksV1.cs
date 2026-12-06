using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;

    /// <summary>
    /// Hyper Links (native mission 1514), Abyss: Agent Earhardt wants fifteen intact Linker brainstems to learn how the Linkers
    /// link with Thrax commanders.
    ///
    /// Native: texts 13494-13498 (missionconversation): title "Hyper Links", log 13495 ("Kill Linkers and retrieve 15 Intact
    /// Linker Brain Stems for Agent Earhardt in Penumbra's Section Four."), offer 13496 ("... Linkers have been spotted in the
    /// vicinity of Dybukkar Garrison. ..."), turn-in 13497. Objective (missionobjective, no counter) 1 "Get 15 Linker
    /// Brainstems." 13802/13803 ("Hunt Linkers near Dybukkar Garrision and bring 15 Intact Linker Brainstems to Agent
    /// Earhardt."). No objective conversation. Item class 26421 Intact Linker Brainstem (template 111173).
    ///
    /// Sourced: TaRapedia Hyper Links (0.5): giver and reward giver Penumbra Agent Earhardt; requirement Section Four; 130,000
    /// XP, 6,900 credits; one of ChiTech Direct Repair Tool, Vitalius EMP Torqueshell Rifle, Animatics Sonic Shotgun, Luminar
    /// Virulent Disperser.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires 1530. A brainstem a personal 75% drop off a Linker Grand Master (531007, the World DB's Abyss
    ///    Linker) on Abyss while 1 is open; fifteen at most; taken at the turn-in; kept at an abandon.
    ///  - The Linkers: a new pool of six in Dybukkar Cavern (AbyssDybukkarNpcsV1) and upstream's Thrax pool 531007 (two
    ///    Linkers, (239, 542, 118), on the Tampeii side); a marker on the new pool (r25). Upstream's pool 531004 (by the Forward Camp)
    ///    holds a Linker too. A marker only on the new pool: 531007's place (239, 542, 118) stands on no client floor
    ///    (AbyssGuardTests.EveryPlaceStandsOnAClientFloor).
    ///  - The items: the lowest Uncommon template of each kind in the band of level 45: Direct Repair Tool 18288 (45-49), EMP
    ///    Torqueshell Rifle 12117 (43-47), Sonic Shotgun 11977 (42-46), Virulent Disperser 12077 (42-46); one to choose.
    /// </summary>
    public static class AbyssHyperLinksV1
    {
        public const uint MissionId = 1514;
        public const uint Count = 15;
        public const int Chance = 75;
        public const uint BrainstemTemplate = 111173, BrainstemClass = 26421;
        public const string BrainstemKey = "intact-linker-brainstem";

        /// <summary>Upstream's Thrax pool 531007 with two Linkers, on the Tampeii side of the cavern (World DB).</summary>
        public static readonly (double X, double Y, double Z) UpstreamLinkersAt = (239, 542, 118);

        public const uint Experience = 130000;
        public const uint Credits = 6900;
        public const uint DirectRepairTool = 18288;     // Tool_Avatar_Field_Repair_Direct_UNC_45_to_49
        public const uint EmpTorqueshellRifle = 12117;  // Weapon_Avatar_Torqueshell_Rifle_EMP_UNC_43_to_47
        public const uint SonicShotgun = 11977;         // Weapon_Avatar_Shotgun_v1_Sonic_UNC_42_to_46
        public const uint VirulentDisperser = 12077;    // Weapon_Avatar_PropellantGun_Virulent_UNC_42_to_46

        public static readonly AbyssHuntV1.Hunt Hunt = new(MissionId, "Hyper Links", 13494, 13802, 13803,
            BrainstemTemplate, BrainstemClass, BrainstemKey, Count, new[] { D.Linker }, Chance,
            new[] { D.LinkerPools[0].At }, Experience, Credits,
            new[] { DirectRepairTool, EmpTorqueshellRifle, SonicShotgun, VirulentDisperser },
            "Native1 'Get 15 Linker Brainstems.' 13802/13803, no counter; no objectiveconversation. Texts 13494-13498 (Earhardt's; " +
            "Linkers near Dybukkar Garrison). Item class26421 Intact Linker Brainstem (template111173).",
            "https://tabularasa.fandom.com/wiki/Hyper_Links",
            "Giver/reward giver Penumbra Agent Earhardt; requirement Section Four; 130000XP, 6900 credits; ChiTech Direct Repair " +
            "Tool, Vitalius EMP Torqueshell Rifle, Animatics Sonic Shotgun, Luminar Virulent Disperser.",
            "Level45; requires 1530. A brainstem a personal 75% drop off Linker Grand Master 531007 on Abyss while 1 is open, 15 at " +
            "most, taken at the turn-in. New Linker pool 810015 (six) in Dybukkar Cavern and upstream's 531007 pool; " +
            "a marker r25 on the new pool. Items 18288, 12117, 11977, 12077 (lowest Uncommon, band 45), one to choose.");

        public static void Up(MigrationBuilder migration) => AbyssHuntV1.Up(migration, Hunt);

        public static void Down(MigrationBuilder migration) => AbyssHuntV1.Down(migration, MissionId);
    }
}
