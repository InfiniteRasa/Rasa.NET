using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;
using Rasa.Data;
using Rasa.Game;
using Rasa.Missions.Scenes;
using Rasa.Structures;
using Rasa.Structures.World;
using P = Rasa.Services.Preloader.Missions.Abyss.AbyssPatchV1;
using T = Rasa.Services.Preloader.Missions.Abyss.AbyssTampeiiV1;

namespace Rasa.Managers
{
    /// <summary>One fight in each squad's copy. In particular two members taking the job
    /// do not spawn two sets of bosses or get different clocks. Journal events are per member.</summary>
    internal static class TampeiiPatch
    {
        private const long FirewallMs = 120000, ProcessorMs = 60000;

        private sealed class Arena
        {
            internal int Defeated;
            internal Creature Boss;
            internal readonly List<Creature> Guards = new();
            internal readonly List<PlacedDestructibles.Live> Targets = new();
            internal uint Broken;
            internal uint Attempt = 9;
            internal long Until;
            internal bool Won;
            internal readonly HashSet<string> Fighters = new();
            internal readonly HashSet<string> Notified = new();
        }

        private static readonly ConditionalWeakTable<MapChannel, Arena> Fights = new();

        private static bool Inside(Client client) =>
            client.Player.Position is { X: >= -140 and <= 12, Y: >= -12 and <= 35, Z: >= 256 and <= 380 };

        private static bool Participates(Client client, MapChannel map) =>
            client?.State == ClientState.Ingame && client.Player?.MapChannel == map &&
            client.Player.Missions.TryGetValue(P.Mission, out var log) && log.State == MissionState.Active && !log.Completeable &&
            log.Objectives.TryGetValue(7, out var entry) && entry.State == MissionObjectiveState.Completed;

        private static MissionLog Journal(Client client) => client.Player.Missions[P.Mission];

        private static bool Wants(MissionLog log, uint id) =>
            log.Objectives.TryGetValue(id, out var objective) && objective.State == MissionObjectiveState.Incomplete;

        // A single, shared time limit. Do not write a separate character deadline for each
        // member. A returning member's status snapshot uses the current window in this copy.
        internal static uint? Remaining(Manifestation player, out uint objective)
        {
            objective = 0;
            if (player?.MapChannel is not { } map || !Fights.TryGetValue(map, out var arena) ||
                arena.Won || arena.Until == 0 || !player.Missions.TryGetValue(P.Mission, out var log) ||
                !Wants(log, arena.Attempt) || !arena.Fighters.Contains(log.AssignmentId))
                return null;
            objective = arena.Attempt;
            return (uint)Math.Max(0, (arena.Until - PlacedDestructibles.Now() + 999) / 1000);
        }

        internal static void Worker(MapChannel map, MissionApplication missions = null)
        {
            if (map?.MapInfo?.MapContextId != T.Map || !map.IsSquadInstance || !TampeiiDoors.SealOpen(map))
                return;
            var assigned = map.ClientList.Where(c => Participates(c, map)).ToList();
            var present = assigned.Where(Inside).ToList();
            if (!Fights.TryGetValue(map, out var arena))
            {
                if (present.Count == 0)
                    return;
                arena = Fights.GetValue(map, _ => new Arena());
            }
            missions ??= MissionApplication.Instance;
            if (arena.Won)
            {
                // A failed character save is retried without another CPU kill. A new
                // assignment joining after victory cannot collect a previous party's win.
                var waiting = assigned.Where(c => arena.Fighters.Contains(Journal(c).AssignmentId)).ToList();
                foreach (var client in waiting)
                    Credit(missions, arena, client);
                if (waiting.Count == 0)
                    Fights.Remove(map);
                return;
            }
            if (present.Count == 0)
            {
                // Remaining dead in the room still counts. Only leaving it empty ends the run.
                foreach (var client in assigned.Where(c => arena.Fighters.Contains(Journal(c).AssignmentId)))
                    if (Wants(Journal(client), 8))
                        missions.TryFailObjective(client, P.Mission, 8);
                Clear(arena, map);
                Fights.Remove(map);
                return;
            }

            var now = PlacedDestructibles.Now();
            var target = present.FirstOrDefault(c => c.Player.State is not (CharacterState.Dead or CharacterState.Dying));
            if (arena.Defeated < 5)
            {
                if (arena.Boss?.State == CharacterState.Dead)
                {
                    arena.Defeated++;
                    arena.Boss = null;
                }
                if (arena.Defeated < 5 && arena.Boss == null)
                {
                    var at = arena.Defeated < 4 ? P.Pillars[arena.Defeated] : P.Centre;
                    arena.Boss = Spawn(map, P.First + (uint)arena.Defeated, at, target);
                }
                if (arena.Defeated == 5)
                    StartWindow(arena, map, now);
            }
            else
                Advance(map, arena, target, now);

            foreach (var client in present)
            {
                var log = Journal(client);
                arena.Fighters.Add(log.AssignmentId);
                Credit(missions, arena, client);
                if (!arena.Won && arena.Until > 0 && Wants(Journal(client), arena.Attempt) && arena.Notified.Add(log.AssignmentId))
                    missions.PublishMissionStatus(client, P.Mission, "Patch time remaining");
            }
        }

