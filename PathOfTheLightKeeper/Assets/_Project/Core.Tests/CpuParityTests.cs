using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LightKeeper.Core.Battle;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// The computer player must match prototypes/html/hex-3v3.html. cpu.json comes from tools/make_battle_fixtures.mjs,
    /// which runs the prototype's own aiTurn for both teams with seeded dice. CpuAi plays the same bouts and must
    /// write the same log, line for line. If a test fails, the C# is wrong: never edit the fixtures.
    /// </summary>
    public class CpuParityTests
    {
        static RulesData rules;
        static HexGrid grid;
        static List<Hex> startA, startB;

        static List<object> L(object o) => (List<object>)o;
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static int I(object o) => (int)(double)o;
        static string Norm(string s) => Regex.Replace(s, @"\s+", " ").Trim();

        [OneTimeSetUp]
        public void Load()
        {
            rules = RulesData.FromJson(File.ReadAllText(BattleParityTests.RulesPath()));
            var hex = D(MiniJson.Parse(File.ReadAllText(HexGridParityTests.FixturePath("hex.json"))));
            grid = new HexGrid(L(hex["map"]).Cast<string>().ToList());
            var st = D(hex["start"]);
            startA = L(st["A"]).Select(p => new Hex(I(L(p)[0]), I(L(p)[1]))).ToList();
            startB = L(st["B"]).Select(p => new Hex(I(L(p)[0]), I(L(p)[1]))).ToList();
        }

        static KeeperSpec Spec(object o)
        {
            var s = D(o);
            return new KeeperSpec((string)s["lf"], (string)s["role"], (string)s["branch"], I(s["a1"]), I(s["a3"]), RulesData.ParseStat((string)s["l2"]).Value);
        }

        /// <summary>A whole bout with the computer playing both teams.</summary>
        internal static Bout PlayCpuBout(RulesData rules, HexGrid grid, IList<Hex> startA, IList<Hex> startB, IList<KeeperSpec> A, IList<KeeperSpec> B, int seed)
        {
            var b = new Bout(rules, grid, new Mulberry32Dice(seed));
            b.AddTeam("A", A, startA, "Your");
            b.AddTeam("B", B, startB, "Rival");
            var cpu = new CpuAi(b);
            int guard = 0;
            for (var u = b.Advance(); u != null && guard++ < 2000; u = b.Advance()) cpu.TakeTurn(u);
            return b;
        }

        [Test]
        public void CpuBoutsReplayLineForLine()
        {
            var fx = D(MiniJson.Parse(File.ReadAllText(HexGridParityTests.FixturePath("cpu.json"))));
            var misses = new List<string>();
            int boutsChecked = 0, lines = 0;
            foreach (var o in L(fx["bouts"]))
            {
                var e = D(o); int seed = I(e["seed"]);
                var b = PlayCpuBout(rules, grid, startA, startB, L(e["A"]).Select(Spec).ToList(), L(e["B"]).Select(Spec).ToList(), seed + 1);
                var want = L(e["log"]).Select(x => { var d = D(x); return (d["u"] as string ?? "") + ": " + Norm((string)d["t"]); }).ToList();
                var got = b.Log.Select(x => (x.Unit?.Name ?? "") + ": " + Norm(x.Text)).ToList();
                boutsChecked++; lines += want.Count;
                int k = 0; while (k < want.Count && k < got.Count && want[k] == got[k]) k++;
                if (k < want.Count || k < got.Count)
                {
                    misses.Add($"seed {seed}, line {k}:\n  want: {(k < want.Count ? want[k] : "(end)")}\n  got:  {(k < got.Count ? got[k] : "(end)")}\n  before: {(k > 0 ? want[k - 1] : "(start)")}");
                    continue;
                }
                Assert.AreEqual((string)e["winner"], b.Winner, $"seed {seed} winner");
                Assert.AreEqual(I(e["rounds"]), b.Round, $"seed {seed} rounds");
                foreach (var endO in L(e["end"]))
                {
                    var end = D(endO); var u = b.Units.First(x => x.Name == (string)end["name"]);
                    Assert.AreEqual(I(end["life"]), u.Life, $"seed {seed} {u.Name} life");
                    Assert.AreEqual(new Hex(I(end["c"]), I(end["r"])), u.Pos, $"seed {seed} {u.Name} spot");
                }
            }
            Assert.That(misses.Count, Is.EqualTo(0), $"{misses.Count} of {boutsChecked} CPU bouts ({lines} lines) differ from the prototype:\n" + string.Join("\n", misses.Take(8)));
        }

        [Test]
        public void SpotScoreWeights()
        {
            // a lone Keeper with no foe in reach: the score is just cover/high ground minus 0.35 per hex to the nearest foe
            var b = new Bout(rules, grid, new Mulberry32Dice(1));
            var mav = new KeeperSpec("Leyf", "Maverick", rules.Roles["Maverick"].Branches[0], 0, 0, Stat.P);
            var brw = new KeeperSpec("Sapien", "Brawler", rules.Roles["Brawler"].Branches[0], 0, 0, Stat.P);
            var u = b.AddTeam("A", new[] { mav }, startA, "Your")[0];
            var f = b.AddTeam("B", new[] { brw }, startB, "Rival")[0];
            var ai = new CpuAi(b);
            Hex plain = Enumerable.Range(0, grid.Rows).SelectMany(r => Enumerable.Range(0, grid.Cols).Select(c => new Hex(c, r)))
                .First(h => !grid.Terrain(h).Block && !grid.Terrain(h).Cover && !grid.Terrain(h).High && HexGrid.Distance(h, f.Pos) > 9);
            double want = -0.35 * HexGrid.Distance(plain, f.Pos);
            Assert.AreEqual(want, ai.SpotValAt(u, plain), 1e-9);
        }
    }
}
