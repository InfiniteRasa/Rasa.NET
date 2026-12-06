using System.Collections.Generic;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss set 5, Dybukkar (map 2028 adv_arieki_torden_abyss): the rows of Giants Of The Abyss (1509), Pathogen (1510), Hyper
    /// Links (1514) and Crisis In Section Five (1342).
    ///  - 810011 Bane Juggernaut (creature, creature_stat) for 1509;
    ///  - 810012 Penumbra Researcher Ackroyd (creature, look, spawn pool, package 1355) at Section Five;
    ///  - pools 810013, 810014: the Bane in Dybukkar Underground's two halls (a Juggernaut and three Amoeboids each);
    ///  - pool 810015: six Linkers in Dybukkar Cavern.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9242 "Penumbra Researcher Ackroyd", 10757 "Juggernaut Aggressor". Package
    ///    (client objectiveconversation): 1342,4 Ackroyd 1355. Ackroyd waits "on the other side" of the Section Five
    ///    teleporter (client text 13832, The Director). The Juggernauts, Amoeboids and Linkers are "near Dybukkar Garrison"
    ///    (client texts 13471, 13748, 13803), shown as Dybukkar Underground on the map (TaRapedia walkthroughs, 0.5).
    ///  - World DB: Amoeboid Sleaze - Abyss 540033 (level 42, one pool at Charon), Linker Grand Master - Abyss 531007 (level 42,
    ///    in the Thrax pools 531004 and 531007), Juggernaut - Crucible 770041 (class 7722, level 42, 16700 hit points).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - The Juggernaut copies 770041's row and stats at level 45, with the name 10757 (the client has no "Bane Juggernaut"
    ///    name). Amoeboids and Linkers are the World DB's Abyss rows (no new creature).
    ///  - Ackroyd copies Professor Whitney's row and look (a researcher, friendly), his pool of one as upstream's NPCs.
    ///  - Places: the halls of the Bane complex in Dybukkar Underground, west (394.4, 503.62, 282.0) and east (508.0, 503.62,
    ///    281.7), each about 290 m2, client-walked with no Fire hit (tester scout of 2026-12-06): Bane vehicles and conscripts in
    ///    a Bane complex. The Linkers (Thrax) in Dybukkar Cavern on lava-free floor, area A's south part (224, 541.3, 345): a
    ///    16 m square client-walked with no Fire hit and no attack (tester 2026-12-06). One pool, not two: the other cavern
    ///    spots ((120, 353), (112, 321), (112, 257)) lie in or behind the reach of upstream's Thrax pool 531002, and the client
    ///    exited twice at (112, 321) (tester 2026-12-06). Counts, radius and respawn: no source.
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copies are INSERT ... SELECT); Down takes out only these rows.
    /// </summary>
    public static class AbyssDybukkarNpcsV1
    {
        public const uint MapContextId = AbyssMissionDataV1.MapContextId;

        public const uint Juggernaut = 810011, JuggernautName = 10757, JuggernautCopy = 770041;
        public const uint JuggernautLevel = 45, JuggernautHitPoints = 16700, JuggernautArmor = 300;

        public const uint Ackroyd = 810012, AckroydName = 9242, AckroydPackage = 1355, AckroydCopy = AbyssIcarusNpcsV1.Whitney;
        public const uint NpcRespawnTenths = 20;

        public const uint Amoeboid = 540033;    // Amoeboid Sleaze - Abyss (World DB)
        public const uint Linker = 531007;      // Linker Grand Master - Abyss (World DB)

        public const uint WestHall = 810013, EastHall = 810014, LinkersSouth = 810015;
        public const uint NextFreeId = 810016;

        public const uint HallJuggernauts = 1, HallAmoeboids = 3, PoolLinkers = 6;
        public const uint HallRadius = 6, LinkerRadius = 8;
        public const uint RespawnTenths = 1200;  // 120 s, as the World DB's Abyss Amoeboid and Crucible Juggernaut pools

        public static readonly (double X, double Y, double Z) AckroydAt = (-728.0, 544.5, -152.0);

        public static readonly (uint Pool, (double X, double Y, double Z) At)[] Halls =
        {
            (WestHall, (394.4, 503.62, 282.0)),
            (EastHall, (508.0, 503.62, 281.7))
        };

        public static readonly (uint Pool, (double X, double Y, double Z) At)[] LinkerPools =
        {
            (LinkersSouth, (224.0, 541.3, 345.0))
        };

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Juggernaut}, 'Juggernaut - Abyss, Dybukkar Underground (1509)', class_id, faction, {JuggernautLevel}, " +
                         $"{JuggernautHitPoints}, {JuggernautName}, run_speed, walk_speed, action1, action2, action3, action4, action5, " +
                         $"action6, action7, action8 FROM creature WHERE id = {JuggernautCopy};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Juggernaut}, body, mind, spirit, {JuggernautHitPoints}, {JuggernautArmor} FROM creature_stat WHERE id = {JuggernautCopy};";

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Ackroyd}, 'Researcher Ackroyd - Abyss, Section Five', class_id, faction, level, max_hp, {AckroydName}, " +
                         $"run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {AckroydCopy};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Ackroyd}, slot_id, Class_id, color FROM creature_appearance WHERE id = {AckroydCopy};";
            yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({Ackroyd}, {AckroydPackage}, 'Researcher Ackroyd - Abyss, Section Five');";
            yield return Plateau.PlateauCreatureSqlV1.Pool(Ackroyd, AckroydAt.X, AckroydAt.Y, AckroydAt.Z, MapContextId, Ackroyd, 1, 1, NpcRespawnTenths, 0);

            foreach (var (pool, at) in Halls)
                yield return HallPool(pool, at);
            foreach (var (pool, at) in LinkerPools)
                yield return Plateau.PlateauCreatureSqlV1.Pool(pool, at.X, at.Y, at.Z, MapContextId, Linker, PoolLinkers, PoolLinkers, RespawnTenths, LinkerRadius);
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id IN ({Ackroyd}, {WestHall}, {EastHall}, {LinkersSouth});";
            yield return $"DELETE FROM npc_package WHERE id = {Ackroyd};";
            yield return $"DELETE FROM creature_appearance WHERE id = {Ackroyd};";
            yield return $"DELETE FROM creature_stat WHERE id = {Juggernaut};";
            yield return $"DELETE FROM creature WHERE id IN ({Juggernaut}, {Ackroyd});";
        }

        public static uint[] Creatures => new[] { Juggernaut, Ackroyd };

        public static uint[] Pools => new[] { Ackroyd, WestHall, EastHall, LinkersSouth };

        /// <summary>A hall's Bane: one Juggernaut and three Amoeboids in one pool.</summary>
        private static string HallPool(uint pool, (double X, double Y, double Z) at) =>
            "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
            "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
            "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
            "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
            $"VALUES ({pool}, 0, 0, {RespawnTenths}, {F(at.X)}, {F(at.Y)}, {F(at.Z)}, 0, {MapContextId}, " +
            $"{Juggernaut}, {HallJuggernauts}, {HallJuggernauts}, {Amoeboid}, {HallAmoeboids}, {HallAmoeboids}, " +
            $"0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, {HallRadius});";

        private static string F(double value) => Plateau.PlateauCreatureSqlV1.F(value);
    }
}
