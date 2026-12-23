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

    /// <summary>The later client already gives modified flares. Each location spends one,
    /// independently of the hunt and the generator. Neither branch can strand the other.</summary>
    internal static class AbyssFlaregasherV1
    {
        private const uint Mission = T.Poison, Gasher = 810071, East = 810071, West = 810072;
        private const string Flares = "modified-flares", Charge = "brann-charges";
        private static readonly ScenePosition EastNest = new(-11, 4.68f, 70);
        private static readonly ScenePosition WestNest = new(-149, 1.30f, -38);
        private static readonly ScenePosition[] Sites =
        {
            new(-13, 3.80f, 56), new(-95, 4.18f, 78), new(-153, 4.18f, 8)
        };
        private static readonly ScenePosition ChargeBox = new(-49, 3.47f, 30);
        private static readonly ScenePosition Generator = new(-149, 4.66f, 58);

        private static AbyssEncounterV1 Actors => new(T.Map)
        {
            Enemies = { new(Gasher, "Flaregasher - Ruins of Tampeii", 9458, 7338, 47, 13000, 380, 55050, 55051) },
            Groups =
            {
                new(East, Gasher, EastNest, 3, 35),
                new(West, Gasher, WestNest, 3, 35)
            }
        };

        public static void Up(MigrationBuilder migration)
        {
            Actors.Up(migration);
            var mission = new AbyssMissionDataV1(migration, Mission, "Flaregasher Genocide", 11193, T.Arizin, T.Arizin, 48);
            mission.Reward(110000, 8800, new uint[] { 12090, 48405, 48309, 14842 });
            mission.Scenario(1, "The three flare sites and the crate", 4);
            mission.Scenario(2, "Charge armed", 1);
            mission.Scenario(15, "Blow the old generator", 0);
            mission.Objective(1, 11269, 11270, 0, MissionObjectiveState.Incomplete, counterTextId: 12096);
            mission.Objective(4, 11210, 11211, 1, MissionObjectiveState.Incomplete);
            mission.Objective(5, 11198, 11199, 2, MissionObjectiveState.Inactive, counterTextId: 12098);
            var scene = AbyssSquadV1.Scene(T.Map);
            scene.Supply(Mission, Flares, 97520, 3);
            scene.Issued(Charge, 97517);
            scene.Actors["east-nest"] = new SceneActorDefinition("east-nest", SceneActorKind.PublicSpawn, East);
            scene.Actors["west-nest"] = new SceneActorDefinition("west-nest", SceneActorKind.PublicSpawn, West);
            mission.Transition(1);
            mission.CountKills(1, 6, Gasher);
            scene.Credit[1] = new(MissionCreditMode.NearbyParty, 200);
            mission.Mark(1, EastNest, 1, 10, T.Map);
            mission.Mark(1, WestNest, 2, 10, T.Map);
            mission.Pay(1);

            mission.Transition(4);
            scene.Device("charge-crate", Mission, 4, 4, ChargeBox, 7934, 314, 200, 201)
                .Character.Add(new IssueMissionItemIntent("take-explosives", Mission, Charge, 97517, 1));
            mission.Result(4, 4);
            mission.Mark(4, ChargeBox, map: T.Map);
            mission.Next(4, 5);
            mission.Transition(5);
            mission.Result(5, 1, 1, scenario: 2);
            mission.Spend(Mission, 5, Charge);
            mission.Start(5, 15, 2);
            mission.Pay(5, 3);
            mission.Mark(5, Generator, map: T.Map);
            scene.AddObject(new SceneActorDefinition("charge", SceneActorKind.Object, 10124, Generator, InitialObjectState: 113,
                KeyItemTemplateId: 97517, UseAction: new SceneObjectAction(Mission, 5, 5, 1, MaxUseHeight: 3)));
            scene.Sequences[5] = new SceneSequenceDefinition { Signals = { new SceneMissionSignal(Mission, 2, 1) } };
            var armed = scene.Sequences[15] = AbyssObjectivesV1.Switch("charge", 114);
            armed.Timers.Add(new SequenceTimer("generator-fuse", 1500, 20));
            var blast = scene.Sequences[20] = new SceneSequenceDefinition();
            blast.World.Add(new TransitionObjectStateIntent("blow-generator", "charge", 115));
            // The map already contains the wreck. The pair attracted to the working machine
            // disperses on detonation. The two nests remain available for the full kill count.
            for (var n = 1U; n <= 2; n++)
            {
                var role = $"feeding-{n}";
                var at = n == 1 ? new ScenePosition(-161, 4.18f, 70) : new ScenePosition(-163, 4.18f, 60);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, Gasher, at,
                    GameplayPolicy: Rasa.Services.Preloader.Missions.Plateau.PlateauSilentButDeadlyV1.Hostile());
                scene.Sequences[0].World.Add(new EnsureActorIntent($"at-generator-{n}", role));
                blast.World.Add(new RemoveActorIntent($"disperse-{n}", role));
            }

            for (var site = 1U; site <= 3; site++)
            {
                var n = 5 + site;
                var role = $"poison-{site}";
                mission.Scenario(10 + n, $"Light poisonous flare {site}", 0);
                mission.Objective(n, 20399 + site * 2, 20400 + site * 2, 2 + site, MissionObjectiveState.Incomplete);
                mission.Transition(n);
                mission.Result(n, site);
                mission.Spend(Mission, n, Flares);
                mission.Start(n, 10 + n, 2);
                mission.Pay(n, 3);
                mission.Mark(n, Sites[site - 1], map: T.Map);
                scene.AddObject(new SceneActorDefinition(role, SceneActorKind.Object, 23150, Sites[site - 1],
                    InitialObjectState: 119, KeyItemTemplateId: 97520, UseAction: new SceneObjectAction(Mission, n, n, 1, MaxUseHeight: 3)));
                scene.Sequences[n] = new SceneSequenceDefinition { Signals = { new SceneMissionSignal(Mission, 1, site) } };
                scene.Sequences[10 + n] = AbyssObjectivesV1.Switch(role, 121);
            }
            mission.Sources(Mission, "11193 and 11195. Arizin 9437 issues modified flares 25632. Three sites, explosives 25629, " +
                "crate 314, generator in the Lava Fields. Wreck 10778 at (-154,4,56). Flaregasher 9458.",
                "Flaregasher_Genocide", "110000 XP, 8800 credits. Electric cannon, cryogenic net gun, chaingun or shotgun. " +
                "The 2008 rework reduces the population when the generator blows.",
                "Level 48, versions 12090, 48405, 48309 and 14842. Six kills shared in 200 m. Two nests of three, " +
                "35 second refill, a pair attracted to the generator, placement, stats and a 1.5 second fuse.");
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration)
        {
            AbyssMissionDataV1.Remove(migration, Mission);
            Actors.Down(migration);
        }
    }
}
