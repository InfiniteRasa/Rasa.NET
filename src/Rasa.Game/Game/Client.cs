using System;
using System.Buffers;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Data.Common;
using System.IO;
using System.Net.Sockets;
using System.Text;
using System.Threading;
using Microsoft.EntityFrameworkCore;

namespace Rasa.Game
{
    using Cryptography;
    using Data;
    using Handlers;
    using Managers;
    using Missions.Integration;
    using Missions.Protocol;
    using Memory;
    using Models;
    using Networking;
    using Packets;
    using Packets.Protocol;
    using Rasa.Packets.Communicator.Both;
    using Repositories.Char;
    using Repositories.UnitOfWork;
    using Structures;
    using Structures.Char;
    using System.Net.Mail;
    using System.Numerics;

    public class Client
    {
        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;

        public const int LengthSize = 2;

        public Server Server { get; private set; }
        public LengthedSocket Socket { get; private set; }
        public ClientCryptData Data { get; private set; }
        public GameAccountEntry AccountEntry { get; private set; }

        /// <summary>
        /// Unique identifier for this accepted game connection. A new Client instance is
        /// created for every connection, so this stays stable for the lifetime of the
        /// connection and changes when the player reconnects.
        /// </summary>
        public Guid ConnectionId { get; } = Guid.NewGuid();

        public uint LoadingMap { get; set; }

        /// <summary>
        /// A Wonkavate has gone to this client and the MapLoaded that answers it has not come
        /// back. The client sends MapLoaded once per load, when its loading screen ends
        /// (wonkavator.py HandleLoadingScreenEnd), so each Wonkavate allows exactly one. Set by
        /// everything that sends one - PassClientToMapInstance, ChangeMap, a departing dropship -
        /// and cleared by MapChannelManager.MapLoaded.
        /// </summary>
        internal bool AwaitingMapLoaded { get; set; }

        /// <summary>
        /// The player has been put on a map and what its missions make of that is still to be
        /// done: the client came by a map change and is Teleporting until the arrival is over
        /// (ManifestationManager.AssignPlayer sets it, FinishArrival answers it).
        /// </summary>
        internal bool MissionArrivalPending { get; set; }

        /// <summary>
        /// EnableDevCommands has gone to this connection. What it switches on lives in the client
        /// process, which a map change or a trip to the character screen does not restart, so it
        /// is sent once; see MapChannelManager.MapLoaded.
        /// </summary>
        internal bool DevCommandsSent { get; set; }

        private ClientState _state;
        public ClientState State
        {
            get => _state;
            set
            {
                if (value != ClientState.Ingame)
                    InvalidateMissionSession();

                // A new screen starts a new wait: what was done before it does not count against it.
                if (value != _state)
                    LastActionTick = Environment.TickCount64;

                _state = value;
            }
        }

        /// <summary>
        /// Environment.TickCount64 of the player's last call - anything but the client's own
        /// keep-alives (ManifestationManager.IsAutomatic) - or of the last change of
        /// <see cref="State"/>, whichever was later. A connection at login or character
        /// selection that has done nothing for Server.CharacterSelectionTimeout is closed.
        /// </summary>
        internal long LastActionTick { get; set; } = Environment.TickCount64;
        private Manifestation _player = new();
        public Manifestation Player
        {
            get => _player;
            set
            {
                if (!ReferenceEquals(_player, value))
                    InvalidateMissionSession();
                _player = value;
            }
        }
        private Movement _movement;

        /// <summary>
        /// The last Move this client sent, or - before it has sent one, which is every player
        /// who has not moved since entering the world - where the server has them, facing the
        /// way the server has them facing. It used to be null until the first Move, and summons,
        /// Self Destruct's and Stealth's return, and several GM commands read its view direction
        /// straight off it and disconnected the player.
        /// </summary>
        public Movement Movement
        {
            get => _movement ?? new Movement(Player?.Position ?? Vector3.Zero, new Vector2((float)(Player?.Rotation ?? 0), 0));
            set => _movement = value;
        }
        public uint[] SendSequence { get; } = new uint[256];
        public uint[] ReceiveSequence { get; } = new uint[256];
        public List<UserOptions> UserOptions = new();
        internal MissionAreaService MissionAreaService { get; set; } = MissionAreaService.Instance;
        internal CharacterFlagProjection FlagProjection { get; } = new();

        private readonly object _clientLock = new();
        internal object SyncRoot => _clientLock;
        /// <summary>The instance picker this client has open, if any (MapChannelManager.Instances).</summary>
        internal InstanceChoice PendingInstanceChoice { get; set; }

        /// <summary>Said to the player once they have arrived in the world: set where a login is placed (MapChannelManager.PlaceLogin).</summary>
        internal string ArrivalNotice { get; set; }

        private PlayerTransfer _pendingTransfer;
        internal PlayerTransfer PendingTransfer
        {
            get => _pendingTransfer;
            set
            {
                if (value != null)
                    InvalidateMissionSession();
                _pendingTransfer = value;
            }
        }
        internal MissionConversationSession MissionConversation { get; set; }

        /// <summary>
        /// The creatures this client has been given from beyond its player's cells: the NPCs
        /// their finished missions are handed in to and their objectives are talked through
        /// with, so that the map and the radar can show them (Managers.MissionContacts). By entity id; emptied when the player leaves the map.
        /// </summary>
        internal HashSet<ulong> VisibleMissionNpcs { get; } = new();

        internal HashSet<ulong> FarContacts { get; } = new HashSet<ulong>();

        /// <summary>Environment.TickCount64 at which <see cref="FarContacts"/> is next checked without a mission event asking.</summary>
        internal long NextContactSync { get; set; }

        /// <summary>
        /// The players this client has been given from beyond its player's cells: the members of
        /// their squad, and of their team in a battleground's match, elsewhere on the map, so
        /// that the map and the radar can show them (Managers.FarAllies).
        /// </summary>
        internal HashSet<Client> FarAllies { get; } = new HashSet<Client>();

        /// <summary>
        /// Placed in the cells before it was in the world - a dropship arrival, Teleporting until
        /// the ship sets it down: who it was given then, and who was given it. The cells pass a
        /// client that is not Ingame over, both ways, until <see cref="Managers.CellManager.CatchUp"/>
        /// brings it in line. Null for a client placed in the world.
        /// </summary>
        internal ArrivalView PlacedView { get; set; }

        internal sealed class ArrivalView
        {
            /// <summary>The players its client was given.</summary>
            public HashSet<Client> Holds { get; } = new HashSet<Client>();

            /// <summary>The players whose clients were given it.</summary>
            public HashSet<Client> HeldBy { get; } = new HashSet<Client>();
        }

        /// <summary>Environment.TickCount64 at which <see cref="FarAllies"/> is next brought up to date.</summary>
        internal long NextAllySync { get; set; }

        /// <summary>
        /// The usable objects in this client's cells it has been told are mission activated for
        /// its player - the ones that sparkle (Managers.MissionObjects). By entity id.
        /// </summary>
        internal HashSet<ulong> MissionObjects { get; } = new HashSet<ulong>();

