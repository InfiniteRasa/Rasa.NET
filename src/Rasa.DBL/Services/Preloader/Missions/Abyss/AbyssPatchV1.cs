using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;


namespace Rasa.Services.Preloader.Missions.Abyss
{
    using T = AbyssTampeiiV1;

    /// <summary>Schayes' squad encounter. Everyone owns their journal and turn-in. The arena,
    /// its opponents and clock are shared in the copy (TampeiiPatch).</summary>
    public static class AbyssPatchV1
    {
        public const uint Mission = T.Patch;
        public const uint First = 810074, Interface = 810078, Defender = 810079;
        public const uint StartBonus = 19;
        // The original 25980 mesh extends 9–56 m west of its marker, outside the room at the first firewall.
        public const uint Pylon = 24050, Computer = 26027, FirewallName = 315, MainframeName = 316;
        public static readonly ScenePosition Entry = new(-64, 0, 268);
        public static readonly ScenePosition Centre = new(-64, 1.32f, 314);
        public static readonly ScenePosition[] Pillars =
        {
            new(-83, 0, 295), new(-83, 0.70f, 326), new(-45, 0.70f, 326), new(-45, 0, 295)
        };

        private static AbyssEncounterV1 Actors => new(T.Map)
        {
            Enemies =
            {
                new(First, "Glytch - Patch's lair", 9493, 6961, 48, 26000, 540, 53035, 53036),
                new(First + 1, "Amp - Patch's lair", 9492, 6961, 48, 26000, 540, 53035, 53036),
                new(First + 2, "Switch - Patch's lair", 9494, 6961, 48, 26000, 540, 53035, 53036),
                new(First + 3, "Current - Patch's lair", 9495, 6961, 48, 26000, 540, 53035, 53036),
                new(Interface, "Interface - Patch's lair", 9498, 10315, 48, 32000, 600, 53035, 53036),
                new(Defender, "Warden Bot - Patch's reinforcements", 8047, 6961, 47, 11000, 380, 53035, 53036)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            Actors.Up(migration);
            var mission = new AbyssMissionDataV1(migration, Mission, "Patches to Ashes", 11212, T.Schayes, T.Schayes, 48);
            mission.Reward(110000, 8800, new uint[] { 33104, 25784, 22167, 36807 });
            mission.Objective(7, 11785, 11786, 0, MissionObjectiveState.Incomplete);
            mission.Objective(2, 11773, 11774, 1, MissionObjectiveState.Inactive, counterTextId: 11789);
            mission.Objective(3, 11775, 11776, 2, MissionObjectiveState.Inactive, counterTextId: 11787);
            mission.Objective(4, 11777, 11778, 3, MissionObjectiveState.Inactive, counterTextId: 11790);
            mission.Objective(5, 11779, 11780, 4, MissionObjectiveState.Inactive, counterTextId: 11788);
            mission.Objective(1, 11783, 11784, 5, MissionObjectiveState.Inactive, counterTextId: 11792, counter1TextId: 11791, counter2TextId: 11793);
            mission.Objective(8, 20175, 20176, 6, MissionObjectiveState.Inactive);
            var labels = new uint[] { 20238, 20241, 20243, 20245, 20247, 20335, 20393, 20395, 20397, 20399 };
            for (var n = 9U; n <= 18; n++)
                mission.Objective(n, labels[n - 9], labels[n - 9] + 1, n - 2, MissionObjectiveState.Inactive, required: false);
            mission.Objective(StartBonus, 20175, 20176, 17, MissionObjectiveState.Inactive, required: false);
            foreach (var n in new uint[] { 7, 1, 8, StartBonus })
                mission.Transition(n);
            mission.Reach(7, T.Map, Entry, 11);
            mission.Next(7, 2);
            mission.Next(7, 8, 3);
            for (var n = 2U; n <= 5; n++)
            {
                mission.Transition(n);
                mission.Scenario(n, $"Warden wave {n - 1}", 1);
                mission.Result(n, 1, 1, scenario: n);
                mission.Mark(n, Pillars[n - 2], radius: 9, map: T.Map);
                mission.Next(n, n == 5 ? 1 : n + 1);
            }
            mission.Next(5, StartBonus, 3);
            mission.Scenario(1, "The central processor and Interface", 2);
            mission.Result(1, 1, 2);
            mission.Result(1, 2, 2, 2);
            mission.Mark(1, Centre, radius: 10, map: T.Map);
            mission.ObjectiveState(8, 1, MissionObjectiveState.Completed);
            mission.Pay(8);
            for (var i = 0U; i < Pillars.Length; i++)
                mission.Mark(8, Pillars[i], i + 1, 5, T.Map);

            // Losing a window fails just its bonus. After the fifth, 14 and the four
            // "Bonus Attempts Failed" objectives offer an untimed way to finish.
            mission.Scenario(StartBonus, "Interface down, firewalls exposed", 1);
            mission.Result(StartBonus, 1, scenario: StartBonus);
            mission.Next(StartBonus, 9);
            for (var n = 9U; n <= 14; n++)
            {
                mission.Transition(n);
                mission.ObjectiveState(n, 1, MissionObjectiveState.Completed);
                mission.Mark(n, Centre, radius: 12, map: T.Map);
                if (n == 14)
                    break;
                mission.Scenario(n, $"Bonus attempt {n - 8} elapsed", 1);
                mission.Transition(n, 2, 2, MissionObjectiveState.Failed);
                mission.Result(n, 1, scenario: n, transition: 2);
                mission.Next(n, n + 1, transition: 2);
            }
            for (var i = 0U; i < Pillars.Length; i++)
            {
                var n = 15 + i;
                mission.Next(13, n, 3 + i * 2, 2);
                mission.Transition(n);
                mission.Scenario(n, $"Last chance firewall {i + 1}", 1);
                mission.Result(n, 1, scenario: n);
                mission.Mark(n, Pillars[i], map: T.Map);
            }
            var scene = AbyssSquadV1.Scene(T.Map);
            scene.HiddenObjectiveIds = new() { StartBonus };
            scene.CounterGroups = new() { [1] = new() { new() { 1 }, new() { 2 } } };
            mission.Sources(Mission, "11212. Schayes 9435, Glytch 9493, Amp 9492, Switch 9494, Current 9495, Interface 9498. " +
                "Patch and Interface counters, bonus 9 to 13, last chance 14 and 15 to 18. Firewall 315 and mainframe 316.",
                "Patches_to_Ashes", "110000 XP, 8800 credits. Mech legs 2, Graviton helmet 5, Hazmat helmet 4, Reflective legs 3. " +
                "Five waves, four firewalls with adds, about a minute for the processor. Keep a member in the room.",
                "Level 48, versions 33104, 25784, 22167 and 36807. Order, positions and combat stats. 120 seconds for the " +
                "pylons, 60 for the CPU, five windows then four untimed pylons. No separate bonus amount documented.");
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration)
        {
            AbyssMissionDataV1.Remove(migration, Mission);
            Actors.Down(migration);
        }
    }
}
