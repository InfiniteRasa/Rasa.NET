using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Text.Json;

namespace Rasa.Game.Missions.World
{
    using Data;
    using Managers;
    using global::Rasa.Missions.Definitions;
    using global::Rasa.Missions.Scenes;
    using Repositories.Char;
    using Repositories.UnitOfWork;
    using Structures;
    using Structures.Char;

    public sealed class PublicActorLeaseService
    {
        private readonly IGameUnitOfWorkFactory _factory;
        private readonly Func<MissionApplication> _missions;
        private readonly Action<string> _runReset;
        private readonly object _gate = new();
        private readonly Dictionary<uint, PublicEncounterBinding> _bindings = new();
        private readonly Dictionary<uint, ActorGameplayPolicy> _policies = new();
        private readonly Dictionary<(MapChannel Map, uint Spawn), Reservation> _reservations = new();
        private readonly Dictionary<(MapChannel Map, uint Spawn), Recovery> _recovery = new();
        private readonly HashSet<MapChannel> _recoveredMaps = new();

        internal PublicActorLeaseService(IGameUnitOfWorkFactory factory, Func<MissionApplication> missions,
            Action<string> runReset = null)
        {
            _factory = factory;
            _missions = missions;
            _runReset = runReset;
        }

        public void Bind(PublicEncounterBinding binding, ActorGameplayPolicy policy = null)
        {
            ValidateBinding(binding);
            var snapshot = policy?.Snapshot();
            lock (_gate)
            {
                RequireCompatibleBinding(binding, snapshot);
                if (_bindings.ContainsKey(binding.MissionId))
                    return;
                _bindings.Add(binding.MissionId, binding);
                _policies.Add(binding.MissionId, snapshot);
            }
        }

        internal void ReloadBindings(IEnumerable<(PublicEncounterBinding Binding, ActorGameplayPolicy Policy)> declarations)
        {
            if (declarations == null)
                throw new ArgumentNullException(nameof(declarations));
            var next = declarations.Select(entry =>
            {
                ValidateBinding(entry.Binding);
                return (entry.Binding, Policy: entry.Policy?.Snapshot());
            }).ToDictionary(entry => entry.Binding.MissionId);
            lock (_gate)
            {
                if (_bindings.Keys.Any(id => !next.ContainsKey(id)))
                    throw new InvalidOperationException("Public encounter declarations cannot be removed during a live reload.");
                foreach (var entry in next.Values)
                    RequireCompatibleBinding(entry.Binding, entry.Policy);
                foreach (var entry in next.Values.Where(entry => !_bindings.ContainsKey(entry.Binding.MissionId)))
                {
                    _bindings.Add(entry.Binding.MissionId, entry.Binding);
                    _policies.Add(entry.Binding.MissionId, entry.Policy);
                }
            }
        }

        private static void ValidateBinding(PublicEncounterBinding binding)
        {
            if (binding == null || binding.MissionId == 0 || binding.SpawnId == 0 ||
                string.IsNullOrWhiteSpace(binding.Role) || string.IsNullOrWhiteSpace(binding.ScriptKey) ||
                binding.OwnerLossPolicy is not ("Reset" or "Wait" or "Continue" or "Fail"))
                throw new ArgumentException("Public encounter binding is incomplete.", nameof(binding));
        }

        private void RequireCompatibleBinding(PublicEncounterBinding binding, ActorGameplayPolicy policy)
        {
            if (!_bindings.TryGetValue(binding.MissionId, out var existing))
                return;
            var currentPolicy = _policies[binding.MissionId];
            if (existing != binding || (currentPolicy == null ? policy != null : !currentPolicy.EquivalentTo(policy)))
                throw new InvalidOperationException(
                    $"Public encounter {binding.MissionId} changed during reload; retain its declaration or drain and restart the service.");
        }

        internal bool HasBinding(uint missionId) => _bindings.ContainsKey(missionId);

        internal bool SupportsPartyJoining(uint missionId) =>
            _bindings.TryGetValue(missionId, out var binding) && binding.AllowPartyJoin &&
            _missions().Scenes.UsesScript(missionId, binding.ScriptKey);

        /// <summary>Whether a mission's public encounter is staged on this spawn pool: its binding names it.</summary>
        internal bool StagesSpawn(uint spawnId)
        {
            lock (_gate)
                return _bindings.Values.Any(binding => binding.SpawnId == spawnId);
        }