        /// <summary>
        /// The locked objects this client has been told are open for its player, by a mission
        /// they have completed (Managers.MissionLocks). By entity id.
        /// </summary>
        internal HashSet<ulong> MissionLocks { get; } = new HashSet<ulong>();

        /// <summary>Whether this connection has been sent the message of the day (Managers.MessageOfTheDay).</summary>
        internal bool MotdSent { get; set; }

        /// <summary>
        /// The clan feud challenges put to this connection's player since they last entered the
        /// world, by wargame id (Managers.ClanFeuds.Invite); cleared as they leave it
        /// (ClanFeuds.PlayerLeftWorld).
        /// </summary>
        internal HashSet<uint> FeudChallengesShown { get; } = new HashSet<uint>();

        /// <summary>
        /// Whether the account's friends have been told this character is in the world
        /// (FriendLoggedIn), from entering it until leaving it. While it is set, arriving on a
        /// map sends them FriendStatusUpdate instead (CommunicatorManager.PlayerEnterMap).
        /// </summary>
        internal bool FriendsToldOnline { get; set; }

        /// <summary>Set by a game master's kick: the character leaves at once, fight or not (CombatLogout).</summary>
        internal bool SkipCombatLinger { get; set; }
        internal Guid MissionSessionId { get; private set; } = Guid.NewGuid();
        internal void InvalidateMissionSession()
        {
            MissionConversation = null;
            MissionSessionId = Guid.NewGuid();
        }

        private readonly ClientPacketHandler _handler;
        private readonly PacketQueue _packetQueue = new();
        private readonly bool[] _receivedSequence = new bool[256];

        // Inbound byte stream. Owned exclusively by the MainLoop thread: it is only ever
        // touched from Update()/TryDecodeNextPacket() and (after disconnect) Close().
        private readonly NonContiguousMemoryStream _incomingDataQueue = new();

        // Hand-off from socket completion threads to the MainLoop. OnReceive() runs on an
        // IOCP thread and must not mutate _incomingDataQueue (its backing List<> is not
        // thread-safe; the MainLoop enumerates and RemoveRange()s it while decoding). It
        // rents a pooled array, copies the chunk in, and enqueues it here; Update() drains
        // the queue into the stream on the MainLoop. Receives are serialized per socket,
        // so there is exactly one producer per client and byte order is preserved.
        private readonly ConcurrentQueue<(byte[] Buffer, int Length)> _pendingChunks = new();
        private readonly object _pendingChunksLock = new();

        // Bytes enqueued but not yet drained. Bounded so a client that floods faster than
        // the MainLoop consumes cannot grow memory without limit. Legitimate traffic is a
        // few KB/s and a single frame is capped at 8 KB by LengthedSocket, so this only
        // trips on a misbehaving client or a MainLoop stalled for many seconds.
        private int _pendingBytes;
        private const int MaxPendingBytes = 512 * 1024;

        /// <summary>
        /// Packets handled for this connection in one tick. The rest wait in the inbound stream
        /// for the next one, so a client that sends faster than this falls behind and, once that
        /// backlog passes MaxPendingBytes, is disconnected. The real client sends a handful of
        /// packets a tick - movement at most every one - so this is far above anything it does.
        /// </summary>
        internal const int MaxPacketsPerTick = 64;


        private static PacketRouter<ClientPacketHandler, GameOpcode> PacketRouter { get; } = new PacketRouter<ClientPacketHandler, GameOpcode>();

        public static Type GetPacketType(GameOpcode opcode)
        {
            return PacketRouter.GetPacketType(opcode);
        }

        public Client(
            IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            ClientPacketHandler handler)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;

            _handler = handler;
            _handler.RegisterClient(this);
        }

        /// <summary>When this connection finished the key exchange; it has a short while to log in.</summary>
        internal DateTime ConnectedTime { get; private set; }

        public void RegisterAtServer(Server server, LengthedSocket socket, ClientCryptData cryptData)
        {
            ConnectedTime = DateTime.UtcNow;
            Socket = socket;
            Data = cryptData;
            Server = server;

            State = ClientState.Connected;

            Socket.OnError += OnError;
            Socket.OnDrop += OnDrop;
            Socket.OnReceive += OnReceive;
            Socket.OnEncrypt += OnEncrypt;
            Socket.OnDecrypt += OnDecrypt;

            Socket.ReceiveAsync();

            for (var i = 0; i < 256; ++i)
                SendSequence[i] = 1;

            Logger.WriteLog(LogType.Network, "*** Client connected from {0}", Socket.RemoteAddress);
        }

        /// <summary>Reads the client's input, then sends what is queued for it.</summary>
        public void Update(long delta)
        {
            if (ReadInput(delta))
                SendQueued();
        }

        /// <summary>
        /// Handles what the client has sent since the last tick. False when that closed the
        /// connection, and there is nothing to send it.
        ///
        /// The main loop reads every client's input before it sends anyone anything
        /// (Server.ServiceClients). One pass that read a client and then sent its queue
        /// sent it before the clients after it in the list had been read: whatever those did to
        /// it - a move, a shot, a hit, a chat line - waited for the next tick, 100 ms, every
        /// time, for every pair of players one way round.
        /// </summary>
        internal bool ReadInput(long delta)
        {
            // Nothing in this method may throw: it is driven by the single MainLoop thread that
            // services every client and every manager. An escaping exception takes the whole
            // world down, not just this connection.
            try
            {
                DrainPendingChunks();

                // A backlog this client has built up faster than MaxPacketsPerTick lets it be read.
                if (_incomingDataQueue.Length > MaxPendingBytes)
                {
                    Logger.WriteLog(LogType.Security, $"Client {Socket.RemoteAddress} has {_incomingDataQueue.Length} bytes of unread input (limit {MaxPendingBytes}), disconnecting.");
                    Close();
                    return false;
                }

                var closed = false;

                ReadIncomingPackets(protocolPacket =>
                {
                    try
                    {
                        HandleProtocolPacket(protocolPacket);
                        return true;
                    }
                    catch (InvalidClientMessageException)
                    {
                        Close();
                    }
                    catch (Exception e)
                    {
                        Logger.WriteLog(LogType.Error, $"Error handling {protocolPacket.Type} from {Socket.RemoteAddress}, disconnecting client: {e}");
                        Close();
                    }

                    closed = true;
                    return false;
                });

                if (closed)
                    return false;
            }
            catch (Exception e)
            {
                // Decoding can throw (a desynced or malformed stream), which the handler's own
                // try above never sees.
                Logger.WriteLog(LogType.Error, $"Error decoding packet stream from {Socket.RemoteAddress}, disconnecting client: {e}");
                Close();
                return false;
            }

            return true;
        }

