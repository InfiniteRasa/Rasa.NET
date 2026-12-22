using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;

namespace Rasa.Services.Preloader
{
    using Missions;
    using Missions.Plateau;

    /// <summary>
    /// Ustor Yard's Bane that Ten Ton Hammer's walkthrough of the yard meets and the server did not place (the user,
    /// 2026-11-28): Sentinels that call in reinforcements, a Juggernaut at 161, 176, 49, live Predators in the north of
    /// the yard (the client's map has only their wrecks), Stalkers, and Bane-modified Mox (Bane_Mox_Standard) where the
    /// yard had plain Plateau Mox.
    ///
    /// Read from the client: the classes (Bane_Sentinel 7344, Vehicle_Bane_Juggernaut 7722, Vehicle_Bane_Predator 3902,
    /// Bane_Mox_Standard 10854) and names (monsternamelanguage: 436 Sentinel, 7743 Class VI Predator, 432 Mox Adult; the
    /// Juggernaut Devil's Den's 10757); a Sentinel's CR_SENTINEL_SUMMON 294 is SentinelSummonAbility, "Causes a Sentinel to
    /// summon members of a creature spawn group" (Managers.CreatureSummons). TaRapedia's Photo Ops has the Plateau's
    /// Surveillance Sentinels do it too: "Once the bots see you, they usually call in a big group of Thrax".
    ///
    /// Ours (ESTIMATE):
    ///  - The Sentinel as the Plateau's Surveillance Sentinels (PlateauSurveillanceSentinelsV1: level 31, 4100, their gun),
    ///    with the call; the Plateau's five get the call in their empty second slot.
    ///  - The Juggernaut, Devil's Den's with its kit (Stalker_and_juggernaut_kits) at level 31; the Predators Devil's Den's
    ///    Class V at level 30, each row brought up as every creature row scales, x2 every 8 levels.
    ///  - The Stalkers the Plateau's own (750021, with their egg).
    ///  - The Mox the Plateau's (540016) at level 28, as the Bane's class.
    ///  - A call brings two Thrax Soldiers: the template row <see cref="Reinforcement"/>, Thrax Soldier - Plateau brought to
    ///    CreatureSummons.TemplateLevel.
    ///  - The places on the navmesh's open ground, off Out of Thin Air's way out and Interception!'s Chemical Storage; the
    ///    Juggernaut's the walkthrough's. Respawns as the yard's pools'.
    /// Plain SQL for both providers, guarded as Devil's Den's.
    /// </summary>
    public static class UstorYardBane
    {
        public const uint Ustor = PlateauUstorYardV1.MapContextId;
        public const uint Sentinel = 750301, Juggernaut = 750302, Predator = 750303, BaneMox = 750305;
        public const uint Reinforcement = 570004;       // CreatureSummons.ReinforcementTemplateId
        public const uint PlateauMox = 540016;          // Mox - Plateau, in the yard's region pools
        public static readonly uint[] MoxPools = { 540059, 540060 };

        public const uint SentinelClass = 7344, JuggernautClass = 7722, PredatorClass = 3902, BaneMoxClass = 10854;
        public const uint ThraxClass = 20757;
        public const uint Level = 30, JuggernautLevel = 31, MoxLevel = 28;

        public const uint SentinelSummonAction = 750313;
        public const uint SentinelWeapon = 750029;      // Surveillance Sentinel - Plateau weapon 1/151 (WEAPON_ATTACK_BOTS)
        public const uint PlateauStalker = 750021;      // Stalker - Plateau, level 31, with its egg (Stalker_and_juggernaut_kits)
        public static readonly uint[] SurveillanceSentinels = { 750037, 750038, 750039, 750040, 750041 };

        public static readonly DevilsDenContent.Act[] Actions =
        {
            new(750311, "Juggernaut - Ustor Yard weapon 1/180", 1, 180, 1.0, 60.0, 1500, 0, 187, 280, 1),
            new(750312, "Juggernaut - Ustor Yard mortars 244/1", 244, 1, 10.0, 60.0, 12000, 0, 374, 560, 1),
            new(SentinelSummonAction, "Sentinel summon 294/1", 294, 1, 0.0, 40.0, 30000, 0, 0, 0, 0),
            new(750314, "Juggernaut - Ustor Yard blackhole 493/1", 493, 1, 0.0, 60.0, 12000, 0, 94, 140, 6),
            new(750316, "Predator - Ustor Yard 1/85", 1, 85, 1.0, 50.0, 3000, 0, 284, 423, 6),
            new(750317, "Predator - Ustor Yard 407/1", 407, 1, 0.0, 0.0, 0, 0, 386, 578, 1),
            new(750318, "Predator - Ustor Yard 426/1", 426, 1, 1.0, 40.0, 8000, 0, 964, 1256, 1),
            new(750322, "Sentinel reinforcement thrax_kick 397/1", 397, 1, 0.5, 3.0, 10000, 333, 165, 216, 1),
            new(750323, "Sentinel reinforcement weapon 174/48", 174, 48, 0.5, 3.5, 1300, 0, 319, 481, 1),
        };

