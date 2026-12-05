using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Services.Preloader.Missions.Abyss;
using Rasa.Services.Preloader.Missions.Crucible;

#nullable disable

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// Abyss set 1, Icarus Post and the Abyssal Shelf: Lieutenant Walters, the Granitour Colony King and Mustang Sally new, and
    /// Private Heard and Xenobiologist Stanzler moved to Icarus Post (AbyssIcarusNpcsV1), with Walters' On The Edge (1332,
    /// AbyssOnTheEdgeV1), Stanzler's Stingers (1436, AbyssStingersV1) and The Scorpion King (1439, AbyssScorpionKingV1) and
    /// Professor Whitney's Archaeologicus Interruptus (1915, AbyssArchaeologicusInterruptusV1). Data only, plain SQL
    /// (CrucibleSql).
    /// </summary>
    public partial class Abyss_icarus_post : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssIcarusNpcsV1.Up())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
            AbyssOnTheEdgeV1.Up(migrationBuilder);
            AbyssStingersV1.Up(migrationBuilder);
            AbyssScorpionKingV1.Up(migrationBuilder);
            AbyssArchaeologicusInterruptusV1.Up(migrationBuilder);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            AbyssArchaeologicusInterruptusV1.Down(migrationBuilder);
            AbyssScorpionKingV1.Down(migrationBuilder);
            AbyssStingersV1.Down(migrationBuilder);
            AbyssOnTheEdgeV1.Down(migrationBuilder);
            foreach (var sql in AbyssIcarusNpcsV1.Down())
                migrationBuilder.Sql(CrucibleSql.Guard(sql));
        }
    }
}
