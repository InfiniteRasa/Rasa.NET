using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;

    /// <summary>
    /// Pathogen (native mission 1510), Abyss: Agent Earhardt wants twelve Amoeboid Pseudopods for Section Four's study of the
    /// Amoeboids' pathogen.
    ///
    /// Native: texts 13474-13478 (missionconversation): title "Pathogen", log 13475 ("Kill Amoeboids and acquire twelve Amoeboid
    /// Psuedopods ... bring them to Agent Earhardt in Section Four."), offer 13476 ("... We'll need at least a dozen of them."),
    /// turn-in 13477. Objective (missionobjective, no counter) 1 "Acquire 12 Amoeboid Pseudopods" 13747/13748 ("... by hunting
    /// Bane Amoeboids near Dybukkar Garrison."). No objective conversation. Item class 26419 Amoeboid Pseudopod (template 111172).
    ///
    /// Sourced: TaRapedia Pathogen (0.5): giver and reward giver Penumbra Agent Earhardt; requirement Section Four; follow-up
    /// Crisis In Section Five; 120,000 XP, 6,750 credits; one of Eclipse Exothermic Polarity Gun, ChiTech Laser Chaingun,
    /// AccuMax Pulse Shotgun, Shinobi Incendiary Net Gun.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires 1530. A pseudopod a personal 75% drop (as Ashen's Weapon Salvage Recovery) off an Amoeboid Sleaze
    ///    (540033, the World DB's Abyss Amoeboid) on Abyss while 1 is open; twelve at most; taken at the turn-in; kept at an
    ///    abandon.
    ///  - The Amoeboids in Dybukkar Underground's two halls, three each (AbyssDybukkarNpcsV1); a marker on each hall (r25).
    ///    Upstream's Amoeboid pool at Charon (540156) drops them too.
    ///  - The items: the lowest Uncommon template of each kind in the band of level 45: Exothermic Polarity Gun 12135 (43-47),
    ///    Laser Chaingun 12023 (43-47), Pulse Shotgun 11987 (42-46), Incendiary Net Gun 12125 (41-45); one to choose.
    /// </summary>
    public static class AbyssPathogenV1
    {
        public const uint MissionId = 1510;
        public const uint Count = 12;
        public const int Chance = 75;
        public const uint PseudopodTemplate = 111172, PseudopodClass = 26419;
        public const string PseudopodKey = "amoeboid-pseudopod";

        public const uint Experience = 120000;
        public const uint Credits = 6750;
        public const uint ExothermicPolarityGun = 12135;    // Weapon_Avatar_PolarityGun_Fire_UNC_43_to_47
        public const uint LaserChaingun = 12023;            // Weapon_Avatar_MachineGun_Laser_UNC_43_to_47
        public const uint PulseShotgun = 11987;             // Weapon_Avatar_Shotgun_v1_EMP_UNC_42_to_46
        public const uint IncendiaryNetGun = 12125;         // Weapon_Avatar_NetGun_Fire_UNC_41_to_45

        public static readonly AbyssHuntV1.Hunt Hunt = new(MissionId, "Pathogen", 13474, 13747, 13748,
            PseudopodTemplate, PseudopodClass, PseudopodKey, Count, new[] { D.Amoeboid }, Chance,
            new[] { D.Halls[0].At, D.Halls[1].At }, Experience, Credits,
            new[] { ExothermicPolarityGun, LaserChaingun, PulseShotgun, IncendiaryNetGun },
            "Native1 'Acquire 12 Amoeboid Pseudopods' 13747/13748, no counter; no objectiveconversation. Texts 13474-13478 " +
            "(Earhardt's; Bane Amoeboids near Dybukkar Garrison). Item class26419 Amoeboid Pseudopod (template111172).",
            "https://tabularasa.fandom.com/wiki/Pathogen",
            "Giver/reward giver Penumbra Agent Earhardt; requirement Section Four; follow-up Crisis In Section Five; 120000XP, 6750 " +
            "credits; Eclipse Exothermic Polarity Gun, ChiTech Laser Chaingun, AccuMax Pulse Shotgun, Shinobi Incendiary Net Gun.",
            "Level45; requires 1530. A pseudopod a personal 75% drop off Amoeboid Sleaze 540033 on Abyss while 1 is open, 12 at most, " +
            "taken at the turn-in. Amoeboids in Dybukkar Underground's two halls (pools 810013, 810014, three each); markers r25 on " +
            "them. Items 12135, 12023, 11987, 12125 (lowest Uncommon, band 45), one to choose.");

        public static void Up(MigrationBuilder migration) => AbyssHuntV1.Up(migration, Hunt);

        public static void Down(MigrationBuilder migration) => AbyssHuntV1.Down(migration, MissionId);
    }
}
