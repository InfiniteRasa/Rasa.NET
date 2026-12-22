using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using static Rasa.Services.Preloader.DynamicDropshipsContent;

namespace Rasa.Services.Preloader
{
    /// <summary>
    /// Ligo Thunderhead's control points as the Plateau's (<see cref="PlateauDynamicDropshipsContent"/>), the Pools'
    /// (<see cref="PoolsDynamicDropshipsContent"/>), the Marshes' (<see cref="MarshesDynamicDropshipsContent"/>), the
    /// Crucible's (<see cref="CrucibleDynamicDropshipsContent"/>) and the Ashen Desert's
    /// (<see cref="AshenDynamicDropshipsContent"/>): an AFS garrison by AFS dropship at a point the AFS hold, timed Bane
    /// assaults by dropship on it, an AFS relief ship; AFS sorties against a point the Bane hold, which cannot take it. All
    /// four points hold at the start (World DB control_point default owner 1, ControlPointSeed): Western Rim (CP 26),
    /// Eastern Rim (CP 27), Outpost Aurora (CP 28) and Fault Lever (CP 29). All four get a plan, as every point of the
    /// earlier zones.
    ///
    /// Ids: block 692500-692599 (World DB: free; the Plateau's 692001-692099, the Pools' 692101-692199, the Marshes'
    /// 692200-692299, the Crucible's 692300-692399, the Ashen Desert's 692400-692499; not the Thunderhead quests' 800xxx).
    /// AFS rows 692501-692503 (creature, creature_action, creature_stat; creature_appearance 692501-692502); garrison
    /// pools and their control_point_link rows 692501-692537.
    ///
    /// Migration 20271116000000 sorts after the Ashen Desert's dropships (20271114000000) and after every Thunderhead
    /// quest migration (20271115000000-20271115000970), so it may merge before or after them: the SQLite boot migrator
    /// (RasaDbContextBase.Initialize) runs Migrate(pending[i]) one by one, which rolls back every applied migration that
    /// sorts after the pending one (seen on a local server, 2026-11-03 and 2026-11-09).
    ///
    /// Sources:
    ///  - the four points: TaRapedia "Control Point" lists Western Rim, Eastern Rim, Outpost Aurora and Fault Lever for
    ///    Thunderhead; World DB control_point 26-29, all AFS at the start;
    ///  - Western Rim, Eastern Rim and Fault Lever are walled Bane camps (client map: ArchBaneOutpostWall*, the four Bane
    ///    mortar mounts round each, ArchBaneGenObjMortarlauncherBaseV01); upstream their Bane garrisons are the Thrax pools
    ///    and the mortars linked kind 1 (BaneMortars), suspended while the AFS hold them (three of the camps moved out of
    ///    navmesh pockets, PocketCamps). No AFS turrets there
    ///    (ControlPointTurrets has no mounts for CP 26, 27 or 29);
    ///  - Outpost Aurora is a fenced AFS base (client map: ArchHumOutpostFence*, ArchHumBaseGatesystem*, two towers, a
    ///    medical tent, a war tent) with nine AFS turret mounts (seven ControlPointTurrets, two FenceTurretBases; World DB 551249-551262, 551307-551310;
    ///    one moved off its radar, BoxedTurretPools) and a medical
    ///    vendor; the zone's quest hub Thunderhead Base is 265 m and more south of it (Captain Jacobs 800000, Commander
    ///    Darren 510040), outside every plan's reach;
    ///  - Field Sgt. Barnes 510043 (a mission giver, npc_package) stands on Eastern Rim's point and is linked to it (kind 2):
    ///    a service NPC of the point (ControlPoints.ServicePointOf), so an assault never fights him or counts him as
    ///    garrison and a Bane capture hides him until players take the point back, as the Ashen Desert's Linier. The
    ///    hospitals, token bankers and Outpost Aurora's medical vendor are vendors, so service NPCs already: no service
    ///    link (kind 7) is needed here;
    ///  - Fault Lever is the way into the Fault Lever instance (map_link 89 at (0.39, 323.6, -14.9), 50 m north of the point);
    ///  - the attackers are "2 to 4 levels over the Zone average" (zerias): Thunderhead's Bane are 40-41 (World DB rows
    ///    531101-531104, commander 531105 level 43), so the waves are the level 42-43 Thrax of the Crucible (531018-531021),
    ///    2 levels over, and the Howling Maw's level 46 Thrax Commander 531033, 3 levels over (no level 45 commander row;
    ///    the Abyss' level 44 one would be only 1 over). The zone has no Kael row (DB).
    /// Retail gives no timers, counts or places for this zone: they are ESTIMATE, as the Plateau's.
    /// Assaults run only while a player is on the map: an assault overdue by a whole period is put off
    /// to the first delay again (LandingZoneAssaults).
    /// </summary>
    public static class ThunderheadDynamicDropshipsContent
    {
        public const uint MapId = 1911;
        public const uint WesternRim = 26, EasternRim = 27, OutpostAurora = 28, FaultLever = 29;

