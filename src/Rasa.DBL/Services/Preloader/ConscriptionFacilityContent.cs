using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Rasa.Data;
using Rasa.Missions.Content;
using Rasa.Missions.Definitions;
using Rasa.Missions.Runtime;
using Rasa.Missions.Scenes;
using Rasa.Services.Preloader.Missions;
using Rasa.Structures;
using Rasa.Structures.World;

namespace Rasa.Services.Preloader
{
    using static AliaDasNpcs;

    /// <summary>
    /// The Bane Conscription Facility (adv_arieki_ligo_ashendesert_baneconscriptfacility, 1988),
    /// off the Ashen Desert, the end of the Arieki - Ligo arc, as NCSoft's design document
    /// (dd_Arieki_Ligo_AshenDesert_Instance_BaneConscription) and the Tabula Rasa wiki's page tell
    /// it: balanced for level 43, 42 to 44; Bane soldiers, Hunters and technicians; the Atta
    /// Laboratory, the Atta Observatory's pit, and the Enslaver in the round hall behind his
    /// fortress, where the Atta Queen is kept. Six missions, in the client's own names and texts,
    /// the order theirs:
    ///
    ///  - Lockdown the Conscription Facility: Captain Akio Yamamoto at the Boneyard Outpost in the
    ///    Ashen Desert sends a player to Capt. Peacock, at the AFS camp in the facility's way in
    ///    (package 1928, "You got here just in time!").
    ///  - Raid the Conscription Facility, Peacock's: his Detonator blown at the force field across
    ///    the research HQ's front door, and the terminal in Sentient Conditioning hacked to stand
    ///    the alarm down (package 1929); radioed in.
    ///  - Blast the Biolab, by radio after it: five Bane Bio Material and five Bane Machine Parts
    ///    from the facility's Bane, the Bane teleporter in the hidden room under Sentient
    ///    Conditioning switched on, Slocombe beamed in by it (package 1933), who makes a bomb of
    ///    them, set in the Atta Laboratory; radioed in.
    ///  - Into the Lion's Den, by radio after that: to the Atta Observatory in five minutes, then Lt.
    ///    Humphries in the pit (package 1936) and six Brann prisoners on its west side, led by Lukaz
    ///    (package 1934), each saved or lost; either one saved and thanked does it. Radioed in.
    ///  - What Makes Them Tick, by radio after the Lion's Den: eight Enraged Atta and the Atta
    ///    Queen in the Atta Laboratory, her DNA from her body (package 1937); Yamamoto takes it.
    ///  - Save the Queen, by radio after the Lion's Den too: to Information Extraction, the Enslaver
    ///    killed with the queen's egg kept whole, the Atta Queen heard and her suffering ended
    ///    (package 1937), the egg secured, then Yamamoto (package 1414) and Commander Jawan at
    ///    Thunderhead Base (package 1648), who takes it.
    ///
    /// The Bane at levels 42 to 44, the Atta Queen 44 and Enslaver Xahn 45; the seed's Ashen Desert
    /// Bane on the map (levels 39 and 40) are the facility's own now. The force field, the bombs,
    /// the terminal, the teleporter, Slocombe, the pit's show, the Enslaver, his cells, the queen,
    /// her device and her egg are the server's, per copy (ConscriptionFacility).
    ///
    /// None of the client's data places anyone or anything here: the places are the map's (the
    /// AFS camp's medical crate and stretcher, the HQ's front door, the remote terminal, the
    /// service room, the laboratory's floor, the observatory's walkway and pit, the round hall's
    /// cells and console), on the navmesh. Health and damage: the Crucible's and the Abyss's Bane
    /// rows' attacks at these levels; the rest ours, scaled from Guardian Prominence's and the
    /// world's bosses.
    /// </summary>
    public static class ConscriptionFacilityContent
    {
        public const string Revision = "conscription_1_16_5";
        public const uint Facility = 1988, AshenDesert = 1734, Thunderhead = 1911;

        /// <summary>missioncategorylanguage: "Instance (Bane Conscription Facility)".</summary>
        public const uint Category = 10000017;

        public const uint Lockdown = 1500, Raid = 1497, BlastTheBiolab = 1498, LionsDen = 1499, WhatMakesThemTick = 1551, SaveTheQueen = 1501;

        public static readonly uint[] Missions = { Lockdown, Raid, BlastTheBiolab, LionsDen, WhatMakesThemTick, SaveTheQueen };

        // The NPC packages of the missions' conversations (objectiveconversation).
        public const uint YamamotoPackage = 1414, JawanPackage = 1648, PeacockPackage = 1928, TerminalPackage = 1929,
            SlocombePackage = 1933, LukazPackage = 1934, HumphriesPackage = 1936, QueenPackage = 1937;

        // People.
        public const uint Yamamoto = 788001, Jawan = 788002, Peacock = 788003, Slocombe = 788004, Humphries = 788005,
            Lukaz = 788006, BrannPrisoner = 788007;

        // Bane and Atta.
        public const uint Soldier = 788010, Grenadier = 788011, Technician = 788012, Caretaker = 788013, Linker = 788014,
            Hunter = 788015, EnragedAtta = 788016, AttaQueen = 788017, TestSupervisor = 788018, MasterTechnician = 788019,
            Enslaver = 788020;

        /// <summary>The facility's people, whom no harm comes to while they are its (ConscriptionFacility).</summary>
        public static readonly uint[] Afs = { Peacock, Slocombe, Humphries, Lukaz };

        /// <summary>The Bane whose bodies have Bane Bio Material on them.</summary>
        public static readonly uint[] Organic = { Soldier, Grenadier, Hunter };

        /// <summary>The Bane whose bodies have Bane Machine Parts on them.</summary>
        public static readonly uint[] Mechanical = { Technician, Caretaker, Linker, MasterTechnician };

        // Items (class, template).
        public const uint DetonatorClass = 26459, DetonatorTemplate = 111195;      // MisBCFBombs, "Detonator"
        public const uint PartsClass = 26461, PartsTemplate = 111197;              // Mis_Ashen_BCF_MiscParts, "Bane Machine Parts"
        public const uint BioClass = 26462, BioTemplate = 111198;                  // Mis_Ashen_BCF_BioMaterial, "Bane Bio Material"

        public const uint BioWanted = 5, PartsWanted = 5, EnragedAttaWanted = 8;

        // What the Game puts down.
        public const uint BombClass = BombSitesWithAModel.BombClass;
        public const uint KeyboardClass = 10519;           // UsableNPCBaneKeyboard: the alarm's terminal
        public const uint TeleporterClass = 8044;          // UsableTwoStateBaneTeleporterV01
        public const uint CanisterClass = 26458;           // UsableInertDestBaneCentralLabTowerCanisters
        public const uint QueenDeviceClass = 26423;        // UsableThreeStateAttaQueenControlDeviceV01, "Atta Queen"
        public const uint QueenVoiceClass = 26716;         // UsableNPCInvisibleHumanoid_AttaQueen: whom the queen is heard through
        public const uint EggClass = 25386;                // UsableInertDestAttaQueeneggV01
        public const uint CellDoorClass = 24910;           // UsableDoorBaneEnslaverCellV01
        public const uint CanisterHitPoints = 2000, EggHitPoints = 4000;

