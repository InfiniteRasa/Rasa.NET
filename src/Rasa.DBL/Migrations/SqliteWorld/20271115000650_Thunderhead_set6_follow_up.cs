using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 6 follow-up: Taking the Pills' (1886) "Return to Field Sgt Barnes" marker raised with Barnes onto
    /// the Eastern Rim control point's floor (ThunderheadSet6FollowUpV1; set 5's row is live, so a delta). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_set6_follow_up : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadSet6FollowUpV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadSet6FollowUpV1.Down(migrationBuilder);
    }
}
