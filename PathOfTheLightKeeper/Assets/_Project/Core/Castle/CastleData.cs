using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Data;

namespace LightKeeper.Core.Castle
{
    public sealed class CropInfo { public string Key, Name; public int Nights; }
    public sealed class TierInfo { public int Tier; public string Region; public List<string> Items = new List<string>(); }
    public sealed class RoomInfo
    {
        public string Id, Name, Who, Talk, Text, Game, Needs;
        /// <summary>What a not-yet-open room says when you try its door (the Training Ground before the Creek Caves).</summary>
        public string Locked;
        public bool Section;
        /// <summary>What building it takes, in the prototype's order (it shows the costs in that order).</summary>
        public List<KeyValuePair<string, int>> Cost = new List<KeyValuePair<string, int>>();
        public bool HasCost => Cost.Count > 0;
    }
    public sealed class SectionInfo { public string Key, Name, Who, Talk, Text; public List<KeyValuePair<string, int>> Cost = new List<KeyValuePair<string, int>>(); }
    public sealed class RecipeInfo { public string Id, Name, Effect; public bool Cecil; public int Level = 1; public List<KeyValuePair<string, int>> Needs = new List<KeyValuePair<string, int>>(); }
    public sealed class CorridorInfo { public string Name, Who, Text; }
    /// <summary>A room upgrade (FARM_UPGRADES): the level it reaches, its cost, what it needs first ("farluck") and what it does.</summary>
    /// <summary>A layer of the Scrap Yard dig-down (DIG_LAYERS).</summary>
    public sealed class DigLayer { public string Name; public int Cols, Rows, Stars, Boulders, Cracks; }
    /// <summary>A dig tool (DIG_TOOLS): unlocked at a Scrap Yard level.</summary>
    public sealed class DigTool { public string Id, Name, Text; public int Level; }
    /// <summary>A salvage set (SALVAGE_SETS): 3 pieces restore it for its reward.</summary>
    public sealed class SalvageSet { public string Id, Name; public int Coins, Shards; public List<KeyValuePair<string, int>> Mats = new List<KeyValuePair<string, int>>(); }
    /// <summary>What cooking is like at a Kitchen level (COOK_LEVELS): ingredients to chop, simmer seconds, pots, whether
    /// the green band narrows, spices to season with, and how much higher each quality's total is.</summary>
    public sealed class CookLevel { public int Chop, Pots = 1, Season, Harder; public double Simmer; public bool Narrow; }
    public sealed class UpgradeInfo { public int Level; public string Needs, Text; public List<KeyValuePair<string, int>> Cost = new List<KeyValuePair<string, int>>(); }
    public sealed class GearInfo
    {
        public string Id, Name, Slot, Stat; public List<string> Roles = new List<string>();
        public List<KeyValuePair<string, int>> Cost = new List<KeyValuePair<string, int>>();
        public int DiceCount, DiceSides, Range, Def, Spd;
    }

    /// <summary>
    /// The Castle Comet tables from castle-comet.html (Data/Castle/castle.json, written by tools/make_castle_data.mjs):
    /// materials, ore colors, crops, tiers, rooms, the sections you choose for the open plots, recipes, the hall, the Forge.
    /// </summary>
    public sealed class CastleData
    {
        public List<string> Colors = new List<string>();
        /// <summary>Material key → name, in the prototype's order (stone, wood, taroil, skin, bone, lyr, then ores and plasmas).</summary>
        public List<KeyValuePair<string, string>> Mats = new List<KeyValuePair<string, string>>();
        public List<CropInfo> Crops = new List<CropInfo>();
        public List<TierInfo> Tiers = new List<TierInfo>();
        public Dictionary<string, string> Perks = new Dictionary<string, string>();
        public List<RoomInfo> Rooms = new List<RoomInfo>();
        public List<SectionInfo> Sections = new List<SectionInfo>();
        public List<RecipeInfo> Recipes = new List<RecipeInfo>();
        public List<string> HallOrder = new List<string>();
        /// <summary>COOK_SECONDS: how long the Kitchen game lasts (N8: 30 for beginner dishes).</summary>
        public double CookSeconds = 30;
        public Dictionary<string, string> GameNames = new Dictionary<string, string>();
        public List<CorridorInfo> Corridors = new List<CorridorInfo>();
        public List<GearInfo> Forge = new List<GearInfo>();
        /// <summary>The farm's hexes in drawing order: water (the stream), stream (plots that water themselves), dry.</summary>
        public List<string> FarmCells = new List<string>();
        /// <summary>The Farm level each cell opens at (water and stream cells at 3).</summary>
        public List<int> FarmCellLevels = new List<int>();
        public List<UpgradeInfo> FarmUpgrades = new List<UpgradeInfo>();
        public List<UpgradeInfo> ScrapUpgrades = new List<UpgradeInfo>();
        public List<UpgradeInfo> KitchenUpgrades = new List<UpgradeInfo>();
        /// <summary>COOK_LEVELS for Kitchen levels 1, 2 and 3.</summary>
        public List<CookLevel> CookLevels = new List<CookLevel>();
        public List<string> Spices = new List<string>();
        public double ChopMs = 1500, SpiceShowMs = 3000, SpiceWaitMs = 12000;
        /// <summary>DIG_POOL: digs for a dig-down run, by Scrap Yard level.</summary>
        public List<int> DigPool = new List<int>();
        public List<DigLayer> DigLayers = new List<DigLayer>();
        public List<DigTool> DigTools = new List<DigTool>();
        public List<SalvageSet> SalvageSets = new List<SalvageSet>();
        /// <summary>Where each farm hex sits in the prototype's drawing (FARM_LAYOUT), and the drawing's size.</summary>
        public List<float> FarmX = new List<float>(), FarmY = new List<float>();
        public float FarmSize = 38, FarmW, FarmH;
        public List<string> StartBuilt = new List<string>();

