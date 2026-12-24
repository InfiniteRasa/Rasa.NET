using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssIcarusNpcsV1;

    /// <summary>
    /// On The Edge (native mission 1332), Abyss: Lieutenant Walters at Icarus Post sends the player to General Perry at Tantalus
    /// Base.
    ///
    /// Native: texts 10912-10916 (missionconversation): title "On The Edge", log "Report to General Perry at Tantalus Base in the
    /// caverns to the northwest.", offer "Welcome to Icarus Outpost. ... I'll radio ahead and let him know you're on your way.",
    /// turn-in "The subcontinent of Abyss is almost entirely underground ... Penumbra HQ ...", reminder "General Perry's
    /// stationed at Tantalus Base, in the big cavern to the northwest."; objective (missionobjective) 1 "Report to General
    /// Perry" 11131/11132, no counter; objectiveconversation (1332,1) package 1364 text 12397 "Welcome to Tantalus base. Name's
    /// General Perry. You can call me "Sir."", variant 1. Names 9227 Lieutenant Walters, 9599 General Perry.
    ///
    /// Sourced: TaRapedia On The Edge: giver Lieutenant Walters (Icarus Post), reward giver General Perry (Tantalus Base);
    /// requirement none, follow-up none; 55,000 XP, 4,400 credits; Class IX Advanced Med Pack x2, Class IX Armor Charger x2,
    /// Class IX Concussion Grenade x4, Class IX Fragmentation Grenade x4 (the templates as Thunderhead's Arming the Brann).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3): level 44 (triage D7); Walters new (AbyssIcarusNpcsV1); Perry upstream's 510052
    /// (package 1364) where upstream has him, by the Tantalus waypoint; a marker at Perry; the four stacks, one to choose.
    /// </summary>
    public static class AbyssOnTheEdgeV1
    {
        public const uint MissionId = 1332;
        public const uint Level = 44;
        public const uint Report = 1;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 55000;
        public const uint Credits = 4400;
        public const uint AdvancedMedPack = 45068, AdvancedMedPacks = 2;        // Class IX Advanced Med Pack (class 22551)
        public const uint ArmorCharger = 118900, ArmorChargers = 2;             // Class IX Armor Charger (class 28491)
        public const uint ConcussionGrenade = 111020, ConcussionGrenades = 4;   // Class IX Concussion Grenade (class 26270)
        public const uint FragGrenade = 45448, FragGrenades = 4;                // Class IX Fragmentation Grenade (class 22965)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "On The Edge", 10912, N.Walters, N.Perry, Level);
            mission.Reward(Experience, Credits,
                new[] { (AdvancedMedPack, AdvancedMedPacks), (ArmorCharger, ArmorChargers), (ConcussionGrenade, ConcussionGrenades), (FragGrenade, FragGrenades) },
                new (uint, uint)[0]);

            mission.Objective(Report, 11131, 11132, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Report);
            mission.Conversation(Report, N.PerryPackage, Variant);
            mission.Action(Report, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Report, 1, N.PerryAt.X, N.PerryAt.Y, N.PerryAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1332",
                "Native1 'Report to General Perry' 11131/11132, no counter; objectiveconversation 1332,1 pkg1364 12397. Texts " +
                "10912-10916. Names 9227 Lieutenant Walters, 9599 General Perry.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/On_The_Edge",
                "Giver Lieutenant Walters (Icarus Post), reward giver General Perry (Tantalus Base); requirement none; 55000XP, " +
                "4400 credits; Class IX Advanced Med Pack x2, Armor Charger x2, Concussion Grenade x4, Fragmentation Grenade x4.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssOnTheEdgeV1",
                "Level44 estimated. Walters 810001 new at Icarus Post (TaRapedia place); Perry upstream's 510052 (pkg1364) at " +
                "Tantalus Base. A marker at Perry. Stacks 45068x2, 118900x2, 111020x4, 45448x4, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
