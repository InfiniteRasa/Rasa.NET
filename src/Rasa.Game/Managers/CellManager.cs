using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;
using System.Runtime.InteropServices;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Models;
    using Packets;
    using Packets.MapChannel.Server;
    using Packets.Protocol;
    using Repositories.UnitOfWork;
    using Structures;

    public class CellManager
    {
        private static CellManager _instance;
        private static readonly object InstanceLock = new object();
        public static readonly float CellSize = 25.6f;
        public static readonly float CellBias = 32768.0f;
        public const int DefaultViewRange = 2, MaxViewRange = 4;

        /// <summary>
        /// How many cells out from a player's own the server shows the world (GameConfig.CellViewRange):
        /// 2 is 5 x 5 cells, at least 51 m each way; 3 is 7 x 7, at least 77 m. A change while the
        /// server runs (a config reload) takes effect on each map's next visibility update
        /// (ApplyViewRange): every matrix knows its own size, so old and new ones mix until then.
        /// </summary>
        public static int ViewRange => _viewRange;

        private static volatile int _viewRange = DefaultViewRange;

        public static void SetViewRange(int range)
        {
            range = Math.Clamp(range, 1, MaxViewRange);
            if (range == _viewRange)
                return;
            Logger.WriteLog(LogType.Initialize, $"Cell view range {_viewRange} -> {range}: {(2 * range + 1)} x {(2 * range + 1)} cells.");
            _viewRange = range;
        }
        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;
        public static CellManager Instance
        {
            get
            {
                // ReSharper disable once InvertIf
                if (_instance == null)
                {
                    lock (InstanceLock)
                    {
                        if (_instance == null)
                            _instance = new CellManager(Server.GameUnitOfWorkFactory);
                    }
                }

                return _instance;
            }
        }

        private CellManager(IGameUnitOfWorkFactory gameUnitOfWorkFactory)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;
        }

        //creature
        public void AddToWorld(MapChannel mapChannel, Creature creature)
        {
            if (creature == null)
                return;
            creature.RuntimeMapChannel = mapChannel;
            // register creature entity
            EntityManager.Instance.RegisterEntity(creature.EntityId, EntityType.Creature);
            EntityManager.Instance.RegisterCreature(creature);

            // calculate initial cell(x, z)
            var cellPosX = (uint)(creature.Position.X / CellSize + CellBias);
            var cellPosZ = (uint)(creature.Position.Z / CellSize + CellBias);

            // create matrix
            var cellMatrix = CreateCellMatrix(mapChannel, cellPosX, cellPosZ);

            // add creature to the cell
            mapChannel.MapCellInfo.Cells[Centre(cellMatrix)].CreatureList.Add(creature);
            // add cellMatrix to creature
            creature.Cells = cellMatrix;

            // notify client's about new creatures
            var ListOfClients = new List<Client>();

            foreach (var cellSeed in cellMatrix)
                foreach (var client in mapChannel.MapCellInfo.Cells[cellSeed].ClientList)
                    ListOfClients.Add(client);

            CreatureManager.Instance.CellIntroduceCreatureToClients(mapChannel, creature, ListOfClients);

            // Rogers's glow (CreatureHalos), once those around have been told he is there.
            CreatureHalos.Put(mapChannel, creature);
        }

        //mapTrigger
        public void AddToWorld(MapChannel mapChannel, MapTrigger trigger)
        {
            if (trigger == null)
                return;

            // calculate initial cell(x, z)
            var cellPosX = (uint)(trigger.Position.X / CellSize + CellBias);
            var cellPosZ = (uint)(trigger.Position.Z / CellSize + CellBias);

            // create matrix
            var cellMatrix = CreateCellMatrix(mapChannel, cellPosX, cellPosZ);

            // add mapTrigger to the cell
            mapChannel.MapCellInfo.Cells[Centre(cellMatrix)].MapTriggers.Add(trigger);
        }

        //mapLink
        public void AddToWorld(MapChannel mapChannel, MapLink link)
        {
            if (link == null)
                return;

            var cellPosX = (uint)(link.Position.X / CellSize + CellBias);
            var cellPosZ = (uint)(link.Position.Z / CellSize + CellBias);

            // The matrix is built so the link's neighbours exist for the players who will look
            // at it from up to ViewRange cells away.
            var cellMatrix = CreateCellMatrix(mapChannel, cellPosX, cellPosZ);

            mapChannel.MapCellInfo.Cells[Centre(cellMatrix)].MapLinks.Add(link);
        }

        public void RemoveFromWorld(MapChannel mapChannel, MapLink link)
        {
            if (link == null)
                return;

            var cellSeed = GetCellSeed(link.Position);

            if (mapChannel.MapCellInfo.Cells.TryGetValue(cellSeed, out var cell))
                cell.MapLinks.Remove(link);
        }

        // Object
        public void AddToWorld(MapChannel mapChannel, DynamicObject dynamicObject)
        {
            if (dynamicObject == null)
                return;
            dynamicObject.RuntimeMapChannel = mapChannel;

            // calculate initial cell(x, z)
            var cellPosX = (uint)(dynamicObject.CellPosition.X / CellSize + CellBias);
            var cellPosZ = (uint)(dynamicObject.CellPosition.Z / CellSize + CellBias);

            // create matrix: before the object is registered, so a place off the grid throws
            // with nothing registered, and not again as a duplicate key on the next try
            var cellMatrix = CreateCellMatrix(mapChannel, cellPosX, cellPosZ);

            // register object entity
            EntityManager.Instance.RegisterEntity(dynamicObject.EntityId, EntityType.Object);
            EntityManager.Instance.RegisterDynamicObject(dynamicObject);

            // add Object to the cell
            mapChannel.MapCellInfo.Cells[Centre(cellMatrix)].DynamicObjectList.Add(dynamicObject);

            // notify client's about new object
            var ListOfClients = new List<Client>();

            foreach (var cellSeed in cellMatrix)
                foreach (var client in mapChannel.MapCellInfo.Cells[cellSeed].ClientList)
                    ListOfClients.Add(client);

            DynamicObjectManager.Instance.CellIntroduceDynamicObjectToClients(dynamicObject, ListOfClients);
        }

        // Player
        public void AddToWorld(Client client)
        {
            if (client.Player?.MapChannel == null ||
                !TryGetCellCoordinates(client.Player.Position, out var CellPosX, out var CellPosZ))
            {
                Logger.WriteLog(LogType.Error, "Cannot add a player without a valid map position.");
                return;
            }
            if (IsInWorld(client))
            {
                UpdateVisibility(client);
                return;
            }

            // create matrix
            var cellMatrix = CreateCellMatrix(client.Player.MapChannel, CellPosX, CellPosZ);

            // add client to the cell
            client.Player.MapChannel.MapCellInfo.Cells[Centre(cellMatrix)].ClientList.Add(client);
            // add cellMatrix to client
            client.Player.Cells = cellMatrix;
            client.Player.RuntimeMapChannel = client.Player.MapChannel;

            // notify client about players, creatures, objects
            var ListOfClients = GetClientsInCells(client.Player.MapChannel, cellMatrix);
            var ListOfCreatures = new List<Creature>();
            var ListOfObjects = new List<DynamicObject>();

            foreach (var cellSeed in cellMatrix)
            {
                foreach (var creature in client.Player.MapChannel.MapCellInfo.Cells[cellSeed].CreatureList)
                    ListOfCreatures.Add(creature);

                foreach (var dinamicObject in client.Player.MapChannel.MapCellInfo.Cells[cellSeed].DynamicObjectList)
                    ListOfObjects.Add(dinamicObject);

            }

            // A player placed before they are in the world sees what is here now, and nothing
            // that comes or goes until they are (CatchUp): remember what that was.
            client.PlacedView = client.State == ClientState.Ingame ? null : new Client.ArrivalView();
            if (client.PlacedView != null)
                foreach (var other in ListOfClients)
                {
                    if (!Detection.IsHiddenFrom(other.Player, client))
                        client.PlacedView.Holds.Add(other);
                    if (!Detection.IsHiddenFrom(client.Player, other))
                        client.PlacedView.HeldBy.Add(other);
                }

            // A squad or team mate who holds the other from across the map has them already (FarAllies).
            ManifestationManager.Instance.CellIntroduceClientToSefl(client);
            ManifestationManager.Instance.CellIntroduceClientToPlayers(client, FarAllies.NotHolding(client, ListOfClients));
            ManifestationManager.Instance.CellIntroducePlayersToClient(client, FarAllies.NotHeldBy(client, ListOfClients));

            CreatureManager.Instance.CellIntroduceCreaturesToClient(client, ListOfCreatures);
            DynamicObjectManager.Instance.CellIntroduceDynamicObjectsToClient(client, ListOfObjects);

            // Last, with the players and the objects there: anyone among them claiming a control point.
            DynamicObjectManager.Instance.ShowClaimsTo(client, ListOfClients);

            // And the squad on other maps, who were given no entity: the id this one is known by.
            PartyManager.Instance.PlacedOnMap(client);
        }

        /// <summary>
        /// A client placed in the cells before it was in the world, now in it (the dropship's
        /// phase 4). Introductions and discards pass over a client that is not Ingame, both ways,
        /// so while it waited:
        ///  - players who came into its cells - another arrival among them, placed while this one
        ///    was not Ingame, or itself not Ingame when this one was placed - were given to
        ///    nobody, and it to none of them;
        ///  - players who left its cells, walking off or leaving the map, stayed on its client,
        ///    frozen, and it on theirs.
        /// Two players landing within a few seconds of each other never saw each other until one
        /// left the other's cells and came back (BR-165). This gives and takes, both ways, what
        /// its placing and the cells since have left out: the players in its cells now against
        /// the ones it was placed among (<see cref="Client.PlacedView"/>). A squad or team mate
        /// is kept or not made again, as on a walk (FarAllies).
        /// </summary>
        internal void CatchUp(Client client)
        {
            var placed = client?.PlacedView;
            if (placed == null)
                return;

            client.PlacedView = null;

            var player = client.Player;
            var map = player?.MapChannel;
            if (map == null || client.State != ClientState.Ingame || player.Disconected || !IsInWorld(client))
                return;

            var here = GetClientsInCells(map, player.Cells, client);
            var hereSet = new HashSet<Client>(here);

            bool OnMap(Client other) =>
                other?.Player != null && other.State == ClientState.Ingame && !other.Player.Disconected &&
                other.Player.MapChannel == map && IsInWorld(other);

            // Its own client: the ones gone, and the ones it never had.
            var stale = placed.Holds.Where(other => other?.Player != null && !hereSet.Contains(other)).ToList();
            var unseen = here.Where(other => !placed.Holds.Contains(other)).ToList();
            ManifestationManager.Instance.CellDiscardPlayersToClient(client, FarAllies.KeptBy(client, stale));
            ManifestationManager.Instance.CellIntroducePlayersToClient(client, FarAllies.NotHeldBy(client, unseen));

            // Theirs: the ones still on the map who walked off with it, and the ones who never had it.
            var walkedOff = placed.HeldBy.Where(other => OnMap(other) && !hereSet.Contains(other)).ToList();
            var unaware = here.Where(other => !placed.HeldBy.Contains(other)).ToList();
            ManifestationManager.Instance.CellDiscardClientToPlayers(client, FarAllies.KeepingFor(client, walkedOff));
            ManifestationManager.Instance.CellIntroduceClientToPlayers(client, FarAllies.NotHolding(client, unaware));

            // Anyone it has just been given claiming a control point, as on placing.
            DynamicObjectManager.Instance.ShowClaimsTo(client, unseen);
        }

        internal bool RemoveCreatureFromWorld(MapChannel mapChannel, Creature creature)
        {
            if (!MapInstanceScope.Contains(mapChannel, creature))
                return false;

            Game.Missions.World.CreatureGameplayRules.ClearRole(creature);
            var isRegistered = EntityManager.Instance.Creatures.TryGetValue(creature.EntityId, out var registered) &&
                registered == creature;
            if (isRegistered)
                foreach (var player in GetClientsInCells(mapChannel, creature.Cells))
                    if (!MissionNpcVisibility.IsScoped(creature) || player.VisibleMissionNpcs.Remove(creature.EntityId))
                        player.CallMethod(SysEntity.ClientMethodId, new DestroyPhysicalEntityPacket(creature.EntityId));
            foreach (var client in mapChannel.ClientList)
                client.VisibleMissionNpcs.Remove(creature.EntityId);
            foreach (var cell in mapChannel.MapCellInfo.Cells.Values)
                cell.CreatureList.RemoveAll(candidate => candidate == creature);
            if (!isRegistered)
                return false;

            LootDispenserManager.Instance.RemoveForCreature(mapChannel, creature);
            LootDispenserManager.Instance.DiscardCarried(mapChannel, creature);

            // Its entries in the per-creature tables keyed by entity id, before the id is freed
            // for the next creature.
            CreatureHabits.Forget(creature);
            WardenBotTurtle.Forget(creature);
            MawLurk.Forget(creature);
            CreatureBuffs.Forget(creature);
            AlternateMesh.Forget(creature);
            EntityManager.Instance.UnRegisterVendorItem(creature.EntityId);

            // A mission's receiver given to clients beyond its cells goes for them too.
            MissionContacts.Removed(mapChannel, creature);

            // Unregister once, whoever was or was not watching.
            EntityManager.Instance.ReleaseEntity(creature.EntityId, EntityType.Creature);
            creature.RuntimeMapChannel = null;

            // A corpse taken away frees its place in the pool's dead count; callers do not.
            if (creature.State == CharacterState.Dead && creature.SpawnPool != null)
                SpawnPoolManager.Instance.DecreaseDeadCreatureCount(creature.SpawnPool);
            return true;
        }

        public void DoWork(MapChannel mapChannel)
        {
            // 1 time per sec, do we need check more often?
            UpdateVisibility(mapChannel);

            // The NPCs missions send a player to speak to, for clients out of their range.
            MissionContacts.Worker(mapChannel, System.Environment.TickCount64);

            // And each player's squad and team mates elsewhere on the map.
            FarAllies.Worker(mapChannel, System.Environment.TickCount64);

            // And the objects that are part of the view, to those within sight of them.
            Landmarks.Worker(mapChannel);
            // mob work

            // events etc...
        }

        public MapCell GetCell(MapChannel mapChannel, uint cellPosX, uint cellPosZ)
        {
            if (cellPosX > ushort.MaxValue || cellPosZ > ushort.MaxValue)
                throw new InvalidDataException("Cell coordinates exceed their 16-bit key fields.");
            var cellSeed = (cellPosX & 0xFFFF) | (cellPosZ << 16);

            if (mapChannel.MapCellInfo.Cells.ContainsKey(cellSeed))
                return mapChannel.MapCellInfo.Cells[cellSeed];
            else
            {
                //create new cell
                var cell = new MapCell
                {
                    CellSeed = cellSeed,
                    CellPosX = cellPosX,
                    CellPosZ = cellPosZ
                };

                // register cell
                mapChannel.MapCellInfo.Cells.Add(cellSeed, cell);

                return cell;
            }
        }

        public void RemoveFromWorld(MapChannel mapChannel, DynamicObject dynObject)
        {
            if (!MapInstanceScope.Contains(mapChannel, dynObject))
                return;

            if (dynObject.LootDispenserEntityId != 0)
                LootDispenserManager.Instance.RemoveForObject(mapChannel, dynObject);

            // unregister object entity
            EntityManager.Instance.UnregisterEntity(dynObject.EntityId);
            EntityManager.Instance.UnregisterDynamicObject(dynObject.EntityId);
            EntityManager.Instance.FreeEntity(dynObject.EntityId);
            dynObject.RuntimeMapChannel = null;

            var cellX = (uint)((dynObject.CellPosition.X / CellSize) + CellBias);
            var cellZ = (uint)((dynObject.CellPosition.Z / CellSize) + CellBias);
            var cellMatrix = CreateCellMatrix(mapChannel, cellX, cellZ);
            var ListOfClients = new List<Client>();

            foreach (var cellSeed in cellMatrix)
                foreach (var client in mapChannel.MapCellInfo.Cells[cellSeed].ClientList)
                    if (DynamicObjectManager.IsShownTo(client, dynObject))
                        ListOfClients.Add(client);

            DynamicObjectManager.Instance.CellDiscardDynamicObjectToClients(dynObject.EntityId, ListOfClients);

            // And off the clients holding it from beyond its cells (Landmarks).
            Landmarks.Removed(dynObject);

            // remove object from cell
            mapChannel.MapCellInfo.Cells[Centre(cellMatrix)].DynamicObjectList.Remove(dynObject);
        }

        public uint GetCellSeed(Vector3 position)
        {
            if (!TryGetCellCoordinates(position, out var cellPosX, out var cellPosZ))
                throw new InvalidDataException("Position cannot be represented by the world cell grid.");
            var cellSeed = (cellPosX & 0xFFFF) | (cellPosZ << 16);

            return cellSeed;
        }

        public void RemoveFromWorld(Client client)
        {
            var mapChannel = client.Player?.MapChannel;
            if (mapChannel == null)
                return;
            DetachClient(mapChannel, client);
        }

        internal void DetachClient(MapChannel map, Client client)
        {
            if (client.Player?.MapChannel == map)
                client.InvalidateMissionSession();
            if (client.MissionConversation?.Map == map)
                client.MissionConversation = null;
            MissionContacts.Forget(client);
            FarAllies.Forget(client);
            Landmarks.Forget(client);
            client.PlacedView = null;
            var memberships = map.MapCellInfo.Cells.Values.Where(cell => cell.ClientList.Contains(client)).ToArray();
            if (memberships.Length == 0)
                return;
            var observers = new HashSet<Client>();
            foreach (var cell in memberships)
            {
                var cells = CreateCellMatrix(map, cell.CellPosX, cell.CellPosZ);
                observers.UnionWith(GetClientsInCells(map, cells, client));
            }
            var notify = observers.ToList();
            ManifestationManager.Instance.CellDiscardClientToPlayers(client, notify);
            if (client.State != ClientState.Disconnected)
                ManifestationManager.Instance.CellDiscardPlayersToClient(client, notify);

            foreach (var cell in memberships)
                cell.ClientList.RemoveAll(player => player == client);
            if (client.Player.MapChannel == map)
            {
                client.Player.Cells = EmptyMatrix();
                client.Player.RuntimeMapChannel = null;
            }
        }

        public void UpdateVisibility(MapChannel mapChannel)
        {
            if (mapChannel.CellViewRange != ViewRange)
                ApplyViewRange(mapChannel);

            foreach (var client in mapChannel.ClientList.ToArray())
                if (client?.Player?.MapChannel == mapChannel)
                    UpdateVisibility(client);
        }

        internal void UpdateVisibility(Client client)
        {
            Game.Missions.Integration.MissionInteractionPolicy.InvalidateIfUnavailable(client);
            var player = client.Player;
            if (player?.MapChannel == null || player.Disconected ||
                client.State == ClientState.Disconnected || client.State == ClientState.Loading)
                return;
            if (!TryGetCellCoordinates(player.Position, out var x, out var z))
            {
                Logger.WriteLog(LogType.Error, $"Cannot update visibility for invalid player position: {player.EntityId}.");
                return;
            }
            if (!IsInWorld(client))
            {
                AddToWorld(client);
                return;
            }

            var map = player.MapChannel;
            var newCenter = (x & 0xFFFF) | (z << 16);
            if (Centre(player.Cells) == newCenter)
            {
                var members = map.MapCellInfo.Cells[newCenter].ClientList;
                if (members.Count(member => member == client) > 1)
                {
                    members.RemoveAll(member => member == client);
                    members.Add(client);
                }
                return;
            }

            ChangeCells(client, CreateCellMatrix(map, x, z));
        }

        /// <summary>
        /// The view range has changed since this map last looked (SetViewRange): each creature's
        /// matrix - who sees it - takes the new size where it stands, and each player's too, with
        /// what comes into or goes out of their sight sent as when they walk. Two players who come
        /// into or go out of each other's sight are sent once, by the first of them.
        /// </summary>
        internal void ApplyViewRange(MapChannel map)
        {
            var range = ViewRange;
            map.CellViewRange = range;

            foreach (var creature in map.MapCellInfo.Cells.Values.SelectMany(cell => cell.CreatureList).Distinct().ToList())
            {
                var centre = Centre(creature.Cells);
                creature.Cells = CreateCellMatrix(map, centre & 0xFFFF, centre >> 16);
            }

            var done = new HashSet<Client>();
            foreach (var client in map.ClientList.ToArray())
            {
                if (client?.Player?.MapChannel != map || !IsInWorld(client))
                    continue;
                var centre = Centre(client.Player.Cells);
                ChangeCells(client, CreateCellMatrix(map, centre & 0xFFFF, centre >> 16), done);
                done.Add(client);
            }
        }

        /// <summary>
        /// Gives the player a new matrix and sends what comes into and goes out of sight with it.
        /// Players in <paramref name="settled"/> have already been sent this player both ways.
        /// </summary>
        private void ChangeCells(Client client, uint[,] next, ISet<Client> settled = null)
        {
            var player = client.Player;
            var map = player.MapChannel;
            var newCenter = Centre(next);
            GetCellMatrixDiff(player.Cells, next, out var added, out var removed);
            var leaving = GetClientsInCells(map, removed, client);
            if (settled != null)
                leaving.RemoveAll(settled.Contains);
            var removedCells = GetCells(map, removed).ToList();
            foreach (var cell in GetCells(map, player.Cells.Cast<uint>()))
                cell.ClientList.RemoveAll(member => member == client);
            map.MapCellInfo.Cells[newCenter].ClientList.Add(client);
            player.Cells = next;

            // A squad or team mate stays on the client, and the client on theirs, as they walk
            // apart: it is what their markers are drawn from (FarAllies).
            ManifestationManager.Instance.CellDiscardClientToPlayers(client, FarAllies.KeepingFor(client, leaving));
            ManifestationManager.Instance.CellDiscardPlayersToClient(client, FarAllies.KeptBy(client, leaving));
            // The NPC a mission sends the player to speak to stays on the client as the player
            // walks away from it: it is what the map marker is drawn from (MissionContacts).
            CreatureManager.Instance.CellDiscardCreaturesToClient(client,
                MissionContacts.Keep(client, removedCells.SelectMany(cell => cell.CreatureList).Distinct().ToList()));
            // As does an object that is part of the view, while the player can see it (Landmarks).
            DynamicObjectManager.Instance.CellDiscardDynamicObjectsToClient(client,
                Landmarks.Keep(client, removedCells.SelectMany(cell => cell.DynamicObjectList).Distinct().ToList()));

            var entering = GetClientsInCells(map, added, client);
            if (settled != null)
                entering.RemoveAll(settled.Contains);
            var addedCells = GetCells(map, added).ToList();
            ManifestationManager.Instance.CellIntroduceClientToPlayers(client, FarAllies.NotHolding(client, entering));
            ManifestationManager.Instance.CellIntroducePlayersToClient(client, FarAllies.NotHeldBy(client, entering));
            CreatureManager.Instance.CellIntroduceCreaturesToClient(client,
                addedCells.SelectMany(cell => cell.CreatureList).Distinct().ToList());
            DynamicObjectManager.Instance.CellIntroduceDynamicObjectsToClient(client,
                addedCells.SelectMany(cell => cell.DynamicObjectList).Distinct().ToList());

            // Last, with the players and the objects there: anyone among them claiming a control point.
            DynamicObjectManager.Instance.ShowClaimsTo(client, entering);
        }

        internal static bool TryGetCellCoordinates(Vector3 position, out uint x, out uint z)
        {
            x = z = 0;
            if (!float.IsFinite(position.X) || !float.IsFinite(position.Y) || !float.IsFinite(position.Z))
                return false;
            var biasedX = position.X / CellSize + CellBias;
            var biasedZ = position.Z / CellSize + CellBias;
            if (biasedX < ViewRange || biasedZ < ViewRange ||
                biasedX >= ushort.MaxValue - ViewRange + 1 ||
                biasedZ >= ushort.MaxValue - ViewRange + 1)
                return false;
            x = (uint)biasedX;
            z = (uint)biasedZ;
            return true;
        }

        internal bool IsInWorld(Client client)
        {
            var player = client.Player;
            return player?.MapChannel != null && player.Cells != null &&
                player.MapChannel.MapCellInfo.Cells.TryGetValue(Centre(player.Cells), out var cell) &&
                cell.ClientList.Contains(client);
        }

        /// <summary>
        /// The clients in the world in the given cells, once each, in the order the cells and
        /// their lists have them; without the excluded one.
        ///
        /// Every broadcast to the players around something starts here. It was a chain of LINQ
        /// over the matrix - each of its 25 seeds boxed on the way through Cast, a set to make the
        /// seeds distinct and another the clients, an iterator for each step - for every move,
        /// shot, hit and effect.
        /// </summary>
        internal List<Client> GetClientsInCells(MapChannel map, uint[,] cells, Client excluded = null)
        {
            Span<uint> seeds = cells.Length <= 64 ? stackalloc uint[cells.Length] : new uint[cells.Length];
            var i = 0;

            foreach (var seed in cells)
                seeds[i++] = seed;

            return CollectClients(map, seeds, excluded);
        }

        private static List<Client> GetClientsInCells(MapChannel map, List<uint> cells, Client excluded) =>
            CollectClients(map, CollectionsMarshal.AsSpan(cells), excluded);

        /// <summary>Which clients have been taken already, in CollectClients; emptied before it returns.</summary>
        [ThreadStatic]
        private static HashSet<Client> _collected;

        private static List<Client> CollectClients(MapChannel map, ReadOnlySpan<uint> seeds, Client excluded)
        {
            var found = new List<Client>();
            var collected = _collected ??= new HashSet<Client>();

            try
            {
                for (var i = 0; i < seeds.Length; i++)
                {
                    // A cell named twice is looked in once.
                    if (seeds.Slice(0, i).Contains(seeds[i]) || !map.MapCellInfo.Cells.TryGetValue(seeds[i], out var cell))
                        continue;

                    foreach (var client in cell.ClientList)
                        if (client != null && client != excluded &&
                            client.State == ClientState.Ingame && client.Player?.MapChannel == map &&
                            !client.Player.Disconected && collected.Add(client))
                            found.Add(client);
                }
            }
            finally
            {
                collected.Clear();
            }

            return found;
        }

        private static IEnumerable<MapCell> GetCells(MapChannel map, IEnumerable<uint> seeds)
        {
            foreach (var seed in seeds.Distinct())
                if (map.MapCellInfo.Cells.TryGetValue(seed, out var cell))
                    yield return cell;
        }

        public void GetCellMatrixDiff(uint[,] oldCellMatrix, uint[,] newCellMatrix, out List<uint> needUpdate, out List<uint> needDelete)
        {
            var oldCells = new List<uint>();
            var newCells = new List<uint>();

            // find all cells that need to be removed
            foreach (var oldCell in oldCellMatrix)
            {
                var found = false;

                foreach (var newCell in newCellMatrix)
                    if (newCell == oldCell)
                    {
                        found = true;
                        break;
                    }

                if (!found)
                    oldCells.Add(oldCell);
            }

            // find all cells that need to be added
            foreach (var newCell in newCellMatrix)
            {
                var found = false;

                foreach (var oldCell in oldCellMatrix)
                    if (oldCell == newCell)
                    {
                        found = true;
                        break;
                    }

                if (!found)
                    newCells.Add(newCell);
            }

            needDelete = oldCells;
            needUpdate = newCells;
        }

        /// <summary>
        /// The cells a player sees, and an entity is seen from, around the one at (cellPosX, cellPosZ):
        /// ViewRange cells out on each side, the actor's own in the middle (Centre).
        /// </summary>
        public uint[,] CreateCellMatrix(MapChannel mapChannel, uint cellPosX, uint cellPosZ)
        {
            var range = ViewRange;
            var size = 2 * range + 1;
            var cellMatrix = new uint[size, size];

            for (var i = 0; i < size; i++)
                for (var j = 0; j < size; j++)
                    cellMatrix[i, j] = GetCell(mapChannel, (uint)(cellPosX + i - range), (uint)(cellPosZ + j - range)).CellSeed;

            return cellMatrix;
        }

        /// <summary>A matrix of ViewRange's size with no cells in it yet: a player not in the world.</summary>
        public static uint[,] EmptyMatrix() => new uint[2 * ViewRange + 1, 2 * ViewRange + 1];

        /// <summary>The middle cell of a matrix from CreateCellMatrix: the one the actor stands in.</summary>
        public static uint Centre(uint[,] cells) => cells[cells.GetLength(0) / 2, cells.GetLength(1) / 2];

        #region SendPackets
        /// <summary>
        /// A creature's movement, to everyone who can see it: the clients in the cells of the
        /// creature's own matrix - the one it is registered under, and so the one its visibility
        /// to each client was decided by.
        ///
        /// This and <see cref="CellCallMethod(Creature, PythonPacket)"/> used to build a fresh
        /// matrix from the creature's position on every call: 25 GetCells, two dictionary lookups
        /// each, and a new cell created for any of them the map had not got - for every moving
        /// creature on every think, and every creature action. That was most of what made the
        /// cell table grow toward every cell ever within two of a creature. The stored matrix is
        /// the one the introductions used, so it is also the right set of clients: one computed
        /// from a position that had just crossed a boundary named clients who had never been
        /// told the creature existed, and missed some who had.
        /// </summary>
        internal void CellMoveObject(Creature creature, Movement movementData)
        {
            var mapChannel = creature?.RuntimeMapChannel;
            if (mapChannel == null)
                return;

            // One message for everyone it goes to, encoded once (IBroadcastMessage).
            var move = new MoveObjectMessage(creature.EntityId, movementData);

            foreach (var cell in CellsIn(mapChannel, creature.Cells))
                foreach (var client in cell.ClientList)
                    if (MissionNpcVisibility.IsShownTo(client, creature) && !HiddenCreatures.IsHiddenFrom(creature, client))
                        client.MoveObject(move);

            // And the clients a mission has given this NPC to from across the map.
            if (creature.Npc != null)
                MissionContacts.Relay(mapChannel, creature, move);
        }

        /// <summary>The clients that have been given an object: those in the cells around where it stands.</summary>
        internal List<Client> ClientsSeeing(MapChannel mapChannel, DynamicObject obj)
        {
            if (mapChannel == null || obj == null || !TryGetCellCoordinates(obj.CellPosition, out var cellPosX, out var cellPosZ))
                return new List<Client>();

            return GetClientsInCells(mapChannel, CreateCellMatrix(mapChannel, cellPosX, cellPosZ))
                .Where(client => DynamicObjectManager.IsShownTo(client, obj)).ToList();
        }

        internal void CellCallMethod(DynamicObject obj, PythonPacket packet)
        {
            var mapChannel = obj?.RuntimeMapChannel;
            if (mapChannel == null)
                return;
            CellCallMethod(mapChannel, obj, packet);
        }

        internal void CellCallMethod(MapChannel mapChannel, DynamicObject obj, PythonPacket packet)
        {
            if (!TryGetCellCoordinates(obj.CellPosition, out var cellPosX, out var cellPosZ))
                throw new InvalidDataException("Dynamic object position is outside the cell grid.");
            var cellMatrix = CreateCellMatrix(mapChannel, cellPosX, cellPosZ);

            foreach (var client in GetClientsInCells(mapChannel, cellMatrix))
                if (DynamicObjectManager.IsShownTo(client, obj))
                    client.CallMethod(obj.EntityId, packet);

            // And whoever holds it from beyond its cells (Landmarks).
            Landmarks.Relay(obj, packet);
        }

        /// <summary>
        /// A method call on an entity the server does not hold - one the client builds itself from
        /// the .map (a teleporter, a switch) - to everyone in range of where it stands.
        /// </summary>
        internal void CellCallMethod(MapChannel mapChannel, Vector3 position, ulong entityId, PythonPacket packet)
        {
            if (mapChannel == null)
                return;

            var cellPosX = (uint)(position.X / CellSize + CellBias);
            var cellPosZ = (uint)(position.Z / CellSize + CellBias);

            foreach (var cell in CellsIn(mapChannel, CreateCellMatrix(mapChannel, cellPosX, cellPosZ)))
                foreach (var client in cell.ClientList)
                    client.CallMethod(entityId, packet);
        }

        /// <summary>A method call on a creature, to everyone who can see it; see <see cref="CellMoveObject(Creature, Movement)"/> for which cells.</summary>
        internal void CellCallMethod(Creature creature, PythonPacket packet)
        {
            var mapChannel = creature?.RuntimeMapChannel;
            if (mapChannel == null)
                return;

            foreach (var cell in CellsIn(mapChannel, creature.Cells))
                foreach (var client in cell.ClientList)
                    if (MissionNpcVisibility.IsShownTo(client, creature) && !HiddenCreatures.IsHiddenFrom(creature, client))
                        client.CallMethod(creature.EntityId, packet);
        }

        internal void CellCallMethod(MapChannel mapChannel, Actor origin, PythonPacket packet)
        {
            foreach (var client in GetClientsInCells(mapChannel, origin.Cells))
                if (origin is not Creature creature || MissionNpcVisibility.IsShownTo(client, creature) && !HiddenCreatures.IsHiddenFrom(creature, client))
                    client.CallMethod(origin.EntityId, packet);

            // A player's squad and team mates who hold them from across the map (FarAllies).
            FarAllies.Relay(origin, packet);
        }

        /// <summary>
        /// The cells of <paramref name="mapChannel"/> that a stored cell matrix names, skipping
        /// any this map does not have.
        ///
        /// A matrix belongs to the map it was built for, but an actor's outlives that: nothing
        /// clears it when they leave a map, and it is five by five zeroes until they first enter
        /// one. Indexing a map's cell table with one straight - which is what every broadcast
        /// over a stored matrix used to do - throws KeyNotFoundException whenever the two do not
        /// belong together. On the world loop that costs the rest of the tick, and for something
        /// re-run every tick it costs every tick after it as well.
        ///
        /// A cell the matrix names that this map has not got is simply nobody to send to, so it
        /// is skipped rather than being an error.
        /// </summary>
        internal static IEnumerable<MapCell> CellsIn(MapChannel mapChannel, uint[,] cellMatrix)
        {
            if (mapChannel == null || cellMatrix == null)
                yield break;

            foreach (var cellSeed in cellMatrix)
                if (mapChannel.MapCellInfo.Cells.TryGetValue(cellSeed, out var cell))
                    yield return cell;
        }
        #endregion
    }
}
