using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = Rasa.Missions.Content.Marshes.MarshesDefenceScene;
    using N = AbyssCrossingNpcsV1;

    /// <summary>
    /// Carr stays at the outpost to serve other players while each assignment defends the east tunnel.
    /// The client has a single hold objective. Hidden 2 starts the clock on reaching the entrance.
    /// The turret is the defended position. Losing it fails 1. Walking away does not pause the clock.
    /// </summary>
    public static class AbyssCrossingGuardV1
    {
        public const uint MissionId = 1477;
        private const uint Hold = 1, Arrive = 2, Entrance = 1, Start = 1, Held = 2;
        private const uint LightTurret = 550006, Soldier = 531001;
        public static readonly ScenePosition At = new(34, 515.3f, -186);
        private static readonly ScenePosition[] Attackers = { new(44, 513.2f, -186), new(48, 512.3f, -184) };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Crossing Guard", 13156, N.Carr, N.Carr, 45);
            mission.Reward(120000, 6750, new uint[] { 12135, 12023, 11987, 12125 });
            mission.Scenario(Start, "Begin the defence at the east tunnel", 0);
            mission.Scenario(Held, "Hold the tunnel for three minutes", 1);

            mission.Objective(Hold, 13161, 13162, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Arrive, 13161, 13162, 1, MissionObjectiveState.Incomplete, required: false);
            mission.Area(Entrance, AbyssMissionDataV1.MapContextId, At.X, At.Y, At.Z, 8, 5);
            mission.Transition(Arrive);
            mission.EnterArea(Arrive, Entrance);
            mission.Action(Arrive, 1, MissionActionKind.StartScenario, scenario: Start);

            mission.Transition(Hold);
            mission.Progress(Hold, MissionProgressEventKind.ScenarioEvent, 1, null, counter: Held);
            mission.Action(Hold, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Indicator(Hold, 1, At.X, At.Y, At.Z, 8);
            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1477",
                "Title 13156. Objective 13161/13162 requires a three-minute defence of the tunnel at Charon's Crossing. Sergeant Carr is 9225.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Updates/2008-02-26",
                "Patch notes on Crossing Guard say Sergeant Carr can complete the mission while others are still on it.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssCrossingGuardV1",
                "ESTIMATE. Level 45, 120000 XP, 6750 credits and one weapon. Carr at Charon Outpost. " +
                "Hidden 2 starts the personal defence at the east entrance. Two Thrax Soldiers at 0, 60 and 120 s. " +
                "The Abyss light turret must survive. No separate penalty for leaving the area.", 0.3);
            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            const int waves = 3;
            var scene = new MissionSceneDefinition
            {
                Script = "marshes.defence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { Arrive },
                DefeatSequences = new(),
                Names = new()
                {
                    [D.Mission] = MissionId, [D.Locate] = Hold, [D.Defend] = Hold,
                    [D.Start] = Start, [D.Waves] = waves, [D.Hold] = 180000, [D.Outcome] = Held, [D.Step] = 1
                }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            scene.Sequences[Start] = new SceneSequenceDefinition();
            scene.Sequences[D.HoldTimerSequence] = new SceneSequenceDefinition();
            var defeat = 100U;
            void Add(string role, uint creature, ScenePosition at)
            {
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, creature, at, InitiallyInteractable: false);
                scene.DefeatSequences[role] = ++defeat;
                scene.Sequences[defeat] = new SceneSequenceDefinition();
            }

            Add(D.Leader, LightTurret, At);
            for (var wave = 1; wave <= waves; wave++)
            {
                scene.Names[D.After(wave)] = (uint)(wave - 1) * 60000;
                scene.Sequences[D.WaveTimerSequence(wave)] = new SceneSequenceDefinition();
                for (var member = 0; member < Attackers.Length; member++)
                    Add(D.WaveRole(wave, member + 1), Soldier, Attackers[member]);
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
