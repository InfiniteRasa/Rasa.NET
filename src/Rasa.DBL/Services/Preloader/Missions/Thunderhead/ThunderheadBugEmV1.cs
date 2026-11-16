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
    /// Bug Em (native mission 1391), Ligo Thunderhead to Quasso Station (squad instance 2105): Commander Jawan sends the player to
    /// Communications Officer Andrews, who gives him a "Bug" for the Bane communications terminal on Quasso Station's top floor;
    /// the Bane Communications Tech guards it; Field Medic Lacey waits in the station's arrival hall.
    ///
    /// Native: texts 11933-11937 (missionconversation): title "Bug Em", log 11934 ("Communications Officer Andrews, provided a
    /// description of the last communication ... help with bugging the Bane communications console"), offer 11935 ("... Go talk to
    /// Communications officer Andrews if you do."), turn-in 11936 "Nice work, now we can communicate with you inside the depths of
    /// the base.", reminder 11937. Objectives (missionobjective) 1 "Talk to Communications Officer Andrews." 11940/11941, 2
    /// "Infiltrate Quasso Station" 11943/11944, 3 "Remove the Bane Comunications Tech." 11945/11946 counter 11947, 4 "Place the
    /// "Bug"" 11948/11949 ("Find the main communications terminal in the top floor of the Quasso Station, and attach the "Bug" to
    /// it."), 5 "Talk to Lacey" 12280/12281. Objective conversations (1391,1) package 1647 variant 1, 12229 (Andrews: "Here, take
    /// this with you, and attach it to a Bane controlled communica[tions terminal]"), (1391,5) package 1676 variant 1, 12282
    /// (Lacey). Item class 25794 "Communications Bug" (templates 110827, 110828). Indicator names 198 "Bane Communications
    /// Center", 207 "Medic Lacey". Use name 120 COMMUNICATIONS_TERMINAL.
    ///
    /// Sourced: TaRapedia Bug Em (0.5): giver Commander Jawan (Thunderhead Base); "talk to Communications Officer Andrews (just
    /// next to Commander Jawan)"; 120,000 XP, 9,000 credits; one of Armor Module: Resist EMP [4], Weapon Module: Debuff EMP Resist
    /// [4], Weapon Module: Steal Adrenaline [4], Weapon Module: Debuff Ice Resist [4]. The turn-in text 11936 is said over the
    /// radio, by Headquarters, to a player still in the station.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44 (the station's band 44-46, client gamecontext); no prerequisite. Giver Jawan (790671); turned in by radio
    ///    (no receiver; 11936). Bound to the squad's copy of 2105.
    ///  - 1 Andrews' talk (ThunderheadQuassoNpcsV1 800031, by Jawan): it gives the member's own bug (110827, AssignmentIssued, gone
    ///    at an abandon). 2 an area just in the facility's door (ArchBaneIndustrialEntranceV01). 3 the Tech's kill (800034, alone in
    ///    pool 800035 by the consoles). 4 the member's own Bane console (7468, the client's name 120, 55 to 56, argument 1), locked
    ///    to the bug: usable once 3 is done; the use takes the bug. 5 Lacey's talk (800032, in the arrival hall); then the radio
    ///    turn-in.
    ///  - Markers: 1 Andrews; 2 the door on Thunderhead and the facility's door in the station; 3 the Tech; 4 198 on the console;
    ///    5 207 on Lacey.
    ///  - The items by TaRapedia's names, grade 4 (as Save the Queen's): 123021, 123171, 123261, 123181; one to choose.
    /// </summary>
    public static class ThunderheadBugEmV1
    {
        public const uint MissionId = 1391;
        public const uint Level = 44;
        public const uint Quasso = Q.Quasso;
        public const uint Variant = 1;

        public const uint TalkToAndrews = 1, Infiltrate = 2, RemoveTheTech = 3, PlaceTheBug = 4, TalkToLacey = 5;
        public const uint InsideArea = 1;
        /// <summary>Scenarios: the console used (4's event); the console usable (3 done).</summary>
        public const uint BugPlaced = 1, ConsoleReady = 2;
        public const uint ConsoleSequence = 11;

        public const uint BugTemplate = 110827, BugClass = 25794;       // MisThunderheadItemCommunicationsBug
        public const string BugKey = "communications-bug";
        public const uint ConsoleClass = ThunderheadTakingThePillsV1.ConsoleClass;     // a Bane console, as Taking the Pills'
        public const uint ConsoleName = 120;            // usablenameoverridelanguage COMMUNICATIONS_TERMINAL
        public const uint OffState = 55, OnState = 56, UseArgument = 1;
        public const string ConsoleRole = "quasso-communications-console", TechPoolRole = "quasso-tech-pool";
        public const uint CommunicationsMarker = 198, LaceyMarker = 207;     // missionobjectiveindicatorlanguage

        /// <summary>The facility's door (ArchBaneIndustrialEntranceV01 at (-7, 15, 100)) and the hall behind it.</summary>
        public static readonly (double X, double Y, double Z) InsideAt = (-10, 16.75, 125);
        public const double InsideRadius = 15, InsideHalfHeight = 8;
        public static readonly ScenePosition EntranceAt = new(-10f, 16.4f, 95f);
        /// <summary>The console 4.5 m from the Tech, in the top floor's console room (probe 2026-11-15: seen from all four sides).</summary>
        public static readonly ScenePosition ConsoleAt = new(-160f, 24.77f, 322f);
        public const double NpcMarkerRadius = 8, ObjectMarkerRadius = 6, BossMarkerRadius = 15, DoorMarkerRadius = 10;

        public const uint Experience = 120000;
        public const uint Credits = 9000;
        public const uint ResistEmp = 123021;           // Armor Module: Resist EMP [4]
        public const uint DebuffEmpResist = 123171;     // Weapon Module: Debuff EMP Resist [4]
        public const uint StealAdrenaline = 123261;     // Weapon Module: Steal Adrenaline [4]
        public const uint DebuffIceResist = 123181;     // Weapon Module: Debuff Ice Resist [4]

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Bug Em", 11933, Q.Jawan, null, Level);
            mission.RadioCompletion();
            mission.Reward(Experience, Credits, new[] { ResistEmp, DebuffEmpResist, StealAdrenaline, DebuffIceResist });
            mission.Scenario(BugPlaced, "The bug on the communications console", 1);
            mission.Scenario(ConsoleReady, "The communications console usable (3 done)", 0);
            mission.Area(InsideArea, Quasso, InsideAt.X, InsideAt.Y, InsideAt.Z, InsideRadius, InsideHalfHeight);

            mission.Objective(TalkToAndrews, 11940, 11941, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Infiltrate, 11943, 11944, 1, MissionObjectiveState.Inactive);
            mission.Objective(RemoveTheTech, 11945, 11946, 2, MissionObjectiveState.Inactive, counterTextId: 11947);
            mission.Objective(PlaceTheBug, 11948, 11949, 3, MissionObjectiveState.Inactive);
            mission.Objective(TalkToLacey, 12280, 12281, 4, MissionObjectiveState.Inactive);

            // 1: Andrews gives the bug.
            mission.Transition(TalkToAndrews);
            mission.Conversation(TalkToAndrews, Q.AndrewsPackage, Variant);
            mission.Action(TalkToAndrews, 1, MissionActionKind.IssueMissionItem,
                itemIntent: new IssueMissionItemIntent("andrews-gives-the-bug", MissionId, BugKey, BugTemplate, 1));
            Open(mission, TalkToAndrews, 2, Infiltrate);

            // 2: in the facility.
            mission.Transition(Infiltrate);
            mission.EnterArea(Infiltrate, InsideArea);
            Open(mission, Infiltrate, 1, RemoveTheTech);

            // 3: the Tech dead: the console usable.
            mission.Transition(RemoveTheTech);
            mission.Progress(RemoveTheTech, MissionProgressEventKind.CreatureKilled, Q.Tech, 1, counter: 0);
            Open(mission, RemoveTheTech, 1, PlaceTheBug);
            mission.Action(RemoveTheTech, 3, MissionActionKind.StartScenario, scenario: ConsoleReady);

            // 4: the bug on the console.
            mission.Transition(PlaceTheBug);
            mission.Progress(PlaceTheBug, MissionProgressEventKind.ScenarioEvent, 1, null, counter: BugPlaced);
            mission.Action(PlaceTheBug, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("console-takes-the-bug", MissionId, BugKey, 1, MissionItemScope.AssignmentIssued));
            Open(mission, PlaceTheBug, 2, TalkToLacey);

            // 5: Lacey: the reward; the radio turn-in.
            mission.Transition(TalkToLacey);
            mission.Conversation(TalkToLacey, Q.LaceyPackage, Variant);
            mission.Action(TalkToLacey, 1, MissionActionKind.GrantReward, reward: 1);

            var andrews = Q.AndrewsAt;
            var door = Q.DoorAt;
            var tech = Q.TechAt;
            var lacey = Q.LaceyAt;
            mission.Indicator(TalkToAndrews, 1, andrews.X, andrews.Y, andrews.Z, NpcMarkerRadius);
            mission.Indicator(Infiltrate, 2, door.X, door.Y, door.Z, DoorMarkerRadius);
            mission.Indicator(Infiltrate, 3, EntranceAt.X, EntranceAt.Y, EntranceAt.Z, DoorMarkerRadius, Quasso);
            mission.Indicator(RemoveTheTech, 4, tech.X, tech.Y, tech.Z, BossMarkerRadius, Quasso);
            mission.NamedIndicator(PlaceTheBug, CommunicationsMarker, ConsoleAt.X, ConsoleAt.Y, ConsoleAt.Z, ObjectMarkerRadius, Quasso);
            mission.NamedIndicator(TalkToLacey, LaceyMarker, lacey.X, lacey.Y, lacey.Z, NpcMarkerRadius, Quasso);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1391",
                "Native1 'Talk to Communications Officer Andrews.' 11940/11941, 2 'Infiltrate Quasso Station' 11943/11944, 3 'Remove " +
                "the Bane Comunications Tech.' 11945/11946 counter11947, 4 'Place the Bug' 11948/11949, 5 'Talk to Lacey' 12280/12281; " +
                "objectiveconversation 1391,1 pkg1647 12229, 1391,5 pkg1676 12282. Texts 11933-11937. Item class25794 (110827, " +
                "110828). Indicator names 198, 207; use name 120.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Bug_Em",
                "Giver Commander Jawan (Thunderhead Base); Andrews just next to Jawan; 120000XP, 9000 credits; Armor Module: Resist " +
                "EMP, Weapon Module: Debuff EMP Resist, Steal Adrenaline, Debuff Ice Resist.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadBugEmV1",
                "Level44; giver Jawan 790671, radio turn-in (11936); bound to the squad's copy of 2105. 1 Andrews 800031 (pkg1647) " +
                "gives the bug 110827; 2 an area r15 behind the facility's door; 3 the Tech 800034 (pool 800035); 4 the member's own " +
                "console 7468 (name120, 55->56, arg1) locked to the bug, usable after 3, takes it; 5 Lacey 800032 (pkg1676). Items " +
                "123021, 123171, 123261, 123181.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own bug and communications console, in the squad's copy; the Tech's pool on its own time.</summary>
        public static MissionSceneDefinition Scene() => Scene(MissionId, BugKey, BugTemplate, RemoveTheTech, PlaceTheBug, ConsoleSequence, BugPlaced, ConsoleReady);

        /// <summary>The bug, the console and the Tech's pool of Bug Em and of Help Bug Em (1578).</summary>
        internal static MissionSceneDefinition Scene(uint missionId, string bugKey, uint bugTemplate, uint removeTheTech, uint placeTheBug,
            uint consoleSequence, uint bugPlaced, uint consoleReady)
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso,
                Items = new()
                {
                    new MissionItemBinding(bugKey, bugTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                }
            };
            scene.Actors[ConsoleRole] = new SceneActorDefinition(ConsoleRole, SceneActorKind.Object, ConsoleClass, ConsoleAt,
                InitiallyInteractable: false, InitialObjectState: OffState, NameOverrideId: ConsoleName,
                UseAction: new SceneObjectAction(missionId, placeTheBug, consoleSequence, UseArgument), KeyItemTemplateId: bugTemplate);
            // The Tech's pool named: in a squad's copy it comes back on its own respawn time, not 45 min after the kill (as Xahn's).
            scene.Actors[TechPoolRole] = new SceneActorDefinition(TechPoolRole, SceneActorKind.PublicSpawn, Q.TechPool);
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent($"create-{ConsoleRole}", ConsoleRole) } };
            scene.Sequences[consoleReady] = new SceneSequenceDefinition
            {
                World = { new SetInteractionIntent("communications-console-usable", ConsoleRole, true) }
            };
            scene.Sequences[consoleSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("communications-console-bugged", ConsoleRole, OnState),
                    new SetInteractionIntent("communications-console-done", ConsoleRole, false)
                },
                Signals = { new SceneMissionSignal(missionId, bugPlaced, 1) }
            };
            return scene;
        }

        /// <summary><paramref name="next"/> shown and open, as action <paramref name="action"/> and the one after it.</summary>
        internal static void Open(ThunderheadMissionDataV1 mission, uint objective, uint action, uint next)
        {
            mission.Action(objective, action, MissionActionKind.RevealObjective, targetObjective: next);
            mission.Action(objective, action + 1, MissionActionKind.ActivateObjective, targetObjective: next, state: MissionObjectiveState.Incomplete);
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
