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
- Thrax (1564): the door line, (854, 482), (849, 478), (844, 473), (839, 468), (833, 463), (828, 457), (822, 452), (821,
  446), (822, 439), (823, 431), (824, 424), (824, 420) (to-fix row 10: (842, 466) stopped the real client at (849, 446.1,
  474.8)), 800003 (840, 360); 800003, (798, 388), (718, 404), 800005; 800005,
  (698, 422), 800004; 800004, (800, 478), the door line.
- Juroaz (1565): the door line, (822, 490), (834, 500), (754, 520), (674, 524), stop at (645, 405.12, 525), 15 m east of
  Juroaz (630, 525) (fix A, row 1 a: (674, 524) was 44.5 m from him).
- Ashen door (1566): the door line, (874, 516), (888, 582), (884, 586), (878, 660), map link 86 (874.6, 670.1).
- Ashen Desert (1566, one way): the arrival (80.7, -955.7), (96, -948), (132, -948), (141, -945), (162, -927), (168,
  -897), (150, -828), (156, -813), (126, -789), (111, -738), (99, -735), (63, -732), (57, -738), (-15, -738), Karter.

Set 2, the Viddia Syndicate Camp (migration `20271115000200_Thunderhead_viddia_camp`). New rows: Zupa Yrun 800006 (pool
800006), Grundran 800007 (pool 800008); next free id 800009. All four missions level 42 (ESTIMATE, D3). The camp NPCs are
upstream's rows: Scientist Irial 510045 (package 1379) and Sigal Swona 510048 (package 2354) at (1.9 / -1.8, 337.21, -431.4);
Sigal Cisra 510047 (package 1390) on the Larai tower deck (-533.9, 380.45, -199.4). The camp's waypoint 88 is never gained
(class 0, upstream C38): come back at the camp's hospital 172 (0.25, 337.22, -437.23) or walk from Thunderhead Base.

- [ ] 1226 Help You to Help Us (Ligo Thunderhead): Zupa Yrun (new, 800006, (-6, 337.2, -426), 6.6 m north-west of Swona)
  offers it, no requirement. Talk to Irial (marker at Irial). Turn in at Irial: 50000 XP, 4300 credits, one of 2x 111233,
  4x 111039, 2x 118899, 4x 111029. Look: Yrun's look (Irial's copy) and name, Irial's text 9693 "You are here to helping
  with the Warden Bots?".
- [ ] 1225 Tracking Anklets (Ligo Thunderhead): Irial offers it after 1226. The "Anklet Tracker" (50709) comes at the
  accept. Ten personal dead Brann (the client's "Rotting Brann Corpse", male 7928 and female 24886) west of the camp, one
  marker "Dead Brann Soldier" over them (r75 round (-110, 341.61, -440)). Each use gives one "Tracking Anklet" (50710,
  n/10 on the objective). Turn in at Irial: 100000 XP, 6450 credits, one of 46013, 34116, 38952, 25119; Irial takes the
  anklets and the tracker. Look: the corpses' look and use bar, a used corpse cannot be used again.
- [ ] 1898 Arming the Brann (Ligo Thunderhead): Captain Jacobs (Thunderhead Base) offers it, no requirement. A "Crate of
  Brann Weapons" (119010) comes at the accept. Talk to Swona (marker), then to Cisra on the Larai tower deck (marker; up by
  local teleporter 576 at the tower's foot, (-536, 367, -202.76)); Cisra takes the crate. Turn in at Cisra: 55000 XP, 2200
  credits, one of 2x 45068, 4x 111020, 2x 118900, 4x 45448. Look: lift 576 takes you up (its row is class 0, as waypoint
  88: if it does not, 1898 cannot be finished; report it), Swona's text 19711, Cisra's 19714.
- [ ] 1884 Scientific Salvage (Ligo Thunderhead): Swona offers it, no requirement. Kill Grundran (800007, the Juggernaut
  boss class 24555, level 44, 16700 HP, "Grundran Killed" n/1) alone in pool 800008 at (535, 337.46, -95), respawn 300 s,
  marker r20; squad credit within 200 m. Use the personal "Black Box" (class 22105, name 287) at (572, 345.11, -95) by the
  downed dropship (marker "Downed Dropship"): it gives the "Dropship Sensor Data" (119009) and opens 3. Talk to Irial and
  choose "Deliver Data" (variant 851): he takes the data. 1 and 2 in any order. Turn in at Swona: 90000 XP, 6150 credits
  (ESTIMATE, no source), no items. Look: Grundran's look and fight (weapon of the Plateau Prototype Juggernaut), the black
  box's look, Irial's choice text 19466.

### Play sheet, set 2

- Jacobs to Viddia (1898, one way): Jacobs (700, 339.27, -475), (708, -484), (704, -492), (688, -508), (640, -492), (568,
  343.33, -424), (544, 343.64, -408), (500, 345.74, -440), (408, 356.46, -440), (400, 366.05, -454), (272, 373.44, -432),
  (124, 345.38, -444), the gully (117, 346.05, -451.6) (not the ridge at (125.7, -463.2)), (92, 340.88, -428), (40, 337.69,
  -416), (36, -420), (40, 339.26, -440), (24, -446), (12, -446), (8, -448), (-4, -450), (-10, -446), (-10, -444), (-8, -436),
  (-6, -434), the hospital (0.25, 337.22, -437.23).
- Camp: the hospital, (-6, -434), (-2, -432), Irial's front (1.9, -428.4); the hospital, (-8, -434), Yrun (-12, 337.25,
  -428) (set 3 moved him there, to-fix row 7: at (-6, -426) the client said "You cannot see your target from here" from the
  north, east and south).
