using System;
using System.Collections.Generic;
using System.Numerics;
using System.Linq;

namespace Rasa.Managers
{
    using Data;
    using Game;
    using Models;
    using Packets;
    using Packets.Game.Server;
    using Packets.MapChannel.Server;
    using Repositories.UnitOfWork;
    using Structures;


    public class CreatureManager
    {
        /* Actor: AI bodies     (CreatureClass)
         * 
         *  - CreatureInfo
         *  - BattlecryNotification
         *  - Bark
         *  - UpdateEscortStatus
         */

        private static CreatureManager _instance;
        private static readonly object InstanceLock = new object();
        public const long CreatureLocationUpdateTime = 1500;
        public Dictionary<uint, Creature> LoadedCreatures = new();
        private Dictionary<uint, Structures.World.CreatureStatEntry> _scenarioStats = new();
        private readonly IGameUnitOfWorkFactory _gameUnitOfWorkFactory;
        private readonly ManifestationManager _manifestationManager;
        private readonly MissionApplication _missionManager;
        public static CreatureManager Instance
        {
            get
            {
                // ReSharper disable once InvertIf
                if (_instance == null)
                {
                    lock (InstanceLock)
                    {
                        if (_instance == null)
                            _instance = new CreatureManager(Server.GameUnitOfWorkFactory);
                    }
                }

                return _instance;
            }
        }

        private CreatureManager(IGameUnitOfWorkFactory gameUnitOfWorkFactory)
            : this(gameUnitOfWorkFactory, new ManifestationManager(gameUnitOfWorkFactory))
        {
        }

        internal CreatureManager(
            IGameUnitOfWorkFactory gameUnitOfWorkFactory,
            ManifestationManager manifestationManager,
            MissionApplication missionManager = null)
        {
            _gameUnitOfWorkFactory = gameUnitOfWorkFactory;
            _manifestationManager = manifestationManager;
            _missionManager = missionManager;
        }

        /// <summary>
        /// What this creature is, for CreatureInfo. Flags belong to the entity class, so every
        /// creature of a species carries the same list and a class with none - anything that is
        /// not a creature, and the 128 creature classes no species could be matched to - sends
        /// an empty one, which is what the client got for every creature before.
        /// </summary>
        public static List<int> CreatureFlagsOf(Creature creature)
        {
            if (creature == null)
                return new List<int>();

            var flags = EntityClassManager.Instance.LoadedEntityClasses
                .TryGetValue(creature.EntityClass, out var entityClass) && entityClass != null
                ? entityClass.CreatureFlags.ConvertAll(f => (int)f)
                : new List<int>();

            if (creature.ExtraFlags != null)
                foreach (var extra in creature.ExtraFlags)
                    if (!flags.Contains((int)extra))
                        flags.Add((int)extra);

            return flags;
        }

        /// <summary>
        /// Whether the creature carries the flag, on its class or on itself (ExtraFlags): one flag
        /// of <see cref="CreatureFlagsOf"/>, asked without building the list.
        /// </summary>
        public static bool HasFlag(Creature creature, CreatureFlag flag)
        {
            if (creature == null)
                return false;

            if (creature.ExtraFlags != null && creature.ExtraFlags.Contains(flag))
                return true;

            var classes = EntityClassManager.Instance?.LoadedEntityClasses;

            return classes != null
                && classes.TryGetValue(creature.EntityClass, out var entityClass)
                && entityClass?.CreatureFlags != null
                && entityClass.CreatureFlags.Contains(flag);
        }

        // 1 creature to n client's
        public void CellIntroduceCreatureToClients(MapChannel mapChannel, Creature creature, List<Client> clientList)
        {
            foreach (var client in clientList)
                CreateCreatureOnClient(client, creature);
        }

        // n creatures to 1 client
        public void CellIntroduceCreaturesToClient(Client client, List<Creature> creaturList)
        {
            foreach (var creature in creaturList)
                CreateCreatureOnClient(client, creature);
        }

        private void GiveWeapon(Creature creature)
        {
            var haveWeapon = creature.AppearanceData.ContainsKey(EquipmentData.Weapon);

            // A summoned minion wears what it was given: a clone of an unarmed player stays unarmed.
            if (creature.MasterEntityId != 0)
                return;

            if (!haveWeapon)
            {
                var weapon = new AppearanceData
                {
                    SlotId = EquipmentData.Weapon,
                    Color = Color.RandomColor(),
                    Hue2 = Color.RandomColor()
                };

                switch (creature.EntityClass)
                {
                    case (EntityClasses)20757:
                        weapon.Class = 3878;
                        break;
                    case (EntityClasses)9244:
                        weapon.Class = 3782;
                        break;
                    case (EntityClasses)3846:
                        weapon.Class = 27131;
                        break;
                    case (EntityClasses)3848:
                        weapon.Class = 6443;
                        break;
                    default:
                        return;
                }

                creature.AppearanceData.Add(EquipmentData.Weapon, weapon);
                UpdateCreatureAppearance(creature);
            }
        }

        /// <summary>
        /// A dead creature's health and armour: at zero, with nothing coming back. The clients are
        /// told its health when it was not at zero already - a caller that brought it there has
        /// sent that itself.
        /// </summary>
        private static void ZeroVitals(MapChannel mapChannel, Creature creature)
        {
            if (creature.Attributes.TryGetValue(Attributes.Health, out var health))
            {
                var hadHealth = health.Current != 0;

                health.Current = 0;
                health.RefreshAmount = 0;
                health.RefreshPeriod = 0;

                if (hadHealth)
                    CellManager.Instance.CellCallMethod(mapChannel, creature, new UpdateHealthPacket(health, creature.EntityId));
            }

            if (creature.Attributes.TryGetValue(Attributes.Armor, out var armor))
            {
                armor.Current = 0;
                armor.RefreshAmount = 0;
                armor.RefreshPeriod = 0;
            }
        }

