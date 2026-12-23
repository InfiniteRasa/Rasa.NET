using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead: upstream's Field Sgt. Barnes (pool 510043, Taking the Pills' giver) raised from under the Eastern Rim
    /// control point's floor onto it (ThunderheadBarnesFloorV1, to-fix row 19). Data only, plain SQL.
    /// </summary>
    public partial class Thunderhead_barnes_floor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => ThunderheadBarnesFloorV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => ThunderheadBarnesFloorV1.Down(migrationBuilder);
    }
}
