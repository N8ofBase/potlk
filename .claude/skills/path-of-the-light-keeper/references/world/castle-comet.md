# Castle Comet (the home hub)

Prototype: `prototypes/html/castle-comet.html` (also runs the full intro: world-intro, create-past, wake-up, then Farluck). Live demo: https://claude.ai/artifact/CXmK7TLDgHd5U82XnRYrJt

- The Light Keepers wake here after dying to the Legion of Starvos. It is a broken castle riding a comet.
- It is **a ring or hall that grows** as you restore it, not 20 corridors.
- **Courtyard**: the Teleportation Station, a centered ring of crystals. Wexler's beam sets you down on Talus; it only works one way.
- **Going home from Talus**: break a Return Shard, or use an Icosa Crystal (only found in towns). If you are knocked out, the comet pulls you home and your Pack stays where you fell (recover it once).

## Rooms (in build order)
| Room | Who | What it does |
|---|---|---|
| Barracks | you | Common room with a long wooden table. Your own room formed itself from your memories. |
| Scrap Yard | Shnee | The crumbling outer wall. Dig for useful stone. No loot if the star isn't found. |
| Farm | Faux | Farmville-style hex plots: plow, plant, water from the well, harvest before it wilts. Upgrades clear more land, then dig a stream channel (after Farluck). See docs/minigame-plan.md. |
| Kitchen | Bruxanna | Hearth and pot. Cook dishes that heal and help on Talus (Cecil's Char Bean Soup first). |
| Training Ground | Treywind | Sandy yard with dummies. Rubble until the Creek Caves (mission 2); then Treywind wakes, teaches your level 3 ability, and runs practice battles (`training-ground.html`). |
| Open plots | you choose | After the Kitchen, pick which section to build on each plot. |

## Beings you meet at wake-up
Bruxanna (greets you by name, only in the greeting), Wexler (runs the beam), Shnee, Faux, Treywind. Their full talk trees are in the repo's `docs/dialog.md` (edit there, then `node tools/dialog_doc.mjs import`).

## Dialog format (port this as JSON)
Each node: `t` (line) and `c` (answers). Each answer has `t` (text) and `go` (next node, `play:<game>`, `room:<id>`, `build:<id>` or `close`). Optional: `s` (Style needed to see it), `works` (beings it warms up), `check` (Charm DC: d20 + Charm; changes the reply, never blocks) with `fail`, `clue` (Journal entry), `vote` (opening Style questions).
