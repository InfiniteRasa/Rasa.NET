using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;

    /// <summary>
    /// Help You to Help Us (native mission 1226), Ligo Thunderhead: Zupa Yrun at the Viddia Syndicate Camp tells of the
    /// Viddia's scientific patrols and their Larai escorts, and sends the player to Scientist Irial.
    ///
    /// Native: texts 9684-9688 (missionconversation): log "Speak with Scientist Irial", offer "Greetings, fine soldier. ... I
    /// wish you to speak with Scientist Irial. He to help you to help us.", turn-in "It is good you are here yes? There is much
    /// needing to be done.", 9688 "none"; objective (missionobjective) 1 "Speak with Scientist Irial" 9691/9692, no counter;
    /// objective conversation (1226,1) package 1379 (Irial) variant 1, 9693 "You are here to helping with the Warden Bots?".
    /// Names 9189 Yrun, 9190 Irial.
    ///
    /// Sourced: TaRapedia Help You to Help Us: giver Zupa Yrun (Viddia Camp); follow-up Tracking Anklets; 50,000 XP, 4,300
    /// credits; Class VIII EMP Bomb x2, Class VIII Incendiary Grenade x4, Class VIII Armor Charger x2, Class VIII EMP Grenade
    /// x4. Items by their client names: 26543 Consumable_Bomb_EMP_08_40 (template 111233), 26289 Consumable_Grenade_Fire_08_40
    /// (111039), 28490 Consumable_Restore_Armor_Kit_40_to_44 (118899), 26279 Consumable_Grenade_EMP_08_40 (111029).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). Receiver Irial (the talk completes the one objective, the turn-in text is his "much needing to be
    ///    done"; TaRapedia names no reward giver).
    ///  - The four stacks one to choose. A marker at Irial.
    /// </summary>
    public static class ThunderheadHelpYouToHelpUsV1
    {
        public const uint MissionId = 1226;
        public const uint Level = 42;
        public const uint Yrun = V.Yrun, Irial = V.Irial;
        public const uint Speak = 1;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 50000;
        public const uint Credits = 4300;
        public const uint EmpBomb = 111233, EmpBombs = 2;                       // Class VIII EMP Bomb (class 26543)
        public const uint IncendiaryGrenade = 111039, IncendiaryGrenades = 4;   // Class VIII Incendiary Grenade (class 26289)
        public const uint ArmorCharger = 118899, ArmorChargers = 2;             // Class VIII Armor Charger (class 28490)
        public const uint EmpGrenade = 111029, EmpGrenades = 4;                 // Class VIII EMP Grenade (class 26279)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Help You to Help Us", 9684, Yrun, Irial, Level);
            mission.Reward(Experience, Credits,
                new[] { (EmpBomb, EmpBombs), (IncendiaryGrenade, IncendiaryGrenades), (ArmorCharger, ArmorChargers), (EmpGrenade, EmpGrenades) },
                new (uint, uint)[0]);

            mission.Objective(Speak, 9691, 9692, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Speak);
            mission.Conversation(Speak, V.IrialPackage, Variant);
            mission.Action(Speak, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Speak, 1, V.IrialAt.X, V.IrialAt.Y, V.IrialAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1226",
                "Native1 'Speak with Scientist Irial' 9691/9692, no counter; objectiveconversation 1226,1 pkg1379 9693. Texts " +
                "9684-9687, 9688 'none'. Names 9189 Yrun, 9190 Irial. Items 26543/111233, 26289/111039, 28490/118899, 26279/111029.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Help_You_to_Help_Us",
                "Giver Zupa Yrun (Viddia Camp); follow-up Tracking Anklets; 50000XP, 4300 credits; Class VIII EMP Bomb x2, " +
                "Incendiary Grenade x4, Armor Charger x2, EMP Grenade x4.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadHelpYouToHelpUsV1",
                "Level42 estimated. Yrun 800006 new at the Viddia camp; receiver Irial (his talk completes 1). Stacks 111233x2, " +
                "111039x4, 118899x2, 111029x4, one to choose. A marker at Irial.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
