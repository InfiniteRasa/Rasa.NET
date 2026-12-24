using Microsoft.EntityFrameworkCore.Infrastructure;
using Rasa.Context.World;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Services.Preloader;
namespace Rasa.Migrations.SqliteWorld
{
    [DbContext(typeof(SqliteWorldContext))]
    [Migration("20271224000300_Abyss_dynamic_dropships")]
    public class Abyss_dynamic_dropships : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssDynamicDropshipsContent.Up()) migrationBuilder.Sql(sql);
        }
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var sql in AbyssDynamicDropshipsContent.Down()) migrationBuilder.Sql(sql);
        }
    }
}
