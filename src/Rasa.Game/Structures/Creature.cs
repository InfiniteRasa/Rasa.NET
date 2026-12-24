using System;
using System.Collections.Generic;

namespace Rasa.Structures
{
    using Data;
    using System;
    using System.Linq;
    using World;
    public class Creature : Actor, ICloneable
    {
        public uint DbId { get; set; }
        // npc data (only if creature is a NPC)
        public Npc Npc { get; set; }
        // loot data (only if creature is harvestable)
        public CreatureLootData LootData { get; set; }

        /// <summary>How it presents and whom it fights (Data.TargetCategories); the creature table's faction column.</summary>
        public TargetCategory TargetCategory { get; set; }
        public uint Level { get; set; }
        public uint MaxHitPoints { get; set; }
        public uint NameId { get; set; }

        /// <summary>
        /// Creature flags this one has beyond its class's (CreatureManager.CreatureFlagsOf): a
        /// player's construction bot is MECHANICAL, though its class carries no flags.
        /// </summary>
        public List<CreatureFlag> ExtraFlags { get; set; } = new List<CreatureFlag>();

        /// <summary>
        /// The two tints of its body (BodyAttributes hue and hue2, which the client puts on the
        /// mesh with body.SetHue2), or none: null, which goes out as None and leaves the model
        /// in its own colours, as a player's is. Set once when it spawns (<see cref="TintAtSpawn"/>)
        /// and sent as they are to every client that is ever shown it.
        ///
        /// What a creature's were was the server's to know and is not in the client's data. The
        /// ones made in code - a player's summons, clone, pets and deployables - have none; the
        /// copy constructor does not take them, so a creature made from a template or from another
        /// has its own; a corpse that rises keeps its body's (AbilityManager.Raise).
        /// </summary>
        public Color Hue { get; set; }
        public Color Hue2 { get; set; }

        /// <summary>
        /// The tints its creature row has of its own (creature_tint: hue and hue2, as Color.Hue),
        /// or null: it has no row. A row whose hue is null is no tint, the model's stock colours.
        /// Read with the creature rows (CreatureManager.CreatureInit) and kept by every creature
        /// made from the row, as its <see cref="Scale"/> is.
        /// </summary>
        public (uint? Hue, uint? Hue2)? RowTint { get; set; }

        /// <summary>
        /// Its tints for this life, chosen as it spawns: its row's own (<see cref="RowTint"/>) when
        /// it has them; otherwise none for a FRIENDLY creature - the AFS soldiers, vendors and
        /// townsfolk, whose models have stock colours of their own that a tint paints over - and
        /// two random ones for anything else.
        /// </summary>
        internal void TintAtSpawn()
        {
            if (RowTint is { } row)
            {
                Hue = row.Hue is { } hue ? new Color(hue) : null;
                Hue2 = row.Hue is { } first ? new Color(row.Hue2 ?? first) : null;
                return;
            }

            if (TargetCategory == TargetCategory.Friendly)
            {
                Hue = null;
                Hue2 = null;
                return;
            }

            Hue = Color.RandomColor();
            Hue2 = Color.RandomColor();
        }

        public long UpdatePositionCounter;                                       // decreases, when it hits 0 and the cell position changed, call creature_updateCellLocation()
        public Dictionary<EquipmentData, AppearanceData> AppearanceData { get; set; }
        //sint32 lastattack;
        //float velocity;
        //sint32 rottime; //rotation speed
        //float range; //attackrange
        //sint32 attack_habbit; //meelee or range fighter 
        //sint32 agression; // hunting timer for enemys
        // aggro info
        /// <summary>Patrol sentries shoot from their beat without pursuing targets off it.</summary>
        internal bool FightFromPatrol { get; set; }
        public float AggroRange = 18.0f; // how far away the creature can detect enemies, usually 24.0f but can be increased by having high-range attacks

        /// <summary>Who it hates and how much; what it fights is read off this (Managers.Threat).</summary>
        public HateTable Hate { get; } = new HateTable();

        /// <summary>Whether it has called its side round it into this fight (Threat.CallForHelp); cleared when its table is empty.</summary>
        internal bool CalledForHelp { get; set; }

        /// <summary>Milliseconds of fighting since its last hate pulse (Threat.Pulse).</summary>
        internal long HatePulseMs { get; set; }
        public long AggressionTime = 5000; // ToDo