        public const uint IdMin = 692500, IdMax = 692599;

        // Level 42-43 Thrax (the Crucible's rows) and the level 46 commander (the Howling Maw's, World DB). No Kael,
        // no Shield Drones (see the Plateau's waves).
        public const uint ThraxSoldier = 531018, ThraxGrenadier = 531019, ThraxTechnician = 531020,
            Caretaker = 531021, ThraxCommander = 531033;

        public const uint Rifleman = 692501, MachineGunner = 692502, Mech = 692503;

        // The Pools' wave table (ESTIMATE): 28-33 Bane with the commander.
        private static readonly Troop[][][] Waves =
        {
            new[] { new[] { new Troop(ThraxSoldier, 3, 4), new Troop(ThraxGrenadier, 1, 1) },
                    new[] { new Troop(ThraxSoldier, 3, 3), new Troop(ThraxGrenadier, 1, 1) } },
            new[] { new[] { new Troop(ThraxSoldier, 2, 3), new Troop(ThraxGrenadier, 2, 2), new Troop(Caretaker, 1, 1) },
                    new[] { new Troop(ThraxSoldier, 2, 3), new Troop(ThraxGrenadier, 1, 1), new Troop(ThraxTechnician, 1, 1) } },
            new[] { new[] { new Troop(ThraxSoldier, 4, 4), new Troop(Caretaker, 1, 1), new Troop(ThraxGrenadier, 0, 1) },
                    new[] { new Troop(ThraxSoldier, 2, 3), new Troop(ThraxGrenadier, 2, 2), new Troop(ThraxTechnician, 1, 1) } }
        };

        // As every earlier zone's (ESTIMATE there): 3 riflemen and a machine gunner; the sortie "a single AFS Mech and a
        // fire team of 3-4 flunkies" (IGN Vault / planettr, 2007-12).
        private static readonly Troop[] Relief = { new(Rifleman, 3, 3), new(MachineGunner, 1, 1) };
        // The fire team one over retail's 3-4, 4 riflemen and a machine gunner (ESTIMATE; see the Marshes').
        private static readonly Troop[] SortieSquad = { new(Mech, 1, 1), new(Rifleman, 4, 4), new(MachineGunner, 1, 1) };

        private static LandingZoneAssaultContent.Drop Toward(Vector3 at, Vector3 point) =>
            new(at, Math.Atan2(-(point.X - at.X), -(point.Z - at.Z)));

        // The points' positions (World DB control_point).
        private static readonly Vector3 WesternRimAt = new(-529.476f, 384.633f, 249.935f), EasternRimAt = new(677.953f, 370.565f, 201.213f),
            AuroraAt = new(735.462f, 384.425f, -207.972f), FaultLeverAt = new(1.63f, 324.48f, -65.413f);

