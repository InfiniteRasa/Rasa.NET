using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

using Rasa.Context.World;

namespace Rasa.Migrations.MySqlWorld
{
    /// <summary>
    /// The 112 destructible objects in mission 1823 share one scene. Its JSON exceeds
    /// the 65,535-byte TEXT limit. Expand the column before the investigation seed.
    /// </summary>
    [DbContext(typeof(MySqlWorldContext))]
    [Migration("20271223000350_WidenMissionSceneBindingsBeforeGarrisonInvestigation")]
    public class WidenMissionSceneBindingsBeforeGarrisonInvestigation : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "bindings",
                table: "mission_scene_binding",
                type: "mediumtext",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text")
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Shrinking would risk truncating other stored scenes.
        }
    }
}
