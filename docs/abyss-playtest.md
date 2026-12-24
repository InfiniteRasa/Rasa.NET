# Torden Abyss mission playtests

This sheet covers 58 missions on Torden Abyss (2028), Dybukkar Garrison (2190), Ruins of Tampeii
(2155) and Omega Labs (2203). All 58 main paths have real-client completion evidence.
The checklist retains 26 earlier passes through 7 December 2026. The remaining 32 quests
paid out during the [assisted solo run](#24-december-solo-run). Their boxes stay open for
normal play without GM travel, stealth or protection. The route and visual checks below
describe what to test. A turn-in alone cannot confirm them.

## What worked and what still needs checking

- **Movement and combat.** The player walked both escort legs in 1365 and escorted Arizin
  in 1364. A sidestep restored the shot on Switch. Check survival and patrol aggro without
  protection. In 1420 Robo can stop at the tunnel step. Talking to the Director still works.
- **Mission objects.** The player destroyed 12 couplings across a restart, five rechargers and four firewalls
  during the assisted run. The Garrison demolition counter reached 100/100.
  Check how spent chambers in 1344 look to a second player and after reconnecting.
- **Rewards and progression.** Both optional reboots paid in 1946. The first override choice
  led to the Director’s reward in 1950. Check the other answers, cancellation and repeated
  use. Server tests cover the alternate answers in 1341 and 1517.
- **Squad play.** Repeat the instance entries, local pads, shared credit and Patch retries
  with two players. Check that the second timer appears after reconnecting and watch the
  full missile launch from the catwalk.
- **Reconstruction.** Client text and counters constrain the objectives. Exact placements,
  some reward variants, combat tuning and timers are estimates. Each set below records its
  exceptions, including the places where the server accepts a substitute action.

The [mission cross-reference](abyss-mission-crossref.md)
lists the client text IDs, prerequisites, rewards and sources for the reconstructions. The first
visit to Archeron has a walking route in set 7. Check it on a character who has never used
its waypoint. A local server bot walked the 528 m from Charon and the 309 m through Grimor’s
cave in both directions. The server accepted all four walks without correcting its position.
The bot had combat immunity and started at Charon. Check combat and visibility in the client.

On 23 December all 32 missions in sets 7 through 14 paid out in local bot runs. Those runs used
disposable characters, assisted travel and combat immunity. Some enemies were killed by command.
The 27 new missions in sets 8 through 14 paid 227,500 base credits plus 100,000 for the two
optional reboots in 1946. The economy log shows one payment for each mission. Those bot runs are separate from the client checks.

The local geometry checks for sets 8 through 14 covered 204 walks and 83 legs. Three approaches
can draw an existing patrol or the wire-maze guard, as described in set 11. Coordinates below are
X, Y, Z in metres unless the entry specifies X/Z.

## Abyss

Set 1, Icarus Post and the Abyssal Shelf (migration `20271205000100_Abyss_icarus_post`). Map 2028
(`adv_arieki_torden_abyss`), log category 10000022 "Battlefield (Abyss)". New rows: Lieutenant Walters 810001, the
Granitour Colony King 810002 (pool 810003), Mustang Sally 810004 (pool 810005); next free id 810006. Moved: Private
Heard 510056 and Xenobiologist Stanzler 510061 from the Icarus wormhole (168, -555) to Icarus Post (their TaRapedia
places). Levels 44-45 (ESTIMATE, the zone's band 44-46). Icarus Post's waypoint 372: (-16.4, 536.26, -545.06).

- [x] 1332 On The Edge (Abyss): Lieutenant Walters (new, 810001, Icarus Post, -28.2, 535.96, -547.7; 12 m west of the
  waypoint) offers it, no requirement. Talk to General Perry (510052) upstairs in Tantalus High Command
  at (-438, 544.11, -276). Perry gives 55000 XP, 4400 credits, one of 2x 45068, 2x 118900, 4x 111020,
  4x 45448. Look: Perry's talk text is the client's 12397 "Welcome to Tantalus base. Name's General Perry."
- [x] 1436 Stingers (Abyss): Xenobiologist Stanzler (510061, moved, -6.0, 535.9, -545.0) offers it, no requirement
  (patch 2008-02-26). Collect 6 "Granitour Stinger" (110890) off the Abyss Granitours (540031; a 75% drop while the
  mission is open, the player's own, six at most). Markers (r20) on the two Devil's Cauldron pools 540152 (-27.7, -353.4)
  and 540153 (46.2, -400.2); the Granitours of the Shelf drop it too. Turn in at Stanzler: 100000 XP, 6600 credits, one of
  36957, 21719, 29267, 33858; Stanzler takes the six.
- [x] 1439 The Scorpion King (Abyss): Stanzler offers it after 1436. Kill the Granitour Colony King (810002, level 46,
  5100 HP, Granitour boss class 25620) alone in pool 810003 at (183.4, 549.51, -348.1), in the tunnel east of the Devil's
  Cauldron; respawn 50 s; a marker (r15) on him. His "Granitour Egg Sac" (110891, 100% while 1 is open) completes 1 and
  opens "Return to Stanzler" (a marker at Stanzler). Turn in at Stanzler: 110000 XP, 6600 credits, one of 19435, 33362,
  24235, 39489. Look: the boss's size and look, the tunnel fight room, Stanzler's talk 12613 "Did you get the egg sac?".
- [x] 1915 Archaeologicus Interruptus (Abyss): Professor Whitney (510057; from set 4 at the hospital tent's south
  side, -2, 535.76, -545) offers it, no requirement. Kill Mustang Sally (810004, level 46, 5100 HP, Beam Manta boss class 10317) alone in pool
  810005 at (-319.4, 524.9, -531), 22 m east of the first Eloh obelisk at the west end of the Abyssal Shelf; respawn 50 s;
  a marker (r15) on her. Turn in at Whitney: 110000 XP, 8800 credits, one of 19951, 33878, 24752, 40005. Look: the manta
  on the ledge by the obelisks, no fall over the shelf edge.

### Assumptions and deviations (set 1)

- Walters' look is Private Heard's (AFS class 3846): no source for his own look (ESTIMATE).
- The Colony King's place: the client text says "in the tunnels, north of Devil's Cauldron"; the one player record
  (Ellatha forum, (215, -438) in Ellatha's form, z 79 off) puts him east of the Cauldron. Placed in the east tunnel 22 m short of
  the Ellatha point, where the client floor from the Cauldron ends (ESTIMATE).
- The Granitour 540031 keeps name 0: the client has no name for a plain Granitour (as Ashen Desert's Granitour 790373).
- The boss classes, levels, hit points and armour are ours (the Abyss boss row 520001's band); their colours are left to
  the client (no source).
- Rewards: TaRapedia's XP, credits and item kinds; the item version (V03/V04) and 1436's XP and 1439's whole reward are
  ESTIMATE (no TaRapedia page for 1439).
- Professor Whitney stood where upstream put her, on the Icarus Post infirmary row's point (500064, Doctor Flynn): two
  NPCs in one body. Set 4 moves her outside the hospital tent's south side (-2, 535.76, -545), 4 m east of Stanzler
  (ESTIMATE).

### Play sheet (set 1)

Allowed GM setup: `.giveitem`, `.resetmission`, a travel teleport between hubs only (never inside a mission). The walks
below are checked on the client's floor with a player's width, both ways (AbyssGuardTests.Walks). The navmesh does not
join Icarus Post and the Devil's Cauldron, so NPCs cannot follow a player there.

- Stanzler to the Cauldron (1436, 1439): Stanzler (-6, -545), out of the tent by its south side (-10, -547), (-6.2, -550.8),
  (-0.4, -551.9), (7.4, -550.1), (14.7, -546.1), (20.7, -540.2), (25.7, -532.8), (30, -508), (30, -503), the ridge gap (27, -497), (26, -490), (28, -484), (31.8, -474), (38.5, -468.8), (46, -448), (44, -440), the way down
  (46, -419.7), pool 540153 (46.2, -400.2).
- Cauldron pools (1436): 540153, (18.5, -380), (9.5, -377), (2, -374), (-1, -372.5), (-10, -365), (-19, -362),
  (-24.8, -357.5), 540152 (-27.7, -353.4).
- Cauldron to the Colony King (1439): 540153, (90, -371.9), (96, -371), (101, -369), (110, -369), (116, -366),
  (129, -364), (130, -364), (136, -360), (138, -358), (170, -344), the King (183.4, -348.1).
- Whitney to Mustang Sally (1915): Whitney (-2, -545), (-12, -544),
  west along the post (-36.8, -542), (-68.8, -535.6),
  (-73.6, -534.4), straight to (-149, -490) (not by (-120.4, -507.6): the real client stops at (-133, -503)), (-166.8, -489.2), (-172, -484), (-184, -490), (-192.4, -496.4), (-236.8, -494.4), (-262.8, -503.2),
  (-314.8, -530), Sally (-319.4, -531).
- 1332: a new player has not gained waypoint 373, so walk Icarus to Tantalus: the 1915 walk to (-166.8, -489.2), west
  to (-285, -510), north to the tunnel (-289, -352) (between (-296, -469) and (-288, -449) in short steps: one long leg
  stops at (-290.5, -457.6)), then the navmesh way to Tantalus; step onto pad 373 itself to gain the waypoint (only the leg to (-166.8, -489.2) is
  checked). The navmesh's own way passes (-133, -500), where the real client stops. For Perry, follow the set 3 walk up to High Command.

Set 2, Icarus Post to Penumbra (migration `20271205000200_Abyss_penumbra_one`). New rows: Penumbra Administrator
Alexander 810006 (package 1357, Section One), Penumbra Administrator Pearce 810007 (package 1349, Section Two), Robo
810008 (Thraxus Machina, class 25884, no pool: the 1420 scene makes him); next free id 810009. Moved: The Director 510060
from the Tantalus waypoint (-434.2, -141.6) into Penumbra HQ's main building (his TaRapedia place). Levels 44 (ESTIMATE).
Tantalus Base's waypoint 373: (-438.57, 532.07, -137.2). The sections are reached by their pads: Section One A 551
(-508.2, 540.0, -180.6) to B 560, Section Two A 554 (-508.3, 540.0, -124.8) to B 559.

- [x] 1420 Robocrusty (Abyss): Private Heard (510056, Icarus Post) offers it, no requirement. "Tell Heard you're ready to
  go" (a marker at Heard): his talk opens "Escort Robo to Penumbra" and the player's own Robo (level 45, 4000 HP,
  friendly) comes up beside Heard and follows. Robo's death fails the mission; an abandon removes him. Talk to The
  Director (510060, Penumbra HQ, -537.8, 534.11, -152.5; a marker): it completes the escort and Robo goes. Turn in at The
  Director: 110000 XP, 8800 credits, one of 12131, 11923, 12137, 12017. Look: Robo's model and follow, the step at
  (-289, -353) on the way to Tantalus (see below).
- [x] 1319 The Belly Of The Beast (Abyss): The Director offers it, no requirement. Talk to Alexander (810006, Section One,
  -601.4, 536.51, -256.5; a marker). Turn in at Alexander: 110000 XP, 6600 credits, one of 39489, 24235, 19435, 33362.
- [x] 1333 The Human Factor (Abyss): Alexander offers it after 1319; the accept gives "Penumbra Keylogging Software"
  (110883, removed at the end). Talk to four AFS workstations (the player's own, class 21087), any order, each "Upload
  Complete": High Command (-438, 544.11, -253, upstairs between the monitor tables), C.I.D. HQ (-430.2, 536.11, -299.7),
  the Charon Command Tent (-13.7, 534.31, -143.4) and the Icarus Command Tent (-32.7, 536.22, -525.8); a marker on each.
  Turn in at Alexander: 110000 XP, 6500 credits, one of 12149, 12141, 12131, 1134.
- [x] 1432 Section Two (Abyss): Alexander offers it after 1333. Talk to The Director (a marker), then to Pearce (810007,
  Section Two, -601.8, 537.51, -60.4; a marker). Turn in at Pearce: 55000 XP, 1980 credits, one of 3x 45064, 2x 45065,
  3x 111039, 3x 111029.

### Assumptions and deviations (set 2)

- The escort (1420) ends at The Director's talk, with Robo near or not. A step at (-289, -353) cuts upstream's navmesh and
  the client floor as the tests read it between Icarus Post and Tantalus Base; on upstream's mesh Robo stops there. A local
  mesh baked with climb 1.0 joins it (NOTES-upstream-bugs). Look in the real client whether a player can walk the step.
- Robo has the Marshes escorts' stats and speeds (4000 HP, 300 armour, run 7, walk 2) and the first action of the Abyss
  Thraxus Machina boss row 520001 (ESTIMATE).
- Alexander and Pearce have The Director's look and level (ESTIMATE); Pearce's place is ours (Section Two's first region
  point), no source.
- The workstations are ours (class 21087, as Valverde Pools), placed by the client's monitor tables and command tents;
  the Charon one stands 2.6 m from upstream's own usable notebook, which keeps its use.
- 1319 has no requirement: TaRapedia's "(Robocrusty?)" is a question.
- Rewards: TaRapedia's XP, credits and kinds; the item version is ours (the lowest template whose band holds 44-45; 1333's
  Pulse RPG Launcher is the CMN 45-49 class, the only one with that client name).

### Play sheet (set 2)

Checked on the client's floor with a player's width, both ways (AbyssGuardTests.Walks). The HQ main building is entered
by its north door (the south door's frame is in the way).

- Tantalus to The Director: waypoint 373, (-466.4, -148.8), (-467.6, -149.2), (-498.8, -148), the north door (-506.8,
  -147.6), (-509, -145), (-520.4, -139.2), (-524.4, -136.4), (-529.2, -137.2), (-534.4, -142), The Director (-537.8,
  -152.5).
- Tantalus to Section One's pad: as above to (-520.4, -139.2), then south inside (-521.5, -152), (-520.8, -165.6), (-520,
  -167.6), up the stairs (-513.2, -168.8), (-512.8, -170.8), (-520, -172.4), (-520.4, -174.4), (-512.8, -176.4), pad A 551
  (-508.2, -180.6). From pad B 560: (-593.2, -241.2), Alexander (-601.4, -256.5).
- Tantalus to Section Two's pad: as above to (-520.4, -139.2), (-520.8, -138.4), (-520, -136.4), up the stairs (-513.2,
  -135.2), (-512.8, -133.2), (-521.2, -131.6), (-521.6, -129.6), (-514, -127.6), pad A 554 (-508.3, -124.8). From pad B
  559: Pearce (-601.8, -60.4).
- Tantalus to the High Command computer: waypoint 373, south to (-449.2, -161.6), up to the y 544 floor at (-445.6,
  -193.6), (-442.8, -197.2), (-442.8, -230.8), (-449.2, -233.2), (-449.2, -242.8), (-426.8, -245.2), (-426.8, -260.8),
  (-431.2, -265.6), (-440.8, -265.2), (-441.2, -255.2), the computer (-438, -253).
- Tantalus to the C.I.D. computer: waypoint 373, (-426.4, -172.8), (-422.8, -271.6), (-422.8, -278.4), (-435.6, -285.2),
  (-435.2, -287.2), the computer (-430.2, -299.7).
- Charon's Crossing waypoint 276 (-7.5, -166.7), (-16.8, -148.4), (-16.8, -145.6), the computer (-13.7, -143.4).
- Icarus waypoint 372, past Heard (-30.4, -541.6), inside the tent by its west side (-31.4, -541.4), (-33, -538.5),
  (-33.5, -534), (-33, -530), use the computer (-32.7, -525.8) from (-32.4, -529.1) (from the east side the client cannot
  see it). Keep out of the barrel gap east of the tent at (-26.1, -526.4): no walk out of it.
- 1420: no walk is checked from Icarus Post to Tantalus Base. The player walks as for 1332 (by (-149, -490), not
  (-133, -500)). Robo follows the navmesh and stops at the step by the tunnel (-289, -352) (upstream's mesh does not
  join the two sides): go on alone, The Director's talk completes 1 with Robo near or not (by design, see AbyssRobocrustyV1).
  The Director shows each open mission as a topic link ("topic robocrusty"), not a direct window, when he has more
  than one.

Set 3, Penumbra two (migration `20271206000100_Abyss_penumbra_two`). No new rows. Moved: General Perry 510052 from the
Tantalus waypoint into Tantalus High Command, upstairs (-438.0, 544.11, -276.0), with 1332's marker on him (1332 is now
turned in there too); Penumbra Agent Crawford 510055 off Section Three's pad A into Section Three (-660.0, 536.51,
-201.5), 15.6 m from pad B 557. Corporal Cottman 510051 stays at Charon's Crossing (fix A moves him out of the lava basin to (-73.0, 533.24, -62.0)).
Levels 45.

- [x] 1334 Enemy Of The State (Abyss): Pearce offers it after 1432. Blackmail Cottman (talk 12621); it opens "Return to
  Pearce" and the optional "Report to General Perry" (talk 14163 in High Command), and Cottman now offers 1335. Turn in
  at Pearce: 110000 XP, 6600 credits, one of 39747, 33620, 24623, 19822. Section Three is offered next.
- [x] 1335 Questioning Authority (Abyss): Cottman offers it once he is blackmailed. His choice: "Tell Cottman about the
  keylogging software" completes it (55000 XP, 1980 credits, no items, ESTIMATE); "Follow your orders ... classified"
  fails it, and he never offers it again. Look: the choice body 12624 and the two choice lines.
- [x] 1341 Double Agent (Abyss): Perry offers it with 1333 active or 1337 completed. Accepting while a computer
  is still unbugged fails 1333 and removes the software. Perry's choice: 1 "Information Technology" or 2 "Keylogging Software" opens "File
  your report with Perry" (his answer 12480 or 12481); turn in at Perry: 110000 XP (ESTIMATE), 6600 credits, one of
  11973, 11993, 12125, 12059. Choice 3 "sworn to secrecy" opens "Talk to General Perry" (15140, no reward); that talk
  fails the mission. The default reply in 1517 can reopen it. Check the three choice lines, the right answer text per choice.
- [x] 1515 Section Three (Abyss): Pearce offers it after 1334. Talk to The Director (13506), then Crawford in Section
  Three (17181). Turn in at Crawford: 55000 XP, 1980 credits, one of 1x 47600, 6x 45063, 3x 111019, 3x 45447.

### Assumptions and deviations (set 3)

- 1517 The General Will See You Now moves to set 4: TaRapedia says it requires Viral Marketing (1337, set 4).
- 1334: the optional Perry objective is lost once the mission is turned in.
- 1335: no TaRapedia page; the reward is an ESTIMATE (Section Two's). It is offered by our server flag 1334001 (set at
  the blackmail) and closed by our flag 1335001 (set by the classified choice).
- 1341: the accept fails an open 1333 only while one of its four computers is still open (a 1333 that waits for its
  turn-in stays). Refusal sets client flag 373 and server flag 1341001. The default reply in 1517
  clears the server flag. Flags 342 / 343 / 373 stay after an abandon.
- Perry's and Crawford's places are ESTIMATES (no NPC page gives one).

### Play sheet (set 3)

Checked on the client's floor with a player's width, both ways (AbyssGuardTests.Walks).

- Tantalus to General Perry: the High Command computer's walk to (-426.8, -260.8), then (-428.4, -264.4), (-429.2,
  -265.2), (-430.8, -273.2), Perry (-438, -276).
- Tantalus to Section Three's pad: as to The Director to (-520.4, -139.2), south (-521.5, -152), (-524, -165.6), (-524.4,
  -167.6), up the ramp west (-539.2, -167.2), (-541.2, -166.8), (-554.8, -164), (-556, -164.4), (-558.4, -172), pad A 552
  (-562.7, -178.8). From pad B 557 (-644.4, -201.6): Crawford (-660, -201.5).
