using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using P = AbyssPerimeterV1;

    internal static class AbyssRechargerGeometryV1
    {
        private const string Source = "repository:AbyssRechargerGeometryV1";

        private static string Binding(bool corrected)
        {
            var scene = AbyssObjectivesV1.Sequence(AbyssMissionDataV1.MapContextId);
            for (var n = 1U; n <= P.Stations.Length; n++)
                scene.Target($"station-{n}", P.Charges, n, n, P.Stations[n - 1], corrected ? 24050U : 25980U, 306, 800);
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("Escape the recharger scene for both SQLite and MySQL.");
            return json;
        }

        private static void Change(MigrationBuilder migration, bool corrected) =>
            migration.Sql($"UPDATE mission_scene_binding SET bindings = '{Binding(corrected)}' " +
                $"WHERE mission_id = {P.Charges} AND content_revision = '{AbyssMissionDataV1.Revision}' " +
                $"AND script_key = 'data.sequence' AND bindings = '{Binding(!corrected)}';");

        public static void Up(MigrationBuilder migration)
        {
            Change(migration, true);
            AbyssMissionDataV1.Existing(migration, P.Charges)
                .Evidence(4, MissionEvidenceSourceKind.Reconstruction, Source,
                    "Client 1.16.5.0, 2026-12-24. The pylon 25980 collision mesh sits 9–56 m west of its origin. " +
                    "Station 5 intercepted shots at 1. Use local Brann machinery 24050 centred on each marker. Keep name 306 and 800 HP.", 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {P.Charges} " +
                $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = 4 AND source_uri = '{Source}';");
            Change(migration, false);
        }
    }
}
