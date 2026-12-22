using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Context.World;

namespace Rasa.Migrations.MySqlWorld
{
    /// <summary>
    /// Purgas_station_level_one writes scenario step comments ("&lt;scenario name&gt;: event N") longer
    /// than the historical mission_scenario_step.comment varchar(64). The comment is a note for
    /// people reading the rows; neither the server's rules nor the client use it. Widen it to
    /// varchar(255) before those rows are inserted on MySQL.
    /// A rollback must not shrink it and risk truncating existing comments.
    /// </summary>
    [DbContext(typeof(MySqlWorldContext))]
    [Migration("20271127000100_WidenMissionScenarioStepCommentBeforePurgasStation")]
    public class WidenMissionScenarioStepCommentBeforePurgasStation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "comment",
                table: "mission_scenario_step",
                type: "varchar(255)",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "varchar(64)")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Keep varchar(255): shrinking could truncate persisted comments.
        }
    }
}