- Bodies (1225), in this order (x, y, z of each body): Irial's front, (-18, -444), (-38, -444), 1 (-70, 339.36, -430); 2 (-70,
  339.36, -460); (-92, -470), 3 (-100, 343.11, -470); 4 (-110, 341.61, -440); 5 (-140, 338.11, -430); (-149.2, 338.6,
  -421.67), 6 (-150, 339.36, -400); back to 5 the same way (set 3, to-fix row 8: the old (-144, -412), (-150, -404) stuck
  once at (-146, 339.5, -406.5)); 7 (-180, 340.11, -430); 9 (-160, 338.61, -450); (-174, -446), (-176, -450),
  (-176, -454), 8 (-170, 339.11, -470); (-178, -450), (-156, -436), (-144, -434), (-114, -448), (-110, -454), 10 (-110,
  344.86, -510); (-96, -494), (-68, -486), (-36, -458), (-30, -458), (-6, -434), (-2, -432), Irial's front.
- Wreck (1884): the hospital and the Jacobs-to-Viddia route back to (568, -424), then (556, 345.62, -404), (548, 343.14,
  -364), (560, 348.11, -312), (584, 353.43, -152), the black box (572, 345.29, -95); Grundran 37 m west at (535, -95); and
  the same way back.
- Larai (1898, one way): the hospital, (-6, -434), (-18, -444), (-38, -444), (-70, -430), (-156, -428), (-268, -356), (-308,
  -296), (-372, -296), (-392, -308), (-393.2, -293.7), (-398, -289.3), (-412.4, -288.9), (-419.2,
  -288.9), (-424.4, -289.3), (-436, -292) (to-fix row 9: (-396, -296) -> (-404, -288) stopped the real client at (-397, 359.2,
  -293.5)), (-484, -304), (-532, -296), (-532, -248),
  (-528, -228), (-536, -216), (-536, -210), lift 576 (-536, 367, -202.76); on the deck from lift 847's arrival (-536.0, 380.6, -202.6) to (-534.8, -203.5), then
  (-533.6, 380.46, -205.0), and talk to Cisra from there (from the arrival she is not in sight: pm 274, to-fix row 9). Down:
  step back onto pad 1510 by key (5 of 5); a navmesh goto onto it failed once.

Set 3, the rest of the Viddia / Larai chain (migration `20271115000300_Thunderhead_viddia_chain`). New rows: Sigal Nuren
800009 (pool 800009), the Warden Abomination 800010 (pool 800011); next free id 800012. Changed: Zupa Yrun 800006 gets the
client's package 1378 (was 800006) and moves from (-6, 337.2, -426) to (-12, 337.25, -428) (to-fix row 7). Zupar Dyro is
upstream's 510049 (package 1380) on the Larai tower deck (-533.9, 380.6, -206.4). All four missions level 42 (ESTIMATE, D3).

