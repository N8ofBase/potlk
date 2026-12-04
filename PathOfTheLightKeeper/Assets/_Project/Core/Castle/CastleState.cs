using System;
using System.Collections.Generic;
using System.Linq;

namespace LightKeeper.Core.Castle
{
    /// <summary>A key and a count (JsonUtility can't save dictionaries).</summary>
    [Serializable] public sealed class Count { public string k; public int n; }
    [Serializable] public sealed class Pair { public string k, v; }

    /// <summary>A farm plot. An empty plot has no crop.</summary>
    [Serializable]
    public sealed class Plot
    {
        // newPlot(): rough ground until plowed; a crop grows a night when watered (or by the stream), waits when dry,
        // and wilts 2 nights after it's ready.
        public bool plowed; public string crop; public int nights, dry, age; public bool watered, stream, ready, wilted;
        public bool Empty => string.IsNullOrEmpty(crop);
        public static Plot Rough(bool stream) => new Plot { stream = stream };
    }

    /// <summary>An Item slot in your loadout: a stack of up to 3 dishes.</summary>
    /// <summary>What your gear does in a fight: the weapon's name and reach, + damage, + Defense (saved for the fights to read).</summary>
    [Serializable] public sealed class FightGear { public string weapon; public int range, dmg, def; }

    [Serializable] public sealed class ReadySlot { public string name; public int n; public bool Empty => string.IsNullOrEmpty(name) || n <= 0; }

    /// <summary>
    /// The castle part of the prototype's save (S in castle-comet.html): the day, what you've found, grown, cooked
    /// and built. Saved inside GameSave.
    /// </summary>
    [Serializable]
    public sealed class CastleState
    {
        public int day = 1, tier, shards, coins, buckets = 3, tavernDay;
        public List<Count> mats = new List<Count>(), seeds = new List<Count>(), crops = new List<Count>();
        public List<string> dishes = new List<string>(), built = new List<string>(), recipes = new List<string>();
        public List<Plot> plots = new List<Plot>();
        /// <summary>Open plot → the section built on it.</summary>
        public List<Pair> sections = new List<Pair>();
        public List<ReadySlot> ready = new List<ReadySlot> { new ReadySlot(), new ReadySlot() };
        /// <summary>Room levels (S.levels): a room not listed is level 1.</summary>
        public List<Count> levels = new List<Count>();
        /// <summary>Salvage set pieces found so far (S.salvage): set id → pieces (0 to 2).</summary>
        public List<Count> salvage = new List<Count>();
        /// <summary>Return Shards in hand (Wexler gives one before your first trip), and hearths you can land at ("farluck-hearth").</summary>
        public int returnShards;
        public List<string> anchors = new List<string>();
        public bool farluckDone, trained, trainWon, firstMeal, started;
        /// <summary>Farluck Farm's quest is finished (steps 4 to 11), and the Creek Caves (mission 2) are done: Treywind wakes and the Training Ground opens.</summary>
        public bool farluckQuestDone, caveDone;
        /// <summary>The day of your last dig and last cook (one of each a day), and the day Farluck's story ended (the Creek Caves open 3 days later). N8, Nov 25.</summary>
        public int dugDay, cookedDay, questDoneDay;
        /// <summary>Digs done on dugDay (three a day, N8 Dec 3).</summary>
        public int dugCount;
        /// <summary>Farluck's story flags between trips (S.farluckFlags), and the farm's story things that wait there (buckets, herbs, the salve).</summary>
        public List<Count> farluckFlags = new List<Count>(), farluckKept = new List<Count>();
        /// <summary>Your Keeper's level from the story: 2 after Rotfang, 3 after the Creek Caves.</summary>
        public int level = 1;

