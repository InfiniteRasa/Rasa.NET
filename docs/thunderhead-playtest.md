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
  -296), (-372, -296), (-392, -308), (-393.2, -293.7), (-395, 354.79, -287), (-398, 355.7, -284), (-412.4, -288.9),
  (-419.2, -288.9), (-424.4, -289.3), (-436, -292) (to-fix row 9: (-396, -296) -> (-404, -288) stopped the real client at
  (-397, 359.2, -293.5); set 3's (-393.2, -293.7) -> (-398, -289.3) stopped it at (-396.8, 359.4, -293.8), 3 of 3: a 42-58
  degree hump, now a refused slope of the walk check; set 4 goes round its foot by (-395, -287) and (-398, -284)), (-484, -304), (-532, -296), (-532, -248),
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
- Terminal (1228), going up (set 4 correction, to-fix row 14): from the Larai tower's foot (-532, 365.54, -248), (-541,
  -253), (-541.2, -289.7), (-540.8, -293.5), (-542.5, -296.5), (-545.7, -298.9), (-550, -295), (-569.2, -294.1), (-579.2, -287.7), (-595, 371.41, -285), (-612.8,
  -278.1), (-630, 375.39, -256), (-650.8, -240.5), (-672, 379.93, -238), (-684, 385, -237.7), (-698.4, -245.7), (-709, 388.97,
  -263), (-714, 397.2, -274.9), (-722, 410.33, -315), (-733, 413.8, -370), (-743, 424.8, -420), (-739, 422.09, -440), (-745,
  422.7, -446), (-743, 420.21, -467), (-743.5, 417.43, -474.2), (-746, 412.2, -481), (-783, 411.4, -485), (-785, 411.4,
  -538), the terminal (-785, 411.45, -552) (the tester's route, worked; checked one way on the client floor). Do not go up
  the climb west of the Abomination: it stops the real client at (-514.4, 391.1, -447.3) and (-510.5, 386.5, -448.3) (row
  14). The walk check had passed it (47-51 degree ground, under its 55 degree rule; each rise under 1.1 m per metre), the
  third such pass after rows 1 and 10; it is now a refused slope going up. Keep clear of the lava pocket north-west of the
  Larai foot at about (-644..-635, -201..-189) (row 11): no walk of the sheet comes within 30 m of it.
- Terminal (1228), coming back down (one way): the terminal, (-783.6, 411.4, -494.47), (-783.2, 411.4, -486.47), (-745.6,
  413, -480.07), (-716, 411.81, -476), (-596, 420.2, -433.67), (-595.2, 420.6, -433.67), (-579.2, 419.6, -434.07), (-536,
  400, -446), (-507.2, 388.2, -445.27), (-436.4, 353.8, -446.47), the Abomination's place (-420, 350.68, -450). Two corners are off the navmesh's own line (a 1.11 m step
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

Set 4, Thunderhead Base and Larai (migration `20271115000400_Thunderhead_base_and_larai`). New rows: Junior Officer Tonnes
800012, Handyman Hank 800013 (pools 800012, 800013), the Brimstone Lasher 800014, the Vashtar Pass Lasher 800015, Esoobac
800016 (pool 800017), Flaregasher pools 800018-800019, Brimstone Lasher pools 800020-800022, Vashtar Lasher pools
800023-800025, Atta pools 800026-800028; next free id 800029. Field Sgt. Eiserloh (510044, package 2350) and Enforcer Bonree
(510042) are upstream's. All five missions level 42 (ESTIMATE, D3). The pools: three creatures each, radius 0, 120 s
(Esoobac alone, 300 s).

- [ ] 1570 Cleaning Crew (Ligo Thunderhead): Tonnes (new, at the Brimstone Cavern's mouth (616, 369.08, -640)) offers it,
  no requirement. Kill 8 Flaregashers (the World DB's 540029; two new pools 800018 (629.2, 365.4, -725.7), 800019 (720,
  367.6, -749.8); upstream's 540126 counts too) and 12 Brimstone Lashers (800014; pools 800020 (666.8, 366.4, -750.5),
  800021 (760, 369.21, -749), 800022 (805, 363.59, -760)), any order, markers r20 on each pool; squad credit (200 m). When
  both are done, 3 opens: a marker "Brimstone Water Treatment Facility" (268) at Hank (921, 392.2, -710, on the walkway by
  waypoint 87). Turn in at Hank: 90000 XP, 6150 credits, one of 46037, 34374, 24086, 39340. Look: 3 shows only after both
  counts, Hank's look (Harris' copy) and name.
- [ ] 1571 Warped Waypoint (Ligo Thunderhead): Hank offers it after 1570. Kill Esoobac (new 800016, Lasher boss class
  10331, level 44, 12000 HP, at the ramps' foot (905, 383.43, -675), marker r30) and pick up the "Telemetry Matrix" (111216)
  from his corpse (100 %, while 1 is open). Then use the personal console "Brimstone Lake Waypoint Control" (class 9478,
  name 187, marker "Broken Console" 321) on the walkway (925.5, 392.2, -707.5): it takes the matrix and turns on. Turn in at
  Hank: 90000 XP, 6150 credits, one of 119334, 11937, 12077, 49596. Look: the console's name, the use bar, the matrix gone,
  a second use does nothing; abandon with the matrix held, take 1571 again: 1 is done at once.
- [ ] 1883 Supply Pass (Ligo Thunderhead): Jacobs offers it, no requirement. The "Vashtar Supply Package" (119008) comes at
  the accept. Kill 12 Vashtar Pass Lashers (800015; pools 800023 (885.6, 420.6, 161.5), 800024 (876, 421, 204.7), 800025
  (877.2, 435, 289.5), up the pass behind Eiserloh; squad credit) and give the package to Eiserloh (873, 385.62, 73) in
  either order: before the Lashers he says the client's 19450 ("... what I'm really worried about are these Lashers!"),
  after them 19451 ("Way to clear the way ..."). Turn in at Eiserloh: 90000 XP, 6150 credits, no items. Look: both texts
  (take it twice: deliver first, then kill first), the package gone.
- [ ] 1882 Tough Translating (Ligo Thunderhead): Eiserloh offers it after 1883. Walk up the pass to the chamber corridor's
  foot (920, 427.6, 262.3) (area r15, marker "Eloh Chamber" 384); then Eiserloh's quiz opens (marker on him): six pages, one
  talk each (the talk ends after each answer; open him again). The right answers spell "Everyone Plant Love Seeds Or
  Disperse": choice 1, 3, 3, 2, 1, 1. All right: his 842 "That's it! You've translated it!" completes 1. One wrong: after
  page 6 his 843 "That can't be right. ..." and "Let's try again." start page 1 again. Turn in at Eiserloh: 90000 XP,
  6150 credits, one of 119334, 49596, 14534, 12077. Look: the page order, one wrong answer then the retry, the turn-in text.
- [ ] 1573 Atta Boy (Ligo Thunderhead): Bonree (upstream 510042, on the Larai deck by Cisra and Dyro) offers it, no
  requirement. Collect 15 "Male Atta Gland" (111217): a 75 % drop of Atta Soldiers (531098) and Harvesters (531099) while 1
  is open; three new pools on the rise south-east of the Larai tower's foot: 800026 Soldiers (-380, 355.7, -360), 800027
  Harvesters (-350, 355.74, -350), 800028 Soldiers (-330, 348.2, -350), markers r20. Turn in at Bonree (he takes the 15):
  120000 XP, 6750 credits, one of 34503, 30628, 12932, 13433. Look: the glands gone (the client's objective has no counter
  text, so the log shows no n/15).

### Play sheet, set 4

- Waypoint 85 to Tonnes (the base road west, then the navmesh's way up the south-west climb; both ways): waypoint 85
  (679.3, 339.2, -521.4), (643.2, -493.3), (568, 343.33, -424), (544, 343.64, -408), (500, 345.74, -440), (486, 348.4, -456.1), (477.2, 355.8, -453.3), (458, 364.4, -470.9),
  (452, -474.9), (418.8, 372.2, -493.7), (417.6, 373.4, -496.1), (418.8, 374.6, -498.9), (479.2, 375.4, -523.7), (555.2,
  371.4, -582.9), (565.6, 369.6, -586.5), (594, 368.4, -578.9), (598, -581.7), (604.4, 368.8, -598.1), Tonnes (616, 369.08,
  -640).
- Tonnes to Hank (1570, both ways): Tonnes, (610.8, 369.2, -642.6), (613, -648), (612.8, 370.8, -651.7), the passage
  (612, 369, -675.7), (611.2, 365, -685.3), (620, 366.2, -702.1), Flaregasher pool 800018 (629.2, -725.7), (627.2, -738.9),
  (630.4, 367.4, -746.1), (634, -748.1), (652.4, 363.6, -751.7), Lasher pool 800020 (666.8, -750.5); the lake (720, 367.6,
  -749.8) (pool 800019), (780, 369.63, -749) (pool 800021 at 760), (790, 368.4, -760), (786, 369.74, -753), (790.7, 369.2,
  -749.1), the ledge (796.8, 369.2, -748.9) (round the ABV box at (792, -748): the scout's walk stuck for good beside it at
  (794.9, 365.8, -747.5); stay on the ledge's top, y 369), along the ledge to (882.4, 377.2, -747.7), (896.4, 378.8, -746.9),
  (897.6, 380.07, -746.3), up the ramps (898.8, 381.4, -745.7), (902, 383, -741.7), (904.8, 382.8, -726.5), (904.8, 386.2,
  -720.5), (905.2, 387.2, -714.5), (906.4, 387.4, -713.3), (918, 392.2, -711.3), Hank (921, 392.2, -710). The Flaregasher and Lasher pools are on the way by design (the
  client: they block the passage); upstream's Silver Barb Ticks 540124 and 540125 on the lake are a documented break. The
  ramp from the lake straight up at (876, -748) has a knee-high step: going up it fails, use the ledge.
- Hank to Esoobac (1571, both ways): Hank, (918, -711.3), (906.4, -713.3), (905.2, -714.5), (904.8, 386.2, -720.5), (904.8,
  382.8, -726.5), (906.4, 382.2, -726.9), (910.7, -720.8), (916.4, 382.4, -716.1), (912, 384.62, -695), Esoobac (905, 383.43, -675). The console is 5 m from Hank on the walkway.
- Jacobs to Eiserloh (1883, one way): the base to E-104 route to (808, 389.18, 92), then (771.2, 380.8, -46.1), (770.8,
  -51.7), (771.2, -54.5), (773.6, 380.4, -56.9), (779.6, 379.8, -58.9), (788, 380.8, -58.9), (796.8, -56.5), (802, 380.6,
  -54.9), (842.4, 392.2, -32.9), (856, 395.2, -24.9), (856.8, 396.6, -22.1), Eiserloh (873, 385.62, 73).
- Eiserloh to the chamber corridor's foot (1883, 1882; both ways): Eiserloh, (876.8, 390.8, 87.9), (882, 393.8, 93.5),
  (886.8, 394.4, 95.5), (917.2, 397, 101.9), (920.4, 398.6, 100.3), (927.2, 400.8, 97.9), (930.8, 403, 97.5), (943.6,
  405.8, 101.5), (947.2, 404.6, 102.7), (945.6, 405.4, 111.1), (944.4, 404.8, 113.5), (926.4, 410.6, 116.3), (908.4, 412.2,
  111.5), (899.2, 413.4, 112.3), (889.6, 413.4, 115.1), (881.6, 418, 121.1), (879.2, 418.4, 125.9), (877.2,
  420.6, 143.9), pool 800023 (885.6, 420.6, 161.5), (884, 422.4, 170.7), pool 800024 (876, 421, 204.7), (877.2, 427, 217.5), (875.6,
  429.8, 231.1), (871.6, 431.4, 239.1), (857.2, 429, 243.9), (854.8, 247.1), (852.8, 428.4, 254.7), (855.2, 256.7), (864.4,
  430, 259.5), (872.4, 431.4, 263.5), pool 800025 (877.2, 435, 289.5), (878, 437.6, 308.7), (876, 438.4, 314.7), (877.6, 438, 318.5),
  (876.8, 435.8, 327.5), (880.8, 437.2, 333.5), (884.4, 438.2, 335.5), (888, 436.4, 333.1), (891.2, 436, 325.9), (901.2, 438.2,
  307.9), (909.2, 435, 289.5), (908, 430.2, 278.3), (910, 429.2, 270.7): inside 1882's area. The corridor on east climbs a
  57 degree band at (951.6, 258.8): do not go on.
- Bonree to the Atta pools (1573, both ways): the lift down from the deck, set 2's Larai route back to (-372, 343.55, -296),
  then (-370, 339.48, -307.9), (-370, 337.1, -320), (-364.8, 343.44, -337.5), (-356.4, 346.6, -336.5), (-353.2, 349.8,
  -340.1), pool 800027 (-350, 355.74, -350); pool 800026 (-380, 355.7, -360) straight west; pool 800028 (-330, 348.2, -350)
  straight east. Between the pools walk straight at each pool, with no via points (to-fix row 17: from (-374.7, 344.7,
  -346.3) the via points (-365, 355.7, -355) and (-340, 352.24, -352) gave up twice in the real client, the direct walk to
  the pools worked, 2026-11-16). The harness's client-floor line still sees short steep bands (58-59 degrees, under 1 m) on
  the direct lines from (-374.7, 344.7, -346.3) to 800026 and from 800028 back to 800027: the real client walks them. Do not
  take the navmesh's way to upstream's Atta pool 531693: it drops into the lava pocket (row 11).

Set 5, the Larai Atta chain and the Eastern Rim (migration `20271115000500_Thunderhead_rim_and_atta`). New rows: the tame
Tiamox 800029 (creature, a friendly copy of upstream's Tiamox 520064, no pool), the pad "Local Teleporter: Conscription
Transport Terminal (1575)" 800030 (525, 391.64, 350) and the links 550 to 800030 and back (the pad is 929 since the set 6
follow-up, to-fix row 21); next free id 800031. Field Sgt.
Barnes (510043, package 2363), Enforcer Bonree, Tiamox (520064) and Painrox (520063) are upstream's. Waypoint 325 is moved
down to the client floor (to-fix row 5, below). All three missions level 42 (ESTIMATE, D3).

- [ ] 1574 Up and Atta 'em (Ligo Thunderhead): Bonree offers it after 1573. The "Atta Musk" (111218) comes at the accept.
  The player's own tame Tiamox (friendly, cannot be hurt; marker "Tiamox" 269) stands at (-797, 391.8, 74), 49 m from
  upstream's Tiamox pool at (-830, 110), which is hidden from the player while the tame one lives (it still fights: keep
  away from it). Walk within 16 m of his place (1; the set 6 follow-up, to-fix row 20: he strolls up to 10 m off it): it follows. Then the checkpoints in turn, each an area r10 with the
  client's marker: 1 (-760, 377.94, 80) "Checkpoint 1" 270, 2 (-720, 377.79, 80) 271, 3 (-740, 369.4, 20) 272, 4 (-765,
  369.6, -48) 273. At checkpoint 4 the tame Tiamox goes and 3 "Return to Enforcer Bonree" opens (marker on Bonree). Turn in
  at Bonree: 240000 XP, 6750 credits, one of 14534, 119334, 12069, 49576; the musk goes. Look: Tiamox keeps up with the
  player at each checkpoint, the public Tiamox comes back after checkpoint 4, abandon and retake: the tame one is back at its
  place.
- [ ] 1575 Atta Standstill (Ligo Thunderhead): Bonree offers it after 1574. 1 and 2 in any order. 1: by the Atta Collector
  (upstream's local teleporter 550, -563.5, 384.1, 340.2) the player's own "Power Generator" (20594, name 245) at (-553.5,
  383.96, 340.2) and "Detonation Device" (7334) at (-559.3, 384.13, 344.4) (marker "Atta Collector" 286 r10): use the device;
  it blows the generator and completes 1. 2: step on the collector: it takes the player to the new pad by Painrox (525,
  391.64, 350); kill Painrox (upstream 520063, level 45, 5000 HP, at 550, 392.77, 350; marker "Conscription Transport
  Terminal" 287 r30) and pick up the "Head of Painrox" (111224, 100 % while 2 is open, the killer's). The pad takes the
  player back to the collector. Turn in at Bonree (he takes the head): 120000 XP, 6750 credits, one of 49172, 12143, 11953,
  15111. Look: the generator's blown look, the device's use bar, the pad arrival 2 s wait, the way back by the pad.
- [ ] 1886 Taking the Pills (Ligo Thunderhead): Field Sgt. Barnes (upstream 510043 at the Eastern Rim control point, 678,
  372.05, 201.2 on the platform since 20271115000550; upstream's y 369.85) offers it, no requirement. Five Bane pillboxes, each with the player's own Bane console on the ground beside
  it (class 7468, the client's names "Sector Alpha Data" .. "Sector Lima Data" 290-294, markers "Pillbox Alpha" .. "Lima"
  398-402 r10), locked to that pillbox's key. Within 20 m of a console its guard comes (a personal Thrax Soldier 531101, at
  the player); its death gives the pillbox's key (121303-121307); the console takes the key and gives the sector's
  "Bane Deployment Data" (121298-121302). 1 Alpha (412, 384.14, 123), then 2 talk to Barnes (his 19721), then any order 3
  Foxtrot (157.9, 431.13, 549.1), 4 Golf (102.4, 430.2, 518.7), 5 Hotel (55.1, 404.8, 497.1), 6 Lima (-253, 393.6, 437).
  Turn in at Barnes (he takes the five data): 90000 XP, 6150 credits, no items (ESTIMATE). Look: each guard comes and gives
  its key, the console's name and use bar, the console refused without the key, the mortars on the Alpha and Lima pillboxes
  (upstream's, they fire at the player there).

### Play sheet, set 5

- The way to the tame Tiamox (1574, the real client's route, 2026-11-16): the camp hospital (0.25, -437), the line north-west
  (-7, -417), (-128, -207); round the step at (-139.5, -196.7) by hand: (-125.7, -195), (-129.7, -191), (-135.9, -182),
  (-148.5, -156.7); then (-302, -28), (-430, 104), the Western Rim (-538, 201), the tame Tiamox (-797, 391.8, 74). Never the
  Larai passage at x -669, z -200..-162 (lava, to-fix row 18).
- The tame Tiamox to the checkpoints (1574, one way each; ScratchSet5Grid, the client floor checked): the tame Tiamox
  (-797, 391.8, 74), (-789, 386.78, 72), checkpoint 1 (-760, 377.94, 80); (-744, 377.8, 84), checkpoint 2 (-720, 377.79,
  80); (-714, 372.47, 45), (-732, 369.81, 24), checkpoint 3 (-740, 369.4, 20) (steep bands of 56-57 degrees round (-728..-736,
  24..33): keep to the line); (-762, 369.6, -45), checkpoint 4 (-765, 369.6, -48). Keep 30 m off upstream's Tiamox pool
  (-830, 110): it is hidden but fights.
- The terminal's pad to Painrox (1575, both ways): the pad (525, 391.64, 350), (532.3, 392.16, 367.7), Painrox (550,
  392.77, 350).
- The Foxtrot console to the Golf console (1886, both ways): (157.9, 431.13, 549.1), (153, 430.91, 549), (102.4, 430.2,
  518.7).
- Not yet walk-checked (follow-up; the navmesh's ways fail the client floor at the places named, so take care in the real
  client): the Larai lift foot to the tame Tiamox (580 m, west by (-600, -282), (-669, -231), (-741, -207), (-762, -183),
  then north along x -765; stops at the lift foot (-547, -232), (-582, -270), (-609, -279), (-650, -244), the river bank
  (-744..-762, -204..-183, next to the lava river: do not step down) and (-765, -30..-10)); the Larai lift foot to the
  Atta Collector (900 m, the same way to (-762, -183), then north); Barnes to the Alpha console (the straight line (678,
  201) to (588, 370.46, 189) passes the control point's west side; at the pillbox the navmesh runs over its roof: walk
  round it on the ground to the console's west side); Barnes to Foxtrot (650 m; a 56 degree band at (391, 409, 407) and
  the Foxtrot pillbox's roof); Golf to Hotel (a cliff at (57-66, 519-543): find the way down); Hotel to Lima and Lima back
  to Barnes (steep bands at (-159..-198, 498-534) and (-174..-156, 336-351), the Lima pillbox's roof).

Set 6, Quasso Station (migration `20271115000600_Thunderhead_quasso_station`). Map 2105
(`adv_arieki_ligo_thunderhead_quassostation`, a squad instance, client band 44-46), entered from Ligo Thunderhead by map link
90 at (-104.1, 435.6, 705.5); arrival (9.85, 46.2, -197.06) in the arrival tunnel (upstream's hospital 500058 and entrance NPC
500059 there). New rows: Communications Officer Andrews 800031 (Thunderhead Base, 4 m west of Commander Jawan 790671), Field
Medic Lacey 800032, the Dying Forean Prisoner 800033, the Bane Communications Tech 800034 (pool 800035), Jrigarax 800036 (pool
800037); next free id 800038. Levels 44 (1415: 45), ESTIMATE. All four scenes are bound to the squad's copy. The facility's
door is ArchBaneIndustrialEntranceV01 at (-7, 15, 100): walk in along x = -10 (the client's floor passes there; at x = -7 a
1.3 m step).

- [ ] 1391 Bug Em (Ligo Thunderhead to Quasso Station, radio turn-in): Commander Jawan (790671, 672, 339, -527) offers it, no
  requirement. 1 talk to Andrews (800031, 668, 339, -527): he gives the "Communications Bug" (110827). 2 "Infiltrate Quasso
  Station": go through map link 90 into the station and through the facility's door (area r15 round (-10, 16.75, 125));
  markers on the Thunderhead door and on the facility's door. 3 kill the Bane Communications Tech (800034, a level-44 Thrax
  Technician copy, 11892 HP, by the consoles at (-162, 24.77, 318) on the top floor; "Bane Communications Tech" n/1). 4 the
  player's own Bane console (7468, the client's name 120 "Communications Terminal", at (-160, 24.77, 322), marker "Bane
  Communications Center" 198): not usable before 3, locked to the bug; its use takes the bug and completes 4. 5 talk to Lacey
  (800032, 10.4, 46.17, -165, in the arrival tunnel; marker "Medic Lacey" 207). Then Headquarters pays by radio (from the
  mission log): 120000 XP, 9000 credits, one of 123021, 123171, 123261, 123181. Look: the bug in the bag after Andrews, the
  console's name and lock, the console refused before the Tech dies, the radio turn-in.
- [ ] 1578 Help Bug Em (Quasso Station): Lacey offers it, no requirement (the client's split from 1391 is not built: a player
  may hold both). Her own bug (110828) at the accept; 3 the Tech, 4 the player's own console (locked to her bug), 5 talk to
  Lacey; turn in at Lacey: 120000 XP, 9000 credits (ESTIMATE), no items.
- [ ] 1415 Kill the Crustie (Quasso Station to Ligo Thunderhead): Lacey offers it after 1391. 1 kill Jrigarax (800036, Thrax
  boss class, level 45, 4900 HP, in the deep control room at (-424.5, -49.23, 193); marker "Thrax Lieutenant" 208 r15) and pick
  up the "Bane Battle Plans" (110892, 100 % while 1 is open, every squad member with the mission his own). 2 take them to
  Jawan (Thunderhead Base): his talk; turn in at Jawan: 220000 XP, 11750 credits, no items. Look: the plans on the corpse for
  each member, Jawan's talk text 12595.
- [ ] 1454 The Other Cell (Quasso Station to Ligo Thunderhead): the Dying Forean Prisoner (800033, in the prison chunnel at
  (-479.2, -47.06, 172)) offers it, no requirement. 1 the player's own Bane keyboard (20631) 6 m south of him at (-479.2,
  -47.23, 166) (marker "Quasso Station Prison" 206): its use gives a "Bane Datapad" (42418, standing in for the client's data
  device) and opens 2. 2 talk to Andrews: he takes it; turn in at Andrews: 60000 XP, 6750 credits, one of 3x 111030, 1x 47601,
  3x 111020, 6x 45066. Look: the prisoner's offer text 12946, the keyboard's use bar, Andrews' text 12953.

### Play sheet, set 6

- Into the station: through map link 90 at the Thunderhead door; from the arrival north along the arrival tunnel (x 10.4) to
  Lacey; down the tunnel ramps to the yard (y 12-16) and to the facility's door at (-7, 15, 100): walk in at x = -10.
- Not yet walk-checked (follow-up, over the 30-min probe rule): the facility's door to the top floor's console room (the
  navmesh's way fails the client floor at the ramp near (-9.4, 156..166): find the stairs in the real client), the facility
  to the deep control room (Jrigarax) and to the prison chunnel (the prisoner). The server's navmesh does not join the yard
  and the facility at the door (D56): creatures do not follow through it.
- Cover (day-one, upstream C35 kind): the cover file's terrain lies over the station's floors in x -250..250, z 100..300 (the
  entrance hall and its corridor): sight lines there are cut and weapon damage drops to 10 %. The console room (-160, 322),
  the deep control room and the prison (x < -250 or z > 300) are clear. Fights in the entrance hall may feel weak (watch;
  a local cover fix as 1988's is recommended, not built).

### Set 7: Quasso Station radio chain (1411-1414)

Set 7 (branch thunderhead_set7, migration 20271115000700_Thunderhead_quasso_chain, not deployed). Headquarters' radio chain
after 1391 Bug Em, all in the squad's copy of Quasso Station (2105) and all turned in by radio (from the mission log). Each is
offered by radio when the one before is rewarded, and again on arrival in the station. New rows: the Juggernaut 800038
(Crucible 770041 copied at level 45) in pools 800039 (Juggernaut Warehouse 01, (137.2, 15.53, 227.8)) and 800040 (Warehouse
02, (-102, 15.53, 355.4)), two each, respawn 300 s; Bane Stasis Room 04's pool 800041 (upstream's Room 03 pool 531754
copied to (-376, -17.33, 309)); Lt. Brown 800042 (name 9601, Harris' look, friendly). Next free id 800043. All places ESTIMATE
(probed on the navmesh and the client floor 2026-11-16).

- [ ] 1411 Explosive Reinforcements: radio after 1391, level 44. 1 the player's own Generator Control Panel (7468, name 119,
  at the north end of the observation room, (5, 44.02, -84), north of the arrival tunnel; marker on it, and "Bane Landing
  Pad" 210 on the middle pad (8.4, 12.82, 13.4)): its use completes 1. Radio turn-in: 55000 XP, 6600 credits, one of 6x
  45063, 3x 45447, 1x 111233, 3x 111049. Look: the panel's name and use bar.
- [ ] 1412 Stopping the Unstoppable: radio after 1411, level 45. 1 and 2 each warehouse (markers 199, 200): kill both
  Juggernauts of its pool, or use that warehouse's Kill Switch (7468, name 139; (136.4, 24.71, 305.2) and (-180.2, 24.71,
  356) on the catwalk platforms; marker on each). Radio turn-in: 120000 XP (ESTIMATE), 9000 credits, one of 46150, 41297,
  21120, 30187. Look: the Juggernauts' level and fight; after a switch they still stand (D69).
- [ ] 1413 Barracks Sweep: radio after 1412, level 45. 1-4 clear each Bane Stasis Room's pool (531756, 531755, 531754,
  800041; markers 202-205), or: 5 (optional) use the Experimental Bane Poison (7468, name 124, in the infirmary (-447.2,
  -9.29, 147.8)): the poison 97542; 6 use the Ventilation Control Receptor (7468, name 125, in the tunnel below Room 04,
  (-375.2, -24, 316), locked to the poison): it takes the poison and completes 1-4. Radio turn-in: 120000 XP, 9000 credits,
  one of 12095, 18288, 12137, 12081. Look: the poison in the bag, the receptor refused before.
- [ ] 1414 Missing Troops: radio after 1413, level 46. In the east prison chunnel (marker "Quasso Station Prison" 206): 1, 2
  walk to Sandra's and Alex' cells ((-359, -45.51, 188), (-359, -45.51, 194), the raised east bank; no NPC); 3 Brown's cell
  ((-359, -45.51, 200)). Then either 5 the Kill Switch (7468, name 139, (-365, -47.39, 186)): Brown dies; or 6 the Cell Door
  Control (7468, name 140, (-364, -47.39, 195) since the set 7 follow-up): Brown follows, 7 walk to Lacey (arrival tunnel, (10.4, 46.17, -165), marker
  207): Brown dies there. Radio turn-in: 120000 XP, 9000 credits, one of 12111, 12047, 119102, 12057. Look: Brown's name and
  look, his follow as far as the facility's door (he cannot pass it, D56).

### Play sheet, set 7

- The station's walks: as set 6 (arrival tunnel, the yard, the facility's door at x = -10). Checked on the client floor
  (2026-11-16): the arrival to the panel; warehouse 1 to its Kill Switch; Room 01 to the infirmary, to Room 04, to the
  prison; Room 04 to the receptor; Rooms 01, 02, 03; the prison floor to the east cells; the top floor's console room
  (-162, 24.77, 318) to Kill Switch 2 (-180.2, 24.71, 356) and back (set 7 follow-up). NOT passed: warehouse 1's switch to
  warehouse 2 and warehouse 2 to its switch (the readiness walks 1412 1-2, 2-3): the ways into and out of the warehouses
  cross a 0.5 m sill with a crack in the client's floor at (119, 227) and (-86, 361), (-102, 338), (-106, 374). Go to Kill
  Switch 2 by the top floor (console room), not through warehouse 2; watch for a stop at a sill.
- The station is hostile: the walks pass upstream's Thrax pools (as set 6, D65). The poison stands in the infirmary's Thrax
  ground (531751), the receptor in the tunnel's (531749) and Room 04's (800041).

### Set 8: Rivasa Atta Colony, the Black Cat officers (1424-1427)

Set 8 (branch thunderhead_set8, migration 20271115000800_Thunderhead_rivasa_colony, not deployed). All four in the squad's
copy of Rivasa Atta Colony (2112, through Ligo Thunderhead's door, map link 91 at (-955, 390, 111.8); arrival (36.8, 152.1,
-453.9)), each taken and turned in at its officer in the arrival room. No requirements (TaRapedia). New rows: the officers
Colonel Pfund 800043 (31, 152.5, -461; (33.5, 154.9, -441) since the play follow-up), Major Sharman 800044 (31, 154.43,
-444), Lt. Colonel Kundla 800045 (41, 152.5, -461; (40.5, 155, -441) since the play follow-up),
Captain Westhead 800046 (41, 154.43, -444) (friendly, level 44, server-only packages); the Atta Imperial Guard 800047 (copy
of 520002) in pool 800048 (-48, 67.05, 402) and General Zothgar 800049 (Thrax boss class 10504, level 44, 4900 hp) in pool
800050 (-56, 66.93, 416), both in the Queen's Chamber, 300 s. Next free id 800051. All places ESTIMATE (probed on the navmesh
and the client floor 2026-11-16).

- [ ] 1424 Operation Sledgehammer: Pfund, level 44. 1 walk into the Queen's Chamber (marker 123 "Queen Chamber", r25 at
  (-62.6, 64.6, 395.2)); 2 kill the Atta Imperial Guard, 3 kill General Zothgar (any order; markers on each). Turn-in at
  Pfund: 190000 XP, 10750 credits, one of 12137, 12129, 12087, 14534. Look: the Guard's and Zothgar's names and levels.