        public static readonly DevilsDenContent.Beast[] Creatures =
        {
            // The Plateau's Surveillance Sentinels' level, strength and gun (PlateauSurveillanceSentinelsV1), and the call.
            new(Sentinel, "Sentinel - Ustor Yard", SentinelClass, DevilsDenContent.TargetCategoryRow.Hostile, 31, 4100, 200, 436, 9, 5,
                SentinelWeapon, SentinelSummonAction),
            // Devil's Den's Juggernaut and its kit (Stalker_and_juggernaut_kits) at level 31.
            new(Juggernaut, "Juggernaut - Ustor Yard", JuggernautClass, DevilsDenContent.TargetCategoryRow.Hostile, JuggernautLevel, 6453, 314, 10757, 9, 5,
                750311, 750312, 750314),
            // Devil's Den's Class V Predator at level 30.
            new(Predator, "Class VI Predator - Ustor Yard", PredatorClass, DevilsDenContent.TargetCategoryRow.Hostile, Level, 4641, 240, 7743, 9, 5,
                750316, 750317, 63011, 750318),
            // The Plateau's Mox (540016) as the Bane have made it.
            new(BaneMox, "Bane Mox - Ustor Yard", BaneMoxClass, DevilsDenContent.TargetCategoryRow.Hostile, MoxLevel, 2973, 195, 432, 9, 5,
                55024, 55025),
            // The Sentinel's call, at CreatureSummons.TemplateLevel: Thrax Soldier - Plateau (531082, level 27) brought up.
            new(Reinforcement, "Thrax Soldier (Sentinel's reinforcement)", ThraxClass, DevilsDenContent.TargetCategoryRow.Hostile, 42, 7501, 459, 236, 9, 5,
                750322, 750323),
        };

        public const uint Respawn = 1200, NamedRespawn = 3000;     // tenths of a second, as the yard's pools'

        /// <summary>The pools, free before, outside the Plateau's own 750000s (PlateauPoolRespawnTenthsV1 keeps those).</summary>
        public const uint FirstPool = 770301, LastPool = 770307;

        public static readonly Vector3 JuggernautAt = new(161, 177.2f, 49);     // the walkthrough's 161, 176, 49
        public static readonly Vector3[] SentinelsAt = { new(290, 177.13f, 10), new(190, 174.11f, -100), new(330, 173.87f, 60) };
        public static readonly Vector3 PredatorsAt = new(170, 177.47f, 150);    // the north of the yard
        public static readonly Vector3[] StalkersAt = { new(60, 172.6f, -120), new(260, 165.2f, -120) };

        public static readonly DevilsDenContent.Spot[] Pools =
        {
            new(FirstPool + 0, Ustor, SentinelsAt[0], 1.0, Respawn, Sentinel),
            new(FirstPool + 1, Ustor, SentinelsAt[1], 2.5, Respawn, Sentinel),
            new(FirstPool + 2, Ustor, SentinelsAt[2], 4.0, Respawn, Sentinel),
            new(FirstPool + 3, Ustor, JuggernautAt, 3.1, NamedRespawn, Juggernaut),
            new(FirstPool + 4, Ustor, PredatorsAt, 4.7, Respawn, Predator, 2, Radius: 8),
            new(FirstPool + 5, Ustor, StalkersAt[0], 0.5, Respawn, PlateauStalker, 2, Radius: 8),
            new(FirstPool + 6, Ustor, StalkersAt[1], 1.6, Respawn, PlateauStalker),
        };

