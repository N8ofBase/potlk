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
                        Clue = h["clue"] is bool c && c, Glint = F(h["glint"]), HideIf = h["hideIf"] as string,
                        Needs = h.TryGetValue("needs", out var n) && n is List<object> nl ? nl.Cast<string>().ToList() : new List<string>(),
                    }).ToList(),
                });
            }
            foreach (var kv in D(root["thoughts"])) d.Thoughts[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var kv in D(root["placeThoughts"])) d.PlaceThoughts[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var kv in D(root["roleWeapon"])) d.RoleWeapon[kv.Key] = (string)kv.Value;
            foreach (var kv in D(root["roleFrame"])) d.RoleFrame[kv.Key] = (string)kv.Value;
            if (root.TryGetValue("statNames", out var sn)) foreach (var kv in D(sn)) d.StatNames[kv.Key] = (string)kv.Value;
            d.RoleStats = Stats(root, "roleStats"); d.LifeformStats = Stats(root, "lifeformStats");
            return d;
        }
    }

    /// <summary>The prototype's flags object: names with a number (most are 1; water is 1 or 2 buckets, level is 2 after Rotfang).</summary>
    public sealed class FlagSet : IEnumerable<string>
    {
        readonly Dictionary<string, int> v = new Dictionary<string, int>();
        public bool Contains(string k) => v.TryGetValue(k, out var n) && n != 0;
        public void Add(string k, int n = 1) => v[k] = n;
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
        /// <summary>"hearth" or "shard" (not for a knockout).</summary>
        public string Via;
        public List<KeyValuePair<string, int>> Pack = new List<KeyValuePair<string, int>>();
        public int Gorgrain, Charbean, Jeewa, Soups, ReturnShards, Level = 1;
        public bool Recipe, Charm;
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
    /// and a salve in his kitchen, his story and charm, the garden fight at dusk, Rotfang in the creek bed, and the creek
    /// still dry. The Return Shard, or the hearth after the gifts, ends the trip with a <see cref="FarluckResult"/>. Every
    /// line is the prototype's.
    /// </summary>
    public sealed class FarluckAdventure
    {
        public sealed class Choice { public string Text, Style; internal Action Then; internal bool Warms; }
        public sealed class AskBox { public string Who, Text; public List<Choice> Options; internal Action After; }

        public readonly FarluckData Data;
        public readonly string Style, Lifeform, Role;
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
            Bucket = "Bucket", Mapleweed = "Mapleweed", SnarpRoot = "Snarp Root", Salve = "Snarp Root Salve", SalveRecipe = "Recipe: Snarp Root Salve", Charm = "Cecil's Charm", JeewaSeeds = "Jeewa seeds";
        /// <summary>The farm's story things: they stay with the farm between trips (KEPT).</summary>
        public static readonly string[] Kept = { Bucket, Mapleweed, SnarpRoot, Salve };
        static readonly string[] BaseHearth = { "met", "cleared", "gifts", "hearth", "thread" };

        /// <param name="style">Your Keeper's Style (Serious, Silly, Shy or Smug).</param>
        /// <param name="atHearth">A return trip that lands at Cecil's hearth (the farm already helped).</param>
        /// <param name="flags">Story flags from the last trip (steps 4 to 11), and <paramref name="kept"/> the farm's story things that waited.</param>
        /// <param name="dice">The checks' D20 (seeded in tests).</param>
        public FarluckAdventure(FarluckData data, string style, int returnShards = 1, bool atHearth = false, string lifeform = "Leyf", string role = "Maverick",
            IEnumerable<KeyValuePair<string, int>> flags = null, IEnumerable<KeyValuePair<string, int>> kept = null, IDice dice = null)
        {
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
            if (kept != null) foreach (var kv in kept) if (Kept.Contains(kv.Key) && kv.Value > 0) AddPack(kv.Key, kv.Value);
        }

        public int PackCount(string k) { foreach (var kv in Pack) if (kv.Key == k) return kv.Value; return 0; }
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
            Scene = Data.Scene(id); if (!keep) { HeroX = Scene.Start[0]; HeroY = Scene.Start[1]; }
            FacingRight = true;
            if (id == "yard") YardEnter(); else if (id == "creek") CreekEnter();
        }

        /// <summary>The spots you can click right now (the red thread goes once you take it; the kitchen door comes with Cecil's ankle).</summary>
        public IEnumerable<HotInfo> Visible => Scene.Hot.Where(h => (h.HideIf == null || !Flags.Contains(h.HideIf)) && h.Needs.All(Flags.Contains));

        /// <summary>check(k, dc): D20 + your stat against a number.</summary>
        (bool pass, string text) Check(string k, int dc)
        {
            int st = 0;
            if (Data.RoleStats.TryGetValue(Role, out var R) || Data.RoleStats.TryGetValue("Maverick", out R)) st += R.TryGetValue(k, out var a) ? a : 0;
            if (Data.LifeformStats.TryGetValue(Lifeform, out var F)) st += F.TryGetValue(k, out var b) ? b : 0;
            int r = dice.Roll(20), t = r + st;
            return (t >= dc, $"{(Data.StatNames.TryGetValue(k, out var n) ? n : k)} check: D20 {r} + {st} = {t} vs {dc}.");
        }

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

        /// <summary>The spots' answers. False when a spot has nothing for that verb ("any" spots answer every verb).</summary>
        bool Handle(string scene, string id, string v)
        {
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
                    else if (v == "Take") { Flags.Add("snarp"); AddPack(SnarpRoot, 1); Say("You dig up a knobbly Snarp Root. It smells like a wet cellar."); }
                    else return false;
                    return true;

                // the orchard path
                case "orchard/trees":
                    if (v == "Look") Say("Little apple trees, most of them chewed bare. A few stubborn apples hang on near the top.");
                    else if (v == "Take") Say("Too high to reach. Maybe later, with a ladder.");
                    else return false;
                    return true;
                case "orchard/brambles":
                    if (v == "Look") Say(Flags.Contains("bucketA") ? "Just brambles now, and a few scratches on your hands to remember them by." : "Something round and wooden is stuck deep in the brambles.");
                    else if (v == "Take")
                    {
                        if (Flags.Contains("bucketA")) { Say("Nothing else in there but thorns."); return true; }
                        Flags.Add("bucketA"); AddPack(Bucket, 1); Load("orchard", true); Say("You work the bucket free. Your hands get scratched, and the bucket gets free.");
                    }
                    else return false;
                    return true;
                case "orchard/maple":
                    if (v == "Look") Say("Mapleweed, the soft leaves that are good on a cut.");
                    else if (v == "Take") { Flags.Add("maple"); AddPack(Mapleweed, 1); Load("orchard", true); Say("You pick a handful of Mapleweed."); }
                    else return false;
                    return true;

                // the spring well
                case "spring/well":
                    if (v == "Look")
                    {
                        if (Flags.Contains("rotfang")) { Say("The sour smell is gone. The spring water is clear and cold again."); return true; }
                        Say("Water! Low and dark, but there. It smells a little sour."); Note("The spring well still has water, but it smells sour.");
                    }
                    else if (v == "Use")
                    {
                        if (!Has(Bucket)) { Say("You'll need a bucket to draw water. Cecil's are around here somewhere."); return true; }
                        if (!Flags.Contains("wellWon")) { StartBattle("well"); return true; }
                        if (Flags.Contains("hauled")) { Say("You've got all the water you can carry. Take it home to Cecil."); return true; }
                        Flags.Add("hauled"); Say("You swing the bucket down on its rope and haul it up, full and heavy.");
                    }
                    else return false;
                    return true;
                case "spring/oakbucket":
                    if (v == "Look") Say("A gremlin hung your second bucket on a branch, like a prize.");
                    else if (v == "Take") { Flags.Add("bucketB"); AddPack(Bucket, 1); Load("spring", true); Say("A gremlin hung your second bucket on a branch, like a prize. You take it back."); }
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
                        Ask("Cecil", "\"Char beans in, water in, and stir slow. My grandmother always said soup knows when you're in a hurry.\"", new List<Choice> { C("\"Stir slow.\"", "", CookSoup) });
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
                    Say("Jars of dried beans and herbs, each labeled in careful old handwriting.");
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
                    if (v != "Look") return false;
                    Say("A fallen log across the creek bed. Good cover, if it comes to that.");
                    return true;
                case "creek/nest":
                    if (v != "Look") return false;
                    if (Flags.Contains("thread2")) { Say("A nest of chewed things: bones, a bucket, an old boot."); return true; }
                    Flags.Add("thread2"); AddPack(Thread, 1); Note("Another red cloak thread, in Rotfang's nest. The red cloaks were here."); Load("creek", true);
                    Say("A nest of chewed things. And caught in it, another thread of red cloak cloth.");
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
            if (Flags.Contains("hauled") && !Flags.Contains("carried"))
            {
                Flags.Add("carried"); var c = Check("S", 10); Flags.Add("water", c.pass ? 2 : 1);
                Say(c.pass ? $"{c.text} You carry both buckets home without spilling a drop." : $"{c.text} A root catches your boot. Splash. One bucket is half empty.");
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
        };
        void StartBattle(string kind) { Busy = true; BattleWaiting = true; FightKind = kind; Say(FightSay[kind]); }

        /// <summary>A fight is over (cq-battle-close). Losing ends the trip; your Pack stays behind. <paramref name="plots"/>: the garden's sprouts left (3 each).</summary>
        public void BattleClosed(bool won, int[] plots = null)
        {
            Toasts.Clear();
            Busy = false; BattleWaiting = false;
            if (!won) { Result = new FarluckResult { Type = "ko", Pack = PackOut() }; return; }
            switch (FightKind)
            {
                case "well":
                    Flags.Add("wellWon"); Load("spring"); HeroX = 470; HeroY = 470;
                    Say("The gremlins scatter into the brambles. One of them drops a soggy apple core. Charming.");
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
                    Toast("Level 2!", "A little more Life, and +1 to a stat. Level 3 comes after the Creek Caves.");
                    Say("Rotfang's fear melts. It isn't a monster after all, only a very old, very sick gremlin. It curls up, then limps away upstream, toward the caves.");
                    return;
            }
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
                    () => { Say("\"Past the orchard, by the old oak,\" Cecil says, rubbing his ankle. \"Mind the brambles.\""); Note("Cecil's buckets are somewhere past the orchard, by the old oak. The spring well there still has water."); });
                return;
            }
            if (Flags.Contains("rotfang") && !Flags.Contains("done")) { Finale(); return; }
            if (Flags.Contains("done")) { Say("\"Go careful up that creek bed,\" Cecil says. \"And come back and tell me what you find.\""); return; }
            if (Flags.Contains("garden")) { Say("\"Rotfang,\" Cecil says. \"Big sour thing. It nests down the creek bed, past the spring well, and keeps the spring sour.\""); return; }
            if (Flags.Contains("dusk")) { Say("\"Listen,\" Cecil whispers. \"Squeaking, out back. The garden!\""); return; }
            if (Flags.Contains("carried")) { Say("\"Bring that water in to the stove,\" Cecil calls. \"Kitchen's through the front door.\""); return; }
            Say("\"The spring well's past the orchard,\" Cecil says. \"Buckets first, then water.\"");
        }

        void KitchenCecil()
        {
            if (!Flags.Contains("souped")) { Say(Flags.Contains("water") ? "\"Water on the stove first,\" Cecil says. \"Then we'll see about this ankle.\"" : "\"No water, no soup,\" Cecil sighs."); return; }
            if (!Flags.Contains("salved"))
            {
                if (!Has(Salve)) { Say("\"Could you make my grandmother's salve? Mapleweed from the orchard and a Snarp Root from the yard's soft corner, mashed on the table.\""); return; }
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
                            Ask("Cecil", "\"This is my grandmother's charm: Snarp Root and creek water in a knot of twine. Gremlins don't care for it. She said Fear can't stand a thing made with care.\"", new List<Choice> { C("\"Thank you, Cecil.\"") },
                                () =>
                                {
                                    Flags.Add("story"); Flags.Add("dusk"); AddPack(Charm, 1);
                                    Toast("Cecil's Charm", "In a fight, it cures Plagued, and gremlins near you lose their nerve (-1 to hit for 1 round).");
                                    Load("kitchen", true); Say("<em>Dusk.</em> Squeaks in the garden! Little shadows dart between the bean rows.");
                                });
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
                    Flags.Add("done"); AddPack(JeewaSeeds, 2);
                    Note("The creek is still dry. It starts in the caves up the creek bed, where Treywind went and where Rotfang fled.");
                    Toast("Quest done: Farluck Farm", "The spring runs clean, the garden is saved, and Rotfang is inspired.");
                    LaterToasts.Add(("New quest: The Creek Caves", "Find out what blocks the creek, and what happened to Treywind."));
                    Say("Cecil points up the creek bed. \"Just follow the dry creek bed into the hills. That's the way Rotfang went, too. Mind yourself up there.\"");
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

        /// <summary>Things that come home in your Pack (not Cecil's gifts, which come home on their own, nor the shard, the threads, the charm, or the farm's story things).</summary>
        List<KeyValuePair<string, int>> PackOut() => Pack.Where(kv => kv.Key != Gorgrain && kv.Key != Charbean && !kv.Key.StartsWith("Recipe") && kv.Key != Soup && kv.Key != Thread && kv.Key != Shard
            && kv.Key != Charm && kv.Key != JeewaSeeds && !Kept.Contains(kv.Key)).ToList();
        /// <summary>tripFlags(): the flags, and the farm's story things in the Pack (in KEPT's order).</summary>
        List<KeyValuePair<string, int>> KeptOut() => Kept.Where(Has).Select(k => new KeyValuePair<string, int>(k, PackCount(k))).ToList();

        void FinishHome(string how)
        {
            var flags = Flags.Values.ToList();
            if (!Flags.Contains("gifts")) { Result = new FarluckResult { Type = "close", Via = how, Pack = PackOut(), ReturnShards = PackCount(Shard), Flags = flags, Kept = KeptOut() }; return; }
            var recipes = new List<string>(); if (Has(Recipe)) recipes.Add("soup"); if (Has(SalveRecipe)) recipes.Add("salve");
            Result = new FarluckResult
            {
                Type = "done", Via = how, Pack = PackOut(), Gorgrain = PackCount(Gorgrain), Charbean = PackCount(Charbean), Jeewa = PackCount(JeewaSeeds), Soups = PackCount(Soup), Recipe = Has(Recipe),
                Recipes = recipes, Charm = Has(Charm), Flags = flags, Kept = KeptOut(), Level = Math.Max(1, Flags["level"]),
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
