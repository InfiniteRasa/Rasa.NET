using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Services.Preloader;
namespace Rasa.Migrations.SqliteWorld
{
    public partial class Thunderhead_dynamic_dropships : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadDynamicDropshipsContent.Up()) migrationBuilder.Sql(sql);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in ThunderheadDynamicDropshipsContent.Down()) migrationBuilder.Sql(sql);
        }
    }
}
