# Asset Store packs

The packs below are in `PathOfTheLightKeeper/Assets/` on N8's PC but are **not in git** (about 1.4 GB, more than the free LFS quota). `.gitignore` tracks only `_Project`, `Scenes`, `Settings` and `Welcome` under `Assets/`, so new packs stay out automatically.

## Using art from a pack
1. Check it against the art rules first (`references/00-canon-rules.md`, `references/art/art-rules.md`): every skin has color, no tails, hoods and masks only if they look good, plague gremlins red and black. Asset Store packs fall under the Unity Asset Store EULA (fine for a commercial game; don't redistribute the raw pack).
2. Copy only the files you use into `Assets/_Project/Art/<Pack name>/`. Copy them inside Unity (Ctrl+D, then move) so references and `.meta` GUIDs stay right.
3. Add a line to `Assets/_Project/Art/CREDITS.md`: pack, publisher, Asset Store link, files used.
4. Commit. PNG and other big files go through LFS (`.gitattributes`).

Nothing from a pack is used yet.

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
