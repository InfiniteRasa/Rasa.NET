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
  three west of E-104, each with a marker (r20): 800003 (795, 432.94, 420), 800004 (720, 413.32, 465), 800005 (690, 403.38,
  405); respawn 120 s. Turn in at Dempster: 90000 XP, 6150 credits, one of 45762, 14492, 12131, 48712.
- [ ] 1565 Showing Off (Ligo Thunderhead): Howry offers it after 1564. Kill Juroaz (800001, "Juroaz Killed" n/1; Thrax boss
  class, level 44, 4900 HP), alone in pool 800002 at (630, 407.9, 525), west of E-104; respawn 300 s; a marker (r20) on
  him. Turn in at Howry: 90000 XP, 6150 credits, one of 12904, 30474, 34503, 35889. Look: the squad credit (patch notes
  2007-11-13: the whole group gets the kill).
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
- Base to E-104 (1560, one way): Jacobs, (708, -484), (704, -492), (688, -508), (640, -492), (568, -424), (556, -404),
  (548, -364), (560, -312), (584, -152), (600, 0), (684, 56), (808, 92), (812, 116), (772, 252), (792, 328), (820, 380),
  (828, 424), (820, 448), (856, 484), the door (906, 480.3).
- E-104: waypoint 178 (984.1, 436.22, 450.1) to Howry: (990, 472), (986, 474), (960, 472), (958, 470), Howry (955.3,
  455.2). Howry to the door: (949.2, 471.1), (946, 471.9), the door.
- Monitors (1562): the door, (882, 488), (840, 540), L; L to M; M, (786, 576), N; N to O; O, (844, 500), (876, 492),
  (892, 484), the door.
- Thrax (1564): the door, (856, 482), (816, 444), (806, 414), 800003; 800003, (716, 414), 800005; 800005, (698, 422),
  800004; 800004, (800, 478), (874, 482), the door.
- Juroaz (1565): the door, (834, 500), (754, 520), (674, 524), Juroaz (630, 525).
- Ashen door (1566): the door, (884, 486), (878, 504), (888, 582), (884, 586), (878, 660), map link 86 (874.6, 670.1).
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
- 1565: Juroaz stands in his pool, no beat (triage D4); Ellatha says he "patrols west of AFS Substation E-104".
- 1566: Karter's package is now the client's 1413 (it was the server-only 790042 of Ashen set 2), so her talk shows the
  client's text (triage D2).

## Server data that differs from the sources (not changed)

- The E-104 NPCs (Howry, MacGruber, Dempster) are level 10 with 1000 HP in upstream's rows.

## Server data changed by set 1 (upstream rows)

- `npc_package` 790042 (Captain Sera Karter, Ashen Desert): package 790042 to 1413; Down puts 790042 back.
