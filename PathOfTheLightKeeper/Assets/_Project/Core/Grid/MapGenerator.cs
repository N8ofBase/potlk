using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;

namespace LightKeeper.Core.Grid
{
    /// <summary>A rolled battle map: rows in the prototype's letters (. T H C R F) and the start hexes.</summary>
    public sealed class GeneratedMap
    {
        public string[] Rows;
        public Hex[] StartA, StartB;
        public int Tries;
    }

    /// <summary>
    /// Rolls a fresh mirror-fair battle field, in the style of the prototype's Sparring Field (hex-3v3.html MAP).
    /// The left half is rolled and mirrored, so both teams get the same ground. Every map keeps these rules:
    /// <list type="bullet">
    /// <item>each side has exactly 2 Fence hexes, next to each other so they make one fence line;</item>
    /// <item>the Dry Creek is one connected stream down the middle;</item>
    /// <item>no Keeper starts on a Tree or touching one (a tree just below is drawn over the Keeper, one just above crowds it);</item>
    /// <item>every hex you can stand on can be walked to from every other.</item>
    /// </list>
    /// Same dice seed, same map, so a map can be saved and replayed by its seed.
    /// </summary>
    public static class MapGenerator
    {
        public const char Grass = '.', Tree = 'T', Hill = 'H', Creek = 'C', Rock = 'R', Fence = 'F';

        public static GeneratedMap Generate(IDice dice, int cols = 15, int rows = 10, int teamSize = 3)
        {
            if (cols % 2 == 0) throw new ArgumentException("cols must be odd so the field mirrors onto itself");
            for (int tries = 1; tries <= 500; tries++)
            {
                var m = TryOnce(dice, cols, rows, teamSize);
                if (m != null && Check(m) == null) { m.Tries = tries; return m; }
            }
            throw new InvalidOperationException("could not roll a valid map");
        }

        static GeneratedMap TryOnce(IDice dice, int cols, int rows, int teamSize)
        {
            var g = new char[rows, cols];
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) g[r, c] = Grass;
            int mid = cols / 2;
            var probe = new HexGrid(Enumerable.Repeat(new string(Grass, cols), rows).ToList());
            T Pick<T>(IList<T> l) => l[dice.Roll(l.Count) - 1];
            void Set(Hex h, char ch) { g[h.R, h.C] = ch; g[h.R, cols - 1 - h.C] = ch; }
            char At(Hex h) => g[h.R, h.C];
            var left = new List<Hex>();
            for (int r = 0; r < rows; r++) for (int c = 0; c < mid; c++) left.Add(new Hex(c, r));

            // Starts: the two edge columns, spread out, on plain grass.
            var starts = new List<Hex>();
            var startSpots = left.Where(h => h.C <= 1 && h.R >= 1 && h.R <= rows - 2).ToList();
            for (int k = 0; k < teamSize; k++)
            {
                var free = startSpots.Where(h => starts.All(s => HexGrid.Distance(s, h) >= 2)).ToList();
                if (free.Count == 0) return null;
                starts.Add(Pick(free));
            }
            starts = starts.OrderBy(h => h.R).ThenBy(h => h.C).ToList();
            var reserved = new HashSet<Hex>(starts);
            // No tree on a start or on any hex touching it.
            var noTree = new HashSet<Hex>(starts);
            foreach (var s in starts) foreach (var n in probe.Neighbors(s)) noTree.Add(n);

            // Dry Creek: one stream that starts on the middle column and runs downhill; mirrored, it stays connected.
            var creek = new List<Hex> { new Hex(mid, 1 + dice.Roll(3)) };
            int len = 4 + dice.Roll(3);
            while (creek.Count < len)
            {
                var cur = creek[creek.Count - 1];
                var next = probe.Neighbors(cur).Where(n => n.C >= mid - 2 && n.C <= mid && n.R >= cur.R && !creek.Contains(n)).ToList();
                if (next.Count == 0) break;
                creek.Add(Pick(next));
            }
            foreach (var h in creek) Set(h, Creek);

            // A hill near the middle, and maybe a shoulder beside it.
            var hillAt = Enumerable.Range(1, rows - 2).Select(r => new Hex(mid, r)).Where(h => At(h) == Grass).ToList();
            if (hillAt.Count > 0)
            {
                var top = Pick(hillAt); Set(top, Hill);
                int more = dice.Roll(3) - 1;
                for (int k = 0; k < more; k++)
                {
                    var side = probe.Neighbors(top).Where(n => n.C < mid && At(n) == Grass).ToList();
                    if (side.Count > 0) Set(Pick(side), Hill);
                }
            }

