using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using B = ThunderheadBaseNpcsV1;
    using R = ThunderheadRimNpcsV1;

    /// <summary>
    /// Up and Atta 'em (native mission 1574), Ligo Thunderhead: Enforcer Bonree at the Larai camp sends the player with the musk
    /// of the glands (1573) to the big Atta he calls Tiamox, to see how close the player gets and whether Tiamox can be led round.
    ///
    /// Native: texts 14370-14374 (missionconversation): log "Enforcer Bonree at the Larai Outpost on Ligo Thunderhead wants you to
    /// see how close you can get to the Atta nicknamed "Tiamox" before leading him around the region.", offer "... You take smelly
    /// stuff to big atta and see if he becomes friendly yes? ... You find him north of Atta hive. If you carrying musk from these
    /// Atta glands maybe he think you other Atta no? ...", turn-in "You amaze me with your stories. Even with musk I can not believe
    /// you got so close to big Tiamox. ... Leading him around like baby lasher ...", reminder "You still got musk no? Go see what
    /// happens with big Tiamox."; objectives (missionobjective) 1 "Get Close to Tiamox" 14809/14810 ("Get as close as you can to the
    /// Atta nicknamed Tiamox while carrying the Atta Musk."), 2 "Lure Tiamox to Checkpoint 1" 14811/14812, 3 "Return to Enforcer
    /// Bonree" 14813/14814, 4 "Tracker" 14903/14904, 5-7 "Lure Tiamox to Checkpoint 2" .. "4" 14897/14898, 14899/14900,
    /// 14901/14902; no counters; no objective conversation. Item class 26490 "Atta Musk" (template 111218). Marker names 269
    /// "Tiamox", 270-273 "Checkpoint 1" .. "4" (missionobjectiveindicatorlanguage). Names 9784 Bonree, 9787 Tiamox.
    ///
    /// Sourced: TaRapedia Up and Atta 'em (0.5): giver and reward giver Enforcer Bonree (Larai Outpost); requires Atta Boy; follow-up
    /// Atta Standstill; 240,000 XP, 6,750 credits; one of a Vectronics Electric Pistol, a Phoenix Area Repair Tool, a Teleract
    /// Cryogenic Disperser, an Eclipse Electric Torqueshell Rifle; get close to Tiamox, lure him to checkpoints 1-4, return to
    /// Bonree; walkthrough: "approach Tiamox. This will complete the first objective. ... it's simple to lure Tiamox to the four
    /// checkpoints. Once you reach checkpoint four the mission will complete." Ellatha Tiamox: /loc -830, 110 (0.5).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 42 (D3); requires 1573. The musk at the accept (taken at an abandon and the turn-in).
    ///  - Tiamox: the player's own tame copy (ThunderheadRimNpcsV1.TameTiamox: friendly, nothing hurts him, the public Tiamox hidden
    ///    from the player while he lives, as Petrovich's Run), standing at TameAt from the accept, 49 m from the public pool (the
    ///    hidden public one still fights: every area and walk keeps 30 m off its place).
    ///  - 1: the player within GetCloseRadius of his place (AreaEntered; 16 m since the set 6 follow-up, row 20: ThunderheadSet6FollowUpV1); he follows the player from then on (FollowActorIntent, the
    ///    escorts' mechanic) and 2 opens. 2, 5, 6, 7: the player in each checkpoint's area in turn (the server's area entry is the
    ///    player's: Tiamox follows, the check does not look for him; deviation). 7 done: he stops and goes (the public Tiamox shows
    ///    again), 3 opens as a guide to Bonree (not required), and the reward is earned; the turn-in is at Bonree.
    ///  - 4 "Tracker" (no body text) left out (D5). The checkpoints are places on the open ground round him (no source gives them).
    ///  - Markers: 269 on him, 270-273 on the checkpoints, one on Bonree.
    ///  - The items: TaRapedia's four by kind, the lowest Uncommon template in the band of level 42 (client entityclass names):
    ///    Electric Pistol 14534 (40-44), Area Repair Tool 119334 (40-44), Ice Propellant Gun 12069 (42-46; the Virulent Disperser of
    ///    1571 is the Virulent propellant gun), Electric Torqueshell Rifle 49576 (38-42); one to choose.
    /// </summary>
    public static class ThunderheadUpAndAttaEmV1
    {
        public const uint MissionId = 1574;
        public const uint Level = 42;
        public const uint Bonree = B.Bonree;
        public const uint GetClose = 1, Checkpoint1 = 2, ReturnToBonree = 3, Checkpoint2 = 5, Checkpoint3 = 6, Checkpoint4 = 7;
        public const uint CloseArea = 1;
        public const uint Follows = 1, Home = 2;          // the scenarios (and scene sequences): he follows; he goes
        public const double GetCloseRadius = 6, CheckpointRadius = 10, TiamoxMarkerRadius = 10, NpcMarkerRadius = 8;

        public const uint MuskTemplate = 111218, MuskClass = 26490;        // MisThunderheadItemAttaMusk
        public const string MuskKey = "atta-musk";
        public const string TiamoxRole = "tame-tiamox";
        public const uint TiamoxMarker = 269;          // missionobjectiveindicatorlanguage "Tiamox"

        /// <summary>The checkpoints in turn: objective, area, client marker name, place.</summary>
        public static readonly (uint Objective, uint Area, uint MarkerName, ScenePosition At)[] Checkpoints =
        {
            (Checkpoint1, 2, 270, new(-760f, 377.94f, 80f)),
            (Checkpoint2, 3, 271, new(-720f, 377.79f, 80f)),
            (Checkpoint3, 4, 272, new(-740f, 369.4f, 20f)),
            (Checkpoint4, 5, 273, new(-765f, 369.6f, -48f))
        };

        public const uint Experience = 240000;
        public const uint Credits = 6750;
        public const uint ElectricPistol = 14534;       // Weapon_Avatar_Pistol_Electric_UNC_40_to_44
        public const uint AreaRepairTool = 119334;      // Tool_Avatar_Field_Repair_Area_UNC_40_to_44
        public const uint CryogenicDisperser = 12069;   // Weapon_Avatar_PropellantGun_Ice_UNC_42_to_46
        public const uint ElectricTorqueshell = 49576;  // Weapon_Avatar_Torqueshell_Rifle_Electric_UNC_38_to_42

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Up and Atta 'em", 14370, Bonree, Bonree, Level);
            mission.Reward(Experience, Credits, new[] { ElectricPistol, AreaRepairTool, CryogenicDisperser, ElectricTorqueshell });
            mission.Prerequisite(ThunderheadAttaBoyV1.MissionId);
            mission.Scenario(Follows, "Tiamox follows the musk", 0);
            mission.Scenario(Home, "Tiamox past checkpoint 4: he goes", 0);

            // Ordinal = the client's objective number less one (the set 4 follow-up).
            mission.Objective(GetClose, 14809, 14810, 0, MissionObjectiveState.Incomplete);
            mission.Objective(Checkpoint1, 14811, 14812, 1, MissionObjectiveState.Inactive);
            mission.Objective(ReturnToBonree, 14813, 14814, 2, MissionObjectiveState.Inactive, required: false);
            mission.Objective(Checkpoint2, 14897, 14898, 4, MissionObjectiveState.Inactive);
            mission.Objective(Checkpoint3, 14899, 14900, 5, MissionObjectiveState.Inactive);
            mission.Objective(Checkpoint4, 14901, 14902, 6, MissionObjectiveState.Inactive);

            var tame = R.TameAt;
            mission.Area(CloseArea, ThunderheadMissionDataV1.MapContextId, tame.X, tame.Y, tame.Z, GetCloseRadius);
            mission.Transition(GetClose);
            mission.EnterArea(GetClose, CloseArea);
            Open(mission, GetClose, 1, Checkpoint1);
            mission.Action(GetClose, 3, MissionActionKind.StartScenario, scenario: Follows);
            mission.NamedIndicator(GetClose, TiamoxMarker, tame.X, tame.Y, tame.Z, TiamoxMarkerRadius);

            for (var index = 0; index < Checkpoints.Length; index++)
            {
                var (objective, area, marker, at) = Checkpoints[index];
                mission.Area(area, ThunderheadMissionDataV1.MapContextId, at.X, at.Y, at.Z, CheckpointRadius);
                mission.Transition(objective);
                mission.EnterArea(objective, area);
                if (index + 1 < Checkpoints.Length)
                    Open(mission, objective, 1, Checkpoints[index + 1].Objective);
                else
                {
                    Open(mission, objective, 1, ReturnToBonree);
                    mission.Action(objective, 3, MissionActionKind.StartScenario, scenario: Home);
                    mission.Action(objective, 4, MissionActionKind.GrantReward, reward: 1);
                }
                mission.NamedIndicator(objective, marker, at.X, at.Y, at.Z, CheckpointRadius);
            }
            mission.Indicator(ReturnToBonree, 1, B.BonreeAt.X, B.BonreeAt.Y, B.BonreeAt.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1574",
                "Native1 'Get Close to Tiamox' 14809/14810, 2 'Lure Tiamox to Checkpoint 1' 14811/14812, 3 'Return to Enforcer " +
                "Bonree' 14813/14814, 4 'Tracker' 14903/14904, 5-7 Checkpoint 2-4 14897-14902, no counters; no " +
                "objectiveconversation. Texts 14370-14374. Item class26490 Atta Musk (template111218). Indicator names 269 " +
                "Tiamox, 270-273 Checkpoint 1-4. Names 9784 Bonree, 9787 Tiamox.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Up_and_Atta_%27em",
                "Giver/reward giver Enforcer Bonree (Larai Outpost); requires Atta Boy; 240000XP, 6750 credits; a Vectronics " +
                "Electric Pistol, a Phoenix Area Repair Tool, a Teleract Cryogenic Disperser, an Eclipse Electric Torqueshell " +
                "Rifle. Approach Tiamox (1), lure him to the four checkpoints, the mission completes at checkpoint 4. Ellatha: " +
                "Tiamox /loc -830, 110.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadUpAndAttaEmV1",
                "Level42 estimated; requires 1573. The musk at the accept. The player's own tame Tiamox 800029 (friendly, " +
                "invulnerable, the public 520064 hidden while he lives) at (-797, 74); 1 within 6 m, then he follows; the " +
                "checkpoints 2, 5, 6, 7 are the player's area entries in turn (r10); 7 done: he goes, 3 a guide to Bonree. " +
                "4 Tracker left out. Markers 269, 270-273, Bonree. Items 14534, 119334, 12069, 49576, one to choose.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The musk; the tame Tiamox standing from the accept, following from 1, gone after 7.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                MapContextId = ThunderheadMissionDataV1.MapContextId,
                Items = new()
                {
                    new MissionItemBinding(MuskKey, MuskTemplate, MissionItemScope.AssignmentIssued, 1,
                        MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove, MissionItemCleanupDisposition.Remove)
                },
                AcceptanceItems = new() { new IssueMissionItemIntent("bonree-gives-the-musk", MissionId, MuskKey, MuskTemplate, 1) }
            };
            scene.Actors[TiamoxRole] = new SceneActorDefinition(TiamoxRole, SceneActorKind.Creature, R.TameTiamox, R.TameAt,
                GameplayPolicy: new ActorGameplayPolicy { Invulnerable = true }, OwnerOnly: true,
                ReplacesPublicSpawnId: R.Tiamox, ReplaceWhilePresent: true);
            scene.Sequences[0] = new SceneSequenceDefinition { World = { new EnsureActorIntent("tiamox-stands", TiamoxRole) } };
            scene.Sequences[Follows] = new SceneSequenceDefinition { World = { new FollowActorIntent("tiamox-follows", TiamoxRole, 0, Enabled: true) } };
            scene.Sequences[Home] = new SceneSequenceDefinition
            {
                World =
                {
                    new FollowActorIntent("tiamox-stops", TiamoxRole, 0, Enabled: false),
                    new RemoveActorIntent("tiamox-goes", TiamoxRole)
                }
            };
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);

        /// <summary>The objective's action <paramref name="action"/> reveals and opens <paramref name="next"/>.</summary>
        private static void Open(ThunderheadMissionDataV1 mission, uint objective, uint action, uint next)
        {
            mission.Action(objective, action, MissionActionKind.RevealObjective, targetObjective: next);
            mission.Action(objective, action + 1, MissionActionKind.ActivateObjective, targetObjective: next, state: MissionObjectiveState.Incomplete);
        }
    }
}
