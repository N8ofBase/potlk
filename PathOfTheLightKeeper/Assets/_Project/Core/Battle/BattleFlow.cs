using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;

namespace LightKeeper.Core.Battle
{
    /// <summary>One button in the action bar: what it does, its words, and whether it can be pressed now.</summary>
    public sealed class ActButton
    {
        public string Act, Label, Sub, Tip;
        public bool On, Combo;
        public int Resting;
        public override string ToString() => $"{Label} ({Sub}){(On ? "" : " [off]")}";
    }

    /// <summary>
    /// The playable 3v3, without drawing: whose turn it is, the player's action modes and clicks, hover hints, and the
    /// computer's turns one step at a time (so the view can pace them). Ported from hex-3v3.html (nextTurn, pressAct,
    /// clickHex, modeTargets, readout, hud, aiTurn). The rules themselves live in Bout and CpuAi.
    /// </summary>
    /// <summary>A Keeper's Feature action on the bar (Farluck's fights): what it's called, what it aims at, and how to use it.</summary>
    public sealed class FeatureHook
    {
        public string Name, Feature, Text;
        /// <summary>"foe", "spot" or "self".</summary>
        public string Aim;
        public Func<Unit, bool> Ready;
        public Func<Unit, List<Unit>> Foes;
        public Func<Unit, List<Hex>> Spots;
        public Func<Unit, Unit, Hex?, List<string>> Use;
    }

    /// <summary>Your Item slots in a fight (Farluck's): what's in each, how many, what it heals, and eating one (1 action).</summary>
    public sealed class ItemHook
    {
        /// <summary>The dish in Item slot i (null when empty).</summary>
        public Func<int, string> Name;
        public Func<int, int> Count;
        /// <summary>"+1 Life" (null when the dish isn't one you eat in a fight).</summary>
        public Func<int, string> Text;
        public Func<Unit, int, List<string>> Use;
    }

    public sealed class BattleFlow
    {
        /// <summary>Your Keeper's Feature action, once a fight (null when there's none).</summary>
        public FeatureHook Feature;
        /// <summary>Your Item slots, eaten for 1 action (null outside Farluck's fights).</summary>
        public ItemHook Items;
        public readonly Bout B;
        public readonly CpuAi Cpu;
        /// <summary>The team the player controls ("A"). The other team is the computer.</summary>
        public readonly string Player;
        /// <summary>The player's chosen action waiting for a target: "move", "attack", "ab0", "ab1", "combo0"...</summary>
        public string Mode { get; private set; }
        /// <summary>The hexes walked by the last move (for the walking animation), or null.</summary>
        public List<Hex> LastPath { get; private set; }
        int cpuSteps;

        public BattleFlow(Bout bout, string player = "A")
        {
            B = bout; Cpu = new CpuAi(bout); Player = player;
        }

        public Unit Current => B.Current;
        public bool Over => B.Over;
        /// <summary>The player's Keeper is up and can still do something.</summary>
        public bool MyTurn => !B.Over && !B.TurnDone && Current != null && Current.Team == Player && Current.Alive
            && (Current.Actions > 0 || B.CanFreeMove(Current));
        public bool CpuTurn => !B.Over && !B.TurnDone && Current != null && Current.Team != Player && Current.Alive;

        /// <summary>Starts the bout: the opening line and the first turn.</summary>
        public Unit Begin()
        {
            B.Log.Add(new LogEntry { Text = "The bout begins. At 0 Life a Keeper is inspired and gives up the bout." });
            return NextTurn();
        }

        /// <summary>Moves on to the next turn (null when the bout is over).</summary>
        public Unit NextTurn() { Mode = null; LastPath = null; cpuSteps = 0; return B.Advance(); }

        /// <summary>True when the current turn is finished and NextTurn should be called.</summary>
        public bool TurnFinished => !B.Over && (B.TurnDone || Current == null || !Current.Alive);

        // ================================================================ the computer
        /// <summary>
        /// One step of the computer's turn (one aiTurn pass). True if it did something; false once the turn is over
        /// (it then ends the turn itself, quietly, like the prototype).
        /// </summary>
        /// <summary>A whole computer step in place of CpuAi's (Farluck's gremlins and Rotfang); it ends the turn itself.</summary>
        public Func<Unit, bool> CustomStep;

