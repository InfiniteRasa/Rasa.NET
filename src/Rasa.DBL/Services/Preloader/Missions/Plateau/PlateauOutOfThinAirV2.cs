using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Content.Plateau;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Plateau
{
    /// <summary>
    /// Out of Thin Air (1190) as PlateauOutOfThinAirV1 has it, with what Ten Ton Hammer's walkthrough of Ustor Yard and the
    /// user's playtest (2026-11-28) ask:
    ///  - No requirement: it can be taken before Monkey Wrench (TaRapedia: "no requirement"); the west exit is open to
    ///    everybody (PlateauMaligoBaseV1).
    ///  - The stim-pack patrol "to the south east of the waste processing pool" by her rock (the client's Waste Disposal,
    ///    whose green pool lies east of the rock, at 15-24, 113-124 its fires), not by the middle dirty pond.
    ///  - A squad: she is busy with the one who took her mission, so nobody else in the squad could take it. Once she is
    ///    walking out (1 open for her owner), the owner's squad mates in the yard who do not have it are offered it by radio,
    ///    once each, and taking it joins them to her walk at the owner's objectives (2 and 3 done, 1 open:
    ///    PublicEncounterBinding.SquadFollowObjective). Her walk out completes 1 for everyone in the squad who has it (a
    ///    squad instance shares a scene event, GroupCreditService); each turns it in by radio for their own reward.
    ///    A joiner whose walk fails keeps 1 open for her next walk out, or abandons it.
    /// The rest - her route, the drop, the rewards - is V1's.
    /// </summary>
    public static class PlateauOutOfThinAirV2
    {
        public const uint MissionId = PlateauOutOfThinAirScene.MissionId;
        public const uint Level = 32;
        public const uint Prisoner = PlateauMaligoPrisonerV1.Prisoner, PrisonerPackage = PlateauMaligoPrisonerV1.PrisonerPackage;
        public const uint Escort = PlateauOutOfThinAirScene.Escort, StimPack = 2, GiveIt = 3;
        public const uint EscortStarts = PlateauOutOfThinAirScene.EscortStarts, OutOfTheYard = PlateauOutOfThinAirScene.OutOfTheYard,
            Out = PlateauOutOfThinAirScene.Out;

        public const uint Stim = 50352, StimClass = 24895;
        public const string StimKey = "environmental-stim-pack";

        public const uint Experience = 45000;
        public const uint Credits = 6400;
        public const uint BioVest = 120374;             // Armor_T3_Bio_V04_UNC_Vest_30_to_34
        public const uint GravitonLegs = 120431;        // Armor_T3_Graviton_V04_UNC_Legs_30_to_34
        public const uint ReflectiveVest = 36148;       // Armor_T2_Reflective_V02_UNC_Vest_29_to_33
        public const uint MechGloves = 120412;          // Armor_T3_Mech_V04_UNC_Gloves_30_to_34
        public const float EscortSpeed = 2.5f;
        public const double PatrolRadius = 15, PrisonerRadius = 8, ExitRadius = 15;

        /// <summary>The patrol, south-east of the waste pool by her rock (on the navmesh, its ground).</summary>
        public static readonly ScenePosition[] PatrolAt =
            { new(42, 177.42f, 104), new(46, 175.73f, 101), new(44, 177.9f, 107) };

        /// <summary>The navmesh's path from her rock to the west exit's inner side (NavMeshQuery.FindPath, 290 m).</summary>
        public static readonly ScenePosition[] Route =
        {
            new(19, 178.15f, 121),
            new(18, 177.8f, 118),
            new(8.4f, 178, 96),
            new(-11.2f, 172.4f, 14.4f),
            new(-16, 175.2f, 11.6f),
            new(-39.2f, 175.8f, -7.2f),
            new(-44, 176, -8),
            new(-62.4f, 172.2f, -7.6f),
            new(-134.8f, 168.6f, 2.8f),
            new(-151.6f, 168.8f, -0.4f),
            new(-163.2f, 164.8f, -10),
            new(-172, 160.98f, 2)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new PlateauMissionDataV1(migration, MissionId, "Out of Thin Air", 9142, Prisoner, null, Level);
            mission.Reward(Experience, Credits, new[] { BioVest, GravitonLegs, ReflectiveVest, MechGloves });
            // Taken from her, or by radio as a squad mate of the one she walks out with; turned in by radio.
            mission.Channels(MissionChannel.Mixed, MissionChannel.Radio,
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, PublicEncounterBinding.SquadFollowKey,
                    PlateauMaligoPrisonerV1.MapContextId));

            mission.Objective(StimPack, 9234, 9235, 0, MissionObjectiveState.Incomplete);
            mission.Objective(GiveIt, 9238, 9239, 1, MissionObjectiveState.Inactive);
            mission.Objective(Escort, 9236, 9237, 2, MissionObjectiveState.Inactive);
            mission.Scenario(EscortStarts, "The prisoner walks to the west exit", 0);
            mission.Scenario(OutOfTheYard, "The prisoner is out by the west exit", 1);
            var prisoner = PlateauMaligoPrisonerV1.PrisonerAt;
            var exit = Route[^1];
            mission.Indicator(StimPack, 1, PatrolAt[0].X, PatrolAt[0].Y, PatrolAt[0].Z, PatrolRadius);
            mission.Indicator(GiveIt, 2, prisoner.X, prisoner.Y, prisoner.Z, PrisonerRadius);
            mission.Indicator(Escort, 3, exit.X, exit.Y, exit.Z, ExitRadius);

            mission.Transition(StimPack);
            mission.Progress(StimPack, MissionProgressEventKind.ItemAcquired, StimClass, 1);
            PlateauSilentButDeadlyV1.Open(mission, StimPack, 1, GiveIt);

            mission.Transition(GiveIt);
            mission.Conversation(GiveIt, PrisonerPackage);
            mission.Action(GiveIt, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("stim-to-prisoner", MissionId, StimKey, 1, MissionItemScope.CharacterOwned));
            PlateauSilentButDeadlyV1.Open(mission, GiveIt, 2, Escort);
            mission.Action(GiveIt, 4, MissionActionKind.StartScenario, scenario: EscortStarts);

            // 1: the scene's event at the exit completes it, or the scene fails it (PlateauOutOfThinAirScene); then the radio.
            mission.Transition(Escort);
            mission.Progress(Escort, MissionProgressEventKind.ScenarioEvent, Out, null, counter: OutOfTheYard);
            mission.Action(Escort, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1190",
                "Native2 stim pack 9234/9235, 3 give it 9238/9239, 1 escort 9236/9237; no counters. objectiveconversation 1190,3 " +
                "on 1307 text9240. Texts 9142-9146. Name 9168 Maligo Base Prisoner. Item class24895/template50352 (ESTIMATE).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Out_of_Thin_Air",
                "Giver Maligo Base Prisoner (Ustor Yard), reward from Headquarters; no requirement; 45000XP, 6400 credits; Pulsar " +
                "Bio vest/Olympia Graviton legs/Audiodyne Reflective vest/Luminar Motor Assist gloves. Walkthrough: a patrol SE of " +
                "the waste processing pool on accept; the west exit, after Monkey Wrench. TR MMO DB level32.", 0.5);
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:PlateauOutOfThinAirV2",
                "Level32. No requirement. Three personal Thrax650106 SE of the waste pool by her rock (42-46,101-107), a personal " +
                "100% drop of 50352 while 2 is open. Her talk takes it; the public prisoner650105 walks the navmesh path to the " +
                "west exit (290m), her death fails 1. While she walks, her owner's squad mates in the yard are offered it by " +
                "radio and join at 1. Radio turn-in. Items 120374, 120431, 36148, 120412. Indicators at the patrol, her rock and " +
                "the west exit.", 0.3);
            mission.Evidence(4, MissionEvidenceSourceKind.Documentation,
                "https://www.tentonhammer.com/tabula-rasa/guides/ustor-yard-walkthrough",
                "Ten Ton Hammer, Ustor Yard: the stim-pack patrol south east of the waste processing pool; squad mates take " +
                "it with the one escorting her (the user's playtest).", 0.5);

            mission.Enable(Scene());
        }

        public static void Down(MigrationBuilder migration) => PlateauMissionDataV1.Remove(migration, MissionId);

        public static MissionSceneDefinition Scene()
        {
            var hostile = new ActorGameplayPolicy
            {
                RewardScenarioKills = true, TrackParticipation = true,
                // The run's own creature: no ordinary loot table can bind it, so none (the stim pack is the mission's drop).
                Loot = new AuthoredLootProfile(Array.Empty<LootDrop>())
            };
            var scene = new MissionSceneDefinition
            {
                Script = "plateau.out-of-thin-air",
                BoundMapContextId = PlateauMaligoPrisonerV1.MapContextId,
                MapContextId = PlateauMaligoPrisonerV1.MapContextId,
                ExistingFactObjectiveIds = new() { StimPack },
                Items = new()
                {
                    // A corpse drop is character-owned, so kept on abandon or failure (as One Way Trip's keypass).
                    new MissionItemBinding(StimKey, Stim, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        Drop: new MissionItemDropDefinition(new[] { PlateauMaligoPrisonerV1.Patrol }, StimPack,
                            PlateauMaligoPrisonerV1.MapContextId, 100, 1))
                },
                Actors = new()
                {
                    [PlateauOutOfThinAirScene.Prisoner] = new SceneActorDefinition(PlateauOutOfThinAirScene.Prisoner,
                        SceneActorKind.PublicSpawn, PlateauMaligoPrisonerV1.PrisonerPool)
                },
                Routes = new()
                {
                    [PlateauOutOfThinAirScene.Route] = new SceneRoute(PlateauOutOfThinAirScene.Route,
                        Array.ConvertAll(Route, point => new SceneWaypoint(point)), Speed: EscortSpeed)
                },
                Sequences = new()
                {
                    [0] = new SceneSequenceDefinition(),
                    [EscortStarts] = new SceneSequenceDefinition()
                },
                PublicEncounter = new PublicEncounterBinding(MissionId, PlateauMaligoPrisonerV1.PrisonerPool,
                    PlateauOutOfThinAirScene.Prisoner, "plateau.out-of-thin-air", OwnerLossPolicy: "Fail", ManualCombat: true,
                    SquadFollowObjective: Escort)
            };
            for (var index = 0; index < PlateauOutOfThinAirScene.PatrolSize; index++)
            {
                var role = PlateauOutOfThinAirScene.PatrolRole(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, PlateauMaligoPrisonerV1.Patrol,
                    PatrolAt[index], Orientation: Math.PI, GameplayPolicy: hostile);
            }
            return scene;
        }
    }
}
