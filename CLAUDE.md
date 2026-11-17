# Path of the Light Keeper ("A tale on Talus")

Unity C# port of the HTML and Godot prototypes. **Read `.claude/skills/path-of-the-light-keeper/references/00-canon-rules.md` first**, and use the `path-of-the-light-keeper` skill for any game work.

- **Unity**: 6000.6.9f1 (Universal 2D). Don't upgrade uninvited.
- **Project folder**: `PathOfTheLightKeeper/` (one level below the repo root). Game code is in `PathOfTheLightKeeper/Assets/_Project/`.
- **Assemblies**: `LightKeeper.Core` (pure C#, no UnityEngine: HexGrid, dice, rules), `LightKeeper.Core.Tests` (edit-mode NUnit), `LightKeeper.Game` (MonoBehaviours, view, UI).
- **Asset Store packs**: on disk, not in git. Copy art you use into `Assets/_Project/Art/`; see `docs/asset-packs.md` (also lists the Unity 6.6 compile fixes made to the packs).
- **Maps**: `Data/Maps/*.json` drawn by `Game/Map/HexMapView` with the painted hexes; rebuild with Light Keeper → Build Sparring Map. See `docs/asset-packs.md`.
- **Random fields**: by default both map views roll a new field each Play (`Core/Grid/MapGenerator.cs`). The halves are rolled separately (not mirrored) but get the same things: 2 fence hexes a side joined on a diagonal, equal Trees, Rocks and Hill, one connected Dry Creek split evenly, no start on or touching a tree. A map is kept only when both teams are about as far from the hilltop and from cover and have about as much room to move (`MapGenerator.Score`). The Console prints the seed; type it into the view's Seed to get that field again, or turn off Random Map to draw the JSON.
- **Keeper art**: the prototype's own drawings baked to sprites in `Art/Keepers/Resources/Keepers` (every Lifeform x Role x 4 Create Your Past skins, plus townsfolk, plus the castle folk as `cast-<id>` from the prototype's CAST). Rebake: `node tools/make_keeper_sprites.mjs .claude/skills/path-of-the-light-keeper/prototypes/html/castle-comet.html PathOfTheLightKeeper/Assets/_Project/Art/Keepers/Resources/Keepers` and open the printed URL (add `--cast-only` for just the castle folk). `Game/Battle/KeeperArt` loads them; `SparringKeepers` stands two teams on the prototype-look map. Screenshot: Light Keeper → Screenshot Keepers on the Sparring Field.
- **Playable 3v3**: open `Scenes/Sparring3v3_Prototype` and press Play. `Game/Battle/SparringBattle` (added by itself in Play mode) runs your three Keepers against three random computer Rivals on a rolled field; `Core/Battle/BattleFlow` holds the turn logic (action modes, clicks, hints, paced computer steps) so it is testable. `BattleHud` is the uGUI screen: a frame and bar edge in the active Keeper's Role color with that Role's gold corner emblems (`RoleLook`, from the prototype's ROLE_FRAME and cornerSVG), round and turn order, hint strip, captions, Life numbers, Chronicle, end banner. Keepers turn to face where they walk and who they act on. Crit Dice (`DiceArt`, from the prototype's dieSVG, gold for you and green for Rivals) tumble in front of whoever rolls: everyone's Speed roll at each round start, then each action's to-hit d20 with its damage dice, heals, payback, and the Calamity or Enhancement d12 (`Bout.Rolled`). Inspector: your team, Dice Seed, Pace, Watch (the computer plays your team too). Screenshots without Play mode: Light Keeper → Screenshot the Playable 3v3.
- **Port order**: HexGrid ✅ → dice ✅ → battle rules and C&E ✅ → CPU AI ✅ (`Core/Battle/CpuAi.cs`) → playable 3v3 ✅ → dialog runner ✅ (`Core/Dialog/DialogRunner.cs`; 42 edit-mode + 2 play-mode tests pass in Unity) → screens. Each step green before the next.
- **Dialog**: every Castle Comet talk tree (wake-up, Create Your Past intros, Bruxanna, Wexler, Shnee, Faux, Treywind, the Barracks and more) is in `Data/Dialog/castle-comet.json`, in the shared format from `references/world/castle-comet.md`. `DialogRunner` plays it: Style answers show only for your Style, a Charm check (d20 + Charm vs DC) picks the reply and never blocks, a Keeper with no Style answers the three opening questions first, and the game reads Exits (`play:dig`, `room:scrap`, `rest`, `future`...), Toasts and Rolls. **Dialog screen**: open `Scenes/CastleTalk` (rebuild with Light Keeper → Build Castle Talk Scene, which also writes `TestResults/talk-*.png`) and press Play: the castle folk stand in a row, click one to talk; a Talks list starts the wake-up, Create Your Past and more; the Journal shows your Style, who warmed to you, and clues. `Game/Dialog/DialogBox` is the parchment talk window (portrait, typed line, numbered answers with Style and Charm tags, the Charm roll, 1-9 / Space / Esc); `DialogPortraits` crops the baked figures like the prototype's faceSVG. Exits other than `battle` (which opens the 3v3) show a "not in Unity yet" note. Farluck Farm's Walk/Look/Use/Talk scenes are a different system, not ported yet.

