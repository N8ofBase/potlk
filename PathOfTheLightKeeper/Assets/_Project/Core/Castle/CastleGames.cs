using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;

namespace LightKeeper.Core.Castle
{
    /// <summary>What a minigame says when it ends: the lead line before the roll ("D20 + 2..."), then what happened.
    /// Both keep the prototype's &lt;b&gt; tags.</summary>
    public sealed class GameResult { public string Lead, Text; public int Roll, Total; }

    static class Pick
    {
        /// <summary>pick(a): one at random, the prototype's way.</summary>
        public static T One<T>(IDice dice, IList<T> a) => a[(int)Math.Floor(dice.Next() * a.Count)];
        public static int Round(double x) => (int)Math.Floor(x + .5);   // JS Math.round
    }

    /// <summary>
    /// The Scrap Yard (castle-comet.html dig()): hot and cold on a 7 x 5 patch of rubble. Shnee calls how close each
    /// dig is (... cold, ? warmer, !!! next to it). Find the cache to roll a D20 plus the digs you have left; no cache, no loot.
    /// </summary>
    public sealed class DigGame
    {
        public const int Cols = 7, Rows = 5;
        public enum Feel { Cold, Warm, Hot, Found }

        readonly CastleRules rules; readonly IDice dice;
        public readonly int Digs;
        public readonly (int c, int r) Target;
        public int Left { get; private set; }
        public bool Over { get; private set; }
        public bool Found { get; private set; }
        public readonly Dictionary<(int c, int r), Feel> Dug = new Dictionary<(int, int), Feel>();
        public GameResult Result { get; private set; }

        public DigGame(CastleRules rules, IDice dice, bool shneeWarm)
        {
            this.rules = rules; this.dice = dice;
            Digs = shneeWarm ? 7 : 6; Left = Digs;
            int c = (int)Math.Floor(dice.Next() * Cols), r = (int)Math.Floor(dice.Next() * Rows);
            Target = (c, r);
        }

        static (int q, int r, int s) Cube(int c, int r) { int q = c - (r - (r & 1)) / 2; return (q, r, -q - r); }
        public static int Distance((int c, int r) a, (int c, int r) b)
        {
            var A = Cube(a.c, a.r); var B = Cube(b.c, b.r);
            return Math.Max(Math.Abs(A.q - B.q), Math.Max(Math.Abs(A.r - B.r), Math.Abs(A.s - B.s)));
        }

        public static string Mark(Feel f) => f == Feel.Found ? "★" : f == Feel.Hot ? "!!!" : f == Feel.Warm ? "?" : "...";

        /// <summary>Digs one patch. Null if the game is over or it was dug already.</summary>
        public Feel? Dig(int c, int r)
        {
            if (Over || Dug.ContainsKey((c, r))) return null;
            int d = Distance((c, r), Target);
            Left--;
            var f = d == 0 ? Feel.Found : d == 1 ? Feel.Hot : d == 2 ? Feel.Warm : Feel.Cold;
            Dug[(c, r)] = f;
            if (f == Feel.Found) { Finish(true); return f; }
            if (Left == 0) Finish(false);
            return f;
        }

        void Finish(bool found)
        {
            Over = true; Found = found;
            var S = rules.S; var D = rules.Data;
            if (!found) { Result = new GameResult { Text = "Out of digs, and no cache. Shnee points: \"It was right there!\" Nothing to haul home this time." }; return; }
            int bonus = Left, roll = dice.Roll(20), total = Math.Min(20, roll + bonus);
            var lead = $"You found the cache with {Left} dig{(Left == 1 ? "" : "s")} left! D20 + {Left}...";
            var ores = D.Colors.Select(c => "ore" + c).Where(rules.Known).ToList();
            string ore = ores.Count > 0 ? Pick.One(dice, ores) : null;
            var knownCrops = D.Crops.Select(c => c.Key).Where(rules.Known).ToList();
            string sd = Pick.One(dice, knownCrops);
            string get;
            if (roll == 20) { S.shards++; S.AddM("taroil", 1); get = "a <b>Crit Shard</b> and <b>1 Tar Oil</b>"; }
            else if (total >= 18)
            {
                if (ore != null) { S.AddM(ore, 1); S.AddM("stone", 1); get = $"<b>1 {D.MatName(ore)}</b> and <b>1 Stone</b>"; }
                else { S.AddM("taroil", 2); S.AddM("stone", 1); get = "<b>2 Tar Oil</b> and <b>1 Stone</b>"; }
            }
            else if (total >= 15) { S.SetSeeds(sd, S.Seeds(sd) + 2); S.AddM("taroil", 1); S.AddM("wood", 1); get = $"<b>1 Tar Oil</b>, <b>1 Wood</b> and an old pouch of <b>2 {D.Crop(sd).Name} seeds</b>"; }
            else if (total >= 11) { S.AddM("wood", 2); S.AddM("stone", 1); get = "<b>2 Wood</b> and <b>1 Stone</b>"; }
            else if (total >= 6) { S.AddM("stone", 2); S.AddM("wood", 1); get = "<b>2 Stone</b> and <b>1 Wood</b>"; }
            else { S.AddM("stone", 2); get = "<b>2 Stone</b>"; }
            if (total >= 18) { S.coins += 1; get += ", and <b>1 Icosa Coin</b>"; }
            if (roll == 20 || total < 15 || total >= 18)
            {
                var sp = Pick.One(dice, knownCrops); S.SetSeeds(sp, S.Seeds(sp) + 2);
                get += $", plus an old seed pouch with <b>2 {D.Crop(sp).Name} seeds</b>";
            }
            Result = new GameResult { Lead = lead, Roll = roll, Total = total, Text = $"You rolled {roll}{(bonus > 0 ? $" + {bonus} = {total}" : "")}. You get {get}." };
        }
    }

