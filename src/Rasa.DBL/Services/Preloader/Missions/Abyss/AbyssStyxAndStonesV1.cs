using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssCrossingNpcsV1;

    /// <summary>
    /// The six gauges have distinct native objectives. Using a site signals that site only. Each
    /// eligible squad member spends their own gauge and switches their own device on when credited.
    /// This keeps the inventory and the visible state together for a member who rejoins later.
    /// </summary>
    public static class AbyssStyxAndStonesV1
    {
        public const uint MissionId = 1506, Gauge = 111141;
        private const string Key = "geothermal-gauge";
        private const uint Placed = 1, Device = 24925, UseName = 163, Indicator = 239;
        private const uint Off = 55, On = 56, Argument = 1;
        public static readonly ScenePosition[] Sites =
        {
            new(-168, 551.34f, 373), new(-158, 554.15f, 393), new(-173, 549.09f, 428),
            new(-178, 549.47f, 438), new(-178, 549.28f, 463), new(-168, 550.55f, 483)
        };

        private static string Role(uint site) => $"gauge-{site}";
        private static uint SwitchOn(uint site) => 10 + site;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "Styx And Stones", 13442, N.Bester, N.Bester, 45);
            mission.Reward(110000, 6600, new uint[] { 19822, 24623, 33620, 39747 });
            mission.Scenario(Placed, "A gauge placed along the River Styx", (uint)Sites.Length);
            for (var site = 1U; site <= Sites.Length; site++)
            {
                var at = Sites[site - 1];
                mission.Scenario(SwitchOn(site), $"Switch on gauge {site}", 0);
                mission.Objective(site, 13445 + 2 * site, 13446 + 2 * site, site - 1, MissionObjectiveState.Incomplete);
                mission.Transition(site);
                mission.Progress(site, MissionProgressEventKind.ScenarioEvent, site, null, counter: Placed);
                mission.Action(site, 1, MissionActionKind.ConsumeMissionItem,
                    itemIntent: new ConsumeMissionItemIntent($"place-{site}", MissionId, Key, 1, MissionItemScope.AssignmentIssued));
                mission.Action(site, 2, MissionActionKind.StartScenario, scenario: SwitchOn(site));
                mission.Action(site, 3, MissionActionKind.GrantReward, reward: 1);
                mission.NamedIndicator(site, Indicator, at.X, at.Y, at.Z, 3);
            }
            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1506",
                "Title 13442, six numbered placements 13447-13458 for Science Officer Bester at Charon. " +
                "Geothermal Temperature Gauge 26394/111141, usable name 163, indicator 239. Monitoring Device 24925 uses argument 1.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Charons_Crossing_mission_list",
                "Charon's Crossing lists Science Officer Bester as the giver of Styx And Stones.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssStyxAndStonesV1",
                "ESTIMATE. Level 45, 110000 XP, 6600 credits and one armour piece. Bester issues six gauges. " +
                "Six monitoring devices along the dry bank from Archeron. Each placement spends one gauge per eligible member within 200 m.", 0.3);
            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            var count = (uint)Sites.Length;
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = AbyssMissionDataV1.MapContextId,
                Credit = new(),
                Items = new()
                {
                    new MissionItemBinding(Key, Gauge, MissionItemScope.AssignmentIssued, count,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("bester-gives-gauges", MissionId, Key, Gauge, count) }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            for (var site = 1U; site <= count; site++)
            {
                var role = Role(site);
                scene.Credit[site] = new MissionCreditPolicy(MissionCreditMode.NearbyParty, 200);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, Device, Sites[site - 1],
                    InitialObjectState: Off, NameOverrideId: UseName, KeyItemTemplateId: Gauge,
                    UseAction: new SceneObjectAction(MissionId, site, site, Argument));
                scene.Sequences[0].World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[site] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, Placed, site) }
                };
                scene.Sequences[SwitchOn(site)] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"activate-{role}", role, On),
                        new SetInteractionIntent($"disable-{role}", role, false)
                    }
                };
            }
            return scene;
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
