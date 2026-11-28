using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Mission places on the shipped navmesh (MissionGroundTests): 1230's second Beam Manta on the client's floor (height only),
    /// Room 04's pool (800041) 1.41 m onto the navmesh (ThunderheadGroundFixesV1; sets 3 and 7 are live, so a delta). Data only,
    /// plain SQL.
    /// </summary>
    public partial class Thunderhead_ground_fixes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadGroundFixesV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadGroundFixesV1.Down(migrationBuilder);
    }
}