    /// <summary>
    /// The Scrap Yard from level 2 (castle-comet.html digDown(), N8 Nov 17): a dig goes down through layers. Find every
    /// star on a layer (each gives 2 digs back) to climb down to the next, where the finds are rarer (layerFind). Each
    /// layer hides a Cache the hints never point to (+1 dig). Boulders take 2 digs; cracked patches cave in and cost a dig.
    /// Tools, chosen before the first dig: the Pick (level 3) breaks boulders in 1 dig; the Dowsing Rod and the Lantern
    /// (level 4) help once a layer. The run ends when the digs run out or at the bottom, and you keep everything.
    /// </summary>
    public sealed class DigDown
    {
        public const string StarMark = "★", CacheMark = "◆";

        /// <summary>One layer's board. Cells are (column, row) in the odd-r hex layout the beginner dig uses.</summary>
        public sealed class Board
        {
            public DigLayer L;
            public List<(int c, int r)> Stars = new List<(int, int)>(), Found = new List<(int, int)>(), Boulders = new List<(int, int)>(),
                Cracked = new List<(int, int)>(), Cracks = new List<(int, int)>();
            public (int c, int r) Cache;
            /// <summary>What each dug patch shows: ★, ◆, !!!, ? or ...</summary>
            public readonly Dictionary<(int c, int r), string> Dug = new Dictionary<(int, int), string>();
            /// <summary>Patches the Lantern lit (not dug).</summary>
            public readonly Dictionary<(int c, int r), string> Lit = new Dictionary<(int, int), string>();
            public bool RodUsed, LanternUsed, LanternArmed;
        }

        readonly CastleRules rules; readonly IDice dice;
        public readonly int Level;
        public readonly List<DigTool> Tools;
        public int Layer { get; private set; }
        public int Left { get; private set; }
        public string Tool { get; private set; }
        public bool Started { get; private set; }
        public bool Over { get; private set; }
        public Board B { get; private set; }
        public readonly List<string> Finds = new List<string>();
        /// <summary>What Shnee (or the game) just said; at the end, the whole haul.</summary>
        public string Message { get; private set; }
        /// <summary>True when the run ended at the bottom rather than out of digs.</summary>
        public bool Bottom { get; private set; }

        public DigDown(CastleRules rules, IDice dice, bool shneeWarm)
        {
            this.rules = rules; this.dice = dice;
            Level = Math.Min(4, rules.S.Level("scrap"));
            Tools = rules.Data.DigTools.Where(t => t.Level <= Level).ToList();
            Left = rules.Data.DigPool[Level] + (shneeWarm ? 1 : 0);
            NewLayer();
        }

        void NewLayer()
        {
            var L = rules.Data.DigLayers[Layer]; var free = new List<(int, int)>();
            for (int r = 0; r < L.Rows; r++) for (int c = 0; c < L.Cols; c++) free.Add((c, r));
            (int, int) Take() { int i = (int)Math.Floor(dice.Next() * free.Count); var p = free[i]; free.RemoveAt(i); return p; }
            var b = new Board { L = L };
            for (int i = 0; i < L.Stars; i++) b.Stars.Add(Take());
            b.Cache = Take();
            for (int i = 0; i < L.Boulders; i++) b.Boulders.Add(Take());
            for (int i = 0; i < L.Cracks; i++) b.Cracks.Add(Take());
            B = b;
        }

