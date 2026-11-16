using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Grid;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// HexGrid must match prototypes/html/hex-3v3.html exactly. Fixtures come from
    /// tools/make_parity_fixtures.mjs. If a test fails, the C# is wrong: never edit the fixtures to pass.
    /// </summary>
    public class HexGridParityTests
    {
        static Dictionary<string, object> fx;
        static HexGrid grid;

        internal static string FixturePath(string name) =>
            Path.Combine(UnityEngine.Application.dataPath, "_Project", "Core.Tests", "Fixtures", name);

        [OneTimeSetUp]
        public void Load()
        {
            fx = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(FixturePath("hex.json")));
            grid = new HexGrid(L(fx["map"]).Cast<string>().ToList());
        }

        static List<object> L(object o) => (List<object>)o;
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static int I(object o) => (int)(double)o;
        static Hex H(object o) { var a = L(o); return new Hex(I(a[0]), I(a[1])); }
        static string Fmt(IEnumerable<Hex> hs) => "[" + string.Join(" ", hs.Select(h => h.ToString())) + "]";

        /// <summary>Collects mismatches so one run shows the shape of a bug, not just the first case.</summary>
        sealed class Misses
        {
            readonly List<string> list = new List<string>(); int total;
            public void Add(string m) { total++; if (list.Count < 25) list.Add(m); }
            public void AssertNone(string what, int checkedCount)
            {
                Assert.That(total, Is.EqualTo(0), $"{total} of {checkedCount} {what} differ from the prototype:\n" + string.Join("\n", list));
            }
        }

        [Test]
        public void MapSize()
        {
            Assert.That(grid.Cols, Is.EqualTo(I(fx["cols"])));
            Assert.That(grid.Rows, Is.EqualTo(I(fx["rows"])));
        }

        [Test]
        public void ToCubeAndBack()
        {
            var m = new Misses(); var rows = L(fx["toCube"]);
            foreach (var row in rows.Select(D))
            {
                var h = new Hex(I(row["c"]), I(row["r"]));
                var e = L(row["cube"]);
                var cube = HexGrid.ToCube(h);
                if (cube.X != I(e[0]) || cube.Y != I(e[1]) || cube.Z != I(e[2])) m.Add($"toCube {h}: got {cube}, want ({I(e[0])},{I(e[1])},{I(e[2])})");
                if (cube.X + cube.Y + cube.Z != 0) m.Add($"toCube {h}: {cube} doesn't sum to 0");
                if (HexGrid.FromCube(cube) != h) m.Add($"fromCube(toCube {h}) = {HexGrid.FromCube(cube)}");
            }
            m.AssertNone("toCube rows", rows.Count);
        }

        [Test]
        public void Neighbors()
        {
            var m = new Misses(); var rows = L(fx["neighbors"]);
            foreach (var row in rows.Select(D))
            {
                var h = new Hex(I(row["c"]), I(row["r"]));
                var want = L(row["n"]).Select(H).ToList();
                var got = grid.Neighbors(h);
                if (!got.SequenceEqual(want)) m.Add($"neighbors {h}: got {Fmt(got)}, want {Fmt(want)}");
            }
            m.AssertNone("neighbor lists", rows.Count);
        }

        [Test]
        public void Distance()
        {
            var m = new Misses(); var pairs = L(fx["pairs"]);
            foreach (var p in pairs.Select(D))
            {
                Hex a = H(p["a"]), b = H(p["b"]);
                int got = HexGrid.Distance(a, b), want = I(p["dist"]);
                if (got != want) m.Add($"dist {a}->{b}: got {got}, want {want}");
                if (HexGrid.Distance(b, a) != got) m.Add($"dist {a}<->{b} not symmetric");
            }
            m.AssertNone("distances", pairs.Count);
        }

        [Test]
        public void Line()
        {
            var m = new Misses(); var pairs = L(fx["pairs"]);
            foreach (var p in pairs.Select(D))
            {
                Hex a = H(p["a"]), b = H(p["b"]);
                var want = L(p["line"]).Select(H).ToList();
                var got = HexGrid.Line(a, b);
                if (!got.SequenceEqual(want)) m.Add($"line {a}->{b}: got {Fmt(got)}, want {Fmt(want)}");
            }
            m.AssertNone("lines", pairs.Count);
        }

        [Test]
        public void SightAndCover()
        {
            var m = new Misses(); var pairs = L(fx["pairs"]);
            foreach (var p in pairs.Select(D))
            {
                Hex a = H(p["a"]), b = H(p["b"]);
                var s = D(p["sight"]);
                bool wantOk = (bool)s["ok"];
                bool wantCover = wantOk && (bool)s["cover"];
                var got = grid.SightLine(a, b);
                if (got.Ok != wantOk || got.Cover != wantCover)
                    m.Add($"sight {a}->{b}: got ok={got.Ok} cover={got.Cover}, want ok={wantOk} cover={wantCover}");
            }
            m.AssertNone("sight checks", pairs.Count);
        }

        [Test]
        public void ReachCosts()
        {
            var m = new Misses(); var sets = L(fx["reach"]);
            foreach (var set in sets.Select(D))
            {
                var from = H(set["from"]); int budget = I(set["budget"]);
                var want = D(set["cost"]).ToDictionary(kv => kv.Key, kv => I(kv.Value));
                var got = grid.Reachable(from, budget).Cost.ToDictionary(kv => kv.Key.ToString(), kv => kv.Value);
                foreach (var kv in want)
                    if (!got.TryGetValue(kv.Key, out var g)) m.Add($"reach {from} budget {budget}: missing {kv.Key} (cost {kv.Value})");
                    else if (g != kv.Value) m.Add($"reach {from} budget {budget}: {kv.Key} costs {g}, want {kv.Value}");
                foreach (var k in got.Keys.Except(want.Keys))
                    m.Add($"reach {from} budget {budget}: extra hex {k} (cost {got[k]})");
            }
            m.AssertNone("reach sets", sets.Count);
        }

        [Test]
        public void SparringMapDataMatchesPrototype()
        {
            var path = Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data", "Maps", "sparring-3v3.json");
            var map = D(MiniJson.Parse(File.ReadAllText(path)));
            Assert.That(string.Join("\n", L(map["rows"])), Is.EqualTo(string.Join("\n", L(fx["map"]))), "map rows");
            var start = D(fx["start"]);
            foreach (var (team, key) in new[] { ("A", "startA"), ("B", "startB") })
            {
                var want = L(start[team]).Select(H).ToList();
                var got = L(map[key]).Select(D).Select(o => new Hex(I(o["c"]), I(o["r"]))).ToList();
                Assert.That(got.SequenceEqual(want), Is.EqualTo(true), $"start {team}: {Fmt(got)} vs {Fmt(want)}");
            }
        }

        // ---------------------------------------------------------------- rules the fixtures don't cover

        [Test]
        public void ReachPathsWalkBackToStart()
        {
            var from = new Hex(1, 3);
            var R = grid.Reachable(from, 6);
            foreach (var kv in R.Cost)
            {
                var path = R.PathTo(kv.Key);
                Assert.That(path.Last(), Is.EqualTo(kv.Key));
                Assert.That(HexGrid.Distance(from, path[0]), Is.EqualTo(1));
                for (int i = 1; i < path.Count; i++) Assert.That(HexGrid.Distance(path[i - 1], path[i]), Is.EqualTo(1));
                Assert.That(path.Sum(h => grid.Terrain(h).Cost), Is.EqualTo(kv.Value), $"path cost to {kv.Key}");
            }
        }

        [Test]
        public void ReachSkipsOccupiedAndLightStepCostsOne()
        {
            var from = new Hex(1, 3);
            var blocker = new Hex(2, 3);
            var R = grid.Reachable(from, 4, h => h == blocker);
            Assert.That(R.Contains(blocker), Is.False);
            Assert.That(R.Contains(from), Is.False, "start hex is never in the result");

            var light = grid.Reachable(from, 3, lightStep: true);
            foreach (var kv in light.Cost) Assert.That(kv.Value, Is.GreaterThanOrEqualTo(HexGrid.Distance(from, kv.Key)));
            // (1,4) is Trees: 2 to walk normally, 1 with Light Step.
            Assert.That(grid.Reachable(from, 3).Cost[new Hex(1, 4)], Is.EqualTo(2));
            Assert.That(light.Cost[new Hex(1, 4)], Is.EqualTo(1));
            Assert.That(light.Cost.Values.Max(), Is.LessThanOrEqualTo(3));
        }

        [Test]
        public void CubeRoundUsesJsHalfUp()
        {
            // JS rounds (0.5, -0.5, 0) to (1, -0, 0) then fixes y: (1, -1, 0). C# Math.Round (to even) would give (0, 0, 0).
            Assert.That(HexGrid.CubeRound(0.5, -0.5, 0), Is.EqualTo(new Cube(1, -1, 0)));
        }
    }
}
