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

        /// <summary>Cecil rests in his kitchen from his ankle talk (no Farmer in the yard while you hunt the Snarp Root), and comes
        /// out again at dusk (N8, Nov 22 and Dec 2).</summary>
        [Test]
        public void CecilStaysIndoorsAfterHisAnkleUntilDusk()
        {
            FarluckAdventure At(params string[] flags) => new FarluckAdventure(data, "Serious", 1, true, "Leyf", "Maverick",
                new[] { "met", "cleared", "gifts", "hearth", "thread" }.Concat(flags).Select(f => new KeyValuePair<string, int>(f, 1)).ToList(),
                new List<KeyValuePair<string, int>>(), new Mulberry32Dice(7), null, null);
            bool CecilOut(FarluckAdventure f) => f.Scene.Id == "yard" && f.Visible.Any(h => h.Id == "cecil");
            // his ankle talk ends with him limping into the kitchen (N8, Dec 2: never in the yard and the kitchen at once)
            var f0 = At();
            Assert.IsTrue(CecilOut(f0), "before his ankle talk he's in the yard");
            f0.Activate("cecil"); f0.Answer(0);
            Assert.IsFalse(CecilOut(f0), "after it he rests in his kitchen");
            Assert.IsTrue(f0.CecilIndoors);
            Assert.That(f0.Said, Does.Contain("limps inside"));
            // a trip that starts past the ankle (an older save too) finds him indoors, through the soup and the salve
            foreach (var later in new[] { new[] { "ankle" }, new[] { "ankle", "carried" }, new[] { "ankle", "souped" }, new[] { "ankle", "souped", "salved" } })
            {
                var f = At(later);
                Assert.IsFalse(CecilOut(f), "in the kitchen with " + string.Join(",", later));
                Assert.IsTrue(f.CecilIndoors);
            }
            Assert.IsTrue(CecilOut(At("ankle", "souped", "salved", "story", "dusk")), "at dusk he's out again");
            Assert.IsFalse(At("ankle", "souped", "salved", "story", "dusk").CecilIndoors, "and gone from the kitchen");
            Assert.AreEqual("dusk", data.Scenes.First(s => s.Id == "kitchen").Hot.First(h => h.Id == "kcecil").HideIf, "the kitchen's Cecil leaves at dusk");
        }

        /// <summary>The way upstream waits until the castle opens the caves (3 days after Farluck's story, N8 Nov 25).</summary>
        [Test]
        public void CreekBedWaitsUntilTheCavesOpen()
        {
            var f = new FarluckAdventure(data, "Serious", 1, true, "Leyf", "Maverick",
                new[] { "met", "cleared", "gifts", "hearth", "thread", "ankle", "garden", "done" }.Select(x => new KeyValuePair<string, int>(x, 1)).ToList(),
                new List<KeyValuePair<string, int>>(), new Mulberry32Dice(7), null, null);
            foreach (var step in new[] { "east", "east", "creekbed" }) f.Activate(step);   // the yard, the orchard path, the spring well, then down the creek bed
            Assert.AreEqual("creek", f.Scene.Id, "at the creek bed");
            f.CavesOpen = false;
            f.Activate("upstream");
            Assert.AreEqual("creek", f.Scene.Id, "still in the creek bed");
            StringAssert.Contains("no getting through", f.Said);
            f.CavesOpen = true;
            f.Activate("upstream");
            Assert.AreEqual("cavemouth", f.Scene.Id, "open: up to the cave mouth");
        }

        /// <summary>A knockout keeps every section you finished, brings the Pack and Cecil's gifts home, and the trip can be
        /// saved partway (N8, Dec 2).</summary>
        [Test]
        public void KnockoutKeepsTheStorySoFar()
        {
            var f = new FarluckAdventure(data, "Serious", 1, true, "Leyf", "Maverick",
                new[] { "met", "cleared", "gifts", "hearth", "thread", "ankle", "carried", "souped", "salved", "story", "dusk", "garden" }.Select(x => new KeyValuePair<string, int>(x, 1)).ToList(),
                new List<KeyValuePair<string, int>>(), new Mulberry32Dice(7), null, null);
            var snap = f.Snapshot();
            Assert.AreEqual("save", snap.Via); Assert.IsTrue(snap.Has("garden"));
            Assert.IsNull(f.Result, "a snapshot doesn't end the trip");
            f.BattleClosed(false);
            Assert.AreEqual("ko", f.Result.Type);
            Assert.IsTrue(f.Result.Has("garden") && f.Result.Has("story"), "the sections you finished stay done");
            Assert.IsFalse(f.Result.Has("rotfang"), "Rotfang is still waiting");
            CollectionAssert.Contains(f.Result.Anchors, "farluck-hearth");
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