        internal bool TryGetJoinRun(MapChannel map, CharacterMissionEntry assignment, ICharUnitOfWork unit,
            out ActorHandle handle)
        {
            handle = null;
            if (map == null || assignment == null || !SupportsPartyJoining(assignment.MissionId))
                return false;
            var binding = _bindings[assignment.MissionId];
            var current = JoinHandle(map, binding);
            if (current == null)
                return false;
            var store = unit.CharacterMissions.Runtime;
            var scene = store.ReadScene(current.RunId);
            var lease = store.ReadLease(MapKey(map), SpawnKey(binding.SpawnId));
            var participant = store.ReadParticipant(current.RunId, assignment.CharacterId);
            if (scene == null || scene.MissionId != assignment.MissionId ||
                scene.Generation != current.Generation || scene.Status is not ("Running" or "Waiting") ||
                scene.ScriptKey != binding.ScriptKey || scene.Release != assignment.ContentRevision ||
                scene.MapKey != MapKey(map) || lease?.RunId != scene.RunId ||
                lease.Generation != scene.Generation || lease.ActorRole != binding.Role || lease.State != "Reserved" ||
                participant?.Active != true || participant.AssignmentId != assignment.AssignmentId ||
                participant.AssignmentGeneration != assignment.Generation)
                return false;
            var owner = store.ReadAssignment(scene.OwnerCharacterId, scene.MissionId);
            var ownerParticipant = store.ReadParticipant(scene.RunId, scene.OwnerCharacterId);
            if (owner?.AssignmentId != scene.AssignmentId || owner.MissionState != (uint)MissionState.Active ||
                owner.ContentRevision != scene.Release || ownerParticipant?.Active != true ||
                ownerParticipant.AssignmentId != owner.AssignmentId || ownerParticipant.AssignmentGeneration != owner.Generation ||
                JoinHandle(map, binding) != current)
                return false;
            handle = current;
            return true;
        }

        private ActorHandle JoinHandle(MapChannel map, PublicEncounterBinding binding)
        {
            lock (_gate)
                return !map.IsPrivateInstance &&
                    _reservations.TryGetValue((map, binding.SpawnId), out var reservation) &&
                    reservation.Committed && !reservation.Resetting && reservation.ResetRequested == null &&
                    reservation.IsCurrent() && reservation.Actor.State is not (CharacterState.Dead or CharacterState.Dying)
                        ? reservation.Handle : null;
        }

        internal bool TryPrepare(Client client, uint missionId, string revision,
            out Reservation reservation, out string failure)
        {
            reservation = null;
            failure = null;
            if (!_bindings.TryGetValue(missionId, out var binding))
                return true;
            var map = client.Player.MapChannel;
            Recover(map);
            lock (_gate)
            {
                var actors = Actors(map, binding.SpawnId).ToArray();
                if (map.IsPrivateInstance || _reservations.ContainsKey((map, binding.SpawnId)) ||
                    _recovery.ContainsKey((map, binding.SpawnId)) ||
                    actors.Length != 1 || !actors[0].IsInteractable || actors[0].State == CharacterState.Dead ||
                    binding.FreeWhenUnreserved && actors[0].Controller.CurrentAction == BehaviorManager.BehaviorActionFighting)
                {
                    failure = $"Public actor spawn {binding.SpawnId} is unavailable, reserved or in a fight.";
                    return false;
                }
                reservation = new Reservation(this, map, actors[0], binding, client.Player.Id, revision);
                _reservations.Add((map, binding.SpawnId), reservation);
                BindCombatGate(actors[0], actors[0].SpawnPool);
                return true;
            }
        }

        public ActorHandle Handle(MapChannel map, uint spawnId)
        {
            lock (_gate)
                return _reservations.GetValueOrDefault((map, spawnId))?.Handle;
        }

        internal string OwnerLossPolicy(MapChannel map, string runId)
        {
            lock (_gate)
                return _reservations.Values.SingleOrDefault(entry =>
                    entry.Map == map && entry.Handle.RunId == runId && entry.Committed)?.Binding.OwnerLossPolicy;
        }

        public bool TryResolve(MapChannel map, ActorHandle handle, out Creature actor)
        {
            actor = null;
            if (handle == null || map?.MissionEpoch != handle.MapEpoch)
                return false;
            lock (_gate)
            {
                var current = _reservations.Values.SingleOrDefault(entry =>
                    ReferenceEquals(entry.Map, map) && entry.Committed && entry.Handle == handle);
                if (current == null || !current.IsCurrent())
                    return false;
                actor = current.Actor;
                return true;
            }
        }

