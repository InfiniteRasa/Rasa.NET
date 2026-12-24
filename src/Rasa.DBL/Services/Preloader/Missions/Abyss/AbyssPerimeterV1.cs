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
    /// The wall and the ruins are outside the instance. Each native site can be done in any
    /// order. A flare use only sends its result. Each credited character pays from their own
    /// issued stack before their acceptor changes state.
    /// </summary>
    public static class AbyssPerimeterV1
    {
        public const uint Lamps = 1435, Charges = 1933, Flare = 110886;
        private const uint Map = AbyssMissionDataV1.MapContextId;
        private const string Key = "pyrophoric-flare";
        public static readonly ScenePosition[] Flares =
        {
            new(480, 557.53f, -27), new(498, 561.65f, -45), new(519, 562.78f, -36),
            new(537, 562.97f, -27), new(528, 566.72f, 0), new(510, 561.47f, 9)
        };
        public static readonly ScenePosition[] Stations =
        {
            new(495, 557.48f, -27), new(501, 558.09f, -6), new(513, 560.53f, -9),
            new(531, 562.22f, -18), new(519, 563.15f, -27)
        };

        public static void Up(MigrationBuilder migration)
        {
            var lamps = new AbyssMissionDataV1(migration, Lamps, "Lava Lamps", 12515, AbyssSettlementV1.Parmo, AbyssSettlementV1.Parmo, 45);
            lamps.Reward(110000, 6600, new uint[] { 19822, 24623, 33620, 39747 });
            lamps.Scenario(1, "Place a Pyrophoric Flare", 6);
            var scene = AbyssObjectivesV1.Sequence(Map);
            scene.Items = new()
            {
                new MissionItemBinding(Key, Flare, MissionItemScope.AssignmentIssued, 6,
                    MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
            };
            scene.AcceptanceItems = new() { new IssueMissionItemIntent("parmo-issues-flares", Lamps, Key, Flare, 6) };
            for (var site = 1U; site <= Flares.Length; site++)
            {
                var role = $"flare-{site}";
                var at = Flares[site - 1];
                var light = 10 + site;
                lamps.Scenario(light, $"Light flare {site}", 0);
                lamps.Objective(site, 12518 + site * 2, 12519 + site * 2, site - 1, MissionObjectiveState.Incomplete);
                lamps.Transition(site);
                lamps.Progress(site, MissionProgressEventKind.ScenarioEvent, site, null, counter: 1);
                lamps.Action(site, 1, MissionActionKind.ConsumeMissionItem,
                    itemIntent: new ConsumeMissionItemIntent($"place-{role}", Lamps, Key, 1, MissionItemScope.AssignmentIssued));
                lamps.Action(site, 2, MissionActionKind.StartScenario, scenario: light);
                lamps.Action(site, 3, MissionActionKind.GrantReward, reward: 1);
                lamps.Mark(site, at, radius: 3);
                scene.Credit[site] = new(MissionCreditMode.NearbyParty, 200);
                scene.AddObject(new SceneActorDefinition(role, SceneActorKind.Object, 23150, at,
                    InitialObjectState: 119, NameOverrideId: 142, KeyItemTemplateId: Flare,
                    UseAction: new SceneObjectAction(Lamps, site, site, 1)));
                scene.Sequences[site] = new SceneSequenceDefinition { Signals = { new SceneMissionSignal(Lamps, 1, site) } };
                scene.Sequences[light] = AbyssObjectivesV1.Switch(role, 121);
            }
            lamps.Sources(Lamps, "12515, sites 12520-12531. Six Pyrophoric Flares 25908/110886 within the wall. " +
                "Usable name 142. Class 23150 uses argument 1.", AbyssSettlementV1.ListPage, "Enforcer Parmo gives Lava Lamps.",
                "Level 45, 110000 XP, 6600 credits and armour. Flare acceptors behind the broken prison wall, 119 to 121. " +
                "Six issued at acceptance, one used per placement by each eligible party member within 200 m.");
            lamps.Enable(scene);

            var charges = new AbyssMissionDataV1(migration, Charges, "Serious Charges", 20177, AbyssSettlementV1.Monlo, AbyssSettlementV1.Monlo, 45);
            charges.Reward(110000, 6600, new uint[] { 12045, 11997, 11917, 122801 });
            charges.Scenario(1, "Destroy a recharging station", 5);
            var power = AbyssObjectivesV1.Sequence(Map);
            for (var number = 1U; number <= Stations.Length; number++)
            {
                var at = Stations[number - 1];
                charges.Objective(number, 20180 + number * 2, 20181 + number * 2, number - 1, MissionObjectiveState.Incomplete);
                charges.Transition(number);
                charges.Progress(number, MissionProgressEventKind.ScenarioEvent, number, null, counter: 1);
                charges.Action(number, 1, MissionActionKind.GrantReward, reward: 1);
                charges.Mark(number, at, radius: 3);
                power.Target($"station-{number}", Charges, number, number, at, 25980, 306, 800);
            }
            charges.Sources(Charges, "20177, five distinct rechargers 20182-20191 near the ruins. Usable name 306.",
                AbyssSettlementV1.ListPage, "Zupa Monlo gives Serious Charges.",
                "Level 45, 110000 XP, 6600 credits and a weapon. Five personal Warden Bot pylons 25980, 800 HP, state 110 to 2.");
            charges.Enable(power);
        }

        public static void Down(MigrationBuilder migration)
        {
            AbyssMissionDataV1.Remove(migration, Charges);
            AbyssMissionDataV1.Remove(migration, Lamps);
        }
    }
}