- [ ] 1425 Slam the Door Closed: Kundla, level 43. 1 the two Power Generators (name 245) in the Bane Incursion's chunnel
  ((-191, 105.61, 113), (-192, 105.61, 135); marker 243 between them): use the Detonation Device beside each ((-188, 105.61,
  110), (-188, 105.61, 139)) (the generators cannot be shot down: not interactable, a hit does nothing, as Ashen's 1500);
  walk to device 1 along x -188 from the north and use it from (-188, 105.75, 113.5) (3.5 m; from the generator's west
  side, (-191.9, 114.2), the generator is in the way); 2 then three Thrax Technicians come in the chunnel by generator 1
  ((-188, 105.78, 116), (-185, 105.92, 118), (-188, 105.84, 120); play follow-up, row 31): kill all three.
  Turn-in at Kundla: 180000 XP, 10250 credits, one of 12119, 47916, 49172, 11983. Look: the generators blow, the
  technicians come and attack.
- [ ] 1426 Anthill Exterminator: Westhead, level 43. 2 in the Burial Chamber (marker at (81, 29.18, -38), r20) kill the
  three Atta Soldiers by the two bodies (counter Guards Killed); 1 then search both bodies ((81, 29.18, -8), (81, 29.18,
  -69)): ten Rivasa Poisoned Flares; 3 and 4-13 place a flare at each Strategic Location #1-#10 in order (each spot usable
  only after the one before; marker on each): #1 (-62, 89.93, 124), #2 (-70, 82.89, 193), #3 (-135, 75.31, 256), #4 (-216,
  68.81, 262), #5 (-300, 56.68, 277), #6 (-365, 49.93, 297), #7 (-398, 41.68, 280, Food Storage), #8 (-159, 48.13, 392), #9
  (-115, 56.06, 403), #10 (-98, 59.81, 399, on the way from #9 to the Queen's Chamber; audit 2026-11-27: not (-25, 66.81,
  383) behind the chamber, whose leg passed the Imperial Guard). Turn-in at Westhead: 190000 XP, 10750 credits, one of
  12117, 47916, 45763, 12027. Look: the flare spot's look before and after (states 119/121 ESTIMATE, D80).
