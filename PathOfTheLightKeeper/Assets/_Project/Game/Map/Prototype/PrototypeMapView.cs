using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Grid;
using UnityEngine;

namespace LightKeeper.Game.Map.Prototype
{
    /// <summary>
    /// Draws a battle map exactly like prototypes/html/hex-3v3.html draw(): flat-top hexes squashed to 62% height,
    /// the prototype's terrain colors, raised hills, grass tufts, creek lines, and painted trees, rocks and fences.
    /// No asset packs: every shape and color is copied from the SVG code. Same coordinates as the prototype
    /// (flat-top odd-q, 30 px = 1 unit), so no transpose is needed.
    /// </summary>
    [ExecuteAlways, RequireComponent(typeof(MeshFilter), typeof(MeshRenderer))]
    public sealed class PrototypeMapView : MonoBehaviour
    {
        public TextAsset mapJson;
        [Tooltip("Roll a new field each time the map is built (every Play). Off: draw Map Json.")]
        public bool randomMap = true;
        [Tooltip("0 = a new field each time. Any other number always rolls the same field (the Console prints each seed).")]
        public int seed;
        public int LastSeed { get; private set; }
        public bool buildOnAwake = true;
        [Tooltip("Show team rings on the start hexes (units aren't ported yet).")]
        public bool showStarts = true;

        public MapData Map { get; private set; }
        public HexGrid Grid { get; private set; }

        // From the prototype.
        public const float HS = 30f, HW = HS * 1.5f;
        public static readonly float HH = Mathf.Sqrt(3) * HS * 0.62f;
        public const float OX = 40f, OY = 46f;
        static readonly Dictionary<char, string> Fill = new Dictionary<char, string>
        {
            ['.'] = "#a9a85c", ['T'] = "#919d55", ['H'] = "#c9ae74", ['C'] = "#9c8562", ['R'] = "#a0a060", ['F'] = "#a9a85c",
        };
        /// <summary>The Creek Caves' chamber (farluck-battle.html's cave map): stone floor, lava cracks, Glowvine, the seal.</summary>
        static readonly Dictionary<char, string> CaveFill = new Dictionary<char, string>
        {
            ['.'] = "#6a5c52", ['R'] = "#5a4e48", ['L'] = "#c2461e", ['V'] = "#4f7a3a", ['S'] = "#1c1a20",
        };
        /// <summary>Set to draw these rows instead (Farluck's cave fight, Core/Battle/FarluckFight.CaveMap); null for the usual field.</summary>
        [System.NonSerialized] public string[] RowsOverride;   // never saved: a saved empty list would read as a cave with no rows
        static readonly Color Ink = SvgPainter.Hex("#1d140c");

        Mesh mesh;

        void Awake() { if (buildOnAwake && Application.isPlaying) Build(); }

        /// <summary>SVG pixel center of a hex (the prototype's center()).</summary>
        public static Vector2 Center(Hex h) => new Vector2(OX + h.C * HW, OY + h.R * HH + ((h.C & 1) != 0 ? HH / 2 : 0));

        public Vector3 HexToWorld(Hex h) { var p = Center(h); return transform.TransformPoint(new Vector3(p.x / 30f, -p.y / 30f, 0)); }

        static Vector2[] HexPts(float x, float y, float s = HS)
        {
            var p = new Vector2[6];
            for (int i = 0; i < 6; i++) { float a = Mathf.PI / 3 * i; p[i] = new Vector2(x + s * Mathf.Cos(a), y + s * Mathf.Sin(a) * 0.62f); }
            return p;
        }

        bool High(int c, int r) => Map.rows[r][c] == 'H';

