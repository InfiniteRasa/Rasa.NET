using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;

namespace Rasa.Managers
{
    using Data;
    using Extensions;
    using Game;
    using Packets;
    using Packets.ClientMethod.Server;
    using Packets.Game.Server;
    using Packets.MapChannel.Client;
    using Packets.MapChannel.Server;
    using Packets.Protocol;
    using Repositories.UnitOfWork;
    using Structures;
    using Structures.Char;
    using Structures.World;
    using System;

    public class DynamicObjectManager
    {
        private static DynamicObjectManager _instance;
        private static readonly object InstanceLock = new object();
        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;
        private readonly MapChannelManager _maps;
        private readonly Func<long> _clock;
        private readonly Action<Client, CharacterUpdate, object> _updateCharacter;
        private readonly Action<Client> _disconnect;
        private readonly MissionApplication _missionManager;
        private readonly CharacterManager _characterManager;
        private readonly int _localTravelHoldMs;
        private MapChannelManager Maps => _maps ?? MapChannelManager.Instance;
        private CharacterManager Characters => _characterManager ?? CharacterManager.Instance;

        public readonly Dictionary<ulong, Dropship> Dropships = new Dictionary<ulong, Dropship>();
        public readonly Dictionary<ulong, DynamicObject> Teleporters = new Dictionary<ulong, DynamicObject>();

        /// <summary>The wormhole network's locks (wormhole_lock), read by <see cref="InitWormholes"/>.</summary>
        public Wormholes Wormholes { get; } = new Wormholes();

        /// <summary>
        /// Where each local teleporter takes whoever steps onto it, by teleporter id
        /// (local_teleporter_link), read by <see cref="InitLocalTeleporters"/>. One with no entry
        /// takes nobody anywhere.
        /// </summary>
        private Dictionary<uint, uint> _localTeleporterLinks = new Dictionary<uint, uint>();

        /// <summary>
        /// The UseObject arg id each kind of object is used with, which is what picks the recovery
        /// in ActorActionManager. The client reads it off the object's own usabledata row
        /// (client/augmentations/usable.py, defaulting to 1 for a class with no row), and it
        /// matches the object here: all 35 footlocker classes carry 1, all 39 station classes 5,
        /// and the control point 7. Of the 170 logos classes placed in the world 168 carry 6, but
        /// 21214 (FEW) and 21414 (VICTORY) carry 1: a logos shrine's recovery is picked by the
        /// object, whatever the arg (ActorActionManager.IsLogosShrine).
        /// </summary>
        public const uint FootlockerUseArgId = 1;
        public const uint SurveyUseArgId = 3;

        /// <inheritdoc cref="FootlockerUseArgId"/>
        public const uint LogosUseArgId = 6;

        /// <inheritdoc cref="FootlockerUseArgId"/>
        public const uint ControlPointUseArgId = 7;
        internal const uint DefaultScenarioUseWindupMs = 10000;

        /// <summary>
        /// How far from an object a player may be and still use it.
        ///
        /// The client's own radius is the larger of the player's use range and the object class's
        /// own: an actor's use range is 3 and a manifestation doubles it
        /// (client/augmentations/manifestation.py GetUseRange), and of every usable class only one
        /// - 26232, which is none of the objects placed here - sets a range of its own. So an
        /// honest client asks from within 6 units, and measures them from itself to the object's
        /// DAMAGE1 connection point rather than to where the object stands, which is what the rest
        /// of this allowance is for: the server knows only where it stands, and the position it
        /// has for the player is a tick behind the one the client checked. Twenty units is
        /// generous about all of that and still refuses what is worth refusing, which is a request
        /// from across the map.
        /// </summary>
        public const float MaxUseDistance = 20f;

        /// <summary>Whether an actor is on the object's map and near enough to use it.</summary>
        private static bool IsInUseRange(Actor actor, DynamicObject obj)
        {
            var mapChannel = actor switch
            {
                Manifestation player => player.MapChannel,
                _ => actor?.RuntimeMapChannel
            };
            return MapInstanceScope.Share(mapChannel, actor, obj) &&
                   Vector3.Distance(actor.Position, obj.Position) <= MaxUseDistance;
        }

        public static DynamicObjectManager Instance
        {
            get
            {
                // ReSharper disable once InvertIf
                if (_instance == null)
                {
                    lock (InstanceLock)
                    {
                        if (_instance == null)
                            _instance = new DynamicObjectManager(Server.GameUnitOfWorkFactory, localTravelHoldMs: WaypointHoldMs);
                    }
                }

                return _instance;
            }
        }

        internal DynamicObjectManager(IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            MapChannelManager maps = null, Func<long> clock = null,
            Action<Client, CharacterUpdate, object> updateCharacter = null,
            Action<Client> disconnect = null,
            MissionApplication missionManager = null,
            CharacterManager characterManager = null,
            int localTravelHoldMs = 0)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;
            _localTravelHoldMs = Math.Max(0, localTravelHoldMs);
            _maps = maps;
            _clock = clock ?? (() => Environment.TickCount64);
            _updateCharacter = updateCharacter ?? ((client, update, value) =>
                Characters.UpdateCharacter(client, update, value));
            _disconnect = disconnect ?? (client => client.Close(false));
            _missionManager = missionManager;
            _characterManager = characterManager;
        }

        internal void InitDynamicObjects()
        {
            InitFootlockers();
            InitTeleporters();
            InitWormholes();
            InitLocalTeleporters();

            // After the teleporters: a control point's hospital and waypoint are among them.
            ControlPoints.Instance.Init(_gameUnitOfWorkFactory);
            LogosManager.Instance.LogosInit();
            KraftwerksManager.Instance.KraftwerksInit();
        }

        internal void CloneTemplateMap(MapChannel template, MapChannel mapChannel)
        {
            if (template == null || mapChannel == null)
                return;

            // The control points are the open world's (ControlPoints): a private copy of the map
            // has the objects as they stood when it was made, and nothing to capture.
            mapChannel.ControlPoints.Clear();
            foreach (var entry in template.ControlPoints)
            {
                AddClonedDynamicObject(mapChannel.ControlPoints, entry.Key, entry.Value, mapChannel);

                if (mapChannel.ControlPoints.TryGetValue(entry.Key, out var copy))
                    copy.IsEnabled = false;
            }

            mapChannel.FootLockers.Clear();
            foreach (var entry in template.FootLockers)
                AddClonedDynamicObject(mapChannel.FootLockers, entry.Key, entry.Value, mapChannel);

            mapChannel.Teleporters.Clear();
            foreach (var entry in template.Teleporters)
                AddClonedDynamicObject(mapChannel.Teleporters, entry.Key, entry.Value, mapChannel);

            mapChannel.DynamicObjects.Clear();
            foreach (var dynamicObject in template.DynamicObjects)
                mapChannel.DynamicObjects.Add(CloneDynamicObject(dynamicObject, mapChannel));

            mapChannel.Kraftwerks.Clear();
            foreach (var entry in template.Kraftwerks)
                AddClonedDynamicObject(mapChannel.Kraftwerks, entry.Key, entry.Value, mapChannel);

            foreach (var trigger in template.MapCellInfo.Cells.Values
                         .SelectMany(cell => cell.MapTriggers)
                         .Distinct()
                         .ToArray())
                CellManager.Instance.AddToWorld(mapChannel, CloneTrigger(trigger, mapChannel));

            foreach (var link in template.MapCellInfo.Cells.Values
                         .SelectMany(cell => cell.MapLinks)
                         .Distinct()
                         .ToArray())
                CellManager.Instance.AddToWorld(mapChannel, CloneMapLink(link, mapChannel));

        }

        internal void ForceState(DynamicObject obj, UseObjectState state, int delta)
        {
            CellManager.Instance.CellCallMethod(obj, new ForceStatePacket(state, delta));
        }

        /// <summary>
        /// Puts an object in or out of service and tells everyone who can see it (SetUsable). Out
        /// of service it offers no Use and cannot be moused over on the client, and a use request
        /// for it is refused here. A client meeting it later has the flag in UsableInfo. Returns
        /// whether it changed; setting what it already is sends nothing.
        /// </summary>
        internal bool SetEnabled(DynamicObject obj, bool enabled)
        {
            if (obj == null || obj.IsEnabled == enabled)
                return false;

            obj.IsEnabled = enabled;

            if ((obj.RuntimeMapChannel ?? MapChannelManager.Instance.FindByContextId(obj.MapContextId)) != null)
                CellManager.Instance.CellCallMethod(obj, new SetUsablePacket(enabled));

            return true;
        }

