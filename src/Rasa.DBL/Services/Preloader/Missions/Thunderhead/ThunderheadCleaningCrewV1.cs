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

    /// <summary>
    /// Cleaning Crew (native mission 1570), Ligo Thunderhead: Junior Officer Tonnes at the mouth of Brimstone Cavern wants the
    /// way to the water treatment facility cleared of Flaregashers and Lashers; Handyman Hank at the facility takes the report.
    ///
    /// Native: texts 14350-14354 (missionconversation): log "Junior Officer Tonnnes wants you to clear a path to the Water
    /// Treatment Facility by killing Lashers and Flaregashers. Check in with "Hank".", offer "Boy I'm glad to see you! Next to
    /// me is the entrance to the Brimstone Cavern where we get all of our fresh water. We've got a little water treatment
    /// facility there set up with a Waypoint ...", turn-in "Are you here to fix the Waypoint? ... Nice job clearing a path out
    /// of here by the way...", 14354; objectives (missionobjective) 1 "Elminate Flaregashers" 14485/14486 counter 14487
    /// "Flaregashers Killed", 2 "Tracker" 14488/14489 (no body text) counter 14490 "Objectives Done", 3 "Report to Hank"
    /// 14491/14492 ("Report to Handyman Hank at the Brimstone Water Treatment Facility on Ligo Thunderhead"), 4 "Eliminate
    /// Lashers" 14493/14494 counter 14495 "Lashers Killed"; no objective conversation. Marker name 268 "Brimstone Water
    /// Treatment Facility". Names 9757 Tonnes, 9780 Hank, 9372 Flaregasher.
    ///
    /// Sourced: TaRapedia Cleaning Crew (0.5): giver Junior Officer Tonnes, reward giver Handyman Hank; "Flaregashers killed
    /// x/8", "Lashers killed x/12"; 90,000 XP, 6,150 credits; one of a Bio-Engineered vest (V04), Mechanized legs (V04), a
    /// Graviton vest (V02), a Stealth vest (V02). PlanetTR / PlayTR EU patch notes of 13 November 2007: group members get the
    /// kill credit for "Cleaning Crew" (0.5).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); no prerequisite. Tonnes and Hank new (ThunderheadBaseNpcsV1).
    ///  - 1: 8 kills of the World DB's Thunderhead Flaregasher 540029 (upstream's pool 540126 in the cavern counts too) in two new
    ///    pools on the cavern's floor; 4: 12 kills of the new Brimstone Lasher in three new pools; both with the squad's credit
    ///    (NearbyParty 200 m, the patch note; as fix A).
    ///  - 2, the client's tracker (hidden): an objective aggregation of 1 and 4; a hidden 5 (server only, 2's texts) opens 3 when
    ///    2 is done (as 1233's 6 and 7, ThunderheadSet3FollowUpV1).
    ///  - 3: a guide to Hank (not required: the turn-in at Hank ends the mission, as 1228's 4), under the client's 268.
    ///  - Markers: each pool (r20), Hank (268, r8).
    ///  - The items: TaRapedia's names read as kind, slot and version, the lowest template of that version in the band of level
    ///    42 (client entityclass names): Bio V04 Vest 46037 (40-44), Mech V04 Legs 34374 (40-44), Graviton V02 Vest 24086
    ///    (40-44), Stealth V02 Vest 39340 (40-44), all Uncommon; one to choose.
    /// </summary>
    public static class ThunderheadCleaningCrewV1
    {
        public const uint MissionId = 1570;
        public const uint Level = 42;
        public const uint Tonnes = B.Tonnes, Hank = B.Hank;
        public const uint Flaregashers = 1, Tracker = 2, ReportToHank = 3, Lashers = 4, Opens = 5;
        public const uint FlaregasherKills = 8, LasherKills = 12;
        public const uint Flaregasher = B.Flaregasher, Lasher = B.BrimstoneLasher;
        public const uint FacilityMarker = 268;         // missionobjectiveindicatorlanguage "Brimstone Water Treatment Facility"
        public const double PoolMarkerRadius = 20, NpcMarkerRadius = 8;
        public const float SquadRadius = ThunderheadFixAV1.SquadRadius;

        public const uint Experience = 90000;
        public const uint Credits = 6150;
        public const uint BioVest = 46037;              // Armor_T3_Bio_V04_UNC_Vest_40_to_44
        public const uint MechLegs = 34374;             // Armor_T3_Mech_V04_UNC_Legs_40_to_44
        public const uint GravitonVest = 24086;         // Armor_T3_Graviton_V02_UNC_Vest_40_to_44
        public const uint StealthVest = 39340;          // Armor_T3_Stealth_V02_UNC_Vest_40_to_44

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Cleaning Crew", 14350, Tonnes, Hank, Level);
            mission.Reward(Experience, Credits, new[] { BioVest, MechLegs, GravitonVest, StealthVest });

            mission.Objective(Flaregashers, 14485, 14486, 0, MissionObjectiveState.Incomplete, counterTextId: 14487);
            mission.Objective(Lashers, 14493, 14494, 1, MissionObjectiveState.Incomplete, counterTextId: 14495);
            mission.Objective(Tracker, 14488, 14489, 2, MissionObjectiveState.Incomplete, counterTextId: 14490, required: false);   // hidden
            mission.Objective(ReportToHank, 14491, 14492, 3, MissionObjectiveState.Inactive, required: false);
            mission.Objective(Opens, 14488, 14489, 4, MissionObjectiveState.Incomplete, required: false);                          // hidden, server only

            mission.Transition(Flaregashers);
            mission.Progress(Flaregashers, MissionProgressEventKind.CreatureKilled, Flaregasher, FlaregasherKills, counter: 0);
            mission.Action(Flaregashers, 1, MissionActionKind.GrantReward, reward: 1);
            var marker = 1U;
            foreach (var (_, at) in B.FlaregasherPools)
                mission.Indicator(Flaregashers, marker++, at.X, at.Y, at.Z, PoolMarkerRadius);

            mission.Transition(Lashers);
            mission.Progress(Lashers, MissionProgressEventKind.CreatureKilled, Lasher, LasherKills, counter: 0);
            foreach (var (_, at) in B.BrimstoneLasherPools)
                mission.Indicator(Lashers, marker++, at.X, at.Y, at.Z, PoolMarkerRadius);

            mission.Transition(Opens);
            mission.ObjectiveState(Opens, Tracker, MissionObjectiveState.Completed);
            mission.Action(Opens, 1, MissionActionKind.RevealObjective, targetObjective: ReportToHank);
            mission.Action(Opens, 2, MissionActionKind.ActivateObjective, targetObjective: ReportToHank, state: MissionObjectiveState.Incomplete);
            mission.NamedIndicator(ReportToHank, FacilityMarker, B.HankAt.X, B.HankAt.Y, B.HankAt.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1570",
                "Native1 'Elminate Flaregashers' 14485/14486 counter14487, 2 'Tracker' 14488/14489 counter14490, 3 'Report to " +
                "Hank' 14491/14492, 4 'Eliminate Lashers' 14493/14494 counter14495; no objectiveconversation. Texts 14350-14354. " +
                "Indicator name 268 'Brimstone Water Treatment Facility'. Names 9757 Tonnes, 9780 Hank, 9372 Flaregasher.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Cleaning_Crew",
                "Giver Junior Officer Tonnes, reward giver Handyman Hank; Flaregashers killed x/8, Lashers killed x/12; 90000XP, " +
                "6150 credits; a Bio-Engineered vest, Mechanized legs, a Graviton vest, a Stealth vest. Patch notes 13 Nov 2007: " +
                "group members get the kill credit.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadCleaningCrewV1",
                "Level42 estimated; no prerequisite. 1: 8 kills of 540029 (two new pools; upstream 540126 counts); 4: 12 kills of " +
                "the Brimstone Lasher 800014 (three new pools); squad credit (NearbyParty 200 m). Hidden 2 the aggregation of 1 " +
                "and 4; hidden 5 (server only) opens 3, a guide to Hank (not required). Markers pools r20, Hank 268 r8. Items " +
                "46037, 34374, 24086, 39340 (lowest Uncommon of the version, band 42), one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The squad credit of both kill counts; the tracker as the aggregation of the two; 2 and 5 hidden.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                HiddenObjectiveIds = new() { Tracker, Opens },
                ObjectiveAggregations = new Dictionary<uint, MissionObjectiveAggregation>
                {
                    [Tracker] = new MissionObjectiveAggregation(new[] { Flaregashers, Lashers }, 2)
                },
                Credit = new Dictionary<uint, MissionCreditPolicy>
                {
                    [Flaregashers] = new(MissionCreditMode.NearbyParty, SquadRadius),
                    [Lashers] = new(MissionCreditMode.NearbyParty, SquadRadius)
                }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
