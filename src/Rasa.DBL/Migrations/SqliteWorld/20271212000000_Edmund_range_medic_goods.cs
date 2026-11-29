using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Edmund Range's medics' health and stock (EdmundRangeMedicGoods): Whiskey's and Echo's medics
    /// hard for level 50 players to kill, and the five medics selling the range's level of medical
    /// goods. Data only, in plain SQL: no model of its own.
    ///
    /// Down puts back what is still as Up left it.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271212000000_Edmund_range_medic_goods")]
    public class Edmund_range_medic_goods : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in EdmundRangeMedicGoods.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in EdmundRangeMedicGoods.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
