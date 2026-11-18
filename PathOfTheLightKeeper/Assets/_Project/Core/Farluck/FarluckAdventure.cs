using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Data;
using LightKeeper.Core.Dice;

namespace LightKeeper.Core.Farluck
{
    /// <summary>A clickable spot in a Farluck scene: its box and where you stand to use it (farluck-adventure.html SCENES).</summary>
    public sealed class HotInfo
    {
        public string Id, Name, Exit, HideIf;
        public float[] Rect, Stand, Glint;
        public bool Clue;
        public float CenterX => Rect[0] + Rect[2] / 2;
    }

    public sealed class SceneInfo { public string Id, Name; public float[] Bounds, Start; public List<HotInfo> Hot = new List<HotInfo>(); public HotInfo HotSpot(string id) => Hot.FirstOrDefault(h => h.Id == id); }

    /// <summary>Farluck Farm's tables, from tools/make_farluck_data.mjs (Data/Farluck/farluck.json).</summary>
    public sealed class FarluckData
    {
        public List<string> Verbs = new List<string>();
        public List<SceneInfo> Scenes = new List<SceneInfo>();
        public Dictionary<string, List<string>> Thoughts = new Dictionary<string, List<string>>(), PlaceThoughts = new Dictionary<string, List<string>>();
        public Dictionary<string, string> RoleWeapon = new Dictionary<string, string>(), RoleFrame = new Dictionary<string, string>();
        public SceneInfo Scene(string id) => Scenes.FirstOrDefault(s => s.Id == id);

        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static float[] F(object o) => o is List<object> l ? l.Select(x => (float)(double)x).ToArray() : null;

        public static FarluckData FromJson(string json)
        {
            var root = D(Json.Parse(json)); var d = new FarluckData();
            d.Verbs = L(root["verbs"]).Cast<string>().ToList();
            foreach (var so in L(root["scenes"]))
            {
                var s = D(so);
                d.Scenes.Add(new SceneInfo
                {
                    Id = (string)s["id"], Name = (string)s["name"], Bounds = F(s["bounds"]), Start = F(s["start"]),
                    Hot = L(s["hot"]).Select(D).Select(h => new HotInfo
                    {
                        Id = (string)h["id"], Name = (string)h["name"], Rect = F(h["rect"]), Stand = F(h["stand"]), Exit = h["exit"] as string,
                        Clue = h["clue"] is bool c && c, Glint = F(h["glint"]), HideIf = h["hideIf"] as string,
                    }).ToList(),
                });
            }
            foreach (var kv in D(root["thoughts"])) d.Thoughts[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var kv in D(root["placeThoughts"])) d.PlaceThoughts[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var kv in D(root["roleWeapon"])) d.RoleWeapon[kv.Key] = (string)kv.Value;
            foreach (var kv in D(root["roleFrame"])) d.RoleFrame[kv.Key] = (string)kv.Value;
            return d;
        }
    }

    /// <summary>How a trip to Farluck ends (the prototype's cq-mission-done / -close / -ko messages).</summary>
    public sealed class FarluckResult
    {
        /// <summary>"done" (Cecil's gifts in hand), "close" (home early) or "ko" (knocked out).</summary>
        public string Type;
        /// <summary>"hearth" or "shard" (not for a knockout).</summary>
        public string Via;
        public List<KeyValuePair<string, int>> Pack = new List<KeyValuePair<string, int>>();
        public int Gorgrain, Charbean, Soups, ReturnShards;
        public bool Recipe;
        public List<string> Anchors = new List<string>(), Clues = new List<string>();
    }

