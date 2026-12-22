using System.Collections.Generic;
using System.Linq;

namespace Rasa.Services.Preloader
{
    using Structures.World;

    /// <summary>
    /// Edmund Range's medics' health and stock (Edmund_range_medic_goods).
    ///
    /// Whiskey's and Echo's medics stay the other team's to kill, and their points' hospitals stay
    /// closed while they are dead (Edmund_range_medics, Battlegrounds); but at a level-48 turret's
    /// 50454 health one level 50 player brings either down in a few seconds (a level 50 rifle hits
    /// for 4500 to 7500 every 0.8 s). They take <see cref="MedicHealth"/>: over a minute of the best
    /// level 50 rifle's uninterrupted fire, and a squad's concerted push.
    ///
    /// Their stock. Every medical vendor (vendor package 87, the client's MEDICAL_SUPPLIES) was
    /// given the same seven things (ServiceNpcVendorItemPreloader): battery ammo, a level 1-5
    /// rifle, a level 5-9 repair tool and healing disc, and the lowest pharmaceuticals - nothing
    /// a level 45 player in the range uses. The five here (the four hospital medics and Medical
    /// Supplier Oshiro) sell the range's level instead: the level 45 and 50 medpacks, the two
    /// top grades of pharmaceuticals and the medical micromech, and the common healing discs,
    /// area and direct, of 45-49 and 50. The Personal Waypoint items every medic sells
    /// (PersonalWaypointStock) stay.
    ///
    /// Plain SQL, valid on SQLite and MySQL alike. The health changes only from what
    /// Edmund_range_medics gave. The seven's rows are changed where they stand, each only from
    /// what it sold, and the rest go in only beside them; Down takes those out and gives each row
    /// back what it sold, in its place, and the medics their 50454.
    /// </summary>
    public static class EdmundRangeMedicGoods
    {
        /// <summary>The points' medics' health.</summary>
        public const uint MedicHealth = 750000;

        public static readonly uint[] Medics =
        {
            EdmundRangeMedics.RedMedic, EdmundRangeMedics.BlueMedic, EdmundRangeMedics.WhiskeyMedic, EdmundRangeMedics.EchoMedic,
            EdmundRangeMedics.Oshiro
        };

        /// <summary>The seven every medical vendor was given (ServiceNpcVendorItemPreloader), in its order.</summary>
        public static readonly uint[] WasStock = { 3869, 110841, 636, 110907, 45109, 56, 2229 };

        /// <summary>What the range's medics sell: item template, and what it is.</summary>
        public static readonly (uint Template, string What)[] Stock =
        {
            (45066, "Consumable_Medpack_09A_45"),
            (45067, "Consumable_Medpack_09B_45"),
            (45068, "Consumable_Medpack_09C_45"),
            (45069, "Consumable_Medpack_10A_50"),
            (45070, "Consumable_Medpack_10B_50"),
            (45071, "Consumable_Medpack_10C_50"),
            (110909, "Ammo_Pharmaceutical_4_Select_Grade"),
            (110910, "Ammo_Pharmaceutical_5_Elite_Grade"),
            (45109, "Ammo_Micromech_5_Medical_Grade"),
            (110849, "Tool_Avatar_Healing_Disc_Area_CMN_45_to_49"),
            (110850, "Tool_Avatar_Healing_Disc_Area_CMN_50_to_50"),
            (3949, "Tool_Avatar_Healing_Disc_Direct_CMN_45_to_49"),
            (3954, "Tool_Avatar_Healing_Disc_Direct_CMN_50_to_50")
        };

        /// <summary>What goes, of the seven: what the new stock does not have too.</summary>
        public static uint[] Dropped => WasStock.Where(t => Stock.All(s => s.Template != t)).ToArray();

        /// <summary>What comes in: the new stock that was not in the seven.</summary>
        public static uint[] Added => Stock.Select(s => s.Template).Where(t => !WasStock.Contains(t)).ToArray();

        /// <summary>Each of the seven that goes, and what its row sells instead.</summary>
        public static (uint From, uint To)[] Replaced => Dropped.Zip(Added, (from, to) => (from, to)).ToArray();

        /// <summary>The new stock past what the seven's rows hold.</summary>
        public static uint[] Extra => Added.Skip(Dropped.Length).ToArray();

        /// <summary>
        /// How many of these the vendor sells, as a derived table: MySQL refuses a subquery on the
        /// table a DELETE is taking rows out of (error 1093), and takes one on a table made from it.
        /// </summary>
        private static string Sells(uint medic, IEnumerable<uint> templates) =>
            $"(SELECT COUNT(*) FROM (SELECT item_template_id FROM {VendorItemEntry.TableName} WHERE id = {medic} " +
            $"AND item_template_id IN ({string.Join(", ", templates)})) AS sold)";

        public static IEnumerable<string> Up()
        {
            foreach (var (_, medic) in EdmundRangeMedics.PointMedics)
                yield return $"UPDATE {CreatureEntry.TableName} SET max_hp = {MedicHealth} " +
                    $"WHERE id = {medic} AND level = {EdmundRangeMedics.MedicLevel} AND max_hp = {EdmundRangeMedics.MedicHealth};";

            foreach (var medic in Medics)
            {
                // The seven's rows become the new stock where they stand, so that Down can give them
                // back in their places; the rest of the new stock goes in after them.
                foreach (var (from, to) in Replaced)
                    yield return $"UPDATE {VendorItemEntry.TableName} SET item_template_id = {to} " +
                        $"WHERE id = {medic} AND item_template_id = {from} AND {Sells(medic, new[] { to })} = 0;";

                foreach (var template in Extra)
                    yield return $"INSERT INTO {VendorItemEntry.TableName} (id, item_template_id) " +
                        $"SELECT v.id, t.id FROM {VendorEntry.TableName} v JOIN {ItemTemplateEntry.TableName} t ON t.id = {template} " +
                        $"WHERE v.id = {medic} AND {Sells(medic, Replaced.Select(r => r.To))} = {Replaced.Length} " +
                        $"AND NOT EXISTS (SELECT 1 FROM {VendorItemEntry.TableName} x WHERE x.id = {medic} AND x.item_template_id = {template});";
            }
        }

        public static IEnumerable<string> Down()
        {
            foreach (var medic in Medics)
            {
                foreach (var template in Extra)
                    yield return $"DELETE FROM {VendorItemEntry.TableName} WHERE id = {medic} AND item_template_id = {template} " +
                        $"AND {Sells(medic, Replaced.Select(r => r.To))} = {Replaced.Length};";

                foreach (var (from, to) in Replaced)
                    yield return $"UPDATE {VendorItemEntry.TableName} SET item_template_id = {from} " +
                        $"WHERE id = {medic} AND item_template_id = {to} AND {Sells(medic, new[] { from })} = 0;";
            }

            foreach (var (_, medic) in EdmundRangeMedics.PointMedics)
                yield return $"UPDATE {CreatureEntry.TableName} SET max_hp = {EdmundRangeMedics.MedicHealth} " +
                    $"WHERE id = {medic} AND level = {EdmundRangeMedics.MedicLevel} AND max_hp = {MedicHealth};";
        }
    }
}
