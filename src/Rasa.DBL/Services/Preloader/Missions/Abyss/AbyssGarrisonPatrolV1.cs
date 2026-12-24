using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>Keep the Dybukkar briefing and hospital clear on an existing Garrison World too.</summary>
    public static class AbyssGarrisonPatrolV1
    {
        private const string Source = "repository:AbyssGarrisonPatrolV1";
        private const string Note =
            "ESTIMATE. Supersedes the original 28 m move. Pool 531021 stands round the east turn (-13,321.61,-511). " +
            "A 2 m radius fits the walkable passage, over 34 m from both officers and over 60 m from other hostile pools.";
        private const string Pool = "id = 531021 AND map_context_id = 2190 AND mode = 0 AND creature_1_id = 531001 AND creature_2_id = 531002";

        public static void Up(MigrationBuilder migration)
        {
            migration.Sql($"UPDATE spawnpool SET pos_x = -13, pos_y = 321.61, pos_z = -511, radius = 2 WHERE {Pool} " +
                "AND pos_x = -40 AND pos_z = -535 AND ABS(pos_y - 321.66) < 0.001 AND ABS(radius - 5.9) < 0.001;");
            AbyssMissionDataV1.Existing(migration, AbyssGarrisonV1.Briefing)
                .Evidence(4, MissionEvidenceSourceKind.Reconstruction, Source, Note, 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {AbyssGarrisonV1.Briefing} " +
                $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = 4 AND source_uri = '{Source}';");
            migration.Sql($"UPDATE spawnpool SET pos_x = -40, pos_y = 321.66, pos_z = -535, radius = 5.9 WHERE {Pool} " +
                "AND pos_x = -13 AND pos_z = -511 AND ABS(pos_y - 321.61) < 0.001 AND radius = 2;");
        }
    }
}
