using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Plateau;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Use attacks with animation families on the actual client skeletons. Keep the
    /// shared attacks intact for other creatures. Damage and reuse times are ESTIMATES
    /// carried over from each replaced slot.
    /// </summary>
    internal static class AbyssAttackAnimationsV1
    {
        public static void Up(MigrationBuilder migration)
        {
            // Adult Granitour skeleton 14024 has 1332/1333, not the young one's 1340.
            migration.Sql(CrucibleSql.Guard(PlateauCreatureSqlV1.Action(810002,
                "Abyss Colony King adult spit 470/1", 470, 1, 1, 20, 4000, 466, 332, 550, 2)));
            // Skeleton 14008 has a close attack (1262). Slot 1 retains the ranged weapon.
            migration.Sql(CrucibleSql.Guard(PlateauCreatureSqlV1.Action(810017,
                "Abyss Berserk Machina melee 174/50", 174, 50, 0, 3, 15000, 0, 382, 777, 1)));
            // Same Brann model (7253) as the prisoner's electric attack 788103.
            migration.Sql(CrucibleSql.Guard(PlateauCreatureSqlV1.Action(810065,
                "Tampeii Brann lightning 452/1", 452, 1, 1, 30, 10000, 500, 152, 200, 13)));
            Replace(migration, true);
        }

        public static void Down(MigrationBuilder migration)
        {
            Replace(migration, false);
            void Remove(uint id, uint action, uint arg) =>
                migration.Sql($"DELETE FROM creature_action WHERE id = {id} AND action_id = {action} AND action_arg_id = {arg} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature WHERE {id} IN (action1, action2, action3, action4, action5, action6, action7, action8));");
            Remove(810002, 470, 1);
            Remove(810017, 174, 50);
            Remove(810065, 452, 1);
        }

        private static void Replace(MigrationBuilder migration, bool forward)
        {
            void Change(string ids, uint model, int slot, uint oldId, uint newId)
            {
                var (from, to) = forward ? (oldId, newId) : (newId, oldId);
                migration.Sql($"UPDATE creature SET action{slot} = {to} WHERE id IN ({ids}) " +
                    $"AND class_id = {model} AND action{slot} = {from};");
            }
            Change("810002", 25620, 2, 55049, 810002);
            Change("810017, 810029", 23125, 2, 68055, 810017);
            Change("810065, 810066, 810067", 7253, 1, 53001, 810065);
        }
    }
}
