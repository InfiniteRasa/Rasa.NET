using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 7 follow-up (set 7 audit): Stopping the Unstoppable's and Barracks Sweep's room pools named in their
    /// scenes (they come back on their own time in a squad's copy), Missing Troops' Cell Door Control moved into the client's
    /// sight, the Juggernaut's comment shortened (ThunderheadSet7FollowUpV1; set 7's rows may be live, so a delta). Data only,
    /// plain SQL.
    /// </summary>
    public partial class Thunderhead_set7_follow_up : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadSet7FollowUpV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadSet7FollowUpV1.Down(migrationBuilder);
    }
}
