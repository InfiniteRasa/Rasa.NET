using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Proof of Assurance (1766) play follow-up (to-fix row 33): on 2 done Danners stands in the Lever Control Room (a role of
    /// his own there) instead of being anchored wherever the follow left him, up to 20 m back in the corridor
    /// (ThunderheadDannersStaysV1; set 9 is live, so a delta). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_1766_danners_stays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadDannersStaysV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadDannersStaysV1.Down(migrationBuilder);
    }
}
