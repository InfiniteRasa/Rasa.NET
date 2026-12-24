using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Context.World;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// SQLite counterpart of the MySQL mission_scenario_step.comment widening. SQLite does not
    /// enforce varchar(64) lengths; keep the migration IDs aligned across providers.
    /// </summary>
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271127000100_WidenMissionScenarioStepCommentBeforePurgasStation")]
    public class WidenMissionScenarioStepCommentBeforePurgasStation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) { }

        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
