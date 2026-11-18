using System.Collections.Generic;
using System.IO;
using System.Linq;
using LightKeeper.Core.Data;
using LightKeeper.Core.Dialog;
using LightKeeper.Core.Dice;
using NUnit.Framework;

namespace LightKeeper.Core.Tests
{
    /// <summary>
    /// DialogRunner against the prototype's own dialog engine. tools/make_dialog_data.mjs runs castle-comet.html's
    /// openTalk/pickAnswer/route in Node on 300 seeded walks (random trees, Styles, Charm and answer picks) and records
    /// every line, the answers shown, Charm rolls, messages and exits. These tests replay the walks and compare.
    /// If they disagree, the C# is wrong: never edit the fixtures or the prototype.
    /// </summary>
    public class DialogParityTests
    {
        static DialogData data;
        static Dictionary<string, object> fx;

        internal static string DialogPath() => Path.Combine(UnityEngine.Application.dataPath, "_Project", "Data", "Dialog", "castle-comet.json");
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static int I(object o) => (int)(double)o;
        static List<string> Strs(object o) => L(o).Select(x => (string)x).ToList();

        [OneTimeSetUp]
        public void Load()
        {
            data = DialogData.FromJson(File.ReadAllText(DialogPath()));
            fx = D(Json.Parse(File.ReadAllText(HexGridParityTests.FixturePath("dialog.json"))));
        }

        [Test]
        public void DataHasEveryTree()
        {
            foreach (var t in new[] { "narrator", "bruxanna", "kitchen", "wexler", "shnee", "faux", "you", "past", "boutique", "treywind", "georgia", "tata", "meya", "sloan" })
                Assert.AreEqual(true, data.Trees.ContainsKey(t), t);
            Assert.AreEqual(12, data.Node("wexler", "start").Answers.First(a => a.Check > 0).Check);
            Assert.AreEqual("wake", data.Node("treywind", "start").Pre.Go);
            Assert.AreEqual(5, data.LifeformLines.Count);
        }

        static string View(DialogRunner r)
        {
            var ch = r.Node.Styles
                ? string.Join(" | ", r.Choices.Select(c => "style " + c.Style))
                : string.Join(" | ", r.Choices.Select(c => $"{c.Answer.Text} [{c.Answer.Style ?? "-"}] {c.Answer.Check}"));
            return $"{r.Who} · {r.Text} · more={r.WaitsForTap} styles={r.Node.Styles} keep={r.Node.Keep ?? "-"} · {ch}";
        }

        static string View(Dictionary<string, object> v)
        {
            bool styles = (bool)v["styles"];
            var choices = L(v["choices"]).Select(D).ToList();
            var ch = styles
                ? string.Join(" | ", choices.Select(c => "style " + c["style"]))
                : string.Join(" | ", choices.Select(c => $"{c["t"]} [{(c["s"] as string) ?? "-"}] {I(c["check"])}"));
            return $"{v["who"]} · {v["text"]} · more={v["more"]} styles={styles} keep={(v["keep"] as string) ?? "-"} · {ch}";
        }

        static string Events((List<string> exits, List<string> toasts, List<string> rolls) e) =>
            $"exits[{string.Join(", ", e.exits)}] toasts[{string.Join(", ", e.toasts)}] rolls[{string.Join(", ", e.rolls)}]";

        static string Events(Dictionary<string, object> a) =>
            $"exits[{string.Join(", ", Strs(a["exits"]))}] toasts[{string.Join(", ", Strs(a["toasts"]))}] rolls[{string.Join(", ", Strs(a["rolls"]))}]";