        /// <summary>Everything queued for the client, to its socket. Like ReadInput, it does not throw.</summary>
        internal void SendQueued()
        {
            try
            {
                IBasePacket packet;

                // Everything queued for this client this tick goes to the socket in one call,
                // which packs the frames into as few pooled blocks as they fit in and sends each
                // block once (LengthedSocket.Send). They used to go one Send apiece: a block and a
                // trip into the socket layer for every relayed move, shot and hit.
                _outgoingBatch.Clear();

                while ((packet = _packetQueue.PopOutgoing()) != null)
                    if (Stamp(packet) is { } stamped)
                        _outgoingBatch.Add(stamped);

                if (_outgoingBatch.Count > 0)
                    Socket.Send(_outgoingBatch);

                _outgoingBatch.Clear();
            }
            catch (Exception e)
            {
                Logger.WriteLog(LogType.Error, $"Error sending queued packets to {Socket.RemoteAddress}, disconnecting client: {e}");
                Close();
            }
        }

        public void Close(bool sendPacket = true)
        {
            if (State == ClientState.Disconnected)
                return;

            lock (_clientLock)
            {
                if (State == ClientState.Disconnected)
                    return;

                Logger.WriteLog(LogType.Network, "*** Client disconnected! Ip: {0}", Socket.RemoteAddress);

                var stateBefore = State;

                State = ClientState.Disconnected;

                Socket.Close();

                Server?.Disconnect(this);

                // A dropped connection (Alt+F4, crash, network loss) never runs the /logout
                // flow, and that flow was the only thing that set RemoveFromMap - so the
                // character stayed in its map cell as a frozen copy, visible to everyone
                // including the same player on their next login. Flag it for the
                // MapChannelWorker instead of calling RemovePlayer here: Close() is also
                // reached from socket completion threads, and RemovePlayer walks the cell
                // and entity tables the MainLoop owns. Disconected goes first so the
                // worker skips handing a dead socket back to character selection, and so
                // the visibility and trigger passes stop treating the player as present.
                RestoreTransferOrigin();
                if (Player != null && Player.MapChannel != null)
                {
                    // Dropped mid-fight: the character stays in it a while (CombatLogout). Worked
                    // out before RemoveFromMap is set, which is also the Logout button's mark.
                    // Not while the server is shutting down: everyone goes, saved.
                    var lingerUntil = Server?.IsShuttingDown == true || SkipCombatLinger
                        ? 0
                        : CombatLogout.LingerUntil(Player, stateBefore, Environment.TickCount64);

                    Player.LingerUntil = lingerUntil;
                    Player.Disconected = true;
                    Player.RemoveFromMap = true;

                    if (lingerUntil != 0)
                        Logger.WriteLog(LogType.Network,
                            $"{Player.FamilyName} dropped in combat; the character stays in the world for {lingerUntil - Environment.TickCount64} ms.");
                }

                DiscardPendingChunks();

                try
                {
                    SaveCharacterOnDisconnect();
                }
                catch (Exception e)
                {
                    // Close() is reached from socket completion threads (OnError) as well as
                    // from the MainLoop. A throw here used to terminate the process on every
                    // disconnect that happened before a character was loaded.
                    Logger.WriteLog(LogType.Error, $"Failed to save character on disconnect: {e}");
                }
            }
        }

        public void CallMethod(ulong entityId, PythonPacket packet)
        {
            SendMessage(packet.MessageFor(entityId));
        }

        public void CallMethod(SysEntity entityId, PythonPacket packet)
        {
            SendMessage(packet.MessageFor((ulong)entityId));
        }

        internal void MoveObject(ulong entityId, Movement movement)
        {
            SendMessage(new MoveObjectMessage(entityId, movement), false, 1);
        }

        /// <summary>A move that goes to several clients, on the movement channel.</summary>
        internal void MoveObject(MoveObjectMessage move)
        {
            SendMessage(move, false, 1);
        }

        // Cell Domain
        public void CellCallMethod(Client client, ulong entityId, PythonPacket packet)
        {
           var clientList = new List<Client>();

            foreach (var cellSeed in client.Player.Cells)
                if (client.Player.MapChannel.MapCellInfo.Cells.TryGetValue(cellSeed, out var cell))
                    clientList.AddRange(cell.ClientList);

            foreach (var tempClient in clientList)
                tempClient.CallMethod(entityId, packet);

            // And whoever holds the player from afar (FarAllies), when it is the player's own.
            if (entityId == client.Player.EntityId)
                Managers.FarAllies.Relay(client.Player, packet);
        }

        // Cell Domain ignore self
        public void CellIgnoreSelfCallMethod(Client client, PythonPacket packet)
        {
            var clientList = new List<Client>();

            foreach (var cellSeed in client.Player.Cells)
                if (client.Player.MapChannel.MapCellInfo.Cells.TryGetValue(cellSeed, out var cell))
                    clientList.AddRange(cell.ClientList);

            foreach (var tempClient in clientList)
            {
                if (tempClient == client)
                    continue;

                tempClient.CallMethod(client.Player.EntityId, packet);
            }

            Managers.FarAllies.Relay(client.Player, packet);
        }

        // Cell send movement
        internal void CellMoveObject(Client client, MoveObjectMessage moveObjectMessage, bool ignoreSelf)
        {
            foreach (var tempClient in CellManager.Instance.GetClientsInCells(client.Player.MapChannel,
                         client.Player.Cells, ignoreSelf ? client : null))
                tempClient.SendMessage(moveObjectMessage, false, 1);

            // The squad and team mates who hold the player from across the map: their marker moves.
            Managers.FarAllies.Relay(client, moveObjectMessage);
        }

        public void SendMessage(IClientMessage message, bool compress = false, byte channel = 0, bool delay = true)
        {
            // Counted, so a message handed to more than one client is encoded once for them all.
            if (message is IBroadcastMessage broadcast)
                broadcast.AddRecipient();

            var protocolPacket = new ProtocolPacket(message, message.Type, compress, channel);

            if (!delay)
                SendPacket(protocolPacket);
            else
                _packetQueue.EnqueueOutgoing(protocolPacket);
        }

        internal IBasePacket DequeueOutgoingPacket()
        {
            return _packetQueue.PopOutgoing();
        }

        public void SendPacket(IBasePacket packet)
        {
            var pPacket = Stamp(packet);

            if (pPacket != null)
                Socket.Send(pPacket);
        }

        /// <summary>The outgoing queue's contents for one flush; the main loop's alone, reused each tick.</summary>
        private readonly List<IBasePacket> _outgoingBatch = new();

        /// <summary>
        /// Gives a packet its channel's next sequence number, in the order it is handed to the
        /// socket - which is the order the client will read them in. Null, logged, for anything
        /// that is not a ProtocolPacket.
        /// </summary>
        private ProtocolPacket Stamp(IBasePacket packet)
        {
            if (!(packet is ProtocolPacket pPacket))
            {
                Logger.WriteLog(LogType.Error, $"SendPacket() called with a non-ProtocolPacket ({packet?.GetType().Name ?? "null"}), dropping it.");
                return null;
            }

            if (pPacket.Channel != 0)
                pPacket.SequenceNumber = SendSequence[pPacket.Channel]++;

            return pPacket;
        }