        public float WalkSpeed { get; set; }
        public float RunSpeed { get; set; }

        /// <summary>Where a knockback in progress is carrying the creature, and which way (away from whoever hit it); null when none is.</summary>
        public System.Numerics.Vector3? KnockbackTo { get; set; }
        public System.Numerics.Vector3 KnockbackDirection { get; set; }

        /// <summary>
        /// How fast the carry goes, in metres a second; 0 for CrowdControl.KnockbackSpeed. And
        /// whether it is a pull (Vortex) rather than a knockback: a pulled creature faces the way
        /// it is dragged - at whoever pulled it - where a knocked-back one faces back the way it came.
        /// </summary>
        public float KnockbackSpeed { get; set; }
        public bool KnockbackIsPull { get; set; }

        /// <summary>
        /// Where a rush is taking the creature (BehaviorManager.Rush): a carry its clients make
        /// themselves, told once where it ends. It is a rush for as long as that is still where
        /// it is being carried, so anything that carries it somewhere else ends it.
        /// </summary>
        public System.Numerics.Vector3? RushTo { get; set; }
        public bool IsRushing => KnockbackTo is System.Numerics.Vector3 to && RushTo is System.Numerics.Vector3 rush && to == rush;

        /// <summary>
        /// Run by something other than its own behaviour - a crab mine (AbilityManager.CrabMineWorker):
        /// BehaviorManager only carries it where it is being carried, and never scans, fights or wanders for it.
        /// </summary>
        public bool IsScripted { get; set; }

        /// <summary>The way the creature last faced, as sent in its movement; what a stop is sent with.</summary>
        public float LastYaw { get; set; }
        //sint32 movestate;
        //float wx,wy,wz; // target destination (can be far away)
        public BaseBehaviorBaseNode HomePos = new BaseBehaviorBaseNode();  //--- spawn location (used for wander)
        public BaseBehaviorBaseNode Pathnodes { get; set; } //--entity patrol nodes
        //sint32** aggrotable; //stores enemydamage
        //sint32 aggrocount;
        public double Scale = 1.0d;

        /// <summary>
        /// A name sent as the actor's own (Recv_ActorName), or null for none. The client puts it
        /// into a creature name with a %s - Create Clone's "Clone of %s".
        /// </summary>
        public string ActorName { get; set; }

        /// <summary>Seconds of regeneration counted, so a refresh period of N ticks every Nth (CreatureArmor).</summary>
        public long RegenSeconds { get; set; }
        // origin
        public SpawnPool SpawnPool { get; set; }    // the spawnpool that initiated the creation of this creature
        // behavior controller
        public BehaviorState Controller = new BehaviorState();
        // loot dispenser
        public ulong LootDispenserObjectEntityId { get; internal set; }

        /// <summary>
        /// The corpse loot dispenser made when this creature died, or 0. Distinct from
        /// LootDispenserObjectEntityId, which is the dynamic object that marks a lootable corpse
        /// in the world; this is the dispenser holding what is actually on it.
        /// </summary>
        public ulong CorpseLootEntityId { get; internal set; }

        /// <summary>
        /// What a Filcher has taken off corpses and carries until it dies (LootDispenserManager.Steal):
        /// a dispenser of the items, shown on the Filcher to those whose corpse it robbed and on no
        /// map's table, so nobody loots a living Filcher. Null when it carries nothing.
        /// </summary>
        public LootDispenser CarriedLoot { get; internal set; }
        // creature actions
        public List<CreatureAction> Actions = new List<CreatureAction>();

        // creature tumers
        public long LastAgression { get; internal set; }
        public long LastRestTime { get; internal set; }
        public bool IsInteractable { get; set; } = true;
        internal Func<bool> ScriptedCombatGate { get; set; }

        /// <summary>
        /// Players and their summons may fight it, but no other creature seeks it out or turns on
        /// it: a public encounter's negotiator left free between runs (Overseer Skeev beside
        /// Burke), who would otherwise be shot down by the AFS standing round him; a FRIENDLY
        /// mission NPC among hostile creatures (NpcsKeptFromCreatures).
        /// </summary>
        internal bool KeptFromCreatures { get; set; }

