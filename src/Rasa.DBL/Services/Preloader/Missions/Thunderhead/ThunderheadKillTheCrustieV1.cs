using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Q = ThunderheadQuassoNpcsV1;

    /// <summary>
    /// Kill the Crustie (native mission 1415), Quasso Station (squad instance 2105) to Ligo Thunderhead: the Thrax Lieutenant who
    /// plans the attacks on Thunderhead is in the station; kill him and take his battle plans to Commander Jawan.
    ///
    /// Native: texts 12224-12228 (missionconversation; 12228 "none"): title "Kill the Crustie", log 12225 "Kill the Thrax Lieutenant
    /// in Quasso Station.", offer 12226 ("Communications Officer Andrews contacted me on the radio. He says there is an important
    /// Thrax Lieutenant here that is the one who has been planning the most recent attacks in Thunderhead. ..."), turn-in 12227
    /// ("Good job on the kill. The battle plans you found on the Thrax Lieutenant should prove useful."). Objectives
    /// (missionobjective) 1 "Kill the Thrax Lieutenant" 12591/12592 ("... take the battle plans from him."), 2 "Return the Battle
    /// Plans" 12593/12594 ("Take the Battle Plans to Commander Jawan."); objective conversation (1415,2) package 1648 (Jawan)
    /// variant 1, 12595. Item class 25915 "Bane Battle Plans" (template 110892). Indicator name 208 "Thrax Lieutenant". Name 9555
    /// Jrigarax.
    ///
    /// Sourced: TaRapedia Kill the Crustie (0.5): giver Field Medic Lacey; requires Bug Em; 220,000 XP, 11,750 credits; "several
    /// waves of assorted Bane before Jrigarax appears".
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Level 45 (Jrigarax's); requires 1391; giver Lacey (ThunderheadQuassoNpcsV1 800032), receiver Jawan (790671, the
    ///    objective conversation's package). Bound to the squad's copy.
    ///  - 1: Jrigarax (800036, alone in pool 800037 in the deep control room, ArchBaneIndustrialRoomControl24mV08) drops the
    ///    plans (100 %, while 1 is open; each squad member with the mission his own, CharacterOwned, kept at an abandon: held, they
    ///    complete 1 at a retake). The waves before him are not built: he stands in his room from the start (deviation).
    ///  - 2: Jawan's talk takes the plans; the reward; the turn-in at Jawan.
    ///  - Markers: 1 208 on Jrigarax; 2 Jawan (Thunderhead).
    ///  - No items (TaRapedia names none).
    /// </summary>
    public static class ThunderheadKillTheCrustieV1
    {
        public const uint MissionId = 1415;
        public const uint Level = 45;
        public const uint Quasso = Q.Quasso;
        public const uint Variant = 1;
        public const uint KillTheLieutenant = 1, ReturnThePlans = 2;

        public const uint PlansTemplate = 110892, PlansClass = 25915;  // MisThunderheadItemBaneBattlePlans
        public const string PlansKey = "bane-battle-plans";
        public const int PlansChance = 100;
        public const uint LieutenantMarker = 208;       // missionobjectiveindicatorlanguage "Thrax Lieutenant"
        public const string JrigaraxPoolRole = "quasso-jrigarax-pool";
        public const double BossMarkerRadius = 15, NpcMarkerRadius = 8;

        public const uint Experience = 220000;
        public const uint Credits = 11750;

        public static void Up(MigrationBuilder migration)
        {
            var mission = new ThunderheadMissionDataV1(migration, MissionId, "Kill the Crustie", 12224, Q.Lacey, Q.Jawan, Level);
            mission.Reward(Experience, Credits, new uint[0]);
            mission.Prerequisite(ThunderheadBugEmV1.MissionId);

            mission.Objective(KillTheLieutenant, 12591, 12592, 0, MissionObjectiveState.Incomplete);
            mission.Objective(ReturnThePlans, 12593, 12594, 1, MissionObjectiveState.Inactive);

            mission.Transition(KillTheLieutenant);
            mission.Progress(KillTheLieutenant, MissionProgressEventKind.ItemAcquired, PlansClass, 1);
            ThunderheadBugEmV1.Open(mission, KillTheLieutenant, 1, ReturnThePlans);

            mission.Transition(ReturnThePlans);
            mission.Conversation(ReturnThePlans, Q.JawanPackage, Variant);
            mission.Action(ReturnThePlans, 1, MissionActionKind.GrantReward, reward: 1);

            var jrigarax = Q.JrigaraxAt;
            var jawan = Q.JawanAt;
            mission.NamedIndicator(KillTheLieutenant, LieutenantMarker, jrigarax.X, jrigarax.Y, jrigarax.Z, BossMarkerRadius, Quasso);
            mission.Indicator(ReturnThePlans, 1, jawan.X, jawan.Y, jawan.Z, NpcMarkerRadius);

            mission.Evidence(1, MissionEvidenceSourceKind.Client, "native:missionobjective/1415",
                "Native1 'Kill the Thrax Lieutenant' 12591/12592, 2 'Return the Battle Plans' 12593/12594, no counters; " +
                "objectiveconversation 1415,2 pkg1648 12595. Texts 12224-12228. Item class25915 Bane Battle Plans (110892). " +
                "Indicator name 208 Thrax Lieutenant. Name 9555 Jrigarax.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, "https://tabularasa.fandom.com/wiki/Kill_the_Crustie",
                "Giver Field Medic Lacey; requires Bug Em; 220000XP, 11750 credits; several waves of assorted Bane before Jrigarax " +
                "appears.");
            mission.Evidence(3, MissionEvidenceSourceKind.Reconstruction, "repository:ThunderheadKillTheCrustieV1",
                "Level45; requires 1391; giver Lacey 800032, receiver Jawan 790671 (pkg1648); bound to the squad's copy of 2105. " +
                "Jrigarax 800036 (pool 800037, deep control room) drops the plans 110892 (100% while 1 is open, each member's own, " +
                "kept at an abandon); the waves not built. Markers 208, Jawan. No items.", 0.3);

            mission.Enable(Scene());
        }

        /// <summary>The plans' drop; Jrigarax's pool on its own respawn time in the squad's copy.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = new MissionSceneDefinition
            {
                Script = "data.sequence",
                BoundMapContextId = Quasso,
                MapContextId = Quasso,
                ExistingFactObjectiveIds = new() { KillTheLieutenant },
                Items = new()
                {
                    new MissionItemBinding(PlansKey, PlansTemplate, MissionItemScope.CharacterOwned, 1,
                        MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                        TurnInQuantity: 1,
                        Drop: new MissionItemDropDefinition(new[] { Q.Jrigarax }, KillTheLieutenant, Quasso, PlansChance, 1))
                }
            };
            scene.Actors[JrigaraxPoolRole] = new SceneActorDefinition(JrigaraxPoolRole, SceneActorKind.PublicSpawn, Q.JrigaraxPool);
            return scene;
        }

        public static void Down(MigrationBuilder migration) => ThunderheadMissionDataV1.Remove(migration, MissionId);
    }
}