- Charon's Crossing waypoint 276, (-17.6, -149.2), (-24, -140), (-20.4, -136.4), (-20, -134.8), (-25.2, -113.2), (-25.6,
  -112), (-41.6, -81.6), (-42.8, -80), (-85.6, -64), (-70, -70), Cottman (-73, -62) (fix A). The navmesh's
  own way by (-43, -115) has a step the client floor stops at.

Set 4, Penumbra three (migration `20271206000200_Abyss_penumbra_three`). New: Sergeant Hayes 810009 at Tantalus Base
(-430.0, 532.11, -150.0), 16 m south of waypoint 373; Agent Earhardt 810010 (package 1344) in Section Four (-667.0,
544.21, -40.0), 16 m from pad B 558. Upstream's Zupa Monlo 510054 (package 1703) stays at Tampeii. Moved: Professor
Whitney 510057 off Doctor Flynn's point to the hospital tent's south side (-2.0, 535.76, -545.0) (to-fix row 3). Levels 45.

- [x] 1524 The Goggles That Do Nothing (Abyss): Crawford offers it after 1515, from level 43. The goggles (111148) come at
  the accept. Talk to Monlo at Tampeii (13628): he takes them, done. Turn in at Monlo: 110000 XP, 6600 credits, one of
  110809, 110811, 50385. An abandon takes the goggles.