        // Four points held at the start, as the Plateau's: every plan 45 min apart (the Plateau's period, ESTIMATE), the
        // first assaults 10 min apart from 15 min after the start (900, 1500, 2100, 2700 s), so that the zone's points are
        // not attacked at once. Eastern Rim (Barnes' point) and Outpost Aurora (the base by the quest hub) last, each with a
        // quiet first half hour, as the earlier zones' quest hubs. Sorties: 7.5 min after the Bane take a point, then
        // every 30 min (ESTIMATE, the Marshes').
        public static readonly Assault[] Assaults =
        {
            new()
            {
                MapId = ThunderheadDynamicDropshipsContent.MapId, PointId = WesternRim, FirstDelaySeconds = 900, SortieFirstDelaySeconds = 450,
                PeriodSeconds = 2700, WaveSeconds = 90, LifetimeSeconds = 900,
                // A walled Bane camp (client map): an inner wall (ArchBaneOutpostWallMinor*, x -549 to -509, z 226 to 274)
                // with its entrance on the east side (-509, 384.3, 246), inside an outer wall (ArchBaneOutpostWallMajor*,
                // x -558 to -462, z 188 to 284) with entrances east (-462, 383, 268) and south-east (-478, 383, 188); four
                // mortar mounts outside it (World DB 592254, 592256-592258; 592255 north is not linked). Drop 1 east of the
                // east entrance, 115 m from the point, 35 m from the mortar at (-433, 260); drop 2 east of the south-east
                // entrance, 100 m from the point, 32 m from the mortar at (-430, 222). Both on the navmesh, with a way to
                // the point at most 1.16 times the line, no wall of the cover file within 8 m (probe 2026-11-29). Places
                // ESTIMATE.
                Drops = new[] { Toward(new(-423.2f, 380.0f, 293.9f), WesternRimAt), Toward(new(-446.3f, 382.0f, 194.4f), WesternRimAt) },
                Waves = Waves, Boss = ThraxCommander, Relief = Relief, Sortie = SortieSquad,
                // No pad at the camp (client map): open ground between the two walls' east entrances, 44 m from the
                // point, 51 m from the token banker, 68 m from the hospital and 66 m from the
                // waypoint 323. The post in the outer ring south-east
                // of the inner wall (ESTIMATE).
                ReliefPad = Toward(new(-488.8f, 382.0f, 233.1f), WesternRimAt), ReliefPost = new(-501.2f, 383.1f, 221.7f)
            },
            new()
            {
                MapId = ThunderheadDynamicDropshipsContent.MapId, PointId = FaultLever, FirstDelaySeconds = 1500, SortieFirstDelaySeconds = 450,
                PeriodSeconds = 2700, WaveSeconds = 90, LifetimeSeconds = 900,
                // The Bane yard before the Fault Lever (client map: ArchBaneFaultLeverV01 at (0, 322, 12), the tunnel to
                // the instance's map link 89 at (0.39, 323.6, -14.9)): open to the south between the walls at z -110
                // (ArchBaneOutpostWallMajor*, x -112 to -48 and 16 to 112), mortar mounts 592262/592263/592266/592267
                // round the point. Drop 1 south of the wall's gap, 100 m from the point; drop 2 west, 80 m from it, on
                // the way to the barracks (ArchBaneOutpostBarracks (-100, 323, -10)); both 55 m and more from every
                // mortar mount and 90 m and more from the map link. On the navmesh, the way to the point straight (1.00
                // times the line), no wall within 8 m (probe 2026-11-29). Places ESTIMATE.
                Drops = new[] { Toward(new(1.6f, 325.2f, -165.4f), FaultLeverAt), Toward(new(-78.4f, 323.7f, -65.4f), FaultLeverAt) },
                Waves = Waves, Boss = ThraxCommander, Relief = Relief, Sortie = SortieSquad,
                // No pad (client map): the open floor east of the point, 32 m from it, 29 m from the nearest mortar
                // mount, 55 m from the hospital and 60 m from the map link. The post between the pad and the point
                // (ESTIMATE).
                ReliefPad = Toward(new(33.6f, 321.6f, -65.4f), FaultLeverAt), ReliefPost = new(12.7f, 323.6f, -70.0f)
            },
            new()
            {
                MapId = ThunderheadDynamicDropshipsContent.MapId, PointId = EasternRim, FirstDelaySeconds = 2100, SortieFirstDelaySeconds = 450,
                PeriodSeconds = 2700, WaveSeconds = 90, LifetimeSeconds = 900,
                // A walled Bane camp as Western Rim (client map): an inner wall (x 659 to 699, z 178 to 226) with its
                // entrance on the west side (659, 370, 206), inside an outer wall with entrances south (692, 368, 141) and
                // south-west (612, 368, 157); four mortar mounts round it (592274, 592275, 592277, 592278). Drop 1 south
                // of the south entrance, 105 m from the point, 30 m from the mortar at (683, 126); drop 2 west of the
                // camp, 100 m from the point, 41 m from the mortar at (599, 201). On the navmesh, the way to the point
                // at most 1.20 times the line, no wall within 8 m (probe 2026-11-29). Places ESTIMATE.
                Drops = new[] { Toward(new(678.0f, 363.0f, 96.2f), EasternRimAt), Toward(new(585.6f, 371.5f, 239.5f), EasternRimAt) },
                Waves = Waves, Boss = ThraxCommander, Relief = Relief, Sortie = SortieSquad,
                // No pad (client map): the outer ring's open ground south-west of the inner wall, 44 m from the point
                // and from the token banker, 46 m from the nearest mortar mount, 51 m from the point's
                // hospital teleporter 577 and 54 m from the hospital 326. The post
                // in the ring west of the inner wall (ESTIMATE).
                ReliefPad = Toward(new(646.8f, 368.4f, 170.1f), EasternRimAt), ReliefPost = new(642.6f, 368.5f, 194.2f)
            },
            new()
            {
                MapId = ThunderheadDynamicDropshipsContent.MapId, PointId = OutpostAurora, FirstDelaySeconds = 2700, SortieFirstDelaySeconds = 450,
                PeriodSeconds = 2700, WaveSeconds = 90, LifetimeSeconds = 900,
                // A fenced AFS base (client map: ArchHumOutpostFence*, x 673 to 841, z -246 to -134) with gates north
                // (725, 384, -154) and south (741, 384, -234) and nine AFS turret mounts on its corners, fence and
                // platform (ControlPointTurrets, FenceTurretBases). Drop 1 north-north-east of the north fence, 105 m
                // from the point, 34 m from the turret at (729, -126) (not due north: the client's floor there has a 1.23 m
                // step at (727, -115), zone readiness ClientFloor.Walk); drop 2 south of the south fence, 110 m from the
                // point, on the slope towards the local teleporter 546 to Thunderhead Base (93 m from it). Both 30 m and
                // more from every turret mount, on the navmesh, the way to the point at most 1.20 times the line, no wall
                // within 8 m (probe 2026-11-29). Places ESTIMATE.
                Drops = new[] { Toward(new(755.9f, 386.6f, -105.0f), AuroraAt), Toward(new(735.5f, 392.4f, -318.0f), AuroraAt) },
                Waves = Waves, Boss = ThraxCommander, Relief = Relief, Sortie = SortieSquad,
                // The base's own pad (ArchHumDropshipLandingpadV01 at (819, 384, -229)) is 86 m from the point and has a
                // map dropship on it (ArchHumGenVehicleDropship): the relief ship lands in the yard north of the point
                // instead, 32 m from it, 36 m from the hospital and from the nearest teleporter. The post between the pad
                // and the hospital (ESTIMATE).
                ReliefPad = Toward(new(735.5f, 384.4f, -176.0f), AuroraAt), ReliefPost = new(746.2f, 384.3f, -182.1f)
            }
        };

