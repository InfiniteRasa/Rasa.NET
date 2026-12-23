using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 1, the AFS Substation E-104 chain: Captain Jacobs at Thunderhead Base, Juroaz and three Thrax pools
    /// round E-104 new, and Captain Sera Karter's package (Ashen Desert set 2) set to the client's 1413
    /// (ThunderheadSubstationNpcsV1), with Jacobs' Babysitting (1560, ThunderheadBabysittingV1), Sergeant Dempster's Feeling
    /// Pressure (1564, ThunderheadFeelingPressureV1), Captain Howry's Showing Off (1565, ThunderheadShowingOffV1), Spy On
    /// Something (1562, ThunderheadSpyOnSomethingV1) and Get Out and Stay Out (1566, ThunderheadGetOutAndStayOutV1). Data only,
    /// plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_substation_e104 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadSubstationNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadBabysittingV1.Up(migrationBuilder);
            ThunderheadFeelingPressureV1.Up(migrationBuilder);
            ThunderheadShowingOffV1.Up(migrationBuilder);
            ThunderheadSpyOnSomethingV1.Up(migrationBuilder);
            ThunderheadGetOutAndStayOutV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadGetOutAndStayOutV1.Down(migrationBuilder);
            ThunderheadSpyOnSomethingV1.Down(migrationBuilder);
            ThunderheadShowingOffV1.Down(migrationBuilder);
            ThunderheadFeelingPressureV1.Down(migrationBuilder);
            ThunderheadBabysittingV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadSubstationNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
