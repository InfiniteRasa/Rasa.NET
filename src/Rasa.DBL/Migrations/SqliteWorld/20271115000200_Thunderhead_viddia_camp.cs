using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 2, the Viddia Syndicate Camp: Zupa Yrun at the camp and Grundran by the downed dropship new
    /// (ThunderheadViddiaNpcsV1), with Yrun's Help You to Help Us (1226, ThunderheadHelpYouToHelpUsV1), Scientist Irial's
    /// Tracking Anklets (1225, ThunderheadTrackingAnkletsV1), Captain Jacobs' Arming the Brann (1898,
    /// ThunderheadArmingTheBrannV1) and Sigal Swona's Scientific Salvage (1884, ThunderheadScientificSalvageV1). Data only,
    /// plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_viddia_camp : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadViddiaNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadHelpYouToHelpUsV1.Up(migrationBuilder);
            ThunderheadTrackingAnkletsV1.Up(migrationBuilder);
            ThunderheadArmingTheBrannV1.Up(migrationBuilder);
            ThunderheadScientificSalvageV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadScientificSalvageV1.Down(migrationBuilder);
            ThunderheadArmingTheBrannV1.Down(migrationBuilder);
            ThunderheadTrackingAnkletsV1.Down(migrationBuilder);
            ThunderheadHelpYouToHelpUsV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadViddiaNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
