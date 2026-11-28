using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;

using Rasa.Services.Preloader.Missions.Pools;

namespace Rasa.Services.Preloader
{
    using static AliaDasNpcs;

    using A = Missions.Pools.PoolsLamnaArmoryNpcsV1;
    using O = Missions.Pools.PoolsOperationOverlordV1;

    /// <summary>
    /// The Lamna Armory (adv_foreas_valverde_pools_test_weapons_center, 1465) built out as the Tabula Rasa
    /// wiki's page and the user's walkthrough tell it, on top of its givers, key bosses and three missions
    /// (PoolsLamnaArmoryNpcsV1, PoolsBaneBattlePlansV1, PoolsOperationOverlordV1, PoolsBlowThemAllUpV1):
    ///
    ///  - Its garrison: Thrax soldiers, grenadiers and technicians, Hunters and Lightbenders at levels 33 to
    ///    36, in groups of two or three in every room on the walkthrough's way - Gaite's command room and the
    ///    Operations Overlook (both on the givers' side of the north gate), the north passage, the research
    ///    rooms round the stasis chamber, the Testing Arena, the labs below it and the key consoles, the
    ///    storage area, and the corridor to the Overlord - lower near the door and higher deeper in. The world's own rows at those levels (the Marshes', the Descent's and the
    ///    Mires'); a Lightbender of its own at 34, with Fearce's attacks. The Armory's one old Thrax pool, of
    ///    the Pools' level 30 soldier, has the Descent's now. In a squad's copy a cleared group comes back on
    ///    the squad's clock (SquadInstanceState).
    ///  - Commander Vanduahl and his Kael stand in their chamber from the start, behind its laser door, as
    ///    public pools; Operation Overlord's switch no longer sets a personal pair down - it opens the door
    ///    (LamnaArmory), and his death is objective 5's event for every member on it (LamnaArmory).
    ///  - Colonel Herring as TaRapedia and the walkthrough have him: a Brann, blue-tinted, in thick black
    ///    boots and a black mesh top - the Brann soldier swapset in black, on the Brann male NPC class.
    ///  - Outside, at the tunnel mouth on the Valverde Pools (map_link 28's tunnel, ArchBaneIndustrialTunnelEntrance32mV01
    ///    at (-228, 684, -288)): two Bane Missile Launchers that are props to be blown up and nothing more
    ///    (UsableInertDestBaneMissileLauncherV01: an inert destroyable, it fires at nobody, and comes back as
    ///    any destroyable does), and a Bane Weapons Crate of the lowest grade (CMN) weapons at those levels.
    ///
    /// What the rows cannot do is the server's, in each copy (LamnaArmory): the laser gate across the north
    /// passage and the Level 1 terminal that opens it, the Overlord's laser door, Kwel staying dead, and the
    /// Lamna Security Cards every Bane of the Armory drops. The stasis chamber in the research rooms is the
    /// .map's own, already a destroyable (WorldDestructibles).
    ///
    /// Places: the walkthrough's rooms, on the Armory's navmesh (the main area every room above is joined to
    /// from the door), each group's spread clear of the walls; outside on the Pools' navmesh by the tunnel mouth.
    /// Ids: creature 789001, pools 789101-789131, destructibles 789201-789202, container 789301: free before.
    /// Plain SQL for both providers, guarded both ways.
    /// </summary>
    public static class LamnaArmoryContent
    {
        public const uint Armory = A.MapContextId, Pools = 1304;

        // The world's rows: the Marshes' (33, 34), the Descent's (35, 36) and the Mires' (36).
        public const uint Soldier33 = 531045, Soldier35 = 531024, Soldier36 = 531055;
        public const uint Grenadier33 = 531046, Grenadier35 = 531025, Grenadier36 = 531056;
        public const uint Technician34 = 531047, Technician36 = 531026;
        public const uint Hunter33 = 531051, Hunter35 = 531028, Hunter36 = 531061;

