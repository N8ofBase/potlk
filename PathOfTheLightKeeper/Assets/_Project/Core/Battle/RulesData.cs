using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Data;
using LightKeeper.Core.Dice;

namespace LightKeeper.Core.Battle
{
    public enum Stat { P, E, S, C }

    /// <summary>A value that lasts a number of rounds, like the prototype's [value, rounds] pairs.</summary>
    public struct Timed
    {
        public int Value, Rounds;
        public Timed(int value, int rounds) { Value = value; Rounds = rounds; }
        public override string ToString() => "[" + Value + "," + Rounds + "]";
    }

    public sealed class StatBlock
    {
        public int P, E, S, C, Def;
        public int this[Stat s]
        {
            get => s == Stat.P ? P : s == Stat.E ? E : s == Stat.S ? S : C;
            set { if (s == Stat.P) P = value; else if (s == Stat.E) E = value; else if (s == Stat.S) S = value; else C = value; }
        }
        public StatBlock Clone() => (StatBlock)MemberwiseClone();
    }

    public sealed class RoleData
    {
        public string Name, Weapon, Color;
        public int Life, Grow, WeaponRange, Damage;
        public Stat Main;
        public StatBlock Bonus;
        public string[] Branches;
    }

    /// <summary>What an attack does to the target when it hits (the prototype's `on`).</summary>
    public sealed class OnHit
    {
        public Timed? Weak, Hit, Def, Dot, Move, Charm, Slow;
        public List<DiceSpec> HeldDice; public int HeldRounds;
        public List<DiceSpec> BarbsDice; public int BarbsRounds;
        public int Root, Stun, Mark, Knock, Pull, Talk;
        public bool Last, Exposed;
    }

    /// <summary>What a buff gives (the prototype's `self`).</summary>
    public sealed class Boon
    {
        /// <summary>Heal dice plus an optional stat of the caster.</summary>
        public DiceSpec? Heal; public Stat? HealStat;
        public int HealFlat;
        public bool Cleanse;
        public Timed? DefUp, Def, DmgUp, HitUp, MoveUp;
        public int MoveNow, Thorns, ThornsN;
        public Boon Clone() => (Boon)MemberwiseClone();
    }

    public sealed class AbilityData
    {
        public string Name, Role, Branch, Fam, Kind, Text;
        public int Tier, Pick;
        public int Range, Hits, HitMod, CritMin, AllyBonus, ExtraDie, N, Leap, Blink, Fly, Radius, Max, FadeAfter;
        public Stat? Stat;
        public DiceSpec? Dmg, MendAlly;
        /// <summary>Flight's free shot: dice and stat.</summary>
        public DiceSpec? Shot; public Stat ShotStat;
        public bool NoCover;
        public OnHit On;
        public Boon Self;
        public override string ToString() => Name;
    }

    public sealed class ComboData
    {
        public string Name, Kind, Text, AdjTo, Holder;
        public string[] Pair;
        public int Range, CritMin, Hits, Radius, Max;
        public bool Sure, AdjEither;
        public List<DiceSpec> Dice, Heal, Payback;
        public OnHit On;
        public Boon Self;
        public int AuraRadius; public Boon AuraSelf;
        /// <summary>Party, guard and burst Combos need no target pick.</summary>
        public bool Instant => Kind == "party" || Kind == "guard" || Kind == "burst";
        public override string ToString() => Name;
    }

    /// <summary>
    /// Lifeforms, Roles, abilities and Combos, loaded from Data/Rules/rules.json
    /// (made from the prototype by tools/make_rules_data.mjs).
    /// </summary>
    public sealed class RulesData
    {
        public Dictionary<string, StatBlock> Lifeforms = new Dictionary<string, StatBlock>();
        public Dictionary<string, RoleData> Roles = new Dictionary<string, RoleData>();
        public Dictionary<int, int> TierCooldown = new Dictionary<int, int>();
        public List<AbilityData> Abilities = new List<AbilityData>();
        public List<ComboData> Combos = new List<ComboData>();

