using System.Collections;
using System.IO;
using System.Linq;
using LightKeeper.Game.Castle;
using LightKeeper.Game.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightKeeper.PlayModeTests
{
    /// <summary>
    /// Castle Comet in Play mode with a test save: walk the hall to the Scrap Yard, dig until the game ends, build the
    /// Farm, plant and rest until a plot is ready, harvest it, build the Kitchen and cook. Checks the castle was saved.
    /// Any error in the Console fails the test.
    /// </summary>
    public class CastlePlayTests
    {
        /// <summary>A new Keeper's gear waits in the chest with 3 tins of Nutrient Paste; Wexler sends you there until you've put a weapon on.</summary>
        [UnityTest]
        public IEnumerator GearUpFromTheChestBeforeFarluck()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "castle-gearup.json");
            GameSave.Delete();
            var save = new GameSave { phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Leyf", role = "Maverick", style = "Shy" };
            save.gear.Add("bow"); save.gear.Add("clotharmor");
            foreach (var m in new[] { "bruxanna", "wexler" }) save.met.Add(m);
            save.Save();
            try
            {
                SceneManager.LoadScene("CastleComet");
                yield return null; yield return null;
                var hub = Object.FindAnyObjectByType<CastleHub>();
                Assert.AreEqual(3, hub.S.dishes.Count(d => d == "Nutrient Paste"), "paste in the chest");
                Assert.IsFalse(hub.Save.Armed, "the gear starts in the chest");
                StringAssert.Contains("Open your chest", hub.Rules.NextStep(false, false, hub.Save.Armed));
                hub.Route("trip"); yield return null;
                Assert.AreEqual("CastleComet", SceneManager.GetActiveScene().name, "Wexler doesn't send you down unarmed");
                Assert.AreEqual("barracks", hub.RoomId); Assert.AreEqual("chest", hub.CardOpen);
                hub.Route("openchest"); yield return null;
                Assert.AreEqual("chest", hub.CardOpen);
                hub.Save.weapon = "bow";
                StringAssert.Contains("Talk to Wexler", hub.Rules.NextStep(false, false, hub.Save.Armed));
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; }
        }

        [UnityTest]
        public IEnumerator DigBuildFarmAndCook()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "castle-playtest.json");
            GameSave.Delete();
            var save = new GameSave { phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Leyf", role = "Maverick", style = "Shy", weapon = "axe", armor = "clotharmor" };
            foreach (var m in new[] { "bruxanna", "wexler", "shnee", "faux", "kitchen", "treywind" }) save.met.Add(m);
            save.Save();
            try
            {
                SceneManager.LoadScene("CastleComet");
                yield return null; yield return null;
                var hub = Object.FindAnyObjectByType<CastleHub>();
                Assert.IsNotNull(hub, "the castle scene");
                Assert.AreEqual("hall", hub.Screen, "you arrive in the hall");
                Assert.IsTrue(hub.S.started && !hub.S.built.Contains("scrap"), "a new castle: the Scrap Yard waits for Farluck");
                hub.S.farluckDone = true; hub.S.Tidy();   // home from Farluck: the Scrap Yard opens
                Assert.IsTrue(hub.S.built.Contains("scrap"), "the Scrap Yard opens after Farluck");

                // these tests stand for a Keeper well into castle building: the day's one dig and one cook are cleared before each repeat (N8, Nov 25)
                // walk right from the Barracks until the Scrap Yard door is near, then go in
                hub.StandAt("barracks");
                for (int f = 0; f < 120; f++) hub.StepHall(1 / 60f);   // standing still
                hub.ShowRoom("scrap");
                Assert.AreEqual("room", hub.Screen); Assert.AreEqual("scrap", hub.RoomId);

                // dig every patch in order until the game ends
                hub.S.dugDay = 0; hub.StartDig();
                for (int r = 0; r < 5 && !hub.Dig.Over; r++) for (int c = 0; c < 7 && !hub.Dig.Over; c++) hub.Dig.Dig(c, r);
                hub.ShowDig(); yield return null;
                Assert.IsTrue(hub.Dig.Over); Assert.IsNotNull(hub.Dig.Result.Text);

                // buy Scrap Yard level 2: the next dig goes down through layers
                hub.S.AddM("stone", 4); hub.S.AddM("wood", 3);
                Assert.IsTrue(hub.Rules.UpgradeScrap(out _));
                hub.S.dugDay = 0; hub.StartDig(); yield return null;
                Assert.IsNotNull(hub.Down, "level 2 digs down");
                for (int k = 0; k < 60 && !hub.Down.Over; k++) { var b = hub.Down.B; var at = Enumerable.Range(0, b.L.Rows * b.L.Cols).Select(i => (c: i % b.L.Cols, r: i / b.L.Cols)).First(p => !b.Dug.ContainsKey(p)); hub.Down.Dig(at.c, at.r); }
                hub.ShowDigDown(); yield return null;
                Assert.IsTrue(hub.Down.Over); StringAssert.Contains("You haul home", hub.Down.Message);
                hub.S.SetLevel("scrap", 1);

                // the makings for the Farm and Kitchen
                hub.S.AddM("stone", 7); hub.S.AddM("wood", 5); hub.S.AddM("taroil", 1);
                Assert.IsTrue(hub.Rules.Build("farm"));
                hub.S.SetSeeds("gorgrain", 2);
                hub.ShowFarm(); yield return null;
                int plot = Enumerable.Range(0, hub.S.plots.Count).First(hub.Farm.Open);
                Assert.IsFalse(hub.Farm.Stream[plot], "no stream at Farm level 1");
                hub.Farm.PickSeed("gorgrain");
                Assert.AreEqual(LightKeeper.Core.Castle.FarmGame.Tapped.Plowed, hub.Farm.Tap(plot));
                Assert.AreEqual(LightKeeper.Core.Castle.FarmGame.Tapped.Planted, hub.Farm.Tap(plot));
                Assert.AreEqual("gorgrain", hub.S.plots[plot].crop);
                Assert.AreEqual(LightKeeper.Core.Castle.FarmGame.Tapped.Watered, hub.Farm.Tap(plot));
                hub.S.farluckQuestDone = true; hub.DoRest(); yield return null;
                Assert.IsTrue(hub.S.plots[plot].ready, "watered Gorgrain grows in one night");
                hub.Farm.Tap(plot); yield return null;
                Assert.IsTrue(hub.S.plots[plot].Empty && !hub.S.plots[plot].plowed, "harvested, and the plot needs plowing again");
                Assert.IsNotNull(hub.Farm.Result);

                Assert.IsTrue(hub.Rules.Build("kitchen"));
                hub.S.SetCrop("gorgrain", 2);
                hub.ShowKitchen(); yield return null;
                hub.S.cookedDay = 0; hub.StartCook(hub.Data.Recipe("porridge"));
                Assert.AreEqual(0, hub.S.Crop("gorgrain"), "the Gorgrain goes in the pot");
                for (int f = 0; f < 2400 && !hub.Cook.Done; f++) { hub.Cook.Holding = hub.Cook.Heat < hub.Cook.ZoneCenter; if (hub.Cook.CueOn) hub.StirNow(); hub.StepCook(1 / 60f); if (f % 60 == 0) yield return null; }
                Assert.IsTrue(hub.Cook.Done, "30 seconds at the hearth");
                var porridge = hub.Cook.Result.Text;

                // Kitchen level 2: a Jeewa Tart in stages (chop, simmer, season)
                hub.S.SetLevel("kitchen", 2); hub.S.SetCrop("jeewa", 2); hub.S.SetCrop("gorgrain", 1);
                hub.S.cookedDay = 0; hub.StartCook(hub.Data.Recipe("tart"));
                Assert.AreEqual(LightKeeper.Core.Castle.CookGame.Chopping, hub.Cook.Stage, "a level 2 dish starts at the chopping board");
                for (int f = 0; f < 4000 && !hub.Cook.Done; f++)
                {
                    var c = hub.Cook;
                    if (c.Stage == LightKeeper.Core.Castle.CookGame.Chopping && c.ChopX > 47 && c.ChopX < 53 && !c.Chopped(c.ChopIndex)) hub.ChopNow();
                    c.Holding = c.Heat < c.ZoneCenter; if (c.CueOn) hub.StirNow();
                    if (c.Stage == LightKeeper.Core.Castle.CookGame.Seasoning && !c.CallingSpices(hub.CookClock) && f % 10 == 0 && c.Got < c.Seq.Count) hub.SpiceNow(hub.Data.Spices.IndexOf(c.Seq[c.Got]));
                    hub.StepCook(1 / 60f); if (f % 120 == 0) yield return null;
                }
                Assert.IsTrue(hub.Cook.Done, "chopped, simmered and seasoned");
                Assert.AreEqual(6, hub.Cook.ChopHits, "every ingredient chopped"); Assert.AreEqual(4, hub.Cook.Got, "every spice in order");
                yield return null;

                var saved = GameSave.Load();
                Assert.AreEqual(2, saved.castle.day);
                CollectionAssert.IsSubsetOf(new[] { "farm", "kitchen" }, saved.castle.built);
                Debug.Log($"[CastleTest] dig down: {hub.Down.Message} | cook: {porridge} | tart: {hub.Cook.Result.Text} | dishes {string.Join(", ", saved.castle.dishes)}");

                hub.ShowCourtyard(); yield return null;
                hub.ShowRoom("barracks"); yield return null;
                hub.ShowLoadout(); yield return null;
                hub.ShowHall(); yield return new WaitForSeconds(.3f);
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; }
        }
    }
}