        /// <summary>A Lightbender of the Armory's own (class 7120, as Fearce), level 34.</summary>
        public const uint Lightbender = 789001;
        public const uint LightbenderClass = A.LightbenderClass, LightbenderLevel = 34, LightbenderHitPoints = 3764, LightbenderArmor = 160;

        /// <summary>The Light Bender Sniper whose rifle the Lightbender carries (creature_appearance).</summary>
        public const uint LightbenderLookOf = 630046;

        /// <summary>The Armory's old Thrax pool, of the Pools' level 30 soldier.</summary>
        public const uint OldThraxPool = 531692, OldThrax = 531089;

        public const uint HostileRespawn = 3000;

        public sealed record Group(uint Id, string Where, Vector3 At, double Rotation, double Radius, params (uint Creature, uint Count)[] Slots);

        public static readonly Group[] Garrison =
        {
            // Before the laser gate: Gaite's command room, west of the givers, and the Operations Overlook
            // above the Testing Arena, which a ramp from the command room climbs to.
            new(789101, "Gaite's command room", new(318f, 7.88f, -8f), 1.57, 2, (Soldier33, 2)),
            new(789109, "the Operations Overlook", new(252f, 17.75f, -17f), -1.57, 2.5, (Grenadier33, 2), (Soldier33, 1)),
            // The north passage, past the laser gate, and its climb round to the research rooms.
            new(789102, "the north passage, past the laser gate", new(375f, 1.31f, 32f), 3.14, 1, (Soldier33, 1), (Grenadier33, 1)),
            new(789103, "the north passage, at its turn", new(375f, 1.2f, 46f), 3.14, 1, (Soldier33, 1), (Hunter33, 1)),
            new(789104, "the walkway west to the research rooms", new(321f, -6.98f, 64f), 1.57, 2, (Grenadier33, 1), (Hunter33, 1)),
            // The research rooms round the stasis chamber.
            new(789105, "the research rooms' way in", new(304f, -14.9f, 64f), 1.57, 1.5, (Soldier35, 1), (Technician34, 1)),
            new(789106, "the research rooms, north", new(280f, -22.4f, 73f), 3.14, 2, (Soldier35, 1), (Lightbender, 1), (Grenadier35, 1)),
            new(789107, "the research rooms, among the lockers", new(280f, -22.4f, 57f), 0, 2, (Soldier35, 1), (Technician34, 1)),
            new(789108, "the research rooms, by the stasis chamber", new(280f, -24.17f, 37f), 0, 2, (Technician34, 1), (Soldier35, 1)),
            // The Testing Arena, and the corridor north of it.
            new(789110, "the Testing Arena, east", new(210f, 8.5f, -16f), -1.57, 3, (Soldier35, 2)),
            new(789111, "the Testing Arena, north", new(184f, 8.2f, 22f), 3.14, 3, (Hunter35, 2)),
            new(789112, "the Testing Arena, west", new(158f, 8.27f, -16f), 1.57, 3, (Soldier35, 1), (Grenadier35, 1), (Technician36, 1)),
            new(789113, "the corridor north of the arena", new(184f, -22.4f, 70f), 3.14, 2, (Soldier35, 1), (Hunter35, 1)),
            // The labs below, and the key consoles.
            new(789114, "the testing labs below the arena", new(184f, -14.4f, -43f), 0, 2, (Soldier36, 2)),
            new(789115, "the key consoles", new(178f, -24.16f, -104f), 0, 2, (Soldier36, 2), (Technician36, 1)),
            // The way west to the storage area, and the storage area.
            new(789116, "the ring on the way to storage", new(118f, -5.51f, -95f), 1.57, 1.5, (Lightbender, 2)),
            new(789117, "the storage area", new(27f, 9.6f, -193f), 1.57, 3, (Soldier36, 1), (Grenadier36, 1), (Lightbender, 1)),
            new(789118, "the storage area, west", new(-25f, 11.6f, -174f), 1.57, 2.5, (Soldier36, 2), (Hunter36, 1)),
            new(789119, "Fearce's gallery", new(88f, 11.13f, -212f), 0, 2, (Lightbender, 2)),
            // Before the Overlord's laser door.
            new(789120, "the corridor to the Overlord's door", new(128f, 9.09f, -16f), 1.57, 2.5, (Soldier36, 2), (Grenadier36, 1)),
        };