        private void HandleProtocolPacket(ProtocolPacket protocolPacket)
        {
            switch (protocolPacket.Type)
            {
                case ClientMessageOpcode.Login:
                    // Once per connection, as its first message. Nothing checked this: a second
                    // Login from a connection already at the character screen or in the world ran
                    // the whole login again - a new account entry and character selection - over a
                    // manifestation still registered and standing in its map's cells, and the
                    // already-logged-in check only looks at other connections. The client sends it
                    // once, straight after the key exchange, so anything else is not the client.
                    if (State != ClientState.Connected)
                    {
                        Logger.WriteLog(LogType.Security,
                            $"Client {Socket.RemoteAddress} (account {AccountEntry?.Id}) sent a second Login in state {State}; disconnecting.");
                        Close();
                        return;
                    }

                    var loginMsg = GetMessageAs<LoginMessage>(protocolPacket);

                    if (loginMsg.Version.Length != 8 || loginMsg.Version != "1.16.5.0")
                    {
                        Logger.WriteLog(LogType.Error, $"Client version mismatch: Server: 1.16.5.0 | Client: {loginMsg.Version}");

                        SendMessage(new LoginResponseMessage
                        {
                            ErrorCode = LoginErrorCodes.VersionMismatch,
                            Subtype = LoginResponseMessageSubtype.Failed
                        }, delay: false);

                        LoginFailed();
                        return;
                    }

                    var loginEntry = Server.AuthenticateClient(this, loginMsg.AccountId, loginMsg.OneTimeKey);
                    if (loginEntry == null)
                    {
                        Logger.WriteLog(LogType.Error, "Client with ip: {0} tried to log in with invalid session data! User Id: {1} | OneTimeKey: {2}", Socket.RemoteAddress, loginMsg.AccountId, loginMsg.OneTimeKey);

                        SendMessage(new LoginResponseMessage
                        {
                            ErrorCode = LoginErrorCodes.AuthenticationFailed,
                            Subtype = LoginResponseMessageSubtype.Failed
                        }, delay: false);

                        LoginFailed();
                        return;
                    }

                    using (var unitOfWork = _gameUnitOfWorkFactory.CreateChar())
                    {
                        // A new account is created at level 0, an ordinary player. Logging in used
                        // to set every account to level 1, which made the GM check in front of the
                        // dot commands true for everyone who could reach it. Levels are handed out
                        // from the Game console now: gm <familyName> <level>.
                        unitOfWork.GameAccounts.CreateOrUpdate(loginEntry.Id, loginEntry.Name, loginEntry.Email);

                        if (Server.IsBanned(loginMsg.AccountId))
                        {
                            Logger.WriteLog(LogType.Error, "Client with ip: {0} tried to log in while the account is banned! User Id: {1}", Socket.RemoteAddress, loginMsg.AccountId);

                            foreach (var refusal in BannedLoginRefusal())
                                SendMessage(refusal, delay: false);

                            LoginFailed();
                            return;
                        }

                        // Any earlier connection of this account is closed here, the newest one
                        // winning. Refused only while a character of the account is still in the
                        // world, which lasts until the map worker has taken it out; see
                        // Server.TakeOverSessions.
                        if (!Server.TakeOverSessions(this, loginMsg.AccountId))
                        {
                            Logger.WriteLog(LogType.Network, $"Account {loginMsg.AccountId} logged in from {Socket.RemoteAddress} while a character of it was still leaving the world; refused this time.");

                            SendMessage(new LoginResponseMessage
                            {
                                ErrorCode = LoginErrorCodes.AlreadyLoggedIn,
                                Subtype = LoginResponseMessageSubtype.Failed
                            }, delay: false);

                            LoginFailed();
                            return;
                        }

                        LoadGameAccountEntry(unitOfWork, loginEntry.Id);

                        unitOfWork.GameAccounts.UpdateLoginData(loginEntry.Id, Socket.RemoteAddress);
                        unitOfWork.Complete();
                    }

                    SendMessage(new LoginResponseMessage
                    {
                        AccountId = loginMsg.AccountId,
                        Subtype = LoginResponseMessageSubtype.Success
                    });

                    State = ClientState.LoggedIn;

                    CharacterManager.Instance.StartCharacterSelection(this);
                    break;

                case ClientMessageOpcode.Move:
                    // Every accepted Move is a visibility pass and a broadcast to the cell;
                    // dropped ones are not applied and not corrected, so a client a little over
                    // the rate loses nothing it would not send again a moment later.
                    if (!WithinRate(MoveLimit, "Move"))
                        return;

                    var moveMessage = GetMessageAs<MoveMessage>(protocolPacket);
                    HandleMovement(moveMessage.Movement, moveMessage);
                    break;

                case ClientMessageOpcode.CallServerMethod:
                    var csmPacket = GetMessageAs<CallServerMethodMessage>(protocolPacket);

                    if (!csmPacket.ReadPacket())
                    {
                        Close(true);
                        return;
                    }

                    // Nothing that acts on the world runs for a connection that is not in it.
                    if (!IsExpected(csmPacket.MethodId, csmPacket.Packet))
                        return;

                    // Methods whose every call goes out to everyone nearby, at the rate a person
                    // could use them.
                    if (!WithinRate(csmPacket.MethodId))
                        return;

                    // MethodId, not Packet.Opcode: an opcode with no handler leaves Packet null.
                    ManifestationManager.Instance.NotifyPlayerActivity(this, csmPacket.MethodId);

                    if (!ManifestationManager.IsAutomatic(csmPacket.MethodId))
                        LastActionTick = Environment.TickCount64;

                    PacketRouter.RoutePacket(_handler, csmPacket.Packet);
                    break;

                case ClientMessageOpcode.Ping:
                    // Answered unqueued, so a flood of them would be a packet out per packet in.
                    if (!WithinRate(PingLimit, "Ping"))
                        return;

                    var pingMessage = GetMessageAs<PingMessage>(protocolPacket);

                    SendMessage(pingMessage, delay: false);
                    break;
            }
        }