        /// <summary>An old save keeps the Training Ground only after the Creek Caves (N8, Nov 18).</summary>
        /// <summary>Puts an older save right: the Training Ground waits for the Creek Caves, and the Scrap Yard for Farluck (N8, Nov 25).</summary>
        public void Tidy() { if (!caveDone) built.Remove("training"); if (!farluckDone) built.Remove("scrap"); else if (!built.Contains("scrap")) built.Add("scrap"); }

        static int Get(List<Count> l, string k) { foreach (var c in l) if (c.k == k) return c.n; return 0; }
        static void Set(List<Count> l, string k, int n) { foreach (var c in l) if (c.k == k) { c.n = n; return; } l.Add(new Count { k = k, n = n }); }

        public int M(string k) => Get(mats, k);
        public void AddM(string k, int n) => Set(mats, k, M(k) + n);
        public int Seeds(string k) => Get(seeds, k);
        public void SetSeeds(string k, int n) => Set(seeds, k, n);
        public int Crop(string k) => Get(crops, k);
        public void SetCrop(string k, int n) => Set(crops, k, n);
        public bool IsBuilt(string id) => built.Contains(id);
        /// <summary>lvl(id): a room's level, 1 until upgraded.</summary>
        public int Level(string id) => Math.Max(1, Get(levels, id));
        public void SetLevel(string id, int n) => Set(levels, id, n);
        public int Salvage(string id) => Get(salvage, id);
        public void SetSalvage(string id, int n) => Set(salvage, id, n);
        public string SectionOn(string plot) => sections.FirstOrDefault(p => p.k == plot)?.v;

        /// <summary>A new castle: the prototype's START (Barracks and Scrap Yard built, 3 buckets, day 1). The Training Ground opens after the Creek Caves.</summary>
        public static CastleState New(CastleData d) => new CastleState { built = d.StartBuilt.ToList(), started = true };
    }

    /// <summary>
    /// The castle's rules from castle-comet.html, over a CastleState: which plots can be built, building, resting a
    /// night, discovering a region, what to do next, the Forge, the Kitchen's recipes, the loadout.
    /// </summary>
    public sealed class CastleRules
    {
        public readonly CastleData Data;
        public readonly CastleState S;
        public CastleRules(CastleData data, CastleState state) { Data = data; S = state; }

        public bool Known(string k) => Data.TierOf(k).Tier <= S.tier;

        /// <summary>room(id): a room, or for an open plot with a section on it, that section in the plot's place.</summary>
        public RoomInfo Room(string id)
        {
            var r = Data.RoomInfo(id);
            if (r == null || !r.Section) return r;
            var k = S.SectionOn(id); if (k == null) return r;
            var s = Data.Section(k);
            return new RoomInfo { Id = id, Name = s.Name, Who = s.Who, Talk = s.Talk, Text = s.Text, Section = true, Cost = s.Cost };
        }

        public const string Built = "built", Buildable = "buildable", Open = "open";
        /// <summary>plotState: built, buildable (it has a cost and what it needs is up; open plots once the Kitchen is), or open.</summary>
        public string PlotState(RoomInfo r)
        {
            if (S.IsBuilt(r.Id)) return Built;
            if (r.Section) return S.IsBuilt("kitchen") ? Buildable : Open;
            if (r.HasCost && (r.Needs == null || S.IsBuilt(r.Needs))) return Buildable;
            return Open;
        }
        public string PlotState(string id) => PlotState(Room(id));

        public bool CanAfford(IEnumerable<KeyValuePair<string, int>> cost) => cost.All(c => S.M(c.Key) >= c.Value);

        /// <summary>Opens the doors: pays the cost and the room forms.</summary>
        public bool Build(string id)
        {
            var r = Room(id);
            if (r == null || PlotState(r) != Buildable || r.Section || !CanAfford(r.Cost)) return false;
            foreach (var c in r.Cost) S.AddM(c.Key, -c.Value);
            S.built.Add(id);
            return true;
        }

        /// <summary>The sections not built yet, for an open plot.</summary>
        public List<SectionInfo> SectionsLeft() { var taken = S.sections.Select(p => p.v).ToList(); return Data.Sections.Where(s => !taken.Contains(s.Key)).ToList(); }

