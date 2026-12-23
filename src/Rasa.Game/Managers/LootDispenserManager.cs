using System;
using System.Collections.Generic;
using System.Data.Common;
using System.Linq;
using System.Numerics;
using Microsoft.EntityFrameworkCore;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Game.Missions.Persistence;
    using Rasa.Loot;
    using Packets.Communicator.Server;
    using Packets.LootDispenser.Server;
    using Packets.MapChannel.Client;
    using Packets.MapChannel.Server;
    using Rasa.Packets.ClientMethod.Server;
    using Rasa.Packets.Game.Server;
    using Rasa.Packets.LootDispenser.Client;
    using Rasa.Missions.Definitions;
    using Repositories.UnitOfWork;
    using Structures;
    using Structures.Char;

    public class LootDispenserManager
    {
        /*      LootDispenser Packets
         * - LootInfo(self, lootItems):
         * - AttachInfo(self, attachedEntityId):
         * - OverallQuality(self, overallQualityId):
         * - CanLootItems(self, isLootable, canLootPerItem):
         * - TakenInfo(self, takenItems):
         * - ActorGotLoot(self, actorId, lootEntityIds):
         * - Use(self, actorId, curStateId, * args):
         * - LootCorpse(self, actorId, lootItems):
         * 
         *      LootDispenser Handlers:
         * - RequestCorpseLooting (self.entityId,)
         * - CancelCorpseLooting (self.entityId,)
         * - RequestLootAllFromCorpse (self.entityId, autoLootOnly)
         * - RequestLootItemFromCorpse (self.entityId, itemId, destSlot)
         */

        private static LootDispenserManager _instance;
        private static readonly object InstanceLock = new object();
        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;
        private readonly MissionApplication _missionManager;
        private readonly Func<Client, double> _distance;
        private readonly Action<Item> _beforeItemPublication;
        private readonly Func<int, int, int> _lootRoll;
        private readonly Func<uint, uint, OrdinaryLootProfile> _ordinaryLootResolver;
        private readonly Action<LootDispenser> _beforeCorpsePublication;
        private readonly object _retirementSyncRoot = new object();
        private readonly Dictionary<ulong, PendingRetirement> _pendingRetirements = new();

        private sealed class PendingRetirement
        {
            internal IGameUnitOfWorkFactory Factory;
            internal uint[] ItemIds;
            internal ulong[] EntityIds;
            internal bool InProgress;
        }

        private sealed class RetirementNotice
        {
            internal Client Client;
            internal ulong LootEntityId;
            internal CanLootItemsPacket CanLoot;
            internal DestroyPhysicalEntityPacket Destroy;

            /// <summary>The rolled items nobody took, whose entities go from the client with the corpse.</summary>
            internal List<ulong> ItemEntityIds = new();
        }

        public static LootDispenserManager Instance
        {
            get
            {
                // ReSharper disable once InvertIf
                if (_instance == null)
                {
                    lock (InstanceLock)
                    {
                        if (_instance == null)
                            _instance = new LootDispenserManager(Server.GameUnitOfWorkFactory);
                    }
                }

                return _instance;
            }
        }

        internal LootDispenserManager(
            IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            Func<Client, double> distance = null,
            MissionApplication missionManager = null,
            Action<Item> beforeItemPublication = null,
            Func<int, int, int> lootRoll = null,
            Func<uint, uint, OrdinaryLootProfile> ordinaryLootResolver = null,
            Action<LootDispenser> beforeCorpsePublication = null)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;
            _missionManager = missionManager;
            _distance = distance ?? (client =>
                client.Server?.Config.GameConfig.CorpseLootDistance ??
                Config.GameConfig.DefaultCorpseLootDistance);
            _beforeItemPublication = beforeItemPublication;
            _lootRoll = lootRoll ?? Random.Shared.Next;
            _ordinaryLootResolver = ordinaryLootResolver ?? ((map, creature) => OrdinaryLootCatalog.Current.Resolve(map, creature));
            _beforeCorpsePublication = beforeCorpsePublication;
        }

        internal void AttachInfo(Client client, LootDispenser loot)
        {
            client.CallMethod(loot.EntityId, new AttachInfoPacket(loot.AttachedTo));
        }

        internal void LootInfo(Client client, LootDispenser loot)
        {
            client.CallMethod(loot.EntityId, new LootInfoPacket(loot.LootItems));
        }

        internal void OverallQuality(Client client, LootDispenser loot)
        {
            client.CallMethod(loot.EntityId, new OverallQualityPacket(loot.LootQuality));
        }

        /// <summary>
        /// What this looter may take: the corpse window draws only the items named here
        /// (IsItemLootable), so a squad mate's rolled item, or under Rotation the holder's, is
        /// left out of everyone else's.
        /// </summary>
        internal void CanLootItems(Client client, LootDispenser loot)
        {
            client.CallMethod(loot.EntityId, new CanLootItemsPacket(loot.IsLootable, LootableBy(loot, client.Player.EntityId)));
        }

        /// <summary>The corpse's items this manifestation may take (LootItem.MayTake).</summary>
        public static List<LootItem> LootableBy(LootDispenser loot, ulong entityId) =>
            loot.LootItems.FindAll(i => i.MayTake(entityId));

        /// <summary>What one take gave this player - the items they took and their share of the credits - if anything.</summary>
        internal void GotLoot(Client client, LootDispenser loot, List<LootItem> items, int credits)
        {
            if ((items == null || items.Count == 0) && credits <= 0)
                return;

            client.CallMethod(SysEntity.ClientMethodId, new GotLootPacket(loot.AttachedTo, items, credits));
        }

        /// <summary>
        /// A corpse's credits divided among those sharing them: an equal share each, the odd
        /// credits one apiece from the first on (the killer at death, or an outstanding pot's looter).
        /// Nobody is left out of a share for being last; a pot smaller than the squad gives the
        /// first ones a credit each and the rest nothing.
        /// </summary>
        public static List<int> SplitCredits(int credits, int recipients)
        {
            var shares = new List<int>();

            if (recipients <= 0)
                return shares;

            var each = Math.Max(0, credits) / recipients;
            var odd = Math.Max(0, credits) % recipients;

            for (var i = 0; i < recipients; i++)
                shares.Add(each + (i < odd ? 1 : 0));

            return shares;
        }

        /// <summary>
        /// Who the credits of an emptied corpse go to: the looter who emptied it, first, and the
        /// rest of the squad that shared in the kill (CreditSharers) who are still in the world on
        /// this map. A corpse that was one player's goes to that player.
        /// </summary>
        public static List<Client> CreditRecipients(Client taker, LootDispenser loot)
        {
            var recipients = new List<Client> { taker };
            var mapChannel = taker.Player?.MapChannel;

            if (mapChannel == null || loot.CreditSharers.Count == 0)
                return recipients;

            foreach (var entityId in loot.CreditSharers)
            {
                if (entityId == taker.Player.EntityId)
                    continue;

                var sharer = mapChannel.ClientList.Find(c => c?.Player != null && c.Player.EntityId == entityId
                    && c.State == ClientState.Ingame && c.Player.MapChannel == mapChannel);

                if (sharer != null && !recipients.Contains(sharer))
                    recipients.Add(sharer);
            }

            return recipients;
        }

        /// <summary>The looters of a dispenser who are on this map now.</summary>
        private static List<Client> LootersHere(MapChannel mapChannel, LootDispenser loot)
        {
            return mapChannel?.ClientList.FindAll(c => c?.Player != null
                && (loot.Looters.Contains(c.Player.EntityId) || c.Player.EntityId == loot.Owner)) ?? new List<Client>();
        }

        /// <summary>How long a corpse with nothing left on it stays in the world.</summary>
        public const long EmptyCorpseMs = 20000;

        /// <summary>How long a non-lootable mission scenario corpse stays before its spawn pool may rebuild it.</summary>
        public const long ScenarioActorCorpseMs = 1000;

        /// <summary>How long a corpse that still has something on it stays.</summary>
        public const long LootableCorpseMs = 120000;

        /// <summary>How long a corpse someone has the window open on stays, whatever else is true.</summary>
        public const long BeingLootedCorpseMs = 300000;

        /// <summary>
        /// Whether a dead creature can leave the world yet.
        ///
        /// The rule was twenty seconds from the moment its health hit zero, full stop - no regard
        /// for loot still on it or for a player standing over it with the window open. Twenty
        /// seconds is about one more fight, so a corpse routinely vanished between the kill and
        /// the looting, and the window went with it.
        /// </summary>
        internal bool MayDespawn(MapChannel mapChannel, Creature creature, long deadTime)
        {
            RetryPendingRetirements();

            if (mapChannel == null || creature == null)
                return true;

            lock (mapChannel.LootSyncRoot)
                return MayDespawnLocked(mapChannel, creature, deadTime);
        }

        internal bool AdvanceCorpseLifetime(
            MapChannel mapChannel,
            Creature creature,
            long delta)
        {
            RetryPendingRetirements();

            if (mapChannel == null || creature?.Controller == null)
                return true;

            lock (mapChannel.LootSyncRoot)
            {
                if (delta > 0)
                    creature.Controller.DeadTime =
                        creature.Controller.DeadTime > long.MaxValue - delta
                            ? long.MaxValue
                            : creature.Controller.DeadTime + delta;

                return MayDespawnLocked(
                    mapChannel, creature, creature.Controller.DeadTime);
            }
        }

        private static bool MayDespawnLocked(
            MapChannel mapChannel,
            Creature creature,
            long deadTime)
        {
            if (creature.CorpseLootEntityId != 0 &&
                mapChannel.LootDispensers.TryGetValue(creature.CorpseLootEntityId, out var loot))
                return HasExpired(loot, creature, deadTime);

            if (creature?.SpawnPool?.ScenarioKey != null)
            {
                var lifetime = Math.Max(
                    ScenarioActorCorpseMs,
                    creature.SpawnPool.RespawnTime > 0
                        ? creature.SpawnPool.RespawnTime
                        : ScenarioActorCorpseMs);
                return Math.Max(deadTime, creature.Controller?.DeadTime ?? 0) >= lifetime;
            }

            return Math.Max(deadTime, creature.Controller?.DeadTime ?? 0) >= EmptyCorpseMs;
        }

        /// <summary>
        /// The client's lootable proxies (augmentation LOOTABLEPROXY 74, lootableproxy.py): a
        /// usable that carries a loot dispenser as a corpse does - the same 2.5 m auto-loot reach
        /// and corpse-loot hover text - and nothing else. Sys_Default_LootProxy is what the
        /// client names "Gibblet" (loot_corpse_object_v01.geo); LootableProxy_Mech is a pile of
        /// scrap (vfx_crit_emp_resolve_junk_v01.geo), left for a MECHANICAL creature. No .map
        /// places either and nothing in the client makes one: they are the server's.
        /// </summary>
        public const EntityClasses GibbletClass = (EntityClasses)28656;
        public const EntityClasses MechGibbletClass = (EntityClasses)28670;

        /// <summary>
        /// A corpse is leaving the world with loot still on it - its time is up, or a Cadaver
        /// Immolation or a Necromite has blown it apart (the clients take the body away with the
        /// blast) - and the loot is left behind on a gibblet where it lay. The dispenser is the
        /// same one, moved: its owner, looters, rolls and items stay as they were, and each of
        /// its looters is told what it is attached to now (AttachInfo), which is all the client
        /// needs to put the loot sparkle and the auto-loot on the gibblet (lootdispenser.py
        /// _SetAttachedEntityId). Everyone around sees the gibblet; only its looters see loot on
        /// it, as on the corpse.
        ///
        /// Nothing is left by a corpse with nothing on it, one whose loot is gone already (a
        /// Filcher's, eaten, revived), or one that is not going because of its corpse clock.
        /// The gibblet lies as long as a corpse with loot does, counted again from now
        /// (<see cref="GibbletWorker"/>). Returns the gibblet, or null.
        /// </summary>
        internal DynamicObject LeaveGibblet(MapChannel mapChannel, Creature corpse)
        {
            if (mapChannel == null || corpse == null || corpse.CorpseLootEntityId == 0)
                return null;

            RetryPendingRetirements();

            lock (mapChannel.LootSyncRoot)
            {
                if (!mapChannel.LootDispensers.TryGetValue(corpse.CorpseLootEntityId, out var loot) ||
                    (loot.Corpse != null && !ReferenceEquals(loot.Corpse, corpse)) || loot.AttachedTo != corpse.EntityId || loot.AttachedObject != null || loot.Gibblet != null ||
                    !loot.IsLootable || loot.FullyLooted || !loot.HasLoot ||
                    !IsFinite(corpse.Position) || !CellManager.TryGetCellCoordinates(corpse.Position, out _, out _))
                    return null;

                // A machine's, a Machina's included: MACHINA is its own flag, not MECHANICAL as well.
                var flags = CreatureManager.CreatureFlagsOf(corpse);
                var mechanical = flags.Contains((int)CreatureFlag.Mechanical) || flags.Contains((int)CreatureFlag.Machina);
                var gibblet = new DynamicObject
                {
                    EntityClassId = mechanical ? MechGibbletClass : GibbletClass,
                    DynamicObjectType = DynamicObjectType.Gibblet,
                    Position = corpse.Position,
                    Rotation = corpse.Rotation,
                    MapContextId = corpse.MapContextId,
                    RuntimeMapChannel = mapChannel,
                    TargetCategory = TargetCategory.Object,
                    IsEnabled = true,
                    Comment = $"gibblet of creature {corpse.DbId}"
                };

                loot.Corpse = null;
                loot.AttachedTo = gibblet.EntityId;
                loot.Gibblet = gibblet;
                loot.GibbletAge = 0;
                corpse.CorpseLootEntityId = 0;

                CellManager.Instance.AddToWorld(mapChannel, gibblet);
                gibblet.IsInWorld = true;

                var shownTo = LootersHere(mapChannel, loot);
                if (loot.OwnerClient != null && !shownTo.Contains(loot.OwnerClient))
                    shownTo.Add(loot.OwnerClient);

                foreach (var looter in shownTo)
                    if (looter.State == ClientState.Ingame)
                        AttachInfo(looter, loot);

                return gibblet;
            }
        }

        /// <summary>
        /// The gibblets on a map: one that has been emptied goes, and one that has lain as long as
        /// a corpse with loot may (or with someone's window open on it, as long as that) goes with
        /// what is left on it, as a corpse's would. Its time is the map's, as a corpse's is.
        /// </summary>
        internal void GibbletWorker(MapChannel mapChannel, long delta)
        {
            if (mapChannel == null)
                return;

            RetryPendingRetirements();
            var notices = new List<RetirementNotice>();

            lock (mapChannel.LootSyncRoot)
                foreach (var loot in mapChannel.LootDispensers.Values.Where(entry => entry.Gibblet != null).ToArray())
                {
                    if (delta > 0)
                        loot.GibbletAge = loot.GibbletAge > long.MaxValue - delta ? long.MaxValue : loot.GibbletAge + delta;

                    if (!loot.HasLoot || !loot.IsLootable || loot.FullyLooted || loot.GibbletAge >= LifetimeLimit(loot))
                        notices.AddRange(Retire(mapChannel, loot, true));
                }

            Publish(notices);
        }

        internal LootDispenser Create(Client killer, Creature creature, ActorGameplayPolicy policy = null)
        {
            var loot = Create(killer, creature, new List<Client> { killer }, 0, policy);
            AppendMissionLoot(killer, loot);
            return loot;
        }

        /// <summary>
        /// The ordinary loot dispenser, owned by the first of the looters - the killer, or the squad
        /// member whose turn it is - and open to all of them. partyId marks its items as the
        /// squad's (Free For All). Qualified drops are appended after squad allocation.
        /// </summary>
        internal LootDispenser Create(Client killer, Creature creature, List<Client> looters, uint partyId, ActorGameplayPolicy policy = null, bool missionOnly = false)
        {
            RetryPendingRetirements();
            var mapChannel = creature?.RuntimeMapChannel;
            var mapContextId = mapChannel?.MapInfo?.MapContextId ?? 0;
            var creatureId = creature?.DbId ?? 0;
            ValidateCreationSource(killer, creature, mapChannel, mapContextId, creatureId);
            var owner = looters.Count > 0 ? looters[0] : killer;
            var loot = new LootDispenser();
            loot.IsLootable = true;
            loot.AttachedTo = creature.EntityId;
            loot.Owner = owner.Player.EntityId;
            loot.OwnerClient = owner;
            loot.Player = owner.Player;
            loot.Map = mapChannel;
            loot.Corpse = creature;
            loot.SourceCreatureDbId = creature.DbId;
            loot.CharacterId = owner.Player.Id;
            loot.AccountId = owner.AccountEntry?.Id ?? 0;
            loot.UnitOfWorkFactory = _gameUnitOfWorkFactory;

            foreach (var looter in looters)
                loot.Looters.Add(looter.Player.EntityId);

            loot.Looters.Add(loot.Owner);

            try
            {
                if (!missionOnly)
                    CreateLoot(killer, owner, loot, (policy ?? Game.Missions.World.CreatureGameplayRules.Policy(creature)).Loot,
                        mapContextId, creatureId, partyId);

                // A Filcher's corpse has what it stole on it too.
                TakeOverCarried(creature, loot, owner, partyId);

                lock (mapChannel.LootSyncRoot)
                {
                    _beforeCorpsePublication?.Invoke(loot);
                    ValidateCreationSource(killer, creature, mapChannel, mapContextId, creatureId);
                    mapChannel.LootDispensers.Add(loot.EntityId, loot);
                    creature.CorpseLootEntityId = loot.EntityId;
                }
                return loot;
            }
            catch
            {
                lock (mapChannel.LootSyncRoot)
                    Retire(mapChannel, loot, false, failedCreation: true);
                throw;
            }
        }

        private static void ValidateCreationSource(Client killer, Creature corpse, MapChannel map,
            uint mapContextId, uint creatureId)
        {
            if (killer?.Player == null || map?.MapInfo == null || corpse == null ||
                !ReferenceEquals(killer.Player.MapChannel, map) ||
                map.MapInfo.MapContextId != mapContextId || killer.Player.MapContextId != mapContextId ||
                !ReferenceEquals(corpse.RuntimeMapChannel, map) ||
                corpse.MapContextId != mapContextId || corpse.DbId != creatureId ||
                corpse.State != CharacterState.Dead || corpse.CorpseLootEntityId != 0 ||
                !MapInstanceScope.TryGetCreature(map, corpse.EntityId, out var registered) ||
                !ReferenceEquals(corpse, registered) ||
                !map.MapCellInfo.Cells.Values.Any(cell => cell.CreatureList.Contains(corpse)))
                throw new GameplayRejectionException(
                    $"Corpse loot source is not current: map {mapContextId}, creature {creatureId}.");
        }

        private void AppendMissionLoot(Client owner, LootDispenser loot)
        {
            if (owner.Player.Missions.Count == 0)
                return;
            lock (loot.Map.LootSyncRoot)
                AppendMissionLootLocked(owner, loot);
        }

        private void AppendMissionLootLocked(Client owner, LootDispenser loot)
        {
            var missions = _missionManager ?? MissionApplication.Instance;
            if (!MissionLootPlanner.HasCandidates(owner, missions))
                return;
            var staged = new List<(Item Item, MissionLootPlanner.QualifiedDrop Drop)>();
            var committed = false;
            try
            {
                using var unit = _gameUnitOfWorkFactory.CreateChar();
                unit.ExecuteTransaction(() =>
                {
                    foreach (var drop in MissionLootPlanner.Plan(owner, loot, missions, unit, _lootRoll))
                    {
                        var template = ItemManager.Instance.GetItemTemplateById(drop.Binding.ItemTemplateId);
                        var itemClass = template == null ? null :
                            EntityClassManager.Instance.GetClassInfo(template.Class)?.ItemClassInfo;
                        if (itemClass == null || drop.Quantity > itemClass.StackSize)
                            throw new GameplayRejectionException("Mission corpse loot has an invalid template or native stack size.");
                        var item = ItemManager.StageItem(template, drop.Quantity, string.Empty);
                        staged.Add((item, drop));
                        item.Id = unit.Items.CreateItem(item);
                        if (item.Id == 0)
                            throw new GameplayRejectionException("Mission corpse loot item was not persisted.");
                    }
                });
                committed = true;
            }
            catch (Exception error) when (GameplayRejectionException.IsExpected(error))
            {
                Logger.WriteLog(LogType.Error, $"Mission corpse loot creation failed for character {owner.Player.Id}: {error.Message}");
                return;
            }
            finally
            {
                if (!committed)
                    foreach (var entry in staged)
                        EntityManager.Instance.FreeEntity(entry.Item.EntityId);
            }
            foreach (var entry in staged)
            {
                EntityManager.Instance.RegisterEntity(entry.Item.EntityId, EntityType.Item);
                EntityManager.Instance.RegisterItem(entry.Item.EntityId, entry.Item);
                var item = new LootItem(entry.Item, owner.Player.EntityId, 0)
                {
                    ReservedFor = owner.Player.EntityId
                };
                MissionLootPlanner.Attach(item, entry.Drop);
                loot.LootItems.Add(item);
                var quality = (LootQuality)entry.Item.ItemTemplate.QualityId;
                if (quality.Rank() > loot.LootQuality.Rank())
                    loot.LootQuality = quality;
            }
            if (staged.Count > 0)
                loot.Looters.Add(owner.Player.EntityId);
        }

        private void CreateLoot(Client killer, Client owner, LootDispenser loot, AuthoredLootProfile profile,
            uint mapContextId, uint creatureId, uint partyId)
        {
            IEnumerable<(uint TemplateId, uint Quantity)> drops;
            if (profile != null)
                drops = profile.Roll(_lootRoll);
            else
            {
                var ordinary = _ordinaryLootResolver(mapContextId, creatureId);
                drops = ordinary != null ? ordinary.Roll(_lootRoll) :
                    _lootRoll(0, 2) == 0 ? Array.Empty<(uint, uint)>() : new[] { (28U, 3U) };
            }
            // A Lamna Security Card from a Bane of the Lamna Armory's (LamnaArmory): no roll, so no
            // other map's sequence of rolls moves.
            drops = drops.Concat(LamnaArmory.Cards(mapContextId, creatureId));
            // The drops are rolled before the credits, as they always were: a test's sequence of
            // rolls depends on it.
            var rolled = drops.ToArray();
            loot.Credits = _lootRoll(1, 10);
            MaterializeItems(owner, loot, rolled, partyId,
                () => ValidateCreationSource(killer, loot.Corpse, loot.Map, mapContextId, creatureId));
        }

        /// <summary>
        /// Each drop made an item, saved, and put on the dispenser for its looters; the
        /// dispenser's quality the best of them. All or none: a drop that cannot be made, or a
        /// source that is no longer current at the commit (<paramref name="atCommit"/> throws),
        /// leaves nothing behind.
        /// </summary>
        private void MaterializeItems(Client owner, LootDispenser loot,
            IReadOnlyList<(uint TemplateId, uint Quantity)> drops, uint partyId, Action atCommit)
        {
            loot.LootQuality = LootQuality.Junk;
            var staged = new List<Item>();
            var committed = false;
            try
            {
                if (_gameUnitOfWorkFactory == null)
                    throw new GameplayRejectionException("No character persistence factory is available for corpse loot.");
                using var unit = _gameUnitOfWorkFactory.CreateChar();
                unit.ExecuteTransaction(() =>
                {
                    if (atCommit != null)
                        TransactionValidation.AtCommitBoundary(unit, atCommit);
                    foreach (var drop in drops)
                    {
                        var template = InventoryManager.InventoryPlan.RequireTemplate(drop.TemplateId);
                        var itemClass = EntityClassManager.Instance.GetClassInfo(template.Class).ItemClassInfo;
                        if (drop.Quantity == 0 || drop.Quantity > itemClass.StackSize)
                            throw new GameplayRejectionException($"Invalid corpse loot quantity for template {drop.TemplateId}.");
                        var item = ItemManager.StageItem(template, drop.Quantity, string.Empty);
                        staged.Add(item);
                        item.Id = unit.Items.CreateItem(item);
                        if (item.Id == 0)
                            throw new GameplayRejectionException($"Corpse loot item {drop.TemplateId} was not persisted.");
                    }
                });
                committed = true;
                // Keep every committed item reachable by retirement even if registration fails partway.
                foreach (var item in staged)
                    loot.LootItems.Add(new LootItem(item, owner.Player.EntityId, partyId));
            }
            finally
            {
                if (!committed)
                    foreach (var item in staged)
                        EntityManager.Instance.FreeEntity(item.EntityId);
            }

            foreach (var item in staged)
            {
                EntityManager.Instance.RegisterEntity(item.EntityId, EntityType.Item);
                EntityManager.Instance.RegisterItem(item.EntityId, item);
                var quality = (LootQuality)item.ItemTemplate.QualityId;
                if (quality.Rank() > loot.LootQuality.Rank())
                    loot.LootQuality = quality;
            }
        }

        /// <summary>
        /// The corpse's loot, for whoever the killer's squad loot method gives it to
        /// (PartyManager.LootersFor): each of them is shown the dispenser. A mission's authored
        /// loot is the killer's, and in a squad's instance also that of each squad member near
        /// the corpse who has the mission (MissionLootSharers): each finds their own item on it.
        /// </summary>
        internal void Loot(Client client, Creature creature, ActorGameplayPolicy policy = null, bool missionOnly = false)
        {
            policy ??= Game.Missions.World.CreatureGameplayRules.Policy(creature);

            List<Client> looters, eligible;
            uint partyId;
            Party party;

            if (missionOnly || policy.Loot != null)
            {
                looters = new List<Client> { client };
                eligible = looters;
                partyId = 0;
                party = null;
            }
            else
                (looters, partyId, party, eligible) = PartyManager.Instance.LootersFor(client, creature.Position);

            var loot = Create(client, creature, looters, partyId, policy, missionOnly);

            // Everyone who shared in the kill shares in its credits, whatever the method does
            // with the items.
            if (party != null && eligible.Count > 1)
                foreach (var member in eligible)
                    loot.CreditSharers.Add(member.Player.EntityId);

            // What is at or over the squad's threshold is rolled for among everyone sharing in
            // the corpse; a winner the method had left out is shown it too.
            var shownTo = new List<Client>(looters);

            foreach (var winner in LootRolls.Distribute(loot, party, eligible))
                if (!shownTo.Contains(winner))
                {
                    shownTo.Add(winner);
                    loot.Looters.Add(winner.Player.EntityId);
                }

            // Plan personal drops after ordinary allocations: another member's items cannot
            // fill the killer's collection deficit, and qualified drops never enter squad rolls.
            foreach (var recipient in MissionLootSharers(client, creature))
            {
                var wasLooter = loot.Looters.Contains(recipient.Player.EntityId);
                if (recipient == client)
                    AppendMissionLoot(recipient, loot);
                else
                    try
                    {
                        AppendMissionLoot(recipient, loot);
                    }
                    catch (Exception error)
                    {
                        // One squad member's items failing must not keep the corpse from the others.
                        Logger.WriteLog(LogType.Error,
                            $"Mission corpse loot for squad member {recipient.Player.Id} failed: {error.Message}");
                    }
                if (recipient != client && loot.LootItems.Any(item => item.ReservedFor == recipient.Player.EntityId &&
                        MissionLootPlanner.IsQualified(item)))
                    loot.SquadMissionItemOwners.Add(recipient.Player.EntityId);
                if (!loot.Looters.Contains(recipient.Player.EntityId))
                    continue;
                if (!wasLooter)
                    loot.MissionItemLooters.Add(recipient.Player.EntityId);
                if (!shownTo.Contains(recipient))
                    shownTo.Add(recipient);
            }

            // Money is the kill reward, independent of item ownership or pickup reach.
            // Settle it before the initial dispenser publication so empty corpses start empty.
            lock (loot.Map.LootSyncRoot)
                if (loot.Credits > 0)
                    Claim(client, loot, Array.Empty<LootItem>(), null, lootAll: true, quiet: true, killCredits: true);

            foreach (var looter in shownTo)
            {
                looter.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(loot.EntityId, loot.EntityClassId));

                AttachInfo(looter, loot);
                LootInfo(looter, loot);
                OverallQuality(looter, loot);
                CanLootItems(looter, loot);
            }
        }

        /// <summary>
        /// Who finds their mission's items on a corpse: the killer, and in a squad's instance each squad member near
        /// enough to share in it (PartyManager.SharersOf), whatever the loot method; each gets their own items, as
        /// their own missions need them (retail, confirmed by the user 2026-10-27: one kill, and all in the squad
        /// with the mission can loot their item from that corpse). Elsewhere the killer alone, as before.
        /// </summary>
        internal static IReadOnlyList<Client> MissionLootSharers(Client killer, Creature corpse)
        {
            if (killer.Player.MapChannel?.IsSquadInstance != true)
                return new[] { killer };
            var sharers = PartyManager.Instance.SharersOf(killer, corpse.Position);
            sharers.Remove(killer);
            sharers.Insert(0, killer);
            return sharers;
        }

        /// <summary>
        /// What a player found in a lootable container the server put down (WorldContainers): a
        /// dispenser on the container with these drops, for the looters the opener's squad loot
        /// method gives it to, as a corpse's is - the opener first, and with the items at or over
        /// the squad's threshold rolled for among everyone who shares in it (LootRolls). No
        /// credits. Each looter is shown it. Null, with the reason logged, if it could not be
        /// made; nothing is left behind then.
        /// </summary>
        internal LootDispenser LootContainer(Client opener, DynamicObject container,
            IReadOnlyList<(uint TemplateId, uint Quantity)> drops,
            List<Client> looters, uint partyId, Party party, List<Client> eligible)
        {
            RetryPendingRetirements();
            var mapChannel = container?.RuntimeMapChannel;

            if (opener?.Player == null || mapChannel == null || looters == null || looters.Count == 0)
                return null;

            var owner = looters[0];
            var loot = new LootDispenser
            {
                IsLootable = true,
                AttachedTo = container.EntityId,
                ContainerObject = container,
                Owner = owner.Player.EntityId,
                OwnerClient = owner,
                Player = owner.Player,
                Map = mapChannel,
                CharacterId = owner.Player.Id,
                AccountId = owner.AccountEntry?.Id ?? 0,
                UnitOfWorkFactory = _gameUnitOfWorkFactory
            };

            foreach (var looter in looters)
                loot.Looters.Add(looter.Player.EntityId);

            try
            {
                MaterializeItems(owner, loot, drops ?? Array.Empty<(uint, uint)>(), partyId,
                    () =>
                    {
                        if (!container.IsInWorld || !ReferenceEquals(container.RuntimeMapChannel, mapChannel))
                            throw new GameplayRejectionException($"Container {container.EntityId} is no longer in the world.");
                    });

                // Nothing in it this time: opened, and nothing to loot.
                loot.IsLootable = loot.HasLoot;
                loot.FullyLooted = !loot.HasLoot;

                lock (mapChannel.LootSyncRoot)
                    mapChannel.LootDispensers.Add(loot.EntityId, loot);
            }
            catch (Exception error) when (GameplayRejectionException.IsExpected(error))
            {
                lock (mapChannel.LootSyncRoot)
                    Retire(mapChannel, loot, false, failedCreation: true);
                Logger.WriteLog(LogType.Error, $"The loot of container {container.EntityId} could not be made: {error.Message}");
                return null;
            }

            var shownTo = new List<Client>(looters);

            foreach (var winner in LootRolls.Distribute(loot, party, eligible ?? looters))
                if (!shownTo.Contains(winner))
                {
                    shownTo.Add(winner);
                    loot.Looters.Add(winner.Player.EntityId);
                }

            foreach (var looter in shownTo)
                ShowContainerLoot(looter, loot);

            return loot;
        }

        /// <summary>A container's dispenser shown to one of its looters: made on their client, attached to the container, and what they may take.</summary>
        internal void ShowContainerLoot(Client looter, LootDispenser loot)
        {
            looter.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(loot.EntityId, loot.EntityClassId));
            AttachInfo(looter, loot);
            LootInfo(looter, loot);
            OverallQuality(looter, loot);
            CanLootItems(looter, loot);
        }

        /// <summary>A container's dispenser taken away (its reset): off its looters' screens, and whatever nobody took gone.</summary>
        internal void RemoveContainerLoot(MapChannel mapChannel, LootDispenser loot)
        {
            if (mapChannel == null || loot == null)
                return;

            RetryPendingRetirements();
            var notices = new List<RetirementNotice>();
            lock (mapChannel.LootSyncRoot)
                if (mapChannel.LootDispensers.TryGetValue(loot.EntityId, out var current) && ReferenceEquals(current, loot))
                    notices.AddRange(Retire(mapChannel, loot, true));
            Publish(notices);
        }

        internal void AttachRewardLoot(Client owner, MapChannel mapChannel, DynamicObject obj)
        {
            if (owner?.Player == null || mapChannel == null || obj?.MissionLootSource == null)
            {
                Logger.WriteLog(LogType.Error, "Cannot attach reward loot without its owner, map, and mission source.");
                return;
            }

            lock (owner.SyncRoot)
            lock (mapChannel.LootSyncRoot)
            {
                if (obj.LootDispenserEntityId != 0)
                    return;

                var source = obj.MissionLootSource;
                var loot = new LootDispenser
                {
                    AttachedTo = obj.EntityId,
                    AttachedObject = obj,
                    Owner = owner.Player.EntityId,
                    Looters = { owner.Player.EntityId },
                    OwnerClient = owner,
                    Player = owner.Player,
                    Map = mapChannel,
                    CharacterId = owner.Player.Id,
                    AccountId = owner.AccountEntry?.Id ?? 0,
                    UnitOfWorkFactory = _gameUnitOfWorkFactory,
                    LootQuality = LootQuality.Mission
                };
                var stagedItems = new List<Item>();
                var hasClaimedItems = false;
                var objectiveOpen = false;
                try
                {
                    if (!MapInstanceScope.Contains(mapChannel, obj) ||
                        !mapChannel.DynamicObjects.Contains(obj) ||
                        !EntityManager.Instance.TryGetObject(obj.EntityId, out var registered) ||
                        !ReferenceEquals(obj, registered) ||
                        _gameUnitOfWorkFactory == null || owner.AccountEntry == null ||
                        !(_missionManager ?? MissionApplication.Instance).GetRewardPackages(source.MissionId)
                            .TryGetValue(source.RewardId, out var reward))
                        throw new GameplayRejectionException("Reward loot source is unavailable.");

                    if (reward.FixedItems.Count == 0 ||
                        reward.FixedItems.Select(item => item.ItemTemplateId).Distinct().Count() != reward.FixedItems.Count)
                        throw new GameplayRejectionException("Reward loot requires distinct, nonempty item rows.");

                    using var unit = _gameUnitOfWorkFactory.CreateChar();
                    unit.ExecuteTransaction(() =>
                    {
                        var character = unit.Characters.Find(owner.Player.Id);
                        var objective = unit.CharacterMissionProgress.Get(
                            owner.Player.Id, source.MissionId, source.ObjectiveId);
                        if (character?.AccountId != owner.AccountEntry.Id || objective == null)
                            throw new GameplayRejectionException("Reward loot ownership or objective is missing.");

                        // This also recognizes characters that received the old all-at-once grant.
                        if (objective.ObjectiveState == (byte)MissionObjectiveState.Completed)
                        {
                            hasClaimedItems = true;
                            return;
                        }
                        if (objective.ObjectiveState != (byte)MissionObjectiveState.Incomplete)
                            throw new GameplayRejectionException("Reward loot objective is not active.");
                        objectiveOpen = true;

                        foreach (var row in reward.FixedItems)
                        {
                            // Taken in this attempt at the mission, or in one the character then
                            // abandoned or failed: a row is handed out once.
                            if (WasClaimed(unit, owner.Player.Id, source, row.ItemTemplateId))
                            {
                                hasClaimedItems = true;
                                continue;
                            }

                            var template = ItemManager.Instance.GetItemTemplateById(row.ItemTemplateId);
                            var info = template == null ? null :
                                EntityClassManager.Instance.GetClassInfo(template.Class)?.ItemClassInfo;
                            if (info == null || row.Quantity == 0 || row.Quantity > info.StackSize)
                                throw new GameplayRejectionException($"Invalid reward loot template {row.ItemTemplateId}.");

                            var item = ItemManager.StageItem(template, row.Quantity, string.Empty);
                            for (var slot = 0; slot < row.ModuleIds.Count && slot < ItemModules.Slots; slot++)
                                item.SetModule(slot, row.ModuleIds[slot]);
                            stagedItems.Add(item);
                            item.Id = unit.Items.CreateItem(item);
                            if (item.Id == 0)
                                throw new GameplayRejectionException("Reward loot item was not persisted.");
                            loot.LootItems.Add(new LootItem(item, owner.Player.EntityId, 0));
                        }
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    foreach (var item in stagedItems)
                        EntityManager.Instance.FreeEntity(item.EntityId);
                    Logger.WriteLog(LogType.Error,
                        $"Unable to attach reward loot for character {owner.Player.Id}: {error}");
                    return;
                }

                foreach (var item in stagedItems)
                {
                    EntityManager.Instance.RegisterEntity(item.EntityId, EntityType.Item);
                    EntityManager.Instance.RegisterItem(item.EntityId, item);
                }
                loot.IsLootable = loot.HasLoot;
                loot.FullyLooted = !loot.HasLoot;
                mapChannel.LootDispensers.Add(loot.EntityId, loot);
                obj.LootDispenserEntityId = loot.EntityId;
                obj.StateId = hasClaimedItems || loot.FullyLooted
                    ? UseObjectState.TdStateOpened
                    : UseObjectState.TdStateClosed;
                // Nothing left for the owner and the objective still open: every row went in an
                // earlier attempt. The container stays usable, and its use finishes the objective
                // (FinishEmptyRewardLoot).
                obj.IsEnabled = loot.IsLootable || objectiveOpen;
                owner.CallMethod(obj.EntityId, new ForceStatePacket(obj.StateId, 0));
                // With the mission that activates the container for its owner (MissionObjects).
                owner.CallMethod(obj.EntityId,
                    MissionObjects.InfoFor(owner, obj, obj.IsEnabled, obj.WindupTime, _missionManager));
                owner.CallMethod(SysEntity.ClientMethodId,
                    new CreatePhysicalEntityPacket(loot.EntityId, loot.EntityClassId));
                AttachInfo(owner, loot);
                LootInfo(owner, loot);
                OverallQuality(owner, loot);
                CanLootItems(owner, loot);
            }
        }

        /// <summary>
        /// Whether the character has had the row of a mission's reward loot: in the current
        /// attempt (its scenario step), or in one they then abandoned or failed (the step as that
        /// assignment's archived receipt). Abandoning removes the assignment and its steps, and a
        /// container refilled for the next attempt handed the same items out again.
        /// </summary>
        private static bool WasClaimed(Repositories.Char.ICharUnitOfWork unit, uint characterId, MissionLootSource source, uint itemTemplateId)
        {
            var key = source.ClaimKey(itemTemplateId);

            return unit.CharacterMissionScenario.HasStep(characterId, source.MissionId, key) ||
                   unit.CharacterMissions.Runtime.HadStepInUnfinishedAttempt(characterId, source.MissionId, key);
        }

        /// <summary>
        /// A reward container that has nothing left for its owner while the objective it serves
        /// is still open: they took every row in an attempt at the mission that they then gave
        /// up. Using it is all there is left to do, and does what taking the last row does - the
        /// interaction that completes the objective. False when there is loot to show instead.
        /// </summary>
        internal bool FinishEmptyRewardLoot(Client client, MapChannel mapChannel, DynamicObject obj)
        {
            var source = obj?.MissionLootSource;
            if (source == null || client?.Player == null || mapChannel == null)
                return false;

            lock (client.SyncRoot)
            {
                lock (mapChannel.LootSyncRoot)
                    if (!mapChannel.LootDispensers.TryGetValue(obj.LootDispenserEntityId, out var loot) ||
                        !ReferenceEquals(loot.AttachedObject, obj) ||
                        !ReferenceEquals(loot.OwnerClient, client) ||
                        loot.Remaining().Count != 0)
                        return false;

                if (!client.Player.Missions.TryGetValue(source.MissionId, out var mission) ||
                    mission.State != MissionState.Active ||
                    !mission.Objectives.TryGetValue(source.ObjectiveId, out var objective) ||
                    objective.State != MissionObjectiveState.Incomplete)
                    return false;

                (_missionManager ?? MissionApplication.Instance).RecordProgress(
                    client, MissionProgressEvent.Interaction((uint)obj.EntityClassId));
                return true;
            }
        }

        internal void RemoveForObject(MapChannel mapChannel, DynamicObject obj)
        {
            if (mapChannel == null || obj == null || obj.LootDispenserEntityId == 0)
                return;

            RetryPendingRetirements();
            var notices = new List<RetirementNotice>();
            lock (mapChannel.LootSyncRoot)
                if (mapChannel.LootDispensers.TryGetValue(obj.LootDispenserEntityId, out var loot) &&
                    ReferenceEquals(loot.AttachedObject, obj))
                    notices.AddRange(Retire(mapChannel, loot, true));
            Publish(notices);
        }

        /// <summary>
        /// Drops every dispenser attached to a creature that is leaving the world: out of the
        /// map's table, off the owner's screen if they are still here, and its entity id freed.
        /// </summary>
        internal void RemoveForCreature(MapChannel mapChannel, Creature creature)
        {
            if (mapChannel == null || creature == null)
                return;

            RetryPendingRetirements();
            var notices = new List<RetirementNotice>();
            lock (mapChannel.LootSyncRoot)
                foreach (var loot in mapChannel.LootDispensers.Values
                             .Where(entry => ReferenceEquals(entry.Corpse, creature) ||
                                             entry.AttachedTo == creature.EntityId).ToArray())
                    notices.AddRange(Retire(mapChannel, loot, true));
            Publish(notices);
        }

        internal void RemoveForOwner(MapChannel mapChannel, Client client)
        {
            if (mapChannel == null || client == null)
                return;

            RetryPendingRetirements();
            var notices = new List<RetirementNotice>();
            lock (client.SyncRoot)
            {
                lock (mapChannel.LootSyncRoot)
                    foreach (var loot in mapChannel.LootDispensers.Values.ToArray())
                    {
                        var owned = ReferenceEquals(loot.OwnerClient, client) || loot.Owner == client.Player?.EntityId;

                        // A squad mate's corpse the player could also loot: they are simply no
                        // longer among its looters.
                        if (!owned)
                        {
                            if (client.Player != null)
                                loot.Looters.Remove(client.Player.EntityId);
                            continue;
                        }

                        // Shared with a squad still here: the next of them holds it.
                        var heir = loot.AttachedObject == null
                            ? LootersHere(mapChannel, loot).Find(c => c != client && c.State == ClientState.Ingame)
                            : null;

                        if (heir != null)
                        {
                            loot.Looters.Remove(client.Player?.EntityId ?? 0);
                            loot.Owner = heir.Player.EntityId;
                            loot.OwnerClient = heir;
                            loot.Player = heir.Player;
                            loot.CharacterId = heir.Player.Id;
                            loot.AccountId = heir.AccountEntry?.Id ?? 0;
                            if (loot.CurrentLooter == client.Player?.EntityId)
                                loot.CurrentLooter = 0;
                            continue;
                        }

                        notices.AddRange(Retire(mapChannel, loot, true));
                    }
                Publish(notices);
            }
        }

        /// <summary>
        /// The client has used a corpse and wants the window. Answering with LootCorpse is what
        /// opens it; while this was a stub, nothing ever did, which is why the two per-item
        /// methods had never been reachable.
        /// </summary>
        internal void RequestCorpseLooting(Client client, RequestCorpseLootingPacket packet)
        {
            if (client == null || packet == null)
                return;

            lock (client.SyncRoot)
            {
                var map = client.Player?.MapChannel;
                if (map == null)
                    return;

                lock (map.LootSyncRoot)
                {
                    if (!TryGetLoot(client, packet.EntityId, out var loot))
                        return;

                    // Opened by Use, not ForceState: the client plays the container's opening (a crate's
                    // lid, a corpse searched) only for a Use.
                    if (loot.AttachedObject is { } obj && obj.StateId != UseObjectState.TdStateOpened)
                    {
                        obj.StateId = UseObjectState.TdStateOpened;
                        CellManager.Instance.CellCallMethod(obj, UsePacket.For(obj, client.Player.EntityId, obj.StateId, 0));
                    }

                    // LootCorpse posts UI_SHOW_CORPSELOOT, which also opens the backpack even
                    // when the corpse window has no rows. Never send it without a takeable item.
                    var remaining = loot.Remaining();
                    if (!remaining.Any(item => item.MayTake(client.Player.EntityId)))
                    {
                        loot.CurrentLooter = 0;
                        var hadCredits = loot.Credits > 0;
                        if (hadCredits)
                            Claim(client, loot, Array.Empty<LootItem>(), null, lootAll: true, quiet: true);
                        LootInfo(client, loot);
                        // A successful credit-only Claim already broadcasts CanLootItems.
                        // Still answer explicitly when no claim was needed or persistence failed.
                        if (!hadCredits || loot.Credits > 0)
                            CanLootItems(client, loot);
                        return;
                    }
                    foreach (var lootItem in remaining)
                        if (lootItem.Item != null)
                            ItemManager.Instance.SendItemDataToClient(client, lootItem.Item, false);

                    loot.CurrentLooter = client.Player.EntityId;

                    LootInfo(client, loot);
                    CanLootItems(client, loot);
                    client.CallMethod(loot.EntityId,
                        new LootCorpsePacket(client.Player.EntityId, remaining));
                }
            }
        }

        /// <summary>
        /// The window has closed. The client sends this on any close, not only a deliberate
        /// cancel, and expects no answer - so this only lets go of the corpse.
        /// </summary>
        internal void CancelCorpseLooting(Client client, CancelCorpseLootingPacket packet)
        {
            if (client == null || packet == null)
                return;

            lock (client.SyncRoot)
            {
                var map = client.Player?.MapChannel;
                if (map == null)
                    return;

                lock (map.LootSyncRoot)
                    if (map.LootDispensers.TryGetValue(packet.EntityId, out var loot) &&
                        loot.CurrentLooter == client.Player.EntityId)
                        loot.CurrentLooter = 0;
            }
        }

        /// <summary>Takes one item off a corpse.</summary>
        internal void RequestLootItemFromCorpse(Client client, RequestLootItemFromCorpsePacket packet)
        {
            if (client == null || packet == null)
                return;

            lock (client.SyncRoot)
            {
                var map = client.Player?.MapChannel;
                if (map == null)
                    return;

                lock (map.LootSyncRoot)
                {
                    if (!TryGetLoot(client, packet.EntityId, out var loot))
                        return;

                    var lootItem = loot.Find(packet.ItemId);
                    if (lootItem == null || lootItem.Taken)
                    {
                        client.CallMethod(loot.EntityId,
                            new TakenInfoPacket(client.Player.EntityId, Taken(loot)));
                        return;
                    }

                    // Someone else's: a squad mate won it, or Rotation gave the corpse to someone
                    // else. The window never showed it; the list of what this player may take goes again.
                    if (!lootItem.MayTake(client.Player.EntityId))
                    {
                        CanLootItems(client, loot);
                        return;
                    }

                    // Character Unique: one of it already held stays on the corpse.
                    if (!InventoryManager.Instance.MayReceive(client.Player, lootItem.Item?.ItemTemplate))
                    {
                        InventoryManager.TellCharacterUnique(client);
                        return;
                    }

                    Claim(client, loot, new[] { lootItem }, packet.DestSlot, false);
                }
            }
        }

        /// <summary>
        /// The client sends this two ways and they are not the same request.
        ///
        /// The Loot All button sends autoLootOnly false: take everything.
        ///
        /// Walking near a corpse sends it with autoLootOnly **true**, from lootdispenser's
        /// _UpdateTick, which runs every frame while a dispenser is attached and fires the
        /// moment the player is inside the corpse's auto-loot radius. Nobody clicked anything.
        /// That one means "take what I said I would pick up automatically", which is items at or
        /// below the player's auto-loot threshold - Junk by default, since that is what the
        /// client's own option defaults to.
        ///
        /// Treating them alike is why looting felt random: walking over a body silently emptied
        /// it, so the window either never opened or opened onto a corpse that had already been
        /// cleared out from under it.
        /// </summary>
        internal void RequestLootAllFromCorpse(Client client, RequestLootAllFromCorpsePacket packet)
        {
            if (client == null || packet == null)
                return;

            lock (client.SyncRoot)
            {
                var map = client.Player?.MapChannel;
                if (map == null)
                    return;

                lock (map.LootSyncRoot)
                {
                    if (!TryGetLoot(client, packet.EntityId, out var loot))
                        return;

                    if (loot.AttachedObject != null && packet.AutoLootOnly)
                        return;

                    var threshold = client.Player.AutoLootThreshold;
                    // Only what is theirs to take: a squad mate's rolled item stays for them.
                    var selected = loot.Remaining()
                        .Where(item => item.MayTake(client.Player.EntityId))
                        .Where(item => !packet.AutoLootOnly || WithinThreshold(item, threshold))
                        .ToArray();

                    // Character Unique: one of a template held, or a second of one, stays on the
                    // corpse. Walking past it says nothing; it is sent every frame in reach.
                    selected = InventoryManager.Instance.Receivable(client.Player, selected, item => item.Item?.ItemTemplate, out var refused).ToArray();

                    if (refused && !packet.AutoLootOnly)
                        InventoryManager.TellCharacterUnique(client);

                    Claim(client, loot, selected, null, true, quiet: packet.AutoLootOnly);
                }
            }
        }

        /// <summary>Whether walking past a corpse should pick this item up unasked.</summary>
        private static bool WithinThreshold(LootItem lootItem, LootQuality threshold)
        {
            var quality = (LootQuality)(lootItem.Item?.ItemTemplate?.QualityId ?? 0);

            // Rank, not the raw id: the ids are the client's and Junk is the largest of them.
            return quality.Rank() <= threshold.Rank();
        }

        /// <summary>
        /// The best quality this player's client will pick up by walking over a corpse. Sent at
        /// login and whenever the option changes; it was a logged ToDo, so every player was
        /// treated as if they had asked for everything.
        /// </summary>
        internal void SetAutoLootThreshold(Client client, SetAutoLootThresholdPacket packet)
        {
            if (client.Player == null)
                return;

            var threshold = (LootQuality)packet.LootLevel;

            // The client only ever sends one of its five option values, but the packet is the
            // client's word: an unknown one would rank as int.MaxValue and auto-loot everything.
            if (!Enum.IsDefined(typeof(LootQuality), threshold) || threshold == LootQuality.Mission)
            {
                Logger.WriteLog(LogType.Security,
                    $"AccountId = {client.AccountEntry?.Id} sent auto-loot threshold {packet.LootLevel}, which is not a quality.");
                return;
            }

            client.Player.AutoLootThreshold = threshold;
        }

        /// <summary>
        /// The player takes these items off the corpse, and with Loot All (lootAll) its credits.
        ///
        /// What does not fit the backpack stays on the corpse, item by item, and the player is
        /// told their inventory is full; what fits is taken. Taking used to be all or nothing: one
        /// item with no room refused the whole claim, credits included, with an error in the log
        /// and nothing said to the player. Corpse loot does not go to the inbox, as a mission
        /// reward does: it is there to take once room is made. Nothing is said when the claim is
        /// the client's auto-loot (quiet), which it sends again and again while the player stands
        /// in reach.
        ///
        /// Creature credits normally pay at death through killCredits, split among the kill's
        /// eligible recipients independently of items or pickup reach. A failed credit save leaves
        /// the pot claimable through the ordinary pickup path. That path also serves containers
        /// and pays outstanding squad credits when the last item is taken. Prestige remains tied
        /// to actual item pickup. Both purses use this same atomic claim transaction.
        /// </summary>
        private void Claim(
            Client client,
            LootDispenser loot,
            IReadOnlyList<LootItem> asked,
            uint? destSlot,
            bool lootAll,
            bool quiet = false,
            bool killCredits = false)
        {
            // Only the server's kill path may claim credits without corpse pickup reach or
            // item ownership (Rotation can give the items to another squad member).
            bool AdmissionIsCurrent()
            {
                if (!killCredits)
                    return TryGetLoot(client, loot.EntityId, out var found) && ReferenceEquals(found, loot);
                var player = client.Player;
                var map = player.MapChannel;
                var corpse = loot.Corpse;
                return map != null && ReferenceEquals(map, loot.Map) && client.State == ClientState.Ingame &&
                    client.PendingTransfer == null && player.MapContextId == map.MapInfo.MapContextId &&
                    EntityManager.Instance.Players.TryGetValue(player.EntityId, out var registeredPlayer) && ReferenceEquals(player, registeredPlayer) &&
                    map.LootDispensers.TryGetValue(loot.EntityId, out var current) && ReferenceEquals(current, loot) &&
                    loot.IsLootable && !loot.FullyLooted && corpse != null &&
                    corpse.State == CharacterState.Dead && corpse.CorpseLootEntityId == loot.EntityId &&
                    corpse.DbId == loot.SourceCreatureDbId && loot.AttachedTo == corpse.EntityId &&
                    MapInstanceScope.TryGetCreature(map, corpse.EntityId, out var registeredCorpse) && ReferenceEquals(corpse, registeredCorpse);
            }

            var currentCredits = client.Player.Credits.GetValueOrDefault(CurencyType.Credits);
            var currentPrestige = client.Player.Credits.GetValueOrDefault(CurencyType.Prestige);

            IReadOnlyList<LootItem> items = asked;
            var includeCredits = false;
            var ownShare = 0;
            var creditsGranted = false;
            var creditsAfter = currentCredits;
            var others = new List<(Client Recipient, int Share, int Before, int After)>();
            var prestigeAwards = ItemLootPrestige.Awards(loot, Array.Empty<LootItem>());
            var prestigeAfter = currentPrestige;
            var prestigeGranted = false;

            // What the take pays, once it is known which of the items it takes.
            void Settle(IReadOnlyList<LootItem> taken)
            {
                items = taken;

                // Another squad member's own mission items (SquadMissionItemOwners) do not keep the corpse from being
                // emptied, and one who may loot it only for them (MissionItemLooters) takes no credits.
                var emptiesItems = loot.LootItems.All(item => item.Taken || taken.Contains(item) ||
                    item.ReservedFor != client.Player.EntityId && loot.SquadMissionItemOwners.Contains(item.ReservedFor) &&
                    MissionLootPlanner.IsQualified(item));
                includeCredits = loot.Credits > 0 &&
                    (killCredits || ((lootAll && loot.CreditSharers.Count == 0) || emptiesItems) &&
                     (!loot.MissionItemLooters.Contains(client.Player.EntityId) ||
                      loot.CreditSharers.Contains(client.Player.EntityId)));

                var recipients = includeCredits ? CreditRecipients(client, loot) : new List<Client> { client };
                var shares = includeCredits ? SplitCredits(loot.Credits, recipients.Count) : new List<int> { 0 };
                ownShare = shares[0];
                creditsGranted = includeCredits && ownShare != 0;
                others.Clear();

                try
                {
                    creditsAfter = checked(currentCredits + ownShare);

                    for (var i = 1; i < recipients.Count; i++)
                    {
                        if (shares[i] <= 0)
                            continue;

                        var before = recipients[i].Player.Credits.GetValueOrDefault(CurencyType.Credits);
                        others.Add((recipients[i], shares[i], before, checked(before + shares[i])));
                    }
                }
                catch (OverflowException error)
                {
                    throw new GameplayRejectionException("A corpse's credit share exceeds the supported range.", error);
                }

                // A rare item off a creature's corpse is worth prestige to whoever takes it
                // (ItemLootPrestige), kept in the same write as the item: both or neither.
                prestigeAwards = ItemLootPrestige.Awards(loot, taken);
                prestigeAfter = (int)Math.Min(
                    currentPrestige + prestigeAwards.Sum(award => (long)award.Amount), int.MaxValue);
                prestigeGranted = prestigeAfter > currentPrestige;
            }

            var grant = new InventoryManager.LootGrant(_beforeItemPublication);
            var missionManager = _missionManager ?? MissionApplication.Instance;
            var progressPlan =
                MissionProgressPublicationPlan.Empty;
            try
            {
                var factory = loot.UnitOfWorkFactory ?? _gameUnitOfWorkFactory;
                if (factory == null)
                    throw new GameplayRejectionException(
                        "No character persistence factory is available for loot claim.");
                using var unitOfWork = factory.CreateChar();
                unitOfWork.ExecuteTransaction(() =>
                {
                    var character = unitOfWork.Characters.Find(client.Player.Id);
                    if (character == null ||
                        character.AccountId != client.AccountEntry.Id)
                        throw new GameplayRejectionException(
                            "Durable character ownership changed.");
                    if (character.Credit != currentCredits)
                    {
                        CharacterManager.PutPurseRight(client, character);
                        throw new GameplayRejectionException(
                            "Durable character credits changed.");
                    }

                    // What fits the backpack is taken; the rest stays on the corpse.
                    Settle(killCredits ? Array.Empty<LootItem>() : grant.PlanAndSave(client, asked, unitOfWork, destSlot));
                    if (items.Count == 0 && !creditsGranted && others.Count == 0)
                        throw new NothingFitsException();

                    if (prestigeGranted && character.Prestige != currentPrestige)
                    {
                        CharacterManager.PutPurseRight(client, character);
                        throw new GameplayRejectionException(
                            "Durable character prestige changed.");
                    }

                    var source = loot.AttachedObject?.MissionLootSource;
                    CharacterMissionObjectiveEntry rewardObjective = null;
                    if (loot.AttachedObject != null)
                    {
                        if (source == null ||
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id, source.MissionId)?.MissionState != (uint)MissionState.Active ||
                            !unitOfWork.CharacterMissionProgress.GetTracked(
                                client.Player.Id, source.MissionId).TryGetValue(source.ObjectiveId, out rewardObjective) ||
                            rewardObjective.ObjectiveState != (byte)MissionObjectiveState.Incomplete)
                            throw new GameplayRejectionException("Reward loot objective is stale.");

                        foreach (var item in items)
                            if (WasClaimed(unitOfWork, client.Player.Id, source, item.ItemTemplateId))
                                throw new GameplayRejectionException("Reward loot item was already claimed.");
                    }

                    MissionLootPlanner.ValidateClaim(client, loot, items, missionManager, unitOfWork,
                        AdmissionIsCurrent);
                    var events = items.GroupBy(item => item.ItemClassId)
                        .Select(group => MissionProgressEvent.ItemAcquired(
                            group.Key,
                            group.Aggregate(0U, (total, item) => checked(total + item.ItemQuantity))))
                        .ToList();
                    var completesReward = source != null && loot.Remaining().All(items.Contains);
                    if (source != null)
                    {
                        foreach (var item in items)
                            unitOfWork.CharacterMissionScenario.Add(new CharacterMissionScenarioStepEntry(
                                client.Player.Id, source.MissionId, source.ClaimKey(item.ItemTemplateId)));
                        if (completesReward)
                            events.Add(MissionProgressEvent.Interaction((uint)loot.AttachedObject.EntityClassId));
                    }
                    progressPlan = missionManager.PlanProgress(client, events, unitOfWork);
                    if (completesReward && rewardObjective.ObjectiveState != (byte)MissionObjectiveState.Completed)
                        throw new GameplayRejectionException("Reward loot did not complete its objective.");

                    if (creditsGranted)
                        unitOfWork.Characters.UpdateCharacterCredits(
                            client.Player.Id, creditsAfter);
                    if (prestigeGranted)
                        unitOfWork.Characters.UpdateCharacterPrestige(
                            client.Player.Id, prestigeAfter);

                    // The rest of the squad's shares, in the same write: each one's purse as the
                    // server has it, or none of it happens.
                    foreach (var other in others)
                    {
                        var row = unitOfWork.Characters.Find(other.Recipient.Player.Id);
                        if (row == null || row.Credit != other.Before)
                        {
                            CharacterManager.PutPurseRight(other.Recipient, row);
                            throw new GameplayRejectionException(
                                "A squad member's durable credits changed.");
                        }
                        unitOfWork.Characters.UpdateCharacterCredits(other.Recipient.Player.Id, other.After);
                    }

                    if (!AdmissionIsCurrent())
                        throw new GameplayRejectionException("Corpse state changed during the claim.");
                    if (killCredits)
                        TransactionValidation.AtCommitBoundary(unitOfWork, () => {
                            if (!AdmissionIsCurrent())
                                throw new GameplayRejectionException("Kill credit source changed before commit.");
                        });
                });
            }
            catch (NothingFitsException)
            {
                // Nothing of it fits and there is nothing else to pay: nothing was written.
                if (!quiet)
                    TellInventoryFull(client);
                return;
            }
            catch (Exception error) when (
                error is GameplayRejectionException ||
                error is DbUpdateException ||
                error is DbException)
            {
                Logger.WriteLog(LogType.Error,
                    $"Corpse loot claim failed for character {client.Player.Id}: {error.Message}");
                return;
            }

            grant.Publish(client);

            if (items.Count < asked.Count && !quiet)
                TellInventoryFull(client);

            if (prestigeGranted)
                client.Player.Credits[CurencyType.Prestige] = prestigeAfter;

            if (includeCredits)
            {
                loot.Credits = 0;

                if (creditsGranted)
                    client.Player.Credits[CurencyType.Credits] = creditsAfter;

                foreach (var other in others)
                    other.Recipient.Player.Credits[CurencyType.Credits] = other.After;
            }

            // The looter's share and prestige; each squad member's share, the looter on its other side.
            var looted = new List<EconomyLogEntry>
            {
                creditsGranted ? EconomyAudit.MoneyLine(client, CurencyType.Credits, ownShare, creditsAfter) : null,
                prestigeGranted ? EconomyAudit.MoneyLine(client, CurencyType.Prestige, prestigeAfter - currentPrestige, prestigeAfter) : null
            };

            if (includeCredits)
                looted.AddRange(others.Select(other =>
                    EconomyAudit.MoneyLine(other.Recipient, CurencyType.Credits, other.Share, other.After, client.Player.Id)));

            EconomyAudit.Instance.Record(EconomyLogKind.Loot, (uint)loot.EntityClassId, looted);

            if (!loot.HasLoot)
            {
                loot.FullyLooted = true;
                loot.IsLootable = false;
                loot.CurrentLooter = 0;
                if (loot.AttachedObject is { } obj)
                {
                    // Not opened yet (taken without the window): it opens, as when its looting starts.
                    var opening = obj.StateId != UseObjectState.TdStateOpened;
                    obj.StateId = UseObjectState.TdStateOpened;
                    obj.IsEnabled = false;
                    MissionApplication.TryPublish(
                        () => CellManager.Instance.CellCallMethod(obj, opening
                            ? UsePacket.For(obj, client.Player.EntityId, obj.StateId, 0)
                            : new ForceStatePacket(obj.StateId, 0)),
                        $"object {obj.EntityId} opened state");
                    MissionApplication.TryPublish(
                        () => DynamicObjectManager.Instance.SetScenarioInteractionEnabled(loot.Map, obj, false),
                        $"object {obj.EntityId} empty state");
                }
            }

            if (creditsGranted)
                MissionApplication.TryPublish(
                    () => client.CallMethod(
                        client.Player.EntityId,
                        new UpdateCreditsPacket(
                            CurencyType.Credits,
                            creditsAfter,
                            ownShare)),
                    $"corpse {loot.EntityId} credits");
            foreach (var other in others)
                MissionApplication.TryPublish(
                    () => other.Recipient.CallMethod(
                        other.Recipient.Player.EntityId,
                        new UpdateCreditsPacket(CurencyType.Credits, other.After, other.Share)),
                    $"corpse {loot.EntityId} squad credits");

            // No ActorGotLoot: its only effect is the pick-up sound, which the GotLoot below plays
            // as well. Everyone sharing the corpse sees the rows go, not only the one who took them.
            var lootersHere = LootersHere(client.Player.MapChannel, loot);
            if (!lootersHere.Contains(client))
                lootersHere.Add(client);

            // A kill's initial dispenser publication follows this payout. No item was taken,
            // and the killer may not be an item looter under Rotation.
            if (!killCredits)
                foreach (var looter in lootersHere)
                {
                    MissionApplication.TryPublish(
                        () => looter.CallMethod(
                            loot.EntityId,
                            new TakenInfoPacket(
                                client.Player.EntityId,
                                Taken(loot))),
                        $"corpse {loot.EntityId} taken state");

                    if (looter == client || !loot.HasLoot)
                        MissionApplication.TryPublish(
                            () => CanLootItems(looter, loot),
                            $"corpse {loot.EntityId} lootability");
                }

            // What the take gave the looter - the items and their share - and each other sharer
            // their share; the rest of the squad hears what was taken and who got the credits.
            var takenItems = items.ToList();
            MissionApplication.TryPublish(
                () => GotLoot(client, loot, takenItems, ownShare),
                $"corpse {loot.EntityId} loot result");

            // The prestige a rare item was worth: the balance, and a line for each item by name.
            if (prestigeGranted)
            {
                MissionApplication.TryPublish(
                    () => client.CallMethod(
                        client.Player.EntityId,
                        new UpdateCreditsPacket(
                            CurencyType.Prestige,
                            prestigeAfter,
                            prestigeAfter - currentPrestige)),
                    $"corpse {loot.EntityId} item prestige");
                foreach (var award in prestigeAwards)
                    MissionApplication.TryPublish(
                        () => client.CallMethod(
                            SysEntity.ClientPrestigeSystemId,
                            new ReceivedItemLootPrestigePacket(
                                award.Amount, award.QualityId, award.Row.ItemTemplateId)),
                        $"corpse {loot.EntityId} item prestige notice");
            }

            var paid = new List<(Client Recipient, int Share)>();
            if (creditsGranted)
                paid.Add((client, ownShare));

            foreach (var other in others)
            {
                paid.Add((other.Recipient, other.Share));
                MissionApplication.TryPublish(
                    () => GotLoot(other.Recipient, loot, null, other.Share),
                    $"corpse {loot.EntityId} squad share");
            }

            MissionApplication.TryPublish(
                () => PartyManager.Instance.AnnounceLoot(client, loot.AttachedTo, takenItems, ownShare),
                $"corpse {loot.EntityId} squad loot notice");

            if (loot.CreditSharers.Count > 0 && paid.Count > 0)
                MissionApplication.TryPublish(
                    () => PartyManager.Instance.AnnounceCredits(paid),
                    $"corpse {loot.EntityId} squad credits notice");

            progressPlan.Publish(client);
        }

        /// <summary>A claim's item that did not fit the backpack, and stays on the corpse: PM_INVENTORY_FULL.</summary>
        private static void TellInventoryFull(Client client) =>
            CommunicatorManager.ShowPlayerMessage(client, PlayerMessage.PmInventoryFull);

        /// <summary>A claim none of whose items fit, with nothing else to pay: rolled back, and not an error.</summary>
        private sealed class NothingFitsException : Exception
        {
            public NothingFitsException() : base("Nothing of the claim fits the backpack.")
            {
            }
        }

        private bool TryGetLoot(Client client, ulong entityId, out LootDispenser loot)
        {
            loot = null;
            var player = client?.Player;
            var map = player?.MapChannel;
            if (client == null || player == null || map == null ||
                client.State != ClientState.Ingame ||
                player.State == CharacterState.Dead ||
                !player.Attributes.TryGetValue(Attributes.Health, out var health) ||
                health.Current <= 0 ||
                EntityManager.Instance.GetEntityType(player.EntityId) != EntityType.Character ||
                !EntityManager.Instance.Players.TryGetValue(player.EntityId, out var registeredPlayer) ||
                !ReferenceEquals(player, registeredPlayer) ||
                !map.LootDispensers.TryGetValue(entityId, out loot) ||
                !loot.IsLootable || loot.FullyLooted ||
                (loot.Owner != player.EntityId && !loot.Looters.Contains(player.EntityId)) ||
                (loot.Owner == player.EntityId && loot.OwnerClient != null && !ReferenceEquals(loot.OwnerClient, client)) ||
                (loot.Owner == player.EntityId && loot.Player != null && !ReferenceEquals(loot.Player, player)) ||
                (loot.Map != null && !ReferenceEquals(loot.Map, map)) ||
                (loot.Owner == player.EntityId && loot.CharacterId != 0 && loot.CharacterId != player.Id) ||
                (loot.Owner == player.EntityId && loot.AccountId != 0 && loot.AccountId != client.AccountEntry?.Id) ||
                !IsFinite(player.Position))
                return false;

            // A gibblet: what the corpse left its loot on. In the world, on this map, and in the
            // reach a corpse is looted from.
            if (loot.Gibblet != null)
            {
                var gibblet = loot.Gibblet;
                var reach = _distance(client);
                return double.IsFinite(reach) && reach > 0 &&
                    gibblet.IsInWorld &&
                    client.PendingTransfer == null &&
                    loot.AttachedTo == gibblet.EntityId &&
                    MapInstanceScope.Contains(map, gibblet) &&
                    EntityManager.Instance.TryGetObject(gibblet.EntityId, out var registeredGibblet) &&
                    ReferenceEquals(gibblet, registeredGibblet) &&
                    IsFinite(gibblet.Position) &&
                    loot.GibbletAge < LifetimeLimit(loot) &&
                    Vector3.Distance(player.Position, gibblet.Position) <= reach;
            }

            // A container the server put down (WorldContainers): still the same object, still in
            // the world on this map, and in reach.
            if (loot.ContainerObject != null)
            {
                var container = loot.ContainerObject;
                return container.IsInWorld &&
                    client.PendingTransfer == null &&
                    ReferenceEquals(container.RuntimeMapChannel, map) &&
                    EntityManager.Instance.TryGetObject(loot.AttachedTo, out var registeredContainer) &&
                    ReferenceEquals(container, registeredContainer) &&
                    IsFinite(container.Position) &&
                    Vector3.Distance(player.Position, container.Position) <= DynamicObjectManager.MaxUseDistance;
            }

            // A scripted prop (a mission reward crate) instead of something killed - no corpse,
            // no kill-ownership semantics, just: is it still the same object, still in the world,
            // still in range.
            if (loot.AttachedObject != null)
            {
                var attachedObject = loot.AttachedObject;
                return attachedObject.LootDispenserEntityId == loot.EntityId &&
                    attachedObject.IsEnabled &&
                    attachedObject.IsInWorld &&
                    client.PendingTransfer == null &&
                    MapInstanceScope.Contains(map, attachedObject) &&
                    EntityManager.Instance.TryGetObject(loot.AttachedTo, out var registeredObject) &&
                    ReferenceEquals(attachedObject, registeredObject) &&
                    map.DynamicObjects.Contains(attachedObject) &&
                    IsFinite(attachedObject.Position) &&
                    Vector3.Distance(player.Position, attachedObject.Position) <= DynamicObjectManager.MaxUseDistance;
            }

            var limit = _distance(client);
            if (!double.IsFinite(limit) || limit <= 0 ||
                !EntityManager.Instance.Creatures.TryGetValue(loot.AttachedTo, out var corpse) ||
                EntityManager.Instance.GetEntityType(corpse.EntityId) != EntityType.Creature ||
                (loot.Corpse != null && !ReferenceEquals(loot.Corpse, corpse)) ||
                corpse.CorpseLootEntityId != loot.EntityId ||
                corpse.State != CharacterState.Dead ||
                !corpse.Attributes.TryGetValue(Attributes.Health, out var corpseHealth) ||
                corpseHealth.Current > 0 ||
                corpse.MapContextId != player.MapContextId ||
                (corpse.RuntimeMapChannel != null && !ReferenceEquals(corpse.RuntimeMapChannel, map)) ||
                !map.MapCellInfo.Cells.Values.Any(cell => cell.CreatureList.Contains(corpse)) ||
                !IsFinite(corpse.Position) ||
                HasExpired(loot, corpse))
                return false;

            var distance = Vector3.Distance(player.Position, corpse.Position);
            if (distance > limit)
            {
                Logger.WriteLog(LogType.Debug,
                    $"Corpse loot request rejected for character {player.Id}: distance {distance:F3} exceeds limit {limit:F3} for corpse {corpse.EntityId}.");
                return false;
            }
            return true;
        }

        private static bool IsFinite(Vector3 value) =>
            float.IsFinite(value.X) &&
            float.IsFinite(value.Y) &&
            float.IsFinite(value.Z);

        private List<RetirementNotice> Retire(MapChannel map, LootDispenser loot, bool notify, bool failedCreation = false)
        {
            var published = map.LootDispensers.TryGetValue(loot.EntityId, out var current) &&
                ReferenceEquals(current, loot);
            if (!published && !failedCreation)
                return new List<RetirementNotice>();

            var unclaimed = loot.LootItems
                .Where(item => !item.Taken && item.Item?.Id > 0)
                .Select(item => (ItemId: item.Item.Id, EntityId: item.EntityId))
                .Distinct()
                .ToArray();

            var durableCleanupSucceeded = true;
            if (unclaimed.Length > 0)
            {
                try
                {
                    var factory = loot.UnitOfWorkFactory ?? _gameUnitOfWorkFactory;
                    if (factory == null)
                        throw new GameplayRejectionException(
                            "No character persistence factory is available for loot cleanup.");
                    using var unitOfWork = factory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        foreach (var item in unclaimed)
                        {
                            unitOfWork.CharacterInventories.DeleteInvItemByItemId(item.ItemId);
                            unitOfWork.Items.DeleteItem(item.ItemId);
                        }
                    });
                }
                catch (Exception error) when (
                    error is GameplayRejectionException ||
                    error is DbUpdateException ||
                    error is DbException)
                {
                    durableCleanupSucceeded = false;
                    Logger.WriteLog(LogType.Error,
                        $"Could not delete {unclaimed.Length} unclaimed loot item row(s): {error.Message}");
                }
            }

            loot.IsLootable = false;
            loot.FullyLooted = true;
            loot.CurrentLooter = 0;

            // Everyone it was shown to: the owner, and a squad sharing it.
            var notices = new List<RetirementNotice>();

            if (notify)
            {
                var shownTo = LootersHere(map, loot);

                if (loot.OwnerClient != null && !shownTo.Contains(loot.OwnerClient))
                    shownTo.Add(loot.OwnerClient);

                var untaken = loot.LootItems.Where(item => !item.Taken && item.Item != null).Select(item => item.EntityId).ToList();

                foreach (var looter in shownTo)
                    notices.Add(new RetirementNotice
                    {
                        Client = looter,
                        LootEntityId = loot.EntityId,
                        CanLoot = new CanLootItemsPacket(false, loot.LootItems),
                        Destroy = new DestroyPhysicalEntityPacket(loot.EntityId),
                        ItemEntityIds = untaken
                    });
            }

            foreach (var item in loot.LootItems)
                if (!item.Taken && item.Item != null)
                {
                    EntityManager.Instance.UnregisterEntity(item.EntityId);
                    EntityManager.Instance.UnregisterItem(item.EntityId);
                    if (durableCleanupSucceeded)
                        EntityManager.Instance.FreeEntity(item.EntityId);
                }

            if (!durableCleanupSucceeded)
                QueueRetirement(loot.EntityId, loot.UnitOfWorkFactory ?? _gameUnitOfWorkFactory,
                    unclaimed.Select(item => item.ItemId).ToArray(),
                    failedCreation ? unclaimed.Select(item => item.EntityId).Append(loot.EntityId).ToArray() :
                        unclaimed.Select(item => item.EntityId).ToArray());
            else if (failedCreation)
                EntityManager.Instance.FreeEntity(loot.EntityId);

            loot.LootItems.Clear();
            loot.Credits = 0;
            if (published)
                map.LootDispensers.Remove(loot.EntityId);

            if (loot.Corpse?.CorpseLootEntityId == loot.EntityId)
                loot.Corpse.CorpseLootEntityId = 0;
            if (loot.AttachedObject?.LootDispenserEntityId == loot.EntityId)
                loot.AttachedObject.LootDispenserEntityId = 0;

            // A gibblet is there only for its loot: it goes with it.
            if (loot.Gibblet is { } gibblet)
            {
                loot.Gibblet = null;
                if (gibblet.IsInWorld)
                {
                    gibblet.IsInWorld = false;
                    CellManager.Instance.RemoveFromWorld(map, gibblet);
                }
            }

            return notices;
        }

        private static long LifetimeLimit(LootDispenser loot)
        {
            if (loot.CurrentLooter != 0)
                return BeingLootedCorpseMs;
            return loot.HasLoot ? LootableCorpseMs : EmptyCorpseMs;
        }

        private static bool HasExpired(
            LootDispenser loot,
            Creature corpse,
            long observedDeadTime = 0) =>
            loot == null ||
            corpse?.Controller == null ||
            Math.Max(observedDeadTime, corpse.Controller.DeadTime) >=
            LifetimeLimit(loot);

        private void QueueRetirement(
            ulong lootEntityId,
            IGameUnitOfWorkFactory factory,
            uint[] itemIds,
            ulong[] entityIds)
        {
            lock (_retirementSyncRoot)
                _pendingRetirements[lootEntityId] = new PendingRetirement
                {
                    Factory = factory,
                    ItemIds = itemIds,
                    EntityIds = entityIds
                };
        }

        private void RetryPendingRetirements()
        {
            PendingRetirement[] pending;
            lock (_retirementSyncRoot)
            {
                pending = _pendingRetirements.Values
                    .Where(entry => !entry.InProgress)
                    .ToArray();
                foreach (var entry in pending)
                    entry.InProgress = true;
            }

            foreach (var entry in pending)
            {
                var succeeded = false;
                try
                {
                    if (entry.Factory == null)
                        throw new GameplayRejectionException(
                            "No character persistence factory is available for loot cleanup retry.");
                    using var unitOfWork = entry.Factory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        foreach (var itemId in entry.ItemIds)
                        {
                            unitOfWork.CharacterInventories.DeleteInvItemByItemId(itemId);
                            unitOfWork.Items.DeleteItem(itemId);
                        }
                    });
                    succeeded = true;
                }
                catch (Exception error) when (
                    error is GameplayRejectionException ||
                    error is DbUpdateException ||
                    error is DbException)
                {
                    Logger.WriteLog(LogType.Error,
                        $"Could not retry unclaimed loot cleanup: {error.Message}");
                }

                lock (_retirementSyncRoot)
                {
                    var pair = _pendingRetirements.FirstOrDefault(candidate =>
                        ReferenceEquals(candidate.Value, entry));
                    if (succeeded && pair.Value != null)
                    {
                        _pendingRetirements.Remove(pair.Key);
                        foreach (var entityId in entry.EntityIds)
                            EntityManager.Instance.FreeEntity(entityId);
                    }
                    else
                    {
                        entry.InProgress = false;
                    }
                }
            }
        }

        private static void Publish(IEnumerable<RetirementNotice> notices)
        {
            foreach (var notice in notices.Where(entry => entry?.Client != null))
                if (notice.Client.State == ClientState.Ingame)
                {
                    notice.Client.CallMethod(notice.LootEntityId, notice.CanLoot);
                    notice.Client.CallMethod(SysEntity.ClientMethodId, notice.Destroy);

                    // The rolled items went with it; the client was given each one.
                    foreach (var itemEntityId in notice.ItemEntityIds)
                        notice.Client.CallMethod(SysEntity.ClientMethodId, new DestroyPhysicalEntityPacket(itemEntityId));
                }
        }

        /// <summary>The rows TakenInfo should mark; the client keys off the ones it is sent.</summary>
        private static List<LootItem> Taken(LootDispenser loot) => loot.LootItems.FindAll(i => i.Taken);

        #region Filchers

        /// <summary>
        /// What a Filcher takes off a corpse: what stacks - ammunition, med kits, the consumables -
        /// that nobody has taken and nobody holds a claim to. Not a squad roll's winnings or a
        /// mission's drop (ReservedFor), which are one player's, nor gear, which stays on the
        /// corpse. The corpse's credits are the killer's at the kill (Loot), so none are left for it.
        /// </summary>
        internal static List<LootItem> Stealable(LootDispenser loot) =>
            loot?.LootItems.FindAll(item => !item.Taken && item.ReservedFor == 0 && item.Item != null && IsStackable(item.Item))
            ?? new List<LootItem>();

        private static bool IsStackable(Item item) =>
            item.ItemTemplate != null && EntityClassManager.Instance.GetClassInfo(item.ItemTemplate.Class)?.ItemClassInfo?.StackSize > 1;

        /// <summary>
        /// A Filcher takes what it may off a corpse (<see cref="Stealable"/>) and carries it
        /// (Creature.CarriedLoot) until it dies, when it is on the Filcher's own corpse with what
        /// it drops (<see cref="Create(Client, Creature, List{Client}, uint, ActorGameplayPolicy)"/>).
        /// The items move whole, rows and all: they were deleted with the corpse's dispenser,
        /// which is what a Filcher left of the loot before - nothing, on its corpse or anywhere.
        ///
        /// Those the corpse was shown to see its loot go: the corpse's window and sparkle lose it,
        /// and the corpse goes as an empty one when nothing is left. They see it on the Filcher
        /// instead: a dispenser attached to it, lootable to their clients so the sparkle shows
        /// (LootDispenser._AttachLootSFX) and on no map's table, so a request to loot it - the
        /// client's auto-loot as they come near - finds nothing. It used to sparkle once with the
        /// take's own effect and go. False when there was nothing to take.
        /// </summary>
        internal bool Steal(MapChannel map, Creature corpse, Creature filcher)
        {
            if (map == null || corpse == null || filcher == null)
                return false;

            RetryPendingRetirements();
            var notices = new List<RetirementNotice>();
            List<Client> viewers;
            List<Client> newViewers;
            LootDispenser carried;

            lock (map.LootSyncRoot)
            {
                if (corpse.CorpseLootEntityId == 0 || !map.LootDispensers.TryGetValue(corpse.CorpseLootEntityId, out var loot) ||
                    !loot.IsLootable || loot.FullyLooted || loot.CurrentLooter != 0)
                    return false;

                var taken = Stealable(loot);

                if (taken.Count == 0)
                    return false;

                viewers = LootersHere(map, loot);

                if (loot.OwnerClient != null && !viewers.Contains(loot.OwnerClient) && map.ClientList.Contains(loot.OwnerClient))
                    viewers.Add(loot.OwnerClient);

                carried = filcher.CarriedLoot ??= new LootDispenser
                {
                    IsLootable = true,
                    AttachedTo = filcher.EntityId,
                    Map = map,
                    UnitOfWorkFactory = loot.UnitOfWorkFactory ?? _gameUnitOfWorkFactory,
                    LootQuality = LootQuality.Junk
                };

                foreach (var item in taken)
                {
                    loot.LootItems.Remove(item);
                    carried.LootItems.Add(item);

                    if (((LootQuality)item.Item.ItemTemplate.QualityId).Rank() > carried.LootQuality.Rank())
                        carried.LootQuality = (LootQuality)item.Item.ItemTemplate.QualityId;
                }

                // The corpse's sparkle is of the best of what is left on it.
                loot.LootQuality = LootQuality.Junk;

                foreach (var item in loot.Remaining().Where(item => item.Item != null))
                    if (((LootQuality)item.Item.ItemTemplate.QualityId).Rank() > loot.LootQuality.Rank())
                        loot.LootQuality = (LootQuality)item.Item.ItemTemplate.QualityId;

                newViewers = viewers.Where(viewer => carried.Looters.Add(viewer.Player.EntityId)).ToList();

                if (!loot.HasLoot)
                    notices.AddRange(Retire(map, loot, true));
                else
                    foreach (var viewer in viewers)
                    {
                        LootInfo(viewer, loot);
                        OverallQuality(viewer, loot);
                        CanLootItems(viewer, loot);
                    }
            }

            Publish(notices);

            foreach (var viewer in newViewers)
                ShowCarried(viewer, carried);

            // One shown it already sees the best of it now.
            foreach (var viewer in viewers.Except(newViewers))
                OverallQuality(viewer, carried);

            return true;
        }

        /// <summary>The carried loot's sparkle on the Filcher, for one client: a dispenser it may not open, of nothing it may take.</summary>
        private static void ShowCarried(Client client, LootDispenser carried)
        {
            if (client?.State != ClientState.Ingame)
                return;

            client.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(carried.EntityId, carried.EntityClassId));
            client.CallMethod(carried.EntityId, new AttachInfoPacket(carried.AttachedTo));
            client.CallMethod(carried.EntityId, new LootInfoPacket(new List<LootItem>()));
            client.CallMethod(carried.EntityId, new OverallQualityPacket(carried.LootQuality));
            client.CallMethod(carried.EntityId, new CanLootItemsPacket(true, new List<LootItem>()));
        }

        /// <summary>The sparkle off the Filcher, for everyone it was shown to.</summary>
        private static void HideCarried(MapChannel map, LootDispenser carried)
        {
            foreach (var client in map?.ClientList.ToArray() ?? Array.Empty<Client>())
                if (client?.Player != null && carried.Looters.Contains(client.Player.EntityId) && client.State == ClientState.Ingame)
                    client.CallMethod(SysEntity.ClientMethodId, new DestroyPhysicalEntityPacket(carried.EntityId));
        }

        /// <summary>
        /// What the creature carried (<see cref="Steal"/>), onto the loot of its corpse: the
        /// owner's, or the squad's, as the creature's own drops are.
        /// </summary>
        private static void TakeOverCarried(Creature creature, LootDispenser loot, Client owner, uint partyId)
        {
            var carried = creature?.CarriedLoot;

            if (carried == null)
                return;

            creature.CarriedLoot = null;
            HideCarried(carried.Map, carried);

            foreach (var item in carried.LootItems.Where(item => !item.Taken && item.Item != null))
            {
                loot.LootItems.Add(new LootItem(item.Item, owner.Player.EntityId, partyId));

                if (((LootQuality)item.Item.ItemTemplate.QualityId).Rank() > loot.LootQuality.Rank())
                    loot.LootQuality = (LootQuality)item.Item.ItemTemplate.QualityId;
            }

            carried.LootItems.Clear();
            EntityManager.Instance.FreeEntity(carried.EntityId);
        }

        /// <summary>
        /// What the creature carried goes with it: a Filcher killed with no player behind the kill,
        /// or leaving the world alive. Its items are deleted as a corpse's unclaimed loot is.
        /// </summary>
        internal void DiscardCarried(MapChannel map, Creature creature)
        {
            var carried = creature?.CarriedLoot;

            if (carried == null)
                return;

            creature.CarriedLoot = null;
            map ??= carried.Map;
            HideCarried(map, carried);

            if (map == null)
                return;

            lock (map.LootSyncRoot)
                Retire(map, carried, false, failedCreation: true);
        }

        #endregion
    }
}