        public string ToolName(string id) => rules.Data.DigTools.First(t => t.Id == id).Name;
        public bool CanChooseTool => !Started && Tools.Count > 0;
        public bool CanUseRod => Started && Tool == "rod" && !B.RodUsed;
        public bool CanUseLantern => Started && Tool == "lantern" && !B.LanternUsed;

        /// <summary>Pick a tool before the first dig (tap it again to put it back).</summary>
        public void ChooseTool(string id)
        {
            if (!CanChooseTool) return;
            Tool = Tool == id ? null : id;
            Message = Tool != null ? $"You take the {ToolName(Tool)}." : "";
        }

        public void UseRod()
        {
            if (!CanUseRod) return;
            var s = B.Stars.First(p => !B.Found.Contains(p)); B.RodUsed = true;
            Message = $"The Dowsing Rod dips toward row {s.r + 1}.";
        }

        public void ArmLantern()
        {
            if (!CanUseLantern) return;
            B.LanternArmed = !B.LanternArmed;
            Message = B.LanternArmed ? "Tap a patch, and the Lantern shows the ground around it." : "";
        }

        int Nearest((int c, int r) at) => B.Stars.Where(p => !B.Found.Contains(p)).Min(p => DigGame.Distance(at, p));
        string Hint((int c, int r) at) { int d = Nearest(at); return d == 1 ? "!!!" : d == 2 ? "?" : "..."; }

        /// <summary>Digs (or, with the Lantern lit, lights) one patch. False if the run is over or it was dug already.</summary>
        public bool Dig(int c, int r)
        {
            var b = B; var at = (c, r);
            if (Over || b.Dug.ContainsKey(at)) return false;
            if (b.LanternArmed)
            {
                b.LanternArmed = false; b.LanternUsed = true;
                for (int rr = 0; rr < b.L.Rows; rr++) for (int cc = 0; cc < b.L.Cols; cc++)
                    if (DigGame.Distance(at, (cc, rr)) <= 1 && !b.Dug.ContainsKey((cc, rr)))
                        b.Lit[(cc, rr)] = b.Stars.Contains((cc, rr)) ? StarMark : b.Cache == (cc, rr) ? CacheMark : Hint((cc, rr));
                Message = "The Lantern lights the ground around it.";
                return true;
            }
            Started = true;
            string msg = "";
            if (b.Boulders.Contains(at) && !b.Cracked.Contains(at) && Tool != "pick")
            {
                b.Cracked.Add(at); Left--; msg = "Your shovel cracks the boulder. Dig it again to break through.";
            }
            else
            {
                Left--;
                if (b.Cracks.Contains(at)) { Left = Math.Max(0, Left - 1); msg = "The cracked ground caves in, and you lose a dig. "; }
                if (b.Stars.Contains(at))
                {
                    b.Dug[at] = StarMark; b.Found.Add(at); var get = LayerFind(Layer); Finds.Add(get); Left += 2;
                    msg += $"A star! You get {get}. (+2 digs)";
                    if (b.Found.Count == b.L.Stars)
                    {
                        if (Layer + 1 >= Level) { End(msg, $"You reach the bottom of the {b.L.Name}, as deep as the Scrap Yard goes for now."); Bottom = true; return true; }
                        Layer++; NewLayer(); msg += $" That's every star here. Shnee lights a lantern and you climb down to the {B.L.Name}.";
                    }
                }
                else if (b.Cache == at) { b.Dug[at] = CacheMark; var get = CacheFind(); Finds.Add(get); Left += 1; msg += $"A hidden Cache! You get {get}. (+1 dig)"; }
                else b.Dug[at] = Hint(at);
            }
            if (Left <= 0) { End(msg.Trim(), $"Out of digs in the {B.L.Name}."); return true; }
            Message = msg.Trim();
            return true;
        }

        void End(string msg, string why)
        {
            Over = true;
            Message = $"{(msg.Length > 0 ? msg + " " : "")}{why} You haul home {(Finds.Count > 0 ? string.Join("; ", Finds) : "nothing this time")}.";
        }

        string Add(string k, int n) { rules.S.AddM(k, n); return $"<b>{n} {rules.Data.MatName(k)}</b>"; }
        static string And(string a, string b) => a + " and " + b;

