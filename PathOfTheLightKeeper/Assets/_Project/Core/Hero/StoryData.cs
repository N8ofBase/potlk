using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Data;

namespace LightKeeper.Core.Hero
{
    public sealed class Bonus { public int P, E, S, C, Def; }

    public sealed class LifeformInfo
    {
        public string Name, Text, Line, BonusText;
        public Bonus Bonus = new Bonus();
        /// <summary>The four Create Your Past colors (the first is the default).</summary>
        public List<string> Colors = new List<string>();
    }

    public sealed class AbilityPick { public string Name, Text; }

    public sealed class RoleInfo
    {
        public string Name, Text, Main, Hue, BonusText, IntroTitle, IntroPlace, StarterWeapon, StarterExtra;
        public int Life, Damage;
        public Bonus Bonus = new Bonus();
        /// <summary>Level 1 abilities: two per Focus, in the prototype's order.</summary>
        public List<(string focus, List<AbilityPick> picks)> Focuses = new List<(string, List<AbilityPick>)>();
        /// <summary>Level 3 abilities (L3): two per Focus. Treywind teaches one after the Creek Caves.</summary>
        public List<(string focus, List<AbilityPick> picks)> Focuses3 = new List<(string, List<AbilityPick>)>();
    }

    public sealed class FeatureInfo { public string Name, Action, Text; }
    public sealed class DiceOption { public string Key, Label, Color; public int Price; }
    public sealed class GearInfo { public string Id, Name, Slot; }

    /// <summary>
    /// What the opening and the long mirror need, read from Data/Story/story.json (tools/make_story_data.mjs, out of
    /// world-intro.html, create-past.html and castle-comet.html): Lifeforms, Roles, Features, level 1 abilities,
    /// Crit Dice, name ideas, the opening's narration and the screens' lines.
    /// </summary>
    public sealed class StoryData
    {
        public readonly List<LifeformInfo> Lifeforms = new List<LifeformInfo>();
        public readonly List<RoleInfo> Roles = new List<RoleInfo>();
        public readonly List<FeatureInfo> Features = new List<FeatureInfo>();
        /// <summary>Each Role's 4 starting Features (ROLE_FEATURES); all 20 open at level 10.</summary>
        public readonly Dictionary<string, List<string>> RoleFeatures = new Dictionary<string, List<string>>();
        /// <summary>The Features a Keeper can pick at the long mirror: their Role's 4, plus the one they already had (an older Keeper keeps it).</summary>
        public List<FeatureInfo> FeaturesFor(string role, string current = null)
        {
            if (!RoleFeatures.TryGetValue(role ?? "", out var names)) return Features.ToList();
            var list = names.Select(n => Features.FirstOrDefault(f => f.Name == n)).Where(f => f != null).ToList();
            var had = Features.FirstOrDefault(f => f.Name == current);
            if (had != null && !list.Contains(had)) list.Add(had);
            return list;
        }
        public readonly Dictionary<string, List<DiceOption>> Dice = new Dictionary<string, List<DiceOption>>();
        public readonly List<GearInfo> Forge = new List<GearInfo>();
        public readonly List<string> NameIdeas = new List<string>();
        public readonly List<(string text, bool title)> Opening = new List<(string, bool)>();
        public readonly Dictionary<string, string> Lines = new Dictionary<string, string>();
        public readonly Dictionary<string, string> StatNames = new Dictionary<string, string>();

        public LifeformInfo Lifeform(string name) => Lifeforms.FirstOrDefault(l => l.Name == name) ?? Lifeforms[0];
        public RoleInfo Role(string name) => Roles.FirstOrDefault(r => r.Name == name) ?? Roles[0];
        public FeatureInfo Feature(string name) => Features.FirstOrDefault(f => f.Name == name);
        public string Line(string key) => Lines.TryGetValue(key, out var s) ? s : "";