- [x] 1337 Viral Marketing (Abyss): Monlo offers it after 1524. The data sample (111150) comes at the accept. Talk to
  Crawford in Section Three: he takes it, done. Turn in at Crawford: 110000 XP, 6600 credits, one of 33491, 19564, 24494,
  39618.
- [x] 1517 The General Will See You Now (Abyss): Hayes offers it after 1337. Talk to Perry: his answer depends on Double
  Agent (1341): told the truth (flag 342), held back (343), or neither (variant 1, also after a refusal). Variant 1
  clears our flag 1341001, so Perry offers Double Agent again. Turn in at Perry: 55000 XP, 1980 credits, one of EMP Bomb
  x1, Standard Med Pack x3, Cryogenic Grenade x3, Incendiary Grenade x3.
- [x] 1530 Section Four (Abyss): Crawford offers it after 1337. Talk to Earhardt in Section Four (pad A 553 by the HQ,
  pad B 558). Turn in at Earhardt: 60000 XP, 2025 credits, one of Frag Grenade x3, Cryogenic Grenade x3, EMP Bomb x1,
  Standard Med Pack x3.
- [x] 1916 Case In Point (Abyss): Walters offers it, no requirement. Search Penumbra Agent Trent (your own corpse, name
  308) on the Devil's Cauldron's east rim (46, 540.1, -448), marker r10: the briefcase (121864) comes, done. Turn in at
  The Director: 110000 XP, 6600 credits, one of 119094, 12039, 11967, 12099. An abandon takes the briefcase and Trent is
  whole again.

### Assumptions and deviations (set 4)

- The places of Hayes, Earhardt, Trent and Whitney's new place are ESTIMATES (no source names them).
- 1524's Modification items read as tier 4 components. 1916's "Conical" disc read as the Area Healing Disc.
- 1517: TaRapedia's "RewardXP 1,980" read as credits. The client's text for a refuser (16226, flag 373) is a reminder
  row the server cannot send: a refuser hears variant 1 (14160).
- 1916: TaRapedia's counter "Sealed Penumbra Briefcase 0/1" is not in the client (no counter text): none.

### Play sheet (set 4)

Checked on the client's floor with a player's width, both ways (AbyssGuardTests.Walks).

