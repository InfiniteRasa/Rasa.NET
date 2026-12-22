using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using Rasa.Missions.Content;
using Rasa.Missions.Scenes;

namespace Rasa.Services.Preloader.Missions.Pools
{
    /// <summary>
    /// The Retread Caves (squad instance 1694), second pass (Retread_caves_v2): the Mox and the Mad Bomber in the caves
    /// the guides name, the rest of the Retread Camp, the Mox Lair's three Miasmas, and the Mad Bomber's mines.
    ///
    /// The Western Grotto and the Eastern Fringe, by the client's own map labels (uimapmarker, map 1694): Western Grotto
    /// (902) at (-124.2, 57.0, -35.6), Eastern Fringe (1001) at (195.6, 9.6, -34.6), Drop Off (1000) between them at
    /// (31.4, 30.5, -49.9), Miasma Lair (1189) at (121.1, 60.6, -292.0), Retread Camp (413) at (-37.3, 48.3, -214.2).
    /// PoolsRetreadCavesNpcsV1 and the missions on it had the two caves the other way round: Mox Clearing's Mox, the
    /// incense burner and the Alpha Mox (A Mox On Both Our Houses) and Deadly Moxins' flares and last Mox stood in the
    /// Drop Off and the Eastern Fringe (x 64 to 208), and the Mad Bomber in the Western Grotto. Ten Ton Hammer's guide:
    /// Mox Clearing "Head to the Western Grotto, and clear the main room", Deadly Moxins' flares "in the Western
    /// Grotto" and its last Mox in "the tunnel at the bottom of that room"; the Mad Bomber in the Eastern Fringe. Each
    /// now stands where the guide puts it, on the navmesh: the Grotto's main room floor (y 58 to 63, joined to the main
    /// passage), its tunnel going south from the bottom (-110, -94), and the Fringe's floor (y 8 to 13).
    ///
    /// The camp. Ten Ton Hammer: "Their camp has armor, weapon, and medical vendors, and there is also a crafting
    /// station"; "H.P. Miles is next to Gun Dealer Doris (the lowest level of the Retread Camp next to the fire pit)";
    /// "talk to all of the Retreads in the Retread Camp. Their conversations add a bit to the lore of the Retreads. One
    /// funny bit comes from Allie Marie: Did you notice the Mox sort of smell like window cleaner mixed with gym socks?
    /// And onions?"; the Mad Bomber "You can press T to talk to him during the fight, but all he says is I'm not crazy."
    /// The client: names 9996 "Gun Dealer Doris", 9399 "Retread Armorer Bratton", 7084 "Allie Marie", 9005 "Retread",
    /// 7914 "Thorium Miasma", 7913 "Actinium Miasma" (creaturenamelanguage); greetings 695-705 (npcgreetinglanguage),
    /// one run of the caves' lines: 704 Allie Marie's, 705 "I'm not crazy!"; the two Forean shop stalls on the camp's
    /// lowest floor at (-4.0, 47.4, -214.2) and (-2.5, 47.4, -219.8), 15 m from Miles; the medical vendor already there
    /// (500311 Retread Medical Area). The AFS supply crate the guide gives at (137, -214), "It provides three pieces of
    /// loot ... close to the two dead soldiers": the client's ArchHumGenObjCrateSupplies01V02 at (137.79, 33.88,
    /// -209.87), a prop and a small one (scale 0.58, the navmesh over its lid), among three corpse props (138 to 143, 34.0,
    /// -210 to -215). The Mox Lair "There are three different types of miasma in the Mox Lair:
    /// Actinium Miasma, Thorium Miasma, and Mutated Miasma". The Mad Bomber "has left little explosive presents for his
    /// guests. They don't do much damage, but it is best to avoid them".
    ///
    /// Reconstructed (ESTIMATE):
    ///  - Gun Dealer Doris the weapons vendor at the first stall, Retread Armorer Bratton the armour vendor at the other:
    ///    Vendor_Human_Female/_Male (20972/20975) in Corman dress (Fortuna Corman's, Sten Corman's), the Pools vendors'
    ///    packages and goods (weapons 14 as 500307, armour 42 as 500301). "Retread Weaponeer Chase" (9398) is the
    ///    client's too but has no place the guides give, and is left out.
    ///  - Allie Marie and eight Retreads (9005) about the camp, each with one of the lines 695-703, in Corman dress; Dr.
    ///    Donius gets 698, the researcher's ("I just want to be left in peace to do my research"). A line is given only
    ///    where its words fit the speaker (NpcGreetingSeed's rule): 703 ("My husband died down here") to a woman.
    ///  - The Retreads fight: the four contacts, Allie Marie and the eight carry the AFS pistol (6271) and its shot at
    ///    level 36 (the Mad Bomber's), run and walk as soldiers do, and have 20,000 hit points so that nothing in the
    ///    caves kills a contact. The guide has Dr. Donius box; the Corman body animates no punch, so a pistol it is.
    ///  - The Mad Bomber on NPC_Human_Swapset_Male (3846, the same skeleton, an NPC): talked to, he says 705. The light
    ///    soldier's body (29423) is a whole soldier, the swapset body a bare one: he wears the AFS Soldier Light's (97)
    ///    armour, the light soldier's own, and keeps his pistol.
    ///  - A crafting station (kraftwerks, UsableCraftingHumStationV01 9595) on the lowest floor at (2.5, 47.6, -208).
    ///  - The supply crate: a treasure dispenser (UsableTreasureDispHumCrateV03, 22004) on the floor beside the prop,
    ///    clear of it and of the corpses, turned as it is; three items for the squad: a Class VII Advanced Med Pack,
    ///    Adrenaline Booster and EMP Grenade (Stick Your Neck Out's). It is closed and full again an hour after it is
    ///    opened, longer than a squad's respawn time.
    ///  - Three pools of three Thorium Miasmas and two of three Actinium Miasmas in the Mox Lair (level 34, the Pools
    ///    Miasma's attacks), and the Miasmas spawn once in a copy of the caves (SpawnPoolManager.SpawnsOncePerCopy):
    ///    those, the Mutated ones and the Lair's old Pools Miasma pool. "As of January 2008, the miasma no longer
    ///    respawn" (TaRapedia), before the client this server runs.
    ///  - Seven mines (PlacedUsables Kind.Mine, UsableTwoStateHumMineV01 6201) on the Eastern Fringe's floor, the way in
    ///    and round the Mad Bomber: 60-120 Physical in 5 m, set off within 2.5 m. A mine that has gone off is armed
    ///    again 45 minutes later, the squad's respawn time, as a cleared pool comes back; and, as everything placed in
    ///    a copy, when the copy is loaded again after standing empty.
    ///
    /// Ids: creatures 760400-760412, pools 760400-760415, action 760041, world_usable 760400-760406, world_container
    /// 760400, kraftwerks 40; free before. Plain SQL, valid on SQLite and MySQL. Each change is made only where the row
    /// is still as it was, and Down puts back only what is still as Up left it.
    /// </summary>
    public static class PoolsRetreadCavesV2
    {
        public const uint Map = PoolsRetreadCavesNpcsV1.MapContextId;
        public const string Revision = "pools_1_16_5";
        public const string ContentRevision = Revision;

