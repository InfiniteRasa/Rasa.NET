using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Thunderhead;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ligo Thunderhead set 3, the rest of the Viddia / Larai chain: Sigal Nuren at the Viddia camp and the Warden Abomination west
    /// of it new, and Zupa Yrun (set 2, live) on the client's package 1378 and moved to open ground (to-fix row 7)
    /// (ThunderheadViddiaChainNpcsV1), with Scientist Irial's Bait and Destroy (1227, ThunderheadBaitAndDestroyV1) and Core of the
    /// Problem (1228, ThunderheadCoreOfTheProblemV1), Zupa Yrun's Rotten to the Core (1230, ThunderheadRottenToTheCoreV1) and
    /// Zupar Dyro's Where's Rein? (1233, ThunderheadWheresReinV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Thunderhead_viddia_chain : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadViddiaChainNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            ThunderheadBaitAndDestroyV1.Up(migrationBuilder);
            ThunderheadCoreOfTheProblemV1.Up(migrationBuilder);
            ThunderheadRottenToTheCoreV1.Up(migrationBuilder);
            ThunderheadWheresReinV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            ThunderheadWheresReinV1.Down(migrationBuilder);
            ThunderheadRottenToTheCoreV1.Down(migrationBuilder);
            ThunderheadCoreOfTheProblemV1.Down(migrationBuilder);
            ThunderheadBaitAndDestroyV1.Down(migrationBuilder);
            foreach (var sql in ThunderheadViddiaChainNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
