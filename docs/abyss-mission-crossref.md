# Torden Abyss mission cross-reference

These 31 missions run on map 2028 in the Battlefield (Abyss) category, client ID 10000022.
The [playtest sheet](abyss-playtest.md) gives the routes, known gaps and client checks.

Client 1.16.5.0 supplies the title and objective text identifiers. Each objective below gives
the objective number followed by its title and body IDs. Hidden objectives are server bookkeeping.
The World database records these sources in `mission_evidence` under revision `abyss_1_16_5`.

| Evidence | Confidence | Use |
| --- | ---: | --- |
| Client tables | 1.0 | Mission text, item classes, conversations and counters |
| Mission records and patch notes | 0.5 | Quest chains, characters and reported rewards |
| Reconstruction (ESTIMATE) | 0.3 | Exact positions, equipment variants, unsourced levels, payouts, rates and timing |

Levels and payouts below are the server values. Reward options use item template IDs with stack
sizes where applicable. A linked record may support only part of the implementation. All five
set 7 reward packages are estimates.

## Set 1 · Icarus Post and the Abyssal Shelf

### 1332 · On The Edge

**Level 44** · Title 10912 · Lieutenant Walters (810001) → General Perry (510052)

No mission prerequisite.

55,000 XP and 4,400 credits. Choose one of 2 × 45068, 2 × 118900, 4 × 111020, 4 × 45448.

- 1 · 11131/11132 · Report to General Perry

