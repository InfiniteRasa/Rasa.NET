using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 3 follow-up (the set 3 audit): Where's Rein? (1233) takes Enforcer Rein's anklet away at an abandon, so
    /// the mission can be taken again (ThunderheadSet3FollowUpV1). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_set3_follow_up : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadSet3FollowUpV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadSet3FollowUpV1.Down(migrationBuilder);
    }
}
