using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss set 4, Penumbra three: Sergeant Hayes and Agent Earhardt new (AbyssPenumbraThreeNpcsV1), with Crawford's The
    /// Goggles That Do Nothing (1524, AbyssGogglesV1) and Section Four (1530, AbyssSectionFourV1), Monlo's Viral Marketing
    /// (1337, AbyssViralMarketingV1), Hayes' The General Will See You Now (1517, AbyssGeneralWillSeeYouV1) and Walters' Case In
    /// Point (1916, AbyssCaseInPointV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Abyss_penumbra_three : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssPenumbraThreeNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssGogglesV1.Up(migrationBuilder);
            AbyssViralMarketingV1.Up(migrationBuilder);
            AbyssGeneralWillSeeYouV1.Up(migrationBuilder);
            AbyssSectionFourV1.Up(migrationBuilder);
            AbyssCaseInPointV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssCaseInPointV1.Down(migrationBuilder);
            AbyssSectionFourV1.Down(migrationBuilder);
            AbyssGeneralWillSeeYouV1.Down(migrationBuilder);
            AbyssViralMarketingV1.Down(migrationBuilder);
            AbyssGogglesV1.Down(migrationBuilder);
            foreach (var sql in AbyssPenumbraThreeNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