        /// <param name="critKill">A Critical Death finish: the experience and adrenaline are paid twice over, the client is told how the second award was earned, and the body cannot be revived.</param>
        internal void HandleCreatureKill(MapChannel mapChannel, Creature creature, Actor killedBy, CritKill critKill = CritKill.None)
        {
            if (creature.State == CharacterState.Dead || Game.Missions.World.CreatureGameplayRules.IsInvulnerable(creature))
                return; // creature already dead

            // A crab mine killed: it goes off where it fell, and is nobody's kill or loot.
            if (creature.IsScripted && AbilityManager.IsCrabMine(creature))
            {
                AbilityManager.Instance.CrabMineKilled(mapChannel, creature);
                return;
            }

            // A trap destroyed strikes back at whoever did it; a turret is simply gone. Neither is
            // anybody's kill or loot.
            if (creature.IsScripted && AbilityManager.IsTrap(creature))
            {
                AbilityManager.Instance.TrapKilled(mapChannel, creature, killedBy);
                return;
            }

            // A reality ripper destroyed: it closes and lets everything go.
            if (creature.IsScripted && AbilityManager.IsRealityRipper(creature))
            {
                AbilityManager.Instance.RealityRipperKilled(mapChannel, creature);
                return;
            }

            // A Juggernaut's blackhole destroyed: it closes and lets everyone go.
            if (creature.IsScripted && JuggernautBlackhole.Is(creature))
            {
                JuggernautBlackhole.Killed(mapChannel, creature);
                return;
            }

            // A finishing move destroys the body. Recorded before anything else looks at the
            // death, so the self revive below and a Caretaker's revive later both see it.
            creature.CritKilled = critKill != CritKill.None;

            // A Machina's first death in a life is not its end (CreatureSupport): it goes down,
            // and gets up again - unless it was finished, which is its end whatever it had left.
            if (creature.CritKilled)
                CreatureSupport.ForgetSelfRevive(creature);
            else if (CreatureSupport.DefersDeath(mapChannel, creature))
                return;

            // A creature that has killed its target says so (Battlecries).
            Battlecries.KilledTarget(mapChannel, killedBy as Creature);

            // Killed by something fighting for a player - a trap's shot, a creature turned by
            // Traitor, a minion: the kill is that player's, experience, adrenaline, loot and
            // harvest rights alike. The blow stays the creature's for threat.
            if (killedBy is Creature planted && planted.MasterEntityId != 0
                && EntityManager.Instance.Players.TryGetValue(planted.MasterEntityId, out var master)
                && MapInstanceScope.Contains(mapChannel, master))
                killedBy = master;

            var policy = Game.Missions.World.CreatureGameplayRules.Policy(creature);
            var participant = creature.CombatParticipant;
            // An ambient creature is nobody's kill (AmbientCreatures): no experience, adrenaline,
            // streak, loot, harvest or mission credit.
            var ambient = AmbientCreatures.IsAmbient(creature);
            var canReward = creature.TargetCategory != TargetCategory.Friendly && !ambient &&
                Game.Missions.World.CreatureGameplayRules.RewardsKills(creature);

            // kill creature
            var stateIds = new List<CharacterState> { CharacterState.Dead };

            creature.State = CharacterState.Dead;
            BehaviorManager.Instance.EndCarry(mapChannel, creature);

            // Dead is at zero health, for every caller. All but Critical Death arrive with that
            // done. A creature killed out of its window - left to die, or finished - arrives
            // with the 1 to 8 percent the window opened on, and was left with it: a body that
            // BehaviorManager.CreatureThink, which knew a corpse by its health, never put on the
            // corpse clock and went on thinking for.
            ZeroVitals(mapChannel, creature);

            Game.Missions.World.CreatureGameplayRules.ClearRole(creature);
            CellManager.Instance.CellCallMethod(mapChannel, creature, new StateChangePacket(stateIds));
            if (creature.SpawnPool?.FollowOwnerCharacterId > 0 || creature.SpawnPool?.RouteEscortOwnerCharacterId > 0)
                PublishEscortStatus(mapChannel, creature, false);

            // A turret blows up into its wreck; a Predator or Ravager is its wreck once it has
            // fallen (AlternateMesh).
            AlternateMesh.OnDeath(mapChannel, creature);

            // A debuff does not outlive what it was on: a Ruin still ticking on a corpse would
            // try to damage it every second until it expired.
            GameEffectManager.Instance.ClearEffects(mapChannel, creature);

            // Who last hit it, if they are still in the fight - on its hate table, which a leash
            // or a fight given up clears - before the grudges go.
            var lastHitter = creature.LastPlayerHit is { } hitter && creature.Hate.Contains(hitter.EntityId) ? hitter : null;
            creature.LastPlayerHit = null;

            // Nor does a grudge.
            creature.Hate.Clear();

            // A creature that explodes when it dies does so now (CreatureBombs): a Warden's
            // blast, a Howler's or a Predator's bomb.
            CreatureBombs.OnDeath(mapChannel, creature);

            // tell spawnpool if set
            if (creature.SpawnPool != null)
            {
                SpawnPoolManager.Instance.DecreaseAliveCreatureCount(mapChannel, creature.SpawnPool);
                SpawnPoolManager.Instance.IncreaseDeadCreatureCount(creature.SpawnPool);
                if (creature.SpawnPool.SceneRunId == null)
                    (_missionManager ?? MissionApplication.Instance).RecordScenarioCreatureDeath(creature.SpawnPool);
            }

            // The kill is one player's - whoever landed it - and what it is worth is shared with
            // their squad near the corpse: its experience and adrenaline (KillShares), its loot
            // (LootDispenserManager), a boss's title and a garrison's prestige. Someone outside
            // the squad who fought it too has no part in it.

            Client client = null;

            // get client if it's killed by player
            foreach (var cell in CellManager.CellsIn(mapChannel, killedBy?.Cells))
                foreach (var candidate in cell.ClientList)
                    if (candidate.Player == killedBy && MapInstanceScope.Contains(mapChannel, killedBy))
                    {
                        client = candidate;
                        break;
                    }

            // A mission escort's kill is its owner's, and a scene defender's is the player who
            // fought beside it.
            if (client == null && killedBy is Creature killer && killer.TargetCategory != creature.TargetCategory)
                client = FindEscortOwner(mapChannel, killer);
            if (client == null && killedBy is Creature defender &&
                Game.Missions.World.CreatureGameplayRules.IsDefender(defender) && policy.TrackParticipation &&
                defender.TargetCategory != creature.TargetCategory && IsLivingOnMap(mapChannel, defender))
                client = FindCombatPlayer(mapChannel, participant);

            // Anything else on the player's side - a friendly NPC, a control point turret - lands
            // the last blow for nobody: the kill is the last player's to hit it, if they are still
            // in the fight and on the map. Nothing credited it before, not even the player who
            // did most of the work.
            if (client == null && killedBy is Creature ally && ally.TargetCategory != creature.TargetCategory && lastHitter != null)
                client = FindCombatPlayer(mapChannel, lastHitter);
            creature.CombatParticipant = null;
            canReward &= client != null &&
                (!mapChannel.IsPrivateInstance || mapChannel.OwnerCharacterId == client.Player.Id);

            if (client != null && canReward)
            {
                // What it is worth by its level, BASE_KILL_XP scaled as the client scales by level
                // (KillExperience), and by its XP_MODIFIER flag (CreatureExperience): none at all
                // for XP_MODIFIER_0_NONE, four times as much for XP_MODIFIER_5_QUADRUPLE.
                var experience = CreatureExperience.Apply(creature, KillExperience.BaseFor(creature.Level));

                // Shared with the squad in range of the corpse, each with their own danger penalty
                // for a creature far below them (KillShares).
                var sharers = KillShares.SharersFor(client, creature.Position);

                if (experience > 0)
                    KillShares.AwardExperience(_manifestationManager, sharers, client, experience, creatureLevel: creature.Level);

                // A finishing move pays the kill over again: "You get full experience for killing
                // the enemy, and you get full experience again at the end of the Finishing Move.
                // This means you get double the experience and Adrenaline for the kill" (the
                // strategy guide). Paid as a second award flagged as the crit kill, so the client
                // prints the ordinary line and then its "by Crit Killing" line, one for each.
                if (critKill != CritKill.None && experience > 0)
                    KillShares.AwardExperience(_manifestationManager, sharers, client, experience, critKill, creature.Level);

                // Adrenaline is earned here and nowhere else: it does not regenerate. See
                // ManifestationManager.AdrenalinePerKillPercent. Doubled for a finish, in one
                // award rather than two, so the bar shows one number rather than two on top of
                // each other. Split with the squad as the experience is.
                KillShares.AwardAdrenaline(_manifestationManager, sharers, critKill != CritKill.None);

                // And the kill counts towards the kill streak of each of them: after its
                // experience, which is paid at the streak they had before it (KillStreaks). A kill
                // worth no experience is no part of a streak, which is all experience - nor is one
                // worth none to a sharer it is far below (KillExperience).
                if (experience > 0)
                    KillStreaks.KillCounted(sharers.Where(sharer => KillExperience.DangerFactor(sharer.Player.Level, creature.Level) > 0).ToList());

                // One of a control point's Bane garrison is worth prestige as well (ControlPoints).
                ControlPoints.Instance.CreatureKilled(creature, client);
            }

            // The corpse is harvestable by whoever earned it, a fixed number of times. Set here
            // rather than at the first harvest so that a creature that died without a player
            // behind it - a minion's kill, a fall, a despawn - is left at zero and nobody can
            // harvest it at all.
            //
            // Written on every kill and not only on a claimed one: a spawn pool puts the same
            // Creature back on its feet, so a claim left over from a previous life would still be
            // sitting there the next time it died to something that was not a player, and that
            // player would be handed a corpse they did not earn.
            // A turret or a pet another creature brought in is nothing to loot or harvest
            // (CreatureSummons): only its experience is earned. Nor is a creature made with no
            // creature row of its own (DbId 0): an Amoeboid's spawn (AmoeboidVomit), a Juggernaut's
            // black hole, a player's clone or bot. Ordinary loot is bound to creature rows, and on
            // a map that requires a binding for every kill (OrdinaryLootCatalog.Resolve) the
            // corpse's loot failed for it.
            var summoned = CreatureSummons.IsSummoned(creature) || creature.DbId == 0;
            var earned = canReward && client != null && !summoned;

            creature.HarvestOwnerEntityId = earned ? client.Player.EntityId : 0;
            creature.HarvestAttemptsLeft = earned ? Harvest.AttemptsPerCorpse : 0;

            // A hostile copy made by a Neobot has a template solely for the DNA drop.
            // Player clones have no template. Both are still excluded from harvest.
            var sample = canReward && client != null && summoned &&
                creature.DbId == CreatureSummons.TemplateOf(CreatureSummons.ReconstructorClone);
            if (killedBy != null && (earned || sample))
            {
                try
                {
                    LootDispenserManager.Instance.Loot(client, creature, policy, missionOnly: sample);
                }
                catch (Exception error) when (GameplayRejectionException.IsExpected(error))
                {
                    Logger.WriteLog(LogType.Error,
                        $"Corpse loot generation failed for creature {creature.EntityId} ({creature.DbId}), " +
                        $"character {client.Player.Id}; recording kill progress without loot: {error}");
                }
            }

            // What a Filcher carried went onto its corpse's loot above; with no loot made - no
            // player behind the kill - it goes with the Filcher.
            LootDispenserManager.Instance.DiscardCarried(mapChannel, creature);

            var progressClient = ambient ? null : client;
            var missions = _missionManager ?? MissionApplication.Instance;
            if (creature.SpawnPool?.SceneRunId != null)
            {
                var credited = progressClient != null && CanCreditScenarioProgress(mapChannel, creature, progressClient);
                missions.Scenes.RecordDefeat(mapChannel, creature, credited ? progressClient : null);

                // The scene has the kill of its own actor; what kind of creature it was is
                // anyone's count.
                if (credited)
                    missions.Credit.RecordKill(progressClient, KillEvents(creature, false), creature.Position);
            }
            else
            {
                missions.Scenes.PublicActorDied(mapChannel, creature);
                if (progressClient != null && CanCreditScenarioProgress(mapChannel, creature, progressClient))
                    missions.Credit.RecordKill(progressClient, KillEvents(creature), creature.Position);
            }

            // A boss of a battlefield's title is recorded for whoever has the kill (BossTitles).
            if (progressClient != null && CanCreditScenarioProgress(mapChannel, creature, progressClient))
                BossTitles.Killed(progressClient, mapChannel, creature);
        }