        internal bool HandleMovement(Movement movement, MoveMessage moveMessage = null)
        {
            lock (_clientLock)
            {
                if (State != ClientState.Ingame || Player?.MapChannel == null || Player.Id == 0 ||
                    PendingTransfer != null || Player.Disconected || Player.RemoveFromMap ||
                    !CellManager.Instance.IsInWorld(this))
                {
                    Logger.WriteLog(LogType.Network, $"Ignored movement outside the active world state: {State}.");
                    return false;
                }

                if (movement == null ||
                    !CellManager.TryGetCellCoordinates(movement.Position, out _, out _) ||
                    !float.IsFinite(movement.Velocity) || movement.Velocity < 0 ||
                    !float.IsFinite(movement.ViewDirection.X) || !float.IsFinite(movement.ViewDirection.Y))
                {
                    Logger.WriteLog(LogType.Network, "Rejected movement with invalid coordinates or motion values.");
                    return false;
                }

                if (!ManifestationManager.Instance.AcceptMove(this, movement))
                    return false;

                var previousPosition = Player.Position;
                Player.Position = movement.Position;

                // Through a hidden teleport (SecretPassages): the player is already at its far
                // end - their own client and everyone around told - and the step that took them
                // there is spent. Before the fall check: a jumper caught mid-air has not landed.
                if (SecretPassages.OnMove(this, previousPosition, Player.Position))
                {
                    ManifestationManager.Instance.NotifyPlayerActivity(this);
                    return true;
                }

                var moveTick = Environment.TickCount64;

                // Through a force field, through a wall, or standing on nothing
                // (MovementChecks): after the passages, whose far ends are inside the rock, and
                // before the floor. A refusal is the speed refusal's: the step is dropped and the
                // client put back where the server has the player.
                if (MovementChecks.Judge(Player, previousPosition, Player.Position, moveTick) is MovementChecks.Finding finding)
                {
                    MovementChecks.Report(this, finding, previousPosition, Player.Position, moveTick);

                    if (finding.Refuse)
                    {
                        Player.Position = previousPosition;
                        ManifestationManager.Instance.PutBack(this, movement, moveTick);
                        return false;
                    }
                }

                // Out of the world (SafetyFloor): below the map's floor, and put back where they
                // last stood. After the secret passages, whose panes are far above any floor.

                if (SafetyFloor.OnMove(this, Player.Position, moveTick))
                {
                    ManifestationManager.Instance.NotifyPlayerActivity(this);
                    return true;
                }

                // A fall, if this Move ended one (FallDamage), and the flags for a GM watching them.
                FallDamage.OnMove(this, previousPosition, Player.Position, moveTick);

                // Into lava, or out of it (LavaDamage): looked at on the Move, so a run across a
                // narrow lake is not missed between two passes of the worker.
                LavaDamage.OnMove(this);

                // Into the Bane goo, or out of it (RadiationMuck), as lava.
                RadiationMuck.OnMove(this);

                if (moveMessage != null)
                    FallDamage.ShowMoveFlags(this, moveMessage, previousPosition);

                // Standing somewhere, not falling: where they go back to if they later fall out.
                SafetyFloor.NoteStanding(this, moveTick);

                MissionInteractionPolicy.InvalidateIfUnavailable(this);
                Player.Rotation = movement.ViewDirection.X;
                Movement = movement;

                // Gone from where they crouched: standing, before anyone sees them move.
                ManifestationManager.Instance.StandIfMoved(this);

                // On the move or not, for whoever shoots at them (ToHit): a Move that says so
                // and has taken them somewhere, and when it came.
                Player.MoveVelocity = movement.Position != previousPosition ? movement.Velocity : 0;
                Player.MoveVelocityTick = moveTick;
                MissionAreaService?.RecordAcceptedMovement(
                    this,
                    previousPosition,
                    movement.Position);
                ManifestationManager.Instance.NotifyPlayerActivity(this);
                CellManager.Instance.UpdateVisibility(this);
                CellMoveObject(this, new MoveObjectMessage(Player.EntityId, movement), true);
                return true;
            }
        }

        internal void SetWorldPosition(Vector3 position, double rotation)
        {
            // Put there, not moved there: the move budget, a fall under way and the arrival point
            // the safety floor falls back on all start again (Manifestation.PlaceAt).
            Player.PlaceAt(position);
            MissionInteractionPolicy.InvalidateIfUnavailable(this);
            Player.Rotation = rotation;
            Movement = new Movement(position, new Vector2((float)rotation, 0));
        }

        internal void RestoreTransferOrigin()
        {
            var transfer = PendingTransfer;
            if (transfer == null || Player == null)
                return;

            Player.MapChannel = transfer.OriginMap;
            Player.MapContextId = transfer.OriginMap.MapInfo.MapContextId;
            SetWorldPosition(transfer.OriginPosition, transfer.OriginRotation);
            LoadingMap = transfer.OriginMap.MapInfo.MapContextId;
            AwaitingMapLoaded = false;
            PendingTransfer = null;
        }

        /// <summary>
        /// The character is in the world: registered with the EntityManager, standing in a map's
        /// cells, and holding inventory lists that name live entities. Teleporting counts - a
        /// dropship ride keeps the manifestation and everything registered with it - but Loading
        /// does not, because a map change tears all of that down and MapLoaded builds it again.
        /// </summary>
        public bool IsInWorld => State == ClientState.Ingame || State == ClientState.Teleporting;

        /// <summary>
        /// The methods the real client sends while it is not in the world, taken from the module
        /// each one is sent from: character creation and selection
        /// (client/inputstate/charactercreation.py, characterselection.py), the loading screen's
        /// MapLoaded (wonkavator.py), the ping it keeps up throughout (game.py), and the
        /// account-wide options it can save from anywhere (clientmethod.py).
        ///
        /// Everything else names an entity, a map, a character or a clan, and only means
        /// anything while the character is in the world. SaveCharacterOptions is deliberately
        /// absent: it writes rows keyed on the character id, which is 0 until one is chosen.
        /// </summary>
        private static readonly HashSet<GameOpcode> WorldlessMethods = new()
        {
            GameOpcode.RequestCharacterName,
            GameOpcode.RequestFamilyName,
            GameOpcode.RequestCreateCharacterInSlot,
            GameOpcode.CreateCharacter,
            GameOpcode.RequestCloneCharacterToSlot,
            GameOpcode.RequestDeleteCharacterInSlot,
            GameOpcode.RequestSwitchToCharacterInSlot,
            GameOpcode.StoreUserClientInformation,
            GameOpcode.MapLoaded,
            GameOpcode.Ping,
            GameOpcode.SaveUserOptions
        };

        /// <summary>
        /// Methods the real client sends on its own as it leaves the world, after the server has
        /// already moved it to Loading. They are refused like anything else out of the world, but
        /// they are expected, so they are not reported as a security event.
        ///
        /// RequestVisualCombatMode: tabula_rasa.exe sends it, not the Python.
        /// TRasa::UserControllerStateNormal::LoadTargetProfileData, which loads the camera profile
        /// ("Default", "-zoom"), ends with ClientMovingEntityController::NotifyPythonForLockFacing,
        /// and that calls the manifestation's RequestVisualCombatMode("(b)": whether the profile
        /// locks facing). The profile is reloaded from five of the normal state's virtual methods
        /// - entering the state, switching or reapplying a profile, zoom - so it goes out on every
        /// camera profile change. After PreWonkavate the client leaves the game input state,
        /// exits chat mode and clears the map, which removes its own manifestation and destroys
        /// the user controller. One of those steps reloads the profile, and its report arrives
        /// once the server has set Loading. Dropping it is right: the player is in no cells to
        /// relay it to, and MapChannelManager.RemovePlayer clears the flag it would have set.
        /// </summary>
        private static readonly HashSet<GameOpcode> TransitionStragglers = new()
        {
            GameOpcode.RequestVisualCombatMode
        };