        internal bool AttachPolicy(MapChannel map, ActorHandle handle, ActorGameplayPolicy policy)
        {
            lock (_gate)
            {
                var current = _reservations.Values.SingleOrDefault(entry =>
                    entry.Map == map && entry.Committed && !entry.Resetting && entry.Handle == handle);
                if (current == null || !current.IsCurrent())
                    return false;
                current.ApplyPolicy(policy);
                return true;
            }
        }

        /// <summary>
        /// Holds a ManualCombat encounter's public actor out of combat until its run says so. One
        /// bound FreeWhenUnreserved is held only while a run has it reserved: until then, and once
        /// the run lets it go, it has no gate and is an ordinary creature (Overseer Skeev, a
        /// Bane mini-boss who was otherwise immune to everyone not on Orders from High Command).
        /// </summary>
        internal void BindCombatGate(Creature actor, SpawnPool pool)
        {
            var map = pool?.RuntimeMapChannel;
            if (map == null || map.IsPrivateInstance)
                return;
            lock (_gate)
            {
                var held = _bindings.Values.Where(entry => entry.ManualCombat && entry.SpawnId == pool.DbId).ToList();
                if (held.Count == 0)
                    return;
                // Free between runs only when every encounter staged on him says so.
                var free = held.All(entry => entry.FreeWhenUnreserved);
                // He waits to be challenged: no aggro of his own, held or free, so he stands his
                // parley and does not pick fights with whoever comes to talk to him; and the AFS
                // round him leave him to the players.
                if (free)
                {
                    actor.AggroRange = 0;
                    actor.KeptFromCreatures = true;
                }
                if (free && !_reservations.ContainsKey((map, pool.DbId)) &&
                    !_recovery.ContainsKey((map, pool.DbId)))
                {
                    actor.ScriptedCombatGate = null;
                    actor.ScriptedCombatAuthorization = null;
                    return;
                }
                actor.ScriptedCombatGate = () =>
                {
                    lock (_gate)
                        return ReferenceEquals(actor.SpawnPool, pool) && ReferenceEquals(actor.RuntimeMapChannel, map) &&
                            _reservations.TryGetValue((map, pool.DbId), out var current) &&
                            ReferenceEquals(current.Actor, actor) && current.Committed && current.CombatEnabled &&
                            !current.Resetting && current.ResetRequested == null && current.IsCurrent();
                };
            }
        }

        internal bool AuthorizeCombat(MapChannel map, ActorHandle handle, Creature actor, string operationKey = null)
        {
            if (actor.ScriptedCombatGate == null)
                return true;
            lock (_gate)
            {
                if (string.IsNullOrWhiteSpace(operationKey) || actor.SpawnPool == null ||
                    !_reservations.TryGetValue((map, actor.SpawnPool.DbId), out var current) ||
                    current.Handle != handle || !ReferenceEquals(current.Actor, actor) || !current.Committed ||
                    current.Resetting || current.ResetRequested != null || !current.IsCurrent())
                    return false;
                if (!current.CombatEnabled || actor.ScriptedCombatAuthorization?.Handle != handle ||
                    actor.ScriptedCombatAuthorization.OperationKey != operationKey)
                    actor.ScriptedCombatAuthorization = new ScriptedCombatAuthorization(handle, operationKey);
                current.CombatEnabled = true;
                return true;
            }
        }

        internal void RevokeCombat(MapChannel map, ActorHandle handle, string operationKey = null)
        {
            lock (_gate)
                foreach (var current in _reservations.Values.Where(current => current.Map == map && current.Handle == handle &&
                    (operationKey == null || current.Actor.ScriptedCombatAuthorization?.OperationKey == operationKey)))
                {
                    current.CombatEnabled = false;
                    current.Actor.ScriptedCombatAuthorization = null;
                }
        }

        internal bool BeginReset(string runId, string reason)
        {
            MapChannel map;
            lock (_gate)
                map = _reservations.Values.SingleOrDefault(entry => entry.Handle.RunId == runId && entry.Committed)?.Map;
            return map != null && BeginReset(map, runId, reason);
        }

