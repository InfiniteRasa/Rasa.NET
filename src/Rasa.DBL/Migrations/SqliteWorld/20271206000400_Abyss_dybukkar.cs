using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss set 5, Dybukkar: the Juggernaut row, Researcher Ackroyd and the Dybukkar pools (AbyssDybukkarNpcsV1), with Agent
    /// Earhardt's Giants Of The Abyss (1509, AbyssGiantsOfTheAbyssV1), Pathogen (1510, AbyssPathogenV1) and Hyper Links (1514,
    /// AbyssHyperLinksV1), and Crisis In Section Five (1342, AbyssCrisisInSectionFiveV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Abyss_dybukkar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssDybukkarNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssGiantsOfTheAbyssV1.Up(migrationBuilder);
            AbyssPathogenV1.Up(migrationBuilder);
            AbyssHyperLinksV1.Up(migrationBuilder);
            AbyssCrisisInSectionFiveV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssCrisisInSectionFiveV1.Down(migrationBuilder);
            AbyssHyperLinksV1.Down(migrationBuilder);
            AbyssPathogenV1.Down(migrationBuilder);
            AbyssGiantsOfTheAbyssV1.Down(migrationBuilder);
            foreach (var sql in AbyssDybukkarNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
