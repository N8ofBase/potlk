# Balance test 1 (Phase 1)

&#32;Phase 1 is "rules on paper": test the Hero rules with dice before anything is drawn on a map. I built a simulator that plays the rules in this doc exactly as written. It covers:

- every Lifeform with every Role
- all 90 abilities from the Recommendation column
- leveling with weaving and Empower
- personal Calamities and battle Enhancements
- Inspire
- the Farluck Farm fights

It ran about 330,000 Hero vs Hero fights at levels 1, 3, 5, 10, 15 and 20, plus 200 runs of each build through each Farluck fight. The goal is that no Role or build wins much more than half its fights (about 45% to 55%).

The code is on the test branch (tools/critquest) and is not part of the live game. It can be run again after any rule change.

## Roles: wins in Hero vs Hero fights

Each cell shows the current rules → with the proposed fixes below. 50% is perfectly even.

| Level | Brawler | Champion | Maverick | Soul Seer | Whisper |
| --- | --- | --- | --- | --- | --- |
| 1 | 48 → 43 | 60 → 59 | 45 → 41 | 51 → 52 | 47 → 55 |
| 3 | 59 → 51 | 49 → 52 | 56 → 46 | 47 → 49 | 39 → 53 |
| 5 | 64 → 59 | 34 → 43 | 73 → 53 | 35 → 45 | 43 → 49 |
| 10 | 69 → 62 | 35 → 47 | 64 → 48 | 24 → 33 | 58 → 60 |
| 15 | 63 → 54 | 28 → 44 | 71 → 51 | 35 → 47 | 53 → 55 |
| 20 | 59 → 53 | 41 → 56 | 55 → 40 | 52 → 60 | 44 → 40 |

The fixes pull the spread from 24–73% down to 33–62%. The Soul Seer around level 10 is still the weakest spot.

## What the dice showed

1. **Inspire decides most fights.** About 7 in 10 fights end with an Inspire rather than a knockout. That fits a Love-first game, but it makes Charm the strongest stat. Melkin (Speed and Charm) win 56–60% at every level, while every other Lifeform sits at 45–51%.
2. **Snare was too strong.** It never missed and always cost the foe a turn. That alone carried the Maverick to 73% at level 5.
3. **Bear Hug can lock a foe for 3 rounds**, which made the Que Bao Brawler 77% at level 3.
4. **Soul Seers and Champions fall behind from levels 5 to 15.** They have the least Life, and many of their abilities (Calm, Sanctify, Stand Firm, revives) only help a party or against Fear, which a 1-on-1 fight can't use.
5. **Shadow Whispers start very weak** (12–25% at levels 1 to 3), because Darkness and Shadow Step deal no damage.
6. **Death Knell is a coin flip that ends the fight.** At level 20, 17% of all fights were won by it.
7. **Submit and Eye of the Storm never mattered.** They trigger at a quarter Life, exactly when Inspire opens, so Inspire always comes first.
8. **Farluck Farm is too hard solo.** The well fight was won 43% of the time and Rotfang only 6%. With a party of 3, Rotfang is won 100% of the time with 80% Life to spare, so it is too easy for a party.

## Fixes (adopted by N8, 2026-11-10)

- Soul Seer: Life 30 (was 27), and +4 Life per level (was +3).
- Champion: +5 Life per level (was +4), and Defense +1 from the Role (like the arena Champion).
- Brawler: +4 Life per level (was +5).
- Snare: needs a Charm roll to spring.
- Bear Hug: lasts at most 2 rounds.
- Shadow Step and Darkness: each also deals 1d6.
- Inspire: the target number is 10 + the foe's Charm, so a charming foe is harder to win over.
- Farluck Farm:
  - Plague Gremlins have 8 Life.
  - Rotfang has 25 Life and +3 to hit when you're solo, and +15 Life for each extra Hero in the party.
  - With these, the well fight is won about 60% of the time and solo Rotfang about 40%. That's before counting soup, salves or retries from the anchor point.

## Also adopted

- Death Knell only works on a foe below half Life.
- Submit and Eye of the Storm work below half Life, so they come before Inspire.
- Sonic Slice deals 3d8+E.
- Lifeforms have no battle moves, and Help, Shove and Hide are gone.
- Greedy is renamed Collector.
- Life per level: Champion +5; Brawler, Maverick, Soul Seer and Whisper +4.

## Balance test 2 (all fixes in)

| Level | Brawler | Champion | Maverick | Soul Seer | Whisper |
| --- | --- | --- | --- | --- | --- |
| 1 | 44 | 59 | 41 | 52 | 55 |
| 3 | 50 | 51 | 46 | 50 | 52 |
| 5 | 59 | 44 | 53 | 45 | 49 |
| 10 | 59 | 45 | 46 | 42 | 58 |
| 15 | 53 | 42 | 50 | 51 | 55 |
| 20 | 56 | 59 | 43 | 50 | 42 |

- **Lifeforms:** they now all land between 47% and 53%. Quick Tune's reroll was a big part of the Melkin lead, so taking out the Lifeform moves evened them out with no change to Charm.
- **Farluck Farm:** the well fight is won 65% of the time solo, solo Rotfang about 40%, and a party of 3 every time.
- **Death Knell:** it now decides 9% of level 20 fights, down from 17%.

**Still worth a look later:**

- **Level 1 Maverick (41%):** the stringbow's reach will help on the hex map.
- **Champions from level 5 to 15 (42–45%):** their party shields and heals will count once allies are in the fight.
- **Inspire:** it still ends most fights. That is the Love-first heart of the game, so I left it alone.

## What the dice can't test yet

- Range, movement, flanking and cover on the hex map. These will help Mavericks and Soul Seers who keep their distance.
- Features, Combos, items and companions.
- Party abilities that heal or shield others.

Those come with the hex-map prototype, which is the next step once you're happy with these numbers.
