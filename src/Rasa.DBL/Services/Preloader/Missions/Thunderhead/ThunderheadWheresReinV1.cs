using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;
    using C = ThunderheadViddiaChainNpcsV1;

    /// <summary>
    /// Where's Rein? (native mission 1233), Ligo Thunderhead: Zupar Dyro at the Larai Syndicate Camp lost Enforcer Rein on an
    /// escort for the Viddia scientists; the player asks at Viddia and finds Rein's anklet on the Warden Abomination.
    ///
    /// Native: texts 9815-9819 (missionconversation): log "Discover what happened to Enforcer Rein for Zupa Dyro at Larai
    /// outpost.", offer "I have missing Enforcer ... You find out what happened, he was one of my best. Perhaps Brann at Viddia
    /// Outpost know something.", turn-in "Damning Bane! They're sick species to turn Brann into robotic monsters ...", 9819 "You
    /// discovering information about Enforcer Rein?"; objectives (missionobjective) 1 "Locate Enforcer Rein" 9822/9823 ("Locate
    /// Enforcer Rein's Tracking Anklet"), 2 "Zupa Yrun" 9824/9825, 3 "Sigal Nuren" 9827/9828, 4 "Scientist Irial" 9830/9831, 5
    /// "Return to Zupa Dyro" 18514/18515 ("Return to Zupa Dyro with missing anklet"), no counters; objective conversations
    /// (1233,2) package 1378 (Yrun) 9826, (1233,3) 1377 (Nuren) 9829, (1233,4) 1379 (Irial) 9832 "I am remembering this Rein.
    /// ... He always like to chat about Warden Bots. ... Perhaps they got to him first no?", (1233,5) 1380 (Dyro) 18516 "This
    /// anklet you bring me come from Warden Bot monstrosity? This most disturbing!", all variant 1. Item class 25318
    /// MisThunderheadItemReinsAnklet "Enforcer Rein's Tracking Anklet" (template 97390). Names 9191 Dyro, 6770 Warden Abomination.
    ///
    /// Sourced: TaRapedia Where's Rein? (stub): giver Zupa Dyro (Larai Camp); requires none (0.5). No reward source.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); no prerequisite (TaRapedia). Receiver Dyro (5's talk; the turn-in text is his). Enforcer Rein himself is
    ///    not built: the client gives him no name or place and the texts make him the Abomination.
    ///  - 1-4 open at the accept, in any order: 1 the anklet a mission drop of the Abomination (ThunderheadViddiaChainNpcsV1,
    ///    100 % while 1 is open; the killer's on the open map, as 1227's core), done when held; 2-4 the three talks at Viddia. A
    ///    hidden 6 (server only, the texts of 1) counts the four done (each one's StartScenario signals its own result, as
    ///    Tracking Anklets' tally) and opens 5. 5: Dyro's talk earns the reward; Dyro takes the anklet at the turn-in.
    ///  - Markers: the Abomination (r30), Yrun, Nuren, Irial, Dyro (r8).
    ///  - The reward (no source): 100,000 XP and 6,450 credits (Bait and Destroy's), no items.
    /// </summary>
    public static class ThunderheadWheresReinV1
    {
        public const uint MissionId = 1233;
        public const uint Level = 42;
        public const uint Dyro = C.Dyro;
        public const uint Locate = 1, AskYrun = 2, AskNuren = 3, AskIrial = 4, ReturnToDyro = 5, Tally = 6;
        public const uint Variant = 1;
        public const uint Asked = 1;                    // the scenario of the four done (one result each)
        public static readonly uint[] Clues = { Locate, AskYrun, AskNuren, AskIrial };

        public const uint AnkletTemplate = 97390, AnkletClass = 25318;   // MisThunderheadItemReinsAnklet
        public const string AnkletKey = "reins-anklet";
        public const int AnkletChance = 100;
        public const double AbominationMarkerRadius = 30, NpcMarkerRadius = 8;

        public const uint Experience = 100000;          // ESTIMATE, no source
        public const uint Credits = 6450;               // ESTIMATE, no source

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Where's Rein?", 9815, Dyro, Dyro, Level);
            mission.Reward(Experience, Credits, new uint[0]);
            mission.Scenario(Asked, "A clue to Rein: the anklet or a talk at Viddia", (uint)Clues.Length);
            foreach (var clue in Clues)
                mission.Scenario(Sequence(clue), $"Clue {clue} found: its result of the tally", 0);

            mission.Objective(Locate, 9822, 9823, 0, MissionObjectiveState.Incomplete);
            mission.Objective(AskYrun, 9824, 9825, 1, MissionObjectiveState.Incomplete);
            mission.Objective(AskNuren, 9827, 9828, 2, MissionObjectiveState.Incomplete);
            mission.Objective(AskIrial, 9830, 9831, 3, MissionObjectiveState.Incomplete);
            mission.Objective(ReturnToDyro, 18514, 18515, 4, MissionObjectiveState.Inactive);
            mission.Objective(Tally, 9822, 9823, 5, MissionObjectiveState.Incomplete, required: false);     // hidden

            mission.Transition(Locate);
            mission.Progress(Locate, MissionProgressEventKind.ItemAcquired, AnkletClass, 1);
            mission.Action(Locate, 1, MissionActionKind.StartScenario, scenario: Sequence(Locate));
            mission.Indicator(Locate, 1, C.AbominationAt.X, C.AbominationAt.Y, C.AbominationAt.Z, AbominationMarkerRadius);

            foreach (var (objective, package, at) in new[]
            {
                (AskYrun, C.YrunPackage, C.YrunNow), (AskNuren, C.NurenPackage, C.NurenAt), (AskIrial, V.IrialPackage, V.IrialAt)
            })
            {
                mission.Transition(objective);
                mission.Conversation(objective, package, Variant);
                mission.Action(objective, 1, MissionActionKind.StartScenario, scenario: Sequence(objective));
                mission.Indicator(objective, objective, at.X, at.Y, at.Z, NpcMarkerRadius);
            }

            mission.Transition(Tally);
            foreach (var clue in Clues)
                mission.Progress(Tally, MissionProgressEventKind.ScenarioEvent, clue, (uint)Clues.Length, counter: Asked, trigger: clue);
            mission.Action(Tally, 1, MissionActionKind.RevealObjective, targetObjective: ReturnToDyro);
            mission.Action(Tally, 2, MissionActionKind.ActivateObjective, targetObjective: ReturnToDyro, state: MissionObjectiveState.Incomplete);

            mission.Transition(ReturnToDyro);
            mission.Conversation(ReturnToDyro, C.DyroPackage, Variant);
            mission.Action(ReturnToDyro, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReturnToDyro, 5, C.DyroAt.X, C.DyroAt.Y, C.DyroAt.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1233",
                "Native1 'Locate Enforcer Rein' 9822/9823, 2 'Zupa Yrun' 9824/9825, 3 'Sigal Nuren' 9827/9828, 4 'Scientist Irial' " +
                "9830/9831, 5 'Return to Zupa Dyro' 18514/18515, no counters; objectiveconversation 1233,2 pkg1378 9826, 1233,3 " +
                "pkg1377 9829, 1233,4 pkg1379 9832, 1233,5 pkg1380 18516. Texts 9815-9819. Item class25318 Enforcer Rein's Tracking " +
                "Anklet (template97390). Names 9191 Dyro, 6770 Warden Abomination.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Where%27s_Rein%3F",
                "Stub: giver Zupa Dyro (Larai Camp); requires none. No reward source.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadWheresReinV1",
                "Level42 estimated; no prerequisite. 1-4 at the accept in any order: the anklet a 100% drop of the Abomination 800010 " +
                "(the killer's on the open map), the talks at Yrun, Nuren, Irial; hidden 6 counts the four, opens 5; Dyro's talk " +
                "earns the reward, he takes the anklet. Markers Abomination r30, NPCs r8. Reward 100000XP, 6450 credits estimated, " +
                "no items. Rein not built.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The scene sequence (and scenario) a clue's objective starts: its own result of the tally.</summary>
        public static uint Sequence(uint clue) => 10 + clue;

        /// <summary>The anklet's drop; the hidden tally; each clue's signal.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { Tally },
                ExistingFactObjectiveIds = new() { Locate },
                Items = new()
                {
                    new MissionItemBinding(AnkletKey, AnkletTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: 1,
                        Drop: new MissionItemDropDefinition(new[] { C.Abomination }, Locate, ThunderheadMissionDataV1.MapContextId, AnkletChance, 1))
                }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            foreach (var clue in Clues)
                scene.Sequences[Sequence(clue)] = new SceneSequenceDefinition { Signals = { new SceneMissionSignal(MissionId, Asked, clue) } };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
