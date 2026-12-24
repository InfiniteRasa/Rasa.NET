using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Ustor Yard's Bane as Ten Ton Hammer's walkthrough meets them (UstorYardBane): Sentinels that call in reinforcements
    /// (the Plateau's Surveillance Sentinels call too), a Juggernaut, Predators, Stalkers and Bane Mox. Data only, in plain
    /// SQL: no model of its own.
    ///
    /// Down takes them out.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271209000000_Ustor_yard_bane")]
    public class Ustor_yard_bane : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in UstorYardBane.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in UstorYardBane.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