        // ---- The swap ----------------------------------------------------------------------------------------------

        /// <summary>Mox Clearing's five pools: from the Drop Off and the Fringe to the Western Grotto's main room.</summary>
        public static readonly (uint Id, ScenePosition From, ScenePosition To)[] MoxPools =
        {
            (760230, new(104f, 9.23f, -40f), new(-142f, 62.62f, -62f)),
            (760231, new(152f, 12.65f, -56f), new(-126f, 58.19f, -46f)),
            (760232, new(176f, 10.46f, 16f), new(-110f, 59.66f, -30f)),
            (760233, new(64f, 4.41f, -72f), new(-142f, 61.92f, -14f)),
            (760234, new(168f, 8.54f, 0f), new(-118f, 60.47f, -70f)),
        };

        public static readonly ScenePosition BurnerAt = new(-126f, 58.14f, -38f);
        public static readonly ScenePosition AlphaAt = new(-166f, 71.92f, -22f);

        public static readonly ScenePosition[] Spots =
        {
            new(-134f, 58.25f, -54f),
            new(-109.9f, 62.94f, -45.8f),
            new(-142.1f, 60.1f, -30.2f),
        };

        /// <summary>Deadly Moxins' last Mox, in the tunnel at the bottom of the Grotto's main room.</summary>
        public static readonly ScenePosition[] MoxAt =
        {
            new(-109.2f, 57.72f, -94f),
            new(-112.6f, 57.65f, -86.6f),
            new(-118f, 59.19f, -85f),
        };

        public static readonly ScenePosition BomberAt = new(196f, 8.89f, -30f);