        public bool CpuStep()
        {
            var u = Current; LastPath = null;
            if (CustomStep != null && u != null)
            {
                var from0 = u.Pos; var path0 = WalkPath(u);
                bool did = CustomStep(u);
                if (did && u.Pos != from0 && path0 != null && path0.Contains(u.Pos)) LastPath = path0.PathTo(u.Pos);
                return did;
            }
            if (u == null || !u.Alive || B.Over || B.TurnDone) return false;
            if (cpuSteps < CpuAi.MaxSteps)
            {
                cpuSteps++;
                var from = u.Pos;
                var path = WalkPath(u);
                if (Cpu.Step(u)) { if (u.Pos != from && path != null && path.Contains(u.Pos)) LastPath = path.PathTo(u.Pos); return true; }
            }
            if (!B.Over && !B.TurnDone) B.EndTurn(u, quiet: true);
            return false;
        }

        Reach WalkPath(Unit u) => u.Fx.Root == 0 ? B.Reachable(u, B.MoveRange(u)) : null;

        // ================================================================ the player's turn
        /// <summary>Presses an action. Targeted actions toggle Mode; the rest act at once. True if something happened.</summary>
        public bool Press(string act)
        {
            if (!MyTurn) return false;
            var u = Current;
            var btn = Actions().FirstOrDefault(b => b.Act == act);
            if (btn == null || !btn.On) return false;
            LastPath = null;
            if (act == "move" || act == "attack") { Mode = Mode == act ? null : act; return false; }
            if (act == "defend") { Mode = null; B.Defend(u); return true; }
            if (act == "feature")
            {
                if (Feature.Aim == "self") { Mode = null; B.Act(u, Feature.Use(u, null, null)); return true; }
                Mode = Mode == act ? null : act; return false;
            }
            if (act.StartsWith("eat") && Items != null) { Mode = null; B.Act(u, Items.Use(u, act[3] - '0')); return true; }
            if (act == "end") { Mode = null; B.EndTurn(u); return true; }
            if (act.StartsWith("ab"))
            {
                int i = act[2] - '0'; var a = u.Abilities[i];
                if (a.Kind == "self" || a.Kind == "aura" || a.Kind == "burst") { Mode = null; B.UseAbility(u, i, u); return true; }
                Mode = Mode == act ? null : act; return false;
            }
            if (act.StartsWith("combo"))
            {
                var K = B.ComboList(u)[int.Parse(act.Substring(5))];
                if (K.Combo.Instant) { Mode = null; B.UseCombo(u, K, B.ComboTargets(u, K).FirstOrDefault()); return true; }
                Mode = Mode == act ? null : act; return false;
            }
            return false;
        }

        public void CancelMode() => Mode = null;

        /// <summary>Clicks a hex while a Mode is chosen. True if the action happened.</summary>
        public bool Click(Hex h)
        {
            if (!MyTurn || Mode == null) return false;
            var u = Current; var m = Mode; var t = B.Occupied(h);
            LastPath = null;
            if (m == "move")
            {
                var R = B.Reachable(u, B.MoveRange(u)); if (!R.Contains(h)) return false;
                Mode = null; LastPath = R.PathTo(h); B.Move(u, h); return true;
            }
            if (m == "attack") { if (t == null || !B.WeaponTargets(u).Contains(t)) return false; Mode = null; B.Attack(u, t); return true; }
            if (m == "feature" && Feature != null)
            {
                if (Feature.Aim == "foe") { if (t == null || !Feature.Foes(u).Contains(t)) return false; Mode = null; B.Act(u, Feature.Use(u, t, null)); return true; }
                if (!Feature.Spots(u).Contains(h)) return false;
                Mode = null; var from = u.Pos; B.Act(u, Feature.Use(u, null, h)); return true;
            }
            if (m.StartsWith("ab"))
            {
                int i = m[2] - '0'; var a = u.Abilities[i];
                if (a.Kind == "fly") { if (!B.FlyHexes(u, a.Fly).Contains(h)) return false; Mode = null; B.UseAbility(u, i, null, h); return true; }
                if (t == null || !B.AbilityTargets(u, a).Contains(t)) return false;
                Mode = null; B.UseAbility(u, i, t); return true;
            }
            if (m.StartsWith("combo"))
            {
                var list = B.ComboList(u); int j = int.Parse(m.Substring(5));
                if (j >= list.Count) { Mode = null; return false; }
                var K = list[j]; if (t == null || !B.ComboTargets(u, K).Contains(t)) return false;
                Mode = null; B.UseCombo(u, K, t); return true;
            }
            return false;
        }

