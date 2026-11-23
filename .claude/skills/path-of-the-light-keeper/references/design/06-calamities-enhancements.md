# Calamities and Enhancements on Talus

> The tables the game plays right now (names and words) are in `docs/calamities.md` at the repo root; edit them there and run `node tools/calamities_doc.mjs import`. This page is the wider design (zones, Die Death, Zone Boons) and an earlier draft of the personal tables.

On Talus, natural 1s and natural 20s both matter. The arena keeps its own D20 tables.

- **Zone Calamity:** at the start of each battle round (or once per Event outside battle), roll a D20 for the zone. On a 1 to 3, the whole party suffers that zone's hazard (roll a D6 on the zone's table). As the Fear meter rises, the range grows to 1 to 5.
- **Personal Calamity:** a natural 1 on any roll triggers one for that Hero only. Roll a D12 on the Personal Calamities table below. A 12 sends you to the zone's own personal table.
- **Battle Enhancement:** a natural 20 in battle gives you a D12 Enhancement that lasts until the battle ends.
- **Zone Boon:** a natural 20 on a Challenge or Event outside battle gives you a D6 Zone Boon. It lasts until you leave the zone or are knocked out. It is rarer and longer-lasting, so it feels special.
- **Die Curse and Die Death,** from your Bible, are in every zone. Die Curse is personal: your next D20 counts any 2 to 9 as a 1. Die Death hits the party: everyone's next D20 counts any 2 to 9 as a 1.

## Personal Calamities (natural 1, any zone)

Most of these last only a turn or two, so a bad roll stings without ruining the fight.

| D12 | Calamity | Effect |
| --- | --- | --- |
| 1 | Die Curse | Your next D20 counts any 2 to 9 as a 1 |
| 2 | Butterfingers | You drop your weapon in your hex; picking it up costs a Move |
| 3 | Twisted Ankle | Move -2 for the rest of the battle (an Herbal Poultice fixes it) |
| 4 | Shaken | -2 Charm for the rest of the battle, so Inspire is harder |
| 5 | Winded | Lose your next action |
| 6 | Off Balance | You fall prone; standing up costs a Move, and foes get +2 to hit you until you do |
| 7 | Tangled Gear | One random ability goes on cooldown for 2 rounds |
| 8 | Wild Swing | Your attack misses and breaks the cover you were hiding behind |
| 9 | Fear Whisper | The zone's Fear meter rises by 1 |
| 10 | Spilled Pack | You lose one random consumable item |
| 11 | Exposed | You lose your cover, and the next attack on you gets +2 |
| 12 | Zone trouble | Roll on this zone's personal table |

## Battle Enhancements (natural 20 in battle)

Each lasts until the battle ends unless it says otherwise.

| D12 | Enhancement | Effect |
| --- | --- | --- |
| 1 | Second Wind | Heal 1d6 + Energy right away |
| 2 | Fleet Foot | Move +2 |
| 3 | Keen Edge | Your attacks roll 1 extra damage die |
| 4 | Steady Heart | +2 Charm, so Inspire and Cleanse are easier |
| 5 | Stone Skin | Defense +1 |
| 6 | Clear Mind | All your cooldowns clear now |
| 7 | Rally | Allies within 2 hexes get +1 to hit |
| 8 | Far Sight | Your ranges grow by 2 hexes |
| 9 | Lucky Star | One free reroll this battle |
| 10 | Light Step | Zone hazards and rough ground don't affect you |
| 11 | Second Breath | Once this battle, take an extra action on your turn |
| 12 | Die Blessing | Your next D20 counts any 11 to 19 as a 20 |

## Zone Boons (natural 20 outside battle)

Each zone has its own D6 Boon table, listed with that zone below.

## Zone 1: Farluck Farm and the Wilted Wood

Dry creek, failing crops, plague gremlins.

| D6 | Party hazard | Zone personal trouble (a 12 on the D12) |
| --- | --- | --- |
| 1 | Dust Devil: the party is -1 to hit this round | Tripped in a furrow: lose your next Move |
| 2 | Ooze Rain: gremlins in the trees spit; each Hero not in cover takes 1d4 | Bucket on the head: -2 to hit on your next turn |
| 3 | Dry Spell: no healing this round | Gremlin bite: 1d6 and Plagued (lose 1 Life a round until cured with a Snarp Root salve) |
| 4 | Thorny Brush: everyone's movement is -1 | Stuck in creek mud: you can't move next turn |
| 5 | Rotting Stench: party -1 Charm, so Inspire is harder | Snagged in roots: your weapon is Broken until next round |
| 6 | Die Death | Die Curse |

| D6 | Zone 1 Boon (lasts until you leave the zone) |
| --- | --- |
| 1 | Cecil's Blessing: soup and salves heal 2 more |
| 2 | Cool Breeze: Dust Devil and Dry Spell don't affect you |
| 3 | Creek Song: the Zone Calamity range shrinks by 1 for your party |
| 4 | Gremlin Scent: Spitters in the trees can't surprise you |
| 5 | Good Harvest: find a charbean or Jeewa fruit after every fight |
| 6 | Brave Heart: +1 Charm to Inspire and Cleanse |

## Other zones (first ideas)

| Zone | Party hazard examples | Personal Calamity examples |
| --- | --- | --- |
| Glowvine Caves | Grabbing vines: one random Hero is held 1 round; Darkness: everyone -2 to hit beyond 2 hexes | Wrapped by Glowvine; slip on wet stone and slide 2 hexes |
| Yelena and Riverwood | Falling branches: 1d6 to anyone under the canopy; Fear whispers from the sealed vault: party -1 Charm | Lost on the branch paths, skip a Move; arrow caught in leaves, Weapon Broken |
| Umatu coast | Rogue wave: everyone pushed 1 hex inland; Salt spray: -1 to hit at range | Swept off your feet; sea-crab pinch |
| Sartina cliffs | Rockslide: 1d6 to Heroes on the cliff edge; Hot spring steam: everyone hidden 1 round, friend and foe alike | Lose your footing on a ledge; burned by steam |
| Rork and the Talon of Talus | Blizzard: movement halved; Thin air: no Dash | Frostbitten fingers, -1 Speed; avalanche of snow on your head |
| Scorched lands | Ash fall: everyone -2 to hit at range; Lava crack opens under one random hex | Singed, lose 1d6; boots melt, -1 move until you rest |
| Turantia plateau | Fear Wave (as in the Starvos battle): each Hero rolls D20 + Charm above 5, or takes 1d6 and loses their turn | Shaken by visions, skip your next ability |
