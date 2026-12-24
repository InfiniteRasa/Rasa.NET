using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using static Rasa.Services.Preloader.DynamicDropshipsContent;

namespace Rasa.Services.Preloader
{
    /// <summary>
    /// Torden Abyss, map 2028. The December 2007 attack frequency notes include Abyss.
    /// The point positions and service links come from ControlPointSeed. Pads, troop counts,
    /// stats and timers are estimates following the other open zones.
    /// </summary>
    public static class AbyssDynamicDropshipsContent
    {
        public const uint MapId = 2028, Dybukkar = 32, Charon = 33;
        public const uint IdMin = 692600, IdMax = 692699;
        public const uint Rifleman = 692601, MachineGunner = 692602, Mech = 692603;

        // Howling Maw Thrax, levels 43-44 with a level 46 commander (World creature rows).
        public const uint ThraxSoldier = 531029, ThraxGrenadier = 531030, ThraxTechnician = 531031,
            Caretaker = 531032, ThraxCommander = 531033;

        // The Pools' wave table (ESTIMATE): 28-33 Bane with the commander.
        private static readonly Troop[][][] Waves =
        {
            new[] { new[] { new Troop(ThraxSoldier, 3, 4), new Troop(ThraxGrenadier, 1, 1) },
                    new[] { new Troop(ThraxSoldier, 3, 3), new Troop(ThraxGrenadier, 1, 1) } },
            new[] { new[] { new Troop(ThraxSoldier, 2, 3), new Troop(ThraxGrenadier, 2, 2), new Troop(Caretaker, 1, 1) },
                    new[] { new Troop(ThraxSoldier, 2, 3), new Troop(ThraxGrenadier, 1, 1), new Troop(ThraxTechnician, 1, 1) } },
            new[] { new[] { new Troop(ThraxSoldier, 4, 4), new Troop(Caretaker, 1, 1), new Troop(ThraxGrenadier, 0, 1) },
                    new[] { new Troop(ThraxSoldier, 2, 3), new Troop(ThraxGrenadier, 2, 2), new Troop(ThraxTechnician, 1, 1) } }
        };

        // As every earlier zone's (ESTIMATE there): 3 riflemen and a machine gunner; the sortie "a single AFS Mech and a
        // fire team of 3-4 flunkies" (IGN Vault / planettr, 2007-12).
        private static readonly Troop[] Relief = { new(Rifleman, 3, 3), new(MachineGunner, 1, 1) };
        // The fire team one over retail's 3-4, 4 riflemen and a machine gunner (ESTIMATE; see the Marshes').
        private static readonly Troop[] SortieSquad = { new(Mech, 1, 1), new(Rifleman, 4, 4), new(MachineGunner, 1, 1) };

        private static LandingZoneAssaultContent.Drop Toward(Vector3 at, Vector3 point) =>
            new(at, Math.Atan2(-(point.X - at.X), -(point.Z - at.Z)));

        private static Assault Plan(uint point, Vector3 flag, int delay, Vector3 left, Vector3 right,
            Vector3 pad, Vector3 post) => new()
        {
            MapId = AbyssDynamicDropshipsContent.MapId, PointId = point, FirstDelaySeconds = delay,
            PeriodSeconds = 2700, WaveSeconds = 90, LifetimeSeconds = 900, SortieFirstDelaySeconds = 450,
            Drops = new[] { Toward(left, flag), Toward(right, flag) },
            Waves = Waves, Boss = ThraxCommander, Relief = Relief, Sortie = SortieSquad,
            ReliefPad = Toward(pad, flag), ReliefPost = post
        };

        // ESTIMATE. Leave Charon's quest hub quiet for the first 30 minutes. Dybukkar has
        // four mortars on the southern approach. Both ships line up on the bridge because
        // the route from the eastern bank takes the AFS sortie through the lava channel.
        public static readonly Assault[] Assaults =
        {
            Plan(Dybukkar, new(181.27f, 558.685f, 462.914f), 900,
                new(181.27f, 544.05f, 388.91f), new(182.27f, 540.68f, 328.91f),
                new(155.27f, 550.11f, 488.91f), new(165.27f, 550.22f, 488.91f)),
            Plan(Charon, new(-37.081f, 534.826f, -144.379f), 1800,
                new(-11.08f, 534.3f, -48.38f), new(-33.08f, 533.81f, -242.38f),
                new(-45.08f, 534.11f, -122.38f), new(-37.20f, 534.71f, -130.40f))
        };

