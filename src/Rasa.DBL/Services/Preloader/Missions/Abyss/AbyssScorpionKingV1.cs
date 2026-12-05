using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using N = AbyssIcarusNpcsV1;

    /// <summary>
    /// The Scorpion King (native mission 1439), Abyss: Xenobiologist Stanzler wants the egg sac of the Granitour Colony King.
    ///
    /// Native: texts 12574-12578 (missionconversation): title "The Scorpion King", log "Locate the lair of the Granitour Colony
    /// King, kill him and bring his Egg Sac back to Xenobiologist Stanzler at Icarus Outpost.", offer "You've done very well, but
    /// there is something else I need. ... The King's lair is always in a secluded area, close to a geothermal heat source.
    /// Thermal satellite scans of the area have located such a location in the tunnels, north of Devil's Cauldron. I'll mark the
    /// location on your map. ...", turn-in "Outstanding! Chambers is going to be thrilled. ...", reminder "I need that Granitour
    /// Egg Sac! ..."; objectives (missionobjective) 1 "Acquire an Egg Sac." 12579/12580, 2 "Return to Stanzler." 12611/12612, no
    /// counters; objectiveconversation (1439,2) package 1706 text 12613 "Did you get the egg sac?", variant 1. Item class 25913
    /// MisAbyssItemGranitourEggSac (World DB template 110891). Names 9623 Xenobiologist Stanzler, 9850 Granitour Colony King.
    ///
    /// Sourced: TaRapedia has no page (research group 1). The Abyss Targets of Opportunity list (old TaRapedia, Ellatha boss
    /// page) places the Colony King in the Devil's Cauldron south of the Tampeii waypoint; Ellatha forum (215, -438) in
    /// Ellatha's form (research groups 2, 3).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45 (triage D7); after Stingers (the offer's "You've done very well, but there is something else").
    ///  - The Colony King new (AbyssIcarusNpcsV1) in the tunnel east of the Cauldron; the egg sac his 100% drop while 1 is open,
    ///    the player's own, kept at an abandon, taken at the turn-in; 2 opens when it is held.
    ///  - 110,000 XP, 6,600 credits (Stingers' credits, the band's XP); four boots of the band of level 45, the lowest template
    ///    (client entityclass names): Bio V03 19435, Mech V03 33362, Graviton V03 24235, Stealth V03 39489; one to choose.
    ///  - Markers r15 on the Colony King, r8 at Stanzler.
    /// </summary>
    public static class AbyssScorpionKingV1
    {
        public const uint MissionId = 1439;
        public const uint Level = 45;
        public const uint Acquire = 1, Return = 2;
        public const uint Variant = 1;
        public const int EggSacChance = 100;
        public const uint EggSacTemplate = 110891, EggSacClass = 25913;     // MisAbyssItemGranitourEggSac
        public const string EggSacKey = "granitour-egg-sac";
        public const double BossMarkerRadius = 15, NpcMarkerRadius = 8;

        public const uint Experience = 110000;
        public const uint Credits = 6600;
        public const uint BioBoots = 19435;             // Armor_T3_Bio_V03_UNC_Boots_45_to_49
        public const uint MechBoots = 33362;            // Armor_T3_Mech_V03_UNC_Boots_45_to_49
        public const uint GravitonBoots = 24235;        // Armor_T3_Graviton_V03_UNC_Boots_45_to_49
        public const uint StealthBoots = 39489;         // Armor_T3_Stealth_V03_UNC_Boots_45_to_49

        public static void Up(MigrationBuilder migration)
        {
            var mission = new AbyssMissionDataV1(migration, MissionId, "The Scorpion King", 12574, N.Stanzler, N.Stanzler, Level);
            mission.Reward(Experience, Credits, new[] { BioBoots, MechBoots, GravitonBoots, StealthBoots });
            mission.Prerequisite(AbyssStingersV1.MissionId);

            mission.Objective(Acquire, 12579, 12580, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Return, 12611, 12612, 1, MissionObjectiveState.Inactive);

            mission.Transition(Acquire);
            mission.Progress(Acquire, MissionProgressEventKind.ItemAcquired, EggSacClass, 1);
            mission.Action(Acquire, 1, MissionActionKind.RevealObjective, targetObjective: Return);
            mission.Action(Acquire, 2, MissionActionKind.ActivateObjective, targetObjective: Return, state: MissionObjectiveState.Incomplete);

            mission.Transition(Return);
            mission.Conversation(Return, N.StanzlerPackage, Variant);
            mission.Action(Return, 1, MissionActionKind.GrantReward, reward: 1);

            var king = N.ColonyKingAt;
            var stanzler = N.StanzlerAt;
            mission.Indicator(Acquire, 1, king.X, king.Y, king.Z, BossMarkerRadius);
            mission.Indicator(Return, 1, stanzler.X, stanzler.Y, stanzler.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1439",
                "Native1 'Acquire an Egg Sac.' 12579/12580, 2 'Return to Stanzler.' 12611/12612, no counters; objectiveconversation " +
                "1439,2 pkg1706 12613. Texts 12574-12578. Item class25913 Granitour Egg Sac (110891). Names 9623, 9850.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "http://www.ellatha.com/tr/bossnpcview.asp",
                "No TaRapedia page. Abyss ToO list and Ellatha boss page: the Granitour Colony King in the Devil's Cauldron S of " +
                "the Tampeii waypoint; Ellatha forum (215, -438) in Ellatha's form (z 79 off the World DB's).");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:AbyssScorpionKingV1",
                "Level45, 110000XP, 6600 credits estimated; after 1436. Colony King 810002 (class 25620, pool 810003) in the " +
                "tunnel E of the Cauldron (183.4, 549.51, -348.1); the egg sac his 100% drop while 1 is open, own, kept at an abandon, " +
                "taken at the turn-in. Boots 19435, 33362, 24235, 39489, one to choose.", 0.3);

            var scene = new MissionSceneDefinition
            {
                ExistingFactObjectiveIds = new() { Acquire },
                Items = new()
                {
                    new MissionItemBinding(EggSacKey, EggSacTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: 1,
                        Drop: new MissionItemDropDefinition(new[] { N.ColonyKing }, Acquire, AbyssMissionDataV1.MapContextId, EggSacChance, 1))
                }
            };
            mission.Enable(scene);
        }

        public static void Down(MigrationBuilder migration) => AbyssMissionDataV1.Remove(migration, MissionId);
    }
}
