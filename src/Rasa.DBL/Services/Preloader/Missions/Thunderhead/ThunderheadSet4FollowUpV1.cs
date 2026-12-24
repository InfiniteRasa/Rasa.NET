using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    using Crew = ThunderheadCleaningCrewV1;

    /// <summary>
    /// Thunderhead set 4 follow-up (the set 4 audit, item 6): Cleaning Crew (1570)'s objective ordinals.
    ///
    /// The server sends each objective's ordinal to the client (MissionInfo) and lists the objectives by it (MissionProjection).
    /// Set 4 gave 1570's ordinals 0, 2, 3, 1, 4 to the objectives 1-5, so the log showed 1 "Eliminate Flaregashers", 4 "Eliminate
    /// Lashers", 3 "Report to Hank". The client's missionobjective numbers them 1, 2 (Tracker, hidden), 3, 4: now the ordinal is
    /// the objective's number less one, as every other Thunderhead mission's (ThunderheadWarpedWaypointV1, ThunderheadWheresReinV1),
    /// and the log shows 1, 3, 4 in the client's order. Objective 5 (server only) keeps its 4.
    ///
    /// Plain SQL; each update guarded on the old ordinal, so Up and Down are each safe to run twice, and Down is exact.
    /// </summary>
    public static class ThunderheadSet4FollowUpV1
    {
        public const uint MissionId = Crew.MissionId;

        /// <summary>The objectives whose ordinal changes: objective, set 4's ordinal, the ordinal now.</summary>
        public static readonly (uint Objective, uint Before, uint Now)[] Ordinals =
        {
            (Crew.Tracker, 2, 1), (Crew.ReportToHank, 3, 2), (Crew.Lashers, 1, 3)
        };

        public static void Up(MigrationBuilder migration)
        {
            foreach (var (objective, before, now) in Ordinals)
                migration.Sql(Sql(objective, before, now));
        }

        public static void Down(MigrationBuilder migration)
        {
            foreach (var (objective, before, now) in Ordinals)
                migration.Sql(Sql(objective, now, before));
        }

        private static string Sql(uint objective, uint from, uint to) =>
            $"UPDATE mission_objective_definition SET ordinal = {to} WHERE mission_id = {MissionId} " +
            $"AND content_revision = '{ThunderheadMissionDataV1.Revision}' AND objective_id = {objective} AND ordinal = {from};";
    }
}
