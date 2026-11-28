using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// The Treeback Camp's Hunter and Hunter Lord Cromak's shields, and Tahrendra Base's Hunter's
    /// (MoreHunterShields). Data only, in plain SQL: no model of its own.
    ///
    /// Down takes off only what Up put on.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271207000000_More_hunter_shields")]
    public class More_hunter_shields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in MoreHunterShields.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in MoreHunterShields.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