        /// <summary>
        /// Whether this connection may call that method now. There was no such check: every one
        /// of the handlers was reachable in any state, which is what made the stale inventory
        /// lists of a logged-out or mid-zone client worth anything to whoever kept them.
        /// </summary>
        private bool IsExpected(GameOpcode methodId, PythonPacket packet)
        {
            // Nothing at all before the world login: the worldless methods are for the character
            // screen and the loading screen, both of which come after it. They were reachable from
            // a connection that had only done the key exchange, with no account behind it.
            if (!IsAuthenticated())
            {
                ReportOutOfState(methodId);
                return false;
            }

            if (IsInWorld || WorldlessMethods.Contains(methodId))
                return true;

            if (TransitionStragglers.Contains(methodId))
                ReportStraggler(methodId, packet);
            else
                ReportOutOfState(methodId);

            return false;
        }

        private bool _stragglerLogged;
        private long _stragglersSinceLog;
        private long _nextStragglerLogTick;

        /// <summary>
        /// A <see cref="TransitionStragglers"/> method dropped out of the world: a Debug line with
        /// what it carried, rate-limited the same way as <see cref="ReportOutOfState"/>, since
        /// Debug goes to the log file even when it is not shown.
        /// </summary>
        private void ReportStraggler(GameOpcode methodId, PythonPacket packet)
        {
            _stragglersSinceLog++;

            var now = Environment.TickCount64;

            if (_stragglerLogged && now < _nextStragglerLogTick)
                return;

            var call = packet is Packets.MapChannel.Client.RequestVisualCombatModePacket combatMode
                ? $"{methodId}({(combatMode.CombatMode ? "True" : "False")})"
                : methodId.ToString();

            var repeat = _stragglersSinceLog > 1 ? $" ({_stragglersSinceLog} dropped since the last of these)" : "";

            Logger.WriteLog(LogType.Debug, $"{Player?.FamilyName ?? Socket.RemoteAddress.ToString()} sent {call} in state {State}, as the client does while leaving a map; dropped{repeat}.");

            _stragglerLogged = true;
            _stragglersSinceLog = 0;
            _nextStragglerLogTick = now + RefusalLogQuietMs;
        }

        /// <summary>How long this client's refusals stay quiet after one has been logged.</summary>
        private const long RefusalLogQuietMs = 5000;

        private bool _refusalLogged;
        private long _refusalsSinceLog;
        private long _nextRefusalLogTick;

        /// <summary>
        /// The first refusal in full, then at most one every RefusalLogQuietMs saying how many
        /// stood behind it. A client can send these as fast as the wire allows and the log writes
        /// synchronously on the loop thread, so a line each would be the denial of service the
        /// refusal is there to prevent. Refusing costs the packet, not the connection: the real
        /// client has a few of its own to send as it crosses in and out of the world.
        /// </summary>
        private void ReportOutOfState(GameOpcode methodId)
        {
            _refusalsSinceLog++;

            var now = Environment.TickCount64;

            if (_refusalLogged && now < _nextRefusalLogTick)
                return;

            var repeat = _refusalsSinceLog > 1 ? $" ({_refusalsSinceLog} refused since the last of these)" : "";

            Logger.WriteLog(LogType.Security,
                $"Client {Socket.RemoteAddress} sent {methodId} in state {State}; ignored{repeat}.");

            _refusalLogged = true;
            _refusalsSinceLog = 0;
            _nextRefusalLogTick = now + RefusalLogQuietMs;
        }

        /// <summary>
        /// Methods that each send something to every player in range, or queue work on the map,
        /// grouped into shared allowances: (bucket, calls per second, burst). Nothing limited them,
        /// and every other client's send queue is cut off at 512 packets - so one client repeating
        /// a crouch or a gesture as fast as the wire allows filled the queues of everyone around it
        /// and had them disconnected. The rates are well above what a person does by hand.
        /// </summary>
        private static readonly Dictionary<GameOpcode, (string Bucket, double PerSecond, double Burst)> RateLimited = new()
        {
            [GameOpcode.SetDesiredCrouchState] = ("crouch", 4, 8),
            [GameOpcode.RequestGesture] = ("gesture", 2, 5),
            [GameOpcode.RequestGestureWeapon] = ("gesture", 2, 5),
            [GameOpcode.RequestUseObject] = ("use", 4, 8),
            [GameOpcode.RequestVisualCombatMode] = ("stance", 10, 20),
            [GameOpcode.RadialChat] = ("chat", 3, 8),
            [GameOpcode.Shout] = ("chat", 3, 8),
            [GameOpcode.Emote] = ("chat", 3, 8),
            [GameOpcode.PartyChat] = ("chat", 3, 8),
            [GameOpcode.ClanChat] = ("chat", 3, 8),
            [GameOpcode.ClanLeadersChat] = ("chat", 3, 8),
            [GameOpcode.GuildChat] = ("chat", 3, 8),
            [GameOpcode.ChannelChat] = ("chat", 3, 8),
            [GameOpcode.Whisper] = ("chat", 3, 8),
            [GameOpcode.Reply] = ("chat", 3, 8),

            // Not broadcasts, but each one is a synchronous database write on the loop thread.
            [GameOpcode.SaveUserOptions] = ("options", 1, 5),
            [GameOpcode.SaveCharacterOptions] = ("options", 1, 5),
            [GameOpcode.RequestSetAbilitySlot] = ("drawer", 10, 30),
            [GameOpcode.RequestSwapAbilitySlots] = ("drawer", 10, 30),

            // Adding by account id answers with that account's family and character names and
            // level; unthrottled, it walked the whole account table.
            [GameOpcode.AddFriend] = ("social", 1, 5),
            [GameOpcode.AddFriendByName] = ("social", 1, 5),
            [GameOpcode.AddIgnore] = ("social", 1, 5),
            [GameOpcode.AddIgnoreByName] = ("social", 1, 5),

            // Each join hands out a voice login token; a client only asks once per connection.
            [GameOpcode.RequestJoinVoiceChannel] = ("voice", 1, 5),
        };

        /// <summary>
        /// The protocol messages that are not method calls, limited the same way. Nothing limited
        /// them: a Move is a visibility pass and a cell broadcast, a Ping an unqueued reply, and
        /// a client could send either as fast as the wire allowed. The client sends ten Moves a
        /// second walking and a few more turning; the Ping is far rarer.
        /// </summary>
        public static readonly (string Bucket, double PerSecond, double Burst) MoveLimit = ("move", 30, 60);
        public static readonly (string Bucket, double PerSecond, double Burst) PingLimit = ("ping", 5, 10);

        private readonly Dictionary<string, (double Tokens, long Tick)> _rateBuckets = new();
        private long _rateDroppedSinceLog;
        private long _nextRateLogTick;

        /// <summary>
        /// A token bucket per group: refills at PerSecond up to Burst, one token a call. A call
        /// with no token is dropped, and the drops are logged at most every RefusalLogQuietMs.
        /// </summary>
        private bool WithinRate(GameOpcode methodId)
        {
            return !RateLimited.TryGetValue(methodId, out var limit) || WithinRate(limit, methodId.ToString());
        }

