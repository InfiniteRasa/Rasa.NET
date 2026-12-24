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
    using T = AbyssPenumbraTwoNpcsV1;

    /// <summary>
    /// Questioning Authority (native mission 1335), Abyss: the blackmailed Corporal Cottman asks how Penumbra read his emails;
    /// the player tells him about the keylogger, or keeps it classified and fails the mission.
    ///
    /// Native: texts 10927-10931 (missionconversation): title "Questioning Authority", log 10928 ("Cottman wants to know how
    /// Penumbra was able to intercept his emails to General Bailey. NOTE: If you decide to remain loyal to Penumbra and not tell
    /// him about the emails, this mission will fail."), offer 10929 ("Listen, I didn't do anything wrong. Those Machina are
    /// dangerous ..."), turn-in 10930 ("A keylogging program? ... I'll send the General ..."), reminder 10931 "none". Objective
    /// (missionobjective, no counter) 1 "Decide whether to help Cottman." 12622/12623. Objective conversations (1335,1) package
    /// 1371 Cottman, flag 1: choice body 12624 ("Something has to be done about the Machina! ..."), choice 1 12625 "Tell Cottman
    /// about the keylogging software on the Charon computer.", choice 2 12626 "Follow your orders and tell him that the
    /// information is classified.", choice 3 12627 (empty).
    ///
    /// Sourced: no TaRapedia page. TaRapedia Enemy Of The State lists it as a follow-up ("accept the side mission Questioning
    /// Authority and then decide whether or not to tell Corporal Cottman about the keylogging software"); research group 1: it is
    /// offered as soon as the player blackmails Cottman, and not after the player turns him down; patch note (IGN boards,
    /// 2007-10-18): "Mission text now states that mission will fail if a specific branch is chosen". No reward source.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45 (as 1334). Giver and receiver Cottman (510051).
    ///  - Offered while the server flag 1334001 is set (Enemy Of The State's blackmail talk) and 1335001 is not: the scene's
    ///    requirement, which gates the offer and the accept only.
    ///  - 1 Cottman's choice: choice 1 completes 1 and grants the reward; choice 2 fails 1 and with it the mission, and sets the
    ///    server flag 1335001 (turned down), so it is not offered again. A failed mission can otherwise be taken again
    ///    (MissionApplication.IsLeftToItsRetry).
    ///  - Reward ESTIMATE (no source): 55,000 XP and 1,980 credits (Section Two's, a talk mission of the same chain), no items.
    ///  - A marker on Cottman (r8).
    /// </summary>
    public static class AbyssQuestioningAuthorityV1
    {
        public const uint MissionId = 1335;
        public const uint Level = 45;
        public const uint Variant = 1;
        public const uint Decide = 1;
        /// <summary>The choices (the client's choice 1 and 2) and the transitions of 1 they take.</summary>
        public const uint TellHim = 1, Classified = 2;
        /// <summary>Server flag: Cottman turned down; value 1.</summary>
        public const uint TurnedDownFlag = 1335001, Set = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 55000;
        public const uint Credits = 1980;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Questioning Authority", 10927, T.Cottman, T.Cottman, Level);
            mission.Reward(Experience, Credits, new uint[0]);

            mission.Objective(Decide, 12622, 12623, 0, MissionObjectiveState.Incomplete);

            mission.Transition(Decide, TellHim, TellHim);
            mission.Conversation(Decide, T.CottmanPackage, Variant, TellHim);
            mission.Action(Decide, 1, MissionActionKind.GrantReward, reward: 1, transition: TellHim);

            mission.Transition(Decide, Classified, Classified, MissionObjectiveState.Failed);
            mission.Conversation(Decide, T.CottmanPackage, Variant, Classified);
            mission.Action(Decide, 1, MissionActionKind.SetPlayerFlag, playerFlag: TurnedDownFlag, playerFlagValue: Set, transition: Classified);

            mission.Indicator(Decide, 1, T.CottmanAt.X, T.CottmanAt.Y, T.CottmanAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1335",
                "Native1 'Decide whether to help Cottman.' 12622/12623; objectiveconversation 1335,1 pkg1371 choice body12624, 12625 " +
                "tell (keylogger), 12626 classified, 12627 empty. Texts 10927-10931 (10928: the mission fails if not told).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Enemy_Of_The_State",
                "No page of its own. Follow-up of Enemy Of The State: take it, then tell Cottman about the keylogger or not. Offered " +
                "once Cottman is blackmailed, not after a turn-down (research group 1). No reward source.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssQuestioningAuthorityV1",
                "Level45; offered while server flag1334001 is set and 1335001 not. Choice 1 completes and rewards; choice 2 fails " +
                "the mission and sets flag1335001. Reward 55000XP, 1980 credits estimated, no items. A marker on Cottman.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>Cottman's choice on 1; offered once he is blackmailed and not after a turn-down.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Requirement = new AllRequirements(new MissionRequirement[]
                {
                    new FlagRequirement(AbyssEnemyOfTheStateV1.BlackmailedFlag, AbyssEnemyOfTheStateV1.Set),
                    new NotRequirement(new FlagRequirement(TurnedDownFlag, Set))
                }),
                Dialogue = new List<MissionDialogueTopicDefinition>
                {
                    new(Decide, T.CottmanPackage, Variant, MissionDialogueKind.Choice,
                        choices: new Dictionary<int, uint> { [1] = TellHim, [2] = Classified })
                }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