        /// <summary>layerFind(L): a D20 on layer L's table (0 to 3).</summary>
        string LayerFind(int L)
        {
            var S = rules.S; var D = rules.Data;
            int roll = dice.Roll(20);
            var ores = D.Colors.Select(c => "ore" + c).Where(rules.Known).ToList();
            if (roll == 20)
            {
                int n = L >= 2 ? 2 : 1; S.shards += n; var s = $"<b>{n} Crit {(n == 1 ? "Shard" : "Shards")}</b>";
                return L == 3 ? And(s, Piece()) : L == 1 ? And(s, Add("taroil", 1)) : s;
            }
            if (L == 0) return roll >= 15 ? And(Add("wood", 2), Add("taroil", 1)) : roll >= 8 ? And(Add("stone", 2), Add("wood", 1)) : Add("stone", 2);
            if (L == 1)
            {
                if (roll >= 15) return ores.Count > 0 ? And(Add(Pick.One(dice, ores), 1), Add("stone", 1)) : Add("taroil", 2);
                if (roll >= 8)
                {
                    var sd = Pick.One(dice, D.Crops.Select(c => c.Key).Where(rules.Known).ToList()); S.SetSeeds(sd, S.Seeds(sd) + 2);
                    var tg = new[] { "bone", "skin" }.Where(rules.Known).ToList();
                    return And($"<b>2 {D.Crop(sd).Name} seeds</b>", tg.Count > 0 ? Add(Pick.One(dice, tg), 1) : Add("wood", 1));
                }
                return And(Add("stone", 2), Add("wood", 1));
            }
            if (L == 2)
            {
                if (roll >= 15) return ores.Count > 0 ? Add(Pick.One(dice, ores), 2) : Add("taroil", 3);
                if (roll >= 8) return Piece();
                return And(Add("stone", 2), Add("taroil", 1));
            }
            if (roll >= 15) { var p = Piece(); return And(p, ores.Count > 0 ? Add(Pick.One(dice, ores), 2) : Add("taroil", 2)); }
            if (roll >= 8) return Piece();
            return ores.Count > 0 ? Add(Pick.One(dice, ores), 1) : Add("taroil", 2);
        }

        /// <summary>salvagePiece(): a piece of a random set; the third restores it for its reward.</summary>
        string Piece()
        {
            var S = rules.S; var set = Pick.One(dice, rules.Data.SalvageSets);
            int n = S.Salvage(set.Id) + 1;
            if (n < 3) { S.SetSalvage(set.Id, n); return $"a piece of an <b>{set.Name}</b> ({n} of 3)"; }
            S.SetSalvage(set.Id, 0); var got = new List<string>();
            if (set.Coins > 0) { S.coins += set.Coins; got.Add($"<b>{set.Coins} Icosa Coins</b>"); }
            if (set.Shards > 0) { S.shards += set.Shards; got.Add($"<b>{set.Shards} Crit Shards</b>"); }
            foreach (var m in set.Mats) { S.AddM(m.Key, m.Value); got.Add($"<b>{m.Value} {rules.Data.MatName(m.Key)}</b>"); }
            return $"the last piece of an <b>{set.Name}</b>. You restore it and get {string.Join(", ", got)}";
        }

        string CacheFind()
        {
            var S = rules.S;
            if (dice.Roll(20) >= 11) { S.coins += 2; S.AddM("taroil", 1); return "<b>2 Icosa Coins</b> and <b>1 Tar Oil</b>"; }
            S.AddM("stone", 2); S.AddM("wood", 2); return "<b>2 Stone</b> and <b>2 Wood</b>";
        }
    }

    /// <summary>
    /// The Farm (castle-comet.html farm(), N8 Nov 17: Farmville-style). Tap rough ground to plow it (a D20 of 15+ turns
    /// up a Stone), tap a plowed plot to plant, tap a growing plot to water it from the well (3 buckets a day). Rest:
    /// watered plots grow, dry ones wait. A gold plot is harvested with a D20 (+4 if it was watered every day); left 2
    /// nights it wilts, and tapping it clears it for 1 seed back. Level 1 has 4 plots; level 2 clears 4 more; level 3
    /// digs the channel from the ice spring, and the plots along it water themselves.
    /// </summary>
    public sealed class FarmGame
    {
        public enum Tapped { Locked, Plowed, Cleared, Planted, OutOfSeed, Growing, NoBuckets, Watered, Harvested }