        public bool BuildSection(string plot, string key)
        {
            var r = Data.RoomInfo(plot); var s = Data.Section(key);
            if (r == null || !r.Section || s == null || S.IsBuilt(plot) || !S.IsBuilt("kitchen") || !SectionsLeft().Contains(s) || !CanAfford(s.Cost)) return false;
            foreach (var c in s.Cost) S.AddM(c.Key, -c.Value);
            S.sections.Add(new Pair { k = plot, v = key }); S.built.Add(plot);
            return true;
        }

        /// <summary>
        /// rest(): the day turns and the buckets refill. A watered plot (or one by the stream) grows a night; a dry one
        /// waits; a ready crop left 2 nights wilts. Returns how many plots became ready; Wilted says how many wilted.
        /// </summary>
        public int Rest() => Rest(out _);
        public int Rest(out int wilted)
        {
            S.day++; S.buckets = 3;
            int grown = 0; wilted = 0;
            foreach (var p in S.plots)
            {
                if (p == null || p.Empty || p.wilted) continue;
                if (p.ready) { p.age++; if (p.age >= 2) { p.wilted = true; wilted++; } }
                else if (p.watered || p.stream) { p.nights++; if (p.nights >= Data.Crop(p.crop).Nights) { p.ready = true; grown++; } }
                else p.dry++;
                p.watered = false;
            }
            return grown;
        }

        // ---------------------------------------------------------------- days (N8, Nov 25): sleep opens after Farluck's story, one
        // night at a time; a day allows three digs (N8, Dec 3) and one cooking session (and the farm's buckets); missions are 3 days apart
        public const int DaysBetweenMissions = 3, DigsPerDay = 3;
        public bool CanRest => S.farluckQuestDone;
        /// <summary>Digs left today (an older save that dug today with no count has used one).</summary>
        public int DigsLeft => S.dugDay == S.day ? Math.Max(0, DigsPerDay - Math.Max(1, S.dugCount)) : DigsPerDay;
        /// <summary>All of today's digs are done.</summary>
        public bool DugToday => DigsLeft == 0;
        public bool CookedToday => S.cookedDay == S.day;
        public void MarkDug() { if (S.dugDay != S.day) { S.dugDay = S.day; S.dugCount = 0; } S.dugCount++; }
        public void MarkCooked() => S.cookedDay = S.day;
        /// <summary>Days of castle work left before the Creek Caves open (0 once they're open).</summary>
        public int DaysUntilCaves => Math.Max(0, S.questDoneDay + DaysBetweenMissions - S.day);
        public bool CavesOpen => S.farluckQuestDone && DaysUntilCaves == 0;
        public string NotToday(string what) => (what == "dug" ? $"That's all {DigsPerDay} digs for today. " : $"You've {what} today. ") + (CanRest ? "Rest a night in the Barracks to " + (what == "dug" ? "dig" : "cook") + " again." : "You can rest once Cecil's story at Farluck Farm is done.");

        public static string RestMessage(int day, int grown, int wilted = 0) =>
            $"You rest a night and wake on day {day}.{(grown > 0 ? $" {grown} {(grown == 1 ? "plot is" : "plots are")} ready to harvest." : "")}" +
            (wilted > 0 ? $" {wilted} {(wilted == 1 ? "plot has" : "plots have")} wilted." : "");