        /// <summary>What the current Mode can be used on: units to circle and hexes to light.</summary>
        public (List<Unit> Units, List<Hex> Hexes) Targets()
        {
            var none = (new List<Unit>(), (List<Hex>)null);
            if (!MyTurn || Mode == null) return none;
            var u = Current; var m = Mode;
            if (m == "move") return (new List<Unit>(), B.Reachable(u, B.MoveRange(u)).Cost.Keys.ToList());
            if (m == "attack") return (B.WeaponTargets(u), null);
            if (m == "feature" && Feature != null) return Feature.Aim == "foe" ? (Feature.Foes(u), (List<Hex>)null) : (new List<Unit>(), Feature.Spots(u));
            if (m.StartsWith("ab"))
            {
                var a = u.Abilities[m[2] - '0'];
                return a.Kind == "fly" ? (new List<Unit>(), B.FlyHexes(u, a.Fly)) : (B.AbilityTargets(u, a), null);
            }
            if (m.StartsWith("combo"))
            {
                var list = B.ComboList(u); int j = int.Parse(m.Substring(5));
                return (j < list.Count ? B.ComboTargets(u, list[j]) : new List<Unit>(), null);
            }
            return none;
        }

        // ================================================================ words
        static readonly Dictionary<Stat, string> StatName = new Dictionary<Stat, string>
            { [Stat.P] = "Power", [Stat.E] = "Energy", [Stat.S] = "Speed", [Stat.C] = "Charm" };
        public static string StatWord(Stat s) => StatName[s];
        static string Rds(int n) => n == 1 ? "1 round" : n + " rounds";

        public static string RangeText(AbilityData a)
        {
            if (a.Kind == "self") return " · on yourself";
            if (a.Kind == "aura") return a.Radius == 1 ? " · you and allies next to you" : $" · you and allies within {a.Radius}";
            if (a.Kind == "fly" || a.Kind == "attacks") return "";
            if (a.Leap > 0) return $" · jump {a.Leap}";
            if (a.Blink > 0) return $" · step {a.Blink}";
            return a.Range > 0 ? $" · range {a.Range}" : "";
        }

        public string AbilityTip(Unit u, int i)
        {
            var a = u.Abilities[i]; int cd = u.Cooldown[i];
            var partners = B.Rules.Combos.Where(C => C.Pair.Contains(a.Fam)).Select(C => C.Name + " with " + C.Pair.First(p => p != a.Fam)).ToList();
            return $"{a.Name}\n{a.Branch} · level {a.Tier}{RangeText(a)}\n{a.Text}\nRests {Rds(B.Rules.TierCooldown[a.Tier])} after use{(cd > 0 ? $" · resting now ({cd})" : "")}."
                + (partners.Count > 0 ? "\nCombos: " + string.Join("; ", partners) : "");
        }

