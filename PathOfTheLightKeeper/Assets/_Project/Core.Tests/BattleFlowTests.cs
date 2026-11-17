using System.IO;
using System.Linq;
using LightKeeper.Core.Battle;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>The playable 3v3's turn flow: the player's buttons and clicks, and the computer's paced steps.</summary>
    public class BattleFlowTests
    {
        static RulesData rules;
        [OneTimeSetUp] public void Load() => rules = RulesData.FromJson(File.ReadAllText(BattleParityTests.RulesPath()));

        static BattleFlow NewFlow(int seed)
        {
            var dice = new Mulberry32Dice(seed);
            var map = MapGenerator.Generate(dice);
            var b = new Bout(rules, new HexGrid(map.Rows), dice);
            b.AddTeam("A", BattleFlow.DefaultTeam(rules), map.StartA, "Your");
            b.AddTeam("B", BattleFlow.RandomRivals(rules, dice), map.StartB, "Rival");
            return new BattleFlow(b);
        }

        /// <summary>A simple player: use a ready ability or Combo on the first target, else attack, else walk, else end the turn.</summary>
        static void PlayerTurn(BattleFlow f)
        {
            for (int guard = 0; guard < 20 && f.MyTurn; guard++)
            {
                var on = f.Actions().Where(b => b.On).ToList();
                var pick = on.FirstOrDefault(b => b.Act.StartsWith("ab") || b.Act.StartsWith("combo")) ?? on.FirstOrDefault(b => b.Act == "attack")
                    ?? (f.Current.FreeMove ? on.FirstOrDefault(b => b.Act == "move") : null) ?? on.First(b => b.Act == "end");
                if (f.Press(pick.Act)) continue;
                var (units, hexes) = f.Targets();
                Assert.AreEqual(true, units.Count > 0 || (hexes != null && hexes.Count > 0), $"{pick.Act} has nothing to click");
                Hex h = units.Count > 0 ? units[0].Pos : hexes.OrderBy(x => f.B.EnemiesOf(f.Current).Min(e => HexGrid.Distance(e.Pos, x))).First();
                Assert.AreEqual(true, f.Click(h), $"click for {pick.Act} at {h}");
            }
        }

        [Test]
        public void WholeBoutsPlayThroughTheFlow()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                var f = NewFlow(seed);
                int turns = 0;
                for (var u = f.Begin(); u != null && turns < 500; u = f.NextTurn(), turns++)
                {
                    if (u.Team == "A") PlayerTurn(f);
                    else while (f.CpuStep()) { }
                    Assert.AreEqual(true, f.Over || f.TurnFinished, $"seed {seed}: turn of {u.Name} didn't finish");
                }
                Assert.AreEqual(true, f.Over, $"seed {seed}: bout didn't end in {turns} turns");
                Assert.AreEqual(false, string.IsNullOrEmpty(f.Result().title));
            }
        }

        [Test]
        public void MoveModeLightsHexesAndWalks()
        {
            var f = NewFlow(5);
            var u = f.Begin();
            while (u != null && u.Team != "A") { while (f.CpuStep()) { } u = f.NextTurn(); }
            Assert.AreEqual(true, f.MyTurn);
            Assert.AreEqual(false, f.Press("move"));
            Assert.AreEqual("move", f.Mode);
            var hexes = f.Targets().Hexes;
            Assert.AreEqual(true, hexes.Count > 0);
            Assert.AreEqual(false, f.Click(u.Pos), "can't move onto yourself");
            var to = hexes.Last();
            Assert.AreEqual(true, f.Click(to));
            Assert.AreEqual(to, u.Pos);
            Assert.AreEqual(to, f.LastPath.Last());
            Assert.AreEqual(null, f.Mode);
            Assert.AreEqual(false, u.FreeMove);
            Assert.AreEqual(true, f.Actions().First(b => b.Act == "move").Label == "Move again");
        }

        [Test]
        public void PressingAgainCancelsTheMode()
        {
            var f = NewFlow(9);
            var u = f.Begin();
            while (u != null && u.Team != "A") { while (f.CpuStep()) { } u = f.NextTurn(); }
            f.Press("move"); f.Press("move");
            Assert.AreEqual(null, f.Mode);
            Assert.AreEqual(true, f.Hint().Length > 0);
        }

        [Test]
        public void RivalsHaveACombo()
        {
            for (int s = 1; s <= 50; s++)
            {
                var t = BattleFlow.RandomRivals(rules, new Mulberry32Dice(s));
                Assert.AreEqual(true, Bout.TeamCombos(rules, t).Count > 0 && t.Select(x => x.Role).Distinct().Count() >= 2, $"seed {s}");
            }
            Assert.AreEqual(true, Bout.TeamCombos(rules, BattleFlow.DefaultTeam(rules)).Count > 0, "the default team has a Combo");
        }
    }
}