        [ContextMenu("Build")]
        public void Build()
        {
            bool cave = RowsOverride != null && RowsOverride.Length > 0;
            if (cave) { Map = new MapData { id = "cave", name = "The Legion's seal", rows = RowsOverride, startA = new HexCoord[0], startB = new HexCoord[0] }; LastSeed = 0; }
            else { Map = MapData.Load(randomMap, seed, mapJson, out var used); LastSeed = used; }
            Grid = Map.ToGrid();
            var P = new SvgPainter();
            var fill = cave ? CaveFill : Fill;

            P.Rect(-400, -300, 1568, 995, SvgPainter.Hex(cave ? "#2a2430" : "#55602e"));
            P.Ellipse(384, 200, 470, 260, SvgPainter.Hex(cave ? "#4a3e3a" : "#7d8740", .55f));

            for (int r = 0; r < Grid.Rows; r++)
            for (int c = 0; c < Grid.Cols; c++)
            {
                var ctr = Center(new Hex(c, r)); float x = ctr.x, y = ctr.y;
                char m = Map.rows[r][c]; bool high = High(c, r); float lf = high ? 7 : 0;
                if (high) P.Polygon(HexPts(x, y + 2), SvgPainter.Hex("#a48a55"));
                P.Shape(HexPts(x, y - lf), SvgPainter.Hex(fill.TryGetValue(m, out var f) ? f : fill['.']), SvgPainter.Hex("#2a2a1066"), 1);
                P.Polygon(HexPts(x, y - lf - 2, HS - 6), new Color(1, 1, 1, .07f));
                if (cave && m == 'L') P.Polygon(HexPts(x, y - 2, HS - 14), SvgPainter.Hex("#ff8a3a", .55f));   // the lava's glow
                if (!cave && (m == '.' || m == 'H'))
                {
                    int q = (c * 7 + r * 13) % 5;
                    var tuft = SvgPainter.Hex("#5f6a2a", .7f);
                    for (int k = 0; k < 2; k++)
                    {
                        var t0 = new Vector2(x - 12 + ((q + k * 3) % 5) * 6, y - lf - 2 + ((q + k) % 3) * 4);
                        P.Segment(t0, t0 + new Vector2(-2, -5), 1.3f, tuft, true);
                        P.Segment(t0, t0 + new Vector2(0, -6), 1.3f, tuft, true);
                        P.Segment(t0, t0 + new Vector2(3, -5), 1.3f, tuft, true);
                    }
                }
                if (m == 'C')
                {   // M x-18,y-2  q 9,-5 18,0  t 18,0
                    var a = new Vector2(x - 18, y - 2); var mid = a + new Vector2(18, 0);
                    var pts = new List<Vector2> { a };
                    pts.AddRange(SvgPainter.Quad(a, a + new Vector2(9, -5), mid));
                    pts.AddRange(SvgPainter.Quad(mid, mid + new Vector2(9, 5), mid + new Vector2(18, 0)));
                    P.Stroke(pts, false, 2, SvgPainter.Hex("#7d6747", .7f));
                }
            }

            // Props and start rings, back to front by y, like the prototype's items list.
            var items = new List<(Hex h, char prop)>();
            for (int r = 0; r < Grid.Rows; r++) for (int c = 0; c < Grid.Cols; c++) if ("TRF".IndexOf(Map.rows[r][c]) >= 0) items.Add((new Hex(c, r), Map.rows[r][c]));
            if (showStarts) { items.AddRange(Map.Starts(true).Select(h => (h, 'A'))); items.AddRange(Map.Starts(false).Select(h => (h, 'B'))); }
            foreach (var it in items.OrderBy(i => Center(i.h).y))
            {
                var ctr = Center(it.h); float x = ctr.x, y = ctr.y - (High(it.h.C, it.h.R) ? 7 : 0);
                switch (it.prop)
                {
                    case 'T': Tree(P, x, y); break;
                    case 'R': Rock(P, x, y); break;
                    case 'F':
                        var mate = Grid.Neighbors(it.h).Where(n => Map.rows[n.R][n.C] == 'F').Select(n => (Hex?)n).FirstOrDefault();
                        if (mate.HasValue) FenceLine(P, new Vector2(x, y), Center(mate.Value) - new Vector2(0, y < ctr.y ? 7 : 0),
                            (it.h.C, it.h.R).CompareTo((mate.Value.C, mate.Value.R)) < 0);
                        else Fence(P, x, y);
                        break;
                    case 'A': case 'B': StartRing(P, x, y, it.prop == 'A' ? "#c9922c" : "#b5462a"); break;
                }
            }

            mesh = P.ToMesh(mesh);
            GetComponent<MeshFilter>().sharedMesh = mesh;
        }

