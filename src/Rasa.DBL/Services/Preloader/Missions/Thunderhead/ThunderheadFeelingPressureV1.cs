using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;

    /// <summary>
    /// Feeling Pressure (native mission 1564), Ligo Thunderhead: Sergeant Dempster at E-104 asks the player to thin out the Thrax
    /// round the substation, to calm Captain Howry down.
    ///
    /// Native: texts 14314-14318 (missionconversation): log "Sergeant Dempster from E104 on Ligo Thunderhead wants you to
    /// eliminate the Bane surrounding E104.", offer "Listen... The Captain here is really feeling the pressure of command. ...
    /// Why don't you eliminate some of the Bane that surround our little hidey hole here.", turn-in "Wow. You receptives can sure
    /// get the job done.", reminder "Killing those mangy Bane should calm down the Captain."; objective (missionobjective) 1
    /// "Eliminate Thrax Soldiers" 14319/14320, counter 14321 "Thrax Soldiers Killed". No objective conversation. Name 9199
    /// Dempster.
    ///
    /// Sourced: TaRapedia Feeling Pressure: giver and reward giver Sergeant Dempster (E-104); requires Babysitting; "Thrax
    /// Soldiers killed x/12"; 90,000 XP, 6,150 credits; one of Animatics Laser Chaingun, ChiTech Laser Pistol, Shinobi Electric
    /// Net Gun, Teleract Endothermic Polarity Gun. PlanetTR / PlayTR EU patch notes of 13 November 2007: "Killing Bane should now
    /// properly credit entire group in 'Feeling Pressure'".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (decision D3).
    ///  - The kill: twelve of the World DB's Thunderhead Thrax 531101 (CreatureKilled, counter 0, 12), in the three new pools
    ///    round E-104 (ThunderheadSubstationNpcsV1; upstream's Thrax camps elsewhere on the map count too). Juroaz is not one.
    ///  - A marker (r20) on each of the three pools.
    ///  - The items: the lowest Uncommon template of each kind in the band of level 42 (client entityclass names): Machine Gun
    ///    Laser 45762 (38-42, "Chaingun", as Ashen's Echoes in the Sand), Pistol Laser 14492 (40-44), Net Gun Electric 12131
    ///    (41-45), Polarity Gun Ice 48712 (38-42, "Endothermic"); one to choose.
    /// </summary>
    public static class ThunderheadFeelingPressureV1
    {
        public const uint MissionId = 1564;
        public const uint Level = 42;
        public const uint Dempster = N.Dempster;
        public const uint Eliminate = 1;
        public const uint Kills = 12;
        public const uint Thrax = N.Thrax;
        public const double MarkerRadius = 20;

        public const uint Experience = 90000;
        public const uint Credits = 6150;
        public const uint LaserChaingun = 45762;        // Weapon_Avatar_MachineGun_Laser_UNC_38_to_42
        public const uint LaserPistol = 14492;          // Weapon_Avatar_Pistol_Laser_UNC_40_to_44
        public const uint ElectricNetGun = 12131;       // Weapon_Avatar_NetGun_Electric_UNC_41_to_45
        public const uint EndothermicPolarityGun = 48712;   // Weapon_Avatar_PolarityGun_Ice_UNC_38_to_42

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Feeling Pressure", 14314, Dempster, Dempster, Level);
            mission.Reward(Experience, Credits, new[] { LaserChaingun, LaserPistol, ElectricNetGun, EndothermicPolarityGun });
            mission.Prerequisite(ThunderheadBabysittingV1.MissionId);

            mission.Objective(Eliminate, 14319, 14320, 0, MissionObjectiveState.Incomplete, counterTextId: 14321);
            mission.Transition(Eliminate);
            mission.Progress(Eliminate, MissionProgressEventKind.CreatureKilled, Thrax, Kills, counter: 0);
            mission.Action(Eliminate, 1, MissionActionKind.GrantReward, reward: 1);
            var number = 1U;
            foreach (var (_, at) in N.ThraxPools)
                mission.Indicator(Eliminate, number++, at.X, at.Y, at.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1564",
                "Native1 'Eliminate Thrax Soldiers' 14319/14320, counter 14321 'Thrax Soldiers Killed'; no objectiveconversation. " +
                "Texts 14314-14318 (the Bane surrounding E104). Name 9199 Dempster; 355 Thrax Soldier Mark VI (531101).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Feeling_Pressure",
                "Giver/reward giver Sergeant Dempster (E-104); requires Babysitting; Thrax Soldiers killed x/12; 90000XP, 6150 " +
                "credits; Animatics Laser Chaingun, ChiTech Laser Pistol, Shinobi Electric Net Gun, Teleract Endothermic Polarity " +
                "Gun. Patch notes 13 Nov 2007: kills credit the whole group.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadFeelingPressureV1",
                "Level42 estimated. 12 kills of 531101 (counter 0) in three new pools 800003-800005 round E-104 (3 each, r0, " +
                "120 s). Markers r20 on the pools. Items 45762, 14492, 12131, 48712 (lowest Uncommon, band of level 42), one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
