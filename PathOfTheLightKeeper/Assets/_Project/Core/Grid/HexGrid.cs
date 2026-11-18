using System;
using System.Collections.Generic;

namespace LightKeeper.Core.Grid
{
    /// <summary>Line-of-sight result. Cover only counts when OK.</summary>
    public readonly struct Sight
    {
        public readonly bool Ok, Cover;
        public Sight(bool ok, bool cover) { Ok = ok; Cover = cover; }
    }

    /// <summary>Movement range from Dijkstra: cost to each reachable hex, and the step that led there.</summary>
    public sealed class Reach
    {
        public Hex From { get; }
        public IReadOnlyDictionary<Hex, int> Cost => cost;
        internal readonly Dictionary<Hex, int> cost = new Dictionary<Hex, int>();
        internal readonly Dictionary<Hex, Hex> prev = new Dictionary<Hex, Hex>();
        internal Reach(Hex from) { From = from; }

        public bool Contains(Hex h) => cost.ContainsKey(h);

        /// <summary>Steps from (not including) From to h, or an empty list if h isn't reachable.</summary>
        public List<Hex> PathTo(Hex h)
        {
            var path = new List<Hex>();
            if (!cost.ContainsKey(h)) return path;
            for (var k = h; k != From; k = prev[k]) path.Insert(0, k);
            return path;
        }
    }

    /// <summary>
    /// Flat-top hex map in odd-q offset storage with cube math. Every formula is a straight port of
    /// prototypes/html/hex-3v3.html (see references/battle/battle-rules.md); parity tests hold it to that.
    /// </summary>
    public sealed class HexGrid
    {
        public int Cols { get; }
        public int Rows { get; }
        readonly TerrainType[] cells;

        // Neighbor offsets by column parity, in the prototype's order (order matters for ties).
        static readonly int[][,] Dirs =
        {
            new[,] { { +1, 0 }, { +1, -1 }, { 0, -1 }, { -1, -1 }, { -1, 0 }, { 0, +1 } },
            new[,] { { +1, +1 }, { +1, 0 }, { 0, -1 }, { -1, 0 }, { -1, +1 }, { 0, +1 } },
        };

        public HexGrid(IReadOnlyList<string> rows, IReadOnlyDictionary<char, TerrainType> terrain = null)
        {
            if (rows == null || rows.Count == 0) throw new ArgumentException("map needs at least one row");
            terrain = terrain ?? TerrainType.Standard;
            Rows = rows.Count; Cols = rows[0].Length;
            cells = new TerrainType[Cols * Rows];
            for (int r = 0; r < Rows; r++)
            {
                if (rows[r].Length != Cols) throw new ArgumentException($"row {r} is {rows[r].Length} wide, expected {Cols}");
                for (int c = 0; c < Cols; c++)
                    cells[r * Cols + c] = terrain.TryGetValue(rows[r][c], out var t) ? t : throw new ArgumentException($"unknown terrain '{rows[r][c]}' at {c},{r}");
            }
        }

        public bool InBounds(Hex h) => h.C >= 0 && h.R >= 0 && h.C < Cols && h.R < Rows;

        /// <summary>Terrain at h. Off the map reads as Grass, like the prototype's ter().</summary>
        public TerrainType Terrain(Hex h) => InBounds(h) ? cells[h.R * Cols + h.C] : TerrainType.Grass;

        // ---------------------------------------------------------------- cube math

        public static Cube ToCube(Hex h)
        {
            int x = h.C, z = h.R - (h.C - (h.C & 1)) / 2;
            return new Cube(x, -x - z, z);
        }

        public static Hex FromCube(Cube c) => new Hex(c.X, c.Z + (c.X - (c.X & 1)) / 2);

        public static int Distance(Hex a, Hex b)
        {
            Cube A = ToCube(a), B = ToCube(b);
            return Math.Max(Math.Abs(A.X - B.X), Math.Max(Math.Abs(A.Y - B.Y), Math.Abs(A.Z - B.Z)));
        }