        public bool BeginReset(MapChannel map, string runId, string reason)
        {
            Reservation reservation;
            lock (_gate)
                reservation = _reservations.Values.SingleOrDefault(entry =>
                    ReferenceEquals(entry.Map, map) && entry.Handle.RunId == runId && entry.Committed);
            if (reservation == null || reservation.Resetting)
                return false;
            reservation.ResetRequested = reason;
            uint generation = 0;
            using var unit = _factory.CreateChar();
            unit.ExecuteTransaction(() =>
            {
                var store = unit.CharacterMissions.Runtime;
                var scene = store.Scene(runId);
                var lease = store.Lease(MapKey(map), SpawnKey(reservation.Binding.SpawnId));
                if (scene == null || lease?.RunId != runId)
                    throw new GameplayRejectionException($"Lease changed before reset of run {runId}.");
                if (scene.Status == "Resetting" && lease.State == "Resetting" && lease.Generation == scene.Generation)
                {
                    generation = scene.Generation;
                }
                else
                {
                    if (lease.Generation != reservation.Handle.Generation)
                        throw new GameplayRejectionException($"Lease generation changed before reset of run {runId}.");
                    scene.Generation++;
                    scene.Version++;
                    scene.Status = "Resetting";
                    scene.Fault = reason;
                    lease.Generation = scene.Generation;
                    lease.Version++;
                    lease.State = "Resetting";
                    generation = scene.Generation;
                }
                foreach (var effect in store.Effects(runId).Where(entry => entry.Status is "Pending" or "Running"))
                { effect.Status = "Cancelled"; effect.Version++; }
                foreach (var timer in store.Timers(runId).Where(timer => timer.Disposition is "Pending" or "Paused"))
                { timer.Disposition = "Cancelled"; timer.Version++; }
                foreach (var message in store.Messages(runId).Where(message => message.Status == "Pending"))
                { message.Status = "Cancelled"; message.Version++; }
            });
            CreatureGameplayRules.ClearRole(reservation.Actor, reservation.Handle);
            reservation.CombatEnabled = false;
            reservation.Actor.ScriptedCombatAuthorization = null;
            reservation.Handle = reservation.Handle with { Generation = generation };
            reservation.Resetting = true;
            reservation.ResetRequested = null;
            _runReset?.Invoke(runId);
            return true;
        }

        public void Tick(MapChannel map)
        {
            Recover(map);
            RecoverPending(map);
            Reservation[] runs;
            lock (_gate)
                runs = _reservations.Values.Where(entry => entry.Map == map && entry.Committed).ToArray();
            foreach (var run in runs)
            {
                try
                {
                    if (!run.Resetting && _missions().LoadedMissions.TryGetValue(run.Binding.MissionId, out var mission) &&
                        mission.RepeatPolicy.Kind != global::Rasa.Missions.Runtime.MissionRepeatKind.Once)
                    {
                        using var unit = _factory.CreateChar();
                        var assignment = unit.CharacterMissions.GetByCharacterAndMission(run.OwnerCharacterId, run.Binding.MissionId);
                        if (assignment == null || assignment.MissionState is 2 or 4)
                            BeginReset(map, run.Handle.RunId, "RepeatTerminal");
                    }
                    if (!run.Resetting && run.ResetRequested != null)
                        BeginReset(map, run.Handle.RunId, run.ResetRequested);
                    if (!run.Resetting && run.Binding.OwnerLossPolicy == "Reset" &&
                        !map.ClientList.Any(client => client?.Player?.Id == run.OwnerCharacterId &&
                            client.Player.MapChannel == map && client.State == ClientState.Ingame &&
                            client.PendingTransfer == null))
                        BeginReset(map, run.Handle.RunId, "OwnerLost");
                    if (!run.Resetting && run.Binding.OwnerLossPolicy == "Fail" &&
                        !map.ClientList.Any(client => client?.Player?.Id == run.OwnerCharacterId &&
                            client.Player.MapChannel == map && Integration.MissionInteractionPolicy.IsActivePlayer(client)))
                        _missions().Scenes.OwnerLost(map, run.Handle.RunId);
                    if (!run.Resetting && run.ResetRequested == null)
                        OfferToSquad(map, run);
                    if (!run.Resetting)
                        continue;
                    _runReset?.Invoke(run.Handle.RunId);
                    if (!run.IsCurrent() || run.Actor.State == CharacterState.Dead)
                    {
                        var replacement = Actors(map, run.Binding.SpawnId)
                            .SingleOrDefault(actor => actor.State != CharacterState.Dead);
                        if (replacement == null)
                            continue;
                        CreatureGameplayRules.ClearRole(run.Actor);
                        run.Actor = replacement;
                        run.Actor.IsInteractable = false;
                        run.AwaitingRespawn = false;
                    }
                    if (Vector3.Distance(run.Actor.Position, run.Home) > 0.5f)
                    {
                        if (!BehaviorManager.Instance.SetActionScriptedMove(map, run.Actor, run.Home, run.Orientation))
                            RespawnAfterBlockedReturn(run);
                        continue;
                    }
                    CompleteReset(run);
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error, $"Public run {run.Handle.RunId} reset failed: {error}");
                }
            }
        }

