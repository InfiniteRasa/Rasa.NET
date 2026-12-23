using System.Collections.Generic;
using System.Linq;
using Microsoft.EntityFrameworkCore.Migrations;
using Rasa.Missions.Scenes;
using Rasa.Services.Preloader.Missions.Crucible;
using Rasa.Services.Preloader.Missions.Plateau;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// The actors of a single migration. Keep the list of owned rows with their placements so
    /// rollback removes exactly those rows, even in a World with unrelated later additions.
    /// A creature with no pool is spawned by its mission or by a combat action.
    /// </summary>
    internal sealed class AbyssEncounterV1
    {
        private readonly uint _map;

        internal AbyssEncounterV1(uint map) => _map = map;

        internal record Contact(uint Id, string Name, uint NameId, uint Model, ScenePosition At, uint Package = 0);
        internal record Enemy(uint Id, string Name, uint NameId, uint Class, uint Level, uint Health, uint Armor,
            uint Primary, uint Secondary = 0, uint Third = 0, uint Appearance = 0);
        internal record Group(uint Pool, uint Creature, ScenePosition At, uint Count = 1, uint Seconds = 45);

        internal List<Contact> Contacts { get; } = new();
        internal List<Enemy> Enemies { get; } = new();
        internal List<Group> Groups { get; } = new();

        public void Up(MigrationBuilder migration)
        {
            void Write(string sql) => migration.Sql(CrucibleSql.Guard(sql));
            void Dress(uint id, uint source) =>
                Write("INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                      $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {source};");
            foreach (var (id, name, nameId, model, at, package) in Contacts)
            {
                var comment = name.Replace("'", "''");
                Write("INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                      "action1, action2, action3, action4, action5, action6, action7, action8) " +
                      $"SELECT {id}, '{comment}', class_id, 1, level, max_hp, {nameId}, run_speed, walk_speed, " +
                      $"0, 0, 0, 0, 0, 0, 0, 0 FROM creature WHERE id = {model};");
                Dress(id, model);
                if (package != 0)
                    Write($"INSERT INTO npc_package (id, package_id, comment) VALUES ({id}, {package}, '{comment}');");
                if (at != null)
                    Write(PlateauCreatureSqlV1.Pool(id, at.X, at.Y, at.Z, _map, id, 1, 1, AbyssIcarusNpcsV1.NpcRespawnTenths, 0));
            }
            foreach (var enemy in Enemies)
            {
                Write(PlateauCreatureSqlV1.Creature(enemy.Id, enemy.Name.Replace("'", "''"), enemy.Class, enemy.Level,
                    enemy.Health, enemy.NameId, enemy.Primary, enemy.Secondary, enemy.Third));
                Write(PlateauCreatureSqlV1.Stat(enemy.Id, enemy.Health, enemy.Armor));
                if (enemy.Appearance != 0)
                    Dress(enemy.Id, enemy.Appearance);
            }
            foreach (var (pool, creature, at, count, seconds) in Groups)
                Write(PlateauCreatureSqlV1.PoolSeconds(pool, at.X, at.Y, at.Z, _map, creature, count, count, seconds, 0));
        }

        public void Down(MigrationBuilder migration)
        {
            void Delete(string table, IEnumerable<uint> ids)
            {
                var keys = ids.ToArray();
                if (keys.Length > 0)
                    migration.Sql($"DELETE FROM {table} WHERE id IN ({string.Join(", ", keys)});");
            }
            var contacts = Contacts.Select(c => c.Id);
            var enemies = Enemies.Select(e => e.Id);
            Delete("spawnpool", Groups.Select(g => g.Pool).Concat(Contacts.Where(c => c.At != null).Select(c => c.Id)));
            Delete("npc_package", Contacts.Where(c => c.Package != 0).Select(c => c.Id));
            Delete("creature_appearance", contacts.Concat(Enemies.Where(e => e.Appearance != 0).Select(e => e.Id)));
            Delete("creature_stat", enemies);
            Delete("creature", contacts.Concat(enemies));
        }
    }
}
