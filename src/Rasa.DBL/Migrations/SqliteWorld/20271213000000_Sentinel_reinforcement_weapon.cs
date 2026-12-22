using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// The Thrax Soldier a Sentinel calls in fires 174/46, which its skeleton animates, not 174/48
    /// (SentinelReinforcementWeapon). Data only, in plain SQL: no model of its own.
    ///
    /// Down gives it 174/48 again, if it still has 174/46.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271213000000_Sentinel_reinforcement_weapon")]
    public class Sentinel_reinforcement_weapon : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in SentinelReinforcementWeapon.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in SentinelReinforcementWeapon.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