- [ ] 1427 Destination Nowhere: Sharman, level 42. 2-7 Teleporter Alpha-Foxtrot: at each site a Power Generator with a
  Detonation Device beside it (marker 243 on each): Alpha (14, 136.68, -240), Bravo (-49, 121.43, -177), Charlie (-105,
  120.43, -215), Delta (8, 65.93, -52), Echo (-204, 69.06, 179), Foxtrot (-168, 105.06, 122); 1 counts n/6. Turn-in at
  Sharman: 190000 XP, 10750 credits, one of 36937, 21100, 36638, 30935. The generators cannot be shot down (as 1425's).

### Play sheet, set 8

- Into the colony: through map link 91 on Ligo Thunderhead; the officers stand 11-14 m north of the arrival, on the room's
  north step (since the play follow-up: Sharman and Westhead in front, Pfund and Kundla a row behind). The arrival is the exit
  link 120 itself (r6): walk straight from it to an officer or on north to the colony; do not walk back across the arrival
  spot (it sends the player to Ligo Thunderhead). The way down to the deep colony crosses the navmesh seam (day-one D76): the walks join the seam top
  (-83.6, 118.9, 9.6) and the seam foot (-50, 92.5, 70.8) on one straight line (ThunderheadRivasaTests.Walks, "the seam
  foot to the seam top"); the day-one seam points (-59.6, 102.9, 56.4) and (-58.4, 98.5, 60.8) lie 1.5 and 2.6 m off that
  line and are not corners of it. Creatures do not follow across the seam.
- Every leg is a declared line of corners on the client floor (ThunderheadRivasaTests.Walks, there and back); see the
  triage's set 8 notes for the legs that needed hand corners.
- The colony is hostile all through (upstream's Atta and Bane pools, D81): 1425's generator 1 and device 1 stand 3.7 and
  4.5 m inside the Bane Incursion's pool 531789 (generator 2 and device 2 at its edge; the technicians, since the play
  follow-up, 8-12 m inside it); 1427's devices
  Alpha, Charlie, Delta, Echo, Foxtrot 15.5, 12.5, 3.1, 13.5, 8.3 m inside pools 531788, 531786, 531790, 531787, 531789,
  Bravo 20.5 m outside 531786; the Imperial Guard 3.9 m inside the Queen's Chamber pool 531769. The way out of the arrival
  room passes pool 531773 (Atta Soldiers, (37, 161.7, -396.8), r13.6).
- Clearance breaks (QUEST-RULES: 60 m between hostile pools, places 34 m and walks 30 m from pool circles, bosses 35 m):
  - The boss pools 800048 (the Guard) and 800050 (Zothgar) stand 16.1 m apart: both in the Queen's Chamber, as 1424 needs
    them (the client's objectives 2 and 3 in the chamber of objective 1).
  - Flare spot #10 (-98, 59.81, 399) is 17.8 m from the circle of upstream's Queen's Chamber pool 531769 (r20 at (-60.8,
    64.1, 392.2)), and the legs #9 -> #10 and #10 -> the seam foot touch that distance at #10 (D81: the colony is Atta ground
    all through; the old spot was 17.0 m from it). The Guard is 50.1 m and Zothgar 45.3 m from #10 (bosses: 35 m, kept).
  - The rest of the set's places and legs inside or near upstream's pools: D81 (the hostile-ground line above).
