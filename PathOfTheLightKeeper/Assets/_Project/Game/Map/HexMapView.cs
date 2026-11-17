using System.Collections.Generic;
using LightKeeper.Core.Grid;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LightKeeper.Game.Map
{
    /// <summary>
    /// Draws a battle map with the painted pointy-top hexes. The rules (Core.HexGrid) are flat-top odd-q, like the
    /// prototypes; mirroring that across the diagonal gives a pointy-top odd-r map, so game hex (c, r) is drawn at
    /// Tilemap cell (x = r, y = maxC - c). Neighbors, distance, sight and reach are untouched by this.
    /// The view only draws: it never rolls dice or changes rules.
    /// </summary>
    [ExecuteAlways]
    public sealed class HexMapView : MonoBehaviour
    {
        public TextAsset mapJson;
        [Tooltip("Roll a new field each time the map is built (every Play). Off: draw Map Json.")]
        public bool randomMap = true;
        [Tooltip("0 = a new field each time. Any other number always rolls the same field (the Console prints each seed).")]
        public int seed;
        public int LastSeed { get; private set; }
        public TerrainPalette palette;
        public Tilemap ground;
        [Tooltip("Parent for decor and start markers (sorted by y with the tiles).")]
        public Transform decorRoot;
        public bool buildOnAwake = true;

        public MapData Map { get; private set; }
        public HexGrid Grid { get; private set; }

        void Awake() { if (buildOnAwake && Application.isPlaying) Build(); }

        /// <summary>Tilemap cell for a game hex.</summary>
        public Vector3Int ToCell(Hex h) => new Vector3Int(h.R, Grid.Cols - 1 - h.C, 0);

        /// <summary>Game hex for a Tilemap cell (for clicks).</summary>
        public Hex FromCell(Vector3Int cell) => new Hex(Grid.Cols - 1 - cell.y, cell.x);

        [Tooltip("From a tile's anchor (the bottom of its painted sprite) up to the middle of the hex face.")]
        public Vector3 faceOffset = new Vector3(0, 1.28f, 0);

        /// <summary>Where Unity anchors the tile sprite (its bottom edge). Tiles sort by this point.</summary>
        public Vector3 HexAnchorWorld(Hex h) => ground.GetCellCenterWorld(ToCell(h));

        /// <summary>Middle of the painted hex face: where units, markers and clicks belong.</summary>
        public Vector3 HexToWorld(Hex h) => HexAnchorWorld(h) + faceOffset;

        public Hex WorldToHex(Vector3 world) => FromCell(ground.WorldToCell(world - faceOffset));

        [ContextMenu("Build")]
        public void Build()
        {
            Map = MapData.Load(randomMap, seed, mapJson, out var used); LastSeed = used;
            Grid = Map.ToGrid();

            ground.ClearAllTiles();
            ClearDecor();

            for (int r = 0; r < Grid.Rows; r++)
            for (int c = 0; c < Grid.Cols; c++)
            {
                var h = new Hex(c, r);
                char sym = Map.rows[r][c];
                var e = palette.Find(sym) ?? palette.Find('.');
                ground.SetTile(ToCell(h), TerrainPalette.Pick(e.tiles, c, r));
                var d = TerrainPalette.Pick(e.decor, c, r);
                if (d != null) AddDecor(d, h, sym.ToString(), e.decorScale);
            }
            foreach (var h in Map.Starts(true)) AddDecor(palette.startMarkerA, h, "Start A");
            foreach (var h in Map.Starts(false)) AddDecor(palette.startMarkerB, h, "Start B");
        }

        void AddDecor(Sprite s, Hex h, string label, float scale = 1f)
        {
            if (s == null) return;
            // Decor draws one order above the ground (small sprites, so the row in front rarely needs to cover them);
            // among themselves they still sort by y. The sprite sits on the middle of the hex face.
            var go = new GameObject($"{label} {h}");
            go.transform.SetParent(decorRoot, false);
            go.transform.position = HexToWorld(h);
            go.transform.localScale = Vector3.one * scale;
            var gr = ground.GetComponent<TilemapRenderer>();
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s;
            sr.sortingLayerID = gr.sortingLayerID;
            sr.sortingOrder = gr.sortingOrder + 1;
        }

        void ClearDecor()
        {
            var kids = new List<GameObject>();
            foreach (Transform t in decorRoot) kids.Add(t.gameObject);
            foreach (var k in kids)
                if (Application.isPlaying) Destroy(k); else DestroyImmediate(k);
        }
    }
}
