using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;
    using S = AbyssSectionFiveNpcsV1;

    /// <summary>
    /// Prototype (native mission 1508), Abyss: Researcher Ackroyd wants the Thraxus Machina Super Soldier, the prototype of the
    /// next Machina, dead in the Section Five labs.
    ///
    /// Native: texts 13464-13468 (missionconversation): title "Prototype", log 13465 ("Kill the Thraxus Machina Super Soldier ...
    /// then return to Researcher Ackroyd neat the Section Five teleporter."), offer 13466 ("... wreaking havoc in the labs! ...
    /// We actually used the body of a Thrax Overseer to create it ..."), turn-in 13467, reminder 13468. Objective
    /// (missionobjective, no counter) 1 "Kill the prototype Machina." 13957/13958 ("... Super Soldier in Penumbra Section
    /// Five."). No objective conversation. Name 9734 "Thraxus Machina Super Soldier".
    ///
    /// Sourced: TaRapedia Prototype (0.5): giver and reward giver Ackroyd; the Super Soldier in Penumbra Section Five; TaRapedia
    /// patch 2008-02-26: the Super Soldier "on Abyss" had its health reduced; the ToO list counts it among the nine Abyss bosses.
    /// The Penumbra page: 1338 → 1508.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 46; requires 1338. The kill of Section Five's Super Soldier (810018, AbyssSectionFiveNpcsV1) completes 1 (a
    ///    one-off event: the client has no counter), and Ackroyd's turn-in gives the reward (the log: "then return to Ackroyd").
    ///    Dybukkar Garrison's 520001 stays and does not count (triage D1).
    ///  - A marker on the Super Soldier (r15).
    ///  - 140,000 XP, 6,900 credits (no source; the boss a little over the hunts). The items: the lowest Uncommon template of
    ///    four weapon kinds in the band of level 45: Pulse Pistol 11933, Cryogenic Staff 12041, Laser Rocket Launcher 12087,
    ///    Virulent Leech Gun 12063; one to choose.
    /// </summary>
    public static class AbyssPrototypeV1
    {
        public const uint MissionId = 1508;
        public const uint Level = AbyssProductRecallV1.Level;
        public const uint Kill = 1;
        public const double MarkerRadius = 15;

        public const uint Experience = 140000;
        public const uint Credits = 6900;
        public const uint PulsePistol = 11933;          // Weapon_Avatar_Pistol_EMP_UNC_45_to_49
        public const uint CryogenicStaff = 12041;       // Weapon_Avatar_Staff_Ice_UNC_45_to_49
        public const uint LaserRocketLauncher = 12087;  // Weapon_Avatar_RocketLauncher_Laser_UNC_44_to_48
        public const uint VirulentLeechGun = 12063;     // Weapon_Avatar_LeechGun_Virulent_UNC_44_to_48

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Prototype", 13464, D.Ackroyd, D.Ackroyd, Level);
            mission.Reward(Experience, Credits, new[] { PulsePistol, CryogenicStaff, LaserRocketLauncher, VirulentLeechGun });
            mission.Prerequisite(AbyssProductRecallV1.MissionId);

            mission.Objective(Kill, 13957, 13958, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Kill);
            mission.Progress(Kill, MissionProgressEventKind.CreatureKilled, S.SuperSoldier, null);
            mission.Action(Kill, 1, MissionActionKind.GrantReward, reward: 1);
            var at = S.SuperSoldierAt;
            mission.Indicator(Kill, 1, at.X, at.Y, at.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1508",
                "Native1 'Kill the prototype Machina.' 13957/13958, no counter; no objectiveconversation. Texts 13464-13468 (Ackroyd's; " +
                "the Super Soldier in the Section Five labs). Name 9734 Thraxus Machina Super Soldier.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Prototype",
                "Giver/reward giver Penumbra Researcher Ackroyd; the Super Soldier in Penumbra Section Five; patch 2008-02-26: the " +
                "Super Soldier on Abyss had its health reduced; Penumbra chain 1338 -> 1508.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssPrototypeV1",
                "Level46; requires 1338. Section Five's Super Soldier 810018 (520001's row, pool 810018, the large north room); its " +
                "kill completes 1 (one-off, no counter); a marker r15. 140000XP, 6900 credits. Weapons 11933, 12041, 12087, 12063 " +
                "(lowest Uncommon, band 45), one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
