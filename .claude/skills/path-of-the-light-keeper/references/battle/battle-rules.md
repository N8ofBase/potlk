# Battle rules (hex grid)

Source of truth: `prototypes/html/hex-3v3.html` (3v3 sparring, level 3) and `prototypes/html/farluck-battle.html` (the same engine with Farluck overrides). The Godot port is in `prototypes/godot/light-keeper/scripts/battle.gd` and `board.gd`.

## Grid
- Flat-top hexes in **odd-q offset** layout: odd columns sit half a hex lower.
- Convert to cube coordinates for all math:
  - `toCube(c, r)`: x = c, z = r - (c - (c & 1)) / 2, y = -x - z
  - `fromCube(x, y, z)`: c = x, r = z + (x - (x & 1)) / 2
  - Distance = max(|dx|, |dy|, |dz|) in cube space.
- Neighbors (dc, dr), by column parity:
  - even c: (+1,0) (+1,-1) (0,-1) (-1,-1) (-1,0) (0,+1)
  - odd c: (+1,+1) (+1,0) (0,-1) (-1,0) (-1,+1) (0,+1)
- Line of sight: lerp in cube space from A to B over N = distance steps, cube-round each point (nudge by +1e-6, +1e-6, -2e-6 to break ties). Any Rock on the line blocks sight.
- Drawing in the prototype: hex size HS = 30, column step 1.5·HS, row step sqrt(3)·HS·0.62 (squashed for a tabletop look).

## Terrain
| Code | Terrain | Move cost | Effect |
|---|---|---|---|
| `.` | Grass | 1 | none |
| `T` | Trees | 2 | Cover: +2 Defense against ranged attacks |
| `H` | Hill | 2 | High ground: +1 to hit when attacking a unit on lower ground |
| `C` | Dry creek | 2 | none |
| `R` | Rocks | blocked | Blocks movement and sight |
| `F` | Fence | blocked | Blocks movement, gives low cover |

## The 3v3 level-3 map (15 x 10, mirror-fair)
```
TT..R.....R..TT
T....T...T....T
...F...H...F...
...F..HHH..F...
.T....CHC....T.
......C.C......
..R...C.C...R..
.T..T..C..T..T.
....TT...TT....
R.....R.R.....R
```
Starts (col, row): team A (1,3) (0,5) (1,7); team B (13,3) (14,5) (13,7).
Farluck's "Battle at the seed shed" reuses this map: 1 Keeper vs Plague gremlins.

## Building a unit
- Stats: **Power (P), Energy (E), Speed (S), Charm (C)** = Role bonus + Lifeform bonus + 1 to the player's chosen stat.
- Lifeforms: Dimoneesh Def+1 E+1 · Leyf E+1 S+1 · Lizerus Def+1 P+1 · Melkin S+1 C+1 · Sapien P+1 C+1.
- Roles:

| Role | Life (lv1) | Life per level | Bonuses | Main stat | Weapon (range) | Focuses |
|---|---|---|---|---|---|---|
| Brawler | 40 | +4 | P+1 S+1 | P | Fists (1) | Que Bao, Fury, Bedrock |
| Champion | 33 | +5 | Def+1 P+2 E+1 | P | Blade (1) | Honor, Sacred, Oath |
| Maverick | 30 | +4 | S+1 C+2 | C | Stringbow (8) | Sharpsight, Trickster, Wayfinder |
| Soul Seer | 30 | +4 | E+2 S+1 | E | Staff spark (4) | Mender, Sound, Nature |
| Whisper | 30 | +4 | S+1 C+1, +1 dmg | S | Daggers (1) | Wind, Shadow, Blade |

- Level 3 Life = base + 2 x growth. Defense = 10 + Lifeform and Role Defense.
- Level 3 Keepers have 2 abilities (Focus slot 1 and slot 3). Cooldowns: tier-1 ability rests 1 round, tier-3 rests 2.
- Full ability text and numbers: the `F(...)` lists in hex-3v3.html, and design/02-abilities-current-N8-picks.md.

## Turn flow
1. Every round, each unit rolls **d20 + Speed** for turn order.
2. On its turn a unit gets a **free Move** (3 + Speed, minimum 1, terrain costs apply) and **2 actions**.
3. Actions: Attack with weapon, use an Ability (**only one ability per round**), lead a Combo, Move again, or **Defend** (the next hit on you does 1 less damage). Attacking twice is allowed.
4. At **0 Life** a being is inspired and gives up. Last team standing wins.

