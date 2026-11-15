# Ligo Thunderhead missions: playtest list, assumptions and deviations

Missions that are implemented (data, migrations and tests pass) but not yet played through in the
game client. A checked box (`- [x]`) means the playtest is done and the mission works.

Format: `- [ ] <mission id> <name> (<zone>): <what to look at>`.

## Ligo Thunderhead

Set 1, Substation E-104 (migration `20271115000000_Thunderhead_substation_e104`). Map 1911 (`adv_arieki_ligo_thunderhead`),
log category 10000021 "Battlefield (Thunderhead)". New rows: Captain Jacobs 800000, Juroaz 800001 (pool 800002), Thrax pools
800003-800005; next free id 800006. All five missions level 42 (ESTIMATE: the zone's band 42-44, Ellatha). The E-104 NPCs
are upstream's rows: Captain Howry 510039, Corporal MacGruber 510041, Sergeant Dempster 510046 (about 953-955, 440.6,
451-459, in E-104's corridor). E-104's door to the valley: (906, 448.4, 480.3).

- [ ] 1560 Babysitting (Ligo Thunderhead): Captain Jacobs (new, 800000, Thunderhead Base ground floor, 700, 339.27, -475;
  about 50 m from waypoint 85) offers it, no requirement. A crate "E104 Supplies" (111206) comes at the accept. Talk to
  Howry, then Dempster, then MacGruber (each talk opens the next; a marker at each). MacGruber takes the crate; turn in at
  MacGruber: 42500 XP, 4000 credits, one of 1x 47600, 3x 111019, 6x 45063, 3x 45447. Walk from the base to E-104 (the
  route below, about 1.1 km); waypoint 178 at E-104 may be unusable (C31). Look: the crate in the bag, the talk order,
  the crate gone after MacGruber.
- [ ] 1564 Feeling Pressure (Ligo Thunderhead): Dempster offers it after 1560. Kill 12 Thrax Soldier Mark VI (creature
  531101, "Thrax Soldiers Killed" n/12; Juroaz does not count; upstream's other 531101 camps count too). Three new pools of
  three west of E-104, each with a marker (r20): 800003 (840, 444.35, 360; moved there by fix A, off 1560's way), 800004
  (720, 413.32, 465), 800005 (690, 403.38, 405); respawn 120 s. Squad credit (fix A): a Thrax killed by one member counts for every squad member on 1564 within
  200 m of the kill (patch notes 2007-11-13). Turn in at Dempster: 90000 XP, 6150 credits, one of 45762, 14492, 12131, 48712.
- [ ] 1565 Showing Off (Ligo Thunderhead): Howry offers it after 1564. Kill Juroaz (800001, "Juroaz Killed" n/1; Thrax boss
  class, level 44, 4900 HP), alone in pool 800002 at (630, 407.9, 525), west of E-104; respawn 300 s; a marker (r20) on
  him. Squad credit (fix A): Juroaz's kill counts for every squad member on 1565 within 200 m of him (patch notes 2007-11-13:
  the whole group gets the kill). Turn in at Howry: 90000 XP, 6150 credits, one of 12904, 30474, 34503, 35889.
- [ ] 1562 Spy On Something (Ligo Thunderhead): Howry offers it after 1560. Four "Blank Surveillance Disk" (111213) come at
  the accept. Four personal monitors (class 9478, names "Surveillance Monitor 'L'" .. "'O'"), any order: L (840, 427.2,
  555), M (810, 427.37, 600), N (716, 415.62, 555), O (765, 419.2, 515). A use takes one blank and gives the letter's
  "Surveillance Data" disc (111209-111212), turns the monitor on and closes it, completes the letter's objective and one of
  "Discs Replaced" n/4. Markers: one on each monitor (the client's names 262-265) and one over the four (r70). Turn in at
  Howry: 90000 XP, 6150 credits, one of 35149, 40114, 23191, 35740; Howry takes the four discs. Look: the monitor's look
  and name, the use bar, the disc in the bag, a used monitor cannot be used again.
- [ ] 1566 Get Out and Stay Out (Ligo Thunderhead to Ligo Ashen Desert): Howry offers it after 1565 and 1562. Go through
  E-104's door to Ashen Desert (map link 86 at 874.6, 427.16, 670.1; arrival 80.73, 318.94, -955.69) and talk to Captain
  Sera Karter (790042, Shadow's Edge Post, -112, 296.19, -748). The marker is on Ashen Desert. Turn in at Karter: 45000 XP,
  4100 credits, one of 3x 111019, 6x 45063, 3x 45447, 1x 111233. Look: Karter's talk text is the client's 14384 "Well what
  do we have here? Another receptive kicked out from E104."

### Play sheet

Allowed GM setup: `.giveitem`, `.resetmission`, a travel teleport between hubs only (never inside a mission). The walks
below are checked on the client's floor with a player's width (ThunderheadGuardTests), both ways unless marked "one way".

- Thunderhead Base: waypoint 85 (679.3, 339.2, -521.4) to Jacobs: (680, -516), (708, -488), (704, -480), Jacobs.
- Base to E-104 (1560, one way; x, y, z on the client floor; fix A, to-fix rows 1 and 2): Jacobs (700, 339.27, -475),
  (708, 339.25, -484), (704, 339.2, -492), (688, 339.26, -508), (640, 340.62, -492), (568, 343.33, -424), (556, 345.62,
  -404), (548, 343.14, -364), (560, 348.11, -312), (584, 353.43, -152), (600, 344.13, 0), (684, 354.93, 56), (760, 369.3,
  90), (780, 375.3, 85) (round the rock ridge at (753, 76)), (808, 389.18, 92), (812, 395, 116), (784, 394.55, 192), (768,
  397.82, 228), (770, 398.72, 234), (769, 400.4, 242) (past the steep slope at (778, 230)), (772, 402.77, 252), (786,
  431.47, 332), (806, 437.41, 410), (816, 442.59, 444), the door line (856, 447.4, 482), (936, 443.95, 474), (948, 440.6,
  472), (950, 440.6, 470), Howry (955.3, 440.6, 455.2). It keeps 45 m and more from 1564's pool 800003; the navmesh's own
  way (797, 370) to (799, 448) passed 1564's old pool place.
- E-104: waypoint 178 (984.1, 436.22, 450.1) to Howry: (990, 472), (986, 474), (960, 472), (958, 470), Howry (955.3,
  455.2). Howry to the valley (fix A, to-fix row 1 b): Howry, (950, 470), (948, 472), (936, 474), the door line (856,
  447.4, 482): the navmesh's line through E-104's door (906, 448.4, 480.3). Every valley walk below starts and ends at the
  door line; do not cut north of it between x 883 and 900 (z 484-492): the real client stops on that slope.
- Monitors (1562): the door line, (870, 506), (848, 530), L; L to M; M, (786, 576), N; N to O; O, (822, 496), (824,
  490), the door line.
- Thrax (1564): the door line, (842, 466), (824, 420), 800003 (840, 360); 800003, (798, 388), (718, 404), 800005; 800005,
  (698, 422), 800004; 800004, (800, 478), the door line.
- Juroaz (1565): the door line, (822, 490), (834, 500), (754, 520), (674, 524), stop at (645, 405.12, 525), 15 m east of
  Juroaz (630, 525) (fix A, row 1 a: (674, 524) was 44.5 m from him).
- Ashen door (1566): the door line, (874, 516), (888, 582), (884, 586), (878, 660), map link 86 (874.6, 670.1).
- Ashen Desert (1566, one way): the arrival (80.7, -955.7), (96, -948), (132, -948), (141, -945), (162, -927), (168,
  -897), (150, -828), (156, -813), (126, -789), (111, -738), (99, -735), (63, -732), (57, -738), (-15, -738), Karter.

## Deviations (client/server limits)

- 1560: Captain Jacobs stands on the base's ground floor (700, 339.27, -475), not at TaRapedia's spot on the catwalk deck
  (719, 376, -454): the client-floor walk up to the deck fails (probe of 2026-11-15).
- 1560: the client's objective 3 "Item Tracker" (no body text, no source of a use) is left out (triage D5).
- 1562: the client has no surveillance monitor class: the monitors are the human monitor UsableTwoStateHumComputerV01V06
  (9478) under the client's names 182-185 (triage D6). The monitors' places are not sourced (ESTIMATE: in the valley west
  of E-104, where the Thrax pools are).
- 1562: the client's objectives 1, 3, 4, 5 ("Collect Surveillance Disc 'L'" .. "'O'") complete at the monitor's use; 2
  "Replace Data Discs" counts the four uses.
- 1564: the three Thrax pools round E-104 are new (ESTIMATE places); upstream has no hostile pool within 360 m of E-104.
- 1564: pool 800003 moved by fix A from (795, 432.94, 420) to (840, 444.35, 360): the old place was on 1560's way to E-104's
  door (to-fix row 2, three Thrax attacked the walker).
- 1565: Juroaz stands in his pool, no beat (triage D4); Ellatha says he "patrols west of AFS Substation E-104".
- 1566: Karter's package is now the client's 1413 (it was the server-only 790042 of Ashen set 2), so her talk shows the
  client's text (triage D2).

## Server data that differs from the sources (not changed)

- The E-104 NPCs (Howry, MacGruber, Dempster) are level 10 with 1000 HP in upstream's rows.

## Fix A (migration `20271115000100_Thunderhead_fix_a`)

- 1564 and 1565 get a scene binding that holds only the squad credit of their kill objective:
  `MissionCreditPolicy(NearbyParty, 200 m)`, as upstream's Targets of Opportunity kills (the radius is upstream's
  `TargetsOfOpportunitySeed.SquadRadius`, ESTIMATE: the patch notes give none).
- Pool 800003 and 1564's marker on it move from (795, 432.94, 420) to (840, 444.35, 360) (to-fix row 2).
- The 1560 play-sheet route above is corrected with the real client's points (to-fix row 1).
- The valley walks meet E-104 at the door line (856, 447.4, 482) and go to Howry by the navmesh's line through the door; the
  slope north of that line at (883-900, 484-492), which the real client did not climb three times (row 1 b), is a refused
  slope of the walk check (AshenFixBTests.RefusedSlopes). The walk to Juroaz ends at (645, 525) (row 1 a).

## Server data changed by set 1 (upstream rows)

- `npc_package` 790042 (Captain Sera Karter, Ashen Desert): package 790042 to 1413; Down puts 790042 back.