        /// <summary>
        /// The names a kill goes by in mission progress: the creature row ("Defeat Tizzik"), its
        /// entity class, and each creature flag of its class - its species among them, which is
        /// what "Kill 40 Xanx" counts.
        /// </summary>
        internal static IReadOnlyList<MissionProgressEvent> KillEvents(Creature creature, bool byCreature = true)
        {
            var events = new List<MissionProgressEvent>();

            if (byCreature && creature.DbId != 0)
                events.Add(MissionProgressEvent.Creature(creature.DbId));

            if (creature.EntityClass != 0)
                events.Add(MissionProgressEvent.CreatureClass((uint)creature.EntityClass));

            foreach (var flag in CreatureFlagsOf(creature))
                if (flag > 0)
                    events.Add(MissionProgressEvent.CreatureFlag((uint)flag));

            return events;
        }

        internal static Client FindEscortOwner(MapChannel mapChannel, Creature escort)
        {
            var pool = escort?.SpawnPool;
            if (pool?.FollowOwnerCharacterId is not > 0 || escort.MasterEntityId != 0 ||
                pool.ScenarioOwnerCharacterId != pool.FollowOwnerCharacterId ||
                mapChannel.IsPrivateInstance && mapChannel.OwnerCharacterId != pool.FollowOwnerCharacterId ||
                !IsLivingOnMap(mapChannel, escort))
                return null;

            return mapChannel.ClientList.FirstOrDefault(client =>
                client?.State == ClientState.Ingame && client.PendingTransfer == null &&
                client.Player?.Id == pool.FollowOwnerCharacterId &&
                IsLivingOnMap(mapChannel, client.Player) &&
                CellManager.Instance.IsInWorld(client) &&
                client.Player.Missions.TryGetValue(pool.ScenarioMissionId, out var mission) &&
                mission.State == MissionState.Active);
        }

        internal static bool IsLivingOnMap(MapChannel map, Actor actor) =>
            actor != null && actor.State is not (CharacterState.Dead or CharacterState.Dying) &&
            actor.Attributes.TryGetValue(Attributes.Health, out var health) && health.Current > 0 &&
            MapInstanceScope.Contains(map, actor) &&
            (actor is Creature creature
                ? EntityManager.Instance.GetEntityType(actor.EntityId) == EntityType.Creature &&
                  (creature.RuntimeMapChannel == null || ReferenceEquals(creature.RuntimeMapChannel, map)) &&
                  EntityManager.Instance.Creatures.TryGetValue(actor.EntityId, out var registered) &&
                  ReferenceEquals(registered, creature)
                : actor is Manifestation player &&
                  EntityManager.Instance.GetEntityType(actor.EntityId) == EntityType.Character &&
                  EntityManager.Instance.Players.TryGetValue(actor.EntityId, out var registeredPlayer) &&
                  ReferenceEquals(registeredPlayer, player));

