using System.Collections.Generic;

namespace Rasa.Services.Preloader
{
    /// <summary>
    /// The Hunters two instances' rows were put in without their shield in the weapon slot
    /// (More_hunter_shields): the Treeback Camp's Treeback Hunter (785022) and Hunter Lord Cromak
    /// (785031), and Tahrendra Base's Hunter (786014). With no creature_appearance they were
    /// unarmed: never sent WeaponReady, no shield drawn, and none to reflect with.
    /// Weapon_Creature_Hunter, as HunterShields gave the world's Hunters and InstanceCreatureKits
    /// the Timora Mines' and Crater Lake's.
    ///
    /// Plain SQL for both providers. Guarded: a weapon slot that is filled is left as it is; Down
    /// takes off only what this put on.
    /// </summary>
    public static class MoreHunterShields
    {
        public static readonly uint[] Hunters = { TreebackCampContent.Hunter, TreebackCampContent.Cromak, TahrendraBaseContent.Hunter };

        private static string Ids => string.Join(", ", Hunters);

        public static IEnumerable<string> Up()
        {
            yield return "INSERT INTO creature_appearance (id, slot_id, Class_id, color) " +
                $"SELECT c.id, {HunterShields.WeaponSlot}, {HunterShields.Shield}, {HunterShields.Color} FROM creature c " +
                $"WHERE c.id IN ({Ids}) AND c.class_id IN (10166, 10327) " +
                $"AND NOT EXISTS (SELECT 1 FROM creature_appearance a WHERE a.id = c.id AND a.slot_id = {HunterShields.WeaponSlot});";
        }

        public static IEnumerable<string> Down()
        {
            yield return "DELETE FROM creature_appearance " +
                $"WHERE id IN ({Ids}) AND slot_id = {HunterShields.WeaponSlot} AND Class_id = {HunterShields.Shield};";
        }
    }
}
