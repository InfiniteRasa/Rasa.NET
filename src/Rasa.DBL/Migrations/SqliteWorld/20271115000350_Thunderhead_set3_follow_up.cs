using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 3 follow-up (the set 3 audit, to-fix row 12): Where's Rein? (1233) counts its four clues as an objective
    /// aggregation, so the mission can be taken again with Enforcer Rein's anklet held (ThunderheadSet3FollowUpV1). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_set3_follow_up : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadSet3FollowUpV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadSet3FollowUpV1.Down(migrationBuilder);
    }
}