        /// <summary>On-map neighbors, in the prototype's direction order.</summary>
        public List<Hex> Neighbors(Hex h)
        {
            var d = Dirs[h.C & 1];
            var list = new List<Hex>(6);
            for (int i = 0; i < 6; i++)
            {
                var n = new Hex(h.C + d[i, 0], h.R + d[i, 1]);
                if (InBounds(n)) list.Add(n);
            }
            return list;
        }

        /// <summary>JS Math.round: halves round up (toward +∞). C# Math.Round would round to even.</summary>
        static double JsRound(double v) => Math.Floor(v + 0.5);

        public static Cube CubeRound(double x, double y, double z)
        {
            double rx = JsRound(x), ry = JsRound(y), rz = JsRound(z);
            double dx = Math.Abs(rx - x), dy = Math.Abs(ry - y), dz = Math.Abs(rz - z);
            if (dx > dy && dx > dz) rx = -ry - rz;
            else if (dy > dz) ry = -rx - rz;
            else rz = -rx - ry;
            return new Cube((int)rx, (int)ry, (int)rz);
        }

        /// <summary>Hexes from a to b inclusive. The +1e-6, +1e-6, -2e-6 nudge breaks ties exactly like the prototype.</summary>
        public static List<Hex> Line(Hex a, Hex b)
        {
            int n = Distance(a, b);
            Cube A = ToCube(a), B = ToCube(b);
            var outList = new List<Hex>(n + 1);
            for (int i = 0; i <= n; i++)
            {
                double t = n != 0 ? (double)i / n : 0;
                outList.Add(FromCube(CubeRound(
                    A.X + (B.X - A.X) * t + 1e-6,
                    A.Y + (B.Y - A.Y) * t + 1e-6,
                    A.Z + (B.Z - A.Z) * t - 2e-6)));
            }
            return outList;
        }

        /// <summary>
        /// Rocks strictly between a and b block sight. Cover comes from Trees or Fence on the line next to the
        /// target, or Trees under the target, and only counts when a and b are more than 1 hex apart.
        /// </summary>
        public Sight SightLine(Hex a, Hex b)
        {
            var L = Line(a, b);
            bool cover = false;
            for (int i = 1; i < L.Count - 1; i++)
            {
                var t = Terrain(L[i]);
                if (t.BlocksSight) return new Sight(false, false);
                if ((t.LowCover || t.Cover) && Distance(L[i], b) == 1) cover = true;
            }
            if (Terrain(b).Cover) cover = true;
            return new Sight(true, cover && Distance(a, b) > 1);
        }

        // ---------------------------------------------------------------- movement

        /// <summary>
        /// Dijkstra with terrain costs, capped by budget. Skips blocked hexes and any hex where occupied() is true.
        /// Light Step makes every step cost 1. The start hex is not in the result.
        /// Ties pop in insertion order, matching the prototype's stable sort + shift, so paths match too.
        /// </summary>
        public Reach Reachable(Hex from, int budget, Func<Hex, bool> occupied = null, bool lightStep = false)
        {
            var R = new Reach(from);
            R.cost[from] = 0;
            var q = new List<(int d, Hex h)> { (0, from) };
            while (q.Count > 0)
            {
                int bi = 0;
                for (int i = 1; i < q.Count; i++) if (q[i].d < q[bi].d) bi = i;
                var (d, cur) = q[bi];
                q.RemoveAt(bi);
                foreach (var nb in Neighbors(cur))
                {
                    var t = Terrain(nb);
                    if (t.Block || (occupied != null && occupied(nb))) continue;
                    int nd = d + (lightStep ? 1 : t.Cost);
                    if (nd > budget) continue;
                    if (nd < (R.cost.TryGetValue(nb, out var old) ? old : 99))
                    {
                        R.cost[nb] = nd; R.prev[nb] = cur; q.Add((nd, nb));
                    }
                }
            }
            R.cost.Remove(from);
            return R;
        }
    }
}
