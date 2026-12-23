using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Personal waypoints start at 1000. Change the IDs of these six automatic local
    /// passages only, keeping each pad's position and orientation, including local edits.
    /// No character waypoint data references type 1 pads.
    /// </summary>
    internal static class AbyssLocalPadIdsV1
    {
        public static void Up(MigrationBuilder migration) => Move(migration, true);
        public static void Down(MigrationBuilder migration) => Move(migration, false);

        private static void Move(MigrationBuilder migration, bool forward)
        {
            MovePair(AbyssGarrisonV1.Tunnel, 891);
            MovePair(AbyssGarrisonV1.Ramp, 893);
            MovePair(AbyssOmegaV1.Lift, 895);

            void MovePair(AbyssPassageV1 pair, uint first)
            {
                var (source, target) = forward ? (pair.First, first) : (first, pair.First);
                string Pad(uint id, string label) =>
                    $"id = {id} AND map_context_id = {pair.Map} AND class_id = 29648 AND type = 1 " +
                    $"AND description = 'Local Teleporter: {label}'";
                void Link(uint from, uint to, uint newFrom, uint newTo) =>
                    migration.Sql($"UPDATE local_teleporter_link SET from_teleporter_id = {newFrom}, to_teleporter_id = {newTo} " +
                        $"WHERE from_teleporter_id = {from} AND to_teleporter_id = {to} " +
                        $"AND EXISTS (SELECT 1 FROM teleporter WHERE {Pad(target, pair.From)}) " +
                        $"AND EXISTS (SELECT 1 FROM teleporter WHERE {Pad(target + 1, pair.To)});");

                // A primary-key collision must abort the migration instead of directing
                // a player to an unrelated destination that happens to own the new ID.
                migration.Sql($"UPDATE teleporter SET id = {target} WHERE {Pad(source, pair.From)};");
                migration.Sql($"UPDATE teleporter SET id = {target + 1} WHERE {Pad(source + 1, pair.To)};");
                Link(source, source + 1, target, target + 1);
                Link(source + 1, source, target + 1, target);
            }
        }
    }
}