        [Test]
        public void WalksMatchThePrototypeLineForLine()
        {
            var misses = new List<string>();
            int steps = 0, rolls = 0;
            foreach (var wo in L(fx["walks"]))
            {
                var w = D(wo); int seed = I(w["seed"]);
                var st = D(w["state"]); var hero = D(st["hero"]);
                var state = new DialogState { Style = st["style"] as string, Name = (string)hero["name"], Role = (string)hero["role"], Lifeform = (string)hero["lf"] };
                if ((bool)st["farluckDone"]) state.Flags.Add("farluckDone");
                if (st.ContainsKey("caveDone") && (bool)st["caveDone"]) state.Flags.Add("caveDone");
                state.Dishes.AddRange(Strs(st["dishes"]));
                int charm = I(w["charm"]);
                var r = new DialogRunner(data, state, new Mulberry32Dice(seed), () => charm);
                string where = $"seed {seed}";
                bool Same(string what, string want, string got)
                {
                    if (want == got) return true;
                    misses.Add($"{where}, {what}:\n  want: {want}\n  got:  {got}"); return false;
                }
                bool ok = true;
                foreach (var so in L(w["segs"]))
                {
                    var seg = D(so); var open = Strs(seg["open"]);
                    r.Open(open[0], open[1]);
                    where = $"seed {seed}, open {open[0]}.{open[1]}";
                    if (!(ok = Same("after open", Events(D(seg["after"])), Events(r.TakeEvents())))) break;
                    int k = 0;
                    foreach (var xo in L(seg["steps"]))
                    {
                        var x = D(xo); where = $"seed {seed}, open {open[0]}.{open[1]}, step {k++}";
                        if (!(ok = r.IsOpen)) { misses.Add(where + ": the talk closed early"); break; }
                        if (!(ok = Same("view", View(D(x["view"])), View(r)))) break;
                        if (x.ContainsKey("pick")) r.Choose(I(x["pick"])); else r.Tap();
                        var after = D(x["after"]); rolls += L(after["rolls"]).Count; steps++;
                        if (!(ok = Same("after", Events(after), Events(r.TakeEvents())))) break;
                    }
                    if (!ok) break;
                }
                if (ok)
                {
                    var end = D(w["end"]);
                    Same("end Style", (end["style"] as string) ?? "-", state.Style ?? "-");
                    Same("end warm", string.Join(",", Strs(end["warm"])), string.Join(",", state.Warm.OrderBy(x => x, System.StringComparer.Ordinal)));
                    Same("end clues", string.Join(" / ", Strs(end["clues"])), string.Join(" / ", state.Clues));
                    Same("end met", string.Join(",", Strs(end["met"])), string.Join(",", state.Met.OrderBy(x => x, System.StringComparer.Ordinal)));
                    Same("end votes", string.Join(",", Strs(end["votes"])), string.Join(",", r.Votes));
                }
                if (misses.Count >= 5) break;
            }
            Assert.AreEqual(0, misses.Count, $"{misses.Count} walk(s) differ (first ones):\n" + string.Join("\n", misses.Take(5)));
            Assert.AreEqual(true, steps > 2000 && rolls > 10, $"only {steps} steps and {rolls} Charm checks checked");
        }

        [Test]
        public void NoStyleMeansTheOpeningQuestionsFirst()
        {
            var state = new DialogState();
            var r = new DialogRunner(data, state, new Mulberry32Dice(1), () => 2);
            r.Open("wexler");
            Assert.AreEqual("narrator", r.Who);
            Assert.AreEqual("q1", r.Key);
            r.Choose(1); r.Choose(1); r.Choose(0);   // Silly, Silly, Serious
            Assert.AreEqual("Silly", r.Node.Keep);
            Assert.AreEqual(true, r.Choices[0].Keep);
            r.Choose(0);                              // keep Silly: back to Wexler, with his Silly answer showing
            Assert.AreEqual("Silly", state.Style);
            Assert.AreEqual("wexler", r.Who);
            Assert.AreEqual(true, r.Choices.Any(c => c.Answer.Style == "Silly"));
            Assert.AreEqual(false, r.Choices.Any(c => c.Answer.Style != null && c.Answer.Style != "Silly"));
        }

        [Test]
        public void StyleVoteTies()
        {
            Assert.AreEqual("Silly", DialogRunner.WakeStyle(new[] { "Silly", "Shy", "Shy", "Silly" }), "wake-up: the first to the top count wins");
            Assert.AreEqual("Silly", DialogRunner.StyleFromVotes(new[] { "Shy", "Silly", "Shy", "Silly" }), "Create Your Past: the latest of the tied wins");
            Assert.AreEqual("Serious", DialogRunner.StyleFromVotes(new string[0]));
        }
    }
}
