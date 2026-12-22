using System.Collections.Generic;
using System.Globalization;

namespace Rasa.Services.Preloader
{
    using Structures.World;

    /// <summary>
    /// Edmund Range's medics (Edmund_range_medics), as the range's design has them: a hospital
    /// vendor in the staging area with no hospital, one in each team's base with its hospital,
    /// and one at each of the East and West control points with theirs - "When the Hospital
    /// Vendor is killed, the Hospital Respawn is deactivated", with "a 5 minute respawn timer".
    ///
    /// The service NPCs the map's markers gave (ServiceNpcCreaturePreloader, 500314-500317) are
    /// the hospitals' medics, under names picked for them. The client has the range's own, among
    /// its other people (creaturenamelanguage 10713-10725): Team Medic Rios and Team Medic Aybar,
    /// the teams' (Red's and Blue's here: which is whose the client does not say); Field Medic
    /// Davidson and Field Medic Jung, the points' (Whiskey's and Echo's); and Medical Supplier
    /// Oshiro, who is not placed at all, for the staging area.
    ///
    /// - The four take the range's names.
    /// - Whiskey's and Echo's medic (500317, 500315) are their points' (control_point_link kind 7):
    ///   their pools are a control point's (mode 1), set down only while a team holds the point
    ///   (Battlegrounds), and back <see cref="MedicRespawn"/> after they are killed. They are
    ///   killed by the other team: level 48 with a level-48 turret's health (EdmundRangeDefenses)
    ///   in place of the 555 of a town's medic, whom nobody fights.
    /// - Medical Supplier Oshiro (<see cref="Oshiro"/>) is a copy of the Blue base medic - his
    ///   class, appearance and stock - by the staging area's medical crates, with no hospital.
    ///
    /// Plain SQL, valid on SQLite and MySQL alike. A row changes only from what this found, a new
    /// one goes in only where its id is free; Down puts back only what is still as Up left it.
    /// </summary>
    public static class EdmundRangeMedics
    {
        public const uint MapContextId = EdmundRangeSeed.MapContextId;

        /// <summary>The service NPCs and their spawn pools (one id for both, ServiceNpcSpawnpoolPreloader).</summary>
        public const uint BlueMedic = 500314, EchoMedic = 500315, RedMedic = 500316, WhiskeyMedic = 500317;

        /// <summary>The staging area's medic, and his spawn pool.</summary>
        public const uint Oshiro = 595011, OshiroPool = 595011;

        /// <summary>A point medic's spawn pool's respawn time, in tenths of a second: five minutes.</summary>
        public const uint MedicRespawn = 3000;

        /// <summary>What the service NPC pools were given.</summary>
        public const uint WasRespawn = 20;

        public const uint WasLevel = 5, WasHealth = 555, MedicLevel = 48, MedicHealth = 50454;

        /// <summary>Medical Supplier Oshiro (creaturenamelanguage).</summary>
        public const uint OshiroName = 10717;

        /// <summary>Where Oshiro stands: beside the medical crates, facing the way in.</summary>
        public const double OshiroX = -36.0, OshiroY = 363.6, OshiroZ = -389.4, OshiroRotation = 1.5708;

        public sealed record Rename(uint Creature, uint From, uint To, string Name);

        public static readonly Rename[] Names =
        {
            new(RedMedic, 9751, 10713, "Team Medic Rios"),
            new(BlueMedic, 9743, 10714, "Team Medic Aybar"),
            new(WhiskeyMedic, 9794, 10715, "Field Medic Davidson"),
            new(EchoMedic, 9750, 10716, "Field Medic Jung")
        };

        /// <summary>The points' medics: the point, and the medic's creature and pool.</summary>
        public static readonly (uint Point, uint Medic)[] PointMedics =
        {
            (EdmundRangeSeed.WhiskeyId, WhiskeyMedic),
            (EdmundRangeSeed.EchoId, EchoMedic)
        };

