using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Data;

namespace LightKeeper.Core.Dialog
{
    /// <summary>One answer the player can pick (the shared dialog format; see references/world/castle-comet.md).</summary>
    public sealed class DialogAnswer
    {
        /// <summary>The words on the button.</summary>
        public string Text;
        /// <summary>Where it leads: a node key, "talk:who[:key]", "play:game", "room:id", "close", "restyle", or a screen.</summary>
        public string Go;
        /// <summary>Only shown to a Keeper with this Style (Serious, Silly, Shy, Smug).</summary>
        public string Style;
        /// <summary>The opening questions: which Style this answer votes for.</summary>
        public string Vote;
        public string Clue;
        /// <summary>Charm DC (d20 + Charm). A miss goes to Fail instead; it never blocks the talk.</summary>
        public int Check;
        public string Fail;
        /// <summary>Beings this answer warms up.</summary>
        public string[] Works = Array.Empty<string>();
        public override string ToString() => Text;
    }

    /// <summary>A conditional jump when a node opens (the prototype's pre()): if Flag is set and Once not met yet.</summary>
    public sealed class DialogPre { public string Flag, Once, Go; }

    public sealed class DialogNode
    {
        public string Text = "", Next, Face, Clue;
        /// <summary>The answers, or null for a line you tap through.</summary>
        public List<DialogAnswer> Answers;
        /// <summary>A Style picker instead of answers.</summary>
        public bool Styles;
        /// <summary>For the opening result: the Style the answers chose (shown first, as "Keep").</summary>
        public string Keep;
        public DialogPre Pre;
    }

    public sealed class Person
    {
        public string Name = "", Role = "";
        /// <summary>The portrait background color (the prototype's hue).</summary>
        public string Hue = "#4a3c2b";
    }

    /// <summary>One of the castle folk as drawn (the prototype's CAST): Lifeform and Role. Art: Keepers/cast-&lt;id&gt;.</summary>
    public sealed class CastMember { public string Lifeform, Role; }

    /// <summary>Every talk tree, the beings who talk, and the words the runner needs. Read from Data/Dialog/*.json.</summary>
    public sealed class DialogData
    {
        public readonly Dictionary<string, Dictionary<string, DialogNode>> Trees = new Dictionary<string, Dictionary<string, DialogNode>>();
        public readonly Dictionary<string, Person> People = new Dictionary<string, Person>();
        public readonly Dictionary<string, CastMember> Cast = new Dictionary<string, CastMember>();
        /// <summary>What warming each being up gives you, said once.</summary>
        public readonly Dictionary<string, string> Perks = new Dictionary<string, string>();
        /// <summary>Each Lifeform's line for {LF} in the text.</summary>
        public readonly Dictionary<string, string> LifeformLines = new Dictionary<string, string>();
        public readonly Dictionary<string, string> StyleBlurbs = new Dictionary<string, string>();
        public List<string> Styles = new List<string> { "Serious", "Silly", "Shy", "Smug" };

        public DialogNode Node(string who, string key) =>
            who != null && key != null && Trees.TryGetValue(who, out var t) && t.TryGetValue(key, out var n) ? n : null;

        public static DialogData FromJson(string json)
        {
            var root = D(Json.Parse(json));
            var d = new DialogData();
            if (root.TryGetValue("styles", out var st) && st != null) d.Styles = L(st).Cast<string>().ToList();
            foreach (var kv in DOr(root, "styleBlurbs")) d.StyleBlurbs[kv.Key] = (string)kv.Value;
            foreach (var kv in DOr(root, "perks")) d.Perks[kv.Key] = (string)kv.Value;
            foreach (var kv in DOr(root, "lifeformLines")) d.LifeformLines[kv.Key] = (string)kv.Value;
            foreach (var kv in DOr(root, "people")) { var p = D(kv.Value); d.People[kv.Key] = new Person { Name = S(p, "name") ?? "", Role = S(p, "role") ?? "", Hue = S(p, "hue") ?? "#4a3c2b" }; }
            foreach (var kv in DOr(root, "cast")) { var c = D(kv.Value); d.Cast[kv.Key] = new CastMember { Lifeform = S(c, "lf"), Role = S(c, "role") }; }
            foreach (var tree in D(root["trees"]))
            {
                var nodes = new Dictionary<string, DialogNode>();
                foreach (var kv in D(tree.Value))
                {
                    var o = D(kv.Value);
                    var n = new DialogNode { Text = S(o, "t") ?? "", Next = S(o, "next"), Face = S(o, "face"), Clue = S(o, "clue"), Styles = o.TryGetValue("styles", out var s) && s is bool b && b };
                    if (o.TryGetValue("pre", out var pre) && pre != null) { var p = D(pre); n.Pre = new DialogPre { Flag = S(p, "flag"), Once = S(p, "once"), Go = S(p, "go") }; }
                    if (o.TryGetValue("c", out var c) && c != null)
                        n.Answers = L(c).Select(a => D(a)).Select(a => new DialogAnswer
                        {
                            Text = S(a, "t") ?? "", Go = S(a, "go"), Style = S(a, "s"), Vote = S(a, "vote"), Clue = S(a, "clue"), Fail = S(a, "fail"),
                            Check = a.TryGetValue("check", out var ck) && ck != null ? (int)(double)ck : 0,
                            Works = a.TryGetValue("works", out var w) && w != null ? L(w).Cast<string>().ToArray() : Array.Empty<string>(),
                        }).ToList();
                    nodes[kv.Key] = n;
                }
                d.Trees[tree.Key] = nodes;
            }
            return d;
        }

        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static Dictionary<string, object> DOr(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is Dictionary<string, object> d ? d : new Dictionary<string, object>();
        static List<object> L(object o) => (List<object>)o;
        static string S(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? v as string : null;
    }

    /// <summary>What talking remembers (the prototype's S): Style, who warmed to you, clues, who you met, and the hero.</summary>
    public sealed class DialogState
    {
        /// <summary>Serious, Silly, Shy or Smug; null until the opening questions pick one.</summary>
        public string Style;
        public string Name, Role, Lifeform;
        /// <summary>Story flags a node can check (for example "farluckDone").</summary>
        public readonly HashSet<string> Flags = new HashSet<string>();
        public readonly List<string> Warm = new List<string>();
        public readonly HashSet<string> Met = new HashSet<string>();
        public readonly List<string> Clues = new List<string>();
        /// <summary>Dishes in the Barracks chest.</summary>
        public readonly List<string> Dishes = new List<string>();
    }
}
