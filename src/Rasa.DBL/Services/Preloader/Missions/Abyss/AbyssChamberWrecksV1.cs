using System;
using System.Text.Json;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using Tanks = AbyssChambersOfHorrorV1;

    /// <summary>
    /// The client showed a tank with zero HP as intact. Retire only that player's
    /// destroyed chamber, using the existing scene's recorded destruction sequence.
    /// </summary>
    internal static class AbyssChamberWrecksV1
    {
        private const string Source = "repository:AbyssChamberWrecksV1";
        private const string Note =
            "ESTIMATE. Client 1.16.5.0 class 26406, playtest 2026-12-07 row 19. State 2 took away the health bar " +
            "but left the tank looking intact. Remove the spent chamber after destruction. Keep 800 HP and 20 of 24.";

        private static string Binding(bool removeWrecks)
        {
            var scene = Tanks.Scene();
            if (removeWrecks)
                for (var i = 0; i < Tanks.ChambersAt.Length; i++)
                {
                    var role = Tanks.ChamberRole(i);
                    scene.Sequences[Tanks.ChamberSequence(i)].World.Add(new RemoveActorIntent($"clear-{role}", role));
                }
            var json = JsonSerializer.Serialize(scene, MissionContentCodec.Options);
            if (json.Contains('\'') || json.Contains('\\'))
                throw new InvalidOperationException("Escape the chamber scene for both SQLite and MySQL.");
            return json;
        }

        private static void Change(MigrationBuilder migration, bool removeWrecks) =>
            migration.Sql($"UPDATE mission_scene_binding SET bindings = '{Binding(removeWrecks)}' " +
                $"WHERE mission_id = {Tanks.MissionId} AND content_revision = '{AbyssMissionDataV1.Revision}' " +
                $"AND script_key = 'data.sequence' AND bindings = '{Binding(!removeWrecks)}';");

        public static void Up(MigrationBuilder migration)
        {
            Change(migration, true);
            AbyssMissionDataV1.Existing(migration, Tanks.MissionId)
                .Evidence(4, MissionEvidenceSourceKind.Reconstruction, Source, Note, 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {Tanks.MissionId} " +
                $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = 4 AND source_uri = '{Source}';");
            Change(migration, false);
        }
    }
}
