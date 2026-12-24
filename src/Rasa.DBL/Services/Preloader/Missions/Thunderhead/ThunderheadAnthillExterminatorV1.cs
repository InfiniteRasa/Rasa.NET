using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadRivasaNpcsV1;

    /// <summary>
    /// Anthill Exterminator (native mission 1426), Rivasa Atta Colony (squad instance 2112): Captain Westhead's commandos Moritz
    /// and Jarlen died with the toxic flares; find their bodies, take the flares and place them round the colony.
    ///
    /// Native: texts 12364-12368 (missionconversation; 12368 "none"): title "Anthill Exterminator", log 12365 "Find Moritz and
    /// Jarlen's bodies. Recover the flares. Place the flares around the colony to help kill off the Atta.", offer 12366, turn-in
    /// 12367. Objectives (missionobjective) 1 "Get the Flares from the Corpses" 12369/12370; 2 "Find Moritz &amp; Jarlen's Corpses"
    /// 12371/12372 counter 12373 "Guards Killed"; 3 "Place The Toxic Flares" 12374/12375 counter 12401 "Flares Placed"; 4-13
    /// "Strategic Location #n" (5-11 #1-#7 16142-16154, 4 #8 16140, 12 #9 16156, 13 #10 16158). No objective conversation. Item
    /// class 25881 Rivasa_Poisoned_Flares (template 110884, stack 10). Map labels 858 "Burial Chamber" (110.2, 44.3, -40.5), 856
    /// "Food Storage" (-397.6, 41.8, 279.4), 143 "Queen's Chamber".
    ///
    /// Sourced: TaRapedia Anthill Exterminator (0.5): giver and reward giver Captain Westhead; no requirement; 190,000 XP, 10,750
    /// credits; one of EMP Torqueshell Rifle, Incendiary RPG Launcher, Leech Gun, Electric Chaingun; the bodies in the Burial
    /// Chamber; a patch note: the flares cannot be placed out of order.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 43; giver and receiver Westhead (800046); bound to the squad's copy.
    ///  - 2 (first): three Atta Soldiers (531098, the member's own hostile scene creatures) guard the two bodies on the Burial
    ///    Chamber's floor; all three killed (counter n/3) complete 2; 1 opens and the bodies become usable.
    ///  - 1: each body (UsableTreasureDispHumCorpse*, arg1) searched once; the second search gives the member's own ten flares with
    ///    hidden 14's count (14 opens with 1, so another squad member's searches cannot fill it before this member's 1 is open; one step, so a full bag refuses it as a whole; a mission action: squad copies issue by action,
    ///    QUEST-RULES); 14 done completes 1; 3 and Strategic Location #1 open.
    ///  - 3 and 4-13: ten flare spots (the client's item acceptor 23150 UsableItemAccHumDropzoneFlareV01, augmentation 43, use
    ///    argument 1 (usabledata), states 119 ready / 121 placed as the other acceptors (ESTIMATE)), locked to the flares, one
    ///    after the other along the colony's Atta ground from the Burial route to Food Storage and back to the Queen's Chamber:
    ///    #n's spot is usable and its objective open only once #n-1 is placed (the patch note). Each use sends only the event;
    ///    the objective takes a flare, then the spot shows it placed and #n+1's spot becomes usable. 3 counts
    ///    n/10; #10 placed: the reward (the turn-in at Westhead).
    ///  - Markers: 2 the Burial Chamber's floor (r20; the client has no indicator name for it: 858 is a map label); 1 each
    ///    body; each location its spot; 3 all ten spots.
    /// </summary>
    public static class ThunderheadAnthillExterminatorV1
    {
        public const uint MissionId = 1426;
        public const uint Level = 43;
        public const uint Rivasa = N.Rivasa;
        public const uint GetTheFlares = 1, FindTheCorpses = 2, PlaceTheFlares = 3, BodiesTally = 14;
        public const uint Locations = 10;
        /// <summary>
        /// Scenarios: a guard killed, a body searched, a flare placed (one step each); the bodies usable (2 done); #1's spot
        /// usable (1 done, the flares given).
        /// </summary>
        public const uint GuardDown = 1, Searched = 2, Placed = 3, BodiesReady = 4, FirstSpotReady = 5;
        /// <summary>Scenario (and scene sequence) after location #n's flare is taken: its spot placed, #n+1's usable: SpotPlacedFrom + n.</summary>
        public const uint SpotPlacedFrom = 60;
        public const uint GuardSequence = 30, BodySequence = 40, SpotSequence = 50;

        public const uint FlareTemplate = 110884, FlareClass = 25881;  // Rivasa_Poisoned_Flares
        public const string FlareKey = "rivasa-poisoned-flares";
        public const uint Flares = 10;
        public static readonly uint[] BodyClasses = { 24995, 24991 };      // UsableTreasureDispHumCorpseMaleV01, FemaleV01
        public const uint ClosedState = 200, OpenedState = 201, BodyUseArgument = 1;
        public const uint SpotClass = 23150;            // UsableItemAccHumDropzoneFlareV01
        public const uint SpotReadyState = 119, SpotPlacedState = 121, SpotUseArgument = 1;
        public const uint Guard = 531098;               // Atta Soldier - Thunderhead (World DB), level 41
        public const double ChamberMarkerRadius = 20, ObjectMarkerRadius = 6;

        /// <summary>The Burial Chamber's floor between the bodies (map label 858 at (110.2, 44.3, -40.5) floats over the chamber).</summary>
        public static readonly (double X, double Y, double Z) BurialChamberAt = (81, 29.18, -38);
        public static readonly ScenePosition[] BodiesAt = { new(81f, 29.18f, -8f), new(81f, 29.18f, -69f) };
        public static readonly ScenePosition[] GuardsAt = { new(85f, 29.18f, -10f), new(83f, 29.31f, -68f), new(81f, 28.56f, -38f) };

        /// <summary>
        /// Strategic Locations #1-#10 (the flare spots), in their order. #2 at (-70, 82.89, 193) on the way from #1 to #3, not the
        /// first build's (-70, 76.93, 227): that ledge has no client-floor way in (a 59-degree band at (-72.3, 77.13, 220.6), probe
        /// 2026-11-27). #10 at (-98, 59.81, 399) on the way from #9 into the Queen's Chamber, not the first build's (-25, 66.81, 383)
        /// behind the chamber: its leg from #9 passed the Imperial Guard 16.9 m off his point (8.5 m from where he strolls);
        /// the new spot is 50 m from the Guard, 45 m from Zothgar (audit 2026-11-27).
        /// </summary>
        public static readonly ScenePosition[] SpotsAt =
        {
            new(-62f, 89.93f, 124f), new(-70f, 82.89f, 193f), new(-135f, 75.31f, 256f), new(-216f, 68.81f, 262f), new(-300f, 56.68f, 277f),
            new(-365f, 49.93f, 297f), new(-398f, 41.68f, 280f), new(-159f, 48.13f, 392f), new(-115f, 56.06f, 403f), new(-98f, 59.81f, 399f)
        };

        /// <summary>Location #n's objective and texts (missionobjective 1426: #8 is objective 4).</summary>
        public static readonly (uint Objective, uint Name, uint Body)[] LocationObjectives =
        {
            (5, 16142, 16143), (6, 16144, 16145), (7, 16146, 16147), (8, 16148, 16149), (9, 16150, 16151),
            (10, 16152, 16153), (11, 16154, 16155), (4, 16140, 16141), (12, 16156, 16157), (13, 16158, 16159)
        };

        public const uint Experience = 190000;
        public const uint Credits = 10750;
        public const uint EmpTorqueshell = 12117;       // Weapon_Avatar_Torqueshell_Rifle_EMP_UNC_43_to_47
        public const uint IncendiaryRpgLauncher = 47916;   // Weapon_Avatar_GrenadeLauncher_Fire_UNC_40_to_44
        public const uint LeechGun = 45763;             // Weapon_Avatar_LeechGun_Physical_UNC_39_to_43
        public const uint ElectricChaingun = 12027;     // Weapon_Avatar_MachineGun_Electric_UNC_43_to_47

        public static string GuardRole(int index) => $"rivasa-burial-guard-{index + 1}";
        public static string BodyRole(int index) => $"rivasa-commando-body-{index + 1}";
        public static string SpotRole(int number) => $"rivasa-strategic-location-{number}";
        public static uint Location(int number) => LocationObjectives[number - 1].Objective;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Anthill Exterminator", 12364, N.Westhead, N.Westhead, Level);
            mission.Reward(Experience, Credits, new[] { EmpTorqueshell, IncendiaryRpgLauncher, LeechGun, ElectricChaingun });
            mission.Scenario(GuardDown, "A burial guard killed", (uint)GuardsAt.Length);
            mission.Scenario(Searched, "A commando's body searched", (uint)BodiesAt.Length);
            mission.Scenario(Placed, "A toxic flare placed", Locations);
            mission.Scenario(BodiesReady, "The bodies usable (2 done)", 0);
            mission.Scenario(FirstSpotReady, "Strategic Location #1 usable (1 done)", 0);
            for (var number = 1; number <= Locations; number++)
                mission.Scenario(SpotPlacedFrom + (uint)number, $"Strategic Location #{number} placed (its flare taken)", 0);

            mission.Objective(FindTheCorpses, 12371, 12372, 0, MissionObjectiveState.Incomplete, counterTextId: 12373);
            mission.Objective(GetTheFlares, 12369, 12370, 1, MissionObjectiveState.Inactive);
            mission.Objective(PlaceTheFlares, 12374, 12375, 2, MissionObjectiveState.Inactive, counterTextId: 12401);
            mission.Objective(BodiesTally, 12369, 12370, 13, MissionObjectiveState.Inactive, required: false);      // hidden, opened with 1
            for (var number = 1; number <= Locations; number++)
            {
                var (objective, name, body) = LocationObjectives[number - 1];
                mission.Objective(objective, name, body, 2 + (uint)number, MissionObjectiveState.Inactive);
            }

            // 2: the three guards killed; 1 opens, the bodies usable.
            mission.Transition(FindTheCorpses);
            for (var guard = 1U; guard <= GuardsAt.Length; guard++)
                mission.Progress(FindTheCorpses, MissionProgressEventKind.ScenarioEvent, guard, (uint)GuardsAt.Length, counter: GuardDown, trigger: guard);
            ThunderheadBugEmV1.Open(mission, FindTheCorpses, 1, GetTheFlares);
            mission.Action(FindTheCorpses, 3, MissionActionKind.StartScenario, scenario: BodiesReady);
            // Hidden 14 opens with 1, not at the accept: in a squad's copy another member's searches count for every member with
            // an open objective (GroupCreditService), and 1's ObjectiveState trigger fires only on 14's change; 14 done while 1
            // still waits (a late accept, a member off the copy) would leave 1 open for good (audit 2026-11-27).
            ThunderheadBugEmV1.Open(mission, FindTheCorpses, 4, BodiesTally);     // actions 4 (reveal; hidden: no client row) and 5 (activate)

            // 1: both bodies searched: the member's own ten flares; 3 and #1 open, #1's spot usable.
            // Hidden 14 counts the two bodies (the client's 1 has no counter text) and gives the flares with the second search
            // (one step: a full bag refuses the search as a whole, the body stays closed and usable); 14 done: 1.
            mission.Transition(BodiesTally);
            for (var body = 1U; body <= BodiesAt.Length; body++)
                mission.Progress(BodiesTally, MissionProgressEventKind.ScenarioEvent, body, (uint)BodiesAt.Length, counter: Searched, trigger: body);
            mission.Action(BodiesTally, 1, MissionActionKind.IssueMissionItem,
                itemIntent: new IssueMissionItemIntent("the-bodies-give-the-flares", MissionId, FlareKey, FlareTemplate, Flares));
            mission.Transition(GetTheFlares);
            mission.ObjectiveState(GetTheFlares, BodiesTally, MissionObjectiveState.Completed);
            ThunderheadBugEmV1.Open(mission, GetTheFlares, 2, PlaceTheFlares);
            ThunderheadBugEmV1.Open(mission, GetTheFlares, 4, Location(1));
            mission.Action(GetTheFlares, 6, MissionActionKind.StartScenario, scenario: FirstSpotReady);

            // 3: n/10 flares placed.
            mission.Transition(PlaceTheFlares);
            for (var number = 1U; number <= Locations; number++)
                mission.Progress(PlaceTheFlares, MissionProgressEventKind.ScenarioEvent, number, Locations, counter: Placed, trigger: number);

            // 4-13: #n's spot used: its flare taken, then the spot placed and #n+1's usable; #n+1 opens; #10: the reward.
            for (var number = 1; number <= Locations; number++)
            {
                var objective = Location(number);
                mission.Transition(objective);
                mission.Progress(objective, MissionProgressEventKind.ScenarioEvent, (uint)number, null, counter: Placed);
                mission.Action(objective, 1, MissionActionKind.ConsumeMissionItem,
                    itemIntent: new ConsumeMissionItemIntent($"location-{number}-takes-a-flare", MissionId, FlareKey, 1, MissionItemScope.AssignmentIssued));
                mission.Action(objective, 2, MissionActionKind.StartScenario, scenario: SpotPlacedFrom + (uint)number);
                if (number < Locations)
                    ThunderheadBugEmV1.Open(mission, objective, 3, Location(number + 1));
                else
                    mission.Action(objective, 3, MissionActionKind.GrantReward, reward: 1);
                var spot = SpotsAt[number - 1];
                mission.Indicator(objective, (uint)number, spot.X, spot.Y, spot.Z, ObjectMarkerRadius, Rivasa);
                mission.Indicator(PlaceTheFlares, 30 + (uint)number, spot.X, spot.Y, spot.Z, ObjectMarkerRadius, Rivasa);
            }

            mission.Indicator(FindTheCorpses, 20, BurialChamberAt.X, BurialChamberAt.Y, BurialChamberAt.Z, ChamberMarkerRadius, Rivasa);
            for (var index = 0; index < BodiesAt.Length; index++)
                mission.Indicator(GetTheFlares, 20 + (uint)index + 1, BodiesAt[index].X, BodiesAt[index].Y, BodiesAt[index].Z, ObjectMarkerRadius, Rivasa);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1426",
                "Native1 'Get the Flares from the Corpses' 12369/12370; 2 'Find Moritz & Jarlen's Corpses' 12371/12372 c12373 " +
                "'Guards Killed'; 3 'Place The Toxic Flares' 12374/12375 c12401; 4-13 Strategic Location #8, #1-#7, #9, #10 " +
                "16140-16159; no objective conversation. Texts 12364-12368. Item class25881 (110884, stack10). Labels 858, 856, 143.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Anthill_Exterminator",
                "Giver/reward giver Captain Westhead; no requirement; 190000XP, 10750 credits; EMP Torqueshell Rifle, Incendiary RPG " +
                "Launcher, Leech Gun, Electric Chaingun; the bodies in the Burial Chamber; the flares cannot be placed out of order.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadAnthillExterminatorV1",
                "Level43; giver/receiver Westhead 800046; bound to the squad's copy of 2112. 2 three hostile 531098 at the bodies; 1 " +
                "two bodies 24995/24991 (arg1), both searched: ten flares; 3 and 4-13 ten acceptors 23150 (arg1, 119->121 ESTIMATE) locked to " +
                "110884, in order. Items 12117, 47916, 45763, 12027.", 0.3);

            mission.Enable(Scene());
        }

        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Rivasa,
                MapContextId = Rivasa,
                HiddenObjectiveIds = new() { BodiesTally },
                DefeatSequences = new(),
                Items = new()
                {
                    new MissionItemBinding(FlareKey, FlareTemplate, MissionItemScope.AssignmentIssued, Flares,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                }
            };
            var start = new SceneSequenceDefinition();
            for (var index = 0; index < GuardsAt.Length; index++)
            {
                var role = GuardRole(index);
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Creature, Guard, GuardsAt[index],
                    Orientation: index * 2.1, GameplayPolicy: Plateau.PlateauSilentButDeadlyV1.Hostile());
                start.World.Add(new EnsureActorIntent($"{role}-stands", role));
                scene.DefeatSequences[role] = GuardSequence + (uint)index;
                scene.Sequences[GuardSequence + (uint)index] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, GuardDown, (uint)index + 1) }
                };
            }
            var bodiesReady = new SceneSequenceDefinition();
            for (var index = 0; index < BodiesAt.Length; index++)
            {
                var role = BodyRole(index);
                var sequence = BodySequence + (uint)index;
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, BodyClasses[index], BodiesAt[index],
                    Orientation: index * 1.9, InitiallyInteractable: false, InitialObjectState: ClosedState,
                    UseAction: new SceneObjectAction(MissionId, GetTheFlares, sequence, BodyUseArgument));
                start.World.Add(new EnsureActorIntent($"create-{role}", role));
                bodiesReady.World.Add(new SetInteractionIntent($"{role}-usable", role, true));
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{role}-searched", role, OpenedState),
                        new SetInteractionIntent($"{role}-done", role, false)
                    },
                    Signals = { new SceneMissionSignal(MissionId, Searched, (uint)index + 1) }
                };
            }
            for (var number = 1; number <= Locations; number++)
            {
                var role = SpotRole(number);
                var sequence = SpotSequence + (uint)number;
                scene.Actors[role] = new SceneActorDefinition(role, SceneActorKind.Object, SpotClass, SpotsAt[number - 1],
                    InitiallyInteractable: false, InitialObjectState: SpotReadyState,
                    UseAction: new SceneObjectAction(MissionId, Location(number), sequence, SpotUseArgument), KeyItemTemplateId: FlareTemplate);
                start.World.Add(new EnsureActorIntent($"create-{role}", role));
                // The use sends only the event; the flare's take (the objective's action) comes first, then this.
                scene.Sequences[sequence] = new SceneSequenceDefinition
                {
                    Signals = { new SceneMissionSignal(MissionId, Placed, (uint)number) }
                };
                var placed = new SceneSequenceDefinition
                {
                    World =
                    {
                        new TransitionObjectStateIntent($"{role}-placed", role, SpotPlacedState),
                        new SetInteractionIntent($"{role}-done", role, false)
                    }
                };
                if (number < Locations)
                    placed.World.Add(new SetInteractionIntent($"{SpotRole(number + 1)}-usable", SpotRole(number + 1), true));
                scene.Sequences[SpotPlacedFrom + (uint)number] = placed;
            }
            scene.Sequences[0] = start;
            scene.Sequences[BodiesReady] = bodiesReady;
            scene.Sequences[FirstSpotReady] = new SceneSequenceDefinition
            {
                World = { new SetInteractionIntent($"{SpotRole(1)}-usable", SpotRole(1), true) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
