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

    /// <summary>Danaher follows the player to the hall, then through the Lava Fields.
    /// The two reminders are conversations, never shortcuts past the other officers' work.</summary>
    internal static class AbyssOpenSaysMeV1
    {
        private const uint Mission = T.Open;

        public static void Add(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, Mission, "Open Says Me", 11250, T.Danaher, T.Danaher, 48);
            mission.Reward(110000, 8800, new uint[] { 49625, 15355, 11932, 48689 });
            mission.Prerequisite(T.Keys);
            mission.Scenario(11, "Danaher stops in the hall", 0);
            mission.Scenario(12, "Danaher enters the Lava Fields", 0);
            mission.Scenario(13, "Danaher inspects the magnetic seal", 0);
            mission.Objective(1, 11685, 11686, 0, MissionObjectiveState.Incomplete);
            mission.Objective(2, 11687, 11688, 1, MissionObjectiveState.Inactive);
            mission.Objective(3, 11690, 11691, 2, MissionObjectiveState.Inactive);
            mission.Objective(4, 11697, 11698, 3, MissionObjectiveState.Inactive);
            mission.Objective(5, 11700, 11701, 4, MissionObjectiveState.Inactive);
            mission.Objective(6, 20390, 20391, 5, MissionObjectiveState.Inactive);
            for (var n = 1U; n <= 6; n++)
                mission.Transition(n);
            mission.Transition(4, 2, 2);

            var scene = AbyssSquadV1.Scene(T.Map);
            T.Escort(scene, "danaher-leading", T.Danaher, T.MobileDanaher, T.DanaherAt, 0, follows: true);
            mission.Reach(1, T.Map, T.Hall);
            mission.Next(1, 2);
            mission.Start(1, 11, 3);
            T.Escort(scene, "danaher-hall", T.Danaher, T.Danaher, T.Hall, 11, "danaher-leading");
            mission.Conversation(2, 1547);
            mission.Mark(2, T.Hall, map: T.Map);
            mission.Next(2, 3);
            mission.Start(2, 12, 3);
            // The navigation mesh breaks at the threshold. Start his second leg on the far side.
            T.Escort(scene, "danaher-fields", T.Danaher, T.MobileDanaher, T.Threshold, 12, "danaher-hall", follows: true);
            mission.Reach(3, T.Map, T.Seal);
            mission.Next(3, 4);
            mission.Start(3, 13, 3);
            T.Escort(scene, "danaher-seal", T.Danaher, T.Danaher, T.Seal, 13, "danaher-fields");
            mission.Conversation(4, 1547);
            mission.Conversation(4, 1547, 880, 2);
            mission.Mark(4, T.Seal, map: T.Map);
            mission.Next(4, 5);
            mission.Next(4, 5, transition: 2);
            mission.Progress(5, MissionProgressEventKind.ItemAcquired, 25659, 3);
            for (var n = 0; n < T.Patrols.Length; n++)
                mission.Mark(5, T.Patrols[n], (uint)n + 1, 10, T.Map);
            mission.Next(5, 6);
            mission.Conversation(6, 1547);
            mission.Mark(6, T.Seal, map: T.Map);
            mission.Pay(6);

            var cleared = new MissionStateRequirement(T.Poison);
            var paid = new MissionStateRequirement(T.Poison, MissionState.Completed);
            var disarmed = new MissionStateRequirement(T.Warhead);
            scene.Dialogue = new()
            {
                new(2, 1547, 1, transitionId: 1),
                new(4, 1547, 879, MissionDialogueKind.Ambient, requirement: new NotRequirement(cleared)),
                new(4, 1547, 1, transitionId: 1, requirement: new AllRequirements(new MissionRequirement[] { cleared, new NotRequirement(paid) })),
                new(4, 1547, 880, transitionId: 2, requirement: paid),
                new(6, 1547, 887, MissionDialogueKind.Ambient, requirement: new NotRequirement(disarmed)),
                new(6, 1547, 1, transitionId: 1, requirement: disarmed)
            };
            // Three keycards from two patrols need a refill on the patrol's own time.
            scene.Actors["east-guard"] = new SceneActorDefinition("east-guard", SceneActorKind.PublicSpawn, T.Elite);
            scene.Actors["west-guard"] = new SceneActorDefinition("west-guard", SceneActorKind.PublicSpawn, 810070);
            scene.Items = new() { AbyssObjectivesV1.Drop("clearance", 97533, 3, T.Elite, 5, T.Map) };
            scene.ExistingFactObjectiveIds = new() { 5 };
            mission.Sources(Mission, "11250 and objectives 1 to 6. Danaher 9432/1547. Replies 879 and 887 require handling " +
                "the Flaregashers and warhead. Three magnetic keycards 25659 from elite guards.",
                "Open_Says_Me", "After Keys to the City. 110000 XP, 8800 credits. Laser torqueshell rifle, pulse disperser, " +
                "pulse pistol or exothermic polarity gun.",
                "Level 48, versions 49625, 15355, 11932 and 48689. Route, invulnerable follower and stops, 1 versus 880 " +
                "before or after the reward, two elite patrols with one card per personal drop, 35 second respawns.");
            mission.Enable(scene);
        }
    }
}