Perry moved upstairs to High Command in set 3. [TaRapedia](https://tabularasa.fandom.com/wiki/On_The_Edge)

### 1436 · Stingers

**Level 44** · Title 12537 · Xenobiologist Stanzler (510061)

No mission prerequisite.

100,000 XP and 6,600 credits. Choose one of 36957, 21719, 29267, 33858.

- 1 · 12564/12565 · Collect 6 Stingers

The 2008 patch removed the prerequisite. The XP and 75% drop rate are estimates. [TaRapedia](https://tabularasa.fandom.com/wiki/Stingers)

### 1439 · The Scorpion King

**Level 45** · Title 12574 · Xenobiologist Stanzler (510061)

Finish 1436.

110,000 XP and 6,600 credits. Choose one of 19435, 33362, 24235, 39489.

- 1 · 12579/12580 · Acquire an Egg Sac.
- 2 · 12611/12612 · Return to Stanzler.

Ellatha places the boss in the area. The tunnel position and payout are estimates. [Ellatha boss record](http://www.ellatha.com/tr/bossnpcview.asp)

### 1915 · Archaeologicus Interruptus

**Level 45** · Title 19930 · Professor Whitney (510057)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of 19951, 33878, 24752, 40005.

- 1 · 20065/20066 · Kill Mustang Sally

Whitney moved outside the hospital tent in set 4. [TaRapedia](https://tabularasa.fandom.com/wiki/Archaeologicus_Interruptus)

## Set 2 · Icarus Post to Penumbra

### 1420 · Robocrusty

**Level 44** · Title 12268 · Private Heard (510056) → The Director (510060)

No mission prerequisite.

110,000 XP and 8,800 credits. Choose one of 12131, 11923, 12137, 12017.

- 2 · 12334/12335 · Tell Heard you're ready to go.
- 1 · 12307/12308 · Escort Robo to Penumbra

The ready check starts the escort. Robo’s first step and route are reconstructed. [TaRapedia](https://tabularasa.fandom.com/wiki/Robocrusty)

### 1319 · The Belly Of The Beast

**Level 44** · Title 10697 · The Director (510060) → Penumbra Administrator Alexander (810006)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of 39489, 24235, 19435, 33362.

- 3 · 12276/12277 · Speak to Administrator Alexander

The client uses objective 3. No clearance or Robo prerequisite is enforced. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Belly_Of_The_Beast)

### 1333 · The Human Factor

**Level 44** · Title 10917 · Penumbra Administrator Alexander (810006)

Finish 1319.

110,000 XP and 6,500 credits. Choose one of 12149, 12141, 12131, 1134.

- 1 · 12398/12399 · Bug High Command.
- 2 · 12402/12403 · Bug CID Headquarters.
- 3 · 12405/12406 · Bug Charon Command Tent.
- 4 · 12408/12409 · Bug Icarus Outpost.

The assignment gives software 110883 for four personal workstations. The Charon workstation stands beside the public computer. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Human_Factor)

### 1432 · Section Two

**Level 44** · Title 12487 · Penumbra Administrator Alexander (810006) → Penumbra Administrator Pearce (810007)

Finish 1333.

55,000 XP and 1,980 credits. Choose one of 3 × 45064, 2 × 45065, 3 × 111039, 3 × 111029.

- 1 · 12502/12503 · Speak to The Director.
- 2 · 17182/17183 · Report to Administrator Pearce.

The Director’s conversation opens the report to Pearce. [TaRapedia](https://tabularasa.fandom.com/wiki/Section_Two)

## Set 3 · Penumbra Section Two

### 1334 · Enemy Of The State

**Level 45** · Title 10922 · Penumbra Administrator Pearce (810007)

Finish 1432.

110,000 XP and 6,600 credits. Choose one of 39747, 33620, 24623, 19822.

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

110,000 XP and 6,600 credits. Choose one of 11973, 11993, 12125, 12059.

- 2 · 12439/12440 · Answer Perry's questions.
- 6 · 12454/12455 · File your report with Perry.
- 7 · 12457/12458 · Talk to General Perry.
- 8 · 12459/12460 · Hidden choice outcome

Accepting can fail an active 1333. Hidden objective 8 records the outcome of the answer. [TaRapedia](https://tabularasa.fandom.com/wiki/Double_Agent)

### 1515 · Section Three

**Level 45** · Title 13499 · Penumbra Administrator Pearce (810007) → Penumbra Agent Crawford (510055)

Finish 1334.

55,000 XP and 1,980 credits. Choose one of 47600, 6 × 45063, 3 × 111019, 3 × 45447.

- 1 · 13504/13505 · Speak to The Director.
- 2 · 17179/17180 · Report to Agent Crawford.

Crawford stands inside Section Three, clear of the pad. [TaRapedia](https://tabularasa.fandom.com/wiki/Section_Three)

## Set 4 · Penumbra Sections Three and Four

### 1524 · The Goggles That Do Nothing

**Level 45** · Title 13596 · Penumbra Agent Crawford (510055) → Larai Zupa Monlo (510054)

Finish 1515 and reach level 43.

110,000 XP and 6,600 credits. Choose one of 110809, 110811, 50385.

- 1 · 13626/13627 · Locate Zupa Monlo

The mission issues goggles 111148 and Monlo takes them during the conversation. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Goggles_That_Do_Nothing)

### 1337 · Viral Marketing

**Level 45** · Title 10937 · Larai Zupa Monlo (510054) → Penumbra Agent Crawford (510055)

Finish 1524.

110,000 XP and 6,600 credits. Choose one of 33491, 19564, 24494, 39618.

- 1 · 13674/13675 · Deliver the data to Crawford.

Monlo gives research sample 111150 to take back to Crawford. [TaRapedia](https://tabularasa.fandom.com/wiki/Viral_Marketing)

### 1517 · The General Will See You Now

**Level 45** · Title 13531 · Sergeant Hayes (810009) → General Perry (510052)

Finish 1337.

55,000 XP and 1,980 credits. Choose one of 111233, 3 × 45064, 3 × 111049, 3 × 111039.

- 1 · 13541/13542 · Report to General Perry.

Perry’s response depends on earlier answers. The reconstruction treats 1,980 as credits. [TaRapedia](https://tabularasa.fandom.com/wiki/The_General_Will_See_You_Now)

### 1530 · Section Four

**Level 45** · Title 13677 · Penumbra Agent Crawford (510055) → Penumbra Agent Earhardt (810010)

Finish 1337.

60,000 XP and 2,025 credits. Choose one of 3 × 45448, 3 × 111050, 111234, 3 × 45067.

- 1 · 13682/13683 · Report to Earhardt.

Earhardt gives the three jobs required to reach Section Five. [TaRapedia](https://tabularasa.fandom.com/wiki/Section_Four)

### 1916 · Case In Point

**Level 45** · Title 19935 · Lieutenant Walters (810001) → The Director (510060)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of 119094, 12039, 11967, 12099.

- 1 · 20067/20068 · Recover Agent Trent's Briefcase

Recover the briefcase from Trent and deliver it to The Director. [TaRapedia](https://tabularasa.fandom.com/wiki/Case_In_Point)

## Set 5 · Dybukkar Cavern

### 1509 · Giants Of The Abyss

**Level 45** · Title 13469 · Penumbra Agent Earhardt (810010)

Finish 1530.

120,000 XP and 6,750 credits. Choose one of 12129, 12057, 12013, 11957.

- 1 · 13706/13707 · Acquire 3 Juggernaut CPUs.

The client objective supplies the reduced count of three CPUs. [TaRapedia](https://tabularasa.fandom.com/wiki/Giants_Of_The_Abyss)

### 1510 · Pathogen

**Level 45** · Title 13474 · Penumbra Agent Earhardt (810010)

Finish 1530.

120,000 XP and 6,750 credits. Choose one of 12135, 12023, 11987, 12125.

- 1 · 13747/13748 · Acquire 12 Amoeboid Pseudopods

Only the larger Amoeboids supply the mission item. [TaRapedia](https://tabularasa.fandom.com/wiki/Pathogen)

### 1514 · Hyper Links

**Level 45** · Title 13494 · Penumbra Agent Earhardt (810010)

Finish 1530.

130,000 XP and 6,900 credits. Choose one of 18288, 12117, 11977, 12077.

- 1 · 13802/13803 · Get 15 Linker Brainstems.

The north shelf replaces the pool in the lava. The server keeps this group close to its spawn. [TaRapedia](https://tabularasa.fandom.com/wiki/Hyper_Links)

### 1342 · Crisis In Section Five

**Level 45** · Title 10962 · Penumbra Agent Earhardt (810010) → Penumbra Researcher Ackroyd (810012)

Finish 1509, 1510, 1514.

65,000 XP and 4,600 credits. Choose one of 2 × 45068, 2 × 118816, 4 × 111040, 4 × 111030.

- 1 · 13830/13831 · Report to The Director!
- 4 · 13889/13890 · Report to Ackroyd

Objective 4 is the report to Ackroyd. The client skips 2 and 3. [TaRapedia](https://tabularasa.fandom.com/wiki/Crisis_In_Section_Five)

## Set 6 · Penumbra Section Five

### 1338 · Product Recall

**Level 46** · Title 10942 · Penumbra Researcher Ackroyd (810012)

Finish 1342.

130,000 XP and 6,900 credits. Choose one of 33749, 24364, 39876, 19693.

- 1 · 13892/13893 · Get 20 Thraxus Machina Chips

Only Section Five’s Berserk Machina drop the chips. The personal drop rate is an estimate. [TaRapedia](https://tabularasa.fandom.com/wiki/Product_Recall)

### 1508 · Prototype

**Level 46** · Title 13464 · Penumbra Researcher Ackroyd (810012)

Finish 1338.

140,000 XP and 6,900 credits. Choose one of 11933, 12041, 12087, 12063.

- 1 · 13957/13958 · Kill the prototype Machina.

The Super Soldier in the large north room is the only qualifying kill. [TaRapedia](https://tabularasa.fandom.com/wiki/Prototype)

### 1344 · Chambers Of Horror

**Level 46** · Title 10972 · Penumbra Researcher Chambers (810016)

Finish 1342.

130,000 XP and 6,900 credits. Choose one of 12045, 11997, 11917, 122801.

- 1 · 13884/13885 · Destroy 20 Machina Chambers

The client counter requires twenty. Four extra tanks leave a choice of rooms. [TaRapedia](https://tabularasa.fandom.com/wiki/Chambers_Of_Horror)

### 1507 · The Penumbra Strain

**Level 46** · Title 13459 · Penumbra Researcher Chambers (810016)

Finish 1344.

130,000 XP and 6,900 credits. Choose one of 12007, 11927, 12035, 12093.

- 1 · 14121/14122 · Get Davies' Virus Sample
- 2 · 14123/14124 · Get Foley's Virus Sample
- 3 · 14125/14126 · Get Markham's Virus Sample.

Each of the three named bodies supplies its own sample. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Penumbra_Strain)

### 1345 · The Abyss Looks Into You

**Level 46** · Title 10977 · The Director (510060) → General Perry (510052)

Finish 1508, 1507.

130,000 XP and 6,900 credits. Choose one of 12051, 12053, 11913, 12083.

- 1 · 13959/13960 · Deliver the falsified report.
- 2 · 16236/16237 · Get Perry's Response.

The loyalty flags select the reply. The corresponding titles are unavailable. [TaRapedia](https://tabularasa.fandom.com/wiki/The_Abyss_Looks_Into_You)

## Set 7 · Tantalus, Charon and the Styx

### 1546 · Manta Claws

**Level 45** · Title 13995 · Labbna Trader Joss (510053)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of 19435, 24235, 33362, 39489.

- 1 · 14016/14017 · Collect 10 Hardened Manta Beam Barbs.

The native item is 111196, class 26460. The 75% roll is independent of 1930. [Tantalus Base mission list](https://tabularasa.fandom.com/wiki/Tantalus_Base_mission_list)

### 1930 · Card Shark

**Level 45** · Title 20111 · Agent Maxwell (510050)

No mission prerequisite.

55,000 XP and 4,400 credits. Choose one of 45068, 45448, 111020, 118900.

- 1 · 20118/20119 · Find Agent Maxwell's ID Card

The named card is 121896, class 29092. Its 50% roll is independent of 1546. [Tantalus Base mission list](https://tabularasa.fandom.com/wiki/Tantalus_Base_mission_list)

### 1477 · Crossing Guard

**Level 45** · Title 13156 · Sergeant Carr (810024)

No mission prerequisite.

120,000 XP and 6,750 credits. Choose one of 12135, 12023, 11987, 12125.

- 1 · 13161/13162 · Hold your position against the attack!
- 2 · 13161/13162 · Hidden arrival trigger

The client fixes the duration at three minutes. Server objective 2 starts it at the tunnel. The turret and wave pattern are estimates. [Patch notes, 26 February 2008](https://tabularasa.fandom.com/wiki/Updates/2008-02-26)

### 1506 · Styx And Stones

**Level 45** · Title 13442 · Science Officer Bester (810025)

No mission prerequisite.

110,000 XP and 6,600 credits. Choose one of 19822, 24623, 33620, 39747.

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

130,000 XP and 6,900 credits. Choose one of 33749, 24364, 39876, 19693.

- 1 · 12995/12996 · Locate Granger's Squad!
- 2 · 12997/12998 · Rescue Granger!
- 3 · 12997/12998 · Hidden patrol tally

Server objective 3 counts the three attacking Machina. Package 1749 opens Granger’s rescue dialogue. The chip handoff is in dialogue. [Patch notes, 26 February 2008](https://tabularasa.fandom.com/wiki/Updates/2008-02-26)