        /// <summary>A position in a scene binding as it is stored, "position":{...}, from the version written before or after.</summary>
        public static readonly (uint MissionId, ScenePosition From, ScenePosition To)[] ScenePositions =
            new (uint, ScenePosition, ScenePosition)[]
            {
                (PoolsMoxOnBothOurHousesV1.MissionId, PoolsMoxOnBothOurHousesV1.BurnerAt, BurnerAt),
                (PoolsMoxOnBothOurHousesV1.MissionId, PoolsMoxOnBothOurHousesV1.AlphaAt, AlphaAt),
                (PoolsMadBomberV1.MissionId, PoolsMadBomberV1.BomberAt, BomberAt),
            }
            .Concat(PoolsDeadlyMoxinsV1.Spots.Select((at, index) => (PoolsDeadlyMoxinsV1.MissionId, at, Spots[index])))
            .Concat(PoolsDeadlyMoxinsV1.MoxAt.Select((at, index) => (PoolsDeadlyMoxinsV1.MissionId, at, MoxAt[index])))
            .ToArray();

        /// <summary>
        /// The missions' map indicators: mission, objective, indicator id, before and after. Before is the value as it
        /// was written, for Down to put back: Mox Clearing's from the pools' doubles, the others from a scene position's
        /// floats, widened.
        /// </summary>
        public static readonly (uint MissionId, uint Objective, uint Indicator, (double X, double Y, double Z) From, ScenePosition To)[] Indicators =
            PoolsRetreadCavesNpcsV1.MoxPools.Select((pool, index) =>
                (PoolsMoxClearingV1.MissionId, 2u, 1000000001u + (uint)index, (pool.X, pool.Y, pool.Z), MoxPools[index].To))
            .Concat(new[]
            {
                (PoolsMoxOnBothOurHousesV1.MissionId, 1u, 1000000001u, Wide(PoolsMoxOnBothOurHousesV1.BurnerAt), BurnerAt),
                (PoolsMoxOnBothOurHousesV1.MissionId, 2u, 1000000002u, Wide(PoolsMoxOnBothOurHousesV1.AlphaAt), AlphaAt),
                (PoolsDeadlyMoxinsV1.MissionId, 2u, 1000000004u, Wide(PoolsDeadlyMoxinsV1.MoxAt[0]), MoxAt[0]),
                (PoolsMadBomberV1.MissionId, 1u, 1000000001u, Wide(PoolsMadBomberV1.BomberAt), BomberAt),
            })
            .Concat(PoolsDeadlyMoxinsV1.Spots.Select((at, index) => (PoolsDeadlyMoxinsV1.MissionId, 1u, 1000000001u + (uint)index, Wide(at), Spots[index])))
            .ToArray();

        private static (double X, double Y, double Z) Wide(ScenePosition at) => (at.X, at.Y, at.Z);

        // ---- The camp ----------------------------------------------------------------------------------------------

        public const uint VendorFemaleClass = 20972, VendorMaleClass = 20975;     // Vendor_Human_Female / _Male
        public const uint NpcMaleClass = 3846;                                    // NPC_Human_Swapset_Male
        public const uint SoldierLook = 97;                                       // AFS Soldier Light, on NPC_Human_Swapset_Male
        public const uint WeaponsPackage = 14, ArmorPackage = 42;
        public const uint WeaponsGoodsFrom = 500307, ArmorGoodsFrom = 500301;    // the Snakepit's weapons and armour vendors
        public const uint Pistol = 6271;                                          // the AFS pistol, creature_appearance slot 13
        public const uint WeaponSlot = 13;
        public const uint RetreadPistol = 760041;
        public const uint RetreadHitPoints = 20000, RetreadArmor = 360;
        public const uint RetreadLevel = PoolsRetreadCavesNpcsV1.RetreadLevel;
        public const uint NpcRespawn = 20;

        public const uint Doris = 760400, DorisName = 9996;
        public const uint Bratton = 760401, BrattonName = 9399;
        public const uint Allie = 760402, AllieName = 7084, AllieGreeting = 704;
        public const uint RetreadName = 9005;
        public const uint DoniusGreeting = 698, BomberGreeting = 705;

        /// <summary>Corman dress to copy: the women's and the men's.</summary>
        public const uint Fortuna = 510156, Fanja = 107, Eleanan = 94, Elise = 510004;
        public const uint Sten = 128, Matthew = 123, George = 510005, Daniel = 675002;

        public sealed record Person(uint Id, string Comment, uint ClassId, uint NameId, uint Look, ScenePosition At, uint Greeting = 0,
            uint Package = 0, uint GoodsFrom = 0, bool Fights = true);