        readonly CastleRules rules; readonly IDice dice; readonly bool fauxWarm;
        /// <summary>For each plot, whether it sits by the stream.</summary>
        public readonly List<bool> Stream;
        /// <summary>For each plot, the Farm level that opens it.</summary>
        public readonly List<int> OpensAt;
        public readonly int Level;
        /// <summary>The next upgrade, or null at the top level.</summary>
        public readonly UpgradeInfo Up;
        /// <summary>The seed you plant with (the first one you own, until you pick another).</summary>
        public string Seed { get; private set; }
        public string Message { get; private set; }
        public GameResult Result { get; private set; }

        public FarmGame(CastleRules rules, IDice dice, bool fauxWarm)
        {
            this.rules = rules; this.dice = dice; this.fauxWarm = fauxWarm;
            var cells = rules.Data.FarmCells.Select((c, i) => (c, lv: rules.Data.FarmCellLevels[i])).Where(x => x.c != "water").ToList();
            Stream = cells.Select(x => x.c == "stream").ToList();
            OpensAt = cells.Select(x => x.lv).ToList();
            var S = rules.S;
            // plots from before the Farmville-style farm: give back the seeds and start over on rough ground
            if (S.plots.Count > Stream.Count || S.plots.Select((p, i) => p == null || (!p.Empty && !p.plowed) || p.stream != Stream[i]).Any(bad => bad))
            {
                foreach (var p in S.plots) if (p != null && !p.Empty) S.SetSeeds(p.crop, S.Seeds(p.crop) + 1);
                S.plots.Clear();
            }
            while (S.plots.Count < Stream.Count) S.plots.Add(Plot.Rough(Stream[S.plots.Count]));
            Level = S.Level("farm");
            Up = rules.Data.FarmUpgrades.FirstOrDefault(u => u.Level == Level + 1);
            Seed = FirstSeed();
        }

        string FirstSeed() => rules.Data.Crops.Select(c => c.Key).FirstOrDefault(k => rules.S.Seeds(k) > 0);
        public List<string> OwnedSeeds() => rules.Data.Crops.Select(c => c.Key).Where(k => rules.S.Seeds(k) > 0).ToList();
        public void PickSeed(string k) => Seed = k;
        public bool Open(int i) => OpensAt[i] <= Level;

        /// <summary>farmSub: the little line under a plot.</summary>
        public string Sub(int i)
        {
            var p = rules.S.plots[i];
            if (!Open(i)) return Stream[i] ? "creek bank" : "wild";
            return !p.plowed ? "rough" : p.Empty ? "plowed" : p.wilted ? "wilted" : p.ready ? (p.age > 0 ? "wilting!" : "harvest") : (p.watered || p.stream) ? "growing" : "thirsty";
        }

        public Tapped Tap(int i)
        {
            var S = rules.S; var p = S.plots[i];
            Message = null; Result = null;
            if (!Open(i)) return Tapped.Locked;
            if (!p.plowed)
            {
                p.plowed = true; bool stone = dice.Roll(20) >= 15; if (stone) S.AddM("stone", 1);
                Message = $"You plow the plot{(stone ? " and dig out <b>1 Stone</b>" : "")}. Ready for a seed.";
                return Tapped.Plowed;
            }
            if (p.wilted)
            {
                var k = p.crop; S.plots[i] = Plot.Rough(p.stream); S.SetSeeds(k, S.Seeds(k) + 1);
                Message = $"You clear the wilted {rules.Data.Crop(k).Name} and save <b>1 seed</b>. Plow the plot again to plant.";
                return Tapped.Cleared;
            }
            if (p.Empty)
            {
                if (Seed == null || S.Seeds(Seed) == 0) { Message = "You're out of that seed. The Scrap Yard's old supply crates sometimes have more."; return Tapped.OutOfSeed; }
                S.SetSeeds(Seed, S.Seeds(Seed) - 1);
                p.crop = Seed; p.nights = 0; p.dry = 0; p.watered = false; p.ready = false; p.age = 0;
                if (S.Seeds(Seed) == 0) Seed = FirstSeed();
                return Tapped.Planted;
            }
            if (p.ready) { Harvest(i); return Tapped.Harvested; }
            var name = rules.Data.Crop(p.crop).Name;
            if (p.stream || p.watered) { Message = $"The {name} is growing. Rest a night to help it along."; return Tapped.Growing; }
            if (S.buckets < 1) { Message = "No buckets left today. Rest a night and the well refills."; return Tapped.NoBuckets; }
            S.buckets--; p.watered = true;
            return Tapped.Watered;
        }