        /// <summary>The AFS garrison pools: id, point, what, where. All come and come back by AFS dropship.</summary>
        public static readonly (uint Id, uint Point, Troop Troop, Vector3 At, int RespawnTenths)[] Garrison =
        {
            // Western Rim: 10 riflemen, 2 machine gunners, 4 mechs, as the Crucible's Fort Intrepid: no AFS turrets. Places
            // inside the inner wall but one (in the outer ring by the south-east entrance), about 12 m and more from the point and
            // 15 m and more from the token banker (-538.4, 383.7, 221.4) and the hospital (-543.6, 384.1, 193.2); ESTIMATE, on
            // the navmesh, no wall within 8 m (probe 2026-11-29).
            (692501, WesternRim, new(Rifleman, 3, 3), new(-520.6f, 383.7f, 263.2f), 3000),
            (692502, WesternRim, new(Rifleman, 3, 3), new(-538.4f, 383.9f, 236.6f), 3000),
            (692503, WesternRim, new(Rifleman, 2, 2), new(-539.5f, 383.3f, 256.6f), 3000),
            (692504, WesternRim, new(Rifleman, 2, 2), new(-519.5f, 384.1f, 243.3f), 3000),
            (692505, WesternRim, new(MachineGunner, 1, 1), new(-531.8f, 383.4f, 261.7f), 3000),
            (692506, WesternRim, new(MachineGunner, 1, 1), new(-527.1f, 383.6f, 238.2f), 3000),
            (692507, WesternRim, new(Mech, 1, 1), new(-495.5f, 382.1f, 216.0f), 6000),
            (692508, WesternRim, new(Mech, 1, 1), new(-518.4f, 383.8f, 254.5f), 6000),
            (692509, WesternRim, new(Mech, 1, 1), new(-539.5f, 384.1f, 243.3f), 6000),
            (692510, WesternRim, new(Mech, 1, 1), new(-520.6f, 384.2f, 236.6f), 6000),
            // Eastern Rim: 10 riflemen, 2 machine gunners, 4 mechs, as Western Rim. Places inside the inner wall and in the
            // outer ring west and south of it, 13 m and more from Barnes on the point, 11 m and more from the token banker
            // (635.3, 370.1, 212.5) and the hospital (695.5, 369.3, 145.7); ESTIMATE, on the navmesh, no wall within 8 m.
            (692511, EasternRim, new(Rifleman, 3, 3), new(638.0f, 368.8f, 201.2f), 3000),
            (692512, EasternRim, new(Rifleman, 3, 3), new(648.4f, 369.4f, 213.5f), 3000),
            (692513, EasternRim, new(Rifleman, 2, 2), new(648.4f, 369.2f, 189.0f), 3000),
            (692514, EasternRim, new(Rifleman, 2, 2), new(646.0f, 369.2f, 201.2f), 3000),
            (692515, EasternRim, new(MachineGunner, 1, 1), new(669.1f, 370.1f, 214.5f), 3000),
            (692516, EasternRim, new(MachineGunner, 1, 1), new(648.0f, 369.1f, 181.2f), 3000),
            (692517, EasternRim, new(Mech, 1, 1), new(689.3f, 370.0f, 189.9f), 6000),
            (692518, EasternRim, new(Mech, 1, 1), new(662.6f, 368.3f, 164.3f), 6000),
            (692519, EasternRim, new(Mech, 1, 1), new(670.1f, 368.4f, 162.0f), 6000),
            (692520, EasternRim, new(Mech, 1, 1), new(680.5f, 370.2f, 188.4f), 6000),
            // Outpost Aurora: 8 riflemen, 2 machine gunners, 2 mechs, as a Plateau AFS point and the Crucible's Prometheus
            // Outpost: it has nine AFS turret mounts. Places inside the fence on the yard's floor, about 12 m and more from
            // the point and from the hospital, the token banker and the medical vendor; ESTIMATE, on the navmesh, no wall within
            // 8 m.
            (692521, OutpostAurora, new(Rifleman, 3, 3), new(708.0f, 385.6f, -202.5f), 3000),
            (692522, OutpostAurora, new(Rifleman, 3, 3), new(726.9f, 384.3f, -164.8f), 3000),
            (692523, OutpostAurora, new(Rifleman, 2, 2), new(704.3f, 384.4f, -176.9f), 3000),
            (692524, OutpostAurora, new(MachineGunner, 1, 1), new(732.3f, 384.3f, -223.7f), 3000),
            (692525, OutpostAurora, new(MachineGunner, 1, 1), new(751.2f, 384.0f, -211.1f), 3000),
            (692526, OutpostAurora, new(Mech, 1, 1), new(735.5f, 383.9f, -192.0f), 6000),
            (692527, OutpostAurora, new(Mech, 1, 1), new(723.5f, 383.9f, -208.0f), 6000),
            // Fault Lever: 10 riflemen, 2 machine gunners, 4 mechs, as Western Rim. Places on the yard's open floor round the
            // point, about 12 m and more from it and 33 m and more from the hospital (88.6, 323.1, -62.5) and the token banker
            // (59.6, 323.1, -99.1); ESTIMATE, on the navmesh, no wall within 8 m.
            (692528, FaultLever, new(Rifleman, 3, 3), new(27.1f, 323.2f, -90.9f), 3000),
            (692529, FaultLever, new(Rifleman, 3, 3), new(-23.8f, 323.2f, -90.9f), 3000),
            (692530, FaultLever, new(Rifleman, 2, 2), new(-33.7f, 322.1f, -58.4f), 3000),
            (692531, FaultLever, new(Rifleman, 2, 2), new(34.9f, 323.1f, -51.6f), 3000),
            (692532, FaultLever, new(MachineGunner, 1, 1), new(-18.2f, 323.4f, -45.6f), 3000),
            (692533, FaultLever, new(MachineGunner, 1, 1), new(17.2f, 323.4f, -42.1f), 3000),
            (692534, FaultLever, new(Mech, 1, 1), new(1.6f, 323.6f, -49.4f), 6000),
            (692535, FaultLever, new(Mech, 1, 1), new(1.6f, 323.5f, -77.4f), 6000),
            (692536, FaultLever, new(Mech, 1, 1), new(17.3f, 323.4f, -62.3f), 6000),
            (692537, FaultLever, new(Mech, 1, 1), new(-14.4f, 323.6f, -65.4f), 6000)
        };

