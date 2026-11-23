using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Farluck;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// The Unity screen's own controls over Farluck Farm (not in the prototype, so no fixtures): right click does the one
    /// thing a spot is for (FarluckAdventure.Activate), the bar's stats (Sheet), and the Pack's soup moving out and back.
    /// </summary>
    public class FarluckClickTests
    {
        static FarluckData data;

        [OneTimeSetUp]
        public void Load() => data = FarluckData.FromJson(File.ReadAllText(FarluckParityTests.DataPath()));

        static FarluckAdventure Trip(string lf = "Leyf", string role = "Maverick") =>
            new FarluckAdventure(data, "Serious", 1, false, lf, role, new List<KeyValuePair<string, int>>(), new List<KeyValuePair<string, int>>(), new Mulberry32Dice(7), null, null);

        [Test]
        public void RightClickTakesTheThread()
        {
            var f = Trip();
            f.Activate("thread");
            Assert.AreEqual(1, f.PackCount(FarluckAdventure.Thread));
        }

        [Test]
        public void RightClickOnAnArrowWalksOn()
        {
            var f = Trip();
            var exit = f.Scene.Hot.First(h => h.Exit != null);
            f.Activate(exit.Id);
            Assert.AreEqual(exit.Exit, f.Scene.Id);
        }

        [Test]
        public void RightClickTalksToCecil()
        {
            var f = Trip();
            while (f.Scene.Id != "yard") f.Activate(f.Scene.Hot.First(h => h.Exit != null && h.CenterX > 480).Id);   // east to Cecil's yard
            f.Activate("cecil");
            Assert.IsNotNull(f.Box, "Cecil's talk opens");
            Assert.AreEqual("Cecil", f.Box.Who);
        }

        [Test]
        public void RightClickOnAPlainThingLooks()
        {
            var f = Trip();
            f.Activate("stones");   // the stones answer Use
            Assert.That(f.Said, Does.Contain("landing"));
        }

        [Test]
        public void SheetMatchesTheTables()
        {
            var s = Trip("Leyf", "Maverick").Sheet(1);
            Assert.AreEqual(30, s.Max); Assert.AreEqual(30, s.Life);
            Assert.AreEqual(11, s.Def, "10, plus 1 from armor");
            Assert.AreEqual("C", s.Main);
            Assert.AreEqual(1, s.St["E"]); Assert.AreEqual(2, s.St["S"]); Assert.AreEqual(2, s.St["C"]);
        }

        [Test]
        public void SoupGoesOutAndBack()
        {
            var f = Trip();
            Assert.IsFalse(f.TakeOut(FarluckAdventure.Soup), "no soup yet");
            f.PutBack(FarluckAdventure.Soup, 2);
            Assert.IsTrue(f.TakeOut(FarluckAdventure.Soup));
            Assert.AreEqual(1, f.PackCount(FarluckAdventure.Soup));
        }
    }
}
