# Asset Store packs

**Nov 19, 2026: all 14 packs below were removed from `Assets/`** (sent to the Recycle Bin; N8 can re-download any of them from My Assets in the Package Manager). Nothing in the game pointed at them: the art in use lives in `Assets/_Project/Art/`, and Light Keeper → Build Sparring Map only copies from `Hex Terrain Basic` and `Hex Medieval Fantasy Locations` when a file is missing there. Unity's 2D template leftovers (`Welcome`, `Scenes/SampleScene`) went too. The notes below stay for when a pack comes back.

The packs below are in `PathOfTheLightKeeper/Assets/` on N8's PC but are **not in git** (about 1.4 GB, more than the free LFS quota). `.gitignore` tracks only `_Project`, `Scenes`, `Settings` and `Welcome` under `Assets/`, so new packs stay out automatically.

## Using art from a pack
1. Check it against the art rules first (`references/00-canon-rules.md`, `references/art/art-rules.md`): every skin has color, no tails, hoods and masks only if they look good, plague gremlins red and black. Asset Store packs fall under the Unity Asset Store EULA (fine for a commercial game; don't redistribute the raw pack).
2. Copy only the files you use into `Assets/_Project/Art/<Pack name>/`. Copy them inside Unity (Ctrl+D, then move) so references and `.meta` GUIDs stay right.
3. Add a line to `Assets/_Project/Art/CREDITS.md`: pack, publisher, Asset Store link, files used.
4. Commit. PNG and other big files go through LFS (`.gitattributes`).

In use: the painted hexes, outcrops, corral and two teleportation circles for the Sparring Field (listed in `Assets/_Project/Art/CREDITS.md`).

## Packs on disk (Nov 16, 2026)
| Pack | Size |
|---|---|
| 2D Space Kit | 136M |
| Crystals | 8.3M |
| Dice2.5D | 19M |
| DinV (Dynamic Space Background) | 74M |
| Hero Knight - Pixel Art | 635K |
| Hex Medieval Fantasy Locations | 41M |
| Hex Terrain Basic | 9.8M |
| Hexlands_LowPolyStyle | 2.8M |
| InnerDriveStudios (Dice Creator) | 227M |
| Monsters Creatures Fantasy | 523K |
| NatureStarterKit2 | 172M |
| RPG and MMO UI 11 | 220M |
| SpaceGUI | 452M |
| SpritesArchers | 13M |
| _TerrainAutoUpgrade (made by Unity on import) | 24K |

## Fixes made so the packs compile on Unity 6.6
A compile error in any pack stops every test from running. If a pack is re-imported or updated, these fixes are lost: redo them, or delete the pack's example scripts.

- **RPG and MMO UI 11**
  - `Scripts/UI/Effects/LetterSpacing.cs`: added `maxWidth` and `maxHeight` (both return `-1f`), which uGUI 2.6's `ILayoutElement` now requires.
  - `Scripts/UI/UITextUtility.cs`: `baseMaterialId` is an `EntityId` set from `GetEntityId()` (was `int` from `GetInstanceID()`), its hash uses `.GetHashCode()`, and the `ShaderUtilities.GetShaderPropertyIDs()` call is commented out (no longer needed).
- **2D Space Kit** `Scripts/`
  - `ExampleShipControl.cs`, `PlayerControlledTurret.cs`: `rigidbody2D` → `GetComponent<Rigidbody2D>()`, `.velocity` → `.linearVelocity`.
  - `PSDestroy.cs`: `particleSystem.duration` → `GetComponent<ParticleSystem>().main.duration`.
- **InnerDriveStudios** `DiceCreator/Scripts/Editor/PhysicsDieEditor.cs`: `PhysicMaterial` → `PhysicsMaterial`.
- **NatureStarterKit2** `Editor/ImageEffects/ColorCorrectionLookupEditor.cs`: `textureFormat` / `TextureImporterFormat.AutomaticTruecolor` → `textureCompression` / `TextureImporterCompression.Uncompressed`.

## Fit review (Nov 16, 2026)
**Use**
- **Hex Medieval Fantasy Locations + Hex Terrain Basic** (David Baumgart): warm hand-painted hexes, the best match for Talus. 256x384 so trees and buildings overlap the row behind; draw lower rows on top. Story matches: `hexPlainsFarm*`, `FarmBarn`, `FarmSilo`, `well`, `chickenCoop`, `pen00_pigs`, `haystack` (Farluck Farm); `FarmBurned*`, `VillageRuin*` (Legion damage); `teleportationCircle00_*` (Castle Comet crystal ring); `standingStones`, `henge`, `temple`, `giantTree` (Guardian sites); `wizardTowerDark`, `necroCastle` (Legion strongholds); rivers and `bridgeEW` (dry creek), `rocks`, `treesA_*` (battle terrain). **Pointy-top**: the rules core is flat-top odd-q, so the view transposes (see below).
- **InnerDriveStudios Dice Creator**: 3D physics dice including d20s with nice materials (Blue Plasma, Purple Gem for the blue d20 in the logo). Use for the *show*, never the result: roll with the seeded `Mulberry32Dice`, then play a die that lands on that face. Needs a 3D camera layer or render texture over the 2D board.
- **Crystals**: 3D Life Crystal models. Extract the URP package, render to sprites (or a small 3D layer) for Life Crystals and the Heart of Starvos.
- **RPG and MMO UI 11**: use the textures (frames, buttons, slots, bars) as UI Toolkit backgrounds. Skip its uGUI scripts and prefabs: our UI is UI Toolkit.

**Maybe**
- **Dice2.5D**: sprite dice, but d6 and d10 only (no d20). Fine for D6 heals/damage pops.
- **Hexlands LowPoly, NatureStarterKit2**: 3D; clash with the painted 2D hexes.
- **2D Space Kit, DinV, SpaceGUI**: space art. Only the purple nebula backgrounds might work for the Fear Rift or the opening "universe made of Love" scene.

**Don't use for Keepers or gremlins**
- **Hero Knight, Monsters Creatures Fantasy**: pixel art (clashes with painted hexes); the knight's death lies down (losing poses kneel); goblins are green (gremlins are red and black).
- **SpritesArchers**: 3D-rendered chibi, a different style again. Keepers stay layered art from the Customization Catalog.

## Hex orientation
The painted tiles are pointy-top; the rules (and prototypes) are flat-top odd-q. Mirroring a flat-top odd-q map across its diagonal gives exactly a pointy-top odd-r map, so the rules core stays as is (parity tests unchanged) and `HexMapView` draws game hex (c, r) at Tilemap cell (x = r, y = cols - 1 - c); the map builder checks that every drawn hex has exactly the rules' neighbors. Distances, lines, sight and reach are unchanged. The 15x10 sparring field shows as 10 wide x 15 tall; new maps can be authored the other way round.

## Building maps
- Map layouts are data: `Assets/_Project/Data/Maps/*.json` (flat-top rows like the prototypes, plus start hexes).
- `TerrainPalette_Painted.asset` says which tiles and decor stand for each terrain letter. Rocks = boulder outcrops at 2.2x, Fence = corral at 1.3x, start hexes = blue (team A) and green (team B) teleportation circles.
- **Light Keeper → Build Sparring Map** (or batch: `-executeMethod LightKeeper.EditorTools.SparringMapBuilder.BuildBatch`) copies the art, rebuilds `Scenes/Sparring3v3.unity` and saves a screenshot to `TestResults/sparring-3v3.png`.
- Tile sprites sit on their bottom edge, so `HexMapView.HexToWorld` adds `faceOffset` (0, 1.28) to reach the middle of the hex face. Put units and click targets there.
- Decor draws one sorting order above the ground, so the taller tiles in the row in front don't cover it.
