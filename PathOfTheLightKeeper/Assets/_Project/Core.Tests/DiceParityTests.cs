using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Dice;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// Dice must match the prototypes exactly. rng.json comes from tools/make_parity_fixtures.mjs (mulberry32, as in
    /// prototypes/sim/sim.mjs). The d20 rule tests follow hex-3v3.html d20(), strike() and doTalk().
    /// If a test fails, the C# is wrong: never edit the fixtures to pass.
    /// </summary>
    public class DiceParityTests
    {
        static Dictionary<string, object> fx;
        static int Seed => I(fx["seed"]);

        [OneTimeSetUp]
        public void Load() =>
            fx = (Dictionary<string, object>)MiniJson.Parse(File.ReadAllText(HexGridParityTests.FixturePath("rng.json")));

        static List<object> L(object o) => (List<object>)o;
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static int I(object o) => (int)(double)o;

        /// <summary>Hands out set values, so the d20 rules can be tested face by face.</summary>
        sealed class Scripted : IDice
        {
            readonly Queue<int> q;
            public Scripted(params int[] v) { q = new Queue<int>(v); }
            public int Roll(int sides) => q.Dequeue();
            public double Next() => 0;
            public int Left => q.Count;
        }

        [Test]
        public void D20StreamMatchesFixture()
        {
            var dice = new Mulberry32Dice(Seed);
            var want = L(fx["d20"]).Select(I).ToList();
            var got = want.Select(_ => dice.Roll(20)).ToList();
            CollectionAssert.AreEqual(want, got);
        }

        [Test]
        public void RawValuesMatchExactly()
        {
            var dice = new Mulberry32Dice(Seed);
            foreach (var w in L(fx["raw"])) Assert.AreEqual((double)w, dice.Next(), 0.0);
        }

        [Test]
        public void MixedDieSizesMatchFixture()
        {
            var dice = new Mulberry32Dice(Seed);
            int i = 0;
            foreach (var o in L(fx["mixed"]))
            {
                var e = D(o);
                Assert.AreEqual(I(e["v"]), dice.Roll(I(e["sides"])), "roll " + i + " (d" + I(e["sides"]) + ")");
                i++;
            }
        }

        [Test]
        public void DiceListSumsMatchFixture()
        {
            var dice = new Mulberry32Dice(Seed);
            foreach (var o in L(fx["lists"]))
            {
                var e = D(o);
                var list = L(e["list"]).Select(p => new DiceSpec(I(L(p)[0]), I(L(p)[1]))).ToList();
                Assert.AreEqual(I(e["sum"]), DiceMath.Sum(dice, list), DiceMath.Text(list));
            }
        }

        [Test]
        public void SameSeedReplays()
        {
            var a = new Mulberry32Dice(42); var b = new Mulberry32Dice(42);
            for (int i = 0; i < 50; i++) Assert.AreEqual(a.Roll(20), b.Roll(20));
        }

        [Test]
        public void HelpersMatchPrototype()
        {
            var list = new[] { new DiceSpec(2, 8), new DiceSpec(1, 6) };
            Assert.AreEqual("2d8+1d6", DiceMath.Text(list));
            Assert.AreEqual(12.5, DiceMath.Average(list));
            CollectionAssert.AreEqual(new[] { new DiceSpec(4, 8), new DiceSpec(2, 6) }, DiceMath.Crit(list));
            var faces = DiceMath.Faces(new Scripted(3, 7, 5), list);
            CollectionAssert.AreEqual(new[] { (8, 3), (8, 7), (6, 5) }, faces);
        }

        [Test]
        public void AttackRules()
        {
            // natural 1: always a miss and a fumble, even with a huge bonus
            var r = D20.Attack(1, 30, 10); Assert.IsFalse(r.Hit); Assert.IsTrue(r.Fumble); Assert.IsFalse(r.Crit);
            // sure abilities hit on a 1 and do not fumble
            r = D20.Attack(1, 0, 10, sure: true); Assert.IsTrue(r.Hit); Assert.IsFalse(r.Fumble);
            // natural 20 crits and hits even when the total is low
            r = D20.Attack(20, -15, 30); Assert.IsTrue(r.Hit); Assert.IsTrue(r.Crit);
            // critMin 18 (Hammer Fist)
            Assert.IsTrue(D20.Attack(18, 0, 30, critMin: 18).Crit);
            Assert.IsFalse(D20.Attack(17, 0, 30, critMin: 18).Crit);
            // the total must BEAT Defense
            Assert.IsFalse(D20.Attack(10, 2, 12).Hit);
            Assert.IsTrue(D20.Attack(11, 2, 12).Hit);
            Assert.AreEqual(13, D20.Attack(11, 2, 12).Total);
        }

        [Test]
        public void CheckRules()
        {
            // Talk: the total must MEET the DC; 20 passes, 1 fails
            Assert.IsTrue(D20.Check(10, 2, 12));
            Assert.IsFalse(D20.Check(9, 2, 12));
            Assert.IsTrue(D20.Check(20, -10, 30));
            Assert.IsFalse(D20.Check(1, 30, 5));
        }

        [Test]
        public void D20CharmRules()
        {
            // no charms: one roll
            var s = new Scripted(1); Assert.AreEqual(1, D20.Roll(s).Value);
            // Lucky rerolls a 1 and spends a charge
            var c = new D20Charms { Lucky = 1 }; s = new Scripted(1, 14);
            var r = D20.Roll(s, c); Assert.AreEqual(14, r.Value); Assert.AreEqual(D20Note.LuckyReroll, r.First); Assert.AreEqual(0, c.Lucky);
            // no charge left: the 1 stays
            Assert.AreEqual(1, D20.Roll(new Scripted(1), c).Value);
            // Curse turns 2..9 into a 1 and is used up either way
            c = new D20Charms { Curse = true }; r = D20.Roll(new Scripted(9), c); Assert.AreEqual(1, r.Value); Assert.AreEqual(D20Note.Cursed, r.First); Assert.IsFalse(c.Curse);
            c = new D20Charms { Curse = true }; Assert.AreEqual(10, D20.Roll(new Scripted(10), c).Value); Assert.IsFalse(c.Curse);
            // Bless turns 11..19 into a 20
            c = new D20Charms { Bless = true }; r = D20.Roll(new Scripted(11), c); Assert.AreEqual(20, r.Value); Assert.AreEqual(D20Note.Blessed, r.First);
            c = new D20Charms { Bless = true }; Assert.AreEqual(10, D20.Roll(new Scripted(10), c).Value); Assert.IsFalse(c.Bless);
            // Lucky reroll lands on 15, then Bless makes it 20 (prototype order: Lucky, Curse, Bless)
            c = new D20Charms { Lucky = 2, Bless = true }; r = D20.Roll(new Scripted(1, 15), c);
            Assert.AreEqual(20, r.Value); Assert.AreEqual(D20Note.LuckyReroll, r.First); Assert.AreEqual(D20Note.Blessed, r.Second); Assert.AreEqual(1, c.Lucky);
            // Curse and Bless together: Curse runs first, so a 5 becomes 1 and Bless is spent with no change
            c = new D20Charms { Curse = true, Bless = true }; Assert.AreEqual(1, D20.Roll(new Scripted(5), c).Value); Assert.IsFalse(c.Bless);
        }
    }
}
