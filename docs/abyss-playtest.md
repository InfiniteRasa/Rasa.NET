# Abyss missions: playtest list, assumptions and deviations

Missions that are implemented (data, migrations and tests pass) but not yet played through in the
game client. A checked box (`- [x]`) means the playtest is done and the mission works.

Format: `- [ ] <mission id> <name> (<zone>): <what to look at>`.

## Abyss

Set 1, Icarus Post and the Abyssal Shelf (migration `20271205000100_Abyss_icarus_post`). Map 2028
(`adv_arieki_torden_abyss`), log category 10000022 "Battlefield (Abyss)". New rows: Lieutenant Walters 810001, the
Granitour Colony King 810002 (pool 810003), Mustang Sally 810004 (pool 810005); next free id 810006. Moved: Private
Heard 510056 and Xenobiologist Stanzler 510061 from the Icarus wormhole (168, -555) to Icarus Post (their TaRapedia
places). Levels 44-45 (ESTIMATE, the zone's band 44-46). Icarus Post's waypoint 372: (-16.4, 536.26, -545.06).

- [ ] 1332 On The Edge (Abyss): Lieutenant Walters (new, 810001, Icarus Post, -28.2, 535.96, -547.7; 12 m west of the
  waypoint) offers it, no requirement. Talk to General Perry (510052, Tantalus Base, -434.2, 532.03, -132.8, 6 m from
  waypoint 373); a marker at Perry. Turn in at Perry: 55000 XP, 4400 credits, one of 2x 45068, 2x 118900, 4x 111020,
  4x 45448. Look: Perry's talk text is the client's 12397 "Welcome to Tantalus base. Name's General Perry."
- [ ] 1436 Stingers (Abyss): Xenobiologist Stanzler (510061, moved, -6.0, 535.9, -545.0) offers it, no requirement
  (patch 2008-02-26). Collect 6 "Granitour Stinger" (110890) off the Abyss Granitours (540031; a 75% drop while the
  mission is open, the player's own, six at most). Markers (r20) on the two Devil's Cauldron pools 540152 (-27.7, -353.4)
  and 540153 (46.2, -400.2); the Granitours of the Shelf drop it too. Turn in at Stanzler: 100000 XP, 6600 credits, one of
  36957, 21719, 29267, 33858; Stanzler takes the six.
- [ ] 1439 The Scorpion King (Abyss): Stanzler offers it after 1436. Kill the Granitour Colony King (810002, level 46,
  5100 HP, Granitour boss class 25620) alone in pool 810003 at (183.4, 549.51, -348.1), in the tunnel east of the Devil's
  Cauldron; respawn 50 s; a marker (r15) on him. His "Granitour Egg Sac" (110891, 100% while 1 is open) completes 1 and
  opens "Return to Stanzler" (a marker at Stanzler). Turn in at Stanzler: 110000 XP, 6600 credits, one of 19435, 33362,
  24235, 39489. Look: the boss's size and look, the tunnel fight room, Stanzler's talk 12613 "Did you get the egg sac?".
- [ ] 1915 Archaeologicus Interruptus (Abyss): Professor Whitney (510057, upstream's place, -0.5, 535.87, -535.1)
  offers it, no requirement. Kill Mustang Sally (810004, level 46, 5100 HP, Beam Manta boss class 10317) alone in pool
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
- Professor Whitney stands where upstream put her, on the Icarus Post infirmary row's point (500064).

### Play sheet (set 1)

Allowed GM setup: `.giveitem`, `.resetmission`, a travel teleport between hubs only (never inside a mission). The walks
below are checked on the client's floor with a player's width, both ways (AbyssGuardTests.Walks). The navmesh does not
join Icarus Post and the Devil's Cauldron, so NPCs cannot follow a player there.

- Stanzler to the Cauldron (1436, 1439): Stanzler (-6, -545), (26, -532.4), (30, -508), (34, -504), (35, -505), the
  ridge gap (27, -497), (26, -490), (28, -484), (31.8, -474), (38.5, -468.8), (46, -448), (44, -440), the way down
  (46.5, -419.7), pool 540153 (46.2, -400.2).
- Cauldron pools (1436): 540153, (18.5, -380), (9.5, -377), (2, -374), (-1, -372.5), (-10, -365), (-19, -362),
  (-24.8, -357.5), 540152 (-27.7, -353.4).
- Cauldron to the Colony King (1439): 540153, (90, -371.9), (96, -371), (101, -369), (110, -369), (116, -366),
  (129, -364), (130, -364), (136, -360), (138, -358), (170, -344), the King (183.4, -348.1).
- Whitney to Mustang Sally (1915): Whitney (-0.5, -535.1), west along the post (-36.8, -542), (-68.8, -535.6),
  (-120.4, -507.6), (-166.8, -489.2), (-172, -484), (-184, -490), (-192.4, -496.4), (-236.8, -494.4), (-262.8, -503.2),
  (-314.8, -530), Sally (-319.4, -531).
- 1332: waypoint 372 (Icarus) to waypoint 373 (Tantalus) by the pad; Perry 6 m from 373.
