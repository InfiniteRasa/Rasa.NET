using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>One route through a break in the walkable client floor. These local pads,
    /// like Indra's, keep the same squad copy and do not grant world waypoints.</summary>
    internal sealed record AbyssPassageV1(uint Map, uint First, string From, ScenePosition Start, string To, ScenePosition End)
    {
        private uint Second => First + 1;

        public void Up(MigrationBuilder migration)
        {
            void Pad(uint id, string label, ScenePosition at) =>
                migration.Sql("INSERT INTO teleporter (id, class_id, type, description, pos_x, pos_y, pos_z, rotation, map_context_id) " +
                    FormattableString.Invariant($"SELECT {id}, 29648, 1, 'Local Teleporter: {label}', {at.X:R}, {at.Y:R}, {at.Z:R}, 0, m.map_context_id ") +
                    $"FROM map_info m WHERE m.map_context_id = {Map} AND NOT EXISTS (SELECT 1 FROM teleporter x WHERE x.id = {id});");
            void Link(uint from, uint to) =>
                migration.Sql("INSERT INTO local_teleporter_link (from_teleporter_id, to_teleporter_id) " +
                    $"SELECT a.id, b.id FROM teleporter a JOIN teleporter b ON b.id = {to} WHERE a.id = {from} " +
                    $"AND a.map_context_id = {Map} AND b.map_context_id = {Map} AND a.type = 1 AND b.type = 1 " +
                    $"AND NOT EXISTS (SELECT 1 FROM local_teleporter_link x WHERE x.from_teleporter_id = {from});");
            Pad(First, From, Start);
            Pad(Second, To, End);
            Link(First, Second);
            Link(Second, First);
        }

        public void Down(MigrationBuilder migration)
        {
            void Unlink(uint from, uint to) =>
                migration.Sql($"DELETE FROM local_teleporter_link WHERE from_teleporter_id = {from} AND to_teleporter_id = {to};");
            Unlink(First, Second);
            Unlink(Second, First);
            migration.Sql($"DELETE FROM teleporter WHERE id IN ({First}, {Second}) AND map_context_id = {Map} AND type = 1 AND class_id = 29648;");
        }
    }

    /// <summary>Order of disclosure is independent of the client's objective numbers.</summary>
    internal static class AbyssStepsV1
    {
        internal static void Next(this AbyssMissionDataV1 mission, uint objective, uint next, uint action = 1, uint transition = 1)
        {
            mission.Action(objective, action, MissionActionKind.RevealObjective, targetObjective: next, transition: transition);
            mission.Action(objective, action + 1, MissionActionKind.ActivateObjective, targetObjective: next,
                state: MissionObjectiveState.Incomplete, transition: transition);
        }

        internal static void Pay(this AbyssMissionDataV1 mission, uint objective, uint action = 1, uint transition = 1) =>
            mission.Action(objective, action, MissionActionKind.GrantReward, reward: 1, transition: transition);

        internal static void Result(this AbyssMissionDataV1 mission, uint objective, uint step, uint? target = null,
            uint trigger = 1, uint scenario = 1, uint transition = 1) =>
            mission.Progress(objective, transition, MissionProgressEventKind.ScenarioEvent, step, target, counter: scenario, trigger: trigger);

        internal static void Reach(this AbyssMissionDataV1 mission, uint objective, uint map, ScenePosition at,
            double radius = 8, double height = 6)
        {
            mission.Area(objective, map, at.X, at.Y, at.Z, radius, height);
            mission.EnterArea(objective, objective);
            mission.Mark(objective, at, radius: radius, map: map);
        }
    }
}