        // What the Game puts down in each copy (LamnaArmory).

        /// <summary>
        /// The laser gate across the north passage from the givers' hall, in the passage's tunnel jamb
        /// (ArchBaneIndustrialServiceJambCouplerTunnelV01 at (376, 8, 8)): the passage is 4.3 m wide there
        /// (x 374.0 to 378.3 on the navmesh), and a Bane outpost's minor-entrance field (13.7 m, its local x
        /// -10.85 to 2.85 along world x) covers it with its ends in the walls. It is the only way from the hall,
        /// Gaite's command room, the terminal room and the Operations Overlook to the rest of the Armory.
        /// </summary>
        public static readonly Vector3 NorthGateAt = new(376.6f, 9.0f, 8f);
        public const float NorthGateYaw = 0f;

        /// <summary>
        /// The Overlord's laser door, 4 m into the tunnel east of his chamber's jamb
        /// (ArchBaneIndustrialChunnelJambCouplerTunnel at (104, 8, -16)): the tunnel is 7.9 m wide there
        /// (z -19.8 to -11.9), and the field's local x runs along world z (-24.25 to -10.55). It is the only
        /// way to Vanduahl's chamber and the Distance logos.
        /// </summary>
        public static readonly Vector3 OverlordDoorAt = new(108f, 8.95f, -13.4f);
        public const float OverlordDoorYaw = -1.5707964f;

        /// <summary>
        /// The Level 1 Access Terminal: a Bane console switch before the terminal room's console
        /// (ArchBaneObjConsoleV03V03 at (312.0, 9.6, 28.9)), on the givers' side of the gate.
        /// </summary>
        public static readonly Vector3 TerminalAt = new(312f, 9.83f, 25.6f);
        public const float TerminalYaw = 0f;
        public const uint TerminalClass = 7468;    // UsableTwoStateBaneConsoleSwitchV01

        // usablenameoverridelanguage.
        public const uint TerminalName = 199;      // "Security Authorization Console (Level 1 Clearance)"
        public const uint GateName = 307;          // "Bane Force Field Gate"

        /// <summary>Commander Vanduahl and his Kael, in their chamber from the start (Operation Overlord's places).</summary>
        public const uint VanduahlPool = 789130, KaelPool = 789131;
        public static readonly Vector3 VanduahlAt = new(72f, 8.45f, -16f), KaelAt = new(64f, 8.67f, -16f);

        // Colonel Herring.
        public const uint Herring = A.Herring;
        public const uint BrannMaleClass = 7776;             // NPC_Brann_Swapset_Male
        public const uint HerringWas = A.MaleClass;
        public const uint Black = 0xFF141414, Grey = 0xFF808080;
        /// <summary>His tint (creature_tint, alpha-blue-green-red as Color.Hue): a blue.</summary>
        public const uint HerringBlue = 0xFFD06030;

        public static readonly Slot[] HerringLook =
        {
            new(2, 7259, Black),     // CreatureSwap_Brann_Soldier_1_Feet: thick black boots
            new(3, 7258, Grey),      // CreatureSwap_Brann_Soldier_1_Hands
            new(15, 7256, Black),    // CreatureSwap_Brann_Soldier_1_Torso: the black mesh top
            new(16, 7257, Grey),     // CreatureSwap_Brann_Soldier_1_Legs
            new(17, 7690, 1)         // CreatureSwap_Brann_Face_1_Male
        };

        // Outside, at the tunnel mouth.
        public const uint LauncherClass = 21873;           // UsableInertDestBaneMissileLauncherV01, "Missile Launcher"
        public const uint LauncherHitPoints = 1500;
        public const uint CrateClass = 7894;               // UsableTreasureDispBaneCrateV01
        public const uint CrateResetSeconds = 1800;

