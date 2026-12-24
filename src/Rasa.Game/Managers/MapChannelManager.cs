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
    using Packets.ClientMethod.Server;
    using Packets.Game.Server;
    using Packets.MapChannel.Server;
    using Repositories.UnitOfWork;
    using Structures;
    using Structures.World;
    using Timer;

    public partial class MapChannelManager
    {
        private static MapChannelManager _instance;
        private static readonly object InstanceLock = new object();
        private readonly int MapChannel_PlayerQueue = 32;
        public readonly Dictionary<uint, MapChannel> MapChannelArray = new Dictionary<uint, MapChannel>();           // list of loaded maps
        public readonly Timer Timer = new();

        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;
        private readonly Func<long> _clock;
        private readonly Action<Client, CharacterUpdate, object> _updateCharacter;
        private readonly Action<Client> _disconnect;
        private readonly Action<Client, bool> _refreshStats;
        private readonly Action<Client> _assignPlayer;
        private readonly Action<Client> _enterMapChannels;
        private readonly PrivateMapInstanceService _privateInstances;
        private readonly MissionDeadlineService _missionDeadlineService;
        private readonly IMissionSceneHost _missionScenarioService;
        public static MapChannelManager Instance
        {
            get
            {
                // ReSharper disable once InvertIf
                if (_instance == null)
                {
                    lock (InstanceLock)
                    {
                        // Nothing supplied a scenarioService here, ever - every test that exercises
                        // Rebuild/Release/Tick constructs its own fully-wired MapChannelManager, so
                        // this gap was invisible to all of them. In production _missionScenarioService
                        // stayed null and every `_missionScenarioService?.` call (Rebuild on building
                        // a private instance, Release on losing one, Tick every world tick) was a
                        // silent no-op - scheduled scenario steps never fired and a relog rebuilding a
                        // private instance never restored any scenario-spawned object, dispenser
                        // included. MissionApplication.Instance already builds and exposes the one real
                        // MissionSceneHost (ScenarioService); share that one instead of leaving
                        // this one unset, since PlanSpawnDynamicObject's runtime registry
                        // (_runtimeByMap) only means anything if Rebuild queries the same instance
                        // that created it.
                        if (_instance == null)
                            _instance = new MapChannelManager(
                                Server.GameUnitOfWorkFactory,
                                scenarioService: MissionApplication.Instance.ScenarioService);
                    }
                }

                return _instance;
            }
        }
        public MapChannelManager(IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            Func<long> clock = null, Action<Client, CharacterUpdate, object> updateCharacter = null,
            Action<Client> disconnect = null, Action<Client, bool> refreshStats = null,
            Action<Client> assignPlayer = null, Action<Client> enterMapChannels = null,
            PrivateMapInstanceService privateInstances = null,
            MissionDeadlineService missionDeadlineService = null,
            IMissionSceneHost scenarioService = null)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;
            _clock = clock ?? (() => Environment.TickCount64);
            _updateCharacter = updateCharacter ?? ((client, update, value) =>
                CharacterManager.Instance.UpdateCharacter(client, update, value));
            _disconnect = disconnect ?? (client => client.Close(false));
            _refreshStats = refreshStats ?? ((client, fullReset) =>
                ManifestationManager.Instance.UpdateStatsValues(client, fullReset));
            _assignPlayer = assignPlayer ?? ManifestationManager.Instance.AssignPlayer;
            _enterMapChannels = enterMapChannels ?? CommunicatorManager.Instance.PlayerEnterMap;
            _privateInstances = privateInstances ?? PrivateMapInstanceService.Instance;
            _missionDeadlineService = missionDeadlineService ?? MissionDeadlineService.Instance;
            _missionScenarioService = scenarioService;
        }

        /// <summary>
        /// Wait between RequestLogout and an honoured CharacterLogout. Sent to the client as
        /// LogoutTimeRemaining, which keeps the logout window's Logout button disabled until it
        /// has elapsed.
        /// </summary>
        public const int LogoutDelayMs = 5000;

        /// <summary>
        /// Allowance for clock-rate drift on the early-logout check. A normal client cannot be
        /// early: it starts its countdown when LogoutTimeRemaining arrives, which is after the
        /// server recorded the request.
        /// </summary>
        private const int LogoutDelayToleranceMs = 250;

        /// <summary>
        /// How long past the countdown a requested logout still counts as pending
        /// (Manifestation.LogoutPending): the client's Logout button enables as its own countdown
        /// ends, which is a little after the server's.
        /// </summary>
        public const int LogoutPendingGraceMs = 1000;

        /// <summary>
        /// The least time between two restarts of a logout countdown by a fight (FoughtDuringLogout):
        /// a held trigger or a damage over time is a combat event every tick, and each restart is a
        /// LogoutTimeRemaining to the client.
        /// </summary>
        public const int LogoutRestartGapMs = 1000;

        /// <summary>
        /// A fight while a logout is requested and not yet under way (ManifestationManager.EnterCombat,
        /// from dealing damage or taking it): the countdown starts again, and the client is sent
        /// the fresh one, which disables the window's Logout button until it has run.
        ///
        /// The request used to stand for as long as nobody cancelled it, and CharacterLogout asked
        /// only that the countdown had once run. A client that requested a logout and hid the window
        /// without cancelling played on - with no restriction once the countdown was over (BR-189)
        /// - and could leave whenever it liked afterwards, at once, in the middle of a fight. Now
        /// the countdown has to run without a fight in it, as the window shows.
        ///
        /// Restarted at most once per LogoutRestartGapMs, and the server's own clock restarted only
        /// when the client's is, so the two agree on when the Logout button may be pressed.
        /// </summary>
        public static void FoughtDuringLogout(Client client, long now)
        {
            var player = client?.Player;

            if (player == null || !player.LogoutActive || player.RemoveFromMap || client.State != ClientState.Ingame)
                return;

            if (now - player.LogoutRequestedTick < LogoutRestartGapMs)
                return;

            player.LogoutRequestedTick = now;
            client.CallMethod(SysEntity.ClientMethodId, new LogoutTimeRemainingPacket(LogoutDelayMs));
        }

        public void CharacterLogout(Client client)
        {
            // Nothing requested, or the request was cancelled.
            if (client.Player.LogoutActive == false)
                return;

            // The delay used to be advisory - enforced only by the client's disabled button - so a
            // client that skipped the countdown could leave instantly, mid-fight. Refuse it until
            // the countdown the server announced has actually run, from the request or from the
            // last fight in it (FoughtDuringLogout).
            var waited = Environment.TickCount64 - client.Player.LogoutRequestedTick;

            if (waited < LogoutDelayMs - LogoutDelayToleranceMs)
            {
                Logger.WriteLog(LogType.Security, $"{client.Player.FamilyName} sent CharacterLogout {waited} ms into a {LogoutDelayMs} ms logout countdown; ignored");
                return;
            }

            client.Player.RemoveFromMap = true;
            client.State = ClientState.LoggedIn;
        }

        /// <summary>
        /// The logout window's Cancel button (client/ui/logoutwindow.py:108). Withdraws a pending
        /// logout, so a CharacterLogout that follows is ignored until the player requests again.
        /// </summary>
        public void CancelLogoutRequest(Client client)
        {
            // Once CharacterLogout has flagged the player for removal the logout is under way;
            // a late cancel does not pull them back.
            if (!client.Player.LogoutActive || client.Player.RemoveFromMap)
                return;

            client.Player.LogoutActive = false;
        }

        /// <summary>
        /// The map channel with this context id, or null. A context id that names no channel is
        /// an ordinary thing to ask about - an actor whose map was torn down, or one that never
        /// had one - and callers already treat the answer as optional: ActorManager.Heal guards
        /// "if (mapChannel != null)" before broadcasting, which the throw this used to do made
        /// unreachable. The world loop drives those callers, so the exception took the process
        /// down rather than the one heal.
        /// </summary>
        public MapChannel FindByContextId(uint contextId)
        {
            return MapChannelArray.TryGetValue(contextId, out var mapChannel) ? mapChannel : null;
        }

        public MapChannel FindByContextAndInstance(uint contextId, uint instanceId)
        {
            if (instanceId <= 1)
                return FindByContextId(contextId);

            return _privateInstances.FindByContextAndInstance(contextId, instanceId);
        }

        public MapChannel FindOwnedPrivateInstance(uint contextId, uint ownerCharacterId)
        {
            return _privateInstances.FindOwnedInstance(contextId, ownerCharacterId);
        }

        public MapChannel GetOrCreatePrivateInstance(uint contextId, uint ownerCharacterId)
        {
            var map = !MapChannelArray.TryGetValue(contextId, out var template)
                ? null
                : _privateInstances.GetOrCreate(template, ownerCharacterId,
                    map => InitializePrivateMapChannel(template, map));
            if (map != null)
                _missionScenarioService?.Rebuild(ownerCharacterId, map);
            return map;
        }

        public void ReleaseOwnedPrivateInstances(uint ownerCharacterId)
        {
            foreach (var map in _privateInstances.ReleaseOwned(ownerCharacterId))
            {
                CleanupPrivateMapChannel(map);
                _missionScenarioService?.Release(ownerCharacterId, map);
            }
        }

        public Dictionary<int, AbilityDrawerData> GetPlayerAbilities(uint characterId)
        {
            var abilities = new Dictionary<int, AbilityDrawerData>();
            using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
            var abilitiesData = unitOfWork.CharacterAbilityDrawers.GetCharacterAbilities(characterId);
            if (abilitiesData == null)
                return abilities;

            foreach (var ability in abilitiesData)
            {
                if (ability.AbilityId == 0) continue;

                abilities.Add(ability.AbilitySlot, new AbilityDrawerData(ability.AbilitySlot, ability.AbilityId, ability.AbilityLevel, ability.ItemId));
            }

            return abilities;
        }

        public Dictionary<SkillId, SkillsData> GetPlayerSkills(uint characterId)
        {
            var skills = new Dictionary<SkillId, SkillsData>();
            using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
            var skillsData = unitOfWork.CharacterSkills.GetCharacterSkills(characterId);
            if (skillsData == null)
                return skills;

            foreach (var skill in skillsData)
                skills.Add((SkillId)skill.SkillId, new SkillsData((SkillId)skill.SkillId, skill.AbilityId, skill.SkillLevel));

            return skills;
        }

        public void MapChannelInit()
        {
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var loadedMaps = unitOfWork.MapInfos.Get();

            foreach (var mapInfo in loadedMaps)
            {
                // load all maps
                var newMapChannel = new MapChannel
                {
                    MapInfo = new MapInfo(mapInfo),
                    //TimerClientEffectUpdate = Environment.TickCount,
                    //TimerMissileUpdate = Environment.TickCount,
                    //TimerDynObjUpdate = Environment.TickCount,
                    //TimerGeneralTimer = Environment.TickCount,
                    //TimerController = Environment.TickCount,
                    //TimerPlayerUpdate = Environment.TickCount,
                    //PlayerCount = 0,
                    PlayerLimit = 128,
                    ClientList = new List<Client>()
                };
                SpawnPoolManager.Instance.InitializeMapChannel(newMapChannel);
                // register mapChannel
                MapChannelArray.Add(mapInfo.Id, newMapChannel);
            }
            Timer.Add("CheckForObjects", 1000, true, null);
            Timer.Add("ClientEffectUpdate", 500, true, null);
            Timer.Add("CellUpdateVisibility", 1000, true, null);
            Timer.Add("CheckForCreatures", 1000, true, null);
            Timer.Add("CheckForMapTriggers", 1000, true, null);
            Timer.Add("MissionDeadlineUpdate", 1000, true, null);
            Timer.Add("Regenerate", 1000, true, null);
            Timer.Add("AutoSave", AutoSave.PassIntervalMs, true, null);
            Timer.Add("MuteExpiry", 1000, true, null);
            Timer.Add("SharedInstances", 1000, true, null);
        }

        private readonly Dictionary<string, long> _workerFaultQuietUntil = new();
        private readonly Dictionary<string, int> _workerFaultsSinceLog = new();

        /// <summary>
        /// Runs one worker so that its failure costs only itself. The world tick is a chain of
        /// these, and one throwing used to abandon everything after it - every other worker on that
        /// map and every map after it - on each tick it kept throwing. A fault is logged in full
        /// the first time, then at most once a minute per worker with a count.
        /// </summary>
        private void Guard(string worker, MapChannel mapChannel, Action work)
        {
            try
            {
                work();
            }
            catch (Exception e)
            {
                var now = Environment.TickCount64;
                var faults = (_workerFaultsSinceLog.TryGetValue(worker, out var n) ? n : 0) + 1;

                if (_workerFaultQuietUntil.TryGetValue(worker, out var quietUntil) && now < quietUntil)
                {
                    _workerFaultsSinceLog[worker] = faults;
                    return;
                }

                var where = mapChannel == null ? "" : $" on map {mapChannel.MapInfo.MapContextId}";
                var repeat = faults > 1 ? $" ({faults} faults since the last of these)" : "";

                Logger.WriteLog(LogType.Error, $"{worker}{where} threw{repeat}: {e}");

                _workerFaultsSinceLog[worker] = 0;
                _workerFaultQuietUntil[worker] = now + 60000;
            }
        }

        /// <summary>
        /// Milliseconds since a timed worker last ran on this map, by the manager's clock; 0 the
        /// first time. The once-a-second workers - the spawn pools' respawn clocks, the Bane
        /// teleporters, the objects' respawns - used to be handed the loop's own delta, about
        /// 100 ms, once a second, and so ran at a tenth of the time: a pool of respawn 900 (90 s,
        /// in tenths of a second) took fifteen minutes. And they run only while the map has
        /// players, on a server that has clients: the time a map stood empty is counted when it
        /// next has someone, so what would have come back while nobody was there has.
        /// </summary>
        internal long SinceLastRun(MapChannel mapChannel, string worker)
        {
            var now = _clock();
            var elapsed = mapChannel.WorkerRanAt.TryGetValue(worker, out var last) ? Math.Max(0, now - last) : 0;

            mapChannel.WorkerRanAt[worker] = now;

            return elapsed;
        }

        /// <summary>
        /// The shots the clients' input fired this tick that land at once, on every map, landed
        /// before the replies go out (MissileManager.ResolveShotsDueNow). Run by the main loop
        /// between reading the clients and sending to them.
        /// </summary>
        public void ResolveShotsDueNow()
        {
            foreach (var mapChannel in MapChannelArray.Values
                         .Concat(_privateInstances.Snapshot())
                         .Distinct()
                         .ToArray())
                if (mapChannel.QueuedMissiles.Count > 0)
                    Guard("MissileManager.ResolveShotsDueNow", mapChannel, () => MissileManager.Instance.ResolveShotsDueNow(mapChannel));
        }

        public void MapChannelWorker(long delta)
        {
            Timer.Update(delta);

            PartyManager.Instance.ExpireHeldMembers();

            // Clan feuds whose time is up.
            Guard("ClanFeuds.Worker", null, () => ClanFeuds.Instance.Worker());

            // Duel challenges that lapsed, duels whose time is up and duelists too far apart.
            Guard("Duels.Worker", null, () => Duels.Instance.Worker());

            // Squad wargame challenges that lapsed and squad wargames whose time is up.
            Guard("SquadWargames.Worker", null, () => SquadWargames.Instance.Worker());

            // Kill streaks whose eight seconds are up.
            Guard("KillStreaks.Worker", null, KillStreaks.Worker);

            // The clips of weapons fired since they were last written, every fifteen seconds.
            Guard("WeaponClips.Worker", null, WeaponClips.Worker);

            // Shared copies of a map that have stood empty long enough are closed.
            if (Timer.IsTriggered("SharedInstances"))
            {
                Guard("MapChannelManager.SharedInstanceWorker", null, SharedInstanceWorker);

                // The squad instances: the weekly reset, when its time has come.
                Guard("MapChannelManager.SquadInstanceWorker", null, SquadInstanceWorker);

                // The clans' control points: their pay, and their weekly reset.
                Guard("ControlPoints.ClanWorker", null, () => ControlPoints.Instance.ClanWorker());
            }

            // Server-wide lists, ticked once. These used to run inside the per-map loop below,
            // guarded by that map having players, so with N populated maps every auto-fire
            // timer and every dropship advanced N times per tick.
            //
            // Every tick, not on a 100 ms timer of its own: the loop's ticks run a little
            // under or over 100 ms, and a tick that came in under did not trip the timer, so
            // its delta never reached the fire timers - held fire ran slow by every short tick,
            // on top of the whole-refire reset AutoFireTimerDoWork used to make.
            Guard("ManifestationManager.AutoFireTimerDoWork", null, () => ManifestationManager.Instance.AutoFireTimerDoWork(delta));

            foreach (var mapChannel in MapChannelArray.Values
                         .Concat(_privateInstances.Snapshot())
                         .Distinct()
                         .ToArray())
            {

                mapChannel.MapChannelElapsed += delta;
                Guard("DynamicObjectManager.DropshipsWorker", mapChannel, () => DynamicObjectManager.Instance.DropshipsWorker(mapChannel, delta));

                // Passage teleports whose teleport-out effect has played (SecretPassages).
                Guard("DynamicObjectManager.PassagesWorker", mapChannel, () => DynamicObjectManager.Instance.PassagesWorker(mapChannel));

                // A /killmap asked for since the last tick: done here, between thinks.
                Guard("MapReset.Worker", mapChannel, () => MapReset.Worker(mapChannel));

                // The /suicide countdowns on this map: run out, or called off (Suicide).
                Guard("Suicide.Worker", mapChannel, () => Suicide.Worker(mapChannel));

                // Everyone who has been sent into this map since the last tick goes onto its list.
                //
                // This used to move one client per map per second (a 1000 ms timer, one Dequeue),
                // a pace carried over from the original server, where the dequeue did the work of
                // bringing a player in. Here MapLoaded does that work, and does not wait for the
                // dequeue: a player is registered, in the cells and walking about as soon as their
                // client has loaded. The list is only how the per-player workers find them -
                // visibility, regeneration, inactivity, map links, regions, and the removal pass
                // that takes out a player whose connection has dropped - so after a restart with a
                // few hundred players coming back to one map, the last of them spent minutes in
                // the world with a frozen view of it, no regeneration, and nothing to notice them
                // leave. The workers already pass over a client that is still loading, which is
                // what most dequeued clients were even at one a second.
                while (mapChannel.QueuedClients.Count > 0)
                {
                    var queued = mapChannel.QueuedClients.Dequeue();

                    if (queued != null && !mapChannel.ClientList.Contains(queued))
                        mapChannel.ClientList.Add(queued);
                }

                if (mapChannel.ClientList.Count > 0)
                {
                    // Rushing Blow: the charging players carried a step on, every tick, before
                    // the blows whose windup is up are resolved.
                    Guard("AbilityManager.ChargeWorker", mapChannel, () => AbilityManager.Instance.ChargeWorker(mapChannel));

                    // Kael rushing blow: the blows whose charge is over.
                    Guard("KaelRushingBlow.Worker", mapChannel, () => KaelRushingBlow.Worker(mapChannel));

                    // Creature bombs, death blasts and self-destructs whose time has come.
                    Guard("CreatureBombs.Worker", mapChannel, () => CreatureBombs.Worker(mapChannel));
                    Guard("JuggernautBlackhole.Worker", mapChannel, () => JuggernautBlackhole.Worker(mapChannel));

                    // Creature heals, repairs and revives whose windup is up.
                    Guard("CreatureSupport.Worker", mapChannel, () => CreatureSupport.Worker(mapChannel));

                    // Summoned turrets and pets whose time is up; grubs out of their cocoons.
                    Guard("CreatureSummons.Worker", mapChannel, () => CreatureSummons.Worker(mapChannel));

                    // Linkers' channels whose windup is done, and the boosts that have run out.
                    Guard("CreatureBuffs.Worker", mapChannel, () => CreatureBuffs.Worker(mapChannel));

                    // Creature actions that are not missiles, whose windup is done.
                    Guard("CreatureWindups.Worker", mapChannel, () => CreatureWindups.Worker(mapChannel));

                    // Miasmas whose time as a cloud is up coalesce.
                    Guard("CreatureMiasma.Worker", mapChannel, () => CreatureMiasma.Worker(mapChannel));

                    // Fithik egg clusters someone has walked onto hatch, and grow back.
                    Guard("FithikEggClusters.Worker", mapChannel, () => FithikEggClusters.Worker(mapChannel));

                    // The Ojasa Atta Hive's story, in each copy of it.
                    Guard("OjasaHive.Worker", mapChannel, () => OjasaHive.Worker(mapChannel));

                    // The Kardash Atta Colony's console, transducers and Bane at the Queen, in each copy of it.
                    Guard("KardashAttaColony.Worker", mapChannel, () => KardashAttaColony.Worker(mapChannel));

                    // The Phanin Research Facility's mainframes, doors, consoles, crates and caged Atta, in each copy of it.
                    Guard("PhaninResearch.Worker", mapChannel, () => PhaninResearch.Worker(mapChannel));

                    // The Brann Water Refinery's Lagda, locked doors, modules, bombs, skybridge, pods and chairs, in each copy of it.
                    Guard("BrannWaterRefinery.Worker", mapChannel, () => BrannWaterRefinery.Worker(mapChannel));

                    // The Treeback Camp's computer, Bagby, gate, leaders, conduits, Markinson and harvester, in each copy of it.
                    Guard("TreebackCamp.Worker", mapChannel, () => TreebackCamp.Worker(mapChannel));

                    // The Turpis Refinery's holding cells and their panel, in each copy of it.
                    Guard("TurpisRefinery.Worker", mapChannel, () => TurpisRefinery.Worker(mapChannel));

                    // Tahrendra Base's barracks, crates, teleporters, Warden Bots, Donnaway and the wormhole, in each copy of it.
                    Guard("TahrendraBase.Worker", mapChannel, () => TahrendraBase.Worker(mapChannel));

                    // The Bane Conscription Facility's front field, bombs, teleporter, Atta pit, Enslaver, cells and queen, in each copy of it.
                    Guard("ConscriptionFacility.Worker", mapChannel, () => ConscriptionFacility.Worker(mapChannel));
                    Guard("TampeiiDoors.Worker", mapChannel, () => TampeiiDoors.Worker(mapChannel));
                    Guard("TampeiiPatch.Worker", mapChannel, () => TampeiiPatch.Worker(mapChannel));
                    Guard("OmegaLabs.Worker", mapChannel, () => OmegaLabs.Worker(mapChannel));

                    // Guardian Prominence's jamming towers, the Chamber of Eternity's door, the Juggernauts and the reinforcements, in each copy of it.
                    Guard("GuardianProminence.Worker", mapChannel, () => GuardianProminence.Worker(mapChannel));

                    // The Lamna Armory's laser gates, its terminal, Vanduahl's death and Kwel, in each copy of it.
                    Guard("LamnaArmory.Worker", mapChannel, () => LamnaArmory.Worker(mapChannel));

                    // The Caves of Donn's story, in each copy of them.
                    Guard("CavesOfDonn.Worker", mapChannel, () => CavesOfDonn.Worker(mapChannel));

                    // The Devil's Den's teleporters, bombs, door, howitzers, Fransisco and counted machinery, in each copy of it.
                    Guard("DevilsDen.Worker", mapChannel, () => DevilsDen.Worker(mapChannel));

                    // Pravus Research Facility's story, in each copy of it.
                    Guard("PravusResearchFacility.Worker", mapChannel, () => PravusResearchFacility.Worker(mapChannel));

                    // Crater Lake Research Facility's story, in each copy of it.
                    Guard("CraterLakeFacility.Worker", mapChannel, () => CraterLakeFacility.Worker(mapChannel));

                    // The Energy Weapon Center's reactors, generator, coils, tanks and Casso, in each copy of it.
                    Guard("EnergyWeaponCenter.Worker", mapChannel, () => EnergyWeaponCenter.Worker(mapChannel));

                    // Magma Caverns' side and story, in each copy of it.
                    Guard("MagmaCaverns.Worker", mapChannel, () => MagmaCaverns.Worker(mapChannel));

                    // Torcastra Prison's alarm, gate, consoles and Airman Hamilton, in each copy of it.
                    Guard("TorcastraPrison.Worker", mapChannel, () => TorcastraPrison.Worker(mapChannel));

                    // Timora Mines' drills, fuel lakes, security, escort and ambush, in each copy of it.
                    Guard("TimoraMines.Worker", mapChannel, () => TimoraMines.Worker(mapChannel));

                    // Purgas Station's holding room, waypoint, Taylor's crew and Deathtribe, in each copy of it.
                    Guard("PurgasStation.Worker", mapChannel, () => PurgasStation.Worker(mapChannel));
                    Guard("NpcSquads.Worker", mapChannel, () => NpcSquads.Worker(mapChannel));

                    // Players held in a corner the client's collision will not let them out of are taken out.
                    Guard("StuckSpots.Worker", mapChannel, () => StuckSpots.Worker(mapChannel));

                    // Maws come up at whoever comes near, and the ones gone back down are taken off.
                    Guard("MawLurk.Worker", mapChannel, () => MawLurk.Worker(mapChannel));

                    // Bane tunnel doors open as a player comes up to one, and close behind them.
                    Guard("TunnelDoors.Worker", mapChannel, () => TunnelDoors.Worker(mapChannel));

                    // The .map's destructible props that are due back, and its tesla coils' zapping.
                    Guard("WorldDestructibles.Worker", mapChannel, () => WorldDestructibles.Worker(mapChannel));
                    Guard("TeslaCoils.Worker", mapChannel, () => TeslaCoils.Worker(mapChannel));

                    // The destructible objects the server put down: back when due, and the creature spawners spawning.
                    Guard("PlacedDestructibles.Worker", mapChannel, () => PlacedDestructibles.Worker(mapChannel));

                    // The usable objects the server put down: back when due, bombs going off, random explosions.
                    Guard("PlacedUsables.Worker", mapChannel, () => PlacedUsables.Worker(mapChannel));

                    // A Bane base's cameras looking, and the alarm's reinforcements.
                    Guard("BaneAlarms.Worker", mapChannel, () => BaneAlarms.Worker(mapChannel));

                    // Minos Caverns' captives, walked out by whoever freed them.
                    Guard("MinosCaverns.Worker", mapChannel, () => MinosCaverns.Worker(mapChannel));

                    // Warnet Caverns' specialists, Brumley's walk, the Queen Lure and its attacks, the hives and Tozid.
                    Guard("WarnetCaverns.Worker", mapChannel, () => WarnetCaverns.Worker(mapChannel));

                    // The lootable containers the server put down: openings due to reset closed again.
                    Guard("WorldContainers.Worker", mapChannel, () => WorldContainers.Worker(mapChannel));

                    // A sky held at one time of day (the Proving Grounds' noon): its time sent again.
                    Guard("SkyClock.Worker", mapChannel, () => SkyClock.Worker(mapChannel));

                    // Crab Mines: seeking, running, going off.
                    Guard("AbilityManager.CrabMineWorker", mapChannel, () => AbilityManager.Instance.CrabMineWorker(mapChannel));

                    // Reality Ripper: taking creatures in, and closing.
                    Guard("AbilityManager.RealityRipperWorker", mapChannel, () => AbilityManager.Instance.RealityRipperWorker(mapChannel));

                    // Trap: shooting, drawing the hate, running out.
                    Guard("AbilityManager.TrapWorker", mapChannel, () => AbilityManager.Instance.TrapWorker(mapChannel));

                    Guard("ActorActionManager.DoWork", mapChannel, () => ActorActionManager.Instance.DoWork(mapChannel, delta));
                    Guard("MissileManager.DoWork", mapChannel, () => MissileManager.Instance.DoWork(mapChannel, delta));

                    // practice dummies a hit knocked back, up again
                    Guard("PracticeTargetManager.Worker", mapChannel, () => PracticeTargetManager.Worker(mapChannel));

                    Guard("BehaviorManager.MapChannelThink", mapChannel, () => BehaviorManager.Instance.MapChannelThink(mapChannel, delta));

                    // despawn timers, and minions whose master has gone
                    Guard("MinionManager.Worker", mapChannel, () => MinionManager.Instance.Worker(mapChannel, delta));

                    // players whose combat timer has run out
                    Guard("ManifestationManager.CombatWorker", mapChannel, () => ManifestationManager.Instance.CombatWorker(mapChannel));

                    // players whose equipment changed: what its modules give them now
                    Guard("ItemModuleBonuses.Worker", mapChannel, () => ItemModuleBonuses.Worker(mapChannel));

                    // CellManager worker
                    if (Timer.IsTriggered("CellUpdateVisibility"))
                        Guard("CellManager.DoWork", mapChannel, () => CellManager.Instance.DoWork(mapChannel));

                    // check for objects
                    if (Timer.IsTriggered("CheckForObjects"))
                    {
                        var sinceObjects = SinceLastRun(mapChannel, "CheckForObjects");
                        Guard("DynamicObjectManager.DynamicObjectWorker", mapChannel, () => DynamicObjectManager.Instance.DynamicObjectWorker(mapChannel, sinceObjects));
                    }

                    // check for creatures: the pools' respawn clocks and the Bane teleporters,
                    // by the time since this last ran here (SinceLastRun)
                    if (Timer.IsTriggered("CheckForCreatures"))
                    {
                        var sinceCreatures = SinceLastRun(mapChannel, "CheckForCreatures");
                        Guard("SpawnPoolManager.SpawnPoolWorker", mapChannel, () => SpawnPoolManager.Instance.SpawnPoolWorker(mapChannel, sinceCreatures));
                    }

                    // check for mapTriggers
                    if (Timer.IsTriggered("CheckForMapTriggers"))
                    {
                        Guard("MapTriggerManager.TriggersProximityWorker", mapChannel, () => MapTriggerManager.Instance.TriggersProximityWorker(mapChannel));

                        // hospitals gained by walking up to them
                        Guard("Hospitals.Worker", mapChannel, () => Hospitals.Worker(mapChannel));

                        // control points: in service once the garrison is down, lost when its own is
                        Guard("ControlPoints.Worker", mapChannel, () => ControlPoints.Instance.Worker(mapChannel));

                        // a battleground's match: its teams kept where they may be, its clock and its points
                        Guard("Battlegrounds.Worker", mapChannel, () => Battlegrounds.Instance.Worker(mapChannel));

                        // zone borders and instance doors: anyone standing in one leaves the map
                        Guard("MapLinkManager.Worker", mapChannel, () => MapLinkManager.Instance.Worker(mapChannel));

                        // ambient/music/sky/minimap regions: tell whoever changed region
                        Guard("RegionManager.Worker", mapChannel, () => RegionManager.Instance.Worker(mapChannel));

                        // the tutorials the server raises: the HUD's after an arrival, a control point's on coming near one
                        Guard("Tutorials.Worker", mapChannel, () => Tutorials.Worker(mapChannel));
                    }

                    // check for effects (buffs)
                    if (Timer.IsTriggered("ClientEffectUpdate"))
                    {
                        Guard("GameEffectManager.DoWork", mapChannel, () => GameEffectManager.Instance.DoWork(mapChannel, delta));

                        // Fire Support's beacons: their blasts and napalm pools.
                        Guard("AbilityManager.FireSupportWorker", mapChannel, () => AbilityManager.Instance.FireSupportWorker(mapChannel));

                        // EMP bombs: their blasts, and the spent ones taken away.
                        Guard("AbilityManager.PlacedBombWorker", mapChannel, () => AbilityManager.Instance.PlacedBombWorker(mapChannel));

                        // Mag flash grenades: their flashes, and the spent ones taken away.
                        Guard("AbilityManager.FlashGrenadeWorker", mapChannel, () => AbilityManager.Instance.FlashGrenadeWorker(mapChannel));

                        // The pools propellant guns leave: their ticks and their burning out.
                        Guard("PropellantPools.Worker", mapChannel, () => PropellantPools.Worker(mapChannel));

                        // Toys: rockets and fireworks taken away once they are done, pets whose owner has gone.
                        Guard("AbilityManager.ToyWorker", mapChannel, () => AbilityManager.Instance.ToyWorker(mapChannel));

                        // Dropship beacons: settled, sent away, and the travel window for the squad in reach.
                        Guard("DropshipBeacons.Worker", mapChannel, () => DropshipBeacons.Worker(mapChannel));

                        // Resupply bots: taken away in their time, or when their owner has gone.
                        Guard("ResupplyBots.Worker", mapChannel, () => ResupplyBots.Worker(mapChannel));

                        // Personal Waypoints: taken away in their time, and the waypoint window for whoever they are for.
                        Guard("PersonalWaypoints.Worker", mapChannel, () => PersonalWaypoints.Worker(mapChannel));

                        // Scatterbombs: the spent bombs are taken away once their blasts have played.
                        Guard("AbilityManager.ScatterbombWorker", mapChannel, () => AbilityManager.Instance.ScatterbombWorker(mapChannel));

                        // Tactical Retreat: the Rangers whose vanishing effect has played, sent back.
                        Guard("AbilityManager.ReturnWorker", mapChannel, () => AbilityManager.Instance.ReturnWorker(mapChannel));

                        // Cadaver Immolation: the bodies whose delay is up.
                        Guard("AbilityManager.CorpseWorker", mapChannel, () => AbilityManager.Instance.CorpseWorker(mapChannel));

                        // Hortimonculus: the plants' healing, protection and decay.
                        Guard("AbilityManager.HortimonculusWorker", mapChannel, () => AbilityManager.Instance.HortimonculusWorker(mapChannel));

                        // Reanimation: the risen whose master has gone, and the spent ones.
                        Guard("AbilityManager.ReanimationWorker", mapChannel, () => AbilityManager.Instance.ReanimationWorker(mapChannel));

                        // Spotter: the spent ones taken away, the fallen let go.
                        Guard("AbilityManager.SpotterWorker", mapChannel, () => AbilityManager.Instance.SpotterWorker(mapChannel));

                        // Mind Control: the frightened kept running, the confused turned on someone new.
                        Guard("AbilityManager.MindControlWorker", mapChannel, () => AbilityManager.Instance.MindControlWorker(mapChannel));

                        // Tactical Evasion: the smoke screens, and the marks a retreat goes back to.
                        Guard("AbilityManager.SmokeWorker", mapChannel, () => AbilityManager.Instance.SmokeWorker(mapChannel));

                        // Shield Drones: the shield raised, held over whoever is under it, and its heal.
                        Guard("ShieldDrone.Worker", mapChannel, () => ShieldDrone.Worker(mapChannel));

                        // Amoeboids: the regurgitated children whose time is up.
                        Guard("AmoeboidVomit.Worker", mapChannel, () => AmoeboidVomit.Worker(mapChannel));

                        // Falls that ended with the player standing still: no Move to end them.
                        Guard("FallDamage.Worker", mapChannel, () => FallDamage.Worker(mapChannel));

                        // Lava: whoever is standing in it burns, moving or not.
                        Guard("LavaDamage.Worker", mapChannel, () => LavaDamage.Worker(mapChannel));

                        // The Bane goo: whoever wades in it is poisoned, moving or not.
                        Guard("RadiationMuck.Worker", mapChannel, () => RadiationMuck.Worker(mapChannel));
                    }

                    // a second's health, armour, power and chi for everyone here
                    if (Timer.IsTriggered("Regenerate"))
                        Guard("ActorManager.Regenerate", mapChannel, () => ActorManager.Instance.Regenerate(mapChannel));

                    _missionScenarioService?.TickMap(mapChannel);

                    // what the players hurt this tick say of it (PlayerVoices)
                    Guard("PlayerVoices.Worker", mapChannel, () => PlayerVoices.Worker(mapChannel));

                    // the players due a save (AutoSave)
                    if (Timer.IsTriggered("AutoSave"))
                        Guard("AutoSave.Worker", mapChannel, () => AutoSave.Worker(mapChannel, Environment.TickCount64));

                    // silences that have run out (Moderation)
                    if (Timer.IsTriggered("MuteExpiry"))
                        Guard("Moderation.Worker", mapChannel, () => Moderation.Worker(mapChannel));

                    // warn idle players and flag long-idle ones for removal below
                    ManifestationManager.Instance.CheckInactivity(mapChannel);

                    // check for players leaving the map: /logout, inactivity, and dropped
                    // connections flagged by Client.Close()
                    //
                    // Every one flagged, not the first: this took one player per map per tick and
                    // stopped, so two hundred connections dropping together from one map - an
                    // ISP blip, the server's own network - took twenty seconds to clear, with each
                    // character still registered, in the cells and fought by creatures meanwhile.
                    // RemovePlayer writes to the database, so a crowd is spread over a few ticks
                    // by RemovalBudgetMs rather than stalling one; the first always goes.
                    RemoveFlaggedPlayers(mapChannel, budgeted: true);
                }
            }
        }

        /// <summary>
        /// Takes every player on every map who is flagged for removal out of the world now, with
        /// no time budget and no player left lingering in a fight (CombatLogout): for a shutdown,
        /// after every connection has been closed. Returns how many.
        /// </summary>
        public int RemoveAllFlaggedPlayers()
        {
            var removed = 0;

            foreach (var mapChannel in MapChannelArray.Values
                         .Concat(_privateInstances.Snapshot())
                         .Distinct()
                         .ToArray())
            {
                foreach (var client in mapChannel.ClientList.ToArray())
                    if (client?.Player != null)
                        client.Player.LingerUntil = 0;

                removed += RemoveFlaggedPlayers(mapChannel, budgeted: false);
            }

            return removed;
        }

        /// <summary>
        /// One map's removal pass: each player flagged for removal (RemoveFromMap) taken out with
        /// RemovePlayer. Budgeted, it stops after RemovalBudgetMs, the first always going.
        /// </summary>
        private int RemoveFlaggedPlayers(MapChannel mapChannel, bool budgeted)
        {
            var removalFrom = System.Diagnostics.Stopwatch.GetTimestamp();
            var removed = 0;

            foreach (var client in mapChannel.ClientList.ToArray())
                if (client != null && client.Player.RemoveFromMap)
                {
                    // Dropped mid-fight and still in it (CombatLogout): a later tick.
                    if (CombatLogout.Holds(client.Player))
                        continue;

                    if (budgeted && removed > 0 && System.Diagnostics.Stopwatch.GetElapsedTime(removalFrom).TotalMilliseconds >= RemovalBudgetMs)
                        break;

                    removed++;

                    // The MainLoop thread has no handler of its own, so an exception
                    // escaping here stops the whole server ticking. Clear the flag
                    // first and drop the entry on failure so a bad removal is logged
                    // once instead of retried - and thrown - on every tick.
                    client.Player.RemoveFromMap = false;

                    try
                    {
                        RemovePlayer(client, true);

                        // A dropped connection's character: whatever else the main loop
                        // would have cleared up for it, which it left to this (CleanupDisconnected).
                        if (client.State == ClientState.Disconnected)
                            CleanupDisconnected(client);
                    }
                    catch (Exception e)
                    {
                        Logger.WriteLog(LogType.Error, $"Failed to remove {client.Player.FamilyName} from map {mapChannel.MapInfo.MapContextId}: {e}");
                        mapChannel.ClientList.Remove(client);

                        if (client.State == ClientState.Disconnected)
                        {
                            try
                            {
                                CleanupDisconnected(client);
                            }
                            catch (Exception inner)
                            {
                                Logger.WriteLog(LogType.Error, $"And clearing up after {client.Player.FamilyName} threw as well: {inner}");
                            }
                        }
                    }
                }

            return removed;
        }

        /// <summary>How long one map's removal pass may run in a tick before the rest wait for the next; see MapChannelWorker.</summary>
        private const double RemovalBudgetMs = 50;

        /// <summary>The account level whose clients get EnableDevCommands when they enter the world.</summary>
        public const GmLevel DevCommandsLevel = GmLevel.GameMaster;

        /// <summary>Whether this client is to get EnableDevCommands now: a GM's, not sent it yet.</summary>
        public static bool ShouldEnableDevCommands(Client client) =>
            client?.AccountEntry != null && !client.DevCommandsSent && client.AccountEntry.Level >= (byte)DevCommandsLevel;

        public void MapLoaded(Client client)
        {
            lock (client.SyncRoot)
                InitializeLoadedMap(client);
        }

        private void InitializeLoadedMap(Client client)
        {
            // Only in answer to a Wonkavate, and once for each. Nothing was checked, and this is
            // one of the methods a connection may call from outside the world - the loading
            // screen is where it comes from - so it could be sent from anywhere, any number of
            // times, and every path below assumes a player who is arriving.
            //
            // From the character screen after a logout it put the character back in the world:
            // registered, in its old map's cells and introduced to everyone there, but on no map's
            // client list, which is the only place the removal that follows a dropped connection is
            // looked for. Once the connection closed, the character stayed where it was, frozen,
            // for as long as the server ran. A second one during a dropship arrival built a second
            // arrival dropship; the first landed the player, and the second found them already in
            // the world and took itself for a departure with nowhere to go - MapChannelArray[0], a
            // KeyNotFoundException at the top of the map channel worker, on every tick after,
            // because the dropship was only removed at the end of the phase that threw.
            //
            // The state has to agree as well as the flag: a pending load can be overtaken by
            // something else changing the state before the client answers.
            if (client.PendingTransfer != null && CheckTransferTimeout(client))
                return;

            if (!client.AwaitingMapLoaded ||
                (client.State != ClientState.Loading &&
                    !IsExpectedTransferMapLoad(client)))
            {
                Logger.WriteLog(LogType.Security,
                    $"AccountId = {client.AccountEntry?.Id} sent MapLoaded in state {client.State} with {(client.AwaitingMapLoaded ? "a" : "no")} map load pending; ignored.");
                return;
            }

            if (client.State == ClientState.Loading &&
                (client.Player?.MapChannel == null ||
                    client.LoadingMap != client.Player.MapChannel.MapInfo.MapContextId))
            {
                Logger.WriteLog(LogType.Security, "Ignored MapLoaded for a mismatched map.");
                return;
            }

            client.AwaitingMapLoaded = false;
            RemoveQueuedClient(client.Player.MapChannel, client);

            if (client.State == ClientState.Teleporting)
            {
                if (client.PendingTransfer?.IsMapLink == true)
                {
                    CompleteMapLinkTransfer(client);
                    return;
                }

                var mapChannel = client.Player.MapChannel;
                if (!DynamicObjectManager.Instance.CompleteMapLoadTransfer(client))
                    return;

                var dropship = new Dropship(
                    TargetCategory.Friendly,
                    DropshipType.Teleporter,
                    client,
                    DropshipRole.Arrival);

                // Already over the pad, beam on: see Dropship.ArriveOverhead.
                dropship.ArriveOverhead();
                client.Player.MapChannel = mapChannel;
                client.Player.MapContextId = dropship.Client.LoadingMap;

                if (!mapChannel.ClientList.Contains(client))
                    mapChannel.ClientList.Add(client);

                CellManager.Instance.AddToWorld(client.Player.MapChannel, dropship);
                DynamicObjectManager.Instance.Dropships.Add(dropship.EntityId, dropship);
                CommunicatorManager.Instance.LoginOk(dropship.Client);
                ServerFlagManager.Instance.SendFlags(client);

                // The manifestation, its items and its entity registrations survive the map
                // change; the client's picture of them does not. Show it what the server
                // already has rather than loading and registering it all a second time, and
                // recompute the stats without the full reset that healed the player.
                InventoryManager.Instance.ResendForMap(client);
                _refreshStats(client, false);

                CellManager.Instance.AddToWorld(dropship.Client); // will introduce the player to all clients, including the current owner
                MapLinkManager.Instance.PlayerEnteredMap(client);

                // Not down yet: held faded out - the PreTeleport fade they boarded with, which
                // lasts until a TeleportArrival stops it - under the ship's beam. Their own client
                // beams them down as it leaves the loading screen (wonkavator.py OnExitState),
                // everyone else's when the ship says so (Dropship.OverheadBeamMs).
                CellManager.Instance.CellCallMethod(dropship.Client.Player.MapChannel, dropship.Client.Player, new PreTeleportPacket(TeleportType.Default));
                client.CallMethod(SysEntity.ClientMethodId, new RequestMovementBlockPacket());
                _assignPlayer(client);

                // The buffs brought from the map left go on when the ship sets the player down
                // (DynamicObjectManager, phase 4): until then the player is Teleporting, and an
                // attach sent around them leaves out their own client.

                // And the padlock on a locked wagered item.
                InventoryManager.SyncWagerLock(client.Player);

                // A battleground's teams, clock and scoreboard.
                Battlegrounds.Instance.PlayerEntered(client);
                Tutorials.PlayerEntered(client);

                // And what they sold before the ride, still to be bought back.
                NpcManager.Instance.ResendBuyback(client);

                CommunicatorManager.Instance.PlayerEnterMap(dropship.Client);

                return;
            }

            client.State = ClientState.Ingame;
            ManifestationManager.Instance.ResetInactivity(client);
            InventoryManager.Instance.InitForClient(client);
            ManifestationManager.Instance.UpdateStatsValues(client, true);
            client.Player.Attributes[Attributes.Chi].Current = 0;

            // Worked out on full; a character just loaded goes back to what it left with.
            RelogVitals.ApplyVitals(client.Player);

            // register new Player
            EntityManager.Instance.RegisterEntity(client.Player.EntityId, EntityType.Character);
            EntityManager.Instance.RegisterPlayer(client.Player.EntityId, client.Player);
            EntityManager.Instance.RegisterActor(client.Player.EntityId, client.Player);
            CommunicatorManager.Instance.LoginOk(client);

            // Before anything the player can act on: the client asks its own flag set whether to
            // offer a feature, and an empty set means the feature is simply missing.
            ServerFlagManager.Instance.SendFlags(client);

            // Map diagnostics are available on demand through .maperrors and the server log.
            // Intentional world-combat overlaps must not interrupt login or zoning with a modal dialog.

            // A GM's client gets its developer commands, once per connection: see
            // EnableDevCommandsPacket for what a client needs to do anything with it.
            if (ShouldEnableDevCommands(client))
            {
                client.CallMethod(SysEntity.ClientMethodId, new EnableDevCommandsPacket());
                client.DevCommandsSent = true;
            }

            CellManager.Instance.AddToWorld(client); // will introduce the player to all clients, including the current owner

            // Before the first link check: a player who arrives through a pass is standing in
            // the gate on this side, and must walk out of it before it can send them back.
            MapLinkManager.Instance.PlayerEnteredMap(client);
            ManifestationManager.Instance.AssignPlayer(client);

            // The Rez Trauma and no-healing a character just loaded left with, as its client now
            // has its actor to show them on (nothing on any other arrival).
            RelogVitals.RestorePenalties(client, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());

            // The padlock on a wagered item that is locked in its slot: on every arrival, the
            // effects of the map left having gone with it.
            InventoryManager.SyncWagerLock(client.Player);

            // A battleground's teams, clock and scoreboard.
            Battlegrounds.Instance.PlayerEntered(client);
            Tutorials.PlayerEntered(client);

            // Why a character that left the world on a map of several copies is outside it.
            ShowArrivalNotice(client);

            // The buffs brought from the map left (nothing on a login): after the player is in
            // the cells and their own client has its actor's info, so the attach reaches it and
            // everyone around.
            EffectCarry.Restore(client);

            // The Recently Sold list: what is still to be bought back after a map change, or a
            // clean one on a login.
            NpcManager.Instance.ResendBuyback(client);

            ClanManager.Instance.InitializePlayerClanData(client);
            InventoryManager.Instance.InitClanInventory(client);

            // The clan's feuds, for the tracker and the Clan Warfare list: after a login the client
            // knows of none, and after a map link this only refreshes them.
            ClanFeuds.Instance.PlayerEnteredWorld(client);

            _enterMapChannels(client);
            PartyManager.Instance.PlayerEnteredWorld(client);

            // A character saved below the map's floor - out of the world when they left it - is put
            // back; any other is noted as where they arrived.
            SafetyFloor.OnEnteredWorld(client);
        }

        private static bool IsExpectedTransferMapLoad(Client client)
        {
            var transfer = client.PendingTransfer;
            return client.State == ClientState.Teleporting && transfer?.HasDeparted == true &&
                client.LoadingMap == transfer.DestinationMap.MapInfo.MapContextId &&
                client.Player?.MapChannel == transfer.DestinationMap;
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
                if (CellManager.Instance.IsInWorld(client))
                    CellManager.Instance.RemoveFromWorld(client);
                client.RestoreTransferOrigin();
                DynamicObjectManager.Instance.CleanupClientDropships(client);
                _disconnect(client);
                return true;
            }
        }

        private void CompleteMapLinkTransfer(Client client)
        {
            var transfer = client.PendingTransfer;
            if (transfer?.IsMapLink != true || !IsExpectedTransferMapLoad(client))
                return;

            var map = transfer.DestinationMap;
            try
            {
                _updateCharacter(client, CharacterUpdate.Position, null);
            }
            catch (Exception error) when (error is DbUpdateException || error is DbException)
            {
                Logger.WriteLog(LogType.Error, $"Unable to persist player transfer: {error.Message}");
                CellManager.Instance.RemoveFromWorld(client);
                map.ClientList.RemoveAll(member => member == client);
                client.RestoreTransferOrigin();
                _disconnect(client);
                return;
            }

            if (!map.ClientList.Contains(client))
                map.ClientList.Add(client);

            InventoryManager.Instance.ResendForMap(client);
            _refreshStats(client, false);
            CellManager.Instance.AddToWorld(client);
            MapLinkManager.Instance.PlayerEnteredMap(client);
            _assignPlayer(client);

            // As on any arrival: the padlock of a locked wagered item, the buyback list, the
            // clan's feuds.
            InventoryManager.SyncWagerLock(client.Player);
            NpcManager.Instance.ResendBuyback(client);
            ClanFeuds.Instance.PlayerEnteredWorld(client);
            Battlegrounds.Instance.PlayerEntered(client);
            Tutorials.PlayerEntered(client);

            client.PendingTransfer = null;
            client.State = ClientState.Ingame;

            // And the buffs carried over, now the player is in the world: an attach sent around a
            // player who is still Teleporting leaves out their own client, which then never
            // showed them, nor let a buff be right-clicked off.
            EffectCarry.Restore(client);
            ResumeMissionScenes(client);
            ManifestationManager.Instance.FinishArrival(client);
            ManifestationManager.Instance.ResetInactivity(client);
            client.CallMethod(SysEntity.ClientMethodId, new UnrequestMovementBlockPacket());
            _enterMapChannels(client);
            SafetyFloor.OnEnteredWorld(client);
            if (transfer.ReleaseOwnedPrivateInstancesForCharacterId != 0)
                ReleaseOwnedPrivateInstances(transfer.ReleaseOwnedPrivateInstancesForCharacterId);
        }

        public void PassClientToCharacterSelection(Client client)
        {
            // ToDo
            /*if (ClientsGameMainCount >= MAX_GAMEMAIN_CLIENTS)
            {
                // force disconnect
                closesocket(cgm->socket);
                //free(cgm);
                return;
            }*/
            CharacterManager.Instance.StartCharacterSelection(client);
            //Increase count and return struct
            //ClientsGameMainCount++;
        }
        public void PassClientToMapInstance(Client client)
        {
            var mapInstance = client.Player.MapChannel;
            if (client.State == ClientState.Loading && mapInstance.QueuedClients.Contains(client))
            {
                Logger.WriteLog(LogType.Network, "Ignored duplicate map-load request.");
                return;
            }
            client.LoadingMap = mapInstance.MapInfo.MapContextId;
            client.CallMethod(SysEntity.ClientMethodId, new PreWonkavatePacket());
            client.CallMethod(SysEntity.CurrentInputStateId, new WonkavatePacket
               (
                   mapInstance.MapInfo.MapContextId,
                   mapInstance.InstanceId,
                   mapInstance.MapInfo.MapVersion,
                    client.Player.Position,
                   (float)client.Player.Rotation
               ));

            client.State = ClientState.Loading;
            client.AwaitingMapLoaded = true;
            client.Player.MapChannel.QueuedClients.Enqueue(client);
        }

        internal static void RemoveQueuedClient(MapChannel map, Client client)
        {
            if (map == null)
                return;

            var count = map.QueuedClients.Count;
            for (var i = 0; i < count; i++)
            {
                var queued = map.QueuedClients.Dequeue();
                if (queued != client)
                    map.QueuedClients.Enqueue(queued);
            }
        }

        internal static void PruneQueuedClients(MapChannel map)
        {
            var count = map.QueuedClients.Count;
            var retained = new HashSet<Client>();
            for (var i = 0; i < count; i++)
            {
                var queued = map.QueuedClients.Dequeue();
                if (queued?.State == ClientState.Loading && queued.Player?.MapChannel == map && retained.Add(queued))
                    map.QueuedClients.Enqueue(queued);
            }
        }

        internal void CleanupDisconnected(Client client)
        {
            var player = client.Player;
            if (player == null)
                return;

            // A character flagged for removal and still on a map's list is that map's worker's:
            // it takes them out with RemovePlayer - the position, cooldowns, health and death
            // penalties saved, a dead player sent to their hospital - and then comes back here.
            // This used to run first whenever the connection closed during a tick, after that
            // tick's worker: the character was taken out without any of the saves, and a body
            // left in a fight it dropped out of (CombatLogout) vanished at once.
            if (IsLeftToWorker(client))
                return;

            // A character still in the world that no worker will come for - between maps, on a
            // loading screen - leaves it here, with the same saves (RemoveStrandedPlayer). What
            // follows clears up after either.
            RemoveStrandedPlayer(client);

            // Whatever clip was not written on the way out of their last map (WeaponClips).
            WeaponClips.SaveFor(client);

            ManifestationManager.Instance.RemovePlayerCharacter(client);
            if (player.ClanId != 0)
                ClanManager.Instance.RemovePlayer(client);
            DynamicObjectManager.Instance.CleanupClientDropships(client);
            CommunicatorManager.Instance.LeaveMapChannels(client);

            foreach (var map in MapChannelArray.Values.Concat(_privateInstances.Snapshot()).Distinct())
            {
                CellManager.Instance.DetachClient(map, client);
                map.ClientList.RemoveAll(member => member == client);
                RemoveQueuedClient(map, client);
                DetachMissionScenes(client, map);
            }

            var inventoryIds = player.Inventory.PersonalInventory.Concat(player.Inventory.HomeInventory)
                .Concat(player.Inventory.EquippedInventory).Concat(player.Inventory.WeaponDrawer).Distinct();
            foreach (var id in inventoryIds.Where(id => id != 0))
                if (EntityManager.Instance.Items.ContainsKey(id))
                    EntityManager.Instance.ReleaseEntity(id, EntityType.Item);
            player.Inventory = new Inventory();

            if (EntityManager.Instance.Players.TryGetValue(player.EntityId, out var registered) && registered == player)
                EntityManager.Instance.ReleaseEntity(player.EntityId, EntityType.Character);

            player.Cells = CellManager.EmptyMatrix();
            player.MapChannel = null;
            player.RuntimeMapChannel = null;
            player.RemoveFromMap = false;
            ReleaseOwnedPrivateInstances(player.Id);
            player.Disconected = true;
        }

        /// <summary>
        /// Whether a map worker will take this client's character out: flagged for removal and on
        /// the list of a map the worker visits.
        /// </summary>
        private bool IsLeftToWorker(Client client)
        {
            var player = client.Player;

            if (player == null || !player.RemoveFromMap)
                return false;

            foreach (var map in MapChannelArray.Values.Concat(_privateInstances.Snapshot()))
                if (map?.ClientList != null && map.ClientList.Contains(client))
                    return true;

            return false;
        }

        internal void DetachMissionScenes(Client client, MapChannel map) =>
            _missionScenarioService?.Detach(client, map);

        internal void ResumeMissionScenes(Client client) => _missionScenarioService?.Resume(client);

        /// <summary>
        /// Moves an ingame player to a position on any loaded map by way of the loading screen:
        /// out of the current map channel, then Wonkavate into the new one. Summon and .teleport
        /// each had a copy of this that forgot to point the player at the new map, so when the
        /// client answered with MapLoaded it was added to the OLD map's cells at its OLD position.
        /// Everyone there saw a frozen ghost, its broadcasts went to the wrong map, and the first
        /// cell crossing on the new map indexed the old map's cell table with new-map seeds and
        /// threw KeyNotFoundException on the main loop.
        /// </summary>
        /// <returns>false when the map is not loaded or the player is not in a state to move.</returns>
        public bool ChangeMap(Client client, uint mapContextId, Vector3 position, float orientation)
        {
            if (!MapChannelArray.TryGetValue(mapContextId, out var mapChannel))
                return false;

            // A map entered as a squad's instance: theirs, not the map's own channel.
            if (IsSquadInstanceMap(mapContextId))
                return EnterSquadInstance(client, mapContextId, position, orientation, byDoor: false);

            return ChangeMap(client, mapChannel, position, orientation);
        }

        internal bool ChangeMap(
            Client client,
            MapChannel destinationMap,
            Vector3 position,
            float orientation,
            uint releaseOwnedPrivateInstancesForCharacterId = 0)
        {
            lock (client.SyncRoot)
            {
                if (client.Player == null || client.State != ClientState.Ingame ||
                    client.PendingTransfer != null || !CellManager.Instance.IsInWorld(client) ||
                    destinationMap == null ||
                    !CellManager.TryGetCellCoordinates(position, out _, out _))
                    return false;

                var timeout = client.Server?.Config.GameConfig.TransferTimeoutSeconds ??
                    Config.GameConfig.DefaultTransferTimeoutSeconds;
                if (timeout <= 0)
                    return false;

                var origin = client.Player.MapChannel;
                client.PendingTransfer = new PlayerTransfer
                {
                    OriginMap = origin,
                    OriginPosition = client.Player.Position,
                    OriginRotation = client.Player.Rotation,
                    DestinationMap = destinationMap,
                    DestinationPosition = position,
                    DestinationRotation = orientation,
                    Deadline = checked(_clock() + timeout * 1000L),
                    IsMapLink = true,
                    HasDeparted = true,
                    ReleaseOwnedPrivateInstancesForCharacterId = releaseOwnedPrivateInstancesForCharacterId
                };

                client.State = ClientState.Teleporting;
                LeaveForTransfer(client, origin);

                client.Player.MapChannel = destinationMap;
                client.Player.MapContextId = destinationMap.MapInfo.MapContextId;
                client.SetWorldPosition(position, orientation);
                client.LoadingMap = destinationMap.MapInfo.MapContextId;
                client.CallMethod(SysEntity.ClientMethodId, new RequestMovementBlockPacket());
                client.CallMethod(SysEntity.ClientMethodId, new PreWonkavatePacket());
                client.CallMethod(SysEntity.CurrentInputStateId, new WonkavatePacket(
                    destinationMap.MapInfo.MapContextId,
                    destinationMap.InstanceId,
                    destinationMap.MapInfo.MapVersion,
                    position,
                    orientation));
                client.AwaitingMapLoaded = true;
                return true;
            }
        }

        /// <summary>
        /// Takes a player who is changing maps off the map they leave, by map link (ChangeMap) or
        /// by dropship (DynamicObjectManager, when the departure ship has flown): the steps of
        /// <see cref="RemovePlayer"/> that belong to the map rather than to the world. The
        /// dropship had a copy of its own that had fallen behind - queued actions, weapon and
        /// stance, minions, the pet, the kill streak, weapon clips and the map link and region
        /// rosters all stayed with the player as they flew.
        ///
        /// - The target is an entity of this map, and is dropped.
        /// - The character leaves first: a dead one is taken to their hospital (PlayerDeath), and
        ///   only then are the timed buffs put aside, clocks stopped, to go on again on arrival
        ///   (EffectCarry); every effect then ends with the map, since nobody on the next one was
        ///   told of it and a sprint left running would drain adrenaline unseen.
        /// - Out of weapon, stance and follow: the client arrives at peace.
        /// - Minions and the pet are dismissed while they can still be told to go, the kill
        ///   streak ends, and the clips of the weapons fired are saved.
        /// - Off every waypoint, pad, map link and region roster, the map's chat channels, the
        ///   cells, the map's client list and its mission scenes.
        /// </summary>
        /// <param name="objects">The waypoints and pads to leave; DynamicObjectManager.Instance if not given.</param>
        internal void LeaveForTransfer(Client client, MapChannel origin, DynamicObjectManager objects = null)
        {
            client.CallMethod(SysEntity.ClientMethodId, new SetControlledActorIdPacket(null));

            client.Player.Target = 0;
            LootDispenserManager.Instance.RemoveForOwner(origin, client);
            ManifestationManager.Instance.RemovePlayerCharacter(client);
            ActorActionManager.Instance.RemoveActor(client.Player);

            EffectCarry.Stash(client.Player);
            GameEffectManager.Instance.ClearEffects(origin, client.Player);

            client.Player.WeaponReady = false;
            client.Player.InCombatMode = false;
            client.Player.RequestedCombatMode = false;
            client.Player.AutoFireCombatMode = false;
            client.Player.TrackingTargetEntityId = 0;
            MinionManager.Instance.DismissAll(client);
            AbilityManager.DismissPet(client.Player);
            KillStreaks.End(client);
            WeaponClips.SaveFor(client);
            (objects ?? DynamicObjectManager.Instance).ForgetPlayer(origin, client);
            MapLinkManager.Instance.RemovePlayer(client);
            RegionManager.Instance.RemovePlayer(client);
            CommunicatorManager.Instance.LeaveMapChannels(client);
            CellManager.Instance.RemoveFromWorld(client);
            origin.ClientList.RemoveAll(member => member == client);
            DetachMissionScenes(client, origin);
        }

        public void Ping(Client client, double ping)
        {
            client.CallMethod(SysEntity.ClientMethodId, new AckPingPacket(ping));
        }

        /// <summary>
        /// Destroys every item entity a slot list holds, and empties the list with them.
        ///
        /// Emptying it is the point. Destroying an item hands its entity id back to the
        /// EntityManager's free list, which gives that id to the next item created - somebody
        /// else's, moments later - while the slots here went on naming it. A connection that is
        /// no longer in the world still had its four lists: at the character screen after a
        /// logout, or between maps for as long as the client took to answer with MapLoaded. Every
        /// handler that resolves a slot to an entity id resolved those to another player's items,
        /// which was enough to auction, sell, bank or craft with them.
        /// </summary>
        private static void DestroyInventory(Client client, List<ulong> inventory)
        {
            foreach (var entityId in inventory)
                if (entityId != 0)
                    EntityManager.Instance.DestroyPhysicalEntity(client, entityId, EntityType.Item);

            inventory.Clear();
        }

        /// <summary>
        /// Takes a player out of the map: out of the managers that track them, out of the entity
        /// tables and the cells, off the map's client list, and - on a logout - back to the
        /// character screen.
        ///
        /// Every step runs in <see cref="RemovalStep"/>, which logs a failure and goes on to the
        /// next. It used to be one straight run, with the database writes second and the cells
        /// near the end, and the caller clears RemoveFromMap before calling and drops the client
        /// from the list if this throws - so a SqliteException out of the position save (a busy
        /// database, a full disk) or a throw from an effect's OnDetached left a manifestation
        /// registered and standing in its cells with nothing that would ever look at it again.
        /// Worse, if the throw came after the inventories were emptied, every player who later
        /// walked into those cells was introduced to it, and building its entity data indexed
        /// its empty equipment list: the newcomer's MapLoaded threw and they were disconnected,
        /// for as long as the server ran. A step that fails now costs what that step does - a
        /// save, a notice - and the player still leaves.
        ///
        /// Each step also tolerates having been done already (lists emptied, ids unregistered,
        /// cells left), so a second removal of the same player is harmless.
        /// </summary>
        public void RemovePlayer(Client client, bool logout)
        {
            // Out of the mission scenes, and back to where a transfer still under way started,
            // before anything reads which map the player is on.
            RemovalStep(client, "leaving mission scenes", () => DetachMissionScenes(client, client.Player.MapChannel));
            RemovalStep(client, "removing the character", () => ManifestationManager.Instance.RemovePlayerCharacter(client));
            client.RestoreTransferOrigin();
            RemovalStep(client, "removing its dropships", () => DynamicObjectManager.Instance.CleanupClientDropships(client));

            var player = client.Player;
            var mapChannel = player.MapChannel;

            // A target is an entity on this map; the client does not always re-target after a
            // map change, and MissileLaunch refuses cross-map targets, so drop it here.
            player.Target = 0;

            // Position and time played to the database, chat channels left, friends told.
            RemovalStep(client, "leaving chat and saving position", () => CommunicatorManager.Instance.PlayerExitMap(client));

            // unregister mapChannelClient
            RemovalStep(client, "unregistering the character", () =>
            {
                EntityManager.Instance.UnregisterEntity(player.EntityId);
                EntityManager.Instance.UnregisterPlayer(player.EntityId);
                EntityManager.Instance.UnregisterActor(player.EntityId);
            });

            // The clips of the weapons they fired, before the weapons are let go (WeaponClips).
            RemovalStep(client, "saving weapon clips", () => WeaponClips.SaveFor(client));

            // unregister character Inventory
            RemovalStep(client, "releasing the inventory", () =>
            {
                DestroyInventory(client, player.Inventory.EquippedInventory);
                DestroyInventory(client, player.Inventory.HomeInventory);
                DestroyInventory(client, player.Inventory.PersonalInventory);
                DestroyInventory(client, player.Inventory.WeaponDrawer);

                // The auction house's pick-up items are this player's; they are loaded again from
                // their rows on arrival, like the lists above, and were left registered each time.
                DestroyInventory(client, player.Inventory.InboxItems);

                // So is the wagered item.
                if (player.Inventory.WagerItem != 0)
                {
                    EntityManager.Instance.DestroyPhysicalEntity(client, player.Inventory.WagerItem, EntityType.Item);
                    player.Inventory.WagerItem = 0;
                }

                // Listed items are the auction house's (AuctionHouseManager.Listed), which keeps
                // them while the seller is away and gives the same objects back on their next
                // load; the seller's list of them only goes.
                player.Inventory.AuctionItems.Clear();
            });

            // The Recently Sold list lasts the session: a map change keeps it, and the arrival
            // shows it again (NpcManager.ResendBuyback).
            if (logout)
                RemovalStep(client, "discarding the buyback list", () => NpcManager.Instance.DiscardBuybackItems(client));

            RemovalStep(client, "removing queued actions", () => ActorActionManager.Instance.RemoveActor(player));

            // Leaving the world: health, armour, power and the death penalties to the database,
            // while the effects are still on to be read (RelogVitals). After the removal of the
            // character, which takes a dead player to their hospital first.
            if (logout)
                RemovalStep(client, "saving health and death penalties", () => RelogVitals.Save(client));

            // Effects are per map as far as the clients know - nobody on the next map was told
            // about them - and a sprint left running would keep draining adrenaline unseen.
            // A map change keeps the timed buffs aside, clocks stopped, to go on again on arrival
            // (EffectCarry); a logout keeps nothing.
            RemovalStep(client, "clearing effects", () =>
            {
                if (logout)
                    EffectCarry.Drop(player);
                else
                    EffectCarry.Stash(player);

                GameEffectManager.Instance.ClearEffects(mapChannel, player);
            });

            // The weapon is put away with them. A manifestation arriving on a map starts with
            // nothing in its hands - the client transitions to _no_tool and is never told
            // otherwise, since nothing sends WeaponReady on map entry - while this flag lived on
            // the Manifestation, which survives the change. The two then disagreed for the rest
            // of the session: the server thought a weapon was out that the player could see was
            // not, which let a tool action through that the client refuses (basetoolaction.py
            // checks IsWeaponReady) and skipped the draw the fire path performs for itself.
            player.WeaponReady = false;

            // The combat stance goes the same way. The client's manifestation arrives at peace -
            // ClearMap removed it and the new map creates it afresh - but the flag stayed as it
            // was, and AssignPlayer sends it back in ActorInfo (isHoldingCombatMode). A player who
            // zoned in stance was put back into it with a hold, which outlasts the client's own
            // 2.5 s return to peace. The RequestVisualCombatMode that would have cleared it is one
            // the client sends after the server has already set Loading, which is dropped.
            player.InCombatMode = false;
            player.RequestedCombatMode = false;
            player.AutoFireCombatMode = false;

            // And whatever it was following or walking up to: that is on the map being left.
            player.TrackingTargetEntityId = 0;

            // Before the player leaves the cells, while their minions can still be told to go:
            // "Player-controlled subordinates will teleport with their masters, but not change
            // maps." Leaving the map is leaving them behind, so they are dismissed, not orphaned.
            RemovalStep(client, "dismissing minions", () => MinionManager.Instance.DismissAll(client));
            RemovalStep(client, "sending the pet home", () => AbilityManager.DismissPet(client.Player));

            // A kill streak is of the map it was made on.
            RemovalStep(client, "ending the kill streak", () => KillStreaks.End(client));

            // Off every waypoint, pad, station and control point's list of who is at it; nothing
            // else takes a player who left standing on one off it.
            RemovalStep(client, "leaving waypoints and objects", () => DynamicObjectManager.Instance.ForgetPlayer(mapChannel, client));

            RemovalStep(client, "leaving the cells", () => CellManager.Instance.RemoveFromWorld(client));
            RemovalStep(client, "leaving map links", () => MapLinkManager.Instance.RemovePlayer(client));
            RemovalStep(client, "leaving regions", () => RegionManager.Instance.RemovePlayer(client));
            RemovalStep(client, "leaving the clan roster", () => ClanManager.Instance.RemovePlayer(client));
            RemovalStep(client, "leaving looking-for-group", () => LookingForGroupManager.Instance.RemovePlayer(client));
            RemovalStep(client, "cancelling summons", () => SummonManager.Instance.RemovePlayer(client));
            RemovalStep(client, "cancelling trade", () => TradeManager.Instance.RemovePlayer(client));
            RemovalStep(client, "leaving the squad", () => PartyManager.Instance.RemovePlayer(client));
            RemovalStep(client, "closing petitions", () => PetitionManager.Instance.RemovePlayer(client));

            // Leaving the world, not the map: the cooldowns still running go to the database, to
            // be picked up when the character is next loaded.
            if (logout)
                RemovalStep(client, "saving cooldowns", () => ActionReuse.Save(client));

            // The client clears its feud challenge indicators with the world; the next entry,
            // from character select on the same connection too, puts them again.
            if (logout)
                RemovalStep(client, "forgetting feud challenges shown", () => ClanFeuds.PlayerLeftWorld(client));

            if (logout && player.Disconected == false)
            {
                RemovalStep(client, "returning to character selection", () => PassClientToCharacterSelection(client));
                player.Disconected = true;
            }

            // Nothing of the old lists is carried: the next map loads them afresh.
            player.Inventory = new Inventory();

            // remove from list
            mapChannel?.ClientList.Remove(client);
        }

        /// <summary>
        /// One step of <see cref="RemovePlayer"/>. A failure is logged against the player and the
        /// step, and the removal carries on: see RemovePlayer for why no step may stop the rest.
        /// </summary>
        private static void RemovalStep(Client client, string step, Action work)
        {
            try
            {
                work();
            }
            catch (Exception e)
            {
                Logger.WriteLog(LogType.Error, $"Removing {client.Player?.FamilyName} from the world: {step} failed, carrying on with the rest: {e}");
            }
        }

        /// <summary>
        /// Whether any map still lists a connection of this account, on its client list or its
        /// login queue. A connection that has closed stays on its map's list until the worker has
        /// taken its character out of the world, so this is true for exactly as long as a
        /// character of the account may still be there. The private, shared and squad instances
        /// are maps too: a body left in one held the account there as long as one left on a base
        /// map did, but was not found here, so a new login of the account was let in, and the old
        /// body's removal saved its character over the new session's (BR-198).
        /// </summary>
        public bool HoldsClientOf(uint accountId)
        {
            foreach (var mapChannel in MapChannelArray.Values.Concat(_privateInstances.Snapshot()).Distinct())
            {
                foreach (var client in mapChannel.ClientList)
                    if (client?.AccountEntry?.Id == accountId)
                        return true;

                foreach (var client in mapChannel.QueuedClients)
                    if (client?.AccountEntry?.Id == accountId)
                        return true;
            }

            return false;
        }

        /// <summary>
        /// Takes a disconnected player out of the world when no map channel is going to.
        ///
        /// Close() only flags a departing player; the map channel worker acts on the flag, and
        /// looks for it among the clients on its own map's list. A player on no map's list is
        /// never looked at. A journey between maps is exactly that: a map link, a summon, a
        /// teleport or a dropship takes the client off its map's list when it sends the
        /// Wonkavate, and only MapLoaded puts it on the arrival map's, keeping the manifestation
        /// and its items registered in between. A connection that ends on that loading screen -
        /// a crash, Alt+F4, the network, or a load that runs past the transfer deadline
        /// (CheckTransferTimeout), which closes it - has its origin put back by Close() and is
        /// then on no list at all.
        ///
        /// Called from CleanupDisconnected, which the main loop runs for each connection it
        /// drops. A player still registered and on no map's list or login queue is removed here,
        /// the way the worker would have: out of the squad, trade, summons and looking-for-group,
        /// friends told, the position, health, death penalties and cooldowns saved. Any other is
        /// left alone, so nobody is removed twice - and a character on the login queue, which
        /// never arrived and has nothing worked out to save, is not saved over.
        ///
        /// Left uncalled, the squad kept such a member shown online for good (only
        /// PartyManager.RemovePlayer marks one offline, and a leader's lead is passed on only
        /// then), their next login was taken for a map change and sent no squad, and nothing
        /// since the last save was kept: die, revive, step through a map link and close the
        /// client, and the death penalties were gone.
        /// </summary>
        public void RemoveStrandedPlayer(Client client)
        {
            var player = client.Player;

            if (player == null)
                return;

            if (!EntityManager.Instance.Players.TryGetValue(player.EntityId, out var registered) || registered != player)
            {
                // Out of the world already - but a map change keeps what they sold to buy back
                // (RemovePlayer), and a connection lost on its loading screen would leave those
                // items registered for good.
                if (player.Inventory.BuybackItems.Count > 0)
                {
                    try
                    {
                        NpcManager.Instance.DiscardBuybackItems(client);
                    }
                    catch (Exception e)
                    {
                        Logger.WriteLog(LogType.Error, $"Failed to discard the buyback list of disconnected player {player.FamilyName}: {e}");
                    }
                }

                return;
            }

            foreach (var mapChannel in MapChannelArray.Values)
                if (mapChannel.ClientList.Contains(client) || mapChannel.QueuedClients.Contains(client))
                    return;

            foreach (var mapChannel in _privateInstances.Snapshot())
                if (mapChannel.ClientList.Contains(client) || mapChannel.QueuedClients.Contains(client))
                    return;

            player.RemoveFromMap = false;

            try
            {
                RemovePlayer(client, true);
            }
            catch (Exception e)
            {
                Logger.WriteLog(LogType.Error, $"Failed to remove disconnected player {player.FamilyName}, who was on no map's client list: {e}");
            }
        }

        public void RequestLogout(Client client)
        {
            if (client.State != ClientState.Ingame || client.PendingTransfer != null)
            {
                Logger.WriteLog(LogType.Network, "Ignored logout outside the active world state.");
                return;
            }

            // A repeated request restarts the countdown, matching the fresh one the client shows.
            client.MissionConversation = null;
            client.Player.LogoutActive = true;
            client.Player.LogoutRequestedTick = Environment.TickCount64;

            client.CallMethod(SysEntity.ClientMethodId, new LogoutTimeRemainingPacket(LogoutDelayMs));
        }

        public MapInstance GetMapInstance(uint mapContextId)
        {
            // TODO support additional maps
            var map = new MapInstance(new MapInfo(1220, "adv_foreas_concordia_wilderness", 1556, 0));

            return map;
        }

        private static void CleanupPrivateMapChannel(MapChannel map)
        {
            if (map == null)
                return;

            foreach (var queued in map.QueuedClients.ToArray())
            {
                RemoveQueuedClient(map, queued);
                if (queued?.Player?.MapChannel == map)
                {
                    queued.Player.MapChannel = null;
                    queued.Player.RuntimeMapChannel = null;
                    queued.Player.Cells = CellManager.EmptyMatrix();
                }
            }

            foreach (var client in map.ClientList.Distinct().ToArray())
            {
                CellManager.Instance.DetachClient(map, client);
                if (client?.Player?.MapChannel == map)
                {
                    client.Player.MapChannel = null;
                    client.Player.RuntimeMapChannel = null;
                    client.Player.Cells = CellManager.EmptyMatrix();
                }
            }
            map.ClientList.Clear();

            foreach (var creature in map.MapCellInfo.Cells.Values
                         .SelectMany(cell => cell.CreatureList)
                         .Concat(MawLurk.BuriedOn(map))
                         .Distinct()
                         .ToArray())
                CellManager.Instance.RemoveCreatureFromWorld(map, creature);

            DynamicObjectManager.Instance.CleanupMapDropships(map);

            // What was placed on it (PlacedDestructibles), its force fields out of ForceFields' list too.
            PlacedDestructibles.Forget(map);
            ForceFields.Forget(map);
            PlacedUsables.Forget(map);
            WorldContainers.Forget(map);

            var dynamicObjects = map.MapCellInfo.Cells.Values
                .SelectMany(cell => cell.DynamicObjectList)
                .Concat(map.DynamicObjects)
                .Concat(map.ControlPoints.Values)
                .Concat(map.FootLockers.Values)
                .Concat(map.Teleporters.Values)
                .Concat(map.Kraftwerks.Values)
                .Distinct()
                .ToArray();
            foreach (var dynamicObject in dynamicObjects)
                CellManager.Instance.RemoveFromWorld(map, dynamicObject);

            foreach (var loot in map.LootDispensers.Values.ToArray())
            {
                foreach (var item in loot.LootItems)
                    if (item?.Item != null)
                        EntityManager.Instance.ReleaseEntity(item.Item.EntityId, EntityType.Item);
            }

            map.PerformRecovery.Clear();
            map.QueuedMissiles.Clear();
            map.SpawnPools.Clear();
            map.DynamicObjects.Clear();
            map.ControlPoints.Clear();
            map.FootLockers.Clear();
            map.Teleporters.Clear();
            map.Kraftwerks.Clear();
            map.LootDispensers.Clear();
            map.MapCellInfo.Cells.Clear();
        }

        private static void InitializePrivateMapChannel(MapChannel template, MapChannel map)
        {
            SpawnPoolManager.Instance.CloneTemplateMap(template, map);
            DynamicObjectManager.Instance.CloneTemplateMap(template, map);

            // Not among the template's own objects: the passages are by map, and so is what stands in their doorways.
            SecretPassages.PlaceDoorways(map);

            // Nor are the ambient figures: rows by map (ambient_npc).
            AmbientNpcs.Place(map);

            // Nor the doors of the Bane tunnel mouths (TunnelDoors).
            TunnelDoors.Place(map);

            // Nor the destructible objects the server puts down: rows by map (world_destructible).
            PlacedDestructibles.Place(map);

            // And the usable ones (world_usable).
            PlacedUsables.Place(map);

            // And the lootable containers (world_container).
            WorldContainers.Place(map);
        }
    }
}