        // Objectives (missionobjective), and the scenario every mission's events are in.
        public const uint Scenario = 1;
        public const uint Rendezvous = 1;
        public const uint BombField = 1, HackTerminal = 2;
        public const uint BioMaterials = 1, MachineParts = 2, Teleporter = 3, GiveMaterials = 4, BlastLab = 5;
        public const uint GetToArena = 1, Master = 2, HelpHumphries = 3, HelpBrann = 4, SpeakHumphries = 5, SpeakLukaz = 6;
        public const uint KillEnragedAtta = 1, KillAttaQueen = 2;
        public const uint GoToExtraction = 1, ProtectEgg = 2, InteractQueen = 3, EndSuffering = 4, SecureEgg = 5, ToYamamoto = 6, ToJawan = 7;

        // Events.
        public const uint FieldDown = 1;
        public const uint TeleporterOn = 1, LabDestroyed = 2;
        public const uint ArrivedInTime = 1, HumphriesSaved = 2, BrannSaved = 3, HumphriesLost = 4, BrannLost = 5, Thanked = 6, AllLost = 7;
        public const uint ReachedHall = 1, EnslaverDead = 2, EggLost = 3, QueenReleased = 4;

        /// <summary>Into the Lion's Den's first objective fails this long after it is taken up: "time is of the essence".</summary>
        public const uint ArenaSeconds = 300;

        #region Places

        /// <summary>The way in, from the Ashen Desert (map_link 57), and where a player arrives.</summary>
        public static readonly Vector3 Arrival = new(7.25f, 153.67f, -669.6f);

        /// <summary>The facility's door in the Ashen Desert (map_link 57), for Lockdown's marker.</summary>
        public static readonly Vector3 DesertEntrance = new(427.7449f, 305.6077f, 206.7952f);

        /// <summary>Peacock at the AFS camp in the way in, by its field medic's stretcher and medical crate.</summary>
        public static readonly Vector3 PeacockAt = new(3.87f, 153.47f, -640f);

        /// <summary>Yamamoto at the Boneyard Outpost, beside Lieutenant Blood; Jawan at Thunderhead Base, beside Commander Darren.</summary>
        public static readonly Vector3 YamamotoAt = new(686f, 289.65f, -512f);
        public static readonly Vector3 JawanAt = new(656f, 339.05f, -498f);

        /// <summary>
        /// The research HQ's front door: the field where its doorway is narrowest, just before its
        /// bulkheads at (6.5, 135, -401.25), its sheet's foot on the floor; the yard before it, and
        /// where its bomb is set.
        /// </summary>
        public static readonly Vector3 FrontDoor = new(6.5f, 136.7f, -406.5f);
        public const float FrontDoorYaw = 0f;
        public static readonly Vector3 FieldBombAt = new(6.5f, 137.74f, -411f);
        public static readonly Vector3 Yard = new(7f, 137.42f, -440f);

        /// <summary>Sentient Conditioning's remote terminal (6.5, 96.14, -465.25), and the alarm's keyboard beside it.</summary>
        public static readonly Vector3 Terminal = new(6.5f, 95.67f, -461.6f);
        public static readonly Vector3 SentientConditioning = new(6.5f, 95.67f, -470f);

        /// <summary>The Bane teleporter in the service room under Sentient Conditioning, and where Slocombe comes in.</summary>
        public static readonly Vector3 BaneTeleporter = new(-57.5f, 65.07f, -481.25f);
        public static readonly Vector3 SlocombeAt = new(-53f, 65.07f, -481.25f);

        /// <summary>The Atta Laboratory: its middle, where the bomb is set, and the canisters round its cylinder.</summary>
        public static readonly Vector3 Laboratory = new(-233.5f, 96.8f, -145.25f);
        public static readonly Vector3 LabBombAt = new(-226f, 96.83f, -152f);
        public static readonly Vector3[] Canisters =
        {
            new(-221.5f, 96.85f, -145f), new(-245.5f, 96.8f, -145f), new(-233.5f, 96.74f, -133f), new(-233.5f, 96.84f, -157f)
        };

        /// <summary>The Atta Queen of What Makes Them Tick, in the laboratory's north-west corner.</summary>
        public static readonly Vector3 AttaQueenAt = new(-250f, 96.24f, -128f);

        /// <summary>The Atta Observatory: the end of its walkway over the pit, the pit's floor and its four doors, the west corridor.</summary>
        public static readonly Vector3 ArenaMark = new(238.5f, 105.27f, -175f);
        public static readonly Vector3 PitCenter = new(238.5f, 81.07f, -145f);
        public static readonly Vector3[] PitDoors = { new(222f, 81.07f, -145f), new(255f, 81.07f, -145f), new(238.5f, 81.07f, -125f), new(238.5f, 81.07f, -165f) };
        public static readonly Vector3 BrannCorridor = new(175f, 105.67f, -145f);
        public static readonly Vector3[] BrannSpots =
        {
            new(175f, 105.67f, -145f), new(172.32f, 105.67f, -139.95f), new(177.6f, 105.67f, -150f),
            new(175.6f, 106.07f, -134.8f), new(175.73f, 106.21f, -155.1f), new(172f, 105.67f, -150f)
        };
        public static readonly Vector3 SupervisorAt = new(168f, 105.67f, -145f);

        /// <summary>Information Extraction: the round hall's middle, where the Enslaver comes; the queen at its back, and her egg.</summary>
        public static readonly Vector3 Hall = new(6.5f, 78.27f, 160f);
        public static readonly Vector3 EnslaverAt = new(6.34f, 78.27f, 148.58f);
        public static readonly Vector3 QueenDevice = new(6.5f, 78.27f, 195f);
        public static readonly Vector3 QueenVoice = new(6.5f, 78.27f, 190f);
        public static readonly Vector3 EggAt = new(6.5f, 78.27f, 183f);

        /// <summary>
        /// How far down the queen's device stands in the floor under <see cref="QueenDevice"/>: as the
        /// Ojasa hive's (OjasaHiveContent.ShockingDeviceSunk), so lowered she is in reach.
        /// </summary>
        public const float QueenDeviceSunk = OjasaHiveContent.ShockingDeviceSunk;
        public static Vector3 QueenDeviceModel => QueenDevice - new Vector3(0f, QueenDeviceSunk, 0f);

        /// <summary>The hall's four Enslaver cells (ArchBaneGenObjEnslaverCellV01), suspended over its floor: where each is, and its yaw.</summary>
        public static readonly (Vector3 At, float Yaw)[] Cells =
        {
            (new Vector3(-14f, 81f, 190.75f), 1.5707964f), (new Vector3(27f, 81f, 190.75f), -1.5707964f),
            (new Vector3(27.18f, 81f, 110.75f), -1.5707964f), (new Vector3(-14.25f, 81f, 110.75f), 1.5707964f)
        };

        /// <summary>Where a player put in a cell stands: its floor.</summary>
        public static Vector3 InCell(int cell) => Cells[cell].At + new Vector3(0f, 0.4f, 0f);

        #endregion

        #region Rows

        public enum TargetCategoryRow : uint { Hostile = 0, Friendly = 1 }

        public sealed record Beast(uint Id, string Comment, uint ClassId, TargetCategoryRow Faction, uint Level, uint Hp,
            uint Armor, uint NameId, uint RunSpeed, uint WalkSpeed, params uint[] Actions);

        public sealed record Act(uint Id, string Description, uint ActionId, uint ArgId, double RangeMin, double RangeMax,
            uint Cooldown, uint Windup, uint MinDamage, uint MaxDamage, uint DamageType);

