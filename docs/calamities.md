# Calamities and Enhancements

Every battle on Talus uses these. A **natural 1** on an attack or ability roll brings a **Calamity**, and a **natural 20** brings an **Enhancement**. Either way you roll a D12 and read the line below.

A natural 1 also ends that Keeper's turn, and a natural 20 also deals maximum damage, for your Keepers and rivals alike. Bosses (Rotfang) roll no Calamities or Enhancements.

## How to edit

- Change a name (after the number in a `###` line) or its words (the line under it). Keep the number.
- The words follow the Keeper's name in the Chronicle, so start them in lowercase: "Mira **loses an action on the next turn**." They also go on the scroll that opens on screen.
- Then run `node tools/calamities_doc.mjs import` (or `check` first to preview). It writes every battle prototype and rebuilds the game data.
- What each one *does* (the numbers, how long it lasts) is in code. If you change the words to say it does something new, tell Claude so the rules change to match.

## Calamities · a natural 1

### 1 · Die Curse

the next D20 counts any 2 to 9 as a 1

### 2 · Weapon Broken

weapon damage -2 for the rest of the bout

### 3 · Twisted Ankle

Move -2 for the rest of the bout

### 4 · Tangled Gear

one ability, picked at random, rests 2 more rounds

### 5 · Winded

loses an action on the next turn

### 6 · Off Balance

falls down: the next attack on them is +2

### 7 · Shaken

main stat -1 for the bout, and -1 Life

### 8 · Butterfingers

-3 on the next attack roll

### 9 · Deep Cut

loses 3 Life

### 10 · Dropped Guard

Defense -1 for the rest of the bout

### 11 · Heavy Legs

Speed -1 for the rest of the bout

### 12 · Rock Bottom

loses 3 Life, and every stat -1 for the bout

## Enhancements · a natural 20

### 1 · Second Wind

heals 1d6+E

### 2 · Fleet Foot

Move +2 for the bout

### 3 · Keen Edge

+1 damage die for the bout

### 4 · Hardy

+2 Max Life, and heals 2

### 5 · Stone Skin

Defense +1 for the bout

### 6 · Clear Mind

both abilities are ready

### 7 · Rally

+1 to hit for the bout

### 8 · Far Sight

ranges +2 for the bout

### 9 · Surge

main stat +1 for the bout, and heals 3

### 10 · Inspired

every stat +1 for the bout

### 11 · Second Breath

+1 action this turn

### 12 · Die Blessing

the next D20 counts 11 to 19 as a 20
