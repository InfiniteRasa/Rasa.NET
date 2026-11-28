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
    using Rasa.Missions.Scenes;
    using Structures;
    using Structures.World;

    using C = Services.Preloader.ConscriptionFacilityContent;

    /// <summary>
    /// What the Bane Conscription Facility (1988) does that its rows do not, in each copy of it - a
    /// squad's instance, or the map's own channel - for the missions ConscriptionFacilityContent
    /// authors, as the design document and the wiki tell it:
    ///
    ///  - Raid the Conscription Facility: a Bane force field across the research HQ's front door,
    ///    sealed against shots. A member on its first objective is handed a Detonator (an ordinary
    ///    one: the bomb takes it), once in the copy; set in the bomb before the door, gone off, the
    ///    field is down for good, for everyone on it. The terminal by Sentient Conditioning's remote
    ///    terminal is an object conversation (package 1929).
    ///  - Blast the Biolab: the Bane teleporter in the service room under Sentient Conditioning is
    ///    switched on by a member whose objective it is and who holds <see cref="C.BioWanted"/> bio
    ///    material and <see cref="C.PartsWanted"/> machine parts: Slocombe beams in beside it. A
    ///    member on the last objective is handed a Detonator once in the copy; set in the bomb in
    ///    the Atta Laboratory, gone off, the laboratory's canisters are down for good.
    ///  - Into the Lion's Den: a member on it reaching the Atta Observatory (<see cref="InArena"/>)
    ///    starts the show. Lt. Humphries in the pit with four Enraged Atta loosed from its doors;
    ///    Lukaz and five Brann prisoners in its west corridor under a Thrax Test Supervisor and two
    ///    soldiers. Those against a group all dead, it is saved; <see cref="ShowMs"/> after the start
    ///    one not saved is lost, taken away. Saved, each stands to be heard; Lukaz heard, three of
    ///    his men follow that member and fight for them, and go back to standing when they leave.
    ///  - What Makes Them Tick: the queen's voice at the Atta Laboratory's queen, once she has been
    ///    seen alive in the copy and is dead, gives her DNA (package 1937).
    ///  - Save the Queen: a member on it coming into Information Extraction (<see cref="InHall"/>)
    ///    brings Enslaver Xahn onto its middle. While he lives, every <see cref="CageEveryMs"/> he
    ///    puts one of two or more members there in a free cell, its door shut, for
    ///    <see cref="CageHoldMs"/> or until another opens it; and every <see cref="EggHitEveryMs"/>
    ///    he strikes the queen's egg for a tenth of it when no member is free within
    ///    <see cref="EggGuardRadius"/> of it. The egg broken fails the objective for everyone on it,
    ///    Xahn withdraws, and the egg is whole again <see cref="ResetMs"/> later. Xahn dead, the
    ///    cells open and the queen is lowered to be heard (package 1937); her device used by a
    ///    member whose objective it is, her suffering is ended and the egg can be secured.
    /// What the copy has done goes to every member whose mission waits on it. Kept by the copy and
    /// not saved; a member's mission carries what they have done into a copy made again.
    /// </summary>
    public static class ConscriptionFacility
    {
        public const int UseWindupMs = 2_000;
        public const int FieldHealth = 5_000;
        public const float ArenaReach = 15f;
        public const long ShowMs = 180_000;
        public const int Followers = 3;
        public const float FollowerAggroRange = 20f;
        public const float EggGuardRadius = 8f;
        public const long EggHitEveryMs = 6_000;
        public const int EggHits = 10;
        public const long CageEveryMs = 30_000, CageHoldMs = 20_000;
        public const long ResetMs = 60_000;
        public const long RetryMs = 10_000;

        /// <summary>The queen's device: raised, lowered to be heard, and her death (OjasaHive's states).</summary>
        public const UseObjectState DeviceRaised = UseObjectState.ThreeStateSwithState0;
        public const UseObjectState DeviceLowered = UseObjectState.ThreeStateSwithState1;
        public const UseObjectState DeviceDead = UseObjectState.ThreeStateSwithState2;

        public enum Kind { Teleporter, Device, CellDoor }

        internal sealed class Usable
        {
            public Kind Kind;
            public int Index;
            public DynamicObject Object;
        }

        public enum Outcome { Pending, Saved, Lost }

        public enum Show { Waiting, Running, Over }

        public enum Fight { Idle, Fighting, Won, Released }

        internal sealed class Captive
        {
            public ulong Player;
            public long Until;
        }

        internal sealed class State
        {
            public bool Set;
            public readonly List<Usable> Usables = new();

            public ForceFields.Field Field;
            public PlacedUsables.Live FieldBomb;
            public bool FieldDown;
            public DynamicObject Terminal;

            public bool TeleporterOn;
            public Creature Slocombe;
            public PlacedUsables.Live LabBomb;
            public readonly List<PlacedDestructibles.Live> Canisters = new();
            public bool LabDestroyed;

            public DynamicObject Sample;
            public bool QueenSeenAlive;

            public Show Show;
            public long ShowFrom;
            public Creature Humphries, Lukaz;
            public readonly List<Creature> Brann = new();
            public readonly List<Creature> PitAtta = new();
            public readonly List<Creature> Guards = new();
            public Outcome HumphriesOutcome, BrannOutcome;
            public ulong FollowersOf;
            public readonly List<Creature> Following = new();

            public Fight Fight;
            public Creature Enslaver;
            public PlacedDestructibles.Live Egg;
            public DynamicObject Device, QueenVoice, EggVoice;
            public readonly DynamicObject[] Doors = new DynamicObject[C.Cells.Length];
            public readonly Captive[] Captives = new Captive[C.Cells.Length];
            public long NextCageAt, NextEggHitAt, LostAt;
            public bool EggWarned;

            /// <summary>Events and items already given, by player, assignment and event: once; an event that changed nothing is tried again later.</summary>
            public readonly Dictionary<string, long> Given = new();
        }

        private static readonly ConditionalWeakTable<MapChannel, State> States = new();

        /// <summary>The clock; a test's to replace.</summary>
        public static Func<long> Now { get; set; } = () => Environment.TickCount64;

        /// <summary>A random number from the first to the second, both in; a test's to replace.</summary>
        public static Func<long, long, long> Roll { get; set; } = (min, max) => Random.Shared.NextInt64(min, max + 1);

        public static bool IsFacility(MapChannel map) => map?.MapInfo?.MapContextId == C.Facility;

        internal static State StateOf(MapChannel map) => IsFacility(map) ? States.GetValue(map, _ => new State()) : null;

        /// <summary>From the map channel worker.</summary>
        public static void Worker(MapChannel map)
        {
            var state = StateOf(map);

            if (state == null)
                return;

            var now = Now();

            if (!state.Set)
                SetUp(map, state);

            ProtectAfs(map, state);

            var members = Members(map);

            FrontDoor(map, state, members);
            Supply(state, members);
            Teleporter(map, state, members);
            Laboratory(map, state, members);
            Sample(map, state);
            Arena(map, state, members, now);
            Follow(map, state, members);
            Extraction(map, state, members, now);

            foreach (var client in members)
                Tell(state, client, now);

            KeepDown(state);
        }

        #region Set up

        private static void SetUp(MapChannel map, State state)
        {
            state.Set = true;

            state.Field = ForceFields.Place(map, ForceFields.ClassOf("humgate"), ForceFields.Side.B, C.FrontDoor, C.FrontDoorYaw, FieldHealth);
            state.Field.Sealed = true;
            state.FieldBomb = Bomb(map, C.FieldBombAt, "Bane Conscription Facility: the bomb at the HQ's front door");

            state.Terminal = Place(map, "conscription:terminal", C.KeyboardClass, Ground(map, C.Terminal), 0, UseObjectState.TsState0,
                obj => obj.MissionConversation = new SceneObjectConversation(C.Raid, C.HackTerminal, C.TerminalPackage, C.HackTerminal));

            Add(state, Kind.Teleporter, 0, Place(map, "conscription:bane-teleporter", C.TeleporterClass, Ground(map, C.BaneTeleporter), 1.5707964,
                UseObjectState.TsState0));

            state.LabBomb = Bomb(map, C.LabBombAt, "Bane Conscription Facility: the bomb in the Atta Laboratory");

            foreach (var spot in C.Canisters)
                if (PlacedDestructibles.PutDown(map, (EntityClasses)C.CanisterClass, Ground(map, spot), 0, C.CanisterHitPoints) is { } canister)
                    state.Canisters.Add(canister);

            state.Sample = Place(map, "conscription:queen-sample", C.QueenVoiceClass, Ground(map, C.AttaQueenAt), 0, UseObjectState.TsState0,
                obj => obj.MissionConversation = new SceneObjectConversation(C.WhatMakesThemTick, C.KillAttaQueen, C.QueenPackage, C.KillAttaQueen));
            SetEnabled(map, state.Sample, false);

            state.Device = Place(map, "conscription:queen-device", C.QueenDeviceClass, C.QueenDeviceModel, Math.PI, DeviceRaised);
            Add(state, Kind.Device, 0, state.Device);
            state.QueenVoice = Place(map, "conscription:queen-voice", C.QueenVoiceClass, Ground(map, C.QueenVoice), Math.PI, UseObjectState.TsState0,
                obj => obj.MissionConversation = new SceneObjectConversation(C.SaveTheQueen, C.InteractQueen, C.QueenPackage, C.InteractQueen));
            SetEnabled(map, state.QueenVoice, false);
            state.EggVoice = Place(map, "conscription:egg-voice", C.QueenVoiceClass, Ground(map, C.EggAt), Math.PI, UseObjectState.TsState0,
                obj => obj.MissionConversation = new SceneObjectConversation(C.SaveTheQueen, C.SecureEgg, C.QueenPackage, C.SecureEgg));
            SetEnabled(map, state.EggVoice, false);

            state.Egg = PlacedDestructibles.PutDown(map, (EntityClasses)C.EggClass, Ground(map, C.EggAt), 0, C.EggHitPoints);

            for (var i = 0; i < C.Cells.Length; i++)
            {
                state.Doors[i] = Place(map, $"conscription:cell-{i}", C.CellDoorClass, C.Cells[i].At, C.Cells[i].Yaw, UseObjectState.DoorStateOpen);
                Add(state, Kind.CellDoor, i, state.Doors[i]);
            }

            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the front field, {state.Usables.Count} usables, " +
                $"{state.Canisters.Count} canisters and the egg ({(state.Egg != null ? "down" : "missing")}) put down.");
        }

        private static void Add(State state, Kind kind, int index, DynamicObject obj) =>
            state.Usables.Add(new Usable { Kind = kind, Index = index, Object = obj });

        /// <summary>A usable of the copy, made as <paramref name="init"/> has it before anyone is shown it.</summary>
        private static DynamicObject Place(MapChannel map, string key, uint classId, Vector3 position, double rotation, UseObjectState initial,
            Action<DynamicObject> init = null)
        {
            var existing = map.DynamicObjects.FirstOrDefault(obj => obj.ScenarioKey == key);

            if (existing != null)
                return existing;

            var obj = DynamicObjectManager.Instance.CreateScenarioDynamicObject(map, (EntityClasses)classId, position, rotation, key, true, UseWindupMs);
            obj.StateId = initial;
            init?.Invoke(obj);
            map.DynamicObjects.Add(obj);
            CellManager.Instance.AddToWorld(map, obj);
            obj.IsInWorld = true;
            return obj;
        }

        /// <summary>A bomb set with a Detonator, its blast only the field's or the laboratory's.</summary>
        private static PlacedUsables.Live Bomb(MapChannel map, Vector3 at, string comment)
        {
            var ground = Ground(map, at);
            var bomb = PlacedUsables.PutDown(map, new WorldUsableEntry
            {
                ClassId = C.BombClass,
                PosX = ground.X,
                PosY = ground.Y,
                PosZ = ground.Z,
                Usable = 1,
                ItemClassId = C.DetonatorClass,
                ItemCount = 1,
                DamageMin = 1,
                DamageMax = 1,
                Radius = 1,
                Comment = comment
            }, out var why);

            if (bomb == null)
                Logger.WriteLog(LogType.Error, $"Bane Conscription Facility {map.InstanceId}: no bomb at {at}: {why}.");

            return bomb;
        }

        /// <summary>What is destroyed stays so: the canisters, and the egg until the Enslaver's fight is set again.</summary>
        private static void KeepDown(State state)
        {
            foreach (var canister in state.Canisters)
                if (canister.IsDown && canister.RespawnAt != long.MaxValue)
                    canister.RespawnAt = long.MaxValue;

            if (state.Egg is { IsDown: true } egg && egg.RespawnAt != long.MaxValue)
                egg.RespawnAt = long.MaxValue;
        }

        #endregion

        #region Use

        /// <summary>Whether a finished use is of one of the copy's usables (ActorActionManager.PerformRecovery).</summary>
        public static bool IsUseOf(MapChannel map, ActionData action) =>
            action != null && StateOf(map) is { } state && state.Usables.Any(usable => usable.Object.EntityId == action.SourceId);

        /// <summary>
        /// A use about to start (DynamicObjectManager.RequestUseObjectPacket): the message it is
        /// refused with, or null. The teleporter is for a member whose objective it is, with the
        /// materials, once; the queen's device for a member ending her suffering, with her lowered; a
        /// cell's door for anyone outside it while someone is in it.
        /// </summary>
        public static PlayerMessage? Refusal(Client client, DynamicObject obj)
        {
            var state = StateOf(client?.Player?.MapChannel);
            var usable = UsableOf(state, obj);

            if (usable == null)
                return null;

            var player = client.Player;

            return usable.Kind switch
            {
                Kind.Teleporter when state.TeleporterOn || !Wants(player, C.BlastTheBiolab, C.Teleporter) => PlayerMessage.PmUseObjectNotUsable,
                Kind.Teleporter when Held(client, C.BioClass) < C.BioWanted || Held(client, C.PartsClass) < C.PartsWanted => PlayerMessage.PmMissingReqItem,
                Kind.Device when state.Fight != Fight.Won || !Wants(player, C.SaveTheQueen, C.EndSuffering) => PlayerMessage.PmUseObjectNotUsable,
                Kind.CellDoor when state.Captives[usable.Index] is not { } captive || captive.Player == player.EntityId => PlayerMessage.PmUseObjectNotUsable,
                _ => null
            };
        }

        /// <summary>A finished use of one of the copy's usables: what it does.</summary>
        public static void UseRecovery(MapChannel map, ActionData action)
        {
            var state = StateOf(map);
            var usable = state?.Usables.FirstOrDefault(entry => entry.Object.EntityId == action.SourceId);

            if (usable == null)
                return;

            var obj = usable.Object;
            var client = obj.TriggeredByPlayers.FirstOrDefault(c => c.Player == action.Actor);

            if (client == null)
                return;

            obj.TriggeredByPlayers.Remove(client);

            if (action.IsInrerrupted || Refusal(client, obj) != null)
                return;

            if (!MapInstanceScope.Share(map, client.Player, obj) ||
                Vector3.Distance(client.Player.Position, obj.Position) > DynamicObjectManager.MaxUseDistance + (usable.Kind == Kind.Device ? C.QueenDeviceSunk : 0f))
            {
                Logger.WriteLog(LogType.Security, $"{client.Player.FamilyName} was no longer at object {obj.EntityId} when the use finished; nothing done.");
                return;
            }

            switch (usable.Kind)
            {
                case Kind.Teleporter:
                    SwitchOn(map, state, usable, client);
                    break;
                case Kind.Device:
                    EndSuffering(map, state, client);
                    break;
                case Kind.CellDoor:
                    Open(map, state, usable.Index, client.Player.EntityId);
                    CommunicatorManager.Instance.SystemMessage(client, "The cell door slides open.");
                    break;
            }
        }

        private static Usable UsableOf(State state, DynamicObject obj) =>
            state == null || obj == null ? null : state.Usables.FirstOrDefault(usable => ReferenceEquals(usable.Object, obj));

        private static void SetState(MapChannel map, DynamicObject obj, UseObjectState next, ulong actor)
        {
            if (obj == null || obj.StateId == next)
                return;

            obj.StateId = next;
            CellManager.Instance.CellCallMethod(map, obj, new Packets.MapChannel.Server.UsePacket(actor, next, 0));
        }

        private static void SetEnabled(MapChannel map, DynamicObject obj, bool enabled)
        {
            if (obj == null || obj.IsEnabled == enabled)
                return;

            DynamicObjectManager.Instance.SetScenarioInteractionEnabled(map, obj, enabled);
        }

        #endregion

        #region Raid the Conscription Facility and Blast the Biolab

        private static uint Detonators(Client client) =>
            InventoryManager.Instance.CountItemsByClass(client, (EntityClasses)C.DetonatorClass);

        private static uint Held(Client client, uint classId) =>
            InventoryManager.Instance.CountItemsByClass(client, (EntityClasses)classId, includeMissionItems: true);

        /// <summary>A Detonator to a member on the field's or the laboratory's objective, once for the assignment in the copy.</summary>
        private static void Supply(State state, List<Client> members)
        {
            foreach (var client in members)
                foreach (var (missionId, objectiveId, from) in new[]
                         {
                             (C.Raid, C.BombField, "Capt. Peacock hands you a Detonator: \"That field won't stand up to this.\""),
                             (C.BlastTheBiolab, C.BlastLab, "Slocombe hands you his bomb: \"Set it in the Atta Laboratory, and run.\"")
                         })
                {
                    var player = client.Player;

                    if (!Wants(player, missionId, objectiveId) || Detonators(client) > 0 || !player.Missions.TryGetValue(missionId, out var log))
                        continue;

                    var key = $"{player.Id}:{log.AssignmentId}:{missionId}:detonator";

                    if (state.Given.ContainsKey(key))
                        continue;

                    var item = ItemManager.Instance.CreateFromTemplateId(C.DetonatorTemplate, 1);

                    if (item == null || InventoryManager.Instance.GrantItemToInventory(client, item) == null)
                    {
                        Logger.WriteLog(LogType.Error, $"Bane Conscription Facility: a Detonator could not go to {player.FamilyName}.");
                        continue;
                    }

                    state.Given[key] = long.MaxValue;
                    CommunicatorManager.Instance.SystemMessage(client, from);
                }
        }

        /// <summary>The front door's bomb gone off takes the field down; so does a member who has done it in a copy before.</summary>
        private static void FrontDoor(MapChannel map, State state, List<Client> members)
        {
            if (state.FieldDown)
                return;

            var blown = state.FieldBomb?.State == UseObjectState.BombStateDetonated;

            if (!blown && !members.Any(client => Done(client.Player, C.Raid, C.BombField) || Done(client.Player, C.Raid)))
                return;

            state.FieldDown = true;

            if (state.Field is { IsDestroyed: false } field)
                ForceFields.Damage(field, field.Health, 0);

            if (state.FieldBomb?.Object is { } bomb)
                DynamicObjectManager.Instance.SetEnabled(bomb, false);

            if (blown)
                foreach (var member in members.Where(member => Vector3.Distance(member.Player.Position, C.FrontDoor) <= 60f))
                    CommunicatorManager.Instance.SystemMessage(member, "The blast tears the force field across the HQ's door apart.");

            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the front field is down.");
        }

        /// <summary>Whether the copy's front field is down, for a test.</summary>
        public static bool FieldDown(MapChannel map) => StateOf(map)?.FieldDown == true;

        public static ForceFields.Field FieldOf(MapChannel map) => StateOf(map)?.Field;

        public static PlacedUsables.Live FieldBombOf(MapChannel map) => StateOf(map)?.FieldBomb;

        public static PlacedUsables.Live LabBombOf(MapChannel map) => StateOf(map)?.LabBomb;

        public static IReadOnlyList<PlacedDestructibles.Live> CanistersOf(MapChannel map) =>
            StateOf(map)?.Canisters ?? new List<PlacedDestructibles.Live>();

        private static void SwitchOn(MapChannel map, State state, Usable usable, Client client)
        {
            state.TeleporterOn = true;
            SetState(map, usable.Object, UseObjectState.TsState1, client.Player.EntityId);
            SetEnabled(map, usable.Object, false);
            EnsureSlocombe(map, state);
            CommunicatorManager.Instance.SystemMessage(client, "The Bane teleporter whines to life, and Slocombe steps out of it.");
            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: {client.Player.FamilyName} switches the Bane teleporter on.");
        }

        private static void EnsureSlocombe(MapChannel map, State state)
        {
            if (!Alive(state.Slocombe))
                state.Slocombe = Spawn(map, C.Slocombe, C.SlocombeAt, 0f, C.BaneTeleporter, immune: true);
        }

        /// <summary>A member with the teleporter on in a copy before has it on in this one, Slocombe by it.</summary>
        private static void Teleporter(MapChannel map, State state, List<Client> members)
        {
            if (!state.TeleporterOn && members.Any(client => Done(client.Player, C.BlastTheBiolab, C.Teleporter)))
            {
                state.TeleporterOn = true;

                if (state.Usables.FirstOrDefault(usable => usable.Kind == Kind.Teleporter)?.Object is { } teleporter)
                {
                    SetState(map, teleporter, UseObjectState.TsState1, 0);
                    SetEnabled(map, teleporter, false);
                }
            }

            if (state.TeleporterOn)
                EnsureSlocombe(map, state);
        }

        public static bool TeleporterOn(MapChannel map) => StateOf(map)?.TeleporterOn == true;

        public static Creature SlocombeOf(MapChannel map) => StateOf(map)?.Slocombe is { } slocombe && Alive(slocombe) ? slocombe : null;

        /// <summary>The laboratory's bomb gone off takes its canisters down; so does a member who has done it in a copy before.</summary>
        private static void Laboratory(MapChannel map, State state, List<Client> members)
        {
            if (state.LabDestroyed)
                return;

            var blown = state.LabBomb?.State == UseObjectState.BombStateDetonated;

            if (!blown && !members.Any(client => Done(client.Player, C.BlastTheBiolab, C.BlastLab) || Done(client.Player, C.BlastTheBiolab)))
                return;

            state.LabDestroyed = true;
            var by = blown && EntityManager.Instance.Players.TryGetValue(state.LabBomb.ArmedBy, out var player) ? player : null;

            foreach (var canister in state.Canisters)
                PlacedDestructibles.Destroy(canister, by);

            if (state.LabBomb?.Object is { } bomb)
                DynamicObjectManager.Instance.SetEnabled(bomb, false);

            if (blown)
                foreach (var member in members.Where(member => Vector3.Distance(member.Player.Position, C.Laboratory) <= 80f))
                    CommunicatorManager.Instance.SystemMessage(member, "The Atta Laboratory's canisters burst one after another. The biolab is finished.");

            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the Atta Laboratory is destroyed.");
        }

        public static bool LabDestroyed(MapChannel map) => StateOf(map)?.LabDestroyed == true;

        #endregion

        #region What Makes Them Tick

        /// <summary>The queen's DNA from her body: her voice at it while she is dead, having lived in the copy.</summary>
        private static void Sample(MapChannel map, State state)
        {
            var alive = Creatures(map).Any(creature => creature.DbId == C.AttaQueen);

            if (alive)
                state.QueenSeenAlive = true;

            SetEnabled(map, state.Sample, state.QueenSeenAlive && !alive);
        }

        public static DynamicObject SampleOf(MapChannel map) => StateOf(map)?.Sample;

        #endregion

        #region Into the Lion's Den

        /// <summary>The Atta Observatory: the end of its walkway, its pit and its ring, and its west corridor.</summary>
        public static bool InArena(Vector3 at) =>
            Vector3.Distance(at, C.ArenaMark) <= ArenaReach ||
            Flat(at, C.PitCenter) <= 30f && at.Y >= C.PitCenter.Y - 3f && at.Y <= C.PitCenter.Y + 28f ||
            Flat(at, C.BrannCorridor) <= 20f && Math.Abs(at.Y - C.BrannCorridor.Y) <= 6f;

        private static bool AwaitsShow(Manifestation player) =>
            Wants(player, C.LionsDen, C.GetToArena) || Wants(player, C.LionsDen, C.HelpHumphries) || Wants(player, C.LionsDen, C.HelpBrann) ||
            Wants(player, C.LionsDen, C.SpeakHumphries) || Wants(player, C.LionsDen, C.SpeakLukaz);

        private static void Arena(MapChannel map, State state, List<Client> members, long now)
        {
            if (state.Show == Show.Waiting)
            {
                if (members.Any(client => AwaitsShow(client.Player) && InArena(client.Player.Position)))
                    StartShow(map, state, members, now);

                return;
            }

            if (state.Show != Show.Running)
                return;

            state.PitAtta.RemoveAll(creature => !Alive(creature));
            state.Guards.RemoveAll(creature => !Alive(creature));

            if (state.HumphriesOutcome == Outcome.Pending && state.PitAtta.Count == 0)
            {
                state.HumphriesOutcome = Outcome.Saved;
                Say(members, C.PitCenter, 60f, "Lt. Humphries lowers his fists, the last of the Atta dead at his feet.");
            }

            if (state.BrannOutcome == Outcome.Pending && state.Guards.Count == 0)
            {
                state.BrannOutcome = Outcome.Saved;
                Say(members, C.BrannCorridor, 60f, "The Brann prisoners shake off their guards. Lukaz looks to you.");
            }

            if (now - state.ShowFrom >= ShowMs)
            {
                if (state.HumphriesOutcome == Outcome.Pending)
                {
                    state.HumphriesOutcome = Outcome.Lost;
                    Remove(map, state.Humphries);
                    Say(members, C.PitCenter, 80f, "The Enslaver's Atta drag Lt. Humphries down. He is gone.");
                }

                if (state.BrannOutcome == Outcome.Pending)
                {
                    state.BrannOutcome = Outcome.Lost;
                    Remove(map, state.Lukaz);
                    foreach (var brann in state.Brann)
                        Remove(map, brann);
                    state.Brann.Clear();
                    Say(members, C.BrannCorridor, 80f, "The Thrax march the Brann prisoners away to the Enslaver. They are gone.");
                }
            }

            if (state.HumphriesOutcome != Outcome.Pending && state.BrannOutcome != Outcome.Pending)
            {
                state.Show = Show.Over;
                Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the show is over: Humphries {state.HumphriesOutcome}, " +
                    $"the Brann {state.BrannOutcome}.");
            }
        }

        /// <summary>
        /// Humphries in the pit with the Atta, and the Brann under their guards: each group as the
        /// members have it - saved before, standing free; lost before, not there.
        /// </summary>
        private static void StartShow(MapChannel map, State state, List<Client> members, long now)
        {
            state.Show = Show.Running;
            state.ShowFrom = now;

            state.HumphriesOutcome = Was(members, C.HelpHumphries);
            if (state.HumphriesOutcome != Outcome.Lost)
                state.Humphries = Spawn(map, C.Humphries, C.PitCenter, 0f, C.PitDoors[0], immune: true, passive: true);
            if (state.HumphriesOutcome == Outcome.Pending)
                foreach (var door in C.PitDoors)
                    if (Spawn(map, C.EnragedAtta, door, 1f, C.PitCenter) is { } atta)
                        state.PitAtta.Add(atta);

            state.BrannOutcome = Was(members, C.HelpBrann);
            if (state.BrannOutcome != Outcome.Lost)
            {
                state.Lukaz = Spawn(map, C.Lukaz, C.BrannSpots[0], 0f, C.SupervisorAt, immune: true, passive: true);
                foreach (var spot in C.BrannSpots.Skip(1))
                    if (Spawn(map, C.BrannPrisoner, spot, 0f, C.SupervisorAt, immune: true, passive: true) is { } brann)
                        state.Brann.Add(brann);
            }
            if (state.BrannOutcome == Outcome.Pending)
                foreach (var (row, spread) in new[] { (C.TestSupervisor, 0f), (C.Soldier, 3f), (C.Soldier, 3f) })
                    if (Spawn(map, row, C.SupervisorAt, spread, C.BrannCorridor) is { } guard)
                        state.Guards.Add(guard);

            foreach (var member in members.Where(member => InArena(member.Player.Position)))
                CommunicatorManager.Instance.SystemMessage(member, "Gates grind open in the pit below. Atta pour out at the prisoner - and on the far side, Thrax guards herd the Brann to the edge.");

            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the show begins: Humphries {state.HumphriesOutcome}, " +
                $"the Brann {state.BrannOutcome}.");
        }

        /// <summary>A group as the members have it: saved by one of them before, lost by one, or neither.</summary>
        private static Outcome Was(List<Client> members, uint objectiveId) =>
            members.Any(client => Done(client.Player, C.LionsDen, objectiveId)) ? Outcome.Saved :
            members.Any(client => Failed(client.Player, C.LionsDen, objectiveId)) ? Outcome.Lost : Outcome.Pending;

        public static Show ShowOf(MapChannel map) => StateOf(map)?.Show ?? Show.Waiting;

        public static (Outcome Humphries, Outcome Brann) OutcomesOf(MapChannel map) =>
            StateOf(map) is { } state ? (state.HumphriesOutcome, state.BrannOutcome) : (Outcome.Pending, Outcome.Pending);

        public static Creature HumphriesOf(MapChannel map) => StateOf(map)?.Humphries is { } humphries && Alive(humphries) ? humphries : null;

        public static Creature LukazOf(MapChannel map) => StateOf(map)?.Lukaz is { } lukaz && Alive(lukaz) ? lukaz : null;

        public static IReadOnlyList<Creature> PitAttaOf(MapChannel map) => StateOf(map)?.PitAtta.Where(Alive).ToList() ?? new List<Creature>();

        public static IReadOnlyList<Creature> GuardsOf(MapChannel map) => StateOf(map)?.Guards.Where(Alive).ToList() ?? new List<Creature>();

        public static IReadOnlyList<Creature> BrannOf(MapChannel map) => StateOf(map)?.Brann.Where(Alive).ToList() ?? new List<Creature>();

        public static IReadOnlyList<Creature> FollowingOf(MapChannel map) => StateOf(map)?.Following.Where(Alive).ToList() ?? new List<Creature>();

        /// <summary>Lukaz heard by a member: three of his men follow them and fight; the member gone, they stand where they are.</summary>
        private static void Follow(MapChannel map, State state, List<Client> members)
        {
            state.Following.RemoveAll(creature => !Alive(creature));

            if (state.FollowersOf != 0 && !members.Any(client => client.Player.EntityId == state.FollowersOf))
            {
                foreach (var brann in state.Following)
                {
                    brann.MasterEntityId = 0;
                    brann.Stance = MinionStance.Defensive;
                    brann.Hate.Clear();
                    BehaviorManager.Instance.StopFighting(brann);
                    brann.Controller.ActionFollow.FollowTargetId = 0;
                    brann.Controller.ActionFollow.AssistTargetId = 0;
                    brann.Controller.CurrentAction = BehaviorManager.BehaviorActionIdle;
                }

                state.Following.Clear();
                state.FollowersOf = 0;
            }

            if (state.FollowersOf != 0 || state.BrannOutcome != Outcome.Saved)
                return;

            var heard = members.FirstOrDefault(client => Done(client.Player, C.LionsDen, C.SpeakLukaz));

            if (heard == null)
                return;

            var player = heard.Player;
            state.FollowersOf = player.EntityId;

            foreach (var brann in state.Brann.Where(Alive).Take(Followers))
            {
                brann.ImmuneToAllDamage = false;
                brann.AggroRange = FollowerAggroRange;
                brann.MasterEntityId = player.EntityId;
                brann.Stance = MinionStance.Aggressive;   // a creature with a master only scans when aggressive
                brann.Hate.Clear();
                BehaviorManager.Instance.StopFighting(brann);
                BehaviorManager.Instance.SetActionFollow(brann, player.EntityId);
                brann.Controller.ActionFollow.AssistTargetId = player.EntityId;
                state.Following.Add(brann);
            }

            CommunicatorManager.Instance.SystemMessage(heard, $"{state.Following.Count} of Lukaz's men fall in behind you.");
            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: {state.Following.Count} Brann follow {player.FamilyName}.");
        }

        #endregion

        #region Save the Queen

        /// <summary>Information Extraction, the round hall behind the Enslaver Fortress (its region's box).</summary>
        public static bool InHall(Vector3 at) => at.X >= -83f && at.X <= 96f && at.Z >= 62f && at.Z <= 218f && at.Y >= 60f && at.Y <= 116f;

        private static void Extraction(MapChannel map, State state, List<Client> members, long now)
        {
            // What the members have done in a copy before.
            if (state.Fight is Fight.Idle or Fight.Fighting && members.Any(client => Done(client.Player, C.SaveTheQueen, C.ProtectEgg)))
                Win(map, state, members);

            if (state.Fight != Fight.Released && members.Any(client => Done(client.Player, C.SaveTheQueen, C.EndSuffering)))
                Release(map, state);

            switch (state.Fight)
            {
                case Fight.Idle:
                    if (state.LostAt != 0)
                    {
                        if (now - state.LostAt < ResetMs)
                            return;

                        state.LostAt = 0;
                        if (state.Egg is { IsDown: true } egg)
                            PlacedDestructibles.Respawn(egg);
                    }

                    if (members.Any(client => InHall(client.Player.Position) &&
                            (Wants(client.Player, C.SaveTheQueen, C.GoToExtraction) || Wants(client.Player, C.SaveTheQueen, C.ProtectEgg))))
                        StartFight(map, state, members, now);
                    break;

                case Fight.Fighting:
                    if (!Alive(state.Enslaver))
                    {
                        Win(map, state, members);
                        break;
                    }

                    Cages(map, state, members, now);
                    StrikeEgg(map, state, members, now);
                    break;
            }
        }

        private static void StartFight(MapChannel map, State state, List<Client> members, long now)
        {
            state.Fight = Fight.Fighting;
            state.NextCageAt = now + CageEveryMs;
            state.NextEggHitAt = now + EggHitEveryMs;
            state.EggWarned = false;

            if (state.Egg is { IsDown: true } egg)
                PlacedDestructibles.Respawn(egg);

            state.Enslaver = Spawn(map, C.Enslaver, C.EnslaverAt, 0f, C.EggAt);

            var inHall = members.Where(client => InHall(client.Player.Position)).ToList();

            if (state.Enslaver != null && inHall.Count > 0)
                state.Enslaver.Hate.Ensure(Nearest(inHall, C.EnslaverAt).Player.EntityId, Threat.NoticedThreat);

            foreach (var member in inHall)
                CommunicatorManager.Instance.SystemMessage(member, "Lightning cracks across the hall, and Enslaver Xahn stands where it struck. Behind him the Atta Queen writhes in her device.");

            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: Enslaver Xahn comes into Information Extraction.");
        }

        /// <summary>One of two or more members in the hall into a free cell, now and then; those whose time is up let out.</summary>
        private static void Cages(MapChannel map, State state, List<Client> members, long now)
        {
            for (var i = 0; i < state.Captives.Length; i++)
                if (state.Captives[i] is { } captive && (now >= captive.Until || !members.Any(client => client.Player.EntityId == captive.Player)))
                    Open(map, state, i, 0);

            if (now < state.NextCageAt)
                return;

            state.NextCageAt = now + CageEveryMs;

            var free = Enumerable.Range(0, state.Captives.Length).Where(i => state.Captives[i] == null).ToList();
            var held = state.Captives.Where(captive => captive != null).Select(captive => captive.Player).ToHashSet();
            var candidates = members.Where(client => InHall(client.Player.Position) && !held.Contains(client.Player.EntityId)).ToList();

            if (free.Count == 0 || candidates.Count < 2)
                return;

            var victim = candidates[(int)Roll(0, candidates.Count - 1)];
            var cell = free[(int)Roll(0, free.Count - 1)];

            if (!DynamicObjectManager.Instance.TakePassage(victim, C.InCell(cell), C.Cells[cell].Yaw))
                return;

            state.Captives[cell] = new Captive { Player = victim.Player.EntityId, Until = now + CageHoldMs };
            SetState(map, state.Doors[cell], UseObjectState.DoorStateClosed, 0);
            CommunicatorManager.Instance.SystemMessage(victim, "Xahn's will closes on you like a fist - and you are in one of his cells.");
            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: Xahn cages {victim.Player.FamilyName} in cell {cell}.");
        }

        private static void Open(MapChannel map, State state, int cell, ulong by)
        {
            state.Captives[cell] = null;
            SetState(map, state.Doors[cell], UseObjectState.DoorStateOpen, by);
        }

        /// <summary>Who is in the copy's cells, in Cells' order: 0 for an empty one; for a test.</summary>
        public static IReadOnlyList<ulong> CaptivesOf(MapChannel map) =>
            StateOf(map)?.Captives.Select(captive => captive?.Player ?? 0).ToList() ?? new List<ulong>();

        /// <summary>The Enslaver's lightning at the egg when nobody free stands by it; the egg broken, the fight lost.</summary>
        private static void StrikeEgg(MapChannel map, State state, List<Client> members, long now)
        {
            if (now < state.NextEggHitAt)
                return;

            state.NextEggHitAt = now + EggHitEveryMs;

            if (state.Egg is not { IsDown: false } egg || !members.Any(client => InHall(client.Player.Position)))
                return;

            var held = state.Captives.Where(captive => captive != null).Select(captive => captive.Player).ToHashSet();

            if (members.Any(client => !held.Contains(client.Player.EntityId) && Vector3.Distance(client.Player.Position, C.EggAt) <= EggGuardRadius))
                return;

            if (!state.EggWarned)
            {
                state.EggWarned = true;
                Say(members, C.Hall, 90f, "Xahn turns his lightning on the queen's egg! Someone stand by it!");
            }

            PlacedDestructibles.Hit(map, state.Enslaver, egg.Object, (int)(egg.MaxHitPoints / EggHits) + 1);

            if (egg.IsDown)
                Lose(map, state, members, now);
        }

        private static void Lose(MapChannel map, State state, List<Client> members, long now)
        {
            state.Fight = Fight.Idle;
            state.LostAt = now;
            Remove(map, state.Enslaver);
            state.Enslaver = null;

            for (var i = 0; i < state.Captives.Length; i++)
                if (state.Captives[i] != null)
                    Open(map, state, i, 0);

            Say(members, C.Hall, 90f, "The egg splits and goes dark. Xahn laughs, and is gone in a flash of lightning.");
            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the queen's egg is broken.");
        }

        private static void Win(MapChannel map, State state, List<Client> members)
        {
            if (state.Fight == Fight.Fighting)
                Say(members, C.Hall, 90f, "Enslaver Xahn falls. The cells spring open, and the Atta Queen's device lowers her, trembling, to the floor.");

            state.Fight = Fight.Won;
            state.LostAt = 0;

            for (var i = 0; i < state.Captives.Length; i++)
                if (state.Captives[i] != null)
                    Open(map, state, i, 0);

            if (state.Egg is { IsDown: true } egg)
                PlacedDestructibles.Respawn(egg);

            SetState(map, state.Device, DeviceLowered, 0);
            SetEnabled(map, state.QueenVoice, true);
            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: Xahn is dead; the queen is lowered.");
        }

        private static void EndSuffering(MapChannel map, State state, Client client)
        {
            Release(map, state);
            CommunicatorManager.Instance.SystemMessage(client, "You shut the life support down. The queen's light fades, and the egg beneath her pulses on.");
        }

        private static void Release(MapChannel map, State state)
        {
            if (state.Fight == Fight.Released)
                return;

            if (state.Fight != Fight.Won)
            {
                state.Fight = Fight.Won;
                Remove(map, state.Enslaver);
                state.Enslaver = null;
            }

            state.Fight = Fight.Released;
            SetState(map, state.Device, DeviceDead, 0);
            SetEnabled(map, state.QueenVoice, true);
            SetEnabled(map, state.EggVoice, true);
            Logger.WriteLog(LogType.Debug, $"Bane Conscription Facility {map.InstanceId}: the Atta Queen is released.");
        }

        public static Fight FightOf(MapChannel map) => StateOf(map)?.Fight ?? Fight.Idle;

        public static Creature EnslaverOf(MapChannel map) => StateOf(map)?.Enslaver is { } enslaver && Alive(enslaver) ? enslaver : null;

        public static PlacedDestructibles.Live EggOf(MapChannel map) => StateOf(map)?.Egg;

        public static DynamicObject DeviceOf(MapChannel map) => StateOf(map)?.Device;

        public static DynamicObject QueenVoiceOf(MapChannel map) => StateOf(map)?.QueenVoice;

        public static DynamicObject EggVoiceOf(MapChannel map) => StateOf(map)?.EggVoice;

        public static IReadOnlyList<DynamicObject> DoorsOf(MapChannel map) => StateOf(map)?.Doors ?? Array.Empty<DynamicObject>();

        #endregion

        #region The missions

        /// <summary>What the copy has done, to the member's missions that wait on it.</summary>
        private static void Tell(State state, Client client, long now)
        {
            var player = client.Player;

            if (state.FieldDown && Wants(player, C.Raid, C.BombField))
                Record(state, client, C.Raid, C.FieldDown, now);

            if (state.TeleporterOn && Wants(player, C.BlastTheBiolab, C.Teleporter))
                Record(state, client, C.BlastTheBiolab, C.TeleporterOn, now);

            if (state.LabDestroyed && Wants(player, C.BlastTheBiolab, C.BlastLab))
                Record(state, client, C.BlastTheBiolab, C.LabDestroyed, now);

            if (Wants(player, C.LionsDen, C.GetToArena) && InArena(player.Position))
                Record(state, client, C.LionsDen, C.ArrivedInTime, now);

            if (Wants(player, C.LionsDen, C.HelpHumphries) && state.HumphriesOutcome != Outcome.Pending)
                Record(state, client, C.LionsDen, state.HumphriesOutcome == Outcome.Saved ? C.HumphriesSaved : C.HumphriesLost, now);

            if (Wants(player, C.LionsDen, C.HelpBrann) && state.BrannOutcome != Outcome.Pending)
                Record(state, client, C.LionsDen, state.BrannOutcome == Outcome.Saved ? C.BrannSaved : C.BrannLost, now);

            if (Wants(player, C.LionsDen, C.Master))
            {
                if (Done(player, C.LionsDen, C.SpeakHumphries) || Done(player, C.LionsDen, C.SpeakLukaz))
                    Record(state, client, C.LionsDen, C.Thanked, now);
                else if (Failed(player, C.LionsDen, C.HelpHumphries) && Failed(player, C.LionsDen, C.HelpBrann))
                    Record(state, client, C.LionsDen, C.AllLost, now);
            }

            if (Wants(player, C.SaveTheQueen, C.GoToExtraction) && InHall(player.Position))
                Record(state, client, C.SaveTheQueen, C.ReachedHall, now);

            if (Wants(player, C.SaveTheQueen, C.ProtectEgg))
            {
                if (state.Fight >= Fight.Won)
                    Record(state, client, C.SaveTheQueen, C.EnslaverDead, now);
                else if (state.LostAt != 0)
                    Record(state, client, C.SaveTheQueen, C.EggLost, now);
            }

            if (state.Fight == Fight.Released && Wants(player, C.SaveTheQueen, C.EndSuffering))
                Record(state, client, C.SaveTheQueen, C.QueenReleased, now);
        }

        #endregion

        #region Helpers

        /// <summary>The facility's people take no harm while they are its: Lukaz's men following someone do.</summary>
        private static void ProtectAfs(MapChannel map, State state)
        {
            foreach (var creature in Creatures(map))
                if (!creature.ImmuneToAllDamage && (Array.IndexOf(C.Afs, creature.DbId) >= 0 ||
                        creature.DbId == C.BrannPrisoner && !state.Following.Contains(creature)))
                    creature.ImmuneToAllDamage = true;
        }

        private static void Say(List<Client> members, Vector3 near, float within, string text)
        {
            foreach (var member in members.Where(member => Vector3.Distance(member.Player.Position, near) <= within))
                CommunicatorManager.Instance.SystemMessage(member, text);
        }

        private static float Flat(Vector3 a, Vector3 b) => Vector2.Distance(new Vector2(a.X, a.Z), new Vector2(b.X, b.Z));

        /// <summary>Taken out of the world: not killed, so nobody has a kill of it.</summary>
        private static void Remove(MapChannel map, Creature creature)
        {
            if (Alive(creature))
                CellManager.Instance.RemoveCreatureFromWorld(map, creature);
        }

        /// <summary>The living players in the copy.</summary>
        private static List<Client> Members(MapChannel map) =>
            map.ClientList?.Where(client => client?.Player != null && client.State == ClientState.Ingame &&
                    client.Player.MapChannel == map && client.Player.State != CharacterState.Dead &&
                    client.Player.State != CharacterState.Dying).ToList()
            ?? new List<Client>();

        private static Client Nearest(List<Client> clients, Vector3 to) =>
            clients.OrderBy(client => Vector3.Distance(client.Player.Position, to)).First();

        private static IEnumerable<Creature> Creatures(MapChannel map) =>
            map.MapCellInfo.Cells.Values.SelectMany(cell => cell.CreatureList).Distinct().Where(Alive).ToList();

        /// <summary>Whether the player has the mission done: in their history, or succeeded and not yet handed in.</summary>
        private static bool Done(Manifestation player, uint missionId) =>
            player.MissionHistory.TryGetValue(missionId, out var state) && state is MissionState.Completed or MissionState.Success ||
            player.Missions.TryGetValue(missionId, out var log) && log.State is MissionState.Completed or MissionState.Success;

        /// <summary>Whether the player has the mission with the objective done.</summary>
        private static bool Done(Manifestation player, uint missionId, uint objectiveId) =>
            player.Missions.TryGetValue(missionId, out var log) &&
            log.Objectives.TryGetValue(objectiveId, out var objective) && objective.State == MissionObjectiveState.Completed;

        private static bool Failed(Manifestation player, uint missionId, uint objectiveId) =>
            player.Missions.TryGetValue(missionId, out var log) &&
            log.Objectives.TryGetValue(objectiveId, out var objective) && objective.State == MissionObjectiveState.Failed;

        /// <summary>Whether the player has the mission with the objective open.</summary>
        public static bool Wants(Manifestation player, uint missionId, uint objectiveId) =>
            player.Missions.TryGetValue(missionId, out var log) && log.State == MissionState.Active &&
            log.Objectives.TryGetValue(objectiveId, out var objective) && objective.State == MissionObjectiveState.Incomplete;

        /// <summary>The event to the player's mission: once for an assignment, or again a while after one that changed nothing.</summary>
        private static void Record(State state, Client client, uint missionId, uint eventId, long now)
        {
            if (!client.Player.Missions.TryGetValue(missionId, out var log))
                return;

            var key = $"{client.Player.Id}:{log.AssignmentId}:{missionId}:{eventId}";

            if (state.Given.TryGetValue(key, out var retryAt) && now < retryAt)
                return;

            state.Given[key] = MissionApplication.Instance.TryEmitScenarioProgressEvent(client, missionId, C.Scenario, eventId)
                ? long.MaxValue
                : now + RetryMs;
        }

        /// <summary>The navmesh under a spot, if it is near enough; the spot as it is if not.</summary>
        private static Vector3 Ground(MapChannel map, Vector3 spot) => NavMeshManager.SnapToGround(map, spot);

        /// <summary>A creature of the row, put on the ground near the spot, facing the other.</summary>
        private static Creature Spawn(MapChannel map, uint dbId, Vector3 spot, float spread, Vector3 facingTo, bool immune = false, bool passive = false)
        {
            var creature = CreatureManager.Instance.CreateCreature(dbId, null);

            if (creature == null)
                return null;

            var at = spot;

            if (spread > 0 && NavMeshManager.RandomPointAround(map, spot, spread) is { } walkable &&
                Vector2.Distance(new Vector2(walkable.X, walkable.Z), new Vector2(spot.X, spot.Z)) <= spread + 1f)
                at = walkable;

            at = Ground(map, at);

            var facing = Math.Atan2(facingTo.X - at.X, facingTo.Z - at.Z);

            CreatureManager.Instance.SetLocation(creature, at, facing, map.MapInfo.MapContextId);
            creature.LastYaw = (float)facing;
            creature.ImmuneToAllDamage = immune;

            if (passive)
            {
                creature.AggroRange = 0f;
                creature.Stance = MinionStance.Passive;
            }

            CellManager.Instance.AddToWorld(map, creature);
            return creature;
        }

        /// <summary>Alive and still in the world as itself.</summary>
        private static bool Alive(Creature creature) =>
            creature != null && creature.State != CharacterState.Dead && creature.State != CharacterState.Dying &&
            EntityManager.Instance.Creatures.TryGetValue(creature.EntityId, out var registered) && ReferenceEquals(registered, creature);

        /// <summary>Forgets every copy; for tests.</summary>
        public static void Reset() => States.Clear();

        #endregion
    }
}