        public sealed record Spot(uint Id, uint Map, double X, double Y, double Z, double Rotation, uint RespawnTenths, double Radius,
            params (uint Creature, uint Min, uint Max)[] Slots);

        private const uint ThraxClass = 20757, GrenadierClass = 9354, TechnicianClass = 7043, CaretakerClass = 9244, LinkerClass = 9751,
            HunterClass = 10166, AttaSoldierClass = 7081, AttaQueenClass = 24087, RifleBossClass = 10504, TechnicianBossClass = 10502,
            EnslaverClass = 11134, BrannRedshirtClass = 7253, BrannNpcClass = 7776;

        // The world's attacks at these levels: the Crucible's Thrax (42-43) and the Abyss's Linker (42) and its channel; Guardian
        // Prominence's technician's gun, the Thrax lightning and rage, and the bosses' heal, turret and revive; the Pools' Howler.
        private const uint SoldierKick = 53027, SoldierGun = 53028, GrenadierLob = 53029, GrenadierRifle = 53030,
            CaretakerAttack = 53032, LinkerChestblast = 53010, LinkerHandBlast = 53011, LinkerChannel = 66001, TechnicianGun = 70030,
            HunterPet = 65036, ThraxLightning = 57029, ThraxRage = 61045, BossHeal = 62054, TechnicianHeal = 62049,
            TechnicianTurret = 65018, TechnicianRevive = 68083;

        public const uint HunterNet = 788101, HunterGun = 788102, BrannLightning = 788103, AttaSpit = 788104, AttaClaw = 788105,
            QueenClaw = 788106, SupervisorRifle = 788108, SupervisorKick = 788109, MasterGun = 788110, EnslaverBolt = 788111;

        public static readonly Act[] Actions =
        {
            new(HunterNet, "Hunter - Bane Conscription Facility hunter_net", 403, 1, 1, 40, 10000, 900, 80, 150, 13),
            new(HunterGun, "Hunter - Bane Conscription Facility weapon 1/244", 1, 244, 1, 20, 1500, 0, 240, 360, 1),
            new(BrannLightning, "Brann prisoner - Bane Conscription Facility lightning 452/1", 452, 1, 1, 30, 2500, 500, 140, 210, 13),
            new(AttaSpit, "Enraged Atta - Bane Conscription Facility atta_soldier_acid_spit", 479, 1, 1, 10, 5000, 0, 200, 400, 4),
            new(AttaClaw, "Enraged Atta - Bane Conscription Facility atta_soldier_melee", 478, 1, 0.5, 4, 1000, 0, 450, 900, 1),
            new(QueenClaw, "Atta Queen - Bane Conscription Facility claw 174/25", 174, 25, 0.5, 4, 2500, 0, 700, 1000, 1),
            new(SupervisorRifle, "Thrax Test Supervisor 1/79 (level 43)", 1, 79, 0.5, 30, 800, 0, 560, 840, 1),
            new(SupervisorKick, "Thrax Test Supervisor thrax_kick (level 43)", 397, 3, 0.5, 3, 10000, 333, 200, 300, 1),
            new(MasterGun, "Thrax Master Technician 1/296 (level 44)", 1, 296, 1, 20, 800, 0, 560, 840, 5),
            new(EnslaverBolt, "Enslaver Xahn weapon 1/241 (level 45)", 1, 241, 1, 60, 1333, 0, 900, 1300, 13)
        };

        public static readonly Beast[] Creatures =
        {
            new(Yamamoto, "Captain Akio Yamamoto - Boneyard Outpost", SwapsetMale, TargetCategoryRow.Friendly, 44, 8000, 0, 9303, 0, 0),
            new(Jawan, "Commander Jawan - Thunderhead Base", SwapsetMale, TargetCategoryRow.Friendly, 45, 8000, 0, 9525, 0, 0),
            new(Peacock, "Capt. Peacock - Bane Conscription Facility", SwapsetMale, TargetCategoryRow.Friendly, 44, 8000, 0, 9740, 0, 0),
            new(Slocombe, "Slocombe - Bane Conscription Facility", SwapsetMale, TargetCategoryRow.Friendly, 43, 8000, 0, 9745, 0, 0),
            new(Humphries, "Lt. Humphries - Bane Conscription Facility Atta pit", SwapsetMale, TargetCategoryRow.Friendly, 42, 8000, 0, 9746, 0, 0),
            new(Lukaz, "Lukaz - Bane Conscription Facility Brann prisoners", BrannNpcClass, TargetCategoryRow.Friendly, 42, 8000, 0, 9755, 0, 0),
            new(BrannPrisoner, "Brann Prisoner - Bane Conscription Facility", BrannRedshirtClass, TargetCategoryRow.Friendly, 42, 6000, 150, 9483, 9, 5,
                BrannLightning),
            new(Soldier, "Thrax Soldier - Bane Conscription Facility", ThraxClass, TargetCategoryRow.Hostile, 42, 7500, 200, 355, 9, 5,
                SoldierKick, SoldierGun),
            new(Grenadier, "Thrax Grenadier - Bane Conscription Facility", GrenadierClass, TargetCategoryRow.Hostile, 42, 7500, 200, 0, 9, 5,
                GrenadierLob, GrenadierRifle),
            new(Technician, "Thrax Technician - Bane Conscription Facility", TechnicianClass, TargetCategoryRow.Hostile, 43, 10905, 300, 8064, 9, 5,
                TechnicianGun, TechnicianHeal, TechnicianTurret, TechnicianRevive),
            new(Caretaker, "Caretaker - Bane Conscription Facility", CaretakerClass, TargetCategoryRow.Hostile, 43, 10905, 220, 364, 9, 5,
                CaretakerAttack),
            new(Linker, "Linker - Bane Conscription Facility", LinkerClass, TargetCategoryRow.Hostile, 43, 10905, 220, 414, 9, 5,
                LinkerChestblast, LinkerHandBlast, LinkerChannel),
            new(Hunter, "Hunter - Bane Conscription Facility", HunterClass, TargetCategoryRow.Hostile, 42, 6500, 190, 390, 9, 5,
                HunterNet, HunterGun, HunterPet),
            new(EnragedAtta, "Enraged Atta - Bane Conscription Facility", AttaSoldierClass, TargetCategoryRow.Hostile, 43, 11000, 220, 9320, 9, 5,
                AttaSpit, AttaClaw),
            new(AttaQueen, "Atta Queen - Bane Conscription Facility Atta Laboratory", AttaQueenClass, TargetCategoryRow.Hostile, 44, 30000, 400, 8092, 9, 5,
                QueenClaw),
            new(TestSupervisor, "Thrax Test Supervisor - Bane Conscription Facility Atta Observatory", RifleBossClass, TargetCategoryRow.Hostile, 43, 22000, 420,
                10365, 9, 5, SupervisorRifle, SupervisorKick, ThraxLightning, ThraxRage),
            new(MasterTechnician, "Thrax Master Technician - Bane Conscription Facility Atta Laboratory", TechnicianBossClass, TargetCategoryRow.Hostile, 44,
                24000, 430, 9865, 9, 5, MasterGun, BossHeal, TechnicianTurret, TechnicianRevive),
            new(Enslaver, "Enslaver Xahn - Bane Conscription Facility Information Extraction", EnslaverClass, TargetCategoryRow.Hostile, 45, 60000, 500,
                9708, 9, 5, EnslaverBolt)
        };

