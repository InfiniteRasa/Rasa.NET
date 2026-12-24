using Microsoft.EntityFrameworkCore.Migrations;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// The override (package 2469) has just one non-empty native answer. Opening
    /// the console must not launch the missile. Only choice 1 can confirm launch.
    /// </summary>
    internal static class AbyssLaunchConfirmationV1
    {
        private const string Topic = "{\"objectiveId\":1,\"npcPackageId\":2469,\"playerFlagId\":1,\"kind\":\"Choice\",\"choices\":{\"1\":1}";
        private const string Before = Topic + "}";
        private const string After = Topic + ",\"singleAnswer\":true}";

        public static void Up(MigrationBuilder migration) => Change(migration, Before, After);
        public static void Down(MigrationBuilder migration) => Change(migration, After, Before);

        private static void Change(MigrationBuilder migration, string from, string to) =>
            migration.Sql($"UPDATE mission_scene_binding SET bindings = REPLACE(bindings, '{from}', '{to}') " +
                "WHERE mission_id = 1950 AND content_revision = 'abyss_1_16_5';");
    }
}