        public static StoryData FromJson(string json)
        {
            var root = D(Json.Parse(json));
            var d = new StoryData();
            foreach (var kv in D(root["statNames"])) d.StatNames[kv.Key] = (string)kv.Value;
            foreach (var kv in D(root["lifeforms"]))
            {
                var o = D(kv.Value);
                d.Lifeforms.Add(new LifeformInfo { Name = kv.Key, Text = S(o, "text"), Line = S(o, "line"), BonusText = S(o, "bonusText"), Bonus = B(o["bonus"]), Colors = L(o["colors"]).Cast<string>().ToList() });
            }
            foreach (var kv in D(root["roles"]))
            {
                var o = D(kv.Value);
                var r = new RoleInfo
                {
                    Name = kv.Key, Text = S(o, "text"), Main = S(o, "main"), Hue = S(o, "hue"), BonusText = S(o, "bonusText"), IntroTitle = S(o, "introTitle"),
                    IntroPlace = S(o, "introPlace"), StarterWeapon = S(o, "starterWeapon"), StarterExtra = o.ContainsKey("starterExtra") ? S(o, "starterExtra") : "", Life = I(o["life"]), Damage = I(o["damage"]), Bonus = B(o["bonus"]),
                };
                foreach (var f in D(o["focuses"])) r.Focuses.Add((f.Key, L(f.Value).Select(D).Select(a => new AbilityPick { Name = S(a, "name"), Text = S(a, "text") }).ToList()));
                if (o.TryGetValue("focuses3", out var f3)) foreach (var f in D(f3)) r.Focuses3.Add((f.Key, L(f.Value).Select(D).Select(a => new AbilityPick { Name = S(a, "name"), Text = S(a, "text") }).ToList()));
                d.Roles.Add(r);
            }
            foreach (var kv in D(root["features"])) { var o = D(kv.Value); d.Features.Add(new FeatureInfo { Name = kv.Key, Action = S(o, "action"), Text = S(o, "text") }); }
            if (root.TryGetValue("roleFeatures", out var rf)) foreach (var kv in D(rf)) d.RoleFeatures[kv.Key] = L(kv.Value).Cast<string>().ToList();
            foreach (var part in D(root["dice"]))
                d.Dice[part.Key] = D(part.Value).Select(kv => { var o = D(kv.Value); return new DiceOption { Key = kv.Key, Label = S(o, "label"), Color = S(o, "color"), Price = I(o["price"]) }; }).ToList();
            foreach (var g in L(root["forge"]).Select(D)) d.Forge.Add(new GearInfo { Id = S(g, "id"), Name = S(g, "name"), Slot = S(g, "slot") });
            d.NameIdeas.AddRange(L(root["nameIdeas"]).Cast<string>());
            foreach (var o in L(root["opening"]).Select(D)) d.Opening.Add((S(o, "text"), o.TryGetValue("title", out var t) && t is bool b && b));
            foreach (var kv in D(root["lines"])) d.Lines[kv.Key] = (string)kv.Value;
            return d;
        }

        static Dictionary<string, object> D(object o) => (Dictionary<string, object>)o;
        static List<object> L(object o) => (List<object>)o;
        static string S(Dictionary<string, object> o, string k) => o.TryGetValue(k, out var v) ? v as string : null;
        static int I(object o) => o is double x ? (int)x : 0;
        static Bonus B(object o) { var b = D(o); return new Bonus { P = I(b["P"]), E = I(b["E"]), S = I(b["S"]), C = I(b["C"]), Def = I(b["Def"]) }; }
    }

