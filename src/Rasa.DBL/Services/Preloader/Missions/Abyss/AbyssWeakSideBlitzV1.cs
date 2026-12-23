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

    /// <summary>Track each existing turret separately in this squad's Repair Yard.
    /// The four kills can be in any order. The log shows their individual and aggregate state.</summary>
    internal static class AbyssWeakSideBlitzV1
    {
        private const uint Mission = I.Strike, Turrets = 4, AllClear = 18, Tower = 114;
        private static readonly ScenePosition[] Brains =
        {
            new(24, 329.59f, -65), new(40, 329.59f, -67), new(32, 329.59f, -69)
        };

        // The last three turrets are mounted about 5 m up. Put their markers on
        // the walkable floor immediately below them, rather than in the air.
        private static readonly (uint Pool, ScenePosition At)[] Batteries =
        {
            (592335, new(-61, 279.55f, -18)), (592336, new(13, 293.84f, 96)),
            (592334, new(-78, 306.06f, 168)), (592337, new(112, 305.81f, 158))
        };

        public static void Add(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Mission, "Weak Side Blitz", 18504, G.General, I.Jedron, 50);
            mission.Prerequisite(G.Briefing);
            mission.Reward(140000, 10000, new uint[] { 48061, 48161, 50532, 50563 });
            mission.Scenario(1, "The three alert brains", 3);
            mission.Scenario(2, "The landing zone and control tower", 4);
            mission.Scenario(Tower, "General Bravak defends the tower", 0);
            var scene = AbyssSquadV1.Scene(G.Map);
            var labels = new uint[] { 18512, 21014, 21016, 21019, 21021, 21023, 21025, 21027,
                21029, 21031, 21033, 21035, 21038, 21040, 21042, 21044 };
            for (var n = 2U; n <= 17; n++)
            {
                var label = labels[n - 2];
                mission.Objective(n, label, label + 1, n - 2,
                    n == 2 ? MissionObjectiveState.Incomplete : MissionObjectiveState.Inactive,
                    counterTextId: n == 2 ? 18517U : n == Turrets ? 21018U : null);
                if (n != Turrets)
                    mission.Transition(n);
            }
            mission.Objective(AllClear, 21016, 21017, 16, MissionObjectiveState.Inactive, required: false);
            mission.Transition(AllClear);
            mission.ObjectiveState(AllClear, Turrets, MissionObjectiveState.Completed);
            mission.Next(AllClear, 9);
            scene.HiddenObjectiveIds = new() { AllClear };
            scene.ExistingFactObjectiveIds = new() { 5, 6, 7, 8 };
            scene.ObjectiveAggregations = new()
            {
                [Turrets] = new MissionObjectiveAggregation(new uint[] { 5, 6, 7, 8 }, 4, 0)
            };

            for (var brain = 1U; brain <= Brains.Length; brain++)
            {
                var at = Brains[brain - 1];
                mission.Result(2, brain, 3, brain);
                mission.Mark(2, at, brain, 4, G.Map);
                scene.Target($"brain-{brain}", Mission, 2, brain, at, 7502, 0, 800);
                AbyssDemolitionV1.Credit(scene, brain, 146 + brain);
            }
            mission.Next(2, 3);
            mission.Reach(3, G.Map, G.Tunnel.End, 7);
            mission.Next(3, Turrets);
            mission.Mark(Turrets, G.Ramp.End, radius: 90, map: G.Map);
            for (var n = 5U; n <= 8; n++)
            {
                var (pool, at) = Batteries[n - 5];
                mission.Next(3, n, 3 + 2 * (n - 5));
                mission.Progress(n, MissionProgressEventKind.SpawnPoolCleared, pool, null);
                mission.Mark(n, at, map: G.Map);
                var destroyed = 100 + n;
                mission.Scenario(destroyed, $"Turret {n - 4} down", 0);
                mission.Start(n, destroyed);
                scene.Sequences[destroyed] = new SceneSequenceDefinition();
                AbyssDemolitionV1.Credit(scene, destroyed, 150 + n);
            }
            mission.Next(3, AllClear, 11);
            mission.Reach(9, G.Map, new(69, 298.93f, 196), 10);
            mission.Next(9, 10);
            mission.Reach(10, G.Map, new(69, 301.68f, 228), 10);
            mission.Next(10, 11);
            Airstrike(mission, scene);
            mission.Conversation(13, 2531);
            mission.Mark(13, I.JedronAt, map: G.Map);
            mission.Next(13, 14);
            mission.Reach(14, G.Map, new(19, 303.06f, 334), 10);
            mission.Next(14, 15);
            mission.Start(14, Tower, 3);
            scene.Sequences[Tower] = new SceneSequenceDefinition();
            var general = new ScenePosition(17, 305.31f, 344);
            scene.Fight("bravak", Mission, I.Bravak, general, Tower, 15, 3, scenario: 2);
            mission.Mark(15, general, map: G.Map);
            mission.Result(15, 3, scenario: 2);
            mission.Next(15, 16);
            mission.Reach(16, G.Map, new(9, 305.81f, 358), 6);
            mission.Next(16, 17);
            var control = new ScenePosition(-5, 303.06f, 358);
            mission.Mark(17, control, map: G.Map);
            scene.AddObject(new SceneActorDefinition("dock", SceneActorKind.Object, 29337,
                new(7, 304.43f, 362), InitiallyInteractable: false, InitialObjectState: 55, NameOverrideId: 334));
            scene.Device("locks", Mission, 17, 17, control, 7468, 333, scenario: 2, step: 4)
                .World.Add(new TransitionObjectStateIntent("release-dropships", "dock", 56));
            mission.Result(17, 4, scenario: 2);
            mission.Pay(17);
            mission.Sources(Mission, "18504, 18512-18517 and 21014-21045. Four numbered turret objectives, " +
                "beacon and flare classes 29344/29345, Jedron 10530/2531. Existing batteries 592334-592337.",
                "Weak_Side_Blitz", "General D'Amato sends the squad to Lieutenant Jedron. 10000 credits.",
                "After the briefing. Level 50, 140000 XP and one weapon. Three brains at 800 HP, two launchers, " +
                "control and dock models, positions, Bravak's look and stats. The flare destroys both launchers.");
            mission.Enable(scene);
        }

        private static void Airstrike(AbyssMissionDataV1 mission, MissionSceneDefinition scene)
        {
            var beacon = new ScenePosition(67, 301.68f, 250);
            var flare = new ScenePosition(55, 302.43f, 274);
            scene.Supply(Mission, "beacon", 122712);
            scene.Supply(Mission, "flare", 122713);
            scene.Device("beacon-site", Mission, 11, 11, beacon, 9474, 123, 119, 121, key: 122712, scenario: 2, step: 1);
            mission.Result(11, 1, scenario: 2);
            mission.Mark(11, beacon, map: G.Map);
            mission.Spend(Mission, 11, "beacon");
            mission.Next(11, 12, 2);
            var strike = scene.Device("flare-site", Mission, 12, 12, flare, 23150, 0, 119, 121, key: 122713, scenario: 2, step: 2);
            // Keep the 22 m launcher models clear of the beacon and of each other.
            void Launcher(string role, ScenePosition at, uint piece)
            {
                scene.AddObject(new SceneActorDefinition(role, SceneActorKind.Object, 21873, at,
                    InitiallyInteractable: false, InitialObjectState: 110));
                strike.World.Add(new TransitionObjectStateIntent($"strike-{role}", role, 2));
                AbyssDemolitionV1.Credit(scene, 12, piece);
            }
            Launcher("west-launcher", new(47, 302.18f, 246), 150);
            Launcher("east-launcher", new(83, 303.43f, 244), 151);
            mission.Result(12, 2, scenario: 2);
            mission.Mark(12, flare, map: G.Map);
            mission.Spend(Mission, 12, "flare");
            mission.Next(12, 13, 2);
        }
    }
}