        private static Slot[] Uniform(uint hair, uint face, uint skin, uint weapon) => new[]
        {
            new Slot(2, OfficerBoots, OfficerBlue), new Slot(13, weapon, 1), new Slot(14, hair, DarkHair),
            new Slot(15, OfficerTunic, OfficerBlue), new Slot(16, OfficerLegs, OfficerBlue), new Slot(17, face, skin)
        };

        /// <summary>Slocombe's: a sapper's kit, his trade being things that go off.</summary>
        private static Slot[] Sapper(uint hair, uint face, uint skin) => new[]
        {
            new Slot(2, SapperBoots, OfficerBlue), new Slot(13, PistolRedshirt, 1), new Slot(14, hair, DarkHair),
            new Slot(15, SapperTorso, OfficerBlue), new Slot(16, SapperLegs, OfficerBlue), new Slot(17, face, skin)
        };

        public static readonly (uint Creature, Slot[] Look)[] Looks =
        {
            (Yamamoto, Uniform(3663, 24032, SkinMedium, PistolRedshirt)),
            (Jawan, Uniform(9782, 24020, SkinMedium, RifleAvatar)),
            (Peacock, Uniform(9784, 24020, SkinLight, RifleAvatar)),
            (Slocombe, Sapper(9782, 24032, SkinLight)),
            (Humphries, Uniform(3663, 24020, SkinLight, PistolRedshirt)),
            // A Hunter's shield in its weapon slot, as every Hunter has it (HunterShields).
            (Hunter, new[] { new Slot(HunterShields.WeaponSlot, HunterShields.Shield, HunterShields.Color) })
        };

        /// <summary>Who speaks which package.</summary>
        public static readonly (uint Creature, uint Package, string Comment)[] Packages =
        {
            (Yamamoto, YamamotoPackage, "Captain Akio Yamamoto - Boneyard Outpost"),
            (Jawan, JawanPackage, "Commander Jawan - Thunderhead Base"),
            (Peacock, PeacockPackage, "Capt. Peacock - Bane Conscription Facility"),
            (Slocombe, SlocombePackage, "Slocombe - Bane Conscription Facility"),
            (Humphries, HumphriesPackage, "Lt. Humphries - Bane Conscription Facility"),
            (Lukaz, LukazPackage, "Lukaz - Bane Conscription Facility")
        };

        public const uint NpcRespawn = 200, HostileRespawn = 3000, NamedRespawn = 6000;

        public const uint PeacockPool = 788201, YamamotoPool = 788202, JawanPool = 788203, AttaQueenPool = 788212, MasterTechnicianPool = 788213;

        /// <summary>The facility's pools, and its people's in the Ashen Desert and Thunderhead.</summary>
        public static readonly Spot[] Pools =
        {
            new(PeacockPool, Facility, PeacockAt.X, PeacockAt.Y, PeacockAt.Z, 3.1, NpcRespawn, 0, (Peacock, 1, 1)),
            new(YamamotoPool, AshenDesert, YamamotoAt.X, YamamotoAt.Y, YamamotoAt.Z, -2.4, NpcRespawn, 0, (Yamamoto, 1, 1)),
            new(JawanPool, Thunderhead, JawanAt.X, JawanAt.Y, JawanAt.Z, 0.8, NpcRespawn, 0, (Jawan, 1, 1)),
            // Sentient Conditioning: Hunters at its terminal.
            new(788204, Facility, SentientConditioning.X, SentientConditioning.Y, SentientConditioning.Z, 0, HostileRespawn, 3, (Hunter, 2, 2)),
            // The yard before the HQ: Hunters with the seed's soldiers.
            new(788205, Facility, Yard.X, Yard.Y, Yard.Z, 3.1, HostileRespawn, 4, (Hunter, 1, 2)),
            // The Atta Laboratory: its Enraged Atta, its queen, and the Master Technician on the south walkway.
            new(788210, Facility, -220, 96.24, -130, 2.4, HostileRespawn, 3, (EnragedAtta, 2, 2)),
            new(788211, Facility, -247, 96.25, -162, -0.8, HostileRespawn, 3, (EnragedAtta, 2, 2)),
            new(AttaQueenPool, Facility, AttaQueenAt.X, AttaQueenAt.Y, AttaQueenAt.Z, 2.4, NamedRespawn, 0, (AttaQueen, 1, 1)),
            new(MasterTechnicianPool, Facility, -233.5, 105.27, -205, 0, NamedRespawn, 0, (MasterTechnician, 1, 1)),
            // The Atta Observatory: Hunters on its walkway, and the Enraged Atta kept in its pit.
            new(788214, Facility, 238.5, 105.27, -220, 0, HostileRespawn, 3, (Hunter, 2, 2)),
            new(788215, Facility, 250, 81.07, -130, 3.1, HostileRespawn, 4, (EnragedAtta, 2, 2))
        };

        /// <summary>The seed's Ashen Desert Bane on the map, and the facility's own that stand in for them.</summary>
        public static readonly (uint Seed, uint Ours)[] Recast =
        {
            (531008, Soldier), (531009, Grenadier), (531010, Technician), (531011, Caretaker), (531014, Linker)
        };

        /// <summary>The seed's pools on the map whose Bane the facility's own are now.</summary>
        public static readonly uint[] SeedPools =
        {
            531064, 531065, 531066, 531067, 531068, 531069, 531070, 531071, 531072, 531073, 531074, 531075, 531076, 531077,
            531078, 531079, 531080, 531081, 531082, 531083, 531084
        };

        #endregion

        #region Up and Down

        public static IEnumerable<string> Up()
        {
            foreach (var a in Actions)
                yield return "INSERT INTO creature_action (id, description, action_id, action_arg_id, range_min, range_max, cooldown, windup, min_damage, max_damage, damage_type) " +
                    $"SELECT {a.Id}, {S(a.Description)}, {a.ActionId}, {a.ArgId}, {N(a.RangeMin)}, {N(a.RangeMax)}, {a.Cooldown}, {a.Windup}, {a.MinDamage}, {a.MaxDamage}, {a.DamageType} " +
                    $"FROM entityclass e WHERE e.id = {ThraxClass} AND NOT EXISTS (SELECT 1 FROM creature_action x WHERE x.id = {a.Id});";

            foreach (var c in Creatures)
            {
                var actions = c.Actions.Concat(Enumerable.Repeat(0U, 8)).Take(8).ToArray();
                var actionsThere = string.Concat(c.Actions.Select(id => $" AND EXISTS (SELECT 1 FROM creature_action a WHERE a.id = {id})"));

                yield return "INSERT INTO creature (id, comment, class_id, faction, level, max_hp, name_id, run_speed, walk_speed, " +
                    "action1, action2, action3, action4, action5, action6, action7, action8) " +
                    $"SELECT {c.Id}, {S(c.Comment)}, {c.ClassId}, {(uint)c.Faction}, {c.Level}, {c.Hp}, {c.NameId}, {c.RunSpeed}, {c.WalkSpeed}, {string.Join(", ", actions)} " +
                    $"FROM entityclass e WHERE e.id = {c.ClassId}{actionsThere} AND NOT EXISTS (SELECT 1 FROM creature x WHERE x.id = {c.Id});";

                yield return "INSERT INTO creature_stat (id, body, mind, spirit, health, armor) " +
                    $"SELECT {c.Id}, 15, 15, 15, {c.Hp}, {c.Armor} FROM creature c WHERE c.id = {c.Id} " +
                    $"AND NOT EXISTS (SELECT 1 FROM creature_stat x WHERE x.id = {c.Id});";
            }

            foreach (var (creature, look) in Looks)
                foreach (var sql in Change(creature, new Slot[0], look))
                    yield return sql;

            foreach (var (creature, package, comment) in Packages)
                yield return $"INSERT INTO npc_package (id, package_id, comment) SELECT {creature}, {package}, {S(comment)} " +
                    $"FROM creature c WHERE c.id = {creature} AND NOT EXISTS (SELECT 1 FROM npc_package x WHERE x.id = {creature});";

            foreach (var p in Pools)
                yield return SpawnPool(p.Id, p.Map, p.X, p.Y, p.Z, p.Rotation, p.RespawnTenths, p.Radius, p.Slots);

            // The seed's Ashen Desert Bane, levels 39 and 40, are the facility's own.
            foreach (var sql in RecastPools(Recast))
                yield return sql;

            foreach (var sql in MissionRows())
                yield return sql;
        }