        private static void StartWindow(Arena arena, MapChannel map, long now)
        {
            arena.Broken = 0;
            arena.Until = arena.Attempt < 14 ? now + FirewallMs : 0;
            arena.Notified.Clear();
            PutTarget(map, arena);
        }

        // Make one firewall vulnerable at a time. Never expose the processor early.
        private static void PutTarget(MapChannel map, Arena arena)
        {
            var cpu = arena.Broken == 4;
            var at = cpu ? P.Centre : P.Pillars[arena.Broken];
            var live = PlacedDestructibles.PutDown(map, (EntityClasses)(cpu ? P.Computer : P.Pylon),
                new Vector3(at.X, at.Y, at.Z), 0, cpu ? 24000U : 7500U, nameOverrideId: cpu ? P.MainframeName : P.FirewallName);
            if (live != null)
                arena.Targets.Add(live);
        }

        private static void Advance(MapChannel map, Arena arena, Client target, long now)
        {
            if (arena.Targets.Count == arena.Broken)
                PutTarget(map, arena);
            var hit = arena.Targets.Count > arena.Broken && arena.Targets[^1].IsDown;
            // A kill just before the deadline can reach this worker just after it.
            // Use the time of the lethal hit for both a firewall and the processor.
            if (arena.Until != 0 && (hit ? arena.Targets[^1].DestroyedAt : now) >= arena.Until)
            {
                Clear(arena, map);
                arena.Attempt++;
                StartWindow(arena, map, now);
                return;
            }
            if (!hit)
                return;
            if (arena.Broken == 4)
            {
                arena.Won = true;
                Clear(arena, map);
                return;
            }
            arena.Targets[^1].RespawnAt = long.MaxValue;
            var destroyed = arena.Broken++;
            if (arena.Broken == 4)
            {
                arena.Until = arena.Attempt < 14 ? now + ProcessorMs : 0;
                arena.Notified.Clear();
                foreach (var pillar in P.Pillars)
                    Reinforce(pillar);
            }
            else
                Reinforce(P.Pillars[destroyed]);
            PutTarget(map, arena);

            void Reinforce(ScenePosition at)
            {
                if (Spawn(map, P.Defender, at, target) is { } bot)
                    arena.Guards.Add(bot);
            }
        }

        private static void Credit(MissionApplication missions, Arena arena, Client client)
        {
            bool Send(uint scenario, uint step = 1) =>
                missions.TryEmitScenarioProgressEvent(client, P.Mission, scenario, step);

            // Members who joined mid-fight or reconnected need the same events, in order.
            for (var n = 2U; n <= 5 && n - 2 < arena.Defeated; n++)
                if (Wants(Journal(client), n) && !Send(n))
                    return;
            if (arena.Defeated < 5)
                return;
            if (Wants(Journal(client), 1) && Journal(client).Objectives[1].Counters.GetValueOrDefault(1U) == 0 && !Send(1, 2))
                return;
            if (Wants(Journal(client), P.StartBonus) && !Send(P.StartBonus))
                return;
            for (var n = 9U; n < arena.Attempt; n++)
                if (Wants(Journal(client), n) && !Send(n))
                    return;
            if (arena.Attempt == 14)
                for (var n = 15U; n < 15 + arena.Broken; n++)
                    if (Wants(Journal(client), n) && !Send(n))
                        return;
            if (arena.Won && Wants(Journal(client), 1))
                Send(1);
        }

        private static Creature Spawn(MapChannel map, uint id, ScenePosition at, Client target)
        {
            var bot = CreatureManager.Instance.CreateCreature(id, null);
            if (bot == null)
                return null;
            var ground = NavMeshManager.SnapToGround(map, new Vector3(at.X, at.Y, at.Z));
            CreatureManager.Instance.SetLocation(bot, ground, Math.PI, T.Map);
            CellManager.Instance.AddToWorld(map, bot);
            if (target != null)
                BehaviorManager.Instance.SetActionFighting(bot, target.Player.EntityId);
            return bot;
        }

        private static void Clear(Arena arena, MapChannel map)
        {
            foreach (var live in arena.Targets)
                PlacedDestructibles.TakeAway(live);
            arena.Targets.Clear();
            foreach (var bot in arena.Guards.Append(arena.Boss))
                if (bot != null && bot.State is not (CharacterState.Dead or CharacterState.Dying) &&
                    EntityManager.Instance.Creatures.TryGetValue(bot.EntityId, out var current) && ReferenceEquals(bot, current))
                    CellManager.Instance.RemoveCreatureFromWorld(map, bot);
            arena.Guards.Clear();
            arena.Boss = null;
        }
    }
}