    /// <summary>
    /// Farluck Farm (farluck-adventure.html): walk the old landing stones, the farm lane and Cecil's farmyard. Pick a verb
    /// (Walk, Look, Use, Talk, Take) and a spot; Look reads from where you stand, the rest walk there first, and a Walk on a
    /// path changes scene. Cecil asks for help with the seed shed (answers by Style, some warm him to you); opening the
    /// shed starts the gremlin fight; winning brings Cecil's gifts and his hearth as a way home. The Return Shard, or the
    /// hearth after the gifts, ends the trip with a <see cref="FarluckResult"/>. Every line is the prototype's.
    /// </summary>
    public sealed class FarluckAdventure
    {
        public sealed class Choice { public string Text, Style; internal Action Then; internal bool Warms; }
        public sealed class AskBox { public string Who, Text; public List<Choice> Options; internal Action After; }

        public readonly FarluckData Data;
        public readonly string Style;
        public SceneInfo Scene { get; private set; }
        public readonly HashSet<string> Flags = new HashSet<string>();
        /// <summary>The Pack, in the order things went in ("Return Shard" first).</summary>
        public readonly List<KeyValuePair<string, int>> Pack = new List<KeyValuePair<string, int>>();
        public readonly List<string> Journal = new List<string>();
        public bool Busy { get; private set; }
        public AskBox Box { get; private set; }
        /// <summary>The last narration line (it may hold &lt;em&gt;), and how many lines have been said.</summary>
        public string Said { get; private set; } = "";
        public int SaidCount { get; private set; }
        /// <summary>Toasts from the last thing you did, then the ones that come a few seconds later.</summary>
        public readonly List<(string title, string text)> Toasts = new List<(string, string)>(), LaterToasts = new List<(string, string)>();
        public FarluckResult Result { get; private set; }
        /// <summary>Set when the shed fight should start (the game opens the battle, then calls BattleClosed).</summary>
        public bool BattleWaiting { get; private set; }
        public float HeroX, HeroY;

        public const string Shard = "Return Shard", Thread = "Red cloak thread", Gorgrain = "Gorgrain seeds", Charbean = "Char Bean seeds", Soup = "Char Bean Soup", Recipe = "Recipe: Char Bean Soup";

        /// <param name="style">Your Keeper's Style (Serious, Silly, Shy or Smug).</param>
        /// <param name="atHearth">A return trip that lands at Cecil's hearth (the farm already helped).</param>
        public FarluckAdventure(FarluckData data, string style, int returnShards = 1, bool atHearth = false)
        {
            Data = data; Style = string.IsNullOrEmpty(style) ? "Serious" : style;
            AddPack(Shard, returnShards); if (returnShards == 0) { } // the prototype keeps the 0 entry
            if (atHearth)
            {
                foreach (var f in new[] { "met", "cleared", "gifts", "hearth", "thread" }) Flags.Add(f);
                Load("yard"); HeroX = 230; HeroY = 450;
                Say("<em>Back at Farluck.</em> You step out of the light by Cecil's warm hearth. He looks up from his soup. \"Back already? That well's still dry, friend.\"");
            }
            else
            {
                Load("clearing");
                Say("<em>Chapter 1.</em> Wexler's beam sets you down on a ring of old landing stones. Somewhere east, a chimney is smoking. Look around, then follow the path. Your Return Shard can take you home any time.");
            }
        }

        public int PackCount(string k) { foreach (var kv in Pack) if (kv.Key == k) return kv.Value; return 0; }
        void AddPack(string k, int n)
        {
            int i = Pack.FindIndex(kv => kv.Key == k);
            if (i >= 0) Pack[i] = new KeyValuePair<string, int>(k, Pack[i].Value + n); else Pack.Add(new KeyValuePair<string, int>(k, n));
        }
        void Note(string t) { if (!Journal.Contains(t)) Journal.Add(t); }
        void Say(string t) { Said = t; SaidCount++; }
        void Toast(string a, string b) => Toasts.Add((a, b));
        void Ask(string who, string text, List<Choice> opts, Action after = null) =>
            Box = new AskBox { Who = who, Text = text, Options = opts.Where(o => o.Style == "" || o.Style == Style).ToList(), After = after };
        static Choice C(string t, string s = "", Action then = null, bool warms = false) => new Choice { Text = t, Style = s, Then = then, Warms = warms };

        void Load(string id) { Scene = Data.Scene(id); HeroX = Scene.Start[0]; HeroY = Scene.Start[1]; }

