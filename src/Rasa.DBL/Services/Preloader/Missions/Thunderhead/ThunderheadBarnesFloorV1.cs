using System.Globalization;

using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Pills = ThunderheadTakingThePillsV1;

    /// <summary>
    /// Ligo Thunderhead, to-fix row 19 (real client, 2026-11-16): upstream's Field Sgt. Barnes (pool 510043, Taking the Pills'
    /// giver and receiver, ThunderheadTakingThePillsV1) stood at y 369.85, under the Eastern Rim control point's floor (the
    /// client's y 371.85-372.29 round him, the tester's readings); every use on him gave the client's pm 274 "You cannot see your
    /// target from here." from five spots, so 1886 could not be taken.
    ///
    /// The floor at his x, z is the control point's own mesh (class 3814, control_point 27 at (677.953, 370.565, 201.213), a
    /// dynamic object, so not in the client map's statics): its top at his x, z is NewY (the probe of 2026-11-16: the class's
    /// collision mesh over the map's geometry). Upstream's row changed: pos_y only, x and z stay.
    ///
    /// Plain SQL; the update is guarded on the old height (ABS &lt; 0.01), so Up and Down are each safe to run twice, and Down
    /// is exact (back to upstream's 369.85).
    /// </summary>
    public static class ThunderheadBarnesFloorV1
    {
        public const uint Pool = Pills.Barnes;

        /// <summary>Upstream's height (the World DB's spawnpool 510043: 369.85 as a float, stored as this double), exact for Down.</summary>
        public const double UpstreamY = 369.8500061035156;

        /// <summary>The control point's floor at his x, z (the probe of 2026-11-16).</summary>
        public const double NewY = 372.05;

        public static readonly (double X, double Y, double Z) At = (Pills.BarnesAt.X, NewY, Pills.BarnesAt.Z);

        public static void Up(MigrationBuilder migration) => migration.Sql(Sql(UpstreamY, NewY));

        public static void Down(MigrationBuilder migration) => migration.Sql(Sql(NewY, UpstreamY));

        private static string Sql(double from, double to) => string.Format(CultureInfo.InvariantCulture,
            "UPDATE spawnpool SET pos_y = {0:R} WHERE id = {1} AND ABS(pos_y - {2:R}) < 0.01;", to, Pool, from);
    }
}
