using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader.Missions.Pools;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// The Retread Caves' second pass (PoolsRetreadCavesV2): the Mox and the Mad Bomber in the caves the guides
    /// name, the rest of the Retread Camp, the Mox Lair's Thorium and Actinium Miasmas and the Mad Bomber's mines.
    /// Data only, in plain SQL: no model of its own.
    ///
    /// Each change is made only where the row is still as it was; Down puts back only what is still as Up left it.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271210000000_Retread_caves_v2")]
    public class Retread_caves_v2 : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in PoolsRetreadCavesV2.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in PoolsRetreadCavesV2.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
