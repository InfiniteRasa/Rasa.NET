using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using V = ThunderheadViddiaNpcsV1;

    /// <summary>
    /// Tracking Anklets (native mission 1225), Ligo Thunderhead: something kills the Viddia's best soldiers; Scientist Irial
    /// gives the player a tracker and wants the tracking anklets every Brann wears, from the bodies of dead Brann soldiers.
    ///
    /// Native: texts 9679-9683 (missionconversation): log "Collect Tracking Anklets for Scientist Irial in Thunderhead", offer
    /// "Recently something out there has been killing even our most best soldiers. ... Every Brann wears tracking device left
    /// over from "The Dark Days". ... I am to be giving you portable tracker that can show you known locations of desired
    /// anklets. ... the more of these anklets you carry.. the more Warden Bots may be attracted to your locations.", turn-in
    /// "Most Excellent! ...", reminder "Time is being too valuable a commodity to be waste. ..."; objective (missionobjective) 1
    /// "Collect Tracking Anklets" 9700/9701 ("use the Anklet Tracker to collect the tracking devices from the bodies of dead
    /// Brann Soldiers"), no counter. No objective conversation. Items class 25250 MisThunderheadItemAnkletTracker "Anklet
    /// Tracker" (template 50709), 25251 MisThunderheadItemTrackingAnklet "Tracking Anklet" (50710). Bodies: the client's
    /// UsableTreasureDispBrannCorpseMaleV01 7928 and FemaleV01 24886 ("Rotting Brann Corpse"; usabledata None: the client sends
    /// 1). Indicator name 148 "Dead Brann Soldier" (missionobjectiveindicatorlanguage).
    ///
    /// Sourced: TaRapedia Tracking Anklets: giver and reward giver Scientist Irial (Viddia Camp); requires Help You to Help Us;
    /// follow-up Bait and Destroy; "Collect 10 Tracking Anklets"; 100,000 XP, 6,450 credits; one of Prodigy Bio Armor Gloves 4,
    /// ChiTech Mech Armor Gloves 4, Dynamo Stealth Armor Gloves 2, Teleract Graviton Armor Helmet 4 (the page's source).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3). Irial gives the Anklet Tracker at the accept (the offer) and takes it and the anklets at the turn-in.
    ///  - Ten personal dead Brann (the client's Brann corpses, male and female in turn; closed 200, opened 201, as the human
    ///    corpses of Ashen's Fallen Soldiers) west of the camp (the World DB has no Brann soldier; the client gives no place):
    ///    each on the client's floor and the navmesh, 50 m and more from every hostile pool (probe of 2026-11-15). One use gives
    ///    one anklet; a hidden objective 2 (server only, 1's texts) counts the ten distinct uses (scene results, counter 1) and
    ///    completes 1, as Fallen Soldiers. The item counter on 1 (n/10). The tracker does not show the bodies one by one: one
    ///    marker over the ten (named 148). No Warden Bots drawn by the anklets (deviation).
    ///  - The items: TaRapedia's names read as kind, slot and version (the icon number), the template of that version in the
    ///    band of level 42 (client entityclass names), as Showing Off: Bio V04 Gloves 46013 (40-44), Mech V04 Gloves 34116
    ///    (40-44), Stealth V02 Gloves 38952 (40-44), Graviton V04 Helmet 25119 (40-44); one to choose.
    /// </summary>
    public static class ThunderheadTrackingAnkletsV1
    {
        public const uint MissionId = 1225;
        public const uint Level = 42;
        public const uint Irial = V.Irial;
        public const uint Collect = 1, Tally = 2;
        public const uint Anklets = 10;
        public const uint Taken = 1;                    // the scenario of the bodies' uses: one scene result per body

        public const uint TrackerTemplate = 50709, TrackerClass = 25250;
        public const uint AnkletTemplate = 50710, AnkletClass = 25251;
        public const string TrackerKey = "viddia-anklet-tracker", AnkletKey = "viddia-tracking-anklet";
        public static readonly uint[] CorpseClasses = { 7928, 24886 };     // UsableTreasureDispBrannCorpseMaleV01, FemaleV01
        public const uint UseArgument = 1;              // usabledata lookup[class][0] is None: the client sends 1
        public const uint ClosedState = 200, OpenedState = 201;     // USE_TD_STATE_CLOSED, USE_TD_STATE_OPENED (ESTIMATE)
        public const uint DeadBrannSoldier = 148;       // missionobjectiveindicatorlanguage "Dead Brann Soldier"

        /// <summary>The ten dead Brann west of the camp (client floor heights).</summary>
        public static readonly ScenePosition[] CorpsesAt =
        {
            new(-70f, 339.36f, -430f), new(-70f, 339.36f, -460f), new(-100f, 343.11f, -470f), new(-110f, 341.61f, -440f),
            new(-140f, 338.11f, -430f), new(-150f, 339.36f, -400f), new(-180f, 340.11f, -430f), new(-170f, 339.11f, -470f),
            new(-160f, 338.61f, -450f), new(-110f, 344.86f, -510f)
        };

        /// <summary>The marker over the bodies: a body near their middle and a radius that takes in all ten.</summary>
        public static readonly (double X, double Y, double Z) FieldAt = (-110, 341.61, -440);
        public const double FieldRadius = 75;

        public const uint Experience = 100000;
        public const uint Credits = 6450;
        public const uint BioGloves = 46013;            // Armor_T3_Bio_V04_UNC_Gloves_40_to_44
        public const uint MechGloves = 34116;           // Armor_T3_Mech_V04_UNC_Gloves_40_to_44
        public const uint StealthGloves = 38952;        // Armor_T3_Stealth_V02_UNC_Gloves_40_to_44
        public const uint GravitonHelmet = 25119;       // Armor_T3_Graviton_V04_UNC_Helmet_40_to_44

        public static string CorpseRole(int index) => $"viddia-dead-brann-{index + 1}";
        public static uint CorpseSequence(int index) => 1 + (uint)index;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Tracking Anklets", 9679, Irial, Irial, Level);
            mission.Reward(Experience, Credits, new[] { BioGloves, MechGloves, StealthGloves, GravitonHelmet });
            mission.Prerequisite(ThunderheadHelpYouToHelpUsV1.MissionId);

            mission.Scenario(Taken, "A Tracking Anklet taken from a dead Brann", (uint)CorpsesAt.Length);

            mission.Objective(Collect, 9700, 9701, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Tally, 9700, 9701, 1, MissionObjectiveState.Incomplete, required: false);      // hidden

            mission.Transition(Tally);
            for (var corpse = 1U; corpse <= CorpsesAt.Length; corpse++)
                mission.Progress(Tally, MissionProgressEventKind.ScenarioEvent, corpse, Anklets, counter: Taken, trigger: corpse);
            mission.Transition(Collect);
            mission.ObjectiveState(Collect, Tally, MissionObjectiveState.Completed);
            mission.Action(Collect, 1, MissionActionKind.GrantReward, reward: 1);
            mission.NamedIndicator(Collect, DeadBrannSoldier, FieldAt.X, FieldAt.Y, FieldAt.Z, FieldRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1225",
                "Native1 'Collect Tracking Anklets' 9700/9701, no counter; no objectiveconversation. Texts 9679-9683 (the portable " +
                "tracker; the anklets from dead Brann). Items class25250 Anklet Tracker (template50709), class25251 Tracking Anklet " +
                "(50710). Corpses 7928, 24886 (arg1). Indicator name 148 'Dead Brann Soldier'.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Tracking_Anklets",
                "Giver/reward giver Scientist Irial (Viddia Camp); requires Help You to Help Us; follow-up Bait and Destroy; Collect " +
                "10 Tracking Anklets; 100000XP, 6450 credits; Prodigy Bio Armor Gloves 4, ChiTech Mech Armor Gloves 4, Dynamo " +
                "Stealth Armor Gloves 2, Teleract Graviton Armor Helmet 4.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadTrackingAnkletsV1",
                "Level42 estimated. The tracker at the accept. Ten personal Brann corpses (7928, 24886; arg1; 200->201) west of the " +
                "camp; one use gives one anklet; hidden 2 counts 10 distinct uses, completes 1; item counter on 1 (n/10); Irial " +
                "takes the anklets and the tracker. No Warden Bots drawn. One marker 148 r75. Items 46013, 34116, 38952, 25119 (the " +
                "version of the icon, band of level 42), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The tracker at the accept; the player's own dead Brann, each searched once for its anklet.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { Tally },
                Items = new()
                {
                    new MissionItemBinding(TrackerKey, TrackerTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove),
                    new MissionItemBinding(AnkletKey, AnkletTemplate, MissionItemScope.AssignmentIssued, Anklets,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove,
                        CounterObjectiveId: Collect)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("irial-gives-the-tracker", MissionId, TrackerKey, TrackerTemplate, 1) }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            for (var index = 0; index < CorpsesAt.Length; index++)
            {
                var role = CorpseRole(index);
                var sequence = CorpseSequence(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, CorpseClasses[index % CorpseClasses.Length],
                    CorpsesAt[index], Orientation: index * 1.9, InitialObjectState: ClosedState,
                    UseAction: new SceneObjectAction(MissionId, Collect, sequence, UseArgument));
                scene.Sequences[0].World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{role}-searched", role, OpenedState),
                        new SetInteractionIntent($"{role}-done", role, false)
                    },
                    Character = { new IssueMissionItemIntent($"{role}-anklet", MissionId, AnkletKey, AnkletTemplate, 1) },
                    Signals = { new SceneMissionSignal(MissionId, Taken, (uint)index + 1) }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
