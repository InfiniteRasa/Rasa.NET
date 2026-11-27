using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using F = ThunderheadFaultLeverNpcsV1;
    using W = ThunderheadWrenchInTheGearsV1;

    /// <summary>
    /// Proof of Assurance (native mission 1766), the Fault Lever (squad instance 2103): keep the entrance clear of the Bane until
    /// Engineer Danners can get into the North hammer facility, take him to the Lever Control Room and disable the hammer power
    /// generator with an ordnance from the Atta caves.
    ///
    /// Native: texts 17613-17617 (missionconversation): title "Proof of Assurance", log 17614 "Keep Engineer Danners safe while he
    /// finishes his mission.", offer 17615 ("[Incoming Transmission : Darren] ... our guards saw a large group of bane use the
    /// upper teleporter outside of the fault. Take Engineer Danners in to help disable the hammer control generators ..."),
    /// turn-in 17616 ("[Incoming Transmission : Darren] Great job keeping the bane out of the way ... well done with blowing up
    /// the generators."). Objectives (missionobjective) 1 "Keep the entrance clear." 17635/17636 ("... until Engineer Danners can
    /// access the North Hammer Facility."), 2 "Guard Engineer Danners" 17637/17638 ("Keep the Engineer Danners safe and take him to
    /// the Lever Control Room."), 3 "Interupt the hammer power generator." 17651/17652 ("... You may need to search the Atta caves
    /// for ordinance."). No counters, no objective conversation. Item class 26887 "Eloh Bomb" (template 117230); the Eloh
    /// Reliquary class 10308 (UsableTreasureDispElohReliquaryV01). Name 10149 Engineer Danners.
    ///
    /// Sourced: TaRapedia Proof of Assurance (0.5): offered and turned in by radio; requires Wrench in the Gears; 300,000 XP,
    /// 12,500 credits; one of a Sonic Rocket Launcher, Electric Rifle, Fire Injection Gun, Electric Machine Gun (Rare); the
    /// walkthrough: the Bane teleport into the entrance room, follow the engineer into the northern teleporter, the control room,
    /// the Eloh Bomb from a reliquary in the Atta tunnel onto the main generator's south-west side.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 47; requires 1764; offered by radio when 1764 is rewarded and on arriving in the Fault Lever, turned in by radio.
    ///    Bound to the squad's copy.
    ///  - The member's own Danners (800051, OwnerOnly) in the arrival room from the accept, unhurt by anything (Invulnerable: the
    ///    client has no fail text, as Ashen's Petrovich, 1535).
    ///  - 1 the member's own four Bane (two Thrax Soldiers 531101, two Grenadiers 531102; hostile scene creatures at the north end
    ///    cap) all killed (each its own scene result, counted on hidden 5, open from the accept as 1 is: the client has no counter text
    ///    for 1; in a squad's copy a mate's kills of his own four count too). 1 done: Danners goes through the north pad
    ///    (gone from the room, standing inside the North station's entrance).
    ///  - 2 opens with 1: the member at the Lever Control Room (AreaEntered). Hidden 4 (Inactive until 1 done) the member by
    ///    Danners inside the North station: he follows the member (FollowActorIntent, as set 7's Brown) until 2 is done, then
    ///    stays in the control room. A member who reaches the control room some other way still completes 2 (the follow is the
    ///    scene's, not a condition).
    ///  - 3 opens with 2: the member's own Eloh Reliquary in the North station's Atta cave gives the Eloh Bomb; the member's own
    ///    Power Conduit Explosive (7334, locked until the bomb is held) on the main generator's south-west side takes it (at its
    ///    own use, not with 3's completion: in a squad's copy a mate's explosive completes 3 for a member who holds no bomb) and blows
    ///    the generator (20594, name 240). 3 done: the reward.
    ///  - Markers: 1 the north end cap; 2 Danners inside the North station and the control room; 3 the reliquary and the
    ///    explosive.
    /// </summary>
    public static class ThunderheadProofOfAssuranceV1
    {
        public const uint MissionId = 1766;
        public const uint Level = F.Level;
        public const uint FaultLever = F.FaultLever;
        public const uint KeepClear = 1, GuardDanners = 2, Interrupt = 3, MetDanners = 4, Tally = 5;
        public const uint ControlArea = 1, DannersArea = 2;
        /// <summary>Scenarios: a Bane down (one step each); Danners goes north (1 done); he follows (4 done); he stays (2 done);
        /// the generator blown. The reliquary and the explosive answer only while 3 is open (MissionUseAvailable).</summary>
        public const uint BaneDown = 1, DannersGoes = 2, DannersFollows = 3, DannersStays = 4, Blown = 5;
        public const uint WaveSequence = 20, ReliquarySequence = 10, ExplosiveSequence = 11;

        public const uint ThraxSoldier = 531101, ThraxGrenadier = 531102;    // Thunderhead's (World DB)
        public static readonly (uint Creature, ScenePosition At)[] Wave =
        {
            (ThraxSoldier, new(1f, 325.61f, 159f)), (ThraxGrenadier, new(0f, 325.62f, 165f)),
            (ThraxSoldier, new(1f, 325.62f, 166f)), (ThraxGrenadier, new(0f, 325.62f, 168f))
        };

        public const uint BombTemplate = 117230, BombClass = 26887;           // Mis_FaultLever_Eloh_Bomb "Eloh Bomb"
        public const string BombKey = "eloh-bomb";
        public const uint ReliquaryClass = 10308;       // UsableTreasureDispElohReliquaryV01
        public const uint ClosedState = W.ClosedState, OpenedState = W.OpenedState, UseArgument = 1;

        public static readonly ScenePosition DannersAt = new((float)F.DannersAt.X, (float)F.DannersAt.Y, (float)F.DannersAt.Z);
        public static readonly ScenePosition DannersNorthAt = new((float)F.DannersNorthAt.X, (float)F.DannersNorthAt.Y, (float)F.DannersNorthAt.Z);
        public static readonly (double X, double Y, double Z) ControlRoomAt = (-10, 353.6, 480);
        public static readonly ScenePosition ReliquaryAt = new(66f, 336.6f, 465f);
        public static readonly ScenePosition ExplosiveAt = new(-69f, 345.54f, 446f);
        public static readonly ScenePosition GeneratorAt = new(-73f, 346.4f, 446f);
        /// <summary>The "met Danners" area, r6 round him: the North pad (8 m south) sits in a dead-end corridor (walkable x 44-50, props
        /// x 42-44 and 50-52) and every way out runs north past him; r6 covers the corridor's whole width and leaves the pad's
        /// arrival outside (an arrival inside is no entry). r4 held the walkable lanes with about 0.5 m to spare (audit 2026-11-27).</summary>
        public const double ControlRadius = 8, ControlHalfHeight = 4, DannersRadius = 6, DannersHalfHeight = 4;
        public const double WaveMarkerRadius = 8, NpcMarkerRadius = 6, ObjectMarkerRadius = 4;

        public const uint Experience = 300000;
        public const uint Credits = 12500;
        public const uint SonicRocketLauncher = 50563;  // Weapon_Avatar_RocketLauncher_Sonic_RAR_50_to_50
        public const uint ElectricRifle = 50532;        // Weapon_Avatar_Rifle_Electric_RAR_50_to_50
        public const uint FireInjectionGun = 48061;     // Weapon_Avatar_InjectionGun_Fire_RAR_50_to_50
        public const uint ElectricMachineGun = 48161;   // Weapon_Avatar_MachineGun_Electric_RAR_50_to_50

        public const string DannersRole = "fault-danners", DannersNorthRole = "fault-danners-north", ReliquaryRole = "fault-eloh-reliquary",
            ExplosiveRole = "fault-generator-explosive", GeneratorRole = "fault-main-generator";
        public static string BaneRole(int index) => $"fault-entrance-bane-{index + 1}";

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Proof of Assurance", 17613, null, null, Level);
            mission.RadioOfferAndCompletion(MissionOfferSourceDefinition.MissionRewarded(W.MissionId),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, FaultLever));
            mission.Reward(Experience, Credits, new[] { SonicRocketLauncher, ElectricRifle, FireInjectionGun, ElectricMachineGun });
            mission.Prerequisite(W.MissionId);
            mission.Scenario(BaneDown, "A Bane at the entrance killed", (uint)Wave.Length);
            mission.Scenario(DannersGoes, "Danners goes north (1 done)", 0);
            mission.Scenario(DannersFollows, "Danners follows (4 done)", 0);
            mission.Scenario(DannersStays, "Danners stays in the control room (2 done)", 0);
            mission.Scenario(Blown, "The main generator blown", 1);
            mission.Area(ControlArea, FaultLever, ControlRoomAt.X, ControlRoomAt.Y, ControlRoomAt.Z, ControlRadius, ControlHalfHeight);
            mission.Area(DannersArea, FaultLever, DannersNorthAt.X, DannersNorthAt.Y, DannersNorthAt.Z, DannersRadius, DannersHalfHeight);

            mission.Objective(KeepClear, 17635, 17636, 0, MissionObjectiveState.Incomplete);
            mission.Objective(GuardDanners, 17637, 17638, 1, MissionObjectiveState.Inactive);
            mission.Objective(Interrupt, 17651, 17652, 2, MissionObjectiveState.Inactive);
            mission.Objective(MetDanners, 17637, 17638, 3, MissionObjectiveState.Inactive, required: false);       // hidden
            mission.Objective(Tally, 17635, 17636, 4, MissionObjectiveState.Incomplete, required: false);          // hidden

            // Hidden 5 counts the four (the client has no counter text for 1); open from the accept, as 1 is.
            mission.Transition(Tally);
            for (var bane = 1U; bane <= Wave.Length; bane++)
                mission.Progress(Tally, MissionProgressEventKind.ScenarioEvent, bane, (uint)Wave.Length, counter: BaneDown, trigger: bane);
            mission.Transition(KeepClear);
            mission.ObjectiveState(KeepClear, Tally, MissionObjectiveState.Completed);
            ThunderheadBugEmV1.Open(mission, KeepClear, 1, GuardDanners);
            ThunderheadBugEmV1.Open(mission, KeepClear, 3, MetDanners);
            mission.Action(KeepClear, 5, MissionActionKind.StartScenario, scenario: DannersGoes);

            mission.Transition(MetDanners);
            mission.EnterArea(MetDanners, DannersArea);
            mission.Action(MetDanners, 1, MissionActionKind.StartScenario, scenario: DannersFollows);

            mission.Transition(GuardDanners);
            mission.EnterArea(GuardDanners, ControlArea);
            ThunderheadBugEmV1.Open(mission, GuardDanners, 1, Interrupt);
            mission.Action(GuardDanners, 3, MissionActionKind.StartScenario, scenario: DannersStays);

            mission.Transition(Interrupt);
            // The explosive's own sequence takes the bomb (Scene), not 3's completion: in a squad's copy the explosive's event
            // also completes a mate's open 3, and a take here would fail for a mate without a bomb and hold back the mate's credits.
            mission.Progress(Interrupt, MissionProgressEventKind.ScenarioEvent, 1, null, counter: Blown);
            mission.Action(Interrupt, 1, MissionActionKind.GrantReward, reward: 1);

            var wave = Wave[1].At;
            mission.Indicator(KeepClear, 1, wave.X, wave.Y, wave.Z, WaveMarkerRadius, FaultLever);
            mission.Indicator(GuardDanners, 2, DannersNorthAt.X, DannersNorthAt.Y, DannersNorthAt.Z, NpcMarkerRadius, FaultLever);
            mission.Indicator(GuardDanners, 3, ControlRoomAt.X, ControlRoomAt.Y, ControlRoomAt.Z, ControlRadius, FaultLever);
            mission.Indicator(Interrupt, 4, ReliquaryAt.X, ReliquaryAt.Y, ReliquaryAt.Z, ObjectMarkerRadius, FaultLever);
            mission.Indicator(Interrupt, 5, ExplosiveAt.X, ExplosiveAt.Y, ExplosiveAt.Z, ObjectMarkerRadius, FaultLever);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1766",
                "Native1 'Keep the entrance clear.' 17635/17636, 2 'Guard Engineer Danners' 17637/17638, 3 'Interupt the hammer " +
                "power generator.' 17651/17652; no counters, no objective conversation. Texts 17613-17617. Item class26887 Eloh Bomb " +
                "(117230); class10308 Eloh Reliquary. Name 10149.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Proof_of_Assurance",
                "Radio; requires Wrench in the Gears; 300000XP, 12500 credits; Sonic Rocket Launcher, Electric Rifle, Fire Injection " +
                "Gun, Electric Machine Gun; Bane teleport in, follow the engineer north, control room, Eloh Bomb on the generator.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadProofOfAssuranceV1",
                "Level47; radio offer (1764 rewarded, arrival in 2103), radio turn-in; requires 1764; bound to the squad's copy. " +
                "Danners 800051 own, invulnerable; 1 four hostile 531101/531102 at the north cap; 1 done Danners to the North " +
                "entrance; hidden 4 by him: he follows; 2 control-room area; 3 reliquary 10308 bomb, explosive 7334 (key) blows 20594.", 0.3);

            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = FaultLever,
                MapContextId = FaultLever,
                HiddenObjectiveIds = new() { MetDanners, Tally },
                DefeatSequences = new(),
                Items = new()
                {
                    new MissionItemBinding(BombKey, BombTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                }
            };
            var unhurt = new ActorGameplayPolicy { Invulnerable = true };
            scene.Actors[DannersRole] = new SceneActorDefinition(DannersRole, SceneActorKind.Creature, F.Danners, DannersAt,
                GameplayPolicy: unhurt, OwnerOnly: true);
            scene.Actors[DannersNorthRole] = new SceneActorDefinition(DannersNorthRole, SceneActorKind.Creature, F.Danners, DannersNorthAt,
                GameplayPolicy: unhurt, FollowOffset: new ScenePosition(0f, 0f, -2.5f), OwnerOnly: true);
            scene.Actors[ReliquaryRole] = new SceneActorDefinition(ReliquaryRole, SceneActorKind.Object, ReliquaryClass, ReliquaryAt,
                InitialObjectState: ClosedState, UseAction: new SceneObjectAction(MissionId, Interrupt, ReliquarySequence, UseArgument));
            scene.Actors[GeneratorRole] = new SceneActorDefinition(GeneratorRole, SceneActorKind.Object, W.GeneratorClass, GeneratorAt,
                InitiallyInteractable: false, InitialObjectState: W.IntactState, NameOverrideId: W.ConduitName,
                Destruction: new SceneObjectDestruction(MissionId, Interrupt, ExplosiveSequence, W.GeneratorHitPoints, W.DestroyedState));
            scene.Actors[ExplosiveRole] = new SceneActorDefinition(ExplosiveRole, SceneActorKind.Object, W.DeviceClass, ExplosiveAt,
                InitialObjectState: W.DeviceReadyState, NameOverrideId: W.ExplosiveName,
                UseAction: new SceneObjectAction(MissionId, Interrupt, ExplosiveSequence, UseArgument), KeyItemTemplateId: BombTemplate);

            var start = new SceneSequenceDefinition
            {
                World =
                {
                    new EnsureActorIntent($"create-{DannersRole}", DannersRole),
                    new EnsureActorIntent($"create-{ReliquaryRole}", ReliquaryRole),
                    new EnsureActorIntent($"create-{GeneratorRole}", GeneratorRole),
                    new EnsureActorIntent($"create-{ExplosiveRole}", ExplosiveRole)
                }
            };
            for (var index = 0; index < Wave.Length; index++)
            {
                var role = BaneRole(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, Wave[index].Creature, Wave[index].At,
                    Orientation: 3.1416, GameplayPolicy: Plateau.PlateauSilentButDeadlyV1.Hostile());
                start.World.Add(new EnsureActorIntent($"{role}-comes", role));
                start.World.Add(QuestSceneIntents.Attack($"{role}-attacks", role));
                scene.DefeatSequences[role] = WaveSequence + (uint)index;
                scene.Sequences[WaveSequence + (uint)index] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, BaneDown, (uint)index + 1) }
                };
            }
            scene.Sequences[0] = start;
            scene.Sequences[DannersGoes] = new SceneSequenceDefinition
            {
                World =
                {
                    new RemoveActorIntent("danners-leaves-the-entrance", DannersRole),
                    new EnsureActorIntent("danners-in-the-north-station", DannersNorthRole)
                }
            };
            scene.Sequences[DannersFollows] = new SceneSequenceDefinition { World = { new FollowActorIntent("danners-follows", DannersNorthRole, 0, Enabled: true) } };
            scene.Sequences[DannersStays] = new SceneSequenceDefinition { World = { new FollowActorIntent("danners-stays", DannersNorthRole, 0, Enabled: false) } };
            scene.Sequences[ReliquarySequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent($"{ReliquaryRole}-opened", ReliquaryRole, OpenedState),
                    new SetInteractionIntent($"{ReliquaryRole}-done", ReliquaryRole, false)
                },
                Character = { new IssueMissionItemIntent($"{ReliquaryRole}-bomb", MissionId, BombKey, BombTemplate, 1) }
            };
            scene.Sequences[ExplosiveSequence] = new SceneSequenceDefinition
            {
                World =
                {
                    new TransitionObjectStateIntent($"{ExplosiveRole}-planted", ExplosiveRole, W.DevicePlantedState),
                    new SetInteractionIntent($"{ExplosiveRole}-closed", ExplosiveRole, false),
                    new TransitionObjectStateIntent($"{GeneratorRole}-blown", GeneratorRole, W.DestroyedState)
                },
                Character = { new ConsumeMissionItemIntent("generator-takes-the-bomb", MissionId, BombKey, 1, MissionItemScope.AssignmentIssued) },
                Signals = { new SceneMissionSignal(MissionId, Blown, 1) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