        private bool WithinRate((string Bucket, double PerSecond, double Burst) limit, string what)
        {
            var now = Environment.TickCount64;

            var (tokens, tick) = _rateBuckets.TryGetValue(limit.Bucket, out var bucket) ? bucket : (limit.Burst, now);

            var (taken, left) = TakeToken(tokens, tick, now, limit.PerSecond, limit.Burst);

            _rateBuckets[limit.Bucket] = (left, now);

            if (taken)
                return true;

            _rateDroppedSinceLog++;

            if (now >= _nextRateLogTick)
            {
                Logger.WriteLog(LogType.Security,
                    $"{Player?.FamilyName ?? Socket.RemoteAddress.ToString()} is sending {what} faster than {limit.PerSecond}/s; "
                    + $"{_rateDroppedSinceLog} call(s) dropped since the last of these.");

                _rateDroppedSinceLog = 0;
                _nextRateLogTick = now + RefusalLogQuietMs;
            }

            return false;
        }

        /// <summary>
        /// The bucket's arithmetic on its own: the tokens it had at <paramref name="tick"/>,
        /// refilled to <paramref name="now"/> at <paramref name="perSecond"/> up to
        /// <paramref name="burst"/>, and one taken if there is one. Returns whether one was
        /// taken and what is left.
        /// </summary>
        public static (bool Taken, double Left) TakeToken(double tokens, long tick, long now, double perSecond, double burst)
        {
            tokens = Math.Min(burst, tokens + Math.Max(0, now - tick) * perSecond / 1000d);

            return tokens >= 1 ? (true, tokens - 1) : (false, tokens);
        }

        /// <summary>
        /// World logins a connection may get wrong before it is closed. A refused login used to
        /// leave the connection open to try again, as often as it liked, with an Error line
        /// written synchronously on the loop thread for each. The real client logs in once per
        /// connection, so a few tries is already more than it needs.
        /// </summary>
        private const int MaxFailedLogins = 3;
        private int _failedLogins;

        /// <summary>What a banned account's world login is answered with (<see cref="BannedLoginRefusal"/>).</summary>
        internal const string BannedReason = "Your account has been banned.";

        /// <summary>
        /// The answer to a world login from an account that is banned: Auth refuses one at its own
        /// login screen (BlockedAccount), so this is an account banned after it picked a server.
        ///
        /// First FatalError, PM_LOGIN_FAILED ("Login failed: %(reason)s") with
        /// <see cref="BannedReason"/>: the client's modal error box, whose OK quits the client
        /// (clientmethod.py Recv_FatalError, OnRequestExit). Then the LoginResponse refusal as
        /// before, AccountLocked, which the client answers with its own dialog
        /// (login.py _GameLoginFailed, ID_LOGINERR_ACCOUNT_LOCKED: "Your account is currently
        /// locked for maintenance.") - kept so the player is told something even if the
        /// FatalError is not run on the login screen. The client queues a CallMethod for its
        /// clientmethod entity (sysentity ClientMethodId, registered at start) whatever screen it
        /// is on, and runs the queue every frame; nothing seen in a client yet.
        ///
        /// Both are sent at once, in this order, and the connection is left open as for any
        /// refused login: OK on the FatalError quits the client, and that closes it.
        /// </summary>
        internal static IClientMessage[] BannedLoginRefusal() => new IClientMessage[]
        {
            new CallMethodMessage((ulong)SysEntity.ClientMethodId,
                new Packets.ClientMethod.Server.FatalErrorPacket(PlayerMessage.PmLoginFailed,
                    new Dictionary<string, string> { ["reason"] = BannedReason })),
            new LoginResponseMessage
            {
                ErrorCode = LoginErrorCodes.AccountLocked,
                Subtype = LoginResponseMessageSubtype.Failed
            }
        };

        private void LoginFailed()
        {
            if (++_failedLogins < MaxFailedLogins)
                return;

            Logger.WriteLog(LogType.Security, $"Client {Socket.RemoteAddress} failed {_failedLogins} world logins on one connection; disconnecting.");
            Close();
        }

        private T GetMessageAs<T>(ProtocolPacket protocolPacket)
            where T : class, IClientMessage
        {
            if (protocolPacket.Message is T message)
            {
                return message;
            }
            throw new InvalidClientMessageException();
        }

        public bool IsAuthenticated()
        {
            return State != ClientState.Connected && State != ClientState.Disconnected;
        }

        #region Socketing
        private void OnEncrypt(BufferData data, ref int length)
        {
            // The frame body is one byte of padding count, that many bytes of padding (the
            // count byte itself is the first of them), then the packet - so the packet moves
            // right by the count and the cipher runs over the lot. This used to be done through
            // a second pool buffer per send, which doubled what every send took from a pool the
            // whole server shares, and dereferenced the null it gets when that pool is empty.
            var paddingCount = (byte) (8 - length % 8);
            var start = data.BaseOffset + data.Offset;

            if (data.Offset + length + paddingCount > data.MaxLength)
                throw new InvalidOperationException($"A {length} byte packet leaves no room for its {paddingCount} bytes of padding.");

            Array.Copy(data.Buffer, start, data.Buffer, start + paddingCount, length);
            Array.Clear(data.Buffer, start, paddingCount);
            data.Buffer[start] = paddingCount;

            length += paddingCount;

            GameCryptManager.Encrypt(data.Buffer, start, ref length, length, Data);
        }

        private bool OnDecrypt(BufferData data)
        {
            return DecryptFrame(data, Data);
        }

        internal static bool DecryptFrame(BufferData data, ClientCryptData cryptData)
        {
            var length = data.RemainingLength;
            if (length < 8 || length % 8 != 0)
                return false;

            var result = GameCryptManager.Decrypt(data.Buffer, data.BaseOffset + data.Offset, length, cryptData);
            if (!result)
                return false;

            var blowfishPadding = data[data.Offset] & 0xF;
            if (blowfishPadding < 1 || blowfishPadding > 8 || blowfishPadding > data.RemainingLength)
                return false;

            data.Offset += blowfishPadding;

            return true;
        }

        private void OnError(SocketAsyncEventArgs args)
        {
            Close(false);
        }

        /// <summary>
        /// The socket has given up on this connection - a full send queue, a stream that stopped
        /// framing, or no buffers left to serve it. Close without trying to send anything: either
        /// nothing can reach them, or nothing they send can be read.
        /// </summary>
        private void OnDrop(string reason)
        {
            Close(false);
        }
		
        private void OnReceive(BufferData data)
        {
            var count = data.RemainingLength;
            if (count <= 0)
                return;

            var chunk = ArrayPool<byte>.Shared.Rent(count);
            Buffer.BlockCopy(data.Buffer, data.BaseOffset + data.Offset, chunk, 0, count);

            var overflowed = false;
            var pending = 0;

            lock (_pendingChunksLock)
            {
                if (State == ClientState.Disconnected)
                {
                    ArrayPool<byte>.Shared.Return(chunk);
                    return;
                }

                pending = _pendingBytes + count;
                if (pending > MaxPendingBytes)
                {
                    overflowed = true;
                    ArrayPool<byte>.Shared.Return(chunk);
                }
                else
                {
                    _pendingBytes = pending;
                    _pendingChunks.Enqueue((chunk, count));
                }
            }

            if (!overflowed)
                return;

            Logger.WriteLog(LogType.Security, $"Client {Socket.RemoteAddress} has {pending} bytes of undrained input (limit {MaxPendingBytes}), disconnecting.");
            Close(false);
        }