    /// <summary>A Keeper being built in Create Your Past and the long mirror (the prototype's S.hero).</summary>
    public sealed class HeroSheet
    {
        public string Name, Lifeform = "Sapien", Role = "Brawler", Style = "Serious", Feature = "Lucky", Focus;
        /// <summary>Which of the Lifeform's four colors (0 is the default).</summary>
        public int Skin;
        /// <summary>Which of the Focus's two level 1 abilities.</summary>
        public int Ability;
        /// <summary>Which of the Focus's two level 3 abilities (-1 until Treywind teaches one).</summary>
        public int Ability3 = -1;
        /// <summary>Who you were in your first life.</summary>
        public string PastLifeform, PastRole;
        public int PastSkin;
        /// <summary>Crit Dice look: body, numbers, finish (looks only, never power).</summary>
        public string DiceBody = "gold", DiceNumbers = "dark", DiceFinish = "plain";

        public HeroSheet Clone() => (HeroSheet)MemberwiseClone();
    }

    /// <summary>A Keeper's numbers at level 1 (the prototype's heroStats).</summary>
    public sealed class HeroStats { public int Life, Def, P, E, S, C, Damage; }

    public static class HeroBuild
    {
        /// <summary>heroStats(): Defense 10 and 0 in every stat, plus the Lifeform's and the Role's bonuses; Life from the Role.</summary>
        public static HeroStats Stats(StoryData d, HeroSheet h)
        {
            var L = d.Lifeform(h.Lifeform).Bonus; var R = d.Role(h.Role);
            return new HeroStats
            {
                Life = R.Life, Def = 10 + L.Def + R.Bonus.Def, P = L.P + R.Bonus.P, E = L.E + R.Bonus.E, S = L.S + R.Bonus.S, C = L.C + R.Bonus.C, Damage = R.Damage,
            };
        }

        /// <summary>abilityOf(): the chosen Focus's pick, or the first Focus (and first pick) when the choice doesn't fit the Role.</summary>
        public static AbilityPick Ability(StoryData d, HeroSheet h)
        {
            var R = d.Role(h.Role);
            var f = R.Focuses.FirstOrDefault(x => x.focus == h.Focus).picks ?? R.Focuses[0].picks;
            return h.Ability >= 0 && h.Ability < f.Count ? f[h.Ability] : f[0];
        }

        /// <summary>The two level 3 picks for the Keeper's Focus (the first Focus's when it doesn't fit the Role).</summary>
        public static List<AbilityPick> Level3Picks(StoryData d, HeroSheet h)
        {
            var R = d.Role(h.Role);
            return R.Focuses3.FirstOrDefault(x => x.focus == h.Focus).picks ?? R.Focuses3[0].picks;
        }

        /// <summary>ability3Of(): the level 3 pick Treywind taught, or null before the Training Ground.</summary>
        public static AbilityPick Ability3(StoryData d, HeroSheet h)
        {
            if (h.Ability3 < 0) return null;
            var f = Level3Picks(d, h);
            return h.Ability3 < f.Count ? f[h.Ability3] : f[0];
        }

        /// <summary>The Focus actually in use (the first one if the sheet's doesn't belong to its Role).</summary>
        public static string FocusOf(StoryData d, HeroSheet h)
        {
            var R = d.Role(h.Role);
            return R.Focuses.Any(x => x.focus == h.Focus) ? h.Focus : R.Focuses[0].focus;
        }

        /// <summary>The Style your past life's answers chose (create-past styleFromVotes): most votes, the latest of a tie.</summary>
        public static string StyleFromVotes(IList<string> votes) => Dialog.DialogRunner.StyleFromVotes(votes);

        /// <summary>A name the prototype would accept (cleanName): letters, digits, space, ' - . only, 18 at most, 2 at least, or null.</summary>
        public static string CleanName(string v)
        {
            if (v == null) return null;
            var keep = new string(v.Where(ch => char.IsLetterOrDigit(ch) || ch == ' ' || ch == '\'' || ch == '-' || ch == '.').ToArray());
            keep = System.Text.RegularExpressions.Regex.Replace(keep, @"\s+", " ").Trim();
            if (keep.Length > 18) keep = keep.Substring(0, 18);
            return keep.Length >= 2 ? keep : null;
        }
    }
}
