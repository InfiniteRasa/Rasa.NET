using System.Collections.Generic;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using B = ThunderheadBaseNpcsV1;
    using N = ThunderheadSubstationNpcsV1;

    /// <summary>
    /// Supply Pass (native mission 1883), Ligo Thunderhead: Captain Jacobs at Thunderhead Base sends a supply package to Field
    /// Sgt. Eiserloh's squad, stuck deep in Vashtar Pass, and wants the pass cleared of Lashers on the way.
    ///
    /// Native: texts 19284-19288 (missionconversation): log "Captain Jacobs wants you to clear the Vashtar Pass of Lashers while
    /// delivering much needed supplies to Field Sgt. Eiserloh deep inside the pass.", offer "So many useless bodies around
    /// here... I've got some poor saps that are stuck inside Vashtar Pass to the north. ...", turn-in "I can't think you enough
    /// for clearing some of those Lashers. ... These supplies are going to come in handy big time too!", 19288 "none";
    /// objectives (missionobjective) 1 "Deliver the Supplies" 19448/19449, 2 "Eliminate Lashers" 19452/19453 counter 19454
    /// "Lashers Killed", 3 "Tracker" 19455/19456 (no body text); objective conversation (1883, 1) package 2350 (Eiserloh):
    /// variant 1 19450 "These supplies are a big help, but what I'm really worried about are these Lashers!", variant 850 19451
    /// "Way to clear the way to bring us these supplies!". Item class 28651 "Vashtar Supply Package" (template 119008). Names
    /// 9197 Jacobs, 10313 Eiserloh.
    ///
    /// Sourced: the mission list of the crossref (giver Captain Jacobs, 0.5); no TaRapedia reward or count.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); no prerequisite. The package at the accept (the player's for the mission).
    ///  - 2: 12 kills (as 1570's Lashers, TaRapedia's x/12) of the Vashtar Pass Lasher (ThunderheadBaseNpcsV1, its own row so
    ///    Brimstone's Lashers do not count) in three new pools in the pass; the squad's credit (NearbyParty 200 m), as 1570's
    ///    (patch notes 2007-11-13 for Cleaning Crew). 2 done sets the server flag 1883001.
    ///  - 1: Eiserloh takes the package by the client's variant 850 when 2 is done before (the flag), else by variant 1.
    ///  - 3 "Tracker" left out (D5). Reward 90000 XP, 6150 credits, no items (no source; as D17).
    ///  - Markers: Eiserloh (r8), each Lasher pool (r20).
    /// </summary>
    public static class ThunderheadSupplyPassV1
    {
        public const uint MissionId = 1883;
        public const uint Level = 42;
        public const uint Jacobs = N.Jacobs, Eiserloh = B.Eiserloh, Package = B.EiserlohPackage;
        public const uint Deliver = 1, Lashers = 2;
        public const uint Kills = 12;
        public const uint Lasher = B.VashtarLasher;
        public const uint BeforeVariant = 1, AfterVariant = 850;
        public const uint BeforeTransition = 1, AfterTransition = 2;
        public const uint ClearedFlag = 1883001;
        public const float SquadRadius = ThunderheadFixAV1.SquadRadius;

        public const uint PackageTemplate = 119008, PackageClass = 28651;   // MisThunderheadItemVashtarSupplies
        public const string PackageKey = "vashtar-supply-package";
        public const double NpcMarkerRadius = 8, PoolMarkerRadius = 20;

        public const uint Experience = 90000;           // ESTIMATE, no source
        public const uint Credits = 6150;               // ESTIMATE, no source

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Supply Pass", 19284, Jacobs, Eiserloh, Level);
            mission.Reward(Experience, Credits, new uint[0]);

            mission.Objective(Deliver, 19448, 19449, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Lashers, 19452, 19453, 1, MissionObjectiveState.Incomplete, counterTextId: 19454);

            ConsumeMissionItemIntent Take(string when) =>
                new($"eiserloh-takes-the-package-{when}", MissionId, PackageKey, 1, MissionItemScope.AssignmentIssued);
            mission.Transition(Deliver, BeforeTransition, BeforeTransition);
            mission.Conversation(Deliver, Package, BeforeVariant, BeforeTransition);
            mission.Action(Deliver, 1, MissionActionKind.ConsumeMissionItem, itemIntent: Take("before"), transition: BeforeTransition);
            mission.Transition(Deliver, AfterTransition, AfterTransition);
            mission.Conversation(Deliver, Package, AfterVariant, AfterTransition);
            mission.Action(Deliver, 2, MissionActionKind.ConsumeMissionItem, itemIntent: Take("after"), transition: AfterTransition);
            mission.Indicator(Deliver, 1, B.EiserlohAt.X, B.EiserlohAt.Y, B.EiserlohAt.Z, NpcMarkerRadius);

            mission.Transition(Lashers);
            mission.Progress(Lashers, MissionProgressEventKind.CreatureKilled, Lasher, Kills, counter: 0);
            mission.Action(Lashers, 1, MissionActionKind.SetPlayerFlag, playerFlag: ClearedFlag, playerFlagValue: 1);
            mission.Action(Lashers, 2, MissionActionKind.GrantReward, reward: 1);
            var marker = 2U;
            foreach (var (_, at) in B.VashtarLasherPools)
                mission.Indicator(Lashers, marker++, at.X, at.Y, at.Z, PoolMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1883",
                "Native1 'Deliver the Supplies' 19448/19449, 2 'Eliminate Lashers' 19452/19453 counter19454, 3 'Tracker' " +
                "19455/19456; objectiveconversation 1883,1 pkg2350 variant1 19450, variant850 19451. Texts 19284-19288. Item " +
                "class28651 Vashtar Supply Package (template119008). Names 9197 Jacobs, 10313 Eiserloh.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "repository:mission-crossref.md",
                "Supply Pass: giver Captain Jacobs (Thunderhead Base), Field Sgt. Eiserloh in Vashtar Pass. No reward or count source.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadSupplyPassV1",
                "Level42 estimated; no prerequisite. The package at the accept; 2: 12 kills of the Vashtar Lasher 800015 in three " +
                "new pools in the pass, squad credit (NearbyParty 200 m), sets flag1883001; Eiserloh's variant 850 (flag set) or 1 " +
                "takes the package and completes 1. 3 'Tracker' left out. Markers Eiserloh r8, pools r20. Reward 90000XP, 6150 " +
                "credits estimated, no items.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The package; the squad credit of the Lashers; Eiserloh's two answers by the flag.</summary>
        public static MissionSceneDefinition Scene()
        {
            var cleared = new FlagRequirement(ClearedFlag, 1);
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Credit = new Dictionary<uint, MissionCreditPolicy> { [Lashers] = new(MissionCreditMode.NearbyParty, SquadRadius) },
                Items = new()
                {
                    new MissionItemBinding(PackageKey, PackageTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("jacobs-gives-the-package", MissionId, PackageKey, PackageTemplate, 1) },
                Dialogue = new List<MissionDialogueTopicDefinition>
                {
                    new(Deliver, Package, BeforeVariant, MissionDialogueKind.Completion, transitionId: BeforeTransition,
                        requirement: new NotRequirement(cleared)),
                    new(Deliver, Package, AfterVariant, MissionDialogueKind.Completion, transitionId: AfterTransition,
                        requirement: cleared)
                }
            };
            scene.Sequences[0] = new SceneSequenceDefinition
            {
                Character = { new SetCharacterFlagIntent("pass-not-yet-cleared", ClearedFlag, null) }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
