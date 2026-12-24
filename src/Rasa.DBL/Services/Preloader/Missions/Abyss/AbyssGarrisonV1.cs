using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;


namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Captain Melbourne's assignments in the squad instance. The four physical generators and
    /// the clusters of command chairs are on the Garrison map, below the public Dybukkar camp.
    /// </summary>
    internal static class AbyssGarrisonV1
    {
        public const uint Map = 2190, General = 810049, Colonel = 810050;
        public const uint Briefing = 1903, Pipes = 1511, Eyes = 1512, Chairs = 1513;
        private const uint Captain = AbyssArcheronV1.Melbourne;
        internal static readonly ScenePosition GeneralAt = new(-57, 321.64f, -569);
        internal static readonly ScenePosition ColonelAt = new(-54, 321.61f, -567);

        // ESTIMATE. The industrial tunnel floor ends at x=128, z=72. The floor on the
        // other side stops at x=107. The lower trench and the generator ring also split.
        internal static readonly AbyssPassageV1 Tunnel = new(Map, 1001, "Dybukkar North Concourse", new(132, 297.61f, 72),
            "Dybukkar Repair Yard entrance", new(91, 293.81f, 67));
        internal static readonly AbyssPassageV1 Ramp = new(Map, 1003, "Dybukkar trench", new(82, 294.81f, 84),
            "Dybukkar generator ring", new(66, 305.68f, 118));

        // One row of three destructibles per installation, in objective order. Couplings sit
        // on the surveyed rim of each generator. The chairs are beside the fixed consoles.
        internal static readonly ScenePosition[] Couplings =
        {
            new(74, 305.43f, 118), new(90, 305.18f, 122), new(74, 305.06f, 132),
            new(-36, 305.81f, 200), new(-26, 305.78f, 216), new(-26, 305.81f, 196),
            new(-116, 305.93f, 16), new(-100, 305.93f, 12), new(-106, 306.81f, 26),
            new(-124, 308.93f, -36), new(-136, 309.18f, -20), new(-130, 309.06f, -24)
        };
        internal static readonly ScenePosition[] Relays =
        {
            new(-6, 329.59f, -426), new(0, 329.59f, -426), new(6, 329.59f, -426),
            new(-4, 329.59f, -326), new(0, 329.59f, -326), new(4, 329.59f, -326),
            new(124, 329.59f, -268), new(128, 329.59f, -268), new(132, 329.59f, -268),
            new(26, 329.59f, -20), new(32, 329.6f, -24), new(38, 329.59f, -18)
        };
        internal static readonly ScenePosition[] Cameras =
        {
            new(-40, 321.66f, -535), new(-104, 319.62f, -502), new(-80, 329, -462), new(-34, 321.61f, -436),
            new(62, 321.63f, -314), new(128, 329.6f, -240), new(-22, 320.68f, -176), new(4, 329.59f, -90)
        };

        private static AbyssEncounterV1 Actors => new(Map)
        {
            Contacts =
            {
                new(General, "General D'Amato - Dybukkar Garrison", 10264, 510052, GeneralAt, 2304),
                new(Colonel, "Colonel Braden - Dybukkar Garrison", 10531, 810009, ColonelAt, 2530)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            // The original Thrax pool overlaps the hospital and both speakers. Move that
            // pool onto the next length of this same corridor, preserving its radius and mix.
            migration.Sql("UPDATE spawnpool SET pos_y = 321.66, pos_z = -535 WHERE id = 531021 AND map_context_id = 2190 " +
                "AND pos_x = -40 AND pos_z = -563 AND ABS(pos_y - 325.8) < 0.001;");
            Actors.Up(migration);
            Tunnel.Up(migration);
            Ramp.Up(migration);
            Rendezvous(migration);
            Sabotage(migration, Pipes, "Pipe Down", 13479, 14048, 130000, new uint[] { 48061, 48161, 50532, 50563 });
            Sabotage(migration, Eyes, "Eyes In The Darkness", 13484, 14130, 120000, new uint[] { 26809, 26810, 26864, 26931 });
            Sabotage(migration, Chairs, "The Twelve Chairs", 13489, 14138, 130000, new uint[] { 26578, 46103, 46135, 46167 });
        }

        private static void Rendezvous(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Briefing, "Dybukkar Stops Here!", 19624, Captain, null, 50);
            mission.RadioCompletion();
            mission.Reward(110000, 5000, new uint[] { 26809, 26810, 26864, 26931 });
            mission.Objective(2, 21137, 21138, 0, MissionObjectiveState.Incomplete);
            mission.Objective(1, 21139, 21140, 1, MissionObjectiveState.Inactive);
            mission.Objective(3, 21142, 21143, 2, MissionObjectiveState.Inactive);
            mission.Transition(2);
            mission.MapArea(1, Map);
            mission.EnterArea(2, 1);
            mission.Next(2, 1);
            mission.Indicator(2, 1, 630.6979, 537.6074, 283.3885, 6);
            mission.Transition(1);
            mission.Conversation(1, 2304);
            mission.Next(1, 3);
            mission.Mark(1, GeneralAt, map: Map);
            mission.Transition(3);
            mission.Conversation(3, 2530);
            mission.Pay(3);
            mission.Mark(3, ColonelAt, map: Map);
            mission.Sources(Briefing, "19624, objectives 2, 1 and 3. Report by radio after D'Amato (2304) and Braden (2530).",
                "Dybukkar_Stops_Here!", "Captain Melbourne sends the player. Headquarters pays 5000 credits.",
                "Contact positions and looks at the landing, Thrax patrol moved 28 m down the corridor. " +
                "Level 50, 110000 XP and one armour piece.");
            mission.Enable(new MissionSceneDefinition { MapContextId = Map });
        }

        private static void Sabotage(MigrationBuilder migration, uint id, string name, uint title, uint firstText,
            uint xp, uint[] choices)
        {
            var mission = new AbyssMissionDataV1(migration, id, name, title, Captain, Captain, 50);
            mission.Prerequisite(id == Pipes ? AbyssArcheronV1.Shock : Pipes);
            mission.Reward(xp, 6900, choices);
            if (id == Eyes)
            {
                mission.Scenario(1, name, 8);
                mission.Objective(1, firstText, firstText + 1, 0, MissionObjectiveState.Incomplete, counterTextId: 14132);
                mission.Transition(1);
                for (uint camera = 1; camera <= Cameras.Length; camera++)
                {
                    mission.Result(1, camera, 8, camera);
                    mission.Mark(1, Cameras[camera - 1], camera, 4, Map);
                }
                mission.Pay(1);
            }
            else
            {
                for (uint group = 1; group <= 4; group++)
                {
                    var text = firstText + 2 * (group - 1);
                    mission.Objective(group, text, text + 1, group - 1, MissionObjectiveState.Incomplete);
                    mission.Transition(group);
                    // No native counter text. Keep a server tally of three distinct results
                    // for this group, then report just the completed installation to the client.
                    var tally = 4 + group;
                    mission.Objective(tally, text, text + 1, tally - 1, MissionObjectiveState.Incomplete, required: false);
                    mission.ObjectiveState(group, tally, MissionObjectiveState.Completed);
                    mission.Scenario(group, $"{name} group {group}", 3);
                    mission.Transition(tally);
                    for (uint member = 1; member <= 3; member++)
                        mission.Result(tally, member, 3, member, scenario: group);
                    mission.Pay(group);
                    if (id == Pipes)
                    {
                        var at = Couplings[(group - 1) * 3];
                        mission.NamedIndicator(group, 255 + group, at.X, at.Y, at.Z, 22, Map);
                    }
                    else
                        mission.Mark(group, Relays[(group - 1) * 3 + 1], radius: 9, map: Map);
                }
                if (id == Pipes)
                {
                    mission.Mark(1, Tunnel.Start, 1, 3, Map);
                    mission.Mark(1, Ramp.Start, 2, 3, Map);
                }
            }

            var (client, estimate) = id switch
            {
                Pipes => ("Four generators, three couplings each. Native names 256-259 and usable name 177. Pipe classes 20592/20593.",
                    "400 HP each after the documented HP reduction. Two pairs of local pads bridge the breaks in the tunnel and yard."),
                Eyes => ("Eight Bane surveillance cameras, counter 14132. Bane camera 10290 has states 110 and 2.",
                    "2500 HP each per reports of tough cameras. Mounted 1.6 m above the surveyed floor."),
                _ => ("Twelve Linker chairs, three to a relay. Ten floor and two suspended static chairs on map 2190.",
                    "Destructible floor chair class 23173 at each station. 900 HP each, four groups at the command consoles.")
            };
            mission.Sources(id, $"{title}. {client}", AbyssArcheronV1.ListPage,
                "Shock To The System leads to Pipe Down, then Eyes In The Darkness and The Twelve Chairs, from Melbourne.",
                $"Level 50, {xp} XP, 6900 credits and one of {string.Join(", ", choices)}. Positions and order. {estimate}");
            mission.Enable(Targets(id));
        }

        internal static MissionSceneDefinition Targets(uint id)
        {
            var scene = AbyssObjectivesV1.Sequence(Map);
            scene.BoundMapContextId = Map;
            if (id != Eyes)
                scene.HiddenObjectiveIds = new() { 5, 6, 7, 8 };
            var positions = id switch { Pipes => Couplings, Eyes => Cameras, _ => Relays };
            for (var index = 0; index < positions.Length; index++)
            {
                var step = (uint)index + 1;
                var group = (uint)index / 3 + 1;
                var member = (uint)index % 3 + 1;
                var at = positions[index];
                if (id == Eyes)
                    scene.Target($"camera-{step}", id, 1, step, at with { Y = at.Y + 1.6f }, 10290, 0, 2500);
                else if (id == Pipes)
                    scene.Target($"coupling-{step}", id, group + 4, step, at, step % 2 == 1 ? 20592U : 20593U, 177, 400, group, member, intact: 186);
                else
                    scene.Target($"chair-{step}", id, group + 4, step, at, 23173, 0, 900, group, member);
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var mission in new[] { Chairs, Eyes, Pipes, Briefing })
                AbyssMissionDataV1.Remove(migration, mission);
            Ramp.Down(migration);
            Tunnel.Down(migration);
            Actors.Down(migration);
            migration.Sql("UPDATE spawnpool SET pos_y = 325.79998779296875, pos_z = -563 WHERE id = 531021 AND map_context_id = 2190 " +
                "AND pos_x = -40 AND pos_z = -535 AND ABS(pos_y - 321.66) < 0.001;");
        }
    }
}
