using System.Collections.Generic;
using System.Globalization;
using Rasa.Structures;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss set 3, Penumbra two (map 2028 adv_arieki_torden_abyss): the NPC moves of Enemy Of The State (1334), Questioning
    /// Authority (1335), Double Agent (1341) and Section Three (1515). No new rows: Corporal Cottman (510051, package 1371, at
    /// Charon's Crossing) stays where upstream has him.
    ///  - General Perry (510052, package 1364) moved from the Tantalus waypoint into Tantalus High Command: the 1334 and 1341
    ///    texts send the player to "General Perry at Tantalus High Command" (client 14161/14162, 12455). The spot is an ESTIMATE
    ///    (triage D5: the High Command region, (-438, 541, -276)): (-438.0, 544.11, -276.0) on the building's upper floor, on
    ///    upstream's navmesh 23 m from the High Command computer of The Human Factor (probe of 2026-12-06). On The Edge's (1332)
    ///    marker on him moves with him.
    ///  - Penumbra Agent Crawford (510055, package 1350) moved off Section Three's teleporter pad A (552, upstream had him on
    ///    it) into Section Three, 15.6 m from pad B (557): 1515 says "Report to Agent Crawford in Section Three" (client 17180).
    ///    Spot ESTIMATE (no NPC page names one).
    /// Plain SQL, valid on SQLite and MySQL; each move only while the row stands where the step before put it, and Down puts
    /// each back.
    /// </summary>
    public static class AbyssPenumbraTwoNpcsV1
    {
        public const uint MapContextId = AbyssMissionDataV1.MapContextId;

        public const uint Perry = AbyssIcarusNpcsV1.Perry, PerryPackage = AbyssIcarusNpcsV1.PerryPackage;
        public const uint Cottman = 510051, CottmanPackage = 1371;
        public const uint Crawford = 510055, CrawfordPackage = 1350;

        public static readonly (double X, double Y, double Z) PerryBefore = AbyssIcarusNpcsV1.PerryAt;
        public static readonly (double X, double Y, double Z) PerryAt = (-438.0, 544.11, -276.0);
        public static readonly (double X, double Y, double Z) CottmanAt = (-105.5, 531.86, -44.70000076293945);
        public static readonly (double X, double Y, double Z) CrawfordBefore = (-563.5, 540.1099853515625, -179.5);
        public static readonly (double X, double Y, double Z) CrawfordAt = (-660.0, 536.51, -201.5);

        /// <summary>On The Edge's (1332) marker on Perry: objective 1, its unnamed indicator 1.</summary>
        public static readonly (uint Mission, uint Objective, uint Indicator) PerryMarker =
            (AbyssOnTheEdgeV1.MissionId, AbyssOnTheEdgeV1.Report, MissionIndicator.UnnamedFrom + 1);

        public static IEnumerable<string> Up()
        {
            yield return Place(Perry, PerryAt) + At(PerryBefore);
            yield return Place(Crawford, CrawfordAt) + At(CrawfordBefore);
            yield return Marker(PerryMarker, PerryAt) + At(PerryBefore);
        }

        public static IEnumerable<string> Down()
        {
            yield return Marker(PerryMarker, PerryBefore) + At(PerryAt);
            yield return Place(Crawford, CrawfordBefore) + At(CrawfordAt);
            yield return Place(Perry, PerryBefore) + At(PerryAt);
        }

        /// <summary>The pools this set moves.</summary>
        public static uint[] Moved => new[] { Perry, Crawford };

        private static string Place(uint pool, (double X, double Y, double Z) at) =>
            $"UPDATE spawnpool SET pos_x = {D(at.X)}, pos_y = {D(at.Y)}, pos_z = {D(at.Z)} WHERE id = {pool}";

        private static string Marker((uint Mission, uint Objective, uint Indicator) marker, (double X, double Y, double Z) at) =>
            $"UPDATE mission_indicator SET pos_x = {D(at.X)}, pos_y = {D(at.Y)}, pos_z = {D(at.Z)} WHERE mission_id = {marker.Mission} " +
            $"AND content_revision = '{AbyssMissionDataV1.Revision}' AND objective_id = {marker.Objective} AND indicator_id = {marker.Indicator}";

        private static string At((double X, double Y, double Z) at) =>
            $" AND ABS(pos_x - {D(at.X)}) < 0.01 AND ABS(pos_y - {D(at.Y)}) < 0.01 AND ABS(pos_z - {D(at.Z)}) < 0.01;";

        private static string D(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