        // Calamities (a natural 1) and Enhancements (a natural 20), D12: their names and words, from rules.json's "ce"
        // (docs/calamities.md, written into the prototypes by tools/calamities_doc.mjs). What each one does is in Bout.
        static readonly string[] calName = { null, "Die Curse", "Weapon Broken", "Twisted Ankle", "Tangled Gear", "Winded", "Off Balance", "Shaken", "Butterfingers", "Deep Cut", "Dropped Guard", "Heavy Legs", "Rock Bottom" }, calText = { null, "the next D20 counts any 2 to 9 as a 1", "weapon damage -2 for the rest of the bout", "Move -2 for the rest of the bout", "one ability, picked at random, rests 2 more rounds", "loses an action on the next turn", "falls down: the next attack on them is +2", "main stat -1 for the bout, and -1 Life", "-3 on the next attack roll", "loses 3 Life", "Defense -1 for the rest of the bout", "Speed -1 for the rest of the bout", "loses 3 Life, and every stat -1 for the bout" },
            enhName = { null, "Second Wind", "Fleet Foot", "Keen Edge", "Hardy", "Stone Skin", "Clear Mind", "Rally", "Far Sight", "Surge", "Inspired", "Second Breath", "Die Blessing" }, enhText = { null, "heals 1d6+E", "Move +2 for the bout", "+1 damage die for the bout", "+2 Max Life, and heals 2", "Defense +1 for the bout", "both abilities are ready", "+1 to hit for the bout", "ranges +2 for the bout", "main stat +1 for the bout, and heals 3", "every stat +1 for the bout", "+1 action this turn", "the next D20 counts 11 to 19 as a 20" };
        public static string CalamityName(int n) => calName[n]; public static string CalamityText(int n) => calText[n];
        public static string EnhancementName(int n) => enhName[n]; public static string EnhancementText(int n) => enhText[n];

        public AbilityData Ability(string role, string branch, int tier, int pick) =>
            Abilities.First(a => a.Role == role && a.Branch == branch && a.Tier == tier && a.Pick == pick);

        public static RulesData FromJson(string json)
        {
            var root = D(Json.Parse(json));
            var R = new RulesData();
            if (root.TryGetValue("ce", out var ceo))
            {   // the Calamity and Enhancement words (the same for every bout, so they're shared)
                var ce = D(ceo);
                foreach (var (key, names, texts) in new[] { ("calamities", calName, calText), ("enhancements", enhName, enhText) })
                    foreach (var x in L(ce[key])) { var o = D(x); int n = I(o, "n"); names[n] = S(o, "name"); texts[n] = S(o, "text"); }
            }
            foreach (var kv in D(root["lifeforms"])) R.Lifeforms[kv.Key] = Stats(D(kv.Value));
            foreach (var kv in D(root["roles"]))
            {
                var o = D(kv.Value);
                R.Roles[kv.Key] = new RoleData
                {
                    Name = kv.Key, Life = I(o, "life"), Grow = I(o, "grow"), Main = ParseStat(S(o, "main")).Value,
                    WeaponRange = I(o, "wRange"), Weapon = S(o, "weapon"), Color = S(o, "color"), Damage = I(o, "dmg"),
                    Bonus = Stats(o), Branches = L(o["branches"]).Cast<string>().ToArray(),
                };
            }
            foreach (var kv in D(root["tierCooldown"])) R.TierCooldown[int.Parse(kv.Key)] = (int)(double)kv.Value;
            foreach (var x in L(root["abilities"]))
            {
                var o = D(x);
                var a = new AbilityData
                {
                    Name = S(o, "name"), Role = S(o, "role"), Branch = S(o, "branch"), Fam = S(o, "fam"), Kind = S(o, "kind") ?? "foe",
                    Text = S(o, "t"), Tier = I(o, "tier"), Pick = I(o, "pick"), Range = I(o, "range"), Hits = I(o, "hits"),
                    HitMod = I(o, "hitMod"), CritMin = I(o, "critMin"), AllyBonus = I(o, "allyBonus"), ExtraDie = I(o, "extraDie"),
                    N = I(o, "n"), Leap = I(o, "leap"), Blink = I(o, "blink"), Fly = I(o, "fly"), Radius = I(o, "radius"),
                    Max = I(o, "max"), FadeAfter = I(o, "fadeAfter"), Stat = ParseStat(S(o, "stat")),
                    Dmg = Spec(o, "dmg"), MendAlly = Spec(o, "mendAlly"), NoCover = B(o, "noCover"),
                    On = o.TryGetValue("on", out var on) ? ParseOn(D(on)) : null,
                    Self = o.TryGetValue("self", out var se) ? ParseBoon(D(se)) : null,
                };
                if (o.TryGetValue("shot", out var sh)) { var l = L(sh); a.Shot = new DiceSpec(N(l[0]), N(l[1])); a.ShotStat = ParseStat((string)l[2]).Value; }
                R.Abilities.Add(a);
            }
            foreach (var x in L(root["combos"]))
            {
                var o = D(x);
                var c = new ComboData
                {
                    Name = S(o, "name"), Kind = S(o, "kind"), Text = S(o, "t"), AdjTo = S(o, "adjTo"), Holder = S(o, "holder"),
                    Pair = L(o["pair"]).Cast<string>().ToArray(), Range = I(o, "range"), CritMin = I(o, "critMin"), Hits = I(o, "hits"),
                    Radius = I(o, "radius"), Max = I(o, "max"), Sure = B(o, "sure"), AdjEither = B(o, "adjEither"),
                    Dice = DiceList(o, "dice"), Heal = DiceList(o, "heal"), Payback = DiceList(o, "payback"),
                    On = o.TryGetValue("on", out var on) ? ParseOn(D(on)) : null,
                    Self = o.TryGetValue("self", out var se) ? ParseBoon(D(se)) : null,
                };
                if (o.TryGetValue("aura", out var au)) { var ao = D(au); c.AuraRadius = I(ao, "radius"); c.AuraSelf = ParseBoon(D(ao["self"])); }
                R.Combos.Add(c);
            }
            return R;
        }