- Squads (audit 2026-11-27): in the squad's copy each member's kills, uses and searches count for every member who has the
  mission. A member who takes 1425 or 1426 late, or was off the copy, still finishes: 1425's hidden tally opens only with
  its 2 and 1426's with its 1, so another member's technicians or searches cannot fill them early. 1424: a kill before the
  member's own chamber entry does not count for them (the boss comes back on its own 300 s).
- Full bag (1426's flares; D85): alone, a full mission item bag refuses the second body's search as a whole (the body
  stays closed and usable; free a slot and search again). In a squad the search is shared, so it goes by the squad's credit
  delivery: the body opens at once, the flares wait (the server retries each second and logs a "remains pending" error
  line each time) and arrive as soon as a slot is free; 1 then completes and the mission goes on. Test: free a slot, wait
  a second, check the ten flares and #1's spot.
- Cover (day-one D77): the cover file's terrain lies over the floor on some routes (weapon damage there drops to 10 %): watch
  fights at the arrival side (x 0..25, z -350..-300; x -100..-75, z -125..-100), the west passage from the Queen's Chamber
  (x -225..-200, z 325..400), the Burial route (x -50..0, z -75..-50) and Food Storage's west (x -500..-425, z 200..375).

### Set 9: the Fault Lever (1764-1766)

Set 9 (branch thunderhead_set9, migration 20271115000900_Thunderhead_fault_lever, not deployed). All three in the squad's
copy of the Fault Lever (2103, through Ligo Thunderhead's door, map link 89 at (0.39, 323.6, -14.9); arrival (0.5, 325.75,
120), a closed tunnel cross). The map's three stations are separate floors: new local teleporters join them (class 29648,
both ways): arrival room west cap 930 (-26, 325.61, 146) <-> West station 931 (-294, 319.59, 143); east cap 932 (27, 325.61,
146) <-> East station 933 (260, 295.59, 35); north cap 934 (0, 325.61, 173) <-> North station 935 (46, 345.61, 340). New
rows: Engineer Danners 800051 (copy of Harris, level 47, run 7 / walk 2, a scene actor), Zlinar 800052 (copy of the Thrax
Technician 531031, level 47) in pool 800053 (-177, 359.59, 340), 300 s. Next free id 800054. All places ESTIMATE (probed on
the navmesh (local rebake) and the client floor 2026-11-27). Needs the local Fault Lever navmesh and cover files
(data/navfix/, below).

