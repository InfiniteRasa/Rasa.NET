using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Rein = ThunderheadWheresReinV1;

    /// <summary>
    /// Thunderhead set 3 follow-up (the set 3 audit, item 1): Where's Rein? (1233).
    ///
    /// Found: Rein's anklet is the player's own (CharacterOwned: the engine allows it no cleanup, so it stays at an abandon), and
    /// set 3 counted the four clues by a scene result each (1's and the talks' StartScenario, scenario 1). Taken again with the
    /// anklet held, 1 completes inside the accept from the held item, its StartScenario is refused there ("Scene input caller
    /// belongs to a different attempt", as AshenPetrovichsRunV1 notes) and the whole accept fails: a player who abandoned after
    /// the pickup could never take 1233 again (test WheresReinAbandonedWithTheAnkletOpensFiveOnTheRetake).
    ///
    /// Now, as Petrovich's Run's tracker: the hidden 6 is an objective aggregation of 1-4 (MissionObjectiveAggregation, target
    /// 4; no scene start, so a held anklet counts at the accept); a new hidden 7 (server only, 1's texts) completes when 6 does
    /// and opens 5. Out: 1-4's StartScenario actions, 6's transition with its four scene-result triggers and actions, the
    /// scenarios 1 and 11-14, the scene's sequences 11-14. Down puts set 3's rows and scene back.
    ///
    /// Plain SQL; the inserts guarded on their keys, the scene's JSON from one to the other only where the row holds the one, so
    /// Up and Down are each safe to run twice.
    /// </summary>
    public static class ThunderheadSet3FollowUpV1
    {
        public const uint MissionId = Rein.MissionId;
        public const uint Opens = 7;                    // hidden, server only: 6 done opens 5

        /// <summary>1233's scene as set 3 wrote it into mission_scene_binding.bindings.</summary>
        public static string SceneBefore() => Json(Rein.Scene());

        /// <summary>1233's scene now: 6 the aggregation of the four clues, 6 and 7 hidden, no clue sequences.</summary>
        public static string SceneNow() => Json(Scene());

        public static MissionSceneDefinition Scene()
        {
            var scene = Rein.Scene();
            foreach (var clue in Rein.Clues)
                scene.Sequences.Remove(Rein.Sequence(clue));
            scene.HiddenObjectiveIds = new() { Rein.Tally, Opens };
            scene.ObjectiveAggregations = new Dictionary<uint, MissionObjectiveAggregation>
            {
                [Rein.Tally] = new MissionObjectiveAggregation(Rein.Clues, (uint)Rein.Clues.Length)
            };
            return scene;
        }

        public static void Up(MigrationBuilder migration)
        {
            var revision = $"'{ThunderheadMissionDataV1.Revision}'";
            var where = $"mission_id = {MissionId} AND content_revision = {revision}";
            migration.Sql($"DELETE FROM mission_action WHERE {where} AND objective_id IN (1, 2, 3, 4) AND kind = {(byte)MissionActionKind.StartScenario};");
            migration.Sql($"DELETE FROM mission_action WHERE {where} AND objective_id = {Rein.Tally};");
            migration.Sql($"DELETE FROM mission_trigger WHERE {where} AND objective_id = {Rein.Tally};");
            migration.Sql($"DELETE FROM mission_objective_transition WHERE {where} AND objective_id = {Rein.Tally};");
            migration.Sql($"DELETE FROM mission_scenario_step WHERE {where};");
            migration.Sql($"DELETE FROM mission_scenario WHERE {where};");

            var mission = ThunderheadMissionDataV1.Existing(migration, MissionId);
            mission.Objective(Opens, 9822, 9823, 6, MissionObjectiveState.Incomplete, required: false);     // hidden
            mission.Transition(Opens);
            mission.ObjectiveState(Opens, Rein.Tally, MissionObjectiveState.Completed);
            mission.Action(Opens, 1, MissionActionKind.RevealObjective, targetObjective: Rein.ReturnToDyro);
            mission.Action(Opens, 2, MissionActionKind.ActivateObjective, targetObjective: Rein.ReturnToDyro, state: MissionObjectiveState.Incomplete);

            migration.Sql(SceneSql(SceneNow(), SceneBefore()));
        }

        /// <summary>Set 3's rows back, as ThunderheadWheresReinV1.Up writes them (the same helpers, so the same rows).</summary>
        public static void Down(MigrationBuilder migration)
        {
            var revision = $"'{ThunderheadMissionDataV1.Revision}'";
            var where = $"mission_id = {MissionId} AND content_revision = {revision} AND objective_id = {Opens}";
            migration.Sql($"DELETE FROM mission_action WHERE {where};");
            migration.Sql($"DELETE FROM mission_trigger WHERE {where};");
            migration.Sql($"DELETE FROM mission_objective_transition WHERE {where};");
            migration.Sql($"DELETE FROM mission_objective_definition WHERE {where};");

            var mission = ThunderheadMissionDataV1.Existing(migration, MissionId);
            mission.Scenario(Rein.Asked, "A clue to Rein: the anklet or a talk at Viddia", (uint)Rein.Clues.Length);
            foreach (var clue in Rein.Clues)
                mission.Scenario(Rein.Sequence(clue), $"Clue {clue} found: its result of the tally", 0);
            foreach (var clue in Rein.Clues)
                mission.Action(clue, 1, MissionActionKind.StartScenario, scenario: Rein.Sequence(clue));
            mission.Transition(Rein.Tally);
            foreach (var clue in Rein.Clues)
                mission.Progress(Rein.Tally, MissionProgressEventKind.ScenarioEvent, clue, (uint)Rein.Clues.Length, counter: Rein.Asked, trigger: clue);
            mission.Action(Rein.Tally, 1, MissionActionKind.RevealObjective, targetObjective: Rein.ReturnToDyro);
            mission.Action(Rein.Tally, 2, MissionActionKind.ActivateObjective, targetObjective: Rein.ReturnToDyro, state: MissionObjectiveState.Incomplete);

            migration.Sql(SceneSql(SceneBefore(), SceneNow()));
        }

        private static string SceneSql(string to, string from) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {MissionId} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{from}';";

        private static string Json(MissionSceneDefinition scene)
        {
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("1233's scene JSON holds a quote or a backslash: escape it for SQLite and MySQL alike.");
            return json;
        }
    }
}
