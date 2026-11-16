# Unity repo and project setup

N8 works on Windows (`C:\Users\n8gr8\...`) in PowerShell, GitHub **N8ofBase**, with Claude Code. The prototypes came
from ICYNApp branches (see README.md). The Unity game gets its **own** repo. Ask N8 before creating it on GitHub.

## 1. Repo
- Suggested: `Documents\PathOfTheLightKeeper`, private repo `N8ofBase/PathOfTheLightKeeper`.
- Write `.gitignore` and `.gitattributes` (below) **before** the first commit, so `Library/` and big binaries never
  land in history. Run `git lfs install` once. GitHub's free LFS quota is small: import only the art and audio in use.
- Copy this whole skill folder to `.claude/skills/path-of-the-light-keeper/` in the repo, so every session finds it.
- Root `CLAUDE.md`: name, Unity version, the test command that works, and "read references/00-canon-rules.md first".

## 2. Unity project
- Unity Hub → New project → current **Unity 6 LTS** → **Universal 2D**, inside the repo folder. This is a GUI step:
  tell N8 what to click unless computer use is available. Check Project Settings → Editor: Asset Serialization
  **Force Text**, Version Control **Visible Meta Files**. Note the version from `ProjectSettings/ProjectVersion.txt`
  in `CLAUDE.md`; don't upgrade it uninvited.
- Packages: Test Framework, Input System, 2D Sprite, UI Toolkit (built in), Vector Graphics if the layered Keeper SVGs
  stay vector. Unity doesn't import .webp: bake the Canva webps to PNG first.

## 3. Folders and assemblies
```
Assets/_Project/
  Core/          LightKeeper.Core.asmdef   (noEngineReferences: true) HexGrid, dice, rules, effects, AI scoring, dialog runner
  Core.Tests/    LightKeeper.Core.Tests.asmdef (Editor, nunit) + Fixtures/ (hex.json, rng.json)
  Game/          LightKeeper.Game.asmdef   MonoBehaviours, Tilemap view, UI Toolkit screens, scene flow
  Data/          ScriptableObjects / StreamingAssets JSON (Lifeforms, Roles, abilities, Combos, C&E, materials, talk trees)
  Art/ Audio/ Fonts/ Scenes/ UI/
```
Keeping rules in a pure C# assembly makes edit-mode tests compile and run in seconds and keeps scenes out of the math.
The view only reads battle events and sends choices; it never rolls dice.

## 4. Running tests (PowerShell)
```powershell
$unity = (Get-ChildItem "C:\Program Files\Unity\Hub\Editor\*\Editor\Unity.exe" | Select-Object -Last 1).FullName
& $unity -batchmode -projectPath . -runTests -testPlatform EditMode -testResults .\TestResults\editmode.xml -logFile .\TestResults\editmode.log
```
Exit code 0 = pass. On failure read the XML (`result="Failed"`) and the log (`error CS`). If the project is open in
the Editor, batch mode can't run: ask N8 to close it or use Window → General → Test Runner.

## 5. Audio from I Crit You Not!
ICYN's sounds and music live in `Documents\ICYN` (`sfx-v2/`, `dice-v4/`, `climb-deploy/music/`) and are CC0 with a
`CREDITS.md` in each folder. Bring a file only with its credit line, into `Assets/_Project/Audio/CREDITS.md`, and keep
an in-game credits screen (asset-licenses.md: CC0 only, list credits).

## .gitignore
```gitignore
/[Ll]ibrary/
/[Tt]emp/
/[Oo]bj/
/[Bb]uild/
/[Bb]uilds/
/[Ll]ogs/
/[Uu]ser[Ss]ettings/
/[Mm]emoryCaptures/
/[Rr]ecordings/
/TestResults/
*.pidb.meta
*.pdb.meta
*.mdb.meta
.vs/
.vscode/
.idea/
*.csproj
*.sln
*.suo
*.user
*.userprefs
.DS_Store
Thumbs.db
*.apk
*.aab
*.unitypackage
```

## .gitattributes
```gitattributes
* text=auto
*.cs text diff=csharp
*.unity text merge=unityyamlmerge eol=lf
*.prefab text merge=unityyamlmerge eol=lf
*.asset text merge=unityyamlmerge eol=lf
*.meta text eol=lf
*.png filter=lfs diff=lfs merge=lfs -text
*.jpg filter=lfs diff=lfs merge=lfs -text
*.webp filter=lfs diff=lfs merge=lfs -text
*.psd filter=lfs diff=lfs merge=lfs -text
*.mp3 filter=lfs diff=lfs merge=lfs -text
*.wav filter=lfs diff=lfs merge=lfs -text
*.ogg filter=lfs diff=lfs merge=lfs -text
*.ttf filter=lfs diff=lfs merge=lfs -text
*.pdf filter=lfs diff=lfs merge=lfs -text
*.zip filter=lfs diff=lfs merge=lfs -text
```