        /// <summary>UPGRADE_NEEDS: what a room upgrade waits for (Farluck Farm done, or a region of Talus found).</summary>
        public bool NeedsMet(string needs) => needs == "farluck" ? S.farluckDone : needs == "tier2" ? S.tier >= 2 : needs == "tier3" || needs == "book" ? S.tier >= 3 : true;
        public static string LockedText(string needs) => needs == "farluck" ? "Cecil of Farluck Farm knows how to bring water to a field. Help him first, and he'll show you."
            : needs == "tier2" ? "The fallen halls are locked tight. The old vault keys are somewhere in Hinon." : needs == "tier3" ? "The vault doors need a key from Umatu."
            : needs == "book" ? "Bruxanna wants the old recipe book from Umatu before she lights a second hearth." : "";
        public string CostList(IEnumerable<KeyValuePair<string, int>> cost) => string.Join(", ", cost.Select(c => $"{c.Value} {Data.MatName(c.Key)}"));

        /// <summary>The Scrap Yard's next level, or null at the top.</summary>
        public UpgradeInfo NextScrapUp => Data.ScrapUpgrades.FirstOrDefault(u => u.Level == S.Level("scrap") + 1);
        public string ScrapUpLabel => NextScrapUp is UpgradeInfo up ? $"Scrap Yard level {up.Level}: {up.Text} ({CostList(up.Cost)})" : null;

        /// <summary>The upgrade button on the dig screen (wireScrapUp). Start a new dig afterwards, as the prototype does.</summary>
        public bool UpgradeScrap(out string message)
        {
            var up = NextScrapUp; message = null;
            if (up == null) return false;
            if (up.Needs != null && !NeedsMet(up.Needs)) { message = LockedText(up.Needs); return false; }
            if (!CanAfford(up.Cost)) { message = $"You need {CostList(up.Cost)}. Salvage a little more first."; return false; }
            foreach (var c in up.Cost) S.AddM(c.Key, -c.Value);
            S.SetLevel("scrap", up.Level);
            message = $"Shnee grins. \"Scrap Yard level {up.Level}! Each dig goes deeper now.\"";
            return true;
        }

        /// <summary>The Kitchen's next level, or null at the top.</summary>
        public UpgradeInfo NextKitchenUp => Data.KitchenUpgrades.FirstOrDefault(u => u.Level == S.Level("kitchen") + 1);
        public string KitchenUpLabel => NextKitchenUp is UpgradeInfo up ? $"Kitchen level {up.Level}: {up.Text} ({CostList(up.Cost)})" : null;

        /// <summary>The Kitchen's upgrade button (kitchen()).</summary>
        public bool UpgradeKitchen(out string message)
        {
            var up = NextKitchenUp; message = null;
            if (up == null) return false;
            if (up.Needs != null && !NeedsMet(up.Needs)) { message = LockedText(up.Needs); return false; }
            if (!CanAfford(up.Cost)) { message = $"You need {CostList(up.Cost)}. Salvage a little more first."; return false; }
            foreach (var c in up.Cost) S.AddM(c.Key, -c.Value);
            S.SetLevel("kitchen", up.Level);
            message = $"Bruxanna claps. \"Kitchen level {up.Level}! Now we can cook properly.\"";
            return true;
        }

        /// <summary>discover(t): a new region of Talus, with two of each new thing to start (seeds for crops).</summary>
        public void Discover(int t)
        {
            var info = Data.Tiers[t]; S.tier = Math.Max(S.tier, t);
            foreach (var k in info.Items) { if (Data.IsCrop(k)) S.SetSeeds(k, S.Seeds(k) + 2); else S.AddM(k, 2); }
        }

        /// <summary>What the castle says while there is no mission yet (N8, Dec 2): never the next mission's name or when it comes.</summary>
        public static readonly string[] NoMissionLines =
        {
            "No mission yet. Keep working on the castle.",
            "Wexler's crystals are still being calibrated.",
            "The crystals are quiet today. Keep building.",
            "No call from Talus yet. The castle could use you.",
            "Wexler is still listening for trouble below.",
            "Bruxanna says: no mission today. Mind the castle.",
            "The beam is cooling down. Keep working on the castle.",
            "Talus is quiet for now. Build while you can.",
            "Wexler is polishing his crystals. No mission yet.",
            "The Icosa Crystals hum, but no call has come.",
        };
        /// <summary>The morning the Creek Caves open, and the first time the castle names them (N8, Dec 2).</summary>
        public const string CavesOpenNews = "New quest: the Creek Caves! Wexler's crystals picked something up: the creek bed above Farluck Farm is clear. Find out what blocks the creek, and what happened to Treywind.";
        /// <summary>Today's waiting line: picked at random for each day, the same all day.</summary>
        public static string NoMission(int day) => NoMissionLines[new Random(day * 7919 + 17).Next(NoMissionLines.Length)];

