using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;

namespace LightKeeper.Core.Dialog
{
    /// <summary>One button in a talk: an answer, or a Style to pick.</summary>
    public sealed class DialogChoice
    {
        public DialogAnswer Answer;
        /// <summary>For a Style picker: the Style, and whether it is the one your answers chose ("Keep").</summary>
        public string Style;
        public bool Keep;
        public bool IsStyle => Style != null;
        public override string ToString() => IsStyle ? (Keep ? "Keep " : "") + Style : Answer.Text;
    }

    /// <summary>
    /// Plays talk trees, ported from castle-comet.html's dialog engine (openTalk, done, pickAnswer, chooseStyle, route,
    /// advance). No drawing: the game shows <see cref="Text"/> and <see cref="Choices"/>, calls <see cref="Choose"/> or
    /// <see cref="Tap"/>, and reads what happened from <see cref="Exits"/>, <see cref="Toasts"/> and <see cref="Rolls"/>
    /// (cleared by <see cref="TakeEvents"/>).
    /// Rules: Style answers show only for that Style; a Charm check (d20 + Charm against the DC) picks the reply and
    /// never blocks; a Keeper with no Style yet answers the three opening questions first.
    /// </summary>
    public sealed class DialogRunner
    {
        public readonly DialogData Data;
        public readonly DialogState State;
        readonly IDice dice;
        readonly Func<int> charm;

        public bool IsOpen { get; private set; }
        /// <summary>Whose tree is open ("bruxanna", "narrator", "past"...).</summary>
        public string Who { get; private set; }
        public string Key { get; private set; }
        public DialogNode Node { get; private set; }
        /// <summary>The line, with {NAME}, {ROLE} and {LF} filled in. May hold &lt;em&gt; and &lt;b&gt; from the prototype.</summary>
        public string Text { get; private set; } = "";
        public List<DialogChoice> Choices { get; private set; } = new List<DialogChoice>();
        /// <summary>No buttons: tap to go on (or to close).</summary>
        public bool WaitsForTap => IsOpen && Choices.Count == 0;
        /// <summary>Tapping goes on to another line (otherwise it closes the talk).</summary>
        public bool TapContinues => WaitsForTap && Node.Next != null;

        /// <summary>The opening questions' votes so far.</summary>
        public readonly List<string> Votes = new List<string>();
        (string who, string key)? afterStyle;

        /// <summary>Screens the talk asks for, in order: "play:dig", "room:scrap", "rest", "future", "avatar", "trip"...</summary>
        public readonly List<string> Exits = new List<string>();
        /// <summary>Short messages to pop up: warmed to you, your Style, a new clue.</summary>
        public readonly List<string> Toasts = new List<string>();
        /// <summary>Charm check lines ("Charm check: rolled 14 + 2 Charm = 16 vs 12. Success!").</summary>
        public readonly List<string> Rolls = new List<string>();
        /// <summary>Raised for each Charm check: who you talked to, the d20, your Charm, the DC, and whether it worked.</summary>
        public event Action<string, int, int, int, bool> Checked;
        /// <summary>Raised the first time a being warms to you (the game gives the perk).</summary>
        public event Action<string> Warmed;

        static readonly HashSet<string> Screens = new HashSet<string> { "future", "avatar", "weapons", "learn", "battle", "yard", "trip", "openchest" };

        public DialogRunner(DialogData data, DialogState state, IDice dice, Func<int> charm)
        {
            Data = data; State = state; this.dice = dice; this.charm = charm;
        }

        /// <summary>The face shown for the current line.</summary>
        public string Face => Node?.Face ?? (Who == "kitchen" ? "bruxanna" : Who == "past" ? "narrator" : Who);
        public string SpeakerName => Data.People.TryGetValue(Face ?? "", out var p) ? p.Name : "";
        public string SpeakerRole => Who == "kitchen" ? "Kitchen" : Data.People.TryGetValue(Face ?? "", out var p) ? p.Role : "";

        public (List<string> exits, List<string> toasts, List<string> rolls) TakeEvents()
        {
            var r = (Exits.ToList(), Toasts.ToList(), Rolls.ToList());
            Exits.Clear(); Toasts.Clear(); Rolls.Clear();
            return r;
        }

        // ================================================================ opening a line (openTalk + done)
        public void Open(string who, string key = "start")
        {
            if (State.Style == null && who != "narrator" && who != "past") { afterStyle = (who, key); Votes.Clear(); who = "narrator"; key = "q1"; }
            var nd = Data.Node(who, key);
            if (nd?.Pre != null && State.Flags.Contains(nd.Pre.Flag) && !State.Met.Contains(nd.Pre.Once))
            {
                State.Met.Add(nd.Pre.Once); key = nd.Pre.Go; nd = Data.Node(who, key);
            }
            if (who == "narrator" && key == "result")
            {
                var win = WakeStyle(Votes);
                nd = new DialogNode { Text = $"Your answers say your Style is <b>{win}</b>. You can keep it or choose another.", Styles = true, Keep = win };
            }
            if (nd == null) { Close(); return; }
            Node = nd; Who = who; Key = key; IsOpen = true;
            string text = nd.Text.Replace("{NAME}", string.IsNullOrEmpty(State.Name) ? "Light Keeper" : State.Name)
                                 .Replace("{ROLE}", string.IsNullOrEmpty(State.Role) ? "Light Keeper" : State.Role);
            int lf = text.IndexOf("{LF}", StringComparison.Ordinal); // the prototype replaces only the first
            if (lf >= 0) text = text.Substring(0, lf) + (State.Lifeform != null && Data.LifeformLines.TryGetValue(State.Lifeform, out var line) ? line : "") + text.Substring(lf + 4);
            if (who == "you" && key == "chest") text = State.Dishes.Count > 0 ? "Inside: " + string.Join(", ", State.Dishes) + "." : "The chest is empty. Dishes from the Kitchen will go here.";
            if (who == "you" && key == "mirror") text = $"You see a Light Keeper with a <b>{State.Style}</b> Style looking back.";
            if (nd.Clue != null) AddClue(nd.Clue);
            State.Met.Add(who);
            Text = text;

            if (nd.Styles)
            {
                var order = nd.Keep != null ? new[] { nd.Keep }.Concat(Data.Styles.Where(x => x != nd.Keep)) : Data.Styles;
                Choices = order.Select((s, i) => new DialogChoice { Style = s, Keep = nd.Keep != null && i == 0 }).ToList();
            }
            else if (nd.Answers != null) Choices = nd.Answers.Where(a => a.Style == null || a.Style == State.Style).Select(a => new DialogChoice { Answer = a }).ToList();
            else Choices = new List<DialogChoice>();
        }