        /// <summary>
        /// A squad mate's run of the mission that the character may join (PublicEncounterBinding.SquadFollowObjective):
        /// in a squad's instance, the run holds the actor, its owner is on the map in the character's squad and has the
        /// objective open. Null if there is none. The objectives are the owner's, for the joiner to start at.
        /// </summary>
        internal SquadFollow SquadFollowFor(Client client, uint missionId)
        {
            var map = client?.Player?.MapChannel;
            PublicEncounterBinding binding;
            Reservation run;
            lock (_gate)
                if (map == null || !map.IsSquadInstance || !_bindings.TryGetValue(missionId, out binding) ||
                    binding.SquadFollowObjective == 0 || !_reservations.TryGetValue((map, binding.SpawnId), out run) ||
                    !run.Committed || run.Resetting || run.ResetRequested != null || !run.IsCurrent())
                    return null;
            var owner = SquadOwner(map, run);
            if (owner == null || ReferenceEquals(owner, client) || owner.Player.Id == client.Player.Id ||
                !PartyManager.Instance.TryGetLiveMembership(owner, out var party, out _) ||
                !PartyManager.Instance.TryGetLiveMembership(client, out var own, out _) || !ReferenceEquals(party, own))
                return null;
            return new SquadFollow(run.Handle.RunId, run.Handle.Generation,
                owner.Player.Missions[missionId].Objectives.ToDictionary(entry => entry.Key, entry => entry.Value.State));
        }

        internal sealed record SquadFollow(string RunId, uint Generation, IReadOnlyDictionary<uint, MissionObjectiveState> Objectives)
        {
            /// <summary>What the joiner's assignment attaches to: the run, as a shared offer names it (SceneApplication.AttachSharedAssignment).</summary>
            internal MissionOfferSourceIdentity Source =>
                new(MissionOfferSourceKind.ServerEvent, PublicEncounterBinding.SquadFollowKey, RunId, Generation);
        }

        /// <summary>The run's owner, in the world on its map with the follow objective open; null otherwise.</summary>
        private static Client SquadOwner(MapChannel map, Reservation run) =>
            map.ClientList.FirstOrDefault(client => client?.Player?.Id == run.OwnerCharacterId &&
                client.Player.MapChannel == map && Integration.MissionInteractionPolicy.IsActivePlayer(client) &&
                client.Player.Missions.TryGetValue(run.Binding.MissionId, out var log) && log.State == MissionState.Active &&
                log.Objectives.TryGetValue(run.Binding.SquadFollowObjective, out var objective) &&
                objective.State == MissionObjectiveState.Incomplete);

        /// <summary>
        /// The owner's squad mates on the map who do not have the mission are offered it by radio, each once a run: the
        /// actor is busy with the owner, so none of them could take it from her.
        /// </summary>
        private void OfferToSquad(MapChannel map, Reservation run)
        {
            if (run.Binding.SquadFollowObjective == 0 || !map.IsSquadInstance || SquadOwner(map, run) is not { } owner ||
                !PartyManager.Instance.TryGetLiveMembership(owner, out var party, out _))
                return;
            foreach (var client in map.ClientList.ToArray())
            {
                if (client?.Player?.MapChannel != map || client.Player.Id == run.OwnerCharacterId ||
                    !Integration.MissionInteractionPolicy.IsActivePlayer(client) ||
                    !PartyManager.Instance.TryGetLiveMembership(client, out var own, out _) || !ReferenceEquals(party, own) ||
                    client.Player.Missions.TryGetValue(run.Binding.MissionId, out var log) &&
                        log.State is MissionState.Active or MissionState.Success ||
                    !run.SquadOffered.Add(client.Player.Id))
                    continue;
                _missions().Offers.TryOffer(client, run.Binding.MissionId,
                    MissionOfferSourceIdentity.ServerEvent(PublicEncounterBinding.SquadFollowKey));
            }
        }