## Hitting
- Roll **d20 + stat** (the weapon uses the main stat; abilities name their stat). It must **beat** the target's Defense.
- Modifiers: flanking +2 (two allies on opposite sides of the target), Marked +2, high ground +1, cover +2 to target Defense, knocked down -2 to target Defense, plus any timed buffs and penalties.
- Weapon damage: **1d6 + main stat** (+ role damage bonus).
- **Natural 1**: miss, and roll a d12 **Calamity** for the attacker.
- **Natural 20** (or the ability's critMin, such as 18): double the dice, and roll a d12 **Enhancement**.

## Combos
- Two allies whose Focus slots match a Combo pair can team up. The partner must be within 4 hexes of the leader, and the partner skips their ability that round.
- Combo dice add no stat. The hit roll uses the leader's main stat +2 for teamwork.
- The level 1 and 3 Combos are in the `COMBOS` list in hex-3v3.html. All 45 Combos: design/05-combos.md.

## Natural 1 and natural 20 (N8, Nov 24, from the I Crit You Not app; your Keepers and rivals alike)
- A natural 1 on an attack or ability roll misses and brings a Calamity; the turn goes on (ending the turn was tried and dropped, N8, Nov 24).
- A natural 20 brings an Enhancement and maximum damage: the crit's first set of dice show their highest faces, and the crit's extra dice still roll. Abilities that crit on 18 or 19 double their dice as before.
- Bosses (Rotfang, `u.boss`) roll no Calamities or Enhancements; the natural 20 rule still applies to them.
- The Speed roll counts too (N8, Dec 3): at the start of each round, a natural 1 on a unit's Speed D20 brings a Calamity and a natural 20 an Enhancement (not for bosses). They are logged right after the round's order.

## Fear (N8, Dec 3; `fears`, `addFear` in the battle core, `Bout.AddFear` in Unity)
- Every Keeper (yours and the Rivals) has a Fear meter, 0 to 10. Gremlins, Rotfang and the red cloaks feel none.
- At 3, 6 and 9 it is -1, -2 and -3 to that Keeper's rolls ("Fear"); at 6 or more, foes are +1 to hit them ("afraid").
- It rises by 1 when a foe's natural 20 lands on them, by 1 when an ally is inspired, and by 1 when two or more foes stand next to them as a round starts ("Crowded by foes"). It eases by 1 when a foe is inspired.
- The Rivals' own ways in Farluck's fights: Rotfang's Screech +2 to every Keeper it hits with it, each red cloak hit +1, and in the caves the dark +1 every 3 rounds. Courage eases 2 and Kind Hands 1. In the caves your Keeper's Fear comes into the fight and goes back out.

## Calamities (d12 on a natural 1)
The tables blend the I Crit You Not app's effects into the D12 (Weapon Broken, a random cooldown, stats, Life), at about a third of its 100-Life numbers. The names and words to edit are in `docs/calamities.md` at the repo root.
1 Die Curse: the next D20 counts any 2 to 9 as a 1 · 2 Weapon Broken: weapon damage -2 for the rest of the bout · 3 Twisted Ankle: Move -2 for the rest of the bout · 4 Tangled Gear: one ability, picked at random, rests 2 more rounds · 5 Winded: loses an action on the next turn · 6 Off Balance: falls down: the next attack on them is +2 · 7 Shaken: main stat -1 for the bout, and -1 Life · 8 Butterfingers: -3 on the next attack roll · 9 Deep Cut: loses 3 Life · 10 Dropped Guard: Defense -1 for the rest of the bout · 11 Heavy Legs: Speed -1 for the rest of the bout · 12 Rock Bottom: loses 3 Life, and every stat -1 for the bout

## Enhancements (d12 on a crit)
1 Second Wind: heals 1d6+E · 2 Fleet Foot: Move +2 for the bout · 3 Keen Edge: +1 damage die for the bout · 4 Hardy: +2 Max Life, and heals 2 · 5 Stone Skin: Defense +1 for the bout · 6 Clear Mind: both abilities are ready · 7 Rally: +1 to hit for the bout · 8 Far Sight: ranges +2 for the bout · 9 Surge: main stat +1 for the bout, and heals 3 · 10 Inspired: every stat +1 for the bout · 11 Second Breath: +1 action this turn · 12 Die Blessing: the next D20 counts 11 to 19 as a 20

## How the Computer takes its turn (`aiTurn` in hex-3v3.html)
The CPU picks one step at a time, up to 8 steps per turn.
1. **optionsHere**: list every attack, ability and combo it could do from where it stands. Score each:
   - `evStrike` = hit chance x average damage, plus a bonus if it would bring the foe to 0, plus a bonus for hitting low-Life foes.
   - `riderVal` adds value for effects (root, knock down, -to hit, poison...). `buffVal` scores heals and buffs by how much they are needed.
2. **bestMove**: for every hex it can reach, `spotVal` = best option score there + 1.2 if in cover + 0.8 if on high ground - 0.35 x distance to the nearest foe. Ranged units and low-Life units get a penalty for standing next to foes.
3. Choose, in order:
   - use the free Move if the best spot is clearly better than where it is;
   - else do the best action if its score is above 0.6;
   - else spend an action to move;
   - else Defend.
4. The UI shows each CPU step slowly with a short log line so the player can follow (N8 asked for clearer CPU turns).

## Farluck battle overrides (`farluck-battle.html`)
- The player's Keeper is **level 1**: one ability, level-1 Life, chosen weapon, color and name (2 to 18 characters).
- **Plague gremlins**: Life 6, Defense 9, Speed 1, other stats 0, Claws (range 1), no abilities, red and black, small and quick.
- Win text: "The gremlins scatter! Their fear melts away, and they scurry off into the fields, squeaking."
- Loss text: "The Castle Comet pulls you home. Your Pack stays behind by the shed."
- The result goes back to the adventure page with `postMessage`.
