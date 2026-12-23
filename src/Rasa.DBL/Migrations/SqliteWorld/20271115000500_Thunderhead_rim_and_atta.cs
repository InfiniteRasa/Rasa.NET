using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 5, the Larai Atta chain and the Eastern Rim: the tame Tiamox, the Conscription Transport Terminal's
    /// pad and the Atta Collector's link to it, and waypoint 325 down to the client floor (ThunderheadRimNpcsV1), with Enforcer
    /// Bonree's Up and Atta 'em (1574, ThunderheadUpAndAttaEmV1) and Atta Standstill (1575, ThunderheadAttaStandstillV1) and Field
    /// Sgt. Barnes' Taking the Pills (1886, ThunderheadTakingThePillsV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_rim_and_atta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadRimNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadUpAndAttaEmV1.Up(migrationBuilder);
            ThunderheadAttaStandstillV1.Up(migrationBuilder);
            ThunderheadTakingThePillsV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadTakingThePillsV1.Down(migrationBuilder);
            ThunderheadAttaStandstillV1.Down(migrationBuilder);
            ThunderheadUpAndAttaEmV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadRimNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