        /// <summary>The action bar for unit u (buttons are only On during the player's own turn).</summary>
        public List<ActButton> Actions(Unit u = null)
        {
            u = u ?? Current; var L = new List<ActButton>(); if (u == null) return L;
            bool my = MyTurn && u == Current, act = u.Actions > 0;
            void Btn(string a, string label, string sub, bool ok, string tip, bool combo = false, int rest = 0) =>
                L.Add(new ActButton { Act = a, Label = label, Sub = sub, On = my && ok, Tip = tip, Combo = combo, Resting = rest });
            int mv = B.MoveRange(u);
            Btn("move", u.FreeMove ? "Free move" : "Move again", u.Fx.Root > 0 ? "can’t move" : $"{mv} hexes{(u.FreeMove ? "" : " · 1 action")}",
                mv > 0 && u.Fx.Root == 0 && (u.FreeMove || act),
                $"{(u.FreeMove ? "Free move" : "Move again")}\nWalk up to your Move in hexes, all at once. Trees, hills and the creek cost 2. "
                + (u.FreeMove ? "Your free Move can come before or after your actions, but it isn’t split up." : "Moving again costs an action."));
            Btn("attack", "Attack", $"{u.Weapon}, range {B.WeaponRange(u)}", act && B.WeaponTargets(u).Count > 0,
                $"Attack\n{u.Weapon}: 1d6+{StatWord(u.Main)}{(u.RoleDamage > 0 ? $"+{u.RoleDamage}" : u.RoleDamage < 0 ? $"{u.RoleDamage}" : "")} at range {B.WeaponRange(u)}. Beat the foe’s Defense with D20 + {StatWord(u.Main)}.");
            for (int i = 0; i < u.Abilities.Length; i++)
            {
                var a = u.Abilities[i];
                bool ok = act && !u.AbilityUsed && u.Cooldown[i] == 0 && (a.Kind == "fly" ? B.FlyHexes(u, a.Fly).Count > 0 : B.AbilityTargets(u, a).Count > 0);
                string sub = u.Cooldown[i] > 0 ? $"resting {u.Cooldown[i]}" : u.AbilityUsed ? "one ability a round"
                    : RangeText(a).Replace(" · ", "") is var r && r != "" ? r : a.Kind == "fly" ? $"fly {a.Fly}" : "ready";
                Btn("ab" + i, a.Name, sub, ok, AbilityTip(u, i), rest: u.Cooldown[i]);
            }
            if (Feature != null && u.Team == Player)
            {
                bool ready = Feature.Ready(u), aimOk = Feature.Aim == "foe" ? Feature.Foes(u).Count > 0 : Feature.Aim == "spot" ? Feature.Spots(u).Count > 0 : true;
                Btn("feature", Feature.Name, !ready && u.Actions > 0 ? "used this fight" : Feature.Aim == "foe" && !aimOk ? "no foe in reach" : Feature.Feature + " · once a fight",
                    act && ready && aimOk, $"{Feature.Name} ({Feature.Feature})\n{Feature.Text}\nOnce a fight; it costs an action.");
            }
            if (Items != null && u.Team == Player)
                for (int i = 0; i < 2; i++)
                {
                    string dish = Items.Name(i), heal = dish != null ? Items.Text(i) : null;
                    if (heal == null) continue;
                    bool hurt = u.Life < u.Max;
                    Btn("eat" + i, "Eat " + dish, hurt ? $"{heal} · {Items.Count(i)} left · 1 action" : "at full Life", act && hurt && Items.Count(i) > 0,
                        $"Eat {dish}\n{heal}, from Item slot {i + 1} ({Items.Count(i)} left). It costs an action.");
                }
            Btn("defend", "Defend", "next hit -1", act && !u.Fx.Guard, "Defend\nThe next hit on you does 1 less damage (until your next turn).");
            Btn("end", "End turn", $"{u.Actions} action{(u.Actions == 1 ? "" : "s")}{(u.FreeMove ? " + Move" : "")} left", true,
                "End turn\nSkip any actions (and the free Move) you have left.");
            var combos = B.ComboList(u);
            for (int j = 0; j < combos.Count; j++)
            {
                var K = combos[j];
                Btn("combo" + j, "Combo: " + K.Combo.Name, $"with {K.Partner.Name} · they skip a turn", act && B.ComboTargets(u, K).Count > 0,
                    $"Combo: {K.Combo.Name}\n{K.Combo.Text}\nUses your {u.Abilities[K.I].Name} and {K.Partner.Name}’s {K.Partner.Abilities[K.J].Name}. "
                    + $"Counts as your one ability this round; +2 to hit for teamwork, and Combo dice add no stat. {K.Partner.Name} gives up their next turn.", combo: true);
            }
            return L;
        }

