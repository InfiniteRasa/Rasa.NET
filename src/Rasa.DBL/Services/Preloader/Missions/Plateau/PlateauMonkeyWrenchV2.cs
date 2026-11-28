using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Plateau
{
    /// <summary>
    /// Monkey Wrench (1188) as PlateauMonkeyWrenchV1 has it, but offered by radio, not by Field Lieutenant Rapp: Ten Ton
    /// Hammer's walkthrough of Ustor Yard has it "received via radio" after Interception! (the user, 2026-11-28). The
    /// radio calls when Interception! is turned in in the yard, and again on coming into the yard while it is not taken
    /// (MissionOfferSourceDefinition.MapArrivalKey). Turned in by radio, as V1. The rest is V1's.
    /// </summary>
    public static class PlateauMonkeyWrenchV2
    {
        public const uint MissionId = 1188;
        public const uint Level = 32;
        public const uint Access = 1, Keyboard = 2, EnterKey = 3;
        public const uint Results = 1, KeyEntered = 1, LineDown = 2;

        public const uint Key = 50349, KeyClass = 24888;
        public const string KeyItemKey = "ustor-facility-key";
        public const uint SlotClass = 11309;            // UsableTwoStateBaneConsoleKeycardSlot
        public const uint SlotReadyState = 55, SlotSetState = 56;
        public const uint KeyboardClass = PlateauSilentButDeadlyV1.ComputerClass;
        public const uint KeyboardState = PlateauSilentButDeadlyV1.ComputerState, UseArgument = 1;
        public const string SlotRole = "keycard-slot", KeyboardRole = "facility-keyboard";

        public const uint Experience = 50000;
        public const uint Credits = 6600;
        public const uint StealArmor = 123266;          // Weapon Module: Steal Armor [4]
        public const uint RegenBonus = 122986;          // Armor Module: Regen Bonus [4]
        public const uint DebuffElectric = 123166;      // Weapon Module: Debuff Electric Resist [4]
        public const uint ResistElectric = 123016;      // Armor Module: Resist Electric [4]

        public static readonly ScenePosition SlotAt = new(68.4f, 179, -14.8f);
        public static readonly ScenePosition KeyboardAt = new(72, 178.8f, -8);
        public const double OfficerRadius = 15, ObjectRadius = 8;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new PlateauMissionDataV1(migration, MissionId, "Monkey Wrench", 9132, null, null, Level);
            mission.Reward(Experience, Credits, new[] { StealArmor, RegenBonus, DebuffElectric, ResistElectric });
            mission.RadioOfferAndCompletion(
                MissionOfferSourceDefinition.MissionRewarded(PlateauInterceptionV2.MissionId, PlateauUstorYardV1.MapContextId),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey,
                    PlateauUstorYardV1.MapContextId));
            mission.Prerequisite(PlateauInterceptionV2.MissionId);

            mission.Objective(Access, 9147, 9148, 0, MissionObjectiveState.Incomplete);
            mission.Objective(EnterKey, 9149, 9150, 1, MissionObjectiveState.Inactive);
            mission.Objective(Keyboard, 9151, 9152, 2, MissionObjectiveState.Inactive);
            mission.Scenario(Results, "The key entered, the supply line shut down", 2);
            var officer = PlateauUstorYardV1.OfficerAt;
            mission.Indicator(Access, 1, officer.X, officer.Y, officer.Z, OfficerRadius);
            mission.Indicator(Keyboard, 2, KeyboardAt.X, KeyboardAt.Y, KeyboardAt.Z, ObjectRadius);
            mission.Indicator(EnterKey, 3, SlotAt.X, SlotAt.Y, SlotAt.Z, ObjectRadius);

            mission.Transition(Access);
            mission.Progress(Access, MissionProgressEventKind.ItemAcquired, KeyClass, 1);
            PlateauSilentButDeadlyV1.Open(mission, Access, 1, EnterKey);

            mission.Transition(EnterKey);
            mission.Progress(EnterKey, MissionProgressEventKind.ScenarioEvent, KeyEntered, null, counter: Results);
            PlateauSilentButDeadlyV1.Open(mission, EnterKey, 1, Keyboard);

            mission.Transition(Keyboard);
            mission.Progress(Keyboard, MissionProgressEventKind.ScenarioEvent, LineDown, null, counter: Results);
            mission.Action(Keyboard, 1, MissionActionKind.GrantReward, reward: 1);

            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = PlateauUstorYardV1.MapContextId,   // played in the squad's Ustor Yard, wherever it is taken
                MapContextId = PlateauUstorYardV1.MapContextId,
                ExistingFactObjectiveIds = new() { Access },
                Items = new()
                {
                    new MissionItemBinding(KeyItemKey, Key, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        MissionItemCleanupDisposition.Retain,
                        Drop: new MissionItemDropDefinition(new[] { PlateauUstorYardV1.Officer }, Access, PlateauUstorYardV1.MapContextId, 100, 1))
                }
            };
            scene.Actors[SlotRole] = new SceneActorDefinition(SlotRole, SceneActorKind.Object, SlotClass, SlotAt,
                InitialObjectState: SlotReadyState, UseAction: new SceneObjectAction(MissionId, EnterKey, KeyEntered, UseArgument));
            scene.Actors[KeyboardRole] = new SceneActorDefinition(KeyboardRole, SceneActorKind.Object, KeyboardClass, KeyboardAt,
                Orientation: 3.1416, InitialObjectState: KeyboardState, UseAction: new SceneObjectAction(MissionId, Keyboard, LineDown, UseArgument));
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                World = { new EnsureActorIntent("create-slot", SlotRole), new EnsureActorIntent("create-keyboard", KeyboardRole) }
            };
            scene.Sequences[KeyEntered] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent("key-in", SlotRole, SlotSetState),
                    new SetInteractionIntent("slot-done", SlotRole, false)
                },
                Character = { new ConsumeMissionItemIntent("key-in-slot", MissionId, KeyItemKey, 1, MissionItemScope.CharacterOwned) },
                Signals = { new SceneMissionSignal(MissionId, Results, KeyEntered) }
            };
            scene.Sequences[LineDown] = new SceneSequenceDefinition
            {
                World = { new SetInteractionIntent("keyboard-done", KeyboardRole, false) },
                Signals = { new SceneMissionSignal(MissionId, Results, LineDown) }
            };

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1188",
                "Native1 officer 9147/9148, 2 keyboard 9151/9152, 3 key 9149/9150; no counters, no objective conversation. Texts " +
                "9132-9136. Facility Key class24888/template50349. Yard Regulation and Control (region4), console room (61-67,179,-12).");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Monkey_Wrench",
                "Giver Field Lieutenant Rapp, reward from Headquarters (Radio); requirement Interception!; 50000XP, 6600 credits; " +
                "Modification: Steal Armor/Regen Bonus/Debuff to Electric Resist/Electric Resistance; kill the guards, use the " +
                "computer. TR MMO DB level32.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:PlateauMonkeyWrenchV2",
                "Level32. Officer650063 a boss (level31, 3x HP) with three guards650062 (pool650067); the key a personal 100% drop " +
                "while 1 is open; key slot11309 (3, takes the key), keyboard20631 (2); offered by radio after Interception! and on " +
                "coming into the yard, radio turn-in (no giver or receiver). Grade [4] " +
                "modules 123266, 122986, 123166, 123016. Places are estimates. Indicators at the officer, the slot and the keyboard.", 0.3);

            mission.Evidence(4, MissionEvidenceSourceKind.Documentation,
                "https://www.tentonhammer.com/tabula-rasa/guides/ustor-yard-walkthrough",
                "Ten Ton Hammer, Ustor Yard: Monkey Wrench received via radio after Interception!.", 0.5);

            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration) => PlateauMissionDataV1.Remove(migration, MissionId);
    }
}
