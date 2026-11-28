using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// The Bane Conscription Facility's people, Bane, bosses and six missions, and the seed's Ashen Desert Bane on the map
    /// made the facility's own (ConscriptionFacilityContent). Data only, in plain SQL: no model of its own.
    ///
    /// Down takes the missions out, then the rows, and puts back the pools it changed.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271206000000_Conscription_facility")]
    public class Conscription_facility : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ConscriptionFacilityContent.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ConscriptionFacilityContent.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
