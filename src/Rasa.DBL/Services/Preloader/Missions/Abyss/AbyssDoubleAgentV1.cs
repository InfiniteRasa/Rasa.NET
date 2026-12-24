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
    /// Double Agent (native mission 1341), Abyss: General Perry at Tantalus High Command asks the player to spy on Penumbra for
    /// High Command. The player's answer sets the loyalty flags the later Perry texts read.
    ///
    /// Native: texts 10957-10961 (missionconversation): title "Double Agent", log 10958 ("High Command asks you to work as a
    /// double agent for Penumbra ..."), offer 10959 ("I understand that Penumbra has taken an interest in you. ... Article 268
    /// ... "The Diogenes Directive." ..."), turn-in 10960, reminder 10961. Objectives (missionobjective, no counters) 2 "Answer
    /// Perry's questions" 12439/12440, 6 "File your report with Perry." 12454/12455, 7 "Talk to General Perry." 12457/12458, 8
    /// 12459/12460 "no desc" (the client has no 1, 3, 4, 5). Objective conversations, package 1364 Perry: (1341,2) flag 1 choice
    /// body 12441 ("I need to know what they're up to inside Section One. ..."), choice 1 12442 "Just tell him that Section One
    /// deals in Information Technology.", choice 2 12443 "Tell him about your mission to place Keylogging Software on several AFS
    /// computers.", choice 3 12444 "Tell him that you are an Agent of Penumbra, and sworn to secrecy."; (1341,6) flag 343 12480
    /// ("Information Technology? That's all you've got? ..."), flag 342 12481 ("Keylogging Software, eh? ... I'm glad you
    /// reported this. ..."), flag 1 variant 2 12456 (empty); (1341,7) flag 1 15140 / variant 2 12482 ("So, you're not going to
    /// play ball with us? ... A reward? You must be joking. I won't reward insubordination. ..."). The variant of a
    /// conversation is the player flag the client reads for it (as Formal Complaints' 250 and 251): 343 after choice 1 (held
    /// back), 342 after choice 2 (told the truth); The General Will See You Now (1517) reads 342, 343 and 373 (variant 2).
    ///
    /// Sourced: TaRapedia Double Agent (0.5): giver and reward giver General Perry (Tantalus Base); requirement "The Human Factor
    /// in mission log or Viral Marketing completed."; XP blank, 6,600 credits; one of Eclipse Cryogenic Shotgun, Voltrox Grenade
    /// Launcher, Teleract Incendiary Net Gun, AccuMax Cryogenic Leech Gun; choices 1 and 2 lead to "File your report with
    /// Perry", choice 3 to "Talk to General Perry". Research group 1: choice 3 fails the mission. TaRapedia The Human Factor
    /// walkthrough: "If you accept Double Agent from General Perry you will fail this mission."
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45. Giver and receiver Perry (moved into Tantalus High Command by this set). Offered while The Human Factor (1333)
    ///    is in the mission log and Active (a failed 1333 leaves the client's log; AbyssMissionDataV1.ActivePrerequisite) or Viral Marketing (1337, a later set) is completed, and not after the player refused (server
    ///    flag 1341001): the scene's requirement.
    ///  - The accept fails an open The Human Factor: the scene's start signals 1333, whose open computer objectives fail (as
    ///    Stray Cats closes The Other Side Of The Coin; a signal to a 1333 not held changes nothing). A 1333 whose four computers
    ///    are done stays, waiting for its turn-in (only Incomplete objectives fail).
    ///  - 2 (optional) Perry's choice: choice 1 sets flag 343 (342 and 373 to 0) and opens 6; choice 2 sets 342 (343 and 373 to
    ///    0) and opens 6; choice 3 sets 373 (342 and 343 to 0) and the server flag 1341001, and opens 7.
    ///  - 6 (optional) Perry's report talk in the variant of the flag set (343 or 342) grants the reward; each variant is a
    ///    dialogue topic that asks for its flag (as Highway Robbery's reports), so Perry offers only the answer given. 7 (optional) Perry's
    ///    talk: no reward ("I won't reward insubordination").
    ///  - The hidden 8 (the client's "no desc") is the one required objective: completed when 6 is, failed when 7 is completed
    ///    (as King of the Hill fails by its tally), so choice 3 ends in a failed mission.
    ///  - The flags stay after an abandon; taken again, the choice is asked again and the last one stands.
    ///  - XP ESTIMATE 110,000 (TaRapedia blank; the chain's full missions give 110,000). The weapons by TaRapedia's kinds, the
    ///    lowest template in the class whose band holds 45: 11973 Cryogenic Shotgun (42-46), 11993 Grenade Launcher (physical,
    ///    45-49), 12125 Incendiary Net Gun (41-45), 12059 Cryogenic Leech Gun (44-48); one to choose.
    ///  - A marker on Perry for 2, 6 and 7 (r8).
    /// </summary>
    public static class AbyssDoubleAgentV1
    {
        public const uint MissionId = 1341;
        public const uint Level = 45;
        public const uint Answer = 2, Report = 6, Refused = 7, Outcome = 8;
        /// <summary>The choices (the client's choice 1-3) and the transitions of 2 they take.</summary>
        public const uint HoldBack = 1, TellTruth = 2, SwornToSecrecy = 3;
        /// <summary>The client's loyalty flags (conversation variants): 342 told the truth, 343 held back, 373 refused.</summary>
        public const uint ToldTruthFlag = 342, HeldBackFlag = 343, RefusedFlag = 373, Chosen = 1, NotChosen = 0;
        /// <summary>Server flag: the player refused Perry; value 1. Keeps the mission from being offered again.</summary>
        public const uint RefusedServerFlag = 1341001;
        /// <summary>The Human Factor's scenario that fails its open objectives; this mission's start signals it.</summary>
        public const uint HumanFactorClosed = 9;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint CryogenicShotgun = 11973;     // Weapon_Avatar_Shotgun_v1_Ice_UNC_42_to_46
        public const uint GrenadeLauncher = 11993;      // Weapon_Avatar_GrenadeLauncher_Physical_UNC_45_to_49
        public const uint IncendiaryNetGun = 12125;     // Weapon_Avatar_NetGun_Fire_UNC_41_to_45
        public const uint CryogenicLeechGun = 12059;    // Weapon_Avatar_LeechGun_Ice_UNC_44_to_48

        /// <summary>Each choice: the flag it sets, the two it clears, the objective it opens.</summary>
        private static readonly (uint Choice, uint Own, uint OtherA, uint OtherB, uint Opens)[] Choices =
        {
            (HoldBack, HeldBackFlag, ToldTruthFlag, RefusedFlag, Report),
            (TellTruth, ToldTruthFlag, HeldBackFlag, RefusedFlag, Report),
            (SwornToSecrecy, RefusedFlag, ToldTruthFlag, HeldBackFlag, Refused)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Double Agent", 10957, T.Perry, T.Perry, Level);
            mission.Reward(Experience, Credits, new[] { CryogenicShotgun, GrenadeLauncher, IncendiaryNetGun, CryogenicLeechGun });

            mission.Objective(Answer, 12439, 12440, 0, MissionObjectiveState.Incomplete, required: false);
            mission.Objective(Report, 12454, 12455, 1, MissionObjectiveState.Inactive, required: false);
            mission.Objective(Refused, 12457, 12458, 2, MissionObjectiveState.Inactive, required: false);
            mission.Objective(Outcome, 12459, 12460, 3, MissionObjectiveState.Incomplete);   // hidden

            // 2: Perry's questions.
            foreach (var (choice, own, otherA, otherB, opens) in Choices)
            {
                mission.Transition(Answer, choice, choice);
                mission.Conversation(Answer, T.PerryPackage, Variant, choice);
                mission.Action(Answer, 1, MissionActionKind.SetPlayerFlag, playerFlag: own, playerFlagValue: Chosen, transition: choice);
                mission.Action(Answer, 2, MissionActionKind.SetPlayerFlag, playerFlag: otherA, playerFlagValue: NotChosen, transition: choice);
                mission.Action(Answer, 3, MissionActionKind.SetPlayerFlag, playerFlag: otherB, playerFlagValue: NotChosen, transition: choice);
                mission.Action(Answer, 4, MissionActionKind.RevealObjective, targetObjective: opens, transition: choice);
                mission.Action(Answer, 5, MissionActionKind.ActivateObjective, targetObjective: opens, state: MissionObjectiveState.Incomplete,
                    transition: choice);
                if (choice == SwornToSecrecy)
                    mission.Action(Answer, 6, MissionActionKind.SetPlayerFlag, playerFlag: RefusedServerFlag, playerFlagValue: Chosen,
                        transition: choice);
            }

            // 6: the report, in the variant of the flag set.
            foreach (var (transition, flag) in new[] { (1U, HeldBackFlag), (2U, ToldTruthFlag) })
            {
                mission.Transition(Report, transition, transition);
                mission.Conversation(Report, T.PerryPackage, flag, transition);
                mission.Action(Report, 1, MissionActionKind.GrantReward, reward: 1, transition: transition);
            }

            // 7: Perry's answer to the refusal.
            mission.Transition(Refused);
            mission.Conversation(Refused, T.PerryPackage, Variant);

            // 8: completed with 6, failed with 7.
            mission.Transition(Outcome);
            mission.ObjectiveState(Outcome, Report, MissionObjectiveState.Completed);
            mission.Transition(Outcome, 2, 2, MissionObjectiveState.Failed);
            mission.ObjectiveState(Outcome, 2, Refused, MissionObjectiveState.Completed);

            foreach (var objective in new[] { Answer, Report, Refused })
                mission.Indicator(objective, 1, T.PerryAt.X, T.PerryAt.Y, T.PerryAt.Z, MarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1341",
                "Native2 'Answer Perry's questions' 12439/12440, 6 'File your report with Perry.' 12454/12455, 7 'Talk to General " +
                "Perry.' 12457/12458, 8 no desc. pkg1364: 1341,2 choice body12441, 12442 IT, 12443 keylogger, 12444 sworn; 1341,6 " +
                "variant343 12480, 342 12481; 1341,7 15140/12482 (no reward). Texts 10957-10961.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Double_Agent",
                "Giver and reward giver Perry (Tantalus Base); requirement The Human Factor in log or Viral Marketing completed; XP " +
                "blank, 6600 credits; Eclipse Cryogenic Shotgun, Voltrox Grenade Launcher, Teleract Incendiary Net Gun, AccuMax " +
                "Cryogenic Leech Gun. Accepting it fails The Human Factor (its walkthrough).");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssDoubleAgentV1",
                "Level45. Accept fails an open 1333 (scene signal). Choice 1 flag343, 2 flag342 (both open 6, rewarded), 3 flag373 " +
                "and server flag1341001 (opens 7, no reward); hidden 8 completes with 6, fails with 7. 110000XP estimated. Weapons " +
                "11973, 11993, 12125, 12059. Markers on Perry.", 0.3);

            mission.Enable(Scene());

            // The Human Factor: this mission's start fails its open computer objectives.
            var humanFactor = AbyssMissionDataV1.Existing(migration, AbyssHumanFactorV1.MissionId);
            humanFactor.Scenario(HumanFactorClosed, "Double Agent taken: this mission fails", 1);
            foreach (var objective in HumanFactorObjectives)
            {
                humanFactor.Transition(objective, HumanFactorClosed, HumanFactorClosed, MissionObjectiveState.Failed);
                humanFactor.Progress(objective, HumanFactorClosed, MissionProgressEventKind.ScenarioEvent, 1, null, counter: HumanFactorClosed);
            }
        }

        public static uint[] HumanFactorObjectives => new[]
        {
            AbyssHumanFactorV1.HighCommand, AbyssHumanFactorV1.CidHeadquarters, AbyssHumanFactorV1.CharonTent, AbyssHumanFactorV1.IcarusTent
        };

        /// <summary>
        /// Perry's choice on 2; 8 hidden; offered while 1333 is in the log or 1337 is done, and not after a refusal; the start
        /// signals The Human Factor.
        /// </summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { Outcome },
                Requirement = new AllRequirements(new MissionRequirement[]
                {
                    new AnyRequirement(new MissionRequirement[]
                    {
                        new MissionStateRequirement(AbyssHumanFactorV1.MissionId, MissionState.Active, Accepted: true),
                        new MissionStateRequirement(ViralMarketing)
                    }),
                    new NotRequirement(new FlagRequirement(RefusedServerFlag, Chosen))
                }),
                Dialogue = new List<MissionDialogueTopicDefinition>
                {
                    new(Answer, T.PerryPackage, Variant, MissionDialogueKind.Choice,
                        choices: new Dictionary<int, uint> { [1] = HoldBack, [2] = TellTruth, [3] = SwornToSecrecy }),
                    // 6: only the report of the answer given (as Highway Robbery's two reports).
                    new(Report, T.PerryPackage, HeldBackFlag, MissionDialogueKind.Completion, transitionId: 1,
                        requirement: new FlagRequirement(HeldBackFlag, Chosen)),
                    new(Report, T.PerryPackage, ToldTruthFlag, MissionDialogueKind.Completion, transitionId: 2,
                        requirement: new FlagRequirement(ToldTruthFlag, Chosen))
                }
            };
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                Signals = { new SceneMissionSignal(AbyssHumanFactorV1.MissionId, HumanFactorClosed, 1) }
            };
            return scene;
        }

        /// <summary>Viral Marketing (1337, a later set): done, it also offers this mission (TaRapedia).</summary>
        public const uint ViralMarketing = 1337;

        public static void Down(MigrationBuilder migration)
        {
            foreach (var table in new[] { "mission_trigger", "mission_objective_transition" })
                migration.Sql($"DELETE FROM {table} WHERE mission_id = {AbyssHumanFactorV1.MissionId} AND content_revision = " +
                              $"'{AbyssMissionDataV1.Revision}' AND transition_id = {HumanFactorClosed};");
            foreach (var table in new[] { "mission_scenario_step", "mission_scenario" })
                migration.Sql($"DELETE FROM {table} WHERE mission_id = {AbyssHumanFactorV1.MissionId} AND content_revision = " +
                              $"'{AbyssMissionDataV1.Revision}' AND scenario_id = {HumanFactorClosed};");
            AbyssMissionDataV1.Remove(migration, MissionId);
        }
    }
}
