using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Q = ThunderheadQuassoNpcsV1;
    using Bug = ThunderheadBugEmV1;

    /// <summary>
    /// Help Bug Em (native mission 1578), Quasso Station (squad instance 2105): Field Medic Lacey, in the station's arrival hall,
    /// gives the "Bug" herself to a player who came without Bug Em: the second half of Bug Em (its objectives 3 to 5).
    ///
    /// Native: texts 14500-14504 (missionconversation): title "Help Bug Em", log 14501 ("Field Medic Lacey is working with
    /// Communications Officer Andrews and needs a "Bug" attached to the Communications Console in Quasso Station."), offer 14502
    /// ("I was sent here by Communications Officer Andrews and Commander Jawan ... Here take this bugging device, it needs to be
    /// attached to the Communications terminal in the Communications Console."), turn-in 14503 ("Thanks for attaching the bugging
    /// device ... I will inform Communications Officer Andrews, so he can radio you."), reminder 14504 ("Did you already attach the
    /// bugging device?"). Objectives (missionobjective) 3 "Remove the Bane Comunications Tech." 14505/14506 counter 14507, 4 "Place
    /// the "Bug"" 14508/14509, 5 "Talk to Lacey" 14510/14511; objective conversation (1578,5) package 1676 variant 1, 14512.
    ///
    /// Sourced: the texts are Lacey's (offer, turn-in and reminder in her voice), so she gives and takes it; TaRapedia has no page of
    /// its own for it (an alternate-title match on Bug Em's, 0.3). No reward source.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 44, no prerequisite; giver and receiver Lacey (ThunderheadQuassoNpcsV1 800032). Bound to the squad's copy. The
    ///    client's split (taken by a player who skipped Bug Em) is not built: a player may hold both (deviation).
    ///  - The bug (110828, the class's second template) at the accept; 3, 4 and 5 as Bug Em's: the Tech's kill, the member's own
    ///    console (locked to this bug), Lacey's talk; then the turn-in at Lacey.
    ///  - Markers: 3 the Tech, 4 198 on the console, 5 207 on Lacey.
    ///  - Reward: Bug Em's 120,000 XP and 9,000 credits, no items (ESTIMATE, no source).
    /// </summary>
    public static class ThunderheadHelpBugEmV1
    {
        public const uint MissionId = 1578;
        public const uint Level = Bug.Level;
        public const uint Quasso = Q.Quasso;
        public const uint Variant = 1;

        public const uint RemoveTheTech = 3, PlaceTheBug = 4, TalkToLacey = 5;
        public const uint BugPlaced = 1, ConsoleReady = 2;
        public const uint ConsoleSequence = 11;

        public const uint BugTemplate = 110828, BugClass = Bug.BugClass;
        public const string BugKey = "lacey-communications-bug";

        public const uint Experience = Bug.Experience;  // ESTIMATE: Bug Em's
        public const uint Credits = Bug.Credits;        // ESTIMATE: Bug Em's

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Help Bug Em", 14500, Q.Lacey, Q.Lacey, Level);
            mission.Reward(Experience, Credits, new uint[0]);
            mission.Scenario(BugPlaced, "The bug on the communications console", 1);
            mission.Scenario(ConsoleReady, "The communications console usable (3 done)", 0);

            mission.Objective(RemoveTheTech, 14505, 14506, 0, MissionObjectiveState.Incomplete, counterTextId: 14507);
            mission.Objective(PlaceTheBug, 14508, 14509, 1, MissionObjectiveState.Inactive);
            mission.Objective(TalkToLacey, 14510, 14511, 2, MissionObjectiveState.Inactive);

            mission.Transition(RemoveTheTech);
            mission.Progress(RemoveTheTech, MissionProgressEventKind.CreatureKilled, Q.Tech, 1, counter: 0);
            Bug.Open(mission, RemoveTheTech, 1, PlaceTheBug);
            mission.Action(RemoveTheTech, 3, MissionActionKind.StartScenario, scenario: ConsoleReady);

            mission.Transition(PlaceTheBug);
            mission.Progress(PlaceTheBug, MissionProgressEventKind.ScenarioEvent, 1, null, counter: BugPlaced);
            mission.Action(PlaceTheBug, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("console-takes-laceys-bug", MissionId, BugKey, 1, MissionItemScope.AssignmentIssued));
            Bug.Open(mission, PlaceTheBug, 2, TalkToLacey);

            mission.Transition(TalkToLacey);
            mission.Conversation(TalkToLacey, Q.LaceyPackage, Variant);
            mission.Action(TalkToLacey, 1, MissionActionKind.GrantReward, reward: 1);

            var tech = Q.TechAt;
            var lacey = Q.LaceyAt;
            var console = Bug.ConsoleAt;
            mission.Indicator(RemoveTheTech, 1, tech.X, tech.Y, tech.Z, Bug.BossMarkerRadius, Quasso);
            mission.NamedIndicator(PlaceTheBug, Bug.CommunicationsMarker, console.X, console.Y, console.Z, Bug.ObjectMarkerRadius, Quasso);
            mission.NamedIndicator(TalkToLacey, Bug.LaceyMarker, lacey.X, lacey.Y, lacey.Z, Bug.NpcMarkerRadius, Quasso);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1578",
                "Native3 'Remove the Bane Comunications Tech.' 14505/14506 counter14507, 4 'Place the Bug' 14508/14509, 5 'Talk to " +
                "Lacey' 14510/14511; objectiveconversation 1578,5 pkg1676 14512. Texts 14500-14504 (Lacey's voice). Item class25794 " +
                "(110828). Indicator names 198, 207; use name 120.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Bug_Em",
                "No Help Bug Em page of its own (an alternate-title match only): no giver, reward or walkthrough for 1578.", 0.3);
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadHelpBugEmV1",
                "Level44, no prerequisite; giver and receiver Lacey 800032 (the texts in her voice); bound to the squad's copy of " +
                "2105. The bug 110828 at the accept; 3 the Tech 800034; 4 the member's own console 7468 locked to it, usable after 3; " +
                "5 Lacey (pkg1676). The split from Bug Em not built. 120000XP, 9000 credits estimated, no items.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>Bug Em's console and Tech pool, with Lacey's bug, given at the accept.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = Bug.Scene(MissionId, BugKey, BugTemplate, RemoveTheTech, PlaceTheBug, ConsoleSequence, BugPlaced, ConsoleReady);
            scene.AcceptanceItems = new() { new IssueMissionItemIntent("lacey-gives-the-bug", MissionId, BugKey, BugTemplate, 1) };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
