# Torden Abyss mission cross-reference

These 58 missions use the Battlefield (Abyss) category, client ID 10000022. The public map is 2028.
Squad instances are Dybukkar Garrison (2190), Tampeii (2155) and Omega Labs (2203).
The [playtest sheet](abyss-playtest.md) gives the routes, known gaps and client checks.

Client 1.16.5.0 supplies the title and objective text identifiers. Each objective below gives
the objective number followed by its title and body IDs. Hidden objectives are server bookkeeping.
The World database records these sources in `mission_evidence` under revision `abyss_1_16_5`.

| Evidence | Confidence | Use |
| --- | ---: | --- |
| Client tables | 1.0 | Mission text, item classes, conversations and counters |
| Mission records and patch notes | 0.5 | Quest chains, characters and reported rewards |
| Reconstruction (ESTIMATE) | 0.3 | Exact positions, equipment variants, unsourced levels, payouts, rates and timing |

Levels and payouts below are the server values. Equipment names come from the client’s
English physical entity class names. Parentheses give the World item template ID. A linked
record may support only part of the implementation. The rewards in set 7 and the base
awards in set 14 are estimates. The client explicitly specifies the
50,000-credit bonuses for both optional reboots. The playtest sheet lists other estimates.

## Set 1 · Icarus Post and the Abyssal Shelf

### 1332 · On The Edge

**Level 44** · Title 10912 · Lieutenant Walters (810001) → General Perry (510052)

No mission prerequisite.

55,000 XP and 4,400 credits. Choose one of 2 × Class IX Advanced Med Pack (45068), 2 × Class IX Armor Charger (118900), 4 × Class IX Concussion Grenade (111020), 4 × Class IX Fragmentation Grenade (45448).

- 1 · 11131/11132 · Report to General Perry