- Tantalus waypoint 373 (-438.6, -137.2) straight to Hayes (-430, -150).
- Tantalus to Section Four's pad: waypoint 373, (-466.4, -148.8), (-467.6, -149.2), (-493.6, -148.4), (-504.5, -149),
  (-510.5, -144.5), (-520.4, -139.2), (-524.4, -136.4), (-539.2, -136.8), (-541.2, -137.2), (-554.8, -140), (-556,
  -139.6), (-558, -132.4), pad A 553 (-560.7, -124). From pad B 558 (-667.1, -23.8): Earhardt (-667, -40).
- Tampeii waypoint 375 (409, -114.9), (407.6, -118), (406.8, -119.6), (404.4, -121.6), (403.2, -122), (382.4, -118.4),
  (380, -117), (375.2, -118), Monlo (350, -110.1).
- Stanzler to Agent Trent: the Cauldron walk (set 1) to (38.5, -468.8), then Trent (46, -448).

Fix A (migration `20271206000300_Abyss_fix_a`), from the real-client playtest of 2026-12-06:

- Corporal Cottman 510051 and the 1334 / 1335 markers on him move from (-105.5, 531.86, -44.7) to (-73.0, 533.24, -62.0).
  At the old place each talk burned the player, and all of the low floor round him burns (the server's lava plane). Walk
  in on the Charon route by (-42.8, -80) and (-70, -70). Do not go west of x -78 there.
- 1420's Robo comes up at (-37.0, 535.95, -550.0), south of the west walk lane by Heard, not in it. He then follows.
- [x] Retest: talk to Cottman (1334, 1335) with no Fire hit; take 1420 and walk out west with no block (tester
  2026-12-06, ashen55/56; 1334 done in normal play). 1420 done in normal play: Robo followed to the step at (-289, -353)
  and stopped there for good (upstream navmesh); The Director completed it (by design).

Set 5, Dybukkar (migration `20271206000400_Abyss_dybukkar`). New rows: the Juggernaut 810011 (a copy of the Crucible
Juggernaut 770041 at level 45, name 10757 "Juggernaut Aggressor"), Penumbra Researcher Ackroyd 810012 (package 1355, pool
810012), the hall pools 810013 (west) and 810014 (east) with one Juggernaut and three Amoeboid Sleaze 540033 each, the
Linker pool 810015 with six Linker Grand Master 531007; next free id 810016.

- [x] 1509 Giants Of The Abyss (Abyss): Agent Earhardt (810010, Section Four) offers it after 1530. Kill Juggernauts in
  Dybukkar Underground's halls, west (394.4, 503.62, 282.0) and east (508.0, 503.62, 281.7); each drops a "Juggernaut
  CPU" (111171, sure drop while the mission is open, three at most). Markers (r25) on the two halls. Turn in at Earhardt:
  120000 XP, 6750 credits, one of 12129, 12057, 12013, 11957. Earhardt takes the three.
- [x] 1510 Pathogen (Abyss): Earhardt offers it after 1530. Twelve "Amoeboid Pseudopod" (111172) off the Amoeboid Sleaze
  540033 (75% drop) in the two halls (three each) or at upstream's Charon pool 540156. Markers on the two halls. Turn in
  at Earhardt: 120000 XP, 6750 credits, one of 12135, 12023, 11987, 12125.
- [x] 1514 Hyper Links (Abyss): Earhardt offers it after 1530. Fifteen "Intact Linker Brainstem" (111173) off the Linker
  Grand Master 531007 (75% drop): the six on the north shelf at (136, 550.2, 457) after fix B, and upstream's Thrax pools
  531007 (239, 542, 118) and 531004. A marker on the new pool (none on 531007: no client floor at its place). Turn in at Earhardt: 130000
  XP, 6900 credits, one of 18288, 12117, 11977, 12077.
- [x] 1342 Crisis In Section Five (Abyss): Earhardt offers it after 1509, 1510 and 1514. Talk to The Director (510060,
  Penumbra HQ): 1 done, 4 "Report to Ackroyd" opens. Take the Section Five teleporter to pad B 556 (-714.6, -152.0).
  Ackroyd (810012) stands at (-728.0, 544.5, -152.0). Talk to him: done. Turn in at Ackroyd: 65000 XP, 4600 credits, one
  of 2x 45068, 2x 118816, 4x 111040, 4x 111030. The Section Five pad works with no mission (tester 2026-12-06).

### Assumptions and deviations (set 5)

- The places of the halls' pools, the Linker pool and Ackroyd are ESTIMATES (the client says only "near Dybukkar
  Garrison" and "on the other side" of the Section Five teleporter).
- The Juggernaut is the Crucible's row at level 45 with the client name 10757: the client has no "Bane Juggernaut" name.
- Counts, radius, respawn (120 s) and the drop chances (CPU sure, the others 75%) have no source.
- The hunt items drop only on Abyss (map 2028). The Linker 531007 also spawns in the Dybukkar instance (map 2190), but
  kills there drop no brainstem (one map per drop row). ESTIMATE: "near Dybukkar Garrison" means the open cavern.
- 1342: the title "Abyss Special Agent" (TaRapedia) is not given. The server has no mission title reward.
- Items: the lowest Uncommon template of each weapon kind whose band holds level 45 (TaRapedia names the kinds only).

### Play sheet (set 5)

Checked on the harness navmesh (AbyssDybukkarTests) and in the real client where marked: Ackroyd walked to from pad B 556, the pool creatures on the
navmesh. The way into Dybukkar Underground (tester scout 2026-12-06, real client): door 1871 area (285, 545, 156),
(287, 536, 193), (289, 523, 179), (288, 513, 195), (330, 505, 220), (350, 505, 276), west hall (390, 503, 273).

- [x] Real client: both halls and the Linker pool 810015 (squares, no Fire hit, no attack; tester 2026-12-06).
- [x] Real client: The Director to pad A 555 by the west corridor, pad B 556, then Ackroyd (-728, -152): no stop, no Fire hit
  (tester 2026-12-06). The pad works with no mission. Pad B's floor is only the corridor west (z -156 to -148).

Fix B (migration `20271206000500_Abyss_fix_b`), from the real-client playtest of 2026-12-06 (to-fix row 14):

- The Linker pool 810015 (six Linker Grand Master 531007) and the 1514 marker on it move from (224, 541.3, 345) to
  (136, 550.2, 457) on the north shelf. At the old place the Linkers spread onto the lava bed and stood on the Forward
  Camp's way to the Underground halls. The new place: a 16 m square walked clean (tester 2026-12-06); the way from the camp
  stays on the shelf (z 433 or more).
- Set 5's three pools (810013, 810014, 810015) get radius 0. With a radius, the server's random point can lie far out
  in a large navmesh polygon: the Linkers stood 30-40 m out (radius 8), the hall Bane 11-14 m out on the harness (radius
  6). With radius 0 each group stands on rings round its point.
- [x] The retest covered the shelf pool, the Linker kills for 1514 and the route from the camp to the halls.

## Set 6 · Section Five

Migration `20271207000001_Abyss_section_five` follows the upstream Hunter shields migration.
From Penumbra HQ take pad 555 to 556 and go west down the corridor to Ackroyd and Chambers.
Keep clear of the Omega Labs door near x −872 to −864 and z −96 to −76.

- [x] 1338 Product Recall — After 1342, take Ackroyd’s job. Loot twenty control chips (111183)
  from the Berserk Thraxus Machina in Section Five. Return to Ackroyd with the chips.
- [x] 1508 Prototype — After 1338, kill the Super Soldier (810018) in the large north room.
  Ackroyd takes the report. An ordinary Machina kill leaves this objective open.
- [x] 1344 Chambers Of Horror — After 1342, Chambers asks for twenty of the twenty-four tanks.
  The earlier client pass counted each tank once, but a destroyed tank still looked intact.
  Recheck the new cleanup below after upgrading.
- [x] 1507 The Penumbra Strain — After 1344, take samples from Davies in the north room, Foley
  in the first south room and Markham in the second. Return all three to Chambers.
- [x] 1345 The Abyss Looks Into You — Finish 1507 and 1508. Take the report from The Director
  to General Perry, answer him and get his response. The earlier loyalty choice can change the
  dialogue. The server stores the choice. The corresponding loyalty titles remain unavailable.

The placement of enemies and tanks, the chip rate and the exact reward templates are estimates.
The five public Machina pools are 810019–810023. Every player has their own tanks and samples.

## 24 December solo run

32 additional quests paid out on 24 December, bringing the combined count to 58 of 58.
The real client ran on Xvfb with sound off. This solo run used GM protection, occasional
stealth and travel between sites.

The private server started at `eea18fd8`. During 1511,
the first two couplings credited before migration `20271224000100`. The client could
not target class 20593. After replacing the six uses of 20593 with 20592 and restarting,
the same character destroyed the remaining ten. The demolition quota kept its prior credit.

On 1933 the old model reached 4/5. With migration `20271224000200`, the character retook
the assignment and shot five of five Brann machines. Each used the original location and HP.
On 1363 an unsuccessful first window persisted across restart. Replaying all five bosses
and destroying the four revised firewalls (24050) and the original mainframe completed
the second window. The log showed objective 9 failed and 10 completed.

Without clearance, the character entered Omega but could not take the three opening jobs.
The isolated database then received only the earlier 1342 reward record from 7 December.
That prerequisite is excluded from the new turn-ins below.

Each row pairs a reward in the private character history with one completion message
in the real client. Times below are UTC. The client also confirmed the 110,000-credit
payout for both optional reboots in 1946 and the return to map 2028 through link 131.
The full missile animation and the second timer display after reconnect remain unconfirmed.

| Quest | Rewarded UTC |
|---|---|
| 1930 Card Shark | 10:14:57 |
| 1506 Styx And Stones | 10:27:20 |
| 1477 Crossing Guard | 10:38:46 |
| 1435 Lava Lamps | 10:46:48 |
| 1938 The Tormenter | 10:48:03 |
| 1546 Manta Claws | 10:53:28 |
| 1340 Faulty Wiring | 10:53:38 |
| 1934 Shock To The System | 10:53:58 |
| 1917 The Man With The Plan | 10:58:20 |
| 1931 Demons Of Dybukkar | 10:59:17 |
| 1343 The Lurking Fear | 11:08:59 |
| 1935 Tick-Tick-Ticking In My Head | 11:10:28 |
| 1932 Obscene Clone Fall | 11:13:10 |
| 1903 Dybukkar Stops Here! | 11:13:55 |
| 1511 Pipe Down | 11:25:17 |
| 1823 Destroy, Destruct, Demoralize | 11:36:32 |
| 1790 The Dybukkar Investigation | 11:46:10 |
| 1512 Eyes In The Darkness | 11:49:38 |
| 1513 The Twelve Chairs | 11:49:43 |
| 1822 Weak Side Blitz | 11:53:09 |
| 1987 The Drug War | 11:55:58 |
| 1441 Twisted Metal | 12:02:26 |
| 1933 Serious Charges | 12:07:01 |
| 1350 Keys To The City | 12:09:42 |
| 1362 Flaregasher Genocide | 12:12:02 |
| 1364 The Warhead | 12:14:21 |
| 1365 Open Says Me | 12:18:07 |
| 1363 Patches to Ashes | 12:27:08 |
| 1946 Ways And Means | 12:33:09 |
| 1943 The Omega Files | 12:33:37 |
| 1948 The Doctor Is In | 12:35:00 |
| 1950 The Final Countdown | 12:36:19 |

## Set 7 · Tantalus, Charon and the Styx



Migration `20271214000100_Abyss_tantalus_and_styx` adds five independent missions.

On 23 December 2026 two disposable characters completed the five missions on an isolated local
server. The bot used travel and combat commands. It checked the NPC offers, the ten barb pickups,
Maxwell’s card, all six gauge switches, three pairs of soldiers over three minutes and Granger’s
radio completion. Each character received one payout per completed assignment. The normal start
at Bester was checked on the second character after an assisted first run.

The readiness scan flagged each gauge because an old save could lack the effect that lights it.
All six switch sequences ship in the first version of 1506. The restart test removes the objects
and reloads the assignment after each placement, then checks the items, objectives and remaining
devices. Verify the models and interactions in the game client. Leave these boxes open until a
player has checked the walks, markers, conversations and reward windows.

### Tantalus Base

Take both jobs inside the Pitchfork. Joss is at (−316, 537.90, −44) and Maxwell at
(−314, 538, −40). From waypoint 373 use the two clearings at (−345, 532.4, −80) and
(−330, 532.3, −200). Each holds three level 44 Beam Manta Soarers and refills after 45 seconds.
Check the Mantas stay above the floor and away from the tavern. A corpse can carry both items.

- [ ] 1546 Manta Claws — Accept from Labbna Trader Joss. Loot ten hardened barbs (111196).
  Check a refill and the tenth pickup. Return to Joss for 110,000 XP, 6,600 credits and one
  armour piece. Joss should leave Maxwell’s card in the mission bag.
- [ ] 1930 Card Shark — Accept from Agent Maxwell. Recover his named ID card (121896, class
  29092) from a Soarer. Return it to Maxwell for 55,000 XP, 4,400 credits and one supply item.
  The barbs should stay in the bag. Try abandoning and accepting again with a drop already held.

**24 December 2026, private real client, set 7.** Maxwell accepted the card after a relog.
The client confirmed Card Shark completed with choice 1 (45068). Manta Claws stayed active,
then reached 1/10 after another kill. Recheck with a nonzero stack at turn-in, abandon and
retake, the tenth barb, and the reverse order. Use physical rifle 11939 with ammo 110904.
The hunt used GM protection and stealth during part of combat.

### Charon Outpost

From waypoint 276 walk to Science Officer Bester (−14, 534.12, −157) and Sergeant Carr
(−2, 534.12, −157). Take Bester’s gauges before leaving for Archeron.

- [ ] 1477 Crossing Guard — Walk from Carr to the east tunnel (34, 515.3, −186). The
  three-minute defence starts within 8 m of the entrance. Protect the light turret through
  three pairs of Thrax Soldiers at 0, 60 and 120 seconds. Check that the turret’s loss fails
  the mission. On success return to Carr for 120,000 XP, 6,750 credits and one weapon. A second
  defender should be able to keep fighting while the first player turns in.

### Archeron Outpost, the River Styx and Brimstone Falls

**First trip from Charon.** Start at the Charon waypoint (−7.5, 534.26, −166.7). Head north past
(−17, 534, −142) to (−47, 531.47, −38). Expect a Thrax encounter at pool 531009. Enter the
low tunnel near (−41, 529.56, 14) and descend to (−39, 516.52, 64). Keep to the west wall
through (−46, 514.76, 72) and (−48, 516.59, 112.5). Pass the boulder on its left at
(−50, 516.06, 115). From (−48, 516.88, 145) climb through (−60, 514.88, 161),
(−62, 518.99, 171) and (−72, 525.64, 179). Turn up the slope at (−62, 537.39, 203).
Go west from (−76, 540, 229) to (−90, 537.7, 229). Take the cut through (−98, 538.22, 235),
(−104, 550.4, 263) and (−96, 556.22, 271) to waypoint 376. The floor check passes in both
directions with a half-metre margin on each side. Verify the walk and the waypoint unlock on
a fresh character. After discovery, use 376 or Styx Waypoint 1 (84) for return trips.

The earlier scout used `.teleport -95 556 281 2028`. Record any such assistance separately.

Leave the terminal (−95.1, 555.41, 281.2) to the north. Jump the sandbags near (−125, 347) and
go via (−125.6, 554.5, 352) to the bank. Follow the dry side of the river.

| Site | X | Y | Z |
| --- | ---: | ---: | ---: |
| 1 | −168 | 551.34 | 373 |
| 2 | −158 | 554.15 | 393 |
| 3 | −173 | 549.09 | 428 |
| 4 | −178 | 549.47 | 438 |
| 5 | −178 | 549.28 | 463 |
| 6 | −168 | 550.55 | 483 |

- [ ] 1506 Styx And Stones — Bester issues six Geothermal Temperature Gauges (111141).
  Use the six devices in any order. Each must light up once, remove one gauge and clear the
  matching marker. Log out halfway and check the placed devices after returning. In a squad,
  check one nearby member and one more than 200 m away. Each nearby eligible player should
  spend one gauge. Return to Bester for 110,000 XP, 6,600 credits and one armour piece.
  - 24 December 2026, solo real client. All six gauges credited individually and the first
    three persisted through relog. Bester completed the mission with choice 1 (19822).
    Walked between sites. Stepped sideways to clear devices 3–5. GM travel to Charon and
    the river and back. First-trip route, squad credit, item deductions and full payout remain open.
- [ ] 1340 Faulty Wiring — Accept the distress call by radio on arriving in the Abyss.
  From site 6 follow (−173, 549.25, 503), (−174, 550.88, 554) and (−166, 552.3, 574)
  to Recon Officer Granger at (−158, 552, 582). Entering within 15 m starts the rescue.
  Defeat the three attacking Machina. Check that Granger’s rescue dialogue opens only after
  the last one dies. Speak to Granger, then collect 130,000 XP, 6,900 credits and one armour
  piece by radio. The chip is mentioned in dialogue. These attackers give no Product Recall chips.

### Reconstruction choices to verify

- **ESTIMATE** — Mission levels, payouts, item choices, exact NPC placements and appearance,
  Manta numbers, 45-second refill and independent drop chances of 75% for a barb and 50% for the card.
- **ESTIMATE** — The turret, position, wave sizes and intervals for 1477. The client specifies
  three minutes. The turret must survive. Walking away has no separate failure condition.
- **ESTIMATE** — The six positions, Monitoring Device model 24925 and 200 m squad range for 1506.
  The client supplies six objective texts, gauge item, name 163 and indicator 239. The server saves
  the switch from state 55 to 56 after the corresponding item is spent.
- **ESTIMATE** — The timing of the 1340 offer and the three private attackers. The February 2008
  patch notes support radio completion. Granger moved from a ledge at (−156.7, 574.73, 614.2)
  to the accessible approach from the Styx. His existing conversation uses package 1749.

## Set 8 · Tampeii Settlement

Migration `20271223000100_Abyss_tampeii_settlement`. The contacts are together at the settlement
near (350, 529, −110). The path past waypoint 375 at (409, 542, −115) leads to the prison
gate at (464, 556, −10). The settlement, the outer ruins and Nyogthu’s cave are on map 2028.

**Travel warning** — The client registered 375 on the earlier playtest, but stepping on the
pad did not open a departure window. Use it as a landmark. For a first visit from Icarus,
follow the set 4 route from Stanzler to Agent Trent at (46, 540, −448). Go east along the
ridge through (169, 545, −344), (185, 549, −344), (201, 548, −345), (209, 547, −351),
(225, 548, −350), (232, 549, −352), (255, 549, −355), (275, 548, −357) and
(280, 549, −360), then head north to Monlo. Reverse this walk to leave if both camps
are hostile. These turns avoid three ledges on the direct route. Check the return climb
in the real client.

- [ ] 1441 Twisted Metal — Take the job from Labbna Zupa Tooflas (356, 528, −112). Kill 20
  Neobots and return to Tooflas. Look for Wardens at (519, 567, −90) and (546, 577, 44),
  and Reconstructors at (471, 569, 42) and (573, 566, −39). Verify the counter on both
  types, then check a refill. A full circuit has ten bots.
- [ ] 1932 Obscene Clone Fall — Researcher Dalton (346, 529, −110) needs five DNA samples.
  Let a Reconstructor scan a visible player. Interrupt one scan and let the next one finish.
  Check the clone’s name, body, equipment and hostility. Kill the clone and loot sample
  121897. A Warden or Reconstructor corpse should give no sample. Return five to Dalton.
- [ ] 1343 The Lurking Fear — Start at Larai Enforcer Marzo (342, 528, −114). Head southwest
  via (344, 529, −248) to the lair at (334, 537, −333). Kill Nyogthu, collect the Larai Token
  and return it to Marzo. Check that the token survives abandoning and retaking the assignment.
- [ ] 1435 Lava Lamps — Top Khana Enforcer Parmo (350, 529, −104) issues six Pyrophoric Flares.
  Use the six sites around the broken wall. Start at (480, 558, −27), follow the inside wall
  to (537, 563, −27) and return through (528, 567, 0) and (510, 561, 9). Verify that a used
  site stays lit after a relog and a repeat use costs nothing. Return to Parmo.
- [ ] 1933 Serious Charges — Larai Zupa Monlo (350, 529, −110) wants five different rechargers
  destroyed. They stand inside the same perimeter at X/Z 495/−27, 501/−6, 513/−9, 531/−18
  and 519/−27. Shoot each recharger and check its destroyed state. Return to Monlo.

**ESTIMATE** — Exact positions, combat values, appearance, levels and reward packages are
reconstructed. Bot groups refill after 45 seconds. Each Reconstructor can sustain one clone.
Its three-second windup, one-minute lifetime and one-minute reuse need a timing check. The
Brann rechargers (24050) have 800 HP. Each eligible squadmate within 200 m spends one flare per placement.

## Set 9 · Archeron and Dybukkar Cavern

Migration `20271223000200_Abyss_archeron`. Use the first-trip route in set 7 to reach Archeron.
Bueller, Erowid and Melbourne stand north of waypoint 376. The Brimstone Falls route in set 7
ends between the two hunts. The Dybukkar cavern and lower complex are on the public map.

- [ ] 1917 The Man With The Plan — Take Bueller’s assignment at (−100, 555, 288). Walk west to
  (−240, 544, 240). Follow the pass through (−312, 549, 246) and (−366, 532, 240).
  Turn south from (−402, 532, 243) to (−408, 533, 237) to skirt the ledge. Turn west to
  (−420, 531, 240), then north at (−429, 532, 246). Pass (−405, 533, 258) to reach Grimor
  (−403, 528, 315). The log says Overseer and his nameplate says Overfiend. Loot the
  schematics and return to Bueller.
- [ ] 1931 Demons Of Dybukkar — After 1917, find Hoktul (138, 542, 271) and Lagrotz
  (237, 540, 364) at the forward camp. From waypoint 375 take the Bane tunnel via
  (401, 538, −78), (350, 550, 74) and (318, 542, 80) to (285, 545, 156).
  Approach Lagrotz through (265, 538, 345) and (257, 541, 361). Kill both in either order
  and check that Bueller waits for both.
- [ ] 1935 Tick-Tick-Ticking In My Head — Visit Trader Erowid (−97, 555, 291). Hunt the four
  Platinum Barb Ticks west of Granger near (−218, 553, 575). Check at least two refills,
  collect twelve glands (121933) and deliver them to Erowid.
- [ ] 1938 The Tormenter — Erowid’s other job sends you east of Granger to Tormenter Gnull
  (−98, 555, 563). Recover the backpack (121937) and turn it in while keeping the glands.
- [ ] 1934 Shock To The System — Captain Melbourne (−112, 554, 300) sends you down the Bane
  tunnel. Destroy six CPU clusters. From (306, 514, 218) descend via (318, 510, 236)
  to (340, 506, 218). Visit (362, 505, 202), return past the third CPU and continue through
  (350, 506, 246) to (358, 506, 282). Return to Melbourne to unlock 1511.

**ESTIMATE** — The officers guard fixed locations. Hoktul stands clear of the existing pillbox
patrol. The named enemies return after 90 seconds. The ticks refill after 45 seconds with a
75% gland roll. The schematics and backpack are guaranteed personal drops. The six CPU bases
have 900 HP each. Check the positions, names, pacing and equipment choices.

Hoktul and Lagrotz share the defended camp with its existing soldiers. Expect possible adds.
Hoktul is 44–50 m from three patrols and Lagrotz is 46 m from one. Both clear the 35 m margin for
named encounters. The regular groups have a 60 m margin.

## Set 10 · Dybukkar Garrison

Migration `20271223000300_Abyss_dybukkar_garrison`. The captain is at Archeron. The Garrison is
a squad instance on map 2190. From the sixth public CPU in set 9, pass the occupied rooms at
(394, 504, 282) and (508, 504, 282). Follow the tunnel to the door at (631, 538, 283), link
102. Enter from outside its six-metre radius. Stand clear of the return link at (−66, 322, −568).
Use link 130 to leave. Reverse the CPU route to the Bane tunnel at (285, 545, 156).
If Dybukkar Forward Camp is friendly, follow the route towards Lagrotz through (265, 538, 345)
and (257, 541, 361). Climb via (218, 539, 381), (200, 541, 390) and (186, 550, 412)
to waypoint 278 at (241, 550, 464). Avoid the one-way drop west of this climb.
Use 278 to return to 376 for Melbourne. If the camp is hostile, take the set 8 walk back to
Icarus. The waypoint at Tampeii has no verified departure window.

- [ ] 1903 Dybukkar Stops Here! — Take the briefing from Captain Melbourne. Check that the arrival
  objective fires as you enter the Garrison. Talk to General D’Amato (−57, 322, −569), then
  Colonel Braden (−54, 322, −567). Report by radio. Check that all three set 11 offers appear.
- [ ] 1511 Pipe Down — After 1934, take the job from Melbourne. Reach the lower yard via the
  North Concourse at (132, 298, 72). Local pads 891 and 892 cross the tunnel break to
  (91, 294, 67). Pads 893 and 894 lead from (82, 295, 84) to the generator ring at
  (66, 306, 118). Shoot three couplings for each of the four generators. Start the groups
  near X/Z 74/118, −36/200, −116/16 and −124/−36. Confirm that each objective waits for its
  third coupling and that all four remain complete on return to Melbourne.
- [ ] 1512 Eyes In The Darkness — After 1511, Melbourne offers eight cameras. Look above the
  floor at X/Z −40/−535, −104/−502, −80/−462, −34/−436, 62/−314, 128/−240, −22/−176
  and 4/−90. Check visibility and aim from the floor. Return to Melbourne.
- [ ] 1513 The Twelve Chairs — Also after 1511, find the four relays near X/Z 0/−426, 0/−326,
  128/−268 and 32/−24. Destroy three chairs per relay in mixed order. Check that each relay
  completes once and the progress survives leaving the instance. Return to Melbourne.

**ESTIMATE** — The 1.16.5.0 Garrison layout guides these placements. The earlier account places
the sabotage outside. The new pads join disconnected floors and must leave the squad in the
same copy. The twelve shootable chairs use the floor model, including two stations with suspended
scenery. Couplings have 400 HP, cameras 2,500 and chairs 900. Cameras sit 1.6 m above the surveyed
floor. Verify the levels, XP and equipment against any new source material.

## Set 11 · Inside the Garrison

Migration `20271223000400_Abyss_dybukkar_investigation`. Complete 1903 first. Take 1823 before
the other assignments to check overlapping destruction credit.

- [ ] 1790 The Dybukkar Investigation — Start with Braden. Open the first crate at (−65, 322, −513),
  use the security override, shut down the deep scan and unlock the first door. Defeat Lethazee,
  take the second key and defeat Illthar. The log calls him Ilthar. Open the second door and meet
  Thorp (88, 329, −336). Disable the teleporter, use monitor 01, hack the computer and collect the
  intel in a separate conversation. Use monitor 02 and contact HQ at (32, 330, −63). Check all
  fifteen steps, both key removals and the radio turn-in.
- [ ] 1822 Weak Side Blitz — D’Amato gives a beacon and flare. Destroy three alert processors
  around (32, 330, −67). Enter the Repair Yard and clear all four existing turrets. Check that
  each marker sits on the floor beneath its battery. Cross both bridges at X/Z 69/196 and
  69/228. Place the beacon at (67, 302, 250) and flare at (55, 302, 274). Watch both launchers
  fall. Meet Jedron (61, 303, 290), reach the tower, defeat Bravak, go to the dock and operate
  the locks at (−5, 303, 358). Return to Jedron.
- [ ] 1823 Destroy, Destruct, Demoralize — Take D’Amato’s quota of 100 distinct targets.
  Try the security rooms and equipment stores, then the upper corridors. Check that shooting
  a destroyed object again gives no credit. Try a relog partway through and turn in to D’Amato.
  There are 112 targets dedicated to this mission and 46 possible credits from other jobs.
- [ ] 1987 The Drug War — Accept the call after 1790. Try the wire maze without alerting the
  guard at (152, 321, −208). At the crate (128, 322, −194), take card 118808 and open the
  production chamber at (124, 322, −168). Overload the tank, kill the three Enhanced Thrax
  and shoot both cultivation controls. Approach (192, 321, −168), kill Darkthresh and report
  by radio. On another character, trigger detection and check that only the optional task fails.

**ESTIMATE** — The investigator’s two keys use templates 118802 and 118818. Combat stats, object
placements, 550 HP per quota piece and the exact detection boundary need a client check. No
separate payout was documented for avoiding the guard.

### Garrison patrols and route exceptions

The Garrison includes defended rooms. The routes through them assume combat. The two public
rooms on the approach have the patrols from set 5 (810013 and 810014). Inside the Garrison,
expect the existing upper-floor patrols and incubation enemies (520001, 531016–531019, 531025,
531028 and 540192). The lower batteries and generator approaches include 531015, 531020,
531022–531024, 531026, 531027, 531029 and 592334–592336. The turret objectives require
fighting there. Verify the return routes with an escorting squadmate.

Three route checks deliberately enter guarded territory. The direct walk between cameras can
approach the east-wing patrol (531030) and the wire-maze guard (810057). Take Braden’s route
from (−2, 330, −424) through incubation and approach the fifth camera from the west to avoid
the patrol. Use the western hall to bypass the maze. A quota run can encounter the same guard
at the optional east stores. Enough targets are available elsewhere.

Migration `20271223000900_Abyss_garrison_patrol` takes the old patrol 531021 around the east
turn to (−13, 321.61, −511) with a 2 m radius. The first placement left it on top of a camera
and close to the briefing. Check the first conversation and the hospital while the patrol is
alive. A world with a different patrol location or radius keeps its own placement.

## Set 12 · Ruins of Tampeii

Migration `20271223000500_Abyss_ruins_of_tampeii`. From waypoint 375 cross the outer wall at
(464, 556, −10). Pass (528, 567, 0) on the way to the Warden at (546, 577, 44). Approach the
ramp at (544, 577, 52) and walk down its middle to link 101 at (574, 570, 79). This ramp
uses the Brann corridor mesh. Check for any point where the flat terrain catches the player.
The squad arrives in map 2155. Take the jobs at the entrance together. Finish 1362 before
asking Danaher for the keycard task and 1364 before giving him the cards.

- [ ] 1350 Keys To The City — Start with Colonel Mikan (139, 56, 136). Get the flares at
  (172, 49, 133), trigger the alarm at (172, 49, 86) and destroy the machines at X/Z
  188/−5, 183/−26 and 164/−23. Disable the monitors at (147, 40, −24). Speak with Danaher
  (116, 49, −87), kill the Sweeper (114, 49, −123) and return to Danaher. Check that the
  store, smoke and monitor doors each open once and stay open for the squad.
- [ ] 1365 Open Says Me — After 1350, lead Danaher to (75, 33, −24) and speak with him.
  Take him down past (−3, 32, −24) to the seal at (−63, 1, 176). Talk again and collect
  three magnetic keycards (97533) from the elite guards at X/Z −39/136 and −111/136.
  Check a refill. Try the hand-in with the other jobs unfinished, then after both. Confirm
  all three cards leave the inventory and the door opens. Check where Danaher appears for
  the escort owner and an observer on a relog.
- [ ] 1364 The Warhead — Take Major Gervin’s assignment at (139, 56, 133). Find Sundeen at
  the missile rack (−151, 8, 120) and kill him. Bring Arizin (−51, 4, 26) to the rack.
  Speak to him, fetch the flat-head screwdriver from (−117, 5, 90), give it to him and
  hear the next instructions. Kill Cla’yjo at (−133, 4, 44), loot the safety chip and
  return to Arizin by the rack. Try the third reward and check for the Sonic RPG Launcher
  (1117). On another visit, try asking for the escort before the kill.

**ESTIMATE** — The client supplies the officers, briefing, key items and alternate conversations.
The escort paths, exact door triggers, positions, combat values and guaranteed quest drops need
checking. Elite guards refill after 35 seconds. The five Tampeii jobs use the archived awards
of 110,000 XP and 8,800 credits. The selected versions of the equipment are estimates. Migration
`20271223001000_Abyss_warhead_launcher` corrects the third choice for 1364. The client’s class
8451 matches the archived launcher and belongs to the level 45–49 band.

## Set 13 · Lava Fields and Patch’s lair

Migration `20271223000600_Abyss_patch_and_flaregashers`. Take Arizin’s assignment while he is
in the Lava Fields. Schayes offers his mission at the entrance. The squad needs the seal opened
in 1365 before it can fight Patch.

- [ ] 1362 Flaregasher Genocide — Take three **Modified Flares** (97520) from Arizin. Place
  one each at (−13, 4, 56), (−95, 4, 78) and (−153, 4, 8). Take the charge (97517) from
  crate 314 near (−49, 3, 30) and arm it at (−149, 5, 58). Watch the generator explode
  and check that its feeding Flaregashers disappear. Cla’yjo can join the fight here.
  Kill six Flaregashers at the two groups around (−11, 5, 70) and (−149, 1, −38).
  Confirm both the kill and flare counts and return to Arizin.
- [ ] 1363 Patches to Ashes — Start with Colonel Schayes (142, 56, 136). Walk through the seal
  to (−64, 0, 268). Keep one squadmate in the room. Defeat Glytch, Amp, Switch, Current
  and Interface in order. Watch the clock. Break the four firewalls around X/Z −83/295,
  −83/326, −45/326 and −45/295, then destroy the mainframe at (−64, 1, 314). Check which
  player gets progress. Leave the room empty and confirm that the assignment fails. Retake
  it from Schayes. Separately, disconnect on the second attempt, then reconnect and check
  which timer appears when Interface falls. Verify that a fifth timeout leaves a final
  untimed attempt even after reconnecting. Return to Schayes.

**ESTIMATE** — The charge uses a 1.5-second fuse. The six hunting targets refill after 35 seconds.
Each firewall has 7,500 HP and the mainframe has 24,000 HP. The first five attempts allow 120
seconds for the firewalls followed by 60 seconds for the mainframe. A final untimed attempt
remains after five failures. The client calls the timed attempts a bonus. The sources give no
extra amount, so all successful attempts earn the same reward.

## Set 14 · Section Five and Omega Labs

Migration `20271223000700_Abyss_omega_labs`. Test with and without clearance from 1342.
From local pad 556 on map 2028 at (−715, 545, −152) approach (−748, 544, −115) and walk through
link 103 at (−868, 545, −82). The squad arrives near (0, 269, −490) in map 2203. Confirm
that link 131 still lets players leave. To avoid the Granitour patrol on the approach, pass
through (−5, 269, −430), (−33, 269, −391), (−46, 269, −369) and (−32, 269, −341) on the way
to (−46, 260, −272).

- [ ] 1943 The Omega Files — Take Rudoy’s mission at (−12, 269, −446). Read all five database
  monitors. Check the different messages at (−63, 256, −280), (−8, 244, −191),
  (146, 240, −149), (98, 226, −230) and (20, 220, −302). Try them out of order. Return to Rudoy.
- [ ] 1946 Ways And Means — Garrett (7, 269, −445) needs five network reboots. The controls
  stand at (−70, 256, −269), (−8, 244, −212), (136, 240, −132), (109, 226, −223) and
  (23, 220, −287). Before the fifth, try the optional Holding Area (−18, 245, −121) and
  Missile Silo (18, 188, −34). Check the normal travel system after rebooting. Verify the
  preview and wallet on returning to Garrett. With zero, one or two bonuses the receipts
  should pay 10,000, 60,000 or 110,000 credits. Compare squadmates with different histories.
- [ ] 1948 The Doctor Is In — Take Garrett’s other assignment. From (−12, 180, 38), use pad 895
  to reach (−28, 188, 82). Pass (−30, 188, 60) and (−34, 188, 38). Meet Dr. Mathias Sandorf
  at the desk on the office floor (−45, 196, 46). Have each squadmate talk to him. Check for
  one transformed doctor, his sword and four guards. Kill Sandorf and report to Garrett.
- [ ] 1950 The Final Countdown — After 1948, accept the call and take the lift back up to the
  override at (−30, 188, 60). Use the first answer. Watch the missile when the change commits.
  Return by pad 896. Report to the Director in Missile Control at (0, 188, −31). Confirm
  that the animation and payment happen only once.

**ESTIMATE** — The 1342 access check, radio offer after 1948, department positions, lift across
the gap in the ramps, combat values, level 50, base awards and tier 3 equipment are reconstructions.
The client gives both optional awards of 50,000 credits. The doctor’s face and sword come from
the client. His scale and escort count come from player recollections. The launch uses states
55 and 56 of missile 10501. Verify the model and animation from the catwalk.

## Travel, combat, launch and chamber checks after upgrading

- `20271223001100_Abyss_instance_passages` moves the six local pads below the range for
  personal waypoints. Check pads 891–894 in the Garrison and 895–896 in the Labs in both
  directions. Confirm the squad stays together and that personal waypoints still work.
- `20271223001200_Abyss_creature_attacks` updates six creatures to use animations
  available on their models. Check the Colony King’s adult spit (470/1), both Berserk
  Machina groups’ melee attack (174/50) and lightning from Sundeen, Cla’yjo and the
  elite Brann guards (452/1). Damage, cooldowns and ranges are **ESTIMATES**.
- `20271223001300_Abyss_launch_confirmation` identifies the one non-empty response
  in package 2469. Open the console and close it without answering. The missile should
  stay idle. Reopen it and confirm the launch. The two empty response slots must do nothing.
- `20271223001400_Abyss_spent_chambers` changes the way 1344 clears destroyed tanks.
  **ESTIMATE** — Class 26406 lost its health bar but kept the intact model in the old playtest.
  With two players on fresh assignments, shoot a tank until it disappears. Check the counter
  for one kill and have the other player check that their tank is still there. Reconnect and
  check that the destroyed tank stays gone. Abandon and retake to get all 24 tanks back.
  Verify that any 20 still complete the objective.

## Creature colours

Migration `20271223000800_Abyss_creature_tints` covers 40 templates. Compare the nearest
representative of each family in daylight and in the instance lighting.

| Expected appearance | Templates to check |
| --- | --- |
| Dark red (110, 8, 0) | Soldier Mark IX, Grenadier, Technician Major, Dybukkar Guard and Enhanced Thrax |
| White | Commander, Grimor, Hoktul and Lagrotz |
| Client material and equipment | 31 others, including the Neobots, Machina, Brann, Flaregashers and Sandorf |

**ESTIMATE** — The Thrax ranks follow the colours of related ranks. Check the clone against
the scanned character. Eight bosses retain their existing colour selection pending individual
evidence. These are the Granitour Colony King, Mustang Sally, Nyogthu, Tormenter Gnull, Lethazee,
Illthar, Bravak and Darkthresh.