        public static readonly Person[] People =
        {
            new(Doris, "Gun Dealer Doris - Retread Caves", VendorFemaleClass, DorisName, Fortuna, new(-6.2f, 48.05f, -214.2f),
                Package: WeaponsPackage, GoodsFrom: WeaponsGoodsFrom, Fights: false),
            new(Bratton, "Retread Armorer Bratton - Retread Caves", VendorMaleClass, BrattonName, Sten, new(-4.3f, 47.53f, -221.6f),
                Package: ArmorPackage, GoodsFrom: ArmorGoodsFrom, Fights: false),
            new(Allie, "Allie Marie - Retread Caves", PoolsRetreadCavesNpcsV1.FemaleClass, AllieName, Fanja, new(-42f, 48.45f, -216f), AllieGreeting),
            new(760403, "Retread - Retread Caves (695, showers)", PoolsRetreadCavesNpcsV1.MaleClass, RetreadName, Matthew, new(-44.5f, 48.54f, -210.5f), 695),
            new(760404, "Retread - Retread Caves (696, sunlight)", PoolsRetreadCavesNpcsV1.FemaleClass, RetreadName, Eleanan, new(2f, 47.63f, -186f), 696),
            new(760405, "Retread - Retread Caves (697, something bigger)", PoolsRetreadCavesNpcsV1.MaleClass, RetreadName, George, new(6f, 47.76f, -192f), 697),
            new(760406, "Retread - Retread Caves (699, Col. Washington)", PoolsRetreadCavesNpcsV1.MaleClass, RetreadName, Daniel, new(-56f, 55.65f, -205f), 699),
            new(760407, "Retread - Retread Caves (700, school teacher)", PoolsRetreadCavesNpcsV1.FemaleClass, RetreadName, Elise, new(-58f, 55.68f, -218f), 700),
            new(760408, "Retread - Retread Caves (701, the AFS soldiers)", PoolsRetreadCavesNpcsV1.MaleClass, RetreadName, Sten, new(-45.1f, 62.85f, -176.4f), 701),
            new(760409, "Retread - Retread Caves (702, the AFS)", PoolsRetreadCavesNpcsV1.FemaleClass, RetreadName, Fortuna, new(-11.6f, 47.45f, -208f), 702),
            new(760410, "Retread - Retread Caves (703, her husband)", PoolsRetreadCavesNpcsV1.FemaleClass, RetreadName, Fanja, new(-29.6f, 46.65f, -200.8f), 703),
        };

        /// <summary>The four contacts, who fight from now on too.</summary>
        public static readonly uint[] Contacts =
        {
            PoolsRetreadCavesNpcsV1.Ellen, PoolsRetreadCavesNpcsV1.Kaethi, PoolsRetreadCavesNpcsV1.Donius, PoolsRetreadCavesNpcsV1.Miles
        };

        /// <summary>Every line this gives an NPC (npc_greeting): the camp's people's, Dr. Donius's, the Mad Bomber's.</summary>
        public static IEnumerable<(uint Creature, uint Greeting)> Greetings =>
            People.Where(p => p.Greeting != 0).Select(p => (p.Id, p.Greeting))
                .Append((PoolsRetreadCavesNpcsV1.Donius, DoniusGreeting))
                .Append((PoolsRetreadCavesNpcsV1.MadBomber, BomberGreeting));

        public static IEnumerable<uint> Fighters => Contacts.Concat(People.Where(p => p.Fights).Select(p => p.Id));

        public const uint CraftingStation = 40, CraftingClass = 9595;
        public static readonly ScenePosition CraftingAt = new(2.5f, 47.56f, -208f);

        public const uint Crate = 760400, CrateClass = 22004;                    // UsableTreasureDispHumCrateV03
        public static readonly ScenePosition CrateAt = new(136.8f, 34.05f, -212.9f);
        public const double CrateRotation = -1.006;                              // the prop's: quaternion (0, -0.482, 0, 0.876)
        public const uint CrateResetSeconds = 3600;                              // closed and full again after an hour: once a run

        public static readonly (uint Template, uint Quantity)[] CrateItems =
        {
            (PoolsStickYourNeckOutV1.MedPack, 1), (PoolsStickYourNeckOutV1.AdrenalineBooster, 1), (PoolsStickYourNeckOutV1.EmpGrenade, 1)
        };

        // ---- The Mox Lair's Miasmas --------------------------------------------------------------------------------

        public const uint ThoriumMiasma = 760411, ThoriumName = 7914;
        public const uint ActiniumMiasma = 760412, ActiniumName = 7913;
        public const uint LairMiasmaLevel = 34, LairMiasmaHitPoints = 3000, LairMiasmaArmor = 160;
        public const uint PerPool = 3, PoolRadius = 6;
        public const uint PoolsMiasma = 540005;                                  // the Lair's old Pools Miasma pool

        public static readonly (uint Id, uint Creature, ScenePosition At)[] LairPools =
        {
            (760411, ThoriumMiasma, new(114f, 54.24f, -324f)),
            (760412, ThoriumMiasma, new(155.8f, 51.45f, -315.6f)),
            (760413, ThoriumMiasma, new(168f, 47.65f, -288f)),
            (760414, ActiniumMiasma, new(138f, 57.33f, -282f)),
            (760415, ActiniumMiasma, new(150f, 49.14f, -306f)),
        };

