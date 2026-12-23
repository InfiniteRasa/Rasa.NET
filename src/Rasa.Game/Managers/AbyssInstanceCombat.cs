using System;
using System.Numerics;
using Rasa.Data;
using Rasa.Game;
using Rasa.Missions.Scenes;
using Rasa.Structures;
using Rasa.Structures.World;

namespace Rasa.Managers
{
    /// <summary>Temporary combatants of an encounter in one squad's map copy.</summary>
    internal static class AbyssInstanceCombat
    {
        internal static Creature Spawn(MapChannel map, uint id, ScenePosition at, Client target)
        {
            var bot = CreatureManager.Instance.CreateCreature(id, null);
            if (bot == null)
                return null;
            var ground = NavMeshManager.SnapToGround(map, new Vector3(at.X, at.Y, at.Z));
            CreatureManager.Instance.SetLocation(bot, ground, Math.PI, map.MapInfo.MapContextId);
            CellManager.Instance.AddToWorld(map, bot);
            if (target != null)
                BehaviorManager.Instance.SetActionFighting(bot, target.Player.EntityId);
            return bot;
        }

        internal static void Remove(MapChannel map, Creature bot)
        {
            if (bot != null && bot.State is not (CharacterState.Dead or CharacterState.Dying) &&
                EntityManager.Instance.Creatures.TryGetValue(bot.EntityId, out var current) && ReferenceEquals(bot, current))
                CellManager.Instance.RemoveCreatureFromWorld(map, bot);
        }
    }
}
