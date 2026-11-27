using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 8, Rivasa Atta Colony (squad instance 2112): the Black Cat officers, the Atta Imperial Guard and
    /// General Zothgar (ThunderheadRivasaNpcsV1), with Operation Sledgehammer (1424, ThunderheadOperationSledgehammerV1), Slam
    /// the Door Closed (1425, ThunderheadSlamTheDoorClosedV1), Anthill Exterminator (1426, ThunderheadAnthillExterminatorV1) and
    /// Destination Nowhere (1427, ThunderheadDestinationNowhereV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_rivasa_colony : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadRivasaNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadOperationSledgehammerV1.Up(migrationBuilder);
            ThunderheadSlamTheDoorClosedV1.Up(migrationBuilder);
            ThunderheadAnthillExterminatorV1.Up(migrationBuilder);
            ThunderheadDestinationNowhereV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadDestinationNowhereV1.Down(migrationBuilder);
            ThunderheadAnthillExterminatorV1.Down(migrationBuilder);
            ThunderheadSlamTheDoorClosedV1.Down(migrationBuilder);
            ThunderheadOperationSledgehammerV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadRivasaNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
