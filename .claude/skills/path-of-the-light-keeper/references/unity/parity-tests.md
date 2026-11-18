# Parity tests: proving the C# matches the prototypes

The prototypes are the rules. A port that "looks right" but rounds or rolls differently quietly changes the game,
so the core is checked against numbers recorded from the JavaScript itself.

## Fixtures
`node tools/make_parity_fixtures.mjs prototypes/html/hex-3v3.html Assets/_Project/Core.Tests/Fixtures` writes:
- `hex.json`: the 15x10 map, `toCube` for every hex, `neighbors` for every hex, 4,470 pairs with `dist`, `line`
  and `sight` (`{ok, cover}`), and Dijkstra reach costs from the six start hexes at Move budgets 3 to 6.
- `rng.json`: from the balance sim's RNG (mulberry32, seed 20261110): the first 100 d20 rolls, the first 20 raw values,
  70 rolls over d4 to d100, and 25 dice-list sums (each list from a fresh stream with the same seed).
The script reads the hex code out of the HTML by its section markers, so rerun it whenever the prototype changes.

## What each test checks
1. **HexGrid**: every `toCube`, `neighbors`, `dist`, `line`, `sight` and reach entry in hex.json.
2. **Dice**: `Mulberry32Dice(20261110)` reproduces rng.json, and `D20` follows the prototype's d20(), strike() and doTalk()
   (an attack must beat Defense, a check must meet the DC, Lucky then Curse then Bless).
3. **Battle rules**: `tools/make_battle_fixtures.mjs` runs hex-3v3.html's own combat code in Node (DOM and timing stubbed,
   Math.random swapped for mulberry32) and plays 100 bouts with a fixed policy. `BattleParityTests` plays the same bouts
   with `Bout` and must write the same log lines, winners, rounds, Life and spots. It also checks `buildUnit` for all
   1,200 builds. The rules data (`Data/Rules/rules.json`) is read out of the prototype by `tools/make_rules_data.mjs`.
4. **CPU AI**: the same script also writes `cpu.json`, 100 bouts where the prototype's own `aiTurn` (the "the computer"
   section: riderVal, evStrike, buffVal, evAbility, spotVal, bestMove, optionsHere) plays both teams. `CpuParityTests`
   plays them with `CpuAi` and must match line for line. Keep the arithmetic in the prototype's order (floating-point
   sums decide ties) and keep sorts stable (LINQ OrderBy, like JS sort). Fade Strike's vanish uses the full spotVal;
   only the fixed-policy bouts use `Bout.SimpleSpotValue`.
5. **Dialog**: `tools/make_dialog_data.mjs` reads every talk tree out of castle-comet.html into `Data/Dialog/castle-comet.json` and runs the
   prototype's dialog engine (openTalk, pickAnswer, chooseStyle, route, advance) on 300 seeded walks with a stubbed page
   (`dialog.json`). `DialogParityTests` replays them with `DialogRunner`: every line, answer list, Charm roll, message and
   exit must match. The one `pre()` function (Treywind's Cecil line) is kept as data: `{ flag, once, go }`.
6. **Castle**: `tools/make_castle_data.mjs` reads the castle tables into `Data/Castle/castle.json` and runs castle-comet.html's own
   dig(), farm(), kitchen(), cook() and rest() on 80 seeded walks with a stubbed page and a fake clock for the cooking
   bar (`castle.json`: each dig, plant, tap, rest, bellows frame and stir is recorded). `CastleParityTests` makes the same
   choices with DigGame, FarmGame, CookGame and CastleRules: every result line and the castle after each step must match.
7. **Farluck Farm**: `tools/make_farluck_data.mjs` plays farluck-adventure.html itself in headless Edge, inside a frame so its
   mission messages come out, with seeded verbs, spots, answers, fight results and Return Shard breaks (`farluck.json`).
   `FarluckParityTests` makes the same moves with FarluckAdventure: the narration, dialog box, toasts, mission message,
   and the scene, flags, Pack and Journal after every step must match.
8. **Balance sim** (when ported): with seed 20261110 the C# sim's round-robin and gauntlet tables match
   `prototypes/sim/report-test2.txt` (the adopted rules). Port `data.mjs` and `sim.mjs` call for call: the order of
   `d()` calls is part of the result.

## Verified C# for the sim RNG (checked against rng.json)
```csharp
public sealed class Mulberry32Dice {
    uint s;
    public Mulberry32Dice(int seed) { s = unchecked((uint)seed); }
    public double Next() {
        s = unchecked(s + 0x6D2B79F5u);
        uint t = unchecked((s ^ (s >> 15)) * (1u | s));
        t = unchecked((t + (t ^ (t >> 7)) * (61u | t)) ^ t);
        return (t ^ (t >> 14)) / 4294967296.0;
    }
    public int Roll(int sides) => 1 + (int)Math.Floor(Next() * sides);
}
```
The battle prototypes (hex-3v3.html, farluck-battle.html) roll with plain `Math.random`, so single fights can't be
replayed. In Unity, use one seeded dice object per battle (save the seed) so fights replay and tests are stable.

## Porting pitfalls
- **Rounding**: JS `Math.round` rounds .5 up; C# `Math.Round` rounds .5 to even. Use `Math.Floor(v + 0.5)` in
  `cubeRound`. (The line nudge avoids exact halves today, but don't rely on it.)
- Keep the line nudge exactly: `+1e-6, +1e-6, -2e-6` on x, y, z.
- **Sight and cover** has a detail battle-rules.md leaves out: cover comes from Trees or Fence on the line **next to
  the target** (distance 1 from it) or Trees under the target, and only counts when attacker and target are more
  than 1 hex apart. Rocks anywhere strictly between them block sight.
- **Reach**: Dijkstra over neighbors, skipping blocked and occupied hexes; Light Step (`fx.light`) makes every
  step cost 1. The start hex is not in the result.
- Initiative in the prototype adds a tiny random tiebreak and pushes "last" units back by 40: port both.
