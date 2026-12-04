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
    /// Farluck Farm's fights must match prototypes/html/farluck-battle.html. farluck-fights.json comes from
    /// tools/make_farluck_fight_fixtures.mjs, which runs the prototype's own fight code (the shed, the spring well, the
    /// garden and Rotfang) with seeded dice and its CPU on both sides. FarluckFight and CpuAi play the same bouts and
    /// must write the same log, line for line. If a test fails, the C# is wrong: never edit the fixtures.
    /// </summary>
    public class FarluckFightParityTests
    {
        static RulesData rules;
        static Dictionary<string, object> fx;
        static HexGrid grid;

        static List<object> L(object o) => (List<object>)o;
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static int I(object o) => (int)(double)o;
        static string Norm(string s) => Regex.Replace(s, @"\s+", " ").Trim();

        [OneTimeSetUp]
        public void Load()
        {
            rules = RulesData.FromJson(File.ReadAllText(BattleParityTests.RulesPath()));
            fx = D(MiniJson.Parse(File.ReadAllText(HexGridParityTests.FixturePath("farluck-fights.json"))));
            grid = new HexGrid(L(fx["map"]).Cast<string>().ToList());
        }

        internal static (Bout b, FarluckFight f) Play(RulesData rules, HexGrid grid, string lf, string role, string fight, int ab, int seed, int level = 1, int fear = 0, bool curse = false, string feature = null)
        {
            var b = new Bout(rules, FarluckFight.UsesCaveMap(fight) ? new HexGrid(FarluckFight.CaveMap.ToList()) : grid, new Mulberry32Dice(seed));
            var R = rules.Roles[role];
            var f = new FarluckFight(rules, b, new KeeperSpec(lf, role, R.Branches[0], ab, 0, R.Main), fight, null, level, fear, curse, feature);
            var cpu = new CpuAi(b);
            int guard = 0;
            for (var u = b.Advance(); u != null && guard++ < 2000; u = b.Advance()) f.TakeTurn(u, cpu);
            return (b, f);
        }

        [Test]
        public void FightsReplayLineForLine()
        {
            var misses = new List<string>();
            int bouts = 0, lines = 0;
            foreach (var o in L(fx["bouts"]))
            {
                var e = D(o); int seed = I(e["seed"]); var cfg = D(e["cfg"]);
                string fight = (string)cfg["fight"], where = $"{fight} seed {seed} ({cfg["role"]})";
                if (e["map"] is List<object> mp) CollectionAssert.AreEqual(mp.Cast<string>().ToList(), FarluckFight.CaveMap, where + " cave map");
                var (b, f) = Play(rules, grid, (string)cfg["lf"], (string)cfg["role"], fight, I(cfg["ab"]), seed,
                    cfg.TryGetValue("level", out var lv) ? I(lv) : 1, cfg.TryGetValue("fear", out var fr) ? I(fr) : 0, cfg.TryGetValue("curse", out var cu) && (bool)cu, cfg.TryGetValue("feature", out var ft) ? ft as string : null);
                var want = L(e["log"]).Select(x => { var d = D(x); return (d["u"] as string ?? "") + ": " + Norm((string)d["t"]); }).ToList();
                var got = b.Log.Select(x => (x.Unit?.Name ?? "") + ": " + Norm(x.Text)).ToList();
                bouts++; lines += want.Count;
                int k = 0; while (k < want.Count && k < got.Count && want[k] == got[k]) k++;
                if (k < want.Count || k < got.Count)
                {
                    misses.Add($"{where}, line {k}:\n  want: {(k < want.Count ? want[k] : "(end)")}\n  got:  {(k < got.Count ? got[k] : "(end)")}\n  before: {(k > 0 ? want[k - 1] : "(start)")}");
                    continue;
                }
                Assert.AreEqual((bool)e["won"], f.Won, where + " won");
                Assert.AreEqual(I(e["rounds"]), b.Round, where + " rounds");
                if (e.TryGetValue("fear", out var fe) && fe != null) Assert.AreEqual(I(fe), f.Fear, where + " Fear");
                if (e["plots"] is List<object> plots) CollectionAssert.AreEqual(plots.Select(I).ToList(), f.Plots.Select(p => p.Left).ToList(), where + " plots");
                foreach (var endO in L(e["end"]))
                {
                    var end = D(endO); var u = b.Units.First(x => x.Name == (string)end["name"]);
                    Assert.AreEqual(I(end["life"]), u.Life, $"{where} {u.Name} life");
                    Assert.AreEqual(new Hex(I(end["c"]), I(end["r"])), u.Pos, $"{where} {u.Name} spot");
                }
            }
            Assert.That(misses.Count, Is.EqualTo(0), $"{misses.Count} of {bouts} Farluck fights ({lines} lines) differ from the prototype:\n" + string.Join("\n", misses.Take(8)));
            Assert.AreEqual(150, bouts);
        }
    }
}
