---
name: path-of-the-light-keeper
description: Build Path of the Light Keeper ("A tale on Talus") in Unity C#. Use for any work on its story, Heroes, hex battles, Castle Comet, art, or porting the HTML and Godot prototypes.
---

# Path of the Light Keeper

A warm hex-grid RPG on Talus. Players are Light Keepers, reborn at Castle Comet after dying to the Legion of Starvos. They restore the castle, help the folk of Talus, and wake the Guardians. It grew out of N8's board game I Crit You Not! (old working name: Crit Quest).

## Always do first
Read `references/00-canon-rules.md`. Those rules are never broken. The two most important: write **Turantia** (never the U spelling), and **the universe is made of Love**. Before you finish any task, search the project for the forbidden spelling.

## File map
| Need | Read |
|---|---|
| Canon rules | references/00-canon-rules.md |
| What changed since the design doc | references/design/00-decisions-log.md (wins over the tabs) |
| Lifeforms, Roles, Focuses, Styles, world overview | references/design/01-design-overview-tab1.md |
| Current ability picks (levels 1, 3) | references/design/02-abilities-current-N8-picks.md |
| Ability trees, Focus abilities 7 to 19, Combos | references/design/03, 04, 05 |
| Calamities and Enhancements | references/design/06 and references/battle/battle-rules.md |
| Level 1 to 20 chapter path | references/design/07-game-progression.md |
| Balance test and the sim | references/design/08-balance-test-1.md, prototypes/sim/ |
| Battle rules, hex math, 3v3 map, CPU AI, gremlins | references/battle/battle-rules.md |
| Opening scenes | references/story/opening.md (the words to edit: docs/story.md in the repo) |
| Create Your Past (Lifeform, Role intros, naming) | references/story/create-your-past.md (the words to edit: docs/story.md and docs/dialog.md in the repo) |
| Castle Comet talk (every tree, editable) | docs/dialog.md in the repo (see references/story/castle-comet-dialog.md) |
| Farluck Farm (first quest) | references/story/farluck-farm-design.md, farluck-script.md |
| Idle thoughts | references/story/idle-thoughts.md |
| Castle rooms and hub | references/world/castle-comet.md |
| Talus background from the Project Lightbringer story (setting only; the game's files win) | references/world/talus-background.md |
| Materials and tiers | references/world/materials.md |
| Art rules and prompts | references/art/art-rules.md, canva-hero-prompts-ICYN.txt |
| What art is allowed | references/art/asset-licenses.md (HeroForge is NOT allowed) |
| Art files | assets/ |
| Working prototypes | prototypes/html (open in a browser), prototypes/godot/light-keeper (Godot 4.5) |
| New Unity repo, project, folders, tests, ICYN audio | references/unity/setup.md |
| Proving the C# matches the prototypes (fixtures, verified dice code, pitfalls) | references/unity/parity-tests.md, tools/make_parity_fixtures.mjs |

`references/story/outdated/` holds older drafts of the Role intros. The final intros are in create-your-past.md.

## Playable references
- Full intro run (opening, Create Your Past, wake-up, Farluck): `prototypes/html/castle-comet.html`, or https://claude.ai/artifact/CXmK7TLDgHd5U82XnRYrJt
- 3v3 level-3 sparring: `prototypes/html/hex-3v3.html`
- Farluck battle: `prototypes/html/farluck-battle.html`
- The HTML pages pass results with `postMessage` (`cq-past-done`, `cq-intro-done`, `cq-mission-done`, `cq-mission-ko`, `cq-battle`, `cq-training`). In Unity these become scene changes or C# events.
- More links are in README.md.

## Porting to Unity C#
- **Starting out**: if there is no Unity repo yet, follow references/unity/setup.md (ask N8 before creating the GitHub repo). Port in this order, each step green before the next: HexGrid → dice → battle rules and C&E → CPU AI → dialog runner → screens. The core rules live in a pure C# assembly with no UnityEngine references.
- **Data, not code.** Put Lifeforms, Roles, abilities (the `F(...)` lists), Combos, Calamities, Enhancements, materials, rooms and terrain into ScriptableObjects or JSON in `StreamingAssets`. `prototypes/godot/light-keeper/tools/gen_data.mjs` already turns the HTML data into one file; reuse its shape.
- **HexGrid** class: odd-q offset storage with cube math (`ToCube`, `FromCube`, `Distance`, `Neighbors`, `Line` with the tie-break nudge). Pathfinding: Dijkstra with terrain costs, capped by Move. Keep the exact formulas from battle-rules.md so results match the prototype. Unity's Tilemap has a hexagonal flat-top mode, but keep your own math for rules.
- **TurnManager**: round start (d20 + Speed initiative), per-unit turn (free Move + 2 actions, one ability per round, cooldowns), end of round (timed effects tick down).
- **Seeded RNG**: one `System.Random` (or a small xorshift) per battle with a saved seed, so battles replay and tests are stable.
- **Effects**: a small `Effect` record (kind, amount, rounds) instead of loose flags. The prototype's `fx` fields list every kind needed.
- **CPU AI**: port `optionsHere`, `evStrike`, `riderVal`, `buffVal`, `bestMove` and `spotVal` as pure functions over a battle state copy. Keep the weights (cover 1.2, high ground 0.8, distance -0.35, act threshold 0.6, 8 steps max). Play CPU steps slowly with log lines.
- **Art**: Keepers are layered SVG parts. Either rasterize the parts to PNG sprites in a build step, or use Unity's Vector Graphics package. Bake the 15 Canva webps to PNG for import.
- **UI**: UI Toolkit (UXML + USS) for menus, dialog, Journal and Satchel. Use a ring of icon buttons around the active Keeper, like the prototypes.
- **Dialog**: load talk trees from JSON using the format in world/castle-comet.md. Style answers show only for that Style; Charm checks change the reply but never block.
- **Saves**: a JSON save like the prototype's `S` object in castle-comet.html (day, tier, mats, seeds, crops, recipes, pack, sections).
- **Tests**: Unity Test Framework edit-mode tests, run from PowerShell (references/unity/setup.md §4). Hex math and dice must match the fixtures from `tools/make_parity_fixtures.mjs`; a ported sim must reproduce `prototypes/sim/report-test2.txt`. If they disagree, the C# is wrong until proven otherwise: never edit fixtures or prototypes to make a test pass. Read the pitfalls in parity-tests.md first (JS rounds .5 up, C# rounds to even).

## Working with N8
- Reply warmly and plainly. Keep in-game text short.
- Ask before pushing anything live, and before creating repos or cloud resources.
- When a new look or rule is approved, apply it everywhere at once (there is no COMPILE step).
