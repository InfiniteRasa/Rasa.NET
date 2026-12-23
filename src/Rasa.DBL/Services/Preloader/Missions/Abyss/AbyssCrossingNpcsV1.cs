using System;
using System.Collections.Generic;
using Rasa.Services.Preloader.Missions.Plateau;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Set 7. Client creaturenamelanguage gives Carr (9225), Bester (9716) and Beam Manta Soarer (8027).
    /// The client places Joss in the Tantalus tavern, Maxwell at Tantalus, Carr and Bester at Charon
    /// and Granger at Brimstone Falls. The World already supplies Joss, Maxwell and Granger (package 1749).
    ///
    /// ESTIMATE (0.3). The Pitchfork's floor is above the tavern region's lower edge. Joss and Maxwell
    /// leave the waypoint for that floor. Granger moves from an isolated 68 m² ledge to the approach
    /// from Styx. Carr and Bester use the looks of Sergeant Hayes and Professor Whitney. The Mantas
    /// use the level 44 Soarer's stats and attacks in the two clearings walked outside Tantalus.
    /// </summary>
    public static class AbyssCrossingNpcsV1
    {
        private const uint Map = AbyssMissionDataV1.MapContextId;
        public const uint Joss = 510053, Maxwell = 510050, Granger = 510058, GrangerPackage = 1749;
        public const uint Carr = 810024, Bester = 810025, Manta = 810026, NorthPool = 810027, SouthPool = 810028;
        public const uint Patrol = 810029, NextFreeId = 810030;

        public static readonly (double X, double Y, double Z) JossAt = (-316, 537.90, -44);
        public static readonly (double X, double Y, double Z) MaxwellAt = (-314, 538.00, -40);
        public static readonly (double X, double Y, double Z) CarrAt = (-2, 534.12, -157);
        public static readonly (double X, double Y, double Z) BesterAt = (-14, 534.12, -157);
        public static readonly (double X, double Y, double Z) GrangerAt = (-158, 552.00, 582);
        public static readonly (double X, double Y, double Z) NorthAt = (-345, 532.4, -80);
        public static readonly (double X, double Y, double Z) SouthAt = (-330, 532.3, -200);

        private static readonly (double X, double Y, double Z) JossBefore = (-438.6000061035156, 532.03, -137.1999969482422);
        private static readonly (double X, double Y, double Z) MaxwellBefore = (-434.20001220703125, 532.03, -137.1999969482422);
        private static readonly (double X, double Y, double Z) GrangerBefore = (-156.6999969482422, 574.73, 614.2000122070312);

        public static uint[] Moved => new[] { Joss, Maxwell, Granger };

        public static IEnumerable<string> Up()
        {
            yield return Move(Joss, JossBefore, JossAt);
            yield return Move(Maxwell, MaxwellBefore, MaxwellAt);
            yield return Move(Granger, GrangerBefore, GrangerAt);
            foreach (var (id, name, comment, source, at) in new[]
            {
                (Carr, 9225U, "Sergeant Carr - Abyss, Charon", AbyssPenumbraThreeNpcsV1.Hayes, CarrAt),
                (Bester, 9716U, "Science Officer Bester - Abyss, Charon", AbyssIcarusNpcsV1.Whitney, BesterAt)
            })
            {
                yield return Copy(id, name, comment, source);
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                             $"SELECT {id}, slot_id, Class_id, color FROM creature_appearance WHERE id = {source};";
                yield return PlateauCreatureSqlV1.Pool(id, at.X, at.Y, at.Z, Map, id, 1, 1, AbyssIcarusNpcsV1.NpcRespawnTenths, 0);
            }

            const uint soarer = 678030;
            yield return Copy(Manta, 8027, "Beam Manta Soarer - Abyss, Tantalus", soarer);
            yield return CopyStats(Manta, soarer);
            // A separate patrol prevents the rescue from rolling Section Five's Product Recall drops.
            yield return Copy(Patrol, AbyssSectionFiveNpcsV1.BerserkName, "Berserk Thraxus Machina - Abyss, Brimstone Falls", AbyssSectionFiveNpcsV1.Berserk);
            yield return CopyStats(Patrol, AbyssSectionFiveNpcsV1.Berserk);
            // As in set 5, use the fixed rings. A radius samples entire navmesh polygons, including
            // ground beyond the two clearings and the nearby lava-free paths.
            foreach (var (id, at) in new[] { (NorthPool, NorthAt), (SouthPool, SouthAt) })
                yield return PlateauCreatureSqlV1.Pool(id, at.X, at.Y, at.Z, Map, Manta, 3, 3, 450, 0);
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id IN ({Carr}, {Bester}, {NorthPool}, {SouthPool});";
            yield return $"DELETE FROM creature_appearance WHERE id IN ({Carr}, {Bester});";
            yield return $"DELETE FROM creature_stat WHERE id IN ({Manta}, {Patrol});";
            yield return $"DELETE FROM creature WHERE id IN ({Carr}, {Bester}, {Manta}, {Patrol});";
            yield return Move(Granger, GrangerAt, GrangerBefore);
            yield return Move(Maxwell, MaxwellAt, MaxwellBefore);
            yield return Move(Joss, JossAt, JossBefore);
        }

        private static string CopyStats(uint id, uint source) =>
            "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
            $"SELECT {id}, body, mind, spirit, health, armor FROM creature_stat WHERE id = {source};";

        private static string Copy(uint id, uint name, string comment, uint source) =>
            "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
            "action1, action2, action3, action4, action5, action6, action7, action8) " +
            $"SELECT {id}, '{comment}', class_id, faction, level, max_hp, {name}, run_speed, walk_speed, " +
            $"action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {source};";

        // A later hand placement must survive both a replay and a rollback.
        private static string Move(uint pool, (double X, double Y, double Z) from, (double X, double Y, double Z) to) =>
            FormattableString.Invariant($"UPDATE spawnpool SET pos_x = {to.X:R}, pos_y = {to.Y:R}, pos_z = {to.Z:R} ") +
            $"WHERE id = {pool} AND map_context_id = {Map} AND creature_1_Id = {pool} " +
            FormattableString.Invariant($"AND ABS(pos_x - {from.X:R}) < 0.01 AND ABS(pos_y - {from.Y:R}) < 0.01 AND ABS(pos_z - {from.Z:R}) < 0.01;");
    }
}