        /// <summary>
        /// Making for a control point to claim it (LandingZoneAssaults): it looks for no fight and
        /// turns on nobody who hits it - the harm breaks its claim off instead. Not copied from a template.
        /// </summary>
        internal bool OnClaimDuty { get; set; }
        /// <summary>
        /// Making for a control point whose garrison is down, with the claimant (LandingZoneAssaults):
        /// it looks for no fight on the way, but still turns on whoever hits it. Not copied from a template.
        /// </summary>
        internal bool OnRally { get; set; }
        /// <summary>
        /// The creatures it looks for a fight with, or null for any (BehaviorManager's aggro scan): a
        /// control point's assault troop or AFS sortie trooper seeks out the point's garrison only,
        /// not a vendor or a mission's NPC standing by (LandingZoneAssaults, AfsSorties). It still
        /// turns on whoever hits it, and on players. Not copied from a template.
        /// </summary>
        internal Func<Creature, bool> SeeksOnly { get; set; }
        internal Game.Missions.World.ScriptedCombatAuthorization ScriptedCombatAuthorization { get; set; }

        /// <summary>
        /// A scene has ordered this creature into a fight (AttackActorIntent, SceneWorldAdapter) and the order stands:
        /// with PastLeash it goes to its target however far that is from where it was spawned, so no leash by distance
        /// from home (BehaviorManager.ChasedTooFar) pulls it back; with a held target it fights that one. Ended on every
        /// way the order or the run ends (CreatureGameplayRules.ClearSceneAttackOrder).
        /// </summary>
        internal Game.Missions.World.SceneAttackOrder SceneAttackOrder { get; set; }
        internal bool SceneAttackPastLeash => SceneAttackOrder?.PastLeash == true;

        /// <summary>
        /// The player this creature belongs to, or 0 for an ordinary world creature.
        ///
        /// Set, a creature is a minion: it takes commands from that player, follows them rather
        /// than wandering a spawn point, and goes away when they do. The client is never told
        /// this - it has no concept of which entity is its minion, and the ack packets carry the
        /// minion's entity id purely so the message text can name it.
        /// </summary>
        public ulong MasterEntityId { get; set; }

        /// <summary>Whether it has its weapon out (CreatureWeaponDraw): TOOL_READY on the clients.</summary>
        public bool WeaponDrawn { get; set; }

        /// <summary>How long the last attack it started has left to play on the clients, in ms (CreatureActing); counted down with its cooldowns.</summary>
        public long ActingMs { get; set; }

        /// <summary>
        /// The beat it walks when it has nothing else to do (Patrols): its pool's, given as the
        /// pool makes it; null for a creature with none. Where it is on it is in its Controller's
        /// ActionPatrol.
        /// </summary>
        public IReadOnlyList<PatrolStep> Patrol { get; set; }

        /// <summary>
        /// Its place in a squad out in the world (NpcSquads), which moves it when it is not
        /// fighting; null for a creature in none, and not copied from a template.
        /// </summary>
        internal Managers.NpcSquads.Member SquadMember { get; set; }

        /// <summary>What Battlecries keeps about it between thinks; null until its first, and not copied from a template.</summary>
        public Managers.BattlecryState Cries;

        /// <summary>When it next barks (NpcBarks), on NpcBarks.Now's clock; null until it is first seen, and not copied from a template.</summary>
        public long? NextBarkAt;

        /// <summary>The pose it takes at its post (NpcPoses); None for a creature with none.</summary>
        public NpcPose Pose { get; set; }

        /// <summary>Whether the pose is on it now. Off while it fights, is carried or walks back to its post.</summary>
        public bool PoseShown { get; set; }

        /// <summary>The way it faces at its post, or null for one whose facing is left as it is.</summary>
        public float? PostYaw { get; set; }

        /// <summary>It has walked back towards its post once since the pose came off; it takes the pose up where that left it.</summary>
        public bool PoseWalkedBack { get; set; }

        /// <summary>
        /// An ambient pose's class is in its weapon slot (NpcPoses): what it holds when not posed
        /// is PoseHeldWeapon, null for nothing.
        /// </summary>
        public bool PoseHoldsItsClass { get; set; }
        public AppearanceData PoseHeldWeapon { get; set; }

        /// <summary>The target the clients in range were last told this creature has (Targets.Sync); 0 for none.</summary>
        public ulong ShownTargetId { get; set; }

        /// <summary>
        /// Percent of the hate this creature earns that goes to its master instead (Spotter's
        /// MINION_HATE_TO_MASTER_PERCENT); 0 for none. See Threat.FromDamage.
        /// </summary>
        public int HateToMasterPercent { get; set; }