        /// <summary>
        /// Eastern Rim's quest giver: Field Sgt. Barnes 510043 (World DB, linked kind 2), on the point upstream and 2.2 m
        /// higher with the Thunderhead quests (ThunderheadBarnesFloorV1, PR #231, onto the point's own floor; not on this
        /// branch's World DB, so his place is given here).
        /// </summary>
        public static readonly (string Name, Vector3 At)[] QuestNpcs =
        {
            ("Field Sgt. Barnes 510043 (upstream)", new(678.0f, 369.85f, 201.2f)),
            ("Field Sgt. Barnes 510043 (Thunderhead quests)", new(678.0f, 372.05f, 201.2f))
        };

        /// <summary>
        /// Outpost Aurora's platform turret spot (ControlPointTurrets "turret platform", AFS 551261, Bane 551262) and where
        /// it goes. Upstream it stands in the middle of the radar on the platform (client map: ArchHumanBaseRadarV01 and
        /// ArchHumanBaseTurretPlatformV01 at (831, 422.5, -276) and (831, 420, -276)): with the cover file's collision its
        /// eye is walled in 2 m round and it sees none of the ground round it, as the Crucible's boxed-in Prometheus
        /// Outpost turret that could not be killed after a Bane capture (playtest 2026-11-09 row 84). It moves 3.6 m north-
        /// west on the same deck (y 421.12 under both), off the radar, on the side that faces the base (probe 2026-11-29:
        /// all eight rays out past 1 m, seven past 3 m, it sees 56 of 144 ground points 10-60 m round it). ESTIMATE.
        /// </summary>
        public static readonly uint[] BoxedTurretPools = { 551261, 551262 };
        public static readonly Vector3 BoxedTurretWas = new(831f, 422.56f, -276f), BoxedTurretAt = new(828f, 422.56f, -274f);

