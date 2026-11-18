# Castle minigames: a ladder from beginner to advanced (approved by N8, Nov 17)

N8, Nov 17: "Need to rethink and complicate the farming game. Need to not have a stream at first. That is an advanced option.
Think like Farmville plots. Salvage is good, but need advanced versions of that too. Love the kitchen and want to make that
harder as well. Current state of kitchen and salvage are great beginner mini games."

The idea: each room has **levels**. You upgrade a room with materials (like building it), and each level adds a harder
version of its game with better rewards. Level 1 of the Scrap Yard and the Kitchen is the game as it is today.

## Farm (Faux): Farmville plots

**Level 1: Dry plots (the start).** There is no stream.
- **Plots:** 4 plots of hard ground. Each plot goes **Plow → Plant → Water → Grow → Harvest**.
- **Plow:** tap a plot to clear the weeds and stones. The rubble sometimes gives 1 Stone.
- **Water:** carry water from the Courtyard well, 3 buckets a day. A plot left dry that night doesn't grow, but it never dies from thirst.
- **Wilting:** when a crop is ready, harvest it within 2 nights or it wilts. A wilted plot gives 1 seed back and must be plowed again (Farmville's withering, but kinder).
- **Crops:**
  - Quick crops (1 night) give 2.
  - Slow crops (2 to 3 nights) give 4 to 6, plus a chance of an extra seed.

**Level 2: More land and compost.**
- **More plots:** +4 plots (you buy the land with Wood and Stone, like Farmville expansions).
- **Compost bin:** turn scraps and wilted crops into Compost. A composted plot grows 1 night faster or gives +2 at harvest.
- **Crop mastery:** harvest a crop 5 times to earn a star on it, worth +1 at every harvest.

**Level 3: The stream (the advanced option).**
- **The channel:** Shnee and Faux dig a channel from the comet's ice spring. It costs Stone, Wood and Tar Oil, and Cecil teaches how after Farluck Farm.
- **Free water:** plots along the stream water themselves.
- **Rare crops:** water crops like Shalilly and Lacklace grow only by the stream.

**Level 4: Greenhouse and pests.**
- **Greenhouse:** 2 glass plots for rare-tier crops, where nothing wilts.
- **Pests:** red-and-black plague gremlin pests sometimes nibble a plot. Tap them away before you rest, or that plot loses half its harvest.
- **Scarecrow:** keeps the pests off one row.

## Scrap Yard (Shnee): Salvage

**A dig goes down (N8, Nov 17).** One dig is a descent through layers. Each layer is a board with hot and cold hints.
- **Going down:** after 2 to 3 finds on a layer, you climb down to the next layer, where the loot is rarer.
- **Digs:** you get a pool of digs for the whole descent, and each find gives a few back.
- **Ending:** the dig ends when the digs run out. You keep everything you found, so a run is never a loss.
- **Leveling up:** each Scrap Yard level adds digs to the pool and lets you go one layer deeper.

| Layer | Board | Finds to go down | What's down there |
|---|---|---|---|
| 1 Rubble | 7×5 | 2 | Stone, Wood, Tar Oil, Castle seeds (today's loot) |
| 2 Old cellars | 7×5 | 2 | Bone, Skin, ores and seeds of regions you've found, a Crit Shard now and then |
| 3 Fallen halls | 8×6, boulders take 2 digs | 3 | Rarer ores, salvage set pieces, Lyr Dust |
| 4 The old vaults | 9×7, boulders and cracked patches that cave in and cost a dig | 3 | Set pieces, Blueprints, Recipe pages, Crit Shards |
| 5+ Deeper | bigger and rockier | 3 | The rarest things, unlocked as the story goes on |

**On every layer:**
- **Stars and hints:** the finds that take you down are buried stars. The hot and cold hints point to the nearest star.
- **The Cache:** each layer also hides one Cache (bonus materials) that the hints never point to. You find it by luck, or with the Lantern. It doesn't count toward going down.
- **Boulders** (layer 3 and down) take 2 digs. **Cracked patches** (layer 4 and down) can cave in and cost a dig. You can see the cracks, so you can avoid them.

**Tools:** you choose one before each dig:
- **Pick:** breaks a boulder in 1 dig.
- **Dowsing Rod:** once a layer, says which row the nearest star is in.
- **Lantern:** once a layer, shows hot and cold for a 3×3 area, and the Cache too.

**Salvage sets:** find all 3 pieces of a broken old thing to restore it, for example an old Gear, a Blueprint, or a Recipe page. Each set is a real reward, such as a plan for a new room upgrade.

**Scrap Yard levels:**

| Level | Deepest layer | Digs | New |
|---|---|---|---|
| 1 | 1 | 6 (7 if Shnee is warm) | today's game: one star, then done |
| 2 | 2 | 8 | the descent, and the Cache |
| 3 | 3 | 10 | boulders, the Pick, salvage sets |
| 4 | 4 | 12 | cracked patches, the Dowsing Rod and the Lantern |
| 5+ | deeper | +2 a level | opened by the story |

**Built (Nov 17).** In castle-comet.html `digDown` and Unity `DigDown`. Level 2 costs 4 Stone and 3 Wood. Level 3 costs 6 Stone, 4 Wood and 2 Tar Oil, and needs Hinon found (the old vault keys). Level 4 costs 8 Stone, 5 Wood and 3 Tar Oil, and needs Umatu found (my guess for the vault key; change it if you like). Each star gives back 2 digs and the Cache 1. Salvage sets: Old Gear (5 Icosa Coins), Old Lantern (2 Crit Shards), Old Map (3 Tar Oil, 3 Stone, 3 Wood), as placeholder rewards.

The digs are a starting guess; each find gives back 2 digs. A beginner never meets the descent until the first upgrade.

## Kitchen (Bruxanna): harder dishes

**Level 1: One pot (today's game, now 30 seconds; N8 Nov 17).** One heat band, Stir calls. The simple recipes stay here. Done in the prototype and Unity: stir points scale by 15 ÷ seconds, so the longer cook doesn't make a good dish easier.

**Longer cooks for harder dishes:** level 2 recipes take 45 seconds, and level 3 two-pot stews take 60.

**Level 2: Stages.** Better recipes have 2 to 3 steps:
- **Chop:** tap in time as each ingredient slides past the knife.
- **Simmer:** today's heat game, but the green band **drifts** and narrows near the end.
- **Season:** Bruxanna calls out the spices in order. Tap them back in the same order (a memory game).

**Level 3: Two pots.** A second hearth: keep two heat bars in their bands at once (Bellows A and B), and some stews need both. Burnt food is lost, so hard dishes are a real risk.

**Built (Nov 17).** In castle-comet.html `cook` (COOK_LEVELS) and Unity `CookGame`. Each recipe has a Kitchen level: porridge and soup are level 1, the tart and cooler level 2, and the stew level 3.
- **Level 2:** 6 ingredients to chop, a 30-second simmer with a narrowing band, and 4 spices.
- **Level 3:** chop, then two pots for 45 seconds (F and J), then 5 spices.
- **Scoring:** chopping adds half your hits, minus up to 3 for wrong taps. Each spice in order adds 1, and a wrong one takes 1 off.
- **Thresholds:** each quality needs 3 more at level 2 and 6 more at level 3. A burnt dish is lost.
- **Upgrades:** level 2 costs 4 Stone, 4 Wood and 1 Tar Oil. Level 3 costs 6 Stone, 4 Wood and 3 Tar Oil, plus the recipe book from Umatu.
- **Note:** a careful player gets Delicious often; tune the thresholds after playtesting.

**Quality:** every dish comes out Plain, Good or Perfect. Perfect makes the effect stronger: more Life, or a longer buff.

## The other rooms: minigame options (pick one per room, or mix)

Each room gets the same ladder: a gentle level 1, then harder levels as you upgrade it. **★ = the pick (N8 approved the starred picks, Nov 17).** Ideas already in the design overview (Tata's brews and stage show, Sloan's symbols and breath, the Trades' timing, mixing and matching games) are used where they fit.

### Training Ground (Treywind)
It opens after the Creek Caves (mission 2), when Treywind wakes on the Comet. Treywind teaches your level 3 ability there, and it opens the 3v3 practice battle.
- **★ A. Drills.** Short hex puzzles: "reach the dummy in 2 moves and hit it", "heal both allies this turn", "use cover to stay out of range".
  - Each drill teaches one rule of battle and gives a star rating (fewest actions).
  - Level 2 adds drills with your own abilities; level 3 adds a Dummy Gauntlet (5 dummies, 3 rounds).
  - Rewards: Icosa Coins, and later, the way to **Empower** an ability (from the design overview).
- **B. Target practice.** Dummies pop up on a hex field. Click each one that's in range of your weapon before it ducks. It's fast and arcade-y, and teaches range.
- **C. Sparring ladder.** Today's 3v3 against a ladder of rival teams that gets harder (more Rivals, better gear). It's the simplest to build, since the battle already exists.

### Forge (Georgia): the Trades
Each Trade is a short game, and how well you do sets the gear's quality (Plain, Good, Perfect) like the Kitchen.
- **★ A. One game per Trade:**
  - **Metal Melting (timing):** pump the bellows to keep the furnace in the band, then pour while a marker swings through the mold.
  - **Stone Shaper (matching):** tap the chisel marks in the order they glow (a Simon-style memory game, longer each level).
  - **Wood Weaving (path):** weave strips over and under by tapping the gaps as a shuttle slides across.
  - **Bone Bender (pressure):** hold to bend, and release in the green before it cracks (like the bellows, but one shot).
  - **Skin Stretcher (stretch):** drag the corners out evenly without tearing. Better work makes a bigger Pack.
  - Level 1 has one step; higher levels chain 2 to 3 Trades for one piece (melt, then shape, then weave a grip).
- **B. One anvil game for everything:** hammer in rhythm as the hot metal cools, with faster beats for rarer ore. It's simpler, but every item feels the same.

### Tavern (Tata)
- **★ A. Brew rush** (from the design overview's under-20-seconds brews). Customers walk up with an order (a drink icon). Tap the right taps and mix in order before their patience runs out.
  - Level 1: one customer at a time, 2-step drinks, 20 seconds.
  - Level 2: a queue of 3 and 3-step drinks; level 3: a full night rush with regulars who tip more.
  - Pays Icosa Coins.
- **B. Stage show (rhythm).** Play a tune on a lute or drum as notes slide to a line, and the crowd's cheer sets your coins. You can sing your Style: Silly gets laughs, Smug gets swagger. Harder songs come with each level.
- **★ Both:** the Tavern has room for both (brews by day, a show at night). They could unlock one after the other.

### Barracks Boutique (Bruxanna)
**Just decorating (N8, Nov 17).** No minigame. Buy Crit Dice styles, furniture and banners with Icosa Coins, and place the decorations around the Comet's rooms. Each Boutique level stocks more to buy.

### Mystic (Meya): enchanting and the Elixerist
- **★ A. Elixer mixing (puzzle).** Pour colored liquids between flasks to hit the recipe's color and amount (a water-sort puzzle). Harder levels add more flasks and mixes that bubble over. It makes potions for the Ready slots.
- **B. Rune tracing for enchants.** Trace a glowing rune on the gear in one stroke without lifting. Clean lines make stronger enchants, and harder runes come with each level.
- **C. Lift a curse.** A sliding-tile puzzle that rebuilds a cracked sigil. It's rarer, for cursed items found on Talus.
- **My pick for the full room:** A for potions, B for enchants (Meya has two jobs, so two small games).

### Spiritual Room (Sloan)
This one is calm, never timed hard.
- **★ A. Breath and symbols** (from the design overview). A circle grows and shrinks, and you breathe with it (hold to breathe in, let go to breathe out). Then trace an Icosa healing symbol. Smooth breathing and a clean trace give the bonus.
  - Level 1: a 3-breath circle and a simple symbol.
  - Higher levels: longer breaths and the more complex Icosa shapes.
  - Rewards: healing between quests and Inspiration.
- **B. Incense.** Choose 3 incense scents to burn, each with a small boost (+1 Charm, faster healing, a luckier Scrap Yard dig) that lasts 20 hours on Talus. Not a skill game, just a choice with a timer.
- **★ Both:** A heals you and B gives boosts.

### Later rooms (from the 20 Corridors, not built yet)
- **Stables:** groom and feed Lazerith and Rocsprey (a care game, like the Farm for animals). Bond levels make travel faster.
- **Observatory:** connect the stars to find which event comes next on Talus. It works as a dot-to-dot puzzle.
- **Library:** sort found pages into the right book (a matching game) to unlock lore and bestiary entries.

## Unlocks
- **Upgrades:** each room upgrade costs materials, and the costs rise with the region tiers.
- **Levels 3 and up:** these also need something learned on Talus:
  - Cecil's stream lesson after Farluck Farm (Farm level 3).
  - Old vault keys from Hinon (Scrap Yard level 3).
  - A recipe book from Umatu (Kitchen level 3).