        /// <summary>Every Miasma pool of the caves: each spawns once in a copy (SpawnPoolManager.SpawnsOncePerCopy).</summary>
        public static readonly uint[] MiasmaPools =
            new[] { PoolsMiasma }
            .Concat(PoolsRetreadCavesNpcsV1.MutatedPools.Select(pool => pool.Id))
            .Concat(LairPools.Select(pool => pool.Id))
            .ToArray();

        // ---- The Mad Bomber's mines --------------------------------------------------------------------------------

        public const uint MineClass = 6201;                                      // UsableTwoStateHumMineV01
        public const uint MineDamageMin = 60, MineDamageMax = 120;
        public const double MineRadius = 5;
        public const uint MineAction = 4;                                        // OBJ_DAMAGE's mine
        public const uint MineResetSeconds = 2700;                               // armed again after the squad's respawn time

        public static readonly (uint Id, ScenePosition At)[] Mines =
        {
            (760400, new(110f, 7.96f, -40f)),
            (760401, new(124.1f, 9.44f, -43.1f)),
            (760402, new(149.9f, 12.32f, -50.6f)),
            (760403, new(170f, 12.66f, -42f)),
            (760404, new(188f, 10.82f, -38f)),
            (760405, new(200f, 8.72f, -44f)),
            (760406, new(204f, 7.85f, -24f)),
        };

        // ---- SQL ---------------------------------------------------------------------------------------------------

