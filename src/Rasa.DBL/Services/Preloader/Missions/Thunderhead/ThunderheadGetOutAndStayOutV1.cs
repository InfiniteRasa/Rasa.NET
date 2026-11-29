using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;

    /// <summary>
    /// Get Out and Stay Out (native mission 1566), Ligo Thunderhead: Captain Howry, tired of being shown up, reassigns the player
    /// to Captain Sera Karter at Shadow's Edge Post in Ashen Desert.
    ///
    /// Native: texts 14330-14334 (missionconversation): log "Captain Howery has reassigned you to Ashen Desert. Report in to
    /// Captain Karter located in Ashen Desert.", offer "I'm tired of you trying to show me up. I'm reassigning you. ... You're
    /// Captain Karter's problem.", turn-in "Welcome to Ashen Desert. Time to get to work.", reminder "Why didn't we get a cool
    /// name like "Shadow's Edge"? ..."; objective (missionobjective) 1 "Report to Captain Karter" 14382/14383, no counter;
    /// objectiveconversation (1566,1) package 1413 text 14384 "Well what do we have here? Another receptive kicked out from
    /// E104. ...", variant 1. Names 9198 Howry, 9281 Captain Sera Karter.
    ///
    /// Sourced: TaRapedia Get Out and Stay Out: giver Captain Howry (E-104), reward giver Captain Sera Karter (Shadow's Edge
    /// Post); requires Showing Off and Spy On Something; 45,000 XP, 4,100 credits; Class VIII Concussion Grenade x3, Basic Med
    /// Pack x6, Fragmentation Grenade x3, EMP Bomb. The items by their client names: 26269 (template 111019), 22546 (45063),
    /// 22964 (45447), 26543 Class VIII EMP Bomb (111233), as Ashen's Good Day to Die.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (decision D3).
    ///  - Karter: Ashen Desert set 2's row 790042 by the Shadow's Edge dropship pad (AshenMaunaBarrensNpcsV1), her package the
    ///    client's 1413 (ThunderheadSubstationNpcsV1, decision D2), so her talk shows 14384. A marker at her, on Ashen Desert.
    ///  - The four stacks, one to choose.
    /// </summary>
    public static class ThunderheadGetOutAndStayOutV1
    {
        public const uint MissionId = 1566;
        public const uint Level = 42;
        public const uint Howry = N.Howry, Karter = N.Karter, KarterPackage = N.KarterPackage;
        public const uint Report = 1;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 45000;
        public const uint Credits = 4100;
        public const uint ConcussionGrenade = 111019, ConcussionGrenades = 3;   // Class VIII Concussion Grenade (class 26269)
        public const uint BasicMedPack = 45063, BasicMedPacks = 6;              // Class VIII Basic Med Pack (class 22546)
        public const uint FragGrenade = 45447, FragGrenades = 3;                // Class VIII Fragmentation Grenade (class 22964)
        public const uint EmpBomb = 111233, EmpBombs = 1;                       // Class VIII EMP Bomb (class 26543)

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Get Out and Stay Out", 14330, Howry, Karter, Level);
            mission.Reward(Experience, Credits,
                new[] { (ConcussionGrenade, ConcussionGrenades), (BasicMedPack, BasicMedPacks), (FragGrenade, FragGrenades), (EmpBomb, EmpBombs) },
                new (uint, uint)[0]);
            mission.Prerequisite(ThunderheadShowingOffV1.MissionId, 1);
            mission.Prerequisite(ThunderheadSpyOnSomethingV1.MissionId, 2);

            mission.Objective(Report, 14382, 14383, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Report);
            mission.Conversation(Report, KarterPackage, Variant);
            mission.Action(Report, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Report, 1, N.KarterAt.X, N.KarterAt.Y, N.KarterAt.Z, MarkerRadius, N.AshenDesert);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1566",
                "Native1 'Report to Captain Karter' 14382/14383, no counter; objectiveconversation 1566,1 pkg1413 14384. Texts " +
                "14330-14334. Names 9198 Howry, 9281 Captain Sera Karter. Items 26269/111019, 22546/45063, 22964/45447, 26543/111233.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Get_Out_and_Stay_Out",
                "Giver Captain Howry (E-104), reward giver Captain Sera Karter (Shadow's Edge Post); requires Showing Off, Spy On " +
                "Something; 45000XP, 4100 credits; Class VIII Concussion Grenade x3, Basic Med Pack x6, Fragmentation Grenade x3, " +
                "EMP Bomb.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadGetOutAndStayOutV1",
                "Level42 estimated. Karter 790042 (Ashen set 2) at Shadow's Edge Post, her package now the client's 1413. A marker " +
                "at her on Ashen Desert. Stacks 111019x3, 45063x6, 45447x3, 111233x1, one to choose.", 0.3);

            mission.Enable();
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