        /// <summary>The spots you can click right now (the red thread goes once you take it).</summary>
        public IEnumerable<HotInfo> Visible => Scene.Hot.Where(h => h.HideIf == null || !Flags.Contains(h.HideIf));

        /// <summary>act(h) with a verb. Does nothing while a box is open or a fight is on.</summary>
        public void Act(string verb, string hotId)
        {
            Toasts.Clear();
            var h = Scene.HotSpot(hotId);
            if (h == null || Busy || Box != null) return;
            if (verb == "Look") { HeroFace(h); DoLook(h); return; }
            HeroX = h.Stand[0]; HeroY = h.Stand[1];
            if (h.Exit != null && verb == "Walk") { Load(h.Exit); return; }
            if (Handle(Scene.Id, h.Id, verb)) return;
            if (verb == "Walk") { DoLook(h); return; }
            Say(verb == "Talk" ? "It doesn't answer." : verb == "Take" ? "You can't take that." : verb == "Use" ? "Nothing happens." : "Nothing special.");
        }
        public bool FacingRight { get; private set; } = true;
        void HeroFace(HotInfo h) => FacingRight = h.CenterX >= HeroX;
        void DoLook(HotInfo h) { if (!Handle(Scene.Id, h.Id, "Look")) Say("Nothing special."); }

        /// <summary>The spots' answers. False when a spot has nothing for that verb.</summary>
        bool Handle(string scene, string id, string v)
        {
            switch (scene + "/" + id)
            {
                case "clearing/stones":
                    if (v == "Look") Say("A ring of old standing stones, still faintly glowing where Wexler's beam set you down. The beam only works one way. To go home, break your Return Shard, or find an Icosa Crystal in a town.");
                    else if (v == "Use") Say("You stand in the middle and wait. Nothing. The stones are for landing, not leaving.");
                    else if (v == "Talk") Say("\"Wexler? Can you hear me?\" A pebble falls off one stone. Probably not an answer.");
                    else return false;
                    return true;
                case "clearing/thread":
                    if (v == "Look") Say(Flags.Contains("thread") ? "Just a branch now." : "A thread of dark red cloth, snagged on a twig. Someone in a red cloak passed this way.");
                    else if (v == "Take")
                    {
                        if (Flags.Contains("thread")) { Say("You already have it."); return true; }
                        Flags.Add("thread"); AddPack(Thread, 1); Note("A red cloak thread, snagged near the landing stones.");
                        Say("You tuck the red thread into your Pack.");
                    }
                    else return false;
                    return true;
                case "lane/crops":
                    if (v == "Look") Say("Rows of Gorgrain, brown and brittle. Whatever grain was here has been nibbled to stubs.");
                    else if (v == "Take") Say("Nothing left worth taking. Not even a seed.");
                    else return false;
                    return true;
                case "lane/scare":
                    if (v == "Look") Say("A patient scarecrow. Its straw hat has little bite marks in it.");
                    else if (v == "Talk") Say("\"Seen anything strange?\" The scarecrow keeps its secrets.");
                    else return false;
                    return true;
                case "lane/prints":
                    if (v != "Look") return false;
                    Say("Tiny clawed prints, smudged red and black. They lead toward the farmyard, and they smell like old cabbage."); Note("Red and black clawed prints in the fields: some kind of gremlin.");
                    return true;
                case "yard/house":
                    if (v == "Look") Say("A snug farmhouse with a smoking chimney. It smells like bean soup.");
                    else if (v == "Use")
                    {
                        if (Flags.Contains("hearth")) { GoHome("hearth"); return true; }
                        Say(Flags.Contains("met") ? "\"Make yourself at home after,\" Cecil calls. \"Gremlins first.\"" : "It's not your house. Maybe talk to the farmer first.");
                    }
                    else return false;
                    return true;
                case "yard/well":
                    if (v == "Look") { Say("You lean over the well. It's bone dry. From somewhere deep below comes a faint, steady hammering."); Note("The well at Farluck Farm is dry, and something is hammering deep under it."); }
                    else if (v == "Use") Say("You drop a pebble. Clack. No splash.");
                    else return false;
                    return true;
                case "yard/cecil":
                    if (v == "Take") Say("Best not."); else TalkCecil();
                    return true;
                case "yard/shed":
                    if (Flags.Contains("cleared")) { Say("The shed is quiet now. Seed sacks lie chewed open on the floor."); return true; }
                    if (!Flags.Contains("met")) { Say("The shed door rattles. Something inside squeaks. Maybe ask the farmer about it first."); return true; }
                    Ask("Narrator", "The door rattles. Squeaking, chewing, and a smell like old cabbage. Open it?", new List<Choice> {
                        C("Open the door, weapon ready.", "", StartBattle), C("Not yet.", "", () => Say("You step back. The squeaking gets louder.")) });
                    return true;
            }
            return false;
        }