        internal static bool IsHostileTarget(MapChannel map, Actor source, Creature target) =>
            IsLivingOnMap(map, source) && IsLivingOnMap(map, target) &&
            Game.Missions.World.CreatureGameplayRules.CanParticipateInCombat(target) &&
            (source is Creature attacker
                ? BehaviorManager.MayFight(attacker, target.EntityId)
                : TargetCategories.PlayerMayAttack(target.TargetCategory));

        internal static void RecordOwnerAttack(MapChannel map, Actor source, Creature target)
        {
            if (source is not Manifestation player ||
                map?.SpawnPools?.Any(pool =>
                    pool.FollowOwnerCharacterId != 0 && pool.FollowOwnerCharacterId == player.Id) != true ||
                FindCombatPlayer(map, player) == null ||
                !IsHostileTarget(map, player, target))
                return;

            foreach (var escort in map.MapCellInfo.Cells.Values.SelectMany(cell => cell.CreatureList).Distinct())
                if (FindEscortOwner(map, escort)?.Player == player &&
                    IsHostileTarget(map, escort, target))
                    escort.Controller.ActionFollow.OwnerAttackTarget = target;
        }

        private static Client FindCombatPlayer(MapChannel map, Manifestation player) =>
            IsLivingOnMap(map, player) ? map.ClientList.FirstOrDefault(client =>
                client?.Player == player && client.State == ClientState.Ingame &&
                client.PendingTransfer == null && CellManager.Instance.IsInWorld(client) &&
                (!map.IsPrivateInstance || map.OwnerCharacterId == player.Id)) : null;

        internal static void RecordCombatDamage(MapChannel map, Creature target, Actor source, int damage)
        {
            if (damage > 0 && Pvp.Controller(source) is Manifestation hitter)
                target.LastPlayerHit = hitter;

            // A brawler below the Ojasa hive's Queen: a player's first hit takes a side (OjasaHive).
            if (damage > 0)
                OjasaHive.Hit(map, target, source);

            if (damage <= 0 || !Game.Missions.World.CreatureGameplayRules.TracksParticipation(target) || !IsHostileTarget(map, source, target))
                return;
            var client = source is Manifestation player
                ? FindCombatPlayer(map, player)
                : FindEscortOwner(map, source as Creature);
            if (client != null)
                target.CombatParticipant = client.Player;
        }

        internal static void PublishEscortStatus(MapChannel mapChannel, Creature creature, bool isEscort)
        {
            foreach (var client in CellManager.Instance.GetClientsInCells(mapChannel, creature.Cells))
                if (client.Player?.Id == creature.SpawnPool?.FollowOwnerCharacterId ||
                    client.Player?.Id == creature.SpawnPool?.RouteEscortOwnerCharacterId)
                    client.CallMethod(creature.EntityId, new UpdateEscortStatusPacket(isEscort));
        }

        private static bool CanCreditScenarioProgress(
            MapChannel mapChannel,
            Creature creature,
            Client client)
        {
            if (client?.Player == null ||
                creature?.SpawnPool?.ScenarioKey == null)
                return client != null;

            if (!mapChannel.IsPrivateInstance || mapChannel.OwnerCharacterId == 0)
                return true;

            return mapChannel.OwnerCharacterId == client.Player.Id;
        }

        public Creature CreateCreature(uint dbId, SpawnPool spawnPool)
        {
            // Recheck at delivery as well as at scheduling: the point may have changed hands
            // while a dropship or teleporter was bringing this pool in.
            if ((spawnPool?.IsGarrison == true && spawnPool.Suspended) || !ControlPoints.Instance.MaySpawnServicePool(spawnPool))
                return null;

            // check is creature in database
            if (!LoadedCreatures.TryGetValue(dbId, out var creatureEntry) || creatureEntry == null)
            {
                Logger.WriteLog(LogType.Error, $"Creature with dbId={dbId}, isn't in database");

                MapErrorManager.Instance.Record(spawnPool?.MapContextId ?? MapErrorManager.ServerWide,
                    $"Spawn pool {spawnPool?.DbId.ToString() ?? "?"} wants creature {dbId}, which is not in the database.");

                return null;
            }

            if (!EntityClassManager.Instance.LoadedEntityClasses.TryGetValue(creatureEntry.EntityClass, out var entityClass) ||
                entityClass == null)
            {
                Logger.WriteLog(LogType.Error, $"Creature with dbId={dbId} references missing entity class {creatureEntry.EntityClass}");
                return null;
            }

            if (entityClass.Augmentations == null || !entityClass.Augmentations.Contains(AugmentationType.Creature))
            {
                Logger.WriteLog(LogType.Error, $"Creature with dbId = {dbId}, don't have creature Augmentation");

                MapErrorManager.Instance.Record(spawnPool?.MapContextId ?? MapErrorManager.ServerWide,
                    $"Creature {dbId} (class {LoadedCreatures[dbId].EntityClass}) has no Creature augmentation, so it cannot be spawned.");

                return null;
            }

            // create creature
            var creature = (Creature)creatureEntry.Clone();

            creature.SpawnPool = spawnPool;
            NpcsKeptFromCreatures.Apply(creature);
            if (spawnPool?.RuntimeMapChannel != null)
            {
                var leases = (_missionManager ?? MissionApplication.Instance).PublicActors;
                leases.BindCombatGate(creature, spawnPool);
                leases.Recover(spawnPool.RuntimeMapChannel);
                if (leases.IsReserved(spawnPool.RuntimeMapChannel, spawnPool.DbId))
                    creature.IsInteractable = false;
            }

            creature.State = CharacterState.Idle;
            creature.Name = entityClass.ClassName;
            creature.TintAtSpawn();

            // set creature stats
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var creatureStats = unitOfWork.Creatures.GetCreatureStats(dbId);

            if (creatureStats != null)
            {
                creature.Attributes.Add(Attributes.Body, new ActorAttributes(Attributes.Body, creatureStats.Body, creatureStats.Body, creatureStats.Body, 5, 1000));
                creature.Attributes.Add(Attributes.Mind, new ActorAttributes(Attributes.Mind, creatureStats.Mind, creatureStats.Mind, creatureStats.Mind, 5, 1000));
                creature.Attributes.Add(Attributes.Spirit, new ActorAttributes(Attributes.Spirit, creatureStats.Spirit, creatureStats.Spirit, creatureStats.Spirit, 5, 1000));
                // Health comes back out of a fight (CreatureHealth): its rate is sent from the start.
                creature.Attributes.Add(Attributes.Health, CreatureHealth.NewAttribute(creatureStats.Health));
                creature.Attributes.Add(Attributes.Chi, new ActorAttributes(Attributes.Chi, 0, 0, 0, 0, 0));
                creature.Attributes.Add(Attributes.Power, new ActorAttributes(Attributes.Power, 0, 0, 0, 0, 0));
                creature.Attributes.Add(Attributes.Aware, new ActorAttributes(Attributes.Aware, 0, 0, 0, 0, 0));
                // Armour regenerates (CreatureArmor): its rate is sent from the start.
                creature.Attributes.Add(Attributes.Armor, new ActorAttributes(Attributes.Armor, creatureStats.Armor, creatureStats.Armor, creatureStats.Armor, CreatureArmor.BaseRegen(creatureStats.Armor), CombatRegen.RegenPeriodSeconds));
                creature.Attributes.Add(Attributes.Speed, new ActorAttributes(Attributes.Speed, 1, 1, 1, 0, 0));
                creature.Attributes.Add(Attributes.Regen, new ActorAttributes(Attributes.Regen, 0, 0, 0, 0, 0));
            }
            else
            {
                creature.Attributes.Add(Attributes.Body, new ActorAttributes(Attributes.Body, 15, 15, 15, 5, 1000));
                creature.Attributes.Add(Attributes.Mind, new ActorAttributes(Attributes.Mind, 15, 15, 15, 5, 1000));
                creature.Attributes.Add(Attributes.Spirit, new ActorAttributes(Attributes.Spirit, 15, 15, 15, 5, 1000));
                creature.Attributes.Add(Attributes.Health, CreatureHealth.NewAttribute(100));
                creature.Attributes.Add(Attributes.Chi, new ActorAttributes(Attributes.Chi, 0, 0, 0, 0, 0));
                creature.Attributes.Add(Attributes.Power, new ActorAttributes(Attributes.Power, 0, 0, 0, 0, 0));
                creature.Attributes.Add(Attributes.Aware, new ActorAttributes(Attributes.Aware, 0, 0, 0, 0, 0));
                creature.Attributes.Add(Attributes.Armor, new ActorAttributes(Attributes.Armor, 100, 100, 100, CreatureArmor.BaseRegen(100), CombatRegen.RegenPeriodSeconds));
                creature.Attributes.Add(Attributes.Speed, new ActorAttributes(Attributes.Speed, 1, 1, 1, 0, 0));
                creature.Attributes.Add(Attributes.Regen, new ActorAttributes(Attributes.Regen, 0, 0, 0, 0, 0));
            }

            // Ambient wildlife (AmbientCreatures): NEUTRAL, one hit of health, no armour.
            AmbientCreatures.Apply(creature);

            BehaviorManager.StartWandering(creature, true);

            if (spawnPool != null)
                SpawnPoolManager.Instance.IncreaseAliveCreatureCount(spawnPool);

            return creature;
        }