- [ ] 1764 Wrench in the Gears: Commander Darren (Thunderhead Base), requires level 47, turned in by radio. 2 take pad 930,
  walk into the West station's entrance (r8 at (-294, 319.59, 168)); 3 the Bane crate (-262, 351.61, 340) gives the Whiskey
  Key, the Whiskey Lock (console, name 280) at (-194, 359.59, 340) takes it (without the key it refuses); 4 the "Whiskey" Fault
  Hammer Console (name 57, marker 151) at (-234, 359.59, 342); 6 kill Zlinar (-177, 359.59, 340): the Yankee Key; 5 each
  Power Conduit Explosive (name 311, refuses without the Yankee Key) blows its Power Conduit (name 240): (-188, 311, 260) and
  (-405, 343, 274) (markers 97, 332), n/2; 8 back by pad 931, pad 932 to the East station, walk into its entrance (r8 at
  (260, 295.59, 50)); 9 the "Zulu" Fault Hammer Console (name 60, marker 154) at (260, 295.59, 68); 10 the East conduits'
  explosives (152, 287, 167) and (368, 287, 167), n/2. Radio: 300000 XP, 10000 credits, one of 26578, 46103, 46135, 46167;
  the key goes; the radio offers 1766. Look: the crate opens, the lock and consoles turn, the conduits blow.
- [ ] 1765 Process of Elimination: offered by radio on arriving in the Fault Lever (level 47), turned in by radio. 1 kill
  ten Atta (Soldier, Harvester, Grub; markers on the West pools 531729, 531728, 531731); 2 walk into the West station's
  secure room (r5 at (-278, 351, 372)). Radio: 150000 XP, 10000 credits, one of 26809, 26810, 26864, 26931.
- [ ] 1766 Proof of Assurance: offered by radio after 1764 (and on arrival), turned in by radio. Danners (unhurt) by the
  cross (-3, 325.61, 150); 1 kill the four Bane at the north cap (Thrax Soldiers and Grenadiers); Danners goes to the
  North station (46, 345.61, 348); 2 take pad 934, walk north from the pad past Danners (r6, the corridor's whole width:
  he follows you), walk into the Lever Control Room (r8 at (-10, 353.6, 480)): he stands in the control room at
  (-8, 353.6, 477), however far he lagged (row 33, migration `20271115000960_Thunderhead_1766_danners_stays`); 3 the Eloh Reliquary in the
  north Atta cave (66, 336.6, 465) gives the Eloh Bomb, the Power Conduit Explosive at (-69, 345.54, 446) takes it and
  blows the main generator. Radio: 300000 XP, 12500 credits, one of 48061, 48161, 50532, 50563. Look: Danners following
  through the hall, the reliquary's open state.

### Play sheet, set 9

- Local files (never committed): `data/navfix/adv_arieki_ligo_thunderhead_faultlever.nav` (fine profile rebake) and `.cover`
  (C42 method, floors below y 250 ignored). Install both in the server's navmesh/ with skip-worktree before the test.
