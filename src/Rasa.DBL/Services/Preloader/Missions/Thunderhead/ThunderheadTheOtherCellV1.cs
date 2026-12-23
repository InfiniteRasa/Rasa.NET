using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Q = ThunderheadQuassoNpcsV1;

    /// <summary>
    /// The Other Cell (native mission 1454), Quasso Station (squad instance 2105) to Ligo Thunderhead: a dying Forean in the
    /// station's prison asks what the player will do; the Bane computer by the cells holds what was done to the Forean and the
    /// humans; its data device goes to Communications Officer Andrews.
    ///
    /// Native: texts 12944-12948 (missionconversation; 12948 "none"): title "The Other Cell", log 12945 "Look for the research the
    /// Bane have done on the Forean prisoners in Quasso Station.", offer 12946 ("Another one? Another one to not save us. ... Locked
    /// away here as they watched from there. ..."), turn-in 12947 ("Thank you for bringing this to our attention. ..."). Objectives
    /// (missionobjective) 1 "Find out what was done." 12949/12950 ("Find out what was done to the Forean and Humans in the Quasso
    /// Station Prison."), 2 "Take the Data Device to Andrews." 12951/12952 ("Take the data device recovered from the bane computer
    /// to Communications Officer Andrews in Thunderhead."); objective conversation (1454,2) package 1647 (Andrews) variant 1, 12953
    /// ("There is evidence of Eloh DNA in here."). Indicator name 206 "Quasso Station Prison". Name 9729 Dying Forean Prisoner.
    ///
    /// Sourced: TaRapedia The Other Cell (0.5): 60,000 XP, 6,750 credits; one of 3 Class IX EMP Grenade, 1 Res Trauma Kit, 3
    /// Concussion Grenade, 6 Basic Med Pack.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44, no prerequisite; giver the Dying Forean Prisoner (ThunderheadQuassoNpcsV1 800033, in the prison chunnel
    ///    ArchBaneIndustrialChunnelStraight02Prison32mV03), receiver Andrews (800031, Thunderhead Base). Bound to the squad's copy.
    ///  - 1: the member's own Bane keyboard (20631 UsableStatelessBaneConsoleKeyboard, as Bane Battle Plans', state 44, argument 1)
    ///    6 m from the prisoner: its use gives the data device. The client has no item for 1454: a Bane Datapad (class 21061,
    ///    template 42418) stands for it (AssignmentIssued, gone at an abandon).
    ///  - 2: Andrews' talk takes the device; the reward; the turn-in at Andrews.
    ///  - Markers: 1 206 on the keyboard; 2 Andrews (Thunderhead).
    ///  - The items by TaRapedia's names and counts, Class IX: EMP Grenade 111030, Res Trauma Kit 47601, Concussion Grenade
    ///    111020, Basic Med Pack 45066; one to choose.
    /// </summary>
    public static class ThunderheadTheOtherCellV1
    {
        public const uint MissionId = 1454;
        public const uint Level = 44;
        public const uint Quasso = Q.Quasso;
        public const uint Variant = 1;
        public const uint FindOut = 1, TakeToAndrews = 2;
        public const uint DataTaken = 1;
        public const uint KeyboardSequence = 1;

        public const uint DataTemplate = 42418, DataClass = 21061;     // Bane Datapad (no 1454 item in the client)
        public const string DataKey = "quasso-prison-data-device";
        public const uint KeyboardClass = 20631;        // UsableStatelessBaneConsoleKeyboard
        public const uint KeyboardState = 44, UseArgument = 1;
        public const string KeyboardRole = "quasso-prison-keyboard";
        public const uint PrisonMarker = 206;           // missionobjectiveindicatorlanguage "Quasso Station Prison"
        /// <summary>The keyboard 6 m south of the prisoner in the prison chunnel (probe 2026-11-15: seen from all four sides).</summary>
        public static readonly ScenePosition KeyboardAt = new(-479.2f, -47.23f, 166f);
        public const double ObjectMarkerRadius = 8, NpcMarkerRadius = 8;

        public const uint Experience = 60000;
        public const uint Credits = 6750;
        public const uint EmpGrenade = 111030, EmpGrenades = 3;                // Class IX EMP Grenade
        public const uint ResTraumaKit = 47601, ResTraumaKits = 1;             // Class IX Res Trauma Kit
        public const uint ConcussionGrenade = 111020, ConcussionGrenades = 3;  // Class IX Concussion Grenade
        public const uint BasicMedPack = 45066, BasicMedPacks = 6;             // Class IX Basic Med Pack

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "The Other Cell", 12944, Q.Prisoner, Q.Andrews, Level);
            mission.Reward(Experience, Credits,
                new[] { (EmpGrenade, EmpGrenades), (ResTraumaKit, ResTraumaKits), (ConcussionGrenade, ConcussionGrenades), (BasicMedPack, BasicMedPacks) },
                new (uint, uint)[0]);
            mission.Scenario(DataTaken, "The data device taken from the prison computer", 1);

            mission.Objective(FindOut, 12949, 12950, 0, MissionObjectiveState.Incomplete);
            mission.Objective(TakeToAndrews, 12951, 12952, 1, MissionObjectiveState.Inactive);

            mission.Transition(FindOut);
            mission.Progress(FindOut, MissionProgressEventKind.ScenarioEvent, 1, null, counter: DataTaken);
            mission.Action(FindOut, 1, MissionActionKind.IssueMissionItem,
                itemIntent: new IssueMissionItemIntent("prison-computer-gives-the-data", MissionId, DataKey, DataTemplate, 1));
            ThunderheadBugEmV1.Open(mission, FindOut, 2, TakeToAndrews);

            mission.Transition(TakeToAndrews);
            mission.Conversation(TakeToAndrews, Q.AndrewsPackage, Variant);
            mission.Action(TakeToAndrews, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("andrews-takes-the-data", MissionId, DataKey, 1, MissionItemScope.AssignmentIssued));
            mission.Action(TakeToAndrews, 2, MissionActionKind.GrantReward, reward: 1);

            var andrews = Q.AndrewsAt;
            mission.NamedIndicator(FindOut, PrisonMarker, KeyboardAt.X, KeyboardAt.Y, KeyboardAt.Z, ObjectMarkerRadius, Quasso);
            mission.Indicator(TakeToAndrews, 1, andrews.X, andrews.Y, andrews.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1454",
                "Native1 'Find out what was done.' 12949/12950, 2 'Take the Data Device to Andrews.' 12951/12952, no counters; " +
                "objectiveconversation 1454,2 pkg1647 12953. Texts 12944-12948. No item class for 1454. Indicator name 206 Quasso " +
                "Station Prison. Name 9729 Dying Forean Prisoner.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/The_Other_Cell",
                "60000XP, 6750 credits; 3 Class IX EMP Grenade, 1 Res Trauma Kit, 3 Concussion Grenade, 6 Basic Med Pack (one to " +
                "choose).");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadTheOtherCellV1",
                "Level44, no prerequisite; giver the Dying Forean Prisoner 800033 (prison chunnel), receiver Andrews 800031 (pkg1647); " +
                "bound to the squad's copy of 2105. 1 the member's own keyboard 20631 (44, arg1) 6 m from him gives a Bane Datapad " +
                "42418 (no 1454 item in the client); 2 Andrews takes it. Markers 206, Andrews.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own prison keyboard, in the squad's copy.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso,
                Items = new()
                {
                    new MissionItemBinding(DataKey, DataTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                }
            };
            scene.Actors[KeyboardRole] = new SceneActorDefinition(KeyboardRole, SceneActorKind.Object, KeyboardClass, KeyboardAt,
                InitialObjectState: KeyboardState, UseAction: new SceneObjectAction(MissionId, FindOut, KeyboardSequence, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{KeyboardRole}", KeyboardRole) } };
            scene.Sequences[KeyboardSequence] = new SceneSequenceDefinition
            {
                World = { new SetInteractionIntent("prison-keyboard-done", KeyboardRole, false) },
                Signals = { new SceneMissionSignal(MissionId, DataTaken, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