        public static readonly (uint Id, Vector3 At, double Rotation, string Comment)[] Launchers =
        {
            (789201, new(-195f, 682.1f, -297f), 1.57, "Lamna Armory tunnel mouth: Bane Missile Launcher, south"),
            (789202, new(-192f, 682.53f, -273f), 1.57, "Lamna Armory tunnel mouth: Bane Missile Launcher, north"),
        };

        public const uint Crate = 789301;
        public static readonly Vector3 CrateAt = new(-204f, 682.04f, -282f);
        public const double CrateRotation = 1.57;

        /// <summary>
        /// What is in the crate (world_container_item), each time it is opened: the lowest grade (CMN, quality 2)
        /// weapons whose bands hold the Armory's levels - a rifle, a shotgun, a machine gun and a pistol. Fixed
        /// items, not a roll: the ordinary loot tables' profiles are the Wilderness' frozen set.
        /// </summary>
        public static readonly (uint Template, string Name)[] CrateWeapons =
        {
            (862, "Weapon_Avatar_Rifle_Physical_CMN_31_to_35"),
            (953, "Weapon_Avatar_Shotgun_v1_Physical_CMN_32_to_36"),
            (1147, "Weapon_Avatar_MachineGun_Physical_CMN_33_to_37"),
            (3079, "Weapon_Avatar_Pistol_Physical_CMN_30_to_34"),
        };

        /// <summary>The Lamna Security Card: MisLamnaLockerKey (class 22136), "Lamna Security Card" in the client's names.</summary>
        public const uint SecurityCardTemplate = 45044, SecurityCardClass = 22136;

        /// <summary>Every Bane of the Armory that drops a Lamna Security Card: the garrison, the key bosses, Vanduahl and his Kael.</summary>
        public static IEnumerable<uint> CardCarriers() =>
            Garrison.SelectMany(g => g.Slots.Select(s => s.Creature))
                .Concat(new[] { Soldier35, A.Gaite, A.Kwel, A.Fearce, A.Vanduahl, A.Kael }).Distinct();

        // Operation Overlord's switch: its sequence no longer sets the personal pair down.
        private const string SwitchDone =
            "{\"$kind\":\"interaction\",\"enabled\":false,\"ifPresent\":false,\"operationKey\":\"switch-done\",\"role\":\"laser-door-switch\"}";
        private const string SetsThePairDown =
            ",{\"$kind\":\"ensure\",\"operationKey\":\"create-overlord\",\"role\":\"overlord\"}" +
            ",{\"$kind\":\"ensure\",\"operationKey\":\"create-kael\",\"role\":\"overlord-kael\"}";