        internal void CellUpdateLocation(MapChannel mapChannel, Creature creature, uint newLocX, uint newLocZ)
        {
            // get old and new cell matrix
            var oldCellMatrix = creature.Cells;
            var newCellMatrix = CellManager.Instance.CreateCellMatrix(mapChannel, newLocX, newLocZ);

            // get info about cell we need to update
            var needUpdate = new List<uint>();
            var needDelete = new List<uint>();

            CellManager.Instance.GetCellMatrixDiff(oldCellMatrix, newCellMatrix, out needUpdate, out needDelete);

            mapChannel.MapCellInfo.Cells[CellManager.Centre(oldCellMatrix)].CreatureList.Remove(creature);

            // remove creature for player that are not in visibility range anymore - unless it is
            // who one of their missions sends them to speak to, which their client keeps (MissionContacts)
            foreach (var cellSeed in needDelete)
                foreach (var client in mapChannel.MapCellInfo.Cells[cellSeed].ClientList)
                    if (!MissionContacts.Keep(client, creature) &&
                        (!MissionNpcVisibility.IsScoped(creature) || client.VisibleMissionNpcs.Remove(creature.EntityId)))
                        client.CallMethod(SysEntity.ClientMethodId, new DestroyPhysicalEntityPacket(creature.EntityId));

            // add creature to new cell
            mapChannel.MapCellInfo.Cells[CellManager.Centre(newCellMatrix)].CreatureList.Add(creature);

            // set new creature visibility
            creature.Cells = newCellMatrix;

            // notify clients about creature
            foreach (var cellSeed in needUpdate)
                foreach (var client in mapChannel.MapCellInfo.Cells[cellSeed].ClientList)
                    CreateCreatureOnClient(client, creature);
        }

        public void CreateCreatureOnClient(Client client, Creature creature)
        {
            if (creature == null || !MissionNpcVisibility.IsShownTo(client, creature))
                return;

            // Not shown to this player while a mission scene keeps it from them (HiddenCreatures).
            if (HiddenCreatures.IsHiddenFrom(creature, client))
                return;

            // One this client was given from afar is taken off it first: a second
            // CreatePhysicalEntity would be an update, and leave it without its overhead icon
            // (MissionContacts.Entering).
            MissionContacts.Entering(client, creature);
            if (MissionNpcVisibility.IsScoped(creature))
                client.VisibleMissionNpcs.Add(creature.EntityId);

            var entityData = new List<PythonPacket>
            {
                // PhysicalEntity
                new IsTargetablePacket(EntityClassManager.Instance.GetClassInfo(EntityManager.Instance.GetEntityClassId(creature.EntityId)).TargetFlag),
                new WorldLocationDescriptorPacket(creature.Position, creature.Rotation),
                // Ignoring collision volumes and walkable surfaces, as creatures always have: the
                // packet wrote 1 and 1 whatever it was given.
                // Its own tints, or none, chosen when it spawned (Creature.TintAtSpawn): the same to everyone.
                new BodyAttributesPacket(creature.Scale, creature.Hue, BodyAttributesPacket.Ignore, BodyAttributesPacket.Ignore, creature.Hue2),
                // Creature augmentation
                new CreatureInfoPacket(creature.NameId, false, CreatureFlagsOf(creature)),
                // Actor augmentation
                new ActorInfoPacket(creature),
                new AppearanceDataPacket(creature.AppearanceData),
                new LevelPacket(creature.Level),
                new AttributeInfoPacket(creature),
                // HOSTILE to an enemy of the player it belongs to (Pvp), its own category otherwise.
                new TargetCategoryPacket(client?.Player != null ? Pvp.CategoryFor(creature, client.Player) : creature.TargetCategory),
                new UpdateAttributesPacket(GameEffectManager.WithRegen(creature), 0),
                new IsRunningPacket(creature.IsRunning)
            };
            if (creature.State != CharacterState.Dead &&
                (creature.SpawnPool?.FollowOwnerCharacterId is > 0 &&
                 creature.SpawnPool?.FollowOwnerCharacterId == client.Player?.Id ||
                 creature.SpawnPool?.RouteEscortOwnerCharacterId is > 0 &&
                 creature.SpawnPool?.RouteEscortOwnerCharacterId == client.Player?.Id))
                entityData.Add(new UpdateEscortStatusPacket(true));

            // A clone's "Clone of %s" takes its master's name from here, and an NPC with no
            // creature name id (creature_actor_name) shows it as its whole name - which the
            // client's SetText only takes as unicode.
            if (creature.ActorName != null)
                entityData.Add(new ActorNamePacket(creature.ActorName, true));

            // What it is fighting: a turret's gun, a Stalker's or a Strider's comes round to it.
            if (Targets.Current(creature) is var target && target != 0)
                entityData.Add(new TargetIdPacket(target));

            client.CallMethod(SysEntity.ClientMethodId, new CreatePhysicalEntityPacket(creature.EntityId, creature.EntityClass, entityData));

            // NPC  & Vendor augmentation
            if (creature.Npc != null)
            {
                // npc.py's own NPC.__init__ leaves npcPackageId at None until Recv_NPCInfo sets
                // it - with nothing ever sending this packet, every NPC's client-side package id
                // stayed None forever, which is invisible until something builds a lookup keyed
                // on it (BuildObjectiveConversationText's (mission, objective, npcPackageId,
                // playerFlagId, convoType) tuple), and then surfaces as ID_ERR_MISSING_TRANSLATION
                // with "None" in the key even though the server-side binding is correct.
                client.CallMethod(creature.EntityId, new NPCInfoPacket(creature.Npc.NpcPackageId));
                NpcManager.Instance.UpdateConversationStatus(client, creature);
            }

            // give some weapon to creature's
            GiveWeapon(creature);

            // What is on it - a DoT, a mark, a minion's or a risen corpse's effect, a turret's
            // look - went out before this client was here.
            GameEffectManager.ShowEffectsTo(client, creature);

            // A turret or vehicle with a wreck: the effect that swaps its model, as the wreck
            // already when that is what it is now.
            AlternateMesh.ShowTo(client, creature);
        }