        /// <summary>The statements, one each, as MigrationBuilder.Sql takes them.</summary>
        public static IEnumerable<string> Up()
        {
            foreach (var a in Actions)
                yield return "INSERT INTO creature_action (id, description, action_id, action_arg_id, range_min, range_max, cooldown, windup, min_damage, max_damage, damage_type) " +
                    $"SELECT {a.Id}, {S(a.Description)}, {a.ActionId}, {a.ArgId}, {N(a.RangeMin)}, {N(a.RangeMax)}, {a.Cooldown}, {a.Windup}, {a.MinDamage}, {a.MaxDamage}, {a.DamageType} " +
                    $"FROM entityclass e WHERE e.id = {AnyClass} AND NOT EXISTS (SELECT 1 FROM creature_action x WHERE x.id = {a.Id});";

            foreach (var c in Creatures)
            {
                var actions = c.Actions.Concat(Enumerable.Repeat(0U, 8)).Take(8).ToArray();

                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                    "action1, action2, action3, action4, action5, action6, action7, action8) " +
                    $"SELECT {c.Id}, {S(c.Comment)}, {c.ClassId}, {(uint)c.Faction}, {c.Level}, {c.Hp}, {c.NameId}, {c.RunSpeed}, {c.WalkSpeed}, {string.Join(", ", actions)} " +
                    $"FROM entityclass e WHERE e.id = {c.ClassId} AND NOT EXISTS (SELECT 1 FROM creature x WHERE x.id = {c.Id});";

                yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                    $"SELECT {c.Id}, 15, 15, 15, {c.Hp}, {c.Armor} FROM creature c WHERE c.id = {c.Id} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {c.Id});";
            }

            foreach (var p in Pools)
                yield return "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
                    "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
                    "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
                    "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
                    $"SELECT {p.Id}, 0, 0, {p.RespawnTenths}, {N(p.At.X)}, {N(p.At.Y)}, {N(p.At.Z)}, {N(p.Rotation)}, {p.Map}, " +
                    $"{p.Creature}, {p.Count}, {p.Count}, {p.Creature2}, {p.Count2}, {p.Count2}, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, {N(p.Radius)} " +
                    $"FROM creature c WHERE c.id = {p.Creature} AND NOT EXISTS (SELECT 1 FROM spawnpool x WHERE x.id = {p.Id});";

            // The Plateau's Surveillance Sentinels call for help too (Photo Ops: "Once the bots see you, they usually call in a
            // big group of Thrax").
            foreach (var sentinel in SurveillanceSentinels)
                yield return $"UPDATE creature SET action2 = {SentinelSummonAction} WHERE id = {sentinel} AND class_id = {SentinelClass} " +
                    $"AND action2 = 0 AND EXISTS (SELECT 1 FROM creature_action a WHERE a.id = {SentinelSummonAction});";

            // The yard's Mox are the Bane's own.
            foreach (var pool in MoxPools)
                yield return $"UPDATE spawnpool SET creature_1_Id = {BaneMox} WHERE id = {pool} AND map_context_id = {Ustor} " +
                    $"AND creature_1_Id = {PlateauMox} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {BaneMox});";
        }

        public static IEnumerable<string> Down()
        {
            foreach (var pool in MoxPools)
                yield return $"UPDATE spawnpool SET creature_1_Id = {PlateauMox} WHERE id = {pool} AND creature_1_Id = {BaneMox};";

            foreach (var sentinel in SurveillanceSentinels)
                yield return $"UPDATE creature SET action2 = 0 WHERE id = {sentinel} AND action2 = {SentinelSummonAction};";

            foreach (var p in Pools)
                yield return $"DELETE FROM spawnpool WHERE id = {p.Id} AND creature_1_Id = {p.Creature};";

            foreach (var c in Creatures)
            {
                yield return $"DELETE FROM creature_stat WHERE id = {c.Id};";
                yield return $"DELETE FROM creature WHERE id = {c.Id} AND name_id = {c.NameId} " +
                    $"AND NOT EXISTS (SELECT 1 FROM spawnpool p WHERE {c.Id} IN (p.creature_1_Id, p.creature_2_Id, p.creature_3_Id, p.creature_4_Id, p.creature_5_Id, p.creature_6_Id));";
            }

            foreach (var a in Actions)
                yield return $"DELETE FROM creature_action WHERE id = {a.Id};";
        }

        /// <summary>The entity class the creature_action inserts select from (NPC_Forean_Spearman): a row that is always there.</summary>
        private const uint AnyClass = 7034;

        private static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static string N(float value) => ((double)value).ToString("R", CultureInfo.InvariantCulture);

        private static string S(string value) => InstanceMissionSql.S(value);
    }
}
