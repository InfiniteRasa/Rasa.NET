using System.Collections.Generic;
using System.Globalization;

namespace Rasa.Services.Preloader.Missions.Abyss
{
    /// <summary>
    /// Abyss set 1, Icarus Post and the Abyssal Shelf (map 2028 adv_arieki_torden_abyss): the rows of On The Edge (1332), Stingers
    /// (1436), The Scorpion King (1439) and Archaeologicus Interruptus (1915).
    ///  - 810001 Lieutenant Walters (creature, look, spawn pool; no package: he gives 1332 by id);
    ///  - Private Heard (510056) and Xenobiologist Stanzler (510061) moved from the wormhole (168, -555) to Icarus Post;
    ///  - 810002 the Granitour Colony King, 810003 his pool; 810004 Mustang Sally, 810005 her pool.
    ///
    /// Sourced:
    ///  - Names (client creaturenamelanguage, 1.0): 9227 "Lieutenant Walters", 9850 "Granitour Colony King", 10437 "Mustang
    ///    Sally". Packages (client objectiveconversation): 1332,1 General Perry 1364 (World DB 510052 has it), 1439,2 Stanzler
    ///    1706 (510061 has it).
    ///  - Places (TaRapedia NPC pages, research group 1): Walters (-28.2, 535.8, -547.7), Heard (-30.8, 535.8, -542.1), Stanzler
    ///    (-6.0, 535.8, -545.0), all at Icarus Post (the 1332, 1436, 1439 texts: "Icarus Outpost"). Upstream had Heard and
    ///    Stanzler at the Icarus wormhole (168, -555), 200 m east of the post (NOTES-upstream-bugs, triage D5).
    ///  - The Colony King: the client's 1439 offer "a secluded area, close to a geothermal heat source ... in the tunnels, north
    ///    of Devil's Cauldron"; Ellatha forum (AR) "(215, -438)" in Ellatha's form (research group 2: Ellatha's Abyss z is 79 off
    ///    the World DB's, so (215, -359)). Mustang Sally: the client's 1915 texts "near the Eloh Obelisks on the Abyssal Shelf",
    ///    the obelisk statics (-341, 523, -535) and (-354, 523, -535) (client .map, research client notes).
    ///
    /// Reconstructed (ESTIMATE, confidence 0.3):
    ///  - Walters copies Heard's row (AFS class 3846, faction, level, look) with his name; a pool of one, as upstream's NPCs
    ///    (20 tenths, radius 0).
    ///  - Classes (client entityclass names, the choice ours, as Ashen's Wendy and Trudy): the Colony King 25620
    ///    Creature_Granitour_Adult_Boss with the Abyss Granitour 540031's actions; Mustang Sally 10317 Creature_Beam_Manta_Boss
    ///    with the Beam Manta boss Plains Devil Lord's (520049). Both on the Abyss boss row's level, hit points and armour
    ///    (520001 Thraxus Machina Super Soldier: L46, 5100, 430). Each a pool of one, radius 0, 50 s respawn (the boss pools'
    ///    500 tenths, as Ashen).
    ///  - The Colony King at (183.4, 549.51, -348.1): in the east-west tunnel the navmesh holds near the Ellatha point (the probe of
    ///    2026-12-05: a 15 m wide floor of the Cauldron's walk region 687, z -357..-345), at the east end of the stretch a player
    ///    reaches on the client floor from the Cauldron (the floor east of it, to the Ellatha point, is not reached).
    ///  - Mustang Sally at (-319.4, 524.9, -531): the navmesh floor 22 m east of the first obelisk (walk region 226, Icarus');
    ///    210 m from the nearest hostile pool.
    ///  - The Granitour 540031 keeps name 0 (triage D11 changed: the client has no name for a Granitour, as Ashen's 790373).
    ///
    /// Plain SQL, valid on SQLite and MySQL (the copies are INSERT ... SELECT); Down takes out only these rows and puts Heard
    /// and Stanzler back where upstream had them.
    /// </summary>
    public static class AbyssIcarusNpcsV1
    {
        public const uint MapContextId = AbyssMissionDataV1.MapContextId;

        public const uint Perry = 510052, PerryPackage = 1364;
        public const uint Heard = 510056, HeardPackage = 1375;
        public const uint Whitney = 510057;
        public const uint Stanzler = 510061, StanzlerPackage = 1706;
        public const uint Granitour = 540031;

        public const uint Walters = 810001, WaltersName = 9227, WaltersCopy = Heard;
        public const uint ColonyKing = 810002, ColonyKingName = 9850, ColonyKingClass = 25620, ColonyKingCopy = Granitour, ColonyKingPool = 810003;
        public const uint MustangSally = 810004, MustangSallyName = 10437, MustangSallyClass = 10317, MustangSallyCopy = 520049, MustangSallyPool = 810005;
        public const uint BossLevel = 46, BossHitPoints = 5100, BossArmor = 430, BossRespawnTenths = 500;
        public const uint NpcRespawnTenths = 20;
        public const uint NextFreeId = 810006;

