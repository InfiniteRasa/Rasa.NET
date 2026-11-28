using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using JetBrains.Annotations;

using Rasa.Context.World;
using Rasa.Services.Preloader;

namespace Rasa.Migrations.SqliteWorld
{
    /// <summary>
    /// The Lamna Armory built out (LamnaArmoryContent): its Bane garrison at levels 33 to 36, Commander
    /// Vanduahl and his Kael in their chamber from the start (Operation Overlord's switch no longer sets a
    /// personal pair down), Colonel Herring as a blue-tinted Brann, and the two Missile Launchers and the
    /// Bane Weapons Crate at the tunnel mouth outside. Data only, in plain SQL: no model of its own.
    ///
    /// Down puts back what was there: the switch's pair, Herring's uniform, the old Thrax pool's soldier.
    /// </summary>
    // ReSharper disable once InconsistentNaming
    [UsedImplicitly]
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271210000000_Lamna_armory_garrison")]
    public class Lamna_armory_garrison : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in LamnaArmoryContent.Up())
                migrationBuilder.Sql(sql);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in LamnaArmoryContent.Down())
                migrationBuilder.Sql(sql);
        }
    }
}
