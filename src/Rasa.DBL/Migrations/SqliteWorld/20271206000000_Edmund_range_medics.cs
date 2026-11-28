using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Edmund Range's medics (EdmundRangeMedics): the range's own names on the four hospital
    /// medics, Whiskey's and Echo's linked to their points as the holder's to keep and the other
    /// team's to kill, and Medical Supplier Oshiro in the staging area. Data only, in plain SQL:
    /// no model of its own.
    ///
    /// Down puts back what is still as Up left it, and takes Oshiro out.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271206000000_Edmund_range_medics")]
    public class Edmund_range_medics : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in EdmundRangeMedics.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in EdmundRangeMedics.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