        internal Creature CreateScenarioCreature(
            SpawnPool spawnPool,
            uint creatureId,
            Vector3 position,
            double rotation)
        {
            if ((spawnPool?.IsGarrison == true && spawnPool.Suspended) || !ControlPoints.Instance.MaySpawnServicePool(spawnPool))
                return null;

            if (!LoadedCreatures.TryGetValue(creatureId, out var template) ||
                template == null)
                return null;

            if (!EntityClassManager.Instance.LoadedEntityClasses.TryGetValue(
                    template.EntityClass,
                    out var entityClass) ||
                entityClass == null ||
                entityClass.Augmentations == null ||
                !entityClass.Augmentations.Contains(AugmentationType.Creature))
                return null;

            var creature = (Creature)template.Clone();
            creature.SpawnPool = spawnPool;
            creature.State = CharacterState.Idle;
            creature.Name = entityClass.ClassName;
            creature.TintAtSpawn();
            EnsureScenarioAttributes(creature);
            AmbientCreatures.Apply(creature);
            SetLocation(creature, position, rotation, spawnPool?.MapContextId ?? creature.MapContextId);
            creature.Controller.CurrentAction = BehaviorManager.BehaviorActionWander;
            creature.Controller.ActionWander.State = BehaviorManager.WanderIdle;
            if (spawnPool != null)
                SpawnPoolManager.Instance.IncreaseAliveCreatureCount(spawnPool);
            return creature;
        }

        internal void SetScenarioInteractionEnabled(
            MapChannel mapChannel,
            Creature creature,
            bool enabled)
        {
            if (mapChannel == null || creature == null)
                return;

            creature.IsInteractable = enabled;
            if (creature.Npc == null)
                return;

            foreach (var client in mapChannel.ClientList
                         .Where(client => client?.Player?.MapChannel == mapChannel &&
                             client.State == ClientState.Ingame)
                         .ToArray())
                NpcManager.Instance.UpdateConversationStatus(client, creature);
        }

        private void EnsureScenarioAttributes(Creature creature)
        {
            if (creature.Attributes.Count != 0)
                return;

            // Assignment-owned actors use the same authored stats as public spawns. A
            // template's max_hp can predate stat migrations (Solis: 600 versus 4000).
            // Loaded with the catalog: no world query inside a scene's character transaction.
            // Synthetic templates or definitions without a stat row retain the fallback.
            _scenarioStats.TryGetValue(creature.DbId, out var stats);
            var body = stats?.Body ?? (int)Math.Max(15, creature.Level * 3);
            var mind = stats?.Mind ?? body;
            var spirit = stats?.Spirit ?? body;
            var health = stats?.Health ?? (int)Math.Max(100, creature.MaxHitPoints);
            var armor = stats?.Armor ?? 100;
            creature.Attributes.Add(Attributes.Body, new ActorAttributes(Attributes.Body, body, body, body, 5, 1000));
            creature.Attributes.Add(Attributes.Mind, new ActorAttributes(Attributes.Mind, mind, mind, mind, 5, 1000));
            creature.Attributes.Add(Attributes.Spirit, new ActorAttributes(Attributes.Spirit, spirit, spirit, spirit, 5, 1000));
            creature.Attributes.Add(Attributes.Health, CreatureHealth.NewAttribute(health));
            creature.Attributes.Add(Attributes.Chi, new ActorAttributes(Attributes.Chi, 0, 0, 0, 0, 0));
            creature.Attributes.Add(Attributes.Power, new ActorAttributes(Attributes.Power, 0, 0, 0, 0, 0));
            creature.Attributes.Add(Attributes.Aware, new ActorAttributes(Attributes.Aware, 0, 0, 0, 0, 0));
            creature.Attributes.Add(Attributes.Armor, new ActorAttributes(Attributes.Armor, armor, armor, armor,
                stats == null ? 5 : CreatureArmor.BaseRegen(armor), stats == null ? 1000 : CombatRegen.RegenPeriodSeconds));
            creature.Attributes.Add(Attributes.Speed, new ActorAttributes(Attributes.Speed, 1, 1, 1, 0, 0));
            creature.Attributes.Add(Attributes.Regen, new ActorAttributes(Attributes.Regen, 0, 0, 0, 0, 0));
        }


        /// <summary>Publish an edited creature template to future spawns after World DB commit.</summary>
        public void PublishCreatureEditor(Structures.World.CreatureEntry data,
            IReadOnlyList<Structures.World.CreatureAppearanceEntry> appearances,
            IReadOnlyDictionary<uint, Structures.World.CreatureActionEntry> actionDefinitions)
        {
            if (!LoadedCreatures.TryGetValue(data.Id, out var creature))
                return;

            var appearance = new Dictionary<EquipmentData, AppearanceData>();
            foreach (var row in appearances)
                appearance.Add((EquipmentData)row.SlotId, new AppearanceData
                {
                    SlotId = (EquipmentData)row.SlotId,
                    Class = row.ClassId,
                    Color = new Color(row.Color),
                    Hue2 = new Color(2139062144)
                });

            var actions = new List<CreatureAction>();
            foreach (var actionId in new[] { data.Action1, data.Action2, data.Action3, data.Action4,
                         data.Action5, data.Action6, data.Action7, data.Action8 })
                if (actionId != 0)
                    actions.Add(new CreatureAction(actionDefinitions[actionId]));

            creature.TargetCategory = TargetCategories.FromFaction(data.Faction);
            creature.Level = data.Level;
            creature.MaxHitPoints = data.MaxHitPoints;
            creature.NameId = data.NameId;
            creature.RunSpeed = data.RunSpeed;
            creature.WalkSpeed = data.WalkSpeed;
            EntityMovementRates.Apply(creature);
            creature.AppearanceData = appearance;
            creature.Actions = actions;
        }

