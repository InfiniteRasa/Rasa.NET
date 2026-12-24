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

    /// <summary>Mikan's doors in the order of the briefing. Danaher controls the last one.</summary>
    internal static class AbyssKeysToTheCityV1
    {
        private const uint Mission = T.Keys;
        private static readonly ScenePosition[] Machines =
        {
            new(188, 40.53f, -5), new(183, 40.5f, -26), new(164, 40.5f, -23)
        };

        public static void Add(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Mission, "Keys To The City", 11008, T.Mikan, T.Danaher, 47);
            mission.Reward(110000, 8800, new uint[] { 32846, 46190, 11690, 31281 });
            mission.Scenario(1, "The flares, alarm and monitors", 3);
            mission.Scenario(2, "Security machines destroyed", 3);
            mission.Scenario(3, "The Sweeper defeated", 1);
            mission.Scenario(13, "Patch sends the Sweeper", 0);
            mission.Scenario(14, "The Brann flare sets off the alarm", 0);
            mission.Objective(5, 11164, 11165, 0, MissionObjectiveState.Incomplete, counterTextId: 20374);
            mission.Objective(6, 11166, 11167, 1, MissionObjectiveState.Inactive);
            mission.Objective(7, 11168, 11169, 2, MissionObjectiveState.Inactive, counterTextId: 11170);
            mission.Objective(8, 11171, 11172, 3, MissionObjectiveState.Inactive);
            mission.Objective(3, 11097, 11098, 4, MissionObjectiveState.Inactive);
            mission.Objective(4, 11100, 11101, 5, MissionObjectiveState.Inactive, counterTextId: 11684);
            foreach (var n in new uint[] { 5, 6, 7, 8, 3, 4 })
                mission.Transition(n);

            var scene = AbyssSquadV1.Scene(T.Map);
            var store = new ScenePosition(172, 48.5f, 133);
            var alarm = new ScenePosition(172, 48.5f, 86);
            const string flare = "brann-flare";
            scene.Issued(flare, 97515);
            scene.Device("storage", Mission, 5, 5, store, 7931, 0, 200, 201, step: 1)
                .Character.Add(new IssueMissionItemIntent("take-brann-flare", Mission, flare, 97515, 1));
            mission.Result(5, 1, 1);
            mission.Mark(5, store, map: T.Map);
            mission.Next(5, 6);
            scene.AddObject(new SceneActorDefinition("alarm", SceneActorKind.Object, 24679, new(171, 48.5f, 73),
                InitiallyInteractable: false, InitialObjectState: 55));
            scene.AddObject(new SceneActorDefinition("smoke", SceneActorKind.Object, 23150, alarm,
                InitialObjectState: 119, KeyItemTemplateId: 97515, UseAction: new SceneObjectAction(Mission, 6, 6, 1, MaxUseHeight: 3)));
            scene.Sequences[6] = new SceneSequenceDefinition { Signals = { new SceneMissionSignal(Mission, 1, 2) } };
            scene.Sequences[14] = AbyssObjectivesV1.Switch("smoke", 121);
            scene.Sequences[14].World.Add(new TransitionObjectStateIntent("alarm-lit", "alarm", 56));
            mission.Result(6, 2);
            mission.Mark(6, alarm, map: T.Map);
            mission.Spend(Mission, 6, flare);
            mission.Start(6, 14, 2);
            mission.Next(6, 7, 3);
            for (var n = 1U; n <= Machines.Length; n++)
            {
                var at = Machines[n - 1];
                scene.Target($"security-{n}", Mission, 7, 20 + n, at, 24050, 0, 900, scenario: 2, step: n);
                mission.Result(7, n, 3, n, scenario: 2);
                mission.Mark(7, at, n, 4, T.Map);
            }
            mission.Next(7, 8);
            var control = new ScenePosition(147, 40.04f, -24);
            scene.Device("monitor", Mission, 8, 8, control, 24712, 6, step: 3);
            mission.Result(8, 3);
            mission.Mark(8, control, map: T.Map);
            mission.Next(8, 3);
            mission.Conversation(3, 1547);
            mission.Mark(3, T.DanaherAt, map: T.Map);
            mission.Next(3, 4);
            mission.Start(3, 13, 3);
            scene.Sequences[13] = new SceneSequenceDefinition();
            var sweeper = new ScenePosition(114, 48.5f, -123);
            scene.Fight("sweeper", Mission, T.Sweeper, sweeper, 13, 4, 1, scenario: 3);
            mission.Result(4, 1, 1, scenario: 3);
            mission.Mark(4, sweeper, map: T.Map);
            mission.Pay(4);
            mission.Sources(Mission, "11008 and objectives 5, 6, 7, 8, 3 and 4. Mikan 9434, Danaher 9432/1547, " +
                "the Sweeper 9438. MisTampeiFlaresDoorOpeners 25625. The first store, the alarm and three doors are in the briefing.",
                "Keys_to_the_City", "Mikan to Danaher. 110000 XP, 8800 credits. Mech gloves 2, Stealth legs 6, " +
                "Graviton vest 1, Motor Assist helmet 7. Opens Open Says Me.",
                "Level 47 and templates 32846, 46190, 11690 and 31281 matching those armour versions. " +
                "Three machines at 900 HP, one flare, the Sweeper's appearance and combat values, placements and door positions.");
            mission.Enable(scene);
        }
    }
}
