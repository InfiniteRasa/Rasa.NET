using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss set 2, Icarus Post to Penumbra: Administrators Alexander and Pearce and Robo new, and The Director moved into
    /// Penumbra HQ (AbyssPenumbraNpcsV1), with Private Heard's Robocrusty (1420, AbyssRobocrustyV1), The Director's The Belly Of
    /// The Beast (1319, AbyssBellyOfTheBeastV1) and Alexander's The Human Factor (1333, AbyssHumanFactorV1) and Section Two (1432,
    /// AbyssSectionTwoV1). Data only, plain SQL (CrucibleSql).
    /// </summary>
    public partial class Abyss_penumbra_one : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssPenumbraNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssRobocrustyV1.Up(migrationBuilder);
            AbyssBellyOfTheBeastV1.Up(migrationBuilder);
            AbyssHumanFactorV1.Up(migrationBuilder);
            AbyssSectionTwoV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssSectionTwoV1.Down(migrationBuilder);
            AbyssHumanFactorV1.Down(migrationBuilder);
            AbyssBellyOfTheBeastV1.Down(migrationBuilder);
            AbyssRobocrustyV1.Down(migrationBuilder);
            foreach (var sql in AbyssPenumbraNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
