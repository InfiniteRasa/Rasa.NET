using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;

    /// <summary>
    /// Giants Of The Abyss (native mission 1509), Abyss: Agent Earhardt in Section Four wants the CPUs of three Bane Juggernauts
    /// "near Dybukkar Garrison" for a pilotless Mech.
    ///
    /// Native: texts 13469-13473 (missionconversation): title "Giants Of The Abyss", log 13470 ("... Destroy three Bane
    /// Juggernauts and retreive their CPUs. Deliver them to Agent Earhardt in Section Four ..."), offer 13471 ("... A number of
    /// Juggernauts have been spotted near Dybukkar Garrision. I want you to take three of them down and bring me their CPUs."),
    /// turn-in 13472. Objective (missionobjective, no counter) 1 "Acquire 3 Juggernaut CPUs." 13706/13707 ("Kill 3 Bane
    /// Juggernauts and Acquire their CPUs."). No objective conversation. Item class 26418 Juggernaut CPU (template 111171).
    ///
    /// Sourced: TaRapedia Giants Of The Abyss (0.5): giver and reward giver Penumbra Agent Earhardt; requirement Section Four;
    /// 120,000 XP, 6,750 credits; one of Eclipse Cryogenic Net Gun, ChiTech Incendiary Leech Gun, AccuMax Pulse Grenade
    /// Launcher, ChiTech Pulse Rifle. Its log says six; its walkthrough "You only need 3" (the client: three).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires 1530. A CPU off each Juggernaut (810011, D) on Abyss while 1 is open (a sure drop: "take three of
    ///    them down and bring me their CPUs"); three at most; taken at the turn-in; kept at an abandon.
    ///  - The Juggernauts in Dybukkar Underground's two halls (AbyssDybukkarNpcsV1); a marker on each hall (r25).
    ///  - The items: the lowest Uncommon template of each kind in the band of level 45: Cryogenic Net Gun 12129 (41-45),
    ///    Incendiary Leech Gun 12057 (44-48), Pulse Grenade Launcher 12013 (45-49), Pulse Rifle 11957 (41-45); one to choose.
    /// </summary>
    public static class AbyssGiantsOfTheAbyssV1
    {
        public const uint MissionId = 1509;
        public const uint Count = 3;
        public const int Chance = 100;
        public const uint CpuTemplate = 111171, CpuClass = 26418;
        public const string CpuKey = "juggernaut-cpu";

        public const uint Experience = 120000;
        public const uint Credits = 6750;
        public const uint CryogenicNetGun = 12129;      // Weapon_Avatar_NetGun_Ice_UNC_41_to_45
        public const uint IncendiaryLeechGun = 12057;   // Weapon_Avatar_LeechGun_Fire_UNC_44_to_48
        public const uint PulseGrenadeLauncher = 12013; // Weapon_Avatar_GrenadeLauncher_EMP_UNC_45_to_49
        public const uint PulseRifle = 11957;           // Weapon_Avatar_Rifle_EMP_UNC_41_to_45

        public static readonly AbyssHuntV1.Hunt Hunt = new(MissionId, "Giants Of The Abyss", 13469, 13706, 13707,
            CpuTemplate, CpuClass, CpuKey, Count, new[] { D.Juggernaut }, Chance,
            new[] { D.Halls[0].At, D.Halls[1].At }, Experience, Credits,
            new[] { CryogenicNetGun, IncendiaryLeechGun, PulseGrenadeLauncher, PulseRifle },
            "Native1 'Acquire 3 Juggernaut CPUs.' 13706/13707, no counter; no objectiveconversation. Texts 13469-13473 (Earhardt's; " +
            "Juggernauts near Dybukkar Garrison). Item class26418 Juggernaut CPU (template111171).",
            "https://tabularasa.fandom.com/wiki/Giants_Of_The_Abyss",
            "Giver/reward giver Penumbra Agent Earhardt; requirement Section Four; 120000XP, 6750 credits; Eclipse Cryogenic Net Gun, " +
            "ChiTech Incendiary Leech Gun, AccuMax Pulse Grenade Launcher, ChiTech Pulse Rifle; walkthrough: only 3 CPUs needed.",
            "Level45; requires 1530. A CPU a sure personal drop off Juggernaut 810011 on Abyss while 1 is open, 3 at most, taken at " +
            "the turn-in. Juggernauts in Dybukkar Underground's two halls (pools 810013, 810014); markers r25 on them. Items 12129, " +
            "12057, 12013, 11957 (lowest Uncommon, band 45), one to choose.");

        public static void Up(MigrationBuilder migration) => AbyssHuntV1.Up(migration, Hunt);

        public static void Down(MigrationBuilder migration) => AbyssHuntV1.Down(migration, MissionId);
    }
}
