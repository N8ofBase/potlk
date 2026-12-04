using System.Collections;
using System.IO;
using System.Linq;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Castle;
using LightKeeper.Game.Farluck;
using LightKeeper.Game.Story;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace LightKeeper.PlayModeTests
{
    /// <summary>
    /// A whole first trip to Farluck Farm in Play mode: from the castle down to the landing stones, along the lane to
    /// Cecil, open the shed (the 3v3 field comes up in its Farluck mode: you against three plague gremlins), win, take
    /// Cecil's gifts, and go home by his hearth. Checks the castle saved the gifts. Any error in the Console fails it.
    /// </summary>
    public class FarluckPlayTests
    {
        static IEnumerator WaitForScene(string name)
        {
            float until = Time.realtimeSinceStartup + 15;   // by the clock: batch-mode frames are very short
            while (Time.realtimeSinceStartup < until && SceneManager.GetActiveScene().name != name) yield return null;
            yield return null; yield return null;
            Assert.AreEqual(name, SceneManager.GetActiveScene().name);
        }

        [UnityTest]
        public IEnumerator FirstTripToFarluck()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "farluck-playtest.json");
            GameSave.Delete();
            var save = new GameSave { phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Leyf", role = "Maverick", style = "Silly", weapon = "axe", armor = "clotharmor" };
            foreach (var m in new[] { "bruxanna", "wexler", "shnee", "faux", "kitchen", "treywind" }) save.met.Add(m);
            save.Save();
            try
            {
                SceneManager.LoadScene("CastleComet");
                yield return null; yield return null;
                var hub = Object.FindAnyObjectByType<CastleHub>();
                hub.Route("trip");                                   // Wexler's mission talk ends here
                yield return WaitForScene(FarluckView.SceneName);
                var view = Object.FindAnyObjectByType<FarluckView>(); var a = view.Adv;
                Assert.AreEqual("clearing", a.Scene.Id);
                Assert.AreEqual(1, a.PackCount("Return Shard"), "Wexler's Return Shard");
                void Do(string verb, string spot) { view.SetVerb(verb); view.ClickSpot(a.Scene.HotSpot(spot)); view.Arrive(); }

                Do("Walk", "east"); Do("Walk", "east");
                Assert.AreEqual("yard", a.Scene.Id);
                Do("Talk", "cecil");
                Assert.AreEqual("Cecil", a.Box.Who);
                Assert.IsTrue(a.Box.Options.Any(o => o.Style == "Silly"), "a Silly answer for a Silly Keeper");
                view.Answer(a.Box.Options.FindIndex(o => o.Style == "Silly"));
                Do("Use", "shed"); view.Answer(0);                  // open the door, weapon ready
                yield return WaitForScene("Sparring3v3_Prototype");
                var battle = Object.FindAnyObjectByType<SparringBattle>();
                for (int f = 0; f < 30 && battle.Flow == null; f++) yield return null;
                var units = battle.Flow.B.Units;
                Assert.AreEqual(1, units.Count(u => u.Team == "A"), "you go in alone");
                Assert.AreEqual(3, units.Count(u => u.Team == "B" && u.Name.StartsWith("Plague Gremlin") && u.Max == 6 && u.Abilities.Length == 0), "three plague gremlins");
                Assert.AreEqual(1, units.First(u => u.Team == "A").Abilities.Length, "level 1: one ability");

                SparringBattle.LastWinner = "A";                    // call the fight won and head back
                SceneManager.LoadScene(SparringBattle.ReturnScene);
                yield return WaitForScene(FarluckView.SceneName);
                view = Object.FindAnyObjectByType<FarluckView>(); a = view.Adv;
                Assert.IsTrue(a.Flags.Contains("cleared"), "the gremlins scattered");
                Do("Talk", "cecil"); view.Answer(0);                // "Thank you, Cecil."
                Assert.AreEqual(3, a.PackCount("Gorgrain seeds"));
                Do("Use", "house"); view.Answer(0);                 // go home by the hearth
                yield return WaitForScene("CastleComet");

                var saved = GameSave.Load(); var c = saved.castle;
                Assert.IsTrue(c.farluckDone, "Farluck Farm helped");
                Assert.AreEqual(3, c.Seeds("gorgrain")); Assert.AreEqual(3, c.Seeds("charbean"));
                Assert.AreEqual(2, c.dishes.Count(d => d == "Cecil's Char Bean Soup"));
                CollectionAssert.Contains(c.recipes, "soup"); CollectionAssert.Contains(c.anchors, "farluck-hearth");
                Assert.AreEqual(1, c.returnShards, "the shard wasn't needed");
                Assert.GreaterOrEqual(c.tier, 1);
                yield return new WaitForSeconds(.3f);
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; FarluckView.Trip = null; SparringBattle.Farluck = false; SparringBattle.ReturnScene = null; SparringBattle.Lead = null; }
        }

        /// <summary>
        /// A return trip partway through Cecil's story: land at his hearth at dusk, go round the back to the garden, defend
        /// it (called won with some sprouts nibbled), and go home by the hearth. The harvest and the story flags come home.
        /// </summary>
        [UnityTest]
        public IEnumerator ReturnTripToTheGarden()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "farluck-garden-playtest.json");
            GameSave.Delete();
            var save = new GameSave { phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Lizerus", role = "Brawler", style = "Shy" };
            var c = save.castle; c.started = true; c.built.AddRange(new[] { "barracks", "scrap" }); c.farluckDone = true; c.returnShards = 1; c.anchors.Add("farluck-hearth");
            foreach (var f in new[] { "met", "cleared", "gifts", "hearth", "thread", "ankle", "bucketA", "bucketB", "wellWon", "hauled", "carried", "souped", "salved", "maple", "snarp", "story", "dusk" })
                c.farluckFlags.Add(new LightKeeper.Core.Castle.Count { k = f, n = 1 });
            c.farluckFlags.Add(new LightKeeper.Core.Castle.Count { k = "water", n = 2 }); c.farluckKept.Add(new LightKeeper.Core.Castle.Count { k = "Bucket", n = 2 });
            save.Save();
            try
            {
                SceneManager.LoadScene("CastleComet");
                yield return null; yield return null;
                Object.FindAnyObjectByType<CastleHub>().StartFarluck(true);
                yield return WaitForScene(FarluckView.SceneName);
                var view = Object.FindAnyObjectByType<FarluckView>(); var a = view.Adv;
                Assert.AreEqual("yard", a.Scene.Id); Assert.AreEqual(2, a.PackCount("Bucket"), "Cecil's buckets waited at the farm");
                Assert.IsTrue(a.Visible.Any(h => h.Id == "garden"), "the garden path shows at dusk");
                void Do(string verb, string spot) { view.SetVerb(verb); view.ClickSpot(a.Scene.HotSpot(spot)); view.Arrive(); }
                Do("Walk", "garden"); Assert.AreEqual("garden", a.Scene.Id);
                Assert.AreEqual("farluck-garden-night", view.PaintingName(), "dusk on every outdoor screen until the finale (N8, Dec 3)");
                Do("Walk", "west"); Assert.AreEqual("farluck-yard-cleared-night", view.PaintingName(), "and the yard is at dusk too");
                Do("Walk", "garden");
                Do("Use", "plots");
                yield return WaitForScene("Sparring3v3_Prototype");
                var battle = Object.FindAnyObjectByType<SparringBattle>();
                for (int f = 0; f < 30 && battle.Flow == null; f++) yield return null;
                Assert.AreEqual("garden", battle.Fight.Kind); Assert.AreEqual(4, battle.Fight.Plots.Count);
                SparringBattle.LastWinner = "A"; SparringBattle.LastPlots = new[] { 3, 2, 1, 3 };
                SceneManager.LoadScene(SparringBattle.ReturnScene);
                yield return WaitForScene(FarluckView.SceneName);
                view = Object.FindAnyObjectByType<FarluckView>(); a = view.Adv;
                Assert.IsTrue(a.Flags.Contains("garden"));
                Assert.AreEqual(5, a.PackCount("Char Bean")); Assert.AreEqual(4, a.PackCount("Jeewa"));
                Assert.AreEqual("farluck-garden-garden-night", view.PaintingName());
                Do("Walk", "west"); Do("Use", "house"); view.Answer(0);  // home by the hearth
                yield return WaitForScene("CastleComet");
                var cc = GameSave.Load().castle;
                Assert.IsTrue(cc.farluckFlags.Any(f => f.k == "garden"), "the story so far is saved");
                Assert.AreEqual(2, cc.farluckKept.First(f => f.k == "Bucket").n, "the buckets stay at the farm");
                Assert.AreEqual(5, cc.Crop("charbean"), "the harvest came home");
                yield return new WaitForSeconds(.3f);
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; FarluckView.Trip = null; SparringBattle.Farluck = false; SparringBattle.ReturnScene = null; SparringBattle.Lead = null; SparringBattle.LastPlots = null; SparringBattle.LastWinner = null; }
        }

        /// <summary>
        /// Knocked out by Rotfang (N8, Dec 2): you wake in the Barracks with the story so far saved, Bruxanna or Wexler checks on
        /// you with more paste, and "Send me back down" lands you at Cecil's hearth with Rotfang still waiting.
        /// </summary>
        [UnityTest]
        public IEnumerator KnockedOutByRotfangGoesHomeAndBack()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "farluck-ko-playtest.json");
            GameSave.Delete();
            var save = new GameSave { phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Leyf", role = "Maverick", style = "Shy", weapon = "axe", armor = "clotharmor" };
            foreach (var m in new[] { "bruxanna", "wexler", "shnee", "faux", "kitchen" }) save.met.Add(m);
            var c = save.castle; c.started = true; c.built.AddRange(new[] { "barracks", "scrap" }); c.farluckDone = true; c.returnShards = 1; c.anchors.Add("farluck-hearth");
            var story = new[] { "met", "cleared", "gifts", "hearth", "thread", "ankle", "bucketA", "bucketB", "wellWon", "hauled", "carried", "souped", "salved", "maple", "snarp", "story", "dusk", "garden", "creekSeen" };
            foreach (var f in story) c.farluckFlags.Add(new LightKeeper.Core.Castle.Count { k = f, n = 1 });
            save.Save();
            try
            {
                FarluckView.StartAtHearth = true; FarluckView.Trip = null;
                SceneManager.LoadScene(FarluckView.SceneName);
                yield return WaitForScene(FarluckView.SceneName);
                var view = Object.FindAnyObjectByType<FarluckView>();
                view.BackFromFight(false);                           // Rotfang wins
                yield return WaitForScene("CastleComet");
                var hub = Object.FindAnyObjectByType<CastleHub>();
                Assert.AreEqual("barracks", hub.RoomId, "you wake in the Barracks");
                Assert.IsTrue(hub.Box.IsOpen, "Bruxanna or Wexler checks on you");
                Assert.AreEqual("Nutrient Paste", hub.S.ready[0].name, "more paste, ready in an Item slot");
                Assert.IsTrue(story.All(f => hub.S.farluckFlags.Any(x => x.k == f)), "every section you finished is still done");
                Assert.IsFalse(hub.S.farluckFlags.Any(x => x.k == "rotfang"));
                hub.Route("redo");
                yield return WaitForScene(FarluckView.SceneName);
                view = Object.FindAnyObjectByType<FarluckView>();
                Assert.AreEqual("yard", view.Adv.Scene.Id, "back at Cecil's hearth");
                Assert.IsTrue(view.Adv.Flags.Contains("garden") && !view.Adv.Flags.Contains("rotfang"), "Rotfang is still waiting");
                yield return new WaitForSeconds(.3f);
            }
            finally { GameSave.Delete(); GameSave.PathOverride = null; FarluckView.Trip = null; FarluckView.StartAtHearth = false; SparringBattle.Farluck = false; SparringBattle.ReturnScene = null; SparringBattle.Lead = null; }
        }

        /// <summary>
        /// Mission 2: from Cecil's yard up the dry creek bed to the cave mouth, through the gap into the Creek Caves, into the
        /// dark Fork Hall (the dark and the Fear meter show), a day trip after the finale, then the red cloaks' fight on its cave map.
        /// </summary>
        [UnityTest]
        public IEnumerator IntoTheCreekCaves()
        {
            GameSave.PathOverride = Path.Combine(Application.temporaryCachePath, "farluck-cave-playtest.json");
            GameSave.Delete();
            var save = new GameSave { phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Sapien", role = "Champion", style = "Serious" };
            var c = save.castle; c.started = true; c.built.AddRange(new[] { "barracks", "scrap" }); c.farluckDone = true; c.farluckQuestDone = true; c.questDoneDay = 1; c.day = 4;   /* 3 days after the finale: the caves are open (N8, Nov 25) */ c.returnShards = 1; c.anchors.Add("farluck-hearth");
            foreach (var f in new[] { "met", "cleared", "gifts", "hearth", "thread", "ankle", "bucketA", "bucketB", "wellWon", "hauled", "carried", "souped", "salved", "maple", "snarp", "story", "dusk", "garden", "creekSeen", "thread2", "rotfang", "yardBack", "done" })
                c.farluckFlags.Add(new LightKeeper.Core.Castle.Count { k = f, n = 1 });
            c.farluckFlags.Add(new LightKeeper.Core.Castle.Count { k = "level", n = 2 });
            save.Save();
            try
            {
                SceneManager.LoadScene("CastleComet");
                yield return null; yield return null;
                Object.FindAnyObjectByType<CastleHub>().StartFarluck(true);
                yield return WaitForScene(FarluckView.SceneName);
                var view = Object.FindAnyObjectByType<FarluckView>(); var a = view.Adv;
                void Do(string verb, string spot) { view.SetVerb(verb); view.ClickSpot(a.Scene.HotSpot(spot)); view.Arrive(); }
                Assert.IsFalse(a.Night, "a later trip is day, though dusk fell at the end of Cecil's story (N8, Dec 3)");
                Do("Walk", "east"); Do("Walk", "east"); Do("Walk", "creekbed"); Assert.AreEqual("creek", a.Scene.Id);
                Do("Walk", "west"); Assert.AreEqual("spring", a.Scene.Id);
                Assert.Greater(a.HeroX, 480, "back from the creek bed, you stand by it on the right, not at the left (N8, Dec 3)");
                Do("Walk", "creekbed"); Assert.AreEqual("creek", a.Scene.Id);
                Assert.IsTrue(a.Visible.Any(h => h.Id == "upstream"), "the path into the hills after the finale");
                Do("Walk", "upstream"); Assert.AreEqual("cavemouth", a.Scene.Id); Assert.AreEqual("farluck-cavemouth", view.PaintingName());
                Do("Walk", "gap"); Assert.AreEqual("cave-gap", a.Scene.Id); Assert.IsTrue(a.CaveLit, "daylight at the Boulder Gap");
                Do("Walk", "wayN"); if (a.Scene.Id != "cave-fork") Do("Walk", "wayN");   // the dark may make you feel your way first
                Assert.AreEqual("cave-fork", a.Scene.Id); Assert.IsFalse(a.CaveLit, "Fork Hall is dark");
                yield return null;
                var dark = GameObject.Find("Dark"); Assert.IsNotNull(dark); Assert.IsTrue(dark.activeInHierarchy, "the dark shows");
                Assert.AreEqual("farluck-cave-fork", view.PaintingName());

                SparringBattle.Farluck = true; SparringBattle.FarluckKind = "cloaks"; SparringBattle.FarluckLevel = 2; SparringBattle.FarluckFear = 4; SparringBattle.FarluckCurse = false;
                SparringBattle.Lead = new SparringBattle.TeamPick("Sapien", "Champion", "", 0); SparringBattle.ReturnScene = null;
                SceneManager.LoadScene("Sparring3v3_Prototype");
                yield return WaitForScene("Sparring3v3_Prototype");
                var battle = Object.FindAnyObjectByType<SparringBattle>();
                for (int f = 0; f < 30 && battle.Flow == null; f++) yield return null;
                Assert.AreEqual("cloaks", battle.Fight.Kind); Assert.AreEqual(4, battle.Fight.Fear);
                Assert.AreEqual(2, battle.Fight.Cloaks.Count); Assert.IsTrue(battle.Fight.Cloaks.All(u => u.Name.StartsWith("Red Cloak")));
                Assert.IsTrue(battle.Flow.B.Grid.Terrain(new LightKeeper.Core.Grid.Hex(0, 0)).Block, "the seal along the back");
                Assert.AreEqual(rulesLife("Champion"), battle.Fight.You.Max, "level 2: the Role's Life and its growth");
                yield return new WaitForSecondsRealtime(.2f);
            }
            finally
            {
                GameSave.Delete(); GameSave.PathOverride = null; FarluckView.Trip = null; SparringBattle.Farluck = false; SparringBattle.FarluckKind = "shed";
                SparringBattle.FarluckLevel = 1; SparringBattle.FarluckFear = 0; SparringBattle.Lead = null; SparringBattle.LastWinner = null;
            }
        }

        static int rulesLife(string role)
        {
            var r = LightKeeper.Core.Battle.RulesData.FromJson(File.ReadAllText(Path.Combine(Application.dataPath, "_Project", "Data", "Rules", "rules.json"))).Roles[role];
            return r.Life + r.Grow;
        }

        /// <summary>Rotfang in the real battle scene, the computer playing your side too (Watch), to the end: no errors, its helpers get figures.</summary>
        [UnityTest]
        public IEnumerator RotfangFightPlaysToTheEnd()
        {
            SparringBattle.Farluck = true; SparringBattle.FarluckKind = "rotfang"; SparringBattle.FarluckFeature = "Powerful";
            SparringBattle.Lead = new SparringBattle.TeamPick("Sapien", "Champion", "", 0); SparringBattle.LastWinner = null;
            float scale = Time.timeScale;
            try
            {
                SceneManager.LoadScene("Sparring3v3_Prototype");
                yield return WaitForScene("Sparring3v3_Prototype");
                var battle = Object.FindAnyObjectByType<SparringBattle>();
                for (int f = 0; f < 30 && battle.Flow == null; f++) yield return null;
                Assert.AreEqual("Rotfang", battle.Fight.Boss.Name); Assert.AreEqual(22, battle.Fight.Boss.Max);
                Assert.AreEqual("Heavy Blow", battle.Flow.Feature?.Name, "the Powerful Feature's action is on the bar");
                Assert.IsTrue(battle.Flow.Actions(battle.Fight.You).Any(b => b.Act == "feature"), "a Feature button");
                battle.watch = true; Time.timeScale = 20;
                float until = Time.realtimeSinceStartup + 90;
                while (SparringBattle.LastWinner == null && Time.realtimeSinceStartup < until) yield return null;   // the end banner sets it
                Assert.IsTrue(battle.Flow.Over, "the fight ended");
                Assert.AreEqual(battle.Fight.Won ? "A" : "B", SparringBattle.LastWinner);
                Assert.IsTrue(battle.Flow.B.Log.Any(l => l.Text.StartsWith("Screech!")) || battle.Flow.B.Round <= 2, "Rotfang screeches in round 2 (unless it ended before its turn)");
                yield return new WaitForSecondsRealtime(.2f);
            }
            finally { Time.timeScale = scale; SparringBattle.Farluck = false; SparringBattle.FarluckKind = "shed"; SparringBattle.FarluckFeature = null; SparringBattle.Lead = null; SparringBattle.LastWinner = null; }
        }
    }
}
