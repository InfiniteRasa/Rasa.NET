using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// The Turpis Refinery's Bane at levels 34 to 36 in all three of its sections, and Commander Splain by the landing pad
    /// (TurpisRefineryContent). Data only, in plain SQL: no model of its own.
    ///
    /// Down puts the old pools' Marshes soldiers and grenadiers back, then takes out the rows.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271211000000_Turpis_refinery")]
    public class Turpis_refinery : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in TurpisRefineryContent.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in TurpisRefineryContent.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
