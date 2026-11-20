using System.Collections.Generic;
using System.IO;
using LightKeeper.Core.Castle;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>Gear bonuses (N8, Nov 19): starting gear is +1; the Forge makes +2 and up by the best ore it melts down.</summary>
    public class GearTests
    {
        static CastleData data;
        [OneTimeSetUp] public void Load() => data = CastleData.FromJson(File.ReadAllText(CastleParityTests.DataPath()));

        static (CastleState s, CastleRules rules) NewCastle() { var s = CastleState.New(data); return (s, new CastleRules(data, s)); }

        [Test]
        public void StartingGearIsPlusOne()
        {
            var (_, rules) = NewCastle();
            var bonus = new List<Count>();
            Assert.AreEqual(1, CastleRules.BonusOf(bonus, "bow"));
            var f = rules.Fight("bow", "clotharmor", bonus);
            Assert.AreEqual("Stringbow +1", f.weapon); Assert.AreEqual(8, f.range); Assert.AreEqual(1, f.dmg); Assert.AreEqual(1, f.def);
            var c = rules.Fight("swordshield", null, bonus);
            Assert.AreEqual(1, c.dmg); Assert.AreEqual(0, c.def, "no extra Defense: the Champion's own +1 is their shield");
            var none = rules.Fight(null, "", bonus);
            Assert.IsNull(none.weapon); Assert.AreEqual(0, none.dmg); Assert.AreEqual(0, none.def);
        }

        [Test]
        public void BetterOreMakesBetterGear()
        {
            var (s, rules) = NewCastle();
            var gear = new List<string> { "gauntlets" }; var bonus = new List<Count>();
            var g = data.Gear("gauntlets");   // 2 Skin, 1 Ore
            s.AddM("skin", 6); s.AddM("oreGrerde", 1);
            Assert.AreEqual(2, rules.ForgeBonus(g), "Grerde (tier 1) makes +2");
            Assert.IsFalse(rules.Make(g, gear, bonus), "you own them: tempering raises them instead");
            gear.Clear();
            s.AddM("oreAbluza", 1);
            Assert.AreEqual(3, rules.ForgeBonus(g), "the best ore first: Abluza (tier 2) makes +3");
            Assert.IsTrue(rules.Make(g, gear, bonus));
            Assert.AreEqual(3, CastleRules.BonusOf(bonus, "gauntlets")); Assert.AreEqual(0, s.M("oreAbluza")); Assert.AreEqual(1, s.M("oreGrerde"));
            Assert.AreEqual(1, gear.Count, "one slot");
            Assert.AreEqual(3, rules.Fight("gauntlets", null, bonus).dmg);
        }

        [Test]
        public void TemperingRaisesGearYouOwn()
        {
            var (s, rules) = NewCastle();
            var gear = new List<string> { "bow" }; var bonus = new List<Count>();
            Assert.IsNull(rules.TemperWith("bow", bonus), "no ore");
            s.AddM("oreGrerde", 1);
            Assert.IsNull(rules.TemperWith("bow", bonus), "2 Ore of one color");
            s.AddM("oreGrerde", 1); s.AddM("oreYemillow", 2);
            Assert.IsFalse(rules.Temper("staff", gear, bonus), "only gear you own");
            Assert.IsTrue(rules.Temper("bow", gear, bonus), "the best ore first");
            Assert.AreEqual(4, CastleRules.BonusOf(bonus, "bow"), "Yemillow (tier 3) makes +4");
            Assert.AreEqual(0, s.M("oreYemillow")); Assert.AreEqual(2, s.M("oreGrerde"));
            Assert.IsNull(rules.TemperWith("bow", bonus), "Grerde wouldn't raise it");
            Assert.IsFalse(rules.Temper("bow", gear, bonus));
            Assert.AreEqual("Stringbow +4", rules.Fight("bow", null, bonus).weapon);
        }

        [Test]
        public void GearWithoutOreIsPlusTwo()
        {
            var (s, rules) = NewCastle();
            s.AddM("wood", 3); s.AddM("stone", 1);
            Assert.AreEqual(2, rules.ForgeBonus(data.Gear("staff")));
        }
    }
}
