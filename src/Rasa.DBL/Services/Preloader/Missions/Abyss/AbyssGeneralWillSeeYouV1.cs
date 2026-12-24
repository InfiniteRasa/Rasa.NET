using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using T = AbyssPenumbraTwoNpcsV1;
    using F = AbyssPenumbraThreeNpcsV1;
    using Agent = AbyssDoubleAgentV1;

    /// <summary>
    /// The General Will See You Now (native mission 1517), Abyss: Sergeant Hayes, at Tantalus Base, quietly sends the player to
    /// General Perry at Tantalus High Command, who answers by what the player told him in Double Agent (1341).
    ///
    /// Native: texts 13531-13535 (missionconversation): title "The General Will See You Now", offer 13533 ("Act casual, and don't
    /// look right at me. They're watching you. ..."), turn-in 13534 ("Remember what I said. We'll be in touch."). Objective
    /// (missionobjective, no counter) 1 "Report to General Perry." 13541/13542. Objective conversations, package 1364 Perry:
    /// (1517,1) flag 1 completion 14160 ("It's getting dangerous for us to speak."), flag 342 completion 16227 ("... so I'll be
    /// brief. ... we'll be in touch."), flag 343 completion 16225 ("I'm going to try this again, because you seem like a decent
    /// type. ..."), flag 373 type 2 (REMINDER) 16226 ("... my offer still stands. Cooperate with us and I can still help
    /// you. ..."). The flags are Double Agent's: 342 told the truth, 343 held back, 373 refused.
    ///
    /// Sourced: TaRapedia The General Will See You Now (0.5): giver Sergeant Hayes, reward giver General Perry (Tantalus Base);
    /// requirement Viral Marketing; "RewardXP 1,980"; one of Class VIII EMP Bomb, Class VIII Standard Med Pack x3, Class VIII
    /// Cryogenic Grenade x3, Class VIII Incendiary Grenade x3. Research group 1: Perry offers Double Agent again after a refusal.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45; requires Viral Marketing (1337). Hayes (810009, new) gives it, Perry turns it in.
    ///  - 1 completes in Perry's talk, in the variant of the flag the player holds: 342 or 343 (each a dialogue topic that asks
    ///    for its flag, as Double Agent's reports), else flag 1 (neither set: no Double Agent, or a refusal). The refusal's 16226
    ///    is a REMINDER row (type 2): the server's reminder topic has no objective or flag, so the client is not sent it; a player
    ///    who refused hears 14160. Listed as a deviation.
    ///  - Perry's talk in variant 1 clears the server flag 1341001 (set by Double Agent's refusal), so Perry offers Double Agent
    ///    again (research group 1; 16226's "my offer still stands"). Set to 0 for a player who never refused: no change.
    ///  - TaRapedia's "RewardXP 1,980" read as the credits (Section Two's and Section Three's 1,980), XP 55,000 as theirs.
    ///  - The stacks by their client names: 26543 EMP Bomb (template 111233), 22547 Standard Med Pack (45064), 26299 Cryogenic
    ///    Grenade (111049), 26289 Incendiary Grenade (111039).
    ///  - A marker on Perry (r8).
    /// </summary>
    public static class AbyssGeneralWillSeeYouV1
    {
        public const uint MissionId = 1517;
        public const uint Level = 45;
        public const uint Report = 1;
        /// <summary>The transitions of 1: Perry's answer in variant 1 (neither flag), 342 (told the truth), 343 (held back).</summary>
        public const uint Plain = 1, AfterTruth = 2, AfterHoldBack = 3;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 55000;
        public const uint Credits = 1980;
        public const uint EmpBomb = 111233, EmpBombs = 1;                       // Class VIII EMP Bomb (class 26543)
        public const uint StandardMedPack = 45064, StandardMedPacks = 3;        // Class VIII Standard Med Pack (class 22547)
        public const uint CryogenicGrenade = 111049, CryogenicGrenades = 3;     // Class VIII Cryogenic Grenade (class 26299)
        public const uint IncendiaryGrenade = 111039, IncendiaryGrenades = 3;   // Class VIII Incendiary Grenade (class 26289)

        private static readonly (uint Transition, uint Flag)[] Answers =
        {
            (Plain, Variant), (AfterTruth, Agent.ToldTruthFlag), (AfterHoldBack, Agent.HeldBackFlag)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The General Will See You Now", 13531, F.Hayes, T.Perry, Level);
            mission.Reward(Experience, Credits,
                new[] { (EmpBomb, EmpBombs), (StandardMedPack, StandardMedPacks), (CryogenicGrenade, CryogenicGrenades), (IncendiaryGrenade, IncendiaryGrenades) },
                new (uint, uint)[0]);
            mission.Prerequisite(AbyssViralMarketingV1.MissionId);

            mission.Objective(Report, 13541, 13542, 0, MissionObjectiveState.Incomplete);
            foreach (var (transition, flag) in Answers)
            {
                mission.Transition(Report, transition, transition);
                mission.Conversation(Report, T.PerryPackage, flag, transition);
                mission.Action(Report, 1, MissionActionKind.GrantReward, reward: 1, transition: transition);
                if (transition == Plain)
                    mission.Action(Report, 2, MissionActionKind.SetPlayerFlag, playerFlag: Agent.RefusedServerFlag,
                        playerFlagValue: Agent.NotChosen, transition: transition, comment: "Perry offers Double Agent again");
            }
            mission.Indicator(Report, 1, T.PerryAt.X, T.PerryAt.Y, T.PerryAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1517",
                "Native1 'Report to General Perry.' 13541/13542, no counter; objectiveconversation 1517,1 pkg1364 flag1 14160, " +
                "flag342 16227, flag343 16225 (completions), flag373 16226 (type 2 reminder). Texts 13531-13535. Name 9748 Hayes.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_General_Will_See_You_Now",
                "Giver Sergeant Hayes, reward giver General Perry (Tantalus Base); requirement Viral Marketing; RewardXP 1980; " +
                "Class VIII EMP Bomb, Standard Med Pack x3, Cryogenic Grenade x3, Incendiary Grenade x3.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssGeneralWillSeeYouV1",
                "Level45; requires 1337. Hayes 810009 new. Perry's talk in variant 342 or 343 by the flag held, else 1 (16226 " +
                "a reminder, not sent); variant 1 clears flag1341001 (1341 offered again). 1980 read as credits, 55000XP " +
                "estimated. Items 111233x1, 45064x3, 111049x3, 111039x3. Marker on Perry.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>Perry's three answers, each by the flag the player holds.</summary>
        public static MissionSceneDefinition Scene()
        {
            var truth = new FlagRequirement(Agent.ToldTruthFlag, Agent.Chosen);
            var heldBack = new FlagRequirement(Agent.HeldBackFlag, Agent.Chosen);
            return new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Dialogue = new List<MissionDialogueTopicDefinition>
                {
                    new(Report, T.PerryPackage, Variant, MissionDialogueKind.Completion, transitionId: Plain,
                        requirement: new NotRequirement(new AnyRequirement(new MissionRequirement[] { truth, heldBack }))),
                    new(Report, T.PerryPackage, Agent.ToldTruthFlag, MissionDialogueKind.Completion, transitionId: AfterTruth,
                        requirement: truth),
                    new(Report, T.PerryPackage, Agent.HeldBackFlag, MissionDialogueKind.Completion, transitionId: AfterHoldBack,
                        requirement: heldBack)
                }
            };
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