        /// <summary>The turret move, guarded on the place it leaves (each run moves only a pool still there): Up, or Down with the places swapped.</summary>
        public static string MoveTurret(Vector3 from, Vector3 to) =>
            $"UPDATE spawnpool SET pos_x = {S(to.X)}, pos_z = {S(to.Z)} WHERE id IN ({string.Join(", ", BoxedTurretPools)}) AND map_context_id = {MapId} " +
            $"AND abs(pos_x - {S(from.X)}) < 0.01 AND abs(pos_y - {S(from.Y)}) < 0.01 AND abs(pos_z - {S(from.Z)}) < 0.01;";

        /// <summary>
        /// Three upstream Bane camps of the points (ControlPointSeed kind 1, radius 14-15 m) whose centre stands in a pocket
        /// of the navmesh that no path enters: the server spawns a camp's creatures only on ground joined to its centre
        /// (NavMeshManager.RandomPointAround), so they stand in the pocket, and no AFS sortie (and no Bane assault) can reach
        /// or see them (probe 2026-11-29: no complete path from the point or the drops, 0 spots in reach that see them).
        /// Real client 2026-11-29: an Eastern Rim sortie stood 2-3 m from Thrax of 531716 with a wall between, gave up every
        /// 20 s and died; soak 10:16-13:16: 0 of 5 sorties at Eastern Rim and Fault Lever cleared the garrison, 2 of 2 at
        /// Western Rim did. Each camp moves to the nearest ground in reach of the point and both drops, open (walled in at
        /// most 2 of 16 directions 8 m out), with a client floor walk to the point (probe PocketPostSpots). ESTIMATE.
        /// </summary>
        public static readonly (uint Id, uint Point, Vector3 Was, Vector3 At)[] PocketCamps =
        {
            (531716, EasternRim, new(692.2f, 368.3f, 138.3f), new(694.6f, 369.11f, 128.3f)),   // in a wall corner, 10 m south, outside the wall
            (531726, EasternRim, new(628.5f, 369.2f, 222.9f), new(633.1f, 369.59f, 207.5f)),   // 16 m south-east, into the yard
            (531714, FaultLever, new(45.2f, 328.1f, -116.4f), new(31.1f, 322.76f, -124f))      // on a block 4.3 m up, 16 m west on the floor
        };

