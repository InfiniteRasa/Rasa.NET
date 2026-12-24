using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss set 6, Section Five: Researcher Chambers, the Berserk Thraxus Machina and Section Five's Super Soldier with their
    /// pools (AbyssSectionFiveNpcsV1), with Researcher Ackroyd's Product Recall (1338, AbyssProductRecallV1) and Prototype (1508,
    /// AbyssPrototypeV1), Researcher Chambers' Chambers Of Horror (1344, AbyssChambersOfHorrorV1) and The Penumbra Strain (1507,
    /// AbyssPenumbraStrainV1), and The Director's The Abyss Looks Into You (1345, AbyssLooksIntoYouV1). Data only, plain SQL
    /// (CrucibleSql).
    /// </summary>
    public partial class Abyss_section_five : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssSectionFiveNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssProductRecallV1.Up(migrationBuilder);
            AbyssPrototypeV1.Up(migrationBuilder);
            AbyssChambersOfHorrorV1.Up(migrationBuilder);
            AbyssPenumbraStrainV1.Up(migrationBuilder);
            AbyssLooksIntoYouV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssLooksIntoYouV1.Down(migrationBuilder);
            AbyssPenumbraStrainV1.Down(migrationBuilder);
            AbyssChambersOfHorrorV1.Down(migrationBuilder);
            AbyssPrototypeV1.Down(migrationBuilder);
            AbyssProductRecallV1.Down(migrationBuilder);
            foreach (var sql in AbyssSectionFiveNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