        /// <summary>The hint strip: what to do now, or the odds on the hovered hex.</summary>
        public string Hint(Hex? hover = null)
        {
            var u = Current;
            if (B.Over) return "";
            if (!MyTurn) return u != null && u.Team != Player ? "The rivals are moving…" : "";
            if (Mode != null && hover.HasValue)
            {
                var h = hover.Value; var t = B.Occupied(h);
                if (Mode == "move")
                {
                    var R = B.Reachable(u, B.MoveRange(u));
                    return R.Cost.TryGetValue(h, out var c) ? $"Move here for {c} of your {B.MoveRange(u)} movement.{TerrainNote(h)}" : "You can’t reach that hex this action.";
                }
                if (t != null)
                {
                    StrikeSpec sp = null; string label = "";
                    if (Mode == "attack") { sp = B.WeaponSpec(u); label = u.Weapon; }
                    if (Mode.StartsWith("ab"))
                    {
                        var a = u.Abilities[Mode[2] - '0'];
                        if (a.Kind == "fly") return "";
                        if (t.Team == u.Team) return $"{a.Name} on {t.Name} ({t.Life}/{t.Max} Life).";
                        sp = a.Kind == "attacks" ? B.WeaponSpec(u).With(s => s.HitMod = a.HitMod)
                            : new StrikeSpec { StatKey = a.Stat, HitMod = a.HitMod, CritMin = a.CritMin, NoCover = a.NoCover, AllyBonus = a.AllyBonus };
                        label = a.Name;
                    }
                    if (Mode.StartsWith("combo"))
                    {
                        var list = B.ComboList(u); int j = int.Parse(Mode.Substring(5)); var K = j < list.Count ? list[j] : null;
                        sp = new StrikeSpec { StatKey = u.Main, HitMod = 2, CritMin = K?.Combo.CritMin ?? 0 }; label = K?.Combo.Name ?? "";
                    }
                    if (sp != null && t.Team != u.Team)
                    {
                        int d = Bout.Dist(u, t);
                        if (!Targets().Units.Contains(t)) return $"{t.Name}: {(d > 1 && !B.Grid.SightLine(u.Pos, t.Pos).Ok ? "no line of sight" : $"out of reach ({d} hexes)")}.";
                        var M = B.Mods(u, t, sp.StatKey, sp);
                        return $"{label} on {t.Name}: {Math.Round(B.HitChance(u, t, sp) * 100)}% to hit (Defense {M.Def}{(M.DefParts.Count > 0 ? ": " + string.Join(", ", M.DefParts) : "")}). {t.Life}/{t.Max} Life.";
                    }
                }
            }
            if (Mode == null) return "One free Move plus two actions. Pick one in the bar.";
            if (Mode.StartsWith("ab")) { var a = u.Abilities[Mode[2] - '0']; return $"{a.Name}: {a.Text} {(a.Kind == "fly" ? "Click a lit hex." : "Click a circled Keeper.")}"; }
            if (Mode.StartsWith("combo"))
            {
                var list = B.ComboList(u); int j = int.Parse(Mode.Substring(5));
                return j < list.Count ? $"{list[j].Combo.Name}: {list[j].Combo.Text} Click a circled target." : "";
            }
            return Mode == "move" ? "Click a lit hex to move there." : "Click a circled foe. Point at one first to see your odds.";
        }

        string TerrainNote(Hex h)
        {
            var t = B.Grid.Terrain(h);
            return t.Cover ? " (into the trees: cover +2)" : t.High ? " (onto the hill: +1 to hit from above)" : "";
        }