        void TalkCecil()
        {
            if (Flags.Contains("cleared") && !Flags.Contains("gifts")) { GiveGifts(); return; }
            if (Flags.Contains("cleared")) { Say("\"Plant those seeds somewhere they'll be loved,\" Cecil says. \"And come back. I've a feeling about that well.\""); return; }
            if (Flags.Contains("met")) { Say("\"The shed,\" Cecil says, nodding at it. \"They're in there chewing my last seeds.\""); return; }
            Flags.Add("met");
            Ask("Cecil", "\"Well now, a stranger who came down from the old stones on the hill! I'm Cecil, and this is Farluck Farm, what's left of it. Gremlins got into my seed shed, and the well's gone dry besides.\"", new List<Choice> {
                C("\"I'm here to help. Tell me what you need.\""),
                C("\"Gremlins? How many are we talking?\""),
                C("\"Dry wells and hungry gremlins. Sounds like a bad week.\"", "Serious"),
                C("\"Don't worry, Cecil. I'm great with pests. I've been called one.\"", "Silly", null, true),
                C("(Quietly roll up your sleeves and nod toward the shed.)", "Shy", null, true),
                C("\"Lucky you. You got the best Light Keeper on the Comet.\"", "Smug") },
                () => Say("\"Three of the little biters, I reckon,\" Cecil says. \"Drive them off and I'll make it worth your while. Shed's over there.\""));
        }

        void StartBattle() { Busy = true; BattleWaiting = true; Say("You pull the door open, and three plague gremlins burst out!"); }

        /// <summary>The shed fight is over (cq-battle-close). Losing ends the trip; your Pack stays by the shed.</summary>
        public void BattleClosed(bool won)
        {
            Toasts.Clear();
            Busy = false; BattleWaiting = false;
            if (!won) { Result = new FarluckResult { Type = "ko", Pack = PackOut() }; return; }
            Flags.Add("cleared"); Load("yard"); HeroX = 700; HeroY = 460;
            Say("The gremlins scurry off into the fields, squeaking. Cecil waves you over.");
        }

        void GiveGifts()
        {
            Flags.Add("gifts");
            Ask("Cecil", "\"Well I'll be! Not a scratch on the shed, either. Here: the last of my seeds, some soup for the road, and how to make it. My grandmother's recipe, so don't go changing it.\"",
                new List<Choice> { C("\"Thank you, Cecil.\"") }, () =>
                {
                    Flags.Add("hearth"); Note("Cecil let you mark his hearth: a way home to the Comet, and a place to land next time.");
                    AddPack(Gorgrain, 3); AddPack(Charbean, 3); AddPack(Soup, 2); AddPack(Recipe, 1);
                    Toast("Gifts from Cecil", "Gorgrain and Char Bean seeds, 2 Char Bean Soup, and his recipe. Use them once you build the Farm and Kitchen.");
                    Note("Cecil's gifts: seeds for the Farm, a recipe for the Kitchen.");
                    LaterToasts.Add(("Hearth anchor: Cecil's farm", "\"Mark my hearth, friend. Come and go as you need.\" Use the farmhouse to go home."));
                    LaterToasts.Add(("New quest: The dry well", "Find out what is hammering under Farluck Farm."));
                    Say("Cecil's gifts are in your Pack. Open it to see them.");
                });
        }

