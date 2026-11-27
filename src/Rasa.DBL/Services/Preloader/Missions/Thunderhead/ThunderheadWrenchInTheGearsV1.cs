using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using F = ThunderheadFaultLeverNpcsV1;
    using Ash = Ashen.AshenTurningOutTheLightsV1;
    using Crate = Ashen.AshenCycledFrequenciesV1;

    /// <summary>
    /// Wrench in the Gears (native mission 1764), the Fault Lever (squad instance 2103): infiltrate the facility and shut down
    /// the hammers' power in the West and the East hammer stations.
    ///
    /// Native: texts 17520-17524 (missionconversation): title "Wrench in the Gears", log 17521 "Infiltrate the Fault Lever facility
    /// and shut down the hammers.", offer 17522 ("Inside the Fault Lever there are 3 power generation machines that are used to
    /// power the hammers in the fault. We need you to go in and shut them off ..."), turn-in 17523 ("Well done shutting down the
    /// Hammers ... Talk to Engineer Danners, I have sent him information vital to your next mission."). Objectives
    /// (missionobjective; no 1) 2 "Enter the West hammer station." 17536/17537 counter 17538 "West Hammer Facility Key"; 3 "Gain
    /// Access to the West hammer station control room." 17539/17540; 4 "Find a way to the West hammer monitoring center A."
    /// 17541/17542; 5 "Get to the West hammer power control center." 17543/17544 counter 17545 "Hammer Power Conduit"; 6
    /// "Eliminate the hammer control technician and retrieve his keycard." 17602/17603; 7 "Power Conduit View" 17604/17605; 8
    /// "Enter the East hammer station." 17623/17624; 9 "Disable East hammer station security center." 17625/17626; 10 "Turn off
    /// the East hammer monitoring center B." 17627/17628 counter 17629 "Hammer Power Conduit". No objective conversation. Items
    /// (itemclass) 25325 "Whiskey Key" (template 97421), 25327 "Yankee Key" (97423). Use names (usablenameoverridelanguage) 57
    /// "'Whiskey' Fault Hammer Console", 60 "'Zulu' Fault Hammer Console", 240 "Power Conduit", 280 "Whiskey Lock", 311 "Power
    /// Conduit Explosive". Indicator names 151 "'Whiskey' Fault Hammer Console", 154 "'Zulu' Fault Hammer Console", 97 and 332
    /// "Power Conduit". Name 10171 Zlinar.
    ///
    /// Sourced: TaRapedia Wrench in the Gears (0.5): giver Commander Darren (Thunderhead Base), turned in by radio; requires level
    /// 47; 300,000 XP, 10,000 credits; one of Graviton V06 Legs, Stealth V06 Boots, Mech V06 Gloves, Bio V06 Helmet (Rare); the
    /// walkthrough: the teleporters from the entrance room, the Whiskey Key in a crate, the X-ray Key in a barricaded room, Zlinar
    /// drops the Yankee Key, the terminal opens the conduit gates, destroy the pipe in each conduit.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 47; requires level 47; giver Darren (510040), turned in by radio (the turn-in text names no one to go to). Bound
    ///    to the squad's copy. The stations are reached by the pads of ThunderheadFaultLeverNpcsV1.
    ///  - 2 the member inside the West station's entrance (AreaEntered); 2's counter text (the key's name) is left out.
    ///  - 3 the member's own Bane crate (7904) on the lower ring gives the Whiskey Key (each member his own); the Whiskey Lock
    ///    (console 7468, name 280, locked until the key is held) at the control room's door takes it (the lock's own use takes
    ///    it, not 3's completion: in a squad's copy a mate's lock completes 3 for a member who holds no key).
    ///  - 4 the "Whiskey" Fault Hammer Console (7468, name 57) in monitoring center A on the upper ring.
    ///  - 6 Zlinar (800052, pool 800053, the upper ring) drops the Yankee Key (100 % while 6 is open; each member his own; held,
    ///    it completes 6 when 6 opens).
    ///  - 5 each West conduit's Power Conduit Explosive (the Detonation Device 7334, name 311; locked until the Yankee Key is held)
    ///    blows its Power Conduit (generator 20594, name 240, not interactable); counter n/2. The key goes with the mission.
    ///  - 7 "Power Conduit View" is left out (a camera view; the server has no mission camera).
    ///  - 8 the member inside the East station's entrance; 9 the "Zulu" Fault Hammer Console (name 60) at the security center;
    ///    10 the two East conduits as 5 (no key); 10 done: the reward. The X-ray Key and the Atta tunnel of the walkthrough are not
    ///    built (deviation): one key per gate.
    ///  - Markers: 2 and 8 the arrival room's pad and the station's entrance; 3 the crate and the lock; 4 151; 6 Zlinar; 5 and 10
    ///    97 and 332 on the conduits; 9 154.
    /// </summary>
    public static class ThunderheadWrenchInTheGearsV1
    {
        public const uint MissionId = 1764;
        public const uint Level = F.Level;
        public const uint FaultLever = F.FaultLever;
        public const uint Darren = 510040;              // Commander Darren - Thunderhead Base (World DB)
        public const uint EnterWest = 2, ControlRoom = 3, MonitoringA = 4, WestPower = 5, Technician = 6, EnterEast = 8, Security = 9, MonitoringB = 10;
        public const uint WestArea = 1, EastArea = 2;
        /// <summary>Scenarios (scene results): the lock opened, console A used, a West conduit blown, the security console used, an
        /// East conduit blown.</summary>
        public const uint LockOpened = 1, ConsoleAUsed = 2, WestBlown = 3, SecurityUsed = 4, EastBlown = 5;
        public const uint CrateSequence = 10, LockSequence = 11, ConsoleASequence = 12, SecuritySequence = 13, WestSequence = 20, EastSequence = 30;

        public const uint WhiskeyTemplate = 97421, WhiskeyClass = 25325;      // MisThunderheadItemLeverkey01 "Whiskey Key"
        public const uint YankeeTemplate = 97423, YankeeClass = 25327;        // MisThunderheadItemLeverkey03 "Yankee Key"
        public const string WhiskeyKey = "whiskey-key", YankeeKey = "yankee-key";
        public const int KeyChance = 100;

        public const uint ConsoleClass = ThunderheadBugEmV1.ConsoleClass;     // UsableTwoStateBaneConsoleSwitchV01
        public const uint OffState = ThunderheadBugEmV1.OffState, OnState = ThunderheadBugEmV1.OnState, UseArgument = 1;
        public const uint CrateClass = Crate.CrateClass, ClosedState = Crate.ClosedState, OpenedState = Crate.OpenedState;
        public const uint GeneratorClass = Ash.GeneratorClass;                // UsableInertDestBaneGeneratorSmallV01
        public const uint IntactState = Ash.IntactState, DestroyedState = Ash.DestroyedState, GeneratorHitPoints = Ash.GeneratorHitPoints;
        public const uint DeviceClass = Ash.DeviceClass;                      // UsableItemAccHumBombV01
        public const uint DeviceReadyState = Ash.DeviceReadyState, DevicePlantedState = Ash.DevicePlantedState;
        public const uint WhiskeyConsoleName = 57, ZuluConsoleName = 60, ConduitName = 240, WhiskeyLockName = 280, ExplosiveName = 311;
        public const uint WhiskeyConsoleMarker = 151, ZuluConsoleMarker = 154, ConduitMarker = 97, SecondConduitMarker = 332;

        public const double EntranceRadius = 8, EntranceHalfHeight = 6, PadMarkerRadius = 3, ObjectMarkerRadius = 4, BossMarkerRadius = 10;

        public static readonly (double X, double Y, double Z) WestEntranceAt = (-294, 319.59, 168);
        public static readonly (double X, double Y, double Z) EastEntranceAt = (260, 295.59, 50);
        public static readonly ScenePosition CrateAt = new(-262f, 351.61f, 340f);
        public static readonly ScenePosition LockAt = new(-194f, 359.59f, 340f);
        public static readonly ScenePosition ConsoleAAt = new(-234f, 359.59f, 342f);
        public static readonly ScenePosition SecurityAt = new(260f, 295.59f, 68f);
        /// <summary>The West conduits' service rooms (x -190 and x -400), the East ones' (x 152 and x 368).</summary>
        public static readonly ScenePosition[] WestDevicesAt = { new(-188f, 311f, 260f), new(-405f, 343f, 274f) };
        public static readonly ScenePosition[] WestConduitsAt = { new(-182f, 311f, 264f), new(-409f, 343f, 277f) };
        public static readonly ScenePosition[] EastDevicesAt = { new(152f, 287f, 167f), new(368f, 287f, 167f) };
        public static readonly ScenePosition[] EastConduitsAt = { new(148f, 287f, 169f), new(372f, 287f, 169f) };

        public const uint Experience = 300000;
        public const uint Credits = 10000;
        public const uint GravitonLegs = 26578;         // Armor_T3_Graviton_V06_RAR_Legs_50_to_50
        public const uint StealthBoots = 46167;         // Armor_T3_Stealth_V06_RAR_Boots_50_to_50
        public const uint MechGloves = 46135;           // Armor_T3_Mech_V06_RAR_Gloves_50_to_50
        public const uint BioHelmet = 46103;            // Armor_T3_Bio_V06_RAR_Helmet_50_to_50

        public const string CrateRole = "fault-whiskey-crate", LockRole = "fault-whiskey-lock", ConsoleARole = "fault-whiskey-console",
            SecurityRole = "fault-zulu-console", ZlinarPoolRole = "fault-zlinar-pool";
        public static string WestDeviceRole(int index) => $"fault-west-explosive-{index + 1}";
        public static string WestConduitRole(int index) => $"fault-west-conduit-{index + 1}";
        public static string EastDeviceRole(int index) => $"fault-east-explosive-{index + 1}";
        public static string EastConduitRole(int index) => $"fault-east-conduit-{index + 1}";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Wrench in the Gears", 17520, Darren, null, Level);
            mission.RadioCompletion();
            mission.Reward(Experience, Credits, new[] { GravitonLegs, StealthBoots, MechGloves, BioHelmet });
            mission.LevelPrerequisite(Level);
            mission.Scenario(LockOpened, "The Whiskey Lock opened", 1);
            mission.Scenario(ConsoleAUsed, "Monitoring center A's console used", 1);
            mission.Scenario(WestBlown, "A West power conduit blown", (uint)WestDevicesAt.Length);
            mission.Scenario(SecurityUsed, "The security center's console used", 1);
            mission.Scenario(EastBlown, "An East power conduit blown", (uint)EastDevicesAt.Length);
            mission.Area(WestArea, FaultLever, WestEntranceAt.X, WestEntranceAt.Y, WestEntranceAt.Z, EntranceRadius, EntranceHalfHeight);
            mission.Area(EastArea, FaultLever, EastEntranceAt.X, EastEntranceAt.Y, EastEntranceAt.Z, EntranceRadius, EntranceHalfHeight);

            mission.Objective(EnterWest, 17536, 17537, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ControlRoom, 17539, 17540, 1, MissionObjectiveState.Inactive);
            mission.Objective(MonitoringA, 17541, 17542, 2, MissionObjectiveState.Inactive);
            mission.Objective(Technician, 17602, 17603, 3, MissionObjectiveState.Inactive);
            mission.Objective(WestPower, 17543, 17544, 4, MissionObjectiveState.Inactive, counterTextId: 17545);
            mission.Objective(EnterEast, 17623, 17624, 5, MissionObjectiveState.Inactive);
            mission.Objective(Security, 17625, 17626, 6, MissionObjectiveState.Inactive);
            mission.Objective(MonitoringB, 17627, 17628, 7, MissionObjectiveState.Inactive, counterTextId: 17629);

            mission.Transition(EnterWest);
            mission.EnterArea(EnterWest, WestArea);
            ThunderheadBugEmV1.Open(mission, EnterWest, 1, ControlRoom);

            // 3: the crate's key in the lock. The lock's own sequence takes the key (Scene): in a squad's copy the lock's event
            // also completes a mate's open 3, and a take here would fail for a mate without a key and hold back the mate's credits.
            mission.Transition(ControlRoom);
            mission.Progress(ControlRoom, MissionProgressEventKind.ScenarioEvent, 1, null, counter: LockOpened);
            ThunderheadBugEmV1.Open(mission, ControlRoom, 1, MonitoringA);

            mission.Transition(MonitoringA);
            mission.Progress(MonitoringA, MissionProgressEventKind.ScenarioEvent, 1, null, counter: ConsoleAUsed);
            ThunderheadBugEmV1.Open(mission, MonitoringA, 1, Technician);

            // 6: Zlinar's key held (a key held from before completes 6 when it opens: ExistingFactObjectiveIds).
            mission.Transition(Technician);
            mission.Progress(Technician, MissionProgressEventKind.ItemAcquired, YankeeClass, 1);
            ThunderheadBugEmV1.Open(mission, Technician, 1, WestPower);

            mission.Transition(WestPower);
            for (var conduit = 1U; conduit <= WestDevicesAt.Length; conduit++)
                mission.Progress(WestPower, MissionProgressEventKind.ScenarioEvent, conduit, (uint)WestDevicesAt.Length, counter: WestBlown, trigger: conduit);
            ThunderheadBugEmV1.Open(mission, WestPower, 1, EnterEast);

            mission.Transition(EnterEast);
            mission.EnterArea(EnterEast, EastArea);
            ThunderheadBugEmV1.Open(mission, EnterEast, 1, Security);

            mission.Transition(Security);
            mission.Progress(Security, MissionProgressEventKind.ScenarioEvent, 1, null, counter: SecurityUsed);
            ThunderheadBugEmV1.Open(mission, Security, 1, MonitoringB);

            mission.Transition(MonitoringB);
            for (var conduit = 1U; conduit <= EastDevicesAt.Length; conduit++)
                mission.Progress(MonitoringB, MissionProgressEventKind.ScenarioEvent, conduit, (uint)EastDevicesAt.Length, counter: EastBlown, trigger: conduit);
            mission.Action(MonitoringB, 1, MissionActionKind.GrantReward, reward: 1);

            var westPad = F.PadAt(F.ArrivalWestPad);
            var eastPad = F.PadAt(F.ArrivalEastPad);
            var zlinar = F.ZlinarAt;
            mission.Indicator(EnterWest, 1, westPad.X, westPad.Y, westPad.Z, PadMarkerRadius, FaultLever);
            mission.Indicator(EnterWest, 2, WestEntranceAt.X, WestEntranceAt.Y, WestEntranceAt.Z, EntranceRadius, FaultLever);
            mission.Indicator(ControlRoom, 3, CrateAt.X, CrateAt.Y, CrateAt.Z, ObjectMarkerRadius, FaultLever);
            mission.Indicator(ControlRoom, 4, LockAt.X, LockAt.Y, LockAt.Z, ObjectMarkerRadius, FaultLever);
            mission.NamedIndicator(MonitoringA, WhiskeyConsoleMarker, ConsoleAAt.X, ConsoleAAt.Y, ConsoleAAt.Z, ObjectMarkerRadius, FaultLever);
            mission.Indicator(Technician, 5, zlinar.X, zlinar.Y, zlinar.Z, BossMarkerRadius, FaultLever);
            mission.NamedIndicator(WestPower, ConduitMarker, WestDevicesAt[0].X, WestDevicesAt[0].Y, WestDevicesAt[0].Z, ObjectMarkerRadius, FaultLever);
            mission.NamedIndicator(WestPower, SecondConduitMarker, WestDevicesAt[1].X, WestDevicesAt[1].Y, WestDevicesAt[1].Z, ObjectMarkerRadius, FaultLever);
            mission.Indicator(EnterEast, 6, eastPad.X, eastPad.Y, eastPad.Z, PadMarkerRadius, FaultLever);
            mission.Indicator(EnterEast, 7, EastEntranceAt.X, EastEntranceAt.Y, EastEntranceAt.Z, EntranceRadius, FaultLever);
            mission.NamedIndicator(Security, ZuluConsoleMarker, SecurityAt.X, SecurityAt.Y, SecurityAt.Z, ObjectMarkerRadius, FaultLever);
            mission.NamedIndicator(MonitoringB, ConduitMarker, EastDevicesAt[0].X, EastDevicesAt[0].Y, EastDevicesAt[0].Z, ObjectMarkerRadius, FaultLever);
            mission.NamedIndicator(MonitoringB, SecondConduitMarker, EastDevicesAt[1].X, EastDevicesAt[1].Y, EastDevicesAt[1].Z, ObjectMarkerRadius, FaultLever);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1764",
                "Native2 17536/17537 c17538, 3 17539/17540, 4 17541/17542, 5 17543/17544 c17545, 6 17602/17603, 7 'Power Conduit " +
                "View' 17604/17605, 8 17623/17624, 9 17625/17626, 10 17627/17628 c17629; no objective conversation. Texts 17520-17524. " +
                "Items 25325 (97421), 25327 (97423). Use names 57, 60, 240, 280, 311. Indicator names 151, 154, 97, 332. Name 10171.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Wrench_in_the_Gears",
                "Giver Commander Darren, radio turn-in; requires level 47; 300000XP, 10000 credits; Graviton V06 Legs, Stealth V06 " +
                "Boots, Mech V06 Gloves, Bio V06 Helmet; teleporters, Whiskey Key crate, X-ray Key, Zlinar's Yankee Key, conduit pipes.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadWrenchInTheGearsV1",
                "Level47; giver Darren 510040, radio turn-in; bound to the squad's copy of 2103; pads 930-935. 2/8 entrance areas; 3 " +
                "crate 7904 key, lock 7468 (name280); 4 console (57); 6 Zlinar 800052 drops 97423; 5/10 two conduits each, devices " +
                "7334 (311) blow generators 20594 (240), West ones need the key; 7 and the X-ray Key not built.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The member's own crate, lock, consoles and conduits; Zlinar's drop and his pool's own respawn in the squad's copy.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = FaultLever,
                MapContextId = FaultLever,
                ExistingFactObjectiveIds = new() { Technician },
                Items = new()
                {
                    new MissionItemBinding(WhiskeyKey, WhiskeyTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove),
                    new MissionItemBinding(YankeeKey, YankeeTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: 1,
                        Drop: new MissionItemDropDefinition(new[] { F.Zlinar }, Technician, FaultLever, KeyChance, 1))
                }
            };
            var start = new SceneSequenceDefinition();
            void Add(string role, SceneActorDefinition actor)
            {
                scene.Actors[role] = actor;
                start.World.Add(new EnsureActorIntent($"create-{role}", role));
            }

            Add(CrateRole, new SceneActorDefinition(CrateRole, SceneActorKind.Object, CrateClass, CrateAt,
                InitialObjectState: ClosedState, UseAction: new SceneObjectAction(MissionId, ControlRoom, CrateSequence, UseArgument)));
            scene.Sequences[CrateSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent($"{CrateRole}-searched", CrateRole, OpenedState),
                    new SetInteractionIntent($"{CrateRole}-done", CrateRole, false)
                },
                Character = { new IssueMissionItemIntent($"{CrateRole}-whiskey-key", MissionId, WhiskeyKey, WhiskeyTemplate, 1) }
            };
            Add(LockRole, new SceneActorDefinition(LockRole, SceneActorKind.Object, ConsoleClass, LockAt,
                InitialObjectState: OffState, NameOverrideId: WhiskeyLockName,
                UseAction: new SceneObjectAction(MissionId, ControlRoom, LockSequence, UseArgument), KeyItemTemplateId: WhiskeyTemplate));
            // The member's own key goes at the member's own use (as PoolsOperationOverlordV1's slots), not with 3's completion.
            scene.Sequences[LockSequence] = Used(LockRole, LockOpened);
            scene.Sequences[LockSequence].Character.Add(
                new ConsumeMissionItemIntent($"{LockRole}-takes-the-whiskey-key", MissionId, WhiskeyKey, 1, MissionItemScope.AssignmentIssued));
            Add(ConsoleARole, new SceneActorDefinition(ConsoleARole, SceneActorKind.Object, ConsoleClass, ConsoleAAt,
                InitialObjectState: OffState, NameOverrideId: WhiskeyConsoleName,
                UseAction: new SceneObjectAction(MissionId, MonitoringA, ConsoleASequence, UseArgument)));
            scene.Sequences[ConsoleASequence] = Used(ConsoleARole, ConsoleAUsed);
            Add(SecurityRole, new SceneActorDefinition(SecurityRole, SceneActorKind.Object, ConsoleClass, SecurityAt,
                InitialObjectState: OffState, NameOverrideId: ZuluConsoleName,
                UseAction: new SceneObjectAction(MissionId, Security, SecuritySequence, UseArgument)));
            scene.Sequences[SecuritySequence] = Used(SecurityRole, SecurityUsed);

            for (var index = 0; index < WestDevicesAt.Length; index++)
                Conduit(scene, Add, WestDeviceRole(index), WestConduitRole(index), WestDevicesAt[index], WestConduitsAt[index], WestPower,
                    WestSequence + (uint)index, WestBlown, (uint)index + 1, YankeeTemplate);
            for (var index = 0; index < EastDevicesAt.Length; index++)
                Conduit(scene, Add, EastDeviceRole(index), EastConduitRole(index), EastDevicesAt[index], EastConduitsAt[index], MonitoringB,
                    EastSequence + (uint)index, EastBlown, (uint)index + 1, 0);

            // Zlinar's pool named: in a squad's copy he comes back on his own respawn time, not 45 min after the kill.
            scene.Actors[ZlinarPoolRole] = new SceneActorDefinition(ZlinarPoolRole, SceneActorKind.PublicSpawn, F.ZlinarPool);
            scene.Sequences[0] = start;
            return scene;
        }

        private static SceneSequenceDefinition Used(string role, uint scenario) => new()
        {
            World =
            {
                new TransitionObjectStateIntent($"{role}-on", role, OnState),
                new SetInteractionIntent($"{role}-done", role, false)
            },
            Signals = { new SceneMissionSignal(MissionId, scenario, 1) }
        };

        private static void Conduit(MissionSceneDefinition scene, System.Action<string, SceneActorDefinition> add, string device, string conduit,
            ScenePosition deviceAt, ScenePosition conduitAt, uint objective, uint sequence, uint scenario, uint step, uint key)
        {
            add(conduit, new SceneActorDefinition(conduit, SceneActorKind.Object, GeneratorClass, conduitAt,
                InitiallyInteractable: false, InitialObjectState: IntactState, NameOverrideId: ConduitName,
                Destruction: new SceneObjectDestruction(MissionId, objective, sequence, GeneratorHitPoints, DestroyedState)));
            add(device, new SceneActorDefinition(device, SceneActorKind.Object, DeviceClass, deviceAt,
                InitialObjectState: DeviceReadyState, NameOverrideId: ExplosiveName,
                UseAction: new SceneObjectAction(MissionId, objective, sequence, UseArgument), KeyItemTemplateId: key));
            scene.Sequences[sequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent($"{device}-planted", device, DevicePlantedState),
                    new SetInteractionIntent($"{device}-closed", device, false),
                    new TransitionObjectStateIntent($"{conduit}-blown", conduit, DestroyedState)
                },
                Signals = { new SceneMissionSignal(MissionId, scenario, step) }
            };
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
