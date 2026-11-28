using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Proof = ThunderheadProofOfAssuranceV1;

    /// <summary>
    /// Proof of Assurance (1766) play follow-up (to-fix row 33, real client 2026-11-28). Set 9 (20271115000900) is live, so a delta.
    ///
    /// Set 9's sequence 4 (DannersStays, on 2 done) only turned Danners' follow off (FollowActorIntent Enabled: false). The
    /// world adapter then anchors him where he stands at that moment (SceneWorldAdapter, FollowActorIntent: SetActionAnchor at
    /// his own position). A follower walks (2 m/s) until he is 20 m behind (MinionManager.MaxFollowTargetDistance) and runs only
    /// beyond, so behind a member at run speed (4.5 m/s) he is up to 20 m back when the member enters the control room's r8 area:
    /// he stayed in the corridor, out of the control room (harness, the declared leg in 1 m steps at 4.5 m/s: stopped at
    /// (-9.2, 353.4, 467.0), 13 m from the room's centre; the real client's last sighting 15:23:43, 3.7 m behind the member, who
    /// then walked 46 m in about 7 s). He was not despawned: no destroy packet, still in the client's view. The tester's scans
    /// after 2 missed him because the client helper's "near" prints only the 40 nearest entities (clientmod_quest_helper
    /// _cmd_near, found[:40]) and rc.py's name filter runs on those 40: in the control room the 40 nearest were props within
    /// 12.9 m.
    ///
    /// Since: sequence 4 turns the follow off, removes the following Danners (DannersNorthRole) and ensures his own Danners in the
    /// control room (RoomRole, at RoomAt, inside the r8 area, beside the member's way in), as sequence 2 moves him from the
    /// arrival room to the North station. Where he lagged does not matter; a reload puts him at RoomAt (the role's own place).
    /// Nothing else changes: objectives, markers, rewards and the other roles as set 9.
    ///
    /// The scene row is swapped only where it holds set 9's exact JSON (as the codec writes it); Up and Down are each safe to run
    /// twice, and Down is exact.
    /// </summary>
    public static class ThunderheadDannersStaysV1
    {
        public const string RoomRole = "fault-danners-room";

        /// <summary>Danners' place in the Lever Control Room: 2 m east and 3 m south of the area's centre (Proof.ControlRoomAt), on
        /// the navmesh and the client's floor (ThunderheadFaultLeverTests.ThePlacesStandOnTheNavmeshAndTheClientsFloor). ESTIMATE
        /// (no source places him; the walkthrough only says he goes to the control room).</summary>
        public static readonly ScenePosition RoomAt = new(-8f, 353.6f, 477f);

        /// <summary>1766's scene as deployed (set 9).</summary>
        public static MissionSceneDefinition SceneBefore() => Proof.Scene();

        /// <summary>1766's scene since: on 2 done Danners stands in the control room.</summary>
        public static MissionSceneDefinition Scene()
        {
            var scene = SceneBefore();
            scene.Actors[RoomRole] = scene.Actors[Proof.DannersNorthRole] with { Role = RoomRole, Position = RoomAt, FollowOffset = null };
            scene.Sequences[Proof.DannersStays] = new SceneSequenceDefinition
            {
                World =
                {
                    new FollowActorIntent("danners-stays", Proof.DannersNorthRole, 0, Enabled: false),
                    new RemoveActorIntent("danners-leaves-the-corridor", Proof.DannersNorthRole),
                    new EnsureActorIntent("danners-in-the-control-room", RoomRole)
                }
            };
            return scene;
        }

        public static void Up(MigrationBuilder migration) =>
            migration.Sql(SceneSql(ThunderheadSet7FollowUpV1.Json(SceneBefore()), ThunderheadSet7FollowUpV1.Json(Scene())));

        public static void Down(MigrationBuilder migration) =>
            migration.Sql(SceneSql(ThunderheadSet7FollowUpV1.Json(Scene()), ThunderheadSet7FollowUpV1.Json(SceneBefore())));

        private static string SceneSql(string from, string to) =>
            $"UPDATE mission_scene_binding SET bindings = '{to}' WHERE mission_id = {Proof.MissionId} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND script_key = 'data.sequence' AND bindings = '{from}';";
    }
}
