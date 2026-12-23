using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 6, Quasso Station (squad instance 2105): Communications Officer Andrews at Thunderhead Base, and in
    /// the station Field Medic Lacey, the Dying Forean Prisoner, the Bane Communications Tech and Jrigarax
    /// (ThunderheadQuassoNpcsV1), with Commander Jawan's Bug Em (1391, ThunderheadBugEmV1), Lacey's Help Bug Em (1578,
    /// ThunderheadHelpBugEmV1) and Kill the Crustie (1415, ThunderheadKillTheCrustieV1) and the prisoner's The Other Cell (1454,
    /// ThunderheadTheOtherCellV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_quasso_station : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadQuassoNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadBugEmV1.Up(migrationBuilder);
            ThunderheadHelpBugEmV1.Up(migrationBuilder);
            ThunderheadKillTheCrustieV1.Up(migrationBuilder);
            ThunderheadTheOtherCellV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadTheOtherCellV1.Down(migrationBuilder);
            ThunderheadKillTheCrustieV1.Down(migrationBuilder);
            ThunderheadHelpBugEmV1.Down(migrationBuilder);
            ThunderheadBugEmV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadQuassoNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
