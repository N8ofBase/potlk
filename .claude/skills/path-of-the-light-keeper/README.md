# Path of the Light Keeper: skill bundle

Everything built so far for Path of the Light Keeper (first called Crit Quest), packed for a Claude Code skill and a Unity C# project.

## Install as a Claude Code skill
1. Unzip `potlk-skill-export.zip`.
2. Rename the folder to `path-of-the-light-keeper`.
3. Put it in your Unity project at `.claude/skills/path-of-the-light-keeper/` (only this project), or in `~/.claude/skills/path-of-the-light-keeper/` (every project).
4. Start Claude Code in the project. It finds `SKILL.md` and reads the reference files when it needs them.

If you already wrote your own SKILL.md, keep yours and copy in the `references/`, `assets/` and `prototypes/` folders, then add the file map from this SKILL.md.

## Added for Unity (Nov 16)
- `references/unity/setup.md`: new repo, Unity 6 LTS project, folders, PowerShell tests, ICYN audio credits.
- `references/unity/parity-tests.md` and `tools/make_parity_fixtures.mjs`: fixtures from the prototype's hex code and the sim's seeded dice, with verified C# dice code.
- `references/world/talus-background.md`: setting from the published Project Lightbringer story, with what to ask N8 first.

## Links (live prototypes and docs)
- Design plan: https://claude.ai/artifact/7vhGeC8pNdoUaNd7tUFL4W
- Castle Comet demo (full intro run): https://claude.ai/artifact/CXmK7TLDgHd5U82XnRYrJt
- Create Your Past: https://claude.ai/artifact/CbeJM9HoU1ohd2r862MJHZ
- Opening: https://claude.ai/artifact/3zzDFV4dsckSsdAZiVsN1E
- Godot prototype: https://claude.ai/artifact/6uBhRKq8AdCv4MJLRFz95B
- Logos: https://claude.ai/artifact/MM27Ffbyx2V23NYtJbvVZ5
- Sparring 3v3: https://claude.ai/artifact/JhoWZDhkJb8hA1S4XdaNJ7
- Farluck Farm: https://claude.ai/artifact/TCmWoYArteKhLb6pDvv9w9
- Dialog: https://claude.ai/artifact/Jo3BJQXDg51cHuYBkogc8z
- Edge of the Wood: https://claude.ai/artifact/DMYiyZwdzso3r6nFUEmdsp
- Customization Catalog: https://claude.ai/artifact/Bf1VyLnjCJ4bTpaqvZkA7s
- Farluck Well Skirmish: https://claude.ai/artifact/GCsg6DbKTzv4TCb8sLhy2w
- Godot Windows build (33 MB, not in this zip): project files `crit-quest/godot/PathOfTheLightKeeper-windows.zip`

## Where the code came from
- HTML prototypes and sim: ICYNApp branches `claude/project-thread-smb8ch` and `claude/project-thread-8032oa`.
- Godot project: ICYNApp branch `claude/project-thread-amz6q7`, folder `godot/light-keeper`.
Nothing here touches the live I Crit You Not! game.
