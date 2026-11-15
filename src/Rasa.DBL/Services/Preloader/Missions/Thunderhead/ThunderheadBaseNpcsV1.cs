using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Rasa.Missions.Scenes;
using static Rasa.Services.Preloader.Missions.Plateau.PlateauCreatureSqlV1;

namespace Rasa.Services.Preloader.Missions.Thunderhead
{
    /// <summary>
    /// The Thunderhead set 4 creatures, Ligo Thunderhead (map 1911), for Thunderhead Base and Larai (Cleaning Crew 1570, Warped
    /// Waypoint 1571, Supply Pass 1883, Tough Translating 1882, Atta Boy 1573): Junior Officer Tonnes and Handyman Hank new (the
    /// World DB has neither), the Lashers of Brimstone Cavern and of Vashtar Pass (the World DB has no Lasher on the map),
    /// Esoobac, and the set's hostile pools. Field Sgt. Eiserloh (510044, package 2350) and Enforcer Bonree (510042, no package)
    /// are the World DB's.
    ///
    /// Id block (ThunderheadSubstationNpcsV1: 800000-800999; sets 1-3 800000-800011). Set 4 uses 800012-800028:
    ///  - 800012 Tonnes, 800013 Hank (creature, creature_appearance, creature_stat, npc_package, spawn pool);
    ///  - 800014 the Brimstone Lasher, 800015 the Vashtar Pass Lasher, 800016 Esoobac (creature, creature_stat); 800017 Esoobac's
    ///    pool;
    ///  - 800018, 800019 the Flaregasher pools (the World DB's Thunderhead Flaregasher 540029, no new creature); 800020-800022 the
    ///    Brimstone Lasher pools; 800023-800025 the Vashtar Pass Lasher pools; 800026-800028 the Atta pools (the World DB's
    ///    Thunderhead Atta Soldier 531098 and Harvester 531099).
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9757 "Junior Officer Tonnes", 9780 "Handyman Hank", 9758 "Esoobac", 9372
    ///    "Flaregasher" (540029 carries it). The client gives Tonnes and Hank no objective conversation (1570 and 1571 go by giver
    ///    and receiver): server-only packages (their ids), as Jacobs.
    ///  - Places: Tonnes "Next to me is the entrance to the Brimstone Cavern" (client 14352, 1.0), loc 616, 369, -640 (TaRapedia
    ///    Junior Officer Tonnes, 0.5; on the client's floor and the navmesh). Hank "at the Brimstone Water Treatment Facility"
    ///    (client 14492, 1.0), "my Waypoint here" (client 14357): by waypoint 87 (952.3, 392, -715.1). The Flaregashers and
    ///    Lashers "blocking the passage to the Water Treatment Facility in Brimstone Cavern" (client 14486, 14494). Esoobac
    ///    "hovering on the ramps just outside the water refinery" (TaRapedia, 0.5), a Lasher boss "purple colored"
    ///    (NOTES-mob-skins.md section 3, 0.5); in BossTitles' Thunderhead list (names 9758, 9482): his kill counts for
    ///    Thunderhead Hero with nothing else changed. The Lashers "in Vashtar Pass" (client 19453).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Tonnes and Hank copies of Captain Flynn Harris' row and look (AFS, class 3846), as Jacobs: level 45, 4500 hit points,
    ///    armour 300, friendly, standing still. Both on the client's floor and the navmesh, nothing over the head, seen from every
    ///    side (MarshesClientFloorTests.ClientSees), ReachClearance and more from every hostile pool.
    ///  - The Lashers: copies of the Crucible's Lasher (770008: class 7477 Creature_Lasher, level 40, 8470 hit points, armour
    ///    285, its action), one row per area so each mission counts its own (1570 Brimstone, 1883 Vashtar Pass). Pools of three,
    ///    radius 0, respawn 1200 tenths = 120 s (the zone's camps' own).
    ///  - Esoobac: the client's Lasher boss class 10331 (Creature_Lasher_Boss) on the Crucible's Kalamit row (770034: 12000 hit
    ///    points, armour 300, the Lasher's action), level 44 (the zone's bosses, D3); no tint (no colour value). Alone, standing
    ///    (radius 0), respawn 3000 tenths = 300 s, outside the facility, 30 m and more from Hank and the walk to him.
    ///  - The Flaregasher pools: two of 540029, radius 0, 120 s, on the way from Tonnes to Hank (the Lashers' three on it
    ///    too: the creatures the client says block the passage). Upstream's Flaregasher pool 540126 floats about 18 m over the
    ///    ground (scout 2026-11-15) and is not used; its kills still count.
    ///  - The Atta pools: three on the rise south-east of the Larai tower's foot (two of Soldiers, one of Harvesters, three
    ///    each, radius 0, 120 s), 55 m and more from the walk to the Larai lift and 60 m from the walk to the Abomination, far
    ///    from the lava pocket on the way to upstream's Atta pool 531693 (to-fix row 11) and from the lava lakes west of them.
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copies are INSERT ... SELECT); Down takes out only these rows.
    /// </summary>
    public static class ThunderheadBaseNpcsV1
    {
        public const uint MapContextId = ThunderheadMissionDataV1.MapContextId;
        public const uint HitPoints = ThunderheadSubstationNpcsV1.HitPoints, Armor = ThunderheadSubstationNpcsV1.Armor;
        public const uint Friendly = ThunderheadSubstationNpcsV1.Friendly, NpcLevel = ThunderheadSubstationNpcsV1.JacobsLevel;

        public const uint Tonnes = 800012, TonnesName = 9757, TonnesPackage = 800012;
        public const uint Hank = 800013, HankName = 9780, HankPackage = 800013;
        public const uint BrimstoneLasher = 800014, VashtarLasher = 800015;
        public const uint Esoobac = 800016, EsoobacName = 9758, EsoobacPool = 800017;
        public const uint EsoobacClass = 10331;         // Creature_Lasher_Boss
        public const uint EsoobacLevel = 44, EsoobacHitPoints = 12000, EsoobacArmor = 300;
        public const uint EsoobacRespawnTenths = 3000;  // 300 s, as Juroaz
        public const uint NextFreeId = 800029;

        /// <summary>The upstream rows used: Captain Flynn Harris (AFS look), the Crucible's Lasher and Lasher boss Kalamit.</summary>
        public const uint Harris = ThunderheadSubstationNpcsV1.Harris, CrucibleLasher = 770008, Kalamit = 770034;

        /// <summary>The World DB's Thunderhead Flaregasher (name 9372, level 41) and Atta (Soldier, level 41; Harvester, level 40).</summary>
        public const uint Flaregasher = 540029, AttaSoldier = 531098, AttaHarvester = 531099;
        public const uint PoolCount = 3, PoolRespawnTenths = 1200, PoolRadius = 0;

        /// <summary>Field Sgt. Eiserloh in Vashtar Pass and Enforcer Bonree on the Larai deck (World DB pools, creature = pool).</summary>
        public const uint Eiserloh = 510044, EiserlohPackage = 2350, Bonree = 510042;

        public static readonly (double X, double Y, double Z) TonnesAt = (616, 369.08, -640);
        public static readonly (double X, double Y, double Z) HankAt = (921, 392.2, -710);
        public static readonly (double X, double Y, double Z) EsoobacAt = (905, 383.43, -675);
        public static readonly (double X, double Y, double Z) EiserlohAt = (873, 385.62, 73);
        public static readonly (double X, double Y, double Z) BonreeAt = (-531.9000244140625, 380.45, -202.89999389648438);

        /// <summary>1571's waypoint console beside waypoint 87.</summary>
        public static readonly ScenePosition ConsoleAt = new(925.5f, 392.2f, -707.5f);
        public const double ConsoleOrientation = 0;

        public static readonly (uint Pool, (double X, double Y, double Z) At)[] FlaregasherPools =
        {
            (800018, (629.2, 365.4, -725.7)),
            (800019, (720, 367.6, -749.8))
        };

        public static readonly (uint Pool, (double X, double Y, double Z) At)[] BrimstoneLasherPools =
        {
            (800020, (666.8, 366.4, -750.5)),
            (800021, (760, 369.21, -749)),
            (800022, (805, 363.59, -760))
        };

        public static readonly (uint Pool, (double X, double Y, double Z) At)[] VashtarLasherPools =
        {
            (800023, (885.6, 420.6, 161.5)),
            (800024, (876, 421, 204.7)),
            (800025, (877.2, 435, 289.5))
        };

        public static readonly (uint Pool, uint Creature, (double X, double Y, double Z) At)[] AttaPools =
        {
            (800026, AttaSoldier, (-380, 355.7, -360)),
            (800027, AttaHarvester, (-350, 355.74, -350)),
            (800028, AttaSoldier, (-330, 348.2, -350))
        };

        public static (double X, double Y, double Z) At(uint pool) => pool switch
        {
            Tonnes => TonnesAt,
            Hank => HankAt,
            EsoobacPool => EsoobacAt,
            Eiserloh => EiserlohAt,
            Bonree => BonreeAt,
            _ => HostilePools.Single(entry => entry.Pool == pool).At
        };

        /// <summary>Every hostile pool of the set: pool, creature, centre.</summary>
        public static IEnumerable<(uint Pool, uint Creature, (double X, double Y, double Z) At)> HostilePools =>
            new[] { (EsoobacPool, Esoobac, EsoobacAt) }
                .Concat(FlaregasherPools.Select(pool => (pool.Pool, Flaregasher, pool.At)))
                .Concat(BrimstoneLasherPools.Select(pool => (pool.Pool, BrimstoneLasher, pool.At)))
                .Concat(VashtarLasherPools.Select(pool => (pool.Pool, VashtarLasher, pool.At)))
                .Concat(AttaPools);

        public static IEnumerable<string> Up()
        {
            foreach (var (id, name, package, comment) in new[]
            {
                (Tonnes, TonnesName, TonnesPackage, "Junior Officer Tonnes - Thunderhead, Brimstone Cavern (1570)"),
                (Hank, HankName, HankPackage, "Handyman Hank - Thunderhead, Brimstone Water Treatment Facility (1570, 1571)")
            })
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                             "action1, action2, action3, action4, action5, action6, action7, action8) " +
                             $"SELECT {id}, '{comment}', class_id, {Friendly}, {NpcLevel}, {HitPoints}, {name}, 0, 0, action1, action2, " +
                             $"action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {Harris};";
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                             $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {Harris};";
                yield return Stat(id, HitPoints, Armor);
                yield return $"INSERT INTO npc_package (id, package_id, comment) VALUES ({id}, {package}, '{comment.Split(" - ")[0]}');";
                var at = id == Tonnes ? TonnesAt : HankAt;
                yield return Pool(id, at.X, at.Y, at.Z, MapContextId, id, 1, 1, 20, 0);
            }

            foreach (var (id, comment) in new[]
            {
                (BrimstoneLasher, "Lasher - Thunderhead, Brimstone Cavern (1570)"),
                (VashtarLasher, "Lasher - Thunderhead, Vashtar Pass (1883)")
            })
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                             "action1, action2, action3, action4, action5, action6, action7, action8) " +
                             $"SELECT {id}, '{comment}', class_id, faction, level, max_hp, name_id, run_speed, walk_speed, action1, " +
                             $"action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {CrucibleLasher};";
                yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                             $"SELECT {id}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {CrucibleLasher};";
            }

            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Esoobac}, 'Esoobac - Thunderhead, outside the Brimstone Water Treatment Facility (1571)', {EsoobacClass}, " +
                         $"faction, {EsoobacLevel}, {EsoobacHitPoints}, {EsoobacName}, run_speed, walk_speed, action1, action2, action3, " +
                         $"action4, action5, action6, action7, action8 FROM creature WHERE id = {Kalamit};";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                         $"SELECT {Esoobac}, body, mind, spirit, {EsoobacHitPoints}, {EsoobacArmor} FROM creature_stat WHERE id = {Kalamit};";
            yield return Pool(EsoobacPool, EsoobacAt.X, EsoobacAt.Y, EsoobacAt.Z, MapContextId, Esoobac, 1, 1, EsoobacRespawnTenths, 0);

            foreach (var (pool, creature, at) in HostilePools.Where(pool => pool.Pool != EsoobacPool))
                yield return Pool(pool, at.X, at.Y, at.Z, MapContextId, creature, PoolCount, PoolCount, PoolRespawnTenths, PoolRadius);
        }

        public static IEnumerable<string> Down()
        {
            var pools = string.Join(", ", HostilePools.Select(pool => pool.Pool.ToString(CultureInfo.InvariantCulture)));
            yield return $"DELETE FROM spawnpool WHERE id IN ({pools});";
            yield return $"DELETE FROM spawnpool WHERE id IN ({Tonnes}, {Hank});";
            yield return $"DELETE FROM npc_package WHERE id IN ({Tonnes}, {Hank});";
            yield return $"DELETE FROM creature_stat WHERE id IN ({Tonnes}, {Hank}, {BrimstoneLasher}, {VashtarLasher}, {Esoobac});";
            yield return $"DELETE FROM creature_appearance WHERE id IN ({Tonnes}, {Hank});";
            yield return $"DELETE FROM creature WHERE id IN ({Tonnes}, {Hank}, {BrimstoneLasher}, {VashtarLasher}, {Esoobac});";
        }

        /// <summary>The creature ids this set adds (for the tests).</summary>
        public static uint[] Creatures => new[] { Tonnes, Hank, BrimstoneLasher, VashtarLasher, Esoobac };

        /// <summary>The pool ids this set adds (for the tests).</summary>
        public static uint[] Pools => new[] { Tonnes, Hank }.Concat(HostilePools.Select(pool => pool.Pool)).ToArray();
    }
}