        public void Close() { IsOpen = false; Choices = new List<DialogChoice>(); }

        // ================================================================ answering (pickAnswer, chooseStyle, route, advance)
        public void Choose(int index)
        {
            if (!IsOpen || index < 0 || index >= Choices.Count) throw new ArgumentOutOfRangeException(nameof(index));
            var ch = Choices[index];
            if (ch.IsStyle) { ChooseStyle(ch.Style); return; }
            var c = ch.Answer;
            if (c.Vote != null) Votes.Add(c.Vote);
            if (c.Clue != null) AddClue(c.Clue);
            foreach (var w in c.Works) WarmUp(w);
            if (c.Check > 0)
            {
                int cm = charm(), d = dice.Roll(20), tot = d + cm; bool ok = tot >= c.Check;
                Rolls.Add($"Charm check: rolled {d} + {cm} Charm = {tot} vs {c.Check}. {(ok ? "Success!" : "Not this time.")}");
                Checked?.Invoke(Who, d, cm, c.Check, ok);
                Route(ok ? c.Go : c.Fail);
                return;
            }
            Route(c.Go);
        }

        /// <summary>Taps through a line with no answers: on to the next one, or close.</summary>
        public void Tap()
        {
            if (!IsOpen || Node.Answers != null || Node.Styles) return;
            if (Node.Next != null) Route(Node.Next); else Close();
        }

        void ChooseStyle(string st)
        {
            State.Style = st;
            Toasts.Add($"Your Style: {st}. You get a bonus {st} answer in each talk.");
            if (afterStyle.HasValue) { var (w, k) = afterStyle.Value; afterStyle = null; Open(w, k); } else Close();
        }

        void WarmUp(string who)
        {
            if (State.Warm.Contains(who)) return;
            State.Warm.Add(who);
            Toasts.Add($"{(Data.People.TryGetValue(who, out var p) ? p.Name : who)} warmed to you. {(Data.Perks.TryGetValue(who, out var perk) ? perk : "undefined")}");
            Warmed?.Invoke(who);
        }

        void AddClue(string c)
        {
            if (State.Clues.Contains(c)) return;
            State.Clues.Add(c); Toasts.Add("New clue in your Journal");
        }

        void Route(string go)
        {
            if (go == null || go == "close") { Close(); return; }
            if (go == "restyle") { afterStyle = null; Open("narrator", "change"); return; }
            if (go == "rest") { Close(); Exits.Add("rest"); return; }
            if (Screens.Contains(go))
            {
                Close(); Exits.Add(go);
                if (go == "future") State.Style = StyleFromVotes(Votes); // Create Your Past ends: its answers set the Style
                return;
            }
            if (go.StartsWith("talk:", StringComparison.Ordinal)) { var p = go.Split(':'); Open(p[1], p.Length > 2 && p[2] != "" ? p[2] : "start"); return; }
            if (go.StartsWith("play:", StringComparison.Ordinal) || go.StartsWith("room:", StringComparison.Ordinal)) { Close(); Exits.Add(go); return; }
            Open(Who, go);
        }

        // ================================================================ Style from votes
        /// <summary>The wake-up questions' Style: the most votes; a tie keeps the one that got there first (openTalk "result").</summary>
        public static string WakeStyle(IList<string> votes)
        {
            var count = new Dictionary<string, int>();
            foreach (var v in votes) count[v] = count.TryGetValue(v, out var n) ? n + 1 : 1;
            string a = votes.Count > 0 ? votes[0] : "Serious";
            foreach (var v in votes) if (count[v] > (count.TryGetValue(a, out var ca) ? ca : 0)) a = v;
            return a;
        }

        /// <summary>Create Your Past's Style: the most votes; a tie goes to the one voted most recently (styleFromVotes).</summary>
        public static string StyleFromVotes(IList<string> votes)
        {
            var count = new Dictionary<string, int>(); var last = new Dictionary<string, int>();
            for (int i = 0; i < votes.Count; i++) { var v = votes[i]; count[v] = count.TryGetValue(v, out var n) ? n + 1 : 1; last[v] = i; }
            return count.Keys.OrderByDescending(k => count[k]).ThenByDescending(k => last[k]).FirstOrDefault() ?? "Serious";
        }
    }
}
