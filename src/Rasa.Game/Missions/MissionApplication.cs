using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Data.Common;
using System.Linq;
using Microsoft.EntityFrameworkCore;
using Rasa.Missions.Runtime;
using ProgressCandidate = Rasa.Missions.Runtime.MissionProgressCandidate;
using System.Text.Json;
using Rasa.Game.Missions.Content;
using Rasa.Game.Missions.Integration;
using Rasa.Repositories.World;
using Rasa.Game.Missions.Persistence;
using Rasa.Game.Missions.Protocol;
using Rasa.Game.Missions;
using Rasa.Missions.Definitions;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Packets;
    using Packets.MapChannel.Server;
    using Packets.Mission.Server;
    using Repositories.Char;
    using Repositories.Char.CharacterMissionProgress;
    using Repositories.UnitOfWork;
    using Structures;
    using Structures.Char;
    using Structures.Missions;
    using Structures.World;

    public class MissionApplication
    {
        private readonly MissionContentCatalog _catalog;
        private readonly MissionJournalAdapter _journal;
        private readonly MissionProtocolAdapter _protocol;
        private MissionRuntime _runtime => _catalog.Runtime;
        private readonly Game.Missions.Integration.MissionRequirementService _requirements;
        private static MissionApplication _instance;
        private static readonly object InstanceLock = new();
        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;
        private readonly ManifestationManager _manifestationManager;
        private readonly Action<Item> _beforeRewardItemPublication;
        private readonly Action<PythonPacket> _beforeMissionPacketPublication;
        private readonly MissionDeadlineService _deadlineService;
        private readonly IMissionSceneHost _scenarioService;
        private readonly Func<DateTime> _utcNow;

        public IReadOnlyDictionary<uint, Mission> LoadedMissions => _catalog.View;
        internal int LastRuleEvaluations => _runtime.LastRuleEvaluations;
        internal long TotalRuleEvaluations => _runtime.TotalRuleEvaluations;
        public Game.Missions.World.PublicActorLeaseService PublicActors { get; }
        public MissionOfferAuthority Offers { get; }
        public MissionSharing Sharing { get; }
        internal Game.Missions.SceneApplication Scenes { get; }
        internal Game.Missions.GroupCreditService Credit { get; }
        internal Game.Missions.MissionObjectConversations ObjectConversations { get; }
        internal Game.Missions.Integration.MissionInteractionPolicy Interactions { get; }
        internal Rasa.Missions.Definitions.ActorPolicyCatalog ActorPolicies { get; } = new();
        internal IMissionSceneHost ScenarioService => _scenarioService;
        internal Action<Item> BeforeRewardItemPublication => _beforeRewardItemPublication;
        internal MissionValidationReport LatestValidationReport { get; private set; } =
            new MissionValidationReport(
                Array.Empty<MissionValidationDiagnostic>(),
                Array.Empty<uint>());

        internal IReadOnlyList<string> Inspect(uint characterId)
        {
            using var unit = _gameUnitOfWorkFactory.CreateChar();
            var store = unit.CharacterMissions.Runtime;
            var lines = new List<string>
            {
                $"Character {characterId}: {unit.CharacterMissions.Count(characterId)} journal slots; {store.History(characterId).Count} outcomes."
            };
            foreach (var assignment in unit.CharacterMissions.Get(characterId))
                lines.Add($"Mission {assignment.MissionId}@{assignment.ContentRevision}: assignment={assignment.AssignmentId} generation={assignment.Generation} version={assignment.Version} state={assignment.MissionState}.");
            foreach (var scene in store.ScenesForCharacter(characterId).Take(50))
            {
                lines.Add($"Scene {scene.RunId}: {scene.ScriptKey}/{scene.StateVersion}@{scene.Release} generation={scene.Generation} version={scene.Version} {scene.Status}; checkpoint={scene.Checkpoint}.");
                foreach (var lease in store.Leases(scene.RunId))
                    lines.Add($"Actor {lease.ActorRole}: map={lease.MapKey} spawn={lease.SpawnKey} owner={lease.RunId} generation={lease.Generation} {lease.State}.");
                foreach (var effect in store.Effects(scene.RunId).Where(effect => effect.Status is "Pending" or "Failed").Take(10))
                    lines.Add($"Operation {effect.OperationKey}: {effect.Status}; {effect.Failure}");
            }
            return lines;
        }

        public static MissionApplication Instance
        {
            get
            {
                if (_instance == null)
                {
                    lock (InstanceLock)
                    {
                        if (_instance == null)
                            _instance = new MissionApplication(Server.GameUnitOfWorkFactory);
                    }
                }

                return _instance;
            }
        }

        private MissionApplication(IGameUnitOfWorkFactory gameUnitOfWorkFactory)
            : this(gameUnitOfWorkFactory, new Dictionary<uint, Mission>())
        {
        }

        public MissionApplication(
            IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            IReadOnlyDictionary<uint, Mission> definitions,
            MissionDeadlineService deadlineService = null)
            : this(
                gameUnitOfWorkFactory,
                definitions,
                new Dictionary<uint, MissionRewardDefinition>(),
                new ManifestationManager(gameUnitOfWorkFactory),
                deadlineService: deadlineService)
        {
        }

        internal MissionApplication(
            IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            IReadOnlyDictionary<uint, Mission> definitions,
            IReadOnlyDictionary<uint, MissionRewardDefinition> rewardDefinitions,
            ManifestationManager manifestationManager,
            Action<Item> beforeRewardItemPublication = null,
            Action<PythonPacket> beforeMissionPacketPublication = null,
            MissionDeadlineService deadlineService = null,
            IMissionSceneHost scenarioService = null,
            Func<DateTime> utcNow = null)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;
            PublicActors = new Game.Missions.World.PublicActorLeaseService(gameUnitOfWorkFactory, () => this,
                runId => Scenes?.LeaseReset(runId));
            _catalog = new MissionContentCatalog(gameUnitOfWorkFactory, definitions, rewardDefinitions);
            _journal = new MissionJournalAdapter(_catalog);
            _manifestationManager = manifestationManager;
            _beforeRewardItemPublication = beforeRewardItemPublication;
            _beforeMissionPacketPublication = beforeMissionPacketPublication;
            _utcNow = utcNow ?? deadlineService?.Clock ?? (() => DateTime.UtcNow);
            _requirements = new Game.Missions.Integration.MissionRequirementService(
                factory: gameUnitOfWorkFactory, resolve: id => _catalog.Missions.GetValueOrDefault(id));
            Offers = new MissionOfferAuthority(gameUnitOfWorkFactory, this, _utcNow);
            Sharing = new MissionSharing(gameUnitOfWorkFactory, this);
            _protocol = new MissionProtocolAdapter(gameUnitOfWorkFactory, _catalog, _journal, _utcNow,
                beforeMissionPacketPublication, Sharing.CanShare);
            _deadlineService = deadlineService ?? new MissionDeadlineService(
                () => _gameUnitOfWorkFactory,
                () => this,
                _utcNow);
            _scenarioService = scenarioService ?? new MissionSceneHost(
                () => _gameUnitOfWorkFactory,
                () => this,
                _manifestationManager);
            Scenes = new Game.Missions.SceneApplication(_gameUnitOfWorkFactory, this, _manifestationManager, utcNow: _utcNow);
            Credit = new Game.Missions.GroupCreditService(_gameUnitOfWorkFactory, this);
            Interactions = new Game.Missions.Integration.MissionInteractionPolicy(this);
            ObjectConversations = new Game.Missions.MissionObjectConversations(_gameUnitOfWorkFactory, this);
            Game.Missions.Integration.MissionRuntimeComposition.Bind(_catalog, Scenes, PublicActors, ActorPolicies);
            _scenePublicSpawns = PublicSpawnPools(_catalog.SceneBindings.Values);
        }

        private volatile HashSet<uint> _scenePublicSpawns = new();

        /// <summary>The spawn pools that mission scenes name as public-spawn actors (SceneActorKind.PublicSpawn).</summary>
        internal static HashSet<uint> PublicSpawnPools(IEnumerable<Rasa.Missions.Content.MissionSceneDefinition> scenes) =>
            scenes.SelectMany(scene => scene.Actors.Values)
                .Where(actor => actor?.Kind == Rasa.Missions.Scenes.SceneActorKind.PublicSpawn)
                .Select(actor => actor.TemplateId).ToHashSet();

        /// <summary>
        /// Whether a mission's scene names this spawn pool as a public-spawn actor: an NPC of the world that a mission
        /// stands on, as the pool of a public encounter (PublicActors.StagesSpawn) is.
        /// </summary>
        internal bool NamesPublicSpawn(uint poolId) => _scenePublicSpawns.Contains(poolId);

        internal MissionValidationReport LoadMissions()
        {
            var report = _catalog.Load();
            Game.Missions.Integration.MissionRuntimeComposition.Bind(_catalog, Scenes, PublicActors, ActorPolicies);
            _scenePublicSpawns = PublicSpawnPools(_catalog.SceneBindings.Values);
            LatestValidationReport = report;
            return report;
        }

        internal void Hydrate(Manifestation player, IReadOnlyList<CharacterMissionEntry> rows,
            CharacterMissionProgressSnapshot progress) => _journal.Hydrate(player, rows, progress);
        internal void Hydrate(Manifestation player, IReadOnlyList<CharacterMissionEntry> rows) => _journal.Hydrate(player, rows);
        internal void HydrateAndClearInvalid(Manifestation player, ICharUnitOfWork unit) => _journal.HydrateAndClearInvalid(player, unit);
        internal bool TryHydrateMission(uint characterId, CharacterMissionEntry row,
            CharacterMissionProgressSnapshot progress, out MissionLog mission) =>
            _journal.TryHydrateMission(characterId, row, progress, out mission);

        public IReadOnlyDictionary<uint, MissionInfo> BuildStatusSnapshot(Manifestation player) =>
            _protocol.BuildStatusSnapshot(player);
        internal void PublishMissionStatus(Client client, uint missionId, string description) =>
            _protocol.PublishMissionStatus(client, missionId, description);

        internal void PublishMissionStatus(Client client, IEnumerable<uint> missionIds, string description) =>
            _protocol.PublishMissionStatus(client, missionIds, description);
        internal MissionInfo BuildPublishedMissionInfo(Manifestation player, Mission definition, MissionLog mission) =>
            _protocol.BuildPublishedMissionInfo(player, definition, mission);
        internal void PublishAnnouncementAudio(Client client, uint missionId, uint greetingId) =>
            _protocol.PublishAnnouncementAudio(client, missionId, greetingId);
        internal bool PublishCharacterFlags(Client client) => _protocol.PublishCharacterFlags(client);
        internal void RetryCharacterFlagPublications(MapChannel map)
        {
            foreach (var client in map.ClientList.ToArray())
            {
                if (client == null)
                    continue;
                lock (client.SyncRoot)
                    if (client.Player?.MapChannel == map && IsActivePlayer(client))
                        PublishCharacterFlags(client);
            }
        }

        public void PublishInitialState(Client client)
        {
            ReconcileExistingFacts(client);
            Scenes.Resume(client);
            _protocol.PublishInitialState(client);
            OfferClassQualificationMissions(client);
        }

        internal void OfferClassQualificationMissions(Client client)
        {
            if (!IsActivePlayer(client))
                return;
            using var unit = _gameUnitOfWorkFactory.CreateChar();
            foreach (var definition in _catalog.Missions.Values.Where(mission => mission.IsOperational))
            {
                var source = definition.RadioSources.SingleOrDefault(candidate =>
                    candidate.Kind == global::Rasa.Missions.Definitions.MissionOfferSourceKind.ServerEvent &&
                    candidate.Key == "class.qualification");
                if (source == null ||
                    source.MapContextId.HasValue && source.MapContextId != client.Player.MapChannel.MapInfo.MapContextId ||
                    !_requirements.Evaluate(client.Player, source.Requirement, unit) ||
                    !CanAdmit(client.Player, definition, unit, out _) ||
                    !ArePrerequisitesSatisfied(client.Player, definition.MissionId, unit, out _))
                    continue;
                Offers.TryOffer(client, definition.MissionId,
                    global::Rasa.Missions.Definitions.MissionOfferSourceIdentity.ServerEvent("class.qualification"));
            }
        }

        /// <summary>
        /// Offers by radio the missions that follow a turn-in, as Headquarters calls with the next
        /// order when the character is rewarded for an earlier mission (Plateau 555 after 867).
        /// Those missions have a ServerEvent source keyed "mission.rewarded:{id}". Called only after
        /// the reward is committed, so the rewarded mission already counts as completed for the
        /// follow-up's prerequisite. A follow-up with more than one trigger has a prerequisite on
        /// each, so it is offered at the turn-in of the last of them. An offer the player does not
        /// take comes again by the mission's map-arrival source.
        /// </summary>
        internal void OfferAfterTurnIn(Client client, uint rewardedMissionId)
        {
            if (!IsActivePlayer(client))
                return;
            var key = global::Rasa.Missions.Definitions.MissionOfferSourceDefinition.MissionRewardedKey(rewardedMissionId);
            using var unit = _gameUnitOfWorkFactory.CreateChar();
            foreach (var definition in _catalog.Missions.Values
                .Where(mission => mission.IsOperational &&
                    mission.AcceptanceChannel.HasFlag(global::Rasa.Missions.Definitions.MissionChannel.Radio))
                .OrderBy(mission => mission.MissionId))
            {
                var source = definition.RadioSources.SingleOrDefault(candidate =>
                    candidate.Kind == global::Rasa.Missions.Definitions.MissionOfferSourceKind.ServerEvent &&
                    candidate.Key == key);
                if (source == null ||
                    source.MapContextId.HasValue && source.MapContextId != client.Player.MapChannel.MapInfo.MapContextId ||
                    !CanAdmit(client.Player, definition, unit, out _) ||
                    !HasJournalCapacity(client.Player.Id, definition.MissionId, unit) ||
                    !_requirements.Evaluate(client.Player, source.Requirement, unit) ||
                    !ArePrerequisitesSatisfied(client.Player, definition.MissionId, unit, out _))
                    continue;
                // Not forced: the client puts a forced offer up with Decline disabled, and accepts
                // it when the window closes (conversationwindow.Hide), as when an abandon closes it.
                Offers.TryOffer(client, definition.MissionId,
                    global::Rasa.Missions.Definitions.MissionOfferSourceIdentity.ServerEvent(key), forceDialog: false);
            }
        }

        private void ReconcileExistingFacts(Client client)
        {
            if (client?.Player == null || client.AccountEntry == null)
                return;
            lock (client.SyncRoot)
            {
                var definitions = client.Player.Missions.Values.Where(log => log.State == MissionState.Active)
                    .Select(log => _catalog.Missions.GetValueOrDefault(log.MissionId))
                    .Where(definition => definition?.IsOperational == true &&
                        (definition.Objectives.Values.Any(objective => objective.RecognizeExistingFacts || objective.IsAggregate) ||
                         definition.Items.Values.Any(item => item.Drop != null)))
                    .ToArray();
                if (definitions.Length == 0)
                    return;
                using var publication = new MissionScenarioPlan();
                try
                {
                    using var unit = _gameUnitOfWorkFactory.CreateChar();
                    unit.ExecuteTransaction(() =>
                    {
                        if (unit.Characters.Get(client.Player.Id)?.AccountId != client.AccountEntry.Id)
                            throw new GameplayRejectionException("Durable character owner changed during mission recovery.");
                        foreach (var definition in definitions)
                        {
                            var runtime = client.Player.Missions[definition.MissionId];
                            var mission = unit.CharacterMissions.GetByCharacterAndMission(client.Player.Id, definition.MissionId);
                            if (mission?.MissionState != (uint)MissionState.Active ||
                                !runtime.MatchesAssignment(mission.AssignmentId, mission.Generation, mission.ContentRevision) ||
                                mission.ContentRevision is not ("legacy" or "unversioned") &&
                                    mission.ContentRevision != definition.ContentRevision)
                                throw new GameplayRejectionException("Mission assignment changed during recovery.");
                            ValidateAttemptAtCommit(unit, client.Player.Id, runtime);
                            PlanExistingFacts(client, definition, mission,
                                unit.CharacterMissionProgress.GetTracked(client.Player.Id, definition.MissionId), unit, publication);
                        }
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Unable to reconcile existing mission facts for character {client.Player.Id}: {error.Message}");
                    return;
                }
                if (publication.HasChanges)
                    publication.ApplyRuntime(client, _manifestationManager, this);
            }
        }

        internal void RefreshNpcConversationStatuses(Client client)
        {
            var player = client?.Player;
            var map = player?.MapChannel;
            if (map == null || client.State != ClientState.Ingame ||
                !CellManager.Instance.IsInWorld(client))
                return;

            // The NPCs around the player, and the ones their client was given from afar because
            // a mission sends the player to them (MissionContacts): those have a status to keep too.
            var npcs = CellManager.CellsIn(map, player.Cells)
                .SelectMany(cell => cell.CreatureList)
                .Concat(client.FarContacts
                    .Select(entityId => MapInstanceScope.TryGetCreature(map, entityId, out var held) ? held : null)
                    .Where(held => held != null))
                .Where(creature => creature.Npc != null)
                .Distinct()
                .ToArray();
            foreach (var npc in npcs)
                if (MapInstanceScope.TryGetCreature(map, npc.EntityId, out var current) &&
                    ReferenceEquals(current, npc))
                    TryPublish(
                        () => NpcManager.Instance.UpdateConversationStatus(client, npc, this),
                        $"NPC {npc.EntityId} conversation status after mission progress");

            // The objects a mission talks through (MissionObjectConversations) have an NPC's
            // status too, given only when the client first meets them: one put out ahead of its
            // objective - Quarantine's blood analyzer, there from the mission's start - stayed
            // with none, so could not be talked to, until the player left and came back.
            foreach (var obj in CellManager.CellsIn(map, player.Cells)
                .SelectMany(cell => cell.DynamicObjectList)
                .Where(candidate => candidate.MissionConversation != null)
                .Distinct()
                .ToArray())
                if (MapInstanceScope.Contains(map, obj))
                    TryPublish(
                        () => client.CallMethod(obj.EntityId, ObjectConversations.Status(client, obj)),
                        $"object {obj.EntityId} conversation status after mission progress");

            // A mission that can now be handed in puts its receiver on the map, and an objective
            // to talk through its NPC; handed in, talked through or abandoned takes them off.
            TryPublish(() => MissionContacts.Sync(client), "mission contacts after mission progress");

            // And the objects a mission now wants used, or no longer does, start or stop sparkling.
            TryPublish(() => MissionObjects.Refresh(client, this), "mission objects after mission progress");

            // A lock a mission now opens for them, or no longer does, is told so (MissionLocks).
            TryPublish(() => MissionLocks.Refresh(client), "mission locks after mission progress");
        }

        /// <summary>
        /// The entity classes whose use would move one of the player's missions on now, each
        /// with that mission: the subjects of the InteractionUsed triggers on the transitions of
        /// their active objectives. What an object of the class sparkles for (MissionObjects).
        /// </summary>
        internal Dictionary<uint, uint> WantedInteractions(Manifestation player)
        {
            var wanted = new Dictionary<uint, uint>();

            if (player?.Missions == null)
                return wanted;

            foreach (var log in player.Missions.Values)
            {
                if (log.State != MissionState.Active || !TryGetOperationalMission(log.MissionId, out var mission))
                    continue;

                foreach (var objective in mission.Objectives.Values)
                {
                    if (!log.Objectives.TryGetValue(objective.ObjectiveId, out var runtime) ||
                        runtime.State != MissionObjectiveState.Incomplete)
                        continue;

                    foreach (var transition in objective.GetExecutableTransitionsOrLegacyDefault())
                    {
                        if (transition.ProgressRule?.Kind != MissionProgressEventKind.InteractionUsed)
                            continue;

                        foreach (var subject in transition.ProgressRule.Subjects)
                            wanted.TryAdd(subject, log.MissionId);
                    }
                }
            }

            return wanted;
        }

        /// <summary>
        /// The creature rows a player can hand a mission in to now: the receivers of their
        /// missions whose objectives are done, by the test ClassifyNpcConversation makes for the
        /// MissionComplete status - an NPC completion, the turn-in requirement met, and for a
        /// mission already a success, a reward to give.
        /// </summary>
        internal HashSet<uint> TurnInReceivers(Manifestation player)
        {
            var receivers = new HashSet<uint>();

            if (player?.Missions == null)
                return receivers;

            foreach (var log in player.Missions.Values)
            {
                var ready = log.State == MissionState.Active && log.Completeable || log.State == MissionState.Success;

                if (!ready || !TryGetOperationalMission(log.MissionId, out var mission))
                    continue;

                if (!mission.MissionReciver.HasValue || !mission.CompletionChannel.HasFlag(MissionChannel.Npc))
                    continue;

                if (log.State == MissionState.Success && !TryGetRewardInfo(log.MissionId, out _))
                    continue;

                if (_requirements.Evaluate(player, mission.TurnInRequirement))
                    receivers.Add(mission.MissionReciver.Value);
            }

            return receivers;
        }

        /// <summary>
        /// The NPC packages a player has an objective to talk through now: the NPCs
        /// ClassifyNpcConversation gives ObjectivComplete or ObjectivChoice for, by the same
        /// test (<see cref="OpenTopics"/>) - a completion or choice topic of an active mission
        /// whose objective is still to do, its requirement met. They are what MissionContacts
        /// puts on the map from anywhere on it, with the receivers of <see cref="TurnInReceivers"/>.
        /// A topic that names the one creature who speaks it (SourceCreatureId) adds that
        /// creature row to <paramref name="speakers"/> in place of its package.
        /// </summary>
        internal HashSet<uint> ObjectiveContacts(Manifestation player, HashSet<uint> speakers = null)
        {
            var packages = new HashSet<uint>();

            if (player?.Missions == null)
                return packages;

            foreach (var log in player.Missions.Values)
            {
                if (log.State != MissionState.Active || !TryGetOperationalMission(log.MissionId, out var mission))
                    continue;

                var named = mission.Dialogue.Select(topic => topic.NpcPackageId)
                    .Concat(mission.Objectives.Values.SelectMany(objective => objective.Conversations)
                        .Select(conversation => conversation.NpcPackageId))
                    .Distinct();

                foreach (var package in named)
                    foreach (var topic in OpenTopics(player, mission, log, package))
                    {
                        if (topic.Key.Kind is not (MissionConversationTopicKind.ObjectiveCompletion or MissionConversationTopicKind.ObjectiveChoice))
                            continue;

                        // A topic one creature alone speaks is that creature's, not its package's.
                        if (topic.Definition.SourceCreatureId is uint sourceCreature && speakers != null)
                            speakers.Add(sourceCreature);
                        else
                            packages.Add(package);
                    }
            }

            return packages;
        }

        /// <summary>
        /// What an NPC of this package has to say for an active mission: its topics whose
        /// objective is still to do and whose requirement - the objective's and the topic's own
        /// (DialogueRequirement) - the player meets. A topic one creature alone speaks
        /// (SourceCreatureId) is left out for any other creature of the package; with no
        /// creature named, every topic of the package is given.
        /// </summary>
        private IEnumerable<MissionDialoguePresentation> OpenTopics(Manifestation player, Mission mission, MissionLog log, uint packageId,
            uint? creatureId = null)
        {
            foreach (var topic in MissionConversationProjection.ForNpc(mission, packageId))
            {
                if (creatureId.HasValue && topic.Definition.SourceCreatureId is uint sourceCreature && sourceCreature != creatureId.Value ||
                    !log.Objectives.TryGetValue(topic.ProgressionObjectiveId, out var objectiveLog) ||
                    objectiveLog.State != MissionObjectiveState.Incomplete ||
                    !_requirements.Evaluate(player, DialogueRequirement(mission, topic.ProgressionObjectiveId, topic.Definition)))
                    continue;

                yield return topic;
            }
        }

        internal void PublishRadioOffer(Client client, Mission definition, bool forceDialog)
        {
            var offer = _protocol.BuildOfferInfo(definition);
            PublishMissionPacket(client, new DispenseRadioMissionPacket(definition.MissionId, offer, forceDialog),
                $"radio mission {definition.MissionId} offer");
        }

        /// <summary>
        /// The character has arrived on a map: every mission with a map-arrival radio source for
        /// it (MissionOfferSourceDefinition.MapArrivalKey, in the mission's channel policy) is
        /// offered by radio, as a commander calls a new arrival in. Not one the character
        /// holds, has succeeded at or has no room or standing for - nothing is offered that the
        /// offer would refuse - and one turned down is offered again on the next arrival.
        /// </summary>
        internal void OfferArrivalMissions(Client client)
        {
            var player = client?.Player;
            var mapContextId = player?.MapChannel?.MapInfo?.MapContextId;

            if (mapContextId == null)
                return;

            foreach (var definition in _catalog.View.Values
                .Where(definition => definition.IsOperational &&
                    definition.AcceptanceChannel.HasFlag(MissionChannel.Radio) &&
                    definition.RadioSources.Any(source => source.Kind == MissionOfferSourceKind.ServerEvent &&
                        source.Key == MissionOfferSourceDefinition.MapArrivalKey && source.MapContextId == mapContextId))
                .OrderBy(definition => definition.MissionId)
                .ToArray())
            {
                if (player.Missions.ContainsKey(definition.MissionId) ||
                    player.MissionSuccessHistory.Contains(definition.MissionId) ||
                    player.Missions.Values.Count(mission => mission.State is not (MissionState.Completed or MissionState.Failed)) >= MissionRuntime.JournalCapacity ||
                    !ArePrerequisitesSatisfied(player, definition.MissionId, out _))
                    continue;

                // Not forced (see OfferAfterTurnIn): the player may turn the call down.
                Offers.TryOffer(client, definition.MissionId,
                    MissionOfferSourceIdentity.ServerEvent(MissionOfferSourceDefinition.MapArrivalKey), forceDialog: false);
            }
        }

        internal void PublishSharedOffer(Client client, Mission definition, ulong sourceEntityId) =>
            PublishMissionPacket(client,
                new DispenseSharedMissionPacket(sourceEntityId, definition.MissionId, _protocol.BuildOfferInfo(definition)),
                $"shared mission {definition.MissionId} offer");

        internal bool TryGetAreaDefinition(
            uint missionId,
            uint areaId,
            out MissionAreaDefinition area)
        {
            if (_catalog.Areas.TryGetValue(missionId, out var areas) &&
                areas.TryGetValue(areaId, out area))
                return true;

            area = null;
            return false;
        }

        internal bool TryGetSpawnGroupDefinition(
            uint missionId,
            uint spawnGroupId,
            out MissionSpawnGroupDefinition spawnGroup)
        {
            if (_catalog.SpawnGroups.TryGetValue(missionId, out var spawnGroups) &&
                spawnGroups.TryGetValue(spawnGroupId, out spawnGroup))
                return true;

            spawnGroup = null;
            return false;
        }

        internal bool TryGetScenarioDefinitions(
            uint missionId,
            out IReadOnlyDictionary<uint, MissionScenarioDefinition> scenarios) =>
            _catalog.Scenarios.TryGetValue(missionId, out scenarios);

        internal bool TryGetScenarioDefinition(
            uint missionId,
            uint scenarioId,
            out MissionScenarioDefinition scenario)
        {
            if (_catalog.Scenarios.TryGetValue(missionId, out var scenarios) &&
                scenarios.TryGetValue(scenarioId, out scenario))
                return true;

            scenario = null;
            return false;
        }

        internal IReadOnlyDictionary<uint, MissionRewardDefinition> GetRewardPackages(uint missionId) =>
            _catalog.RewardPackages.TryGetValue(missionId, out var rewards)
                ? rewards
                : new Dictionary<uint, MissionRewardDefinition>();

        private bool TryGetScenarioStepDefinition(
            uint missionId,
            uint scenarioId,
            uint stepId,
            out MissionScenarioStepDefinition step)
        {
            step = null;
            if (!_catalog.Scenarios.TryGetValue(missionId, out var scenarios) ||
                !scenarios.TryGetValue(scenarioId, out var scenario))
                return false;

            step = scenario.Steps.SingleOrDefault(candidate => candidate.StepId == stepId);
            return step != null;
        }

        internal bool TryRecordScenarioEvent(
            Client client,
            uint missionId,
            uint scenarioId,
            uint stepId)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    !TryGetOperationalMission(missionId, out _) ||
                    !client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                    runtimeMission.State != MissionState.Active ||
                    !TryGetScenarioStepDefinition(
                        missionId,
                        scenarioId,
                        stepId,
                        out var stepDefinition))
                    return false;

                var progressPlan = MissionProgressPublicationPlan.Empty;
                var committed = false;
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        var durableMission =
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id,
                                missionId);
                        if (durableMission?.MissionState != (uint)MissionState.Active)
                            throw new GameplayRejectionException(
                                "Durable mission is not active.");

                        var stepKey = CreateScenarioStepKey(scenarioId, stepId);
                        if (unitOfWork.CharacterMissionScenario.HasStep(
                                client.Player.Id,
                                missionId,
                                stepKey))
                            return;

                        unitOfWork.CharacterMissionScenario.Add(
                            new CharacterMissionScenarioStepEntry(
                                client.Player.Id,
                                missionId,
                                stepKey));
                        progressPlan = PlanScenarioEventProgress(
                            client,
                            missionId,
                            scenarioId,
                            stepDefinition.ScenarioEventId ?? stepId,
                            unitOfWork);
                        committed = true;
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(
                        LogType.Error,
                        $"Unable to record scenario step {scenarioId}:{stepId} for mission {missionId}: {error}");
                    return false;
                }

                progressPlan.Publish(client);
                return committed;
            }
        }

        internal bool TryEmitScenarioProgressEvent(
            Client client,
            uint missionId,
            uint scenarioId,
            uint scenarioEventId)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    !TryGetOperationalMission(missionId, out _) ||
                    !client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                    runtimeMission.State != MissionState.Active)
                    return false;

                var progressPlan = MissionProgressPublicationPlan.Empty;
                var committed = false;
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        var durableMission =
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id,
                                missionId);
                        if (durableMission?.MissionState != (uint)MissionState.Active)
                            throw new GameplayRejectionException(
                                "Durable mission is not active.");

                        progressPlan = PlanScenarioEventProgress(
                            client,
                            missionId,
                            scenarioId,
                            scenarioEventId,
                            unitOfWork);
                        committed = progressPlan.HasChanges;
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(
                        LogType.Error,
                        $"Unable to emit scenario event {scenarioId}:{scenarioEventId} for mission {missionId}: {error}");
                    return false;
                }

                progressPlan.Publish(client);
                return committed;
            }
        }

        internal bool EvaluateDeadlines(Client client) =>
            _deadlineService.Evaluate(client);

        internal bool TryExecuteScenario(Client client, uint missionId, uint scenarioId) =>
            _scenarioService.TryExecute(client, missionId, scenarioId);

        internal bool TryExecuteFailureTransitionScenario(Client client, uint missionId, uint scenarioId) =>
            _scenarioService.TryExecuteFailureTransition(client, missionId, scenarioId);

        internal bool TickScenarios(Client client) =>
            _scenarioService.Tick(client);

        private bool ShouldStartScenarioAutomatically(uint missionId, uint scenarioId) =>
            TryGetScenarioDefinition(missionId, scenarioId, out var scenario) &&
            scenario.StartPolicy != MissionScenarioStartPolicy.PlayerTriggered;

        internal void PublishStartedScenarios(
            Client client,
            uint missionId,
            IEnumerable<uint> scenarioIds,
            Func<Client, uint, uint, bool> startScenario)
        {
            foreach (var scenarioId in scenarioIds ?? Array.Empty<uint>())
            {
                if (!ShouldStartScenarioAutomatically(missionId, scenarioId))
                    continue;
                TryPublish(
                    () => startScenario?.Invoke(client, missionId, scenarioId),
                    $"mission {missionId} start scenario {scenarioId}");
            }
        }

        internal void RecordScenarioCreatureDeath(SpawnPool spawnPool) =>
            (_scenarioService as MissionSceneHost)?.RecordScenarioCreatureDeath(spawnPool);

        internal void RebuildScenarioRuntime(uint characterId, MapChannel mapChannel) =>
            _scenarioService.Rebuild(characterId, mapChannel);

        private static string CreateScenarioStepKey(uint scenarioId, uint stepId) =>
            $"scenario:{scenarioId}:step:{stepId}";

        private MissionProgressPublicationPlan PlanScenarioEventProgress(
            Client client,
            uint missionId,
            uint scenarioId,
            uint scenarioEventId,
            ICharUnitOfWork unitOfWork) =>
            PlanProgress(
                client,
                new[]
                {
                    MissionProgressEvent.Scenario(
                        missionId,
                        scenarioId,
                        scenarioEventId)
                },
                unitOfWork);

        public bool TryAcceptNpcMission(Client client, ulong npcEntityId, uint missionId) =>
            TryAcceptMission(client, missionId, npcEntityId);

        internal bool TryAcceptRadioMission(Client client, uint missionId) =>
            TryAcceptMission(client, missionId, null);

        internal bool TryAcceptSharedMission(Client client, ulong sourceEntityId, uint missionId) =>
            sourceEntityId != 0 ? TryAcceptMission(client, missionId, null, sourceEntityId) :
                Reject("Shared assignment requires a nonzero source actor.");

        /// <summary>
        /// /givemission and .givemission: a GM hands a mission to a player. The assignment is made
        /// as an acceptance makes it - the same transaction, retirement of a failed attempt,
        /// initial objectives, scene preparation, items and publication - but from no source: no
        /// acceptance channel, NPC topic or pending offer, and neither prerequisites nor the
        /// authored admission requirement are asked, nor the repeat policy. Refused, as the
        /// client's Give Mission list marks it: a mission the player has active, succeeded with
        /// its reward owed, or completed. The 30-mission journal still limits it. Logged at
        /// Security with <paramref name="by"/>.
        /// </summary>
        internal bool TryGiveMission(Client client, uint missionId, string by) =>
            TryAcceptMission(client, missionId, null, null, by ?? "a GM");

        private bool TryAcceptMission(
            Client client,
            uint missionId,
            ulong? npcEntityId,
            ulong? sharedSourceEntityId = null,
            string giftBy = null)
        {
            var gift = giftBy != null;
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client))
                    return Reject($"Rejected mission {missionId}: character is not active in the world.");
                if (!TryGetOperationalMission(missionId, out var definition))
                    return Reject($"Rejected mission {missionId}: definition is not operational.");
                if (!gift && (sharedSourceEntityId.HasValue ? !Sharing.CanShare(definition) :
                    !definition.AcceptanceChannel.HasFlag(npcEntityId.HasValue ? MissionChannel.Npc : MissionChannel.Radio)))
                    return Reject($"Rejected mission {missionId}: the acceptance channel is not authorized.");
                MissionConversationSession conversation = null;
                MissionConversationTopic offeredTopic = null;
                MissionOfferAuthority.Authorization radioOffer = null;
                if (npcEntityId.HasValue)
                {
                    if (!Interactions.TryGetTopic(client, npcEntityId.Value,
                        new(MissionConversationTopicKind.Acceptance, missionId), out conversation, out offeredTopic) ||
                        conversation.Target.Creature is not { } npc)
                        return Reject($"Rejected mission {missionId}: NPC offer was not opened or is no longer available.");
                    if (npc.Npc == null || npc.DbId != definition.MissionGiver)
                        return Reject($"Rejected mission {missionId}: NPC {npc.DbId} is not its authoritative giver.");
                }
                string prerequisiteFailure = null;
                if (!gift && !ArePrerequisitesSatisfied(client.Player, missionId, out prerequisiteFailure))
                    return Reject($"Rejected mission {missionId}: {prerequisiteFailure}");
                if (!gift && MissingRequiredItem(client.Player, missionId) is { } missingItem)
                    return Reject($"Rejected mission {missionId}: character {client.Player.Id} carries no item of class {missingItem}, which it requires.");
                if (client.Player.Missions.TryGetValue(missionId, out var previousLog) &&
                    (previousLog.State is MissionState.Active or MissionState.Success ||
                        gift && previousLog.State == MissionState.Completed))
                    return Reject($"Rejected mission {missionId}: character {client.Player.Id} already has it.");

                // A radio offer to a squad mate of the actor's owner: the mission joins the owner's run instead of taking her.
                var follow = !sharedSourceEntityId.HasValue && !npcEntityId.HasValue && !gift
                    ? PublicActors.SquadFollowFor(client, missionId) : null;
                Game.Missions.World.PublicActorLeaseService.Reservation reservation = null;
                if (!sharedSourceEntityId.HasValue && follow == null && !PublicActors.TryPrepare(client, missionId,
                        definition.ContentRevision, out reservation, out var reservationFailure))
                    return Reject($"Rejected mission {missionId}: {reservationFailure}");
                using var admission = reservation;
                var objectiveLogs = definition.CreateInitialObjectiveLogs();
                if (follow != null)
                    foreach (var objective in objectiveLogs.Values)
                        if (follow.Objectives.TryGetValue(objective.ObjectiveId, out var followed))
                            objective.State = followed;
                var initialCompleteable = MissionRuntime.IsComplete(definition,
                    objectiveLogs.ToDictionary(entry => entry.Key, entry => entry.Value.State));
                MissionLog log = null;
                var accepted = false;
                var replacedTerminal = false;
                var durableLogFull = false;
                Action<Client> inventoryPublication = null;
                IReadOnlyList<string> cancelledScenes = Array.Empty<string>();
                using var factPublication = new MissionScenarioPlan();
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        if (npcEntityId.HasValue && !Interactions.ValidateDurable(
                            client, conversation, offeredTopic, unitOfWork, admission))
                            throw new GameplayRejectionException("Mission offer changed before acceptance.");
                        if (!npcEntityId.HasValue && !gift &&
                            !Offers.TryResolve(client, definition, unitOfWork, out radioOffer))
                        {
                            prerequisiteFailure = "the character is not eligible for this radio mission offer.";
                            return;
                        }
                        if (radioOffer != null && (sharedSourceEntityId.HasValue
                            ? radioOffer.Source.Kind != MissionOfferSourceKind.Party ||
                                radioOffer.Source.Party?.SourceEntityId != sharedSourceEntityId
                            : radioOffer.Source.Kind == MissionOfferSourceKind.Party))
                        {
                            prerequisiteFailure = "the callback does not match this offer's source and channel.";
                            return;
                        }
                        // A squad-follow offer only joins a squad mate's run, and only it does.
                        if ((follow != null) != (radioOffer?.Source is
                            { Kind: MissionOfferSourceKind.ServerEvent, Key: global::Rasa.Missions.Scenes.PublicEncounterBinding.SquadFollowKey }))
                        {
                            prerequisiteFailure = follow == null
                                ? "no squad mate's run is under way to join."
                                : "the squad mate's run is joined only from its own offer.";
                            return;
                        }
                        if (gift ? !CanGive(client.Player, definition, unitOfWork, out prerequisiteFailure)
                            : !CanAdmit(client.Player, definition, unitOfWork, out prerequisiteFailure))
                            return;
                        var previous = unitOfWork.CharacterMissions.GetByCharacterAndMission(client.Player.Id, missionId);
                        if (!HasJournalCapacity(client.Player.Id, missionId, unitOfWork))
                        {
                            durableLogFull = true;
                            return;
                        }
                        if (!gift && !ArePrerequisitesSatisfied(
                                client.Player,
                                missionId,
                                unitOfWork,
                                out prerequisiteFailure))
                            return;
                        var requirements = gift ? null : _requirements.Capture(
                            client.Player, AdmissionRequirement(definition, radioOffer == null ? null :
                                Offers.SourceRequirement(definition, radioOffer.Source)), unitOfWork);
                        var latest = unitOfWork.CharacterMissions.Runtime.LatestTerminal(client.Player.Id, missionId);
                        var assignment = new CharacterMissionEntry(
                            client.Player.Id,
                            missionId,
                            (uint)MissionState.Active)
                        {
                            Completeable = initialCompleteable,
                            ContentRevision = definition.ContentRevision,
                            Generation = checked(Math.Max(previous?.Generation ?? 0, latest?.AssignmentGeneration ?? 0) + 1)
                        };
                        if (previous != null)
                        {
                            cancelledScenes = Scenes.CancelAssignment(unitOfWork, previous);
                            inventoryPublication = MissionInventory.PlanTermination(client, unitOfWork, this, previous,
                                MissionItemTermination.Replacement, removingAssignment: true, replacement: assignment);
                            unitOfWork.CharacterMissions.Runtime.Archive(previous, _utcNow());
                            MissionRequirementService.ExpectHistory(unitOfWork, client.Player.Id, missionId,
                                (MissionState)previous.MissionState);
                            unitOfWork.CharacterMissionProgress.Remove(client.Player.Id, missionId);
                            unitOfWork.CharacterMissions.Remove(client.Player.Id, missionId);
                            replacedTerminal = true;
                        }
                        unitOfWork.CharacterMissions.Add(assignment);
                        MissionRequirementService.ExpectAssignment(unitOfWork, client.Player.Id, missionId, MissionState.Active);
                        if (radioOffer != null)
                            Offers.Consume(unitOfWork, radioOffer, assignment);
                        else
                            Offers.Cancel(unitOfWork, assignment.CharacterId, assignment.MissionId);
                        unitOfWork.CharacterMissionProgress.AddObjectives(
                            definition.Objectives.Values.Select(objective =>
                            {
                                var entry = new CharacterMissionObjectiveEntry(
                                    client.Player.Id,
                                    missionId,
                                    objective.ObjectiveId,
                                    (byte)objectiveLogs[objective.ObjectiveId].State);
                                foreach (var counter in objective.Counters)
                                    entry.Counters.Add(new CharacterMissionObjectiveCounterEntry(
                                        client.Player.Id,
                                        missionId,
                                        objective.ObjectiveId,
                                        counter.Key,
                                        counter.Value.InitialValue));
                                foreach (var counter in objective.ItemCounters)
                                    entry.ItemCounters.Add(new CharacterMissionObjectiveItemCounterEntry(
                                        client.Player.Id,
                                        missionId,
                                        objective.ObjectiveId,
                                        counter.Key,
                                        counter.Value.InitialValue));
                                return entry;
                            }));
                        if (radioOffer?.Source is { Kind: MissionOfferSourceKind.Party, Generation: > 0 } shared)
                            Scenes.AttachSharedAssignment(unitOfWork, assignment, shared);
                        else if (follow != null)
                            Scenes.AttachSharedAssignment(unitOfWork, assignment, follow.Source);
                        else if (admission != null)
                            admission.Persist(unitOfWork, assignment);
                        else
                            Scenes.PrepareAssignment(unitOfWork, client, assignment);
                        var trackedObjectives = unitOfWork.CharacterMissionProgress.GetTracked(client.Player.Id, missionId);
                        PlanExistingFacts(client, definition, assignment, trackedObjectives, unitOfWork, factPublication);
                        _deadlineService.SynchronizeMission(
                            unitOfWork,
                            client.Player.Id,
                            definition,
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id,
                                missionId),
                            trackedObjectives);
                        inventoryPublication += MissionInventory.PlanAcceptance(client, unitOfWork, this, missionId);
                        log = new MissionLog(missionId, MissionState.Active, initialCompleteable, objectiveLogs,
                            assignment.AssignmentId, assignment.Generation, assignment.ContentRevision);
                        if (definition.Objectives.Values.Any(objective => objective.RecognizeExistingFacts || objective.IsAggregate) ||
                            definition.Items.Values.Any(item => item.Drop != null))
                            TransactionValidation.BeforeValidation(unitOfWork, () =>
                                log = MissionStatePublication.Capture(assignment, trackedObjectives));
                        if (npcEntityId.HasValue && !Interactions.ValidateSession(client, conversation, offeredTopic))
                            throw new GameplayRejectionException("Mission offer changed during acceptance.");
                        TransactionValidation.AtCommitBoundary(unitOfWork, () =>
                        {
                            if (!HasJournalCapacity(client.Player.Id, missionId, unitOfWork))
                                throw new GameplayRejectionException("Mission journal capacity changed before acceptance committed.");
                            requirements?.Validate();
                            var current = unitOfWork.CharacterMissions.Runtime.ReadAssignment(client.Player.Id, missionId);
                            if (current == null || !log.MatchesAssignment(current.AssignmentId, current.Generation, current.ContentRevision) ||
                                npcEntityId.HasValue &&
                                !Interactions.ValidateAfterPlanning(client, conversation, offeredTopic, unitOfWork, admission))
                                throw new GameplayRejectionException("Mission offer changed during final persistence.");
                            if (radioOffer != null)
                                Offers.ValidateConsumed(client, definition, radioOffer, log, unitOfWork);
                        });
                        accepted = true;
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Unable to accept mission {missionId} for character {client.Player.Id}: {error.Message}");
                    TellRejection(client, error);
                    return false;
                }

                if (durableLogFull)
                {
                    CommunicatorManager.Instance.SystemMessage(client, "Mission log is full.");
                    return false;
                }
                if (!accepted)
                    return Reject(string.IsNullOrWhiteSpace(prerequisiteFailure)
                        ? $"Rejected mission {missionId}: character {client.Player.Id} already has it."
                        : $"Rejected mission {missionId}: {prerequisiteFailure}");

                admission?.Commit();
                if (gift)
                    Logger.WriteLog(LogType.Security,
                        $"{giftBy} gave mission {missionId} to {client.Player.Name} {client.Player.FamilyName} (character {client.Player.Id}).");
                if (npcEntityId.HasValue)
                    client.MissionConversation = null;
                client.Player.Missions[missionId] = log;
                if (factPublication.HasChanges)
                    factPublication.ApplyRuntime(client, _manifestationManager, this);
                inventoryPublication?.Invoke(client);
                Scenes.CompleteAssignmentCancellation(cancelledScenes);
                if (replacedTerminal)
                    PublishMissionPacket(client, new MissionClearedPacket(missionId), $"mission {missionId} retired attempt");
                client.CallMethod(
                    client.Player.EntityId,
                    new MissionGainedPacket(
                        missionId,
                        BuildPublishedMissionInfo(
                            client.Player,
                            definition,
                            log)));

                if (radioOffer?.Source is not { Kind: MissionOfferSourceKind.Party, Generation: > 0 } && follow == null)
                    TryPublish(() => _scenarioService.OnMissionAccepted(client, missionId),
                        $"mission {missionId} acceptance world state");
                TryPublish(() => Scenes.MissionChanged(client, missionId, "Accepted"),
                    $"mission {missionId} experience acceptance");
                Tutorials.Raise(client, TutorialId.Tutmissions);
                _protocol.PublishAudio(client, missionId, Rasa.Missions.Content.MissionAudioEvent.Accepted);

                // ClassifyNpcConversation's "dispensable" list is recomputed here, so the giver's
                // available-mission icon would otherwise keep showing what it showed when this
                // NPC first became visible (CreatePhysicalEntityOnClient's one-time snapshot) -
                // nothing previously refreshed it after a mission state actually changed.
                RefreshNpcConversationStatuses(client);
                return true;
            }
        }

        /// <summary>
        /// A GM's gift: no assignment, or a failed one to retire, and no reward still owed. The
        /// repeat policy is not asked.
        /// </summary>
        private static bool CanGive(Manifestation player, Mission definition, ICharUnitOfWork unit, out string failure)
        {
            var assignment = unit.CharacterMissions.GetByCharacterAndMission(player.Id, definition.MissionId);
            failure = assignment != null && assignment.MissionState != (uint)MissionState.Failed ||
                unit.CharacterMissions.Runtime.HasPendingReward(player.Id, definition.MissionId)
                ? "an active, succeeded or completed assignment, or an unsettled reward, already exists."
                : null;
            return failure == null;
        }

        /// <summary>
        /// The client's Give Mission list (QAGiveMissionAck): every operational mission by id with
        /// the player's state in it, NotAssigned when they have none.
        /// </summary>
        internal IReadOnlyList<(uint MissionId, MissionState State)> GiveMissionList(Manifestation player) =>
            _catalog.View.Values
                .Where(definition => definition.IsOperational)
                .OrderBy(definition => definition.MissionId)
                .Select(definition => (definition.MissionId,
                    player.Missions.TryGetValue(definition.MissionId, out var mission) ? mission.State : MissionState.NotAssigned))
                .ToArray();

        internal bool CanAdmit(Manifestation player, Mission definition, ICharUnitOfWork unit, out string failure)
        {
            failure = null;
            var assignment = unit.CharacterMissions.GetByCharacterAndMission(player.Id, definition.MissionId);
            var store = unit.CharacterMissions.Runtime;
            if (assignment != null && assignment.MissionState is not (2 or 4) ||
                store.HasPendingReward(player.Id, definition.MissionId))
                failure = "an active assignment or unsettled reward already exists.";
            else if (assignment?.MissionState == (uint)MissionState.Failed && IsLeftToItsRetry(definition))
                failure = "the failed attempt is what its retry mission is offered for.";
            else if (!definition.RepeatPolicy.Allows(_utcNow(),
                assignment?.MissionState == 4 || store.EverSucceeded(player.Id, definition.MissionId),
                store.LastRewardedAtUtc(player.Id, definition.MissionId)))
                failure = "the repeat policy is not eligible at the current UTC time.";
            return failure == null;
        }

        /// <summary>
        /// Whether a failed attempt at this mission stays as it is, because another mission is
        /// the way to try again: an operational mission that asks for this one Failed. Bootcamp's
        /// Calling for Reinforcements has its retry, which is offered for as long as the journal
        /// holds the first one failed. Taking the first again would replace that entry and take
        /// the retry away, or run beside a retry already accepted, at the same wreck.
        ///
        /// Every other failed mission is taken again where it was given, and the new attempt
        /// replaces the failed one (TryAcceptMission). There used to be a step in between: a
        /// Once mission kept its failed journal entry until the player dismissed it, with
        /// AbandonMission. The client cannot send that for a failed mission. Recv_MissionFailed
        /// takes the mission out of its log (missionlog.py); after a login the log lists only
        /// the active and the successful ones (currentmissionswindow.py _UpdateMissionList);
        /// and Abandon is that list's button, enabled for an active mission. So a mission that
        /// failed - by its timer, by an escort's death, or by Abandon on a mission with a
        /// deadline, which fails it - was never offered again, and a recruit who failed
        /// Bootcamp's retry as well had no mission left to open the way out.
        /// </summary>
        internal bool IsLeftToItsRetry(Mission failed) =>
            failed.RepeatPolicy.Kind == MissionRepeatKind.Once &&
            _catalog.Missions.Values.Any(other => other.MissionId != failed.MissionId && other.IsOperational &&
                (AsksForFailed(other.Requirement, failed.MissionId) ||
                    _catalog.Prerequisites.TryGetValue(other.MissionId, out var prerequisites) &&
                    prerequisites.Any(prerequisite =>
                        prerequisite.Kind is MissionPrerequisiteKind.MissionAccepted or MissionPrerequisiteKind.MissionCompleted &&
                        prerequisite.RequiredMissionId == failed.MissionId &&
                        prerequisite.RequiredMissionStateValue == (byte)MissionState.Failed)));

        private static bool AsksForFailed(MissionRequirement requirement, uint missionId) =>
            requirement switch
            {
                MissionStateRequirement mission => mission.MissionId == missionId && mission.State == MissionState.Failed,
                AllRequirements all => all.Items.Any(item => AsksForFailed(item, missionId)),
                AnyRequirement any => any.Items.Any(item => AsksForFailed(item, missionId)),
                _ => false
            };

        internal bool HasJournalCapacity(uint characterId, uint missionId, ICharUnitOfWork unit)
        {
            var previous = unit.CharacterMissions.GetByCharacterAndMission(characterId, missionId);
            // Count leaves out the rewarded and the failed; any other entry of this mission is
            // the one the new assignment would replace.
            return MissionRuntime.Admit(true, false, false, unit.CharacterMissions.Count(characterId) -
                (previous != null && previous.MissionState is not
                    ((uint)MissionState.Completed or (uint)MissionState.Failed) ? 1 : 0)).Rejection !=
                MissionRejection.JournalFull;
        }

        internal bool TryCompleteNpcMission(
            Client client,
            ulong npcEntityId,
            uint missionId,
            int? selectionIndex,
            int? rating)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                // Older turn-ins persisted Success before claiming rewards.
                var alreadySuccessful = client.Player != null &&
                    client.Player.Missions.TryGetValue(missionId, out var mission) &&
                    mission.State == MissionState.Success;
                return TryGrantMission(
                    client,
                    npcEntityId,
                    missionId,
                    selectionIndex,
                    rating,
                    alreadySuccessful ? MissionState.Success : MissionState.Active,
                    requireCompletable: !alreadySuccessful,
                    publishCompleted: !alreadySuccessful,
                    topicKind: MissionConversationTopicKind.MissionCompletion);
            }
        }

        internal bool TryCompleteNpcMission(
            Client client,
            ulong npcEntityId,
            uint missionId,
            int selectionIndex)
            => TryCompleteNpcMission(
                client,
                npcEntityId,
                missionId,
                selectionIndex,
                null);

        /// <summary>
        /// RewardRadioMission: the reward of a radio mission already succeeded and not yet paid - what
        /// RewardNPCMission is for a receiver NPC. Only a mission in Success: an active one, however
        /// completeable, is refused rather than completed, so this cannot stand in for the turn-in.
        /// CompleteRadioMission pays the same owed reward, and is what the retail client sends.
        /// </summary>
        internal bool TryRewardRadioMission(Client client, uint missionId, int? selectionIndex, int? rating)
        {
            if (client == null)
                return false;
            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client))
                    return Reject($"Rejected mission {missionId} radio reward: character is not active in the world.");
                if (!client.Player.Missions.TryGetValue(missionId, out var mission) ||
                    mission.State != MissionState.Success)
                    return Reject($"Rejected mission {missionId} radio reward: only a succeeded mission with its reward owed is rewarded.");
                return TryGrantMission(client, null, missionId, selectionIndex, rating, MissionState.Success,
                    requireCompletable: false, publishCompleted: false,
                    topicKind: MissionConversationTopicKind.MissionCompletion);
            }
        }

        internal bool TryCompleteRadioMission(Client client, uint missionId, int? selectionIndex, int? rating)
        {
            if (client == null)
                return false;
            lock (client.SyncRoot)
            {
                var successful = client.Player?.Missions.TryGetValue(missionId, out var mission) == true &&
                    mission.State == MissionState.Success;
                return TryGrantMission(client, null, missionId, selectionIndex, rating,
                    successful ? MissionState.Success : MissionState.Active, !successful, !successful,
                    MissionConversationTopicKind.MissionCompletion);
            }
        }

        private bool TryGrantMission(
            Client client,
            ulong? npcEntityId,
            uint missionId,
            int? selectionIndex,
            int? rating,
            MissionState expectedState,
            bool requireCompletable,
            bool publishCompleted,
            MissionConversationTopicKind topicKind)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                MissionConversationSession conversation = null;
                MissionConversationTopic offeredTopic = null;
                var radioSession = npcEntityId.HasValue ? null : MissionSessionIdentity.Capture(client);
                if (npcEntityId.HasValue &&
                    (!Interactions.TryGetTopic(client, npcEntityId.Value, new(topicKind, missionId),
                        out conversation, out offeredTopic) || conversation.Target.Creature == null ||
                        offeredTopic.AssignmentState != expectedState) ||
                    !npcEntityId.HasValue && radioSession == null)
                    return Reject($"Rejected mission {missionId} turn-in: source session is unavailable.");
                if (!TryGetOperationalMission(missionId, out var definition))
                    return Reject($"Rejected mission {missionId} turn-in: definition is not operational.");
                if (!definition.CompletionChannel.HasFlag(npcEntityId.HasValue ? MissionChannel.Npc : MissionChannel.Radio))
                    return Reject($"Rejected mission {missionId} turn-in: the completion channel is not authorized.");
                if (!_catalog.Rewards.TryGetValue(missionId, out var rewardDefinition))
                    return Reject($"Rejected mission {missionId} turn-in: no approved reward definition is loaded.");
                if (rating.HasValue)
                    return Reject($"Rejected mission {missionId} turn-in: ratings are not supported.");
                // Character Unique: a chosen reward of a template held is refused, so another can
                // be chosen. A fixed one is left out of the grant (MissionRewardGrant.PlanAndSave).
                if (selectionIndex is int chosen && chosen >= 0 && chosen < rewardDefinition.SelectableItems.Count &&
                    !InventoryManager.Instance.MayReceive(client.Player,
                        ItemManager.Instance.GetItemTemplateById(rewardDefinition.SelectableItems[chosen].ItemTemplateId)))
                {
                    InventoryManager.TellCharacterUnique(client);
                    return Reject($"Rejected mission {missionId} turn-in: the chosen reward is Character Unique and already held.");
                }
                if (conversation?.Target.Creature is { } npc &&
                    (npc.Npc == null || npc.DbId != definition.MissionReciver))
                    return Reject($"Rejected mission {missionId} turn-in: NPC {npc.DbId} is not its authoritative receiver.");
                client.Player.Missions.TryGetValue(missionId, out var runtimeMission);
                if (!MissionRuntime.CanTurnIn(runtimeMission, expectedState, requireCompletable).Accepted)
                    return Reject($"Rejected mission {missionId} turn-in: runtime mission is not in the required state.");
                if (!_requirements.Evaluate(client.Player, definition.TurnInRequirement))
                    return Reject($"Rejected mission {missionId} turn-in: authored turn-in requirement is not satisfied.");
                if (!_manifestationManager.ValidateProgressionForClient(client))
                    return false;

                MissionRewardGrant grant = null;
                Action<Client> inventoryPublication = null;
                var progressPlan = MissionProgressPublicationPlan.Empty;
                var rejectedConversation = false;
                DateTime rewardedAt = default;
                Race? hybridUnlocked = null;
                try
                {
                    try
                    {
                        using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                        unitOfWork.ExecuteTransaction(() =>
                        {
                            if (npcEntityId.HasValue
                                ? !Interactions.ValidateDurable(client, conversation, offeredTopic, unitOfWork)
                                : !RadioAuthorityIsCurrent())
                            {
                                rejectedConversation = true;
                                throw new GameplayRejectionException("Mission turn-in conversation changed before persistence.");
                            }
                            var character = unitOfWork.Characters.Get(client.Player.Id);
                            var requirements = _requirements.Capture(client.Player, definition.TurnInRequirement, unitOfWork);
                            var mission = unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id, missionId);
                            if (character == null || client.AccountEntry == null ||
                                character.AccountId != client.AccountEntry.Id)
                                throw new GameplayRejectionException("Durable character owner changed.");
                            if (mission == null ||
                                !runtimeMission.MatchesAssignment(mission.AssignmentId, mission.Generation, mission.ContentRevision) ||
                                mission.MissionState != (uint)expectedState ||
                                requireCompletable && !mission.Completeable ||
                                expectedState == MissionState.Success && mission.Completeable)
                                throw new GameplayRejectionException("Durable mission is not in the required state.");
                            if (unitOfWork.CharacterMissions.Runtime.WasRewarded(mission.AssignmentId))
                                throw new GameplayRejectionException("This assignment already has a reward receipt.");
                            inventoryPublication = MissionInventory.PlanTermination(client, unitOfWork, this, mission,
                                MissionItemTermination.Completion);
                            // Recompute from the same durable assignment as the receipt. A stale
                            // conversation or in-memory objective must never mint extra credits.
                            var earned = rewardDefinition;
                            if (_catalog.SceneBindings.GetValueOrDefault(missionId)?.ObjectiveCreditBonuses is { Count: > 0 } bonuses)
                            {
                                var progress = unitOfWork.CharacterMissionProgress.GetTracked(client.Player.Id, missionId);
                                earned = earned.WithCreditBonuses(bonuses, id => progress.TryGetValue(id, out var objective) &&
                                    objective.ObjectiveState == (byte)MissionObjectiveState.Completed);
                            }
                            grant = earned.CreateGrant(
                                selectionIndex,
                                _beforeRewardItemPublication);
                            grant.MissionId = missionId;
                            grant.PlanAndSave(client, character, unitOfWork, _manifestationManager);
                            var progressEvents = grant.CreateItemAcquisitionEvents();
                            if (publishCompleted)
                                progressEvents = new[] { MissionProgressEvent.Mission(missionId) }
                                    .Concat(progressEvents).ToArray();
                            progressPlan = PlanProgress(
                                client,
                                progressEvents,
                                unitOfWork);
                            mission.MissionState = (uint)MissionState.Completed;
                            mission.Completeable = false;
                            mission.Version++;
                            rewardedAt = _utcNow();
                            DateTime? rewardWindow = null;
                            unitOfWork.CharacterMissions.Runtime.Archive(mission, rewardedAt, rewardWindow);
                            var historyProgress = PlanHistoryProgress(client,
                                new[] { MissionProgressEvent.Mission(missionId) }, unitOfWork);
                            if (historyProgress != null)
                            {
                                if (ReferenceEquals(progressPlan, MissionProgressPublicationPlan.Empty))
                                    progressPlan = historyProgress;
                                else
                                    progressPlan.AttachAggregates(historyProgress);
                            }
                            MissionRequirementService.ExpectAssignment(unitOfWork, client.Player.Id, missionId,
                                MissionState.Completed, archived: true);
                            unitOfWork.CharacterMissions.Runtime.Add(new MissionReceiptEntry
                            {
                                OwnerId = mission.AssignmentId, Generation = mission.Generation,
                                OperationKey = "mission-reward", Kind = "Grant", CreatedAtUtc = rewardedAt
                            });
                            hybridUnlocked = HybridUnlocks.Record(unitOfWork, client.AccountEntry, missionId);
                            _deadlineService.SynchronizeMission(
                                unitOfWork,
                                client.Player.Id,
                                definition,
                                mission,
                                unitOfWork.CharacterMissionProgress.GetTracked(
                                    client.Player.Id,
                                    missionId));
                            if (npcEntityId.HasValue
                                ? !Interactions.ValidateSession(client, conversation, offeredTopic)
                                : !RadioAuthorityIsCurrent())
                            {
                                rejectedConversation = true;
                                throw new GameplayRejectionException("Mission turn-in conversation changed during persistence.");
                            }
                            TransactionValidation.BeforeValidation(unitOfWork, () =>
                            {
                                rewardedAt = _utcNow();
                                if (rewardedAt.Kind != DateTimeKind.Utc)
                                    throw new GameplayRejectionException("Mission rewards require a UTC clock.");
                                rewardWindow = definition.RepeatPolicy.Kind == MissionRepeatKind.Daily
                                    ? (DateTime?)definition.RepeatPolicy.WindowStartUtc(rewardedAt) : null;
                                if (rewardWindow.HasValue && unitOfWork.CharacterMissions.Runtime.HasRewardWindow(
                                    client.Player.Id, missionId, rewardWindow.Value, runtimeMission.AssignmentId))
                                    throw new GameplayRejectionException("The commit's Daily reward window is already claimed.");
                                unitOfWork.CharacterMissions.Runtime.FinalizeReward(
                                    runtimeMission.AssignmentId, runtimeMission.Generation, rewardedAt, rewardWindow);
                            });
                            TransactionValidation.AtCommitBoundary(unitOfWork, () =>
                            {
                                requirements?.Validate();
                                var current = unitOfWork.CharacterMissions.Runtime.ReadAssignment(client.Player.Id, missionId);
                                if (current == null || !runtimeMission.MatchesAssignment(
                                    current.AssignmentId, current.Generation, current.ContentRevision) ||
                                    (npcEntityId.HasValue
                                        ? !Interactions.ValidateAfterPlanning(client, conversation, offeredTopic, unitOfWork)
                                        : !RadioAuthorityIsCurrent()))
                                {
                                    rejectedConversation = true;
                                    throw new GameplayRejectionException("Reward attempt changed before commit.");
                                }
                                if (!npcEntityId.HasValue)
                                {
                                    var radioAssignment = unitOfWork.CharacterMissions.Runtime.ReadAssignment(radioSession.CharacterId, missionId);
                                    if (radioAssignment == null || !runtimeMission.MatchesAssignment(
                                        radioAssignment.AssignmentId, radioAssignment.Generation, radioAssignment.ContentRevision) ||
                                        !unitOfWork.MissionOffers.IsOwnedBy(radioSession.CharacterId, radioSession.AccountId) ||
                                        !RadioAuthorityIsCurrent())
                                    {
                                        rejectedConversation = true;
                                        throw new GameplayRejectionException("Radio reward authority changed at the commit boundary.");
                                    }
                                }
                                if (rewardWindow.HasValue && definition.RepeatPolicy.WindowStartUtc(_utcNow()) != rewardWindow.Value)
                                    throw new GameplayRejectionException("Daily reset crossed during final validation; retry in the new window.");
                            });
                        });
                    }
                    catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                    {
                        Logger.WriteLog(LogType.Error,
                            $"Unable to complete mission {missionId} for character {client.Player.Id}: {error}");
                        if (!rejectedConversation)
                            ReconcileMissionFromDurable(client, missionId);
                        TellRejection(client, error);
                        return false;
                    }

                    if (npcEntityId.HasValue)
                        client.MissionConversation = null;
                    client.Player.Missions[missionId] =
                        new MissionLog(
                            missionId,
                            MissionState.Completed,
                            false,
                            runtimeMission.Objectives, runtimeMission.AssignmentId, runtimeMission.Generation, runtimeMission.ContentRevision);
                    client.Player.MissionHistory[missionId] = MissionState.Completed;
                    client.Player.MissionSuccessHistory.Add(missionId);
                    client.Player.MissionRewardTimes[missionId] = rewardedAt;
                    grant.ConvergeRuntime(client);
                    inventoryPublication?.Invoke(client);
                    if (publishCompleted)
                    {
                        PublishMissionPacket(
                            client,
                            new MissionCompleteablePacket(missionId, false),
                            $"mission {missionId} no longer completable");
                        PublishMissionPacket(
                            client,
                            new MissionCompletedPacket(missionId),
                            $"mission {missionId} completed");
                    }
                    progressPlan.Publish(client);
                    grant.Publish(client, _manifestationManager);
                    TryPublish(() => Scenes.MissionChanged(client, missionId, "Rewarded"),
                        $"mission {missionId} experience outcome");
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new MissionRewardedPacket(missionId)),
                        $"mission {missionId} rewarded");
                    TryPublish(() => HybridUnlocks.Granted(client, hybridUnlocked),
                        $"mission {missionId} hybrid unlock");
                    _protocol.PublishAudio(client, missionId, Rasa.Missions.Content.MissionAudioEvent.Completed);
                    RefreshNpcConversationStatuses(client);
                    TryPublish(() => OfferAfterTurnIn(client, missionId),
                        $"mission {missionId} follow-up radio offers");
                    return true;
                }
                finally
                {
                    grant?.Dispose();
                }

                bool RadioAuthorityIsCurrent() =>
                    radioSession?.IsCurrent(client) == true &&
                    TryGetOperationalMission(missionId, out var currentDefinition) &&
                    ReferenceEquals(definition, currentDefinition) &&
                    client.Player.Missions.TryGetValue(missionId, out var currentLog) &&
                    runtimeMission.MatchesAssignment(currentLog.AssignmentId, currentLog.Generation, currentLog.ContentRevision) &&
                    currentLog.State == expectedState &&
                    (runtimeMission.ContentRevision == definition.ContentRevision || runtimeMission.ContentRevision == "legacy");
            }
        }

        /// <summary>
        /// Tells the player why an accept, a turn-in or a dialogue step did not go through, when the
        /// rejection is one they can do something about (an item grant with no room: a full backpack
        /// and inbox). Other rejections stay in the server log.
        /// </summary>
        private static void TellRejection(Client client, Exception error)
        {
            if (GameplayRejectionException.PlayerMessageOf(error) is { } message)
                CommunicatorManager.ShowPlayerMessage(client, message);
        }

        private void ReconcileMissionFromDurable(Client client, uint missionId)
        {
            client.Player.Missions.TryGetValue(missionId, out var previous);
            var previousObjectiveStates = previous?.Objectives.ToDictionary(
                entry => entry.Key,
                entry => entry.Value.State) ??
                new Dictionary<uint, MissionObjectiveState>();

            try
            {
                using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                MissionJournalAdapter.ApplyHistory(client.Player, unitOfWork.CharacterMissions.Runtime.History(client.Player.Id));
                Hydrate(
                    client.Player,
                    unitOfWork.CharacterMissions.Get(client.Player.Id),
                    unitOfWork.CharacterMissionProgress.Get(client.Player.Id));
            }
            catch (Exception error) when (GameplayRejectionException.IsExpected(error))
            {
                Logger.WriteLog(
                    LogType.Error,
                    $"Unable to reconcile mission {missionId} for character {client.Player.Id}: {error}");
                return;
            }

            if (!client.Player.Missions.TryGetValue(missionId, out var current))
            {
                if (previous != null && previous.State is
                    MissionState.Success or MissionState.Failed or MissionState.Completed)
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new MissionClearedPacket(missionId)),
                        $"mission {missionId} cleared reconciliation");
                return;
            }

            if (previous == null || !previous.MatchesAssignment(current.AssignmentId, current.Generation, current.ContentRevision))
                return;
            foreach (var objective in current.Objectives)
                if (IsObjectiveVisible(missionId, objective.Key) &&
                    objective.Value.State == MissionObjectiveState.Failed &&
                    (!previousObjectiveStates.TryGetValue(
                         objective.Key,
                         out var previousState) ||
                     previousState != MissionObjectiveState.Failed))
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new ObjectiveFailedPacket(missionId, objective.Key)),
                        $"mission {missionId} objective {objective.Key} failed reconciliation");

            if (previous.State == current.State)
                return;

            switch (current.State)
            {
                case MissionState.Failed:
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new MissionFailedPacket(missionId)),
                        $"mission {missionId} failed reconciliation");
                    break;
                case MissionState.Success:
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new MissionCompleteablePacket(missionId, false)),
                        $"mission {missionId} completable reconciliation");
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new MissionCompletedPacket(missionId)),
                        $"mission {missionId} success reconciliation");
                    break;
                case MissionState.Completed:
                    if (previous?.State != MissionState.Success)
                    {
                        TryPublish(
                            () => client.CallMethod(
                                client.Player.EntityId,
                                new MissionCompleteablePacket(missionId, false)),
                            $"mission {missionId} completable reconciliation");
                        TryPublish(
                            () => client.CallMethod(
                                client.Player.EntityId,
                                new MissionCompletedPacket(missionId)),
                            $"mission {missionId} completion reconciliation");
                    }
                    TryPublish(
                        () => client.CallMethod(
                            client.Player.EntityId,
                            new MissionRewardedPacket(missionId)),
                        $"mission {missionId} reward reconciliation");
                    TryPublish(() => OfferAfterTurnIn(client, missionId),
                        $"mission {missionId} follow-up radio offers after reconciliation");
                    break;
            }
        }

        internal bool TryCompleteNpcObjective(
            Client client,
            ulong npcEntityId,
            uint missionId,
            uint objectiveId,
            uint playerFlagId) =>
            TryApplyDialogue(client, npcEntityId,
                new(MissionConversationTopicKind.ObjectiveCompletion, missionId, objectiveId, playerFlagId));

        internal bool TryPerformNpcChoice(Client client, ulong npcEntityId, uint missionId, uint objectiveId,
            uint playerFlagId, int choiceIdx) =>
            choiceIdx is >= 1 and <= 3 && TryApplyDialogue(client, npcEntityId,
                new(MissionConversationTopicKind.ObjectiveChoice, missionId, objectiveId, playerFlagId), choiceIdx);

        private bool TryApplyDialogue(Client client, ulong entityId, MissionConversationTopicKey key, int? choiceIdx = null)
        {
            if (client == null)
                return false;
            lock (client.SyncRoot)
            {
                if (!Interactions.TryGetTopic(client, entityId, key, out var conversation, out var offeredTopic) ||
                    !TryGetOperationalMission(key.MissionId, out var definition) ||
                    !definition.Objectives.TryGetValue(offeredTopic.ProgressionObjectiveId, out var objectiveDefinition))
                    return Reject($"Rejected mission {key.MissionId} dialogue: the offered topic is unavailable.");
                var objectiveId = offeredTopic.ProgressionObjectiveId;
                if (!client.Player.Missions.TryGetValue(key.MissionId, out var runtimeMission) ||
                    runtimeMission.State != MissionState.Active ||
                    !runtimeMission.Objectives.TryGetValue(objectiveId, out var runtimeObjective) ||
                    runtimeObjective.State != MissionObjectiveState.Incomplete)
                    return Reject($"Rejected mission {key.MissionId} dialogue: runtime state is not incomplete.");
                var dialogueRequirement = DialogueRequirement(definition, objectiveId, offeredTopic.Dialogue);
                if (!_requirements.Evaluate(client.Player, dialogueRequirement))
                    return Reject($"Rejected mission {key.MissionId} dialogue: objective requirement is not satisfied.");
                var presentation = conversation.Target.Object is { } obj
                    ? ObjectConversations.Presentation(client, obj)
                    : MissionConversationProjection.ForNpc(definition, conversation.Target.NpcPackageId)
                        .SingleOrDefault(candidate => candidate.Key == key);
                if (presentation?.Key != key || presentation.ProgressionObjectiveId != objectiveId ||
                    presentation.Definition != offeredTopic.Dialogue)
                    return Reject($"Rejected mission {key.MissionId} dialogue: authored binding changed.");
                if (offeredTopic.Dialogue.SourceCreatureId is uint sourceCreature &&
                    (!MapInstanceScope.TryGetCreature(client.Player.MapChannel, entityId, out var sourceActor) ||
                     sourceActor.DbId != sourceCreature))
                    return Reject($"Rejected mission {key.MissionId} dialogue: this native package belongs to another creature.");

                var transitionId = offeredTopic.Dialogue.TransitionId;
                if (choiceIdx.HasValue)
                {
                    if (offeredTopic.Dialogue.Choices?.TryGetValue(choiceIdx.Value, out var branch) != true)
                        return Reject($"Rejected mission {key.MissionId} dialogue: choice is not authored.");
                    transitionId = branch;
                }
                var transition = transitionId.HasValue
                    ? objectiveDefinition.GetExecutableTransitionsOrLegacyDefault()
                        .SingleOrDefault(candidate => candidate.TransitionId == transitionId.Value) : null;
                if (transitionId.HasValue && transition == null ||
                    !transitionId.HasValue && (choiceIdx.HasValue || conversation.Target.Object == null))
                    return Reject($"Rejected mission {key.MissionId} dialogue: transition is unavailable.");
                var plan = MissionProgressPublicationPlan.Empty;
                try
                {
                    using var unit = _gameUnitOfWorkFactory.CreateChar();
                    unit.ExecuteTransaction(() =>
                    {
                        if (!Interactions.ValidateDurable(client, conversation, offeredTopic, unit))
                            throw new GameplayRejectionException("Mission dialogue changed before persistence.");
                        var requirementGuard = _requirements.Capture(client.Player, dialogueRequirement, unit);
                        plan = transition == null
                            ? PlanProgress(client, new[] { MissionProgressEvent.Interaction((uint)conversation.Target.ClassId) },
                                unit, new HashSet<(uint, uint)> { (key.MissionId, objectiveId) })
                            : PlanTransitionCandidates(client, new[]
                            {
                                new ProgressCandidate(definition, runtimeMission, objectiveDefinition, runtimeObjective,
                                    transition, default)
                            }, unit, requirementsFrozen: false);
                        if (!plan.HasChanges)
                            throw new GameplayRejectionException("Mission dialogue has no eligible transition.");
                        if (!Interactions.ValidateSession(client, conversation, offeredTopic))
                            throw new GameplayRejectionException("Mission dialogue changed during persistence.");
                        TransactionValidation.AtCommitBoundary(unit, () =>
                        {
                            requirementGuard?.Validate();
                            if (!Interactions.ValidateAfterPlanning(client, conversation, offeredTopic, unit))
                                throw new GameplayRejectionException("Mission dialogue changed during final persistence.");
                        });
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Unable to apply mission {key.MissionId} dialogue for character {client.Player.Id}: {error}");
                    TellRejection(client, error);
                    return false;
                }

                client.MissionConversation = null;
                plan.Publish(client);
                if (choiceIdx.HasValue)
                    TryPublish(() => client.CallMethod(entityId,
                        new ConversePacket(new() { [ConversationType.EndConversation] = true })),
                        $"mission {key.MissionId} choice closure");
                if (conversation.Target.Object is { } completedObject)
                    TryPublish(() => client.CallMethod(entityId, ObjectConversations.Status(client, completedObject)),
                        $"mission {key.MissionId} object conversation closure");
                // A menu's choice that kept its objective open: the page it chose, at once.
                if (choiceIdx.HasValue && conversation.Target.Object is { MissionConversation: { Menu: true } } menu &&
                    ObjectConversations.IsAvailable(client, menu))
                    ObjectConversations.Open(client, entityId);
                return true;
            }
        }

        private static MissionRequirement DialogueRequirement(Mission mission, uint objectiveId,
            MissionDialogueTopicDefinition topic)
        {
            var objective = mission.ObjectiveRequirements.GetValueOrDefault(objectiveId);
            return topic?.Requirement == null ? objective :
                objective == null ? topic.Requirement :
                new AllRequirements(new[] { objective, topic.Requirement });
        }

        internal bool IsDialogueEligible(Manifestation player, uint missionId,
            MissionDialogueTopicDefinition topic, ICharUnitOfWork unit = null) =>
            TryGetOperationalMission(missionId, out var mission) &&
            _requirements.Evaluate(player, DialogueRequirement(mission, topic.ObjectiveId, topic), unit);

        internal void ApplyScenarioPlan(Client client, MissionScenarioPlan plan) =>
            plan.ApplyRuntime(client, _manifestationManager, this);

        private MissionScenarioPlan PlanRelatedMissionFailure(Client client, uint targetMissionId, ICharUnitOfWork unit)
        {
            var plan = new MissionScenarioPlan();
            if (!TryPlanRequiredMissionFailure(client, targetMissionId, unit, plan))
                throw new GameplayRejectionException("The related objective could not fail atomically.");
            var assignment = unit.CharacterMissions.GetByCharacterAndMission(client.Player.Id, targetMissionId);
            var cancelled = Scenes.CancelAssignment(unit, assignment);
            plan.AddPostCommit(() => Scenes.CompleteAssignmentCancellation(cancelled));
            return plan;
        }

        internal bool TryPlanRequiredMissionFailure(Client client, uint targetMissionId, ICharUnitOfWork unit,
            MissionScenarioPlan plan)
        {
            if (!TryGetOperationalMission(targetMissionId, out var definition) ||
                !client.Player.Missions.TryGetValue(targetMissionId, out var runtime) ||
                runtime.State != MissionState.Active)
                throw new GameplayRejectionException("The related mission is not an active assignment.");
            var assignment = unit.CharacterMissions.GetByCharacterAndMission(client.Player.Id, targetMissionId);
            if (assignment?.MissionState != (uint)MissionState.Active ||
                !runtime.MatchesAssignment(assignment.AssignmentId, assignment.Generation, assignment.ContentRevision))
                throw new GameplayRejectionException("The related assignment changed before failure.");
            var objectives = unit.CharacterMissionProgress.GetTracked(client.Player.Id, targetMissionId);
            var required = definition.Objectives.Values.OrderBy(objective => objective.Ordinal)
                .FirstOrDefault(objective => objective.IsRequired == true &&
                    objectives.TryGetValue(objective.ObjectiveId, out var state) &&
                    state.ObjectiveState == (byte)MissionObjectiveState.Incomplete);
            if (required == null)
                throw new GameplayRejectionException("The related mission no longer has an incomplete required objective.");
            return TryPlanScenarioObjectiveAction(client, targetMissionId, required.ObjectiveId,
                MissionScenarioStepKind.FailObjective, unit, plan);
        }

        internal bool TryRewardNpcMission(
            Client client,
            ulong npcEntityId,
            uint missionId,
            int? selectionIndex,
            int? rating)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client))
                    return Reject($"Rejected mission {missionId} reward: character is not active in the world.");
                if (!TryGetOperationalMission(missionId, out _))
                    return Reject($"Rejected mission {missionId} reward: definition is not operational.");
            }

            return TryGrantMission(
                client,
                npcEntityId,
                missionId,
                selectionIndex,
                rating,
                MissionState.Success,
                requireCompletable: false,
                publishCompleted: false,
                topicKind: MissionConversationTopicKind.LegacyReward);
        }

        /// <summary>
        /// ForceCompleteObjective and .completeobjective: a GM completes one of a player's objectives
        /// as if it had been done. The objective's authored transition to Completed runs with its
        /// progress rule set aside - its reveals, activations, flags, spawns and scenarios happen,
        /// its counters stay where they are - or, for an objective with none, a bare completion.
        /// Objective requirements are not asked; the mission's own completeability, the durable
        /// checks and the publication to the player are the normal progress path's. Only an
        /// incomplete objective of an active mission. <paramref name="by"/> goes in the log.
        /// </summary>
        internal bool TryForceCompleteObjective(Client client, uint missionId, uint objectiveId, string by)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client))
                    return Reject($"Rejected forced completion of mission {missionId} objective {objectiveId}: character is not active in the world.");
                if (!TryGetOperationalMission(missionId, out var definition) ||
                    !definition.Objectives.TryGetValue(objectiveId, out var objectiveDefinition))
                    return Reject($"Rejected forced completion of mission {missionId} objective {objectiveId}: no such operational objective.");
                if (!client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                    runtimeMission.State != MissionState.Active ||
                    !runtimeMission.Objectives.TryGetValue(objectiveId, out var runtimeObjective) ||
                    runtimeObjective.State != MissionObjectiveState.Incomplete)
                    return Reject($"Rejected forced completion of mission {missionId} objective {objectiveId}: it is not an incomplete objective of an active mission.");

                var authored = objectiveDefinition.GetExecutableTransitionsOrLegacyDefault()
                    .Where(transition => (transition.ToState ?? MissionObjectiveState.Completed) == MissionObjectiveState.Completed)
                    .OrderBy(transition => transition.Sequence)
                    .ThenBy(transition => transition.TransitionId)
                    .FirstOrDefault();
                var forced = new MissionObjectiveExecutableTransition(authored?.TransitionId ?? 0, authored?.Sequence ?? 0,
                    MissionObjectiveState.Completed, null, null, null, null, authored?.Actions);

                var plan = MissionProgressPublicationPlan.Empty;
                try
                {
                    using var unit = _gameUnitOfWorkFactory.CreateChar();
                    unit.ExecuteTransaction(() =>
                    {
                        plan = PlanTransitionCandidates(client, new[]
                        {
                            new ProgressCandidate(definition, runtimeMission, objectiveDefinition, runtimeObjective, forced, default)
                        }, unit, requirementsFrozen: true);
                        if (!plan.HasChanges)
                            throw new GameplayRejectionException("Forced objective completion changed nothing.");
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Unable to force mission {missionId} objective {objectiveId} complete for character {client.Player.Id}: {error.Message}");
                    return false;
                }

                plan.Publish(client);
                Logger.WriteLog(LogType.Security,
                    $"{by} forced mission {missionId} objective {objectiveId} complete for {client.Player.Name} {client.Player.FamilyName} (character {client.Player.Id}).");
                return true;
            }
        }

        internal bool TryFailObjective(
            Client client,
            uint missionId,
            uint objectiveId)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    !TryGetOperationalMission(missionId, out var definition) ||
                    !definition.Objectives.TryGetValue(objectiveId, out var objectiveDefinition) ||
                    !client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                    runtimeMission.State != MissionState.Active ||
                    !runtimeMission.Objectives.TryGetValue(objectiveId, out var runtimeObjective) ||
                    runtimeObjective.State != MissionObjectiveState.Incomplete)
                    return false;

                var publicationPlan = MissionFailurePublicationPlan.Empty;
                MissionProgressPublicationPlan aggregatePlan = null;
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        var durableMission =
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id, missionId);
                        var durableObjectives =
                            unitOfWork.CharacterMissionProgress.GetTracked(
                                client.Player.Id, missionId);
                        durableObjectives.TryGetValue(
                            objectiveId, out var durableObjective);
                        if (durableMission?.MissionState != (uint)MissionState.Active ||
                            !runtimeMission.MatchesAssignment(durableMission.AssignmentId, durableMission.Generation, durableMission.ContentRevision) ||
                            durableObjective?.ObjectiveState !=
                            (byte)MissionObjectiveState.Incomplete)
                            throw new GameplayRejectionException(
                                "Durable mission objective cannot fail from its current state.");

                        aggregatePlan = RegisterAggregates(client, definition, durableMission, durableObjectives, unitOfWork);
                        durableObjective.ObjectiveState =
                            (byte)MissionObjectiveState.Failed;
                        var failMission = objectiveDefinition.IsRequired.Value;
                        var completeable = !failMission &&
                            definition.Objectives.Values
                                .Where(objective => objective.IsRequired.Value)
                                .All(objective =>
                                    durableObjectives.TryGetValue(
                                        objective.ObjectiveId,
                                        out var requiredObjective) &&
                                    requiredObjective.ObjectiveState ==
                                        (byte)MissionObjectiveState.Completed);
                        var completeableChanged =
                            durableMission.Completeable != completeable;
                        durableMission.Completeable = completeable;
                        if (failMission)
                        {
                            durableMission.MissionState = (uint)MissionState.Failed;
                            unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
                        }
                        ValidateAttemptAtCommit(unitOfWork, client.Player.Id, runtimeMission);
                        _deadlineService.SynchronizeMission(
                            unitOfWork,
                            client.Player.Id,
                            definition,
                            durableMission,
                            durableObjectives);
                        publicationPlan = new MissionFailurePublicationPlan(
                            missionId,
                            objectiveId,
                            failMission ? MissionState.Failed : MissionState.Active,
                            completeable,
                            completeableChanged,
                            publishMissionStatus:
                                objectiveDefinition.GetExecutableTransitionsOrLegacyDefault()
                                    .Any(transition =>
                                        transition.ProgressRule?.Kind == MissionProgressEventKind.DeadlineElapsed),
                            inventoryPublication: MissionInventory.Plan(client, unitOfWork, this, missionId),
                            assignment: runtimeMission);
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(
                        LogType.Error,
                        $"Unable to fail mission {missionId} objective {objectiveId}: {error}");
                    return false;
                }

                if (aggregatePlan == null)
                    publicationPlan.Publish(client, this);
                else if (MissionStatePublication.Converge(client, aggregatePlan.CommittedMissions.Values))
                {
                    publicationPlan.Publish(client, this, convergeMission: false);
                    aggregatePlan.Publish(client, convergeFlags: false, convergeMissions: false);
                }

                // A failed mission is its giver's to give again, and is shown over them.
                RefreshNpcConversationStatuses(client);
                return true;
            }
        }

        internal bool TryFailMission(Client client, uint missionId)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    !TryGetOperationalMission(missionId, out _) ||
                    !client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                    runtimeMission.State != MissionState.Active)
                    return false;

                Action<Client> inventoryPublication = null;
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        var durableMission =
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id, missionId);
                        if (durableMission?.MissionState != (uint)MissionState.Active ||
                            !runtimeMission.MatchesAssignment(durableMission.AssignmentId, durableMission.Generation, durableMission.ContentRevision))
                            throw new GameplayRejectionException(
                                "Durable mission cannot fail from its current state.");
                        durableMission.MissionState = (uint)MissionState.Failed;
                        durableMission.Completeable = false;
                        unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
                        ValidateAttemptAtCommit(unitOfWork, client.Player.Id, runtimeMission);
                        _deadlineService.SynchronizeMission(
                            unitOfWork,
                            client.Player.Id,
                            _catalog.Missions[missionId],
                            durableMission,
                            unitOfWork.CharacterMissionProgress.GetTracked(
                                client.Player.Id,
                                missionId));
                        inventoryPublication = MissionInventory.Plan(client, unitOfWork, this, missionId);
                    });
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(
                        LogType.Error,
                        $"Unable to fail mission {missionId}: {error}");
                    return false;
                }

                runtimeMission.State = MissionState.Failed;
                runtimeMission.Completeable = false;
                client.Player.MissionHistory[missionId] = MissionState.Failed;
                inventoryPublication?.Invoke(client);
                client.CallMethod(
                    client.Player.EntityId,
                    new MissionFailedPacket(missionId));

                // A failed mission is its giver's to give again, and is shown over them.
                RefreshNpcConversationStatuses(client);
                return true;
            }
        }

        internal bool TryPlanScenarioObjectiveAction(
            Client client,
            uint missionId,
            uint objectiveId,
            MissionScenarioStepKind actionKind,
            ICharUnitOfWork unitOfWork,
            MissionScenarioPlan scenarioPlan)
        {
            if (client?.Player == null ||
                unitOfWork == null ||
                scenarioPlan == null ||
                !TryGetOperationalMission(missionId, out var definition) ||
                !client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                runtimeMission.State != MissionState.Active ||
                !definition.Objectives.TryGetValue(objectiveId, out var objectiveDefinition) ||
                !runtimeMission.Objectives.TryGetValue(objectiveId, out var runtimeObjective))
                return false;

            var durableMission = unitOfWork.CharacterMissions.GetByCharacterAndMission(
                client.Player.Id,
                missionId);
            var durableObjectives = unitOfWork.CharacterMissionProgress.GetTracked(
                client.Player.Id,
                missionId);
            if (durableMission?.MissionState != (uint)MissionState.Active ||
                !runtimeMission.MatchesAssignment(durableMission.AssignmentId, durableMission.Generation, durableMission.ContentRevision) ||
                !durableObjectives.TryGetValue(objectiveId, out var durableObjective))
                return false;
            ValidateAttemptAtCommit(unitOfWork, client.Player.Id, runtimeMission);
            var aggregatePlan = RegisterAggregates(client, definition, durableMission, durableObjectives, unitOfWork);
            if (aggregatePlan != null)
                scenarioPlan.AddProgressPlan(aggregatePlan);
            scenarioPlan.CaptureMission(unitOfWork, durableMission, durableObjectives);

            switch (actionKind)
            {
                case MissionScenarioStepKind.RevealObjective:
                    if (durableObjective.ObjectiveState != (byte)MissionObjectiveState.Inactive)
                        return durableObjective.ObjectiveState ==
                            (byte)MissionObjectiveState.NotAssigned;

                    durableObjective.ObjectiveState = (byte)MissionObjectiveState.NotAssigned;
                    scenarioPlan.AddPublication(() =>
                        PublishMissionPacket(
                            client,
                            new ObjectiveRevealedPacket(
                                missionId,
                                objectiveId,
                                BuildPublishedMissionInfo(
                                    client.Player,
                                    definition,
                                    runtimeMission)),
                            $"mission {missionId} objective {objectiveId} revealed"));
                    return true;

                case MissionScenarioStepKind.ActivateObjective:
                    if (durableObjective.ObjectiveState is
                        (byte)MissionObjectiveState.Incomplete or
                        (byte)MissionObjectiveState.Completed or
                        (byte)MissionObjectiveState.Failed)
                        return true;
                    if (durableObjective.ObjectiveState is not
                        ((byte)MissionObjectiveState.Inactive) and not
                        ((byte)MissionObjectiveState.NotAssigned))
                        return false;

                    durableObjective.ObjectiveState = (byte)MissionObjectiveState.Incomplete;
                    scenarioPlan.AddPublication(() =>
                        PublishMissionPacket(
                            client,
                            new ObjectiveActivatedPacket(missionId, objectiveId),
                            $"mission {missionId} objective {objectiveId} activated"));
                    return true;

                case MissionScenarioStepKind.CompleteObjective:
                    if (durableObjective.ObjectiveState != (byte)MissionObjectiveState.Incomplete ||
                        runtimeObjective.State != MissionObjectiveState.Incomplete)
                        return false;
                    var objectiveDeadline = unitOfWork.CharacterMissionDeadlines.Get(client.Player.Id, missionId);
                    if (MissionDeadlineService.BlocksProgress(definition, objectiveDeadline, durableObjectives, _utcNow()))
                        return false;
                    var requirement = definition.ObjectiveRequirements.GetValueOrDefault(objectiveId);
                    if (!_requirements.Evaluate(client.Player, requirement) ||
                        !_requirements.Evaluate(client.Player, requirement, unitOfWork))
                        return false;

                    var revealed = objectiveDefinition.RevealedObjectiveIds.ToArray();
                    var activated = objectiveDefinition.ActivatedObjectiveIds.ToArray();
                    var appliedRevealed = new List<uint>();
                    var appliedActivated = new List<uint>();
                    durableObjective.ObjectiveState = (byte)MissionObjectiveState.Completed;
                    var completionTitle = GrantObjectiveTitle(objectiveDefinition, unitOfWork, client);
                    foreach (var successorId in revealed)
                    {
                        if (!durableObjectives.TryGetValue(successorId, out var successor))
                            throw new GameplayRejectionException(
                                "Configured revealed mission objective is missing.");
                        if (successor.ObjectiveState == (byte)MissionObjectiveState.Inactive)
                        {
                            successor.ObjectiveState = (byte)MissionObjectiveState.NotAssigned;
                            appliedRevealed.Add(successorId);
                        }
                    }

                    foreach (var successorId in activated)
                    {
                        if (!durableObjectives.TryGetValue(successorId, out var successor))
                            throw new GameplayRejectionException(
                                "Configured activated mission objective is missing.");
                        if (successor.ObjectiveState is
                            ((byte)MissionObjectiveState.Inactive) or
                            ((byte)MissionObjectiveState.NotAssigned))
                        {
                            successor.ObjectiveState = (byte)MissionObjectiveState.Incomplete;
                            appliedActivated.Add(successorId);
                        }
                    }

                    var completeable = definition.Objectives.Values
                        .Where(candidate => candidate.IsRequired.Value)
                        .All(candidate =>
                            durableObjectives.TryGetValue(candidate.ObjectiveId, out var required) &&
                            required.ObjectiveState == (byte)MissionObjectiveState.Completed);
                    var completeableChanged = durableMission.Completeable != completeable;
                    durableMission.Completeable = completeable;
                    var priorDeadline = unitOfWork.CharacterMissionDeadlines.Get(
                        client.Player.Id,
                        missionId);
                    var priorDeadlineState = priorDeadline?.State;
                    _deadlineService.SynchronizeMission(
                        unitOfWork,
                        client.Player.Id,
                        definition,
                        durableMission,
                        durableObjectives);
                    var currentDeadline = unitOfWork.CharacterMissionDeadlines.Get(
                        client.Player.Id,
                        missionId);
                    var deadlineBecameActive =
                        priorDeadlineState != CharacterMissionDeadlineState.Active &&
                        currentDeadline?.State == CharacterMissionDeadlineState.Active;

                    scenarioPlan.AddPublication(() =>
                    {
                        PublishMissionPacket(
                            client,
                            new ObjectiveCompletedPacket(missionId, objectiveId),
                            $"mission {missionId} objective {objectiveId} completed");
                        if (completionTitle != 0)
                            TryPublish(() => ManifestationManager.TitleGained(client, completionTitle),
                                $"mission {missionId} objective {objectiveId} title");
                        foreach (var successorId in revealed.Where(appliedRevealed.Contains))
                            PublishMissionPacket(
                                client,
                                new ObjectiveRevealedPacket(
                                    missionId,
                                    successorId,
                                    BuildPublishedMissionInfo(
                                        client.Player,
                                        definition,
                                        runtimeMission)),
                                $"mission {missionId} objective {successorId} revealed");
                        foreach (var successorId in appliedActivated)
                            PublishMissionPacket(
                                client,
                                new ObjectiveActivatedPacket(missionId, successorId),
                                $"mission {missionId} objective {successorId} activated");
                        if (completeableChanged && completeable)
                        {
                            PublishMissionPacket(
                                client,
                                new MissionCompleteablePacket(missionId, true),
                                $"mission {missionId} completable");
                            TryPublish(() => Scenes.MissionChanged(client, missionId, "Completeable"),
                                $"mission {missionId} experience ready state");
                        }
                        if (deadlineBecameActive)
                            PublishMissionStatus(
                                client,
                                missionId,
                                $"mission {missionId} status after deadline start");
                    });
                    return true;

                case MissionScenarioStepKind.FailObjective:
                    if (durableObjective.ObjectiveState != (byte)MissionObjectiveState.Incomplete)
                        return false;

                    durableObjective.ObjectiveState = (byte)MissionObjectiveState.Failed;
                    var failMission = objectiveDefinition.IsRequired.Value;
                    var nextCompleteable = !failMission &&
                        definition.Objectives.Values
                            .Where(candidate => candidate.IsRequired.Value)
                            .All(candidate =>
                                durableObjectives.TryGetValue(
                                    candidate.ObjectiveId,
                                    out var requiredObjective) &&
                                requiredObjective.ObjectiveState ==
                                    (byte)MissionObjectiveState.Completed);
                    var nextCompleteableChanged =
                        durableMission.Completeable != nextCompleteable;
                    durableMission.Completeable = nextCompleteable;
                    if (failMission)
                    {
                        durableMission.MissionState = (uint)MissionState.Failed;
                        unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
                        MissionRequirementService.ExpectAssignment(unitOfWork, client.Player.Id, missionId,
                            MissionState.Failed, archived: true);
                    }
                    _deadlineService.SynchronizeMission(
                        unitOfWork,
                        client.Player.Id,
                        definition,
                        durableMission,
                        durableObjectives);
                    scenarioPlan.AddFailurePlan(
                        new MissionFailurePublicationPlan(
                            missionId,
                            objectiveId,
                            failMission ? MissionState.Failed : MissionState.Active,
                            nextCompleteable,
                            nextCompleteableChanged,
                            publishMissionStatus:
                                objectiveDefinition.GetExecutableTransitionsOrLegacyDefault()
                                    .Any(transition =>
                                        transition.ProgressRule?.Kind == MissionProgressEventKind.DeadlineElapsed),
                            inventoryPublication: MissionInventory.Plan(client, unitOfWork, this, missionId),
                            assignment: runtimeMission));
                    return true;
            }

            return false;
        }

        internal bool TryClear(Client client, uint missionId)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    !TryGetOperationalMission(missionId, out var definition) ||
                    !client.Player.Missions.TryGetValue(missionId, out var runtimeMission) ||
                    runtimeMission.State is not
                        (MissionState.Failed or MissionState.Completed))
                    return false;

                Action<Client> inventoryPublication = null;
                IReadOnlyList<string> cancelledScenes = Array.Empty<string>();
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    var removed = false;
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        var durableMission =
                            unitOfWork.CharacterMissions.GetByCharacterAndMission(
                                client.Player.Id, missionId);
                        if (durableMission == null ||
                            !runtimeMission.MatchesAssignment(durableMission.AssignmentId, durableMission.Generation, durableMission.ContentRevision) ||
                            (MissionState)durableMission.MissionState is not
                                (MissionState.Failed or MissionState.Completed))
                            return;
                        if (durableMission.MissionState == (uint)MissionState.Failed ||
                            definition.RepeatPolicy.Kind != MissionRepeatKind.Once)
                            cancelledScenes = Scenes.CancelAssignment(unitOfWork, durableMission);
                        inventoryPublication = MissionInventory.PlanTermination(client, unitOfWork, this, durableMission,
                            durableMission.MissionState == (uint)MissionState.Failed
                                ? MissionItemTermination.Failure : MissionItemTermination.Completion,
                            removingAssignment: true);
                        unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
                        unitOfWork.CharacterMissionProgress.Remove(
                            client.Player.Id, missionId);
                        unitOfWork.CharacterMissions.Remove(
                            client.Player.Id, missionId);
                        ValidateRemovalAtCommit(unitOfWork, client.Player.Id, missionId);
                        removed = true;
                    });
                    if (!removed)
                        return false;
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(
                        LogType.Error,
                        $"Unable to clear mission {missionId}: {error}");
                    return false;
                }

                client.Player.Missions.Remove(missionId);
                inventoryPublication?.Invoke(client);
                Scenes.CompleteAssignmentCancellation(cancelledScenes);
                client.MissionConversation = null;
                if (runtimeMission.State is MissionState.Success or MissionState.Failed or MissionState.Completed)
                    client.Player.MissionHistory[missionId] = runtimeMission.State;
                client.CallMethod(
                    client.Player.EntityId,
                    new MissionClearedPacket(missionId));
                RefreshNpcConversationStatuses(client);
                return true;
            }
        }

        internal bool TryAbandon(Client client, uint missionId)
        {
            if (client == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    !TryGetOperationalMission(missionId, out var definition) ||
                    !client.Player.Missions.TryGetValue(missionId, out var log) ||
                    log.State != MissionState.Active ||
                    _catalog.Abandonment.GetValueOrDefault(
                        missionId,
                        MissionAbandonmentPolicy.Allowed) == MissionAbandonmentPolicy.Prohibited)
                    return false;

                var authoredFailurePlan = MissionFailurePublicationPlan.Empty;
                var authoredFailure = false;
                IReadOnlyList<string> cancelledScenes = Array.Empty<string>();
                Action<Client> inventoryPublication = null;
                try
                {
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    var removed = false;
                    unitOfWork.ExecuteTransaction(() =>
                    {
                        var durableMission = unitOfWork.CharacterMissions.GetByCharacterAndMission(
                            client.Player.Id, missionId);
                        if (durableMission?.MissionState != (uint)MissionState.Active ||
                            !log.MatchesAssignment(durableMission.AssignmentId, durableMission.Generation, durableMission.ContentRevision))
                            return;

                        if (TryPlanAuthoredAbandonment(
                                client,
                                definition,
                                log,
                                unitOfWork,
                                durableMission,
                                out authoredFailurePlan))
                        {
                            authoredFailure = true;
                            if (_catalog.SceneBindings.GetValueOrDefault(missionId)?.PublicEncounter != null)
                                cancelledScenes = Scenes.CancelAssignment(unitOfWork, durableMission);
                            return;
                        }

                        cancelledScenes = Scenes.CancelAssignment(unitOfWork, durableMission);
                        inventoryPublication = MissionInventory.PlanTermination(client, unitOfWork, this, durableMission,
                            MissionItemTermination.Abandonment);
                        durableMission.MissionState = (uint)MissionState.NotAssigned;
                        unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
                        unitOfWork.CharacterMissions.Remove(client.Player.Id, missionId);
                        ValidateRemovalAtCommit(unitOfWork, client.Player.Id, missionId);
                        removed = true;
                    });
                    if (authoredFailure)
                    {
                        client.MissionConversation = null;
                        Scenes.CompleteAssignmentCancellation(cancelledScenes);
                        authoredFailurePlan.Publish(
                            client,
                            this,
                            TryExecuteScenario,
                            TryExecuteFailureTransitionScenario);
                        RefreshNpcConversationStatuses(client);
                        return true;
                    }
                    if (!removed)
                        return false;
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Unable to abandon mission {missionId} for character {client.Player.Id}: {error.Message}");
                    return false;
                }

                client.Player.Missions.Remove(missionId);
                client.Player.MissionHistory[missionId] = MissionState.NotAssigned;
                client.MissionConversation = null;
                inventoryPublication?.Invoke(client);
                Scenes.CompleteAssignmentCancellation(cancelledScenes);
                PublishMissionPacket(client, new MissionDiscardedPacket(missionId), $"mission {missionId} abandoned");

                // The giver has the mission to offer again, and whoever the abandoned objectives
                // were talked through with has not. Nothing told the client: the giver showed no
                // offer until the player went out of its sight and back, or logged in again.
                RefreshNpcConversationStatuses(client);
                return true;
            }
        }

        private bool TryPlanAuthoredAbandonment(
            Client client,
            Mission definition,
            MissionLog runtimeMission,
            ICharUnitOfWork unitOfWork,
            CharacterMissionEntry durableMission,
            out MissionFailurePublicationPlan publicationPlan)
        {
            publicationPlan = MissionFailurePublicationPlan.Empty;
            if (client?.Player == null ||
                definition == null ||
                runtimeMission == null ||
                unitOfWork == null ||
                durableMission == null)
                return false;

            var deadline = unitOfWork.CharacterMissionDeadlines.Get(
                client.Player.Id,
                definition.MissionId);

            var authoredFailure = definition.Objectives.Values
                .OrderBy(objective => objective.Ordinal)
                .ThenBy(objective => objective.ObjectiveId)
                .Select(objective => new
                {
                    Objective = objective,
                    Transition = objective.GetExecutableTransitionsOrLegacyDefault()
                        .Where(transition =>
                            transition.ToState == MissionObjectiveState.Failed &&
                            transition.ProgressRule?.Kind == MissionProgressEventKind.DeadlineElapsed)
                        .OrderBy(transition => transition.Sequence)
                        .ThenBy(transition => transition.TransitionId)
                        .FirstOrDefault()
                })
                .FirstOrDefault(candidate =>
                    candidate.Objective.IsRequired.Value &&
                    candidate.Transition != null);
            if (authoredFailure == null ||
                !runtimeMission.Objectives.TryGetValue(
                    authoredFailure.Objective.ObjectiveId,
                    out _))
                return false;

            var durableObjectives = unitOfWork.CharacterMissionProgress.GetTracked(
                client.Player.Id,
                definition.MissionId);
            if (!durableObjectives.TryGetValue(
                    authoredFailure.Objective.ObjectiveId,
                    out var durableObjective))
                return false;

            durableObjective.ObjectiveState = (byte)MissionObjectiveState.Failed;
            durableMission.MissionState = (uint)MissionState.Failed;
            durableMission.Completeable = false;
            unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
            ValidateAttemptAtCommit(unitOfWork, client.Player.Id, runtimeMission);
            var failureActions = ApplyTransitionActions(
                authoredFailure.Objective.ObjectiveId,
                authoredFailure.Transition,
                durableObjectives, unitOfWork, client);
            _deadlineService.SynchronizeMission(
                unitOfWork,
                client.Player.Id,
                definition,
                durableMission,
                durableObjectives);
            if (deadline != null)
            {
                unitOfWork.CharacterMissionDeadlines.SetState(
                    client.Player.Id,
                    definition.MissionId,
                    CharacterMissionDeadlineState.Cancelled);
            }
            publicationPlan = new MissionFailurePublicationPlan(
                definition.MissionId,
                authoredFailure.Objective.ObjectiveId,
                MissionState.Failed,
                false,
                runtimeMission.Completeable,
                failureActions.StartScenarioIds,
                inventoryPublication: MissionInventory.PlanTermination(client, unitOfWork, this, durableMission,
                    MissionItemTermination.Abandonment),
                flags: failureActions.PlayerFlagChanges.Count > 0 ? unitOfWork.CharacterFlags.Get(client.Player.Id) : null,
                assignment: runtimeMission,
                relatedEffects: failureActions.RelatedEffects);
            QueueStartedScenarios(client, definition.MissionId, failureActions.StartScenarioIds, unitOfWork);
            return true;
        }

        internal bool HasPlayerTriggeredScenario(uint missionId) =>
            _catalog.Scenarios.TryGetValue(missionId, out var scenarios) &&
            scenarios.Values.Any(scenario =>
                scenario.StartPolicy == MissionScenarioStartPolicy.PlayerTriggered);

        internal bool RecordProgress(Client client, MissionProgressEvent progress) =>
            RecordProgress(client, new[] { progress });

        /// <summary>
        /// One happening under every name it has - a kill is its creature, its creature's class
        /// and each creature flag of that class - in one plan: an objective that answers to more
        /// than one of the names advances once.
        /// </summary>
        internal bool RecordProgress(Client client, IReadOnlyList<MissionProgressEvent> progress)
        {
            if (client == null || progress == null)
                return false;

            lock (client.SyncRoot)
            {
                if (!IsActivePlayer(client) ||
                    client.AccountEntry == null)
                    return false;

                var plan = MissionProgressPublicationPlan.Empty;
                try
                {
                    if (!HasProgressCandidate(client, progress))
                        return false;
                    using var unitOfWork = _gameUnitOfWorkFactory.CreateChar();
                    unitOfWork.ExecuteTransaction(() =>
                        plan = PlanProgress(
                            client,
                            progress,
                            unitOfWork));
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Unable to record mission progress {string.Join(", ", progress.Select(entry => $"{entry.Kind}:{entry.SubjectId}"))} " +
                        $"for character {client.Player.Id}: {error}");
                    return false;
                }

                plan.Publish(client);
                return plan.HasChanges;
            }
        }

        internal IReadOnlyList<ProgressCandidate> ProgressCandidates(Client client, MissionProgressEvent progress) =>
            client?.Player == null ? Array.Empty<ProgressCandidate>() :
                _runtime.SelectCandidates(client.Player.Missions, new[] { progress },
                    client.Player.GainedWaypoints.Select(entry => entry.WaypointId).ToHashSet(),
                    client.Player.Logos.ToHashSet(), ClearedSpawnPools(client, new[] { progress }));

        /// <summary>
        /// The spawn pools that are dead in the squad's instance the character stands in
        /// (SquadInstanceState): what a "clear the outpost" objective is complete on. None on a
        /// map that is not a squad's instance, which keeps no such account; and none looked for
        /// when no event of the batch is a pool's.
        /// </summary>
        internal static IReadOnlySet<uint> ClearedSpawnPools(Client client, IReadOnlyList<MissionProgressEvent> progress) =>
            progress?.Any(entry => entry.Kind == MissionProgressEventKind.SpawnPoolCleared) == true
                ? ClearedSpawnPools(client)
                : new HashSet<uint>();

        /// <inheritdoc cref="ClearedSpawnPools(Client, IReadOnlyList{MissionProgressEvent})"/>
        internal static IReadOnlySet<uint> ClearedSpawnPools(Client client)
        {
            var map = client?.Player?.MapChannel;

            if (map?.SquadState == null)
                return new HashSet<uint>();

            return map.SpawnPools.Where(pool => pool.ClearedAtUtcMs != 0 && pool.DbId != 0)
                .Select(pool => pool.DbId).ToHashSet();
        }

        internal bool IsObjectiveEligibleAtEvent(Client client, uint missionId, uint objectiveId, ICharUnitOfWork unit) =>
            TryGetOperationalMission(missionId, out var mission) && mission.Objectives.ContainsKey(objectiveId) &&
            _requirements.Evaluate(client.Player, mission.ObjectiveRequirements.GetValueOrDefault(objectiveId), unit);

        private bool HasProgressCandidate(
            Client client,
            IReadOnlyList<MissionProgressEvent> progress)
        {
            // SelectCandidates and SelectHistoryAggregates pass over an event of no kind, subject
            // or quantity.
            return _runtime.SelectCandidates(client.Player.Missions, progress,
                client.Player.GainedWaypoints.Select(entry => entry.WaypointId).ToHashSet(),
                client.Player.Logos.ToHashSet(), ClearedSpawnPools(client, progress)).Count > 0 ||
                _runtime.SelectHistoryAggregates(client.Player.Missions, progress).Count > 0;
        }

        internal MissionProgressPublicationPlan PlanProgress(
            Client client,
            IReadOnlyList<MissionProgressEvent> progressEvents,
            ICharUnitOfWork unitOfWork,
            IReadOnlySet<(uint MissionId, uint ObjectiveId)> allowedObjectives = null) =>
            PlanProgressCore(client, progressEvents, unitOfWork, allowedObjectives, requirementsFrozen: false);

        internal MissionProgressPublicationPlan PlanFrozenProgress(
            Client client,
            IReadOnlyList<MissionProgressEvent> progressEvents,
            ICharUnitOfWork unitOfWork,
            IReadOnlySet<(uint MissionId, uint ObjectiveId)> eligibleObjectives) =>
            PlanProgressCore(client, progressEvents, unitOfWork,
                eligibleObjectives ?? throw new ArgumentNullException(nameof(eligibleObjectives)), requirementsFrozen: true);

        private MissionProgressPublicationPlan PlanProgressCore(
            Client client,
            IReadOnlyList<MissionProgressEvent> progressEvents,
            ICharUnitOfWork unitOfWork,
            IReadOnlySet<(uint MissionId, uint ObjectiveId)> allowedObjectives,
            bool requirementsFrozen)
        {
            if (client == null ||
                unitOfWork == null ||
                !IsActivePlayer(client) ||
                client.AccountEntry == null)
                return MissionProgressPublicationPlan.Empty;

            var candidates = _runtime.SelectCandidates(client.Player.Missions, progressEvents,
                client.Player.GainedWaypoints.Select(entry => entry.WaypointId).ToHashSet(),
                client.Player.Logos.ToHashSet(), ClearedSpawnPools(client, progressEvents));
            if (!requirementsFrozen)
                candidates = candidates.Where(candidate => _requirements.Evaluate(client.Player,
                    candidate.Definition.ObjectiveRequirements.GetValueOrDefault(candidate.ObjectiveDefinition.ObjectiveId))).ToArray();
            if (allowedObjectives != null)
                candidates = candidates.Where(candidate => allowedObjectives.Contains(
                    (candidate.Definition.MissionId, candidate.ObjectiveDefinition.ObjectiveId))).ToArray();
            var history = PlanHistoryProgress(client, progressEvents, unitOfWork, allowedObjectives);
            if (candidates.Count == 0)
                return history ?? MissionProgressPublicationPlan.Empty;
            var plan = PlanTransitionCandidates(client, candidates, unitOfWork, requirementsFrozen);
            plan.AttachAggregates(history);
            return plan;
        }

        private MissionProgressPublicationPlan PlanHistoryProgress(Client client,
            IReadOnlyList<MissionProgressEvent> events, ICharUnitOfWork unit,
            IReadOnlySet<(uint MissionId, uint ObjectiveId)> allowedObjectives = null)
        {
            var definitions = _runtime.SelectHistoryAggregates(client.Player.Missions, events)
                .Where(definition => allowedObjectives == null || definition.Objectives.Values.Any(objective =>
                    objective.HistoryAggregation != null && allowedObjectives.Contains((definition.MissionId, objective.ObjectiveId))))
                .ToArray();
            if (definitions.Length == 0)
                return null;
            if (unit.Characters.Get(client.Player.Id)?.AccountId != client.AccountEntry.Id)
                throw new GameplayRejectionException("Durable character owner changed during history progress.");
            MissionProgressPublicationPlan publication = null;
            foreach (var definition in definitions)
            {
                var runtime = client.Player.Missions[definition.MissionId];
                var mission = unit.CharacterMissions.GetByCharacterAndMission(client.Player.Id, definition.MissionId);
                if (mission?.MissionState != (uint)MissionState.Active ||
                    !runtime.MatchesAssignment(mission.AssignmentId, mission.Generation, mission.ContentRevision))
                    throw new GameplayRejectionException("History aggregate assignment changed.");
                ValidateAttemptAtCommit(unit, client.Player.Id, runtime);
                publication = RegisterAggregates(client, definition, mission,
                    unit.CharacterMissionProgress.GetTracked(client.Player.Id, definition.MissionId), unit, events);
            }
            return publication;
        }

        private MissionProgressPublicationPlan PlanTransitionCandidates(Client client,
            IReadOnlyList<ProgressCandidate> candidates, ICharUnitOfWork unitOfWork, bool requirementsFrozen,
            bool reconcileExistingFacts = true)
        {
            var durableCharacter = unitOfWork.Characters.Get(client.Player.Id);
            if (durableCharacter.AccountId != client.AccountEntry.Id)
                throw new GameplayRejectionException(
                    "Durable character owner changed.");

            var publications = new List<ProgressPublication>();
            var committedMissions = new Dictionary<uint, MissionLog>();
            var failurePlans = new List<MissionFailurePublicationPlan>();
            var completableMissions = new SortedSet<uint>();
            var missionStatusMissionIds = new SortedSet<uint>();
            var reconciliations = new List<MissionScenarioPlan>();
            var waypointIds = new HashSet<uint>(
                client.Player.GainedWaypoints.Select(entry => entry.WaypointId));
            var logosIds = new HashSet<uint>(client.Player.Logos);
            IReadOnlySet<uint> durableWaypointIds = null;
            IReadOnlySet<uint> durableLogosIds = null;
            MissionProgressPublicationPlan aggregatePlan = null;

            foreach (var missionGroup in candidates.GroupBy(
                candidate => candidate.Definition.MissionId))
            {
                var first = missionGroup.First();
                var durableMission = unitOfWork.CharacterMissions.GetByCharacterAndMission(
                    client.Player.Id, first.Definition.MissionId);
                var durableObjectives = unitOfWork.CharacterMissionProgress.GetTracked(
                    client.Player.Id, first.Definition.MissionId);
                var hasDeadline = MissionDeadlineService.HasDeadline(first.Definition);
                var priorDeadline = hasDeadline ? unitOfWork.CharacterMissionDeadlines.Get(
                    client.Player.Id,
                    first.Definition.MissionId) : null;
                var priorDeadlineState = priorDeadline?.State;
                if (durableMission?.MissionState != (uint)MissionState.Active ||
                    !first.RuntimeMission.MatchesAssignment(durableMission.AssignmentId, durableMission.Generation, durableMission.ContentRevision) ||
                    durableMission.Completeable != first.RuntimeMission.Completeable)
                    throw new GameplayRejectionException(
                        "Durable mission state is stale.");
                ValidateAttemptAtCommit(unitOfWork, client.Player.Id, first.RuntimeMission);
                aggregatePlan = RegisterAggregates(client, first.Definition, durableMission, durableObjectives, unitOfWork)
                    ?? aggregatePlan;

                foreach (var candidate in missionGroup)
                {
                    if (!durableObjectives.TryGetValue(
                            candidate.ObjectiveDefinition.ObjectiveId,
                            out var durableObjective) ||
                        durableObjective.ObjectiveState !=
                            (byte)MissionObjectiveState.Incomplete ||
                        candidate.RuntimeObjective.State !=
                            MissionObjectiveState.Incomplete)
                        throw new GameplayRejectionException(
                            "Durable mission objective state is stale.");

                    if (!requirementsFrozen && !_requirements.Evaluate(client.Player, candidate.Definition.ObjectiveRequirements
                            .GetValueOrDefault(candidate.ObjectiveDefinition.ObjectiveId), unitOfWork))
                        throw new GameplayRejectionException("Durable objective requirement is not satisfied.");
                    var rule = candidate.ExecutableTransition.ProgressRule;
                    if (candidate.ExecutableTransition.ToState != MissionObjectiveState.Failed &&
                        rule?.Kind != MissionProgressEventKind.DeadlineElapsed &&
                        MissionDeadlineService.BlocksProgress(first.Definition, priorDeadline, durableObjectives, _utcNow()))
                        throw new GameplayRejectionException("Mission progress arrived after its authoritative deadline.");
                    IReadOnlySet<uint> durableSubjects = null;
                    if (rule?.RuleType == MissionProgressRuleType.CompleteDistinctSet)
                    {
                        if (rule.Kind == MissionProgressEventKind.ScenarioEvent)
                        {
                            var store = unitOfWork.CharacterMissions.Runtime;
                            var observed = rule.Subjects.Where(subject => store.HasReceipt(
                                durableMission.AssignmentId, durableMission.Generation,
                                SceneProgressReceiptKey(durableObjective.ObjectiveId, rule.DetailId.Value, subject)))
                                .ToHashSet();
                            foreach (var subject in candidate.DistinctSubjects ?? new HashSet<uint> { candidate.Progress.SubjectId })
                                if (observed.Add(subject))
                                    store.Add(new MissionReceiptEntry
                                    {
                                        OwnerId = durableMission.AssignmentId, Generation = durableMission.Generation,
                                        OperationKey = SceneProgressReceiptKey(durableObjective.ObjectiveId, rule.DetailId.Value, subject),
                                        Kind = "SceneProgress", CreatedAtUtc = _utcNow()
                                    });
                            durableSubjects = observed;
                        }
                        // The pools of the instance are dead or not by the instance's own account,
                        // which its squad_instance rows keep: there is nothing of the character's to read.
                        else if (rule.Kind == MissionProgressEventKind.SpawnPoolCleared)
                            durableSubjects = ClearedSpawnPools(client);
                        else
                            durableSubjects = rule.Kind == MissionProgressEventKind.WaypointAcquired
                                ? durableWaypointIds ??= unitOfWork.CharacterTeleporters.Get(client.Player.Id)
                                    .Select(entry => entry.WaypointId).ToHashSet()
                                : durableLogosIds ??= unitOfWork.CharacterLogoses.GetLogos(client.Player.Id).ToHashSet();
                    }
                    var decision = MissionRuntime.Evaluate(candidate,
                        new MissionObjectiveLog(durableObjective.ObjectiveId,
                            (MissionObjectiveState)durableObjective.ObjectiveState,
                            durableObjective.Counters.ToDictionary(entry => entry.CounterId, entry => entry.CounterValue),
                            durableObjective.ItemCounters.ToDictionary(entry => entry.ItemClassId, entry => entry.CounterValue)),
                        durableSubjects, ExactCollectionQuantity(client, candidate.Definition,
                            durableObjective.ObjectiveId, rule, unitOfWork));
                    if (!decision.State.HasValue && !decision.CounterId.HasValue)
                        continue;
                    if (decision.CounterId.HasValue)
                    {
                        // A split scene set's other counters that moved in this batch: before the
                        // one that carries the completion, so the client sees them first.
                        foreach (var other in decision.OtherCounters ?? Array.Empty<(uint CounterId, uint CounterValue)>())
                        {
                            durableObjective.Counters.Single(entry => entry.CounterId == other.CounterId)
                                .CounterValue = other.CounterValue;
                            publications.Add(ProgressPublication.Counter(candidate, other.CounterId,
                                other.CounterValue, false, TransitionActionApplication.Empty));
                        }
                        if (decision.IsItemCounter)
                            durableObjective.ItemCounters.Single(entry => entry.ItemClassId == decision.CounterId.Value)
                                .CounterValue = decision.CounterValue.Value;
                        else
                            durableObjective.Counters.Single(entry => entry.CounterId == decision.CounterId.Value)
                                .CounterValue = decision.CounterValue.Value;
                        var completed = decision.State == MissionObjectiveState.Completed;
                        if (completed)
                            durableObjective.ObjectiveState = (byte)MissionObjectiveState.Completed;
                        var actions = completed
                            ? ApplyTransitionActions(candidate.ObjectiveDefinition.ObjectiveId,
                                candidate.ExecutableTransition, durableObjectives, unitOfWork, client)
                            : TransitionActionApplication.Empty;
                        var counterTitle = completed
                            ? GrantObjectiveTitle(candidate.ObjectiveDefinition, unitOfWork, client)
                            : 0;
                        publications.Add(decision.IsItemCounter
                            ? ProgressPublication.ItemCounter(candidate, decision.CounterId.Value,
                                decision.CounterValue.Value, completed, actions, counterTitle)
                            : ProgressPublication.Counter(candidate, decision.CounterId.Value,
                                decision.CounterValue.Value, completed, actions, counterTitle));
                        continue;
                    }
                    var toState = decision.State.Value;

                    if (toState == MissionObjectiveState.Failed)
                    {
                        durableObjective.ObjectiveState =
                            (byte)MissionObjectiveState.Failed;
                        var failMission = candidate.ObjectiveDefinition.IsRequired.Value;
                        var nextCompleteable = !failMission &&
                            first.Definition.Objectives.Values
                                .Where(objective => objective.IsRequired.Value)
                                .All(objective =>
                                    durableObjectives.TryGetValue(
                                        objective.ObjectiveId,
                                        out var requiredObjective) &&
                                    requiredObjective.ObjectiveState ==
                                        (byte)MissionObjectiveState.Completed);
                        var nextCompleteableChanged =
                            durableMission.Completeable != nextCompleteable;
                        durableMission.Completeable = nextCompleteable;
                        if (failMission)
                        {
                            durableMission.MissionState = (uint)MissionState.Failed;
                            unitOfWork.CharacterMissions.Runtime.Archive(durableMission, _utcNow());
                            MissionRequirementService.ExpectAssignment(unitOfWork, client.Player.Id,
                                first.Definition.MissionId, MissionState.Failed, archived: true);
                        }
                        var failureActions = ApplyTransitionActions(
                            candidate.ObjectiveDefinition.ObjectiveId,
                            candidate.ExecutableTransition,
                            durableObjectives, unitOfWork, client);
                        // The failure plan owns failure packets and scenario dispatch; the normal
                        // publication carries the remaining committed branch effects.
                        publications.Add(ProgressPublication.ForTransition(candidate, MissionObjectiveState.Failed,
                            new TransitionActionApplication(failureActions.FinalObjectiveStates,
                                failureActions.RevealedObjectiveIds, failureActions.ActivatedObjectiveIds,
                                Array.Empty<uint>(), failureActions.AmbientConversationRequests,
                                failureActions.ShownIndicatorIds, failureActions.PlayerFlagChanges,
                                failureActions.ActivateSpawnGroupIds, failureActions.RelatedEffects)));
                        _deadlineService.SynchronizeMission(
                            unitOfWork,
                            client.Player.Id,
                            first.Definition,
                            durableMission,
                            durableObjectives);
                        failurePlans.Add(
                            new MissionFailurePublicationPlan(
                                candidate.Definition.MissionId,
                                candidate.ObjectiveDefinition.ObjectiveId,
                                failMission ? MissionState.Failed : MissionState.Active,
                                nextCompleteable,
                                nextCompleteableChanged,
                                failureActions.StartScenarioIds,
                                publishMissionStatus:
                                    candidate.ExecutableTransition.ProgressRule?.Kind ==
                                    MissionProgressEventKind.DeadlineElapsed,
                                changesFlags: failureActions.PlayerFlagChanges.Count > 0,
                                assignment: candidate.RuntimeMission));
                        continue;
                    }

                    if (toState != MissionObjectiveState.Completed)
                    {
                        durableObjective.ObjectiveState = (byte)toState;
                        publications.Add(
                            ProgressPublication.ForTransition(
                                candidate,
                                toState,
                                ApplyTransitionActions(
                                    candidate.ObjectiveDefinition.ObjectiveId,
                                    candidate.ExecutableTransition,
                                    durableObjectives, unitOfWork, client)));
                        continue;
                    }

                    durableObjective.ObjectiveState =
                        (byte)MissionObjectiveState.Completed;
                    publications.Add(ProgressPublication.ForCompleted(
                        candidate,
                        ApplyTransitionActions(
                            candidate.ObjectiveDefinition.ObjectiveId,
                            candidate.ExecutableTransition,
                            durableObjectives, unitOfWork, client),
                        GrantObjectiveTitle(candidate.ObjectiveDefinition, unitOfWork, client)));
                }

                var completeable = first.Definition.Objectives.Values
                    .Where(objective => objective.IsRequired.Value)
                    .All(objective =>
                        durableObjectives.TryGetValue(
                            objective.ObjectiveId, out var durableObjective) &&
                        durableObjective.ObjectiveState ==
                            (byte)MissionObjectiveState.Completed);
                durableMission.Completeable = completeable;
                if (completeable && !first.RuntimeMission.Completeable)
                    completableMissions.Add(first.Definition.MissionId);
                _deadlineService.SynchronizeMission(
                    unitOfWork,
                    client.Player.Id,
                    first.Definition,
                    durableMission,
                    durableObjectives);
                var currentDeadline = hasDeadline ? unitOfWork.CharacterMissionDeadlines.Get(
                    client.Player.Id,
                    first.Definition.MissionId) : null;
                if (priorDeadlineState != CharacterMissionDeadlineState.Active &&
                    currentDeadline?.State == CharacterMissionDeadlineState.Active)
                    missionStatusMissionIds.Add(first.Definition.MissionId);
                if (reconcileExistingFacts &&
                    (first.Definition.Objectives.Values.Any(objective => objective.RecognizeExistingFacts) ||
                     first.Definition.Items.Values.Any(item => item.Drop != null)))
                {
                    var facts = new MissionScenarioPlan();
                    PlanExistingFacts(client, first.Definition, durableMission, durableObjectives, unitOfWork,
                        facts, suppressObjectivePackets: false);
                    if (facts.HasChanges)
                        reconciliations.Add(facts);
                }
                // Freeze the transaction's final aggregate, not an intermediate child intent's state.
                TransactionValidation.BeforeValidation(unitOfWork, () =>
                    committedMissions[first.Definition.MissionId] =
                        MissionStatePublication.Capture(durableMission, durableObjectives));
            }

            foreach (var publication in publications)
            {
                QueueStartedScenarios(client, publication.MissionId, publication.StartScenarioIds, unitOfWork);
                foreach (var spawnGroupId in publication.ActivateSpawnGroupIds)
                    Scenes.QueueNamedSequence(unitOfWork, client, publication.MissionId, $"spawn-group-{spawnGroupId}");
            }
            foreach (var failure in failurePlans)
                QueueStartedScenarios(client, failure.MissionId, failure.StartScenarioIds, unitOfWork);
            var plan = new MissionProgressPublicationPlan(
                publications,
                failurePlans,
                completableMissions,
                missionStatusMissionIds,
                (progressClient, progressedMissionId, scenarioId) =>
                    _scenarioService.TryExecute(progressClient, progressedMissionId, scenarioId),
                (progressClient, progressedMissionId, scenarioId) =>
                    _scenarioService.TryExecuteFailureTransition(
                        progressClient,
                        progressedMissionId,
                        scenarioId),
                this,
                (progressClient, progressedMissionId, spawnGroupId) =>
                    _scenarioService.TryActivateSpawnGroup(
                        progressClient,
                        progressedMissionId,
                        spawnGroupId),
                MissionInventory.Plan(client, unitOfWork, this, candidates.Select(candidate => candidate.Definition.MissionId)),
                flags: publications.Any(publication => publication.PlayerFlagChanges.Count > 0) ||
                    failurePlans.Any(failure => failure.ChangesFlags)
                    ? unitOfWork.CharacterFlags.Get(client.Player.Id) : null,
                committedMissions: committedMissions,
                reconciliations: reconciliations);
            plan.AttachAggregates(aggregatePlan);
            return plan;
        }

        private static string SceneProgressReceiptKey(uint objectiveId, uint scenarioId, uint subjectId) =>
            $"scene-subject:{objectiveId}:{scenarioId}:{subjectId}";

        private static uint? ExactCollectionQuantity(Client client, Mission definition, uint objectiveId,
            MissionProgressRule rule, ICharUnitOfWork unit)
        {
            if (rule?.Kind != MissionProgressEventKind.ItemAcquired ||
                rule.RuleType != MissionProgressRuleType.IncrementExactItemCounter)
                return null;
            var templates = definition.Items.Values.Where(binding => binding.Drop?.ObjectiveId == objectiveId &&
                    binding.Scope == Rasa.Missions.Scenes.MissionItemScope.CharacterOwned &&
                    ItemManager.Instance.GetItemTemplateById(binding.ItemTemplateId) is { } template &&
                    rule.Subjects.Contains((uint)template.Class))
                .Select(binding => binding.ItemTemplateId).Distinct().ToArray();
            if (templates.Length == 0)
                return null;
            var inventory = InventoryManager.InventoryPlan.For(client, unit);
            var held = templates.Aggregate(0UL, (sum, template) => sum + inventory.UnownedQuantity(template));
            return (uint)Math.Min(held, rule.TargetValue.Value);
        }

        private void PlanExistingFacts(Client client, Mission definition, CharacterMissionEntry mission,
            IReadOnlyDictionary<uint, CharacterMissionObjectiveEntry> objectives, ICharUnitOfWork unit,
            MissionScenarioPlan publication, bool suppressObjectivePackets = true)
        {
            var aggregatePlan = RegisterAggregates(client, definition, mission, objectives, unit);
            if (aggregatePlan != null)
            {
                if (suppressObjectivePackets)
                    aggregatePlan.SuppressObjectivePackets(definition.MissionId);
                publication.AddProgressPlan(aggregatePlan);
            }
            var optedIn = definition.Objectives.Values.Where(objective => objective.RecognizeExistingFacts)
                .Select(objective => objective.ObjectiveId).ToHashSet();
            foreach (var item in definition.Items.Values.Where(item => item.Drop != null &&
                item.Scope == Rasa.Missions.Scenes.MissionItemScope.CharacterOwned))
                optedIn.Add(item.Drop.ObjectiveId);
            if (optedIn.Count == 0)
                return;
            var kinds = optedIn.SelectMany(id => definition.Objectives[id].GetExecutableTransitionsOrLegacyDefault())
                .Where(transition => transition.ProgressRule != null).Select(transition => transition.ProgressRule.Kind).ToHashSet();
            var waypoints = kinds.Contains(MissionProgressEventKind.WaypointAcquired)
                ? unit.CharacterTeleporters.Get(client.Player.Id).Select(entry => entry.WaypointId).ToHashSet()
                : new HashSet<uint>();
            var logos = kinds.Contains(MissionProgressEventKind.LogosAcquired)
                ? unit.CharacterLogoses.GetLogos(client.Player.Id).ToHashSet()
                : new HashSet<uint>();
            var successfulMissions = kinds.Contains(MissionProgressEventKind.MissionCompleted)
                ? unit.CharacterMissions.Runtime.History(client.Player.Id)
                    .Where(entry => entry.Rewarded || entry.Outcome is (uint)MissionState.Success or (uint)MissionState.Completed)
                    .Select(entry => entry.MissionId)
                    .Concat(unit.CharacterMissions.Get(client.Player.Id)
                        .Where(entry => entry.MissionState is (uint)MissionState.Success or (uint)MissionState.Completed)
                        .Select(entry => entry.MissionId)).ToHashSet()
                : new HashSet<uint>();
            var clearedPools = kinds.Contains(MissionProgressEventKind.SpawnPoolCleared)
                ? ClearedSpawnPools(client)
                : new HashSet<uint>();
            var events = waypoints.Select(MissionProgressEvent.Waypoint)
                .Concat(logos.Select(MissionProgressEvent.Logos))
                .Concat(successfulMissions.Select(MissionProgressEvent.Mission))
                .Concat(clearedPools.Select(MissionProgressEvent.SpawnPoolCleared)).ToArray();
            while (mission.MissionState == (uint)MissionState.Active)
            {
                var snapshot = MissionStatePublication.Capture(mission, objectives);
                var candidates = _runtime.SelectCandidates(
                    new Dictionary<uint, MissionLog> { [definition.MissionId] = snapshot }, events, waypoints, logos, clearedPools)
                    .Where(candidate => optedIn.Contains(candidate.ObjectiveDefinition.ObjectiveId) &&
                        _requirements.Evaluate(client.Player,
                            definition.ObjectiveRequirements.GetValueOrDefault(candidate.ObjectiveDefinition.ObjectiveId), unit))
                    .ToList();
                if (kinds.Contains(MissionProgressEventKind.ItemAcquired))
                {
                    foreach (var id in optedIn.Where(id => objectives[id].ObjectiveState == (byte)MissionObjectiveState.Incomplete))
                    {
                        foreach (var transition in definition.Objectives[id].GetExecutableTransitionsOrLegacyDefault()
                            .Where(transition => transition.ProgressRule?.RuleType == MissionProgressRuleType.IncrementExactItemCounter &&
                                transition.ProgressRule.Kind == MissionProgressEventKind.ItemAcquired))
                        {
                            var rule = transition.ProgressRule;
                            var desired = ExactCollectionQuantity(client, definition, id, rule, unit);
                            if (!desired.HasValue)
                                continue;
                            var current = objectives[id].ItemCounters.Single(counter => counter.ItemClassId == rule.CounterId.Value).CounterValue;
                            if (desired.Value <= current)
                                continue;
                            var acquired = new[] { MissionProgressEvent.ItemAcquired(rule.CounterId.Value, desired.Value - current) };
                            candidates.AddRange(_runtime.SelectCandidates(
                                    new Dictionary<uint, MissionLog> { [definition.MissionId] = snapshot }, acquired)
                                .Where(candidate => candidate.ObjectiveDefinition.ObjectiveId == id &&
                                    candidate.ExecutableTransition == transition &&
                                    _requirements.Evaluate(client.Player, definition.ObjectiveRequirements.GetValueOrDefault(id), unit)));
                        }
                    }
                }
                if (candidates.Count == 0)
                    break;
                var plan = PlanTransitionCandidates(client, candidates, unit, requirementsFrozen: false, reconcileExistingFacts: false);
                if (!plan.HasDirectChanges)
                    break;
                if (suppressObjectivePackets)
                    plan.SuppressObjectivePackets(definition.MissionId);
                publication.AddProgressPlan(plan);
            }
        }

        private MissionProgressPublicationPlan RegisterAggregates(Client client, Mission definition,
            CharacterMissionEntry mission, IReadOnlyDictionary<uint, CharacterMissionObjectiveEntry> objectives,
            ICharUnitOfWork unit, IReadOnlyList<MissionProgressEvent> historySources = null)
        {
            if (!definition.Objectives.Values.Any(objective => objective.IsAggregate))
                return null;
            return unit.Enlist(() => new AggregateProgressTransaction(unit))
                .Track(this, client, definition, mission, objectives, historySources);
        }

        private sealed class AggregateProgressTransaction : ITransactionParticipant
        {
            private readonly ICharUnitOfWork _unit;
            private readonly Dictionary<uint, Owner> _owners = new();

            internal AggregateProgressTransaction(ICharUnitOfWork unit) => _unit = unit;

            internal MissionProgressPublicationPlan Track(MissionApplication manager, Client client, Mission definition,
                CharacterMissionEntry mission, IReadOnlyDictionary<uint, CharacterMissionObjectiveEntry> objectives,
                IReadOnlyList<MissionProgressEvent> historySources)
            {
                if (!_owners.TryGetValue(client.Player.Id, out var owner))
                    _owners.Add(client.Player.Id, owner = new Owner(client.Player.Id,
                        MissionProgressPublicationPlan.PendingAggregates(manager)));
                if (!owner.Missions.ContainsKey(definition.MissionId))
                    owner.Missions.Add(definition.MissionId, new TrackedMission(
                        definition, mission, objectives, MissionStatePublication.Capture(mission, objectives)));
                if (historySources != null)
                    owner.HistorySources.UnionWith(historySources
                        .Where(progress => progress.Kind == MissionProgressEventKind.MissionCompleted)
                        .Select(progress => progress.SubjectId));
                return owner.Publication;
            }

            public void Prepare()
            {
                foreach (var owner in _owners.Values)
                {
                    var completedMissions = owner.Missions.Values.Any(tracked =>
                        tracked.Definition.Objectives.Values.Any(objective => objective.HistoryAggregation != null))
                        ? CompletedMissionIds(owner) : new HashSet<uint>();
                    foreach (var tracked in owner.Missions.Values)
                    {
                        if (tracked.Row.MissionState != (uint)MissionState.Active)
                            continue;
                        var states = tracked.Objectives.ToDictionary(entry => entry.Key,
                            entry => (MissionObjectiveState)entry.Value.ObjectiveState);
                        var aggregates = tracked.Definition.Objectives.Values.Where(objective => objective.IsAggregate)
                            .OrderBy(objective => objective.ObjectiveId).ToArray();
                        bool completed;
                        do
                        {
                            completed = false;
                            foreach (var definition in aggregates)
                            {
                                if (!tracked.Objectives.TryGetValue(definition.ObjectiveId, out var objective))
                                    throw new MissionRuleException("Aggregate objective state is missing.");
                                var durable = new MissionObjectiveLog(objective.ObjectiveId, (MissionObjectiveState)objective.ObjectiveState,
                                        objective.Counters.ToDictionary(counter => counter.CounterId, counter => counter.CounterValue),
                                        objective.ItemCounters.ToDictionary(counter => counter.ItemClassId, counter => counter.CounterValue));
                                var decision = definition.HistoryAggregation != null
                                    ? MissionRuntime.EvaluateHistoryAggregation(definition, durable, completedMissions)
                                    : MissionRuntime.EvaluateAggregation(definition, durable, states);
                                if (decision.CounterId is uint counterId)
                                    objective.Counters.Single(counter => counter.CounterId == counterId).CounterValue =
                                        decision.CounterValue.Value;
                                if (decision.State == MissionObjectiveState.Completed)
                                {
                                    objective.ObjectiveState = (byte)MissionObjectiveState.Completed;
                                    states[objective.ObjectiveId] = MissionObjectiveState.Completed;
                                    completed = true;
                                    // Its title, as a counted objective gives its own
                                    // (GrantObjectiveTitle): saved with the completion.
                                    if (definition.TitleId is uint titleId && titleId != 0 &&
                                        _unit.CharacterTitles.Add(owner.CharacterId, titleId))
                                        owner.Titles[(tracked.Definition.MissionId, definition.ObjectiveId)] = titleId;
                                }
                            }
                        } while (completed);
                        var ready = MissionRuntime.IsComplete(tracked.Definition, states);
                        if (ready && !tracked.Row.Completeable)
                            owner.Completable.Add(tracked.Definition.MissionId);
                        tracked.Row.Completeable = ready;
                    }
                }
            }

            private HashSet<uint> CompletedMissionIds(Owner owner)
            {
                var completed = _unit.CharacterMissions.Runtime.History(owner.CharacterId)
                    .Where(entry => entry.Rewarded || entry.Outcome == (uint)MissionState.Completed)
                    .Select(entry => entry.MissionId)
                    .Concat(_unit.CharacterMissions.Get(owner.CharacterId)
                        .Where(entry => entry.MissionState == (uint)MissionState.Completed)
                        .Select(entry => entry.MissionId)).ToHashSet();
                foreach (var id in owner.HistorySources)
                {
                    var tracked = _unit.CharacterMissions.GetByCharacterAndMission(owner.CharacterId, id);
                    if (tracked?.MissionState == (uint)MissionState.Completed)
                        completed.Add(id);
                }
                return completed;
            }

            public void FinalizePersistence()
            {
                foreach (var owner in _owners.Values)
                {
                    var snapshots = new Dictionary<uint, MissionLog>();
                    var publications = new List<ProgressPublication>();
                    foreach (var tracked in owner.Missions.Values)
                    {
                        var snapshot = MissionStatePublication.Capture(tracked.Row, tracked.Objectives);
                        snapshots.Add(snapshot.MissionId, snapshot);
                        foreach (var definition in tracked.Definition.Objectives.Values.Where(objective => objective.IsAggregate))
                        {
                            var prior = tracked.Initial.Objectives[definition.ObjectiveId];
                            var current = snapshot.Objectives[definition.ObjectiveId];
                            var completed = prior.State != MissionObjectiveState.Completed && current.State == MissionObjectiveState.Completed;
                            var counterId = definition.AggregateCounterId;
                            var changedCounter = counterId.HasValue && prior.Counters[counterId.Value] != current.Counters[counterId.Value];
                            if (completed || changedCounter)
                                publications.Add(ProgressPublication.Aggregate(tracked.Definition, snapshot, definition.ObjectiveId,
                                    changedCounter ? counterId : null, changedCounter ? current.Counters[counterId.Value] : null, completed,
                                    owner.Titles.GetValueOrDefault((tracked.Definition.MissionId, definition.ObjectiveId))));
                        }
                    }
                    owner.Publication.CompleteAggregates(publications,
                        owner.Completable.Where(id => snapshots[id].State == MissionState.Active && snapshots[id].Completeable),
                        snapshots);
                }
            }

            public void Committed() { }
            public void Dispose() { }

            private sealed class Owner
            {
                internal uint CharacterId { get; }
                internal MissionProgressPublicationPlan Publication { get; }
                internal Dictionary<uint, TrackedMission> Missions { get; } = new();
                internal HashSet<uint> Completable { get; } = new();
                internal HashSet<uint> HistorySources { get; } = new();

                /// <summary>The titles this transaction's aggregate completions gave, by mission and objective.</summary>
                internal Dictionary<(uint MissionId, uint ObjectiveId), uint> Titles { get; } = new();
                internal Owner(uint characterId, MissionProgressPublicationPlan publication)
                {
                    CharacterId = characterId;
                    Publication = publication;
                }
            }

            private sealed record TrackedMission(Mission Definition, CharacterMissionEntry Row,
                IReadOnlyDictionary<uint, CharacterMissionObjectiveEntry> Objectives, MissionLog Initial);
        }

        private void QueueStartedScenarios(Client client, uint missionId, IEnumerable<uint> scenarioIds,
            ICharUnitOfWork unit)
        {
            foreach (var scenarioId in scenarioIds.Where(id => ShouldStartScenarioAutomatically(missionId, id)))
                Scenes.QueueSequence(unit, client, missionId, scenarioId);
        }

        private static void ValidateAttemptAtCommit(ICharUnitOfWork unit, uint characterId, MissionLog expected) =>
            TransactionValidation.Add(unit, () =>
            {
                var current = unit.CharacterMissions.Runtime.ReadAssignment(characterId, expected.MissionId);
                if (current == null || !expected.MatchesAssignment(current.AssignmentId, current.Generation, current.ContentRevision))
                    throw new GameplayRejectionException("Mission attempt changed before commit.");
            });

        private static void ValidateRemovalAtCommit(ICharUnitOfWork unit, uint characterId, uint missionId) =>
            TransactionValidation.Add(unit, () =>
            {
                if (unit.CharacterMissions.Runtime.ReadAssignment(characterId, missionId) != null)
                    throw new GameplayRejectionException("A different assignment appeared before journal removal committed.");
            });

        /// <summary>
        /// The title an objective gives when it completes (the scene binding's titles), saved in
        /// the transaction that completes it. 0 when it gives none, or the character has it
        /// already - a second character's worth of the same kills earns nothing twice. An
        /// objective that is the sum of others gives its own where it completes
        /// (AggregateProgressTransaction.Prepare).
        /// </summary>
        private static uint GrantObjectiveTitle(MissionObjectiveDefinition objective, ICharUnitOfWork unitOfWork, Client client) =>
            objective.TitleId is uint titleId && titleId != 0 &&
            unitOfWork.CharacterTitles.Add(client.Player.Id, titleId) ? titleId : 0;

        private TransitionActionApplication ApplyTransitionActions(
            uint currentObjectiveId,
            MissionObjectiveExecutableTransition transition,
            IReadOnlyDictionary<uint, CharacterMissionObjectiveEntry> durableObjectives,
            ICharUnitOfWork unitOfWork, Client client)
        {
            if (transition == null)
                return TransitionActionApplication.Empty;

            var decision = MissionActionPlanner.Decide(currentObjectiveId, transition,
                durableObjectives.ToDictionary(entry => entry.Key, entry => (MissionObjectiveState)entry.Value.ObjectiveState));
            foreach (var state in decision.States)
                durableObjectives[state.Key].ObjectiveState = (byte)state.Value;
            var revealed = decision.Revealed;
            var activated = decision.Activated;
            var startedScenarios = new List<uint>();
            var ambientConversations = new List<AmbientConversationRequest>();
            var finalStates = decision.States;
            var shownIndicators = new List<uint>();
            var playerFlagChanges = new List<PlayerFlagChange>();
            var activatedSpawnGroups = new List<uint>();
            var relatedEffects = new List<MissionScenarioPlan>();

            foreach (var action in decision.Effects)
            {
                switch (action.Kind)
                {
                    case MissionActionKind.StartScenario:
                        if (action.ScenarioId.HasValue &&
                            !startedScenarios.Contains(action.ScenarioId.Value))
                            startedScenarios.Add(action.ScenarioId.Value);
                        break;

                    case MissionActionKind.ShowAmbientConversation:
                        if (!action.NpcPackageId.HasValue)
                            throw new GameplayRejectionException(
                                $"Transition {transition.TransitionId} ambient conversation action is missing its greeting id.");
                        ambientConversations.Add(new AmbientConversationRequest(
                            action.NpcPackageId.Value));
                        break;

                    case MissionActionKind.ShowIndicator:
                        if (!action.IndicatorId.HasValue)
                            throw new GameplayRejectionException(
                                $"Transition {transition.TransitionId} show indicator action is missing its indicator id.");
                        shownIndicators.Add(action.IndicatorId.Value);
                        break;

                    case MissionActionKind.SetPlayerFlag:
                        if (!action.PlayerFlagId.HasValue || !action.PlayerFlagValue.HasValue)
                            throw new GameplayRejectionException(
                                $"Transition {transition.TransitionId} set player flag action is missing its flag id or value.");
                        if (!CharacterFlagIds.IsMissionFlag(action.PlayerFlagId.Value))
                            throw new GameplayRejectionException("Mission flag actions cannot write zero or reserved server flag IDs.");
                        unitOfWork.CharacterFlags.Set(client.Player.Id, action.PlayerFlagId.Value, action.PlayerFlagValue.Value);
                        MissionRequirementService.ExpectFlag(unitOfWork, client.Player.Id,
                            action.PlayerFlagId.Value, action.PlayerFlagValue.Value);
                        playerFlagChanges.Add(new PlayerFlagChange(
                            action.PlayerFlagId.Value,
                            action.PlayerFlagValue.Value));
                        break;

                    case MissionActionKind.ActivateSpawnGroup:
                        if (!action.SpawnGroupId.HasValue)
                            throw new GameplayRejectionException(
                                $"Transition {transition.TransitionId} activate spawn group action is missing its spawn group id.");
                        activatedSpawnGroups.Add(action.SpawnGroupId.Value);
                        break;

                    case MissionActionKind.IssueMissionItem:
                    case MissionActionKind.ConsumeMissionItem:
                    case MissionActionKind.RemoveMissionItems:
                        if (!Rasa.Missions.Definitions.MissionItemValidation.ActionMatches(action) ||
                            action.MissionId != durableObjectives[currentObjectiveId].MissionId)
                            throw new GameplayRejectionException("Mission item action kind does not match its typed intent.");
                        var assignment = unitOfWork.CharacterMissions.GetByCharacterAndMission(client.Player.Id, action.MissionId)
                            ?? throw new GameplayRejectionException("Mission item action has no assignment.");
                        new MissionItemPlanner(client, unitOfWork, this).Apply(action.ItemIntent,
                            assignment.AssignmentId, assignment.Generation);
                        break;

                    case MissionActionKind.FailRelatedMission:
                        if (action.ItemIntent is not Rasa.Missions.Scenes.FailRelatedMissionIntent failure ||
                            failure.MissionId == action.MissionId)
                            throw new GameplayRejectionException("Related failure must name another mission.");
                        relatedEffects.Add(PlanRelatedMissionFailure(client, failure.MissionId, unitOfWork));
                        break;

                    case MissionActionKind.TakeDownField:
                        if (action.ItemIntent is not Rasa.Missions.Scenes.TakeDownFieldIntent takeDown ||
                            takeDown.DestructibleId == 0)
                            throw new GameplayRejectionException("Take down field action must name a world_destructible row.");
                        // Once committed: the field on the map channel the player is on, that copy's alone.
                        var takeDownPlan = new MissionScenarioPlan();
                        takeDownPlan.AddPostCommit(() => PlacedDestructibles.TakeDown(
                            client.Player?.MapChannel, takeDown.DestructibleId, client.Player?.EntityId ?? 0));
                        relatedEffects.Add(takeDownPlan);
                        break;
                }
            }

            return new TransitionActionApplication(
                finalStates,
                revealed,
                activated,
                startedScenarios,
                ambientConversations,
                shownIndicators,
                playerFlagChanges,
                activatedSpawnGroups,
                relatedEffects);
        }

        internal static bool IsPublishedState(MissionState state) =>
            state == MissionState.Active ||
            state == MissionState.Success ||
            state == MissionState.Failed ||
            state == MissionState.Completed;

        internal bool TryGetRewardInfo(uint missionId, out RewardInfo rewardInfo, MissionLog log = null)
        {
            rewardInfo = _catalog.RewardPreview(missionId, log);
            return rewardInfo != null;
        }

        private MissionRequirement AdmissionRequirement(Mission definition, MissionRequirement sourceRequirement = null)
        {
            var requirements = new List<MissionRequirement>();
            if (definition.Requirement != null)
                requirements.Add(definition.Requirement);
            if (sourceRequirement != null)
                requirements.Add(sourceRequirement);
            if (_catalog.Prerequisites.TryGetValue(definition.MissionId, out var prerequisites))
                foreach (var prerequisite in prerequisites)
                    requirements.Add(prerequisite.Kind switch
                    {
                        MissionPrerequisiteKind.MissionCompleted or MissionPrerequisiteKind.MissionAccepted
                            when prerequisite.RequiredMissionId.HasValue =>
                            new MissionStateRequirement(prerequisite.RequiredMissionId.Value,
                                prerequisite.RequiredMissionStateValue.HasValue
                                    ? (MissionState?)prerequisite.RequiredMissionStateValue.Value : null,
                                prerequisite.Kind == MissionPrerequisiteKind.MissionAccepted),
                        MissionPrerequisiteKind.PlayerLevelAtLeast when prerequisite.RequiredLevel.HasValue =>
                            new LevelRequirement(prerequisite.RequiredLevel.Value),
                        MissionPrerequisiteKind.PlayerFlagValue
                            when prerequisite.PlayerFlagId.HasValue && prerequisite.PlayerFlagValue.HasValue =>
                            new FlagRequirement(prerequisite.PlayerFlagId.Value, prerequisite.PlayerFlagValue.Value),
                        _ => throw new MissionRuleException("Unsupported mission prerequisite.")
                    });
            return requirements.Count == 0 ? null : new AllRequirements(requirements);
        }

        /// <summary>
        /// The first of the mission's items required (MissionSceneDefinition.ItemsRequired) the
        /// player has none of in the personal inventory, or null: as the client counts them
        /// (GetCountPersonalInventoryItemsByClass), every item of the class there, mission-issued
        /// ones too.
        /// </summary>
        internal uint? MissingRequiredItem(Manifestation player, uint missionId)
        {
            if (_catalog.SceneBindings.GetValueOrDefault(missionId)?.ItemsRequired is not { Count: > 0 } required)
                return null;

            var carried = player.Inventory.PersonalInventory
                .Where(entityId => entityId != 0)
                .Select(entityId => EntityManager.Instance.GetItem(entityId)?.ItemTemplate)
                .Where(template => template != null)
                .Select(template => (uint)template.Class)
                .ToHashSet();

            foreach (var classId in required)
                if (!carried.Contains(classId))
                    return classId;

            return null;
        }

        private bool ArePrerequisitesSatisfied(
            Manifestation player,
            uint missionId,
            out string failure)
        {
            failure = null;
            if (_catalog.Missions.TryGetValue(missionId, out var definition) &&
                !_requirements.Evaluate(player, definition.Requirement))
            {
                failure = "authored admission requirements are not satisfied.";
                return false;
            }
            if (!_catalog.Prerequisites.TryGetValue(missionId, out var prerequisites) ||
                prerequisites.Count == 0)
                return true;

            foreach (var prerequisite in prerequisites)
            {
                if (IsPrerequisiteSatisfied(player, prerequisite))
                    continue;

                failure = DescribePrerequisiteFailure(prerequisite);
                return false;
            }

            return true;
        }

        internal bool ArePrerequisitesSatisfied(
            Manifestation player,
            uint missionId,
            ICharUnitOfWork unitOfWork,
            out string failure)
        {
            failure = null;
            if (!ArePrerequisitesSatisfied(player, missionId, out failure))
                return false;
            if (_catalog.Missions.TryGetValue(missionId, out var definition) && definition.Requirement != null)
            {
                if (!_requirements.Evaluate(player, definition.Requirement, unitOfWork))
                {
                    failure = "durable admission requirements are not satisfied.";
                    return false;
                }
            }
            if (!_catalog.Prerequisites.TryGetValue(missionId, out var prerequisites) ||
                prerequisites.Count == 0)
                return true;

            var durableCharacter = unitOfWork.Characters.Get(player.Id);
            foreach (var prerequisite in prerequisites)
            {
                if (IsPrerequisiteSatisfied(player, prerequisite, durableCharacter, unitOfWork))
                    continue;

                failure = DescribePrerequisiteFailure(prerequisite);
                return false;
            }

            return true;
        }

        private bool IsPrerequisiteSatisfied(
            Manifestation player,
            MissionPrerequisiteDefinition prerequisite) =>
            prerequisite.Kind switch
            {
                MissionPrerequisiteKind.MissionCompleted or MissionPrerequisiteKind.MissionAccepted =>
                    IsMissionPrerequisiteSatisfied(player, prerequisite),
                MissionPrerequisiteKind.PlayerLevelAtLeast =>
                    prerequisite.RequiredLevel.HasValue &&
                    player.Level >= prerequisite.RequiredLevel.Value,
                MissionPrerequisiteKind.PlayerFlagValue =>
                    prerequisite.PlayerFlagId.HasValue &&
                    prerequisite.PlayerFlagValue.HasValue &&
                    player.PlayerFlags.TryGetValue(prerequisite.PlayerFlagId.Value, out var value) &&
                    value == prerequisite.PlayerFlagValue.Value,
                _ => false
            };

        private bool IsPrerequisiteSatisfied(
            Manifestation player,
            MissionPrerequisiteDefinition prerequisite,
            CharacterEntry durableCharacter,
            ICharUnitOfWork unitOfWork) =>
            prerequisite.Kind switch
            {
                MissionPrerequisiteKind.MissionCompleted or MissionPrerequisiteKind.MissionAccepted =>
                    IsMissionPrerequisiteSatisfied(player, prerequisite, unitOfWork),
                MissionPrerequisiteKind.PlayerLevelAtLeast =>
                    prerequisite.RequiredLevel.HasValue &&
                    durableCharacter != null &&
                    durableCharacter.Level >= prerequisite.RequiredLevel.Value,
                MissionPrerequisiteKind.PlayerFlagValue =>
                    prerequisite.PlayerFlagId.HasValue && prerequisite.PlayerFlagValue.HasValue &&
                    unitOfWork.CharacterFlags.HasValue(player.Id, prerequisite.PlayerFlagId.Value, prerequisite.PlayerFlagValue.Value),
                _ => false
            };

        private bool IsMissionPrerequisiteSatisfied(Manifestation player, MissionPrerequisiteDefinition prerequisite,
            ICharUnitOfWork unit = null)
        {
            if (!prerequisite.RequiredMissionId.HasValue ||
                prerequisite.RequiredMissionStateValue.HasValue &&
                !Enum.IsDefined(typeof(MissionState), (int)prerequisite.RequiredMissionStateValue.Value))
                return false;
            return _requirements.Evaluate(player, new MissionStateRequirement(prerequisite.RequiredMissionId.Value,
                prerequisite.RequiredMissionStateValue.HasValue ? (MissionState?)prerequisite.RequiredMissionStateValue.Value : null,
                prerequisite.Kind == MissionPrerequisiteKind.MissionAccepted), unit);
        }

        private static string DescribePrerequisiteFailure(
            MissionPrerequisiteDefinition prerequisite) =>
            prerequisite.Kind switch
            {
                MissionPrerequisiteKind.MissionCompleted =>
                    $"required mission {prerequisite.RequiredMissionId?.ToString() ?? "null"} is not in the required completed state.",
                MissionPrerequisiteKind.MissionAccepted =>
                    $"required mission {prerequisite.RequiredMissionId?.ToString() ?? "null"} is not currently accepted.",
                MissionPrerequisiteKind.PlayerLevelAtLeast =>
                    $"required level {prerequisite.RequiredLevel?.ToString() ?? "null"} is not satisfied.",
                MissionPrerequisiteKind.PlayerFlagValue =>
                    $"required player flag {prerequisite.PlayerFlagId?.ToString() ?? "null"} value {prerequisite.PlayerFlagValue?.ToString() ?? "null"} is not satisfied.",
                _ => $"unsupported prerequisite kind {(int)prerequisite.Kind}."
            };

        internal bool TryOpenNpcConversation(Client client, ulong entityId,
            out Creature creature, out MissionConversationState state) =>
            TryOpenNpcConversation(client, entityId, out creature, out state, out _);

        /// <param name="outOfReach">True when the NPC is this player's to talk to in every respect but distance (MissionInteractionPolicy.TryResolveTarget).</param>
        internal bool TryOpenNpcConversation(Client client, ulong entityId,
            out Creature creature, out MissionConversationState state, out bool outOfReach)
        {
            creature = null;
            state = null;
            client.MissionConversation = null;
            if (!Interactions.TryResolveOpeningTarget(client, entityId, out var target, out outOfReach) ||
                target.Creature == null)
                return false;
            try
            {
                using var unit = _gameUnitOfWorkFactory.CreateChar();
                if (!Interactions.CanOpen(client, target, unit))
                    return false;
                RefreshConversationAssignments(client, unit,
                    _runtime.ForNpc(target.Creature.DbId, target.NpcPackageId).Select(mission => mission.MissionId));
                var classified = ClassifyNpcConversation(client.Player, target.Creature);
                var topics = new List<MissionConversationTopic>();
                foreach (var key in classified.OfferedTopics())
                {
                    var dialogue = classified.Dialogue.FirstOrDefault(candidate => candidate.Key == key);
                    if (Interactions.TryCaptureTopic(client, key, unit, out var topic, dialogue?.ProgressionObjectiveId))
                        topics.Add(topic with { Dialogue = dialogue?.Definition });
                    else if (key.Kind != MissionConversationTopicKind.Acceptance)
                        // A mission the character holds: the journal has it and the saved assignment does not agree.
                        Logger.WriteLog(LogType.Error,
                            $"Mission {key.MissionId} {key.Kind} was not offered to character {client.Player.Id} by NPC {target.Creature.DbId}: its saved assignment is missing or does not match the mission log.");
                }
                if (!Interactions.CanOpen(client, target, unit))
                    return false;
                client.MissionConversation = new MissionConversationSession(client, target, topics);
                state = classified.RetainTopics(topics.Select(topic => topic.Key).ToArray());
                creature = target.Creature;
                return true;
            }
            catch (Exception error) when (GameplayRejectionException.IsExpected(error))
            {
                Logger.WriteLog(LogType.Error, $"Unable to open mission NPC conversation {entityId}: {error}");
                return false;
            }
        }

        internal void RefreshConversationAssignments(Client client, ICharUnitOfWork unit, IEnumerable<uint> missionIds)
        {
            var ids = missionIds.ToHashSet();
            var refreshed = new Dictionary<uint, MissionLog>();
            var removed = new List<uint>();
            IReadOnlyList<CharacterMissionHistoryEntry> history = null;
            unit.ExecuteTransaction(() =>
            {
                var rows = unit.CharacterMissions.Get(client.Player.Id).Where(row => ids.Contains(row.MissionId))
                    .ToDictionary(row => row.MissionId);
                var changed = rows.Values.Where(row =>
                    !client.Player.Missions.TryGetValue(row.MissionId, out var log) ||
                    !log.MatchesAssignment(row.AssignmentId, row.Generation, row.ContentRevision)).ToArray();
                removed.AddRange(ids.Where(id => !rows.ContainsKey(id) &&
                    client.Player.Missions.TryGetValue(id, out var log) && log.AssignmentId != null));
                if (changed.Length == 0 && removed.Count == 0)
                    return;
                var progress = unit.CharacterMissionProgress.Get(client.Player.Id);
                history = unit.CharacterMissions.Runtime.History(client.Player.Id);
                foreach (var row in changed)
                    if (_journal.TryHydrateMission(client.Player.Id, row, progress, out var log))
                        refreshed[row.MissionId] = log;
                    else
                        removed.Add(row.MissionId);
            });
            foreach (var id in removed)
                client.Player.Missions.Remove(id);
            foreach (var entry in refreshed)
                client.Player.Missions[entry.Key] = entry.Value;
            if (history != null)
            {
                MissionJournalAdapter.ApplyHistory(client.Player, history);
                foreach (var log in client.Player.Missions.Values.Where(log => log.State is MissionState.Success or MissionState.Completed))
                    client.Player.MissionSuccessHistory.Add(log.MissionId);
            }
        }

        internal MissionConversationState ClassifyNpcConversation(
            Manifestation player,
            Creature creature)
        {
            var dispensable = new Dictionary<uint, MissionInfo>();
            var dialogue = new List<MissionDialoguePresentation>();
            var completeable = new Dictionary<uint, RewardInfo>();
            var rewardable = new List<RewardableMissions>();
            var notYetAvailable = new List<uint>();
            var unfinished = new List<uint>();

            foreach (var mission in _runtime.ForNpc(creature.DbId, creature.Npc.NpcPackageId))
            {
                if (!mission.IsOperational)
                    continue;
                player.Missions.TryGetValue(mission.MissionId, out var log);
                if (log == null || log.State is MissionState.Failed or MissionState.Completed)
                {
                    if (log?.State == MissionState.Failed && IsLeftToItsRetry(mission))
                        continue;
                    var gives = mission.AcceptanceChannel.HasFlag(MissionChannel.Npc) && mission.MissionGiver == creature.DbId;
                    var everSucceeded = log?.State == MissionState.Completed ||
                        player.MissionSuccessHistory.Contains(mission.MissionId) ||
                        player.MissionHistory.TryGetValue(mission.MissionId, out var outcome) &&
                        outcome is MissionState.Success or MissionState.Completed;
                    if (!mission.RepeatPolicy.Allows(_utcNow(), everSucceeded,
                        player.MissionRewardTimes.TryGetValue(mission.MissionId, out var rewardTime) ? rewardTime : null))
                    {
                        // Done once and for all is done; one that comes round again is waited for.
                        if (gives && mission.RepeatPolicy.Kind is MissionRepeatKind.Cooldown or MissionRepeatKind.Daily &&
                            (ArePrerequisitesSatisfied(player, mission.MissionId, out _) || IsNotYetAvailable(player, mission)))
                            notYetAvailable.Add(mission.MissionId);
                        continue;
                    }
                    if (gives && ArePrerequisitesSatisfied(player, mission.MissionId, out _))
                        dispensable.Add(
                            mission.MissionId,
                            _protocol.BuildOfferInfo(mission, MissionState.Active));
                    else if (gives && IsNotYetAvailable(player, mission))
                        notYetAvailable.Add(mission.MissionId);
                    continue;
                }

                if (log.State == MissionState.Active)
                {
                    if (log.Completeable &&
                        mission.CompletionChannel.HasFlag(MissionChannel.Npc) &&
                        mission.MissionReciver == creature.DbId &&
                        _requirements.Evaluate(player, mission.TurnInRequirement))
                    {
                        var completionReward = _catalog.RewardPreview(mission.MissionId, log) ?? new RewardInfo();
                        completeable.Add(mission.MissionId, completionReward);
                        continue;
                    }

                    // Held, handed in here, and not ready: said when the NPC has nothing else to say.
                    if (mission.CompletionChannel.HasFlag(MissionChannel.Npc) && mission.MissionReciver == creature.DbId)
                        unfinished.Add(mission.MissionId);

                    dialogue.AddRange(OpenTopics(player, mission, log, creature.Npc.NpcPackageId, creature.DbId));
                }
                else if (log.State == MissionState.Success &&
                    mission.CompletionChannel.HasFlag(MissionChannel.Npc) &&
                    mission.MissionReciver == creature.DbId &&
                    _requirements.Evaluate(player, mission.TurnInRequirement) &&
                    TryGetRewardInfo(mission.MissionId, out var reward, log))
                {
                    completeable.Add(mission.MissionId, reward);
                }
            }

            return new MissionConversationState(
                dispensable,
                dialogue,
                completeable,
                rewardable,
                notYetAvailable,
                unfinished);
        }

        /// <summary>
        /// The mission is ahead of the character: something it asks is unmet, and all that is
        /// unmet comes with playing on - a level to reach, or another mission, one that is in
        /// the content, to finish. That is what the client's CONVO_STATUS_UNAVAILABLE is for
        /// (overheadwindow.py draws OVERHEAD_MISSION_UNAVAILABLE over the giver).
        ///
        /// A mission asking for anything else is not ahead, it is beside: Bootcamp's retry of
        /// Calling for Reinforcements wants the first attempt failed, and its giver is not to
        /// wear the icon for everyone who has not failed it. So a required Failed state, a mission that
        /// has to be held at the time, a player flag, a map or a custom requirement keeps the
        /// mission out of this list whatever else it asks.
        /// </summary>
        internal bool IsNotYetAvailable(Manifestation player, Mission mission)
        {
            var ahead = false;

            if (mission.Requirement != null && !_requirements.Evaluate(player, mission.Requirement))
            {
                if (!ComesWithProgress(player, mission.Requirement))
                    return false;
                ahead = true;
            }

            if (!_catalog.Prerequisites.TryGetValue(mission.MissionId, out var prerequisites))
                return ahead;

            foreach (var prerequisite in prerequisites)
            {
                if (IsPrerequisiteSatisfied(player, prerequisite))
                    continue;

                var progress = prerequisite.Kind switch
                {
                    MissionPrerequisiteKind.PlayerLevelAtLeast => prerequisite.RequiredLevel.HasValue,
                    MissionPrerequisiteKind.MissionCompleted => prerequisite.RequiredMissionId.HasValue &&
                        IsFinishedState(prerequisite.RequiredMissionStateValue.HasValue
                            ? (MissionState?)prerequisite.RequiredMissionStateValue.Value : null) &&
                        TryGetOperationalMission(prerequisite.RequiredMissionId.Value, out _),
                    _ => false
                };

                if (!progress)
                    return false;
                ahead = true;
            }

            return ahead;
        }

        /// <summary>An unmet authored requirement that playing on will meet.</summary>
        private bool ComesWithProgress(Manifestation player, MissionRequirement requirement) =>
            requirement switch
            {
                LevelRequirement => true,
                MissionStateRequirement mission => !mission.Accepted && IsFinishedState(mission.State) &&
                    TryGetOperationalMission(mission.MissionId, out _),
                AllRequirements all => all.Items
                    .Where(item => !_requirements.Evaluate(player, item))
                    .All(item => ComesWithProgress(player, item)),
                AnyRequirement any => any.Items.Any(item => ComesWithProgress(player, item)),
                _ => false
            };

        private static bool IsFinishedState(MissionState? state) =>
            state is null or MissionState.Success or MissionState.Completed;

        internal bool TryGetOperationalMission(uint missionId, out Mission mission)
        {
            if (_catalog.Missions.TryGetValue(missionId, out mission) && mission.IsOperational)
                return true;

            mission = null;
            return false;
        }

        internal static bool IsActivePlayer(Client client)
        {
            var player = client.Player;
            return client.State == ClientState.Ingame &&
                client.PendingTransfer == null &&
                player != null &&
                player.Id != 0 &&
                player.MapChannel != null &&
                !player.Disconected &&
                !player.RemoveFromMap &&
                CellManager.Instance.IsInWorld(client);
        }

        private static bool Reject(string message)
        {
            Logger.WriteLog(LogType.Network, message);
            return false;
        }

        internal static void TryPublish(Action publication, string description)
        {
            try
            {
                publication();
            }
            catch (Exception error)
            {
                Logger.WriteLog(
                    LogType.Error,
                    $"Unable to publish {description}; durable state is already committed: {error}");
            }
        }

        private bool IsObjectiveVisible(uint missionId, uint objectiveId) =>
            !_catalog.Missions.TryGetValue(missionId, out var mission) ||
            !mission.Objectives.TryGetValue(objectiveId, out var objective) || objective.IsVisible;

        internal void PublishMissionPacket(Client client, PythonPacket packet, string description)
        {
            (uint MissionId, uint ObjectiveId)? target = packet switch
            {
                ObjectiveRevealedPacket value => (value.MissionId, value.ObjectiveId),
                ObjectiveActivatedPacket value => (value.MissionId, value.ObjectiveId),
                ObjectiveCompletedPacket value => (value.MissionId, value.ObjectiveId),
                ObjectiveFailedPacket value => (value.MissionId, value.ObjectiveId),
                UpdateObjectiveCounterPacket value => (value.MissionId, value.ObjectiveId),
                UpdateObjectiveItemCounterPacket value => (value.MissionId, value.ObjectiveId),
                _ => null
            };
            if (target.HasValue && !IsObjectiveVisible(target.Value.MissionId, target.Value.ObjectiveId))
                return;
            _protocol.PublishMissionPacket(client, packet, description);
        }

        internal readonly struct TransitionActionApplication
        {
            internal static readonly TransitionActionApplication Empty =
                new(
                    new Dictionary<uint, MissionObjectiveState>(),
                    Array.Empty<uint>(),
                    Array.Empty<uint>(),
                    Array.Empty<uint>(),
                    Array.Empty<AmbientConversationRequest>(),
                    Array.Empty<uint>(),
                    Array.Empty<PlayerFlagChange>(),
                    Array.Empty<uint>());

            internal IReadOnlyDictionary<uint, MissionObjectiveState> FinalObjectiveStates { get; }
            internal IReadOnlyList<uint> RevealedObjectiveIds { get; }
            internal IReadOnlyList<uint> ActivatedObjectiveIds { get; }
            internal IReadOnlyList<uint> StartScenarioIds { get; }
            internal IReadOnlyList<AmbientConversationRequest> AmbientConversationRequests { get; }
            internal IReadOnlyList<uint> ShownIndicatorIds { get; }
            internal IReadOnlyList<PlayerFlagChange> PlayerFlagChanges { get; }
            internal IReadOnlyList<uint> ActivateSpawnGroupIds { get; }
            internal IReadOnlyList<MissionScenarioPlan> RelatedEffects { get; }

            internal TransitionActionApplication(
                IReadOnlyDictionary<uint, MissionObjectiveState> finalObjectiveStates,
                IEnumerable<uint> revealedObjectiveIds,
                IEnumerable<uint> activatedObjectiveIds,
                IEnumerable<uint> startScenarioIds,
                IEnumerable<AmbientConversationRequest> ambientConversationRequests = null,
                IEnumerable<uint> shownIndicatorIds = null,
                IEnumerable<PlayerFlagChange> playerFlagChanges = null,
                IEnumerable<uint> activateSpawnGroupIds = null,
                IEnumerable<MissionScenarioPlan> relatedEffects = null)
            {
                FinalObjectiveStates = new ReadOnlyDictionary<uint, MissionObjectiveState>(
                    new Dictionary<uint, MissionObjectiveState>(
                        finalObjectiveStates ?? new Dictionary<uint, MissionObjectiveState>()));
                RevealedObjectiveIds = Array.AsReadOnly(
                    (revealedObjectiveIds ?? Array.Empty<uint>()).ToArray());
                ActivatedObjectiveIds = Array.AsReadOnly(
                    (activatedObjectiveIds ?? Array.Empty<uint>()).ToArray());
                StartScenarioIds = Array.AsReadOnly(
                    (startScenarioIds ?? Array.Empty<uint>()).ToArray());
                AmbientConversationRequests = Array.AsReadOnly(
                    (ambientConversationRequests ?? Array.Empty<AmbientConversationRequest>()).ToArray());
                ShownIndicatorIds = Array.AsReadOnly(
                    (shownIndicatorIds ?? Array.Empty<uint>()).ToArray());
                PlayerFlagChanges = Array.AsReadOnly(
                    (playerFlagChanges ?? Array.Empty<PlayerFlagChange>()).ToArray());
                ActivateSpawnGroupIds = Array.AsReadOnly(
                    (activateSpawnGroupIds ?? Array.Empty<uint>()).ToArray());
                RelatedEffects = Array.AsReadOnly(
                    (relatedEffects ?? Array.Empty<MissionScenarioPlan>()).ToArray());
            }
        }

        /// <summary>A player_flag_id/player_flag_value pair applied by a SetPlayerFlag action.</summary>
        internal readonly struct PlayerFlagChange
        {
            internal uint FlagId { get; }
            internal uint Value { get; }

            internal PlayerFlagChange(uint flagId, uint value)
            {
                FlagId = flagId;
                Value = value;
            }
        }

        /// <summary>
        /// A one-way conversation to force open on the client as a side effect of a transition,
        /// via ForceConverse - which needs no NPC entity, unlike Completion-type conversations.
        /// GreetingId is a client npcgreetinglanguage text id.
        /// </summary>
        internal readonly struct AmbientConversationRequest
        {
            internal uint GreetingId { get; }

            internal AmbientConversationRequest(uint greetingId)
            {
                GreetingId = greetingId;
            }
        }


    }
}
