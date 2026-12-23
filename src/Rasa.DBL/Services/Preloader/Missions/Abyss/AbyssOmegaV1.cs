using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;
using Rasa.Services.Preloader.Missions.Crucible;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>Section Five's Omega Labs. Positions use the client wards and the elevation
    /// of the actual workstations. The quarters' 178 m region floor is below the office.</summary>
    public static class AbyssOmegaV1
    {
        public const uint Map = 2203, Clearance = 1342, Files = 1943, Ways = 1946, Doctor = 1948, Countdown = 1950;
        public const uint Rudoy = 810080, Garrett = 810081, Director = 810082, Sandorf = 510062;
        public const uint Mutant = 810083, Soldier = 810084, Missile = 10501;
        private const uint Monitor = 11143, Access = 330, Network = 332;
        private const string MissionList = "Section_5:_Omega_Labs_mission_list";

        private static readonly ScenePosition RudoyAt = new(-12, 268.5f, -446);
        private static readonly ScenePosition GarrettAt = new(7, 268.5f, -445);
        public static readonly ScenePosition Office = new(-45, 195.52f, 46);
        public static readonly IReadOnlyList<ScenePosition> Bodyguards = new ScenePosition[]
        {
            new(-47, 195.51f, 42), new(-46, 195.51f, 48),
            new(-43, 195.53f, 42), new(-43, 195.51f, 49)
        };

        private static readonly ScenePosition Override = new(-30, 188, 60);
        private static readonly ScenePosition Control = new(0, 188, -31);

        // Independent, one-shot, personal controls. In particular a player joining another's
        // copy does not inherit their bonus or lose access to a department. Waypoints 467-474
        // retain their discovery and travel rules. 470 serves the silo from missile control.
        private static readonly ScenePosition[] Reboots =
        {
            new(-70, 256, -269), new(-8, 244, -212), new(136, 240, -132),
            new(109, 226, -223), new(23, 220, -287), new(-18, 244.5f, -121), new(18, 188, -34)
        };

        private static readonly ScenePosition[] Databases =
        {
            new(-63, 256, -280), new(-8, 244, -191), new(146, 240, -149),
            new(98, 226, -230), new(20, 220, -302)
        };

        // The middle ramps stop on a lip at y=184, four metres above the cavern floor.
        // Connect the two client walkable regions with local pads in the same squad copy.
        internal static readonly AbyssPassageV1 Lift = new(Map, 1005, "Omega missile silo", new(-12, 180.03f, 38),
            "Omega launch scaffolding", new(-28, 188, 82));

        private static AbyssEncounterV1 Actors => new(Map)
        {
            Contacts =
            {
                new(Rudoy, "Special Agent Rudoy - Omega Labs", 10475, 510050, RudoyAt),
                new(Garrett, "Special Agent Garrett - Omega Labs", 10474, 510055, GarrettAt),
                new(Director, "The Director - Missile Control", 9237, 510060, Control, 2549)
            },
            Enemies =
            {
                new(Mutant, "Dr. Mathias Sandorf - Omega Labs", 10486, 3846, 50, 39000, 700, Mutant, Appearance: Sandorf),
                new(Soldier, "Omega Thraxus Supersoldier - Omega Labs", 10452, 24085, 50, 10500, 500, 70004, 68055, 68056)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            // His own blade from weaponclass. Action and argument from client actiondata.
            migration.Sql(CrucibleSql.Guard("INSERT INTO creature_action (id, description, action_id, action_arg_id, range_min, " +
                "range_max, cooldown, windup, min_damage, max_damage, damage_type) " +
                $"VALUES ({Mutant}, 'Sandorf laser sword', 418, 5, 0, 5, 1400, 350, 720, 1080, 6);"));
            Actors.Up(migration);
            migration.Sql("INSERT INTO creature_scale (id, scale) " +
                $"SELECT id, 2 FROM creature WHERE id = {Mutant} AND NOT EXISTS (SELECT 1 FROM creature_scale WHERE id = {Mutant});");
            migration.Sql($"UPDATE creature_appearance SET class_id = 29779 WHERE id = {Mutant} AND slot_id = 17;");
            migration.Sql($"UPDATE creature_appearance SET class_id = 29943 WHERE id = {Mutant} AND slot_id = 13;");
            // Do not move a custom placement or change the original NPC's package.
            migration.Sql("UPDATE spawnpool SET pos_x = -45, pos_y = 195.52, pos_z = 46 " +
                $"WHERE id = {Sandorf} AND creature_1_Id = {Sandorf} AND map_context_id = {Map} " +
                "AND ABS(pos_x + 18.6) < 0.001 AND ABS(pos_y - 268.63) < 0.001 AND pos_z = -448;");
            Lift.Up(migration);
            AddFiles(migration);
            AddWays(migration);
            AddDoctor(migration);
            AddCountdown(migration);
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var id in new[] { Countdown, Doctor, Ways, Files })
                AbyssMissionDataV1.Remove(migration, id);
            Lift.Down(migration);
            migration.Sql("UPDATE spawnpool SET pos_x = -18.600000381469727, pos_y = 268.6300048828125, pos_z = -448 " +
                $"WHERE id = {Sandorf} AND creature_1_Id = {Sandorf} AND map_context_id = {Map} " +
                "AND pos_x = -45 AND ABS(pos_y - 195.52) < 0.001 AND pos_z = 46;");
            migration.Sql($"DELETE FROM creature_scale WHERE id = {Mutant};");
            Actors.Down(migration);
            migration.Sql($"DELETE FROM creature_action WHERE id = {Mutant};");
        }

        private static void AddFiles(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Files, "The Omega Files", 20354, Rudoy, Rudoy, 50);
            mission.Prerequisite(Clearance);
            mission.Reward(130000, 10000, new uint[] { 46378, 46418, 46458, 46498 });
            var scene = AbyssSquadV1.Scene(Map);
            for (var n = 1U; n <= 5; n++)
            {
                var label = 20375 + (n - 1) * 3;
                var at = Databases[n - 1];
                var package = 2463 + n;
                mission.Objective(n, label, label + 1, n - 1, MissionObjectiveState.Incomplete);
                mission.Transition(n);
                mission.Conversation(n, package);
                mission.Mark(n, at, map: Map);
                scene.Terminal($"database-{n}", Files, n, at, Monitor, package, Access);
                mission.Pay(n);
            }
            mission.Sources(Files, "20354. Five different messages in packages 2464-2468. Special Agent Rudoy 10475. " +
                "Human monitor 11143 and the Access Terminal name 330.", MissionList, "Special Agent Rudoy gives The Omega Files.",
                "Level 50, 130000 XP, 10000 credits and a tier 3 helmet. Section Five clearance after 1342. " +
                "Positions inside the five department regions. All terminals accessible in any order.");
            mission.Enable(scene);
        }

        private static void AddWays(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Ways, "Ways And Means", 20411, Garrett, Garrett, 50);
            mission.Prerequisite(Clearance);
            mission.Reward(130000, 10000, new uint[] { 46362, 46402, 46442, 46482 });
            mission.Scenario(1, "Reboot the Omega teleporter network", 7);
            var scene = AbyssSquadV1.Scene(Map);
            scene.ObjectiveCreditBonuses = new() { [6] = 50000, [7] = 50000 };
            for (var n = 1U; n <= 7; n++)
            {
                var label = n <= 5 ? 20416 + (n - 1) * 2 : 21158 + (n - 6) * 2;
                var at = Reboots[n - 1];
                mission.Objective(n, label, label + 1, n - 1, MissionObjectiveState.Incomplete, required: n <= 5);
                mission.Transition(n);
                scene.Device($"network-{n}", Ways, n, n, at, 9478, Network);
                mission.Result(n, n);
                mission.Mark(n, at, map: Map);
                if (n <= 5)
                    mission.Pay(n);
            }
            mission.Sources(Ways, "20411. Special Agent Garrett 10474. Omega Teleporter Network Access 332. " +
                "21158-21161 explicitly pay 50000 credits on completion for each of Holding and Missile Silo.",
                MissionList, "Special Agent Garret gives Way and Means.",
                "Level 50, base 130000 XP, 10000 credits and a tier 3 pair of boots. Clearance after 1342. " +
                "Personal computers beside 474, 473, 468, 469, 472, 471 and 470. Leave waypoint travel available.");
            mission.Enable(scene);
        }

        private static void AddDoctor(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Doctor, "The Doctor Is In", 20438, Garrett, Garrett, 50);
            mission.Prerequisite(Clearance);
            mission.Reward(140000, 12500, new uint[] { 46386, 46426, 46466, 46506 });
            mission.Scenario(1, "Defeat the transformed doctor", 1);
            mission.Objective(2, 20443, 20444, 0, MissionObjectiveState.Incomplete);
            mission.Objective(3, 20446, 20447, 1, MissionObjectiveState.Inactive);
            mission.Transition(2);
            mission.Conversation(2, 2472);
            mission.Mark(2, Office, map: Map);
            mission.Next(2, 3);
            mission.Transition(3);
            mission.Result(3, 1);
            mission.Mark(3, Office, map: Map);
            mission.Pay(3);

            var scene = AbyssSquadV1.Scene(Map);
            scene.Dialogue = new() { new(2, 2472, 1, transitionId: 1, sourceCreatureId: Sandorf) };
            // OmegaLabs runs one fight per squad copy. A second member's conversation
            // joins that fight and never creates another group of enemies.
            mission.Sources(Doctor, "20438, objectives 2 and 3. Package 2472. Doctor 10473 and mutant 10486. " +
                "Face 29779, sword 29943 with 418/5, Omega Thraxus Supersoldier 10452.",
                MissionList, "Special Agent Garret gives The Doctor Is In.",
                "Level 50, 140000 XP, 12500 credits and tier 3 legs. Clearance after 1342. Office desk floor at 195.52. " +
                "Two times normal size and four bodyguards from player recollections. Combat stats and one shared office encounter.");
            mission.Enable(scene);
        }

        private static void AddCountdown(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Countdown, "The Final Countdown", 20455, null, Director, 50);
            mission.Prerequisite(Doctor);
            mission.RadioOffer(MissionOfferSourceDefinition.MissionRewarded(Doctor, Map),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Map));
            mission.Reward(140000, 12500, new uint[] { 46394, 46434, 46474, 46514 });
            mission.Objective(1, 20460, 20461, 0, MissionObjectiveState.Incomplete);
            mission.Objective(2, 21145, 21146, 1, MissionObjectiveState.Inactive);
            mission.Transition(1);
            mission.Conversation(1, 2469);
            mission.Mark(1, Override, map: Map);
            mission.Next(1, 2);
            mission.Transition(2);
            mission.Conversation(2, 2549);
            mission.Mark(2, Control, map: Map);
            mission.Pay(2);
            var scene = AbyssSquadV1.Scene(Map);
            // Slots 2 and 3 have no client text. Looking at the data is not a launch.
            scene.Dialogue = new()
            {
                new(1, 2469, 1, MissionDialogueKind.Choice, choices: new Dictionary<int, uint> { [1] = 1 }),
                new(2, 2549, 1, transitionId: 1, sourceCreatureId: Director)
            };
            scene.AddObject(new SceneActorDefinition("override", SceneActorKind.Object, Monitor, Override,
                NameOverrideId: Access, Conversation: new SceneObjectConversation(Countdown, 1, 2469, 1, Kind: MissionDialogueKind.Choice)));
            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1950",
                "20455. Incoming transmission 20457. Override package 2469 choice 1 only. The Director 2549. " +
                "Omega missile 29109, idle 55, launch 56.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "repository:OmegaLabsRegions",
                "Silo, office and Missile Control waypoint 470. Placed missile 10501 at 0,180,60.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:abyss/1950",
                "ESTIMATE. Radio after 1948. Level 50, 140000 XP, 12500 credits and a tier 3 vest. West catwalk " +
                "and Missile Control placements. Local lift to the isolated deck. One shared launch per copy.", 0.3);
            mission.Enable(scene);
        }
    }
}