        /// <summary>Whether this minion fights back, goes looking, or does neither.</summary>
        public MinionStance Stance { get; set; } = MinionStance.Defensive;

        /// <summary>
        /// Milliseconds of life left, counted down by MinionManager. Zero means no timer, which
        /// is what a GM-spawned test minion gets; a summoned one will have the ability's duration.
        /// </summary>
        public long DespawnTime { get; set; }

        /// <summary>
        /// Who may harvest this corpse: the player whose kill it was, set in HandleCreatureKill.
        /// Corpse looting already works this way - RequestCorpseLooting refuses anyone but the
        /// dispenser's owner - and harvesting hands out items just as looting does, so it is held
        /// to the same rule rather than being first-come.
        /// </summary>
        public ulong HarvestOwnerEntityId { get; set; }

        /// <summary>
        /// Attempts left on this corpse, successes and failures alike. Set when the creature dies
        /// and decremented by every attempt; at zero the corpse is depleted. Living creatures sit
        /// at zero, which is also a refusal, so a corpse that was never killed by anyone cannot
        /// be harvested either.
        /// </summary>
        public int HarvestAttemptsLeft { get; set; }
        internal Manifestation CombatParticipant { get; set; }

        /// <summary>
        /// The last player whose damage - their own, or a creature's of theirs - landed on this
        /// creature (CreatureManager.RecordCombatDamage). A kill whose last blow is nobody's -
        /// a friendly NPC's, a control point turret's - is theirs, if they are still in the fight.
        /// </summary>
        internal Manifestation LastPlayerHit { get; set; }
        internal Game.Missions.World.ActorGameplayBinding GameplayBinding { get; set; }

        /// <summary>
        /// Whether this creature's last death was a Critical Death finish. The finishing move
        /// destroys the body, so the corpse stays down: a Machina does not self revive and a
        /// Caretaker cannot raise it (CreatureSupport). Written on every death in
        /// HandleCreatureKill, the same way the harvest claim is, so a respawned creature does not
        /// carry a previous life's finish into its next death.
        /// </summary>
        public bool CritKilled { get; set; }

        /// <summary>
        /// Its ALTERNATE_MESH effect's id on the map (AlternateMesh): taken the first time a
        /// client is told of it, 0 until then and for a creature with no wreck.
        /// </summary>
        public int AlternateMeshEffectId { get; set; }

        /// <summary>Whether it is its wreck now: destroyed, and not put back since.</summary>
        public bool AlternateMeshSwapped { get; set; }

        /// <summary>Environment.TickCount64 at which a fallen walker becomes its wreck; 0 when none is waiting.</summary>
        public long AlternateMeshSwapAt { get; set; }

        public Creature(CreatureEntry data)
        {
            DbId = data.Id;
            EntityClass = (EntityClasses)data.ClassId;
            // The faction column holds the category; a value the client's targetdata does not
            // have would reach the client as a category it cannot show, so it counts as HOSTILE,
            // what every row but the AFS ones has always been.
            TargetCategory = TargetCategories.FromFaction(data.Faction);
            Level = data.Level;
            MaxHitPoints = data.MaxHitPoints;
            NameId = data.NameId;
            RunSpeed = data.RunSpeed;
            WalkSpeed = data.WalkSpeed;

            // The seed's 9 and 5 are placeholders: the class's own gait instead.
            EntityMovementRates.Apply(this);
        }

        public Creature()
        {
        }

        public Creature(Creature creature)
        {
            AppearanceData = creature.AppearanceData;
            DbId = creature.DbId;
            EntityClass = creature.EntityClass;
            TargetCategory = creature.TargetCategory;
            Level = creature.Level;
            MaxHitPoints = creature.MaxHitPoints;
            NameId = creature.NameId;
            ActorName = creature.ActorName;
            Scale = creature.Scale;
            RowTint = creature.RowTint;
            Npc = creature.Npc;
            RunSpeed = creature.RunSpeed;
            WalkSpeed = creature.WalkSpeed;
            foreach (var action in creature.Actions)
                Actions.Add(new CreatureAction((CreatureAction)action.Clone()));
            IsInteractable = creature.IsInteractable;
        }

        public object Clone()
        {
            return new Creature(this);
        }
    }
}