        /// <summary>nextStep(): the one-line nudge in the castle's side panel.</summary>
        public string NextStep(bool onTrip = false, bool learnedLevel3 = false, bool armed = true)
        {
            if (!S.farluckDone) return onTrip ? "Finish your trip to Farluck Farm: head back down from the Courtyard." : !armed ? "Open your chest in the Barracks and put on your gear." : "Farluck Farm needs help. Talk to Wexler in the Courtyard.";
            // N8, Nov 25: Cecil's story first (no sleep until it's done), then 3 days of castle work before the Creek Caves; the
            // castle never says what the next mission is or when it comes, only one of the waiting lines, a new one each day (N8, Dec 2)
            if (!S.farluckQuestDone) return onTrip ? "Finish your trip to Farluck Farm: head back down from the Courtyard." : "Cecil still needs help. Go back down to Farluck Farm from the Courtyard.";
            string wait = !S.caveDone && DaysUntilCaves > 0 ? NoMission(S.day) + " " : "";
            if (!S.IsBuilt("farm")) return wait + (CanAfford(Room("farm").Cost) ? "You have enough to build the Farm. Walk to its plot and open the doors." : "Salvage in the Scrap Yard with Shnee, then build the Farm (4 Stone, 2 Wood).");
            if (!S.IsBuilt("kitchen")) return wait + (CanAfford(Room("kitchen").Cost) ? "Build the Kitchen next to the Farm." : "Keep salvaging and farming, then build the Kitchen (3 Stone, 3 Wood, 1 Tar Oil).");
            if (!S.caveDone) return wait != "" ? wait + "Dig, farm and cook, then rest in the Barracks to pass a night."
                : "The creek is still dry. Go back down to Farluck Farm and follow the creek bed up to the caves.";
            if (S.caveDone && !learnedLevel3) return "Treywind is awake! Find them at the Training Ground to learn your level 3 ability.";
            return "Choose which sections to build on the open plots. Cook Cecil's Char Bean Soup in the Kitchen" + (S.caveDone ? ", and practice with Treywind any time." : ".");
        }

        /// <summary>The plans on the Barracks table: each corridor's status (secState and the CORRIDORS lambdas).</summary>
        public string CorridorStatus(CorridorInfo c)
        {
            string Sec(string k) => S.sections.Any(p => p.v == k) ? "Built" : S.IsBuilt("kitchen") ? "You choose" : "After the Kitchen";
            switch (c.Name)
            {
                case "Teleportation Station": case "Barracks": case "Scrap Yard": return "Built";
                case "Barracks Boutique": return Sec("boutique");
                case "Farm": return S.IsBuilt("farm") ? "Built" : "Salvage first";
                case "Kitchen": return S.IsBuilt("kitchen") ? "Built" : "After the Farm";
                case "Tavern": return Sec("tavern");
                case "Forge": return Sec("forge");
                case "Training Ground": return S.IsBuilt("training") ? "Built" : "Not yet";
                case "Mystic": return Sec("mystic");
                case "Spiritual": return Sec("spiritual");
                case "Mission Map": return "With missions";
                default: return "With online play";
            }
        }

