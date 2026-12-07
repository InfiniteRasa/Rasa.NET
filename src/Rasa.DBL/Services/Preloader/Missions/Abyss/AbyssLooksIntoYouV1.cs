using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using Agent = AbyssDoubleAgentV1;
    using P = AbyssPenumbraNpcsV1;
    using T = AbyssPenumbraTwoNpcsV1;

    /// <summary>
    /// The Abyss Looks Into You (native mission 1345), Abyss: The Director gives the player a falsified report on the Section
    /// Five crisis for General Perry at High Command; at Perry the player stays loyal to Penumbra or tells what really happened.
    ///
    /// Native: texts 10977-10981 (missionconversation): title "The Abyss Looks Into You", log 10978, offer 10979 (The Director:
    /// "... Here's the report. Please deliver it to General Perry at High Command."), turn-in 10980. Objectives (missionobjective,
    /// no counters) 1 "Deliver the falsified report." 13959/13960, 2 "Get Perry's Response." 16236/16237. Objective
    /// conversation, package 1364 (Perry): 1,1 variant 1 13963, body 16232, choices 16233 ("... the report is true, and remain
    /// loyal to Penumbra") and 16234 ("Tell what really happened in Section Five"); 1,1 variant 342 13962, body 16228, choices
    /// 16229 ("... pledge your loyalty to Penumbra") and 16230 ("Tell Perry what really happened ..."); 1,1 variant 373 13961
    /// ("You're still covering for Penumbra ..."), no choice; 2,1 variant 342 16239 ("... You've done the right thing!"),
    /// variant 373 16238 ("Fine, have it your way ...").
    ///
    /// Sourced: TaRapedia (0.5): giver The Director, completer General Perry, 6,900 credits, requirement The Penumbra Strain;
    /// the Penumbra page: 1338, 1508, 1344, 1507, then The Director → 1345; two choices: "Pledge loyalty to Penumbra" gives the
    /// title Abyss Conspirator, "Tell what really happened in Section Five" (only if loyal to AFS so far) the title Abyss Double
    /// Agent; both branches complete (2008-03-26, 2007-10-18).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 46; requires 1508 and 1507 (the two ends of the Section Five chain).
    ///  - 1: Perry's talk in the variant of the flag the player holds (Double Agent's, AbyssDoubleAgentV1): 373 (sworn to
    ///    secrecy) a plain talk; 342 (told the truth) or none/343 a choice. Choice 1 (loyal) sets 373 and clears 342 and 343;
    ///    choice 2 (the truth) sets 342 and clears 343 and 373. Each opens 2. 2: Perry's response in the variant of the flag
    ///    (342 or 373) completes the mission. The client gives 2 no variant 1 or 343 text, so every path ends at 342 or 373.
    ///  - The titles (Abyss Conspirator, Abyss Double Agent) are not given: no server mechanic (as 1342's title). The report is
    ///    no item: the client has no item for it.
    ///  - Markers on Perry (r8).
    ///  - 130,000 XP, 6,900 credits (TaRapedia). The items: the lowest Uncommon template of four weapon kinds in the band of
    ///    level 45: Virulent Staff 12051, Kinetic Leech Gun 12053, Kinetic Pistol 11913, Sonic Rocket Launcher 12083; one to choose.
    /// </summary>
    public static class AbyssLooksIntoYouV1
    {
        public const uint MissionId = 1345;
        public const uint Level = AbyssProductRecallV1.Level;
        public const uint Deliver = 1, Response = 2;
        /// <summary>The transitions of 1: the two choices, and the plain talk of a player sworn to secrecy.</summary>
        public const uint Loyal = 1, Truth = 2, StillCovering = 3;
        /// <summary>The transitions of 2: Perry's response to the truth, and to loyalty.</summary>
        public const uint AfterTruth = 1, AfterLoyal = 2;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 130000;
        public const uint Credits = 6900;
        public const uint VirulentStaff = 12051;        // Weapon_Avatar_Staff_Virulent_UNC_45_to_49
        public const uint KineticLeechGun = 12053;      // Weapon_Avatar_LeechGun_Physical_UNC_44_to_48
        public const uint KineticPistol = 11913;        // Weapon_Avatar_Pistol_Physical_UNC_45_to_49
        public const uint SonicRocketLauncher = 12083;  // Weapon_Avatar_RocketLauncher_Sonic_UNC_44_to_48

        /// <summary>Each choice: the flag it sets and the two it clears.</summary>
        private static readonly (uint Choice, uint Own, uint OtherA, uint OtherB)[] Choices =
        {
            (Loyal, Agent.RefusedFlag, Agent.ToldTruthFlag, Agent.HeldBackFlag),
            (Truth, Agent.ToldTruthFlag, Agent.HeldBackFlag, Agent.RefusedFlag)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The Abyss Looks Into You", 10977, P.Director, T.Perry, Level);
            mission.Reward(Experience, Credits, new[] { VirulentStaff, KineticLeechGun, KineticPistol, SonicRocketLauncher });
            mission.Prerequisite(AbyssPrototypeV1.MissionId, 1);
            mission.Prerequisite(AbyssPenumbraStrainV1.MissionId, 2);

            mission.Objective(Deliver, 13959, 13960, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Response, 16236, 16237, 1, MissionObjectiveState.Inactive);

            // 1: the choice (variant 1 or 342), or the plain talk (variant 373).
            foreach (var (choice, own, otherA, otherB) in Choices)
            {
                mission.Transition(Deliver, choice, choice);
                mission.Conversation(Deliver, T.PerryPackage, Variant, choice);
                mission.Conversation(Deliver, T.PerryPackage, Agent.ToldTruthFlag, choice, 2);
                mission.Action(Deliver, 1, MissionActionKind.SetPlayerFlag, playerFlag: own, playerFlagValue: Agent.Chosen, transition: choice);
                mission.Action(Deliver, 2, MissionActionKind.SetPlayerFlag, playerFlag: otherA, playerFlagValue: Agent.NotChosen, transition: choice);
                mission.Action(Deliver, 3, MissionActionKind.SetPlayerFlag, playerFlag: otherB, playerFlagValue: Agent.NotChosen, transition: choice);
                mission.Action(Deliver, 4, MissionActionKind.RevealObjective, targetObjective: Response, transition: choice);
                mission.Action(Deliver, 5, MissionActionKind.ActivateObjective, targetObjective: Response, state: MissionObjectiveState.Incomplete,
                    transition: choice);
            }
            mission.Transition(Deliver, StillCovering, StillCovering);
            mission.Conversation(Deliver, T.PerryPackage, Agent.RefusedFlag, StillCovering);
            mission.Action(Deliver, 1, MissionActionKind.RevealObjective, targetObjective: Response, transition: StillCovering);
            mission.Action(Deliver, 2, MissionActionKind.ActivateObjective, targetObjective: Response, state: MissionObjectiveState.Incomplete,
                transition: StillCovering);

            // 2: Perry's response, in the variant of the flag set.
            foreach (var (transition, flag) in new[] { (AfterTruth, Agent.ToldTruthFlag), (AfterLoyal, Agent.RefusedFlag) })
            {
                mission.Transition(Response, transition, transition);
                mission.Conversation(Response, T.PerryPackage, flag, transition);
                mission.Action(Response, 1, MissionActionKind.GrantReward, reward: 1, transition: transition);
            }

            foreach (var objective in new[] { Deliver, Response })
                mission.Indicator(objective, objective, T.PerryAt.X, T.PerryAt.Y, T.PerryAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1345",
                "Native1 'Deliver the falsified report.' 13959/13960, 2 'Get Perry's Response.' 16236/16237, no counters. pkg1364: " +
                "1345,1 variant1 13963 body16232 choices 16233 loyal, 16234 truth; variant342 13962 body16228 choices 16229 loyal, " +
                "16230 truth; variant373 13961; 1345,2 variant342 16239, variant373 16238. Texts 10977-10981.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_Abyss_Looks_Into_You",
                "Giver The Director, completer General Perry, 6900 credits, requirement The Penumbra Strain; pledge loyalty -> title " +
                "Abyss Conspirator, tell what happened (only if loyal to AFS so far) -> title Abyss Double Agent; both complete.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssLooksIntoYouV1",
                "Level46; requires 1508 and 1507. 1: variant 373 plain talk, else (342 / none) choice: 1 sets flag373 clears 342 343, " +
                "2 sets flag342 clears 343 373; each opens 2. 2: variant 342 or 373 completes. Titles not given (no mechanic); no " +
                "report item. Markers on Perry. 130000XP, 6900 credits. Weapons 12051, 12053, 11913, 12083, one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>Perry's talks: on 1 by the flag the player holds (373 first), on 2 by the flag the choice set.</summary>
        public static MissionSceneDefinition Scene()
        {
            var truth = new FlagRequirement(Agent.ToldTruthFlag, Agent.Chosen);
            var sworn = new FlagRequirement(Agent.RefusedFlag, Agent.Chosen);
            var choices = new Dictionary<int, uint> { [1] = Loyal, [2] = Truth };
            return new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Dialogue = new List<MissionDialogueTopicDefinition>
                {
                    new(Deliver, T.PerryPackage, Agent.RefusedFlag, MissionDialogueKind.Completion, transitionId: StillCovering,
                        requirement: sworn),
                    new(Deliver, T.PerryPackage, Agent.ToldTruthFlag, MissionDialogueKind.Choice, choices: choices,
                        requirement: new AllRequirements(new MissionRequirement[] { truth, new NotRequirement(sworn) })),
                    new(Deliver, T.PerryPackage, Variant, MissionDialogueKind.Choice, choices: choices,
                        requirement: new NotRequirement(new AnyRequirement(new MissionRequirement[] { truth, sworn }))),
                    new(Response, T.PerryPackage, Agent.ToldTruthFlag, MissionDialogueKind.Completion, transitionId: AfterTruth,
                        requirement: truth),
                    new(Response, T.PerryPackage, Agent.RefusedFlag, MissionDialogueKind.Completion, transitionId: AfterLoyal,
                        requirement: sworn)
                }
            };
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