        /// <summary>Quick crops (1 night) give about 2, slow ones (2 or 3 nights) about 4 or 6. Watered every day: +4 on the roll.</summary>
        void Harvest(int i)
        {
            var S = rules.S; var p = S.plots[i]; var crop = rules.Data.Crop(p.crop);
            int baseN = crop.Nights * 2; bool fed = p.dry == 0;
            int bonus = (fed ? 4 : 0) + (fauxWarm ? 2 : 0), roll = dice.Roll(20), total = roll + bonus;
            var lead = $"Harvest roll: D20{(bonus > 0 ? $" + {bonus}" : "")}{(fed ? " (watered every day)" : $" ({p.dry} dry {(p.dry == 1 ? "day" : "days")})")}...";
            int n = roll == 1 ? baseN / 2 : baseN + (total >= 20 ? 2 : total >= 15 ? 1 : total < 8 ? -1 : 0);
            int back = total >= 10 ? (crop.Nights >= 2 && total >= 18 ? 2 : 1) : 0;
            S.SetCrop(p.crop, S.Crop(p.crop) + n); S.coins += 1; S.SetSeeds(p.crop, S.Seeds(p.crop) + back); S.plots[i] = Plot.Rough(p.stream);
            var text = (roll == 1 ? $"A natural 1. A plague gremlin nibbled half the crop. You still pick <b>{n} {crop.Name}</b>."
                : $"You rolled {roll}{(bonus > 0 ? $", total {total}" : "")}. You pick <b>{n} {crop.Name}</b>{(back > 0 ? $" and save <b>{back} {(back == 1 ? "seed" : "seeds")}</b>" : "")}.{(roll == 20 ? " A natural 20, a golden harvest!" : "")}")
                + " The plot needs plowing again.";
            Result = new GameResult { Lead = lead, Text = text, Roll = roll, Total = total };
        }

        /// <summary>The upgrade button: "Farm level 2: Clear 4 more plots of land (4 Wood, 4 Stone)".</summary>
        public string UpgradeLabel => Up == null ? null : $"Farm level {Up.Level}: {Up.Text} ({string.Join(", ", Up.Cost.Select(c => $"{c.Value} {rules.Data.MatName(c.Key)}"))})";

        /// <summary>Buy the next Farm level. Make a new FarmGame afterwards (the prototype redraws the farm).</summary>
        public bool Upgrade()
        {
            var S = rules.S; Message = null; Result = null;
            if (Up == null) return false;
            if (Up.Needs == "farluck" && !S.farluckDone) { Message = "Cecil of Farluck Farm knows how to bring water to a field. Help him first, and he'll show you."; return false; }
            if (!rules.CanAfford(Up.Cost)) { Message = $"You need {string.Join(", ", Up.Cost.Select(c => $"{c.Value} {rules.Data.MatName(c.Key)}"))}. Salvage in the Scrap Yard for more."; return false; }
            foreach (var c in Up.Cost) S.AddM(c.Key, -c.Value);
            S.SetLevel("farm", Up.Level);
            Message = Up.Level == 3 ? "Shnee and Faux dig the channel, and cold spring water runs past the top row. Those plots water themselves now."
                : "You clear the weeds and stones from 4 more plots. Plow them to plant.";
            return true;
        }
    }