        // The fenced yard at Charon also has six fixed turret mounts. Keep the delivery
        // spots clear of the hospital and waypoint. Respawn intervals are in tenths of a second.
        public static readonly (uint Id, uint Point, Troop Troop, Vector3 At, int RespawnTenths)[] Garrison =
        {
            (692610, Dybukkar, new(Rifleman, 3, 3), new(159.27f, 550.11f, 438.91f), 3000),
            (692611, Dybukkar, new(Rifleman, 3, 3), new(205.27f, 550.11f, 440.91f), 3000),
            (692612, Dybukkar, new(Rifleman, 4, 4), new(183.27f, 551.19f, 490.91f), 3000),
            (692613, Dybukkar, new(MachineGunner, 1, 1), new(215.27f, 550.03f, 466.91f), 3000),
            (692614, Dybukkar, new(MachineGunner, 1, 1), new(179.27f, 551.54f, 438.91f), 3000),
            (692615, Dybukkar, new(Mech, 1, 1), new(131.27f, 550.11f, 482.91f), 6000),
            (692616, Dybukkar, new(Mech, 1, 1), new(193.27f, 550.11f, 432.91f), 6000),
            (692617, Dybukkar, new(Mech, 1, 1), new(171.27f, 550.11f, 428.91f), 6000),
            (692618, Dybukkar, new(Mech, 1, 1), new(199.27f, 550.8f, 488.91f), 6000),
            (692620, Charon, new(Rifleman, 3, 3), new(-27.08f, 534.22f, -104.38f), 3000),
            (692621, Charon, new(Rifleman, 3, 3), new(-53.08f, 534.11f, -152.38f), 3000),
            (692622, Charon, new(Rifleman, 2, 2), new(-29.08f, 534.11f, -126.38f), 3000),
            (692623, Charon, new(MachineGunner, 1, 1), new(-43.08f, 534.11f, -132.38f), 3000),
            (692624, Charon, new(MachineGunner, 1, 1), new(-19.08f, 534.28f, -170.38f), 3000),
            (692625, Charon, new(Mech, 1, 1), new(-47.08f, 534.11f, -136.38f), 6000),
            (692626, Charon, new(Mech, 1, 1), new(-19.08f, 534.3f, -100.38f), 6000),
        };

        public static IEnumerable<string> Up() => DynamicDropshipsContent.Guarded(Rows());

        private static IEnumerable<string> Rows()
        {
            // ESTIMATE. At full level-scaled strength both camps lost no defenders in the first
            // two waves. Halve mobile AFS health and weapon damage to give players a reason
            // to intervene. Armour, fixed turrets and the Bane waves keep their original values.
            yield return "INSERT INTO creature_action (id,description,action_id,action_arg_id,range_min,range_max,cooldown,windup,min_damage,max_damage,damage_type) VALUES " +
                "(692601,'Abyss AFS rifle',1,134,1,35,800,0,254,378,1)," +
                "(692602,'Abyss AFS machine gun',149,1,1,30,500,0,156,254,1)," +
                "(692603,'Abyss AFS mech minigun',1,224,1,30,400,0,156,234,1);";
            yield return "INSERT INTO creature (id,comment,class_id,faction,level,max_hp,name_id,run_speed,walk_speed,action1,action2,action3,action4,action5,action6,action7,action8) VALUES " +
                "(692601,'Abyss control point AFS Rifleman',29423,1,44,10956,8717,7,2,692601,0,0,0,0,0,0,0)," +
                "(692602,'Abyss control point AFS Machine Gunner',29433,1,44,10956,8719,7,2,692602,0,0,0,0,0,0,0)," +
                "(692603,'Abyss control point AFS Mech Defender',10235,1,46,46087,10736,9,5,692603,0,0,0,0,0,0,0);";
            yield return "INSERT INTO creature_stat (id,body,mind,spirit,health,armor) VALUES " +
                "(692601,15,15,15,10956,668),(692602,15,15,15,10956,668),(692603,30,30,30,46087,1406);";
            yield return "INSERT INTO creature_appearance (id,slot_id,class_id,color) VALUES (692601,13,27220,1),(692602,13,20535,1);";
            foreach (var pool in Garrison)
                yield return "INSERT INTO spawnpool (id,mode,anim_type,respown_time,pos_x,pos_y,pos_z,rotation,map_context_id," +
                    "creature_1_Id,creature_1_min_count,creature_1_max_count,creature_2_Id,creature_2_min_count,creature_2_max_count," +
                    "creature_3_Id,creature_3_min_count,creature_3_max_count,creature_4_Id,creature_4_min_count,creature_4_max_count," +
                    "creature_5_Id,creature_5_min_count,creature_5_max_count,creature_6_Id,creature_6_min_count,creature_6_max_count,radius) VALUES " +
                    $"({pool.Id},1,2,{pool.RespawnTenths},{N(pool.At.X)},{N(pool.At.Y)},{N(pool.At.Z)},0,{MapId},{pool.Troop.Creature},{pool.Troop.Min},{pool.Troop.Max}," +
                    "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,3);";
            yield return "INSERT INTO control_point_link (control_point_id,kind,object_id) VALUES " +
                string.Join(",", Garrison.Select(p => $"({p.Point},2,{p.Id})")) + ";";
        }

        public static IEnumerable<string> Down()
        {
            var pools = string.Join(",", Garrison.Select(p => p.Id));
            yield return $"DELETE FROM control_point_link WHERE control_point_id IN ({Dybukkar},{Charon}) AND kind=2 AND object_id IN ({pools});";
            yield return $"DELETE FROM spawnpool WHERE map_context_id={MapId} AND id IN ({pools});";
            yield return "DELETE FROM creature_appearance WHERE id BETWEEN 692601 AND 692603;";
            yield return "DELETE FROM creature_stat WHERE id BETWEEN 692601 AND 692603;";
            yield return "DELETE FROM creature WHERE id BETWEEN 692601 AND 692603;";
            yield return "DELETE FROM creature_action WHERE id BETWEEN 692601 AND 692603;";
        }

        private static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
