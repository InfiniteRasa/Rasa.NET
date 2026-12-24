using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using G = AbyssGarrisonV1;

    internal static class AbyssTargetableCouplingsV1
    {
        private const string Source = "repository:AbyssTargetableCouplingsV1";

        private static string Binding(bool corrected)
        {
            // Reproduce the post-investigation binding, including demolition results 113–124.
            var scene = G.Targets(G.Pipes);
            for (uint step = 1; step <= scene.Actors.Count; step++)
            {
                AbyssDemolitionV1.Credit(scene, step, (uint)AbyssDemolitionV1.Pieces.Length + step);
                var role = $"coupling-{step}";
                var actor = scene.Actors[role];
                if (corrected && actor.TemplateId == 20593)
                    scene.Actors[role] = actor with { TemplateId = 20592 };
            }
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("Escape the coupling scene for both SQLite and MySQL.");
            return json;
        }

        private static void Change(MigrationBuilder migration, bool corrected) =>
            migration.Sql($"UPDATE mission_scene_binding SET bindings = '{Binding(corrected)}' " +
                $"WHERE mission_id = {G.Pipes} AND content_revision = '{AbyssMissionDataV1.Revision}' " +
                $"AND script_key = 'data.sequence' AND bindings = '{Binding(!corrected)}';");

        public static void Up(MigrationBuilder migration)
        {
            Change(migration, true);
            AbyssMissionDataV1.Existing(migration, G.Pipes)
                .Evidence(4, MissionEvidenceSourceKind.Reconstruction, Source,
                    "Client 1.16.5.0, 2026-12-24. Pipe 20593 has target_flag 0 and failed reticle checks. " +
                    "Use targetable 20592 for all twelve couplings. Preserve positions, HP, groups and quota credit.", 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {G.Pipes} " +
                $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = 4 AND source_uri = '{Source}';");
            Change(migration, false);
        }
    }
}