- The pads take whoever stands within 2 m; set down on the far pad you are not sent back until you step off and on again.
  West and East pads land inside a Thrax pool (531739, 531741: retail's station entrances are guarded).
- Every leg is a declared line of corners (ThunderheadFaultLeverTests.Walks). 24 are proven on the client floor there and
  back (F1, 2026-11-27: Zlinar to West conduit 1, conduit 1 to conduit 2, conduit 2 to pad 931, pad 931 to Atta pools
  531729 and 531728, the secure room to 531731, 531731 to 531727). The other three (the West entrance to the crate, the
  crate to the Whiskey Lock, pad 931 to the secure room) the real client walked on 2026-11-28 with the corners below; the
  test's client-floor check still refuses a few of their spots (WestLegsRefused: the entrance room at (-296, 319.6, 180),
  pad 931's start at (-301, 319.6, 195), the deck at (-232, 335.6, 205), the ramp top at (-176, 343.1, 209), the 351.8
  floor along z 369 at x -182..-186), so the test does not assert them. The West routes: out of the entrance room (319.6) by
  its west stair along z 232 down to the landing (315.1) and the diagonal flight to the 311.6 floor; north along x -331,
  but by (-335.7, 311.6, 270.1): straight on, the client stops at a collision at (-331.2, 311.6, 269.9); east under the
  walkway along z 283 to (-296, 311.6, 280), up the stair west along z 280 onto the walkway (x -310) and north on it; on
  the 335.6 deck keep its west edge (x -305, z 241-264), not the machine pit's ramps (x -303..-268, z 244-260): by (-302,
  337.2, 249), over the hump to (-297, 335.6, 242) and east along z 240 (the navmesh corner (-299.75, 336.03, 240.55) does
  not pass); east to (-188, 335.6, 206), up the ramp and north on the x -175 floor to (-174, 348.8, 262); climb by (-174,
  350.3, 265), (-177, 351.3, 274) to (-184, 351.5, 276) (the navmesh corner (-174.8, 350.2, 264.4) stalls 1 m low). To the
  crate: the z 276 stair up west to the 359 walkway, north on x -206 to z 331, east to x -190 and south on it to z 308,
  down the z 308 stair east to the 351.8 floor, north on x -170 to z 369, west along z 369 and south-west to the crate. The
  crate to the Whiskey Lock: the same way back up the z 308 stair, north on x -190 to the lock. Pad 931 to the secure
  room: as to the crate, then west along z 343 to (-274, 351.8, 343) and north by (-277, 351.8, 354) into the room. Zlinar's
  deck to the 351 floor: the walkway south to the stair at z 276 (down east to (-184, 351.5, 276)). The Atta pool legs end
  on the floor at the pool's point (531727's point is 8.8 m under the ground, the others over it).
- Squads: each member's kills and uses count for every member with the mission; 1765's and 1766's tallies are open from the
  accept (no gate), a late or off-copy member finishes with their own Atta / Bane (tests). Zlinar's key drops for each member
  whose 6 is open; a late member waits for his 300 s respawn.
- Squad items: each member has his own crate, lock, reliquary and explosive. The Whiskey Lock takes the Whiskey Key and
  1766's explosive takes the Eloh Bomb at the member's own use (the object's sequence), not with the objective's completion.
  A mate's use completes your open 1764 3 / 1766 3 even if you hold no key or bomb, and nothing is taken from you; a key or
  bomb you already hold stays in the bag until the mission ends (it goes with the mission). Check in a squad: both at 3, one
  uses the lock (or the explosive): the other's 3 is done and the other's next kill still counts.
- 1764's Yankee Key: the turn-in takes it (the key goes with the mission). It is Zlinar's loot, the character's own item, and
  the bag lets you destroy it. Destroyed after 6, the radio turn-in fails until you abandon and take 1764
  again (6 opens again, Zlinar drops a new key). Do not destroy it.
- Clearance breaks (D98, accepted): Zlinar (-177, 359.59, 340) stands inside upstream Thrax pool 531734's circle (r30; boss
  clearance 35 m broken: he fights with that pool's guards, retail's facility, ESTIMATE). Every route between the set's
  places runs through upstream's facility pools (walks 30 m rule broken): 1764 through 531729, 531732, 531734, 531736,
  531739, 531741, 531742, 531746; 1765 through 531732, 531734, 531736, 531739, 531742 and Zlinar's 800053; 1766 through
  531730, 531733. The West and East pads land inside 531739 and 531741. Reason: the Fault Lever is a Bane facility, its
  floors are the upstream pools' rooms (as D81 Rivasa, D65 Quasso).
- Full bag: the crate (Whiskey Key) and the reliquary (Eloh Bomb) refuse as a whole (still closed and usable); free a slot
  and use again. Zlinar's key is the character's (kept at an abandon; held, 6 completes when it opens on the retake).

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

- 1570, 1571: Tonnes and Hank are new (the World DB has neither): copies of Captain Flynn Harris' row and look. Hank stands
  on the walkway by waypoint 87, not on its pad (the pad is not reached on the client floor, scout and walk check). The
  Flaregasher and Lasher pools are new (ESTIMATE places) on the way from Tonnes to Hank. 1570's client tracker (2) is a
  hidden tally; 3 is a guide marker to Hank.
- 1571: the map has no named console by waypoint 87 (scout: nothing within 80 m): the console is the player's own personal
  object (human computer 9478) under the client's name 187. Esoobac stands (radius 0) at the ramps' foot; TaRapedia says he
  hovers on the ramps. The matrix drops for the killer only on the open map (MissionLootSharers shares mission loot only in a
  squad's instance); the 2007-11-13 patch note says it drops for the whole group. TaRapedia's "Watch out for the Thrax that
  spawns in the teleporter once you've fixed the waypoint console" is not built.
- 1883: the client's objective 3 "Tracker" is left out (D5). The reward has no source (ESTIMATE, as D17).
- 1882: the area of 9 is at the foot of the chamber's corridor, 70 m west of the gate: the gate's Logos lock (Night, Place,
  Hold) is not built (no server object takes Logos), the corridor's last climb fails the walk check and the chamber floor is
  not on the navmesh. The client's hidden page counters 2-8 are server flags. The quiz is one talk per page (the server's
  choice topics end the talk).
- 1573: the three Atta pools are new (ESTIMATE places); upstream's only Atta pool on the map (531693) is past the lava
  pocket (row 11).
- 1570 (upstream, not changed): the Brimstone Cavern lies under the map's cover-file terrain (as C35's 1988): the readiness
  check finds 43-93 % of the short same-floor sight lines round the cavern's pools "behind cover" (Cover.Modifier: player
  shots cut, creatures may not shoot). Look in the real client at the damage on the cavern's Flaregashers and Lashers. Esoobac
  (now 21 %) and Vashtar pool 800023 (16 %) were moved off such spots; the pass's other pools measure 9-10 %.

- 1574: the lure is the escort follow: the tame Tiamox follows the player (the musk), and each checkpoint is the player's
  own area entry (the server does not check that Tiamox is in it; he keeps up with the player). The client's objective 4
  "Tracker" is left out (D5). The public Tiamox is hidden from the player, not removed (it still fights).