        public static IEnumerable<string> Down()
        {
            foreach (var sql in InstanceMissionSql.Remove(Revision, Missions))
                yield return sql;

            foreach (var sql in RecastPools(Recast.Select(r => (r.Ours, r.Seed)).ToArray()))
                yield return sql;

            foreach (var p in Pools)
                yield return $"DELETE FROM spawnpool WHERE id = {p.Id} AND creature_1_Id = {p.Slots[0].Creature};";

            foreach (var (creature, package, _) in Packages)
                yield return $"DELETE FROM npc_package WHERE id = {creature} AND package_id = {package};";

            yield return $"DELETE FROM creature_appearance WHERE id IN ({string.Join(", ", Looks.Select(l => l.Creature))});";

            foreach (var c in Creatures)
            {
                yield return $"DELETE FROM creature_stat WHERE id = {c.Id};";
                yield return $"DELETE FROM creature WHERE id = {c.Id} AND name_id = {c.NameId} " +
                    $"AND NOT EXISTS (SELECT 1 FROM spawnpool p WHERE {c.Id} IN (p.creature_1_Id, p.creature_2_Id, p.creature_3_Id, p.creature_4_Id, p.creature_5_Id, p.creature_6_Id));";
            }

            foreach (var a in Actions)
                yield return $"DELETE FROM creature_action WHERE id = {a.Id};";
        }

        /// <summary>The seed's pools on the map, each slot of one row put to the other, where that row is there.</summary>
        private static IEnumerable<string> RecastPools((uint From, uint To)[] pairs)
        {
            var pools = string.Join(", ", SeedPools);

            foreach (var (from, to) in pairs)
                for (var slot = 1; slot <= 6; slot++)
                    yield return $"UPDATE spawnpool SET creature_{slot}_Id = {to} WHERE id IN ({pools}) AND map_context_id = {Facility} " +
                        $"AND creature_{slot}_Id = {from} AND EXISTS (SELECT 1 FROM creature c WHERE c.id = {to});";
        }

        internal static string SpawnPool(uint id, uint map, double x, double y, double z, double rotation, uint respawn, double radius,
            params (uint Creature, uint Min, uint Max)[] creatures)
        {
            var slots = creatures.Concat(Enumerable.Repeat((Creature: 0U, Min: 0U, Max: 0U), 6)).Take(6).ToArray();
            var there = string.Concat(creatures.Skip(1).Select(s => $" AND EXISTS (SELECT 1 FROM creature x WHERE x.id = {s.Creature})"));

            return "INSERT INTO spawnpool (id, mode, anim_type, respown_time, pos_x, pos_y, pos_z, rotation, map_context_id, " +
                "creature_1_Id, creature_1_min_count, creature_1_max_count, creature_2_Id, creature_2_min_count, creature_2_max_count, " +
                "creature_3_Id, creature_3_min_count, creature_3_max_count, creature_4_Id, creature_4_min_count, creature_4_max_count, " +
                "creature_5_Id, creature_5_min_count, creature_5_max_count, creature_6_Id, creature_6_min_count, creature_6_max_count, radius) " +
                $"SELECT {id}, 0, 0, {respawn}, {N(x)}, {N(y)}, {N(z)}, {N(rotation)}, {map}, " +
                string.Join(", ", slots.Select(s => $"{s.Creature}, {s.Min}, {s.Max}")) + $", {N(radius)} " +
                $"FROM creature c WHERE c.id = {creatures[0].Creature}{there} AND NOT EXISTS (SELECT 1 FROM spawnpool x WHERE x.id = {id});";
        }

        #endregion

        #region Missions

        private const string Design = "user-supplied: NCSoft, dd_Arieki_Ligo_AshenDesert_Instance_BaneConscription.doc";
        private const string Wiki = "user-supplied: Tabula Rasa wiki (TaRapedia), Bane Conscription Facility";

        // Experience and credits ours, as Guardian Prominence's and Purgas Station's at these levels.
        public const uint LockdownExperience = 40000, LockdownCredits = 2000, RaidExperience = 130000, RaidCredits = 7800,
            BiolabExperience = 150000, BiolabCredits = 8200, LionsDenExperience = 150000, LionsDenCredits = 8200,
            TickExperience = 140000, TickCredits = 8000, QueenExperience = 200000, QueenCredits = 10000;

        // The rewards to choose from, ours: the world's rare (RAR) weapons and armor for these levels.
        public const uint ShotgunPhysical = 11962;      // Weapon_Avatar_Shotgun_v1_Physical_RAR_42_to_46
        public const uint PropellantFire = 12066;       // Weapon_Avatar_PropellantGun_Fire_RAR_42_to_46
        public const uint InjectionElectric = 12150;    // Weapon_Avatar_InjectionGun_Electric_RAR_42_to_46
        public const uint ShotgunEmp = 11988;           // Weapon_Avatar_Shotgun_v1_EMP_RAR_42_to_46
        public const uint MotorAssistHelmet = 32029;    // Armor_T1_MotorAssist_V08_RAR_Helmet_43_to_47
        public const uint MotorAssistVest = 45888;      // Armor_T1_MotorAssist_V09_RAR_Vest_43_to_47
        public const uint TorqueshellPhysical = 12110;  // Weapon_Avatar_Torqueshell_Rifle_Physical_RAR_43_to_47
        public const uint MachineGunPhysical = 12018;   // Weapon_Avatar_MachineGun_Physical_RAR_43_to_47
        public const uint QueenVestV08 = 111134;        // Armor_T1_MotorAssist_V08_RAR_Vest_43_to_47, beside the facility's mission items
        public const uint QueenVestV11 = 111248;        // Armor_T1_MotorAssist_V11_RAR_Vest_43_to_47
        public const uint PolarityElectric = 12140;     // Weapon_Avatar_PolarityGun_Electric_RAR_43_to_47
        public const uint TorqueshellLaser = 12122;     // Weapon_Avatar_Torqueshell_Rifle_Laser_RAR_43_to_47

        private static IEnumerable<string> MissionRows()
        {
            var sql = new List<string>();
            LockdownRows(sql);
            RaidRows(sql);
            BlastTheBiolabRows(sql);
            LionsDenRows(sql);
            WhatMakesThemTickRows(sql);
            SaveTheQueenRows(sql);
            return sql;
        }

