using System.Collections.Generic;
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
    /// Core of the Problem (native mission 1228), Ligo Thunderhead: the Abomination's core is encrypted; Scientist Irial sends the
    /// player into the Warden Bot facility to decrypt it at a Brann terminal, then to Sigal Nuren or Zupa Yrun.
    ///
    /// Native: texts 9709-9713 (missionconversation): log "Decrypt the Abomination Core at the Brann terminal located deep within
    /// the Warden Bot controlled territory in Ligo Thunderhead.", offer "... The Central Processing Core that you bring to me is
    /// useless. ... I think that is just encrypted. ... Take it you must to inside the Warden Bot facility. Surely there is
    /// terminal that can decrypt the core for us.", turn-in "You bringing me some very distressing news. ... I must think on this
    /// before I decide what need to be done.", 9713; objectives (missionobjective) 1 "Decrypt the Core" 9714/9715, 3 "Return to
    /// Scientist Irial" 9716/9717, 4 "Speak with Sigal Nuren or Zupa Yrun" 17096/17097 ("Bring the decryped core to Sigal
    /// Nuren or Zupa Yrun"), no counters, no objective 2; objective conversation (1228,3) package 1379 (Irial) variant 1, 15443
    /// "... Please to bring it to Sigal Nuren or even Zupa Yrun himself. ..."; none for 4. Items class 25295
    /// MisThunderheadItemEncryptedCore "Encrypted Core" (template 50716), 25296 MisThunderheadItemDencryptedCore "Decrypted
    /// Core" (50717). Marker name 149 "Brann Terminal" (missionobjectiveindicatorlanguage). Names 9188 Nuren, 9189 Yrun.
    ///
    /// Sourced: TaRapedia Core of the Problem: giver Scientist Irial (Viddia Camp), reward from Zupa Yrun; requires Bait and
    /// Destroy; follow-up Rotten to the Core; 240,000 XP, 9,000 credits; walkthrough "Only Zupa would talk." (0.5).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). Receiver Yrun only (TaRapedia's reward giver; "Only Zupa would talk"): a mission has one receiver
    ///    (mission_content_definition.receiver_id) and the client gives 4 no talk, so Nuren's half of 4 is not built (D27).
    ///  - The Encrypted Core at the accept (the Abomination Core Irial took at 1227's turn-in). 1: the player's own Brann terminal
    ///    (the client's console class 24980 UsableTreasureDispBrannConsoleV01, use argument 1, 200 -> 201 as Crucible's Gene
    ///    Machine piles) in the Warden Bot facility's east corridor (the map's Wardenbot corridor statics), past the Warden Bot
    ///    pool at its door (upstream 540001, the client text's "deep within the Warden Bot controlled territory"); its use
    ///    takes the Encrypted Core and gives the Decrypted Core, completes 1 and opens 3.
    ///  - 3: Irial's talk opens 4 (a guide to Yrun, not required: the turn-in at Yrun ends the mission, as Pools' Supply Master)
    ///    and earns the reward; Yrun takes the Decrypted Core at the turn-in (1230 gives it again at its accept).
    ///  - Markers: the terminal under the client's 149 "Brann Terminal" (r10), Irial (r8), Yrun (r8; the receiver).
    /// </summary>
    public static class ThunderheadCoreOfTheProblemV1
    {
        public const uint MissionId = 1228;
        public const uint Level = 42;
        public const uint Irial = V.Irial, Yrun = V.Yrun;
        public const uint Decrypt = 1, ReturnToIrial = 3, SpeakWithYrun = 4;
        public const uint Variant = 1;
        public const uint Decrypted = 1;                // the scenario of the terminal's use

        public const uint EncryptedTemplate = 50716, EncryptedClass = 25295;     // MisThunderheadItemEncryptedCore
        public const uint DecryptedTemplate = 50717, DecryptedClass = 25296;     // MisThunderheadItemDencryptedCore
        public const string EncryptedKey = "encrypted-core", DecryptedKey = "decrypted-core";

        public const uint TerminalClass = 24980;        // UsableTreasureDispBrannConsoleV01
        public const uint UseArgument = 1;              // usabledata lookup[24980][0] is None: the client sends 1
        public const uint ClosedState = 200, OpenedState = 201;
        public const string TerminalRole = "brann-terminal";
        public const uint BrannTerminal = 149;          // missionobjectiveindicatorlanguage "Brann Terminal"
        public static readonly ScenePosition TerminalAt = new(-785f, 411.4f, -558f);
        public const double TerminalMarkerRadius = 10, NpcMarkerRadius = 8;

        public const uint Experience = 240000;
        public const uint Credits = 9000;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Core of the Problem", 9709, Irial, Yrun, Level);
            mission.Reward(Experience, Credits, new uint[0]);
            mission.Prerequisite(ThunderheadBaitAndDestroyV1.MissionId);
            mission.Scenario(Decrypted, "The core decrypted at the Brann terminal", 1);

            mission.Objective(Decrypt, 9714, 9715, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReturnToIrial, 9716, 9717, 1, MissionObjectiveState.Inactive);
            mission.Objective(SpeakWithYrun, 17096, 17097, 2, MissionObjectiveState.Inactive, required: false);

            mission.Transition(Decrypt);
            mission.Progress(Decrypt, MissionProgressEventKind.ScenarioEvent, 1, null, counter: Decrypted);
            mission.Action(Decrypt, 1, MissionActionKind.RevealObjective, targetObjective: ReturnToIrial);
            mission.Action(Decrypt, 2, MissionActionKind.ActivateObjective, targetObjective: ReturnToIrial, state: MissionObjectiveState.Incomplete);
            mission.NamedIndicator(Decrypt, BrannTerminal, TerminalAt.X, TerminalAt.Y, TerminalAt.Z, TerminalMarkerRadius);

            mission.Transition(ReturnToIrial);
            mission.Conversation(ReturnToIrial, V.IrialPackage, Variant);
            mission.Action(ReturnToIrial, 1, MissionActionKind.RevealObjective, targetObjective: SpeakWithYrun);
            mission.Action(ReturnToIrial, 2, MissionActionKind.ActivateObjective, targetObjective: SpeakWithYrun, state: MissionObjectiveState.Incomplete);
            mission.Action(ReturnToIrial, 3, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(ReturnToIrial, 1, V.IrialAt.X, V.IrialAt.Y, V.IrialAt.Z, NpcMarkerRadius);
            mission.Indicator(SpeakWithYrun, 2, C.YrunNow.X, C.YrunNow.Y, C.YrunNow.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1228",
                "Native1 'Decrypt the Core' 9714/9715, 3 'Return to Scientist Irial' 9716/9717, 4 'Speak with Sigal Nuren or Zupa " +
                "Yrun' 17096/17097, no counters, no objective 2; objectiveconversation 1228,3 pkg1379 15443; none for 4. Texts " +
                "9709-9713. Items class25295 Encrypted Core (template50716), class25296 Decrypted Core (50717). Terminal 24980 (arg1). " +
                "Indicator name 149 'Brann Terminal'. Names 9188 Nuren, 9189 Yrun.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Core_of_the_Problem",
                "Giver Scientist Irial (Viddia Camp), reward from Zupa Yrun; requires Bait and Destroy; follow-up Rotten to the Core; " +
                "240000XP, 9000 credits; 'Only Zupa would talk.'");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadCoreOfTheProblemV1",
                "Level42 estimated. Receiver Yrun only (one receiver; no client talk for 4). The Encrypted Core at the accept; one " +
                "personal terminal 24980 (arg1, 200->201) at (-785, 411.4, -558) in the Warden Bot facility's east corridor, past " +
                "upstream pool 540001 at its door; its use swaps the cores and opens 3; Irial's talk opens 4 (guide) and earns the " +
                "reward; Yrun takes the Decrypted Core. Markers 149 r10, Irial r8, Yrun r8.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The Encrypted Core at the accept; the player's own terminal in the facility, used once.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Items = new()
                {
                    new MissionItemBinding(EncryptedKey, EncryptedTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove),
                    new MissionItemBinding(DecryptedKey, DecryptedTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("irial-gives-the-encrypted-core", MissionId, EncryptedKey, EncryptedTemplate, 1) }
            };
            scene.Actors[TerminalRole] = new SceneActorDefinition(TerminalRole, SceneActorKind.Object, TerminalClass, TerminalAt,
                Orientation: 0, InitialObjectState: ClosedState, UseAction: new SceneObjectAction(MissionId, Decrypt, 1, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{TerminalRole}", TerminalRole) } };
            scene.Sequences[1] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("terminal-decrypts", TerminalRole, OpenedState),
                    new SetInteractionIntent($"close-{TerminalRole}", TerminalRole, false)
                },
                Character =
                {
                    new ConsumeMissionItemIntent("terminal-takes-the-encrypted-core", MissionId, EncryptedKey, 1, MissionItemScope.AssignmentIssued),
                    new IssueMissionItemIntent("terminal-gives-the-decrypted-core", MissionId, DecryptedKey, DecryptedTemplate, 1)
                },
                Signals = { new SceneMissionSignal(MissionId, Decrypted, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
