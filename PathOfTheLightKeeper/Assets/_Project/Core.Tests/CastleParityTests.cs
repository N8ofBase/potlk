using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using LightKeeper.Core.Castle;
using LightKeeper.Core.Data;
using LightKeeper.Core.Dice;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// The castle's minigames against the prototype's own code. tools/make_castle_data.mjs runs castle-comet.html's
    /// dig(), farm(), kitchen(), cook() and rest() in Node with seeded dice and seeded player choices (which patches to
    /// dig, what to plant and tap, when to hold the bellows and stir) and records what each said and the castle after.
    /// These tests make the same choices with DigGame, FarmGame, CookGame and CastleRules and compare.
    /// If they disagree, the C# is wrong: never edit the fixtures or the prototype.
    /// </summary>
    public class CastleParityTests
    {
        static CastleData data;
        static List<object> walks;

        internal static string DataPath() => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data", "Castle", "castle.json");
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static int I(object o) => (int)(double)o;

        [OneTimeSetUp]
        public void Load()
        {
            data = CastleData.FromJson(File.ReadAllText(DataPath()));
            walks = L(D(Json.Parse(File.ReadAllText(HexGridParityTests.FixturePath("castle.json"))))["walks"]);
        }

        [Test]
        public void DataHasTheCastle()
        {
            Assert.AreEqual(20, data.Crops.Count);
            Assert.AreEqual(7, data.Colors.Count);
            Assert.AreEqual(6, data.Tiers.Count);
            Assert.AreEqual("The ruins of Turantia", data.Tiers[5].Region);
            Assert.AreEqual(8, data.Rooms.Count);
            Assert.AreEqual(5, data.Sections.Count);
            Assert.AreEqual(5, data.Recipes.Count);
            Assert.AreEqual(12, data.PlotCount, "4 stream plots, 8 in the field"); Assert.AreEqual(4, data.FarmCellLevels.Count(l => l == 1), "4 plots at Farm level 1");
            CollectionAssert.AreEquivalent(new[] { "barracks" }, data.StartBuilt);   // the Scrap Yard opens after Farluck (N8, Nov 25)
            Assert.AreEqual(4, data.RoomInfo("farm").Cost.First(c => c.Key == "stone").Value);
            Assert.AreEqual("farm", data.RoomInfo("kitchen").Needs);
            Assert.IsTrue(data.Forge.Any(g => g.Id == "clotharmor" && g.Roles.Count == 5));
        }

        static string Plain(string html) => Regex.Replace(Regex.Replace(html ?? "", "<[^>]*>", ""), @"\s+", " ").Trim();
        static string Said(GameResult r, string message) =>
            r == null ? Plain(message) : r.Lead == null ? Plain(r.Text) : Plain(r.Lead) + " / " + Plain(r.Text);
        static string Expected(object o) => Regex.Replace((string)o, "(Dig again|Cook another)Back to the castle$", "");

        static string Counts(IEnumerable<KeyValuePair<string, int>> c) => string.Join(",", c.Where(kv => kv.Value != 0).OrderBy(kv => kv.Key, System.StringComparer.Ordinal).Select(kv => kv.Key + "=" + kv.Value));
        static string Snap(CastleState s) =>
            $"day {s.day} buckets {s.buckets} coins {s.coins} shards {s.shards} firstMeal {s.firstMeal}\n" +
            $"mats {Counts(s.mats.Select(c => new KeyValuePair<string, int>(c.k, c.n)))}\nseeds {Counts(s.seeds.Select(c => new KeyValuePair<string, int>(c.k, c.n)))}\ncrops {Counts(s.crops.Select(c => new KeyValuePair<string, int>(c.k, c.n)))}\n" +
            $"dishes {string.Join(",", s.dishes)}\nlevels {Counts(s.levels.Select(c => new KeyValuePair<string, int>(c.k, c.n)))} salvage {Counts(s.salvage.Select(c => new KeyValuePair<string, int>(c.k, c.n)))}\n" +
            $"plots {string.Join(" ", s.plots.Select(p => $"{(p.plowed ? "P" : "r")}{p.crop}:{p.nights}:{p.dry}:{p.age}:{(p.watered ? 1 : 0)}{(p.stream ? 1 : 0)}{(p.ready ? 1 : 0)}{(p.wilted ? 1 : 0)}"))}";
        static string Snap(Dictionary<string, object> a)
        {
            IEnumerable<KeyValuePair<string, int>> C(string k) => D(a[k]).Select(kv => new KeyValuePair<string, int>(kv.Key, I(kv.Value)));
            return $"day {I(a["day"])} buckets {I(a["buckets"])} coins {I(a["coins"])} shards {I(a["shards"])} firstMeal {(bool)a["firstMeal"]}\n" +
                $"mats {Counts(C("mats"))}\nseeds {Counts(C("seeds"))}\ncrops {Counts(C("crops"))}\n" +
                $"dishes {string.Join(",", L(a["dishes"]).Cast<string>())}\nlevels {Counts(C("levels"))} salvage {Counts(C("salvage"))}\n" +
                $"plots {string.Join(" ", L(a["plots"]).Select(o => PlotSnap(D(o))))}";
        }
        static string PlotSnap(Dictionary<string, object> p) =>
            $"{((bool)p["plowed"] ? "P" : "r")}{p["crop"]}:{I(p["nights"])}:{I(p["dry"])}:{I(p["age"])}:{((bool)p["watered"] ? 1 : 0)}{((bool)p["stream"] ? 1 : 0)}{((bool)p["ready"] ? 1 : 0)}{((bool)p["wilted"] ? 1 : 0)}";

        [Test]
        public void WalksMatchThePrototype()
        {
            int digs = 0, steps = 0, cooks = 0, downs = 0, downActs = 0, staged = 0;
            foreach (var wo in walks)
            {
                var w = D(wo); var setup = D(w["setup"]);
                var dice = new Mulberry32Dice(I(w["seed"]));
                var s = CastleState.New(data);
                s.tier = I(setup["tier"]); s.day = I(setup["day"]); s.firstMeal = (bool)setup["firstMeal"];
                foreach (var kv in D(setup["seeds"])) s.SetSeeds(kv.Key, I(kv.Value));
                foreach (var kv in D(setup["crops"])) s.SetCrop(kv.Key, I(kv.Value));
                s.recipes = L(setup["recipes"]).Cast<string>().ToList();
                foreach (var kv in D(setup["levels"])) s.SetLevel(kv.Key, I(kv.Value));
                foreach (var kv in D(setup["salvage"])) s.SetSalvage(kv.Key, I(kv.Value));
                foreach (var kv in D(setup["mats"])) s.AddM(kv.Key, I(kv.Value));
                s.farluckDone = (bool)setup["farluckDone"]; s.buckets = I(setup["buckets"]);
                var warm = L(setup["warm"]).Cast<string>().ToList();
                var rules = new CastleRules(data, s);
                int gi = 0;
                foreach (var go in L(w["games"]))
                {
                    var g = D(go); string where = $"walk {w["seed"]} game {gi++} ({g["game"]})";
                    switch ((string)g["game"])
                    {
                        case "dig":
                        {
                            var dig = new DigGame(rules, dice, warm.Contains("shnee"));
                            var heard = L(g["heard"]).Cast<string>().ToList(); int k = 0;
                            foreach (var p in L(g["picks"]).Select(L))
                            {
                                var f = dig.Dig(I(p[0]), I(p[1]));
                                Assert.IsNotNull(f, where + " dig " + k);
                                Assert.AreEqual(heard[k++], DigGame.Mark(f.Value), where + " what Shnee called");
                            }
                            Assert.IsTrue(dig.Over, where + " over");
                            Assert.AreEqual(Expected(g["out"]), Said(dig.Result, null), where);
                            digs++;
                            break;
                        }
                        case "digDown":
                        {
                            var dd = new DigDown(rules, dice, warm.Contains("shnee"));
                            var outs = L(g["outs"]);
                            int k = 0;
                            foreach (var ao in L(g["acts"]))
                            {
                                var a = D(ao);
                                if (a.ContainsKey("tool")) dd.ChooseTool((string)a["tool"]);
                                else if (a.ContainsKey("rod")) dd.UseRod();
                                else if (a.ContainsKey("lantern")) dd.ArmLantern();
                                else Assert.IsTrue(dd.Dig(I(a["c"]), I(a["r"])), where + " act " + k);
                                Assert.AreEqual(Expected(outs[k]), Said(null, dd.Message), where + " act " + k);
                                k++; downActs++;
                            }
                            Assert.IsTrue(dd.Over, where + " over");
                            downs++;
                            break;
                        }
                        case "scrapUp":
                        {
                            if (s.Level("scrap") >= 2) new DigDown(rules, dice, warm.Contains("shnee")); else new DigGame(rules, dice, warm.Contains("shnee"));
                            if (rules.UpgradeScrap(out var said)) new DigDown(rules, dice, warm.Contains("shnee"));
                            Assert.AreEqual(Expected(g["out"]), Said(null, said), where);
                            break;
                        }
                        case "farm":
                        {
                            var farm = new FarmGame(rules, dice, warm.Contains("faux"));
                            foreach (var so in L(g["steps"]))
                            {
                                var st = D(so); steps++;
                                if (st.ContainsKey("rest")) { rules.Rest(); farm = new FarmGame(rules, dice, warm.Contains("faux")); }
                                else if (st.ContainsKey("upgrade"))
                                {
                                    Assert.IsNotNull(farm.Up, where + " an upgrade to buy");
                                    bool bought = farm.Upgrade(); var said = farm.Message;
                                    if (bought) farm = new FarmGame(rules, dice, warm.Contains("faux"));
                                    Assert.AreEqual(Expected(st["out"]), Said(null, said), where + " upgrade");
                                }
                                else
                                {
                                    if (st["seed"] is string seed) farm.PickSeed(seed);
                                    farm.Tap(I(st["tap"]));
                                    Assert.AreEqual(Expected(st["out"]), Said(farm.Result, farm.Message), where + " tap " + st["tap"]);
                                }
                                Assert.AreEqual(Snap(D(st["after"])), Snap(s), where + " after step " + steps);
                            }
                            break;
                        }
                        case "cook":
                        {
                            double t = (double)g["start"];
                            var cook = new CookGame(rules, dice, data.Recipe((string)g["recipe"]), t);
                            var hold = (string)g["hold"]; var hold2 = (string)g["hold2"];
                            var stirs = new HashSet<int>(L(g["stirFrames"]).Select(I)); var chops = new HashSet<int>(L(g["chopFrames"]).Select(I));
                            var spices = L(g["spiceTaps"]).Select(L).ToDictionary(p => I(p[0]), p => I(p[1]));
                            for (int f = 0; f < hold.Length; f++)
                            {
                                t += 16;
                                cook.Holding = hold[f] == '1'; cook.Holding2 = hold2[f] == '1';
                                if (stirs.Contains(f)) cook.Stir(t);
                                if (chops.Contains(f)) cook.Chop(t);
                                if (spices.TryGetValue(f, out var sp)) cook.Spice(sp, t);
                                bool done = cook.Step(t);
                                Assert.AreEqual(f == hold.Length - 1, done, where + " frame " + f);
                            }
                            Assert.AreEqual(Expected(g["out"]), Said(cook.Result, null), where);
                            cooks++; if (cook.Lv.Chop > 0) staged++;
                            break;
                        }
                        case "kitchenUp":
                        {
                            rules.UpgradeKitchen(out var said);
                            Assert.AreEqual(Expected(g["out"]), Said(null, said), where);
                            break;
                        }
                    }
                    Assert.AreEqual(Snap(D(g.ContainsKey("after") ? g["after"] : D(L(g["steps"]).Last())["after"])), Snap(s), where + " castle after");
                }
            }
            UnityEngine.Debug.Log($"[CastleParity] {walks.Count} walks: {digs} digs, {downs} dig-downs ({downActs} moves), {steps} farm steps, {cooks} cooks ({staged} in stages) match");
            Assert.Greater(digs, 20); Assert.Greater(downs, 50); Assert.Greater(staged, 15); Assert.Greater(steps, 200); Assert.Greater(cooks, 30);
        }

        /// <summary>Days pace the castle (N8, Nov 25): no sleep until Farluck's story is done, one dig and one cook a day, and the
        /// Creek Caves 3 days after the story ends, without the castle saying so (N8, Dec 2).</summary>
        [Test]
        public void DaysPaceTheCastle()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s);
            Assert.IsFalse(r.CanRest, "no sleep before Farluck's story is done");
            Assert.IsFalse(r.DugToday); Assert.AreEqual(3, r.DigsLeft);
            r.MarkDug(); r.MarkDug(); Assert.IsFalse(r.DugToday, "two digs leave one more"); Assert.AreEqual(1, r.DigsLeft);
            r.MarkDug(); Assert.IsTrue(r.DugToday, "three digs a day (N8, Dec 3)");
            StringAssert.Contains("once Cecil's story", r.NotToday("dug"));
            s.farluckDone = true; s.farluckQuestDone = true; s.questDoneDay = s.day;   // home from Farluck, Cecil's story done
            Assert.IsTrue(r.CanRest);
            Assert.AreEqual(3, r.DaysUntilCaves); Assert.IsFalse(r.CavesOpen);
            var next = r.NextStep();
            StringAssert.Contains(CastleRules.NoMission(s.day), next, "a waiting line, not the mission");
            StringAssert.DoesNotContain("Creek Caves", next); StringAssert.DoesNotContain("days", next);
            Assert.IsFalse(CastleRules.NoMissionLines.Any(l => l.Contains("Creek") || l.Contains("cave")), "no waiting line names the mission");
            Assert.Greater(Enumerable.Range(1, 30).Select(CastleRules.NoMission).Distinct().Count(), 4, "the line changes from day to day");
            r.Rest(); Assert.IsFalse(r.DugToday, "a new day, a new dig"); Assert.AreEqual(2, r.DaysUntilCaves);
            r.Rest(); r.Rest(); Assert.AreEqual(0, r.DaysUntilCaves); Assert.IsTrue(r.CavesOpen, "three nights later the caves open");
        }

        /// <summary>After a knockout, more paste: it fills an empty Item slot, or tops up the paste slot (N8, Dec 2).</summary>
        [Test]
        public void KnockoutBringsMorePaste()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s); s.dishes.Clear();
            r.GivePaste();
            Assert.AreEqual(Dishes.Paste, s.ready[0].name); Assert.AreEqual(3, s.ready[0].n);
            s.ready[0].n = 1; r.GivePaste();
            Assert.AreEqual(3, s.ready[0].n, "topped back up"); Assert.AreEqual(1, r.DishCount(Dishes.Paste), "the rest waits in the chest");
            Assert.IsTrue(s.ready[1].Empty);
        }

        // ---------------------------------------------------------------- the rules around the games
        [Test]
        public void BuildingFollowsTheOrder()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s);
            Assert.AreEqual(CastleRules.Open, r.PlotState("scrap"), "the Scrap Yard is fallen stone until Farluck");
            s.farluckDone = true; s.Tidy();
            Assert.AreEqual(CastleRules.Built, r.PlotState("scrap"), "home from Farluck, it opens");
            Assert.AreEqual(CastleRules.Buildable, r.PlotState("farm"), "the Farm has a cost and needs nothing");
            Assert.AreEqual(CastleRules.Open, r.PlotState("kitchen"), "the Kitchen needs the Farm");
            Assert.AreEqual(CastleRules.Open, r.PlotState("open2"), "open plots wait for the Kitchen");
            Assert.IsFalse(r.Build("farm"), "not enough stone yet");
            s.AddM("stone", 7); s.AddM("wood", 5); s.AddM("taroil", 1);
            Assert.IsTrue(r.Build("farm"));
            Assert.AreEqual(3, s.M("stone")); Assert.AreEqual(3, s.M("wood"));
            Assert.AreEqual(CastleRules.Buildable, r.PlotState("kitchen"));
            Assert.IsTrue(r.Build("kitchen"));
            Assert.AreEqual(0, s.M("stone")); Assert.AreEqual(0, s.M("wood")); Assert.AreEqual(0, s.M("taroil"));
            Assert.AreEqual(CastleRules.Buildable, r.PlotState("open2"));
            Assert.AreEqual(5, r.SectionsLeft().Count);
            s.AddM("stone", 5); s.AddM("wood", 2); s.AddM("taroil", 2);
            Assert.IsTrue(r.BuildSection("open2", "forge"));
            Assert.AreEqual("Forge", r.Room("open2").Name, "the plot takes the section's name");
            Assert.AreEqual("georgia", r.Room("open2").Who);
            Assert.AreEqual(CastleRules.Built, r.PlotState("open2"));
            Assert.AreEqual(4, r.SectionsLeft().Count);
            Assert.IsFalse(r.BuildSection("open3", "forge"), "one of each section");
        }

        [Test]
        public void RestGrowsWaitsAndWilts()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s);
            s.buckets = 0;
            s.plots.Add(new Plot { plowed = true, crop = "gorgrain", stream = true });
            s.plots.Add(new Plot { plowed = true, crop = "meloon" });
            Assert.AreEqual(1, r.Rest(out int wilted)); Assert.AreEqual(0, wilted);
            Assert.AreEqual(2, s.day); Assert.AreEqual(3, s.buckets);
            Assert.IsTrue(s.plots[0].ready, "the stream waters it");
            Assert.AreEqual(0, s.plots[1].nights, "a dry plot waits"); Assert.AreEqual(1, s.plots[1].dry);
            Assert.AreEqual("You rest a night and wake on day 2. 1 plot is ready to harvest.", CastleRules.RestMessage(s.day, 1));
            r.Rest(); Assert.AreEqual(1, s.plots[0].age); Assert.IsFalse(s.plots[0].wilted, "one night to spare");
            r.Rest(out wilted); Assert.AreEqual(1, wilted); Assert.IsTrue(s.plots[0].wilted, "left 2 nights, it wilts");
            Assert.AreEqual("You rest a night and wake on day 4. 1 plot has wilted.", CastleRules.RestMessage(s.day, 0, wilted));
        }

        [Test]
        public void FarmStartsSmallAndUpgrades()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s);
            var farm = new FarmGame(r, new Mulberry32Dice(3), false);
            Assert.AreEqual(4, Enumerable.Range(0, s.plots.Count).Count(farm.Open), "level 1: 4 plots");
            Assert.IsFalse(Enumerable.Range(0, s.plots.Count).Any(i => farm.Open(i) && farm.Stream[i]), "no stream at first");
            Assert.AreEqual("Farm level 2: Clear 4 more plots of land (4 Wood, 4 Stone)", farm.UpgradeLabel);
            Assert.IsFalse(farm.Upgrade()); StringAssert.StartsWith("You need", farm.Message);
            s.AddM("wood", 7); s.AddM("stone", 10); s.AddM("taroil", 2);
            Assert.IsTrue(farm.Upgrade()); farm = new FarmGame(r, new Mulberry32Dice(3), false);
            Assert.AreEqual(8, Enumerable.Range(0, s.plots.Count).Count(farm.Open));
            Assert.IsFalse(farm.Upgrade(), "the stream waits for Cecil"); StringAssert.Contains("Cecil", farm.Message);
            s.farluckDone = true;
            Assert.IsTrue(farm.Upgrade()); farm = new FarmGame(r, new Mulberry32Dice(3), false);
            Assert.AreEqual(12, Enumerable.Range(0, s.plots.Count).Count(farm.Open));
            Assert.IsNull(farm.Up, "the top level for now");
            // a plot by the stream needs no bucket
            int i = farm.Stream.IndexOf(true); s.SetSeeds("gorgrain", 1); farm.PickSeed("gorgrain");
            farm.Tap(i); Assert.IsTrue(s.plots[i].plowed); farm.Tap(i); Assert.AreEqual("gorgrain", s.plots[i].crop);
            Assert.AreEqual(FarmGame.Tapped.Growing, farm.Tap(i));
        }

        [Test]
        public void ForgeTakesAnyOre()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s); var gear = new List<string>();
            var sword = data.Gear("sword");
            s.AddM("oreGrerde", 1); s.AddM("wood", 1);
            Assert.IsFalse(r.CanMake(sword), "no skin");
            s.AddM("skin", 1);
            Assert.IsTrue(r.Make(sword, gear));
            Assert.AreEqual(0, r.OreTotal); CollectionAssert.Contains(gear, "sword");
            Assert.IsFalse(r.Make(sword, gear), "you have one");
        }

        [Test]
        public void ReadySlotsStackToThree()
        {
            var s = CastleState.New(data); var r = new CastleRules(data, s);
            for (int i = 0; i < 5; i++) s.dishes.Add("Tasty Gorgrain Porridge");
            Assert.AreEqual(3, r.SetReady(0, "Tasty Gorgrain Porridge", 5));
            Assert.AreEqual(2, r.DishCount("Tasty Gorgrain Porridge"));
            Assert.AreEqual("Tasty Gorgrain Porridge x3", CastleRules.ReadyText(s.ready[0]));
            r.SetReady(0, null, 0);
            Assert.AreEqual(5, r.DishCount("Tasty Gorgrain Porridge"), "they go back in the chest");
        }
    }
}