        public static IEnumerable<string> Up()
        {
            foreach (var r in Names)
                yield return $"UPDATE {CreatureEntry.TableName} SET name_id = {r.To} WHERE id = {r.Creature} AND name_id = {r.From};";

            foreach (var (point, medic) in PointMedics)
            {
                yield return $"UPDATE {CreatureEntry.TableName} SET level = {MedicLevel}, max_hp = {MedicHealth} " +
                    $"WHERE id = {medic} AND level = {WasLevel} AND max_hp = {WasHealth};";
                yield return $"UPDATE spawnpool SET mode = 1, respown_time = {MedicRespawn} " +
                    $"WHERE id = {medic} AND map_context_id = {MapContextId} AND creature_1_Id = {medic} AND mode = 0 AND respown_time = {WasRespawn};";
                yield return $"INSERT INTO {ControlPointLinkEntry.TableName} (control_point_id, kind, object_id) " +
                    $"SELECT {point}, {ControlPointLinkEntry.KindServicePool}, s.id FROM spawnpool s " +
                    $"WHERE s.id = {medic} AND s.map_context_id = {MapContextId} AND s.creature_1_Id = {medic} " +
                    $"AND EXISTS (SELECT 1 FROM {ControlPointEntry.TableName} p WHERE p.id = {point}) " +
                    $"AND NOT EXISTS (SELECT 1 FROM {ControlPointLinkEntry.TableName} l WHERE l.control_point_id = {point} " +
                    $"AND l.kind = {ControlPointLinkEntry.KindServicePool} AND l.object_id = {medic});";
            }

            // Oshiro: the Blue base medic's row, appearance and stock, under his own name.
            yield return $"INSERT INTO {CreatureEntry.TableName} (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                "action1, action2, action3, action4, action5, action6, action7, action8) " +
                $"SELECT {Oshiro}, 'Medical Supplier Oshiro: Edmund Range staging', class_id, faction, level, max_hp, {OshiroName}, run_speed, walk_speed, " +
                $"action1, action2, action3, action4, action5, action6, action7, action8 FROM {CreatureEntry.TableName} c " +
                $"WHERE c.id = {BlueMedic} AND NOT EXISTS (SELECT 1 FROM {CreatureEntry.TableName} x WHERE x.id = {Oshiro});";
            yield return $"INSERT INTO {CreatureAppearanceEntry.TableName} (id, slot_id, Class_id, color) " +
                $"SELECT {Oshiro}, a.slot_id, a.Class_id, a.color FROM {CreatureAppearanceEntry.TableName} a " +
                $"WHERE a.id = {BlueMedic} AND EXISTS (SELECT 1 FROM {CreatureEntry.TableName} c WHERE c.id = {Oshiro}) " +
                $"AND NOT EXISTS (SELECT 1 FROM {CreatureAppearanceEntry.TableName} x WHERE x.id = {Oshiro});";
            yield return $"INSERT INTO {VendorEntry.TableName} (id, package_id) " +
                $"SELECT {Oshiro}, v.package_id FROM {VendorEntry.TableName} v " +
                $"WHERE v.id = {BlueMedic} AND EXISTS (SELECT 1 FROM {CreatureEntry.TableName} c WHERE c.id = {Oshiro}) " +
                $"AND NOT EXISTS (SELECT 1 FROM {VendorEntry.TableName} x WHERE x.id = {Oshiro});";
            yield return $"INSERT INTO {VendorItemEntry.TableName} (id, item_template_id) " +
                $"SELECT {Oshiro}, i.item_template_id FROM {VendorItemEntry.TableName} i " +
                $"WHERE i.id = {BlueMedic} AND EXISTS (SELECT 1 FROM {CreatureEntry.TableName} c WHERE c.id = {Oshiro}) " +
                $"AND NOT EXISTS (SELECT 1 FROM {VendorItemEntry.TableName} x WHERE x.id = {Oshiro});";
            yield return $"INSERT INTO {VendorPriceEntry.TableName} (id, item_price) " +
                $"SELECT {Oshiro}, p.item_price FROM {VendorPriceEntry.TableName} p " +
                $"WHERE p.id = {BlueMedic} AND EXISTS (SELECT 1 FROM {CreatureEntry.TableName} c WHERE c.id = {Oshiro}) " +
                $"AND NOT EXISTS (SELECT 1 FROM {VendorPriceEntry.TableName} x WHERE x.id = {Oshiro});";
            yield return "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
                "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
                "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
                "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
                $"SELECT {OshiroPool}, 0, 0, {WasRespawn}, {N(OshiroX)}, {N(OshiroY)}, {N(OshiroZ)}, {N(OshiroRotation)}, {MapContextId}, {Oshiro}, 1, 1, " +
                "0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0, 0 " +
                $"FROM {CreatureEntry.TableName} c WHERE c.id = {Oshiro} AND NOT EXISTS (SELECT 1 FROM spawnpool x WHERE x.id = {OshiroPool});";
        }

        public static IEnumerable<string> Down()
        {
            yield return $"DELETE FROM spawnpool WHERE id = {OshiroPool} AND map_context_id = {MapContextId} AND creature_1_Id = {Oshiro};";
            yield return $"DELETE FROM {VendorPriceEntry.TableName} WHERE id = {Oshiro};";
            yield return $"DELETE FROM {VendorItemEntry.TableName} WHERE id = {Oshiro};";
            yield return $"DELETE FROM {VendorEntry.TableName} WHERE id = {Oshiro};";
            yield return $"DELETE FROM {CreatureAppearanceEntry.TableName} WHERE id = {Oshiro};";
            yield return $"DELETE FROM {CreatureEntry.TableName} WHERE id = {Oshiro} AND name_id = {OshiroName};";

            foreach (var (point, medic) in PointMedics)
            {
                yield return $"DELETE FROM {ControlPointLinkEntry.TableName} WHERE control_point_id = {point} " +
                    $"AND kind = {ControlPointLinkEntry.KindServicePool} AND object_id = {medic};";
                yield return $"UPDATE spawnpool SET mode = 0, respown_time = {WasRespawn} " +
                    $"WHERE id = {medic} AND map_context_id = {MapContextId} AND creature_1_Id = {medic} AND mode = 1 AND respown_time = {MedicRespawn};";
                yield return $"UPDATE {CreatureEntry.TableName} SET level = {WasLevel}, max_hp = {WasHealth} " +
                    $"WHERE id = {medic} AND level = {MedicLevel} AND max_hp = {MedicHealth};";
            }

            foreach (var r in Names)
                yield return $"UPDATE {CreatureEntry.TableName} SET name_id = {r.From} WHERE id = {r.Creature} AND name_id = {r.To};";
        }

        private static string N(double value) => value.ToString("0.0###", CultureInfo.InvariantCulture);
    }
}
