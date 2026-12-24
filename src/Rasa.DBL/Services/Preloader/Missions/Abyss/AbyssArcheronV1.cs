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
    /// Archeron Outpost. Bueller's second hunt follows the return of the schematics. Erowid
    /// and Melbourne are independent. The six CPU objectives are in the open-map Underground.
    /// The follow-up objectives in the Garrison use squad map 2190.
    /// </summary>
    public static class AbyssArcheronV1
    {
        private const uint Map = AbyssMissionDataV1.MapContextId;
        public const uint Bueller = 810041, Erowid = 810042, Melbourne = 810043;
        public const uint Grimor = 810044, Hoktul = 810045, Lagrotz = 810046, Gnull = 810047, Tick = 810048;
        public const uint Plan = 1917, Demons = 1931, Ticking = 1935, Tormenter = 1938, Shock = 1934;
        internal const string ListPage = "Archeron_Outpost_mission_list";

        public static readonly ScenePosition GrimorAt = new(-403, 527.65f, 315);
        public static readonly ScenePosition HoktulAt = new(138, 541.78f, 271);
        public static readonly ScenePosition LagrotzAt = new(237, 539.90f, 364);
        public static readonly ScenePosition GnullAt = new(-98, 555.09f, 563);
        public static readonly ScenePosition TickAt = new(-218, 553.35f, 575);
        public static readonly ScenePosition[] Clusters =
        {
            new(306, 513.61f, 218), new(318, 509.62f, 236), new(340, 505.61f, 218),
            new(362, 505, 202), new(350, 505.64f, 246), new(358, 505.61f, 282)
        };

        // ESTIMATE. Same Grenadier boss class and actions as Defiler Sedge in Crucible.
        // Keep Hoktul between the pillbox and bridge, clear of the pillbox's existing pool.
        private static AbyssEncounterV1 Actors => new(Map)
        {
            Contacts =
            {
                new(Bueller, "Sergeant Bueller - Archeron", 10429, 810024, new(-100, 555.47f, 288)),
                new(Erowid, "Trader Erowid - Archeron", 10431, 510053, new(-97, 555.47f, 291)),
                new(Melbourne, "Captain Melbourne - Archeron", 9744, 810009, new(-112, 554.34f, 300))
            },
            Enemies =
            {
                new(Grimor, "Overfiend Grimor - Abyss, Jump", 9181, 21882, 46, 18500, 400, 34, 56028, 68060),
                new(Hoktul, "Overseer Hoktul - Dybukkar Cavern", 9854, 21882, 46, 18500, 400, 34, 56028, 68060),
                new(Lagrotz, "Maxxum Lagrotz - Dybukkar Cavern", 9853, 21882, 46, 18500, 400, 34, 56028, 68060),
                new(Gnull, "Tormenter Gnull - Brimstone Falls", 9183, 10504, 46, 17500, 400, 53004, 53001),
                new(Tick, "Platinum Barb Tick - Brimstone Falls", 8147, 7236, 44, 8919, 420, 55043)
            },
            Groups =
            {
                new(Grimor, Grimor, GrimorAt, Seconds: 90), new(Hoktul, Hoktul, HoktulAt, Seconds: 90),
                new(Lagrotz, Lagrotz, LagrotzAt, Seconds: 90), new(Gnull, Gnull, GnullAt, Seconds: 90),
                new(Tick, Tick, TickAt, 4)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            Actors.Up(migration);
            Retrieve(migration, Plan, "The Man With The Plan", 19940, Bueller, 1, 20069, 20070,
                29086, 121865, "garrison-schematics", Grimor, GrimorAt, 1, 100,
                "The mission calls the Thrax Overseer Grimor. Creature name 9181 reads Overfiend Grimor. Schematics 29086/121865.",
                "Bueller sends the player for the plan before Demons Of Dybukkar.",
                "Grenadier boss in the Jump cavern west of Archeron.");
            Commanders(migration);
            Retrieve(migration, Ticking, "Tick-Tick-Ticking In My Head", 20211, Erowid, 2, 20218, 20219,
                29099, 121933, "barb-tick-glands", Tick, TickAt, 12, 75,
                "The log asks for a dozen venom glands from Barb Ticks beside the lava falls. Objective 2 is the only one. " +
                "Barb Tick Venom Gland 29099/121933 matches the log.", "Trader Erowid offers the hunt.",
                "Four Platinum Barb Ticks like the Magma Caverns row 678031, 45 s refill.");
            Retrieve(migration, Tormenter, "The Tormenter", 20230, Erowid, 1, 20236, 20237,
                29106, 121937, "erowid-backpack", Gnull, GnullAt, 1, 100,
                "Tormenter Gnull 9183 stole Trader Erowid's Backpack 29106/121937 at Brimstone Falls.",
                "Trader Erowid gives The Tormenter.", "Thrax rifle boss on the eastern bank, 90 s refill.");
            CpuClusters(migration);
        }

        private static void Retrieve(MigrationBuilder migration, uint id, string name, uint title, uint giver,
            uint objective, uint label, uint body, uint itemClass, uint template, string key, uint enemy, ScenePosition at,
            uint count, int chance, string clue, string giverNote, string details)
        {
            var mission = new AbyssMissionDataV1(migration, id, name, title, giver, giver, 46);
            var choices = id == Plan ? new uint[] { 11933, 12041, 12063, 12087 } : new uint[] { 19693, 24364, 33749, 39876 };
            mission.Reward(120000, 6900, choices);
            mission.Objective(objective, label, body, 0, MissionObjectiveState.Incomplete);
            mission.Transition(objective);
            mission.Progress(objective, MissionProgressEventKind.ItemAcquired, itemClass, count);
            mission.Action(objective, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Mark(objective, at, radius: 12);
            mission.Sources(id, $"{title}, {label}/{body}. {clue}", ListPage, giverNote,
                $"Level 46, 120000 XP, 6900 credits and one of {string.Join(", ", choices)}. {details} " +
                $"NPC looks, enemy stats and exact spots. {chance}% personal drop, kept on abandon.");
            mission.Enable(new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { objective },
                Items = new() { AbyssObjectivesV1.Drop(key, template, count, enemy, objective, chance: chance) }
            });
        }

        private static void Commanders(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Demons, "Demons Of Dybukkar", 20120, Bueller, Bueller, 46);
            mission.Prerequisite(Plan);
            mission.Reward(130000, 6900, new uint[] { 11927, 12007, 12035, 12093 });
            var scene = new MissionSceneDefinition();
            foreach (var (objective, name, body, target, at) in new[]
            {
                (1U, 20128U, 20129U, Hoktul, HoktulAt), (2U, 20130U, 20131U, Lagrotz, LagrotzAt)
            })
            {
                mission.Objective(objective, name, body, objective - 1, MissionObjectiveState.Incomplete);
                mission.Transition(objective);
                mission.Progress(objective, MissionProgressEventKind.CreatureKilled, target, null);
                mission.Action(objective, 1, MissionActionKind.GrantReward, reward: 1);
                mission.Mark(objective, at, radius: 12);
                scene.Credit[objective] = new(MissionCreditMode.NearbyParty, 200);
            }
            mission.Sources(Demons, "20120, 20128-20131. Hoktul 9854 and Lagrotz 9853 at the forward camp in Dybukkar Cavern.",
                ListPage, "Bueller gives Demons after The Man With The Plan.",
                "Level 46, 130000 XP, 6900 credits and a weapon. Two Grenadier bosses at the approaches, fixed pools " +
                "instead of patrols. Either order, 200 m squad credit, 90 s refill.");
            mission.Enable(scene);
        }

        private static void CpuClusters(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Shock, "Shock To The System", 20192, Melbourne, Melbourne, 46);
            mission.Reward(120000, 6900, new uint[] { 11913, 12051, 12053, 12083 });
            mission.Scenario(1, "Destroy a Bane CPU cluster", 6);
            var scene = AbyssObjectivesV1.Sequence(Map);
            // The first two text pairs have a gap in missionobjective.pyo.
            uint[] labels = { 20197, 20201, 20203, 20205, 20207, 20209 };
            for (var site = 1U; site <= Clusters.Length; site++)
            {
                var label = labels[site - 1];
                var at = Clusters[site - 1];
                mission.Objective(site, label, label + 1, site - 1, MissionObjectiveState.Incomplete);
                mission.Transition(site);
                mission.Progress(site, MissionProgressEventKind.ScenarioEvent, site, null, counter: 1);
                mission.Action(site, 1, MissionActionKind.GrantReward, reward: 1);
                mission.Mark(site, at, radius: 3);
                scene.Target($"cpu-{site}", Shock, site, site, at, 7502, 312, 900);
            }
            mission.Sources(Shock, "20192, six clusters in the Dybukkar Underground. Usable name 312, Bane Central Processing Unit.",
                ListPage, "Captain Melbourne offers Shock To The System before Pipe Down.",
                "Level 46, 120000 XP, 6900 credits and a weapon. Six personal console bases 7502 with 900 HP at the " +
                "lower Bane complex, from the entrance consoles to the first assembly hall. States 110 to 2.");
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var mission in new[] { Shock, Tormenter, Ticking, Demons, Plan })
                AbyssMissionDataV1.Remove(migration, mission);
            Actors.Down(migration);
        }
    }
}
