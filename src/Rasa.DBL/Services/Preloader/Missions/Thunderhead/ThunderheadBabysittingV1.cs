using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using N = ThunderheadSubstationNpcsV1;

    /// <summary>
    /// Babysitting (native mission 1560), Ligo Thunderhead: Captain Jacobs at Thunderhead Base sends the new receptive with a
    /// crate of supplies to AFS Substation E-104: Captain Howry sends him on to Sergeant Dempster, Dempster to Corporal
    /// MacGruber, who takes the crate.
    ///
    /// Native: texts 14176-14179, 14180 (missionconversation; 14180 is "none"): log "Deliver supplies and report to E104 in Ligo
    /// Thunderhead.", offer "What am I going to do with you? ... Take this crate of supplies up to E104 and report in to Captain
    /// Howry.", turn-in "Well welcome to Macgruber's Mansion! Er... I mean E104."; objectives (missionobjective) 1 "Delivery to
    /// Captain Howry" 14194/14195, 2 "Delivery to Corporal Macgruber" 14200/14201, 3 "Item Tracker" 14202/14203 (14203 empty), 4
    /// "Delivery to Sergeant Dempster" 14197/14198, no counters; objective conversations (variant 1) (1560,1) package 1395
    /// (Howry) 14196 "... Ask Sergeant Dempster.", (1560,4) 1396 (Dempster) 14199 "... just bring those supplies over to
    /// Macgruber over there.", (1560,2) 1393 (MacGruber) 14211. Item class 26469 "E104 Supplies" (template 111206). Names 9197
    /// Jacobs, 9198 Howry, 9199 Dempster, 9196 MacGruber.
    ///
    /// Sourced: TaRapedia Babysitting: giver Captain Jacobs (Thunderhead Base), reward giver Corporal MacGruber (E-104); no
    /// requirement; 42,500 XP, 4,000 credits; Class VIII Res Trauma Kit, Concussion Grenade x3, Basic Med Pack x6, Fragmentation
    /// Grenade x3. The items by their client names (physicalentityclassnamelanguage): 23924 Class VIII Res Trauma Kit (template
    /// 47600), 26269 Class VIII Concussion Grenade (111019), 22546 Class VIII Basic Med Pack (45063), 22964 Class VIII
    /// Fragmentation Grenade (45447), as Ashen's.
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (the zone's band 42-44, Ellatha; the client's gamecontext 42-45): decision D3.
    ///  - The order of the talks: Howry, Dempster, MacGruber, each opened by the one before (the client's texts send the player
    ///    from one to the next; ordinals 0-2). The crate a mission item given at the accept and taken by MacGruber at his talk;
    ///    gone at an abandon. "Item Tracker" (no body text, no source of a use) is left out, as Pools' Cult Divided (decision
    ///    D5).
    ///  - A marker at each of the three.
    ///  - The four stacks, one to choose.
    /// </summary>
    public static class ThunderheadBabysittingV1
    {
        public const uint MissionId = 1560;
        public const uint Level = 42;
        public const uint Jacobs = N.Jacobs, MacGruber = N.MacGruber;
        public const uint ToHowry = 1, ToMacGruber = 2, ToDempster = 4;
        public const uint Variant = 1;
        public const double MarkerRadius = 8;

        public const uint SuppliesTemplate = 111206, SuppliesClass = 26469;
        public const string SuppliesKey = "e104-supplies";

        public const uint Experience = 42500;
        public const uint Credits = 4000;
        public const uint ResTraumaKit = 47600, ResTraumaKits = 1;              // Class VIII Res Trauma Kit (class 23924)
        public const uint ConcussionGrenade = 111019, ConcussionGrenades = 3;   // Class VIII Concussion Grenade (class 26269)
        public const uint BasicMedPack = 45063, BasicMedPacks = 6;              // Class VIII Basic Med Pack (class 22546)
        public const uint FragGrenade = 45447, FragGrenades = 3;                // Class VIII Fragmentation Grenade (class 22964)

        /// <summary>The talks in order: objective, texts, ordinal, NPC (pool), package.</summary>
        public static readonly (uint Objective, uint Name, uint Body, uint Ordinal, uint Npc, uint Package)[] Talks =
        {
            (ToHowry, 14194, 14195, 0, N.Howry, N.HowryPackage),
            (ToDempster, 14197, 14198, 1, N.Dempster, N.DempsterPackage),
            (ToMacGruber, 14200, 14201, 2, N.MacGruber, N.MacGruberPackage)
        };

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Babysitting", 14176, Jacobs, MacGruber, Level);
            mission.Reward(Experience, Credits,
                new[] { (ResTraumaKit, ResTraumaKits), (ConcussionGrenade, ConcussionGrenades), (BasicMedPack, BasicMedPacks), (FragGrenade, FragGrenades) },
                new (uint, uint)[0]);

            // All three objectives first: a talk's actions name the next talk's objective (mission_action's foreign key).
            for (var k = 0; k < Talks.Length; k++)
                mission.Objective(Talks[k].Objective, Talks[k].Name, Talks[k].Body, Talks[k].Ordinal,
                    k == 0 ? MissionObjectiveState.Incomplete : MissionObjectiveState.Inactive);
            for (var k = 0; k < Talks.Length; k++)
            {
                var (objective, _, _, _, npc, package) = Talks[k];
                mission.Transition(objective);
                mission.Conversation(objective, package, Variant);
                if (k + 1 < Talks.Length)
                {
                    mission.Action(objective, 1, MissionActionKind.RevealObjective, targetObjective: Talks[k + 1].Objective);
                    mission.Action(objective, 2, MissionActionKind.ActivateObjective, targetObjective: Talks[k + 1].Objective,
                        state: MissionObjectiveState.Incomplete);
                }
                else
                {
                    mission.Action(objective, 1, MissionActionKind.ConsumeMissionItem,
                        itemIntent: new ConsumeMissionItemIntent("macgruber-takes-the-supplies", MissionId, SuppliesKey, 1, MissionItemScope.AssignmentIssued));
                    mission.Action(objective, 2, MissionActionKind.GrantReward, reward: 1);
                }
                var at = N.At(npc);
                mission.Indicator(objective, objective, at.X, at.Y, at.Z, MarkerRadius);
            }

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1560",
                "Native1 'Delivery to Captain Howry' 14194/14195, 2 'Delivery to Corporal Macgruber' 14200/14201, 3 'Item Tracker' " +
                "14202/14203, 4 'Delivery to Sergeant Dempster' 14197/14198, no counters; objectiveconversation 1560,1 pkg1395 14196, " +
                "1560,4 pkg1396 14199, 1560,2 pkg1393 14211. Texts 14176-14179, 14180 'none'. Item class26469 E104 Supplies " +
                "(template111206). Names 9197 Jacobs, 9198 Howry, 9199 Dempster, 9196 MacGruber.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Babysitting",
                "Giver Captain Jacobs (Thunderhead Base), reward giver Corporal MacGruber (E-104); no requirement; 42500XP, 4000 " +
                "credits; Class VIII Res Trauma Kit, Concussion Grenade x3, Basic Med Pack x6, Fragmentation Grenade x3.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadBabysittingV1",
                "Level42 estimated. Jacobs 800000 new on the base's ground floor. Talks Howry, Dempster, MacGruber in turn; the " +
                "crate 111206 at the accept, MacGruber takes it; 'Item Tracker' left out. Markers at the three. Stacks 47600x1, " +
                "111019x3, 45063x6, 45447x3, one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The crate of supplies at the accept.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Items = new()
                {
                    new MissionItemBinding(SuppliesKey, SuppliesTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("jacobs-gives-the-supplies", MissionId, SuppliesKey, SuppliesTemplate, 1) }
            };
            scene.Sequences[0] = new SceneSequenceDefinition();
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
