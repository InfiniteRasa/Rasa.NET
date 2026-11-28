using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Plateau
{
    /// <summary>
    /// Interception! (1189) as PlateauInterceptionV1 has it, but as Ten Ton Hammer's walkthrough of Ustor Yard has it
    /// (the user, 2026-11-28): "Kill a small patrol at 272, 179, 86, two storage tanks around 316, 173, 91"; the
    /// mission is "turned in via radio" and Monkey Wrench is "received via radio".
    ///  - The first patrol, four of the yard's security, stands at the walkthrough's place (on the navmesh) and not on
    ///    the pad; objective 2's indicator with it. The second patrol still lands on the pad.
    ///  - Two storage tanks, on the navmesh's ground by the walkthrough's place; objective 4 counts two.
    ///  - Turned in by radio: no receiver. Rapp still gives it.
    ///  - The client's text speaks of "a pass to access the tanks"; the client has no such item, and none is given: the
    ///    first patrol dead is what sets the tanks and pumps up (as V1).
    /// The rest - the area, the timer, the pumps and their charges, the rewards - is V1's.
    /// </summary>
    public static class PlateauInterceptionV2
    {
        public const uint MissionId = 1189;
        public const uint Level = 32;
        public const uint Rapp = PlateauUstorYardV1.Rapp;
        public const uint Intercept = 1, TakeOut = 2, Pumps = 3, Tanks = 4, Tally = 5;
        public const uint Storage = 1;
        public const uint FirstPatrolLands = 1, SecondPatrolLands = 2, FirstPatrolDown = 3, TanksAndPumps = 4, TanksUsed = 5, PumpsDown = 6;
        public const uint SecondaryPatrolMs = 180000;
        public const string SecondaryTimer = "secondary-patrol";

        public const uint TankClass = 12997;            // UsableTwoStateBaneFuelDepotTankForcefieldV01
        public const uint TankReadyState = 55, TankUsedState = 56, UseArgument = 1;
        public const uint PumpClass = 23133;            // UsableInertDestBaneRawFuelPumpGroupV01: not targetable in the client
        public const uint IntactState = 110, DestroyedState = 2;
        /// <summary>The pumps keep a destruction (never reached: the client cannot target them, nor can the server's
        /// IsTargetableFor) so that the charge's blow shows as a destruction does (DestroyableStates), not as a use: the
        /// client has no 110 -> 2 use transition for augmentation 41, and ignores one.</summary>
        public const uint PumpHitPoints = 100;
        public const uint ChargeClass = 7870;   // UsableBombHumV01 "Explosive Charge" (drawn while usable)
        public const uint ChargeUseArgument = 1;

        public const uint Experience = 40000;
        public const uint Credits = 4650;
        public const uint MedPack = 45057;              // Class VI Basic Med Pack
        public const uint FragGrenade = 45445;          // Class VI Fragmentation Grenade
        public const uint EmpBomb = 111231;             // Class VI EMP Bomb
        public const uint CryoGrenade = 111047;         // Class VI Cryogenic Grenade

        public static readonly (double X, double Y, double Z) StorageAt = (250, 176, 115);
        public const double StorageRadius = 45, StorageHeight = 10;

        /// <summary>The landing pad, where the second patrol lands.</summary>
        public static readonly (double X, double Y, double Z) PadAt = (228, 177.32, 118);
        public const double ObjectRadius = 8;

        /// <summary>The first patrol, at the walkthrough's 272, 179, 86 (NavMeshQuery: on the mesh, its ground).</summary>
        public static readonly ScenePosition[] FirstPatrolAt =
        {
            new(272.5f, 179.34f, 86), new(275.5f, 178.4f, 86), new(274, 179.59f, 84), new(274, 177.87f, 88)
        };

        /// <summary>Where the first patrol stands: objective 2's indicator.</summary>
        public static readonly (double X, double Y, double Z) PatrolAt = (274, 178.88, 86);
        public const double PatrolRadius = 15;

        public static readonly (uint Creature, ScenePosition At)[] SecondPatrol =
        {
            (PlateauUstorYardV1.PatrolThrax, new(222, 177.32f, 112)),
            (PlateauUstorYardV1.PatrolThrax, new(234, 177.32f, 112)),
            (PlateauUstorYardV1.PatrolThrax, new(222, 177.32f, 124)),
            (PlateauUstorYardV1.PatrolThrax, new(234, 177.32f, 124)),
            (PlateauUstorYardV1.PatrolKael, new(228, 177.32f, 110)),
            (PlateauUstorYardV1.PatrolKael, new(228, 177.32f, 126)),
        };

        /// <summary>The two storage tanks, about the walkthrough's 316, 173, 91 (on the mesh, its ground).</summary>
        public static readonly ScenePosition[] TanksAt = { new(312, 173.2f, 88), new(318, 173.37f, 92) };
        public static readonly ScenePosition[] PumpsAt = { new(256, 177.38f, 102), new(290, 174.58f, 95), new(240, 175.96f, 130) };

        /// <summary>Each pump's Explosive Charge, 5 m east of it (clear of the pump's collision: to-fix #31's lesson), on the navmesh's ground there.</summary>
        public static readonly ScenePosition[] ChargesAt = { new(261, 176.28f, 102), new(295, 173.37f, 95), new(245, 177.35f, 130) };

        public static string FirstRole(int index) => $"patrol-1-{index + 1}";
        public static string SecondRole(int index) => $"patrol-2-{index + 1}";
        public static string TankRole(int index) => $"tank-{index + 1}";
        public static string PumpRole(int index) => $"pump-{index + 1}";
        public static string ChargeRole(int index) => $"pump-charge-{index + 1}";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new PlateauMissionDataV1(migration, MissionId, "Interception!", 9137, Rapp, null, Level);
            mission.Reward(Experience, Credits, new[] { (MedPack, 3U), (FragGrenade, 3U), (EmpBomb, 1U), (CryoGrenade, 3U) },
                System.Array.Empty<(uint, uint)>());
            mission.RadioCompletion();
            mission.Prerequisite(PlateauSilentButDeadlyV1.MissionId);

            mission.Objective(Intercept, 9241, 9242, 0, MissionObjectiveState.Incomplete);
            mission.Objective(TakeOut, 9243, 9244, 1, MissionObjectiveState.Inactive);
            mission.Objective(Tanks, 9247, 9248, 2, MissionObjectiveState.Inactive, counterTextId: 17888);
            mission.Objective(Pumps, 9245, 9246, 3, MissionObjectiveState.Inactive, counterTextId: 9249);
            mission.Objective(Tally, 9243, 9244, 4, MissionObjectiveState.Incomplete);   // counts only the first patrol
            mission.Scenario(FirstPatrolLands, "The first patrol on the pad, the timer on", 0);
            mission.Scenario(FirstPatrolDown, "The first patrol killed", (uint)FirstPatrolAt.Length);
            mission.Scenario(TanksAndPumps, "The tanks and pumps set up", 0);
            mission.Scenario(TanksUsed, "Storage tank materials gathered", (uint)TanksAt.Length);
            mission.Scenario(PumpsDown, "Fuel pumps destroyed", (uint)PumpsAt.Length);
            mission.Area(Storage, PlateauUstorYardV1.MapContextId, StorageAt.X, StorageAt.Y, StorageAt.Z, StorageRadius, StorageHeight);
            mission.Indicator(Intercept, 1, StorageAt.X, StorageAt.Y, StorageAt.Z, StorageRadius);
            mission.Indicator(TakeOut, 2, PatrolAt.X, PatrolAt.Y, PatrolAt.Z, PatrolRadius);
            for (var index = 0; index < TanksAt.Length; index++)
                mission.Indicator(Tanks, 3 + (uint)index, TanksAt[index].X, TanksAt[index].Y, TanksAt[index].Z, ObjectRadius);
            for (var index = 0; index < PumpsAt.Length; index++)
                mission.Indicator(Pumps, 3 + (uint)TanksAt.Length + (uint)index, PumpsAt[index].X, PumpsAt[index].Y, PumpsAt[index].Z, ObjectRadius);

            mission.Transition(Intercept);
            mission.EnterArea(Intercept, Storage);
            PlateauSilentButDeadlyV1.Open(mission, Intercept, 1, TakeOut);
            mission.Action(Intercept, 3, MissionActionKind.StartScenario, scenario: FirstPatrolLands);

            // 2: the four kills, counted by the hidden tally (2 has no client counter text).
            mission.Transition(Tally);
            for (var kill = 1U; kill <= FirstPatrolAt.Length; kill++)
                mission.Progress(Tally, MissionProgressEventKind.ScenarioEvent, kill, (uint)FirstPatrolAt.Length, counter: FirstPatrolDown, trigger: kill);
            mission.Transition(TakeOut);
            mission.ObjectiveState(TakeOut, Tally, MissionObjectiveState.Completed);
            PlateauSilentButDeadlyV1.Open(mission, TakeOut, 1, Tanks);
            PlateauSilentButDeadlyV1.Open(mission, TakeOut, 3, Pumps);
            mission.Action(TakeOut, 5, MissionActionKind.StartScenario, scenario: TanksAndPumps);
            mission.Action(TakeOut, 6, MissionActionKind.GrantReward, reward: 1);   // the turn-in waits for 3 and 4

            mission.Transition(Tanks);
            for (var tank = 1U; tank <= TanksAt.Length; tank++)
                mission.Progress(Tanks, MissionProgressEventKind.ScenarioEvent, tank, (uint)TanksAt.Length, counter: TanksUsed, trigger: tank);
            mission.Transition(Pumps);
            for (var pump = 1U; pump <= PumpsAt.Length; pump++)
                mission.Progress(Pumps, MissionProgressEventKind.ScenarioEvent, pump, (uint)PumpsAt.Length, counter: PumpsDown, trigger: pump);

            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence", DefeatSequences = new(), HiddenObjectiveIds = new() { Tally },
                BoundMapContextId = PlateauUstorYardV1.MapContextId,   // played in the squad's Ustor Yard, wherever it is taken
                MapContextId = PlateauUstorYardV1.MapContextId
            };
            var first = new SceneSequenceDefinition
            {
                Timers = { new SequenceTimer(SecondaryTimer, SecondaryPatrolMs, SecondPatrolLands) }
            };
            for (var index = 0; index < FirstPatrolAt.Length; index++)
            {
                var role = FirstRole(index);
                var defeated = 11U + (uint)index;
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, PlateauUstorYardV1.Security, FirstPatrolAt[index],
                    GameplayPolicy: PlateauSilentButDeadlyV1.Hostile());
                first.World.Add(new EnsureActorIntent($"{role}-lands", role));
                first.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
                scene.DefeatSequences[role] = defeated;
                scene.Sequences[defeated] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, FirstPatrolDown, (uint)index + 1) }
                };
            }
            var second = new SceneSequenceDefinition();
            for (var index = 0; index < SecondPatrol.Length; index++)
            {
                var role = SecondRole(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, SecondPatrol[index].Creature, SecondPatrol[index].At,
                    GameplayPolicy: PlateauSilentButDeadlyV1.Hostile());
                second.World.Add(new EnsureActorIntent($"{role}-lands", role));
                second.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
            }
            var setUp = new SceneSequenceDefinition();
            for (var index = 0; index < TanksAt.Length; index++)
            {
                var role = TankRole(index);
                var used = 21U + (uint)index;
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, TankClass, TanksAt[index],
                    Orientation: index * 2.0943951024, InitialObjectState: TankReadyState,
                    UseAction: new SceneObjectAction(MissionId, Tanks, used, UseArgument));
                setUp.World.Add(new EnsureActorIntent($"create-{role}", role));
                scene.Sequences[used] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"gather-{role}", role, TankUsedState),
                        new SetInteractionIntent($"close-{role}", role, false)
                    },
                    Signals = { new SceneMissionSignal(MissionId, TanksUsed, (uint)index + 1) }
                };
            }
            for (var index = 0; index < PumpsAt.Length; index++)
            {
                var role = PumpRole(index);
                var charge = ChargeRole(index);
                var down = 31U + (uint)index;
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, PumpClass, PumpsAt[index],
                    Orientation: index * 2.0943951024, InitiallyInteractable: false, InitialObjectState: IntactState,
                    Destruction: new SceneObjectDestruction(MissionId, Pumps, down, PumpHitPoints, DestroyedState));
                scene.Actors[charge] = new SceneActorDefinition(charge, SceneActorKind.Object, ChargeClass, ChargesAt[index],
                    UseAction: new SceneObjectAction(MissionId, Pumps, down, ChargeUseArgument));
                setUp.World.Add(new EnsureActorIntent($"create-{role}", role));
                setUp.World.Add(new EnsureActorIntent($"create-{charge}", charge));
                scene.Sequences[down] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new SetInteractionIntent($"set-{charge}", charge, false),
                        new TransitionObjectStateIntent($"blow-{role}", role, DestroyedState)
                    },
                    Signals = { new SceneMissionSignal(MissionId, PumpsDown, (uint)index + 1) }
                };
            }
            scene.Sequences[0] = new SceneSequenceDefinition();
            scene.Sequences[FirstPatrolLands] = first;
            scene.Sequences[SecondPatrolLands] = second;
            scene.Sequences[TanksAndPumps] = setUp;

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1189",
                "Native1 intercept 9241/9242, 2 before the secondary patrol 9243/9244, 3 pumps 9245/9246 counter9249, 4 tanks " +
                "9247/9248 counter17888; no objective conversation. Texts 9137-9141 (a pass to access the tanks). Detonators " +
                "class24893/template50350, Storage Tank 24909/50356. Chemical Storage (region6), landing pad (228,174,118).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Interception%21",
                "Giver/receiver Field Lieutenant Rapp; requirement Silent But Deadly; 40000XP, 4650 credits; 3 Class VI Basic Med " +
                "Packs/3 Class VI Fragmentation Grenades/Class VI EMP Bomb/3 Class VI Cryogenic Grenades; on the clock to defeat " +
                "the patrol in time. TR MMO DB level32, 4650 credits.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:PlateauInterceptionV2",
                "Level32. 1 on entering Chemical Storage: four security650062 at (274,179,86) attack, a 180s timer starts; 2 when " +
                "they die, no fail. The second patrol (4x650064, 2x650065) always lands on the pad at the timer. No pass item (the " +
                "client has none): then two tanks12997 by (316,173,91) used (4) and three pumps23133 blown by an Explosive " +
                "Charge7870 beside each (3; 23133 is not client-targetable). Radio turn-in, no receiver. Rewards 45057x3, 45445x3, " +
                "111231, 111047x3. Timer and pump places are estimates. Indicators: 1 on Chemical Storage, 2 at the first patrol, " +
                "each tank's and pump's.", 0.3);
            mission.Evidence(4, MissionEvidenceSourceKind.Documentation,
                "https://www.tentonhammer.com/tabula-rasa/guides/ustor-yard-walkthrough",
                "Ten Ton Hammer, Ustor Yard: kill a small patrol at 272,179,86; two storage tanks around 316,173,91; turned in " +
                "via radio; Monkey Wrench received via radio.", 0.5);

            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration) => PlateauMissionDataV1.Remove(migration, MissionId);

        /// <summary>Every role of the second patrol (for tests).</summary>
        public static string[] SecondRoles => Enumerable.Range(0, SecondPatrol.Length).Select(SecondRole).ToArray();
    }
}