        public static IEnumerable<string> Up()
        {
            // The Lightbender.
            yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                "action1, action2, action3, action4, action5, action6, action7, action8) " +
                $"SELECT {Lightbender}, 'Lightbender - Lamna Armory', {LightbenderClass}, 0, {LightbenderLevel}, {LightbenderHitPoints}, 0, 9, 5, " +
                $"{A.FearceRange}, {A.FearceQuill}, 0, 0, 0, 0, 0, 0 FROM entityclass e WHERE e.id = {LightbenderClass} " +
                $"AND EXISTS (SELECT 1 FROM creature_action a WHERE a.id = {A.FearceRange}) AND EXISTS (SELECT 1 FROM creature_action a WHERE a.id = {A.FearceQuill}) " +
                $"AND NOT EXISTS (SELECT 1 FROM creature x WHERE x.id = {Lightbender});";
            yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                $"SELECT {Lightbender}, 15, 15, 15, {LightbenderHitPoints}, {LightbenderArmor} FROM creature c WHERE c.id = {Lightbender} " +
                $"AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {Lightbender});";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                $"SELECT {Lightbender}, a.slot_id, a.Class_id, a.color FROM creature_appearance a WHERE a.id = {LightbenderLookOf} " +
                $"AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {Lightbender}) " +
                $"AND NOT EXISTS (SELECT 1 FROM creature_appearance x WHERE x.id = {Lightbender});";

            // The garrison, and the old pool's soldier.
            foreach (var g in Garrison)
                yield return SpawnPool(g.Id, Armory, g.At, g.Rotation, HostileRespawn, g.Radius, g.Slots);
            yield return $"UPDATE spawnpool SET creature_1_Id = {Soldier35} WHERE id = {OldThraxPool} AND map_context_id = {Armory} " +
                $"AND creature_1_Id = {OldThrax} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {Soldier35});";

            // Vanduahl and his Kael in their chamber.
            yield return SpawnPool(VanduahlPool, Armory, VanduahlAt, 1.5708, A.BossRespawn, 0, (A.Vanduahl, 1));
            yield return SpawnPool(KaelPool, Armory, KaelAt, 1.5708, A.BossRespawn, 0, (A.Kael, 1));
            yield return $"UPDATE mission_scene_binding SET bindings = REPLACE(bindings, {S(SwitchDone + SetsThePairDown)}, {S(SwitchDone)}) " +
                $"WHERE mission_id = {O.MissionId} AND content_revision = {S(PoolsMissionDataV1.Revision)} " +
                $"AND bindings LIKE {S("%" + SwitchDone + SetsThePairDown + "%")};";

            // Colonel Herring: a Brann.
            yield return $"UPDATE creature SET class_id = {BrannMaleClass} WHERE id = {Herring} AND class_id = {HerringWas};";
            yield return $"DELETE FROM creature_appearance WHERE id = {Herring} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {Herring} AND c.class_id = {BrannMaleClass});";
            foreach (var slot in HerringLook)
                yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                    $"SELECT {Herring}, {slot.Id}, {slot.ClassId}, {slot.Color} FROM creature c WHERE c.id = {Herring} AND c.class_id = {BrannMaleClass} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature_appearance x WHERE x.id = {Herring} AND x.slot_id = {slot.Id});";
            yield return $"INSERT INTO creature_tint (id, hue, hue2) SELECT {Herring}, {HerringBlue}, {HerringBlue} FROM creature c " +
                $"WHERE c.id = {Herring} AND c.class_id = {BrannMaleClass} AND NOT EXISTS (SELECT 1 FROM creature_tint x WHERE x.id = {Herring});";

            // Outside: the launchers and the crate.
            foreach (var (id, at, rotation, comment) in Launchers)
                yield return "INSERT INTO world_destructible (id, map_context_id, class_id, pos_x, pos_y, pos_z, rotation, hit_points, creature_id, creature_count, side, comment) " +
                    $"SELECT {id}, {Pools}, {LauncherClass}, {F(at.X)}, {F(at.Y)}, {F(at.Z)}, {N(rotation)}, {LauncherHitPoints}, 0, 0, 0, {S(comment)} " +
                    $"FROM map_info m WHERE m.map_context_id = {Pools} AND NOT EXISTS (SELECT 1 FROM world_destructible x WHERE x.id = {id});";

            yield return "INSERT INTO world_container (id, map_context_id, class_id, pos_x, pos_y, pos_z, rotation, loot_profile_key, cipher_level, reset_seconds, comment) " +
                $"SELECT {Crate}, {Pools}, {CrateClass}, {F(CrateAt.X)}, {F(CrateAt.Y)}, {F(CrateAt.Z)}, {N(CrateRotation)}, NULL, 0, {CrateResetSeconds}, " +
                "'Lamna Armory tunnel mouth: Bane Weapons Crate' " +
                $"FROM map_info m WHERE m.map_context_id = {Pools} AND NOT EXISTS (SELECT 1 FROM world_container x WHERE x.id = {Crate});";
            foreach (var (template, _) in CrateWeapons)
                yield return "INSERT INTO world_container_item (container_id, item_template_id, quantity) " +
                    $"SELECT {Crate}, {template}, 1 FROM itemtemplate t WHERE t.id = {template} " +
                    $"AND EXISTS (SELECT 1 FROM world_container c WHERE c.id = {Crate}) " +
                    $"AND NOT EXISTS (SELECT 1 FROM world_container_item x WHERE x.container_id = {Crate} AND x.item_template_id = {template});";
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM world_container_item WHERE container_id = {Crate};";
            yield return $"DELETE FROM world_container WHERE id = {Crate} AND map_context_id = {Pools};";
            foreach (var (id, _, _, _) in Launchers)
                yield return $"DELETE FROM world_destructible WHERE id = {id} AND map_context_id = {Pools} AND class_id = {LauncherClass};";

            // Herring as he was: the Snake Pit's officer uniform (PoolsLamnaArmoryNpcsV1).
            yield return $"DELETE FROM creature_tint WHERE id = {Herring} AND hue = {HerringBlue};";
            yield return $"UPDATE creature SET class_id = {HerringWas} WHERE id = {Herring} AND class_id = {BrannMaleClass};";
            yield return $"DELETE FROM creature_appearance WHERE id = {Herring} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {Herring} AND c.class_id = {HerringWas});";
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                $"SELECT {Herring}, a.slot_id, a.Class_id, a.color FROM creature_appearance a WHERE a.id = {A.OutfitOf} " +
                $"AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {Herring} AND c.class_id = {HerringWas}) " +
                $"AND NOT EXISTS (SELECT 1 FROM creature_appearance x WHERE x.id = {Herring});";

            yield return $"UPDATE mission_scene_binding SET bindings = REPLACE(bindings, {S(SwitchDone)}, {S(SwitchDone + SetsThePairDown)}) " +
                $"WHERE mission_id = {O.MissionId} AND content_revision = {S(PoolsMissionDataV1.Revision)} " +
                $"AND bindings NOT LIKE {S("%" + SetsThePairDown.Substring(1) + "%")} AND bindings LIKE {S("%" + SwitchDone + "%")};";
            foreach (var pool in new[] { KaelPool, VanduahlPool })
                yield return $"DELETE FROM spawnpool WHERE id = {pool} AND map_context_id = {Armory};";

            yield return $"UPDATE spawnpool SET creature_1_Id = {OldThrax} WHERE id = {OldThraxPool} AND map_context_id = {Armory} AND creature_1_Id = {Soldier35};";
            foreach (var g in Garrison)
                yield return $"DELETE FROM spawnpool WHERE id = {g.Id} AND map_context_id = {Armory};";

            yield return $"DELETE FROM creature_appearance WHERE id = {Lightbender};";
            yield return $"DELETE FROM creature_stat WHERE id = {Lightbender};";
            yield return $"DELETE FROM creature WHERE id = {Lightbender} AND class_id = {LightbenderClass} " +
                $"AND NOT EXISTS (SELECT 1 FROM spawnpool p WHERE {Lightbender} IN (p.creature_1_Id, p.creature_2_Id, p.creature_3_Id, p.creature_4_Id, p.creature_5_Id, p.creature_6_Id));";
        }

        private static string F(float value) => value.ToString("R", CultureInfo.InvariantCulture);

        private static string SpawnPool(uint id, uint map, Vector3 at, double rotation, uint respawn, double radius,
            params (uint Creature, uint Count)[] creatures)
        {
            var slots = creatures.Select(s => (s.Creature, Min: s.Count, Max: s.Count))
                .Concat(Enumerable.Repeat((Creature: 0U, Min: 0U, Max: 0U), 6)).Take(6).ToArray();
            var there = string.Concat(creatures.Skip(1).Select(s => $" AND EXISTS (SELECT 1 FROM creature x WHERE x.id = {s.Creature})"));

            return "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
                "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
                "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
                "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
                $"SELECT {id}, 0, 0, {respawn}, {F(at.X)}, {F(at.Y)}, {F(at.Z)}, {N(rotation)}, {map}, " +
                string.Join(", ", slots.Select(s => $"{s.Creature}, {s.Min}, {s.Max}")) + $", {N(radius)} " +
                $"FROM creature c WHERE c.id = {creatures[0].Creature}{there} AND NOT EXISTS (SELECT 1 FROM spawnpool x WHERE x.id = {id});";
        }
    }
}
