using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 4 follow-up (the set 4 audit, item 6): Cleaning Crew (1570)'s objective ordinals in the client's order
    /// (ThunderheadSet4FollowUpV1). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_set4_follow_up : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadSet4FollowUpV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadSet4FollowUpV1.Down(migrationBuilder);
    }
}