        public static IEnumerable<string> Up()
        {
            // The swap: the pools, the scenes' positions and the indicators, each only where it is still as it was.
            foreach (var (id, from, to) in MoxPools)
                yield return $"UPDATE spawnpool SET pos_x = {N(to.X)}, pos_y = {N(to.Y)}, pos_z = {N(to.Z)} " +
                    $"WHERE id = {id} AND map_context_id = {Map} AND {At("pos", from)};";
            foreach (var (mission, from, to) in ScenePositions)
                yield return Replace(mission, from, to);
            foreach (var (mission, objective, indicator, from, to) in Indicators)
                yield return Indicator(mission, objective, indicator, At("pos", from), $"pos_x = {N(to.X)}, pos_y = {N(to.Y)}, pos_z = {N(to.Z)}");

            // The Retreads' pistol.
            yield return "INSERT INTO creature_action (id, description, action_id, action_arg_id, range_min, range_max, cooldown, windup, " +
                $"min_damage, max_damage, damage_type) SELECT {RetreadPistol}, 'Retread - Retread Caves pistol 1/133', 1, 133, 0.5, 24, 1300, 0, 120, 180, 1 " +
                $"FROM entityclass e WHERE e.id = {PoolsRetreadCavesNpcsV1.MaleClass} AND NOT EXISTS (SELECT 1 FROM creature_action x WHERE x.id = {RetreadPistol});";

            // The camp's people.
            foreach (var p in People)
            {
                var hitPoints = p.Fights ? RetreadHitPoints : 1000u;
                var action = p.Fights ? RetreadPistol : 0u;
                var speed = p.Fights ? "9, 5" : "0, 0";

                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                    "action1, action2, action3, action4, action5, action6, action7, action8) " +
                    $"SELECT {p.Id}, {S(p.Comment)}, {p.ClassId}, 1, {RetreadLevel}, {hitPoints}, {p.NameId}, {speed}, {action}, 0, 0, 0, 0, 0, 0, 0 " +
                    $"FROM entityclass e WHERE e.id = {p.ClassId} AND NOT EXISTS (SELECT 1 FROM creature x WHERE x.id = {p.Id});";
                if (p.Fights)
                    yield return $"INSERT INTO creature_stat (id, body, mind, spirit, health, armor) SELECT {p.Id}, 15, 15, 15, {RetreadHitPoints}, {RetreadArmor} " +
                        $"FROM creature c WHERE c.id = {p.Id} AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {p.Id});";
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                    $"SELECT {p.Id}, a.slot_id, a.Class_id, a.color FROM creature_appearance a WHERE a.id = {p.Look} AND a.slot_id <> {WeaponSlot} " +
                    $"AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {p.Id}) AND NOT EXISTS (SELECT 1 FROM creature_appearance x WHERE x.id = {p.Id} AND x.slot_id = a.slot_id);";
                if (p.Greeting != 0)
                    yield return $"INSERT INTO npc_greeting (id, greeting_id, important) SELECT {p.Id}, {p.Greeting}, 0 FROM creature c " +
                        $"WHERE c.id = {p.Id} AND NOT EXISTS (SELECT 1 FROM npc_greeting x WHERE x.id = {p.Id});";
                if (p.Package != 0)
                {
                    yield return $"INSERT INTO vendor (id, package_id) SELECT {p.Id}, {p.Package} FROM creature c " +
                        $"WHERE c.id = {p.Id} AND NOT EXISTS (SELECT 1 FROM vendor x WHERE x.id = {p.Id});";
                    yield return $"INSERT INTO vendor_item (id, item_template_id) SELECT {p.Id}, i.item_template_id FROM vendor_item i " +
                        $"WHERE i.id = {p.GoodsFrom} AND EXISTS (SELECT 1 FROM vendor v WHERE v.id = {p.Id}) " +
                        $"AND NOT EXISTS (SELECT 1 FROM vendor_item x WHERE x.id = {p.Id} AND x.item_template_id = i.item_template_id);";
                }
                yield return Pool(p.Id, p.At, p.Id, 1, NpcRespawn, 0);
            }

            // The contacts fight too.
            foreach (var id in Contacts)
            {
                yield return $"UPDATE creature SET run_speed = 9, walk_speed = 5, max_hp = {RetreadHitPoints}, action1 = {RetreadPistol} " +
                    $"WHERE id = {id} AND action1 = 0 AND max_hp = 1000 AND EXISTS (SELECT 1 FROM creature_action a WHERE a.id = {RetreadPistol});";
                yield return $"INSERT INTO creature_stat (id, body, mind, spirit, health, armor) SELECT {id}, 15, 15, 15, {RetreadHitPoints}, {RetreadArmor} " +
                    $"FROM creature c WHERE c.id = {id} AND c.action1 = {RetreadPistol} AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {id});";
            }
            foreach (var id in Fighters)
                yield return $"INSERT INTO creature_appearance (id, slot_id, Class_id, color) SELECT {id}, {WeaponSlot}, {Pistol}, 0 " +
                    $"FROM creature c WHERE c.id = {id} AND c.action1 = {RetreadPistol} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature_appearance x WHERE x.id = {id} AND x.slot_id = {WeaponSlot});";
            yield return $"INSERT INTO npc_greeting (id, greeting_id, important) SELECT {PoolsRetreadCavesNpcsV1.Donius}, {DoniusGreeting}, 0 FROM creature c " +
                $"WHERE c.id = {PoolsRetreadCavesNpcsV1.Donius} AND NOT EXISTS (SELECT 1 FROM npc_greeting x WHERE x.id = {PoolsRetreadCavesNpcsV1.Donius});";

            // The Mad Bomber: an NPC to talk to.
            yield return $"UPDATE creature SET class_id = {NpcMaleClass} WHERE id = {PoolsRetreadCavesNpcsV1.MadBomber} " +
                $"AND class_id = {PoolsRetreadCavesNpcsV1.SoldierClass} AND EXISTS (SELECT 1 FROM entityclass e WHERE e.id = {NpcMaleClass});";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                $"SELECT {PoolsRetreadCavesNpcsV1.MadBomber}, a.slot_id, a.Class_id, a.color FROM creature_appearance a WHERE a.id = {SoldierLook} " +
                $"AND a.slot_id <> {WeaponSlot} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {PoolsRetreadCavesNpcsV1.MadBomber} AND c.class_id = {NpcMaleClass}) " +
                $"AND NOT EXISTS (SELECT 1 FROM creature_appearance x WHERE x.id = {PoolsRetreadCavesNpcsV1.MadBomber} AND x.slot_id = a.slot_id);";
            yield return $"INSERT INTO npc_greeting (id, greeting_id, important) SELECT {PoolsRetreadCavesNpcsV1.MadBomber}, {BomberGreeting}, 0 FROM creature c " +
                $"WHERE c.id = {PoolsRetreadCavesNpcsV1.MadBomber} AND NOT EXISTS (SELECT 1 FROM npc_greeting x WHERE x.id = {PoolsRetreadCavesNpcsV1.MadBomber});";

            // The crafting station and the supply crate.
            yield return "INSERT INTO kraftwerks (id, class_id, map_context_id, pos_x, pos_y, pos_z, rotation, comment) " +
                $"SELECT {CraftingStation}, {CraftingClass}, {Map}, {N(CraftingAt.X)}, {N(CraftingAt.Y)}, {N(CraftingAt.Z)}, 0, " +
                $"'foreas_valverde_pools_retread_caves - Retread Camp' FROM entityclass e WHERE e.id = {CraftingClass} " +
                $"AND NOT EXISTS (SELECT 1 FROM kraftwerks x WHERE x.id = {CraftingStation});";
            yield return "INSERT INTO world_container (id, map_context_id, class_id, pos_x, pos_y, pos_z, rotation, loot_profile_key, cipher_level, reset_seconds, comment) " +
                $"SELECT {Crate}, {Map}, {CrateClass}, {N(CrateAt.X)}, {N(CrateAt.Y)}, {N(CrateAt.Z)}, {N(CrateRotation)}, NULL, 0, {CrateResetSeconds}, " +
                $"'Retread Caves: the AFS supply crate by the two dead soldiers' FROM entityclass e WHERE e.id = {CrateClass} " +
                $"AND NOT EXISTS (SELECT 1 FROM world_container x WHERE x.id = {Crate});";
            foreach (var (template, quantity) in CrateItems)
                yield return $"INSERT INTO world_container_item (container_id, item_template_id, quantity) SELECT {Crate}, {template}, {quantity} " +
                    $"FROM world_container c WHERE c.id = {Crate} AND NOT EXISTS (SELECT 1 FROM world_container_item x WHERE x.container_id = {Crate} AND x.item_template_id = {template});";

            // The Mox Lair's Thorium and Actinium Miasmas.
            foreach (var (id, name, nameId) in new[] { (ThoriumMiasma, "Thorium Miasma - Retread Caves", ThoriumName), (ActiniumMiasma, "Actinium Miasma - Retread Caves", ActiniumName) })
            {
                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                    "action1, action2, action3, action4, action5, action6, action7, action8) " +
                    $"SELECT {id}, {S(name)}, {PoolsRetreadCavesNpcsV1.MiasmaClass}, 0, {LairMiasmaLevel}, {LairMiasmaHitPoints}, {nameId}, 9, 5, " +
                    $"55005, 68089, 56011, 0, 0, 0, 0, 0 FROM entityclass e WHERE e.id = {PoolsRetreadCavesNpcsV1.MiasmaClass} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature x WHERE x.id = {id});";
                yield return $"INSERT INTO creature_stat (id, body, mind, spirit, health, armor) SELECT {id}, 15, 15, 15, {LairMiasmaHitPoints}, {LairMiasmaArmor} " +
                    $"FROM creature c WHERE c.id = {id} AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {id});";
            }
            foreach (var (id, creature, at) in LairPools)
                yield return Pool(id, at, creature, PerPool, PoolsRetreadCavesNpcsV1.PoolRespawn, PoolRadius);

            // The Mad Bomber's mines.
            foreach (var (id, at) in Mines)
                yield return "INSERT INTO world_usable (id, map_context_id, class_id, pos_x, pos_y, pos_z, rotation, state, usable, item_template_id, item_class_id, " +
                    "item_count, reset_seconds, interval_min_seconds, interval_max_seconds, damage_min, damage_max, radius, action_arg, comment) " +
                    $"SELECT {id}, {Map}, {MineClass}, {N(at.X)}, {N(at.Y)}, {N(at.Z)}, 0, 0, 0, 0, 0, 0, {MineResetSeconds}, 0, 0, {MineDamageMin}, {MineDamageMax}, " +
                    $"{N(MineRadius)}, {MineAction}, 'Retread Caves: the Mad Bomber''s mine in the Eastern Fringe' " +
                    $"FROM entityclass e WHERE e.id = {MineClass} AND NOT EXISTS (SELECT 1 FROM world_usable x WHERE x.id = {id});";
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM world_usable WHERE id BETWEEN {Mines.Min(m => m.Id)} AND {Mines.Max(m => m.Id)} AND map_context_id = {Map} AND class_id = {MineClass};";

            yield return $"DELETE FROM spawnpool WHERE id BETWEEN {LairPools.Min(p => p.Id)} AND {LairPools.Max(p => p.Id)} AND map_context_id = {Map};";
            foreach (var id in new[] { ActiniumMiasma, ThoriumMiasma })
            {
                yield return $"DELETE FROM creature_stat WHERE id = {id};";
                yield return $"DELETE FROM creature WHERE id = {id};";
            }

            yield return $"DELETE FROM world_container_item WHERE container_id = {Crate};";
            yield return $"DELETE FROM world_container WHERE id = {Crate} AND map_context_id = {Map};";
            yield return $"DELETE FROM kraftwerks WHERE id = {CraftingStation} AND map_context_id = {Map};";

            yield return $"DELETE FROM npc_greeting WHERE id = {PoolsRetreadCavesNpcsV1.MadBomber} AND greeting_id = {BomberGreeting};";
            yield return $"DELETE FROM creature_appearance WHERE id = {PoolsRetreadCavesNpcsV1.MadBomber} AND slot_id <> {WeaponSlot} " +
                $"AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {PoolsRetreadCavesNpcsV1.MadBomber} AND c.class_id = {NpcMaleClass});";
            yield return $"UPDATE creature SET class_id = {PoolsRetreadCavesNpcsV1.SoldierClass} WHERE id = {PoolsRetreadCavesNpcsV1.MadBomber} AND class_id = {NpcMaleClass};";

            yield return $"DELETE FROM npc_greeting WHERE id = {PoolsRetreadCavesNpcsV1.Donius} AND greeting_id = {DoniusGreeting};";
            foreach (var id in Contacts)
            {
                yield return $"DELETE FROM creature_appearance WHERE id = {id} AND slot_id = {WeaponSlot} AND Class_id = {Pistol};";
                yield return $"DELETE FROM creature_stat WHERE id = {id};";
                yield return $"UPDATE creature SET run_speed = 0, walk_speed = 0, max_hp = 1000, action1 = 0 WHERE id = {id} AND action1 = {RetreadPistol};";
            }

            foreach (var p in People.Reverse())
            {
                yield return $"DELETE FROM spawnpool WHERE id = {p.Id} AND map_context_id = {Map};";
                yield return $"DELETE FROM vendor_item WHERE id = {p.Id};";
                yield return $"DELETE FROM vendor WHERE id = {p.Id};";
                yield return $"DELETE FROM npc_greeting WHERE id = {p.Id};";
                yield return $"DELETE FROM creature_appearance WHERE id = {p.Id};";
                yield return $"DELETE FROM creature_stat WHERE id = {p.Id};";
                yield return $"DELETE FROM creature WHERE id = {p.Id} AND name_id = {p.NameId};";
            }
            yield return $"DELETE FROM creature_action WHERE id = {RetreadPistol};";

            foreach (var (mission, objective, indicator, from, to) in Indicators)
                yield return Indicator(mission, objective, indicator, At("pos", to), $"pos_x = {N(from.X)}, pos_y = {N(from.Y)}, pos_z = {N(from.Z)}");
            foreach (var (mission, from, to) in ScenePositions)
                yield return Replace(mission, to, from);
            foreach (var (id, from, to) in MoxPools)
                yield return $"UPDATE spawnpool SET pos_x = {N(from.X)}, pos_y = {N(from.Y)}, pos_z = {N(from.Z)} " +
                    $"WHERE id = {id} AND map_context_id = {Map} AND {At("pos", to)};";
        }

