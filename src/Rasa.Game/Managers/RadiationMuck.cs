using System;
using System.Linq;
using System.Numerics;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Packets.MapChannel.Server;
    using Structures;

    /// <summary>
    /// The Bane goo poisons. The client has the effect and nothing else: RADIATION_POISON 200, a
    /// DamageOverTime (gameeffects/radiationpoison.py RadiationPoisonEffect: hostile, not to be
    /// clicked off) drawn at level 1 (gameeffectdata.specialFX), ticked with [(targetId, rawInfo)]
    /// which it floats on the target as damage. Ten Ton Hammer's walkthrough of Ustor Yard warns of
    /// it (the user, 2026-11-28), and the yard's prisoner wants a Bane stim pack to get through it.
    /// A client never says it is in the goo, so the server looks: the goo lakes are MuckSurfaces,
    /// from the client's .map files.
    ///
    /// The goo is waded in, not stood on: under a goo lake the navmesh is the bed, half a metre and
    /// more below the goo as it is drawn (Ustor Yard: 0.45-0.8 m). So a player is in the goo when
    /// they are over a lake's footprint, no more than <see cref="Above"/> over its surface and no
    /// more than <see cref="Depth"/> under it. A lake's plane runs on under the ground around it, and
    /// ground higher than that is not goo; a room deeper under it is not either.
    ///
    /// Ours, the client saying nothing of it (LavaDamage's way):
    ///  - the first dose is at once, and then one every three seconds for as long as they stay;
    ///    stepping out and back in does not bring the next one forward or put it off;
    ///  - a dose is rolled between <see cref="DamageMin"/> and <see cref="DamageMax"/>, whatever the
    ///    player's level - a fifth of a lava burn's, for the yard's level-30 players;
    ///  - it is Environmental: no resistance takes it, a shield and armour take it before health as
    ///    any hit (ActorManager.Damage), and it kills;
    ///  - it is from nobody, and nobody has the kill;
    ///  - it is not a debuff anyone put there (GameEffect.Environmental): Cure neither keeps it off nor
    ///    takes it off;
    ///  - Radiation Poison stays on for <see cref="LeaveGraceMs"/> after the last time they were found
    ///    in the goo;
    ///  - players only: the yard's Bane walk through their own goo.
    /// </summary>
    public static class RadiationMuck
    {
        public const int EffectTypeId = 200;        // RADIATION_POISON

        /// <summary>gameeffectdata.specialFX has the effect's FX at this level and no other.</summary>
        public const uint EffectLevel = 1;

        /// <summary>Ours: a dose every three seconds, as lava burns.</summary>
        public const int IntervalMs = 3000;

        /// <summary>Ours: a dose's least and most.</summary>
        public const int DamageMin = 100;
        public const int DamageMax = 200;

        /// <summary>Ours: how far over the goo's surface feet may be and still be in it.</summary>
        public const float Above = 0.1f;

        /// <summary>Ours: how far under the goo's surface feet may be and still be in it: the bed and a little more.</summary>
        public const float Depth = 2f;

        /// <summary>Ours: how long Radiation Poison stays on after the last time they were found in the goo.</summary>
        public const long LeaveGraceMs = 1000;

        /// <summary>A dose's roll, from the least to the most inclusive; a test's to replace.</summary>
        internal static Func<int, int, int> Roll { get; set; } = (min, max) => Random.Shared.Next(min, max + 1);

        /// <summary>The clock; a test's to replace.</summary>
        internal static Func<long> Now { get; set; } = () => Environment.TickCount64;

        /// <summary>Puts the roll and the clock back; a test's.</summary>
        internal static void Reset()
        {
            Roll = (min, max) => Random.Shared.Next(min, max + 1);
            Now = () => Environment.TickCount64;
        }

        /// <summary>Whether a point on the map is in its goo.</summary>
        public static bool InMuck(string mapName, Vector3 position)
        {
            if (mapName == null || !MuckSurfaces.ByMap.TryGetValue(mapName, out var lakes))
                return false;

            foreach (var lake in lakes)
                if (position.Y <= lake.SurfaceY + Above && position.Y >= lake.SurfaceY - Depth && lake.Covers(position.X, position.Z))
                    return true;

            return false;
        }

        /// <summary>Radiation Poison on a player, if it is.</summary>
        public static GameEffect PoisonOn(Manifestation player) =>
            player?.ActiveEffects.Values.FirstOrDefault(effect => effect.TypeId == EffectTypeId && effect.Environmental);

        /// <summary>One accepted Move: where the player is now.</summary>
        public static void OnMove(Client client)
        {
            var mapChannel = client?.Player?.MapChannel;

            if (mapChannel != null && HasMuck(mapChannel))
                Check(mapChannel, client, Now());
        }

        /// <summary>Everyone on the map, moving or not: who is in the goo and who has left it.</summary>
        public static void Worker(MapChannel mapChannel)
        {
            if (mapChannel == null || !HasMuck(mapChannel))
                return;

            var now = Now();

            foreach (var client in mapChannel.ClientList.ToArray())
                if (ReferenceEquals(client?.Player?.MapChannel, mapChannel))
                    Check(mapChannel, client, now);
        }

        private static bool HasMuck(MapChannel mapChannel) =>
            mapChannel.MapInfo?.MapName != null && MuckSurfaces.ByMap.ContainsKey(mapChannel.MapInfo.MapName);

        private static void Check(MapChannel mapChannel, Client client, long now)
        {
            var player = client.Player;
            var contact = player.Muck;
            var alive = player.State != CharacterState.Dead && player.State != CharacterState.Dying;
            var poison = PoisonOn(player);

            if (alive && InMuck(mapChannel.MapInfo.MapName, player.Position))
            {
                contact.LastTouch = now;
                poison ??= Poison(mapChannel, player);

                if (now >= contact.NextBurn)
                {
                    contact.NextBurn = now + IntervalMs;
                    Dose(mapChannel, player, poison);
                }

                return;
            }

            if (poison != null && (!alive || now - contact.LastTouch >= LeaveGraceMs))
                GameEffectManager.Instance.DettachEffect(mapChannel, player, poison);
        }

        /// <summary>Radiation Poison goes on: the icon and the FX, with no end but leaving the goo. Null if it did not take.</summary>
        private static GameEffect Poison(MapChannel mapChannel, Manifestation player)
        {
            var effect = new GameEffect
            {
                TypeId = EffectTypeId,
                EffectId = GameEffectManager.Instance.NextEffectId(mapChannel),
                EffectLevel = EffectLevel,
                IsBuff = false,
                Environmental = true
            };

            GameEffectManager.Instance.Attach(mapChannel, player, effect);

            return player.ActiveEffects.ContainsKey(effect.EffectId) ? effect : null;
        }

        /// <summary>One dose: the damage, and the tick that floats it over the player for everyone who sees them.</summary>
        private static void Dose(MapChannel mapChannel, Manifestation player, GameEffect poison)
        {
            var amount = Math.Clamp(Roll(DamageMin, DamageMax), DamageMin, DamageMax);
            var taken = ActorManager.Instance.Damage(mapChannel, player, amount, null, out var outcome, DamageType.Environmental, isPeriodic: true);

            if (poison == null)
                return;

            // After the damage, so that a death blow is known; the effect itself went with a kill.
            var tick = new GameEffectTickPacket(poison.EffectId, GameEffectTickPacket.TickKind.Damage);

            tick.Entries.Add(new TickEntry
            {
                EntityId = player.EntityId,
                Amount = outcome.Delivered,
                Absorbed = outcome.Absorbed,
                WasImmune = outcome.Immune,
                DamageType = DamageType.Environmental,
                DeathBlow = taken > 0 && player.Attributes.TryGetValue(Attributes.Health, out var health) && health.Current <= 0
            });

            CellManager.Instance.CellCallMethod(mapChannel, player, tick);
        }
    }
}