        /// <summary>Yamamoto's, at the Boneyard Outpost: to Peacock, at the AFS camp in the facility's way in; he takes it.</summary>
        private static void LockdownRows(List<string> sql)
        {
            var mission = new InstanceMissionSql(sql, Revision, Lockdown, "Lockdown the Conscription Facility", 13394, Yamamoto, Peacock, 42, Category);
            mission.Reward(LockdownExperience, LockdownCredits);
            var scene = Scene(events: false);

            mission.Objective(Rendezvous, 14058, 14059, 1, MissionObjectiveState.Incomplete);
            mission.Transition(Rendezvous);
            mission.Conversation(Rendezvous, PeacockPackage);
            mission.Action(Rendezvous, 1, MissionActionKind.GrantReward, reward: 1);

            Marker(mission, scene, Rendezvous, 1, DesertEntrance, AshenDesert, 15);
            Marker(mission, scene, Rendezvous, 2, PeacockAt, Facility, 8);
            Evidence(mission, "Captain Akio Yamamoto (name9303), whom the wiki has give it outside the facility and the client's What " +
                "Makes Them Tick puts at the Boneyard Outpost, gives it there; Capt. Peacock (name9740, package1928: 'You got here just " +
                "in time!') takes it at the AFS camp in the facility's way in, by its field medic.");
            mission.Enable(scene);
        }

        /// <summary>Peacock's: the force field across the HQ's front door blown, the alarm's terminal hacked; radioed in.</summary>
        private static void RaidRows(List<string> sql)
        {
            var mission = new InstanceMissionSql(sql, Revision, Raid, "Raid the Conscription Facility", 13379, Peacock, null, 42, Category);
            mission.Reward(RaidExperience, RaidCredits);
            mission.Prerequisite(Lockdown);
            mission.RadioTurnIn();
            var scene = Scene();

            mission.Objective(BombField, 14011, 14012, 1, MissionObjectiveState.Incomplete);
            mission.Objective(HackTerminal, 14013, 14014, 2);

            mission.Transition(BombField);
            mission.Progress(BombField, MissionProgressEventKind.ScenarioEvent, FieldDown, counter: Scenario);
            mission.RevealAndActivate(BombField, HackTerminal);

            // An object's conversation is the object's interaction (MissionApplication.TryApplyDialogue).
            mission.Transition(HackTerminal);
            mission.Progress(HackTerminal, MissionProgressEventKind.InteractionUsed, KeyboardClass);
            mission.Action(HackTerminal, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Scenario(Scenario, "The front force field down", FieldDown);
            Marker(mission, scene, BombField, 1, FieldBombAt, Facility, 5);
            Marker(mission, scene, HackTerminal, 1, Terminal, Facility, 4);
            Evidence(mission, "Capt. Peacock gives it; its end is by radio ('Standing down the alarm and hacking into the Bane security " +
                "system remotely now'). The design document's 'blow the force field': a Bane field across the research HQ's front door, " +
                "the way into the facility, blown with the Detonator (MisBCFBombs, template111195) Peacock hands over; then the terminal " +
                "(package1929, 'Area Secure - alarm standing down') by the remote terminal in Sentient Conditioning. The document's landing " +
                "pads are left out: the client's objectives have none.");
            mission.Enable(scene);
        }

        /// <summary>By radio: bio material and machine parts, the Bane teleporter, Slocombe's bomb in the Atta Laboratory; radioed in.</summary>
        private static void BlastTheBiolabRows(List<string> sql)
        {
            var mission = new InstanceMissionSql(sql, Revision, BlastTheBiolab, "Blast the Biolab", 13384, null, null, 42, Category);
            mission.Reward(BiolabExperience, BiolabCredits,
                selectableItems: Choice(ShotgunPhysical, PropellantFire, InjectionElectric, ShotgunEmp));
            mission.Prerequisite(Raid);
            var scene = Scene();

            mission.Objective(BioMaterials, 14064, 14065, 1, MissionObjectiveState.Incomplete);
            mission.Objective(MachineParts, 14066, 14067, 2, MissionObjectiveState.Incomplete);
            mission.Objective(Teleporter, 14068, 14069, 3, MissionObjectiveState.Incomplete);
            mission.Objective(GiveMaterials, 14070, 14071, 4);
            mission.Objective(BlastLab, 14073, 14074, 5);

            mission.Transition(BioMaterials);
            mission.Progress(BioMaterials, MissionProgressEventKind.ItemAcquired, BioClass, target: BioWanted);
            mission.Transition(MachineParts);
            mission.Progress(MachineParts, MissionProgressEventKind.ItemAcquired, PartsClass, target: PartsWanted);

            mission.Transition(Teleporter);
            mission.Progress(Teleporter, MissionProgressEventKind.ScenarioEvent, TeleporterOn, counter: Scenario);
            mission.RevealAndActivate(Teleporter, GiveMaterials);

            mission.Transition(GiveMaterials);
            mission.Conversation(GiveMaterials, SlocombePackage);
            mission.Action(GiveMaterials, 1, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("slocombe-takes-bio", BlastTheBiolab, "bio", BioWanted, MissionItemScope.CharacterOwned));
            mission.Action(GiveMaterials, 2, MissionActionKind.ConsumeMissionItem,
                itemIntent: new ConsumeMissionItemIntent("slocombe-takes-parts", BlastTheBiolab, "parts", PartsWanted, MissionItemScope.CharacterOwned));
            mission.RevealAndActivate(GiveMaterials, BlastLab, 3);

            mission.Transition(BlastLab);
            mission.Progress(BlastLab, MissionProgressEventKind.ScenarioEvent, LabDestroyed, counter: Scenario);
            mission.Action(BlastLab, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Scenario(Scenario, "Blast the Biolab", TeleporterOn, LabDestroyed);
            mission.Channels(MissionChannel.Radio, MissionChannel.Radio, MissionOfferSourceDefinition.MissionRewarded(Raid),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Facility));
            Marker(mission, scene, BioMaterials, 1, Yard, Facility, 40);
            Marker(mission, scene, MachineParts, 1, Yard, Facility, 40);
            Marker(mission, scene, Teleporter, 1, BaneTeleporter, Facility, 4);
            Marker(mission, scene, GiveMaterials, 1, SlocombeAt, Facility, 6);
            Marker(mission, scene, BlastLab, 1, LabBombAt, Facility, 5);
            scene.Items = new List<MissionItemBinding>
            {
                new("bio", BioTemplate, MissionItemScope.CharacterOwned, BioWanted,
                    MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                    Drop: new MissionItemDropDefinition(Organic, BioMaterials, Facility, 50, 1)),
                new("parts", PartsTemplate, MissionItemScope.CharacterOwned, PartsWanted,
                    MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain, MissionItemCleanupDisposition.Retain,
                    Drop: new MissionItemDropDefinition(Mechanical, MachineParts, Facility, 50, 1))
            };
            Evidence(mission, "The wiki's Bane CommLink Terminal offers it: here by radio once Raid the Conscription Facility is in, and on " +
                "coming into the facility; radioed in ('There is massive Atta activity being detected in the eastern wing'). Five Bane Bio " +
                "Material (template111198) from the facility's Thrax soldiers, grenadiers and Hunters and five Bane Machine Parts " +
                "(template111197) from its technicians, caretakers and Linkers, one in two (their stacks of five); the design document's " +
                "Bane teleporter 'hidden in a side chamber', in the service room under Sentient Conditioning, switched on with both in " +
                "hand; Slocombe (name9745, package1933) beamed in by it, who takes them and hands over the Detonator; set in the Atta " +
                "Laboratory, it takes its canisters down. The client's sixth objective, a hidden counter, is left out.");
            mission.Enable(scene);
        }

        /// <summary>By radio: to the Atta Observatory in five minutes; Humphries in the pit, the Brann on its west side; radioed in.</summary>
        private static void LionsDenRows(List<string> sql)
        {
            var mission = new InstanceMissionSql(sql, Revision, LionsDen, "Into the Lion's Den", 13389, null, null, 43, Category);
            mission.Reward(LionsDenExperience, LionsDenCredits,
                selectableItems: Choice(MotorAssistHelmet, MotorAssistVest, TorqueshellPhysical, MachineGunPhysical));
            mission.Prerequisite(BlastTheBiolab);
            var scene = Scene();

            mission.Objective(GetToArena, 14300, 14301, 1, MissionObjectiveState.Incomplete);
            mission.Objective(Master, 14302, 14303, 2);
            mission.Objective(HelpHumphries, 14304, 14305, 3, required: false);
            mission.Objective(HelpBrann, 14309, 14310, 4, required: false);
            mission.Objective(SpeakHumphries, 14306, 14307, 5, required: false);
            mission.Objective(SpeakLukaz, 14311, 14312, 6, required: false);

            mission.Transition(GetToArena);
            mission.Progress(GetToArena, MissionProgressEventKind.ScenarioEvent, ArrivedInTime, counter: Scenario);
            // The master objective is the client's hidden one: taken up, never shown (HiddenObjectiveIds).
            mission.RevealAndActivate(GetToArena, Master);
            mission.RevealAndActivate(GetToArena, HelpHumphries, 3);
            mission.RevealAndActivate(GetToArena, HelpBrann, 5);
            mission.Transition(GetToArena, 2, MissionObjectiveState.Failed);
            mission.Timer(GetToArena, ArenaSeconds, 2);

            mission.Transition(Master);
            mission.Progress(Master, MissionProgressEventKind.ScenarioEvent, Thanked, counter: Scenario);
            mission.Action(Master, 1, MissionActionKind.GrantReward, reward: 1);
            mission.Transition(Master, 2, MissionObjectiveState.Failed);
            mission.Progress(Master, MissionProgressEventKind.ScenarioEvent, AllLost, counter: Scenario, transition: 2);

            mission.Transition(HelpHumphries);
            mission.Progress(HelpHumphries, MissionProgressEventKind.ScenarioEvent, HumphriesSaved, counter: Scenario);
            mission.RevealAndActivate(HelpHumphries, SpeakHumphries);
            mission.Transition(HelpHumphries, 2, MissionObjectiveState.Failed);
            mission.Progress(HelpHumphries, MissionProgressEventKind.ScenarioEvent, HumphriesLost, counter: Scenario, transition: 2);

            mission.Transition(HelpBrann);
            mission.Progress(HelpBrann, MissionProgressEventKind.ScenarioEvent, BrannSaved, counter: Scenario);
            mission.RevealAndActivate(HelpBrann, SpeakLukaz);
            mission.Transition(HelpBrann, 2, MissionObjectiveState.Failed);
            mission.Progress(HelpBrann, MissionProgressEventKind.ScenarioEvent, BrannLost, counter: Scenario, transition: 2);

            mission.Transition(SpeakHumphries);
            mission.Conversation(SpeakHumphries, HumphriesPackage);
            mission.Transition(SpeakLukaz);
            mission.Conversation(SpeakLukaz, LukazPackage);

            mission.Scenario(Scenario, "The Atta Observatory", ArrivedInTime, HumphriesSaved, BrannSaved, HumphriesLost, BrannLost, Thanked, AllLost);
            mission.Channels(MissionChannel.Radio, MissionChannel.Radio, MissionOfferSourceDefinition.MissionRewarded(BlastTheBiolab),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Facility));
            scene.HiddenObjectiveIds = new List<uint> { Master };
            Marker(mission, scene, GetToArena, 1, ArenaMark, Facility, 10);
            Marker(mission, scene, HelpHumphries, 1, PitCenter, Facility, 20);
            Marker(mission, scene, HelpBrann, 1, BrannCorridor, Facility, 12);
            Marker(mission, scene, SpeakHumphries, 1, PitCenter, Facility, 8);
            Marker(mission, scene, SpeakLukaz, 1, BrannCorridor, Facility, 8);
            Evidence(mission, "The wiki's Bane CommLink Terminal offers it: here by radio once Blast the Biolab is in, and on coming into " +
                "the facility; radioed in ('You did what you could to save the prisoners there'). The arena room is the Atta Observatory " +
                "(ArchBaneIndustrialChunnelRoomArenaV01): five minutes to the end of its walkway over the pit ('double time it ... before " +
                "the Enslaver makes it there'); then Lt. Humphries (name9746, package1936) in the pit with Enraged Atta loosed on him, and " +
                "six Brann prisoners (name9483) under Lukaz (name9755, package1934) on its west side, under a Thrax Test Supervisor " +
                "(name10365). Each is saved with those against it dead, or lost when the Enslaver's time is up ('I doubt you'll have time " +
                "to save both'); one saved and heard is the client's hidden master objective, both lost fail it. Three of Lukaz's men " +
                "follow whoever hears him ('I have 3 men that can help you along the way'). The design document's Lockdown, its other " +
                "choice, is the client's Lockdown the Conscription Facility, a rendezvous only.");
            mission.Enable(scene);
        }

