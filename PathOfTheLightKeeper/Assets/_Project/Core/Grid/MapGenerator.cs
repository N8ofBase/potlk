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
    /// Rolls a fresh battle field, in the style of the prototype's Sparring Field (hex-3v3.html MAP).
    /// The two halves are rolled on their own, so they look different, but each side gets the same things and
    /// the map is only kept when it plays even. Every map keeps these rules:
    /// <list type="bullet">
    /// <item>each side has exactly 2 Fence hexes, side by side on a diagonal, so they draw as one fence line;</item>
    /// <item>each side has the same number of Trees, Rocks and Hill hexes (the hilltop on the middle column is shared);</item>
    /// <item>the Dry Creek is one connected stream through the middle, split nearly evenly between the sides;</item>
    /// <item>no Keeper starts on a Tree or touching one (a tree just below is drawn over the Keeper, one just above crowds it);</item>
    /// <item>every hex you can stand on can be walked to from every other;</item>
    /// <item>even: both teams are about as far from the hilltop and from cover, and have about as much room to move.</item>
    /// </list>
    /// Same dice seed, same map, so a map can be saved and replayed by its seed.
    /// </summary>
    public static class MapGenerator
    {
        public const char Grass = '.', Tree = 'T', Hill = 'H', Creek = 'C', Rock = 'R', Fence = 'F';

        /// <summary>How far apart the teams may be on each evenness measure (see <see cref="Score"/>).</summary>
        public const double MaxHillGap = 1.0, MaxCoverGap = 1.0;
        public const int MaxRoomGap = 3, RoomMove = 4;

        static readonly int[] Sides = { -1, 1 };

        public static GeneratedMap Generate(IDice dice, int cols = 15, int rows = 10, int teamSize = 3)
        {
            if (cols % 2 == 0) throw new ArgumentException("cols must be odd so the middle column is shared");
            for (int tries = 1; tries <= 2000; tries++)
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
            void Set(Hex h, char ch) => g[h.R, h.C] = ch;
            char At(Hex h) => g[h.R, h.C];
            // How many columns in from its own team's edge a hex is (team A is on the left, team B on the right).
            int FromEdge(Hex h) => h.C < mid ? h.C : cols - 1 - h.C;
            var half = new Dictionary<int, List<Hex>>();
            foreach (int side in Sides)
            {
                half[side] = new List<Hex>();
                for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) if (Math.Sign(c - mid) == side) half[side].Add(new Hex(c, r));
            }

            // Starts: each team's two edge columns, spread out, on plain grass.
            var starts = new Dictionary<int, List<Hex>>();
            var reserved = new HashSet<Hex>();
            var noTree = new HashSet<Hex>();
            foreach (int side in Sides)
            {
                var team = new List<Hex>();
                var spots = half[side].Where(h => FromEdge(h) <= 1 && h.R >= 1 && h.R <= rows - 2).ToList();
                for (int k = 0; k < teamSize; k++)
                {
                    var free = spots.Where(h => team.All(s => HexGrid.Distance(s, h) >= 2)).ToList();
                    if (free.Count == 0) return null;
                    team.Add(Pick(free));
                }
                starts[side] = team.OrderBy(h => h.R).ThenBy(h => h.C).ToList();
                foreach (var s in team) { reserved.Add(s); noTree.Add(s); foreach (var n in probe.Neighbors(s)) noTree.Add(n); }
            }
            var allStarts = starts[-1].Concat(starts[1]).ToList();

            // Dry Creek: one stream that starts on the middle column and wanders downhill near it.
            var creek = new List<Hex> { new Hex(mid, 1 + dice.Roll(3)) };
            int len = 7 + dice.Roll(5);
            while (creek.Count < len)
            {
                var cur = creek[creek.Count - 1];
                var next = probe.Neighbors(cur).Where(n => Math.Abs(n.C - mid) <= 2 && n.R >= cur.R && !creek.Contains(n)).ToList();
                if (next.Count == 0) break;
                creek.Add(Pick(next));
            }
            foreach (var h in creek) Set(h, Creek);

            // A hilltop on the middle column, shared. Maybe a shoulder on each side, never on one side only.
            var hillAt = Enumerable.Range(1, rows - 2).Select(r => new Hex(mid, r)).Where(h => At(h) == Grass).ToList();
            if (hillAt.Count == 0) return null;
            var top = Pick(hillAt); Set(top, Hill);
            if (dice.Roll(2) == 2)
                foreach (int side in Sides)
                {
                    var shoulder = probe.Neighbors(top).Where(n => Math.Sign(n.C - mid) == side && At(n) == Grass).ToList();
                    if (shoulder.Count == 0) return null;
                    Set(Pick(shoulder), Hill);
                }

            // The fences: on each side, two hexes side by side on a diagonal, so the rails join into one line.
            bool FenceOk(Hex h, int side) => Math.Sign(h.C - mid) == side && FromEdge(h) >= 2 && h.R >= 1 && h.R <= rows - 2
                && At(h) == Grass && !reserved.Contains(h) && !allStarts.Any(s => HexGrid.Distance(s, h) <= 1); // not penned in at the start
            foreach (int side in Sides)
            {
                var pairs = new List<(Hex a, Hex b)>();
                foreach (var a in half[side])
                    if (FenceOk(a, side))
                        foreach (var b in probe.Neighbors(a))
                            if (b.C == a.C + 1 && FenceOk(b, side)) pairs.Add((a, b));
                if (pairs.Count == 0) return null;
                var fence = Pick(pairs); Set(fence.a, Fence); Set(fence.b, Fence);
                foreach (var n in probe.Neighbors(fence.a).Concat(probe.Neighbors(fence.b))) reserved.Add(n); // a gap round the fence
            }

            // Rocks and trees: the same number on each side, placed on each side's own grass.
            int rocks = dice.Roll(2), trees = 3 + dice.Roll(4);
            foreach (int side in Sides)
            {
                for (int k = 0; k < rocks; k++)
                {
                    var spots = half[side].Where(h => At(h) == Grass && !reserved.Contains(h) && !allStarts.Any(s => HexGrid.Distance(s, h) <= 1)).ToList();
                    if (spots.Count == 0) return null;
                    Set(Pick(spots), Rock);
                }
                for (int k = 0; k < trees; k++)
                {
                    var spots = half[side].Where(h => At(h) == Grass && !noTree.Contains(h) && !reserved.Contains(h)).ToList();
                    if (spots.Count == 0) return null;
                    Set(Pick(spots), Tree);
                }
            }

            var outRows = new string[rows];
            for (int r = 0; r < rows; r++) { var line = new char[cols]; for (int c = 0; c < cols; c++) line[c] = g[r, c]; outRows[r] = new string(line); }
            return new GeneratedMap { Rows = outRows, StartA = starts[-1].ToArray(), StartB = starts[1].ToArray() };
        }

        /// <summary>How far down a hex is drawn (odd columns sit half a hex lower).</summary>
        static double DrawY(Hex h) => h.R + ((h.C & 1) != 0 ? .5 : 0);

        /// <summary>One team's evenness numbers.</summary>
        public sealed class TeamScore
        {
            public double Hill, Cover; public int Room;
            public override string ToString() => $"hill {Hill:0.00}, cover {Cover:0.00}, room {Room}";
        }

        /// <summary>
        /// Scores a team's starts. Hill: average walking cost to the nearest Hill hex. Cover: average walking cost to
        /// the nearest hex that gives cover (a Tree, or open ground touching a Fence). Room: hexes each Keeper can reach
        /// with Move <see cref="RoomMove"/>, added up.
        /// </summary>
        public static TeamScore Score(HexGrid grid, IList<Hex> starts)
        {
            var all = new List<Hex>();
            for (int r = 0; r < grid.Rows; r++) for (int c = 0; c < grid.Cols; c++) all.Add(new Hex(c, r));
            var hills = all.Where(h => grid.Terrain(h).High).ToList();
            var cover = all.Where(h => grid.Terrain(h).Cover
                || (!grid.Terrain(h).Block && grid.Neighbors(h).Any(n => grid.Terrain(n).LowCover))).ToList();
            double hill = 0, cov = 0; int room = 0;
            foreach (var s in starts)
            {
                var far = grid.Reachable(s, 99).Cost;
                int Walk(Hex h) => h == s ? 0 : far.TryGetValue(h, out var d) ? d : 99;
                hill += hills.Select(Walk).DefaultIfEmpty(99).Min();
                cov += cover.Select(Walk).DefaultIfEmpty(99).Min();
                room += grid.Reachable(s, RoomMove).Cost.Count;
            }
            return new TeamScore { Hill = hill / starts.Count, Cover = cov / starts.Count, Room = room };
        }

        /// <summary>Checks a map against the rules above. Null means it passes; otherwise the broken rule.</summary>
        public static string Check(GeneratedMap m)
        {
            int rows = m.Rows.Length, cols = m.Rows[0].Length, mid = cols / 2;
            var grid = new HexGrid(m.Rows);
            char At(Hex h) => m.Rows[h.R][h.C];
            var all = new List<Hex>();
            for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) all.Add(new Hex(c, r));
            int Count(char ch, int side) => all.Count(h => At(h) == ch && Math.Sign(h.C - mid) == side);

            if (all.Any(h => At(h) == Fence && h.C == mid)) return "fence on the middle column";
            foreach (int side in Sides)
            {
                var f = all.Where(h => At(h) == Fence && Math.Sign(h.C - mid) == side).ToList();
                if (f.Count != 2) return $"{f.Count} fence hexes on one side";
                if (HexGrid.Distance(f[0], f[1]) != 1 || f[0].C == f[1].C) return "fence hexes aren't joined on a diagonal";
            }
            foreach (char ch in new[] { Tree, Rock, Hill })
                if (Count(ch, -1) != Count(ch, 1)) return $"sides have different numbers of '{ch}' ({Count(ch, -1)} and {Count(ch, 1)})";
            var creek = all.Where(h => At(h) == Creek).ToList();
            if (creek.Count == 0) return "no creek";
            if (Flood(grid, creek[0], h => At(h) == Creek).Count != creek.Count) return "creek is in pieces";
            if (Math.Abs(Count(Creek, -1) - Count(Creek, 1)) > 1) return "creek is mostly on one side";

            if (m.StartA.Length != m.StartB.Length) return "teams have different start counts";
            if (m.StartA.Any(s => s.C > 1) || m.StartB.Any(s => s.C < cols - 2)) return "a start isn't on its team's edge";
            var starts = m.StartA.Concat(m.StartB).ToList();
            if (starts.Distinct().Count() != starts.Count) return "two starts share a hex";
            foreach (var s in starts)
            {
                if (At(s) != Grass) return $"start {s} is on '{At(s)}'";
                foreach (var n in grid.Neighbors(s)) if (At(n) == Tree) return DrawY(n) > DrawY(s) ? $"start {s} is right above a tree" : $"start {s} is next to a tree";
            }
            var open = all.Where(h => !grid.Terrain(h).Block).ToList();
            if (Flood(grid, open[0], h => !grid.Terrain(h).Block).Count != open.Count) return "some ground can't be walked to";

            var a = Score(grid, m.StartA); var b = Score(grid, m.StartB);
            if (Math.Abs(a.Hill - b.Hill) > MaxHillGap) return $"uneven: hilltop ({a} vs {b})";
            if (Math.Abs(a.Cover - b.Cover) > MaxCoverGap) return $"uneven: cover ({a} vs {b})";
            if (Math.Abs(a.Room - b.Room) > MaxRoomGap) return $"uneven: room to move ({a} vs {b})";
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
