using System.Collections.Generic;

namespace Rasa.Services.Preloader
{
    /// <summary>
    /// The Thrax Soldier a Sentinel calls in (UstorYardBane.Reinforcement) fires 174/46, not 174/48
    /// (Sentinel_reinforcement_weapon).
    ///
    /// 174/48 plays an animation family the Thrax Soldier's skeleton does not have. CreatureAttackAnimations gave every
    /// Thrax Soldier 174/46 for that, Thrax Soldier - Plateau (531082) among them; UstorYardBane wrote its reinforcement,
    /// made from that soldier, with the 174/48 the soldier had before.
    ///
    /// Plain SQL, valid on SQLite and MySQL. Up changes the action only from 174/48, Down only from 174/46.
    /// </summary>
    public static class SentinelReinforcementWeapon
    {
        public const uint Action = 750323;      // UstorYardBane.Actions: "Sentinel reinforcement weapon"
        public const uint ActionId = 174, WasArg = 48, NowArg = 46;

        public static IEnumerable<string> Up()
        {
            yield return Arg(WasArg, NowArg);
        }

        public static IEnumerable<string> Down()
        {
            yield return Arg(NowArg, WasArg);
        }

        private static string Arg(uint from, uint to) =>
            $"UPDATE creature_action SET action_arg_id = {to} WHERE id = {Action} AND action_id = {ActionId} AND action_arg_id = {from};";
    }
}