        /// <summary>A camp's move, guarded on the place it leaves (a camp moved since is left alone): Up, or Down with the places swapped.</summary>
        public static string MoveCamp(uint id, Vector3 from, Vector3 to, bool restoreSeed = false)
        {
            // WorldSpawnpoolPreloader widens the original float coordinates to doubles.
            // Rounding those values on rollback changes the stored positions.
            string Coordinate(float value) => restoreSeed ? N(value) : S(value);
            return $"UPDATE spawnpool SET pos_x = {Coordinate(to.X)}, pos_y = {Coordinate(to.Y)}, pos_z = {Coordinate(to.Z)} WHERE id = {id} AND map_context_id = {MapId} " +
                   $"AND abs(pos_x - {S(from.X)}) < 0.01 AND abs(pos_y - {S(from.Y)}) < 0.01 AND abs(pos_z - {S(from.Z)}) < 0.01;";
        }

        /// <summary>A coordinate for SQL, rounded to 2 decimals, a negative one in parentheses (never "- -", which some readers take for a comment).</summary>
        private static string S(double value)
        {
            var text = N(Math.Round(value, 2));
            return value < 0 ? $"({text})" : text;
        }

        /// <summary>The migration's rows, each insert only where its key is not there yet (DynamicDropshipsContent.Guarded): safe to run twice.</summary>
        public static IEnumerable<string> Up() => DynamicDropshipsContent.Guarded(Rows());