- 1575: the collectors' "while they are activated" (a timed state) is not built: the generator can be blown at any time. The
  generator and the device are the player's own objects (no explosive item: the client gives 1575 none). The Conscription
  Transport Terminal's walls, troops and forcefield (TaRapedia's walkthrough) are not on the map: Painrox stands on the open
  ground; the collector (upstream's 550, linked to nothing) now takes the player to a new pad by him (Ellatha's "use
  teleport at 550, 350", read as the collector at -550, 350, ESTIMATE). Painrox's head is the killer's only on the open map.
- 1886: the pillboxes are low bunkers (no room inside, the client's floor 1.4 m under their roof): the consoles stand on
  the ground beside them, not inside. The guards are personal scene creatures (no corpse loot): the key comes at the guard's
  death. The places of the sectors (Foxtrot, Golf, Hotel, Lima) are ESTIMATE: the client gives none; they are the next four
  pillboxes west of the control point. The client's objective 7 "KeyTracker" is left out (D5). The reward has no source.
  Upstream's mortars on the Alpha (592270) and Lima (592260) pillboxes are a documented break (30 m rule).
- 1886 (set 5 audit; as 1230's to-fix row 13): each guard is a hostile scene creature that attacks (QuestSceneIntents.Attack,
  not OwnerOnly). After an abandon a guard that is still alive may stay and fight on. If it does, a retake can meet a second
  guard next to it (the new run's). Not asserted: the harness shows the old guard gone at the abandon
  (TakingThePillsAbandonedWithTheGuardAliveStartsAgain logs it); the real client is not yet seen.
- 1886, abandon and retake: the guard comes at an area entry (20 m round the console). A retake while the player stands inside
  the 20 m brings no guard: walk out past 20 m and back in.
- 1886 watch item: one guard per key. A guard that is lost without dying (it leashes away, or it is gone at a server restart)
  gives no key, and only an abandon and a retake bring a new guard. Watch for it in the real client.

- 1391: the turn-in is by radio (the client's turn-in text 11936 "now we can communicate with you inside the depths of the
  base" is Headquarters', said to a player still in the station; TaRapedia names Jawan as the giver only).
- 1391 / 1578: the client gives 1578 (the second half of 1391) to a player who came without Bug Em; that split is not built
  (no mission exclusion): a player may hold both, each with its own bug and console. 1578's reward has no source (ESTIMATE:
  1391's XP and credits, no items).
- 1391 / 1578: the console is the Bane console 7468 under the client's name 120 "Communications Terminal" (no communications
  console class in the client); 4 "on the top floor" is the console room at (-160, 24.77, 322) (ESTIMATE).
- 1415: TaRapedia's "several waves of assorted Bane before Jrigarax appears" is not built: Jrigarax stands in his room from
  the start (ESTIMATE place: the deep control room). Giver Lacey (TaRapedia) although the offer text 12226 says Andrews
  radioed the player.
- 1454: the client has no data device item for 1454: a Bane Datapad (class 21061, template 42418) stands for it. The Bane
  computer is the player's own keyboard 20631 by the prisoner (ESTIMATE place).
- Quasso Station's waves are not built; 1411-1414 are set 7 (below). 1403 Scrambled is not built (review item).
- 1411-1414 (set 7): offered by radio after the mission before and on arrival in the station; turned in by radio. A player
  who took 1578 instead of 1391 gets no 1411 (it requires 1391). The offer of 1413 at TaRapedia's spiral ramp is not built.
- 1411: the explosion and the pads' end are not shown (the pads are map statics); the dropships' troop exchange is not built.
- 1412 / 1413: a Kill Switch or the poison completes the objectives but leaves the Juggernauts / Thrax standing (no scene
  intent kills a public pool's creatures). A pool dead before the accept does not count: kill it again after its respawn.
  1412's XP has no source (ESTIMATE). 1413's client counter 12430 (no text) is left out.
- 1414: Sandra and Alex have no NPC (the client has no name for them; found dead). The walk to Lacey is checked for the
  player only: Brown cannot follow through the facility's door (D56); he dies at Lacey as the client's text says.
- 1411-1414: all places ESTIMATE (no source gives them; TaRapedia's Kill Switch places {135, 308}, {-185, 353} and the
  client map's labels used).
- 1424-1427 (set 8): no source gives a place; all ESTIMATE. The officers stand in the arrival room, not on its raised
  terraces (a knee-high edge the client floor refuses).
- 1424: Pfund's Black Cat escort ("take some of my girls with you") is not built: the player goes alone. Zothgar is a Thrax
  boss row (Mitecht's class); the client gives "Bane General" no class of its own.
- 1425: TaRapedia's first set of technicians (it does not count) is not built: one set of three, the one that counts. The
  doors the generators power are not shown.
- 1426: the flares come with the second body (both searched: ten), not five a body (a squad copy issues items by the
  mission's action, QUEST-RULES). The flare spot is the client's dropzone flare acceptor 23150; its states 119/121 are the
  acceptors' (ESTIMATE). Objective 2's client name "Find Moritz & Jarlen's Corpses" counts the guards (its counter text).
- 1427: six sites (the client's six objectives), not the log's "eight"; each a Power Generator with a Detonation Device (the
  client has no goop-canister class); no teleporter prop stands.
- 1764-1766 (set 9): no source gives a place; all ESTIMATE. The stations are joined by new local pads (retail's were dynamic
  teleporters; the Hex and Poly Key gates are not built: a local pad has no lock). Sxirx, Xranix, Juox, Thyenx and Creanx are
  not built.
- 1764: 2's counter "West Hammer Facility Key" is left out (the entry is an area); 7 "Power Conduit View" (a camera view) is
  left out: the server has no mission camera. One key a gate: the Whiskey Key (crate) for the control room, the Yankee Key
  (Zlinar) for the West conduits; the X-ray Key, the terminals and the conduit gates are not built. Turned in by radio
  (the text names no one to go to).
- 1765: the Atta of the Fault Lever are the same rows as set 4's on Ligo Thunderhead: a kill there counts too. The keycard of
  the turn-in text is not built; 2 is the area of the secure room. The count of ten is ESTIMATE.
- 1766: Danners cannot die (no fail text). He follows the member from the North station's entrance (the client's "take him
  to the Lever Control Room"), not the other way; he does not take the pads: he waits inside the North station after 1.
  The Bane come at the accept, not by the upper teleporter outside the fault.
  Row 33 (real client 2026-11-28): set 9 only turned his follow off at 2, so he stood where he had lagged (he walks until
  20 m behind, so up to 20 m back in the corridor, outside the r8 area). Since 000960 the follower goes at 2 and his own
  Danners stands at (-8, 353.6, 477) inside the room (ESTIMATE: no source places him), a short pop from the corridor.
  Tester tool: the client helper's `near` prints only the 40 nearest entities and rc.py filters by name after that cap; in
  the control room 40 props stand within 13 m, so a name scan there can miss a creature 13 m off. Scan small radii.

## Play follow-up (migration `20271115000950_Thunderhead_play_follow_up`)

From the real-client play of 2026-11-27 and 2026-11-28 (to-fix rows 27, 28 and 31 and the tester's notes).

- 1414 (data): Lt. Brown can fall on the way to Lacey: the station's foes may kill him during the escort. His role now has a
  defeat sequence: his death is the scene's defeat (the death ends his follow; no reward or objective change). Walk on to Lacey
  anyway: 7 (the player in her r8 area) still completes, then 4, the hidden 8 and the radio turn-in (tests
  MissingTroopsLtBrownKilledOnTheWayIsTheScenesDefeat, MissingTroopsWalksOnToLaceyAfterLtBrownFell).
- 1414, Brown's cell: walk the line (-361.3, 189.9) -> (-360.5, 195) -> (-359.2, 200) (from the chunnel floor up to the raised
  east bank). A straight line from Sandra's cell (-359, 188) stops at (-359.2, 190.6) (real client; the client-floor check
  refuses it there too).
- 1391, the walk back down from the top floor: the corner (-10.44, 16.75, 144.48) is not reachable on the client floor from
  (-11.5, 16.8, 153.3) (real client). Use the line (-8, 150) -> (-10, 140). The client-floor check passes that line both
  ways. It does not show the stop at the old corner, so the real client is the only evidence for it. No test or play-sheet
  leg declared the old corner.
- Rivasa Atta Colony (data, row 28): the arrival is the exit link 120 itself ((36.8, 152.1, -453.9), r6; the link fires on
  entering its circle). Set 8's south pair stood on the far side of it: a real-client walk from Kundla (41, -461) to Westhead
  (41, -444) crossed the circle and sent the player out to Ligo Thunderhead. Pfund moves to (33.5, 154.9, -441) and Kundla
  to (40.5, 155, -441), on the north step a row behind Sharman (31, 154.43, -444) and Westhead (41, 154.43, -444), still in
  the arrival room (D79). No straight walk between two officers or from an officer to the colony way north comes within
  7 m (r + 1) of the link's centre; a walk from the arrival leaves the circle and does not come back (test
  NoOfficerWalkEntersTheExitLink). On the navmesh and the client floor, seen from 2 and 4 m on all four sides.
- 1425 (data, row 31): set 8's three technicians stood at (-187, 105.8, 103), (-190, 105.6, 101), (-185, 105.6, 101):
  south of the chunnel's closed south bulkhead door (client entity 134419591464525, its collision plane at z 104.5), on a
  13.6 m2 navmesh island. They stayed there, did not attack, and every shot was "wholly behind cover" (0.1 of the damage)
  even from 3 m; their Repair outran it. They now come in the chunnel by generator 1, inside both doors: (-188, 105.78, 116),
  (-185, 105.92, 118), (-188, 105.84, 120), 3.6-4 m apart, on the player's region (a path to device 1), each seen with all
  six cover points clear from 2 and 4 m on all four sides (local and upstream cover), and seen by the client's sight rule.
  Kill the Technicians' marker moves to technician 1. Look: they attack at once; full hits, no "behind cover" line in
  game.log. Device 1: walk to it along x -188 from the north; use it from (-188, 105.75, 113.5) (its use point 3.5 m off)
  or from the south (-186, 105.74, 106.5); not from the generator's west side (test
  SlamTheDoorClosedsTechniciansStandInTheChunnelInSightAndReach).
- 1412, warehouse 1: the Juggernaut pool 800039 is in reach of upstream's Thrax Technician Lieutenants (pools 531757,
  531761; pool points 34 m and 44 m from 800039's): their CreatureSupport Repair (20 m) heals the Juggernauts (real client).
  Kill the technicians first. The way to warehouse 1
  crosses upstream's pool 531750 ((60, 13, 41.5), r40), a big group.
- Squads: a member with a full bag holds back his later shared credits when a shared credit gives an item (1426's flares,
  D85; 1413's poison). Free a slot. The held credits then arrive.

## Set 7 follow-up (migration `20271115000750_Thunderhead_set7_follow_up`)

- 1412 / 1413: the warehouses' Juggernaut pools (800039, 800040) and the stasis rooms' pools (531756, 531755, 531754, 800041)
  are named in their missions' scenes (public-spawn actors), so in a squad's copy each comes back on its own respawn time
  (upstream's 120 s for rooms 01-03), not after the copy's 45 min. A room or warehouse cleared before the accept (set 6's
  1415 route clears rooms 01 and 02; 1411's way passes the warehouses) is back for the mission. Upstream rows changed in
  behaviour: rooms 01-03 now refill on their own time in every squad copy.
- 1414: the Cell Door Control moves from (-362, -47.39, 198) to (-364, -47.39, 195): from 4 m north the client's sight rule
  did not see it (the cell bank's frame). Its marker moves with it. Seen from 2 and 4 m on all four sides (test
  EverySetSevenObjectIsSeenFromRoundIt, all seven set 7 objects).
- The Juggernaut's creature comment shortened under 50 characters.
- The receptor's lock is proven alone (TheReceptorRefusesAUseWithoutThePoison; mutation: the lock removed, the use goes
  through).

## Set 6 follow-up (migration `20271115000650_Thunderhead_set6_follow_up`)

- 1574 (to-fix row 20): "Get Close to Tiamox" completes within 16 m of the tame Tiamox's place (set 5: 6 m). He strolls up
  to 10 m off it (a scene creature has no pool: BehaviorManager.WanderZoneFallbackRadius), and the real client missed him at
  9.7 m from it. No mechanic completes an objective by the distance to a live creature, so the area is widened (10 m and 6 m).
- 1886: the "Return to Field Sgt Barnes" marker (objective 2) goes up with Barnes from 369.85 to 372.05, onto the Eastern Rim
  control point's floor (row 19 moved his pool only). Set 5's row is live, so this is a delta migration.
- 1391: the console's lock is tested: after the Tech's kill, a use without the bug in the bag is refused; with the bug, the
  use goes through.
- 1454: the full-bag branch is pinned: no datapad, objective 1 stays open and the keyboard stays usable until the next use.
- 1575 (to-fix row 21): the pad by the Conscription Transport Terminal is teleporter 929, not 800030 (live since 000500): a
  map teleporter's id stays under 1000, where the wormholes' entity ids begin (the waypoint window keeps both in one list).
  The row and its two links to and from the Atta Collector 550 move; Down moves them back. Look: the pad works both ways.
  Set 5's data class keeps its text "a new pad 800030" (ThunderheadAttaStandstillV1's evidence, applied data): the pad is 929
  since this follow-up.
- 1575 (to-fix row 23): the pad moves from (525, 391.64, 350), 25 m west of Painrox and on the way to him (the walk to his
  corpse crossed it: the passage ran and the loot claim failed), to (475, 392.62, 350): 75 m from his pool, 15 m outside the
  60 m he can be chased. Look: arrive from the Atta Collector, kill him, loot him: no passage on the way.
- 1886 (to-fix row 24): the console takes the key (tests: removal sent, out of the pack and the DB). A key from a guard
  (a scene item) gives no "You received" line: only looted or bought items do. Look: open the bag after the use (and after a
  relog): no key. The bag view can lag: the key may show until the bag refreshes (real client Hotel and Lima: one use
  reached the server).
- 1886 (to-fix row 25): the Golf console moves from (102.4, 430.2, 518.7), where the client saw it only from 2 m east, to
  (99.4, 429.91, 513.7), 6 m north of the Golf pillbox on open ground; its guard area and marker 400 move with it. Look: use
  it from 4 m on any side. Lima's console: use it from the north (its east side is the pillbox wall).
- The Quasso playthroughs no longer force a respawn or reset a pool's cleared time: each pool comes up on its own timing.

## Set 5 follow-up (tests and docs only, no migration)

- The set 5 scenes are pinned to the client's literals (classes 20594, 7334, 7468, their use arguments and names, the items
  111218, 111224, 121298-121307), and so is every usable scene object's use argument in the zone.
- 1574: the area entries are walked in steps of 1 m. After a reload at checkpoint 4 the tame Tiamox stays gone.
- 1575: with a full bag the head stays on the corpse. The head goes to the killer only (a deviation, listed above).
- 1886: an abandon with the guard alive is tested, and so is a retake (a walk out and back in brings the new run's guard).
- Squads: each member has his own tame Tiamox (1574), and his own guard and key (1886).
- Look: 1574 the public Tiamox, hidden but still fighting, as listed; 1886 the watch items above.

## Set 4 follow-up (migration `20271115000450_Thunderhead_set4_follow_up`)

- 1570: the objective ordinals in the client's order. Set 4 gave the objectives 1-5 the ordinals 0, 2, 3, 1, 4, so the log
  showed 1, 4, 3 (Flaregashers, Lashers, Report to Hank); now 0, 1, 2, 3, 4 (the objective's number less one, as every other
  Thunderhead mission), so the log shows 1, 3, 4 as the client numbers them. Each update is guarded on the old ordinal; Down
  puts set 4's back. Look: the order in the mission log.

## Server data that differs from the sources (not changed)

- The E-104 NPCs (Howry, MacGruber, Dempster) are level 10 with 1000 HP in upstream's rows.
- Upstream's Flaregasher pool 540126 in the Brimstone Cavern floats about 18 m over the ground (scout 2026-11-15):
  set 4 does not use it (its kills count for 1570).
- Upstream's Silver Barb Tick pools 540124 and 540125 stand on the cavern's lake, on 1570's way (a documented break).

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

## Server data changed by set 5 (upstream rows)

- `teleporter` 325 (waypoint "Eastern Rim (Control Point)"): pos_y 369.4125 to 346.5 (the client floor; to-fix row 5,
  upstream C39: 22.9 m over the ground, a waypoint is gained within 2 m, so it was never gained), only where it is at
  upstream's height; Down puts 369.4125 back.
- `local_teleporter_link`: upstream's teleporter 550 "Local Teleporter: Atta Collector" had no link; it now links to the new
  pad 800030 (and 800030 back to 550). Down takes out both links. (The set 6 follow-up re-ids the pad to 929, below.)

## Barnes on the control point's floor (migration `20271115000550_Thunderhead_barnes_floor`, upstream row)

- `spawnpool` 510043 (Field Sgt. Barnes, 1886's giver and receiver): pos_y 369.85 to 372.05, x and z kept (to-fix row 19:
  he stood 2.2 m under the Eastern Rim control point's floor, and every use on him gave pm 274 "You cannot see your target
  from here."). The floor is the control point's own mesh (class 3814), a dynamic object that the client map's statics, and
  so upstream's NPC floor heights, leave out. Only where he stands at upstream's height; Down puts 369.85 back. Look: talk
  to Barnes from north, south, east and west at about 2.5 m; he stands on the platform, not in it.

## Server data changed by set 3 (upstream and set 2 rows)

- `npc_package` 800006 (Zupa Yrun): package 800006 to the client's 1378; Down puts 800006 back.
- `spawnpool` 800006 (Zupa Yrun): (-6, 337.2, -426) to (-12, 337.25, -428), only where it stands at the old place; Down puts
  it back.

## Set 3 follow-up (migration `20271115000350_Thunderhead_set3_follow_up`)

- 1233 (to-fix row 12): the hidden tally 6 counts the four clues as an objective aggregation (1-4 done), and a new hidden 7 opens 5. Set 3's
  tally by scene results made a retake fail when the player abandoned with Rein's anklet held (the anklet is the player's own
  and stays at an abandon): the accept was refused and 1233 could never be taken again. Check: pick up the anklet, abandon,
  take 1233 again at Dyro: 1 is done at once; the three talks open 5.
- A 1233 that is ACTIVE when 000350 is deployed is cleared at the player's next login (its rows changed under it): the progress
  is lost, Rein's anklet is kept, and the retake works (1 is done at once from the held anklet).
- 1230 (to-fix row 13; engine finding, not changed): after an abandon (or a fail) the three Beam Mantas of the ambush stay and fight on; the
  Decrypted Core goes. Kill them or walk away.