        public static readonly (double X, double Y, double Z) PerryAt = (-434.20001220703125, 532.03, -132.8000030517578);
        public static readonly (double X, double Y, double Z) WhitneyAt = (-0.5, 535.87, -535.0999755859375);
        public static readonly (double X, double Y, double Z) WaltersAt = (-28.2, 535.96, -547.7);
        public static readonly (double X, double Y, double Z) HeardBefore = (168.60000610351562, 541.97, -555.2000122070312);
        public static readonly (double X, double Y, double Z) HeardAt = (-30.8, 535.96, -542.1);
        public static readonly (double X, double Y, double Z) StanzlerBefore = (164.89999389648438, 542.280029296875, -555.2000122070312);
        public static readonly (double X, double Y, double Z) StanzlerAt = (-6.0, 535.9, -545.0);
        public static readonly (double X, double Y, double Z) ColonyKingAt = (183.4, 549.51, -348.1);
        public static readonly (double X, double Y, double Z) MustangSallyAt = (-319.4, 524.9, -531);

        /// <summary>The Abyss Granitour pools of the Devil's Cauldron (upstream's 540152, 540153; 540154 stands on a 68 m2 navmesh island, day-one scan).</summary>
        public static readonly (uint Pool, (double X, double Y, double Z) At)[] CauldronGranitours =
        {
            (540152, (-27.700000762939453, 535.9000244140625, -353.3999938964844)),
            (540153, (46.20000076293945, 535.9000244140625, -400.20001220703125))
        };

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                         "action1, action2, action3, action4, action5, action6, action7, action8) " +
                         $"SELECT {Walters}, 'Lieutenant Walters - Abyss, Icarus Post (1332)', class_id, faction, level, max_hp, " +
                         $"{WaltersName}, run_speed, walk_speed, action1, action2, action3, action4, action5, action6, action7, action8 " +
                         $"FROM creature WHERE id = {WaltersCopy};";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                         $"SELECT {Walters}, slot_id, Class_id, color FROM creature_appearance WHERE id = {WaltersCopy};";
            yield return Pool(Walters, WaltersAt, Walters, NpcRespawnTenths);

            yield return Boss(ColonyKing, "Granitour Colony King - Abyss, east of Devil's Cauldron (1439)", ColonyKingCopy, ColonyKingClass, ColonyKingName);
            yield return BossStat(ColonyKing, ColonyKingCopy);
            yield return Pool(ColonyKingPool, ColonyKingAt, ColonyKing, BossRespawnTenths);
            yield return Boss(MustangSally, "Mustang Sally - Abyss, Abyssal Shelf obelisks (1915)", MustangSallyCopy, MustangSallyClass, MustangSallyName);
            yield return BossStat(MustangSally, MustangSallyCopy);
            yield return Pool(MustangSallyPool, MustangSallyAt, MustangSally, BossRespawnTenths);

            yield return Place(Heard, HeardAt) + At(HeardBefore);
            yield return Place(Stanzler, StanzlerAt) + At(StanzlerBefore);
        }

        public static IEnumerable<string> Down()
        {
            // Only while Heard and Stanzler still stand where set 1 put them: a later move of their pools is not undone.
            yield return Place(Stanzler, StanzlerBefore) + At(StanzlerAt);
            yield return Place(Heard, HeardBefore) + At(HeardAt);
            yield return $"DELETE FROM spawnpool WHERE id IN ({Walters}, {ColonyKingPool}, {MustangSallyPool});";
            yield return $"DELETE FROM creature_stat WHERE id IN ({ColonyKing}, {MustangSally});";
            yield return $"DELETE FROM creature_appearance WHERE id = {Walters};";
            yield return $"DELETE FROM creature WHERE id IN ({Walters}, {ColonyKing}, {MustangSally});";
        }

        public static uint[] Creatures => new[] { Walters, ColonyKing, MustangSally };

        public static uint[] Pools => new[] { Walters, ColonyKingPool, MustangSallyPool };

        private static string Boss(uint id, string comment, uint copy, uint cls, uint name) =>
            "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
            "action1, action2, action3, action4, action5, action6, action7, action8) " +
            $"SELECT {id}, {S(comment)}, {cls}, faction, {BossLevel}, {BossHitPoints}, {name}, run_speed, walk_speed, " +
            $"action1, action2, action3, action4, action5, action6, action7, action8 FROM creature WHERE id = {copy};";

        private static string BossStat(uint id, uint copy) =>
            "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
            $"SELECT {id}, body, mind, spirit, {BossHitPoints}, {BossArmor} FROM creature_stat WHERE id = {copy};";

        private static string Pool(uint id, (double X, double Y, double Z) at, uint creature, uint respawnTenths) =>
            Plateau.PlateauCreatureSqlV1.Pool(id, at.X, at.Y, at.Z, MapContextId, creature, 1, 1, respawnTenths, 0);

        private static string Place(uint pool, (double X, double Y, double Z) at) =>
            $"UPDATE spawnpool SET pos_x = {D(at.X)}, pos_y = {D(at.Y)}, pos_z = {D(at.Z)} WHERE id = {pool}";

        private static string At((double X, double Y, double Z) at) =>
            $" AND ABS(pos_x - {D(at.X)}) < 0.01 AND ABS(pos_y - {D(at.Y)}) < 0.01 AND ABS(pos_z - {D(at.Z)}) < 0.01;";

        private static string D(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static string S(string value) => "'" + value.Replace("'", "''") + "'";
    }
}