        /// <summary>The Return Shard slot: go home (asks first). Says so when there is no shard left.</summary>
        public void UseShard()
        {
            Toasts.Clear();
            if (PackCount(Shard) > 0 && !Busy && Box == null) GoHome("shard");
            else if (PackCount(Shard) == 0) Say("No Return Shard left. Find a hearth or a town's Icosa Crystal.");
        }

        void GoHome(string how)
        {
            if (how == "hearth")
                Ask("Narrator", "Rest your hand on the warm hearthstone and go home to the Castle Comet?", new List<Choice> { C("Go home to the Comet.", "", () => FinishHome(how)), C("Not yet.") });
            else
                Ask("Narrator", Flags.Contains("gifts") ? "Break your Return Shard and go home now, with everything in your Pack?" : "Break your Return Shard and leave the farm now? Your Pack comes with you, but Farluck still needs help.",
                    new List<Choice> { C("Break the shard.", "", () =>
                    {
                        int i = Pack.FindIndex(kv => kv.Key == Shard); int n = Pack[i].Value - 1;
                        if (n == 0) Pack.RemoveAt(i); else Pack[i] = new KeyValuePair<string, int>(Shard, n);
                        FinishHome(how);
                    }), C("Keep it for now.") });
        }

        /// <summary>Things that come home in your Pack (not Cecil's gifts, which come home on their own, nor the shard or the thread).</summary>
        List<KeyValuePair<string, int>> PackOut() => Pack.Where(kv => kv.Key != Gorgrain && kv.Key != Charbean && !kv.Key.StartsWith("Recipe") && kv.Key != Soup && kv.Key != Thread && kv.Key != Shard).ToList();

        void FinishHome(string how)
        {
            if (!Flags.Contains("gifts")) { Result = new FarluckResult { Type = "close", Via = how, Pack = PackOut(), ReturnShards = PackCount(Shard) }; return; }
            Result = new FarluckResult
            {
                Type = "done", Via = how, Pack = PackOut(), Gorgrain = PackCount(Gorgrain), Charbean = PackCount(Charbean), Soups = PackCount(Soup), Recipe = PackCount(Recipe) > 0,
                ReturnShards = PackCount(Shard), Anchors = Flags.Contains("hearth") ? new List<string> { "farluck-hearth" } : new List<string>(), Clues = Journal.ToList(),
            };
        }

        /// <summary>Pick an answer in the open box (0-based, among the ones your Style can see).</summary>
        public void Answer(int i)
        {
            Toasts.Clear();
            var b = Box; if (b == null || i < 0 || i >= b.Options.Count) return;
            var o = b.Options[i]; Box = null;
            if (o.Warms) Toast($"{b.Who} warmed to you", $"{o.Style} works on {b.Who}.");
            o.Then?.Invoke(); b.After?.Invoke();
        }

        /// <summary>An idle thought: by your Style, or now and then about the place (35%), without repeats until all are used.</summary>
        readonly HashSet<string> usedThoughts = new HashSet<string>();
        public string IdleThought(IDice dice)
        {
            var pool = Data.Thoughts.TryGetValue(Style, out var p) ? p : Data.Thoughts["Serious"];
            Data.PlaceThoughts.TryGetValue(Scene.Id, out var place);
            var list = dice.Next() < .35 && place != null && place.Count > 0 ? place : pool;
            var fresh = list.Where(t => !usedThoughts.Contains(t)).ToList();
            if (fresh.Count == 0) { foreach (var t in list) usedThoughts.Remove(t); fresh = list.ToList(); }
            var pick = fresh[(int)Math.Floor(dice.Next() * fresh.Count)]; usedThoughts.Add(pick);
            Say("<em>" + pick + "</em>");
            return pick;
        }
    }
}