Perry moved upstairs to High Command in set 3. [TaRapedia](https://tabularasa.fandom.com/wiki/On_The_Edge)

### 1436 · Stingers

**Level 44** · Title 12537 · Xenobiologist Stanzler (510061)

No mission prerequisite.

100,000 XP and 6,600 credits. Choose one of Reflective Armor Vest (36957), Hazmat Armor Vest (21719), Motor Assist Armor Vest (29267), Mech Armor Vest (33858).

- 1 · 12564/12565 · Collect 6 Stingers

The 2008 patch removed the prerequisite. The XP and 75% drop rate are estimates. [TaRapedia](https://tabularasa.fandom.com/wiki/Stingers)

### 1439 · The Scorpion King

**Level 45** · Title 12574 · Xenobiologist Stanzler (510061)

Finish 1436.

110,000 XP and 6,600 credits. Choose one of Bio Armor Boots (19435), Mech Armor Boots (33362), Graviton Armor Boots (24235), Stealth Armor Boots (39489).

- 1 · 12579/12580 · Acquire an Egg Sac.
- 2 · 12611/12612 · Return to Stanzler.

Ellatha places the boss in the area. The tunnel position and payout are estimates. [Ellatha boss record](http://www.ellatha.com/tr/bossnpcview.asp)

### 1915 · Archaeologicus Interruptus

**Level 45** · Title 19930 · Professor Whitney (510057)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of Bio Armor Vest (19951), Mech Armor Vest (33878), Graviton Armor Vest (24752), Stealth Armor Vest (40005).

- 1 · 20065/20066 · Kill Mustang Sally

Whitney moved outside the hospital tent in set 4. [TaRapedia](https://tabularasa.fandom.com/wiki/Archaeologicus_Interruptus)

## Set 2 · Icarus Post to Penumbra

### 1420 · Robocrusty

**Level 44** · Title 12268 · Private Heard (510056) → The Director (510060)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of Electric Net Gun (12131), Laser Pistol (11923), Endothermic Polarity Gun (12137), Chaingun (12017).

- 2 · 12334/12335 · Tell Heard you're ready to go.
- 1 · 12307/12308 · Escort Robo to Penumbra

The ready check starts the escort. Robo’s first step and route are reconstructed. [TaRapedia](https://tabularasa.fandom.com/wiki/Robocrusty)

### 1319 · The Belly Of The Beast

**Level 44** · Title 10697 · The Director (510060) → Penumbra Administrator Alexander (810006)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Stealth Armor Boots (39489), Graviton Armor Boots (24235), Bio Armor Boots (19435), Mech Armor Boots (33362).

- 3 · 12276/12277 · Speak to Administrator Alexander

The client uses objective 3. No clearance or Robo prerequisite is enforced. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Belly_Of_The_Beast)

### 1333 · The Human Factor

**Level 44** · Title 10917 · Penumbra Administrator Alexander (810006)

Finish 1319.

110,000 XP and 6,500 credits. Choose one of Electric Injector Gun (12149), Electric Polarity Gun (12141), Electric Net Gun (12131), Pulse RPG Launcher (1134).

- 1 · 12398/12399 · Bug High Command.
- 2 · 12402/12403 · Bug CID Headquarters.
- 3 · 12405/12406 · Bug Charon Command Tent.
- 4 · 12408/12409 · Bug Icarus Outpost.

The assignment gives software 110883 for four personal workstations. The Charon workstation stands beside the public computer. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Human_Factor)

### 1432 · Section Two

**Level 44** · Title 12487 · Penumbra Administrator Alexander (810006) → Penumbra Administrator Pearce (810007)

Finish 1333.

55,000 XP and 1,980 credits. Choose one of 3 × Class VIII Standard Med Pack (45064), 2 × Class VIII Advanced Med Pack (45065), 3 × Class VIII Incendiary Grenade (111039), 3 × Class VIII EMP Grenade (111029).

- 1 · 12502/12503 · Speak to The Director.
- 2 · 17182/17183 · Report to Administrator Pearce.

The Director’s conversation opens the report to Pearce. [TaRapedia](https://tabularasa.fandom.com/wiki/Section_Two)

## Set 3 · Penumbra Section Two

### 1334 · Enemy Of The State

**Level 45** · Title 10922 · Penumbra Administrator Pearce (810007)

Finish 1432.

110,000 XP and 6,600 credits. Choose one of Stealth Armor Helmet (39747), Mech Armor Helmet (33620), Graviton Armor Legs (24623), Bio Armor Legs (19822).

- 1 · 12619/12620 · Blackmail Corporal Cottman
- 2 · 13519/13520 · Return to Pearce
- 3 · 14161/14162 · [Optional] Report to General Perry

The optional report to Perry can affect the later choices. [TaRapedia](https://tabularasa.fandom.com/wiki/Enemy_Of_The_State)

### 1335 · Questioning Authority

**Level 45** · Title 10927 · Corporal Cottman (510051)

Blackmail Cottman in 1334. Choosing the classified reply closes this option.

55,000 XP and 1,980 credits. No item choice.

- 1 · 12622/12623 · Decide whether to help Cottman.

The report under 1334 also describes Cottman’s side job. The refusal flag prevents another offer. [Enemy Of The State](https://tabularasa.fandom.com/wiki/Enemy_Of_The_State)

### 1341 · Double Agent

**Level 45** · Title 10957 · General Perry (510052)

Hold 1333 or finish 1337. An earlier refusal can block the offer until the report to Perry.

110,000 XP and 6,600 credits. Choose one of Cryogenic Shotgun (11973), Grenade Launcher (11993), Incendiary Net Gun (12125), Cryogenic Leech Gun (12059).

- 2 · 12439/12440 · Answer Perry's questions.
- 6 · 12454/12455 · File your report with Perry.
- 7 · 12457/12458 · Talk to General Perry.
- 8 · 12459/12460 · Hidden choice outcome

Accepting can fail an active 1333. Hidden objective 8 records the outcome of the answer. [TaRapedia](https://tabularasa.fandom.com/wiki/Double_Agent)

### 1515 · Section Three

**Level 45** · Title 13499 · Penumbra Administrator Pearce (810007) → Penumbra Agent Crawford (510055)

Finish 1334.

55,000 XP and 1,980 credits. Choose one of Class VIII Res Trauma Kit (47600), 6 × Class VIII Basic Med Pack (45063), 3 × Class VIII Concussion Grenade (111019), 3 × Class VIII Fragmentation Grenade (45447).

- 1 · 13504/13505 · Speak to The Director.
- 2 · 17179/17180 · Report to Agent Crawford.

Crawford stands inside Section Three, clear of the pad. [TaRapedia](https://tabularasa.fandom.com/wiki/Section_Three)

## Set 4 · Penumbra Sections Three and Four

### 1524 · The Goggles That Do Nothing

**Level 45** · Title 13596 · Penumbra Agent Crawford (510055) → Larai Zupa Monlo (510054)

Finish 1515 and reach level 43.

110,000 XP and 6,600 credits. Choose one of Cellular Repair Unit (110809), Shield Regenerator (110811), U-Field Amplifier (50385).

- 1 · 13626/13627 · Locate Zupa Monlo

The mission issues goggles 111148 and Monlo takes them during the conversation. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Goggles_That_Do_Nothing)

### 1337 · Viral Marketing

**Level 45** · Title 10937 · Larai Zupa Monlo (510054) → Penumbra Agent Crawford (510055)

Finish 1524.

110,000 XP and 6,600 credits. Choose one of Mech Armor Gloves (33491), Bio Armor Gloves (19564), Graviton Armor Helmet (24494), Stealth Armor Gloves (39618).

- 1 · 13674/13675 · Deliver the data to Crawford.

Monlo gives research sample 111150 to take back to Crawford. [TaRapedia](https://tabularasa.fandom.com/wiki/Viral_Marketing)

### 1517 · The General Will See You Now

**Level 45** · Title 13531 · Sergeant Hayes (810009) → General Perry (510052)

Finish 1337.

55,000 XP and 1,980 credits. Choose one of Class VIII EMP Bomb (111233), 3 × Class VIII Standard Med Pack (45064), 3 × Class VIII Cryogenic Grenade (111049), 3 × Class VIII Incendiary Grenade (111039).

- 1 · 13541/13542 · Report to General Perry.

Perry’s response depends on earlier answers. The reconstruction treats 1,980 as credits. [TaRapedia](https://tabularasa.fandom.com/wiki/The_General_Will_See_You_Now)

### 1530 · Section Four

**Level 45** · Title 13677 · Penumbra Agent Crawford (510055) → Penumbra Agent Earhardt (810010)

Finish 1337.

60,000 XP and 2,025 credits. Choose one of 3 × Class IX Fragmentation Grenade (45448), 3 × Class IX Cryogenic Grenade (111050), Class IX EMP Bomb (111234), 3 × Class IX Standard Med Pack (45067).

- 1 · 13682/13683 · Report to Earhardt.

Earhardt gives the three jobs required to reach Section Five. [TaRapedia](https://tabularasa.fandom.com/wiki/Section_Four)

### 1916 · Case In Point

**Level 45** · Title 19935 · Lieutenant Walters (810001) → The Director (510060)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Area Healing Disc (119094), Incendiary Staff (12039), Incendiary Shotgun (11967), Incendiary Blade (12099).

- 1 · 20067/20068 · Recover Agent Trent's Briefcase

Recover the briefcase from Trent and deliver it to The Director. [TaRapedia](https://tabularasa.fandom.com/wiki/Case_In_Point)

## Set 5 · Dybukkar Cavern

### 1509 · Giants Of The Abyss

**Level 45** · Title 13469 · Penumbra Agent Earhardt (810010)

Finish 1530.

120,000 XP and 6,750 credits. Choose one of Cryogenic Net Gun (12129), Incendiary Leech Gun (12057), Pulse Grenade Launcher (12013), Pulse Rifle (11957).

- 1 · 13706/13707 · Acquire 3 Juggernaut CPUs.

The client objective supplies the reduced count of three CPUs. [TaRapedia](https://tabularasa.fandom.com/wiki/Giants_Of_The_Abyss)

### 1510 · Pathogen

**Level 45** · Title 13474 · Penumbra Agent Earhardt (810010)

Finish 1530.

120,000 XP and 6,750 credits. Choose one of Exothermic Polarity Gun (12135), Laser Chaingun (12023), Pulse Shotgun (11987), Incendiary Net Gun (12125).

- 1 · 13747/13748 · Acquire 12 Amoeboid Pseudopods

Only the larger Amoeboids supply the mission item. [TaRapedia](https://tabularasa.fandom.com/wiki/Pathogen)

### 1514 · Hyper Links

**Level 45** · Title 13494 · Penumbra Agent Earhardt (810010)

Finish 1530.

130,000 XP and 6,900 credits. Choose one of Direct Repair Tool (18288), EMP Torqueshell Rifle (12117), Sonic Shotgun (11977), Virulent Disperser (12077).

- 1 · 13802/13803 · Get 15 Linker Brainstems.

The north shelf replaces the pool in the lava. The server keeps this group close to its spawn. [TaRapedia](https://tabularasa.fandom.com/wiki/Hyper_Links)

### 1342 · Crisis In Section Five

**Level 45** · Title 10962 · Penumbra Agent Earhardt (810010) → Penumbra Researcher Ackroyd (810012)

Finish 1509, 1510, 1514.

65,000 XP and 4,600 credits. Choose one of 2 × Class IX Advanced Med Pack (45068), 2 × Class IX Adrenaline Booster (118816), 4 × Class IX Incendiary Grenade (111040), 4 × Class IX EMP Grenade (111030).

- 1 · 13830/13831 · Report to The Director!
- 4 · 13889/13890 · Report to Ackroyd

Objective 4 is the report to Ackroyd. The client skips 2 and 3. [TaRapedia](https://tabularasa.fandom.com/wiki/Crisis_In_Section_Five)

## Set 6 · Penumbra Section Five

### 1338 · Product Recall

**Level 46** · Title 10942 · Penumbra Researcher Ackroyd (810012)

Finish 1342.

130,000 XP and 6,900 credits. Choose one of Mech Armor Legs (33749), Graviton Armor Gloves (24364), Stealth Armor Legs (39876), Bio Armor Helmet (19693).

- 1 · 13892/13893 · Get 20 Thraxus Machina Chips

Only Section Five’s Berserk Machina drop the chips. The personal drop rate is an estimate. [TaRapedia](https://tabularasa.fandom.com/wiki/Product_Recall)

### 1508 · Prototype

**Level 46** · Title 13464 · Penumbra Researcher Ackroyd (810012)

Finish 1338.

140,000 XP and 6,900 credits. Choose one of Pulse Pistol (11933), Cryogenic Staff (12041), Laser Cannon (12087), Virulent Leech Gun (12063).

- 1 · 13957/13958 · Kill the prototype Machina.

The Super Soldier in the large north room is the only qualifying kill. [TaRapedia](https://tabularasa.fandom.com/wiki/Prototype)

### 1344 · Chambers Of Horror

**Level 46** · Title 10972 · Penumbra Researcher Chambers (810016)

Finish 1342.

130,000 XP and 6,900 credits. Choose one of Electric Staff (12045), Incendiary Grenade Launcher (11997), Sonic Pistol (11917), Series 3 Incendiary Triple Shotgun (122801).

- 1 · 13884/13885 · Destroy 20 Machina Chambers

The client counter requires twenty. Four extra tanks leave a choice of rooms. [TaRapedia](https://tabularasa.fandom.com/wiki/Chambers_Of_Horror)

### 1507 · The Penumbra Strain

**Level 46** · Title 13459 · Penumbra Researcher Chambers (810016)

Finish 1344.

130,000 XP and 6,900 credits. Choose one of Sonic Grenade Launcher (12007), Electric Pistol (11927), Kinetic Staff (12035), Pulse Cannon (12093).

- 1 · 14121/14122 · Get Davies' Virus Sample
- 2 · 14123/14124 · Get Foley's Virus Sample
- 3 · 14125/14126 · Get Markham's Virus Sample.

Each of the three named bodies supplies its own sample. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Penumbra_Strain)

### 1345 · The Abyss Looks Into You

**Level 46** · Title 10977 · The Director (510060) → General Perry (510052)

Finish 1508, 1507.

130,000 XP and 6,900 credits. Choose one of Virulent Staff (12051), Leech Gun (12053), Pistol (11913), Sonic Cannon (12083).

- 1 · 13959/13960 · Deliver the falsified report.
- 2 · 16236/16237 · Get Perry's Response.

The loyalty flags select the reply. The corresponding titles are unavailable. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Abyss_Looks_Into_You)

## Set 7 · Tantalus, Charon and the Styx

### 1546 · Manta Claws

**Level 45** · Title 13995 · Labbna Trader Joss (510053)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Bio Armor Boots (19435), Graviton Armor Boots (24235), Mech Armor Boots (33362), Stealth Armor Boots (39489).

- 1 · 14016/14017 · Collect 10 Hardened Manta Beam Barbs.

The native item is 111196, class 26460. The 75% roll is independent of 1930. [Tantalus Base mission list](https://tabularasa.fandom.com/wiki/Tantalus_Base_mission_list)

### 1930 · Card Shark

**Level 45** · Title 20111 · Agent Maxwell (510050)

No mission prerequisite.

55,000 XP and 4,400 credits. Choose one of Class IX Advanced Med Pack (45068), Class IX Fragmentation Grenade (45448), Class IX Concussion Grenade (111020), Class IX Armor Charger (118900).

- 1 · 20118/20119 · Find Agent Maxwell's ID Card

The named card is 121896, class 29092. Its 50% roll is independent of 1546. [Tantalus Base mission list](https://tabularasa.fandom.com/wiki/Tantalus_Base_mission_list)

### 1477 · Crossing Guard

**Level 45** · Title 13156 · Sergeant Carr (810024)

No mission prerequisite.

120,000 XP and 6,750 credits. Choose one of Exothermic Polarity Gun (12135), Laser Chaingun (12023), Pulse Shotgun (11987), Incendiary Net Gun (12125).

- 1 · 13161/13162 · Hold your position against the attack!
- 2 · 13161/13162 · Hidden arrival trigger

The client fixes the duration at three minutes. Server objective 2 starts it at the tunnel. The turret and wave pattern are estimates. [Patch notes, 26 February 2008](https://tabularasa.fandom.com/wiki/Updates/2008-02-26)

### 1506 · Styx And Stones

**Level 45** · Title 13442 · Science Officer Bester (810025)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Bio Armor Legs (19822), Graviton Armor Legs (24623), Mech Armor Helmet (33620), Stealth Armor Helmet (39747).

- 1 · 13447/13448 · Place Gauge #1
- 2 · 13449/13450 · Place Gauge #2
- 3 · 13451/13452 · Place Gauge #3
- 4 · 13453/13454 · Place Gauge #4
- 5 · 13455/13456 · Place Gauge #5
- 6 · 13457/13458 · Place Gauge #6

Six named sites each spend one gauge (111141). The device model, positions and 200 m squad range are estimates. [Charon’s Crossing mission list](https://tabularasa.fandom.com/wiki/Charons_Crossing_mission_list)

### 1340 · Faulty Wiring

**Level 46** · Title 10952 · Radio

Arrive on map 2028. The call has no mission prerequisite.

130,000 XP and 6,900 credits. Choose one of Mech Armor Legs (33749), Graviton Armor Gloves (24364), Stealth Armor Legs (39876), Bio Armor Helmet (19693).

- 1 · 12995/12996 · Locate Granger's Squad!
- 2 · 12997/12998 · Rescue Granger!
- 3 · 12997/12998 · Hidden patrol tally

Server objective 3 counts the three attacking Machina. Package 1749 opens Granger’s rescue dialogue. The chip handoff is in dialogue. [Patch notes, 26 February 2008](https://tabularasa.fandom.com/wiki/Updates/2008-02-26)

## Set 8 · Tampeii Settlement and the ruins

### 1441 · Twisted Metal

**Level 45** · Title 12606 · Labbna Zupa Tooflas (810030)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Electric Staff (12045), Incendiary Grenade Launcher (11997), Sonic Pistol (11917), Series 3 Incendiary Triple Shotgun (122801).

- 1 · 13817/13818 · Kill 20 Neobots

Wardens and Reconstructors both count toward the twenty Neobots. Four groups guard the perimeter. [Tampeii Settlement mission list](https://tabularasa.fandom.com/wiki/Tampeii_Settlement_mission_list)

### 1932 · Obscene Clone Fall

**Level 45** · Title 20132 · Researcher Dalton (510059)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Bio Armor Boots (19435), Graviton Armor Boots (24235), Mech Armor Boots (33362), Stealth Armor Boots (39489).

- 1 · 20137/20138 · Collect 5 Clone DNA Samples

Let a Reconstructor finish a scan. Its hostile clone can drop one DNA sample (121897). Collect five. The scan, summon and appearance use the client actions and the target’s gear. [Tampeii Settlement mission list](https://tabularasa.fandom.com/wiki/Tampeii_Settlement_mission_list)

### 1343 · The Lurking Fear

**Level 46** · Title 10967 · Larai Enforcer Marzo (810032)

No mission prerequisite.

120,000 XP and 6,900 credits. Choose one of Cryogenic Net Gun (12129), Incendiary Leech Gun (12057), Pulse Grenade Launcher (12013), Pulse Rifle (11957).

- 1 · 13336/13337 · Get Marzo's Token

Search southwest of the settlement for Nyogthu. Each eligible character can collect the Larai Token (111138). [Tampeii Settlement mission list](https://tabularasa.fandom.com/wiki/Tampeii_Settlement_mission_list)

### 1435 · Lava Lamps

**Level 45** · Title 12515 · Top Khana Enforcer Parmo (810031)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Bio Armor Legs (19822), Graviton Armor Legs (24623), Mech Armor Helmet (33620), Stealth Armor Helmet (39747).

- 1 · 12520/12521 · Place Flare #1
- 2 · 12522/12523 · Place Flare #2
- 3 · 12524/12525 · Place Flare #3
- 4 · 12526/12527 · Place Flare #4
- 5 · 12528/12529 · Place Flare #5
- 6 · 12530/12531 · Place Flare #6

The assignment issues six Pyrophoric Flares (110886). Each of the six sites uses one flare per eligible character. The placements are estimates. [Tampeii Settlement mission list](https://tabularasa.fandom.com/wiki/Tampeii_Settlement_mission_list)

### 1933 · Serious Charges

**Level 45** · Title 20177 · Larai Zupa Monlo (510054)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of Electric Staff (12045), Incendiary Grenade Launcher (11997), Sonic Pistol (11917), Series 3 Incendiary Triple Shotgun (122801).

- 1 · 20182/20183 · Destroy Neobot Recharger #1
- 2 · 20184/20185 · Destroy Neobot Recharger #2
- 3 · 20186/20187 · Destroy Neobot Recharger #3
- 4 · 20188/20189 · Destroy Neobot Recharger #4
- 5 · 20190/20191 · Destroy Neobot Recharger #5

Destroy five separate rechargers. The Brann machine (24050), locations and 800 HP are estimates. The old pylon (25980) intercepted shots aimed at a different station. [Tampeii Settlement mission list](https://tabularasa.fandom.com/wiki/Tampeii_Settlement_mission_list)

## Set 9 · Archeron, Brimstone Falls and Dybukkar Cavern

### 1917 · The Man With The Plan

**Level 46** · Title 19940 · Sergeant Bueller (810041)

No mission prerequisite.

120,000 XP and 6,900 credits. Choose one of Pulse Pistol (11933), Cryogenic Staff (12041), Virulent Leech Gun (12063), Laser Cannon (12087).

- 1 · 20069/20070 · Kill Overseer Grimor

The mission calls Grimor an Overseer. The creature name is Overfiend Grimor. Recover the schematics (121865) in the western cavern. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

### 1931 · Demons Of Dybukkar

**Level 46** · Title 20120 · Sergeant Bueller (810041)

Finish 1917.

130,000 XP and 6,900 credits. Choose one of Electric Pistol (11927), Sonic Grenade Launcher (12007), Kinetic Staff (12035), Pulse Cannon (12093).

- 1 · 20128/20129 · Kill Overseer Hoktul
- 2 · 20130/20131 · Kill Maxxum Lagrotz

Defeat Hoktul and Lagrotz in either order. The two fixed spawn positions near the forward camp are estimates. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

### 1935 · Tick-Tick-Ticking In My Head

**Level 46** · Title 20211 · Trader Erowid (810042)

No mission prerequisite.

120,000 XP and 6,900 credits. Choose one of Bio Armor Helmet (19693), Graviton Armor Gloves (24364), Mech Armor Legs (33749), Stealth Armor Legs (39876).

- 2 · 20218/20219 · Collect Bark Tick Glands

Only objective 2 appears in the client. The gland (121933) drops from Platinum Barb Ticks. The 75% chance is an estimate. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

### 1938 · The Tormenter

**Level 46** · Title 20230 · Trader Erowid (810042)

No mission prerequisite.

120,000 XP and 6,900 credits. Choose one of Bio Armor Helmet (19693), Graviton Armor Gloves (24364), Mech Armor Legs (33749), Stealth Armor Legs (39876).

- 1 · 20236/20237 · Retrieve Erowid's Backpack

Recover Erowid’s backpack (121937) from Gnull on the Brimstone Falls bank. The guaranteed personal drop is an estimate. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

### 1934 · Shock To The System

**Level 46** · Title 20192 · Captain Melbourne (810043)

No mission prerequisite.

120,000 XP and 6,900 credits. Choose one of Pistol (11913), Virulent Staff (12051), Leech Gun (12053), Sonic Cannon (12083).

- 1 · 20197/20198 · Destroy CPU Cluster #1
- 2 · 20201/20202 · Destroy CPU Cluster #2
- 3 · 20203/20204 · Destroy CPU Cluster #3
- 4 · 20205/20206 · Destroy CPU Cluster #4
- 5 · 20207/20208 · Destroy CPU Cluster #5
- 6 · 20209/20210 · Destroy CPU Cluster #6

Destroy six separate CPU clusters on the lower floor of the public cavern. The 900 HP console bases are estimates. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

## Set 10 · Archeron to Dybukkar Garrison

### 1903 · Dybukkar Stops Here!

**Level 50** · Title 19624 · Captain Melbourne (810043) → Radio

No mission prerequisite.

110,000 XP and 5,000 credits. Choose one of Motor Assist Armor Legs (26809), Motor Assist Armor Gloves (26810), Hazmat Armor Helmet (26864), Reflective Armor Vest (26931).

- 2 · 21137/21138 · Head into Dybukkar Garrison
- 1 · 21139/21140 · Rendezvous with General D'Amato inside Dybukkar Garrison
- 3 · 21142/21143 · Talk to Colonel Braden inside Dybukkar Garrison

Enter the squad instance, speak to both officers in order and report by radio. The entrance patrol now stands around the east turn, clear of the landing and camera. [TaRapedia](https://tabularasa.fandom.com/wiki/Dybukkar_Stops_Here!)

### 1511 · Pipe Down

**Level 50** · Title 13479 · Captain Melbourne (810043)

Finish 1934.

130,000 XP and 6,900 credits. Choose one of Incendiary Injector Gun (48061), Electric Chaingun (48161), Electric Rifle (50532), Sonic Cannon (50563).

- 1 · 14048/14049 · Destroy Generator #1
- 2 · 14050/14051 · Destroy Generator #2
- 3 · 14052/14053 · Destroy Generator #3
- 4 · 14054/14055 · Destroy Generator #4
- 5 · 14048/14049 · Hidden coupling tally for generator 1
- 6 · 14050/14051 · Hidden coupling tally for generator 2
- 7 · 14052/14053 · Hidden coupling tally for generator 3
- 8 · 14054/14055 · Hidden coupling tally for generator 4

The final client places the four generators inside the Garrison. Three destroyed couplings disable each generator. All twelve use 20592 because the client cannot target 20593. Hidden objectives 5–8 keep the counts. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

### 1512 · Eyes In The Darkness

**Level 50** · Title 13484 · Captain Melbourne (810043)

Finish 1511.

120,000 XP and 6,900 credits. Choose one of Motor Assist Armor Legs (26809), Motor Assist Armor Gloves (26810), Hazmat Armor Helmet (26864), Reflective Armor Vest (26931).

- 1 · 14130/14131 · Destroy 8 Security Cameras

The client has eight cameras. Their mounting height and 2,500 HP are estimates. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

### 1513 · The Twelve Chairs

**Level 50** · Title 13489 · Captain Melbourne (810043)

Finish 1511.

130,000 XP and 6,900 credits. Choose one of Graviton Armor Legs (26578), Bio Armor Helmet (46103), Mech Armor Gloves (46135), Stealth Armor Boots (46167).

- 1 · 14138/14139 · Shut Down Relay #1
- 2 · 14140/14141 · Shut Down Relay #2
- 3 · 14142/14143 · Shut Down Relay #3
- 4 · 14144/14145 · Shut Down Relay #4
- 5 · 14138/14139 · Hidden chair tally for relay 1
- 6 · 14140/14141 · Hidden chair tally for relay 2
- 7 · 14142/14143 · Hidden chair tally for relay 3
- 8 · 14144/14145 · Hidden chair tally for relay 4

The map has ten floor chairs and two hanging chairs. The reconstruction uses twelve shootable floor versions. Each set of three disables one relay. [Archeron Outpost mission list](https://tabularasa.fandom.com/wiki/Archeron_Outpost_mission_list)

## Set 11 · Inside Dybukkar Garrison

### 1790 · The Dybukkar Investigation

**Level 50** · Title 17891 · Colonel Braden (810050) → Radio

Finish 1903.

140,000 XP and 12,500 credits. Choose one of Incendiary Injector Gun (48061), Electric Chaingun (48161), Electric Rifle (50532), Sonic Cannon (50563).

- 1 · 20949/20950 · Find a way to Access the Security Override System
- 2 · 20951/20952 · Access the Security Override System
- 3 · 20953/20954 · Shut Down the Deep Planet Scan
- 4 · 20955/20956 · Unlock the 1st Security Door
- 5 · 20963/20964 · Kill Security Boss Lethazee
- 6 · 20965/20966 · Retrieve the 2nd Security Key
- 7 · 20967/20968 · Kill Security Boss Ilthar
- 8 · 20969/20970 · Unlock the 2nd Security Door and Enter Dybukkar Base
- 9 · 20971/20972 · Locate Agent Thorp
- 10 · 20982/20983 · Shut Down the Large Bane Teleporter
- 11 · 20984/20985 · Access Security Monitor 01
- 12 · 20986/20987 · Hack into the Bane's Computer System
- 13 · 20988/20989 · Gather Intel from the Hacked System
- 14 · 20990/20991 · Access Security Monitor 02
- 15 · 20992/20993 · Contact AFS HQ with the Bane's Communication System

The two crate keys are 118802 and 118818. The log calls the second officer Ilthar. His name table reads Illthar. Report by radio. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Dybukkar_Investigation)

### 1822 · Weak Side Blitz

**Level 50** · Title 18504 · General D'Amato (810049) → Lieutenant Jedron (810052)

Finish 1903.

140,000 XP and 10,000 credits. Choose one of Incendiary Injector Gun (48061), Electric Chaingun (48161), Electric Rifle (50532), Sonic Cannon (50563).

- 2 · 18512/18513 · Shut Down the Alert System
- 3 · 21014/21015 · Head Downstairs and Out into the Repair Yard
- 4 · 21016/21017 · Take out the Bane Turrets
- 5 · 21019/21020 · Bane Turret # 1
- 6 · 21021/21022 · Bane Turret # 2
- 7 · 21023/21024 · Bane Turret # 3
- 8 · 21025/21026 · Bane Turret # 4
- 9 · 21027/21028 · Cross the Bridge to Exit the Repair Yard
- 10 · 21029/21030 · Cross the 2nd Bridge into the Bane Landing Zone
- 11 · 21031/21032 · Place the Airstrike Beacon near the Missile Launchers
- 12 · 21033/21034 · Place a Flare in the Safezone to Confirm the Airstrike
- 13 · 21035/21036 · Rendezvous with Lieutenant Jedron
- 14 · 21038/21039 · Head Over to the Bane Control Tower
- 15 · 21040/21041 · Kill General Bravak
- 16 · 21042/21043 · Enter the Control Tower
- 17 · 21044/21045 · Remove the Locks from the Docked Dropships
- 18 · 21016/21017 · Hidden turret clearance check

The four turret objectives use the existing batteries. The beacon and flare are separate items. The flare destroys both launchers. [TaRapedia](https://tabularasa.fandom.com/wiki/Weak_Side_Blitz)

### 1823 · Destroy, Destruct, Demoralize

**Level 50** · Title 18518 · General D'Amato (810049)

Finish 1903.

130,000 XP and 10,000 credits. Choose one of Graviton Armor Legs (26578), Bio Armor Helmet (46103), Mech Armor Gloves (46135), Stealth Armor Boots (46167).

- 1 · 21129/21130 · Destroy Bane Equipment

Destroy one hundred pieces in any order. The 112 targets placed for this mission are enough on their own. Equipment destroyed on the other assignments can also count. [TaRapedia](https://tabularasa.fandom.com/wiki/Destroy,_Destruct,_Demoralize)

### 1987 · The Drug War

**Level 50** · Title 20995 · Radio

Finish 1790.

140,000 XP and 12,500 credits. Choose one of Motor Assist Armor Legs (26809), Motor Assist Armor Gloves (26810), Hazmat Armor Helmet (26864), Reflective Armor Vest (26931).

- 1 · 21000/21001 · Find a Way to Access the Production Chamber
- 2 · 21002/21003 · Overload the Fertilization Tank
- 4 · 21006/21007 · Take Out the Enhanced Thrax Soldiers
- 5 · 21008/21009 · Destroy the Cultivation Control Systems
- 6 · 21010/21011 · Locate the Drug Lord
- 7 · 21012/21013 · Assassinate the Drug Lord
- 8 · 21124/21125 · Bonus: Get Past the Laser Maze Undetected
- 9 · 21006/21007 · Hidden Enhanced Thrax tally
- 10 · 21008/21009 · Hidden cultivation control tally

Radio call after the investigation. The guard can spoil the optional approach before entry. The chamber card is 118808. No separate credit amount was found for stealth. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Drug_War)

## Set 12 · Tampeii Prison and the warhead

### 1350 · Keys To The City

**Level 47** · Title 11008 · Colonel Mikan (810059) → Danaher (810062)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of Mech Armor Gloves (32846), Stealth Armor Legs (46190), Graviton Armor Vest (11690), Motor Assist Armor Helmet (31281).

- 5 · 11164/11165 · Get the Flares
- 6 · 11166/11167 · Set Off the Smoke Alarm
- 7 · 11168/11169 · Smash the Machines
- 8 · 11171/11172 · Shut Off the Monitors
- 3 · 11097/11098 · Find Danaher
- 4 · 11100/11101 · Kill the Sweeper

The briefing describes a store, an alarm and three doors. The three machines, flare, Sweeper and door placements are reconstructed. [TaRapedia](https://tabularasa.fandom.com/wiki/Keys_to_the_City)

### 1365 · Open Says Me

**Level 48** · Title 11250 · Danaher (810062)

Finish 1350.

110,000 XP and 8,800 credits. Choose one of Laser Torqueshell Rifle (49625), Pulse Disperser (15355), Pulse Pistol (11932), Exothermic Polarity Gun (48689).

- 1 · 11685/11686 · Lead Danaher Down the Hall
- 2 · 11687/11688 · Talk to Danaher
- 3 · 11690/11691 · Find the Entrance to Patch's Lair
- 4 · 11697/11698 · Speak With Danaher
- 5 · 11700/11701 · Get Magnetic Keycards
- 6 · 20390/20391 · Bring Danaher the Keycards

Take three magnetic keycards from the elite guards. Danaher checks progress on 1362 and 1364 before opening the seal. [TaRapedia](https://tabularasa.fandom.com/wiki/Open_Says_Me)

### 1364 · The Warhead

**Level 48** · Title 11231 · Major Gervin (810061) → Arizin (810063)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of Cryogenic Injector Gun (48117), Rifle (14635), Sonic RPG Launcher (1117), Pulse Chaingun (15176).

- 1 · 11349/11350 · Find Sundeen
- 2 · 11351/11352 · Kill Sundeen
- 4 · 11248/11249 · Take Arizin To the Warhead
- 9 · 11836/11837 · Arizin's Information
- 5 · 11236/11237 · Find a Screwdriver for Arizin
- 6 · 11238/11239 · Bring Arazin the Tools
- 10 · 12238/12239 · Speak With Arizin
- 7 · 11240/11241 · Safety Chip
- 8 · 11243/11244 · Take Arizin The Safety Chip
- 11 · 11248/11249 · Hidden missile rack arrival

Sundeen, Arizin and Cla’yjo appear in the client. The third option is the Sonic RPG Launcher (client class 8451). The escort route, chest position and guaranteed chip drop are estimates. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Warhead)

## Set 13 · The Lava Fields and Patch’s lair

### 1362 · Flaregasher Genocide

**Level 48** · Title 11193 · Arizin (810063)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of Electric Cannon (12090), Cryogenic Net Gun (48405), Chaingun (48309), Shotgun (14842).

- 1 · 11269/11270 · Kill Flaregashers
- 4 · 11210/11211 · Get the Explosive Charges
- 5 · 11198/11199 · Arm the Explosive Charges
- 6 · 20401/20402 · Place Poisonous Flare - Location A
- 7 · 20403/20404 · Place Poisonous Flare - Location B
- 8 · 20405/20406 · Place Poisonous Flare - Location C

Modified flares use template 97520. Place three, recover the charge (97517) from crate 314 and use it near the generator wreck. The fuse and additional attackers are estimates. [TaRapedia](https://tabularasa.fandom.com/wiki/Flaregasher_Genocide)

### 1363 · Patches to Ashes

**Level 48** · Title 11212 · Colonel Schayes (810060)

Take the mission at the entrance. The squad must open the seal in 1365 to start the fight.

110,000 XP and 8,800 credits. Choose one of Mech Armor Legs (33104), Graviton Armor Helmet (25784), Hazmat Armor Helmet (22167), Reflective Armor Legs (36807).

- 7 · 11785/11786 · Find Patch's Lair
- 2 · 11773/11774 · Glytch in the System
- 3 · 11775/11776 · Amp it up
- 4 · 11777/11778 · Kill Switch
- 5 · 11779/11780 · Current Overload
- 1 · 11783/11784 · Delete Patch
- 8 · 20175/20176 · Destroy the 4 Firewalls Shielding the Patch Mainframe and Kill Patch!
- 9 · 20238/20239 · Bonus: Attempt 1: Take out Patch before the Timer Runs Out
- 10 · 20241/20242 · Bonus: Attempt 2: Take out Patch before the Timer Runs Out
- 11 · 20243/20244 · Bonus: Attempt 3: Take out Patch before the Timer Runs Out
- 12 · 20245/20246 · Bonus: Attempt 4: Take out Patch before the Timer Runs Out
- 13 · 20247/20248 · Bonus: Attempt 5: Take out Patch before the Timer Runs Out
- 14 · 20335/20336 · LAST CHANCE!!! - Take Out Patch!!!
- 15 · 20393/20394 · Bonus Attempts Failed: Take Out Patch
- 16 · 20395/20396 · Bonus Attempts Failed: Take Out Patch
- 17 · 20397/20398 · Bonus Attempts Failed: Take Out Patch
- 18 · 20399/20400 · Bonus Attempts Failed: Take Out Patch
- 19 · 20175/20176 · Hidden firewall timer start

Five waves precede the four firewalls. They use Brann machinery (24050) so each can be targeted separately. The timing is reconstructed. Five timed attempts lead to a final untimed attempt. All successes have the same payout because no extra amount was found. [TaRapedia](https://tabularasa.fandom.com/wiki/Patches_to_Ashes)

## Set 14 · Section Five and Omega Labs

### 1943 · The Omega Files

**Level 50** · Title 20354 · Special Agent Rudoy (810080)

Finish 1342.

130,000 XP and 10,000 credits. Choose one of Bio Armor Helmet (46378), Graviton Armor Helmet (46418), Mech Armor Helmet (46458), Stealth Armor Helmet (46498).

- 1 · 20375/20376 · Access Database #1
- 2 · 20378/20379 · Access Database #2
- 3 · 20381/20382 · Access Database #3
- 4 · 20384/20385 · Access Database #4
- 5 · 20387/20388 · Access Database #5

Read the five department terminals in any order. Packages 2464–2468 supply five different messages. [Omega Labs mission list](https://tabularasa.fandom.com/wiki/Section_5:_Omega_Labs_mission_list)

### 1946 · Ways And Means

**Level 50** · Title 20411 · Special Agent Garrett (810081)

Finish 1342.

130,000 XP and 10,000 credits. Choose one of Bio Armor Boots (46362), Graviton Armor Boots (46402), Mech Armor Boots (46442), Stealth Armor Boots (46482).

- 1 · 20416/20417 · Reboot Teleporter #1
- 2 · 20418/20419 · Reboot Teleporter #2
- 3 · 20420/20421 · Reboot Teleporter #3
- 4 · 20422/20423 · Reboot Teleporter #4
- 5 · 20424/20425 · Reboot Teleporter #5
- 6 · 21158/21159 · 50,000 CREDIT BONUS! Reboot the Holding Area Teleporter!
- 7 · 21160/21161 · 50,000 CREDIT BONUS! Reboot the Missile Silo Teleporter!

The first five reboots are required. Holding and Missile Silo each add 50,000 credits at turn-in, up to 110,000 credits total. The public waypoint system stays online. [Omega Labs mission list](https://tabularasa.fandom.com/wiki/Section_5:_Omega_Labs_mission_list)

### 1948 · The Doctor Is In

**Level 50** · Title 20438 · Special Agent Garrett (810081)

Finish 1342.

140,000 XP and 12,500 credits. Choose one of Bio Armor Legs (46386), Graviton Armor Legs (46426), Mech Armor Legs (46466), Stealth Armor Legs (46506).

- 2 · 20443/20444 · Locate Dr. Mathias Sandorf.
- 3 · 20446/20447 · Kill Mathias Sandorf!

Each player speaks to the doctor before joining the office fight. The mutant’s face and sword come from the client. His scale and four guards are reconstructed. [Omega Labs mission list](https://tabularasa.fandom.com/wiki/Section_5:_Omega_Labs_mission_list)

### 1950 · The Final Countdown

**Level 50** · Title 20455 · Radio → The Director (810082)

Finish 1948.

140,000 XP and 12,500 credits. Choose one of Bio Armor Vest (46394), Graviton Armor Vest (46434), Mech Armor Vest (46474), Stealth Armor Vest (46514).

- 1 · 20460/20461 · Reprogram the Omega Missile!
- 2 · 21145/21146 · Report to The Director in Missile Control

The call follows 1948. Only answer 1 of package 2469 has text. The override changes the existing missile from state 55 to 56. Confirm the client animation in play. [Omega Labs regions](../src/Rasa.DBL/Services/Preloader/OmegaLabsRegions.cs)
