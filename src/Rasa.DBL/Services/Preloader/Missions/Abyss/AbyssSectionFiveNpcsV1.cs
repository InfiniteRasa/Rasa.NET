using System.Collections.Generic;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss set 6, Penumbra Section Five (map 2028 adv_arieki_torden_abyss): the rows of Product Recall (1338), Prototype (1508),
    /// Chambers Of Horror (1344), The Penumbra Strain (1507) and The Abyss Looks Into You (1345).
    ///  - 810016 Penumbra Researcher Chambers (creature, look, spawn pool; no package: she gives 1344 and 1507 by id) by Ackroyd;
    ///  - 810017 Berserk Thraxus Machina (creature, creature_stat) for 1338;
    ///  - 810018 Thraxus Machina Super Soldier, Section Five's (creature, creature_stat, spawn pool) for 1508;
    ///  - pools 810019-810023: the Berserk Thraxus Machina in Section Five's corridors and rooms.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9243 "Penumbra Researcher Chambers", 9735 "Berserk Thraxus Machina", 9734
    ///    "Thraxus Machina Super Soldier". Class 23125 Bane_Thrax_Machina (client entityclass). The Machina and the Super Soldier
    ///    are in Section Five (client texts 10943, 13958; TaRapedia Prototype; TaRapedia patch 2008-02-26 "on Abyss"; the ToO
    ///    list; YT-OL "Berserk Thraxus Machina" in Section Five's fog). Chambers is in the Special Projects area by Ackroyd
    ///    (TaRapedia Penumbra page, 0.5).
    ///  - World DB: Thraxus Machina Super Soldier - Abyss 520001 (class 24085, level 46, 5100 hit points, armor 430) in Dybukkar
    ///    Garrison (2190) "Super Soldier Incubation". It stays there (triage D1).
    ///  - Section Five's floor (navmesh 4 m grid from Ackroyd and tester rasa-server-2c's scout of 2026-12-07): the pad B
    ///    corridor (z -156..-148), a corridor north-south at x -752..-744 (z -172..-100), and two blocks of 24 m rooms with a pillar
    ///    line down their middle: north (corridor z -108..-100; the large room x -832..-808, z -96..-52; rooms at x -832..-808 and
    ///    x -792..-768 north and south of the corridor) and south (corridor z -204..-196; rooms at x -832..-808 and x -792..-768).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Chambers copies Ackroyd's row and look (a researcher), 12 m west of him in the pad corridor.
    ///  - The Berserk Machina copy the Super Soldier's row at class 23125, name 9735, level 45, 4000 hit points, armor 300 (as Robo),
    ///    with his weapon and shrapnel only (not his two blasts). Five pools of three, radius 0 (fix B: the server's ring
    ///    places), respawn 120 s; 15 Machina for 20 chips at 75 %.
    ///  - The Super Soldier: 520001's row and stats, own id, in the large north room (its far end), 35 m or more from the Machina
    ///    pools; respawn 300 s.
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copies are INSERT ... SELECT); Down takes out only these rows.
    /// </summary>
    public static class AbyssSectionFiveNpcsV1
    {
        public const uint MapContextId = AbyssMissionDataV1.MapContextId;

        public const uint Chambers = 810016, ChambersName = 9243, ChambersCopy = AbyssDybukkarNpcsV1.Ackroyd;
        public const uint Berserk = 810017, BerserkName = 9735, BerserkClass = 23125, BerserkCopy = SuperSoldierSource;
        public const uint BerserkLevel = 45, BerserkHitPoints = 4000, BerserkArmor = 300;
        public const uint BerserkWeapon = 70004, BerserkShrapnel = 68055;     // 520001's weapon and thrax_shrapnel
        public const uint SuperSoldier = 810018, SuperSoldierSource = 520001;
        public const uint NextFreeId = 810024;

        public const uint NpcRespawnTenths = AbyssDybukkarNpcsV1.NpcRespawnTenths;
        public const uint PoolMachina = 3;
        public const uint RespawnTenths = 1200;         // 120 s, as set 5's pools
        public const uint BossRespawnTenths = 3000;     // 300 s

        public static readonly (double X, double Y, double Z) ChambersAt = (-740.0, 544.5, -150.0);
        public static readonly (double X, double Y, double Z) SuperSoldierAt = (-816.0, 544.5, -56.0);

        /// <summary>The Berserk Thraxus Machina: the north corridor, north room B, south room D, the south corridor, the south long room.</summary>
        public static readonly (uint Pool, (double X, double Y, double Z) At)[] MachinaPools =
        {
            (810019, (-820.0, 544.5, -104.0)),
            (810020, (-780.0, 544.5, -118.0)),
            (810021, (-820.0, 544.5, -186.0)),
            (810022, (-780.0, 544.5, -200.0)),
            (810023, (-820.0, 544.5, -236.0))
        };

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Chambers}, 'Researcher Chambers - Abyss, Section Five', class_id, faction, level, max_hp, {ChambersName}, " +
                         $"run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {ChambersCopy};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Chambers}, slot_id, Class_id, color FROM creature_appearance WHERE id = {ChambersCopy};";
            yield return Plateau.PlateauCreatureSqlV1.Pool(Chambers, ChambersAt.X, ChambersAt.Y, ChambersAt.Z, MapContextId, Chambers, 1, 1, NpcRespawnTenths, 0);

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Berserk}, 'Berserk Thraxus Machina - Abyss, Section Five (1338)', {BerserkClass}, faction, {BerserkLevel}, " +
                         $"{BerserkHitPoints}, {BerserkName}, run_speed, walk_speed, {BerserkWeapon}, {BerserkShrapnel}, 0, 0, 0, 0, 0, 0 " +
                         $"FROM creature WHERE id = {BerserkCopy};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Berserk}, body, mind, spirit, {BerserkHitPoints}, {BerserkArmor} FROM creature_stat WHERE id = {BerserkCopy};";

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {SuperSoldier}, 'Thraxus Machina Super Soldier - Abyss, Section Five (1508)', class_id, faction, level, max_hp, " +
                         $"name_id, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {SuperSoldierSource};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {SuperSoldier}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {SuperSoldierSource};";
            yield return Plateau.PlateauCreatureSqlV1.Pool(SuperSoldier, SuperSoldierAt.X, SuperSoldierAt.Y, SuperSoldierAt.Z, MapContextId,
                SuperSoldier, 1, 1, BossRespawnTenths, 0);

            foreach (var (pool, at) in MachinaPools)
                yield return Plateau.PlateauCreatureSqlV1.Pool(pool, at.X, at.Y, at.Z, MapContextId, Berserk, PoolMachina, PoolMachina, RespawnTenths, 0);
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id IN ({string.Join(", ", Pools)});";
            yield return $"DELETE FROM creature_appearance WHERE id = {Chambers};";
            yield return $"DELETE FROM creature_stat WHERE id IN ({Berserk}, {SuperSoldier});";
            yield return $"DELETE FROM creature WHERE id IN ({string.Join(", ", Creatures)});";
        }

        public static uint[] Creatures => new[] { Chambers, Berserk, SuperSoldier };

        public static uint[] Pools
        {
            get
            {
                var pools = new List<uint> { Chambers, SuperSoldier };
                foreach (var (pool, _) in MachinaPools)
                    pools.Add(pool);
                return pools.ToArray();
            }
        }
    }
}