## Tests
From the repo root in PowerShell, with the Editor **closed**:
```powershell
$unity = "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Unity.exe"
& $unity -batchmode -projectPath .\PathOfTheLightKeeper -runTests -testPlatform EditMode -testResults .\TestResults\editmode.xml -logFile .\TestResults\editmode.log
```
Exit code 0 = pass (the results land in `PathOfTheLightKeeper\TestResults\editmode.xml`, under the project folder). With the Editor open: Window → General → Test Runner → EditMode → Run All.
The play-mode test (`Tests/PlayMode`: a real move, then Watch to the end of a bout) runs the same way with `-testPlatform PlayMode -testResults .\TestResults\playmode.xml`.
If Windows blocks a fresh `tools/core-tests` build ("An Application Control policy has blocked this file"), run the tests in Unity instead. Set `LK_ASSETS` to the project's Assets folder to run a `core-tests` build from another folder.
Without the Editor or a license (batch mode needs Unity Hub signed in), run the same tests with Unity's bundled .NET:
```powershell
& "C:\Program Files\Unity\Hub\Editor\6000.6.9f1\Editor\Data\DotNetSdk\dotnet.exe" run -c Release --project tools/core-tests
```

Parity fixtures (`Core.Tests/Fixtures/*.json`), the rules data (`Data/Rules/rules.json`) and the dialog data (`Data/Dialog/castle-comet.json`) come from the prototypes. Regenerate them when a prototype changes:
```
node tools/make_dialog_data.mjs .claude/skills/path-of-the-light-keeper/prototypes/html/castle-comet.html PathOfTheLightKeeper/Assets/_Project/Data/Dialog/castle-comet.json PathOfTheLightKeeper/Assets/_Project/Core.Tests/Fixtures
node tools/make_parity_fixtures.mjs .claude/skills/path-of-the-light-keeper/prototypes/html/hex-3v3.html PathOfTheLightKeeper/Assets/_Project/Core.Tests/Fixtures
node tools/make_battle_fixtures.mjs .claude/skills/path-of-the-light-keeper/prototypes/html/hex-3v3.html PathOfTheLightKeeper/Assets/_Project/Core.Tests/Fixtures
node tools/make_rules_data.mjs .claude/skills/path-of-the-light-keeper/prototypes/html/hex-3v3.html PathOfTheLightKeeper/Assets/_Project/Data/Rules/rules.json
```
The battle fixtures run the prototype's own combat code with seeded dice and a fixed policy; `BattleParityTests` plays the same bouts in C# and compares every log line. The same script writes `cpu.json` (100 bouts with the prototype's own CPU on both teams), which `CpuParityTests` replays with `CpuAi`. The dialog script runs castle-comet.html's own dialog engine on 300 seeded walks (`dialog.json`); `DialogParityTests` replays them with `DialogRunner` and compares every line, answer, Charm roll, message and exit.
Never edit fixtures or prototypes to make a test pass: the C# is wrong until proven otherwise.
