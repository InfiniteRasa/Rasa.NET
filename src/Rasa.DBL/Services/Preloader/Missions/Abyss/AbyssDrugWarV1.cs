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
    using I = AbyssInvestigationV1;

    internal static class AbyssDrugWarV1
    {
        private const uint Mission = I.DrugWar, Soldiers = 9, Controls = 10, Confront = 1060;
        private static readonly ScenePosition[] Patrol =
        {
            new(156, 321.61f, -154), new(168, 321, -136), new(172, 321.18f, -132)
        };
        private static readonly ScenePosition[] Machinery =
        {
            new(170, 321.61f, -148), new(190, 321.56f, -134)
        };

        public static void Add(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Mission, "The Drug War", 20995, null, null, 50);
            mission.Prerequisite(I.Investigation);
            mission.RadioOfferAndCompletion(MissionOfferSourceDefinition.MissionRewarded(I.Investigation, G.Map),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, G.Map));
            mission.Reward(140000, 12500, new uint[] { 26809, 26810, 26864, 26931 });
            mission.Scenario(1, "Access production, sabotage the harvest and stop Darkthresh", 3);
            mission.Scenario(Confront, "Confront Drug Lord Darkthresh", 0);
            var scene = AbyssSquadV1.Scene(G.Map);
            // The native list has no objective 3. Failure of 8 never fails the investigation.
            mission.Objective(1, 21000, 21001, 0, MissionObjectiveState.Incomplete);
            mission.Objective(2, 21002, 21003, 1, MissionObjectiveState.Inactive);
            mission.Objective(4, 21006, 21007, 2, MissionObjectiveState.Inactive);
            mission.Objective(5, 21008, 21009, 3, MissionObjectiveState.Inactive);
            mission.Objective(6, 21010, 21011, 4, MissionObjectiveState.Inactive);
            mission.Objective(7, 21012, 21013, 5, MissionObjectiveState.Inactive);
            mission.Objective(8, 21124, 21125, 6, MissionObjectiveState.Incomplete, required: false);
            foreach (var n in new uint[] { 1, 2, 4, 5, 6, 7, 8 })
                mission.Transition(n);
            mission.Tally(scene, 4, Soldiers, 21006, 21007, 7, (uint)Patrol.Length, 2, "Enhanced Thrax defeated");
            mission.Tally(scene, 5, Controls, 21008, 21009, 8, (uint)Machinery.Length, 3, "Cultivation controls destroyed");

            const string key = "production-card";
            var crate = new ScenePosition(128, 321.61f, -194);
            var door = new ScenePosition(124, 321.61f, -168);
            scene.Issued(key, 118808);
            scene.Device("production-crate", Mission, 1, 11, crate, 7904, 276, 200, 201, signal: false)
                .Character.Add(new IssueMissionItemIntent("take-card", Mission, key, 118808, 1));
            scene.Device("production-lock", Mission, 1, 1, door, 11309, 326, key: 118808, step: 3);
            mission.Mark(1, crate, 1, 5, G.Map);
            mission.Mark(1, door, 2, 5, G.Map);
            mission.Result(1, 3);
            mission.Spend(Mission, 1, key);
            mission.Next(1, 2, 2);
            mission.ObjectiveState(8, 1, MissionObjectiveState.Completed);
            mission.Transition(8, 2, 2, MissionObjectiveState.Failed);
            mission.Progress(8, 2, MissionProgressEventKind.PlayerDetected, I.Guard, null);
            mission.Mark(8, I.GuardAt, radius: 11, map: G.Map);

            var overload = new ScenePosition(142, 321.61f, -156);
            mission.Mark(2, overload, map: G.Map);
            scene.AddObject(new SceneActorDefinition("tank", SceneActorKind.Object, 20612,
                new(147, 321.61f, -151), InitiallyInteractable: false, InitialObjectState: 186));
            scene.Device("overload", Mission, 2, 2, overload, 7469, 0, step: 1)
                .World.Add(new TransitionObjectStateIntent("rupture-tank", "tank", 2));
            AbyssDemolitionV1.Credit(scene, 2, 154);
            mission.Result(2, 1);
            mission.Next(2, 4);
            mission.Next(2, Soldiers, 3);

            for (var n = 1U; n <= Patrol.Length; n++)
            {
                var at = Patrol[n - 1];
                scene.Fight($"enhanced-{n}", Mission, I.Enhanced, at, 2, 103 + n, n, scenario: 2);
                mission.Mark(4, at, n, 8, G.Map);
            }
            mission.Next(4, 5);
            mission.Next(4, Controls, 3);
            for (var n = 1U; n <= Machinery.Length; n++)
            {
                var at = Machinery[n - 1];
                scene.Target($"cultivation-{n}", Mission, 5, 200 + n, at, 10191, 331, 1200, scenario: 3, step: n, intact: 186);
                mission.Mark(5, at, n, 5, G.Map);
                AbyssDemolitionV1.Credit(scene, 200 + n, 151 + n);
            }
            mission.Next(5, 6);
            mission.Reach(6, G.Map, new(192, 321, -168), 8);
            mission.Next(6, 7);
            mission.Start(6, Confront, 3);
            var lord = new ScenePosition(190, 321.43f, -171);
            scene.Sequences[Confront] = new SceneSequenceDefinition();
            scene.Fight("darkthresh", Mission, I.Darkthresh, lord, Confront, 7, 2);
            mission.Mark(7, lord, map: G.Map);
            mission.Result(7, 2);
            mission.Pay(7);

            mission.Sources(Mission, "20995 and objectives 1, 2, 4-8. Cultivation controls 331. Enhanced Thrax " +
                "10527, Drug Lord Darkthresh 10532, Guard 10249. Production Chamber Keycard class 28462. Wire maze at x 152 on the Garrison map.",
                "The_Drug_War", "Headquarters after The Dybukkar Investigation. Headquarters pays 12500 credits.",
                "Level 50, 140000 XP and one armour piece. A sighting by the guard fails the optional task before " +
                "the player reaches production. No documented separate payout. Card in Darkthresh's crate 276. Three soldiers, two controls, models, stats and placement.");
            mission.Enable(scene);
        }
    }
}
