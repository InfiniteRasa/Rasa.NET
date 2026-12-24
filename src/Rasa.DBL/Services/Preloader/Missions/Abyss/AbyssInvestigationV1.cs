using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using G = AbyssGarrisonV1;

    /// <summary>The Garrison assignments that open after Melbourne's briefing.</summary>
    internal static class AbyssInvestigationV1
    {
        public const uint Investigation = 1790, Strike = 1822, Equipment = 1823, DrugWar = 1987;
        public const uint Thorp = 810051, Jedron = 810052, Lethazee = 810053, Illthar = 810054;
        public const uint Bravak = 810055, Darkthresh = 810056, Guard = 810057, Enhanced = 810058;
        public static readonly ScenePosition ThorpAt = new(88, 329, -336);
        public static readonly ScenePosition JedronAt = new(61, 302.68f, 290);
        public static readonly ScenePosition GuardAt = new(152, 321, -208);

        // Package 2532 is the Bane keyboard's objective conversation, with no creature row.
        // ESTIMATE. Braden's enemies enter with their own step. Only the guard of the wire
        // maze needs a public pool, so it can produce a PlayerDetected event.
        private static AbyssEncounterV1 Actors => new(G.Map)
        {
            Contacts =
            {
                new(Thorp, "Agent Casey Thorp - Garrison, incubation", 10529, 810009, ThorpAt, 2529),
                new(Jedron, "Lieutenant Jedron - Garrison, landing zone", 10530, 810024, JedronAt, 2531)
            },
            Enemies =
            {
                new(Lethazee, "Lethazee - Garrison security", 10246, 21882, 50, 23000, 540, 34, 56028, 68060),
                new(Illthar, "Illthar - Garrison security", 10245, 10504, 50, 23000, 540, 53004, 53001),
                new(Bravak, "General Bravak - Garrison control tower", 10538, 10504, 50, 28000, 600, 53004, 53001),
                new(Darkthresh, "Drug Lord Darkthresh - Garrison harvest", 10532, 21882, 50, 28000, 600, 34, 56028, 68060),
                new(Guard, "Dybukkar Guard - laser maze", 10249, 20757, 50, 9700, 500, 53001, 53002),
                new(Enhanced, "Dybukkar Enhanced Thrax - harvest", 10527, 20757, 50, 13200, 560, 53001, 53002)
            },
            Groups = { new(Guard, Guard, GuardAt, Seconds: 90) }
        };

        // Client missionobjective 1790. Positions are ESTIMATE on Security, Maintenance A,
        // Operations, Super Soldier Incubation and the Security Overlook.
        internal static readonly (uint Label, ScenePosition At)[] Stops =
        {
            (20949, new(-65, 321.61f, -513)),
            (20951, new(-90, 319.62f, -512)),
            (20953, new(-103, 320.8f, -510)),
            (20955, new(-99, 319.99f, -493)),
            (20963, new(-80, 329, -470)),
            (20965, new(-79, 329, -455)),
            (20967, new(-52, 321.61f, -441)),
            (20969, new(-44, 321.61f, -439)),
            (20971, ThorpAt),
            (20982, new(98, 320.73f, -308)),
            (20984, new(106, 320.13f, -304)),
            (20986, new(106, 320.61f, -292)),
            (20988, new(94, 320.61f, -292)),
            (20990, new(82, 329, -256)),
            (20992, new(32, 329.59f, -63))
        };

        public static void Up(MigrationBuilder migration)
        {
            Actors.Up(migration);
            Investigate(migration);
            AbyssWeakSideBlitzV1.Add(migration);
            AbyssDrugWarV1.Add(migration);
            AbyssDemolitionV1.Add(migration);
        }

        private static void Investigate(MigrationBuilder migration)
        {
            const uint id = Investigation;
            var mission = new AbyssMissionDataV1(migration, id, "The Dybukkar Investigation", 17891, G.Colonel, null, 50);
            mission.Prerequisite(G.Briefing);
            mission.RadioCompletion();
            mission.Reward(140000, 12500, new uint[] { 48061, 48161, 50532, 50563 });
            mission.Scenario(1, "Infiltrate Dybukkar Garrison", 15);
            for (var n = 1U; n <= Stops.Length; n++)
            {
                var (label, at) = Stops[n - 1];
                mission.Objective(n, label, label + 1, n - 1, n == 1 ? MissionObjectiveState.Incomplete : MissionObjectiveState.Inactive);
                mission.Mark(n, at, map: G.Map);
            }
            const string first = "lethazee-override", second = "illthar-key";
            for (var n = 1U; n <= Stops.Length; n++)
            {
                mission.Transition(n);
                if (n == 9 || n == 13)
                    mission.Conversation(n, n == 9 ? 2529U : 2532U);
                else
                    mission.Result(n, n);
                if (n == 2 || n == 8)
                    mission.Spend(id, n, n == 2 ? first : second);
                if (n == 15)
                    mission.Pay(n);
                else
                    mission.Next(n, n + 1, n == 2 || n == 8 ? 2U : 1U);
            }

            var scene = AbyssSquadV1.Scene(G.Map);
            ScenePosition At(int n) => Stops[n - 1].At;
            scene.Issued(first, 118802);
            scene.Issued(second, 118818);
            scene.Device("override-crate", id, 1, 1, At(1), 7904, 278, 200, 201).Character.Add(
                new IssueMissionItemIntent("take-override", id, first, 118802, 1));
            scene.Device("security-override", id, 2, 2, At(2), 11309, 324, key: 118802);
            scene.Device("planet-scan", id, 3, 3, At(3), 25891, 323, used: null);
            scene.Device("security-door-1", id, 4, 4, At(4), 9337, 325, 31, 91);
            scene.Fight("lethazee", id, Lethazee, At(5), 4, 5, 5);
            scene.Device("key-crate", id, 6, 6, At(6), 7904, 274, 200, 201).Character.Add(
                new IssueMissionItemIntent("take-security-key", id, second, 118818, 1));
            scene.Fight("illthar", id, Illthar, At(7), 6, 7, 7);
            scene.Device("security-door-2", id, 8, 8, At(8), 9337, 325, 31, 91, key: 118818);
            scene.Device("bane-teleporter", id, 10, 10, At(10), 8044, 161, 56, 55);
            scene.Device("security-monitor-1", id, 11, 11, At(11), 12986, 0);
            scene.Device("hack", id, 12, 12, At(12), 7468, 330);
            scene.Terminal("download", id, 13, At(13), 10519, 2532);
            scene.Device("security-monitor-2", id, 14, 14, At(14), 12987, 0);
            scene.Device("contact-hq", id, 15, 15, At(15), 7469, 329);
            AbyssDemolitionV1.Credit(scene, 3, 145);
            AbyssDemolitionV1.Credit(scene, 10, 146);
            mission.Sources(id, "17891, 15 objectives. Thorp 10529/2529 and computer 2532. Key classes 28446 and 28472, " +
                "crate names 278 and 274. Creature 10245 is Illthar in the name table and Ilthar in the log.",
                "The_Dybukkar_Investigation", "Colonel Braden to Headquarters, 12500 credits. Leads to The Drug War.",
                "After the briefing. Level 50, 140000 XP and one weapon. Lethazee's key 118802 at the first crate, " +
                "Ilthar's 118818 at the second. Actors, looks, stats, device classes, order and exact positions.");
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration)
        {
            AbyssDemolitionV1.CrossCredit(migration, false);
            foreach (var mission in new[] { DrugWar, Equipment, Strike, Investigation })
                AbyssMissionDataV1.Remove(migration, mission);
            Actors.Down(migration);
        }
    }
}