        // ---------------------------------------------------------------- the Kitchen's recipe list
        public bool RecipeLearned(RecipeInfo r) => !r.Cecil || S.recipes.Contains(r.Id);
        public bool RecipeKnown(RecipeInfo r) => r.Needs.All(n => Known(n.Key));
        public bool CanCook(RecipeInfo r) => r.Level <= S.Level("kitchen") && RecipeLearned(r) && r.Needs.All(n => S.Crop(n.Key) >= n.Value);
        /// <summary>Where a recipe's ingredients come from, for one you can't make yet.</summary>
        public string RecipeRegion(RecipeInfo r) => Data.Tiers[r.Needs.Max(n => Data.TierOf(n.Key).Tier)].Region;

        // ---------------------------------------------------------------- the Forge
        public int OreTotal => Data.Colors.Sum(c => S.M("ore" + c));
        public int CostHave(string k) => k == "ore" ? OreTotal : S.M(k);
        public string CostName(string k) => k == "ore" ? "Ore (any color)" : Data.MatName(k);
        public bool CanMake(GearInfo g) => g.Cost.All(c => CostHave(c.Key) >= c.Value);
        // Gear bonuses (N8, Nov 19): starting gear is +1 (a weapon adds +1 damage, armor +1 Defense). The Forge makes +2 and up,
        // by the best ore it melts down: 1 + its region's tier (Grerde +2, Abluza +3, Yemillow +4...). Other materials count the same way.
        public const int StarterBonus = 1;
        public static int BonusOf(List<Count> bonus, string id) { var c = bonus?.FirstOrDefault(x => x.k == id); return c != null ? c.n : StarterBonus; }

        /// <summary>The ore the Forge melts for need: the highest tier colors first, until there's enough.</summary>
        List<(string key, int n)> OrePlan(int need)
        {
            var plan = new List<(string key, int n)>();
            foreach (var col in Data.Colors.OrderByDescending(c => Data.TierOf("ore" + c).Tier))
            {
                if (need <= 0) break;
                int t = Math.Min(need, S.M("ore" + col)); if (t > 0) { plan.Add(("ore" + col, t)); need -= t; }
            }
            return plan;
        }

        /// <summary>The bonus the Forge would give g now: 1 + the highest tier it's made from (the lowest ore tier melted, for ore).</summary>
        public int ForgeBonus(GearInfo g)
        {
            int top = 0;
            foreach (var c in g.Cost)
            {
                if (c.Key == "ore") { var plan = OrePlan(c.Value); if (plan.Count > 0) top = Math.Max(top, plan.Min(p => Data.TierOf(p.key).Tier)); }
                else top = Math.Max(top, Data.TierOf(c.Key).Tier);
            }
            return Math.Max(StarterBonus + 1, top + 1);
        }

        public bool Make(GearInfo g, List<string> gear) => Make(g, gear, null);
        /// <summary>Forges g, if you don't own it yet, and records its bonus. Gear you own gets better by <see cref="Temper"/>.</summary>
        public bool Make(GearInfo g, List<string> gear, List<Count> bonus)
        {
            int b = ForgeBonus(g);
            if (!CanMake(g) || gear.Contains(g.Id)) return false;
            foreach (var c in g.Cost)
            {
                if (c.Key != "ore") { S.AddM(c.Key, -c.Value); continue; }
                foreach (var p in OrePlan(c.Value)) S.AddM(p.key, -p.n);
            }
            if (!gear.Contains(g.Id)) gear.Add(g.Id);
            if (bonus != null) { bonus.RemoveAll(x => x.k == g.Id); bonus.Add(new Count { k = g.Id, n = b }); }
            return true;
        }

