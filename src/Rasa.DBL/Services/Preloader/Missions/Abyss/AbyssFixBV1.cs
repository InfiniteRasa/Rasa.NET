using System.Collections.Generic;
using System.Globalization;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Content;
using Rasa.Structures;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    using D = AbyssDybukkarNpcsV1;

    /// <summary>
    /// Abyss fix B (map 2028 adv_arieki_torden_abyss), from the real-client playtest of 2026-12-06 (to-fix row 14): the six
    /// Linkers of pool 810015 (set 5, (224, 541.3, 345)) spread about 75 m round it, most on the lava bed (y 538.3, surface
    /// 538.45), and the way from the Dybukkar Forward Camp to the Underground halls passes the pool, so the Linkers attack the
    /// player on the way to 1509 and 1510. The pool and Hyper Links' marker on it move to the north shelf.
    ///
    /// The spread is the pool radius: the server draws a spawn point with Detour's random point round a circle, and that point
    /// lies anywhere in a navmesh polygon that touches the circle. On the cavern's large polygons radius 8 gave points 30-40 m
    /// out (tester 2026-12-06: the six stand still there, idle, three on the lava bed); on the harness the halls' radius 6 gave
    /// 11-14 m. So set 5's three pools (810013, 810014, 810015) get radius 0: the server stands the group on rings round the
    /// point, a spacing apart (SpawnPoolManager, "a group at one point").
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3): the place. (136, 550.2, 457): a 16 m square client-walked with no Fire hit and no
    /// attack (tester 2026-12-06 19:06-19:10), y 549.89-550.21; the way from the camp stays on the shelf (z 433 or more), off the
    /// camp-halls way.
    ///
    /// Plain SQL; each UPDATE only where the row holds the old value. Down puts the old values back.
    /// </summary>
    public static class AbyssFixBV1
    {
        public const uint Linkers = D.LinkersSouth;
        public static readonly (double X, double Y, double Z) LinkersBefore = D.LinkerPools[0].At;
        public static readonly (double X, double Y, double Z) LinkersAt = (136.0, 550.2, 457.0);

        /// <summary>Set 5's pools whose radius goes to 0, with the radius they had.</summary>
        public static readonly (uint Pool, uint Before)[] Radii =
        {
            (D.WestHall, D.HallRadius), (D.EastHall, D.HallRadius), (D.LinkersSouth, D.LinkerRadius)
        };

        public const string Source = "repository:AbyssFixBV1";

        public const string Note =
            "Fix B (to-fix row 14, real client 2026-12-06): the six Linkers of pool 810015 at (224, 541.3, 345) spread onto the " +
            "lava bed and stood on the Forward Camp's way to the Underground halls. Pool and marker moved to the north shelf " +
            "(136, 550.2, 457), client-walked clean; set 5's pools radius 0 (Detour spread them 11-40 m). ESTIMATE: the place.";

        /// <summary>The evidence row fix B writes: Hyper Links' 4th (1-3 are set 5's).</summary>
        public const uint Evidence = 4;

        public static IEnumerable<string> UpSql()
        {
            yield return PoolSql(LinkersAt, LinkersBefore);
            yield return MarkerSql(LinkersAt, LinkersBefore);
            foreach (var (pool, before) in Radii)
                yield return $"UPDATE spawnpool SET radius = 0 WHERE id = {pool} AND radius = {before};";
        }

        public static IEnumerable<string> DownSql()
        {
            foreach (var (pool, before) in Radii)
                yield return $"UPDATE spawnpool SET radius = {before} WHERE id = {pool} AND radius = 0;";
            yield return MarkerSql(LinkersBefore, LinkersAt);
            yield return PoolSql(LinkersBefore, LinkersAt);
        }

        public static void Up(MigrationBuilder migration)
        {
            foreach (var sql in UpSql())
                migration.Sql(sql);
            AbyssMissionDataV1.Existing(migration, AbyssHyperLinksV1.MissionId).Evidence(Evidence, MissionEvidenceSourceKind.Reconstruction, Source, Note, 0.3);
        }

        public static void Down(MigrationBuilder migration)
        {
            migration.Sql($"DELETE FROM mission_evidence WHERE mission_id = {AbyssHyperLinksV1.MissionId} " +
                          $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND evidence_id = {Evidence};");
            foreach (var sql in DownSql())
                migration.Sql(sql);
        }

        private static string F(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        /// <summary>The Linker pool from one place to the other, only where it stands within 0.01 of the one (and holds the Linkers).</summary>
        private static string PoolSql((double X, double Y, double Z) to, (double X, double Y, double Z) from) =>
            $"UPDATE spawnpool SET pos_x = {F(to.X)}, pos_y = {F(to.Y)}, pos_z = {F(to.Z)} WHERE id = {Linkers} AND creature_1_Id = {D.Linker} " +
            $"AND ABS(pos_x - {F(from.X)}) < 0.01 AND ABS(pos_y - {F(from.Y)}) < 0.01 AND ABS(pos_z - {F(from.Z)}) < 0.01;";

        /// <summary>Hyper Links' marker 1 from one place to the other, only where it stands within 0.01 of the one.</summary>
        private static string MarkerSql((double X, double Y, double Z) to, (double X, double Y, double Z) from) =>
            $"UPDATE mission_indicator SET pos_x = {F(to.X)}, pos_y = {F(to.Y)}, pos_z = {F(to.Z)} WHERE mission_id = {AbyssHyperLinksV1.MissionId} " +
            $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND objective_id = {AbyssHuntV1.Objective} AND indicator_id = {MissionIndicator.UnnamedFrom + 1} " +
            $"AND ABS(pos_x - {F(from.X)}) < 0.01 AND ABS(pos_y - {F(from.Y)}) < 0.01 AND ABS(pos_z - {F(from.Z)}) < 0.01;";
    }
}