        public void CreatureInit()
        {
            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var creatureList = unitOfWork.Creatures.Get();
            var creatureActions = unitOfWork.Creatures.GetCreatureActions();
            var scenarioStats = unitOfWork.Creatures.GetAllCreatureStats().ToDictionary(row => row.Id);

            // Every creature's look in one query, not one a creature: 1047 creature rows were
            // 1047 queries, 0.4 s of startup on SQLite and a round trip each on MySQL.
            var appearances = unitOfWork.Creatures.GetAllCreatureAppearances()
                .GroupBy(entry => entry.Id)
                .ToDictionary(group => group.Key, group => group.ToList());

            var vendorsList = unitOfWork.Creatures.GetVendors();
            var vendorItemList = unitOfWork.Creatures.GetVendorItems();
            var vendorPrices = new Dictionary<uint, int>();
            foreach (var entry in unitOfWork.Creatures.GetVendorPrices())
                vendorPrices[entry.Id] = entry.ItemPrice;
            var actorNames = new Dictionary<uint, string>();
            foreach (var entry in unitOfWork.Creatures.GetActorNames())
                actorNames[entry.Id] = entry.ActorName;
            var scales = new Dictionary<uint, double>();
            foreach (var entry in unitOfWork.Creatures.GetScales())
            {
                if (entry.Scale > 0 && double.IsFinite(entry.Scale))
                    scales[entry.Id] = entry.Scale;
                else
                    Logger.WriteLog(LogType.Error, $"creature_scale {entry.Id}: scale {entry.Scale} is no size; the model's own is used.");
            }
            var tints = new Dictionary<uint, (uint? Hue, uint? Hue2)>();
            foreach (var entry in unitOfWork.Creatures.GetTints())
                tints[entry.Id] = (entry.Hue, entry.Hue2);
            var greetings = new Dictionary<uint, Structures.World.NpcGreetingEntry>();
            foreach (var entry in unitOfWork.Creatures.GetNpcGreetings())
                greetings[entry.Id] = entry;

            // The battle cry package of each class and creature row that has one (Battlecries).
            var battlecries = Battlecries.Load(unitOfWork.Creatures.GetBattlecries());
            Logger.WriteLog(LogType.Initialize, $"Loaded {battlecries} creature battle cry packages");

            // The barks of each NPC that has any (NpcBarks).
            var barks = NpcBarks.Load(unitOfWork.Creatures.GetNpcBarks());
            Logger.WriteLog(LogType.Initialize, $"Loaded {barks} NPC barks");

            // An escort's human voice, once rolled, is kept for its creature row - written off
            // the map's thread, as the map goes on with it at once.
            var factory = _gameUnitOfWorkFactory;
            Battlecries.Keep = (creatureId, packageId) => System.Threading.Tasks.Task.Run(() =>
            {
                try
                {
                    using var keeping = factory.CreateWorld();
                    keeping.Creatures.SaveCreatureBattlecry(creatureId, (uint)packageId);
                }
                catch (Exception e)
                {
                    Logger.WriteLog(LogType.Error, $"The battle cry voice {packageId} of creature {creatureId} was not kept: {e.Message}");
                }
            });

            // Read into a table of its own, which takes the place of the old one only once every
            // row is in it: a reload that fails part way (.reloadcreatures) leaves the creatures
            // that were loaded before as they were, rather than an empty or half-filled table.
            var loaded = new Dictionary<uint, Creature>();

            foreach (var data in creatureList)
            {
                appearances.TryGetValue(data.Id, out var appearanceData);
                var tempAppearanceData = new Dictionary<EquipmentData, AppearanceData>();
                var augmentationsList = EntityClassManager.Instance.LoadedEntityClasses[(EntityClasses)data.ClassId].Augmentations;
                var actions = new List<CreatureAction>();
                Npc isNpc = null;
                var isVendor = false;
                var isAuctioneer = false;
                var isClanManager = IsClanMaster(data.NameId);

                foreach (var aug in augmentationsList)
                {
                    switch (aug)
                    {
                        case AugmentationType.Creature:
                            break;
                        case AugmentationType.NPC:
                            isNpc = new Npc();
                            break;
                        case AugmentationType.Vendor:
                            isVendor = true;
                            break;
                        case AugmentationType.Auctioneer:
                            isAuctioneer = true;
                            break;
                        case AugmentationType.Harvestable:
                            /* can be looted???
                             * ToDo
                             */
                            break;
                        default:
                            Logger.WriteLog(LogType.Error, $"Unsuported Augmentation {aug}");
                            break;
                    }
                }

                if (appearanceData != null && appearanceData.Count > 0)
                    foreach (var t in appearanceData)
                        tempAppearanceData.Add((EquipmentData)t.SlotId, new AppearanceData { SlotId = (EquipmentData)t.SlotId, Class = t.ClassId, Color = new Color(t.Color), Hue2 = new Color(2139062144) });

                var creature = new Creature(data)
                {
                    AppearanceData = tempAppearanceData,
                };

                // An NPC named by the server rather than by the client's creaturenamelanguage.
                if (actorNames.TryGetValue(data.Id, out var actorName) && !string.IsNullOrWhiteSpace(actorName))
                    creature.ActorName = actorName;

                // A body bigger or smaller than its class's model (creature_scale; BodyAttributes).
                if (scales.TryGetValue(data.Id, out var scale))
                    creature.Scale = scale;

                // Its retail body tints, or none (creature_tint; Creature.TintAtSpawn).
                if (tints.TryGetValue(data.Id, out var tint))
                    creature.RowTint = tint;

                // load Creature Actions
                if (data.Action1 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action1]));
                if (data.Action2 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action2]));
                if (data.Action3 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action3]));
                if (data.Action4 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action4]));
                if (data.Action5 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action5]));
                if (data.Action6 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action6]));
                if (data.Action7 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action7]));
                if (data.Action8 != 0)
                    creature.Actions.Add(new CreatureAction(creatureActions[data.Action8]));

                if (isNpc != null)
                    creature.Npc = isNpc;

                // The line it greets a player with, if it has one of its own (NpcGreetings).
                if (isNpc != null && greetings.TryGetValue(data.Id, out var greeting) && NpcGreetings.IsLine(greeting.GreetingId))
                {
                    isNpc.GreetingId = greeting.GreetingId;
                    isNpc.GreetingImportant = greeting.Important;
                }

                if (isAuctioneer)
                    creature.Npc.NpcIsAuctioneer = true;

                if (isNpc != null && ClassTrainers.Trains(data.Id))
                    creature.Npc.NpcIsTrainer = true;

                if (isClanManager)
                    creature.Npc.NpcIsClanMaster = true;

                if (isVendor)
                {
                    // Load vendorPackageId
                    foreach (var vendor in vendorsList)
                        if (vendor.Id == data.Id)
                        {
                            creature.Npc.Vendor = new Vendor(vendor.PackageId);

                            if (vendorPrices.TryGetValue(data.Id, out var itemPrice))
                            {
                                if (itemPrice >= 0)
                                    creature.Npc.Vendor.ItemPrice = itemPrice;
                                else
                                    Logger.WriteLog(LogType.Error, $"vendor_price for vendor {data.Id} is {itemPrice}; its stock sells at buy_price.");
                            }

                            break;
                        }

                    // Load vendorItems
                    foreach (var vendorItem in vendorItemList)
                        if (vendorItem.Id == data.Id)
                            creature.Npc.Vendor.VendorItems.Add(vendorItem.ItemTemplateId);
                }

                // add mission data to npc's
                foreach (var entry in MissionApplication.Instance.LoadedMissions)
                {
                    var mission = entry.Value;

                    if (mission.MissionGiver == data.Id || mission.MissionReciver == data.Id)
                    {
                        if (creature.Npc.NpcMissionIds != null)
                        {
                            creature.Npc.NpcMissionIds.Add(mission.MissionId);
                        }
                        else
                        {
                            creature.Npc.NpcMissionIds = new List<uint>
                                {
                                    mission.MissionId
                                };
                        }
                    }
                }
                loaded.Add(creature.DbId, creature);
            }

            var npcPackages = unitOfWork.NpcPackages.Get();
            foreach (var package in npcPackages)
            {
                if (loaded.TryGetValue(package.Id, out var packaged))
                {
                    foreach (var aug in EntityClassManager.Instance.LoadedEntityClasses[packaged.EntityClass].Augmentations)
                    {
                        if (aug == AugmentationType.NPC)
                        {
                            packaged.Npc.NpcPackageId = package.PackageId;
                            break;
                        }
                    }
                }
                else
                {
                    Logger.WriteLog(LogType.Error, $"LoadNPCPackages: unknown creatureDbId = {package.Id}");

                    MapErrorManager.Instance.Record(
                        $"NPC package {package.PackageId} names creature {package.Id}, which is not in the database.");
                }
            }

            _scenarioStats = scenarioStats;
            LoadedCreatures = loaded;
        }

        /// <summary>
        /// Checks that every creature_action row names an attack the client can actually draw.
        ///
        /// A row states its attack as an (action, argument) pair, and that pair is what the client
        /// resolves to decide the animation, the FX families and the timings. A pair the client has
        /// no row for does not fail: client/actions/__init__.py logs to its own console and hands
        /// back a default ActorActionInfo - no windup animation, no FX - so the attack still lands
        /// its damage and draws nothing whatsoever. Eight of the forty-four shipped rows were in
        /// that state, and the only way to find out was to stand in front of one and notice that a
        /// creature hitting you was doing it in silence.
        ///
        /// The client's own table of valid pairs is already in the database as action_level, which
        /// is what AbilityManager loads, so the check is a single lookup per row. That is also why
        /// this runs from Server after AbilityInit rather than from CreatureInit: the table it
        /// checks against does not exist yet at the point the creatures are read.
        ///
        /// Reported once per row rather than once per creature - one bad row is usually shared by
        /// a whole family - and server-wide, because a creature is not tied to a map until it is
        /// spawned and MapErrorManager shows server-wide entries on every map anyway.
        /// </summary>
        public void ValidateActions()
        {
            var seen = new HashSet<uint>();
            var bad = 0;

            foreach (var creature in LoadedCreatures.Values)
            {
                foreach (var action in creature.Actions)
                {
                    if (!seen.Add(action.Id))
                        continue;

                    if (AbilityManager.Instance.TryGetLevel(action.ActionId, action.ActionArgId, out _))
                        continue;

                    bad++;

                    Logger.WriteLog(LogType.Error,
                        $"creature_action {action.Id} ({action.Description}) performs {(uint)action.ActionId}/{action.ActionArgId}, " +
                        "which the client has no action data for: it will deal its damage and draw nothing.");

                    MapErrorManager.Instance.Record(
                        $"creature_action {action.Id} ({action.Description}) names {(uint)action.ActionId}/{action.ActionArgId}, which the client cannot draw.");
                }
            }

            Logger.WriteLog(LogType.Initialize,
                $"CreatureActions = {seen.Count}, undrawable = {bad}");
        }

        public void CellDiscardCreaturesToClient(Client client, List<Creature> discardCreatures)
        {
            foreach (var creature in discardCreatures)
                if (!MissionNpcVisibility.IsScoped(creature) || client.VisibleMissionNpcs.Remove(creature.EntityId))
                    client.CallMethod(SysEntity.ClientMethodId, new DestroyPhysicalEntityPacket(creature.EntityId));
        }

        public void SetLocation(Creature creature, Vector3 position, double orientation, uint mapContextId)
        {
            // set spawnlocation
            creature.Position = position;
            creature.Rotation = orientation;
            creature.MapContextId = mapContextId;
            // set home location
            creature.HomePos.Position = position;
            creature.HomePos.MapContextid = mapContextId;
            //allocate pathnodes
            //creature->pathnodes = (baseBehavior_baseNode*)malloc(sizeof(baseBehavior_baseNode));
            //memset(creature->pathnodes, 0x00, sizeof(baseBehavior_baseNode));
            //creature->lastattack = GetTickCount();
            //creature->lastresttime = GetTickCount();
        }

        /// <summary>
        /// Whether an NPC of this name keeps the clan window: the generic "Clan Master" (8838) or
        /// one of the client's eight Clan Registrars (8993-9000: Ferris, Faris, Orsen,
        /// Saint-Pierre, Kolchak, Levin, Yonkers, Danvers). Nothing else in the world data marks
        /// one; the name is what says it.
        /// </summary>
        public static bool IsClanMaster(uint nameId) => nameId == 8838 || (nameId >= 8993 && nameId <= 9000);

        public void UpdateCreatureAppearance(Creature creature)
        {
            var mapChannel = creature?.RuntimeMapChannel;
            if (mapChannel == null)
                return;
            CellManager.Instance.CellCallMethod(mapChannel, creature, new AppearanceDataPacket(creature.AppearanceData));
        }

        /// <summary>
        /// .creatureappearance: one slot of a creature's look, a class (0 keeps the one there) and
        /// a colour. A creature's look is its kind's: the creatures of one creature row share the
        /// loaded creature's AppearanceData (Creature(Creature)), so every one of them takes it,
        /// and every one in the world is shown it; the row's creature_appearance is saved for the
        /// next load. A creature of no row - a summons, a scenario's own - changes for now only.
        /// </summary>
        /// <returns>Whether it was saved.</returns>
        internal bool CreateOrUpdateAppearance(Creature creature, AppearanceData appearanceData)
        {
            var looks = new List<Dictionary<EquipmentData, AppearanceData>> { creature.AppearanceData };

            if (creature.DbId != 0 && LoadedCreatures.TryGetValue(creature.DbId, out var loaded) &&
                loaded?.AppearanceData != null && !ReferenceEquals(loaded.AppearanceData, creature.AppearanceData))
                looks.Add(loaded.AppearanceData);

            foreach (var look in looks)
            {
                if (!look.TryGetValue(appearanceData.SlotId, out var slot))
                    look[appearanceData.SlotId] = slot = new AppearanceData { SlotId = appearanceData.SlotId, Hue2 = appearanceData.Hue2 };

                slot.Color = appearanceData.Color;

                if (appearanceData.Class > 0)
                    slot.Class = appearanceData.Class;
            }

            // Everyone who can see one of its kind is shown the new look.
            foreach (var shown in EntityManager.Instance.Creatures.Values.Where(other =>
                         ReferenceEquals(other, creature) || creature.DbId != 0 && other.DbId == creature.DbId).ToList())
                UpdateCreatureAppearance(shown);

            if (creature.DbId == 0)
                return false;

            using var unitOfWork = _gameUnitOfWorkFactory.CreateWorld();
            var saved = creature.AppearanceData[appearanceData.SlotId];

            unitOfWork.Creatures.CreateOrUpdateAppearance(creature.DbId, (uint)appearanceData.SlotId, saved.Class, saved.Color.Hue);
            return true;
        }
    }
}