    /// <summary>
    /// The Kitchen (castle-comet.html cook()). A recipe cooks at its Kitchen level (COOK_LEVELS):
    /// level 1 is one pot for COOK_SECONDS (30): hold the bellows to keep the marker in the green band (it drifts), and stir
    /// when Bruxanna calls. Level 2 adds Chop (tap as each ingredient slides under the knife, 40% to 60% across) before, and
    /// Season (repeat Bruxanna's spices in order) after, and the band narrows over the last third. Level 3 simmers two pots
    /// at once for 45 seconds. Then a D20 taste check plus how well you did; harder dishes need a higher total. Step it with
    /// the time in milliseconds (the prototype's requestAnimationFrame time); tap before stepping, as the page does.
    /// </summary>
    public sealed class CookGame
    {
        public const string Chopping = "chop", Simmering = "simmer", Seasoning = "season";
        readonly CastleRules rules; readonly IDice dice;
        public readonly RecipeInfo Recipe;
        public readonly CookLevel Lv;
        /// <summary>How long the simmer lasts, in seconds.</summary>
        public readonly double Seconds;
        public string Stage { get; private set; }
        public double Heat { get; private set; } = 20;
        public double Heat2 { get; private set; } = 20;
        public double ZoneCenter { get; private set; } = 50;
        public double ZoneCenter2 { get; private set; } = 45;
        /// <summary>The green band's width in percent (22, narrowing to 14 at level 2 and up).</summary>
        public double ZoneWidth { get; private set; } = 22;
        int zDir = 1, zDir2 = -1;
        public int InZone { get; private set; }
        public int InZone2 { get; private set; }
        public int Ticks { get; private set; }
        public int Stirs { get; private set; }
        public int StirMiss { get; private set; }
        public bool CueOn { get; private set; }
        /// <summary>What Bruxanna just said: "Stir!", "Nice stir!", "Missed the stir." or nothing.</summary>
        public string Cue { get; private set; } = "";
        public bool Holding { get; set; }
        public bool Holding2 { get; set; }
        public int ChopHits { get; private set; }
        public int ChopMiss { get; private set; }
        /// <summary>The ingredient under way (0 to Chop-1) and how far across the board it is (0 to 100).</summary>
        public int ChopIndex { get; private set; }
        public double ChopX { get; private set; }
        readonly HashSet<int> chopped = new HashSet<int>();
        public bool Chopped(int k) => chopped.Contains(k);
        /// <summary>The spices Bruxanna calls, and how many you've repeated so far.</summary>
        public List<string> Seq { get; private set; } = new List<string>();
        public int Got { get; private set; }
        bool seasonWrong, seasonDone;
        public bool Done { get; private set; }
        public GameResult Result { get; private set; }
        public string Quality { get; private set; }
        public double SecondsLeft { get; private set; }
        public int Pct => Ticks == 0 ? 0 : Pick.Round((double)(InZone + InZone2) / (Lv.Pots * Ticks) * 100);
        double cueAt, endAt, nextCue, last, stageAt;

        /// <summary>Starts cooking at time now (ms): the ingredients go in the pot.</summary>
        public CookGame(CastleRules rules, IDice dice, RecipeInfo recipe, double now)
        {
            this.rules = rules; this.dice = dice; Recipe = recipe;
            Lv = rules.Data.CookLevels.Count >= recipe.Level ? rules.Data.CookLevels[recipe.Level - 1] : new CookLevel { Simmer = rules.Data.CookSeconds };
            Seconds = Lv.Simmer; SecondsLeft = Seconds;
            foreach (var n in recipe.Needs) rules.S.SetCrop(n.Key, rules.S.Crop(n.Key) - n.Value);
            last = now;
            Begin(Lv.Chop > 0 ? Chopping : Simmering, now);
        }

        void Begin(string stage, double t)
        {
            Stage = stage; stageAt = t;
            if (stage == Simmering) { endAt = t + Seconds * 1000; nextCue = t + 2500; }
            if (stage == Seasoning) { Seq = Enumerable.Range(0, Lv.Season).Select(_ => Pick.One(dice, rules.Data.Spices)).ToList(); Got = 0; }
        }

        void After(string stage, double t)
        {
            if (stage == Chopping) Begin(Simmering, t);
            else if (stage == Simmering && Lv.Season > 0) Begin(Seasoning, t);
        }

        /// <summary>True while the spices are being called (taps don't count yet).</summary>
        public bool CallingSpices(double now) => Stage == Seasoning && now - stageAt < rules.Data.SpiceShowMs;

        /// <summary>Tap Stir: counts only while Bruxanna is calling for it.</summary>
        public void Stir(double now)
        {
            if (Done || !CueOn) return;
            Stirs++; CueOn = false; Cue = "Nice stir!";
            nextCue = now + 1800 + dice.Next() * 1800;
        }

        /// <summary>Tap Chop: a hit if the ingredient is under the knife (40% to 60% across) and not chopped yet.</summary>
        public void Chop(double now)
        {
            if (Done || Stage != Chopping) return;
            double e = now - stageAt, x = e % rules.Data.ChopMs / rules.Data.ChopMs * 100; int k = (int)Math.Floor(e / rules.Data.ChopMs);
            if (k < Lv.Chop && !chopped.Contains(k) && x >= 40 && x <= 60) { chopped.Add(k); ChopHits++; } else ChopMiss++;
        }

        /// <summary>Tap a spice (its index in the spice rack). A wrong one ends the seasoning.</summary>
        public void Spice(int i, double now)
        {
            if (Done || Stage != Seasoning || seasonDone || now - stageAt < rules.Data.SpiceShowMs) return;
            if (rules.Data.Spices[i] == Seq[Got]) { Got++; if (Got == Seq.Count) seasonDone = true; }
            else { seasonWrong = true; seasonDone = true; }
        }

