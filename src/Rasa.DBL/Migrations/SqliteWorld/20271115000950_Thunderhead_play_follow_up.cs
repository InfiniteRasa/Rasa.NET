using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead play follow-up (to-fix rows 27, 28 and 31): Missing Troops' Lt. Brown gets a defeat sequence (the
    /// station's foes may kill him on the way to Lacey); Rivasa's Pfund and Kundla move to the north step, off the exit link
    /// 120's circle; Slam the Door Closed's technicians move from behind the chunnel's closed south door into the chunnel
    /// (ThunderheadPlayFollowUpV1; sets 7 and 8 are live, so a delta). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_play_follow_up : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadPlayFollowUpV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadPlayFollowUpV1.Down(migrationBuilder);
    }
}
