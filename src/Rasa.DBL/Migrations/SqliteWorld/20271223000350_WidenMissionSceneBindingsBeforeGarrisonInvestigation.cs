using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Context.World;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>SQLite TEXT already holds the full scene. Keep the two migration histories aligned.</summary>
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271223000350_WidenMissionSceneBindingsBeforeGarrisonInvestigation")]
    public class WidenMissionSceneBindingsBeforeGarrisonInvestigation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder) { }
        protected override void Down(MigrationBuilder migrationBuilder) { }
    }
}