- [ ] 1227 Bait and Destroy (Ligo Thunderhead): Irial offers it after 1225. Kill the Warden Abomination (800010, Warden Bot
  boss class 10315, level 44, 16700 HP, alone in pool 800011 at TaRapedia's (-420, 350.68, -450), respawn 300 s, marker
  r30) and pick up the "Abomination Core" (50715) from its corpse (100 %; the killer's only on the open map). Turn in at
  Irial: 100000 XP, 6450 credits, one of 11957, 47948, 45763, 12129; Irial takes the core. Look: the Abomination's look
  and fight, the core in the corpse.
- [ ] 1228 Core of the Problem (Ligo Thunderhead): Irial offers it after 1227. The "Encrypted Core" (50716) comes at the
  accept (one free mission-item slot needed). Use the personal Brann terminal (console class 24980, marker "Brann Terminal")
  inside the Warden Bot facility at (-785, 411.4, -558): it takes the encrypted core and gives the "Decrypted Core" (50717).
  Talk to Irial (opens 4: a marker at Yrun). Turn in at Yrun: 240000 XP, 9000 credits, no items; Yrun takes the core.
  Look: the terminal's look and use bar, a used terminal cannot be used again, Nuren does not take the turn-in.
- [ ] 1230 Rotten to the Core (Ligo Thunderhead): Yrun offers it after 1228. The Decrypted Core (50717) comes at the accept.
  Walk to Dyro on the Larai tower deck in 5:00 (the timer shows; past it the mission fails: clear it and take it again). On
  the walk west, at (-268, 337.13, -356) (r15), three personal Beam Mantas (540040) come about 30 m ahead and attack
  (hidden objectives 2 and 3, nothing shows). Talk to Dyro (marker): he takes the core. Turn in at Dyro: 120000 XP, 6750
  credits, one of 12105, 49496, 11983. Look: the timer, the mantas come and fight, Dyro's text 9783. The "no teleport"
  rule of the texts is not built (D29): do not teleport.
- [ ] 1233 Where's Rein? (Ligo Thunderhead): Dyro offers it, no requirement. 1-4 in any order: talk to Yrun, Nuren (new,
  (-14, 337.2, -436)) and Irial at the Viddia camp, and pick up "Enforcer Rein's Tracking Anklet" (97390) from the Warden
  Abomination's corpse (100 %; with 1227 open, the corpse holds the core too). Then talk to Dyro (5 opens when 1-4 are
  done). Turn in at Dyro: 100000 XP, 6450 credits (ESTIMATE, no source), no items; Dyro takes the anklet. Look: Nuren's
  look (Irial's copy) and name, Irial's text 9832, Dyro's 18516.

### Play sheet, set 3

- Camp: the hospital, (-8, -434), Nuren (-14, 337.2, -436); Yrun as in set 2's Camp line.
- Abomination (1227, 1233): the hospital, (-6, -434), (-18, -444), (-38, -444), (-70, 339.5, -430), (-156, 339.12, -428),
  (-277.2, 341, -409.27), (-284.4, 340.8, -409.27), (-311.6, 339.4, -415.27), the Abomination (-420, 350.68, -450); fight
  it from about 20 m. The same way back.
- Terminal (1228): the Abomination's place (kill it again if it is back: it stands at the foot of the only climb west),
  (-436.4, 353.8, -446.47), (-507.2, 388.2, -445.27), (-536, 400, -446), (-579.2, 419.6, -434.07), (-595.2, 420.6,
  -433.67), (-596, 420.2, -433.67), (-716, 411.81, -476), (-745.6, 413, -480.07), (-783.2, 411.4, -486.47), (-783.6, 411.4,
  -494.47), the terminal (-785, 411.45, -552). The same way back. Two corners are off the navmesh's own line (a 1.11 m step
  at (-536.3, -440.7), a 1.1 m climb at (-716.7, -471.1)). Breaks of the 30 m rule (by design): upstream's Warden Bot pool
  540001 (5 Clavigers, r30) stands at the facility's door; upstream's Flaregasher pool 540127 is about 26 m above the
  corridor. Fight through 540001 or go immune in the fight. Real-client scout (15:0x): Clavigers (class 6961) attacked at
  the terminal ((-786, -553), 5 m away) and at (-753, -536); the pool's centre is 78 m from the terminal (ESTIMATE: they
  followed the player from the door). Expect a fight at the terminal; immune in fights is allowed. From Larai (the tester's
  navmesh route, worked): (-541, -253), (-550, -295), (-595, -285), (-630, -256), (-672, -238), (-709, -263), (-722, -315),
  (-733, -370), (-743, -420), then not (-742, -433) -> (-746, -438): that ridge stops the real client at (-743.0, 424.8,
  -436.1) (a 3 m side step got round it); on by (-745, -446), (-743, -467), (-746, -481), (-783, -485), (-785, -538).
