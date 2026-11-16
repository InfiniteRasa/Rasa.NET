using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using S = Plateau.PlateauSilentButDeadlyV1;

    /// <summary>
    /// Taking the Pills (native mission 1886), Ligo Thunderhead: Field Sgt. Barnes at the Eastern Rim control point sends the player
    /// into the Bane pillboxes for their troop deployment data: first the one west of the control point in Sector Alpha, then four
    /// more.
    ///
    /// Native: texts 19299-19303 (missionconversation): log "Field Sgt Barnes from the Eastern Rim Control Point on Thunderhead wants
    /// you to retrieve Bane Troop Deployment Data from a Bane Pillbox.", offer "... the Bane can access their deployment data from
    /// their smaller pillbox fortifications. One of those pillboxes is nearby to the west of our location in Sector Alpha. ... You
    /// may need to retrieve some sort of key or pass-card to gain access from the terminal. Your best bet is to take them from the
    /// guards from inside the pillbox. ...", turn-in "Amazing job getting all of the data. ...", 19303 "none"; objectives
    /// (missionobjective) 1 "Steal Bane Deployment Data" 19717/19718, 2 "Return to Field Sgt Barnes" 19719/19720, 3-6 "Steal Foxtrot
    /// / Golf / Hotel / Lima Sector Deployment Data" 19722/19723, 19724/19725, 19726/19727, 19728/19729, 7 "KeyTracker"
    /// 19730/19731; no counters. Objective conversation 1886,2 package 2363 (Barnes, the World DB's npc_package of 510043) variant
    /// 1, text 19721 "... There's four other pillboxes that we're going to need data from. Keep the data that you've collected until
    /// we can package them together. ...". Items: classes 28682-28686 "Bane Deployment Data Alpha" .. "Lima" (templates
    /// 121298-121302), 28688-28692 the pillbox keys Alpha .. Lima (MisThunderheadItemPillboxkey*, templates 121303-121307). Usable
    /// names 290-294 "Sector Alpha Data" .. "Sector Lima Data" (usablenameoverridelanguage); marker names 398-402 "Pillbox Alpha" ..
    /// "Pillbox Lima", 360 "Bane Deployment Data Console" (missionobjectiveindicatorlanguage). Name 10319 Barnes.
    ///
    /// Sourced: TaRapedia Control Point: Eastern Rim mission list (0.5): giver Field Sgt Barnes. PlayTR EU / RGTR patch notes of
    /// January 2008 (0.5): "New mission: Taking the Pills". No reward source. The client map's Bane pillboxes (6362
    /// ArchBaneOutpostPillbox): (422, 383, 123), 268 m west of the control point (Sector Alpha), and (165, 430, 542), (99.4, 429,
    /// 507.7), (48, 403.6, 490), (-73, 407.3, 469), (-253, 392.4, 427), (-511, 396.3, 386).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); no prerequisite. Reward 90000 XP, 6150 credits, no items (no source; as D17).
    ///  - The pillboxes: Alpha the one west of the control point; Foxtrot, Golf, Hotel, Lima the next four going west by the walk
    ///    (165, 542), (99.4, 507.7), (48, 490), (-253, 427) (not (-73, 469): upstream's Thrax pool 531702 stands 6 m off its door
    ///    side). The client gives no place for the sectors. A pillbox is a low bunker (the client floor's ceiling 1.4 m inside its
    ///    middle; the navmesh runs over its roof): its console stands on the ground beside it (Console), not inside.
    ///  - Each pillbox: walking into GuardRadius of its console brings its guard (a personal Thrax Soldier, the World DB's
    ///    Thunderhead row 531101, hostile, at the player); the guard's death gives the pillbox's key (the client's key item, at the
    ///    defeat: no corpse loot for a scene creature). The console is the player's own Bane console (7468, use argument 1, 55 to
    ///    56) under the client's name, locked to the key (KeyItemTemplateId): its use takes the key, gives the sector's data, turns
    ///    the console and closes it, and completes the sector's objective. Hidden server-only 8-12 (the guards' areas; 7's texts).
    ///  - 1 open at the accept; 1 done opens 2; Barnes' talk (19721) opens 3-6 and their guards' areas, any order. All five data
    ///    go at the turn-in (the client: "Keep the data ... until we can package them together"). 7 "KeyTracker" (no body text) left
    ///    out (D5). Upstream's mortars on the Alpha and Lima pillboxes (592270, 592260) are their pillbox's own (documented break).
    ///  - Markers: 398-402 on each console, one on Barnes for 2.
    /// </summary>
    public static class ThunderheadTakingThePillsV1
    {
        public const uint MissionId = 1886;
        public const uint Level = 42;
        public const uint Barnes = 510043, BarnesPackage = 2363, Variant = 1;
        public static readonly (double X, double Y, double Z) BarnesAt = (678, 369.85, 201.2);
        public const uint Alpha = 1, ReturnToBarnes = 2, Foxtrot = 3, Golf = 4, Hotel = 5, Lima = 6;
        public const uint Stolen = 20;                  // the scenario of the consoles: one scene result per console
        public const double GuardRadius = 20, MarkerRadius = 10, NpcMarkerRadius = 8;

        public const uint ConsoleClass = S.ConsoleClass;                // UsableTwoStateBaneConsoleSwitchV01
        public const uint ReadyState = S.ConsoleReadyState, UsedState = S.ConsoleSetState;
        public const uint UseArgument = 1;              // usabledata lookup[7468][0]: 1
        public const uint Guard = 531101;               // Thrax Soldier - Thunderhead (World DB)

        /// <summary>
        /// The five pillboxes: sector objective, hidden guard objective, the guard area's id, the data's template and class, the
        /// key's template and class, the console's client name, the marker's client name, the console, the guard (probe 2026-11-15:
        /// both on the navmesh and the client floor within 0.3 m, nothing over them).
        /// </summary>
        public static readonly (string Sector, uint Objective, uint GuardObjective, uint Area, uint DataTemplate, uint DataClass,
            uint KeyTemplate, uint KeyClass, uint UseName, uint MarkerName, ScenePosition Console, ScenePosition GuardAt)[] Pillboxes =
        {
            ("Alpha", Alpha, 8, 1, 121298, 28682, 121303, 28688, 290, 398, new(412f, 384.14f, 123f), new(408.4f, 383.8f, 126.7f)),
            ("Foxtrot", Foxtrot, 9, 2, 121299, 28683, 121304, 28689, 291, 399, new(157.9f, 431.13f, 549.1f), new(151.6f, 430.2f, 548.7f)),
            ("Golf", Golf, 10, 3, 121300, 28684, 121305, 28690, 292, 400, new(102.4f, 430.2f, 518.7f), new(105.6f, 430f, 521.1f)),
            ("Hotel", Hotel, 11, 4, 121301, 28685, 121306, 28691, 293, 401, new(55.1f, 404.8f, 497.1f), new(52.8f, 405.8f, 505.1f)),
            ("Lima", Lima, 12, 5, 121302, 28686, 121307, 28692, 294, 402, new(-253f, 393.6f, 437f), new(-247.6f, 393.6f, 441.5f))
        };

        public const uint Experience = 90000;
        public const uint Credits = 6150;

        public static string DataKey(string sector) => $"deployment-data-{sector.ToLowerInvariant()}";
        public static string KeyKey(string sector) => $"pillbox-key-{sector.ToLowerInvariant()}";
        public static string ConsoleRole(string sector) => $"data-console-{sector.ToLowerInvariant()}";
        public static string GuardRole(string sector) => $"pillbox-guard-{sector.ToLowerInvariant()}";
        /// <summary>The scene sequences of pillbox <paramref name="index"/> (0-4): its console's use, its guard's coming, its guard's death.</summary>
        public static uint UseSequence(int index) => 1 + (uint)index;
        public static uint GuardSequence(int index) => 21 + (uint)index;
        public static uint DefeatSequence(int index) => 31 + (uint)index;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Taking the Pills", 19299, Barnes, Barnes, Level);
            mission.Reward(Experience, Credits, new uint[0]);
            mission.Scenario(Stolen, "A pillbox's deployment data stolen", (uint)Pillboxes.Length);
            for (var index = 0; index < Pillboxes.Length; index++)
                mission.Scenario(GuardSequence(index), $"Pillbox {Pillboxes[index].Sector}: its guard comes", 0);

            // Ordinal = the client's objective number less one (the set 4 follow-up); the hidden guard objectives after 7.
            mission.Objective(Alpha, 19717, 19718, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReturnToBarnes, 19719, 19720, 1, MissionObjectiveState.Inactive);
            mission.Objective(Foxtrot, 19722, 19723, 2, MissionObjectiveState.Inactive);
            mission.Objective(Golf, 19724, 19725, 3, MissionObjectiveState.Inactive);
            mission.Objective(Hotel, 19726, 19727, 4, MissionObjectiveState.Inactive);
            mission.Objective(Lima, 19728, 19729, 5, MissionObjectiveState.Inactive);

            for (var index = 0; index < Pillboxes.Length; index++)
            {
                var pillbox = Pillboxes[index];
                var at = pillbox.Console;
                mission.Objective(pillbox.GuardObjective, 19730, 19731, 7 + (uint)index,
                    index == 0 ? MissionObjectiveState.Incomplete : MissionObjectiveState.Inactive, required: false);   // hidden, server only
                mission.Area(pillbox.Area, ThunderheadMissionDataV1.MapContextId, at.X, at.Y, at.Z, GuardRadius);
                mission.Transition(pillbox.GuardObjective);
                mission.EnterArea(pillbox.GuardObjective, pillbox.Area);
                mission.Action(pillbox.GuardObjective, 1, MissionActionKind.StartScenario, scenario: GuardSequence(index));

                mission.Transition(pillbox.Objective);
                mission.Progress(pillbox.Objective, MissionProgressEventKind.ScenarioEvent, (uint)index + 1, null, counter: Stolen);
                mission.NamedIndicator(pillbox.Objective, pillbox.MarkerName, at.X, at.Y, at.Z, MarkerRadius);
            }
            Open(mission, Alpha, 1, ReturnToBarnes);
            mission.Action(Alpha, 3, MissionActionKind.GrantReward, reward: 1);

            mission.Transition(ReturnToBarnes);
            mission.Conversation(ReturnToBarnes, BarnesPackage, Variant);
            var action = 1U;
            for (var index = 1; index < Pillboxes.Length; index++)
            {
                Open(mission, ReturnToBarnes, action, Pillboxes[index].Objective);
                action += 2;
                Open(mission, ReturnToBarnes, action, Pillboxes[index].GuardObjective);
                action += 2;
            }
            mission.Indicator(ReturnToBarnes, 1, BarnesAt.X, BarnesAt.Y, BarnesAt.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1886",
                "Native1 'Steal Bane Deployment Data' 19717/19718, 2 'Return to Field Sgt Barnes' 19719/19720, 3-6 'Steal Foxtrot/" +
                "Golf/Hotel/Lima Sector Deployment Data' 19722-19729, 7 'KeyTracker' 19730/19731; objectiveconversation 1886,2 " +
                "pkg2363 19721. Texts 19299-19303. Items 28682-28686 data (121298-121302), 28688-28692 keys (121303-121307). " +
                "Usable names 290-294, indicator names 398-402, 360. Name 10319 Barnes.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Control_Point:_Eastern_Rim_mission_list",
                "Giver Field Sgt Barnes (Control Point: Eastern Rim). Patch notes January 2008: new mission. No reward source.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadTakingThePillsV1",
                "Level42, 90000XP, 6150 credits, no items estimated. Pillboxes Alpha (422,123), Foxtrot (165,542), Golf (99.4,507.7), " +
                "Hotel (48,490), Lima (-253,427): the client map's 6362 pillboxes. At each: 20 m from its console a personal Thrax " +
                "Soldier 531101 comes; its death gives the key; the player's own console 7468 (arg1, 55->56, the client's name) " +
                "locked to the key takes it, gives the data, completes the sector. 1 opens 2 (Barnes' 19721), 2 opens 3-6 and their " +
                "guards; hidden 8-12. 7 left out. Markers 398-402, Barnes.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The five consoles from the accept, each locked to its key; each guard at its area; the keys and the data.</summary>
        public static MissionSceneDefinition Scene() => Scene(Pillboxes.Select(pillbox => pillbox.Console).ToArray());

        /// <summary>
        /// The scene with the consoles at <paramref name="consoles"/> (one a pillbox, in Pillboxes' order): set 5's places, or
        /// the set 6 follow-up's (to-fix row 25, ThunderheadSet6FollowUpV1).
        /// </summary>
        public static MissionSceneDefinition Scene(ScenePosition[] consoles)
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                HiddenObjectiveIds = new(),
                DefeatSequences = new(),
                Items = new()
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            for (var index = 0; index < Pillboxes.Length; index++)
            {
                var pillbox = Pillboxes[index];
                var console = ConsoleRole(pillbox.Sector);
                var guard = GuardRole(pillbox.Sector);
                scene.HiddenObjectiveIds.Add(pillbox.GuardObjective);
                scene.Items.Add(new MissionItemBinding(KeyKey(pillbox.Sector), pillbox.KeyTemplate, MissionItemScope.AssignmentIssued, 1,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove));
                scene.Items.Add(new MissionItemBinding(DataKey(pillbox.Sector), pillbox.DataTemplate, MissionItemScope.AssignmentIssued, 1,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove,
                    CounterObjectiveId: pillbox.Objective));

                scene.Actors[console] = new SceneActorDefinition(console, SceneActorKind.Object, ConsoleClass, consoles[index],
                    InitialObjectState: ReadyState, NameOverrideId: pillbox.UseName,
                    UseAction: new SceneObjectAction(MissionId, pillbox.Objective, UseSequence(index), UseArgument), KeyItemTemplateId: pillbox.KeyTemplate);
                scene.Sequences[0].World.Add(new EnsureActorIntent($"create-{console}", console));
                scene.Sequences[UseSequence(index)] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{console}-used", console, UsedState),
                        new SetInteractionIntent($"{console}-closed", console, false)
                    },
                    Character =
                    {
                        new ConsumeMissionItemIntent($"{console}-takes-the-key", MissionId, KeyKey(pillbox.Sector), 1, MissionItemScope.AssignmentIssued),
                        new IssueMissionItemIntent($"{console}-gives-the-data", MissionId, DataKey(pillbox.Sector), pillbox.DataTemplate, 1)
                    },
                    Signals = { new SceneMissionSignal(MissionId, Stolen, (uint)index + 1) }
                };

                scene.Actors[guard] = new SceneActorDefinition(guard, SceneActorKind.Creature, Guard, pillbox.GuardAt,
                    GameplayPolicy: S.Hostile());
                scene.Sequences[GuardSequence(index)] = new SceneSequenceDefinition
                {
                    World = { new EnsureActorIntent($"{guard}-comes", guard), QuestSceneIntents.Attack($"{guard}-attacks", guard) }
                };
                scene.DefeatSequences[guard] = DefeatSequence(index);
                scene.Sequences[DefeatSequence(index)] = new SceneSequenceDefinition
                {
                    Character = { new IssueMissionItemIntent($"{guard}-drops-the-key", MissionId, KeyKey(pillbox.Sector), pillbox.KeyTemplate, 1) }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);

        /// <summary>The objective's action <paramref name="action"/> reveals and opens <paramref name="next"/>.</summary>
        private static void Open(ThunderheadMissionDataV1 mission, uint objective, uint action, uint next)
        {
            mission.Action(objective, action, MissionActionKind.RevealObjective, targetObjective: next);
            mission.Action(objective, action + 1, MissionActionKind.ActivateObjective, targetObjective: next, state: MissionObjectiveState.Incomplete);
        }
    }
}
