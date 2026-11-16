using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Grid;
using LightKeeper.Game.Map;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.Tilemaps;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Builds Scenes/Sparring3v3.unity from Data/Maps/sparring-3v3.json and the painted hex art.
    /// Copies only the art it uses out of the Asset Store packs into Art/Hexes (see docs/asset-packs.md).
    /// Menu: Light Keeper → Build Sparring Map. Batch: -executeMethod LightKeeper.EditorTools.SparringMapBuilder.BuildBatch
    /// </summary>
    public static class SparringMapBuilder
    {
        const string Basic = "Assets/Hex Terrain Basic";
        const string Medieval = "Assets/Hex Medieval Fantasy Locations";
        const string ArtDir = "Assets/_Project/Art/Hexes/Baumgart";
        const string TileDir = "Assets/_Project/Art/Hexes/Tiles";
        const string PalettePath = "Assets/_Project/Data/TerrainPalette_Painted.asset";
        const string MapPath = "Assets/_Project/Data/Maps/sparring-3v3.json";
        const string ScenePath = "Assets/_Project/Scenes/Sparring3v3.unity";

        // Same grid as the pack's example scene: pointy-top hexes 2.56 units wide, sprites sit on their bottom edge.
        static readonly Vector3 CellSize = new Vector3(2.56f, 2.56f, 0);
        static readonly Vector3 TileAnchor = new Vector3(0, -0.64f, 0);

        static readonly (char sym, string[] tiles, string[] decor, float scale)[] Terrain =
        {
            ('.', Seq(Basic + "/Tiles/hexPlains", 4), new string[0], 1f),
            ('T', Seq(Basic + "/Tiles/hexForestBroadleaf", 4), new string[0], 1f),
            ('H', Seq(Basic + "/Tiles/hexHills", 4), new string[0], 1f),
            ('C', Seq(Basic + "/Tiles/hexDirt", 4), new string[0], 1f),
            ('R', Seq(Basic + "/Tiles/hexPlains", 4), Seq(Basic + "/Decor/outcrop", 5), 2.2f),
            ('F', Seq(Basic + "/Tiles/hexPlains", 4), new[] { Medieval + "/Decor/corral01.png" }, 1.3f),
        };
        const string MarkerA = Medieval + "/Decor/teleportationCircle00_blue.png";
        const string MarkerB = Medieval + "/Decor/teleportationCircle00_green.png";

        static string[] Seq(string stem, int n) => Enumerable.Range(0, n).Select(i => $"{stem}{i:00}.png").ToArray();

        [MenuItem("Light Keeper/Build Sparring Map")]
        public static void BuildMenu() => Build(Path.GetFullPath("../TestResults/sparring-3v3.png"));

        public static void BuildBatch()
        {
            try { Build(Path.GetFullPath("../TestResults/sparring-3v3.png")); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build(string screenshotPath)
        {
            // New scene first: NewScene unloads unused assets, which would drop freshly made tiles.
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Directory.CreateDirectory(ArtDir); Directory.CreateDirectory(TileDir);
            AssetDatabase.Refresh();

            // 1. Art: copy what we use, make a Tile for each base hex.
            var palette = AssetDatabase.LoadAssetAtPath<TerrainPalette>(PalettePath);
            if (palette == null) { palette = ScriptableObject.CreateInstance<TerrainPalette>(); AssetDatabase.CreateAsset(palette, PalettePath); }
            palette.entries = Terrain.Select(t => new TerrainPalette.Entry
            {
                symbol = t.sym,
                tiles = t.tiles.Select(MakeTile).ToArray(),
                decor = t.decor.Select(CopySprite).ToArray(),
                decorScale = t.scale,
            }).ToArray();
            palette.startMarkerA = CopySprite(MarkerA);
            palette.startMarkerB = CopySprite(MarkerB);
            EditorUtility.SetDirty(palette);
            AssetDatabase.SaveAssets();

            // 2. Scene. Reload the palette: opening a scene can unload assets made earlier in this session.
            palette = AssetDatabase.LoadAssetAtPath<TerrainPalette>(PalettePath);

            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;
            light.intensity = 1f;

            var gridGo = new GameObject("Hex Grid");
            var grid = gridGo.AddComponent<Grid>();
            grid.cellLayout = GridLayout.CellLayout.Hexagon;
            grid.cellSwizzle = GridLayout.CellSwizzle.XYZ;
            grid.cellSize = CellSize;

            var groundGo = new GameObject("Ground");
            groundGo.transform.SetParent(gridGo.transform, false);
            var tilemap = groundGo.AddComponent<Tilemap>();
            tilemap.tileAnchor = TileAnchor;
            var tr = groundGo.AddComponent<TilemapRenderer>();
            tr.mode = TilemapRenderer.Mode.Individual; // each hex sorts by y, so lower rows overlap the row behind
            tr.sortOrder = TilemapRenderer.SortOrder.TopLeft;

            var decor = new GameObject("Decor").transform;
            decor.SetParent(gridGo.transform, false);

            var view = gridGo.AddComponent<HexMapView>();
            view.mapJson = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            view.palette = palette;
            view.ground = tilemap;
            view.decorRoot = decor;
            view.Build();
            var probe = palette.Find('.').tiles[0];
            Debug.Log($"[SparringMapBuilder] tiles placed: {tilemap.GetUsedTilesCount()}, bounds {tilemap.cellBounds}, probe tile {(probe ? probe.name : "NULL")} ({probe?.GetType().Name})");

            CheckAdjacency(view);

            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.16f, 0.13f, 0.10f);
            FrameCamera(cam, view, 1080f / 1350f);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            // 3. Screenshot so the look can be checked without opening the Editor.
            Directory.CreateDirectory(Path.GetDirectoryName(screenshotPath));
            Capture(cam, 1080, 1350, screenshotPath);
            Debug.Log($"[SparringMapBuilder] built {ScenePath}, screenshot {screenshotPath}");
        }

        /// <summary>The drawn board must have exactly the rules' neighbors, or the transpose is wrong.</summary>
        static void CheckAdjacency(HexMapView view)
        {
            var g = view.Grid;
            float near = CellSize.x * 1.02f;
            int bad = 0;
            for (int r = 0; r < g.Rows; r++)
            for (int c = 0; c < g.Cols; c++)
            {
                var h = new Hex(c, r);
                var want = new HashSet<Hex>(g.Neighbors(h));
                var got = new HashSet<Hex>();
                for (int r2 = 0; r2 < g.Rows; r2++)
                for (int c2 = 0; c2 < g.Cols; c2++)
                {
                    var o = new Hex(c2, r2);
                    if (o != h && Vector3.Distance(view.HexToWorld(h), view.HexToWorld(o)) < near) got.Add(o);
                }
                if (!got.SetEquals(want)) { bad++; if (bad < 5) Debug.LogError($"hex {h}: drawn neighbors {string.Join(" ", got)} vs rules {string.Join(" ", want)}"); }
                if (view.FromCell(view.ToCell(h)) != h) throw new Exception($"cell round trip failed for {h}");
            }
            if (bad > 0) throw new Exception($"{bad} hexes have drawn neighbors that differ from the rules");
            Debug.Log("[SparringMapBuilder] drawn neighbors match the rules for every hex");
        }

        static void FrameCamera(Camera cam, HexMapView view, float aspect)
        {
            var b = new Bounds(view.HexToWorld(new Hex(0, 0)), Vector3.zero);
            foreach (var r in view.GetComponentsInChildren<Renderer>()) b.Encapsulate(r.bounds);
            cam.transform.position = new Vector3(b.center.x, b.center.y, -10);
            cam.orthographicSize = Mathf.Max(b.extents.y, b.extents.x / aspect) * 1.04f;
        }

        static void Capture(Camera cam, int w, int h, string path)
        {
            var rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev;
            cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static Sprite CopySprite(string src)
        {
            var dst = $"{ArtDir}/{Path.GetFileName(src)}";
            if (AssetDatabase.LoadAssetAtPath<Sprite>(dst) == null)
            {
                if (!AssetDatabase.CopyAsset(src, dst)) throw new FileNotFoundException("could not copy " + src);
                AssetDatabase.ImportAsset(dst);
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(dst) ?? throw new Exception("no sprite in " + dst);
        }

        static TileBase MakeTile(string src)
        {
            var path = $"{TileDir}/{Path.GetFileNameWithoutExtension(src)}.asset";
            var tile = AssetDatabase.LoadAssetAtPath<Tile>(path);
            if (tile == null) { tile = ScriptableObject.CreateInstance<Tile>(); AssetDatabase.CreateAsset(tile, path); }
            tile.sprite = CopySprite(src);
            tile.colliderType = Tile.ColliderType.None;
            EditorUtility.SetDirty(tile);
            return tile;
        }
    }
}
