using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using B = ThunderheadBaseNpcsV1;

    /// <summary>
    /// Atta Boy (native mission 1573), Ligo Thunderhead: Enforcer Bonree at the Larai camp wants to trick the Atta into being
    /// friendly; first he needs their male glands.
    ///
    /// Native: texts 14365-14369 (missionconversation): log "Enforcer Bonree from Larai Outpost wants you to collect the male
    /// glands from the Atta in Thunderhead.", offer "I don't understand the Atta at all. ... First we need male gland of Atta.
    /// You get for me yes? ...", turn-in "I was wodering what smell was when you come back. These specimens are very fine. ...",
    /// 14369; objective (missionobjective) 1 "Collect Male Atta Glands" 14645/14646 ("Colelct the Male Atta Glands from any
    /// hostile Atta throughout Ligo Thunderhead."), no counter; no objective conversation. Item class 26488 "Male Atta Gland"
    /// (template 111217, stack 20). Name 9784 Bonree.
    ///
    /// Sourced: TaRapedia Atta Boy (0.5): giver and reward giver Enforcer Bonree (Larai Outpost); collect 15 glands; 120,000 XP,
    /// 6,750 credits; one of a Mechanized vest (V04), Motor Assist legs (V06), Hazmat legs (V01), Reflective legs (V01).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); no prerequisite. Bonree is the World DB's (510042, on the Larai deck, no package: the mission goes by
    ///    his id); the deck is reached by lift 576 (D22).
    ///  - 1: 15 glands, a mission drop (75 %, as Ashen's Neurotoxins) of the World DB's Thunderhead Atta Soldier 531098 and
    ///    Atta Harvester 531099 while 1 is open; held, they complete 1; Bonree takes the 15 at the turn-in. The World DB has one
    ///    Atta pool on the map (531693, far north-west, past the lava pocket of to-fix row 11): three new pools on the rise
    ///    south-east of the Larai tower's foot, off every walk and far from the lava.
    ///  - Markers: each pool (r20).
    ///  - The items: TaRapedia's names read as kind, slot and version, the lowest template of that version in the band of level
    ///    42 (client entityclass names): Mech V04 Vest 34503 (40-44, Uncommon), Motor Assist V06 Legs 30628 (38-42, Uncommon),
    ///    Hazmat V01 Legs 12932 (39-43, Common: the version has only Common), Reflective V01 Legs 13433 (39-43, Common); one to
    ///    choose.
    /// </summary>
    public static class ThunderheadAttaBoyV1
    {
        public const uint MissionId = 1573;
        public const uint Level = 42;
        public const uint Bonree = B.Bonree;
        public const uint Collect = 1;
        public const uint Glands = 15;
        public const int Chance = 75;
        public const uint GlandTemplate = 111217, GlandClass = 26488;       // MisThunderheadItemMaleAttaGland
        public const string GlandKey = "male-atta-gland";
        public const double PoolMarkerRadius = 20;

        public const uint Experience = 120000;
        public const uint Credits = 6750;
        public const uint MechVest = 34503;             // Armor_T3_Mech_V04_UNC_Vest_40_to_44
        public const uint MotorAssistLegs = 30628;      // Armor_T1_MotorAssist_V06_UNC_Legs_38_to_42
        public const uint HazmatLegs = 12932;           // Armor_T2_Hazmat_V01_CMN_Legs_39_to_43
        public const uint ReflectiveLegs = 13433;       // Armor_T2_Reflective_V01_CMN_Legs_39_to_43

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Atta Boy", 14365, Bonree, Bonree, Level);
            mission.Reward(Experience, Credits, new[] { MechVest, MotorAssistLegs, HazmatLegs, ReflectiveLegs });

            mission.Objective(Collect, 14645, 14646, 0, MissionObjectiveState.Incomplete);
            mission.Transition(Collect);
            mission.Progress(Collect, MissionProgressEventKind.ItemAcquired, GlandClass, Glands);
            mission.Action(Collect, 1, MissionActionKind.GrantReward, reward: 1);
            var marker = 1U;
            foreach (var (_, _, at) in B.AttaPools)
                mission.Indicator(Collect, marker++, at.X, at.Y, at.Z, PoolMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1573",
                "Native1 'Collect Male Atta Glands' 14645/14646, no counter; no objectiveconversation. Texts 14365-14369. Item " +
                "class26488 Male Atta Gland (template111217, stack20). Name 9784 Bonree.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Atta_Boy",
                "Giver/reward giver Enforcer Bonree (Larai Outpost); collect 15; 120000XP, 6750 credits; a Mechanized vest, Motor " +
                "Assist legs, Hazmat legs, Reflective legs.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadAttaBoyV1",
                "Level42 estimated; no prerequisite. 15 glands, a 75% drop of 531098 and 531099 while 1 is open (held complete " +
                "1, Bonree takes them); three new Atta pools south-east of the Larai tower's foot, not upstream's 531693 past the lava pocket (row 11). Markers pools " +
                "r20. Items 34503, 30628, 12932, 13433 (lowest of the version, band 42), one to choose.", 0.3);

            mission.Enable(new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { Collect },
                Items = new()
                {
                    new MissionItemBinding(GlandKey, GlandTemplate, MissionItemScope.CharacterOwned, Glands,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: Glands,
                        Drop: new MissionItemDropDefinition(B.AttaPools.Select(pool => pool.Creature).Distinct().ToArray(), Collect,
                            ThunderheadMissionDataV1.MapContextId, Chance, 1))
                }
            });
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
