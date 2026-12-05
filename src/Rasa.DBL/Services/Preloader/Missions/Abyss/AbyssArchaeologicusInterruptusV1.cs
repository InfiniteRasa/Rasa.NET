using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssIcarusNpcsV1;

    /// <summary>
    /// Archaeologicus Interruptus (native mission 1915), Abyss: Professor Whitney at Icarus Post wants the Beam Manta "Mustang
    /// Sally" dead so she can study the two Eloh obelisks at the far end of the Abyssal Shelf.
    ///
    /// Native: texts 19930-19934 (missionconversation): title "Archaeologicus Interruptus", log "Kill the Beam Manta known as
    /// "Mustang Sally" so that Professor Whitney at Icarus Post can continue her research on the Eloh obelisks at the far end of
    /// the Abyssal Shelf.", offer "Bloody Beam Mantas! ... there's a bloody huge Beam Manta over by the obelisks. ...", turn-in
    /// "Well done. ... the first seems to translate as either "believe" or "faith," and the second might be "jump" or
    /// "leap." ...", reminder "none"; objective (missionobjective) 1 "Kill Mustang Sally" 20065/20066, no counter; no
    /// objectiveconversation (the turn-in is the giver's). Names 10428 Professor Whitney, 10437 Mustang Sally.
    ///
    /// Sourced: TaRapedia Archaeologicus Interruptus: giver and reward giver Professor Whitney (Icarus Post); requirement "?";
    /// 110,000 XP, 8,800 credits; Prodigy Bio Armor Vest, ChiTech Mech Armor Vest, Prodigy Graviton Armor Vest, Titan Stealth
    /// Armor Vest.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3): level 45 (triage D7); no prerequisite; Whitney upstream's 510057 (no package: she
    /// gives by id); Mustang Sally new (AbyssIcarusNpcsV1) 22 m east of the first obelisk; her kill completes 1; a marker r15 on
    /// her. The vests: TaRapedia's kinds in the band of level 45, the lowest template, version ours (client entityclass names):
    /// Bio V03 19951, Mech V03 33878, Graviton V03 24752, Stealth V03 40005; one to choose.
    /// </summary>
    public static class AbyssArchaeologicusInterruptusV1
    {
        public const uint MissionId = 1915;
        public const uint Level = 45;
        public const uint Kill = 1;
        public const double MarkerRadius = 15;

        public const uint Experience = 110000;
        public const uint Credits = 8800;
        public const uint BioVest = 19951;              // Armor_T3_Bio_V03_UNC_Vest_45_to_49
        public const uint MechVest = 33878;             // Armor_T3_Mech_V03_UNC_Vest_45_to_49
        public const uint GravitonVest = 24752;         // Armor_T3_Graviton_V03_UNC_Vest_45_to_49
        public const uint StealthVest = 40005;          // Armor_T3_Stealth_V03_UNC_Vest_45_to_49

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Archaeologicus Interruptus", 19930, N.Whitney, N.Whitney, Level);
            mission.Reward(Experience, Credits, new[] { BioVest, MechVest, GravitonVest, StealthVest });

            mission.Objective(Kill, 20065, 20066, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Kill);
            mission.Progress(Kill, MissionProgressEventKind.CreatureKilled, N.MustangSally, null);
            mission.Action(Kill, 1, MissionActionKind.GrantReward, reward: 1);
            var sally = N.MustangSallyAt;
            mission.Indicator(Kill, 1, sally.X, sally.Y, sally.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1915",
                "Native1 'Kill Mustang Sally' 20065/20066, no counter; no objectiveconversation. Texts 19930-19934 (the Eloh " +
                "obelisks at the far end of the Abyssal Shelf). Names 10428 Professor Whitney, 10437 Mustang Sally.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Archaeologicus_Interruptus",
                "Giver/reward giver Professor Whitney (Icarus Post); requirement ?; 110000XP, 8800 credits; Prodigy Bio, ChiTech " +
                "Mech, Prodigy Graviton, Titan Stealth Armor Vest.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssArchaeologicusInterruptusV1",
                "Level45 estimated; no prerequisite. Whitney upstream's 510057. Mustang Sally 810004 (class 10317, pool 810005) 22 m " +
                "E of the first obelisk; her kill completes 1 (a one-off event: the client has no counter); a marker r15. Vests 19951, 33878, 24752, 40005, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
