using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>Correct the third choice for The Warhead on new and existing Worlds.</summary>
    public static class AbyssWarheadLauncherV1
    {
        private const uint Mission = AbyssTampeiiV1.Warhead;
        private const string Source = "repository:AbyssWarheadLauncherV1";
        private const string Note =
            "ESTIMATE. Supersedes the third item in evidence 3. The Warhead lists a Sonic RPG Launcher. " +
            "The 1.16.5.0 physical entity names give class 8451 that name and class 27784 Sonic Cannon. " +
            "Use template 1117 for class 8451 in the level 45 to 49 band. The exact version is reconstructed.";

        public static void Up(MigrationBuilder migration)
        {
            Replace(migration, 115942, 1117);
            AbyssMissionDataV1.Existing(migration, Mission)
                .Evidence(4, MissionEvidenceSourceKind.Reconstruction, Source, Note, 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {Mission} " +
                $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = 4 AND source_uri = '{Source}';");
            Replace(migration, 1117, 115942);
        }

        private static void Replace(MigrationBuilder migration, uint previous, uint replacement) =>
            migration.Sql($"UPDATE mission_reward_item SET item_template_id = {replacement} " +
                $"WHERE mission_id = {Mission} AND content_revision = '{AbyssMissionDataV1.Revision}' " +
                $"AND reward_id = 1 AND item_id = 3 AND kind = 2 AND item_template_id = {previous} AND quantity = 1;");
    }
}