        private static IEnumerable<string> Rows()
        {
            // Balance (ESTIMATE): the Marshes' AFS times the Crucible's Thrax over the Mires' (the Marshes' waves):
            // health 7500 / 4460, 1.68 (World DB; damage 166-218 / 98-130, 1.68-1.69); armour times 200 / 170. Rifle
            // 277-412 -> 465-692, machine gun 170-277 -> 286-465, minigun 170-255 -> 286-428; health 11960 -> 20093,
            // mech 50310 -> 84521; armour 554 -> 652, mech 1166 -> 1372. Levels 43 and 45: the Marshes' 37 and 39 plus
            // the 6 levels from the Mires' Thrax to the Crucible's. Looks and names as the Plateau's (classes 29423, 29433,
            // 10235; names 8717, 8719, 10736).
            yield return "INSERT INTO creature_action (id,description,action_id,action_arg_id,range_min,range_max,cooldown,windup,min_damage,max_damage,damage_type) VALUES " +
                "(692501,'Thunderhead AFS rifle',1,134,1,35,800,0,465,692,1)," +
                "(692502,'Thunderhead AFS machine gun',149,1,1,30,500,0,286,465,1)," +
                "(692503,'Thunderhead AFS mech minigun',1,224,1,30,400,0,286,428,1);";
            yield return "INSERT INTO creature (id,comment,class_id,faction,level,max_hp,name_id,run_speed,walk_speed,action1,action2,action3,action4,action5,action6,action7,action8) VALUES " +
                "(692501,'Thunderhead control point AFS Rifleman',29423,1,43,20093,8717,7,2,692501,0,0,0,0,0,0,0)," +
                "(692502,'Thunderhead control point AFS Machine Gunner',29433,1,43,20093,8719,7,2,692502,0,0,0,0,0,0,0)," +
                "(692503,'Thunderhead control point AFS Mech Defender',10235,1,45,84521,10736,9,5,692503,0,0,0,0,0,0,0);";
            yield return "INSERT INTO creature_stat (id,body,mind,spirit,health,armor) VALUES " +
                "(692501,15,15,15,20093,652),(692502,15,15,15,20093,652),(692503,30,30,30,84521,1372);";
            yield return "INSERT INTO creature_appearance (id,slot_id,class_id,color) VALUES (692501,13,27220,1),(692502,13,20535,1);";
            foreach (var pool in Garrison)
                yield return "INSERT INTO spawnpool (id,mode,anim_type,respown_time,pos_x,pos_y,pos_z,rotation,map_context_id," +
                    "creature_1_Id,creature_1_min_count,creature_1_max_count,creature_2_Id,creature_2_min_count,creature_2_max_count," +
                    "creature_3_Id,creature_3_min_count,creature_3_max_count,creature_4_Id,creature_4_min_count,creature_4_max_count," +
                    "creature_5_Id,creature_5_min_count,creature_5_max_count,creature_6_Id,creature_6_min_count,creature_6_max_count,radius) VALUES " +
                    $"({pool.Id},1,2,{pool.RespawnTenths},{N(pool.At.X)},{N(pool.At.Y)},{N(pool.At.Z)},0,{MapId},{pool.Troop.Creature},{pool.Troop.Min},{pool.Troop.Max}," +
                    "0,0,0,0,0,0,0,0,0,0,0,0,0,0,0,3);";
            yield return "INSERT INTO control_point_link (control_point_id,kind,object_id) VALUES " +
                string.Join(",", Garrison.Select(p => $"({p.Point},2,{p.Id})")) + ";";
            yield return MoveTurret(BoxedTurretWas, BoxedTurretAt);
            foreach (var camp in PocketCamps)
                yield return MoveCamp(camp.Id, camp.Was, camp.At);
        }

        public static IEnumerable<string> Down()
        {
            foreach (var camp in PocketCamps)
                yield return MoveCamp(camp.Id, camp.At, camp.Was, restoreSeed: true);
            yield return MoveTurret(BoxedTurretAt, BoxedTurretWas);
            yield return $"DELETE FROM control_point_link WHERE kind=2 AND object_id BETWEEN {IdMin} AND {IdMax};";
            yield return $"DELETE FROM spawnpool WHERE id BETWEEN {IdMin} AND {IdMax};";
            yield return "DELETE FROM creature_appearance WHERE id BETWEEN 692501 AND 692503;";
            yield return "DELETE FROM creature_stat WHERE id BETWEEN 692501 AND 692503;";
            yield return "DELETE FROM creature WHERE id BETWEEN 692501 AND 692503;";
            yield return "DELETE FROM creature_action WHERE id BETWEEN 692501 AND 692503;";
        }

        private static string N(double value) => value.ToString("R", CultureInfo.InvariantCulture);
    }
}
