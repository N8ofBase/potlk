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
    /// The battle rules must match prototypes/html/hex-3v3.html. units.json and battle.json come from
    /// tools/make_battle_fixtures.mjs, which runs the prototype's own combat code with seeded dice and a fixed policy.
    /// Policy() below mirrors that policy step for step. If a test fails, the C# is wrong: never edit the fixtures.
    /// </summary>
    public class BattleParityTests
    {
        static RulesData rules;
        static HexGrid grid;
        static List<Hex> startA, startB;

        static string Fixture(string name) => File.ReadAllText(HexGridParityTests.FixturePath(name));
        internal static string RulesPath() =>
            Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data", "Rules", "rules.json");
        static List<object> L(object o) => (List<object>)o;
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static int I(object o) => (int)(double)o;

        [OneTimeSetUp]
        public void Load()
        {
            rules = RulesData.FromJson(File.ReadAllText(RulesPath()));
            var hex = D(MiniJson.Parse(Fixture("hex.json")));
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

        [Test]
        public void RulesDataLoads()
        {
            Assert.AreEqual(5, rules.Lifeforms.Count);
            Assert.AreEqual(5, rules.Roles.Count);
            Assert.AreEqual(60, rules.Abilities.Count);
            Assert.AreEqual(15, rules.Combos.Count);
            Assert.AreEqual(2, rules.TierCooldown[3]);
            var hug = rules.Ability("Brawler", "Que Bao", 3, 1);
            Assert.AreEqual("Calming Hug", hug.Name);
            Assert.AreEqual(2, hug.On.Root);
        }

        [Test]
        public void EveryBuildMatchesPrototype()
        {
            var bout = new Bout(rules, grid, new Mulberry32Dice(1));
            int n = 0;
            foreach (var o in L(MiniJson.Parse(Fixture("units.json"))))
            {
                var e = D(o); var st = D(e["st"]);
                var u = bout.BuildUnit(Spec(o), "A", 0, startA[0]);
                string who = $"{e["lf"]} {e["role"]} {e["branch"]} {e["a1"]}/{e["a3"]} +{e["l2"]}";
                Assert.AreEqual(I(e["life"]), u.Max, who + " life");
                Assert.AreEqual(I(e["def"]), u.Def, who + " def");
                foreach (var k in new[] { "P", "E", "S", "C" }) Assert.AreEqual(I(st[k]), u.St[RulesData.ParseStat(k).Value], who + " " + k);
                Assert.AreEqual((string)e["main"], u.Main.ToString(), who + " main");
                Assert.AreEqual(I(e["wRange"]), u.WeaponRange, who + " range");
                Assert.AreEqual(I(e["roleDmg"]), u.RoleDamage, who + " role damage");
                CollectionAssert.AreEqual(L(e["abs"]).Cast<string>().ToList(), u.Abilities.Select(a => a.Name).ToList(), who + " abilities");
                n++;
            }
            Assert.AreEqual(1200, n);
        }

        // ---------------------------------------------------------------- the fixed policy (make_battle_fixtures.mjs step())
        static int Nearest(Bout b, Unit u, Hex h) => b.EnemiesOf(u).Min(e => HexGrid.Distance(h, e.Pos));

        static bool Step(Bout b, Unit u)
        {
            if (u.Actions > 0)
            {
                foreach (var K in b.ComboList(u)) { var T = b.ComboTargets(u, K); if (T.Count > 0) { b.UseCombo(u, K, T[0]); return true; } }
                for (int i = 0; i < 2; i++)
                {
                    var a = u.Abilities[i]; if (u.AbilityUsed || u.Cooldown[i] != 0) continue;
                    if (a.Kind == "fly") { var H = b.FlyHexes(u, a.Fly); if (H.Count > 0) { b.UseAbility(u, i, null, H[0]); return true; } continue; }
                    var T = b.AbilityTargets(u, a); if (T.Count > 0) { b.UseAbility(u, i, T[0]); return true; }
                }
                var W = b.WeaponTargets(u); if (W.Count > 0) { b.Attack(u, W[0]); return true; }
            }
            if (b.CanFreeMove(u))
            {
                var R = b.Reachable(u, b.MoveRange(u)); Hex? best = null; int bv = Nearest(b, u, u.Pos);
                for (int r = 0; r < grid.Rows; r++)
                    for (int c = 0; c < grid.Cols; c++)
                    {
                        var h = new Hex(c, r);
                        if (R.Contains(h)) { int v = Nearest(b, u, h); if (v < bv) { bv = v; best = h; } }
                    }
                if (best.HasValue) { b.Move(u, best.Value); return true; }
            }
            if (u.Actions > 0) { b.Defend(u); return true; }
            return false;
        }

        static void Play(Bout b)
        {
            var u = b.Advance();
            int guard = 0;
            while (u != null && guard++ < 1000)
            {
                for (int s = 0; s < 12; s++)
                {
                    if (!u.Alive || b.Over || b.TurnDone) break;
                    if (!Step(b, u)) break;
                }
                if (b.Over) break;
                if (!b.TurnDone) b.EndTurn(u);
                u = b.Advance();
            }
        }

        static string Norm(string s) => Regex.Replace(s, @"\s+", " ").Trim();

        [Test]
        public void BoutsReplayLineForLine()
        {
            var fx = D(MiniJson.Parse(Fixture("battle.json")));
            var misses = new List<string>();
            int boutsChecked = 0, lines = 0;
            foreach (var o in L(fx["bouts"]))
            {
                var e = D(o); int seed = I(e["seed"]);
                var b = new Bout(rules, grid, new Mulberry32Dice(seed + 1));
                b.SpotValue = b.SimpleSpotValue; // the fixed-policy harness scores Fade Strike's spot this way
                b.AddTeam("A", L(e["A"]).Select(Spec).ToList(), startA, "Your");
                b.AddTeam("B", L(e["B"]).Select(Spec).ToList(), startB, "Rival");
                Play(b);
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
            Assert.That(misses.Count, Is.EqualTo(0), $"{misses.Count} of {boutsChecked} bouts ({lines} lines) differ from the prototype:\n" + string.Join("\n", misses.Take(8)));
        }
    }
}