        /// <summary>A position as a scene binding stores it: "position":{"x":..,"y":..,"z":..}.</summary>
        public static string Json(ScenePosition at) => "\"position\":" + JsonSerializer.Serialize(at, MissionContentCodec.Options);

        private static string Replace(uint mission, ScenePosition from, ScenePosition to)
        {
            var was = S(Json(from));
            return $"UPDATE mission_scene_binding SET bindings = REPLACE(bindings, {was}, {S(Json(to))}) " +
                $"WHERE mission_id = {mission} AND content_revision = '{Revision}' AND INSTR(bindings, {was}) > 0;";
        }

        private static string Indicator(uint mission, uint objective, uint indicator, string where, string set) =>
            $"UPDATE mission_indicator SET {set} " +
            $"WHERE mission_id = {mission} AND content_revision = '{Revision}' AND objective_id = {objective} AND indicator_id = {indicator} " +
            $"AND {where};";

        private static string At(string prefix, ScenePosition at) =>
            $"ABS({prefix}_x - {N(at.X)}) < 0.01 AND ABS({prefix}_y - {N(at.Y)}) < 0.01 AND ABS({prefix}_z - {N(at.Z)}) < 0.01";

        private static string At(string prefix, (double X, double Y, double Z) at) =>
            $"ABS({prefix}_x - {N(at.X)}) < 0.01 AND ABS({prefix}_y - {N(at.Y)}) < 0.01 AND ABS({prefix}_z - {N(at.Z)}) < 0.01";

        private static string Pool(uint id, ScenePosition at, uint creature, uint count, uint respawnTenths, uint radius) =>
            "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
            "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
            "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
            "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
            $"SELECT {id}, 0, 0, {respawnTenths}, {N(at.X)}, {N(at.Y)}, {N(at.Z)}, 0, {Map}, {creature}, {count}, {count}, " +
            $"0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, {radius} FROM creature c WHERE c.id = {creature} " +
            $"AND NOT EXISTS (SELECT 1 FROM spawnpool x WHERE x.id = {id});";

        private static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static string N(float value) => ((double)(decimal)value).ToString("R", CultureInfo.InvariantCulture);

        private static string S(string value) => $"'{value.Replace("'", "''")}'";
    }
}