        internal void RequestUseObjectPacket(Client client, RequestUseObjectPacket packet)
        {
            // Teleporting counts as being in the world for the packet gate - a dropship ride keeps
            // the manifestation and everything registered with it - but the rider is between maps,
            // standing where they left, with no cells. There is nothing there for them to use.
            if (client?.Player == null || packet == null || client.State != ClientState.Ingame)
                return;

            // A usable the client's own .map placed, such as a Forean fire pit: the server has
            // no object for it.
            if (MapUsables.TryRequestUse(client, packet))
                return;

            // The id names an object, or it names nothing this can answer. GetObject is the
            // throwing indexer, so any item, creature or player id - or an object id that is no
            // longer registered - closed the connection of whoever sent it.
            if (!EntityManager.Instance.TryGetObject(packet.EntityId, out var obj))
            {
                Logger.WriteLog(LogType.Debug, $"{client.Player.FamilyName} asked to use {packet.EntityId}, which is not an object.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                return;
            }

            // A usable world object the server put down (PlacedUsables): its own rules.
            if (obj.DynamicObjectType == DynamicObjectType.PlacedUsable)
            {
                PlacedUsables.RequestUse(client, obj, packet);
                return;
            }

            // A lootable container the server put down (WorldContainers): its own rules.
            if (obj.DynamicObjectType == DynamicObjectType.Container)
            {
                WorldContainers.RequestUse(client, obj, packet);
                return;
            }

            // A destructible world object the server put down (PlacedDestructibles): shot, not used.
            if (obj.DynamicObjectType == DynamicObjectType.Destructible)
            {
                Logger.WriteLog(LogType.Debug, $"Object {obj.EntityId} must be destroyed, not used.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                return;
            }

            // Out of service (SetEnabled): the client offers no Use for it, so only a client that
            // did not know yet - or did not care - asks. Refused as the client itself would put it,
            // and the request closed and cancelled.
            if (!obj.IsEnabled)
            {
                Logger.WriteLog(LogType.Debug, $"{client.Player.FamilyName} asked to use {packet.EntityId}, which is not enabled right now.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                return;
            }

            // Where the player is standing decides what they can reach. Object ids are handed out
            // in order and are the same for every client, so a client could walk the id space and
            // use every footlocker, station and control point on the map without leaving the spot
            // it was standing on - and collect every logos tablet on it, since the recovery asks
            // only that the player be in the object's TriggeredByPlayers list. An object on
            // another map left them in that list for good, which holds their connection open in
            // the server's memory long after they have gone.
            if (!MapInstanceScope.Contains(client.Player.MapChannel, obj))
            {
                Logger.WriteLog(LogType.Security,
                    $"{client.Player.FamilyName} asked to use object {packet.EntityId}, which is not on the current map instance. Refused.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                return;
            }

            var distance = Vector3.Distance(client.Player.Position, obj.Position);

            if (distance > MaxUseDistance)
            {
                Logger.WriteLog(LogType.Security,
                    $"{client.Player.FamilyName} asked to use object {packet.EntityId} from {distance:F0} units away. Refused.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmTargetOutOfRange);
                return;
            }

            // Using an object is the only thing a use request may ask for. The queued action
            // carried the packet's own action id to ActorActionManager.PerformRecovery, which
            // performs whatever that id names, on the player, as soon as the windup has run - so
            // any footlocker or crafting station was a hundred milliseconds of free choice over
            // the whole action table. WeaponReload filled the clip and cleared a jam with no
            // reload asked for and none of its time served, and anything AbilityManager can
            // resolve landed as an ability: its recovery is the half that takes the skill, the
            // cost, the cooldown and the range as read, because the request half checked them.
            //
            // The arg id is left as it arrived. It only picks which of the four use-object
            // recoveries runs, and each of those acts on an object that holds this player in its
            // TriggeredByPlayers - the list this request adds them to - so one that does not
            // match the object it was sent to finds nothing to do. It also has to go back
            // unchanged: the client files its pending action under (actionId, actionArgId) and
            // does not recognise its own windup or recovery under any other arg.
            if (packet.ActionId != ActionId.UseObject)
            {
                Logger.WriteLog(LogType.Security,
                    $"{client.Player.FamilyName} sent {packet.ActionId}/{packet.ActionArgId} to use object {packet.EntityId}; an object is used with {ActionId.UseObject}. Ignored.");
                return;
            }
            // A Caves of Donn cave-in wants a bomb, its gate the three Logos (CavesOfDonn).
            if (CavesOfDonn.Refusal(client, obj) is { } refusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, refusal);
                return;
            }
            // Crater Lake's beacon place wants the beacon, an emptied crate is empty (CraterLakeFacility).
            if (CraterLakeFacility.Refusal(client, obj) is { } craterLakeRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, craterLakeRefusal);
                return;
            }
            // The Energy Weapon Center's testing station, console and Engelsen's body (EnergyWeaponCenter).
            if (EnergyWeaponCenter.Refusal(client, obj) is { } energyWeaponRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, energyWeaponRefusal);
                return;
            }
            // Magma Caverns' doors, wormholes, teleporters and the rest by the copy's side (MagmaCaverns).
            if (MagmaCaverns.Refusal(client, obj) is { } magmaRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, magmaRefusal);
                return;
            }
            // The Phanin Research Facility's mainframes, research consoles and medical crates (PhaninResearch).
            if (PhaninResearch.Refusal(client, obj) is { } phaninRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, phaninRefusal);
                return;
            }
            // A lock an item opens (UsableLock.KeyItemTemplateId) in its locked state: refused without the item in the personal
            // inventory, as the client's own CanUnlock puts it (usable.py). The use itself does what the key does: a scene's
            // keycard door opens and its mission takes the card (ConsumeMissionItem, so the mission's item receipts stay whole).
            if (obj.Lock is { KeyItemTemplateId: > 0 } keyLock && !MissionLocks.OpensFor(keyLock, client.Player) && keyLock.IsLockedIn(obj.StateId) &&
                InventoryManager.Instance.CountItemsByTemplate(client, keyLock.KeyItemTemplateId) == 0)
            {
                Logger.WriteLog(LogType.Debug, $"{client.Player.FamilyName} asked to use {obj.EntityId} without its key {keyLock.KeyItemTemplateId}.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmMissingReqItem);
                return;
            }
            // A scene object that keeps its user on its own floor (SceneObjectAction.MaxUseHeight: 1277's tower consoles) is out of
            // reach from the floor over or under it, as a wall would put it for the client.
            if (obj.MissionUseAction is { } floorUse && floorUse.OffTheFloor(client.Player.Position.Y, obj.Position.Y))
            {
                Logger.WriteLog(LogType.Debug,
                    $"{client.Player.FamilyName} asked to use scene object {obj.EntityId} from {client.Player.Position.Y - obj.Position.Y:F1} m over its floor. Refused.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmTargetOutOfRange);
                return;
            }
            // The Brann Water Refinery's bombs (BrannWaterRefinery).
            if (BrannWaterRefinery.Refusal(client, obj) is { } brannRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, brannRefusal);
                return;
            }
            // The Treeback Camp's computer, gate controller, panel and harvester (TreebackCamp).
            if (TreebackCamp.Refusal(client, obj) is { } treebackRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, treebackRefusal);
                return;
            }
            // The Lamna Armory's Level 1 terminal (LamnaArmory).
            if (LamnaArmory.Refusal(client, obj) is { } lamnaRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, lamnaRefusal);
                return;
            }
            // The Turpis Refinery's holding cell panel (TurpisRefinery).
            if (TurpisRefinery.Refusal(client, obj) is { } turpisRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, turpisRefusal);
                return;
            }
            // Tahrendra Base's crates, AFS teleporter and red light (TahrendraBase).
            if (TahrendraBase.Refusal(client, obj) is { } tahrendraRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, tahrendraRefusal);
                return;
            }
            // The Bane Conscription Facility's Bane teleporter, the queen's device and the cells' doors (ConscriptionFacility).
            if (ConscriptionFacility.Refusal(client, obj) is { } conscriptionRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, conscriptionRefusal);
                return;
            }
            if (obj.MissionUseAction != null &&
                (!MissionUseAvailable(client, obj) ||
                 !(_missionManager ?? MissionApplication.Instance).Scenes.CanUseObject(client, obj, packet.ActionArgId)))
            {
                Logger.WriteLog(LogType.Debug, $"Rejected stale or unauthorized scene object use {obj.EntityId}.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                return;
            }
            if (obj.MissionDestruction != null && obj.MissionUseAction == null)
            {
                Logger.WriteLog(LogType.Debug, $"Object {obj.EntityId} must be destroyed, not used.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                return;
            }
            if (obj.MissionConversation != null)
            {
                (_missionManager ?? MissionApplication.Instance).ObjectConversations.Open(client, obj.EntityId);
                return;
            }

            if (obj.MissionLootSource != null || obj.LootDispenserEntityId != 0)
            {
                if (obj.LootDispenserEntityId == 0)
                    LootDispenserManager.Instance.AttachRewardLoot(client, client.Player.MapChannel, obj);
                if (obj.LootDispenserEntityId == 0 || !obj.IsEnabled)
                    return;
            }

            // Pravus Research's keypass scanner: no use without the keypass (PravusResearchFacility).
            if (PravusResearchFacility.Refusal(client, obj) is { } keypassRefusal)
            {
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, keypassRefusal);
                return;
            }

            // One use at a time. Every request queued another windup and recovery, and each
            // recovery goes to everyone nearby, with no limit on how many one player could have
            // waiting. The client's own action queue holds one use; a second is not it.
            if (client.Player.MapChannel.PerformRecovery.Any(a => a.Actor == client.Player && a.ActionId == ActionId.UseObject))
                return;

            // Whoever is using it, once each (added below only if absent). The list was appended to on every request and
            // nothing removes a footlocker's users, so it grew for as long as the server ran;
            // connections that have closed are dropped from it here as well.
            obj.TriggeredByPlayers.RemoveAll(c => c.State == ClientState.Disconnected);

            switch (obj.DynamicObjectType)
            {
                case DynamicObjectType.ControlPoint:
                    {
                        // One of the world's (ControlPoints) is the Bane's, with none of its
                        // garrison standing: the worker has it out of service otherwise, a second
                        // behind at most. Or it is a clan's, and the player's clan is at feud
                        // with that one. A scene's own object of this kind is only used.
                        var point = ControlPoints.Instance.PointOf(obj);

                        // One of a match's (Battlegrounds) is for a team that does not hold it,
                        // while the match runs and with its Simulated Bane dead.
                        var teamPoint = Battlegrounds.Instance.PointOf(obj);

                        if (point != null && !ControlPoints.Instance.MayCapture(client.Player.MapChannel, point, client)
                            || teamPoint != null && !Battlegrounds.Instance.MayCapture(client, teamPoint))
                        {
                            ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                            break;
                        }

                        if (!TryLockForUse(client, obj, packet))
                            break;

                        var captureMs = teamPoint != null ? Battlegrounds.Instance.CaptureMsOf(teamPoint)
                            : point != null ? ControlPoints.Instance.CaptureMsOf(point) : ControlPoints.CaptureMs;

                        // The object's id rides on the action so its recovery can find the lock.
                        var controlAction = new ActionData(client.Player, packet.ActionId, packet.ActionArgId, captureMs);
                        controlAction.SourceId = obj.EntityId;

                        client.CallMethod(client.Player.EntityId, new PerformWindupPacket(PerformType.TwoArgs, packet.ActionId, packet.ActionArgId));

                        if (point != null || teamPoint != null)
                        {
                            // What a claim looks like is the lock (TryLockForUse): locked to the
                            // claimant and used interruptibly, the object puts its contested
                            // effect on in place of its owner's - usabledata's specialFX
                            // (class, state, state), arch_eloh_controlpoint_contested for the
                            // Eloh point - aimed at them, until the lock is let go. It has no
                            // claiming state: CONTROLPOINT's states are owned, owned and
                            // unclaimed, and 177 and 180 are in no augmentation's.
                            //
                            // So no Use. To the state it is already in, Use is a transition from
                            // the state to itself, which reads the same key: a second contested
                            // effect that nothing stops, and the owner's put back under it.
                            //
                            // Everyone else is shown the claimant at it. A use with argument 7
                            // has a windup of its own (animation family 1264, FX family 1490),
                            // which their clients play only if told, with the object as its
                            // argument (UseObject.Windup); the recovery ends it, or
                            // ActionInterrupt (CaptureControlPointRecovery). Whoever comes into
                            // view later is shown it then (ShowClaimsTo).
                            if (client.Player.MapChannel != null)
                                client.CellIgnoreSelfCallMethod(client,
                                    new PerformWindupPacket(PerformType.ThreeArgs, packet.ActionId, packet.ActionArgId, obj.EntityId));
                        }
                        else
                            client.CallMethod(packet.EntityId, new UsePacket(client.Player.EntityId, obj.StateId, (int)captureMs));

                        if (teamPoint != null)
                            Battlegrounds.Instance.Claiming(client, teamPoint);

                        if (point != null)
                        {
                            ControlPoints.Instance.Claiming(client.Player.MapChannel, point, client);
                            ControlPoints.Instance.CaptureAlarm(client.Player.MapChannel, point, client.Player);
                        }
                        client.Player.MapChannel.PerformRecovery.Add(controlAction);

                        if (!obj.TriggeredByPlayers.Contains(client))
                            obj.TriggeredByPlayers.Add(client);
                        break;
                    }
                case DynamicObjectType.Lockbox:
                    {
                        // A control point's clan lockbox is the clan's that holds the point
                        // (ControlPoints): out of service to anyone else's client, so only one
                        // that did not know yet asks.
                        if (!ControlPoints.Instance.MayOpenLockbox(client, obj))
                        {
                            ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                            break;
                        }

                        client.CallMethod(client.Player.EntityId, new PerformWindupPacket(PerformType.ThreeArgs, packet.ActionId, packet.ActionArgId, obj.EntityId));
                        client.CallMethod(packet.EntityId, new UsePacket(client.Player.EntityId, obj.StateId, 100));
                        client.Player.MapChannel.PerformRecovery.Add(new ActionData(client.Player, packet.ActionId, packet.ActionArgId, 100));

                        // A clan's lockbox: the window the Use opens draws the tab count, the
                        // balance and the history it was last told, on this entity.
                        if (obj.EntityClassId == EntityClasses.UsableClanLockboxV01)
                            InventoryManager.Instance.SendClanLockboxState(client, obj.EntityId);

                        if (!obj.TriggeredByPlayers.Contains(client))
                            obj.TriggeredByPlayers.Add(client);
                        break;
                    }
                case DynamicObjectType.PracticeDummy when obj.MissionUseAction != null:
                case DynamicObjectType.Logos:
                    {
                        if (!TryLockForUse(client, obj, packet))
                            break;

                        var windupTime = obj.WindupTime == 0
                            ? DefaultScenarioUseWindupMs
                            : obj.WindupTime;
                        // Native UseObject.ProcessWindupArgs/Windup requires the usable ID.
                        // Without it a server-started/recreated action cannot finish client-side.
                        var actionData = new ActionData(client.Player, packet.ActionId, packet.ActionArgId, windupTime);
                        actionData.SourceId = obj.EntityId;

                        client.CallMethod(client.Player.EntityId, new PerformWindupPacket(PerformType.ThreeArgs, packet.ActionId, packet.ActionArgId, obj.EntityId));
                        client.CallMethod(packet.EntityId, new UsePacket(client.Player.EntityId, MissionObjects.StateFor(client, obj), (int)windupTime));
                        client.Player.MapChannel.PerformRecovery.Add(actionData);

                        if (!obj.TriggeredByPlayers.Contains(client))
                            obj.TriggeredByPlayers.Add(client);
                        break;
                    }
                case DynamicObjectType.Kraftwerks:
                    KraftwerksManager.Instance.Use(client, obj, packet.ActionArgId);
                    break;
                case DynamicObjectType.Hortimonculus:
                    AbilityManager.Instance.RequestUseHortimonculus(client, obj, packet);
                    break;
                case DynamicObjectType.DropshipPad:
                    // The hovering ship is a two-state switch to the client, so it offers a use;
                    // there is nothing to do with one - the pad works by walking into the beam.
                    break;
                case DynamicObjectType.TeamTeleporter:
                    // Likewise a team's teleporter (Battlegrounds): it is walked into.
                    break;
                case DynamicObjectType.DropshipBeacon:
                    DropshipBeacons.Use(client, obj, packet);
                    break;
                case DynamicObjectType.PersonalWaypoint:
                    PersonalWaypoints.Use(client, obj, packet);
                    break;
                default:
                    Logger.WriteLog(LogType.Debug, $"Unsupported use of object type {obj.DynamicObjectType}.");
                    ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmUseObjectNotUsable);
                    break;
            }
        }

        internal void DynamicObjectWorker(MapChannel mapChannel, long delta)
        {
            // dynamicObjects
            // dropShips
            // etc...

            // controlPoints
            foreach (var entry in mapChannel.ControlPoints)
            {
                var controlPoint = entry.Value;
                // spawn object
                if (!controlPoint.IsInWorld)
                {
                    controlPoint.RespawnTime -= delta;

                    if (controlPoint.RespawnTime <= 0)
                    {
                        // As its owner has it (ControlPoints); unclaimed only if nobody said.
                        if (controlPoint.StateId == 0)
                            controlPoint.StateId = UseObjectState.CpointStateUnclaimed;
                        if (controlPoint.WindupTime == 0)
                            controlPoint.WindupTime = ControlPoints.CaptureMs;

                        CellManager.Instance.AddToWorld(mapChannel, controlPoint);
                        controlPoint.IsInWorld = true;
                    }
                }

                // check for players neer object
                DynamicObjectProximityWorker(mapChannel, controlPoint, delta);
            }

            // footlocker
            foreach (var entry in mapChannel.FootLockers)
            {
                var footlocker = entry.Value;
                // spawn object
                if (!footlocker.IsInWorld)
                {
                    footlocker.RespawnTime -= delta;

                    if (footlocker.RespawnTime <= 0)
                    {
                        CellManager.Instance.AddToWorld(mapChannel, footlocker);
                        footlocker.IsInWorld = true;
                        footlocker.StateId = UseObjectState.CpointStateUnclaimed;
                        footlocker.WindupTime = 10000;
                    }
                }
            }

            // crafting stations
            KraftwerksManager.Instance.Worker(mapChannel);

            // gibblets: the loot a corpse left, gone once emptied or its time is up
            LootDispenserManager.Instance.GibbletWorker(mapChannel, delta);

            // teleporters
            foreach (var entry in mapChannel.Teleporters)
            {
                var teleporter = entry.Value;
                // spawn object
                if (!teleporter.IsInWorld)
                {
                    teleporter.RespawnTime -= delta;

                    if (teleporter.RespawnTime <= 0)
                    {
                        // Running before it is put in the world: AddToWorld shows it at once to
                        // whoever is in range, in the state it has then (TeleporterRunningState) -
                        // or dark, a battleground point's waypoint, which is closed (Battlegrounds).
                        teleporter.StateId = Battlegrounds.Instance.IsClosedWaypoint(teleporter)
                            ? UseObjectState.TsState0
                            : TeleporterRunningState(teleporter.EntityClassId);
                        CellManager.Instance.AddToWorld(mapChannel, teleporter);
                        teleporter.IsInWorld = true;
                    }
                }

                // check for players neer object
                DynamicObjectProximityWorker(mapChannel, teleporter, delta);
            }

            // dynamicObjects: logos shrines and dropship pads
            foreach (var dynamicObject in mapChannel.DynamicObjects)
            {
                // spawn object
                if (!dynamicObject.IsInWorld)
                {
                    dynamicObject.RespawnTime -= delta;

                    if (dynamicObject.RespawnTime <= 0)
                    {
                        // A shrine is built with no state and gets the usable default here; a
                        // pad's dropship is built hovering (TsState1) and keeps it.
                        if (dynamicObject.StateId == 0)
                        {
                            dynamicObject.StateId = UseObjectState.IdStateActive;
                            dynamicObject.WindupTime = 10000;
                        }

                        CellManager.Instance.AddToWorld(mapChannel, dynamicObject);
                        dynamicObject.IsInWorld = true;
                    }
                }
            }
        }

        /// <summary>
        /// The state a placed teleporter is shown running in. A two-state teleporter's field and
        /// effects are in USE_TS_STATE_1 (56): the waypoint pads, wormholes and the Eloh bridge
        /// waypoint carry their effect there (usabledata.specialFX (class, 56, USE_STATE_NULL)).
        /// The human teleporter (UsableTwoStateHumTeleporter, 7895) is the other way about: its
        /// own mesh, arch_hum_teleporter.geo with its blue field, is USE_TS_STATE_0 (55), and 56
        /// swaps it for arch_hum_teleporter_disabled.geo (usabledata.alternateMesh (7895, 56,
        /// USE_STATE_NULL)), the pad dark (MapUsables sends Thunderhead's unused four 56 for that).
        /// </summary>
        internal static UseObjectState TeleporterRunningState(EntityClasses classId) =>
            (uint)classId == MapUsables.HumanTeleporter ? UseObjectState.TsState0 : UseObjectState.TsState1;

        internal void DynamicObjectProximityWorker(MapChannel mapChannel, DynamicObject obj, long delta)
        {
            switch (obj.DynamicObjectType)
            {
                // teleporters
                case DynamicObjectType.Waypoint:
                case DynamicObjectType.Wormhole:
                case DynamicObjectType.DropshipTeleporter:
                    {
                        // check for players that enter range
                        PlayerEnterWaypoint(obj);

                        // check for players that leave range
                        PlayerExitWaypoint(obj);

                        break;
                    }
                case DynamicObjectType.LocalTeleporter:
                    LocalTeleporterWorker(obj);
                    break;
                // Control point
                case DynamicObjectType.ControlPoint:
                default:
                    break;
            }
        }

        internal DynamicObject CreateScenarioDynamicObject(
            MapChannel mapChannel,
            EntityClasses entityClassId,
            Vector3 position,
            double rotation,
            string scenarioKey,
            bool enabled,
            uint? windupTime = null)
        {
            var dynamicObject = new DynamicObject
            {
                EntityClassId = entityClassId,
                Position = position,
                Rotation = rotation,
                MapContextId = mapChannel?.MapInfo?.MapContextId ?? 0,
                RuntimeMapChannel = mapChannel,
                DynamicObjectType = DynamicObjectType.Logos,
                StateId = UseObjectState.IdStateActive,
                IsEnabled = enabled,
                WindupTime = windupTime.GetValueOrDefault(DefaultScenarioUseWindupMs),
                ScenarioKey = scenarioKey
            };
            return dynamicObject;
        }

        internal void SetScenarioInteractionEnabled(
            MapChannel mapChannel,
            DynamicObject dynamicObject,
            bool enabled)
        {
            if (mapChannel == null || dynamicObject == null)
                return;

            dynamicObject.IsEnabled = enabled;
            if (dynamicObject.SceneRunId != null || dynamicObject.ScenarioKey != null)
            {
                var classInfo = EntityClassManager.Instance.GetClassInfo(dynamicObject.EntityClassId)
                    ?? throw new GameplayRejectionException($"Missing scene object class {dynamicObject.EntityClassId}.");
                var targetable = classInfo.TargetFlag || enabled;
                if (dynamicObject.MissionUseAction != null)
                    targetable = IsTargetableFor(mapChannel.ClientList.FirstOrDefault(
                        client => client.Player?.Id == dynamicObject.SceneOwnerCharacterId), dynamicObject);
                CellManager.Instance.CellCallMethod(mapChannel, dynamicObject, new IsTargetablePacket(targetable));
            }
            if (dynamicObject.MissionConversation != null)
            {
                if (CellManager.TryGetCellCoordinates(dynamicObject.Position, out var x, out var z))
                    foreach (var recipient in CellManager.Instance.GetClientsInCells(mapChannel,
                        CellManager.Instance.CreateCellMatrix(mapChannel, x, z)))
                        recipient.CallMethod(dynamicObject.EntityId,
                            (_missionManager ?? MissionApplication.Instance).ObjectConversations.Status(recipient, dynamicObject));
                return;
            }
            // To each client its own: whether the object is mission activated is the player's (MissionObjects).
            SendUsableInfo(mapChannel, dynamicObject, dynamicObject.WindupTime);

            if (enabled && dynamicObject.MissionLootSource != null &&
                CellManager.TryGetCellCoordinates(dynamicObject.Position, out var cellX, out var cellZ))
            {
                var cells = CellManager.Instance.CreateCellMatrix(mapChannel, cellX, cellZ);
                foreach (var client in CellManager.Instance.GetClientsInCells(mapChannel, cells))
                    PublishRewardLoot(client, dynamicObject);
            }
        }

        /// <summary>
        /// An object's UsableInfo to every client in its cells, each with the mission that
        /// activates the object for its own player (MissionObjects).
        /// </summary>
        private void SendUsableInfo(MapChannel mapChannel, DynamicObject dynamicObject, uint windupTime)
        {
            if (mapChannel == null || !CellManager.TryGetCellCoordinates(dynamicObject.Position, out var x, out var z))
                return;

            foreach (var client in CellManager.Instance.GetClientsInCells(mapChannel, CellManager.Instance.CreateCellMatrix(mapChannel, x, z))
                .Where(client => IsShownTo(client, dynamicObject)))
                client.CallMethod(dynamicObject.EntityId,
                    MissionObjects.InfoFor(client, dynamicObject, dynamicObject.IsEnabled, windupTime, _missionManager));
        }

        // 1 object to n client's
        internal void CellIntroduceDynamicObjectToClients(DynamicObject dynamicObject, List<Client> listOfClients)
        {
            foreach (var client in listOfClients)
                CreateDynamicObjectOnClient(client, dynamicObject);
        }

        // n objects to 1 client
        internal void CellIntroduceDynamicObjectsToClient(Client client, List<DynamicObject> listOfObjects)
        {
            foreach (var dynamicObject in listOfObjects)
                CreateDynamicObjectOnClient(client, dynamicObject);
        }

        /// <summary>
        /// Whether the client is given the object at all. A mission scene's object belongs to the
        /// player whose scene put it down (SceneOwnerCharacterId): each player on the mission has
        /// a copy of their own, in the same place - Hitting 'em Where It Hurts (432) puts three gas
        /// harvesters down for each player who takes it - and only its owner can hit or use it
        /// (PracticeTargetManager.CanHit, SceneApplication). Every copy used to go to everyone in
        /// range, stacked on one another, and a player who locked on to another's copy had their
        /// shot dropped and their Lightning refused with "no target". Now each player is sent their
        /// own copy alone; what is nobody's (no scene, or no owner) goes to everyone as before.
        /// </summary>
        internal static bool IsShownTo(Client client, DynamicObject obj) =>
            obj == null || obj.SceneRunId == null || obj.SceneOwnerCharacterId == 0 ||
            client?.Player != null && client.Player.Id == obj.SceneOwnerCharacterId;

        // Presentation eligibility is deliberately cheap. Scenes.CanUseObject still validates
        // the durable assignment, generation and actor identity before accepting an actual use.
        internal static bool MissionUseAvailable(Client client, DynamicObject obj) =>
            obj?.MissionUseAction is not { } use || client?.Player is { } player &&
            (obj.SceneOwnerCharacterId == 0 || obj.SceneOwnerCharacterId == player.Id) &&
            player.Missions.TryGetValue(use.MissionId, out var mission) && mission.State == MissionState.Active &&
            mission.Objectives.TryGetValue(use.ObjectiveId, out var objective) && objective.State == MissionObjectiveState.Incomplete;

        /// <summary>
        /// Whether the client may pick the object out - the use key and the mouse go only to a
        /// targetable usable. A class the client makes targetable is; so is an enabled object a
        /// scene or an instance's own script put down (SceneRunId, ScenarioKey), whatever its
        /// class says. The Caves of Donn's gate (UsableDoorForeanElohCaveofDonnV01) and cave-ins
        /// (UsableInertDestTerraCaveinV02) are classes with no target flag that an instance puts
        /// down itself, with no scene run: they were sent untargetable, and a player could walk
        /// up to them and never use them. A world_usable row the players may use is too
        /// (PlacedUsables, its usable column): the Minos Caverns prison cell door
        /// (UsableDoorBanePrisonV01), "opened by hand", had no target flag and could not be.
        /// </summary>
        internal static bool IsTargetableFor(Client client, DynamicObject obj) =>
            obj != null && IsShownTo(client, obj) && (obj.MissionUseAction != null
                ? obj.IsEnabled && MissionUseAvailable(client, obj)
                : EntityClassManager.Instance.GetClassInfo(obj.EntityClassId)?.TargetFlag == true ||
                    (obj.SceneRunId != null || obj.ScenarioKey != null || obj.DynamicObjectType == DynamicObjectType.PlacedUsable) && obj.IsEnabled);

        internal void CreateDynamicObjectOnClient(Client client, DynamicObject dynamicObject)
        {
            if (dynamicObject == null || !IsShownTo(client, dynamicObject))
                return;

            // One this client holds from beyond its cells is taken off it first: made anew, not
            // updated (Landmarks).
            Landmarks.Entering(client, dynamicObject);

            if (dynamicObject.EntityClassId == 0)
                return;
				
            var classInfo = EntityClassManager.Instance.GetClassInfo(EntityManager.Instance.GetEntityClassId(dynamicObject.EntityId));

            if (classInfo == null)
                return;

            // An FX emitter is no usable - it has no Recv_UsableInfo to take the state below.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.Emitter)
            {
                client.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(dynamicObject.EntityId, dynamicObject.EntityClassId, EmitterManager.EntityData(dynamicObject, classInfo)));
                return;
            }

            // Scenery is no usable either: what a .map places, made the way the client's own map
            // loader makes it (gamemap.py: CreateEntity, then a position and an orientation).
            // A piece whose class is a usable all the same is given the state it is to stand
            // in, which is what puts that state's effect on it (usable.py Recv_UsableInfo); it
            // is sent as out of service, so it is neither used nor picked out.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.Scenery)
            {
                var scenery = new List<PythonPacket>
                {
                    new IsTargetablePacket(false),
                    new WorldLocationDescriptorPacket(dynamicObject.Position, dynamicObject.Rotation)
                };

                if (dynamicObject.StateId != 0)
                    scenery.Add(new UsableInfoPacket(false, dynamicObject.StateId, 0, 0, 0));

                client.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(dynamicObject.EntityId, dynamicObject.EntityClassId, scenery));
                return;
            }

            // An ambient figure is a usable nobody can use: its one state, which is what starts its animation.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.AmbientNpc)
            {
                client.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(dynamicObject.EntityId, dynamicObject.EntityClassId, AmbientNpcs.EntityData(dynamicObject)));
                return;
            }

            var entityData = new List<PythonPacket>
            {
                // PhysicalEntity
                new IsTargetablePacket(IsTargetableFor(client, dynamicObject)),
                new WorldLocationDescriptorPacket(dynamicObject.Position, dynamicObject.Rotation)
            };

            // A control point a clan holds: whose it is, ahead of UsableInfo. The owner picks the
            // state's effect - your clan's, another's - and the client only keeps it when told:
            // the state that comes next is what takes it (ClanAssociationPacket).
            if (ControlPoints.Instance.ClanShownBy(dynamicObject) is { } owningClan)
                entityData.Add(new ClanAssociationPacket(owningClan));

            // In service to this client or not, for an object that is so to some and not others:
            // a clan's control point, and its lockbox (ControlPoints).
            var enabled = ControlPoints.Instance.ShownUsable(client, dynamicObject) ?? dynamicObject.IsEnabled;

            if (dynamicObject.MissionConversation is { } conversation)
            {
                entityData.Add(new NPCInfoPacket(conversation.NpcPackageId));
                entityData.Add((_missionManager ?? MissionApplication.Instance).ObjectConversations.Status(client, dynamicObject));
            }
            else
                // With the mission that activates it for this client's player (MissionObjects).
                entityData.Add(MissionObjects.InfoFor(
                    client, dynamicObject,
                    // A beacon's ship is in service for its deployer's squad alone (DropshipBeacons),
                    // and a Personal Waypoint for its owner, or their squad (PersonalWaypoints).
                    dynamicObject.DynamicObjectType == DynamicObjectType.DropshipBeacon
                        ? DropshipBeacons.ShowTo(client, dynamicObject)
                        : dynamicObject.DynamicObjectType == DynamicObjectType.PersonalWaypoint
                            ? PersonalWaypoints.ShowTo(client, dynamicObject)
                            : enabled,
                    dynamicObject.WindupTime, _missionManager));

            // Only for an object that actually has a lock. An unlocked usable is the default the
            // client already assumes, and sending a lock of zeroes would tell it the same thing
            // at the cost of a packet per object per client.
            // Open for this player if they have completed the mission it asks for (MissionLocks).
            if (dynamicObject.Lock != null)
                entityData.Add(MissionLocks.InfoFor(client, dynamicObject));

            // A clan control point: whether it is a PvP one. The client keeps the answer and
            // asks for it nowhere (PvPEnabledPacket).
            if (IsClanControlPoint(classInfo))
                entityData.Add(new PvPEnabledPacket(IsPvPClanControlPoint(dynamicObject.EntityClassId)));

            if (dynamicObject.DynamicObjectType == DynamicObjectType.PracticeDummy)
            {
                entityData.Add(new TargetCategoryPacket(TargetCategory.Object));
                entityData.Add(new DamageInfoPacket(
                    dynamicObject.IsEnabled, false,
                    dynamicObject.MissionDestruction?.HitPoints ?? PracticeTargetManager.HitPoints,
                    dynamicObject.MissionDestruction == null ? PracticeTargetManager.HitPoints : dynamicObject.CurrentHitPoints));
            }

            // A destructible world object the server put down: an object, and its hit points.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.Destructible)
                entityData.AddRange(PlacedDestructibles.EntityData(dynamicObject));

            client.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(dynamicObject.EntityId, dynamicObject.EntityClassId, entityData));
            PublishRewardLoot(client, dynamicObject);

            // A lootable container: opened or closed to this client, their lock, and what they have left in it (WorldContainers).
            WorldContainers.Introduce(client, dynamicObject);

            // A Hortimonculus plant: its owner and its hit points.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.Hortimonculus)
                AbilityManager.ShowPlantTo(client, dynamicObject);

            // A force field: its hit points, and whether it blocks this client's avatar.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.ForceField)
                ForceFields.ShowTo(client, dynamicObject);

            // A battleground's control point: the team that holds it.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.ControlPoint)
                Battlegrounds.Instance.ShowTo(client, dynamicObject);

            // A Personal Waypoint: its hit points, and what it is to this client.
            if (dynamicObject.DynamicObjectType == DynamicObjectType.PersonalWaypoint)
                PersonalWaypoints.Introduce(client, dynamicObject);

            // A propellant pool's proxy: the pool burning on it.
            PropellantPools.ShowTo(client, dynamicObject);

            // An EMP bomb still waiting to go off: its effect, for the blast to play on.
            AbilityManager.ShowPlacedBombTo(client, dynamicObject);

            // A mag flash grenade still waiting to go off: its delay effect, for the flash to play on.
            AbilityManager.ShowFlashGrenadeTo(client, dynamicObject);

            // A firework's, a flare's or a smoke grenade's: what is going on it (AbilityManager.Toys).
            AbilityManager.ShowLocationEffectTo(client, dynamicObject);

            // Someone is partway through using it. Players are introduced before objects, and the
            // user is standing at it, so this client already has the actor the effect runs to.
            if (dynamicObject.UsedBy != null)
            {
                client.CallMethod(dynamicObject.EntityId, new LockToActorPacket(dynamicObject.UsedBy.EntityId));
                client.CallMethod(dynamicObject.EntityId, UseInterruptibleOf(dynamicObject, dynamicObject.UsedBy));
            }
        }

        /// <summary>
        /// UseInterruptible for an actor's timed use of an object. A clan control point is told
        /// the clan of whoever is using it as well - its in-use effect is by the clan that holds
        /// it and the clan that is at it - and its client method takes that argument or fails;
        /// a user in no clan is the AFS's. Any other object is told the actor alone.
        /// </summary>
        internal static UseInterruptiblePacket UseInterruptibleOf(DynamicObject obj, Actor user)
        {
            if (!IsClanControlPoint(EntityClassManager.Instance.GetClassInfo(obj.EntityClassId)))
                return new UseInterruptiblePacket(user.EntityId);

            var clanId = (user as Manifestation)?.ClanId ?? 0;

            return new UseInterruptiblePacket(user.EntityId, clanId != 0 ? (int)clanId : ControlPoints.VirtualClanAfs);
        }

        /// <summary>TEST_ClanControlPoint_PvE: the one class of the client's with the CLANCONTROLPOINT augmentation.</summary>
        public const EntityClasses PveClanControlPointClass = (EntityClasses)29329;

        /// <summary>Whether objects of the class are clan control points: the client gives them Recv_PvPEnabled and Recv_ClanAssociation.</summary>
        public static bool IsClanControlPoint(EntityClass classInfo)
        {
            return classInfo?.Augmentations != null && classInfo.Augmentations.Contains(AugmentationType.ClanControlPoint);
        }

        /// <summary>
        /// What PvPEnabled says of a clan control point of this class: false for the PvE test
        /// point, as its name has it, and for any other what the client holds until told.
        /// </summary>
        public static bool IsPvPClanControlPoint(EntityClasses classId)
        {
            return classId != PveClanControlPointClass;
        }

        private static void PublishRewardLoot(Client client, DynamicObject dynamicObject)
        {
            var source = dynamicObject.MissionLootSource;
            if (source != null &&
                client.Player?.Missions.TryGetValue(source.MissionId, out var mission) == true &&
                mission.Objectives.TryGetValue(source.ObjectiveId, out var objective) &&
                objective.State is MissionObjectiveState.Incomplete or MissionObjectiveState.Completed &&
                MapInstanceScope.Contains(client.Player?.MapChannel, dynamicObject))
            {
                var lootManager = LootDispenserManager.Instance;
                var map = client.Player.MapChannel;
                if (dynamicObject.LootDispenserEntityId == 0)
                    lootManager.AttachRewardLoot(client, map, dynamicObject);
                else if (map.LootDispensers.TryGetValue(dynamicObject.LootDispenserEntityId, out var loot) &&
                         ReferenceEquals(loot.OwnerClient, client))
                {
                    lootManager.AttachInfo(client, loot);
                    lootManager.LootInfo(client, loot);
                    lootManager.CanLootItems(client, loot);
                }
            }
        }

        internal void CellDiscardDynamicObjectToClients(ulong entityId, List<Client> clients)
        {
            if (entityId == 0)
                return;

            foreach (var client in clients)
                EntityManager.Instance.DestroyPhysicalEntity(client, entityId, EntityType.Object);
        }

        internal void CellDiscardDynamicObjectsToClient(Client client, List<DynamicObject> discardObjects)
        {
            foreach (var dynamicObject in discardObjects.Where(obj => IsShownTo(client, obj)))
                client.CallMethod(SysEntity.ClientMethodId, new DestroyPhysicalEntityPacket(dynamicObject.EntityId));
        }

        /* Destroys an object on client and serverside
         * Frees the memory and informs clients about removal
         */
        internal void DynamicObjectDestroy(MapChannel mapChannel, DynamicObject dynObject)
        {
            // TODO, check timers
            // remove from world
            EntityManager.Instance.UnregisterEntity(dynObject.EntityId);
            CellManager.Instance.RemoveFromWorld(mapChannel, dynObject);

            // destroy callback
            Logger.WriteLog(LogType.Debug, "ToDO remove dynamic object from server");
        }

        #region Use lock

        /// <summary>
        /// Starts a timed use of an object, or refuses it because someone else is partway through
        /// one. Control points and logos objects only: a capture or a tablet is one player's at a
        /// time, and both classes have an in-use effect for the client to play.
        ///
        /// Everyone in range, the user included, gets LockToActor(user) and then
        /// UseInterruptible(user). The lock turns the HUD's use prompt into the in-use text for
        /// everyone else and is what the client checks before it plays the effect; the effect runs
        /// from the object to the user until the use ends (<see cref="ReleaseUseLock"/>).
        ///
        /// A holder that is no longer waiting on a use of this object - one whose action was
        /// dropped without a recovery - does not keep it: the lock passes to the new user.
        ///
        /// A refusal is ActorManager.RefuseRequest - UserActionFailed and ActionFailed - which ends
        /// the client's windup and clears its pending action. The client has no in-use message, so
        /// it shows its generic "cannot do that now".
        /// </summary>
        private bool TryLockForUse(Client client, DynamicObject obj, RequestUseObjectPacket packet)
        {
            var user = client.Player;
            var holder = obj.UsedBy;

            if (holder != null && IsUsing(user.MapChannel, holder, obj))
            {
                Logger.WriteLog(LogType.Debug, $"{user.FamilyName} asked to use object {obj.EntityId}, which {(holder == user ? "they are already using" : $"entity {holder.EntityId} is using")}. Refused.");
                ActorManager.RefuseRequest(client, packet.ActionId, packet.ActionArgId, PlayerMessage.PmCannotPerformActionNow);
                return false;
            }

            obj.UsedBy = user;

            CellManager.Instance.CellCallMethod(obj, new LockToActorPacket(user.EntityId));
            CellManager.Instance.CellCallMethod(obj, UseInterruptibleOf(obj, user));

            return true;
        }

        /// <summary>Whether <paramref name="actor"/> still has a use of <paramref name="obj"/> waiting to finish.</summary>
        private static bool IsUsing(MapChannel mapChannel, Actor actor, DynamicObject obj)
        {
            return mapChannel != null
                   && (LandingZoneAssaults.IsCapturing(mapChannel, actor, obj) || mapChannel.PerformRecovery.Any(a => a.Actor == actor && a.ActionId == ActionId.UseObject && a.SourceId == obj.EntityId));
        }

        /// <summary>
        /// Ends the lock a use-object action holds, if it holds one: when the use finishes, when it
        /// is interrupted, or when its actor leaves the map with it still pending. An interrupted
        /// use - or one whose actor died, or left - gets UseInterrupted first, which takes the
        /// in-use effect off; LockToActor(0) then clears the lock, which also takes the effect off
        /// and puts the object's state effect back. Either way, nothing is left showing the object
        /// as in use.
        ///
        /// The object is the action's SourceId, and it is only unlocked if this action's actor is
        /// the one holding it, so a use of anything else - a footlocker, a station, a
        /// Hortimonculus plant - passes through untouched.
        /// </summary>
        internal void ReleaseUseLock(ActionData action, bool interrupted)
        {
            if (action.ActionId != ActionId.UseObject || action.SourceId == 0)
                return;

            if (!EntityManager.Instance.TryGetObject(action.SourceId, out var obj) || obj.UsedBy != action.Actor)
                return;

            obj.UsedBy = null;

            if (interrupted || action.IsInrerrupted || action.Actor.State == CharacterState.Dead)
                CellManager.Instance.CellCallMethod(obj, new UseInterruptedPacket(action.Actor.EntityId));

            CellManager.Instance.CellCallMethod(obj, new LockToActorPacket(0));
        }

        #endregion

        #region ControlPoint

        /// <summary>
        /// Whether an object is a control point somebody fights over - the world's (ControlPoints)
        /// or a match's (Battlegrounds) - and not a scene's object of the same kind.
        /// </summary>
        private static bool IsFoughtOver(DynamicObject obj) =>
            ControlPoints.Instance.PointOf(obj) != null || Battlegrounds.Instance.PointOf(obj) != null;

        /// <summary>The control point somebody fights over that an action is a use of, or null.</summary>
        private static DynamicObject ClaimedBy(ActionData action)
        {
            return action != null
                   && action.ActionId == ActionId.UseObject && action.ActionArgId == ControlPointUseArgId
                   && action.SourceId != 0
                   && EntityManager.Instance.TryGetObject(action.SourceId, out var obj)
                   && obj.DynamicObjectType == DynamicObjectType.ControlPoint && IsFoughtOver(obj)
                ? obj
                : null;
        }

        /// <summary>
        /// Shows a client the claims under way by players it has just been given: the claimant's
        /// windup, which went to whoever could see them when the claim began (RequestUseObject)
        /// and to nobody since. Without it a player arriving partway through sees the object's
        /// contested effect run to somebody standing idle.
        ///
        /// Called once the client has everything else of the same change of view (CellManager),
        /// objects included: the windup's effect is aimed at the object, and a client that has
        /// not got the object yet aims it at nothing. It goes once for each time the claimant's
        /// entity is made there, and is not sent again to aim it better: the client ignores a
        /// windup of the action an actor is already winding up (Recv_PerformWindup returns on
        /// doneWindup).
        /// </summary>
        internal void ShowClaimsTo(Client viewer, IEnumerable<Client> introduced)
        {
            var mapChannel = viewer?.Player?.MapChannel;

            if (mapChannel == null || introduced == null || mapChannel.PerformRecovery.Count == 0)
                return;

            foreach (var action in mapChannel.PerformRecovery.ToArray())
            {
                if (action == null || action.IsInrerrupted || action.Actor == null || action.Actor == viewer.Player)
                    continue;

                var obj = ClaimedBy(action);

                if (obj == null || obj.UsedBy != action.Actor)
                    continue;

                if (!introduced.Any(client => client != null && client != viewer && client.Player == action.Actor))
                    continue;

                // Cloaked, and not to this one's squad: their entity was not made there.
                if (action.Actor is Manifestation claimant && Detection.IsHiddenFrom(claimant, viewer))
                    continue;

                viewer.CallMethod(action.Actor.EntityId,
                    new PerformWindupPacket(PerformType.ThreeArgs, action.ActionId, action.ActionArgId, obj.EntityId));
            }
        }

        /// <summary>
        /// A control point's use has run its time (ActorActionManager): the point is the AFS's,
        /// or the player's clan's, if the player is still standing at it and its garrison is
        /// still down (ControlPoints). An object of this kind that is not one of the world's
        /// points - a scene's - changes state as it always did. Either way the use counts for a
        /// mission that asks for it.
        /// </summary>
        internal void CaptureControlPointRecovery(MapChannel mapChannel, ActionData action)
        {
            // Over a copy: a point a clan takes or loses has its object changed for another
            // (ControlPoints.Rebuild), which puts the new one in the map's list as this runs.
            foreach (var entry in mapChannel.ControlPoints.ToArray())
            {
                var controlpoint = entry.Value;

                foreach (var client in controlpoint.TriggeredByPlayers)
                    if (client.Player == action.Actor)
                    {
                        controlpoint.TriggeredByPlayers.Remove(client);

                        // Interrupted: everyone, the claimant too, has been told so and the
                        // request is closed (ActorActionManager, as for any use).
                        if (action.IsInrerrupted)
                            break;

                        // As with a logos: a capture belongs to whoever is still standing at the
                        // point when its ten seconds are up.
                        if (!IsInUseRange(action.Actor, controlpoint))
                        {
                            Logger.WriteLog(LogType.Security,
                                $"{client.Player.FamilyName} was no longer at control point {controlpoint.EntityId} when the use finished; not captured.");
                            break;
                        }

                        var point = ControlPoints.Instance.PointOf(controlpoint);
                        var teamPoint = Battlegrounds.Instance.PointOf(controlpoint);

                        if (teamPoint != null)
                        {
                            if (!Battlegrounds.Instance.Captured(client, teamPoint))
                                break;
                        }
                        else if (point != null)
                        {
                            if (!ControlPoints.Instance.Captured(mapChannel, client, point))
                                break;
                        }
                        else
                        {
                            controlpoint.TargetCategory = controlpoint.TargetCategory == TargetCategory.Friendly ? TargetCategory.Hostile : TargetCategory.Friendly;
                            controlpoint.StateId = controlpoint.StateId == UseObjectState.CpointStateFactionAOwned ? UseObjectState.CpointStateFactionBOwned : UseObjectState.CpointStateFactionAOwned;

                            CellManager.Instance.CellCallMethod(
                                mapChannel,
                                controlpoint,
                                new ForceStatePacket(controlpoint.StateId, 100));
                            CellManager.Instance.CellCallMethod(
                                mapChannel,
                                controlpoint,
                                new UsableInfoPacket(
                                    controlpoint.IsEnabled,
                                    controlpoint.StateId,
                                    0,
                                    10000,
                                    0));
                        }

                        (_missionManager ?? MissionApplication.Instance).RecordProgress(
                            client,
                            MissionProgressEvent.Interaction(
                                (uint)controlpoint.EntityClassId));
                        break;
                    }
            }
        }

        #endregion

        #region Dropship
        /// <summary>
        /// Ticks the dropships owned by one map through their phases. A spawner lands, drops its
        /// creatures and leaves. A teleporter is either the departure or arrival end of a
        /// player's flight.
        /// </summary>
        public void DropshipsWorker(MapChannel mapChannel, long timePassed)
        {
            foreach (var entry in Dropships.ToArray())
            {
                var dropship = entry.Value;
                if (!ReferenceEquals(dropship.RuntimeMapChannel, mapChannel))
                    continue;

                if (dropship.DropshipType != DropshipType.Spawner && dropship.DropshipType != DropshipType.Teleporter)
                {
                    Logger.WriteLog(LogType.Debug, $"error dropshiptype {dropship.DropshipType}");
                    Dropships.Remove(entry.Key);
                    continue;
                }

                // A teleporter dropship whose passenger has gone (a dropped connection) has
                // nothing left to do; take it out of the world rather than fly it into a null.
                if (dropship.DropshipType == DropshipType.Teleporter && (dropship.Client?.Player == null || dropship.Client.Player.Disconected))
                {
                    var lostMap = dropship.RuntimeMapChannel ?? Maps.FindByContextId(dropship.MapContextId);
                    if (lostMap != null)
                        CellManager.Instance.RemoveFromWorld(lostMap, dropship);

                    Dropships.Remove(entry.Key);
                    continue;
                }

                dropship.PhaseTimeleft -= timePassed;

                if (dropship.PhaseTimeleft > 0)
                    continue;

                if (dropship.Phase == 0 || dropship.Phase == 1 || dropship.Phase == 4)
                    CellManager.Instance.CellCallMethod(mapChannel, dropship, new ForceStatePacket(dropship.StateId, 0));

                switch (dropship.Phase)
                {
                    case 0:
                        dropship.Phase = 1;
                        dropship.StateId = UseObjectState.CsStateSpawn;
                        break;
                    case 1:
                        dropship.Phase = 2;
                        dropship.PhaseTimeleft = 2000;
                        break;
                    case 2:
                        dropship.Phase = 3;

                        if (dropship.DropshipType == DropshipType.Teleporter && dropship.Role == DropshipRole.Departure)
                        {
                            // Aboard: everyone sees the player fade, the player sees the teleport begin.
                            CellManager.Instance.CellCallMethod(dropship.Client.Player.MapChannel, dropship.Client.Player, new PreTeleportPacket(TeleportType.Default));
                            dropship.Client.CallMethod(SysEntity.ClientMethodId, new BeginTeleportPacket());
                        }

                        if (dropship.DropshipType == DropshipType.Teleporter && dropship.Role == DropshipRole.Arrival &&
                            dropship.Client.Player.MapContextId == dropship.MapContextId)
                        {
                            // Down the beam, now the ship is over the pad: TeleportArrival stops the
                            // fade the player has been held in and plays the arrival effect on them
                            // (actor.py _PlayTeleportArrivalFX). Everyone else's clients only: the
                            // passenger's own plays it on its own clock - the Teleport's delay on
                            // this map, leaving the loading screen on another - and a second one
                            // would play the effect twice.
                            dropship.Client.CellIgnoreSelfCallMethod(dropship.Client, new TeleportArrivalPacket());
                        }

                        if (dropship.DropshipType == DropshipType.Spawner)
                        {
                            // create list of creatures to spawn
                            var creatureList = SpawnPoolManager.Instance.CreateListOfCreatures(dropship.SpawnPool);

                            // spawn creatures
                            try
                            {
                                SpawnPoolManager.Instance.SpawnCreatures(dropship.SpawnPool, creatureList, dropship.Arrival);
                            }
                            finally
                            {
                                SpawnPoolManager.Instance.DecreaseQueuedCreatureCount(dropship.SpawnPool, creatureList.Count);
                            }
                        }

                        break;
                    case 3:
                        dropship.PhaseTimeleft = 3000;
                        dropship.Phase = 4;
                        dropship.StateId = UseObjectState.CsStateEnd;
                        break;
                    case 4:
                        dropship.Phase = 5;
                        dropship.PhaseTimeleft = 5000;

                        if (dropship.DropshipType == DropshipType.Teleporter && dropship.Role == DropshipRole.Arrival)
                        {
                            // Free to go as the ship lifts off - and in the world as far as the
                            // server is concerned from the same moment. It used to wait for the
                            // ship to be gone five seconds later, and every step the player took
                            // in between was dropped ("Ignored movement outside the active world
                            // state: Teleporting").
                            dropship.Client.CallMethod(SysEntity.ClientMethodId, new UnrequestMovementBlockPacket());

                            if (dropship.Client.PendingTransfer == null &&
                                dropship.Client.Player.MapContextId == dropship.MapContextId)
                            {
                                dropship.Client.State = ClientState.Ingame;

                                // Placed while Teleporting, passed over by the cells since: the
                                // players who landed or walked by meanwhile, both ways (BR-165).
                                CellManager.Instance.CatchUp(dropship.Client);

                                // The buffs brought from the map left, now the player is in the
                                // world and an attach around them reaches their own client too.
                                EffectCarry.Restore(dropship.Client);

                                Maps.ResumeMissionScenes(dropship.Client);
                                ManifestationManager.Instance.FinishArrival(dropship.Client);
                                ManifestationManager.Instance.ResetInactivity(dropship.Client);
                            }
                        }
                        break;
                    case 5:
                        if (dropship.DropshipType == DropshipType.Teleporter)
                        {
                            if (dropship.Role == DropshipRole.Departure)
                                DepartDropship(dropship.Client, dropship);
                        }

                        if (dropship.DropshipType == DropshipType.Spawner)
                            SpawnPoolManager.Instance.DecreaseQueueCount(dropship.SpawnPool);

                        // remove object
                        CellManager.Instance.RemoveFromWorld(mapChannel, dropship);

                        Dropships.Remove(dropship.EntityId);
                        break;
                    default:
                        Logger.WriteLog(LogType.Error, $"Unsupported phase {dropship.Phase}");
                        break;
                }
            }
        }

        #endregion

        #region Footlocker

        internal void FootlockerRecovery(MapChannel mapChannel, ActionData action)
        {
            // The client defaults usable props without usabledata rows to argument 1.
            // Scenario props are DynamicObjects, not Logos, so they recover here.
            // Reward props open their dispenser; other props emit InteractionUsed.
            foreach (var obj in mapChannel.DynamicObjects)
            {
                if (action.SourceId != obj.EntityId)
                    continue;

                foreach (var client in obj.TriggeredByPlayers)
                {
                    if (client.Player != action.Actor)
                        continue;

                    obj.TriggeredByPlayers.Remove(client);

                    if (action.IsInrerrupted)
                        return;

                    if (!IsInUseRange(action.Actor, obj))
                    {
                        Logger.WriteLog(LogType.Security,
                            $"{client.Player.FamilyName} was no longer at object {obj.EntityId} when the use finished; nothing given.");
                        return;
                    }

                    // The Ojasa hive's Shocking Device (OjasaHive).
                    if (OjasaHive.Used(mapChannel, client, obj))
                        return;

                    // Pravus Research's keypass scanner (PravusResearchFacility).
                    if (PravusResearchFacility.Used(mapChannel, client, obj))
                        return;

                    if (obj.MissionUseAction != null)
                    {
                        (_missionManager ?? MissionApplication.Instance).Scenes.UseObject(client, obj, action.ActionArgId);
                        return;
                    }

                    // Usable supplies mouse targeting; its completion opens loot, never claims it.
                    if (obj.MissionLootSource != null || obj.LootDispenserEntityId != 0)
                    {
                        // Emptied in an attempt the player gave up: the use is the objective.
                        if (obj.LootDispenserEntityId != 0 &&
                            !LootDispenserManager.Instance.FinishEmptyRewardLoot(client, mapChannel, obj))
                            LootDispenserManager.Instance.RequestCorpseLooting(
                                client,
                                new Packets.LootDispenser.Client.RequestCorpseLootingPacket
                                {
                                    EntityId = obj.LootDispenserEntityId
                                });
                        return;
                    }

                    SendUsableInfo(mapChannel, obj, obj.WindupTime == 0 ? DefaultScenarioUseWindupMs : obj.WindupTime);

                    // A corpse, bin or crate a mission wants searched: open to the searcher.
                    MissionObjects.OpenFor(client, obj);

                    (_missionManager ?? MissionApplication.Instance).RecordProgress(
                        client,
                        MissionProgressEvent.Interaction((uint)obj.EntityClassId));
                    return;
                }
            }

            Logger.WriteLog(LogType.Debug, $"ToDo: FootlockerRecovery (real Footlocker loot generation), ActionId = {action.ActionId} ActionArgId = {action.ActionArgId}");
        }

        internal void InitFootlockers()
        {
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var footlockers = unitOfWork.Footlockers.GetFootlockers();

            foreach (var footlocker in footlockers)
            {
                var mapChannel = MapChannelManager.Instance.FindByContextId(footlocker.MapContextId);

                var newFootlocker = new DynamicObject
                {
                    Position = footlocker.Position,
                    Rotation = footlocker.Rotation,
                    MapContextId = footlocker.MapContextId,
                    EntityClassId = (EntityClasses)footlocker.ClassId,
                    DynamicObjectType = DynamicObjectType.Lockbox,
                    Comment = footlocker.Comment
                };

                mapChannel.FootLockers.Add(footlocker.Id, newFootlocker);
            }
        }

        #endregion

        #region Logos
        internal void LogosRecovery(MapChannel mapChannel, ActionData action)
        {
            foreach (var obj in mapChannel.DynamicObjects)
            {
                foreach (var client in obj.TriggeredByPlayers)
                    if (client.Player == action.Actor)
                    {
                        if (action.IsInrerrupted)
                        {
                            Logger.WriteLog(LogType.Debug, $"Action is interupted");
                            obj.TriggeredByPlayers.Remove(client);
                            //CellManager.Instance.CellCallMethod(mapChannel, action.Actor, new PerformWindupPacket(PerformType.TwoArgs, action.ActionId, action.ActionArgId));
                            break;
                        }

                        // Still at it when the ten seconds are up, not only when they started.
                        // The client interrupts a use the moment the player moves (useobject.py
                        // sets moveInterrupts), so the only client this refuses is one that did
                        // not - and a tablet is a permanent thing to be given for a use that was
                        // walked away from.
                        if (!IsInUseRange(action.Actor, obj))
                        {
                            Logger.WriteLog(LogType.Security,
                                $"{client.Player.FamilyName} was no longer at logos object {obj.EntityId} when the use finished; nothing given.");
                            obj.TriggeredByPlayers.Remove(client);
                            break;
                        }

                        Logger.WriteLog(LogType.Debug, $"Action Exicuted");
                        obj.TriggeredByPlayers.Remove(client);
                        CellManager.Instance.CellCallMethod(
                            obj,
                            new UsableInfoPacket(
                                obj.IsEnabled,
                                obj.StateId,
                                0,
                                obj.WindupTime == 0 ? DefaultScenarioUseWindupMs : obj.WindupTime,
                                0));

                        var logosId = 0u;
                        Logos shrine = null;
                        foreach (var entry in mapChannel.DynamicObjects)
                        {
                            if (entry is not Logos logos ||
                                action.SourceId != logos.EntityId)
                                continue;

                            logosId = logos.Id;
                            shrine = logos;
                            break;
                        }

                        var haveLogos = logosId != 0 &&
                                        client.Player.Logos.Any(logos => logos == logosId);
                        if (logosId != 0 && !haveLogos)
                        {
                            _updateCharacter(client, CharacterUpdate.Logos, logosId);

                            if (client.Player.Logos.Contains(logosId))
                                PlayLogosAcquire(shrine ?? obj, client.Player);
                        }
                        (_missionManager ?? MissionApplication.Instance).RecordProgress(
                            client,
                            MissionProgressEvent.Interaction((uint)obj.EntityClassId));

                        break;
                    }
            }
        }
        /// <summary>
        /// The shrine giving up its logos to the player: OBJ_RECEIVE_LOGOS (416) argument 1, whose
        /// client class (abilities.newobjectability) does nothing but play the action's FX family,
        /// OBJECT_ABILITY_LOGOS_ELEMENT_ACQUIRE (1027), from the shrine at whoever it hits. Played
        /// for a logos learned, not for a use of one already held, and seen by everyone around.
        /// </summary>
        private static void PlayLogosAcquire(DynamicObject shrine, Manifestation player)
        {
            var perform = new PerformObjectAbilityPacket(ActionId.ObjReceiveLogos, LogosAcquireArgId);

            perform.Hits.Add(player.EntityId);
            CellManager.Instance.CellCallMethod(shrine, perform);
        }

        /// <summary>OBJ_RECEIVE_LOGOS's one argument in the client's data, (416, 1).</summary>
        internal const uint LogosAcquireArgId = 1;
        #endregion

        #region Waypoint

        internal void InitTeleporters()
        {
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var teleporters = unitOfWork.Teleporters.GetTeleporters();

            // What each battlefield's waypoint title asks for is the waypoints on its map.
            WaypointTitles.Load(teleporters);

            foreach (var teleporter in teleporters)
            {
                if (teleporter.MapContextId == 0)
                    continue;

                var mapChannel = MapChannelManager.Instance.FindByContextId(teleporter.MapContextId);
                if (mapChannel == null)
                    continue;

                var newTeleporter = new DynamicObject
                {
                    Position = teleporter.Position,
                    Rotation = teleporter.Rotation,
                    MapContextId = teleporter.MapContextId,
                    EntityClassId = (EntityClasses)teleporter.ClassId,
                    Comment = teleporter.Description,
                    ObjectData = new WaypointInfo(teleporter.Id, false, (WaypointType)teleporter.Type)
                };

                // The client names a waypoint from its own table by this id, when it is gained and
                // in every row of the travel window. One it has no name for reads "ERROR- 23-
                // Missing translation for waypointlanguage ID ...": say so here, where it is data.
                if (teleporter.Type is 2 or 3 or 4 && !HospitalGraveyards.ClientNames(teleporter.Id))
                    MapErrorManager.Instance.Record(teleporter.MapContextId,
                        $"Teleporter {teleporter.Id} ({teleporter.Description}) can be gained and the client has no name for its id: its waypoint names end at {HospitalGraveyards.LastClientWaypoint}.");

                switch (teleporter.Type)
                {
                    case 1:
                        newTeleporter.DynamicObjectType = DynamicObjectType.LocalTeleporter;
                        break;
                    case 2:
                        newTeleporter.DynamicObjectType = DynamicObjectType.Waypoint;
                        break;
                    case 3:
                        newTeleporter.DynamicObjectType = DynamicObjectType.Wormhole;
                        break;
                    case 4:
                        // A dropship pad is two things. The trigger is the 5 m circle on the pad
                        // that opens the travel window and gains the pad for whoever walks into
                        // it. The hovering dropship with its transporter beam is what the client
                        // shows there - UsableTwoStateHumDropshipBeam in TsState1 is the ship
                        // hovering with the beam on (TsState0 is an empty pad), which is how the
                        // help text describes gaining one: "walking across the pad when a Dropship
                        // is hovering with its transporter beam activated". The client's map has
                        // the landing pad geometry itself; the ship was always the server's.
                        CellManager.Instance.AddToWorld(mapChannel, new MapTrigger(teleporter.Id, teleporter.Description, teleporter.Position, teleporter.Rotation, teleporter.MapContextId));

                        if (Characters.StartingExperience.IsExitPad(teleporter.MapContextId, teleporter.Id))
                            break;
                        mapChannel.DynamicObjects.Add(new DynamicObject
                        {
                            EntityId = EntityManager.Instance.GetEntityId,
                            EntityClassId = EntityClasses.UsableTwoStateHumDropshipBeam,
                            DynamicObjectType = DynamicObjectType.DropshipPad,
                            Position = teleporter.Position,
                            Rotation = teleporter.Rotation,
                            MapContextId = teleporter.MapContextId,
                            TargetCategory = TargetCategory.Friendly,
                            StateId = UseObjectState.TsState1,
                            Comment = teleporter.Description
                        });
                        break;
                    case 5:
                        break;
                    default:
                        Logger.WriteLog(LogType.Error, $"InitTeleporters: unsuported teleporter type {teleporter.Type}");

                        MapErrorManager.Instance.Record(teleporter.MapContextId,
                            $"Teleporter {teleporter.Id} ({teleporter.Description}) is type {teleporter.Type}, which nothing handles.");

                        break;
                }

                mapChannel.Teleporters.Add(teleporter.Id, newTeleporter);
                Teleporters.Add(teleporter.Id, newTeleporter);
            }
        }

        /// <summary>
        /// Reads wormhole_lock. A row that names a teleporter that is not a world wormhole is
        /// logged: it matches no trip.
        /// </summary>
        internal void InitWormholes()
        {
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var locks = unitOfWork.Teleporters.GetWormholeLocks();

            foreach (var row in locks)
                foreach (var id in new[] { row.FromTeleporterId, row.ToTeleporterId })
                    if (id != 0 && !(Teleporters.TryGetValue(id, out var teleporter) &&
                                     teleporter.ObjectData is WaypointInfo { WaypointType: WaypointType.Wormhole }))
                        Logger.WriteLog(LogType.Error, $"wormhole_lock {row.Id} names teleporter {id}, which is not a wormhole.");

            Wormholes.Load(locks);
        }

        /// <summary>Reads local_teleporter_link (<see cref="LoadLocalTeleporterLinks"/>).</summary>
        internal void InitLocalTeleporters()
        {
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            LoadLocalTeleporterLinks(unitOfWork.Teleporters.GetLocalTeleporterLinks());
        }

        /// <summary>
        /// Takes the rows of local_teleporter_link. A row is kept only when both ends are local
        /// teleporters (teleporter rows of type 1), different ones, on the same map; any other is
        /// logged and left out, and the teleporter it is from takes nobody anywhere.
        /// </summary>
        internal void LoadLocalTeleporterLinks(IEnumerable<LocalTeleporterLinkEntry> rows)
        {
            var links = new Dictionary<uint, uint>();

            foreach (var row in rows ?? Enumerable.Empty<LocalTeleporterLinkEntry>())
            {
                if (row.FromTeleporterId == row.ToTeleporterId ||
                    !Teleporters.TryGetValue(row.FromTeleporterId, out var from) ||
                    !Teleporters.TryGetValue(row.ToTeleporterId, out var to) ||
                    from.ObjectData is not WaypointInfo { WaypointType: WaypointType.LocalTeleporter } ||
                    to.ObjectData is not WaypointInfo { WaypointType: WaypointType.LocalTeleporter } ||
                    from.MapContextId != to.MapContextId)
                {
                    Logger.WriteLog(LogType.Error,
                        $"local_teleporter_link {row.FromTeleporterId} -> {row.ToTeleporterId} is not from one local teleporter to another on the same map: it takes nobody anywhere.");
                    continue;
                }

                links[row.FromTeleporterId] = row.ToTeleporterId;
            }

            _localTeleporterLinks = links;
            Logger.WriteLog(LogType.Initialize, $"Loaded {links.Count} local teleporter links.");
        }

        internal void CheckPlayerWaypoint(Client client, WaypointInfo objectData)
        {
            if (Characters.StartingExperience.IsExitWaypoint(objectData.WaypointId))
                return;
            lock (client.SyncRoot)
            {
                foreach (var waypoint in client.Player.GainedWaypoints)
                    if (waypoint.WaypointId == objectData.WaypointId)
                        return;

                var newWaypoint = new CharacterTeleporterEntry(
                    client.Player.Id,
                    objectData.WaypointId,
                    (byte)objectData.WaypointType);
                _updateCharacter(client, CharacterUpdate.Teleporter, newWaypoint);
                ConvergeWaypointGrant(
                    client,
                    newWaypoint,
                    recordProgress: true,
                    missionManager: _missionManager);
            }
        }

        internal static bool ConvergeWaypointGrant(
            Client client,
            CharacterTeleporterEntry waypoint,
            bool recordProgress = false,
            MissionApplication missionManager = null)
        {
            if (client?.Player == null || waypoint == null)
                return false;

            lock (client.SyncRoot)
            {
                if (client.Player.GainedWaypoints.Any(known => known.WaypointId == waypoint.WaypointId))
                    return false;

                client.Player.GainedWaypoints.Add(waypoint);
                PublishWaypointGrant(client, waypoint, recordProgress, missionManager);

                // The last waypoint of a battlefield is its title (WaypointTitles).
                WaypointTitles.Gained(client, waypoint.WaypointId);
                return true;
            }
        }

        private static void PublishWaypointGrant(
            Client client,
            CharacterTeleporterEntry waypoint,
            bool recordProgress,
            MissionApplication missionManager)
        {
            var waypointType = (WaypointType)waypoint.WaypointType;
            client.CallMethod(
                client.Player.EntityId,
                new WaypointGainedPacket(
                    waypoint.WaypointId,
                    waypointType));
            MapMarkerManager.Instance.WaypointDiscovered(
                client,
                waypoint.WaypointId);
            if (recordProgress)
            {
                (missionManager ?? MissionApplication.Instance).RecordProgress(
                    client,
                    MissionProgressEvent.Waypoint(waypoint.WaypointId));
            }
        }

        internal Dictionary<uint, MapWaypointInfoList> CreateListOfWaypoints(Client client, WaypointType waypointType)
        {
            var listOfWaypoints = new Dictionary<uint, MapWaypointInfoList>();
            var listOfMapInstances = new List<MapInstanceInfo>();
            var waypointInfo = new List<WaypointInfo>();
            var mapChannel = client.Player.MapChannel;

            // create waypoint list for player
            foreach (var waypoint in client.Player.GainedWaypoints)
            {
                if ((WaypointType)waypoint.WaypointType != waypointType)
                    continue;

                if (!Teleporters.TryGetValue(waypoint.WaypointId, out var teleporter))
                {
                    Logger.WriteLog(LogType.Error, $"Discovered waypoint {waypoint.WaypointId} has no world definition.");
                    continue;
                }
                var teleporterData = teleporter.ObjectData as WaypointInfo;
                if (teleporterData == null || teleporterData.Contested)
                    continue;

                if (teleporter.MapContextId != mapChannel.MapInfo.MapContextId)
                    continue;

                if (teleporterData.WaypointType != waypointType)
                    continue;

                if (waypoint.WaypointId == teleporterData.WaypointId)
                {
                    waypointInfo.Add(new WaypointInfo(teleporterData.WaypointId, teleporterData.Contested, teleporterData.WaypointType)
                    {
                        Position = teleporter.Position
                    });

                }
            }
            listOfMapInstances.Add(new MapInstanceInfo(mapChannel.InstanceId, mapChannel.MapInfo.MapContextId, MapInstanceStatus.Low));

            listOfWaypoints.Add(mapChannel.MapInfo.MapContextId, new MapWaypointInfoList(mapChannel.MapInfo.MapContextId, listOfMapInstances, waypointInfo));

            return listOfWaypoints;
        }

        internal void SelectWaypoint(Client client, SelectWaypointPacket packet)
        {
            lock (client.SyncRoot)
            {
                if (client.PendingTransfer != null)
                {
                    Logger.WriteLog(LogType.Network, "Ignored a duplicate waypoint selection during transfer.");
                    return;
                }
                if (client.State != ClientState.Ingame || client.Player?.MapChannel == null || client.Player.Id == 0 ||
                    client.Player.Disconected || client.Player.RemoveFromMap || client.Player.LogoutPending ||
                    client.Player.State == CharacterState.Dead ||
                    !CellManager.Instance.IsInWorld(client) ||
                    !Teleporters.TryGetValue(packet.WaypointId, out var teleporter) ||
                    teleporter.ObjectData is not WaypointInfo info)
                {
                    RejectTravel(client, "Invalid waypoint or player state.");
                    return;
                }

                // In a squad's instance or a shared copy of the map, the waypoint is the copy's
                // own: the one in the world's list stands on the map's own channel, which is
                // another place, and every pick was refused as "not in the selected instance".
                var here = client.Player.MapChannel;

                if ((here.IsSquadInstance || here.IsSharedInstance) && teleporter.MapContextId == here.MapInfo.MapContextId
                    && here.Teleporters.TryGetValue(packet.WaypointId, out var copied) && copied.ObjectData is WaypointInfo copiedInfo)
                {
                    teleporter = copied;
                    info = copiedInfo;
                }

                if (info.WaypointType == WaypointType.Wormhole)
                {
                    SelectWormhole(client, teleporter, info);
                    return;
                }

                // The travel window names the map by the id its row was listed under, and every
                // row is listed under its map's context id (MapInstanceInfo: ordinal, mapId,
                // status - the client keys its rows by mapId, and a dropship list has one row per
                // map, all instance 1). Picking a waypoint selects its row, so this is that
                // context id - 1220 for a teleporter in Alia Das - which never equals an instance
                // number, and every pick was refused as "not in the selected instance". It is
                // the instance that row was listed for: the waypoint's own.
                var instanceId = packet.MapInstanceId == teleporter.MapContextId ? 0 : packet.MapInstanceId;

                var destinationMap = teleporter.RuntimeMapChannel ??
                    (instanceId > 1
                        ? Maps.FindByContextAndInstance(teleporter.MapContextId, instanceId)
                        : Maps.FindByContextId(teleporter.MapContextId));
                if (destinationMap == null)
                {
                    RejectTravel(client, "Invalid waypoint or player state.");
                    return;
                }

                var origin = client.Player.MapChannel;
                var isDropship = info.WaypointType == WaypointType.Dropship;
                var isStartingExperienceExit =
                    Characters.StartingExperience.IsExitPad(client.Player.MapContextId, packet.WaypointId);
                if (Characters.StartingExperience.IsExitWaypoint(packet.WaypointId) && !isStartingExperienceExit)
                {
                    RejectTravel(client, "One-way extraction is not a travel destination.");
                    return;
                }
                if ((instanceId != 0 && instanceId != destinationMap.InstanceId) ||
                    info.Contested ||
                    (!isStartingExperienceExit &&
                        !client.Player.GainedWaypoints.Any(waypoint => waypoint.WaypointId == packet.WaypointId &&
                            waypoint.WaypointType == (byte)info.WaypointType)) ||
                    (!isDropship && info.WaypointType != WaypointType.Waypoint && info.WaypointType != WaypointType.LocalTeleporter) ||
                    (!isDropship && destinationMap != origin))
                {
                    RejectTravel(client, "Waypoint is not discovered, available, or in the selected instance.");
                    return;
                }

                if (isDropship && !isStartingExperienceExit)
                {
                    // Only a ship taking the player away is a flight. The one that set them down
                    // stays five seconds after they are free to go (phase 4 to 5) and only lifts
                    // off; counting it refused every pick made in those first seconds (BR-203).
                    if (HasActiveDeparture(client))
                    {
                        RejectTravel(client, "A dropship flight is already active.");
                        return;
                    }
                    if (destinationMap.MapInfo.Planet != origin.MapInfo.Planet)
                    {
                        RejectTravel(client, "Dropship destinations must be on the current planet.");
                        return;
                    }
                }

                var nearbySource = origin.Teleporters.Values.Any(source =>
                    source.ObjectData is WaypointInfo sourceInfo && sourceInfo.WaypointType == info.WaypointType &&
                    (isStartingExperienceExit || !Characters.StartingExperience.IsExitWaypoint(sourceInfo.WaypointId)) &&
                    MapInstanceScope.Contains(origin, source) &&
                    (isDropship ? client.Player.IsNear5m(source) : client.Player.IsNear2m(source))) ||
                    // A Dropship Extraction Beacon's ship: one way out onto the network.
                    isDropship && !isStartingExperienceExit && DropshipBeacons.IsNearUsable(client, origin) ||
                    // A Personal Waypoint: onto the map's waypoints.
                    info.WaypointType == WaypointType.Waypoint && PersonalWaypoints.IsNearUsable(client, origin);
                var destination = isDropship ? teleporter.Position : teleporter.Position + new Vector3(0, 1, 0);
                if (!nearbySource || !CellManager.TryGetCellCoordinates(destination, out _, out _) ||
                    !double.IsFinite(teleporter.Rotation) || !float.IsFinite((float)teleporter.Rotation))
                {
                    RejectTravel(client, "No nearby departure station or invalid destination position.");
                    return;
                }

                if (isStartingExperienceExit)
                {
                    if (!Characters.StartingExperience.TryDepart(client, this))
                        RejectTravel(client, "Starting-experience departure is not available.");
                    return;
                }
                if (isDropship)
                {
                    if (!TryBeginDropshipTravel(client, destinationMap, destination, teleporter.Rotation))
                        RejectTravel(client, "Dropship departure is not available.");
                    return;
                }

                BeginLocalTravel(client, origin, destination, teleporter.Rotation);
            }
        }

        /// <summary>
        /// A wormhole picked from a wormhole's window (<see cref="Wormholes"/>): the player must
        /// be standing in a world wormhole, and the trip from it be open to them. They are put
        /// down a metre above the wormhole they picked, as at a waypoint: on their own map by a
        /// local teleport, on another as a door to it takes them (MapChannelManager.EnterMap),
        /// into the copy of it with room or their squad's instance. Called with the client's
        /// lock held, by SelectWaypoint.
        /// </summary>
        private void SelectWormhole(Client client, DynamicObject destination, WaypointInfo info)
        {
            var origin = client.Player.MapChannel;
            var source = origin.Teleporters.Values.FirstOrDefault(teleporter =>
                teleporter.ObjectData is WaypointInfo { WaypointType: WaypointType.Wormhole, Contested: false } &&
                MapInstanceScope.Contains(origin, teleporter) &&
                client.Player.IsNear2m(teleporter));

            if (source == null)
            {
                RejectTravel(client, "No nearby wormhole.");
                return;
            }

            var fromId = ((WaypointInfo)source.ObjectData).WaypointId;

            if (info.Contested || info.WaypointId == fromId || !Wormholes.IsOpen(client.Player, fromId, info.WaypointId))
            {
                RejectTravel(client, $"Wormhole {info.WaypointId} is not open from {fromId}.");
                return;
            }

            var position = destination.Position + new Vector3(0, 1, 0);

            if (!CellManager.TryGetCellCoordinates(position, out _, out _) || !double.IsFinite(destination.Rotation))
            {
                RejectTravel(client, "Invalid destination position.");
                return;
            }

            if (destination.MapContextId == origin.MapInfo.MapContextId)
            {
                BeginLocalTravel(client, origin, position, destination.Rotation);
                return;
            }

            if (!Maps.EnterMap(client, destination.MapContextId, position, (float)destination.Rotation))
                RejectTravel(client, $"Map {destination.MapContextId} could not be entered.");
        }

        /// <summary>
        /// How long a player who has picked a waypoint on the map they are on stands in its
        /// teleport-out effect before they are moved: 3 seconds. In footage of the live game the
        /// player picks the destination, the teleport-out effect plays out over two or three
        /// seconds while the body fades away, and only then do they appear at the far waypoint;
        /// it is the same effect (TeleportType.Default) and the same time as a passage's
        /// (<see cref="PassageHoldMs"/>). Sent the Teleport at once, the client cut the effect
        /// short: no fade, and the player stood at the far end before it had played.
        ///
        /// The game server's own manager holds for this long (<see cref="Instance"/>); one made
        /// without it moves the player at once.
        /// </summary>
        internal const int WaypointHoldMs = 3000;

        /// <summary>
        /// The player is taken to a place on the map they are on, as a waypoint takes them: held
        /// in the teleport-out effect for the manager's hold (<see cref="WaypointHoldMs"/>), moved
        /// (<see cref="PassagesWorker"/>), then held until the client has acknowledged the
        /// teleport (<see cref="TeleportAcknowledge"/>). Called with the client's lock held, by
        /// SelectWaypoint (a waypoint, or a wormhole on the same map) and ReturnToWormhole.
        /// </summary>
        private void BeginLocalTravel(Client client, MapChannel map, Vector3 destination, double rotation)
        {
            var transfer = StartLocalTravel(client, map, destination, rotation, _localTravelHoldMs, false);

            if (transfer != null && transfer.DepartAt == 0)
                DepartLocalTravel(client, transfer);
        }

        /// <summary>
        /// The first half of a local teleport: the transfer, the player held where they stand, and
        /// the teleport-out effect (PreTeleport, actor.py _StartPreTeleportFX: the body fading
        /// out) shown to everyone who can see them. A teleport held for its effect leaves
        /// holdMs later (PassagesWorker); the time is added to the deadline the client has to
        /// answer it by. Null, with the client told, when travel is not configured.
        /// </summary>
        private PlayerTransfer StartLocalTravel(Client client, MapChannel map, Vector3 destination, double rotation, int holdMs, bool isPassage,
            DynamicObject arrivalPad = null)
        {
            var timeout = client.Server?.Config.GameConfig.TransferTimeoutSeconds ??
                Config.GameConfig.DefaultTransferTimeoutSeconds;
            if (timeout <= 0)
            {
                Logger.WriteLog(LogType.Error, "TransferTimeoutSeconds must be positive.");
                RejectTravel(client, "Travel timeout configuration is invalid.");
                return null;
            }

            var now = _clock();
            var transfer = new PlayerTransfer
            {
                OriginMap = map,
                OriginPosition = client.Player.Position,
                OriginRotation = client.Player.Rotation,
                DestinationMap = map,
                DestinationPosition = destination,
                DestinationRotation = rotation,
                Deadline = checked(now + timeout * 1000L + Math.Max(0, holdMs)),
                IsDropship = false,
                IsPassage = isPassage,
                ArrivalPad = arrivalPad,
                IsHeld = holdMs > 0,
                DepartAt = holdMs > 0 ? now + holdMs : 0
            };
            client.PendingTransfer = transfer;
            client.CallMethod(SysEntity.ClientMethodId, new RequestMovementBlockPacket());

            client.CellCallMethod(client, client.Player.EntityId, new PreTeleportPacket(TeleportType.Default));

            return transfer;
        }

        /// <summary>
        /// How long the traveller's client waits after the Teleport before it finishes it: the
        /// camera put behind the body, the area round the body preloaded and the arrival effect
        /// played (actor.py Recv_Teleport, _TelportMovementCompleted; the controller it resets is
        /// the camera's: UserController::Reset in the client goes to the camera controller).
        /// All three go by where the body is at that moment, and only the MoveObject moves the
        /// body, when the client's movement controller next runs. So the MoveObject is sent
        /// before the Teleport (DepartLocalTravel), and the delay gives the client a few frames
        /// to apply it even if it reads both in one frame and runs its scheduled methods before
        /// its controllers; it was 5 ms. The player is faded out through it.
        /// </summary>
        internal const uint TeleportDelayMs = 250;

        /// <summary>
        /// The second half: the player moved, their client told to play the teleport and answer
        /// it, and everyone at the far end shown them there.
        /// </summary>
        private void DepartLocalTravel(Client client, PlayerTransfer transfer)
        {
            var destination = transfer.DestinationPosition;
            var rotation = transfer.DestinationRotation;

            ShowDeparture(client);

            transfer.DepartAt = 0;
            CloseWaypointWindows(client, transfer.OriginMap);

            // On the far pad's list as they land on it, so it does not send them back.
            if (transfer.ArrivalPad != null && !transfer.ArrivalPad.TriggeredByPlayers.Contains(client))
                transfer.ArrivalPad.TriggeredByPlayers.Add(client);

            client.State = ClientState.Teleporting;
            client.SetWorldPosition(destination, rotation);
            CellManager.Instance.UpdateVisibility(client);

            // The body to the traveller's own client first, then to everyone around. Directly,
            // because a cell broadcast goes to the Ingame clients in the cells
            // (CellManager.GetClientsInCells) and the traveller is Teleporting now: sent as a
            // broadcast that included them, it reached everyone but them. Their body stayed
            // where they had gone in while the server had them at the far end, the Teleport
            // played where they stood, the alcove went as their cells changed, and their next
            // step, refused for where it came from, put them right. Before the Teleport, because
            // the client finishes the Teleport by where the body is (TeleportDelayMs).
            client.MoveObject(client.Player.EntityId, client.Movement);
            client.CellMoveObject(client, new MoveObjectMessage(client.Player.EntityId, client.Movement), true);

            // BeginTeleport before the Teleport, as the dropships send it. The client answers a
            // Teleport with TeleportAcknowledge only if a BeginTeleport has queued the answer
            // (actor.py BeginTeleport -> _TeleportAckQueue; Recv_Teleport -> _TeleportAck, which
            // sends nothing with none queued). Sent the other way round the ack was queued
            // after the one chance to send it had gone: the player played the teleport, stayed
            // held by RequestMovementBlock with the transfer never completed, and was dropped
            // when it timed out.
            client.CallMethod(SysEntity.ClientMethodId, new BeginTeleportPacket());
            client.CallMethod(client.Player.EntityId,
                new TeleportPacket(destination, rotation, TeleportType.Default, TeleportDelayMs));
        }

        /// <summary>
        /// The waypoint, wormhole or Personal Waypoint window the player is leaving by local
        /// travel, closed as they go: they are taken off the lists of who is at each, and their
        /// client is told once (ExitedWaypoint).
        ///
        /// They were left on the origin's list, for its proximity worker to take them off once
        /// they were seen to be gone. When that came after the arrival, it did so after the
        /// destination's worker had opened its window, in the same pass if the destination
        /// came first in the map's list - and ExitedWaypoint, which names no waypoint, closed
        /// the window just opened. So in one direction of every pair of waypoints on a map, and
        /// of wormholes on the same map, the player arrived with no window.
        /// </summary>
        private static void CloseWaypointWindows(Client client, MapChannel map)
        {
            var closed = false;

            // A local teleporter opens no window: off its list, with nothing to close.
            if (map != null)
                foreach (var teleporter in map.Teleporters.Values)
                    if (teleporter.TriggeredByPlayers.Remove(client) &&
                        teleporter.ObjectData is not WaypointInfo { WaypointType: WaypointType.LocalTeleporter })
                        closed = true;

            closed |= PersonalWaypoints.CloseWindow(map, client);

            if (closed)
                client.CallMethod(SysEntity.ClientMethodId, new ExitedWaypointPacket());
        }

        /// <summary>
        /// How long a player who has walked into a passage that shows itself stands in its
        /// teleport-out effect before they are moved: 3 seconds, the time the effect takes to
        /// play out in footage of the Alia Caverns alcove, which then shows the arrival effect at
        /// the shrine. Nothing in the client gives a time (actor.py has the states of a
        /// pre-teleport delay, PRE_TELEPORT_DELAY to PRE_TELEPORT_FADE_OUT_COMPLETE, and nothing
        /// sets them).
        /// </summary>
        internal const int PassageHoldMs = 3000;

        /// <summary>
        /// A secret passage that shows itself (SecretPassages): the player who has walked into
        /// it is taken to its far end as a waypoint takes them, but held in its teleport-out
        /// effect for PassageHoldMs first, where everyone around can see it, and shown arriving
        /// to everyone at the far end - then held there until their client has answered. False
        /// when they cannot travel now, and nothing has been done.
        /// </summary>
        internal bool TakePassage(Client client, Vector3 destination, double rotation, DynamicObject arrivalPad = null)
        {
            lock (client.SyncRoot)
            {
                if (client.PendingTransfer != null || client.State != ClientState.Ingame ||
                    client.Player?.MapChannel == null || client.Player.Disconected || client.Player.RemoveFromMap ||
                    client.Player.LogoutPending || client.Player.State == CharacterState.Dead ||
                    !CellManager.Instance.IsInWorld(client) ||
                    !CellManager.TryGetCellCoordinates(destination, out _, out _) || !double.IsFinite(rotation))
                    return false;

                StartLocalTravel(client, client.Player.MapChannel, destination, rotation, PassageHoldMs, true, arrivalPad);

                return client.PendingTransfer != null;
            }
        }

        /// <summary>
        /// Moves on the teleports held for their effect whose effect has played: passages
        /// (TakePassage) and waypoints (<see cref="WaypointHoldMs"/>). One whose player can no
        /// longer go - dead, logging out, gone from the map - is called off: the effect stopped
        /// for everyone who saw it start (actor.py Recv_TeleportFailed) and the player let go
        /// where they stand.
        /// </summary>
        internal void PassagesWorker(MapChannel map)
        {
            if (map == null)
                return;

            var now = _clock();

            foreach (var client in map.ClientList.ToArray())
            {
                var held = client?.PendingTransfer;

                if (held == null || !held.IsHeld || held.DepartAt == 0 || now < held.DepartAt)
                    continue;

                lock (client.SyncRoot)
                {
                    var transfer = client.PendingTransfer;

                    if (transfer != held || transfer.DepartAt == 0)
                        continue;

                    if (client.State != ClientState.Ingame || client.Player?.MapChannel != transfer.OriginMap ||
                        client.Player.Disconected || client.Player.RemoveFromMap || client.Player.LogoutPending ||
                        client.Player.State == CharacterState.Dead || !CellManager.Instance.IsInWorld(client))
                    {
                        client.PendingTransfer = null;

                        if (client.Player != null && client.State != ClientState.Disconnected)
                        {
                            if (CellManager.Instance.IsInWorld(client))
                                client.CellCallMethod(client, client.Player.EntityId, new TeleportFailedPacket());
                            else
                                client.CallMethod(client.Player.EntityId, new TeleportFailedPacket());

                            client.CallMethod(SysEntity.ClientMethodId, new UnrequestMovementBlockPacket());
                        }

                        continue;
                    }

                    DepartLocalTravel(client, transfer);
                }
            }
        }

        /// <summary>
        /// ReturnToWormhole: the player has picked a "Temp Wormhole" row of a waypoint window, and
        /// goes to that Personal Waypoint (<see cref="PersonalWaypoints"/>). It has to be one they
        /// may return to, on the map they are on, and they have to be where such a window opens:
        /// at a waypoint of the map, or at another Personal Waypoint of theirs.
        /// </summary>
        internal void ReturnToWormhole(Client client, ulong wormholeId)
        {
            lock (client.SyncRoot)
            {
                if (client.PendingTransfer != null)
                {
                    Logger.WriteLog(LogType.Network, "Ignored a wormhole selection during transfer.");
                    return;
                }
                if (client.State != ClientState.Ingame || client.Player?.MapChannel == null || client.Player.Id == 0 ||
                    client.Player.Disconected || client.Player.RemoveFromMap || client.Player.LogoutPending ||
                    client.Player.State == CharacterState.Dead ||
                    !CellManager.Instance.IsInWorld(client))
                {
                    RejectTravel(client, "Invalid wormhole or player state.");
                    return;
                }

                var origin = client.Player.MapChannel;

                if (!PersonalWaypoints.TryGetReturnPoint(client, origin, wormholeId, out var position, out var rotation))
                {
                    RejectTravel(client, "Wormhole is gone, or is not this player's to return to.");
                    return;
                }

                var nearbySource = origin.Teleporters.Values.Any(source =>
                    source.ObjectData is WaypointInfo { WaypointType: WaypointType.Waypoint, Contested: false } &&
                    MapInstanceScope.Contains(origin, source) && client.Player.IsNear2m(source)) ||
                    PersonalWaypoints.IsNearUsable(client, origin, wormholeId);

                // A metre over where it stands, as over a waypoint's pad.
                var destination = position + new Vector3(0, 1, 0);

                if (!nearbySource || !CellManager.TryGetCellCoordinates(destination, out _, out _) || !double.IsFinite(rotation))
                {
                    RejectTravel(client, "No nearby departure station or invalid destination position.");
                    return;
                }

                BeginLocalTravel(client, origin, destination, rotation);
            }
        }

        internal bool CanBeginDropshipTravel(Client client, MapChannel destination, Vector3 position, double rotation)
        {
            var timeout = client?.Server?.Config.GameConfig.TransferTimeoutSeconds ??
                Config.GameConfig.DefaultTransferTimeoutSeconds;
            return client?.Player?.MapChannel != null && client.State == ClientState.Ingame &&
                client.Player.State != CharacterState.Dead && client.PendingTransfer == null &&
                CellManager.Instance.IsInWorld(client) && destination != null &&
                CellManager.TryGetCellCoordinates(position, out _, out _) && double.IsFinite(rotation) &&
                timeout > 0 && !HasActiveDeparture(client);
        }

        private bool HasActiveDeparture(Client client) =>
            Dropships.Values.Any(ship =>
                ship.Client == client &&
                ship.DropshipType == DropshipType.Teleporter &&
                ship.Role == DropshipRole.Departure);

        internal bool IsOneWayExit(uint mapContextId, uint waypointId) =>
            Characters.StartingExperience.IsExitPad(mapContextId, waypointId);

        internal void BeginOneWayDeparture(Client client)
        {
            lock (client.SyncRoot)
                if (!Characters.StartingExperience.TryDepart(client, this))
                    RejectTravel(client, "Starting-experience departure is not available.");
        }

        internal bool IsStationAvailable(Client client, uint mapContextId, uint waypointId) =>
            !IsOneWayExit(mapContextId, waypointId) ||
            Characters.StartingExperience.IsDepartureReady(client);

        internal bool TryBeginDropshipTravel(Client client, MapChannel destination, Vector3 position, double rotation,
            Vector3? departurePosition = null, double? departureRotation = null,
            uint releaseOwnedPrivateInstancesForCharacterId = 0)
        {
            lock (client.SyncRoot)
            {
                if (!CanBeginDropshipTravel(client, destination, position, rotation) ||
                    departurePosition.HasValue && !CellManager.TryGetCellCoordinates(departurePosition.Value, out _, out _) ||
                    departureRotation.HasValue && !double.IsFinite(departureRotation.Value))
                    return false;
                var origin = client.Player.MapChannel;
                var timeout = client.Server?.Config.GameConfig.TransferTimeoutSeconds ??
                    Config.GameConfig.DefaultTransferTimeoutSeconds;
                var transfer = new PlayerTransfer
                {
                    OriginMap = origin, OriginPosition = client.Player.Position, OriginRotation = client.Player.Rotation,
                    DestinationMap = destination, DestinationPosition = position, DestinationRotation = rotation,
                    Deadline = checked(_clock() + timeout * 1000L), IsDropship = true,
                    ReleaseOwnedPrivateInstancesForCharacterId = releaseOwnedPrivateInstancesForCharacterId
                };
                var ship = new Dropship(TargetCategory.Friendly, DropshipType.Teleporter, client, DropshipRole.Departure,
                    position, destination.MapInfo.MapContextId) { DestinationRotation = rotation };
                if (departurePosition.HasValue)
                    ship.Position = departurePosition.Value;
                if (departureRotation.HasValue)
                    ship.Rotation = departureRotation.Value;
                transfer.DropshipId = ship.EntityId;
                client.PendingTransfer = transfer;
                client.CallMethod(SysEntity.ClientMethodId, new RequestMovementBlockPacket());
                CellManager.Instance.AddToWorld(origin, ship);
                Dropships.Add(ship.EntityId, ship);
                if (destination != origin)
                    client.LoadingMap = destination.MapInfo.MapContextId;
                return true;
            }
        }

        /// <summary>
        /// Whether the player currently has a waypoint window open on the server's side: the
        /// proximity workers add a client to a teleporter's TriggeredByPlayers or a dropship
        /// pad's TriggeredBy while it is within range, and take it out again when it leaves.
        /// </summary>
        private static bool IsAtWaypoint(Client client)
        {
            var mapChannel = client.Player.MapChannel;

            if (mapChannel == null)
                return false;

            foreach (var teleporter in mapChannel.Teleporters.Values)
                if (teleporter.TriggeredByPlayers.Contains(client))
                    return true;

            // A pad's trigger lives in the cell its centre is in, which need not be the cell the
            // player is in when they are within its 5 m of it.
            return PadUnder(client) != null;
        }

        internal void TeleportAcknowledge(Client client)
        {
            lock (client.SyncRoot)
            {
                if (client.State != ClientState.Teleporting || client.PendingTransfer == null ||
                    client.PendingTransfer.IsDropship)
                {
                    Logger.WriteLog(LogType.Network, "Ignored an unexpected teleport acknowledgement.");
                    return;
                }
                if (CheckTransferTimeout(client) || !PersistTransfer(client))
                    return;

                var transfer = client.PendingTransfer;

                client.PendingTransfer = null;
                client.State = ClientState.Ingame;
                Maps.ResumeMissionScenes(client);
                ManifestationManager.Instance.FinishArrival(client);

                // No TeleportArrival to the player's own client: it plays its own arrival when
                // the Teleport's delay is up (actor.py _TelportMovementCompleted), and that is also
                // where it puts the camera behind the body and loads the area round it
                // (TeleportDelayMs). Their client sends this acknowledgement from Recv_Teleport
                // itself, so an arrival sent back for it could reach the client before that
                // delay was up, and _PlayTeleportArrivalFX takes away the tmp_teleportType
                // _TelportMovementCompleted needs: the arrival would play and the rest never
                // happen.
                //
                // Through a passage, or a waypoint held in its effect: everyone already at the far
                // end sees them arrive (actor.py _PlayTeleportArrivalFX), as at a dropship's pad.
                if (transfer.IsHeld)
                    client.CellIgnoreSelfCallMethod(client, new TeleportArrivalPacket());

                client.CallMethod(SysEntity.ClientMethodId, new UnrequestMovementBlockPacket());
            }
        }

        private static void RejectTravel(Client client, string reason)
        {
            Logger.WriteLog(LogType.Network, $"Rejected travel: {reason}");
            if (client.Player != null && client.State != ClientState.Disconnected)
                client.CallMethod(client.Player.EntityId, new TeleportFailedPacket());
        }

        internal bool CheckTransferTimeout(Client client)
        {
            lock (client.SyncRoot)
            {
                var transfer = client.PendingTransfer;
                if (transfer == null || _clock() < transfer.Deadline)
                    return false;

                Logger.WriteLog(LogType.Network,
                    $"Transfer timed out for entity {client.Player.EntityId}; restoring its origin.");
                if (transfer.HasDeparted && CellManager.Instance.IsInWorld(client))
                    CellManager.Instance.RemoveFromWorld(client);
                client.RestoreTransferOrigin();
                CleanupClientDropships(client);
                _disconnect(client);
                return true;
            }
        }

        /// <summary>
        /// The end of the teleport-out, to everyone who can see the traveller go: PostTeleport
        /// (actor.py Recv_PostTeleport), the departure effect where they stand, for the
        /// PreTeleport they were shown (teleportertype DEFAULT: 8551, PreTeleport's 8555 and the
        /// arrival's 8550 being the other two). Nothing sent it: those around saw the fade and
        /// then the body jump to the far end, or vanish off the map, with no flash where it had
        /// been.
        ///
        /// Sent from where they are, before they are moved or taken off the map, so it plays
        /// there and reaches those who see them there. Not to their own client: the Teleport
        /// plays it there (Recv_Teleport calls Recv_PostTeleport), and a ride to another map
        /// takes it to a loading screen.
        /// </summary>
        private static void ShowDeparture(Client client)
        {
            if (client.Player?.MapChannel == null || !CellManager.Instance.IsInWorld(client))
                return;

            client.CellIgnoreSelfCallMethod(client, new PostTeleportPacket());
        }

        private void DepartDropship(Client client, Dropship dropship)
        {
            lock (client.SyncRoot)
            {
                var transfer = client.PendingTransfer;
                if (transfer == null || !transfer.IsDropship || transfer.HasDeparted ||
                    transfer.DropshipId != dropship.EntityId || CheckTransferTimeout(client))
                    return;

                // Gone from where they boarded, for everyone who saw them board.
                ShowDeparture(client);

                if (ReferenceEquals(transfer.OriginMap, transfer.DestinationMap))
                {
                    transfer.HasDeparted = true;
                    client.Player.Target = 0;
                    client.SetWorldPosition(
                        transfer.DestinationPosition,
                        transfer.DestinationRotation);
                    if (!PersistTransfer(client))
                        return;

                    client.PendingTransfer = null;
                    CellManager.Instance.UpdateVisibility(client);

                    // The player is still faded out from boarding (PreTeleport). The Teleport's
                    // delay is how long their client leaves them so before it plays the arrival
                    // (actor.py Recv_Teleport, _TelportMovementCompleted): until the arrival ship
                    // below is over the pad, rather than at once, ahead of the ship.
                    client.CallMethod(
                        client.Player.EntityId,
                        new TeleportPacket(
                            transfer.DestinationPosition,
                            transfer.DestinationRotation,
                            TeleportType.Default,
                            Dropship.BeamDownMs));
                    client.CellMoveObject(
                        client,
                        new MoveObjectMessage(
                            client.Player.EntityId,
                            client.Movement),
                        false);

                    var arrival = new Dropship(
                        TargetCategory.Friendly,
                        DropshipType.Teleporter,
                        client,
                        DropshipRole.Arrival);
                    CellManager.Instance.AddToWorld(transfer.DestinationMap, arrival);
                    Dropships.Add(arrival.EntityId, arrival);
                    return;
                }

                // Off the map as a map link takes them off it: effects (the timed buffs kept aside
                // for the landing), queued actions, weapon and stance, minions and pet, kill
                // streak, weapon clips, and every roster of the map's.
                Maps.LeaveForTransfer(client, transfer.OriginMap, this);
                transfer.HasDeparted = true;
                client.Player.MapChannel = transfer.DestinationMap;
                client.Player.MapContextId = transfer.DestinationMap.MapInfo.MapContextId;
                client.SetWorldPosition(transfer.DestinationPosition, transfer.DestinationRotation);
                client.LoadingMap = transfer.DestinationMap.MapInfo.MapContextId;
                client.State = ClientState.Teleporting;
                client.CallMethod(SysEntity.ClientMethodId, new UnrequestMovementBlockPacket());
                client.CallMethod(SysEntity.ClientMethodId, new PreWonkavatePacket());
                client.CallMethod(SysEntity.CurrentInputStateId, new WonkavatePacket(
                    transfer.DestinationMap.MapInfo.MapContextId, transfer.DestinationMap.InstanceId,
                    transfer.DestinationMap.MapInfo.MapVersion, transfer.DestinationPosition,
                    (float)transfer.DestinationRotation));
                client.AwaitingMapLoaded = true;
            }
        }

        internal bool IsExpectedMapLoad(Client client)
        {
            var transfer = client.PendingTransfer;
            return client.State == ClientState.Teleporting &&
                transfer?.HasDeparted == true && client.LoadingMap == transfer.DestinationMap.MapInfo.MapContextId &&
                client.Player.MapChannel == transfer.DestinationMap;
        }

        internal bool CompleteMapLoadTransfer(Client client)
        {
            lock (client.SyncRoot)
            {
                if (!IsExpectedMapLoad(client))
                    throw new InvalidOperationException("No matching map transfer to complete.");
                if (!PersistTransfer(client))
                    return false;
                var releaseOwner = client.PendingTransfer.ReleaseOwnedPrivateInstancesForCharacterId;
                client.PendingTransfer = null;
                if (releaseOwner != 0)
                    Maps.ReleaseOwnedPrivateInstances(releaseOwner);
                return true;
            }
        }

        private bool PersistTransfer(Client client)
        {
            try
            {
                _updateCharacter(client, CharacterUpdate.Position, null);
                return true;
            }
            catch (Exception error) when (error is DbUpdateException || error is DbException)
            {
                Logger.WriteLog(LogType.Error, $"Unable to persist player transfer: {error.Message}");
                client.RestoreTransferOrigin();
                CleanupClientDropships(client);
                _disconnect(client);
                return false;
            }
        }

        internal void CleanupClientDropships(Client client)
        {
            foreach (var dropship in Dropships.Values.Where(ship => ship.Client == client).ToArray())
            {
                var map = dropship.RuntimeMapChannel ?? Maps.FindByContextId(dropship.MapContextId);
                if (map != null)
                    CellManager.Instance.RemoveFromWorld(map, dropship);
                Dropships.Remove(dropship.EntityId);
            }
        }

        internal void CleanupMapDropships(MapChannel mapChannel)
        {
            if (mapChannel == null)
                return;

            foreach (var dropship in Dropships.Values
                         .Where(ship => ReferenceEquals(ship.RuntimeMapChannel, mapChannel))
                         .ToArray())
            {
                CellManager.Instance.RemoveFromWorld(mapChannel, dropship);
                Dropships.Remove(dropship.EntityId);
            }
        }

        /// <summary>
        /// Takes a player leaving the map out of every object's and trigger's list of who is at
        /// it: waypoints and teleporters, dropship pads, control points, logos, crafting stations,
        /// footlockers - anything with a TriggeredByPlayers or TriggeredBy.
        ///
        /// Those lists are left by walking away: the proximity workers drop a client whose
        /// player is no longer near, and a use's recovery drops its user. A player who logged
        /// out, dropped or zoned while standing on a waypoint keeps the last position they had,
        /// so they were near it for good; the pad worker only ever tests clients still on the
        /// map's list; and RemovePlayer cancels the queued recoveries that would have let a
        /// station or a logos go. Each such entry kept the whole Client - manifestation,
        /// inventory lists, packet queues, socket - alive for the rest of the process, in a list
        /// scanned every second. Waypoints are where people log out.
        ///
        /// Called from RemovePlayer and the map changes. It walks every object and trigger on the
        /// map, which is fine for something that happens once per player per map change.
        /// </summary>
        internal void ForgetPlayer(MapChannel mapChannel, Client client)
        {
            if (mapChannel == null || client == null)
                return;

            static void Forget(DynamicObject obj, Client leaving)
            {
                obj?.TriggeredByPlayers.RemoveAll(c => c == leaving);
            }

            foreach (var obj in mapChannel.DynamicObjects)
                Forget(obj, client);

            foreach (var obj in mapChannel.Teleporters.Values)
                Forget(obj, client);

            foreach (var obj in mapChannel.ControlPoints.Values)
                Forget(obj, client);

            foreach (var obj in mapChannel.FootLockers.Values)
                Forget(obj, client);

            foreach (var obj in mapChannel.Kraftwerks.Values)
                Forget(obj, client);

            foreach (var cell in mapChannel.MapCellInfo.Cells.Values)
            {
                foreach (var obj in cell.DynamicObjectList)
                    Forget(obj, client);

                foreach (var trigger in cell.MapTriggers)
                    trigger.TriggeredBy.RemoveAll(c => c == client);
            }
        }

        /// <summary>
        /// A local teleporter (teleporter rows of type 1) takes whoever steps onto it - within
        /// 2 m, as a waypoint opens its window - to the local teleporter its local_teleporter_link
        /// row names, on the same map, as a passage that shows itself does: held in the
        /// teleport-out effect for <see cref="PassageHoldMs"/>, then moved onto the far pad,
        /// facing as its row does (<see cref="TakePassage"/>). Nothing is gained and no window
        /// opens: the client has no name for a local teleporter.
        ///
        /// Whoever is on a pad is on its list (TriggeredByPlayers) until they step off, and is not
        /// taken again until then. The traveller arrives on the far pad already on its list
        /// (PlayerTransfer.ArrivalPad), so it does not send them straight back; stepping off and
        /// on again does. A pad with no link keeps no list.
        /// </summary>
        internal void LocalTeleporterWorker(DynamicObject pad)
        {
            var mapChannel = pad.RuntimeMapChannel;
            if (mapChannel == null || pad.ObjectData is not WaypointInfo info)
                return;

            // Off the pad, or gone: free to be taken again. One whose teleport is under way stays
            // on the list of the pad they are leaving (until they have left it) or arriving on.
            for (var i = pad.TriggeredByPlayers.Count - 1; i >= 0; i--)
            {
                var client = pad.TriggeredByPlayers[i];

                if (client.State == ClientState.Disconnected || client.Player?.MapChannel != mapChannel ||
                    (client.PendingTransfer == null && client.State == ClientState.Ingame && !client.Player.IsNear2m(pad)))
                    pad.TriggeredByPlayers.RemoveAt(i);
            }

            if (!_localTeleporterLinks.TryGetValue(info.WaypointId, out var toId) ||
                !mapChannel.Teleporters.TryGetValue(toId, out var destination))
                return;

            if (!CellManager.TryGetCellCoordinates(pad.Position, out var x, out var z))
                return;

            foreach (var client in CellManager.Instance.GetClientsInCells(mapChannel, CellManager.Instance.CreateCellMatrix(mapChannel, x, z)))
            {
                if (client.State != ClientState.Ingame || client.PendingTransfer != null ||
                    !client.Player.IsNear2m(pad) || pad.TriggeredByPlayers.Contains(client))
                    continue;

                pad.TriggeredByPlayers.Add(client);
                TakePassage(client, destination.Position + new Vector3(0, 1, 0), destination.Rotation, destination);
            }
        }

        internal void PlayerEnterWaypoint(DynamicObject obj)
        {
            var mapChannel = obj.RuntimeMapChannel;
            if (mapChannel == null)
                return;
            if (!CellManager.TryGetCellCoordinates(obj.Position, out var x, out var z))
            {
                Logger.WriteLog(LogType.Error, $"Invalid waypoint position for {obj.EntityId}.");
                return;
            }
            var cells = CellManager.Instance.CreateCellMatrix(mapChannel, x, z);

            // The Bane hold the control point it belongs to (ControlPoints): it opens for nobody,
            // and is not gained by standing in it.
            if (obj.ObjectData is WaypointInfo { Contested: true })
                return;

            foreach (var client in CellManager.Instance.GetClientsInCells(mapChannel, cells))
            {
                if (client.State != ClientState.Ingame || client.PendingTransfer != null)
                    continue;
                // check if player is near waypoint
                if (!client.Player.IsNear2m(obj))
                {
                    continue;
                }

                // check if already added
                if (obj.TriggeredByPlayers.Any(p => p == client))
                {
                    continue;
                }

                // if not add him and send enter packet
                obj.TriggeredByPlayers.Add(client);

                var objectData = (WaypointInfo)obj.ObjectData;

                CheckPlayerWaypoint(client, objectData);

                var waypointInfoList = objectData.WaypointType == WaypointType.Wormhole
                    ? CreateListOfWormholes(client, objectData.WaypointId)
                    : CreateListOfWaypoints(client, objectData.WaypointType);

                // A waypoint's window lists the Personal Waypoints the player may return to.
                var returnPoints = objectData.WaypointType == WaypointType.Waypoint
                    ? PersonalWaypoints.ReturnPoints(client, mapChannel)
                    : null;

                client.CallMethod(SysEntity.ClientMethodId,
                    new EnteredWaypointPacket(mapChannel.MapInfo.MapContextId, obj.MapContextId,
                        waypointInfoList, objectData.WaypointType, objectData.WaypointId, returnPoints));

                // check if we already added him to the waypoint
            }
        }

        internal void PlayerExitWaypoint(DynamicObject obj)
        {
            for (var i = obj.TriggeredByPlayers.Count - 1; i >= 0; i--)
            {
                var client = obj.TriggeredByPlayers[i];

                // Out of range, gone - or the waypoint has just been lost with them standing in it.
                if (client.State != ClientState.Ingame ||
                    client.Player?.MapChannel != obj.RuntimeMapChannel ||
                    !client.Player.IsNear2m(obj) ||
                    obj.ObjectData is WaypointInfo { Contested: true })
                {
                    obj.TriggeredByPlayers.RemoveAt(i);

                    if (client.State != ClientState.Disconnected)
                        client.CallMethod(SysEntity.ClientMethodId, new ExitedWaypointPacket());
                }
            }
        }

        /// <summary>
        /// The wormhole travel window for a player standing in the wormhole
        /// <paramref name="fromId"/>: every other world wormhole the player may go to from it
        /// (<see cref="Wormholes"/>), grouped by map and placed where it is, on whichever map and
        /// planet. Whether the player has gained it does not matter. One whose map is not loaded
        /// is left out, as one the Bane hold would be.
        /// </summary>
        internal Dictionary<uint, MapWaypointInfoList> CreateListOfWormholes(Client client, uint fromId)
        {
            var wormholes = new Dictionary<uint, MapWaypointInfoList>();
            var player = client?.Player;

            if (player?.MapChannel == null)
                return wormholes;

            foreach (var teleporter in Teleporters.Values.OrderBy(teleporter => teleporter.MapContextId))
            {
                if (teleporter.ObjectData is not WaypointInfo info ||
                    info.WaypointType != WaypointType.Wormhole ||
                    info.Contested || info.WaypointId == fromId ||
                    !Wormholes.IsOpen(player, fromId, info.WaypointId))
                    continue;

                var map = Maps.FindByContextId(teleporter.MapContextId);

                if (map == null)
                    continue;

                if (!wormholes.TryGetValue(teleporter.MapContextId, out var list))
                {
                    list = new MapWaypointInfoList(
                        teleporter.MapContextId,
                        new List<MapInstanceInfo>
                        {
                            new MapInstanceInfo(map.InstanceId, teleporter.MapContextId, MapInstanceStatus.Low)
                        },
                        new List<WaypointInfo>());

                    wormholes.Add(teleporter.MapContextId, list);
                }

                list.Waypoints.Add(new WaypointInfo(info.WaypointId, info.Contested, teleporter.Position, info.WaypointType));
            }

            return wormholes;
        }

        /// <summary>
        /// The dropship travel window for a player standing on a pad: every pad they have gained
        /// on the same planet, plus the one they are standing on, grouped by map and placed where
        /// it really is - the window plots each entry on that map's picture. Gaining is by
        /// walking into a pad's beam (see <see cref="MapTriggerManager.PlayerEnterTriggerRange"/>),
        /// as the client's help text says: "you must first travel to another map and gain access
        /// to a Dropship Transport there before you can use this method of travel". Every pad on
        /// both planets used to be offered, the first of each map at a made-up position.
        /// </summary>
        internal Dictionary<uint, MapWaypointInfoList> CreateListOfDropships(
            Client client,
            uint currentPadId = 0)
        {
            var dropships = new Dictionary<uint, MapWaypointInfoList>();
            var player = client?.Player;

            if (player?.MapChannel == null)
                return dropships;

            var planet = player.MapChannel.MapInfo.Planet;
            var gained = new HashSet<uint>(
                player.GainedWaypoints.Select(waypoint => waypoint.WaypointId));
            if (currentPadId != 0)
                gained.Add(currentPadId);

            foreach (var teleporter in Teleporters.Values)
            {
                if (teleporter.ObjectData is not WaypointInfo info ||
                    info.WaypointType != WaypointType.Dropship ||
                    info.Contested || Characters.StartingExperience.IsExitWaypoint(info.WaypointId))
                    continue;

                if (!gained.Contains(info.WaypointId))
                    continue;

                var map = Maps.FindByContextId(teleporter.MapContextId);

                if (map == null || map.MapInfo.Planet != planet)
                    continue;

                if (!dropships.TryGetValue(teleporter.MapContextId, out var list))
                {
                    list = new MapWaypointInfoList(
                        teleporter.MapContextId,
                        new List<MapInstanceInfo>
                        {
                            new MapInstanceInfo(
                                map.InstanceId,
                                teleporter.MapContextId,
                                MapInstanceStatus.Low)
                        },
                        new List<WaypointInfo>());

                    dropships.Add(teleporter.MapContextId, list);
                }

                list.Waypoints.Add(new WaypointInfo(info.WaypointId, info.Contested, teleporter.Position, info.WaypointType));
            }

            return dropships;
        }

        /// <summary>The dropship pad trigger the player is standing in, or null.</summary>
        internal static MapTrigger PadUnder(Client client)
        {
            var mapChannel = client?.Player?.MapChannel;

            if (mapChannel == null)
                return null;

            foreach (var cell in CellManager.CellsIn(mapChannel, client.Player.Cells))
                foreach (var trigger in cell.MapTriggers)
                    if (trigger.TriggeredBy.Contains(client))
                        return trigger;

            return null;
        }

        /// <summary>
        /// Gives the player every dropship pad in the world, the way walking into each beam
        /// would. For testing a network that spans maps with nothing else on them yet.
        /// </summary>
        internal int GainAllDropshipPads(Client client)
        {
            var given = 0;

            foreach (var teleporter in Teleporters.Values)
            {
                if (!(teleporter.ObjectData is WaypointInfo info) || info.WaypointType != WaypointType.Dropship ||
                    Characters.StartingExperience.IsExitWaypoint(info.WaypointId))
                    continue;

                if (client.Player.GainedWaypoints.Any(w => w.WaypointId == info.WaypointId))
                    continue;

                CheckPlayerWaypoint(client, info);
                given++;
            }

            return given;
        }

        /// <summary>
        /// Gives the player every discoverable waypoint on their current map, the way walking
        /// over each waypoint would. This deliberately excludes local teleporters, wormholes,
        /// dropship pads and hospitals.
        /// </summary>
        internal int GainAllWaypointsOnCurrentMap(Client client)
        {
            if (client?.Player?.MapChannel == null)
                return 0;

            var mapContextId = client.Player.MapChannel.MapInfo.MapContextId;
            var given = 0;

            foreach (var teleporter in Teleporters.Values)
            {
                if (teleporter.MapContextId != mapContextId ||
                    !(teleporter.ObjectData is WaypointInfo info) ||
                    info.WaypointType != WaypointType.Waypoint ||
                    Characters.StartingExperience.IsExitWaypoint(info.WaypointId))
                    continue;

                if (client.Player.GainedWaypoints.Any(w => w.WaypointId == info.WaypointId))
                    continue;

                CheckPlayerWaypoint(client, info);
                given++;
            }

            return given;
        }
        #endregion

        private static void AddClonedDynamicObject(
            IDictionary<uint, DynamicObject> destination,
            uint key,
            DynamicObject source,
            MapChannel mapChannel)
        {
            if (source == null)
                return;

            destination[key] = CloneDynamicObject(source, mapChannel);
        }

        private static DynamicObject CloneDynamicObject(DynamicObject source, MapChannel mapChannel)
        {
            DynamicObject clone = source switch
            {
                Logos logos => new Logos(new LogosEntry
                {
                    Id = logos.Id,
                    Name = logos.Name,
                    MapContextId = mapChannel.MapInfo.MapContextId,
                    ClassId = (uint)logos.EntityClassId,
                    PosX = logos.Position.X,
                    PosY = logos.Position.Y,
                    PosZ = logos.Position.Z
                }),
                _ => new DynamicObject()
            };

            clone.EntityClassId = source.EntityClassId;
            clone.Position = source.Position;
            clone.Rotation = source.Rotation;
            clone.MapContextId = mapChannel.MapInfo.MapContextId;
            clone.TargetCategory = source.TargetCategory;
            clone.RespawnTime = source.RespawnTime;
            clone.DynamicObjectType = source.DynamicObjectType;
            clone.Comment = source.Comment;
            clone.ScenarioKey = source.ScenarioKey;
            clone.Lock = CloneLock(source.Lock);
            clone.IsEnabled = source.IsEnabled;
            clone.StateId = source.StateId;
            clone.WindupTime = source.WindupTime;
            clone.NameOverrideId = source.NameOverrideId;
            clone.ActivateMission = source.ActivateMission;
            clone.ObjectData = CloneObjectData(source.ObjectData);

            if (source.IsInWorld)
            {
                CellManager.Instance.AddToWorld(mapChannel, clone);
                clone.IsInWorld = true;
            }

            return clone;
        }

        private static object CloneObjectData(object objectData)
        {
            return objectData switch
            {
                null => null,
                ControlPointStatus status => new ControlPointStatus(
                    status.ControlPointId,
                    status.OwnerId,
                    status.StateId,
                    status.EndTime),
                WaypointInfo waypoint => new WaypointInfo(
                    waypoint.WaypointId,
                    waypoint.Contested,
                    waypoint.Position,
                    waypoint.WaypointType),
                _ => objectData
            };
        }

        private static UsableLock CloneLock(UsableLock source)
        {
            if (source == null)
                return null;

            var clone = new UsableLock
            {
                Unlocked = source.Unlocked,
                LockStateId = source.LockStateId,
                UnlockedStateId = source.UnlockedStateId,
                MissionId = source.MissionId,
                KeyItemTemplateId = source.KeyItemTemplateId,
                CipherLevel = source.CipherLevel,
                CipherAttemptsLeft = source.CipherAttemptsLeft
            };
            clone.LogosIds.AddRange(source.LogosIds);
            clone.PlayerFlagReqs.AddRange(source.PlayerFlagReqs);
            clone.PlayerFlagExs.AddRange(source.PlayerFlagExs);
            return clone;
        }

        private static MapTrigger CloneTrigger(MapTrigger source, MapChannel mapChannel)
        {
            return new MapTrigger(
                source.TriggerId,
                source.TriggerName,
                source.Position,
                source.Rotation,
                mapChannel.MapInfo.MapContextId);
        }

        private static MapLink CloneMapLink(MapLink source, MapChannel mapChannel)
        {
            return new MapLink
            {
                Id = source.Id,
                MapContextId = mapChannel.MapInfo.MapContextId,
                Position = source.Position,
                Radius = source.Radius,
                DestMapContextId = source.DestMapContextId,
                DestPosition = source.DestPosition,
                DestRotation = source.DestRotation,
                Kind = source.Kind,
                Enabled = source.Enabled,
                Comment = source.Comment
            };
        }
    }
}
