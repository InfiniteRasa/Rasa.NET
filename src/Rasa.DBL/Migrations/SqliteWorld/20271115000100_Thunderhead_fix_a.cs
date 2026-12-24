using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead fix A (ThunderheadFixAV1), a delta on 20271115000000 (set 1): Feeling Pressure (1564) and Showing Off
    /// (1565) credit the whole squad for their kills (patch notes of 13 November 2007), through a scene binding that holds only
    /// the kill objective's MissionCreditPolicy(NearbyParty, 200 m); 1564's Thrax pool 800003 and its marker move off 1560's
    /// way to E-104's door (to-fix row 2), to (840, 444.35, 360). Data only, plain SQL; Down deletes the two scene rows and puts
    /// the pool and its marker back.
    /// </summary>
    public partial class Thunderhead_fix_a : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadFixAV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadFixAV1.Down(migrationBuilder);
    }
}
