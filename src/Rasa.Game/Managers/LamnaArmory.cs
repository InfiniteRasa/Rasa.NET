using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Runtime.CompilerServices;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Missions;
    using Packets.MapChannel.Server;
    using Structures;

    using A = Services.Preloader.Missions.Pools.PoolsLamnaArmoryNpcsV1;
    using L = Services.Preloader.LamnaArmoryContent;
    using O = Services.Preloader.Missions.Pools.PoolsOperationOverlordV1;

    /// <summary>
    /// What the Lamna Armory (1465) does that its rows do not, in each copy of it - a squad's instance, or the
    /// map's own channel - as the wiki and the walkthrough tell it (LamnaArmoryContent):
    ///
    ///  - The laser gate across the north passage (ForceFields, a sealed Bane field: shots do nothing to it)
    ///    keeps the givers' hall, Gaite's command room and the terminal room from the rest of the Armory until
    ///    anyone uses the Level 1 Access Terminal in the terminal room: then it is down for the copy, for good.
    ///  - The Overlord's laser door, the same, is down for the copy, for good, once a member has thrown
    ///    Operation Overlord's switch (its objective 7 done), or when one who has done Operation Overlord comes
    ///    within <see cref="DoorReach"/> of it.
    ///  - Commander Vanduahl's death, wherever his pool has him, is Operation Overlord's objective 5 event
    ///    for every member of the copy on it - the switch's own pair is gone (LamnaArmoryContent).
    ///  - Kwel stays dead: once he has died in the copy his pool brings him back no more there (Quieted).
    ///  - Every Bane of the Armory's own (LamnaArmoryContent.CardCarriers) leaves a Lamna Security Card on its
    ///    corpse, the walkthrough's sixty or so a run, as well as what it would leave anyway (<see cref="Cards"/>,
    ///    from LootDispenserManager): a Mission-quality item, which the ordinary loot tables do not take.
    /// Kept by the copy and not saved.
    /// </summary>
    public static class LamnaArmory
    {
        /// <summary>How near the Overlord's door one who has done Operation Overlord opens it.</summary>
        public const float DoorReach = 10f;

        /// <summary>The terminal's use, as the Treeback Camp's controller's.</summary>
        public const uint UseMs = 2_000;

        internal sealed class State
        {
            public bool Set;
            public ForceFields.Field NorthGate, OverlordDoor;
            public DynamicObject Terminal;
            public bool NorthOpen, OverlordOpen, KwelDead;

            /// <summary>The Vanduahls whose deaths have been told, by entity.</summary>
            public readonly HashSet<ulong> VanduahlsDown = new();
        }

        private static readonly ConditionalWeakTable<MapChannel, State> States = new();

        private static readonly HashSet<uint> Carriers = L.CardCarriers().ToHashSet();

        public static bool IsArmory(MapChannel map) => map?.MapInfo?.MapContextId == L.Armory;

        internal static State StateOf(MapChannel map) => IsArmory(map) ? States.GetValue(map, _ => new State()) : null;

        public static ForceFields.Field NorthGate(MapChannel map) => StateOf(map)?.NorthGate;
        public static ForceFields.Field OverlordDoor(MapChannel map) => StateOf(map)?.OverlordDoor;
        public static DynamicObject Terminal(MapChannel map) => StateOf(map)?.Terminal;
        public static bool NorthOpen(MapChannel map) => StateOf(map)?.NorthOpen ?? false;
        public static bool OverlordOpen(MapChannel map) => StateOf(map)?.OverlordOpen ?? false;
        public static bool KwelDead(MapChannel map) => StateOf(map)?.KwelDead ?? false;

        /// <summary>From the map channel worker.</summary>
        public static void Worker(MapChannel map)
        {
            var state = StateOf(map);

            if (state == null)
                return;

            if (!state.Set)
                SetUp(map, state);

            var members = Members(map);

            Kwel(map, state);
            Vanduahl(map, state, members);
            OverlordDoor(map, state, members);
        }

        /// <summary>
        /// What a kill in the Armory leaves besides its ordinary loot (LootDispenserManager.CreateLoot): a
        /// Lamna Security Card from any of its own Bane; nothing anywhere else.
        /// </summary>
        public static IEnumerable<(uint TemplateId, uint Quantity)> Cards(uint mapContextId, uint creatureId) =>
            mapContextId == L.Armory && Carriers.Contains(creatureId)
                ? new[] { (L.SecurityCardTemplate, 1U) }
                : Array.Empty<(uint, uint)>();

        #region Set up

        private static void SetUp(MapChannel map, State state)
        {
            state.Set = true;

            state.NorthGate = Gate(map, L.NorthGateAt, L.NorthGateYaw);
            state.OverlordDoor = Gate(map, L.OverlordDoorAt, L.OverlordDoorYaw);
            state.Terminal = PlaceTerminal(map);

            Logger.WriteLog(LogType.Debug, $"Lamna Armory {map.InstanceId}: the north laser gate, the Overlord's door and the Level 1 terminal put down.");
        }

        private static ForceFields.Field Gate(MapChannel map, Vector3 at, float yaw)
        {
            var field = ForceFields.Place(map, ForceFields.ClassOf("baneminor"), ForceFields.Side.B, at, yaw, ForceFields.DefaultHealth);

            if (field == null)
                return null;

            field.Sealed = true;
            if (field.Object != null)
                field.Object.NameOverrideId = L.GateName;
            return field;
        }

        private static DynamicObject PlaceTerminal(MapChannel map)
        {
            const string key = "lamna:terminal";
            var existing = map.DynamicObjects.FirstOrDefault(obj => obj.ScenarioKey == key);

            if (existing != null)
                return existing;

            var obj = DynamicObjectManager.Instance.CreateScenarioDynamicObject(map, (EntityClasses)L.TerminalClass, L.TerminalAt, L.TerminalYaw, key, true, UseMs);
            obj.StateId = UseObjectState.TsState0;
            obj.NameOverrideId = L.TerminalName;
            map.DynamicObjects.Add(obj);
            CellManager.Instance.AddToWorld(map, obj);
            obj.IsInWorld = true;
            return obj;
        }

        #endregion

        #region The north gate and its terminal

        /// <summary>Whether a finished action is a use of the copy's terminal (ActorActionManager).</summary>
        public static bool IsUseOf(MapChannel map, ActionData action) =>
            action != null && StateOf(map)?.Terminal is { } terminal && terminal.EntityId == action.SourceId;

        /// <summary>A use about to start (DynamicObjectManager.RequestUseObjectPacket): the terminal is for anyone while the gate stands.</summary>
        public static PlayerMessage? Refusal(Client client, DynamicObject obj)
        {
            var state = StateOf(client?.Player?.MapChannel);

            if (state == null || obj == null || obj != state.Terminal)
                return null;

            return state.NorthOpen ? PlayerMessage.PmUseObjectNotUsable : null;
        }

        /// <summary>A finished use of the terminal: the gate goes down.</summary>
        public static void UseRecovery(MapChannel map, ActionData action)
        {
            var state = StateOf(map);
            var obj = state?.Terminal;

            if (obj == null || obj.EntityId != action.SourceId)
                return;

            var client = obj.TriggeredByPlayers.FirstOrDefault(c => c.Player == action.Actor);

            if (client == null)
                return;

            obj.TriggeredByPlayers.Remove(client);

            if (action.IsInrerrupted || Refusal(client, obj) != null)
                return;

            if (!MapInstanceScope.Share(map, client.Player, obj) ||
                Vector3.Distance(client.Player.Position, obj.Position) > DynamicObjectManager.MaxUseDistance)
            {
                Logger.WriteLog(LogType.Security, $"{client.Player.FamilyName} was no longer at object {obj.EntityId} when the use finished; nothing done.");
                return;
            }

            OpenNorth(map, state, client.Player);
        }

        internal static void OpenNorth(MapChannel map, State state, Actor by)
        {
            if (state.NorthOpen)
                return;

            state.NorthOpen = true;

            if (state.NorthGate is { IsDestroyed: false } gate)
                ForceFields.Damage(gate, gate.Health, by?.EntityId ?? 0);

            if (state.Terminal is { } terminal && terminal.StateId != UseObjectState.TsState1)
            {
                terminal.StateId = UseObjectState.TsState1;
                CellManager.Instance.CellCallMethod(map, terminal, new UsePacket(by?.EntityId ?? 0, UseObjectState.TsState1, 0));
            }

            foreach (var client in Members(map))
                CommunicatorManager.Instance.SystemMessage(client, "The laser gate to the north passage is down.");

            Logger.WriteLog(LogType.Debug, $"Lamna Armory {map.InstanceId}: the north laser gate is down.");
        }

        #endregion

        #region The Overlord

        private static void OverlordDoor(MapChannel map, State state, List<Client> members)
        {
            if (state.OverlordOpen)
                return;

            var by = members.FirstOrDefault(client => ThrewTheSwitch(client.Player)) ??
                members.FirstOrDefault(client => client.Player.State != CharacterState.Dead && Done(client.Player, O.MissionId) &&
                    Vector3.Distance(client.Player.Position, L.OverlordDoorAt) <= DoorReach);

            if (by != null)
                OpenOverlord(map, state, by.Player);
        }

        internal static void OpenOverlord(MapChannel map, State state, Actor by)
        {
            if (state.OverlordOpen)
                return;

            state.OverlordOpen = true;

            if (state.OverlordDoor is { IsDestroyed: false } door)
                ForceFields.Damage(door, door.Health, by?.EntityId ?? 0);

            foreach (var client in Members(map))
                CommunicatorManager.Instance.SystemMessage(client, "The laser door to the Overlord's chamber is down.");

            Logger.WriteLog(LogType.Debug, $"Lamna Armory {map.InstanceId}: the Overlord's laser door is down.");
        }

        /// <summary>On Operation Overlord with its switch thrown: objective 7 done, or 5 open or done.</summary>
        public static bool ThrewTheSwitch(Manifestation player) =>
            player.Missions.TryGetValue(O.MissionId, out var log) && log.State == MissionState.Active &&
            (log.Objectives.TryGetValue(O.Switch, out var thrown) && thrown.State == MissionObjectiveState.Completed ||
             log.Objectives.TryGetValue(O.KillOverlord, out var kill) && kill.State is MissionObjectiveState.Incomplete or MissionObjectiveState.Completed);

        /// <summary>Each Vanduahl of the copy dead: Operation Overlord's objective 5 for every member on it.</summary>
        private static void Vanduahl(MapChannel map, State state, List<Client> members)
        {
            foreach (var vanduahl in Creatures(map).Where(creature => creature.DbId == A.Vanduahl && creature.State == CharacterState.Dead))
            {
                if (!state.VanduahlsDown.Add(vanduahl.EntityId))
                    continue;

                var told = 0;

                foreach (var client in members.Where(client => Wants(client.Player, O.MissionId, O.KillOverlord)))
                    if (MissionApplication.Instance.TryEmitScenarioProgressEvent(client, O.MissionId, O.OverlordScenario, 1))
                        told++;

                Logger.WriteLog(LogType.Debug, $"Lamna Armory {map.InstanceId}: Commander Vanduahl is dead; {told} on Operation Overlord told.");
            }
        }

        #endregion

        #region Kwel

        private static void Kwel(MapChannel map, State state)
        {
            if (!state.KwelDead && Creatures(map).Any(creature => creature.DbId == A.Kwel && creature.State == CharacterState.Dead))
            {
                state.KwelDead = true;
                Logger.WriteLog(LogType.Debug, $"Lamna Armory {map.InstanceId}: Kwel is dead, and stays so.");
            }

            if (!state.KwelDead)
                return;

            foreach (var pool in map.SpawnPools.Where(pool => pool.DbId == A.Kwel && !pool.Quieted))
                pool.Quieted = true;
        }

        #endregion

        #region Helpers

        private static IEnumerable<Creature> Creatures(MapChannel map) =>
            map.MapCellInfo.Cells.Values.SelectMany(cell => cell.CreatureList).Distinct()
                .Where(creature => ReferenceEquals(creature.RuntimeMapChannel, map));

        /// <summary>The players in the copy, alive or not: a member killed in the fight still has the kill.</summary>
        private static List<Client> Members(MapChannel map) =>
            map.ClientList?.Where(client => client?.Player != null && client.State == ClientState.Ingame && client.Player.MapChannel == map).ToList()
            ?? new List<Client>();

        private static bool Done(Manifestation player, uint missionId) =>
            player.MissionHistory.TryGetValue(missionId, out var state) && state is MissionState.Completed or MissionState.Success ||
            player.Missions.TryGetValue(missionId, out var log) && log.State is MissionState.Completed or MissionState.Success;

        private static bool Wants(Manifestation player, uint missionId, uint objectiveId) =>
            player.Missions.TryGetValue(missionId, out var log) && log.State == MissionState.Active &&
            log.Objectives.TryGetValue(objectiveId, out var objective) && objective.State == MissionObjectiveState.Incomplete;

        public static void Reset() => States.Clear();

        #endregion
    }
}
