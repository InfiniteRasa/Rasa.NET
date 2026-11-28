using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace Rasa.Services.Preloader
{
    using static AliaDasNpcs;

    /// <summary>
    /// The Turpis Refinery (adv_foreas_valverde_marshes_wetlandrefinery, 1429), off the Pools, as the Tabula Rasa wiki and
    /// Ten Ton Hammer's walkthrough tell it: its Bane "level 34-36", in all three of its sections, and Commander Splain by
    /// the landing pad. Its six missions and their givers are the Pools missions' (PoolsTurpisRefineryNpcsV1 and the
    /// mission classes beside it); the holding cells and their panel are the Game's, per copy (TurpisRefinery).
    ///
    /// What the server had: nine pools of the Marshes' Bane, the Thrax soldiers and grenadiers at level 33 among them, all
    /// in the entrance hall, the west arm, the barracks and the experimentation area - none in either refinery dome,
    /// either control room, the east arm or on the way to the Far Logos, where the Toxicologist, two of Hard Core's hard
    /// drives and two of Things That Blow Up's bombs are.
    ///
    /// Here:
    ///  - The refinery's own Thrax soldier and grenadier, at level 34 with the Marshes' level 34 health and armour (its
    ///    technicians', caretakers' and shield drones'), and the Marshes soldier's and grenadier's attacks. The nine pools'
    ///    Marshes soldiers and grenadiers are these now; their technicians (Chemistry 101's samples), caretakers, hunters,
    ///    shield drones and commander are left as they are. Down puts them back.
    ///  - Eight pools more: the west control room, both refinery domes, the east arm (two), the east control room with a
    ///    Thrax Commander, the corridor to the Far Logos, and the experimentation control room with a Linker.
    ///  - Commander Splain (name 9634), "near the computer terminal" at the pad, who tells the way out.
    ///
    /// Guarded both ways: a pool whose slot was changed by hand is left as it is.
    /// </summary>
    public static class TurpisRefineryContent
    {
        public const uint Refinery = 1429;

        public const uint Soldier = 783001, Grenadier = 783002, Splain = 783003;

        /// <summary>The Marshes' rows the refinery's pools held.</summary>
        public const uint MarshesSoldier = 531045, MarshesGrenadier = 531046;

        /// <summary>The Marshes' and the Pools' rows the new pools use as they are.</summary>
        public const uint MarshesTechnician = 531047, MarshesCaretaker = 531048, MarshesCommander = 531049, MarshesShieldDrone = 531050,
            MarshesHunter = 531051, PoolsLinker = 760205;

        /// <summary>The nine pools the server had, in the refinery.</summary>
        public static readonly uint[] OldPools = { 531370, 531371, 531372, 531373, 531374, 531375, 531376, 531377, 531378 };

        public sealed record Beast(uint Id, string Comment, uint ClassId, uint Faction, uint Level, uint Hp, uint Armor, uint NameId,
            uint RunSpeed, uint WalkSpeed, params uint[] Actions);

        public static readonly Beast[] Creatures =
        {
            new(Soldier, "Thrax Soldier - Turpis Refinery", 20757, 0, 34, 5000, 240, 237, 9, 5, 53068, 53069),
            new(Grenadier, "Thrax Grenadier - Turpis Refinery", 9354, 0, 34, 5000, 240, 0, 9, 5, 53070, 53071),
            new(Splain, "Commander Splain - Turpis Refinery", SwapsetMale, 1, 36, 3000, 0, 9634, 0, 0)
        };

        public static readonly Slot[] SplainLook =
        {
            new Slot(2, OfficerBoots, OfficerBlue), new Slot(13, PistolRedshirt, 1), new Slot(14, 9784, DarkHair),
            new Slot(15, OfficerTunic, OfficerBlue), new Slot(16, OfficerLegs, OfficerBlue), new Slot(17, 24032, SkinMedium)
        };

        /// <summary>Where a player comes down from the dropship (map_link 26).</summary>
        public static readonly Vector3 Pad = new(-211.8138f, 106.7688f, -219.0292f);

        public static readonly Vector3 SplainAt = new(-205f, 108.83f, -212f);

        public const uint Respawn = 1200;

        public sealed record Spot(uint Id, string Where, double X, double Y, double Z, double Rotation, double Radius,
            params (uint Creature, uint Min, uint Max)[] Slots);

        public const uint SplainPool = 783201;

        public static readonly Spot[] Pools =
        {
            new(SplainPool, "the landing pad", SplainAt.X, SplainAt.Y, SplainAt.Z, -2.4, 0, (Splain, 1, 1)),
            new(783202, "the west control room, by Hard Drive Charlie", -270, 106.18, -60, 1.6, 6,
                (Soldier, 2, 2), (MarshesTechnician, 1, 1), (MarshesShieldDrone, 1, 1)),
            new(783203, "the west refinery dome", -287.9, 111.31, 53.67, 0, 8, (Grenadier, 2, 2), (Soldier, 1, 1), (MarshesCaretaker, 1, 1)),
            new(783204, "the east refinery dome", 104.11, 111.31, 21.68, 0, 8, (Soldier, 2, 2), (Grenadier, 1, 1), (MarshesTechnician, 1, 1)),
            new(783205, "the east arm", 60, 106.11, 0, 0, 6, (Soldier, 2, 2), (MarshesHunter, 1, 1)),
            new(783206, "the east arm's north end", 79.8, 106.11, 80.53, 3.1, 6, (Grenadier, 2, 2), (MarshesCaretaker, 1, 1)),
            new(783207, "the east control room, by Hard Drive Bravo", 96, 105.79, -88, -1.6, 6,
                (Soldier, 2, 2), (MarshesTechnician, 1, 1), (MarshesCommander, 1, 1)),
            new(783208, "the corridor to the Far Logos", -25, 109.39, -224, 1.6, 4, (Soldier, 2, 2), (MarshesShieldDrone, 1, 1)),
            new(783209, "the experimentation control room", -108, 98.36, 176, 1.6, 4, (MarshesTechnician, 1, 1), (PoolsLinker, 1, 1))
        };

        private static readonly (uint From, uint To)[] Swaps = { (MarshesSoldier, Soldier), (MarshesGrenadier, Grenadier) };

        public static IEnumerable<string> Up()
        {
            foreach (var c in Creatures)
            {
                var actions = c.Actions.Concat(Enumerable.Repeat(0U, 8)).Take(8).ToArray();
                var actionsThere = string.Concat(c.Actions.Select(id => $" AND EXISTS (SELECT 1 FROM creature_action a WHERE a.id = {id})"));

                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                    "action1, action2, action3, action4, action5, action6, action7, action8) " +
                    $"SELECT {c.Id}, {S(c.Comment)}, {c.ClassId}, {c.Faction}, {c.Level}, {c.Hp}, {c.NameId}, {c.RunSpeed}, {c.WalkSpeed}, {string.Join(", ", actions)} " +
                    $"FROM entityclass e WHERE e.id = {c.ClassId}{actionsThere} AND NOT EXISTS (SELECT 1 FROM creature x WHERE x.id = {c.Id});";

                yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                    $"SELECT {c.Id}, 15, 15, 15, {c.Hp}, {c.Armor} FROM creature c WHERE c.id = {c.Id} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {c.Id});";
            }

            foreach (var sql in Change(Splain, new Slot[0], SplainLook))
                yield return sql;

            foreach (var p in Pools)
                yield return SpawnPool(p);

            foreach (var (from, to) in Swaps)
                foreach (var sql in Swap(from, to))
                    yield return sql;
        }

        public static IEnumerable<string> Down()
        {
            foreach (var (from, to) in Swaps)
                foreach (var sql in Swap(to, from))
                    yield return sql;

            foreach (var p in Pools)
                yield return $"DELETE FROM spawnpool WHERE id = {p.Id} AND map_context_id = {Refinery} AND creature_1_Id = {p.Slots[0].Creature};";

            yield return $"DELETE FROM creature_appearance WHERE id = {Splain};";

            foreach (var c in Creatures)
            {
                yield return $"DELETE FROM creature_stat WHERE id = {c.Id};";
                yield return $"DELETE FROM creature WHERE id = {c.Id} AND name_id = {c.NameId} " +
                    $"AND NOT EXISTS (SELECT 1 FROM spawnpool p WHERE {c.Id} IN (p.creature_1_Id, p.creature_2_Id, p.creature_3_Id, p.creature_4_Id, p.creature_5_Id, p.creature_6_Id));";
            }
        }

        /// <summary>Each of the old pools' slots that holds <paramref name="from"/> holds <paramref name="to"/>, if that row is there.</summary>
        private static IEnumerable<string> Swap(uint from, uint to)
        {
            for (var slot = 1; slot <= 6; slot++)
                yield return $"UPDATE spawnpool SET creature_{slot}_Id = {to} WHERE map_context_id = {Refinery} " +
                    $"AND id IN ({string.Join(", ", OldPools)}) AND creature_{slot}_Id = {from} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {to});";
        }

        private static string SpawnPool(Spot p)
        {
            var slots = p.Slots.Concat(Enumerable.Repeat((Creature: 0U, Min: 0U, Max: 0U), 6)).Take(6).ToArray();
            var there = string.Concat(p.Slots.Skip(1).Select(s => $" AND EXISTS (SELECT 1 FROM creature x WHERE x.id = {s.Creature})"));

            return "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
                "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
                "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
                "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
                $"SELECT {p.Id}, 0, 0, {(p.Id == SplainPool ? 20 : Respawn)}, {N(p.X)}, {N(p.Y)}, {N(p.Z)}, {N(p.Rotation)}, {Refinery}, " +
                string.Join(", ", slots.Select(s => $"{s.Creature}, {s.Min}, {s.Max}")) + $", {N(p.Radius)} " +
                $"FROM creature c WHERE c.id = {p.Slots[0].Creature}{there} AND NOT EXISTS (SELECT 1 FROM spawnpool x WHERE x.id = {p.Id});";
        }
    }
}