        // MainLoop thread. Moves everything the socket thread has handed off into the
        // stream. AddSharedPoolArray takes ownership of the pooled array; RemoveBytes
        // returns it to the pool once it has been consumed, exactly as before.
        private void DrainPendingChunks()
        {
            lock (_pendingChunksLock)
            {
                while (_pendingChunks.TryDequeue(out var chunk))
                {
                    _pendingBytes -= chunk.Length;
                    _incomingDataQueue.AddSharedPoolArray(chunk.Buffer, chunk.Length);
                }
            }
        }

        // State is set before this is called. The shared lock makes an OnReceive already in
        // progress either enqueue before this drain or observe Disconnected and return its rent.
        private void DiscardPendingChunks()
        {
            lock (_pendingChunksLock)
            {
                while (_pendingChunks.TryDequeue(out var chunk))
                {
                    _pendingBytes -= chunk.Length;
                    ArrayPool<byte>.Shared.Return(chunk.Buffer);
                }
            }
        }

        /// <summary>
        /// Hands the inbound stream's pooled arrays back. Anything drained into it but not yet
        /// decoded - a partial frame, which is what every Alt+F4 leaves behind - is held by
        /// arrays only Dispose returns, so the shared pool lost a block on each of those
        /// disconnects. DiscardPendingChunks covers the other half, the chunks not yet drained.
        ///
        /// Called by the MainLoop when it finally drops the client, not by Close(): Close() runs
        /// on socket threads too, and this stream belongs to the MainLoop. Disposing it from
        /// under a tick that is mid-decode is the same class of bug as the one the hand-off
        /// queue exists to prevent.
        /// </summary>
        internal void ReleaseInboundBuffers()
        {
            _incomingDataQueue.Dispose();
        }

        /// <summary>
        /// Takes this tick's packets off the inbound stream and hands each to
        /// <paramref name="handle"/>, at most MaxPacketsPerTick of them, until the stream holds
        /// no complete frame or the handler returns false. What is left waits in the stream.
        ///
        /// The limit is checked before a frame is taken. It used to be checked after: the
        /// 65th packet had been read out of the stream, and its sequence accepted, when the
        /// loop stopped, so it was lost - not handled this tick and not there for the next.
        /// A StopAutoFire lost that way left the server firing.
        ///
        /// A frame dropped as it is read (out of order, or the untyped send-timeout check) is
        /// not counted and does not stop the loop: it used to come back as "no more data", and
        /// everything behind it waited for the next tick.
        /// </summary>
        internal void ReadIncomingPackets(Func<ProtocolPacket, bool> handle)
        {
            var handled = 0;

            while (handled < MaxPacketsPerTick && TryDecodeNextPacket(out var packet))
            {
                if (packet == null)
                    continue;

                handled++;

                if (!handle(packet))
                    return;
            }
        }

        /// <returns>
        /// false when the queue holds no complete frame; true otherwise, with the packet, or
        /// null for a frame that was consumed and dropped.
        /// </returns>
        private bool TryDecodeNextPacket(out ProtocolPacket packet)
        {
            packet = null;

            // If there is not enough data to read the packet size at all, then stop processing
            if (_incomingDataQueue.Length < 2)
                return false;

            using var br = new BinaryReader(_incomingDataQueue, Encoding.UTF8, true);

            // Peek the packet size to determine if the whole packet has arrived
            var startPosition = _incomingDataQueue.Position;

            // Read the size of the next packet
            var packetSize = br.ReadUInt16();

            // Rewind the stream to the starting position
            _incomingDataQueue.Position = startPosition;

            // If the packet is fragmented and not all the fragments has arrived yet, then stop processing
            if (packetSize > _incomingDataQueue.Length)
                return false;

            // Construct and the packet
            var rawPacket = new ProtocolPacket();

            rawPacket.Read(br);

            // Check for overreading or underreading the packet
            if (_incomingDataQueue.Position != startPosition + packetSize)
                throw new Exception($"ProtocolPacket over or under read! Start position: {startPosition} | Packet size: {packetSize} | End position: {_incomingDataQueue.Position}!");

            // Advance the stream by removing the already processed data
            _incomingDataQueue.RemoveBytes(packetSize);

            if (rawPacket.Channel != 0 && !TryAcceptSequence(rawPacket.Channel, rawPacket.SequenceNumber))
            {
                Logger.WriteLog(LogType.Debug,
                    $"Dropped out-of-order packet on channel {rawPacket.Channel} (seq {rawPacket.SequenceNumber}, last {ReceiveSequence[rawPacket.Channel]}) from {Socket.RemoteAddress}.");
                return true;
            }

            // Some internal send timeout check, skip the packet
            if (rawPacket.Type == ClientMessageOpcode.None)
            {
                if (rawPacket.Size != 4)
                    Logger.WriteLog(LogType.Debug, $"Skipped an untyped packet of size {rawPacket.Size} (expected the 4-byte send-timeout check) from {Socket.RemoteAddress}.");

                return true;
            }

            packet = rawPacket;

            return true;
        }

        internal bool TryAcceptSequence(byte channel, uint sequence)
        {
            // Channel 0 is the reliable stream; 0xFF is the client's send-timeout check, which
            // carries no sequence number (ProtocolPacket.ReadFrame stops at the channel byte) and
            // arrives every 3 s. Held to the sequence rule, every one after the first read as a
            // repeat of sequence 0 and was logged as dropped out of order.
            if (channel == 0 || channel == 0xFF)
                return true;

            if (_receivedSequence[channel] &&
                unchecked((int)(sequence - ReceiveSequence[channel])) <= 0)
                return false;

            _receivedSequence[channel] = true;
            ReceiveSequence[channel] = sequence;
            return true;
        }
        #endregion

        public void SaveCharacter()
        {
            var player = Player;

            // Player is field-initialized to an empty Manifestation, so a null check alone
            // never fires. A client that disconnects before entering the world (character
            // selection, failed login, idle timeout) still has Id == 0, and looking that up
            // throws EntityNotFoundException.
            if (player == null || player.Id == 0)
            {
                return;
            }

            using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
            unitOfWork.Characters.SaveCharacter(player);
            unitOfWork.Complete();
        }

        internal bool SaveCharacterOnDisconnect()
        {
            try
            {
                SaveCharacter();
                return true;
            }
            catch (Exception error) when (error is DbUpdateException || error is DbException)
            {
                Logger.WriteLog(LogType.Error, $"Unable to save character {Player?.Id} on disconnect: {error.Message}");
                return false;
            }
        }

        public void ReloadGameAccountEntry()
        {
            if (AccountEntry == null)
            {
                throw new InvalidOperationException("Client must be initialized by handling a login packet first.");
            }

            using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
            LoadGameAccountEntry(unitOfWork, AccountEntry.Id);
        }

        private void LoadGameAccountEntry(ICharUnitOfWork unitOfWork, uint id)
        {
            AccountEntry = unitOfWork.GameAccounts.Get(id);
        }
    }
}
