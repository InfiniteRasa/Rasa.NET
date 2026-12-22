using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Plateau;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ustor Yard's missions as Ten Ton Hammer's walkthrough has them (the user, 2026-11-28), written again as their V2
    /// classes: Interception! (1189) with its first patrol and two storage tanks where the walkthrough puts them and
    /// turned in by radio; Monkey Wrench (1188) offered by radio after it; Out of Thin Air (1190) with no requirement,
    /// its patrol by the prisoner's rock and her owner's squad mates offered it while she walks out. Down writes the V1
    /// missions again. Data only, in plain SQL: no model of its own (PlateauUstorWalkthrough).
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271208000000_Ustor_walkthrough_missions")]
    public class Ustor_walkthrough_missions : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in PlateauUstorWalkthrough.Up(migrationBuilder.ActiveProvider))
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in PlateauUstorWalkthrough.Down(migrationBuilder.ActiveProvider))
                migrationBuilder.Sql(sql);
        }
    }
}
