using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 9, the Fault Lever (squad instance 2103): Engineer Danners, Zlinar and the three pairs of local
    /// teleporters (ThunderheadFaultLeverNpcsV1), with Wrench in the Gears (1764, ThunderheadWrenchInTheGearsV1), Process of
    /// Elimination (1765, ThunderheadProcessOfEliminationV1) and Proof of Assurance (1766, ThunderheadProofOfAssuranceV1). Data
    /// only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_fault_lever : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadFaultLeverNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadWrenchInTheGearsV1.Up(migrationBuilder);
            ThunderheadProcessOfEliminationV1.Up(migrationBuilder);
            ThunderheadProofOfAssuranceV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadProofOfAssuranceV1.Down(migrationBuilder);
            ThunderheadProcessOfEliminationV1.Down(migrationBuilder);
            ThunderheadWrenchInTheGearsV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadFaultLeverNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
