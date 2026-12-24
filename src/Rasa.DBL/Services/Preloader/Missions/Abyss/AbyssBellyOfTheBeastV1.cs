using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using P = AbyssPenumbraNpcsV1;

    /// <summary>
    /// The Belly Of The Beast (native mission 1319), Abyss: The Director signs the player on as a Level One Penumbra operative and
    /// sends him to Administrator Alexander in Section One.
    ///
    /// Native: texts 10697-10701 (missionconversation): title "The Belly Of The Beast", log "Report to Administrator Alexander in
    /// Penumbra Section One.", offer 10699 ("... If you're ready to sign on, enter Section One and speak to Administrator
    /// Alexander. You're already cleared as a Level One operative."), turn-in 10700 (Alexander: "New operative, eh? Welcome
    /// aboard. ..."), reminder empty. Objective (missionobjective) 3 "Speak to Administrator Alexander" 12276/12277, no counter
    /// (the client has no objectives 1 and 2). Objective conversation (1319,3) package 1357, 12391 "Who the hell are you?".
    ///
    /// Sourced: TaRapedia The Belly Of The Beast (0.5): giver The Director, reward giver Penumbra Administrator Alexander (both
    /// Penumbra Headquarters); requirement "(Robocrusty?)"; 110,000 XP, 6,600 credits; one of Teleract Stealth Armor Boots,
    /// Olympia Graviton Armor Boots, Vitalius Bio Armor Boots, Teleract Mech Armor Boots.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (triage D7). No prerequisite: TaRapedia's "(Robocrusty?)" is a question, and the Plateau Penumbra line, not
    ///    ours to gate, gives the Level One clearance (triage chain 2).
    ///  - 3 Alexander's talk (810006, package 1357, Section One by its pad pair 551/560) grants the reward; a marker on him (r8).
    ///  - The boots by TaRapedia's kinds in the band of level 45, version ours (as 1439's): Stealth V03 39489, Graviton V03 24235,
    ///    Bio V03 19435, Mech V03 33362; one to choose.
    /// </summary>
    public static class AbyssBellyOfTheBeastV1
    {
        public const uint MissionId = 1319;
        public const uint Level = 44;
        public const uint Variant = 1;
        public const uint Speak = 3;
        public const double MarkerRadius = 8;

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint StealthBoots = 39489;         // Armor_T3_Stealth_V03_UNC_Boots_45_to_49
        public const uint GravitonBoots = 24235;        // Armor_T3_Graviton_V03_UNC_Boots_45_to_49
        public const uint BioBoots = 19435;             // Armor_T3_Bio_V03_UNC_Boots_45_to_49
        public const uint MechBoots = 33362;            // Armor_T3_Mech_V03_UNC_Boots_45_to_49

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The Belly Of The Beast", 10697, P.Director, P.Alexander, Level);
            mission.Reward(Experience, Credits, new[] { StealthBoots, GravitonBoots, BioBoots, MechBoots });

            mission.Objective(Speak, 12276, 12277, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Speak);
            mission.Conversation(Speak, P.AlexanderPackage, Variant);
            mission.Action(Speak, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Speak, 1, P.AlexanderAt.X, P.AlexanderAt.Y, P.AlexanderAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1319",
                "Native3 'Speak to Administrator Alexander' 12276/12277, no counter; objectiveconversation 1319,3 pkg1357 12391. " +
                "Texts 10697-10701. Name 9231 Penumbra Administrator Alexander.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_Belly_Of_The_Beast",
                "Giver The Director, reward giver Penumbra Administrator Alexander (Penumbra HQ); requirement (Robocrusty?); " +
                "110000XP, 6600 credits; Teleract Stealth, Olympia Graviton, Vitalius Bio, Teleract Mech Armor Boots.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssBellyOfTheBeastV1",
                "Level44; no prerequisite (the Level One clearance is the Plateau line's). Alexander 810006 (package 1357) in " +
                "Section One; his talk completes 3. A marker on him. Boots 39489, 24235, 19435, 33362, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