        internal void Recover(MapChannel map)
        {
            if (map == null || map.IsPrivateInstance)
                return;
            lock (_gate)
                if (_recoveredMaps.Contains(map))
                    return;
            using var unit = _factory.CreateChar();
            foreach (var scene in unit.CharacterMissions.Runtime.Scenes(MapKey(map)))
            {
                var lease = unit.CharacterMissions.Runtime.Leases(scene.RunId).SingleOrDefault();
                if (lease == null)
                    continue;
                if (!_bindings.TryGetValue(scene.MissionId, out var binding) ||
                    lease.SpawnKey != SpawnKey(binding.SpawnId))
                {
                    // A content migration can replace an exclusive public actor with an assignment-owned creature.
                    // Retire only that obsolete reservation; keep the assignment and scene checkpoint for normal resume.
                    if (!_bindings.ContainsKey(scene.MissionId) &&
                        _missions()?.Scenes.HasAssignmentOwnedCreature(scene.MissionId,scene.ScriptKey,scene.Release,lease.ActorRole)==true)
                    {
                        unit.ExecuteTransaction(()=>unit.CharacterMissions.Runtime.Remove(lease));
                        continue;
                    }
                    Logger.WriteLog(LogType.Error, $"Cannot recover public run {scene.RunId}: missing actor binding.");
                    continue;
                }
                lock (_gate)
                {
                    if (_reservations.ContainsKey((map, binding.SpawnId)))
                        continue;
                    _recovery[(map, binding.SpawnId)] = new Recovery(
                        scene.RunId, scene.OwnerCharacterId, scene.Release, lease.Generation, binding);
                }
            }
            lock (_gate)
                _recoveredMaps.Add(map);
            RecoverPending(map);
        }

        internal bool IsReserved(MapChannel map, uint spawnId)
        {
            lock (_gate)
                return _reservations.ContainsKey((map, spawnId)) || _recovery.ContainsKey((map, spawnId));
        }

        /// <summary>
        /// Occupation removes services without defeating their mission actor. Keep the lease
        /// and assignment, and bind them to the replacement when that base opens again.
        /// </summary>
        internal void ServicesUnavailable(MapChannel map, IReadOnlyCollection<SpawnPool> pools)
        {
            lock (_gate)
                foreach (var reservation in _reservations.Values.Where(entry => entry.Map == map &&
                    entry.Committed && !entry.Resetting && entry.ResetRequested == null &&
                    entry.IsCurrent() && entry.Actor.State != CharacterState.Dead && pools.Contains(entry.Actor.SpawnPool)))
                {
                    reservation.AwaitingService = true;
                    reservation.CombatEnabled = false;
                    reservation.Actor.ScriptedCombatAuthorization = null;
                }
        }

        internal void ActorAvailable(MapChannel map)
        {
            foreach (var binding in _bindings.Values.Where(binding => binding.ManualCombat))
                foreach (var actor in Actors(map, binding.SpawnId))
                    BindCombatGate(actor, actor.SpawnPool);
            lock (_gate)
                foreach (var reservation in _reservations.Values.Where(entry => entry.Map == map &&
                    entry.Committed && entry.AwaitingService && !entry.Resetting && entry.ResetRequested == null &&
                    entry.Handle.MapEpoch == map.MissionEpoch))
                {
                    var replacement = Actors(map, reservation.Binding.SpawnId)
                        .SingleOrDefault(actor => actor.State != CharacterState.Dead);
                    if (replacement == null || !ControlPoints.Instance.MaySpawnServicePool(replacement.SpawnPool))
                        continue;
                    CreatureGameplayRules.ClearRole(reservation.Actor);
                    reservation.Actor = replacement;
                    reservation.AwaitingService = false;
                    reservation.ApplyPolicy(reservation.Policy);
                    PublishInteraction(reservation, false);
                }
            RecoverPending(map);
        }

