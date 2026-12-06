using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss fix A (AbyssFixAV1): Corporal Cottman out of the lava plane (to-fix row 11, his pool and the 1334 / 1335 markers)
    /// and 1420's Robo start off the west walk lane by Heard (to-fix row 9, the 1420 scene). Data only, plain SQL.
    /// </summary>
    public partial class Abyss_fix_a : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder) => AbyssFixAV1.Up(migrationBuilder);

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder) => AbyssFixAV1.Down(migrationBuilder);
    }
}
