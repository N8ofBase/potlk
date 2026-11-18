# Decisions log (newest truth wins)

The design tabs in this folder are copies of the Google/Claude design doc. Parts of **01-design-overview-tab1.md** are older ideas that were later changed. Where this log and a tab disagree, **this log wins**.

| Topic | Old idea in the doc | Current decision |
|---|---|---|
| Name | Crit Quest | Path of the Light Keeper, "A tale on Talus", Mandala Crest logo |
| Castle Comet | 20 Corridors | A ring or hall that grows as you restore it. Teleportation crystals stand in a centered ring in the Courtyard. |
| Inspire / Talk action on the map | An Inspire or Talk action in battle | Removed. 0 Life means the being is inspired and gives up. |
| Battle maps | One fixed Sparring Field | A new field is rolled for each bout: exactly 2 Fence hexes a side, joined on a diagonal; the Dry Creek in one connected stream; no Keeper starts on or next to a Tree (N8, Nov 17). Not mirrored, but even: each side gets the same Trees, Rocks and Hill, and the map is kept only when both teams are about as far from the hilltop and cover and have about as much room to move (N8, Nov 17). Unity: `MapGenerator`. |
| Battle frame | One gold (Champion) frame around the battle | The frame around the field and the top edge of the action bar take the Role color of whoever's turn it is (ROLE_FRAME), with that Role's gold corner emblem (cornerSVG), for your Keepers and the Rivals alike (N8, Nov 17). Unity: `RoleLook`, `BattleHud`. |
| Battle dice and facing | Dice shown in a tray for attacks only; figures always face the other team | Every Keeper rolls their Speed d20 in front of them at the start of each round, and each action's Crit Dice (to hit, damage, heals, Calamity and Enhancement) tumble in front of whoever rolls them, like ICYN dueling. Keepers turn to face where they walk and who they act on (N8, Nov 17). Unity: `DiceArt`, `BattleHud`, `SparringBattle`. |
| Castle Comet art | Flat brick hall with small windows and flames; plain plank doors; an open courtyard on bare rock; a small castle on a dark rock | From the art lab (docs/art-lab/castle.html, N8 Nov 17): **doors C** comet crystal (rock frame with a gold rim, a crystal star and keystone; ready to build is a door of light still forming; sealed is cracked rock with a blue vein), **hall C** comet rock (crystal veins and clusters, round portholes showing stars, Talus and the Nebrom sun, blue-gold lanterns, a polished dark floor), **Courtyard B** inside the walls (Talus big in the sky, towers and walls, planters, the raised crystal dais with a soft beam), **castle on the comet B** (keep and towers with blue roofs and gold flags on a layered rock with crystals under it, a glowing dusty tail, Talus rising below). Prototypes: castle-comet.html `doorArt`, `hallWall`, the yard `sceneSVG`; world-intro.html `castleOnRock`. Baked: hall, door-*, room-yard, wi-6. |
| Castle folk outfits | Role looks with a crown (Bruxanna), bandana (Shnee), straw hat (Faux) | Side-on clothes over a plain tunic, from the outfit lab: Bruxanna long coat and sash, Wexler robe, rope belt and satchel (keeps his specs), Shnee and Georgia work smock and tool belt, Faux smock and seed bag, Treywind tunic and sash, Meya robe and Comet tabard, Sloan robe and rope belt. Tata vest and sash. No crowns or bandanas; a Lizerus crest comes off under a hat. Clothes must suit figures facing right (N8, Nov 17). Prototype: castle-comet.html `WEAR`, `CAST`. |
| Sapien wrist fur | A zigzag fur cuff on the Sapien front wrist | Removed from every Sapien (N8, Nov 17), in all prototypes and the baked sprites. |
| Stringbow grip | A solid block across the bow | A leather wrap: a tan band on the grip with dark diagonal wraps (N8, Nov 17). In every prototype, the Godot art data and the baked sprites. |
| Townsfolk outfits | Each Lifeform's own front-on townsfolk wear | Side-on, from the outfit lab: Leyf scarf and pouch, Sapien apron, Lizerus robe and rope belt, Melkin smock and tool belt, Dimoneesh long coat. The same side-on garment set is the start for Light Keeper outfits and gear (N8, Nov 17). Prototype: castle-comet.html `FOLK_WEAR`. |
| Style descriptions | Serious "steady, few words", Silly "jokes, makes friends fast", Shy "quiet, notices things", Smug "confident, secretly kind" | Serious "calm and steady, honest words", Silly "turns fear into laughter", Shy "few words, observant", Smug "bold talker and a show-off" (N8, Nov 17). Shown in the Style picker and on the Style cards. |
| Abilities | Big lists in Ability trees | Use **02-abilities-current-N8-picks.md** (N8's Y/N calls, Nov 11). Each Focus slot at levels 1 and 3 offers 2 approved choices; the player picks 1. |
| Role branches | Free picks | Each Role has 3 Focuses (branches); pick 1 ability from the 2 to 3 in your branch per slot. |
| Removed moves | Help, Shove, Hide, Lifeform moves | Removed. |
| Greedy | Greedy style | Renamed **Collector**. |
| Styles | n/a | Serious, Silly, Shy, Smug. Chosen by 3 questions at wake-up. A Style adds one bonus answer to every talk; some beings like some Styles more. |
| Starting abilities | Several | Level 1 Keeper starts with **1** ability (Farluck). |
| Travel home | Teleport anywhere | Break a **Return Shard**, or use an **Icosa Crystal** (only in towns). Landing beams are one-way. |
| Knocked out | Lose items | KO sends you home; your **Pack** stays where you fell and can be recovered **once**. |
| Materials | Flat list | Materials have **tiers**. |
| Cecil | Named at once | The farmer stays unnamed until you meet him at the farm. |
| Bruxanna | Uses your name a lot | Uses your name **only in the greeting**. |
| Scrap Yard | Always loot | No loot if the star isn't found. |
| Plague gremlins | Green | Red and black, never green. |
| Balance | Older numbers | Balance fixes from balance test 1 were adopted (see 08-balance-test-1.md and prototypes/sim). |
| Dark side | Planned | Love side only for now. |
| Starvos' return | Unclear how the story's Scorch fits the game | Starvos fell at The Scorch long ago. The Legion gathers energy from the Life Crystals and the Heart of Starvos to bring it back through the Fear Rift (N8, Nov 16). |
| Timing vs the book | Not set | Leaning (not final): the Lightbringer is on Talus when the Hinon and Umatu Life Crystals are corrupted; the Keepers arrive a little before and during that time. The crystal corruption is still being written in Project Lightbringer, so ask N8 before writing how it happens (N8, Nov 16). |
| Hoods and masks | Banned (no hoods, no masks) | **Allowed when they look good** (Nov 16, 2026). The ban was only because the HTML SVG versions looked bad. Tails are still out. |
| Character art style | Open (tried a shaded polish, new side-on art, and an ICYN-style redraw) | **Keep the prototype look** (layered SVG) for Keepers and townsfolk (N8, Nov 16, 2026). The drawing is castle-comet.html charSVG (the same as hex-3v3.html heroSVG for every Keeper, plus the townsfolk look with FOLK_CLOTH). A Keeper's skin is one of the 4 Create Your Past colors (LF_COLORS; N8, Nov 16). Baked unchanged into Unity sprites by tools/make_keeper_sprites.mjs; all looks on one page: docs/art-lab/townsfolk-prototype.html. The other tries stay in git history and art-src/folk, unused. |