        Dictionary<string, string> matNames;
        Dictionary<string, CropInfo> crops;

        public string MatName(string k) => (matNames ??= Mats.ToDictionary(m => m.Key, m => m.Value)).TryGetValue(k, out var n) ? n : null;
        public CropInfo Crop(string k) => (crops ??= Crops.ToDictionary(c => c.Key)).TryGetValue(k, out var c) ? c : null;
        public bool IsCrop(string k) => Crop(k) != null;
        /// <summary>itemName: a material's name, a crop's name, or the key.</summary>
        public string ItemName(string k) => MatName(k) ?? Crop(k)?.Name ?? k;
        /// <summary>tierOf: the tier that holds an item (tier 0 if none does).</summary>
        public TierInfo TierOf(string k) => Tiers.FirstOrDefault(t => t.Items.Contains(k)) ?? Tiers[0];
        public RoomInfo RoomInfo(string id) => Rooms.FirstOrDefault(r => r.Id == id);
        public SectionInfo Section(string key) => Sections.FirstOrDefault(s => s.Key == key);
        public RecipeInfo Recipe(string id) => Recipes.FirstOrDefault(r => r.Id == id);
        public GearInfo Gear(string id) => Forge.FirstOrDefault(g => g.Id == id);
        public int PlotCount => FarmCells.Count(c => c != "water");

        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static string S(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? v as string : null;
        static int I(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is double d ? (int)d : 0;
        static bool B(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is bool b && b;
        static List<KeyValuePair<string, int>> Counts(Dictionary<string, object> o, string k) =>
            o.TryGetValue(k, out var v) && v is Dictionary<string, object> m ? m.Select(kv => new KeyValuePair<string, int>(kv.Key, (int)(double)kv.Value)).ToList() : new List<KeyValuePair<string, int>>();

        public static CastleData FromJson(string json)
        {
            var root = D(Json.Parse(json));
            var d = new CastleData();
            d.Colors = L(root["colors"]).Cast<string>().ToList();
            d.Mats = D(root["mats"]).Select(kv => new KeyValuePair<string, string>(kv.Key, (string)kv.Value)).ToList();
            d.Crops = D(root["crops"]).Select(kv => new CropInfo { Key = kv.Key, Name = S(D(kv.Value), "name"), Nights = I(D(kv.Value), "nights") }).ToList();
            d.Tiers = L(root["tiers"]).Select(D).Select(t => new TierInfo { Tier = I(t, "tier"), Region = S(t, "region"), Items = L(t["items"]).Cast<string>().ToList() }).ToList();
            foreach (var kv in D(root["perks"])) d.Perks[kv.Key] = (string)kv.Value;
            d.Rooms = L(root["rooms"]).Select(D).Select(r => new RoomInfo
            {
                Id = S(r, "id"), Name = S(r, "name"), Who = S(r, "who"), Talk = S(r, "talk"), Text = S(r, "text"), Game = S(r, "game"), Needs = S(r, "needs"), Locked = S(r, "locked"),
                Section = B(r, "section"), Cost = Counts(r, "cost"),
            }).ToList();
            d.Sections = D(root["sections"]).Select(kv => { var s = D(kv.Value); return new SectionInfo { Key = kv.Key, Name = S(s, "name"), Who = S(s, "who"), Talk = S(s, "talk"), Text = S(s, "text"), Cost = Counts(s, "cost") }; }).ToList();
            d.Recipes = L(root["recipes"]).Select(D).Select(r => new RecipeInfo { Id = S(r, "id"), Name = S(r, "name"), Effect = S(r, "effect"), Cecil = B(r, "cecil"), Level = Math.Max(1, I(r, "level")), Needs = Counts(r, "needs") }).ToList();
            if (root.TryGetValue("kitchen", out var ko))
            {
                var kc = D(ko);
                d.KitchenUpgrades = L(kc["upgrades"]).Select(D).Select(u => new UpgradeInfo { Level = I(u, "level"), Needs = S(u, "needs"), Text = S(u, "text"), Cost = Counts(u, "cost") }).ToList();
                d.CookLevels = L(kc["levels"]).Select(D).Select(l => new CookLevel { Chop = I(l, "chop"), Pots = I(l, "pots"), Season = I(l, "season"), Harder = I(l, "harder"), Simmer = (double)l["simmer"], Narrow = B(l, "narrow") }).ToList();
                d.Spices = L(kc["spices"]).Cast<string>().ToList();
                d.ChopMs = (double)kc["chopMs"]; d.SpiceShowMs = (double)kc["spiceShowMs"]; d.SpiceWaitMs = (double)kc["spiceWaitMs"];
            }
            d.HallOrder = L(root["hallOrder"]).Cast<string>().ToList();
            if (root.TryGetValue("cookSeconds", out var cs) && cs is double secs) d.CookSeconds = secs;
            foreach (var kv in D(root["gameNames"])) d.GameNames[kv.Key] = (string)kv.Value;
            d.Corridors = L(root["corridors"]).Select(D).Select(c => new CorridorInfo { Name = S(c, "name"), Who = S(c, "who"), Text = S(c, "text") }).ToList();
            if (root.TryGetValue("forge", out var forge))
                d.Forge = L(forge).Select(D).Select(g =>
                {
                    var dice = g.TryGetValue("dice", out var dv) ? L(dv) : null;
                    return new GearInfo
                    {
                        Id = S(g, "id"), Name = S(g, "name"), Slot = S(g, "slot"), Stat = S(g, "stat"), Roles = L(g["roles"]).Cast<string>().ToList(), Cost = Counts(g, "cost"),
                        DiceCount = dice != null ? (int)(double)dice[0] : 0, DiceSides = dice != null ? (int)(double)dice[1] : 0, Range = I(g, "range"), Def = I(g, "def"), Spd = I(g, "spd"),
                    };
                }).ToList();
            if (root.TryGetValue("scrap", out var so))
            {
                var sc = D(so);
                d.ScrapUpgrades = L(sc["upgrades"]).Select(D).Select(u => new UpgradeInfo { Level = I(u, "level"), Needs = S(u, "needs"), Text = S(u, "text"), Cost = Counts(u, "cost") }).ToList();
                d.DigPool = L(sc["pool"]).Select(o => (int)(double)o).ToList();
                d.DigLayers = L(sc["layers"]).Select(D).Select(l => new DigLayer { Name = S(l, "name"), Cols = I(l, "cols"), Rows = I(l, "rows"), Stars = I(l, "stars"), Boulders = I(l, "boulders"), Cracks = I(l, "cracks") }).ToList();
                d.DigTools = L(sc["tools"]).Select(D).Select(t => new DigTool { Id = S(t, "id"), Name = S(t, "name"), Text = S(t, "text"), Level = I(t, "level") }).ToList();
                d.SalvageSets = L(sc["salvage"]).Select(D).Select(x => { var rw = D(x["reward"]); return new SalvageSet { Id = S(x, "id"), Name = S(x, "name"), Coins = I(rw, "coins"), Shards = I(rw, "shards"), Mats = Counts(rw, "mats") }; }).ToList();
            }
            var farm = D(root["farm"]);
            d.FarmCells = L(farm["cells"]).Cast<string>().ToList();
            d.FarmCellLevels = L(farm["levels"]).Select(o => (int)(double)o).ToList();
            d.FarmX = L(farm["x"]).Select(o => (float)(double)o).ToList(); d.FarmY = L(farm["y"]).Select(o => (float)(double)o).ToList();
            d.FarmSize = (float)(double)farm["size"]; d.FarmW = (float)(double)farm["w"]; d.FarmH = (float)(double)farm["h"];
            d.FarmUpgrades = L(farm["upgrades"]).Select(D).Select(u => new UpgradeInfo { Level = I(u, "level"), Needs = S(u, "needs"), Text = S(u, "text"), Cost = Counts(u, "cost") }).ToList();
            d.StartBuilt = D(D(root["start"])["built"]).Where(kv => kv.Value is bool b && b).Select(kv => kv.Key).ToList();
            return d;
        }
    }
}