        /// <summary>One frame at time t (ms). True when the dish is done (then Result is set).</summary>
        public bool Step(double t)
        {
            if (Done) return true;
            double dt = Math.Min(40, t - last) / 1000; last = t;
            if (Stage == Chopping)
            {
                double e = t - stageAt; int k = (int)Math.Floor(e / rules.Data.ChopMs);
                if (k >= Lv.Chop) After(Chopping, t);
                else { ChopIndex = k; ChopX = e % rules.Data.ChopMs / rules.Data.ChopMs * 100; }
            }
            else if (Stage == Simmering)
            {
                double frac = (t - stageAt) / (Seconds * 1000);
                ZoneWidth = Lv.Narrow && frac > 2.0 / 3 ? 22 - 24 * (frac - 2.0 / 3) : 22;
                Heat += (Holding ? 55 : -38) * dt; Heat = Math.Max(0, Math.Min(100, Heat));
                ZoneCenter += zDir * 7 * dt; if (ZoneCenter > 70) zDir = -1; if (ZoneCenter < 32) zDir = 1;
                if (Lv.Pots == 2)
                {
                    Heat2 += (Holding2 ? 55 : -38) * dt; Heat2 = Math.Max(0, Math.Min(100, Heat2));
                    ZoneCenter2 += zDir2 * 6 * dt; if (ZoneCenter2 > 70) zDir2 = -1; if (ZoneCenter2 < 32) zDir2 = 1;
                }
                Ticks++; if (Math.Abs(Heat - ZoneCenter) <= ZoneWidth / 2) InZone++; if (Lv.Pots == 2 && Math.Abs(Heat2 - ZoneCenter2) <= ZoneWidth / 2) InZone2++;
                if (!CueOn && t > nextCue) { CueOn = true; cueAt = t; Cue = "Stir!"; }
                if (CueOn && t - cueAt > 1300) { CueOn = false; StirMiss++; Cue = "Missed the stir."; nextCue = t + 1800 + dice.Next() * 1800; }
                SecondsLeft = Math.Max(0, endAt - t) / 1000;
                if (endAt - t <= 0)
                {
                    if (Lv.Season == 0) { Finish(); return true; }
                    After(Simmering, t);
                }
            }
            else if (Stage == Seasoning)
            {
                if (seasonDone || t - stageAt > rules.Data.SpiceShowMs + rules.Data.SpiceWaitMs) { Finish(); return true; }
            }
            return false;
        }

        void Finish()
        {
            Done = true; Cue = ""; CueOn = false;
            var S = rules.S; int h = Lv.Harder;
            int pct = Pct;
            int bonus = Pick.Round(pct / 10.0) + Pick.Round((Stirs * 2 - StirMiss) * 15 / Seconds)
                + (Lv.Chop > 0 ? ChopHits / 2 - Math.Min(3, ChopMiss) : 0) + (Lv.Season > 0 ? Got - (seasonWrong ? 1 : 0) : 0);
            int roll = dice.Roll(20), total = roll + bonus;
            var lead = $"Taste check: D20 + {bonus} ({pct}% in the green, {Stirs} stirs{(StirMiss > 0 ? $", {StirMiss} missed" : "")}" +
                $"{(Lv.Chop > 0 ? $", {ChopHits} of {Lv.Chop} chopped" : "")}{(Lv.Season > 0 ? $", {Got} of {Lv.Season} spices" : "")})...";
            var q = roll == 20 ? "Legendary" : roll == 1 || total < 8 + h ? "Burnt" : total >= 22 + h ? "Delicious" : total >= 15 + h ? "Tasty" : "Plain";
            Quality = q;
            var msg = $"You rolled {roll}, total {total}{(h > 0 ? $" (a level {Recipe.Level} dish needs {15 + h} for Tasty)" : "")}. ";
            if (q == "Burnt") msg += $"The {Recipe.Name} is burnt. Bruxanna eats it anyway. \"Still better than paste!\"";
            else
            {
                S.dishes.Add($"{q} {Recipe.Name}");
                S.coins += q == "Plain" ? 1 : q == "Tasty" ? 2 : q == "Delicious" ? 3 : 5;
                msg += $"You made a <b>{q} {Recipe.Name}</b> ({Recipe.Effect}{(q == "Delicious" || q == "Legendary" ? ", plus a little extra" : "")}). It is in your Barracks chest.";
                if (!S.firstMeal) { S.firstMeal = true; msg += " Bruxanna takes one bite and has to sit down. \"FLAVOR!\""; }
            }
            Result = new GameResult { Lead = lead, Text = msg, Roll = roll, Total = total };
        }
    }
}