        // ---------------------------------------------------------------- JSON helpers
        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static int N(object o) => (int)(double)o;
        static int I(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is double d ? (int)d : 0;
        static string S(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? v as string : null;
        static bool B(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) && v is bool b && b;
        static Timed? T(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? new Timed(N(L(v)[0]), N(L(v)[1])) : (Timed?)null;
        static DiceSpec? Spec(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? new DiceSpec(N(L(v)[0]), N(L(v)[1])) : (DiceSpec?)null;
        static List<DiceSpec> Pairs(object v) => L(v).Select(p => new DiceSpec(N(L(p)[0]), N(L(p)[1]))).ToList();
        static List<DiceSpec> DiceList(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? Pairs(v) : null;

        public static Stat? ParseStat(string s) =>
            s == null ? (Stat?)null : s == "P" ? Battle.Stat.P : s == "E" ? Battle.Stat.E : s == "S" ? Battle.Stat.S : s == "C" ? Battle.Stat.C
            : throw new FormatException("unknown stat " + s);

        static StatBlock Stats(Dictionary<string, object> o) =>
            new StatBlock { P = I(o, "P"), E = I(o, "E"), S = I(o, "S"), C = I(o, "C"), Def = I(o, "def") };

        static OnHit ParseOn(Dictionary<string, object> o)
        {
            var h = new OnHit
            {
                Weak = T(o, "weak"), Hit = T(o, "hit"), Def = T(o, "def"), Dot = T(o, "dot"), Move = T(o, "move"),
                Charm = T(o, "charm"), Slow = T(o, "slow"), Root = I(o, "root"), Stun = I(o, "stun"), Mark = I(o, "mark"),
                Knock = I(o, "knock"), Pull = I(o, "pull"), Talk = I(o, "talk"), Last = I(o, "last") > 0 || B(o, "last"),
                Exposed = I(o, "exposed") > 0 || B(o, "exposed"),
            };
            if (o.TryGetValue("held", out var held)) { var l = L(held); h.HeldDice = Pairs(l[0]); h.HeldRounds = N(l[1]); }
            if (o.TryGetValue("barbs", out var barbs)) { var l = L(barbs); h.BarbsDice = Pairs(l[0]); h.BarbsRounds = N(l[1]); }
            return h;
        }

        static Boon ParseBoon(Dictionary<string, object> o)
        {
            var b = new Boon
            {
                Cleanse = B(o, "cleanse"), DefUp = T(o, "defUp"), Def = T(o, "def"), DmgUp = T(o, "dmgUp"), HitUp = T(o, "hitUp"),
                MoveUp = T(o, "moveUp"), MoveNow = I(o, "moveNow"), Thorns = I(o, "thorns"), ThornsN = I(o, "thornsN"),
            };
            if (o.TryGetValue("heal", out var heal))
            {
                var l = L(heal); b.Heal = new DiceSpec(N(l[0]), N(l[1]));
                if (l.Count > 2) b.HealStat = ParseStat((string)l[2]);
            }
            return b;
        }
    }
}