        private void RecoverPending(MapChannel map)
        {
            KeyValuePair<(MapChannel Map, uint Spawn), Recovery>[] pending;
            lock (_gate)
                pending = _recovery.Where(entry => entry.Key.Map == map).ToArray();
            foreach (var entry in pending)
            {
                var actor = Actors(map, entry.Key.Spawn).SingleOrDefault();
                if (actor == null)
                    continue;
                try
                {
                    lock (_gate)
                    {
                        if (!_reservations.ContainsKey(entry.Key))
                        {
                            _reservations.Add(entry.Key, new Reservation(this, map, actor, entry.Value.Binding,
                                entry.Value.Owner, entry.Value.Release)
                            {
                                Handle = new ActorHandle(entry.Value.Run, entry.Value.Binding.Role,
                                    entry.Value.Generation, map.MissionEpoch),
                                Committed = true
                            });
                            actor.IsInteractable = false;
                            BindCombatGate(actor, actor.SpawnPool);
                        }
                    }
                    BeginReset(map, entry.Value.Run, "ServerRestart");
                    lock (_gate)
                        _recovery.Remove(entry.Key);
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error, $"Public lease {entry.Value.Run} recovery remains pending: {error}");
                }
            }
        }

        private void RespawnAfterBlockedReturn(Reservation run)
        {
            if (run.AwaitingRespawn)
                return;
            var pool = run.Actor.SpawnPool;
            if (pool?.SpawnSlot == null || pool.SpawnSlot.Sum(slot => slot.CountMax) != 1 ||
                !run.IsCurrent() || run.Actor.CorpseLootEntityId != 0)
                throw new GameplayRejectionException($"Run {run.Handle.RunId} cannot safely respawn its reserved actor.");
            using (var unit = _factory.CreateChar())
            {
                var lease = unit.CharacterMissions.Runtime.Lease(MapKey(run.Map), SpawnKey(run.Binding.SpawnId));
                if (lease?.RunId != run.Handle.RunId || lease.Generation != run.Handle.Generation)
                    throw new GameplayRejectionException("Actor lease changed before reset respawn.");
            }
            if (!CellManager.Instance.RemoveCreatureFromWorld(run.Map, run.Actor))
                throw new GameplayRejectionException("Reserved actor disappeared before reset respawn.");
            SpawnPoolManager.Instance.DecreaseAliveCreatureCount(run.Map, pool);
            pool.UpdateTimer = 0;
            run.AwaitingRespawn = true;
            Logger.WriteLog(LogType.Debug,
                $"Run {run.Handle.RunId} is resetting {run.Binding.Role} through its authored {pool.RespawnTime}ms respawn.");
        }

        private void CompleteReset(Reservation run)
        {
            using var unit = _factory.CreateChar();
            unit.ExecuteTransaction(() =>
            {
                var store = unit.CharacterMissions.Runtime;
                var lease = store.Lease(MapKey(run.Map), SpawnKey(run.Binding.SpawnId));
                if (lease?.RunId != run.Handle.RunId || lease.Generation != run.Handle.Generation ||
                    !run.IsCurrent())
                    throw new GameplayRejectionException("Stale actor reset.");
                store.Remove(lease);
                var scene = store.Scene(run.Handle.RunId);
                scene.Status = "Ended";
                scene.Version++;
            });
            CreatureGameplayRules.ClearRole(run.Actor, run.Handle);
            run.Actor.Controller.ScriptedMove = null;
            BehaviorManager.Instance.SetActionAnchor(run.Actor, run.Home);
            if (run.Actor.SpawnPool != null)
            {
                run.Actor.SpawnPool.FollowOwnerCharacterId = 0;
                run.Actor.SpawnPool.FollowTargetEntityId = 0;
                run.Actor.SpawnPool.ScenarioOwnerCharacterId = 0;
            }
            run.Actor.Rotation = run.Orientation;
            PublishInteraction(run, true);
            lock (_gate)
            {
                _reservations.Remove((run.Map, run.Binding.SpawnId));
                if (run.Actor.SpawnPool != null)
                    BindCombatGate(run.Actor, run.Actor.SpawnPool);
            }
        }

        private void PublishInteraction(Reservation run, bool enabled)
        {
            run.Actor.IsInteractable = enabled;
            foreach (var client in run.Map.ClientList.Where(client => client?.Player?.MapChannel == run.Map).ToArray())
                MissionApplication.TryPublish(
                    () => NpcManager.Instance.UpdateConversationStatus(client, run.Actor, _missions()),
                    $"public actor {run.Binding.Role} availability for run {run.Handle.RunId}");
        }

        internal static string MapKey(MapChannel map) => $"{map.MapInfo.MapContextId}:{map.InstanceId}";
        private static string SpawnKey(uint id) => $"spawn:{id}";
        private static IEnumerable<Creature> Actors(MapChannel map, uint spawnId) =>
            map.MapCellInfo.Cells.Values.SelectMany(cell => cell.CreatureList).Distinct()
                .Where(actor => actor.SpawnPool?.DbId == spawnId && actor.SpawnPool.ScenarioKey == null &&
                    CreatureManager.IsLivingOnMap(map, actor));

        private sealed record Recovery(string Run, uint Owner, string Release, uint Generation, PublicEncounterBinding Binding);

        internal sealed class Reservation : IDisposable
        {
            private readonly PublicActorLeaseService _service;
            internal MapChannel Map { get; }
            internal Creature Actor { get; set; }
            internal PublicEncounterBinding Binding { get; }
            internal ActorGameplayPolicy Policy { get; }
            internal ActorHandle Handle { get; set; }
            internal uint OwnerCharacterId { get; }
            internal string Revision { get; }
            internal Vector3 Home { get; }
            internal double Orientation { get; }
            internal bool Committed { get; set; }
            internal bool Resetting { get; set; }
            internal string ResetRequested { get; set; }
            internal bool AwaitingRespawn { get; set; }
            internal bool AwaitingService { get; set; }
            internal bool CombatEnabled { get; set; }
            /// <summary>The squad mates offered the mission while this run held the actor.</summary>
            internal HashSet<uint> SquadOffered { get; } = new();

            internal Reservation(PublicActorLeaseService service, MapChannel map, Creature actor,
                PublicEncounterBinding binding, uint owner, string revision)
            {
                _service = service; Map = map; Actor = actor; Binding = binding;
                Policy = service._policies.GetValueOrDefault(binding.MissionId);
                OwnerCharacterId = owner; Revision = revision;
                Home = actor.SpawnPool.Position; Orientation = actor.SpawnPool.Rotation;
                Handle = new ActorHandle(Guid.NewGuid().ToString("N"), binding.Role, 1, map.MissionEpoch);
            }

            internal bool IsCurrent() => Map.MissionEpoch == Handle.MapEpoch &&
                MapInstanceScope.TryGetCreature(Map, Actor.EntityId, out var current) &&
                ReferenceEquals(Actor, current);

            internal void Persist(ICharUnitOfWork unit, CharacterMissionEntry assignment)
            {
                if (!IsCurrent() || !Actor.IsInteractable)
                    throw new GameplayRejectionException("Public actor changed before reservation.");
                var store = unit.CharacterMissions.Runtime;
                if (store.Lease(MapKey(Map), SpawnKey(Binding.SpawnId)) != null)
                    throw new GameplayRejectionException("Public actor has a durable lease.");
                store.Add(new MissionSceneEntry
                {
                    RunId = Handle.RunId, Release = Revision, ScriptKey = Binding.ScriptKey,
                    StateVersion = 1, OwnerCharacterId = OwnerCharacterId, MissionId = Binding.MissionId,
                    MapKey = MapKey(Map), Generation = Handle.Generation, AssignmentId = assignment.AssignmentId
                });
                store.Add(new MissionActorLeaseEntry
                {
                    MapKey = MapKey(Map), SpawnKey = SpawnKey(Binding.SpawnId),
                    RunId = Handle.RunId, ActorRole = Binding.Role, Generation = Handle.Generation
                });
                store.Add(new MissionSceneParticipantEntry
                {
                    RunId = Handle.RunId, CharacterId = OwnerCharacterId,
                    AssignmentId = assignment.AssignmentId, AssignmentGeneration = assignment.Generation
                });
                if (Binding.IncludeEligibleParty)
                    _service._missions().Credit.CaptureParticipants(unit, Map, OwnerCharacterId,
                        Binding.MissionId, Handle.RunId, Actor.Position);
                store.Add(new MissionWorldEffectEntry
                {
                    RunId = Handle.RunId, Generation = Handle.Generation, OperationKey = "lease-actor",
                    Payload = JsonSerializer.Serialize<WorldIntent>(new EnsureActorIntent("lease-actor", Binding.Role)),
                    Version = 1
                });
                store.Add(new MissionWorldEffectEntry
                {
                    RunId = Handle.RunId, Generation = Handle.Generation, OperationKey = "reserve-actor",
                    Payload = JsonSerializer.Serialize<WorldIntent>(
                        new SetInteractionIntent("reserve-actor", Binding.Role, false)),
                    Version = 2
                });
                store.Flush();
                if (!IsCurrent() || !Actor.IsInteractable)
                    throw new GameplayRejectionException("Public actor changed while saving the reservation.");
            }

            internal void Commit()
            {
                Committed = true;
                ApplyPolicy(Policy);
                _service.PublishInteraction(this, false);
            }

            internal void ApplyPolicy(ActorGameplayPolicy policy)
            {
                var handle = Handle;
                var actor = Actor;
                var pool = actor.SpawnPool;
                CreatureGameplayRules.BindRole(actor, Map, handle, policy,
                    () => !Resetting && pool.DbId == Binding.SpawnId && pool.ScenarioKey == null &&
                        _service.TryResolve(Map, handle, out var current) &&
                        ReferenceEquals(current, actor));
            }

            public void Dispose()
            {
                if (Committed)
                    return;
                lock (_service._gate)
                    if (_service._reservations.GetValueOrDefault((Map, Binding.SpawnId)) == this)
                    {
                        _service._reservations.Remove((Map, Binding.SpawnId));
                        if (Actor.SpawnPool != null)
                            _service.BindCombatGate(Actor, Actor.SpawnPool);
                    }
            }
        }
    }
}