        static void Tree(SvgPainter P, float x, float y)
        {
            var g1 = SvgPainter.Hex("#3a5a2a");
            P.Ellipse(x + 4, y + 6, 20, 7, new Color(0, 0, 0, .2f));
            P.Shape(new[] { new Vector2(x - 4, y + 2), new Vector2(x - 2, y - 16), new Vector2(x + 2, y - 16), new Vector2(x + 4, y + 2) }, SvgPainter.Hex("#5b4026"), Ink, 1.2f);
            P.Circle(x, y - 26, 17, g1, Ink, 1.4f);
            P.Circle(x - 9, y - 20, 10, g1, Ink, 1.2f);
            P.Circle(x + 9, y - 21, 11, g1, Ink, 1.2f);
            P.Circle(x - 2, y - 29, 13, SvgPainter.Hex("#4f7a3a"));
            P.Circle(x - 6, y - 34, 6, SvgPainter.Hex("#6f9a4a", .8f));
        }

        static void Rock(SvgPainter P, float x, float y)
        {
            P.Ellipse(x + 3, y + 7, 22, 6, new Color(0, 0, 0, .2f));
            P.Shape(new[] { new Vector2(x - 20, y + 6), new Vector2(x - 14, y - 14), new Vector2(x + 2, y - 20), new Vector2(x + 18, y - 8), new Vector2(x + 20, y + 6) }, SvgPainter.Hex("#7c7468"), Ink, 1.4f);
            P.Polygon(new[] { new Vector2(x - 14, y - 14), new Vector2(x + 2, y - 20), new Vector2(x + 18, y - 8), new Vector2(x, y - 6) }, SvgPainter.Hex("#958c7e"));
        }

        static void Fence(SvgPainter P, float x, float y)
        {
            var rail = SvgPainter.Hex("#9a7444"); var post = SvgPainter.Hex("#7a5630");
            P.Rect(x - 19, y - 13, 38, 4, rail, Ink, 1);
            P.Rect(x - 19, y - 5, 38, 4, rail, Ink, 1);
            foreach (var dx in new[] { -14f, 0f, 14f }) P.Rect(x + dx - 2.5f, y - 18, 5, 22, post, Ink, 1);
        }

        /// <summary>
        /// One piece of a fence that runs on to the next fence hex: the prototype's rails and posts, turned to point at
        /// the neighbor and reaching half way to it, so the two pieces draw as one unbroken fence line.
        /// </summary>
        static void FenceLine(SvgPainter P, Vector2 p, Vector2 q, bool midPost)
        {
            var rail = SvgPainter.Hex("#9a7444"); var post = SvgPainter.Hex("#7a5630");
            var half = (q - p) / 2; var a = p - half; var b = p + half;
            foreach (var dy in new[] { -11f, -3f })
            {
                var o = new Vector2(0, dy);
                P.Segment(a + o, b + o, 6, Ink);
                P.Segment(a + o, b + o, 4, rail);
            }
            void Post(Vector2 at) => P.Rect(at.x - 2.5f, at.y - 18, 5, 22, post, Ink, 1);
            Post(a); Post(p);
            if (midPost) Post(b);
        }

        static void StartRing(SvgPainter P, float x, float y, string team)
        {   // The prototype's unit base: shadow plus a team-colored ring.
            P.Ellipse(x, y + 4, 17, 7, new Color(0, 0, 0, .2f));
            P.Ellipse(x, y + 4, 19, 8, null, SvgPainter.Hex(team), 3);
        }
    }
}
