using System;
using System.Collections;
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
        /// <summary>Shows the spot again even with HideIf set, once this flag is set (Cecil back in the yard at dusk).</summary>
        public string Unless;
        /// <summary>Flags the spot needs before it shows (the kitchen door after Cecil's ankle, the garden path at dusk).</summary>
        public List<string> Needs = new List<string>();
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
        public Dictionary<string, string> RoleWeapon = new Dictionary<string, string>(), RoleFrame = new Dictionary<string, string>(), StatNames = new Dictionary<string, string>();
        /// <summary>The adventure's own stat tables (ROLE_ST, LF_ST): a check is D20 + the Role's and Lifeform's stat.</summary>
        public Dictionary<string, Dictionary<string, int>> RoleStats = new Dictionary<string, Dictionary<string, int>>(), LifeformStats = new Dictionary<string, Dictionary<string, int>>();
        /// <summary>Each Role's main stat (ROLE_ST main: P, E, S or C).</summary>
        public Dictionary<string, string> RoleMain = new Dictionary<string, string>();
        public SceneInfo Scene(string id) => Scenes.FirstOrDefault(s => s.Id == id);

        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static float[] F(object o) => o is List<object> l ? l.Select(x => (float)(double)x).ToArray() : null;
        static Dictionary<string, Dictionary<string, int>> Stats(Dictionary<string, object> root, string key) =>
            root.TryGetValue(key, out var o) ? D(o).ToDictionary(kv => kv.Key, kv => D(kv.Value).Where(x => x.Value is double).ToDictionary(x => x.Key, x => (int)(double)x.Value)) : new Dictionary<string, Dictionary<string, int>>();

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
                        Clue = h["clue"] is bool c && c, Glint = F(h["glint"]), HideIf = h["hideIf"] as string, Unless = h.TryGetValue("unless", out var un) ? un as string : null,
                        Needs = h.TryGetValue("needs", out var n) && n is List<object> nl ? nl.Cast<string>().ToList() : new List<string>(),
                    }).ToList(),
                });
            }
            foreach (var kv in D(root["thoughts"])) d.Thoughts[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var kv in D(root["placeThoughts"])) d.PlaceThoughts[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var kv in D(root["roleWeapon"])) d.RoleWeapon[kv.Key] = (string)kv.Value;
            foreach (var kv in D(root["roleFrame"])) d.RoleFrame[kv.Key] = (string)kv.Value;
            if (root.TryGetValue("statNames", out var sn)) foreach (var kv in D(sn)) d.StatNames[kv.Key] = (string)kv.Value;
            d.RoleStats = Stats(root, "roleStats");
            if (root.TryGetValue("roleStats", out var rso)) foreach (var kv in D(rso)) if (D(kv.Value).TryGetValue("main", out var mo) && mo is string ms) d.RoleMain[kv.Key] = ms; d.LifeformStats = Stats(root, "lifeformStats");
            return d;
        }
    }

    /// <summary>The prototype's flags object: names with a number (most are 1; water is 1 or 2 buckets, level is 2 after Rotfang).</summary>
    public sealed class FlagSet : IEnumerable<string>
    {
        readonly Dictionary<string, int> v = new Dictionary<string, int>();
        public bool Contains(string k) => v.TryGetValue(k, out var n) && n != 0;
        public void Add(string k, int n = 1) => v[k] = n;
        public void Remove(string k) => v.Remove(k);
        public int this[string k] => v.TryGetValue(k, out var n) ? n : 0;
        public IEnumerable<KeyValuePair<string, int>> Values => v;
        public IEnumerator<string> GetEnumerator() => v.Keys.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    /// <summary>How a trip to Farluck ends (the prototype's cq-mission-done / -close / -ko messages).</summary>
    public sealed class FarluckResult
    {
        /// <summary>"done" (Cecil's gifts in hand), "close" (home early) or "ko" (knocked out).</summary>
        public string Type;
        /// <summary>"hearth" or "shard" ("save" for a snapshot, null for a knockout).</summary>
        public string Via;
        public List<KeyValuePair<string, int>> Pack = new List<KeyValuePair<string, int>>();
        public int Gorgrain, Charbean, Jeewa, Soups, ReturnShards, Level = 1;
        public bool Recipe;
        /// <summary>Recipes learned ("soup", "salve").</summary>
        public List<string> Recipes = new List<string>();
        public List<string> Anchors = new List<string>(), Clues = new List<string>();
        /// <summary>The story flags (steps 4 to 11 carry on next trip), and the farm's story things that wait for it (tripFlags()).</summary>
        public List<KeyValuePair<string, int>> Flags = new List<KeyValuePair<string, int>>(), Kept = new List<KeyValuePair<string, int>>();
        public bool Has(string flag) => Flags.Any(f => f.Key == flag && f.Value != 0);
    }

    /// <summary>
    /// Farluck Farm (farluck-adventure.html): walk the old landing stones, the farm lane and Cecil's farmyard. Pick a verb
    /// (Walk, Look, Use, Talk, Take) and a spot; Look reads from where you stand, the rest walk there first, and a Walk on a
    /// path changes scene. Cecil asks for help with the seed shed (answers by Style, some warm him to you); opening the
    /// shed starts the gremlin fight; winning brings Cecil's gifts and his hearth as a way home. Then steps 4 to 11: Cecil's
    /// ankle and buckets (the orchard path), the spring well fight, the carry home (a Speed check), soup (an Energy check)
    /// and a salve in his kitchen, his story, the garden fight at dusk, Rotfang in the creek bed, and the creek
    /// still dry. The Return Shard, or the hearth after the gifts, ends the trip with a <see cref="FarluckResult"/>. Every
    /// line is the prototype's.
    /// </summary>
    public sealed class FarluckAdventure
    {
        public sealed class Choice { public string Text, Style; internal Action Then; internal bool Warms; }
        public sealed class AskBox { public string Who, Text; public List<Choice> Options; internal Action After; }

        public readonly FarluckData Data;
        public readonly string Style, Lifeform, Role;
        /// <summary>Your Keeper's Feature. Outside fights: Powerful +2 on Power checks, Wise +1 on every check, Mystical's Inner Light
        /// (Fear rises every 4 things instead of 3, and the Glowvine can't catch you), Organic's Forager (an extra Mapleweed or Snarp Root).</summary>
        public readonly string Feature;
        public SceneInfo Scene { get; private set; }
        public readonly FlagSet Flags = new FlagSet();
        /// <summary>The Pack, in the order things went in ("Return Shard" first).</summary>
        public readonly List<KeyValuePair<string, int>> Pack = new List<KeyValuePair<string, int>>();
        public readonly List<string> Journal = new List<string>();
        public bool Busy { get; private set; }
        public AskBox Box { get; private set; }
        /// <summary>The last narration line (it may hold &lt;em&gt; or &lt;b&gt;), and how many lines have been said.</summary>
        public string Said { get; private set; } = "";
        public int SaidCount { get; private set; }
        /// <summary>Toasts from the last thing you did, then the ones that come a few seconds later.</summary>
        public readonly List<(string title, string text)> Toasts = new List<(string, string)>(), LaterToasts = new List<(string, string)>();
        public FarluckResult Result { get; private set; }
        /// <summary>Set when a fight should start (the game opens the battle, then calls BattleClosed).</summary>
        public bool BattleWaiting { get; private set; }
        /// <summary>Which fight: "shed", "well", "garden" or "rotfang" (farluck-battle.html's cfg.fight).</summary>
        public string FightKind { get; private set; } = "shed";
        public float HeroX, HeroY;
        readonly IDice dice;

        public const string Shard = "Return Shard", Thread = "Red cloak thread", Gorgrain = "Gorgrain seeds", Charbean = "Char Bean seeds", Soup = "Char Bean Soup", Recipe = "Recipe: Char Bean Soup",
            Bucket = "Bucket", Mapleweed = "Mapleweed", SnarpRoot = "Snarp Root", Salve = "Snarp Root Salve", SalveRecipe = "Recipe: Snarp Root Salve", JeewaSeeds = "Jeewa seeds";
        /// <summary>The farm's story things: they stay with the farm between trips (KEPT).</summary>
        public const string Lantern = "Trey's lantern", TreyNote = "Trey's note";
        public static readonly string[] Kept = { Bucket, Mapleweed, SnarpRoot, Salve, Lantern, TreyNote };

        /// <summary>What a Pack thing is, for its hover tip (null when there's nothing to say).</summary>
        public static string About(string thing)
        {
            switch (thing)
            {
                case Shard: return "Takes you home to Castle Comet with your Pack. Click it in the bar.";
                case Thread: return "Snagged near the landing stones. The red cloaks came this way.";
                case Gorgrain: return "A gift from Cecil. Plant them on the Comet's Farm.";
                case Charbean: return "A gift from Cecil. Plant them on the Comet's Farm.";
                case JeewaSeeds: return "Cecil's thanks. Plant them on the Comet's Farm.";
                case Soup: return "Cecil's soup. Restores 2D6 Life. Click to put a bowl in an Item slot for your fights.";
                case Recipe: return "Cecil's family recipe. Cook it in the Comet's Kitchen.";
                case Bucket: return "Cecil's bucket, worked free of the brambles. For drawing water at the well.";
                case Mapleweed: return "Soft leaves that are good on a cut. Half of Cecil's salve.";
                case SnarpRoot: return "Knobbly, and smells like a wet cellar. Half of Cecil's salve.";
                case Salve: return "Mapleweed and Snarp Root, mashed together for Cecil's ankle.";
                case SalveRecipe: return "It cures Plagued. A recipe for the Comet's Mystic.";
                case Lantern: return "Treywind's lantern, still faintly lit.";
                case TreyNote: return "Treywind's note for Cecil. Bring it to him.";
                case "Char Bean": return "Fresh from Cecil's garden.";
                case "Jeewa": return "Fresh from Cecil's garden.";
                case "Torn red cloak": return "Left behind by the red cloaks at the Legion's seal.";
                case "Black glass token": return "A token of black glass, carried by the red cloaks.";
                case "Stone": return "Flat stones from the creek bed. For building on the Comet.";
                case "Wood": return "Dry branches from the creek bed. For building on the Comet.";
            }
            return null;
        }
        /// <summary>The caves' Fear and light last one trip (TRIP_ONLY).</summary>
        static readonly string[] TripOnly = { "fear", "fs", "moss", "lit", "rested", "brave", "evening" };
        static readonly string[] BaseHearth = { "met", "cleared", "gifts", "hearth", "thread" };

        /// <param name="style">Your Keeper's Style (Serious, Silly, Shy or Smug).</param>
        /// <param name="atHearth">A return trip that lands at Cecil's hearth (the farm already helped).</param>
        /// <param name="flags">Story flags from the last trip (steps 4 to 11), and <paramref name="kept"/> the farm's story things that waited.</param>
        /// <param name="dice">The checks' D20 (seeded in tests).</param>
        /// <param name="startAt">"cave-&lt;chamber&gt;": start inside the Creek Caves (tests only, like the prototype's HERO.start).</param>
        public FarluckAdventure(FarluckData data, string style, int returnShards = 1, bool atHearth = false, string lifeform = "Leyf", string role = "Maverick",
            IEnumerable<KeyValuePair<string, int>> flags = null, IEnumerable<KeyValuePair<string, int>> kept = null, IDice dice = null, string startAt = null, string feature = null)
        {
            Feature = string.IsNullOrEmpty(feature) ? null : feature;
            Data = data; Style = string.IsNullOrEmpty(style) ? "Serious" : style; Lifeform = lifeform ?? "Leyf"; Role = role ?? "Maverick";
            this.dice = dice ?? new Mulberry32Dice(Environment.TickCount);
            AddPack(Shard, returnShards); // the prototype keeps the 0 entry
            if (atHearth)
            {
                foreach (var f in BaseHearth) Flags.Add(f);
                StartFlags(flags, kept);
                Load("yard"); HeroX = 230; HeroY = 450;
                Say("<em>Back at Farluck.</em> You step out of the light by Cecil's warm hearth. He looks up from his soup. \"Back already? That well's still dry, friend.\"");
            }
            else if (startAt != null && startAt.StartsWith("cave-") && Cave.ContainsKey(startAt.Substring(5)))
            {
                StartFlags(flags, kept); EnterChamber(startAt.Substring(5), "N");
            }
            else
            {
                StartFlags(flags, kept);
                Load("clearing");
                Say("<em>Chapter 1.</em> Wexler's beam sets you down on a ring of old landing stones. Somewhere east, a chimney is smoking. Look around, then follow the path. Your Return Shard can take you home any time.");
            }
        }

        void StartFlags(IEnumerable<KeyValuePair<string, int>> flags, IEnumerable<KeyValuePair<string, int>> kept)
        {
            if (flags != null) foreach (var kv in flags) Flags.Add(kv.Key, kv.Value);
            if (Flags.Contains("ankle")) Flags.Add("indoors");   // older saves: past the ankle talk, Cecil's in his kitchen
            foreach (var k in TripOnly) Flags.Remove(k);
            if (kept != null) foreach (var kv in kept) if (Kept.Contains(kv.Key) && kv.Value > 0) AddPack(kv.Key, kv.Value);   // an old save's Cecil's Charm is gone (N8, Dec 3)
        }

        public int PackCount(string k) { foreach (var kv in Pack) if (kv.Key == k) return kv.Value; return 0; }
        /// <summary>Takes one out of the Pack to put somewhere else (the soup into an Item slot). False when there's none.</summary>
        public bool TakeOut(string k) { if (PackCount(k) <= 0) return false; TakePack(k); return true; }
        /// <summary>Puts things back in the Pack (the soup out of an Item slot).</summary>
        public void PutBack(string k, int n) { if (n > 0) AddPack(k, n); }
        void AddPack(string k, int n)
        {
            int i = Pack.FindIndex(kv => kv.Key == k);
            if (i >= 0) Pack[i] = new KeyValuePair<string, int>(k, Pack[i].Value + n); else Pack.Add(new KeyValuePair<string, int>(k, n));
        }
        /// <summary>take(name): one out of the Pack (gone at 0).</summary>
        void TakePack(string k)
        {
            int i = Pack.FindIndex(kv => kv.Key == k); if (i < 0) return;
            int n = Pack[i].Value - 1; if (n <= 0) Pack.RemoveAt(i); else Pack[i] = new KeyValuePair<string, int>(k, n);
        }
        bool Has(string k) => PackCount(k) > 0;
        void Note(string t) { if (!Journal.Contains(t)) Journal.Add(t); }
        void Say(string t) { Said = t; SaidCount++; }
        void Toast(string a, string b) => Toasts.Add((a, b));
        void Ask(string who, string text, List<Choice> opts, Action after = null) =>
            Box = new AskBox { Who = who, Text = text, Options = opts.Where(o => o.Style == "" || o.Style == Style).ToList(), After = after };
        static Choice C(string t, string s = "", Action then = null, bool warms = false) => new Choice { Text = t, Style = s, Then = then, Warms = warms };

        /// <summary>load(id, keep): a new scene (keep leaves your Keeper where they stand), then the scene's enter().</summary>
        void Load(string id, bool keep = false)
        {
            string prev = Scene?.Id;
            Scene = Data.Scene(id); FacingRight = true;
            if (!keep) { var at = ArriveAt(prev); HeroX = at[0]; HeroY = at[1]; FacingRight = HeroX <= 480; }
            if (id == "yard") YardEnter(); else if (id == "creek") CreekEnter(); else if (id == "cavemouth") CaveMouthEnter();
        }

        /// <summary>arriveAt(prev): walking in from another place, you stand by the way back there, facing in (N8, Dec 3);
        /// otherwise at the scene's start.</summary>
        float[] ArriveAt(string prev)
        {
            var back = prev == null || prev == Scene.Id ? null : Visible.FirstOrDefault(h => h.Exit == prev || (h.Id == "creekbed" && prev == "creek"));
            if (back == null) return Scene.Start;
            var b = Scene.Bounds;
            return new[] { Math.Min(Math.Max(back.Stand[0], b[0] + 30), b[2] - 30), Math.Min(Math.Max(back.Stand[1], b[1]), b[3]) };
        }

        /// <summary>The time of day (night()): dusk from the end of Cecil's story until the finale, and for the rest of that trip;
        /// later trips are day. Every outdoor painting follows it, so the sky never jumps between screens (N8, Dec 3).</summary>
        public bool Night => Flags.Contains("dusk") && (!Flags.Contains("done") || Flags.Contains("evening"));

        /// <summary>The spots you can click right now (the red thread goes once you take it; the kitchen door comes with Cecil's ankle).</summary>
        public IEnumerable<HotInfo> Visible => Scene.Hot.Where(h => (h.HideIf == null || !Flags.Contains(h.HideIf) || (h.Unless != null && Flags.Contains(h.Unless))) && h.Needs.All(Flags.Contains));
        /// <summary>Cecil is in his kitchen: after the soup, until he hears the garden at dusk.</summary>
        public bool CecilIndoors => Flags.Contains("indoors") && !Flags.Contains("dusk");   // from his ankle talk until dusk (N8, Dec 2)

        /// <summary>What the bar shows (the prototype's heroStats): Life, Defense (plus the armor you wear), each stat, and the main one.</summary>
        public sealed class HeroSheet { public int Life, Max, Def; public string Main; public readonly Dictionary<string, int> St = new Dictionary<string, int>(); }

        /// <summary>heroStats(): the adventure's own Role and Lifeform tables; armorDef is the Defense your armor adds.</summary>
        public HeroSheet Sheet(int armorDef = 0)
        {
            if (!Data.RoleStats.TryGetValue(Role ?? "", out var R)) Data.RoleStats.TryGetValue("Maverick", out R);
            R = R ?? new Dictionary<string, int>();
            if (!Data.LifeformStats.TryGetValue(Lifeform ?? "", out var F)) F = new Dictionary<string, int>();
            int Get(Dictionary<string, int> d, string k) => d.TryGetValue(k, out var v) ? v : 0;
            var s = new HeroSheet { Max = Get(R, "life"), Def = 10 + Get(R, "def") + Get(F, "def") + armorDef };
            s.Life = s.Max;
            foreach (var k in new[] { "P", "E", "S", "C" }) s.St[k] = Get(R, k) + Get(F, k);
            s.Main = Data.RoleMain.TryGetValue(Role ?? "", out var m) ? m : s.St.OrderByDescending(kv => kv.Value).First().Key;
            return s;
        }

        /// <summary>check(k, dc): D20 + your stat against a number.</summary>
        (bool pass, string text) Check(string k, int dc)
        {
            int st = 0;
            if (Data.RoleStats.TryGetValue(Role, out var R) || Data.RoleStats.TryGetValue("Maverick", out R)) st += R.TryGetValue(k, out var a) ? a : 0;
            if (Data.LifeformStats.TryGetValue(Lifeform, out var F)) st += F.TryGetValue(k, out var b) ? b : 0;
            int r = dice.Roll(20), pen = CaveId != null ? FearPen : 0, fb = (Feature == "Powerful" && k == "P" ? 2 : 0) + (Feature == "Wise" ? 1 : 0), t = r + st + fb - pen;
            return (t >= dc, $"{(Data.StatNames.TryGetValue(k, out var n) ? n : k)} check: D20 {r} + {st}{(fb != 0 ? $" + {fb} {Feature}" : "")}{(pen != 0 ? $" - {pen} Fear" : "")} = {t} vs {dc}.");
        }

        /// <summary>act(h) with a verb. Does nothing while a box is open or a fight is on.</summary>
        public void Act(string verb, string hotId)
        {
            Toasts.Clear();
            var h = Scene.HotSpot(hotId);
            if (h == null || Busy || Box != null) return;
            if (CaveId != null)
            {   // in the caves: Fear creeps up, and the dark keeps far spots out of reach
                Flags.Add("fs", Flags["fs"] + 1);
                if (Flags["fs"] >= (Flags.Contains("lantern") ? 5 : Feature == "Mystical" ? 4 : 3)) { Flags.Add("fs", 0); if (AddFear(1, "The dark presses in.")) return; }
                if (!CaveLit && Math.Abs(h.CenterX - HeroX) > 260)
                {
                    if (verb != "Walk") { Say("It's too dark to see that far. Walk closer."); return; }
                    float x = h.CenterX > HeroX ? h.CenterX - 200 : h.CenterX + 200; HeroX = x; HeroY = h.Stand[1]; FacingRight = h.CenterX >= x;
                    Say("You feel your way through the dark."); return;
                }
            }
            if (verb == "Look") { HeroFace(h); DoLook(h); return; }
            HeroX = h.Stand[0]; HeroY = h.Stand[1];
            if (h.Exit == "cavemouth" && verb == "Walk" && !CavesOpen) { Say("Mud and fallen branches still choke the creek bed upstream. There's no getting through yet."); return; }
            if (h.Exit != null && verb == "Walk") { Load(h.Exit); return; }
            if (Handle(Scene.Id, h.Id, verb)) return;
            if (verb == "Walk") { DoLook(h); return; }
            Say(verb == "Talk" ? "It doesn't answer." : verb == "Take" ? "You can't take that." : verb == "Use" ? "Nothing happens." : "Nothing special.");
        }
        /// <summary>The people you talk to when you activate them (Take on them only says "Best not.").</summary>
        static readonly HashSet<string> People = new HashSet<string> { "cecil", "kcecil", "cloaks" };

        /// <summary>The Unity screen's right click (N8, Nov 22: left click looks, right click uses): does the one thing the
        /// spot has an answer for. An exit walks through; a person is talked to; anything else tries Take, then Use, then
        /// Talk, and with nothing to do you walk over and look. Like <see cref="Act"/>, it counts as one step in the caves.</summary>
        public void Activate(string hotId)
        {
            var h = Scene.HotSpot(hotId);
            if (h == null || Busy || Box != null) return;
            if (h.Exit != null || People.Contains(h.Id)) { Act(h.Exit != null ? "Walk" : "Talk", hotId); return; }
            Toasts.Clear();
            if (CaveId != null)
            {   // the caves' Fear and dark, as Act does them for a walk
                Flags.Add("fs", Flags["fs"] + 1);
                if (Flags["fs"] >= (Flags.Contains("lantern") ? 5 : Feature == "Mystical" ? 4 : 3)) { Flags.Add("fs", 0); if (AddFear(1, "The dark presses in.")) return; }
                if (!CaveLit && Math.Abs(h.CenterX - HeroX) > 260)
                {
                    float x = h.CenterX > HeroX ? h.CenterX - 200 : h.CenterX + 200; HeroX = x; HeroY = h.Stand[1]; FacingRight = h.CenterX >= x;
                    Say("You feel your way through the dark."); return;
                }
            }
            HeroX = h.Stand[0]; HeroY = h.Stand[1];
            foreach (var v in new[] { "Take", "Use", "Talk" }) if (Handle(Scene.Id, h.Id, v)) return;   // a spot with no answer for a verb says nothing
            DoLook(h);
        }

        /// <summary>Whether the way upstream to the Creek Caves is clear: the castle sets it false until 3 days after Farluck's story ends
        /// (N8, Nov 25). True by default, as in the prototype.</summary>
        public bool CavesOpen = true;

        public bool FacingRight { get; private set; } = true;
        void HeroFace(HotInfo h) => FacingRight = h.CenterX >= HeroX;
        void DoLook(HotInfo h) { if (!Handle(Scene.Id, h.Id, "Look")) Say("Nothing special."); }

        /// <summary>The spots' answers. False when a spot has nothing for that verb ("any" spots answer every verb).</summary>
        bool Handle(string scene, string id, string v)
        {
            if (scene.StartsWith("cave-")) return HandleCave(scene.Substring(5), id, v);
            switch (scene + "/" + id)
            {
                // ---------------------------------------------------------------- steps 1 to 3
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
                        C("Open the door, weapon ready.", "", () => StartBattle("shed")), C("Not yet.", "", () => Say("You step back. The squeaking gets louder.")) });
                    return true;

                // ---------------------------------------------------------------- steps 4 to 11: the yard's new spots
                case "yard/corner":
                    if (v == "Look") Say("Soft, dark soil by the fence. Cecil said Snarp Root grows here.");
                    else if (v == "Take") { Flags.Add("snarp"); AddPack(SnarpRoot, Feature == "Organic" ? 2 : 1); Say(Feature == "Organic" ? "You dig up two knobbly Snarp Roots. They smell like a wet cellar." : "You dig up a knobbly Snarp Root. It smells like a wet cellar."); }
                    else return false;
                    return true;

                // the orchard path
                case "orchard/trees":
                    if (v == "Look") Say("Little Jeewa trees, most of them chewed bare. A few stubborn pink Jeewa hang on near the top.");
                    else if (v == "Take") Say("Too high to reach. Maybe later, with a ladder.");
                    else return false;
                    return true;
                case "orchard/brambles":
                    if (v == "Look")
                    {   // N8, Dec 2: the buckets are harder to find; you have to look closely first
                        if (Flags.Contains("bucketA")) { Say("Just brambles now, and a few scratches on your hands to remember them by."); return true; }
                        Flags.Add("brambleSeen"); Say("Thorns and dark berries. When the wind blows, something wooden knocks, deep in the middle.");
                    }
                    else if (v == "Take")
                    {
                        if (Flags.Contains("bucketA")) { Say("Nothing else in there but thorns."); return true; }
                        if (!Flags.Contains("brambleSeen")) { Say("You'd rather not reach into a bramble patch for nothing. Have a good look first."); return true; }
                        Flags.Add("bucketA"); AddPack(Bucket, 1); Load("orchard", true); Say("You work the bucket free. Your hands get scratched, and the bucket gets free.");
                    }
                    else return false;
                    return true;
                case "orchard/maple":
                    if (v == "Look") Say("Mapleweed, the soft leaves that are good on a cut.");
                    else if (v == "Take") { Flags.Add("maple"); AddPack(Mapleweed, Feature == "Organic" ? 2 : 1); Load("orchard", true); Say(Feature == "Organic" ? "You pick a handful of Mapleweed, and your forager's eye finds a second patch." : "You pick a handful of Mapleweed."); }
                    else return false;
                    return true;

                // the spring well
                case "spring/well":
                    if (v == "Look")
                    {
                        if (Flags.Contains("rotfang")) { Say("The sour smell is gone. The spring water is clear and cold again."); return true; }
                        if (Flags.Contains("wellWon") && !Flags.Contains("hauled")) { Say("Water, low and dark. Fill your buckets here before you go back to Cecil."); return true; }
                        Say("Water! Low and dark, but there. It smells a little sour."); Note("The spring well still has water, but it smells sour.");
                    }
                    else if (v == "Use")
                    {
                        if (!Has(Bucket)) { Say("You'll need a bucket to draw water. Cecil's are around here somewhere."); return true; }
                        if (!Flags.Contains("wellWon")) { StartBattle("well"); return true; }
                        if (Flags.Contains("hauled")) { Say("You've got all the water you can carry. Take it home to Cecil."); return true; }
                        Flags.Add("hauled"); Say("You swing the buckets down on their rope and haul them up, full and heavy. Now carry them home to Cecil.");
                    }
                    else return false;
                    return true;
                case "spring/oakbucket":
                    if (v == "Look") { Flags.Add("oakSeen"); Say("A big old oak. High in the leaves, something sways and creaks. A bucket handle!"); }
                    else if (v == "Take")
                    {
                        if (!Flags.Contains("oakSeen")) { Say("It's a fine old oak. You're not sure what you'd take from it. Have a good look first."); return true; }
                        Flags.Add("bucketB"); AddPack(Bucket, 1); Load("spring", true); Say("You climb up into the branches. A gremlin hung your second bucket up here, like a prize. You take it back.");
                    }
                    else return false;
                    return true;
                case "spring/creekbed":
                    if (!Flags.Contains("garden")) Say("The creek bed is dry and stony. Something big has been dragging itself along it.");
                    else Load("creek");
                    return true;

                // Cecil's kitchen
                case "kitchen/stove":
                    if (v == "Look") Say(Flags.Contains("souped") ? "The soup's simmering. It smells like a hug." : "A big iron stove, warm and ticking. A pot waits on top.");
                    else if (v == "Use")
                    {
                        if (Flags.Contains("souped")) { Say("The soup's simmering nicely. No need to fuss it."); return true; }
                        if (!Flags.Contains("water")) { Say("You need water for soup. The spring well past the orchard has some."); return true; }
                        Ask("Cecil", "\"Char beans in, water in, and stir slow. Soup knows when you're in a hurry.\"", new List<Choice> { C("\"Stir slow.\"", "", CookSoup) });
                    }
                    else return false;
                    return true;
                case "kitchen/table":
                    if (v == "Look") Say("A scrubbed table with a pestle and a stone bowl.");
                    else if (v == "Use")
                    {
                        if (Flags.Contains("salved") || Has(Salve)) { Say("The salve's made. Cecil's ankle is waiting."); return true; }
                        if (!Has(Mapleweed) || !Has(SnarpRoot)) { Say("A salve for Cecil's ankle needs Mapleweed from the orchard and Snarp Root from the yard's soft corner."); return true; }
                        TakePack(Mapleweed); TakePack(SnarpRoot); AddPack(Salve, 1); Load("kitchen", true);
                        Say("You mash the Snarp Root with the Mapleweed. It smells awful and green, the way medicine should.");
                    }
                    else return false;
                    return true;
                case "kitchen/shelf":
                    if (v != "Look") return false;
                    Say("Jars of dried beans and herbs, each labeled in careful old handwriting. Family recipes, by the look of them.");
                    return true;
                case "kitchen/kcecil":
                    if (v == "Take") Say("Best not."); else KitchenCecil();
                    return true;

                // the garden
                case "garden/plots":
                    if (v == "Look") Say(Flags.Contains("garden") ? "The plots are scruffy, but alive." : "Cecil's last bean and Jeewa plots. Little red eyes blink between the rows.");
                    else if (v == "Use") { if (Flags.Contains("garden")) Say("The garden's safe. The harvest is in your Pack."); else StartBattle("garden"); }
                    else if (v == "Talk") { if (Flags.Contains("garden")) Say("You thank the beans for hanging on. They rustle, possibly in reply."); else StartBattle("garden"); }
                    else return false;
                    return true;

                // the creek bed
                case "creek/log":
                    if (v == "Look") Say(Flags.Contains("creekWood") ? "A fallen log across the creek bed. You've taken all the dry branches you can carry." : "A fallen log across the creek bed, its dry branches still sound. Good wood for the Comet.");
                    else if (v == "Take")
                    {
                        if (Flags.Contains("creekWood")) { Say("You've taken all the dry branches you can carry."); return true; }
                        Flags.Add("creekWood"); AddPack("Wood", 2); Say("You snap the dry branches off the log and bundle them up. <b>2 Wood</b> to take home to the Comet.");
                    }
                    else return false;
                    return true;
                case "creek/stones":
                    if (v == "Look") Say("Flat stones, worn smooth by the old creek. They'd be handy back at the Comet.");
                    else if (v == "Take") { Flags.Add("creekStone"); AddPack("Stone", 2); Say("You pick out the best flat stones. <b>2 Stone</b> to take home to the Comet."); }
                    else return false;
                    return true;
                case "creek/nest":
                    if (v != "Look") return false;
                    if (Flags.Contains("thread2")) { Say("A nest of chewed things: bones, a bucket, an old boot."); return true; }
                    Flags.Add("thread2"); AddPack(Thread, 1); Note("Another red cloak thread, in Rotfang's nest. The red cloaks were here."); Load("creek", true);
                    Say("A nest of chewed things. And caught in it, another thread of red cloak cloth.");
                    return true;
                case "cavemouth/boulders":
                    if (v != "Look") return false;
                    Say("Huge fallen boulders choke the cave mouth. The creek bed runs right under them.");
                    return true;
                case "cavemouth/gap":
                    if (v == "Look") { Say("A dark gap between two boulders, just wide enough to squeeze through. That's where the red cloak went."); return true; }
                    if (!Flags.Contains("c_gap")) Toast("The Creek Caves", "It's dark in there. A Fear meter shows while you're inside: the more afraid you get, the worse your rolls.");
                    EnterChamber("gap", "N");
                    return true;
                case "creek/rotfang":
                    Ask("Narrator", "Something big snores at the bend of the creek bed: Rotfang. Wake it?", new List<Choice> {
                        C("Wake it, weapon ready.", "", () => StartBattle("rotfang")), C("Not yet.", "", () => Say("You back away. The snoring doesn't stop.")) });
                    return true;
            }
            return false;
        }

        /// <summary>SCENES.yard.enter: carry the water home (a Speed check), and Cecil's look at the dry creek after Rotfang.</summary>
        void YardEnter()
        {
            if (Flags.Contains("wellWon") && !Flags.Contains("hauled")) { Say("Your buckets swing empty. \"Fill them at the spring well first, friend!\" Cecil calls from the kitchen."); return; }
            if (Flags.Contains("hauled") && !Flags.Contains("carried"))
            {
                Flags.Add("carried"); var c = Check("S", 10); Flags.Add("water", c.pass ? 2 : 1);
                Say(c.pass ? $"{c.text} You carry both buckets home without spilling a drop. \"In here, by the stove!\" Cecil calls." : $"{c.text} A root catches your boot. Splash. One bucket is half empty. \"In here, by the stove!\" Cecil calls.");
                return;
            }
            if (Flags.Contains("rotfang") && !Flags.Contains("yardBack")) { Flags.Add("yardBack"); Say("Cecil fills a bucket from the spring and laughs. Then he looks at the creek bed. Still dry, stones and cracked mud."); }
        }

        void CreekEnter()
        {
            if (!Flags.Contains("creekSeen")) { Flags.Add("creekSeen"); Say("The creek bed is stones and cracked mud. At the bend, something big snores. The air smells sour, the way the spring well did."); }
        }

        void TalkCecil()
        {
            if (Flags.Contains("cleared") && !Flags.Contains("gifts")) { GiveGifts(); return; }
            if (Flags.Contains("cleared")) { CecilLater(); return; }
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

        static readonly Dictionary<string, string> FightSay = new Dictionary<string, string>
        {
            ["shed"] = "You pull the door open, and three plague gremlins burst out!",
            ["well"] = "You lower the bucket. Squeak. Squeak. Squeak! Gremlins pour out from under the oak roots!",
            ["garden"] = "You step between the rows. Red eyes blink in the dusk. Here they come!",
            ["rotfang"] = "Rotfang wakes, huge and sour, and lumbers out of its nest!",
            ["nest"] = "Squeak! Rotfang's kin scramble out of the nest!",
            ["cloaks"] = "The red cloaks turn from the seal. The air goes hot and heavy.",
        };
        /// <summary>For a cave fight: the Fear meter, your level, and the Fear sigil's curse going in.</summary>
        public int FightFear => Flags["fear"];
        public int FightLevel => Math.Max(1, Flags["level"]);
        public bool FightCurse => Flags.Contains("sigilCurse");
        void StartBattle(string kind) { Busy = true; BattleWaiting = true; FightKind = kind; Say(FightSay[kind]); }

        /// <summary>A fight is over (cq-battle-close). Losing ends the trip, keeping the story so far. <paramref name="plots"/>: the garden's sprouts left (3 each).</summary>
        /// <param name="fear">The cave fights' Fear meter coming back out.</param>
        public void BattleClosed(bool won, int[] plots = null, int? fear = null)
        {
            Toasts.Clear();
            Busy = false; BattleWaiting = false;
            if (!won) { Result = Outcome("ko", null); return; }   // every section you finished stays done, and your Pack comes home (N8, Dec 2)
            switch (FightKind)
            {
                case "nest":
                case "cloaks":
                    if (fear.HasValue) Flags.Add("fear", fear.Value); Flags.Remove("sigilCurse");
                    if (FightKind == "nest") { Flags.Add("nestWon"); Load("cave-nest", true); Say("The little gremlins flee squeaking into cracks too small to follow. The nest is clear."); return; }
                    Flags.Add("cloaksWon"); Load("cave-seal", true); Say("The red cloaks fall to their knees. Their fire gutters out."); CloakTalk();
                    return;
                case "well":
                    Flags.Add("wellWon"); Load("spring"); HeroX = 470; HeroY = 470;
                    Note("Fill the buckets at the spring well, then carry them home to Cecil.");
                    Say("The gremlins scatter into the brambles. The well is yours. <b>Use the well to fill your buckets</b> before you head back to Cecil.");
                    return;
                case "garden":
                {
                    Flags.Add("garden"); var p = plots ?? new[] { 3, 3, 3, 3 }; int beans = p[0] + p[1], jeewa = p[2] + p[3];
                    if (beans > 0) AddPack("Char Bean", beans); if (jeewa > 0) AddPack("Jeewa", jeewa); AddPack(Charbean, 1);
                    Note("The gremlins aren't just hungry. They're sick, and something upstream keeps them that way.");
                    Load("garden"); Say($"The last gremlin flees into the dark. The plots are scruffy, but alive. You gather <b>{beans} Char Bean</b> and <b>{jeewa} Jeewa</b>.");
                    return;
                }
                case "rotfang":
                    Flags.Add("rotfang"); Flags.Add("level", 2); Load("creek"); HeroX = 640; HeroY = 480;
                    Toast("Level 2!", "A little more Life, and +1 to a stat.");
                    Say("Rotfang's fear melts. It isn't a monster after all, only a very old, very sick gremlin. It curls up, then limps away upstream, toward the caves.");
                    return;
            }
            Flags.Add("cleared"); Load("yard"); HeroX = 700; HeroY = 460;
            Say("The gremlins scurry off into the fields, squeaking. Cecil waves you over.");
        }

        void GiveGifts()
        {
            Flags.Add("gifts");
            Ask("Cecil", "\"Well I'll be! Not a scratch on the shed, either. Here: the last of my seeds, some soup for the road, and how to make it. A family recipe, so don't go changing it.\"",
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

        // ---------------------------------------------------------------- steps 4 to 11: Cecil after the gifts
        void CookSoup()
        {
            var c = Check("E", 10); int bowls = Math.Max(1, Math.Max(1, Flags["water"]) + (c.pass ? 1 : 0));
            Flags.Add("souped"); AddPack(Soup, bowls); Load("kitchen", true);
            Say(c.pass ? $"{c.text} Slow and steady. You ladle out <b>{bowls} bowls</b> of Char Bean Soup." : $"{c.text} You stir a bit fast, and it catches on the bottom. Still, <b>{bowls} {(bowls == 1 ? "bowl" : "bowls")}</b> of soup.");
        }

        void CecilLater()
        {
            if (!Flags.Contains("ankle"))
            {
                Flags.Add("ankle");
                Ask("Cecil", "\"That shed fight cost me a bite on the ankle, I'm ashamed to say. And the house well's bone dry. There's still water in the old spring well, past the orchard. But the gremlins ran off with my buckets.\"", new List<Choice> {
                    C("\"I'll find your buckets.\""),
                    C("\"Sit down first. Let me see that ankle.\"", "Serious", null, true),
                    C("\"A gremlin bit you? Rude. I'll have words with it.\"", "Silly"),
                    C("(Gently help him onto the porch step.)", "Shy", null, true),
                    C("\"Buckets? Easy. Gremlins can't hide from me.\"", "Smug") },
                    () => { Flags.Add("indoors"); Load("yard", true); Say("\"Past the orchard, by the old oak,\" Cecil says, rubbing his ankle. \"Mind the brambles. I'll be resting this foot in the kitchen.\" He limps inside."); Note("Cecil's buckets are somewhere past the orchard, by the old oak. The spring well there still has water."); });
                return;
            }
            if (Flags.Contains("rotfang") && !Flags.Contains("done")) { Finale(); return; }
            if (Flags.Contains("caveDone") && !Flags.Contains("toldCecil")) { TreyScene(); return; }
            if (Flags.Contains("caveDone")) { Say("\"Trey's lantern suits you,\" Cecil says softly. \"Keep it lit.\""); return; }
            if (Flags.Contains("done")) { Say("\"Go careful up that creek bed,\" Cecil says. \"And come back and tell me what you find.\""); return; }
            if (Flags.Contains("garden")) { Say("\"Rotfang,\" Cecil says. \"Big sour thing. It nests down the creek bed, past the spring well, and keeps the spring sour.\""); return; }
            if (Flags.Contains("dusk")) { Say("\"Listen,\" Cecil whispers. \"Squeaking, out back. The garden!\""); return; }
            if (Flags.Contains("carried")) { Say("\"Bring that water in to the stove,\" Cecil calls. \"Kitchen's through the front door.\""); return; }
            Say("\"The spring well's past the orchard,\" Cecil says. \"Buckets first, then water.\"");
        }

        void KitchenCecil()
        {
            if (!Flags.Contains("souped")) { Say(Flags.Contains("water") ? "\"Water on the stove first,\" Cecil says. \"Then we'll see about this ankle.\"" : Flags.Contains("wellWon") ? "\"Those buckets are empty, friend,\" Cecil says. \"Fill them at the spring well, then bring them here to the stove.\"" : "\"The spring well's past the orchard, by the old oak,\" Cecil says, foot up on a stool. \"Buckets first, then water.\""); return; }
            if (!Flags.Contains("salved"))
            {
                if (!Has(Salve)) { Say("\"Could you make the family salve? Mapleweed from the orchard and a Snarp Root from the yard's soft corner, mashed on the table.\""); return; }
                Ask("Cecil", "\"Rub it on my ankle? Thank you, friend.\"", new List<Choice> { C("(Rub the salve on gently.)", "", () =>
                {
                    TakePack(Salve); Flags.Add("salved"); AddPack(SalveRecipe, 1);
                    Note("Snarp Root and Mapleweed salve: it draws the Plagued sickness out of a wound."); Toast("New recipe: Snarp Root Salve", "It cures Plagued. A recipe for the Comet's Mystic.");
                    Say("The swelling goes down. Cecil wiggles his foot and grins.");
                }) });
                return;
            }
            if (!Flags.Contains("story")) { Story(); return; }
            if (!Flags.Contains("garden")) { Say("\"The garden, friend!\" Cecil says. \"Round the back of the house. Quick!\""); return; }
            Say("\"That's the best soup I've had in years,\" Cecil says. \"Company helps.\"");
        }

        void Story()
        {
            Ask("Cecil", "\"Long ago a visitor came through here. Tall, quiet, with kind eyes. Called himself Machiventa. He left a little sphere with my friend Treywind and me to keep. It glows like a star. He said one day a bright one would come for it.\"", new List<Choice> {
                C("\"Is it safe here?\"", "", () => Say("\"Safe as my soup pot,\" Cecil says.")),
                C("\"A bright one? Who?\"", "", () => Say("Cecil shrugs. \"Not you, I don't think. No offense. You're more the helping kind.\"")),
                C("\"Then we'll keep the road clear for them.\"", "Serious", null, true),
                C("\"A glowing sphere and a mysterious visitor. Best soup story ever.\"", "Silly", null, true),
                C("(Listen, and nod.)", "Shy", null, true),
                C("\"If anyone's going to guard a star, it's me.\"", "Smug", () => Say("\"It's not for guarding, friend. It's for keeping,\" Cecil says, kindly.")) },
                () =>
                {
                    Note("Cecil keeps a glowing sphere for 'the bright one who is coming.' It isn't ours to take. Our job is to make the way safe.");
                    Ask("Cecil", "\"Trey lived here with me. They so wanted to be that bright one. They were sure the rest of the medallion was in the caves, where the creek starts. One morning they went up there. They never came back.\"", new List<Choice> {
                        C("\"I'm sorry, Cecil.\""),
                        C("\"Then I'll find out what happened to them.\"", "Serious", null, true),
                        C("\"Trey sounds brave. And a little stubborn. I like them already.\"", "Silly", null, true),
                        C("(Sit with him a while.)", "Shy", null, true),
                        C("\"If anyone can find Trey, it's me.\"", "Smug") },
                        () =>
                        {
                            Note("Cecil's friend Treywind went up to the creek caves, looking for a medallion, and never came back.");
                            Flags.Add("story"); Flags.Add("dusk");   // no charm (N8, Dec 3): the story ends, and dusk falls
                            Load("kitchen", true); Say("<em>Dusk.</em> Squeaks in the garden! Little shadows dart between the bean rows.");
                        });
                });
        }

        void Finale()
        {
            Ask("Cecil", "\"Clean water, beans in the pot, a garden still standing. You did all that. But the creek should be running by now. It starts up in the caves, where Trey went. Something up there is holding it back.\"", new List<Choice> {
                C("\"Then that's where I'm going.\""),
                C("\"I'll find out what's blocking the creek, and what happened to Trey.\"", "Serious", null, true),
                C("\"A spooky cave with a mystery inside? My favorite kind of cave.\"", "Silly", null, true),
                C("(Look up the creek bed toward the hills.)", "Shy", null, true),
                C("\"Caves, hammering, a missing friend. Finally, a challenge.\"", "Smug") },
                () =>
                {
                    Flags.Add("done"); Flags.Add("evening"); AddPack(JeewaSeeds, 2);
                    Note("The creek is still dry. Something upstream still holds the water back, and Rotfang fled that way.");
                    Toast("Quest done: Farluck Farm", "The spring runs clean, the garden is saved, and Rotfang is inspired.");
                    Say("Cecil points up the creek bed. \"Just follow the dry creek bed into the hills. That's the way Rotfang went, too. Mind yourself up there.\"");
                });
        }

        // ================================================================ the Creek Caves (mission 2)
        /// <summary>A chamber: its name, its ways out (N, S, E, W; "out" is the daylight), on the right way, lit by itself.</summary>
        public sealed class Chamber { public string Name; public Dictionary<string, string> Exits; public bool Right, Lit; }
        /// <summary>The 14 chambers (CAVE). The right way runs straight up the middle; a west loop and an east loop.</summary>
        public static readonly Dictionary<string, Chamber> Cave = new Dictionary<string, Chamber>
        {
            ["gap"] = new Chamber { Name = "Boulder Gap", Exits = new Dictionary<string, string> { ["N"] = "fork", ["S"] = "out" }, Right = true, Lit = true },
            ["fork"] = new Chamber { Name = "Fork Hall", Exits = new Dictionary<string, string> { ["N"] = "twinA", ["W"] = "twinB", ["E"] = "drip", ["S"] = "gap" }, Right = true },
            ["drip"] = new Chamber { Name = "The Drip Room", Exits = new Dictionary<string, string> { ["W"] = "fork", ["E"] = "nest", ["N"] = "squeeze" } },
            ["nest"] = new Chamber { Name = "Gremlin Nest", Exits = new Dictionary<string, string> { ["W"] = "drip" } },
            ["twinA"] = new Chamber { Name = "A twisting passage", Exits = new Dictionary<string, string> { ["N"] = "grotto", ["S"] = "fork" }, Right = true },
            ["twinB"] = new Chamber { Name = "A twisting passage", Exits = new Dictionary<string, string> { ["N"] = "rockfall", ["E"] = "fork" } },
            ["rockfall"] = new Chamber { Name = "The Rockfall", Exits = new Dictionary<string, string> { ["N"] = "ledge", ["S"] = "twinB" } },
            ["ledge"] = new Chamber { Name = "Chasm Ledge", Exits = new Dictionary<string, string> { ["N"] = "ash", ["S"] = "rockfall" } },
            ["ash"] = new Chamber { Name = "The Ash Slope", Exits = new Dictionary<string, string> { ["E"] = "hollow", ["S"] = "ledge" } },
            ["grotto"] = new Chamber { Name = "Glow Grotto", Exits = new Dictionary<string, string> { ["N"] = "hollow", ["S"] = "twinA" }, Right = true, Lit = true },
            ["squeeze"] = new Chamber { Name = "The Squeeze", Exits = new Dictionary<string, string> { ["N"] = "sigil", ["S"] = "drip" } },
            ["sigil"] = new Chamber { Name = "The Sigil Wall", Exits = new Dictionary<string, string> { ["W"] = "hollow", ["S"] = "squeeze" } },
            ["hollow"] = new Chamber { Name = "Trey's Hollow", Exits = new Dictionary<string, string> { ["N"] = "seal", ["W"] = "ash", ["E"] = "sigil", ["S"] = "grotto" }, Right = true },
            ["seal"] = new Chamber { Name = "The Seal Chamber", Exits = new Dictionary<string, string> { ["S"] = "hollow" }, Right = true, Lit = true },
        };
        static readonly Dictionary<string, float[]> Arrive = new Dictionary<string, float[]> { ["N"] = new[] { 480f, 505 }, ["S"] = new[] { 480f, 415 }, ["E"] = new[] { 70f, 465 }, ["W"] = new[] { 890f, 465 } };
        static readonly Dictionary<string, string> Brave = new Dictionary<string, string>
        { ["Serious"] = "One step, then the next.", ["Silly"] = "If I sing, the dark has to listen.", ["Shy"] = "(Breathe. I'm braver than I was.)", ["Smug"] = "The dark should be scared of me." };

        /// <summary>The chamber you're in, or null outside the caves.</summary>
        public string CaveId => Scene != null && Scene.Id.StartsWith("cave-") ? Scene.Id.Substring(5) : null;
        /// <summary>Lit by itself, by glowmoss, or by Trey's lantern; unlit chambers show only a circle of light around you.</summary>
        public bool CaveLit => Flags.Contains("lit") || Flags.Contains("lantern");
        public int Fear => Flags["fear"];
        public int FearPen => Fear >= 9 ? 3 : Fear >= 6 ? 2 : Fear >= 3 ? 1 : 0;
        public static string FearState(int f) => f >= 10 ? "Overwhelmed" : f >= 9 ? "Panicked" : f >= 6 ? "Afraid" : f >= 3 ? "Uneasy" : "Calm";

        /// <summary>addFear(n, why): true when it overwhelmed you (back to Cecil's hearth).</summary>
        bool AddFear(int n, string why = null)
        {
            Flags.Add("fear", Math.Max(0, Math.Min(10, Fear + n)));
            if (n > 0 && why != null) Toast($"Fear {Fear}: {FearState(Fear)}", why);
            if (Fear >= 10) return Overwhelmed();
            if (n > 0 && Fear >= 6 && !Flags.Contains("brave"))
            {
                Flags.Add("brave"); Flags.Add("fear", Fear - 1);
                Toast("A brave thought", $"{(Brave.TryGetValue(Style, out var b) ? b : Brave["Serious"])} (Fear {Fear})");
            }
            return false;
        }
        void LeaveCave() { foreach (var k in TripOnly) Flags.Remove(k); }
        bool ToHearth(string line) { LeaveCave(); Load("yard"); HeroX = 230; HeroY = 450; Say(line); return true; }
        bool Overwhelmed()
        {
            Toast("Overwhelmed", "The Fear is too much. Everything goes bright.");
            return ToHearth("Everything goes bright, and the Comet pulls you back to Cecil's warm hearth. Your Pack is still with you. Breathe, then try again.");
        }

        void CaveMouthEnter()
        {
            if (Flags.Contains("cloakSeen")) return;
            Flags.Add("cloakSeen"); Note("A figure in a red cloak went into the creek caves through a gap in the boulders.");
            Say("A red cloak, there and gone, between the boulders. Someone knows a way in.");
        }

        /// <summary>enterChamber(id, dir): walking into a chamber: the light, the map, wrong turns, and what the chamber does.</summary>
        void EnterChamber(string id, string dir)
        {
            Load("cave-" + id); var at = Arrive.TryGetValue(dir, out var a) ? a : Arrive["N"]; HeroX = at[0]; HeroY = at[1];
            var C = Cave[id]; bool first = !Flags.Contains("c_" + id); Flags.Add("c_" + id);
            Flags.Remove("lit");
            if (C.Lit) Flags.Add("lit"); else if (!Flags.Contains("lantern") && Flags["moss"] > 0) { Flags.Add("moss", Flags["moss"] - 1); Flags.Add("lit"); }
            Load("cave-" + id, true);
            if (first && !C.Right && AddFear(1, "A wrong turn. The dark feels heavier here.")) return;
            if (id == "sigil" && !Flags.Contains("sigilOut")) { Flags.Add("sigilCurse"); Say("A burned red sigil glares from the wall. Your heart starts to race."); AddFear(2, "The Fear sigil burns into you."); return; }
            Say(ChamberSay(id));
        }

        string ChamberSay(string id)
        {
            bool lit = CaveLit;
            switch (id)
            {
                case "gap": return "Daylight leaks in between the boulders behind you. Ahead, the dark waits.";
                case "fork": return lit ? "Three ways on: west, east, and a tunnel straight ahead. Old water marks streak the walls." : "Three dark ways on. The air moves a little, the way it does near tunnels.";
                case "drip": return "Drip. Drip. Water ticks somewhere overhead, and something on the ceiling glows faintly green.";
                case "nest": return Flags.Contains("nestWon") ? "An empty nest of chewed things. The little gremlins have fled deeper in." : "Squeaking! Small red eyes blink in a nest of chewed things.";
                case "twinA": return lit ? "A twisting passage. A chalk arrow is drawn on the wall." : "A twisting passage. You can just make out a pale mark on the wall.";
                case "twinB": return lit ? "A twisting passage, very like the other one. A chalk arrow is drawn on the wall." : "A twisting passage. Didn't you just come through here? There's a pale mark on the wall.";
                case "rockfall": return Flags.Contains("rockMoved") ? "The fallen stones lie heaved aside. The way north is open." : "Fallen stones choke the way north.";
                case "ledge": return lit ? "A narrow ledge runs along a deep chasm. You can see your footing, just." : "Somewhere very close, the floor just stops. You hear pebbles fall for a long, long time.";
                case "ash": return "Warm ash and cinders cover a steep slope. Something with fire passed this way.";
                case "grotto": return "Crystals glow soft and golden all over the walls. It's the first warm light in a long while.";
                case "squeeze": return "The walls close in to a tight crack going north.";
                case "sigil": return "The sigil on the wall is rubbed out. The air feels lighter.";
                case "hollow": return "A mass of Glowvine fills the hollow, glowing a soft blue-green. Something lies very still among the vines.";
                default: return Flags.Contains("cloaksWon") ? "The seal is quiet now. Warm black rock, and nothing hammering behind it." : "A wall of black, glassy rock seals the way on, still warm, laced with Glowvine. Two figures in red cloaks are hammering at it.";
            }
        }

        /// <summary>goWay(dir): walk out of a chamber that way (some ways need a check first).</summary>
        void GoWay(string dir)
        {
            var id = CaveId; var to = Cave[id].Exits[dir];
            if (to == "out") { LeaveCave(); Load("cavemouth"); HeroX = 480; HeroY = 470; Say("You squeeze back out between the boulders into the daylight. Your Fear melts away."); return; }
            if (id == "rockfall" && dir == "N" && !Flags.Contains("rockMoved"))
            {
                var c = Check("P", 12); if (!c.pass) { Say($"{c.text} The stones won't budge. You turn back."); return; }
                Flags.Add("rockMoved"); Say($"{c.text} You heave the stones aside!");
            }
            if (id == "ledge" && dir == "N" && !CaveLit)
            {
                var c = Check("S", 12);
                if (!c.pass) { Toast("You fall!", "The ledge crumbles in the dark."); ToHearth($"{c.text} Your foot finds nothing. You fall, and fall, and everything goes bright. You wake by Cecil's hearth, not badly hurt. Your Pack is still with you."); return; }
            }
            if (id == "ash" && dir == "E" && !Flags.Contains("ashOk"))
            {
                var c = Check("S", 12);
                if (!c.pass) { EnterChamber("ledge", "S"); Say($"{c.text} The ash slides out from under you, and you slither all the way back down to the ledge."); AddFear(1, "You slid back down the Ash Slope."); return; }
                Flags.Add("ashOk");
            }
            if (id == "squeeze" && dir == "N" && !Flags.Contains("squeezeOk"))
            {
                var c = Check("S", 12); if (!c.pass) { Say($"{c.text} You get stuck halfway, wriggle free, and back out."); return; }
                Flags.Add("squeezeOk");
            }
            EnterChamber(to, dir);
        }

        /// <summary>A chamber's spots: its ways out (wayN, wayS, wayE, wayW), and what's in it.</summary>
        bool HandleCave(string c, string id, string v)
        {
            if (id.StartsWith("way") && id.Length == 4)
            {
                string d = id.Substring(3);
                if (v == "Walk" || v == "Use") GoWay(d);
                else Say(Cave[c].Exits[d] == "out" ? "Daylight, between the boulders." : "A dark opening. You can feel cool air moving through it.");
                return true;
            }
            switch (c + "/" + id)
            {
                case "fork/walls":
                    if (v != "Look") return false;
                    Say("Old water marks run along the walls, sloping toward the tunnel straight ahead. The creek used to flow this way."); Note("In the Creek Caves, the old water marks point the right way: straight up the middle.");
                    return true;
                case "drip/moss":
                    if (v == "Look") Say("Glowmoss on the ceiling, soft and green. A pinch of it would light your way for a while.");
                    else if (v == "Take") { Flags.Add("moss", 4); Flags.Add("lit"); Load("cave-drip", true); Say("You pinch some glowmoss. It will light the next 4 chambers you walk into."); }
                    else return false;
                    return true;
                case "nest/nest":
                    if (Flags.Contains("nestWon")) Say("Just chewed bones and twigs now."); else StartBattle("nest");
                    return true;
                case "twinA/arrow":
                case "twinB/arrow":
                    if (v != "Look") return false;
                    if (c == "twinB" && Style == "Shy") { Say("A chalk arrow points ahead. But look closer: it's been smudged out and drawn again, crooked. It used to point back the way you came."); Note("Someone turned one of Treywind's arrows to point the wrong way."); return true; }
                    Say("A chalk arrow points ahead, deeper in. Neat little letters beside it: T."); Note("Treywind's chalk arrows mark the way. T was here.");
                    return true;
                case "rockfall/stones":
                    if (v != "Look") return false;
                    Say(Flags.Contains("rockMoved") ? "Heaved aside. The way north is open." : "Big stones, fallen fresh. With a good heave, they might move.");
                    return true;
                case "ledge/chasm":
                    if (v != "Look") return false;
                    Say(CaveLit ? "A deep crack in the floor. The ledge beside it is narrow, but you can see where to step." : "You can't see the bottom. You can't see the edge, either. Light would help.");
                    return true;
                case "grotto/crystals":
                    if (v == "Look") Say("Golden crystals, warm to the touch. Sitting near them feels like sitting by a fire.");
                    else if (v == "Use")
                    {
                        if (Flags.Contains("rested")) { Say("You've rested here already. The glow still helps a little."); return true; }
                        Flags.Add("rested"); AddFear(-3); Say($"You sit by the crystals and let the warm light fill you up. Your Fear eases. (Fear {Fear})");
                    }
                    else return false;
                    return true;
                case "sigil/sigil":
                    if (v == "Look") Say(Flags.Contains("sigilOut") ? "Just a smear of soot now." : "A sigil burned into the stone, angry red. Looking at it makes your hands shake.");
                    else if (v == "Use")
                    {
                        if (Flags.Contains("sigilOut")) { Say("It's gone. Good."); return true; }
                        Flags.Add("sigilOut"); Flags.Remove("sigilCurse"); Load("cave-sigil", true);
                        Say("You scrub at the sigil with a fistful of grit until your hands stop shaking. The red fades to grey, then to nothing."); Note("A Fear sigil can be scrubbed off the stone.");
                    }
                    else return false;
                    return true;
                case "hollow/vines":
                    if (v != "Look") return false;
                    if (Fear >= 9 && Feature != "Mystical") { Say("Just shadows and vines. Your heart is pounding too hard to look closely."); return true; }
                    Flags.Add("vineSeen"); Say("The Glowvine stirs as you look at it. It grabs at anyone who walks straight in. You pick out a careful way around.");
                    return true;
                case "hollow/trey":
                    if (v == "Look") { Say(Flags.Contains("trey") ? "Treywind rests here, peaceful among the glowing vines." : "Something lies in the Glowvine, very still. A faint light glows beside it."); return true; }
                    if (Flags.Contains("trey")) { Say("Treywind rests here, peaceful among the glowing vines."); return true; }
                    if (!Flags.Contains("vineSeen") && Feature == "Mystical") Flags.Add("vineSeen");   // Inner Light: you step around the Glowvine
                    if (!Flags.Contains("vineSeen")) { Flags.Add("vineSeen"); Say("The Glowvine snaps around your boots! You work yourself free, slowly, heart pounding."); AddFear(1, "Caught in the Glowvine."); return true; }
                    Ask("Narrator", "Treywind is here, tangled in the Glowvine as if asleep. They passed on while doing good. Beside them lie a worn stringbow, a pack, a note for Cecil, and a lantern, still faintly lit.",
                        new List<Choice> { C("(Take the lantern and the note, gently.)") }, () =>
                        {
                            Flags.Add("trey"); Flags.Add("lantern"); Flags.Add("lit"); AddPack(Lantern, 1); AddPack(TreyNote, 1); Load("cave-hollow", true);
                            Note("Treywind died here in the caves, caught in the Glowvine. Their lantern lights the way now, and there's a note for Cecil.");
                            Toast("Trey's lantern", "It lights every chamber, and Fear rises more slowly (every 5 things instead of 3).");
                            Say("Trey's lantern. It still holds a little light, as if it waited for you.");
                        });
                    return true;
                case "seal/seal":
                    if (v == "Look") Say("Black, glassy rock, poured hot over the way and left to cool, laced with Glowvine. Behind it, the creek's source, and something bright. It isn't yours to open.");
                    else if (v == "Use") Say(Flags.Contains("cloaksWon") ? "You rest your hand on it. Warm. Whatever is behind it will wait for someone bright." : "The cloaks are in the way.");
                    else return false;
                    return true;
                case "seal/cloaks":
                    if (Flags.Contains("cloaksWon")) { Say("Only a scorch mark where they stood."); return true; }
                    if (v == "Talk")
                        Ask("Narrator", "\"Hello?\" you call. The cloaks only turn, and the dark leans in. The Fear in the chamber is their only answer.",
                            new List<Choice> { C("Ready your weapon.", "", () => StartBattle("cloaks")), C("Back away, for now.", "", () => Say("You step back into the shadows. The hammering starts again.")) });
                    else
                        Ask("Narrator", "The two red cloaks turn from the seal. Heat rolls off them. Fight?",
                            new List<Choice> { C("Ready your weapon.", "", () => StartBattle("cloaks")), C("Not yet.", "", () => Say("You step back into the shadows. The hammering starts again.")) });
                    return true;
            }
            return false;
        }

        /// <summary>After the red cloaks: a word with the one that's left, the way cleared, then home.</summary>
        void CloakTalk()
        {
            Ask("Red Cloak", "\"We... we only did as we were told. Seal the caves. Feed the Fear. The Legion needs the Rift to stay open.\"", new List<Choice> {
                C("\"Who tells you?\"", "", () => Say("\"Orders come up through the rock, warm, like a heartbeat. We don't ask.\"")),
                C("\"Why the Fear?\"", "", () => Say("\"Fear is fuel. The more Talus is afraid, the closer it comes.\" The cloak shivers. \"It. Starvos.\"")),
                C("\"Go home. Whatever you were, you don't have to be it anymore.\"", "Serious"),
                C("\"You're welcome to come warm your hands at Cecil's. He makes soup!\"", "Silly"),
                C("(Offer the cloak your hand.)", "Shy"),
                C("\"Tell your boss the Light Keepers say hi.\"", "Smug") },
                () =>
                {
                    AddPack("Torn red cloak", 1); AddPack("Black glass token", 1);
                    Note("The red cloaks work for the Legion of Starvos. They sealed the caves and feed Fear into Talus to keep the Rift open. One got away.");
                    Ask("Narrator", "The other cloak melts away into a seam of glowing rock before you can ask anything. It leaves a torn red cloak and a warm black token of glassy stone. You clear the nests, cut back the Glowvine, and set Trey's chalk arrows right.",
                        new List<Choice> { C("\"Someone bright will come for what's behind that seal.\"") }, () =>
                        {
                            Flags.Add("caveDone"); Flags.Add("level", 3); Flags.Remove("fear");
                            Note("The way to the seal is clear now. Someone bright will come for what's behind it. Not us, and that's all right.");
                            Toast("Level 3!", "Treywind will teach you a second ability, back on the Comet.");
                            var opts = new List<Choice> { C("Walk out to Cecil.", "", WalkOutToCecil) };
                            if (Has(Shard)) opts.Add(C("Break a Return Shard and go home.", "", () => { TakePack(Shard); FinishHome("shard"); }));
                            Ask("Narrator", "The Creek Caves are quiet. How do you go home?", opts);
                        });
                });
        }

        void WalkOutToCecil()
        {
            LeaveCave(); Load("yard"); HeroX = 560; HeroY = 470;
            Say("Back through the cleared cave, lit and safe, and down the creek bed. Cecil is waiting by the fence."); TreyScene();
        }

        void TreyScene()
        {
            Ask("Cecil", "\"You found Trey.\" Cecil holds the note a long while. \"They always did go too far for a good thing. Thank you for bringing them home to me.\"", new List<Choice> {
                C("\"They were brave, Cecil.\""),
                C("\"They're not gone, Cecil. Not really.\"", "Serious", null, true),
                C("\"Their arrows were very neat. Very bossy.\"", "Silly", null, true),
                C("(Sit with him by the fence.)", "Shy", null, true),
                C("\"I told you I'd find them.\"", "Smug") },
                () =>
                {
                    Flags.Add("toldCecil"); if (Has(TreyNote)) TakePack(TreyNote); Note("You gave Cecil Treywind's note.");
                    Say("Cecil smiles, a little wet around the eyes. \"Go on home, friend. My hearth's here when you need it.\"");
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
                    new List<Choice> { C("Break the shard.", "", () => { TakePack(Shard); FinishHome(how); }), C("Keep it for now.") });
        }

        /// <summary>Things that come home in your Pack (not Cecil's gifts, which come home on their own, nor the shard, the threads, or the farm's story things).</summary>
        List<KeyValuePair<string, int>> PackOut() => Pack.Where(kv => kv.Key != Gorgrain && kv.Key != Charbean && !kv.Key.StartsWith("Recipe") && kv.Key != Soup && kv.Key != Thread && kv.Key != Shard
            && kv.Key != JeewaSeeds && !Kept.Contains(kv.Key)).ToList();
        /// <summary>tripFlags(): the flags, and the farm's story things in the Pack (in KEPT's order).</summary>
        List<KeyValuePair<string, int>> KeptOut() => Kept.Where(Has).Select(k => new KeyValuePair<string, int>(k, PackCount(k))).ToList();

        void FinishHome(string how) => Result = Outcome(Flags.Contains("gifts") ? "done" : "close", how);

        /// <summary>What the trip would bring home right now: the story so far, the Pack, and Cecil's gifts once he has given them.
        /// The view saves it after every section, so quitting keeps your progress, and a knockout brings it home too (N8, Dec 2).</summary>
        public FarluckResult Snapshot() => Outcome(Flags.Contains("gifts") ? "done" : "close", "save");

        FarluckResult Outcome(string type, string how)
        {
            var flags = Flags.Values.ToList();
            if (!Flags.Contains("gifts")) return new FarluckResult { Type = type, Via = how, Pack = PackOut(), ReturnShards = PackCount(Shard), Flags = flags, Kept = KeptOut() };
            var recipes = new List<string>(); if (Has(Recipe)) recipes.Add("soup"); if (Has(SalveRecipe)) recipes.Add("salve");
            return new FarluckResult
            {
                Type = type, Via = how, Pack = PackOut(), Gorgrain = PackCount(Gorgrain), Charbean = PackCount(Charbean), Jeewa = PackCount(JeewaSeeds), Soups = PackCount(Soup), Recipe = Has(Recipe),
                Recipes = recipes, Flags = flags, Kept = KeptOut(), Level = Math.Max(1, Flags["level"]),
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