        /// <summary>Short status tags for a unit (fxTags): good ones and bad ones.</summary>
        public static List<(bool good, string text)> Tags(Unit u)
        {
            var t = new List<(bool, string)>(); var f = u.Fx;
            void Bad(string s) => t.Add((false, s)); void Good(string s) => t.Add((true, s));
            if (f.Stun > 0) Bad($"can’t act {f.Stun}");
            if (f.HeldDice != null) Bad($"held {f.HeldRounds}"); else if (f.Root > 0) Bad($"can’t move {f.Root}");
            if (f.Dot is Timed dot) Bad($"poison {dot.Value}/turn"); if (f.Weak is Timed wk) Bad($"deals {wk.Value} less"); if (f.Hit is Timed h) Bad($"{h.Value} to hit");
            if (f.Def is Timed d) Bad($"{d.Value} Defense"); if (f.Exposed) Bad("knocked down"); if (f.Charm is Timed ch) Bad($"{ch.Value} Charm"); if (f.Slow is Timed sl) Bad($"Speed -{sl.Value}");
            if (f.Move is Timed mv && mv.Value < 0) Bad($"Move {mv.Value}"); if (f.BarbsDice != null) Bad("thorned"); if (f.Curse) Bad(RulesData.CalamityName(1)); if (f.Fumble) Bad(RulesData.CalamityName(2)); if (f.Ankle > 0) Bad(RulesData.CalamityName(3));
            if (f.Mark.HasValue) Bad("Marked"); if (u.Spent) Bad("gave next turn to a Combo");
            if (f.Guard) Good("Defending"); if (f.DefUp is Timed du) Good($"+{du.Value} Defense"); if (f.HitUp is Timed hu) Good($"+{hu.Value} to hit"); if (f.DmgUp is Timed dm) Good($"+{dm.Value} damage");
            if (f.MoveUp is Timed mu) Good($"+{mu.Value} Move"); if (f.Thorns > 0) Good("thorns"); if (f.Keen) Good(RulesData.EnhancementName(3)); if (f.Bless) Good(RulesData.EnhancementName(12)); if (f.Fleet > 0) Good(RulesData.EnhancementName(2)); if (f.Far > 0) Good(RulesData.EnhancementName(8));
            return t;
        }

        /// <summary>The end-of-bout banner text.</summary>
        public (string title, string text) Result()
        {
            bool won = B.Winner == Player;
            var mine = B.Units.Where(x => x.Team == Player && x.Alive).Select(x => $"{x.Life}/{x.Max}");
            return won ? ("Your Keepers win the bout", $"{B.Round} rounds. Your team stood with {string.Join(", ", mine)} Life.")
                       : ("The Rivals take the bout", $"{B.Round} rounds. Your three tapped out this time.");
        }

        // ================================================================ teams
        /// <summary>A random Keeper (randomSpec): any Lifeform and Role, a random Focus and picks, +1 to the Role's main stat.</summary>
        public static KeeperSpec RandomSpec(RulesData rules, IDice dice)
        {
            var lfs = rules.Lifeforms.Keys.ToList(); var roles = rules.Roles.Keys.ToList();
            var role = roles[dice.Roll(roles.Count) - 1]; var R = rules.Roles[role];
            var lf = lfs[dice.Roll(lfs.Count) - 1];
            return new KeeperSpec(lf, role, R.Branches[dice.Roll(R.Branches.Length) - 1], dice.Roll(2) - 1, dice.Roll(2) - 1, R.Main, dice.Roll(4) - 1);
        }

        /// <summary>A rival team (randomRivals): at least two Roles and at least one Combo.</summary>
        public static List<KeeperSpec> RandomRivals(RulesData rules, IDice dice)
        {
            for (int k = 0; k < 400; k++)
            {
                var t = new List<KeeperSpec> { RandomSpec(rules, dice), RandomSpec(rules, dice), RandomSpec(rules, dice) };
                if (t.Select(s => s.Role).Distinct().Count() >= 2 && Bout.TeamCombos(rules, t).Count > 0) return t;
            }
            return new List<KeeperSpec> { RandomSpec(rules, dice), RandomSpec(rules, dice), RandomSpec(rules, dice) };
        }

        /// <summary>The prototype's starting team: Lizerus Champion (Honor), Dimoneesh Soul Seer (Nature), Leyf Maverick (Wayfinder).</summary>
        public static List<KeeperSpec> DefaultTeam(RulesData rules) => new List<KeeperSpec>
        {
            new KeeperSpec("Lizerus", "Champion", "Honor", 0, 0, rules.Roles["Champion"].Main, 1),
            new KeeperSpec("Dimoneesh", "Soul Seer", "Nature", 0, 0, rules.Roles["Soul Seer"].Main, 3),
            new KeeperSpec("Leyf", "Maverick", "Wayfinder", 0, 0, rules.Roles["Maverick"].Main, 0),
        };
    }
}
