using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Data;
using LightKeeper.Core.Farluck;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// Farluck Farm against the prototype's own page. tools/make_farluck_data.mjs plays farluck-adventure.html in headless
    /// Edge (inside a frame, as the castle runs it) with seeded verbs, spots, answers, shed-fight results and Return
    /// Shard breaks, and records each step: the narration, the dialog box (who, words, answers), toasts, the mission
    /// message, and the scene, flags, Pack and Journal after. These tests make the same moves with FarluckAdventure.
    /// If they disagree, the C# is wrong: never edit the fixtures or the prototype.
    /// </summary>
    public class FarluckParityTests
    {
        static FarluckData data;
        static List<object> walks;

        internal static string DataPath() => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data", "Farluck", "farluck.json");
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static int I(object o) => (int)(double)o;

        [OneTimeSetUp]
        public void Load()
        {
            data = FarluckData.FromJson(File.ReadAllText(DataPath()));
            walks = L(D(Json.Parse(File.ReadAllText(HexGridParityTests.FixturePath("farluck.json"))))["walks"]);
        }

        [Test]
        public void DataHasTheFarm()
        {
            CollectionAssert.AreEqual(new[] { "Walk", "Look", "Use", "Talk", "Take" }, data.Verbs);
            CollectionAssert.AreEqual(new[] { "clearing", "lane", "yard" }, data.Scenes.Select(s => s.Id));
            Assert.AreEqual("lane", data.Scene("clearing").HotSpot("east").Exit);
            Assert.AreEqual("thread", data.Scene("clearing").HotSpot("thread").HideIf);
            Assert.AreEqual(4, data.Thoughts.Count);
            Assert.AreEqual("Stringbow", data.RoleWeapon["Maverick"]);
        }

        static string Snap(Dictionary<string, object> a) =>
            $"scene {a["scene"]} busy {(bool)a["busy"]}\nflags {string.Join(",", D(a["flags"]).Keys.OrderBy(k => k, System.StringComparer.Ordinal))}\n" +
            $"pack {string.Join(",", D(a["pack"]).Select(kv => kv.Key + "=" + I(kv.Value)))}\njournal {string.Join(" | ", L(a["journal"]).Cast<string>())}";
        static string Snap(FarluckAdventure f) =>
            $"scene {f.Scene.Id} busy {f.Busy}\nflags {string.Join(",", f.Flags.OrderBy(k => k, System.StringComparer.Ordinal))}\n" +
            $"pack {string.Join(",", f.Pack.Select(kv => kv.Key + "=" + kv.Value))}\njournal {string.Join(" | ", f.Journal)}";
        static string Box(object o)
        {
            if (o == null) return "none";
            var b = D(o);
            return $"{b["who"]}: {b["text"]}\n" + string.Join("\n", L(b["opts"]).Select(D).Select(x => $"- {x["t"]} [{x["s"]}]"));
        }
        static string Box(FarluckAdventure f) => f.Box == null ? "none" :
            $"{(f.Box.Who == "Narrator" ? "" : f.Box.Who)}: {f.Box.Text}\n" + string.Join("\n", f.Box.Options.Select(x => $"- {x.Text} [{x.Style}]"));
        static string Toasts(object o) => string.Join(" | ", L(o).Select(L).Select(t => t[0] + ": " + t[1]));
        static string Toasts(FarluckAdventure f) => string.Join(" | ", f.Toasts.Select(t => t.title + ": " + t.text));
        static string Posted(object o)
        {
            var list = L(o); if (list.Count == 0) return "none";
            var p = D(list[0]); var type = ((string)p["type"]).Replace("cq-mission-", "");
            string pack = string.Join(",", L(p["pack"]).Select(D).Select(x => x["k"] + "=" + I(x["n"])));
            if (type == "ko") return $"ko pack {pack}";
            if (type == "close") return $"close via {p["via"]} pack {pack} shards {I(p["returnShards"])}";
            var g = D(p["gifts"]); var seeds = D(g["seeds"]);
            return $"done via {p["via"]} pack {pack} shards {I(p["returnShards"])} seeds {I(seeds["gorgrain"])}/{I(seeds["charbean"])} soups {L(g["dishes"]).Count} recipe {L(g["recipes"]).Count > 0} " +
                $"anchors {string.Join(",", L(p["anchors"]).Cast<string>())} clues {string.Join(" | ", L(p["clues"]).Cast<string>())}";
        }
        static string Posted(FarluckResult r)
        {
            if (r == null) return "none";
            string pack = string.Join(",", r.Pack.Select(x => x.Key + "=" + x.Value));
            if (r.Type == "ko") return $"ko pack {pack}";
            if (r.Type == "close") return $"close via {r.Via} pack {pack} shards {r.ReturnShards}";
            return $"done via {r.Via} pack {pack} shards {r.ReturnShards} seeds {r.Gorgrain}/{r.Charbean} soups {r.Soups} recipe {r.Recipe} " +
                $"anchors {string.Join(",", r.Anchors)} clues {string.Join(" | ", r.Clues)}";
        }

        [Test]
        public void WalksMatchThePrototype()
        {
            int steps = 0, done = 0;
            foreach (var wo in walks)
            {
                var w = D(wo); var cfg = D(w["cfg"]); string where0 = "walk " + w["seed"];
                bool hearth = cfg.TryGetValue("start", out var st) && (string)st == "farluck-hearth";
                var f = new FarluckAdventure(data, (string)cfg["style"], I(cfg["returnShards"]), hearth);
                var start = D(w["start"]);
                Assert.AreEqual((string)start["out"], f.Said, where0 + " opening line");
                Assert.AreEqual(Snap(D(start["after"])), Snap(f), where0 + " at the start");
                int k = 0;
                foreach (var so in L(w["steps"]))
                {
                    var s = D(so); string where = where0 + " step " + k++;
                    string before = f.Said;
                    if (s.ContainsKey("pick")) f.Answer(I(s["pick"]));
                    else if (s.ContainsKey("battle")) f.BattleClosed((bool)s["battle"]);
                    else if (s.ContainsKey("shard")) f.UseShard();
                    else { f.Act((string)s["verb"], (string)s["hot"]); where += $" ({s["verb"]} {s["hot"]})"; }
                    string said = f.Said == before ? null : f.Said;
                    Assert.AreEqual(s["out"] as string, said, where + " narration");
                    Assert.AreEqual(Box(s["box"]), Box(f), where + " box");
                    Assert.AreEqual(Toasts(s["toasts"]), Toasts(f), where + " toasts");
                    Assert.AreEqual(Posted(s["posted"]), Posted(f.Result), where + " mission message");
                    Assert.AreEqual(Snap(D(s["after"])), Snap(f), where + " after");
                    if (f.Result != null && f.Result.Type == "done") done++;
                    steps++;
                }
            }
            UnityEngine.Debug.Log($"[FarluckParity] {walks.Count} walks, {steps} steps, {done} missions done: all match");
            Assert.Greater(steps, 1000); Assert.Greater(done, 5);
        }
    }
}
