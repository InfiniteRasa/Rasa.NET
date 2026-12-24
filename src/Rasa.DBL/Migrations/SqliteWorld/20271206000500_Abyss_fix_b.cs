using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss fix B (AbyssFixBV1): the Linker pool 810015 and Hyper Links' marker on it off the lava bed and the Forward
    /// Camp's way to the Underground halls, to the north shelf (to-fix row 14). Data only, plain SQL.
    /// </summary>
    public partial class Abyss_fix_b : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => AbyssFixBV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => AbyssFixBV1.Down(migrationBuilder);
    }
}