        /// <summary>By radio: eight Enraged Atta and the Atta Queen in the Atta Laboratory, her DNA from her body; Yamamoto takes it.</summary>
        private static void WhatMakesThemTickRows(List<string> sql)
        {
            var mission = new InstanceMissionSql(sql, Revision, WhatMakesThemTick, "What Makes Them Tick", 14075, null, Yamamoto, 43, Category);
            mission.Reward(TickExperience, TickCredits);
            mission.Prerequisite(LionsDen);
            var scene = Scene(events: false);

            mission.Objective(KillEnragedAtta, 14080, 14081, 1, MissionObjectiveState.Incomplete, counterTextId: 14082);
            mission.Objective(KillAttaQueen, 14083, 14084, 2, MissionObjectiveState.Incomplete, counterTextId: 14085);

            mission.Transition(KillEnragedAtta);
            mission.Progress(KillEnragedAtta, MissionProgressEventKind.CreatureKilled, EnragedAtta, counter: 0, target: EnragedAttaWanted);

            // Her DNA from her body: the queen's voice at it, while she is dead in the copy (ConscriptionFacility).
            mission.Transition(KillAttaQueen);
            mission.Progress(KillAttaQueen, MissionProgressEventKind.InteractionUsed, QueenVoiceClass);
            mission.Action(KillAttaQueen, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Channels(MissionChannel.Radio, MissionChannel.Npc, MissionOfferSourceDefinition.MissionRewarded(LionsDen),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Facility));
            Marker(mission, scene, KillEnragedAtta, 1, Laboratory, Facility, 40);
            Marker(mission, scene, KillAttaQueen, 1, AttaQueenAt, Facility, 15);
            Marker(mission, scene, KillAttaQueen, 2, YamamotoAt, AshenDesert, 8);
            Evidence(mission, "Headquarters offers it in the wiki: here by radio once Into the Lion's Den is in, and on coming into the " +
                "facility; Captain Yamamoto takes it at the Boneyard Outpost, as its log has it. Eight Enraged Atta (Mutated Atta Soldier, " +
                "name9320) of the Atta Laboratory and the Observatory's pit, and the Atta Queen (Atta Hive Queen, name8092) in the " +
                "laboratory, the Atta it conscripts; her body gives her DNA ('You carefully obtain a DNA sample', package1937, through the " +
                "client's invisible Atta Queen, UsableNPCInvisibleHumanoid_AttaQueen26716).");
            mission.Enable(scene);
        }

