using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss set 3, Penumbra two: General Perry moved into Tantalus High Command (with On The Edge's marker on him) and Agent
    /// Crawford into Section Three (AbyssPenumbraTwoNpcsV1), with Pearce's Enemy Of The State (1334, AbyssEnemyOfTheStateV1),
    /// Cottman's Questioning Authority (1335, AbyssQuestioningAuthorityV1), Perry's Double Agent (1341, AbyssDoubleAgentV1, which
    /// also gives The Human Factor the rows its accept fails) and Pearce's Section Three (1515, AbyssSectionThreeV1). Data only,
    /// plain SQL (CrucibleSql).
    /// </summary>
    public partial class Abyss_penumbra_two : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssPenumbraTwoNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssEnemyOfTheStateV1.Up(migrationBuilder);
            AbyssQuestioningAuthorityV1.Up(migrationBuilder);
            AbyssDoubleAgentV1.Up(migrationBuilder);
            AbyssSectionThreeV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssSectionThreeV1.Down(migrationBuilder);
            AbyssDoubleAgentV1.Down(migrationBuilder);
            AbyssQuestioningAuthorityV1.Down(migrationBuilder);
            AbyssEnemyOfTheStateV1.Down(migrationBuilder);
            foreach (var sql in AbyssPenumbraTwoNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