- Larai (1230, 1233): set 2's Larai route; it enters the ambush area at (-268, -356). On the deck Dyro is talked to from lift
  847's arrival (-536, 380.6, -202.6) (real client 14:55; also from (-536.0, -207.15)). Lift 576 both ways: real client PASS 2026-11-15.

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

- 1225: the ten dead Brann are new personal objects at ESTIMATE places west of the camp (the World DB has no Brann soldier,
  the client gives no place); the tracker shows one marker over them, not each body; the anklets draw no Warden Bots
  (the offer text says they may).
- 1226, 1898, 1884: TaRapedia names no reward giver; the receivers are by the turn-in texts: Irial, Cisra, Swona (D16).
- 1884: the map's only downed dropship statics (3767, 3753) lie north-east of the camp, not north as the texts say; Grundran
  and the black box are by them. The reward has no source (90000 XP, 6150 credits, no items: ESTIMATE). Irial's variant 1
  "I lost it." (a new box) is not built: the data cannot be dropped. Objective 4 "ItemTracker" is left out.
- 1898: objective 3 "Item Tracker" is left out. Cisra is on the Larai deck: lift 576's row is class 0 (as waypoint 88,
  upstream C38); its floor is reached on the client's floor (probe), not yet in the real client.
- 1884: Grundran's squad credit (NearbyParty 200 m) has no patch note (as Juroaz's, ESTIMATE).

- 1227, 1233: the Abomination's drops are the killer's only on the open map; the 2007-11-13 patch note says the 1227 item
  drops for everybody in the group (shared only in squad instances on this server). The Abomination stands (radius 0);
  Ellatha says it "roams around by the western exit to Crucible".
- 1228: the receiver is Yrun only (TaRapedia "Only Zupa would talk."); the client's objective 4 has no talk, it is a guide
  marker to Yrun. The terminal's place in the facility is an ESTIMATE (no source).
- 1230: the "no teleport" rule (texts 9773, 9781) is not built: no server mechanic sees a teleport (D29). The ambush
  (TaRapedia: "several Beam Mantas on the way") is three personal Beam Mantas at an ESTIMATE place.
- 1233: Enforcer Rein is not built (the client gives no row or place). The reward has no source (ESTIMATE).
- 1227, 1230: the weapons are the client's UNC classes of the level-42 band by TaRapedia's names (ESTIMATE classes).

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

## Server data changed by set 3 (upstream and set 2 rows)

- `npc_package` 800006 (Zupa Yrun): package 800006 to the client's 1378; Down puts 800006 back.
- `spawnpool` 800006 (Zupa Yrun): (-6, 337.2, -426) to (-12, 337.25, -428), only where it stands at the old place; Down puts
  it back.

## Set 3 follow-up (migration `20271115000350_Thunderhead_set3_follow_up`)

- 1233: the hidden tally 6 counts the four clues as an objective aggregation (1-4 done), and a new hidden 7 opens 5. Set 3's
  tally by scene results made a retake fail when the player abandoned with Rein's anklet held (the anklet is the player's own
  and stays at an abandon): the accept was refused and 1233 could never be taken again. Check: pick up the anklet, abandon,
  take 1233 again at Dyro: 1 is done at once; the three talks open 5.
- 1230 (engine finding, not changed): after an abandon (or a fail) the three Beam Mantas of the ambush stay and fight on; the
  Decrypted Core goes. Kill them or walk away.