            // The fence: two hexes side by side on a diagonal, so the rails join into one line.
            var pairs = new List<(Hex a, Hex b)>();
            foreach (var a in left.Where(h => h.C >= 2 && h.C <= mid - 2 && h.R >= 1 && h.R <= rows - 2 && At(h) == Grass && !reserved.Contains(h)))
                foreach (var b in probe.Neighbors(a))
                    if (b.C == a.C + 1 && b.C <= mid - 1 && At(b) == Grass && !reserved.Contains(b)) pairs.Add((a, b));
            pairs.RemoveAll(p => starts.Any(s => HexGrid.Distance(s, p.a) <= 1 || HexGrid.Distance(s, p.b) <= 1)); // not penned in at the start
            if (pairs.Count == 0) return null;
            var fence = Pick(pairs); Set(fence.a, Fence); Set(fence.b, Fence);
            foreach (var n in probe.Neighbors(fence.a).Concat(probe.Neighbors(fence.b))) reserved.Add(n); // a gap round the fence

            // Rocks and trees on the rest of the grass.
            int rocks = dice.Roll(2), trees = 3 + dice.Roll(4);
            for (int k = 0; k < rocks; k++)
            {
                var spots = left.Where(h => At(h) == Grass && !reserved.Contains(h) && !starts.Any(s => HexGrid.Distance(s, h) <= 1)).ToList();
                if (spots.Count > 0) Set(Pick(spots), Rock);
            }
            for (int k = 0; k < trees; k++)
            {
                var spots = left.Where(h => At(h) == Grass && !noTree.Contains(h) && !reserved.Contains(h)).ToList();
                if (spots.Count > 0) Set(Pick(spots), Tree);
            }

            var outRows = new string[rows];
            for (int r = 0; r < rows; r++) { var line = new char[cols]; for (int c = 0; c < cols; c++) line[c] = g[r, c]; outRows[r] = new string(line); }
            return new GeneratedMap
            {
                Rows = outRows, StartA = starts.ToArray(),
                StartB = starts.Select(h => new Hex(cols - 1 - h.C, h.R)).ToArray(),
            };
        }

        /// <summary>How far down a hex is drawn (odd columns sit half a hex lower).</summary>
        static double DrawY(Hex h) => h.R + ((h.C & 1) != 0 ? .5 : 0);

        /// <summary>Checks a map against the rules above. Null means it passes; otherwise the broken rule.</summary>
        public static string Check(GeneratedMap m)
        {
            int rows = m.Rows.Length, cols = m.Rows[0].Length, mid = cols / 2;
            var grid = new HexGrid(m.Rows);
            char At(Hex h) => m.Rows[h.R][h.C];
            var all = new List<Hex>();
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) all.Add(new Hex(c, r));

            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) if (m.Rows[r][c] != m.Rows[r][cols - 1 - c]) return $"not mirrored at {c},{r}";
            foreach (int side in new[] { -1, 1 })
            {
                var f = all.Where(h => At(h) == Fence && Math.Sign(h.C - mid) == side).ToList();
                if (f.Count != 2) return $"{f.Count} fence hexes on one side";
                if (HexGrid.Distance(f[0], f[1]) != 1) return "fence hexes are not joined";
            }
            if (all.Any(h => At(h) == Fence && h.C == mid)) return "fence on the middle column";
            var creek = all.Where(h => At(h) == Creek).ToList();
            if (creek.Count == 0) return "no creek";
            if (Flood(grid, creek[0], h => At(h) == Creek).Count != creek.Count) return "creek is in pieces";
            if (m.StartA.Length != m.StartB.Length) return "teams have different start counts";
            for (int i = 0; i < m.StartA.Length; i++)
                if (m.StartB[i] != new Hex(cols - 1 - m.StartA[i].C, m.StartA[i].R)) return "starts are not mirrored";
            var starts = m.StartA.Concat(m.StartB).ToList();
            if (starts.Distinct().Count() != starts.Count) return "two starts share a hex";
            foreach (var s in starts)
            {
                if (At(s) != Grass) return $"start {s} is on '{At(s)}'";
                foreach (var n in grid.Neighbors(s)) if (At(n) == Tree) return DrawY(n) > DrawY(s) ? $"start {s} is right above a tree" : $"start {s} is next to a tree";
            }
            var open = all.Where(h => !grid.Terrain(h).Block).ToList();
            if (Flood(grid, open[0], h => !grid.Terrain(h).Block).Count != open.Count) return "some ground can't be walked to";
            return null;
        }

        static HashSet<Hex> Flood(HexGrid grid, Hex from, Func<Hex, bool> ok)
        {
            var seen = new HashSet<Hex> { from }; var q = new Queue<Hex>(); q.Enqueue(from);
            while (q.Count > 0) foreach (var n in grid.Neighbors(q.Dequeue())) if (ok(n) && seen.Add(n)) q.Enqueue(n);
            return seen;
        }
    }
}