        // Tempering (N8, Nov 19): Georgia works 2 Ore of one color into gear you own; its bonus becomes 1 + that ore's tier,
        // if that's higher. That's how gear without ore (the Stringbow, Staff, Sling, cloth) climbs past +2.
        public const int TemperOre = 2;
        /// <summary>The ore Georgia would temper id with (your best color with enough), or null when it wouldn't raise the bonus.</summary>
        public string TemperWith(string id, List<Count> bonus)
        {
            var c = Data.Colors.Where(x => S.M("ore" + x) >= TemperOre).OrderByDescending(x => Data.TierOf("ore" + x).Tier).FirstOrDefault();
            return c != null && 1 + Data.TierOf("ore" + c).Tier > BonusOf(bonus, id) ? "ore" + c : null;
        }
        public int TemperBonus(string ore) => 1 + Data.TierOf(ore).Tier;
        /// <summary>Tempers gear you own: spends the ore and raises its bonus. False if it can't.</summary>
        public bool Temper(string id, List<string> gear, List<Count> bonus)
        {
            var ore = gear.Contains(id) ? TemperWith(id, bonus) : null;
            if (ore == null) return false;
            S.AddM(ore, -TemperOre);
            bonus.RemoveAll(x => x.k == id); bonus.Add(new Count { k = id, n = TemperBonus(ore) });
            return true;
        }

        /// <summary>What your weapon and armor do in a fight. A weapon with its own Defense (the Sword and Shield) adds that too.</summary>
        public FightGear Fight(string weaponId, string armorId, List<Count> bonus)
        {
            var w = string.IsNullOrEmpty(weaponId) ? null : Data.Gear(weaponId);
            var a = string.IsNullOrEmpty(armorId) ? null : Data.Gear(armorId);
            return new FightGear
            {
                weapon = w != null ? $"{w.Name} +{BonusOf(bonus, w.Id)}" : null, range = w?.Range ?? 0,
                dmg = w != null ? BonusOf(bonus, w.Id) : 0, def = (a != null ? BonusOf(bonus, a.Id) : 0) + (w?.Def ?? 0),
            };
        }
        public static string GearLine(GearInfo g, Func<string, string> statName) => g.Slot == "weapon"
            ? $"{g.DiceCount}d{g.DiceSides} + {statName(g.Stat)}, range {g.Range}{(g.Def != 0 ? $", +{g.Def} Defense" : "")}"
            : $"+{g.Def} Defense{(g.Spd != 0 ? $", {(g.Spd > 0 ? "+" : "")}{g.Spd} Speed" : "")}";

        // ---------------------------------------------------------------- loadout (Item slots hold up to 3 dishes)
        public const int ReadyStack = 3;
        public int DishCount(string name) => S.dishes.Count(d => d == name);
        /// <summary>Puts a slot's dishes back in the chest.</summary>
        public void Unready(int slot) { var r = S.ready[slot]; if (!r.Empty) for (int i = 0; i < r.n; i++) S.dishes.Add(r.name); S.ready[slot] = new ReadySlot(); }
        /// <summary>Fills an Item slot from the chest (what was in it goes back first). Returns how many it took.</summary>
        public int SetReady(int slot, string name, int n)
        {
            Unready(slot);
            if (string.IsNullOrEmpty(name)) return 0;
            int take = Math.Min(Math.Min(n, ReadyStack), DishCount(name)); if (take <= 0) return 0;
            for (int i = 0; i < take; i++) S.dishes.Remove(name);
            S.ready[slot] = new ReadySlot { name = name, n = take };
            return take;
        }
        public static string ReadyText(ReadySlot r) => r == null || r.Empty ? "Empty" : $"{r.name} x{r.n}";

        /// <summary>After a knockout, Bruxanna or Wexler hands you more Nutrient Paste (N8, Dec 2): it goes into the chest, then tops up
        /// an Item slot that holds paste, or fills an empty one, so it's ready for the walk back.</summary>
        public void GivePaste(int n = 3)
        {
            for (int i = 0; i < n; i++) S.dishes.Add(Dishes.Paste);
            int slot = S.ready.FindIndex(r => !r.Empty && r.name == Dishes.Paste);
            if (slot < 0) slot = S.ready.FindIndex(r => r.Empty);
            if (slot >= 0) SetReady(slot, Dishes.Paste, ReadyStack + (S.ready[slot].Empty ? 0 : S.ready[slot].n));
        }
    }
}