        /// <summary>By radio: the Enslaver in Information Extraction, the queen and her egg; Yamamoto, then Jawan, who takes it.</summary>
        private static void SaveTheQueenRows(List<string> sql)
        {
            var mission = new InstanceMissionSql(sql, Revision, SaveTheQueen, "Save the Queen", 13399, null, Jawan, 44, Category);
            mission.Reward(QueenExperience, QueenCredits,
                selectableItems: Choice(QueenVestV08, QueenVestV11, PolarityElectric, TorqueshellLaser));
            mission.Prerequisite(LionsDen);
            var scene = Scene();

            mission.Objective(GoToExtraction, 14284, 14285, 1, MissionObjectiveState.Incomplete);
            mission.Objective(ProtectEgg, 14287, 14288, 2);
            mission.Objective(InteractQueen, 17309, 17310, 3);
            mission.Objective(EndSuffering, 17312, 17313, 4);
            mission.Objective(SecureEgg, 17323, 17324, 5);
            mission.Objective(ToYamamoto, 17326, 17327, 6);
            mission.Objective(ToJawan, 17337, 17338, 7);

            mission.Transition(GoToExtraction);
            mission.Progress(GoToExtraction, MissionProgressEventKind.ScenarioEvent, ReachedHall, counter: Scenario);
            mission.RevealAndActivate(GoToExtraction, ProtectEgg);

            mission.Transition(ProtectEgg);
            mission.Progress(ProtectEgg, MissionProgressEventKind.ScenarioEvent, EnslaverDead, counter: Scenario);
            mission.RevealAndActivate(ProtectEgg, InteractQueen);
            mission.Transition(ProtectEgg, 2, MissionObjectiveState.Failed);
            mission.Progress(ProtectEgg, MissionProgressEventKind.ScenarioEvent, EggLost, counter: Scenario, transition: 2);

            mission.Transition(InteractQueen);
            mission.Progress(InteractQueen, MissionProgressEventKind.InteractionUsed, QueenVoiceClass);
            mission.RevealAndActivate(InteractQueen, EndSuffering);

            mission.Transition(EndSuffering);
            mission.Progress(EndSuffering, MissionProgressEventKind.ScenarioEvent, QueenReleased, counter: Scenario);
            mission.RevealAndActivate(EndSuffering, SecureEgg);

            mission.Transition(SecureEgg);
            mission.Progress(SecureEgg, MissionProgressEventKind.InteractionUsed, QueenVoiceClass);
            mission.RevealAndActivate(SecureEgg, ToYamamoto);

            mission.Transition(ToYamamoto);
            mission.Conversation(ToYamamoto, YamamotoPackage);
            mission.RevealAndActivate(ToYamamoto, ToJawan);

            mission.Transition(ToJawan);
            mission.Conversation(ToJawan, JawanPackage);
            mission.Action(ToJawan, 1, MissionActionKind.GrantReward, reward: 1);

            mission.Scenario(Scenario, "Information Extraction", ReachedHall, EnslaverDead, EggLost, QueenReleased);
            mission.Channels(MissionChannel.Radio, MissionChannel.Npc, MissionOfferSourceDefinition.MissionRewarded(LionsDen),
                new MissionOfferSourceDefinition(MissionOfferSourceKind.ServerEvent, MissionOfferSourceDefinition.MapArrivalKey, Facility));
            Marker(mission, scene, GoToExtraction, 1, Hall, Facility, 30);
            Marker(mission, scene, ProtectEgg, 1, EggAt, Facility, 25);
            Marker(mission, scene, InteractQueen, 1, QueenVoice, Facility, 6);
            Marker(mission, scene, EndSuffering, 1, QueenVoice, Facility, 6);
            Marker(mission, scene, SecureEgg, 1, EggAt, Facility, 6);
            Marker(mission, scene, ToYamamoto, 1, YamamotoAt, AshenDesert, 8);
            Marker(mission, scene, ToJawan, 1, JawanAt, Thunderhead, 8);
            Evidence(mission, "Headquarters offers it in the wiki: here by radio once Into the Lion's Den is in, and on coming into the " +
                "facility; Commander Jawan (name9525, package1648) at Thunderhead Base takes it, after Captain Yamamoto (package1414). " +
                "The design document's Enslaver room: Information Extraction, the round hall behind the Enslaver Fortress, its four " +
                "suspended cells (ArchBaneGenObjEnslaverCellV01) and the queen at its back in her device " +
                "(UsableThreeStateAttaQueenControlDeviceV01). Enslaver Xahn (name9708) teleports in on its middle as a player comes in; " +
                "he puts players in its cells and turns his lightning on the queen's egg (UsableInertDestAttaQueeneggV01) where none " +
                "stands by it; the egg lost fails the second objective. Dead, the queen is lowered and heard (package1937, through " +
                "UsableNPCInvisibleHumanoid_AttaQueen26716); her device switched off ends her suffering; the egg secured.");
            mission.Enable(scene);
        }

        private static InstanceMissionSql.RewardItem[] Choice(params uint[] templates) =>
            templates.Select(template => new InstanceMissionSql.RewardItem(template, 1)).ToArray();

        /// <summary>An unnamed marker of the objective, the n-th of its own, on its map.</summary>
        private static void Marker(InstanceMissionSql mission, MissionSceneDefinition scene, uint objective, uint n, Vector3 at, uint map, double radius)
        {
            var id = MissionIndicator.UnnamedFrom + objective * 10 + n;
            mission.Indicator(objective, id, at.X, at.Y, at.Z, radius);
            scene.IndicatorMaps ??= new Dictionary<uint, Dictionary<uint, uint>>();
            if (!scene.IndicatorMaps.TryGetValue(objective, out var maps))
                scene.IndicatorMaps[objective] = maps = new Dictionary<uint, uint>();
            maps[id] = map;
        }

        private static MissionSceneDefinition Scene(bool events = true) => new()
        {
            Requirement = new CustomRequirement("character.starting-experience-completed"),
            Script = events ? "data.sequence" : null
        };

        private static void Evidence(InstanceMissionSql mission, string reconstruction)
        {
            mission.Evidence(1, MissionEvidenceSourceKind.Client, "trpython:data/generated/client/missionobjective.pyo_dis",
                "Client1.16.5 mission, objective, text and conversation identities.");
            mission.Evidence(2, MissionEvidenceSourceKind.Documentation, Design, "The design document: the rooms, the Enslaver's cells and the queen's egg.");
            mission.Evidence(3, MissionEvidenceSourceKind.Documentation, Wiki, "The wiki: the level (42-43) and the missions' givers.");
            mission.Evidence(4, MissionEvidenceSourceKind.Reconstruction, "ConscriptionFacilityContent", reconstruction);
        }

        #endregion
    }
}
