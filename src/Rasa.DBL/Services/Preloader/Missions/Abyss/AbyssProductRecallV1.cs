using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;
    using S = AbyssSectionFiveNpcsV1;

    /// <summary>
    /// Product Recall (native mission 1338), Abyss: Researcher Ackroyd at the Section Five teleporter wants the berserk Thraxus
    /// Machina in Section Five killed and their control chips brought back.
    ///
    /// Native: texts 10942-10946 (missionconversation): title "Product Recall", log 10943 ("Kill 20 of the beserk Thraxus Machina
    /// in Section Five and return their control chips to Researcher Ackroyd."), offer 10944 ("... The viral agent is inducing a
    /// form of schizophrenia in the Thrax brainstem ..."), turn-in 10945, reminder 10946. Objective (missionobjective, no counter)
    /// 1 "Get 20 Thraxus Machina Chips" 13892/13893. No objective conversation. Item class 26440 MisAbyssItemThraxusControlChip
    /// (template 111183).
    ///
    /// Sourced: TaRapedia Product Recall (0.5): giver and reward giver Ackroyd; 20 Berserk Thraxus Machina in Section Five; the
    /// chips drop only off Thrax Machina (TaRapedia 1338 talk). The TaRapedia Penumbra page: 1342 → 1338 → 1508.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 46; requires 1342. A chip off each Berserk Thraxus Machina (810017, AbyssSectionFiveNpcsV1) on Abyss while 1 is
    ///    open, at 75 % (set 5's rate); 20 at most; taken at the turn-in; kept at an abandon.
    ///  - The Machina in Section Five's five pools; a marker on each block (north corridor, south corridor), r25.
    ///  - 130,000 XP and 6,900 credits (the zone's band; TaRapedia gives 6,900 for 1344, 1507, 1345). The items: the lowest
    ///    Uncommon template of four armour kinds in the band of level 45: Mech Legs 33749, Graviton Gloves 24364, Stealth Legs
    ///    39876, Bio Helmet 19693; one to choose.
    /// </summary>
    public static class AbyssProductRecallV1
    {
        public const uint MissionId = 1338;
        public const uint Level = 46;
        public const uint Count = 20;
        public const int Chance = 75;
        public const uint ChipTemplate = 111183, ChipClass = 26440;
        public const string ChipKey = "thraxus-machina-control-chip";

        public const uint Experience = 130000;
        public const uint Credits = 6900;
        public const uint MechLegs = 33749;             // Armor_T3_Mech_V03_UNC_Legs_45_to_49
        public const uint GravitonGloves = 24364;       // Armor_T3_Graviton_V03_UNC_Gloves_45_to_49
        public const uint StealthLegs = 39876;          // Armor_T3_Stealth_V03_UNC_Legs_45_to_49
        public const uint BioHelmet = 19693;            // Armor_T3_Bio_V03_UNC_Helmet_45_to_49

        /// <summary>The markers: the north block's corridor and the south block's corridor.</summary>
        public static readonly (double X, double Y, double Z)[] Markers = { S.MachinaPools[0].At, S.MachinaPools[3].At };

        public static readonly AbyssHuntV1.Hunt Hunt = new(MissionId, "Product Recall", 10942, 13892, 13893,
            ChipTemplate, ChipClass, ChipKey, Count, new[] { S.Berserk }, Chance,
            Markers, Experience, Credits,
            new[] { MechLegs, GravitonGloves, StealthLegs, BioHelmet },
            "Native1 'Get 20 Thraxus Machina Chips' 13892/13893, no counter; no objectiveconversation. Texts 10942-10946 (Ackroyd's; " +
            "20 berserk Thraxus Machina in Section Five). Item class26440 Thraxus Machina Control Chip (template111183).",
            "https://tabularasa.fandom.com/wiki/Product_Recall",
            "Giver/reward giver Penumbra Researcher Ackroyd; 20 Berserk Thraxus Machina in Section Five; chips drop only off Thrax " +
            "Machina; Penumbra chain 1342 -> 1338 -> 1508.",
            "Level46; requires 1342. A chip a 75% personal drop off Berserk Thraxus Machina 810017 on Abyss while 1 is open, 20 at " +
            "most, taken at the turn-in. Five pools of three in Section Five (810019-810023); markers r25 on the two corridors. " +
            "130000XP, 6900 credits. Items 33749, 24364, 39876, 19693 (lowest Uncommon, band 45), one to choose.");

        public static void Up(MigrationBuilder migration) =>
            AbyssHuntV1.Up(migration, Hunt, D.Ackroyd, AbyssCrisisInSectionFiveV1.MissionId, Level);

        public static void Down(MigrationBuilder migration) => AbyssHuntV1.Down(migration, MissionId);
    }
}
