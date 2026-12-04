using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;

namespace LightKeeper.Core.Battle
{
    /// <summary>How an attack or roll-only effect is made (the prototype's strike() spec).</summary>
    public sealed class StrikeSpec
    {
        public string Label, HitLabel;
        /// <summary>Damage dice. Null means a roll-only effect (it hits or it doesn't).</summary>
        public List<DiceSpec> Dice;
        public Stat? StatKey, DmgStat;
        public int Bonus, Hits, HitMod, CritMin, AllyBonus, ExtraDie;
        public bool NoCover, Sure;
        public StrikeSpec With(Action<StrikeSpec> f) { var s = (StrikeSpec)MemberwiseClone(); f(s); return s; }
    }

    public sealed class Modifiers
    {
        public int Sum, Def;
        public List<string> Parts = new List<string>(), DefParts = new List<string>();
    }

    public sealed class StrikeResult
    {
        public bool Hit;
        public List<string> Lines = new List<string>();
    }

    /// <summary>Dice shown on the field: one to-hit d20 or a set of damage dice.</summary>
    public sealed class RollShown
    {
        public Unit Attacker, Target;
        public List<(int sides, int value)> Faces;
        public bool Damage, Crit, Fumble;
        /// <summary>The round-start Speed roll (d20 + Speed for turn order).</summary>
        public bool Speed;
        /// <summary>A word under the dice: "to hit", "damage", "speed", "heal", "Calamity"...</summary>
        public string Label;
    }

    public sealed class ComboOption
    {
        public ComboData Combo;
        public Unit Partner;
        /// <summary>The leader's and the partner's ability slots that make the pair.</summary>
        public int I, J;
    }

    public sealed class LogEntry
    {
        public Unit Unit; public string Text;
        public override string ToString() => (Unit != null ? Unit.Name + ": " : "") + Text;
    }

    /// <summary>
    /// One battle (the prototype calls it a bout), ported rule for rule from hex-3v3.html: building units,
    /// hitting, damage, Calamities and Enhancements, effects, abilities, Combos, rounds and turns.
    /// No timing or drawing: the game layer calls the actions and shows Log and Rolled.
    /// </summary>
    public sealed class Bout
    {
        public readonly RulesData Rules;
        public readonly HexGrid Grid;
        public readonly IDice Dice;
        public readonly List<Unit> Units = new List<Unit>();
        public List<Unit> Order = new List<Unit>();
        public int Round, Turn = -1;
        public bool Over;
        public readonly List<LogEntry> Log = new List<LogEntry>();

        /// <summary>Raised for every d20 and damage roll, so the view can show the dice.</summary>
        public event Action<RollShown> Rolled;

        /// <summary>
        /// Scores a hex for Fade Strike's vanish. The prototype uses the CPU's spotVal (CpuAi.SpotValAt), the default here;
        /// BattleParityTests swaps in SimpleSpotValue to match its fixed-policy fixtures.
        /// </summary>
        public Func<Unit, Hex, double> SpotValue;
        /// <summary>Called at the end of every hurt (after thorns): the target, the damage, who did it, whether the target was
        /// standing before, and the notes to add to. Farluck's Cecil throws his salve here; the caves' Fear rises and eases.</summary>
        public Action<Unit, int, Unit, bool, List<string>> AfterHurt;
        /// <summary>More to-hit parts for an attack, after the usual ones (the caves' Fear).</summary>
        public Func<Unit, Unit, IEnumerable<(int n, string label)>> MoreHitMods;
        /// <summary>Called at the end of each unit's turn, after the usual ticks (a lava crack burns).</summary>
        public Action<Unit> AfterTurnTick;
        /// <summary>Called before each new round starts (the prototype's nextRound overrides). True ends the bout instead.</summary>
        public Func<bool> BeforeRound;

        public Bout(RulesData rules, HexGrid grid, IDice dice)
        {
            Rules = rules; Grid = grid; Dice = dice;
            var cpu = new CpuAi(this);
            SpotValue = cpu.SpotValAt;
        }

        public Unit Current => Turn >= 0 && Turn < Order.Count ? Order[Turn] : null;

        // ================================================================ building
        public Unit BuildUnit(KeeperSpec sp, string team, int i, Hex start)
        {
            var R = Rules.Roles[sp.Role]; var L = Rules.Lifeforms[sp.Lifeform];
            var st = new StatBlock { P = R.Bonus.P + L.P, E = R.Bonus.E + L.E, S = R.Bonus.S + L.S, C = R.Bonus.C + L.C };
            st[sp.Level2] += 1;
            int life = R.Life + 2 * R.Grow;
            return new Unit
            {
                Id = team + i, Team = team, Spec = sp, Role = sp.Role, Lifeform = sp.Lifeform, Branch = sp.Branch, Name = "",
                Pos = start, Life = life, Max = life, Def = 10 + L.Def + R.Bonus.Def, St = st, Main = R.Main,
                WeaponRange = R.WeaponRange, Weapon = R.Weapon, RoleDamage = R.Damage, Color = R.Color,
                Abilities = new[] { Rules.Ability(sp.Role, sp.Branch, 1, sp.Pick1), Rules.Ability(sp.Role, sp.Branch, 3, sp.Pick3) },
                Cooldown = new[] { 0, 0 },
            };
        }

        /// <summary>Adds a team and names it like the prototype: "Your Brawler", "Rival Maverick 2".</summary>
        public List<Unit> AddTeam(string team, IList<KeeperSpec> specs, IList<Hex> starts, string word)
        {
            var list = specs.Select((sp, i) => BuildUnit(sp, team, i, starts[i])).ToList();
            var count = list.GroupBy(u => u.Role).ToDictionary(g => g.Key, g => g.Count());
            var seen = new Dictionary<string, int>();
            foreach (var u in list)
            {
                seen[u.Role] = seen.TryGetValue(u.Role, out var n) ? n + 1 : 1;
                u.Name = word + " " + u.Role + (count[u.Role] > 1 ? " " + seen[u.Role] : "");
            }
            Units.AddRange(list);
            return list;
        }

        /// <summary>Teams whose Focus slots pair up into Combos (teamCombos).</summary>
        public static List<(ComboData combo, int i, int j)> TeamCombos(RulesData rules, IList<KeeperSpec> specs)
        {
            var out_ = new List<(ComboData, int, int)>();
            string[] Fams(KeeperSpec s) => new[] { s.Branch + " 1", s.Branch + " 3" };
            for (int i = 0; i < specs.Count; i++)
                for (int j = i + 1; j < specs.Count; j++)
                {
                    var a = Fams(specs[i]); var b = Fams(specs[j]);
                    foreach (var C in rules.Combos)
                        if ((a.Contains(C.Pair[0]) && b.Contains(C.Pair[1])) || (a.Contains(C.Pair[1]) && b.Contains(C.Pair[0]))) out_.Add((C, i, j));
                }
            return out_;
        }

        // ================================================================ small helpers
        public int Stat(Unit u, Stat k) => Math.Max(0, u.St[k] + (k == Battle.Stat.C && u.Fx.Charm.HasValue ? u.Fx.Charm.Value.Value : 0));
        /// <summary>A buff on the unit whose turn it is lasts through its next turn too.</summary>
        public Timed TimedFor(Unit t, Timed v) => new Timed(v.Value, v.Rounds + (t == Current ? 1 : 0));
        public static int Dist(Unit a, Unit b) => HexGrid.Distance(a.Pos, b.Pos);
        public Unit Occupied(Hex h, Unit except = null) => Units.FirstOrDefault(u => u.Alive && u != except && u.Pos == h);
        public List<Unit> EnemiesOf(Unit u) => Units.Where(x => x.Alive && x.Team != u.Team).ToList();
        public List<Unit> AlliesOf(Unit u) => Units.Where(x => x.Alive && x.Team == u.Team).ToList();

        // Fear (N8, Dec 3): every Keeper has a Fear meter, 0 to 10, like the caves'. At 3, 6 and 9 it is -1, -2 and -3 to their
        // rolls, and at 6 or more foes are +1 to hit them. It rises when a foe rolls a natural 20 on them, when an ally is
        // inspired, and when two or more foes crowd them at the start of a round; it eases when a foe is inspired.
        public static bool Fears(Unit u) => !u.Monster;
        public static int FearPen(Unit u) => u.Fear >= 9 ? 3 : u.Fear >= 6 ? 2 : u.Fear >= 3 ? 1 : 0;
        /// <summary>addFear(u, d): the note to log ("Tamsin's Fear rises to 3"), or null when nothing changed.</summary>
        public string AddFear(Unit u, int d)
        {
            if (u == null || !Fears(u) || (d > 0 && !u.Alive)) return null;
            int was = u.Fear; u.Fear = Math.Max(0, Math.Min(10, was + d));
            return u.Fear == was ? null : $"{u.Name}'s Fear {(u.Fear > was ? "rises" : "eases")} to {u.Fear}";
        }
        static string Rds(int n) => n == 1 ? "1 round" : n + " rounds";
        static string Signed(int n) => (n > 0 ? "+" : "") + n;
        static readonly Dictionary<Stat, string> StatName = new Dictionary<Stat, string>
            { [Battle.Stat.P] = "Power", [Battle.Stat.E] = "Energy", [Battle.Stat.S] = "Speed", [Battle.Stat.C] = "Charm" };
        public void Say(Unit u, IEnumerable<string> lines) { foreach (var l in lines) Log.Add(new LogEntry { Unit = u, Text = l }); }

        // ================================================================ dice, Calamities, Enhancements
        /// <summary>Rolls dice for u (toward t) and shows them, like DiceMath.Sum: same rolls in the same order.</summary>
        int RollShow(Unit u, Unit t, IEnumerable<DiceSpec> list, string label)
        {
            var faces = DiceMath.Faces(Dice, list);
            Rolled?.Invoke(new RollShown { Attacker = u, Target = t, Faces = faces, Damage = true, Label = label });
            return faces.Sum(f => f.value);
        }

        /// <summary>After each D20 (Lucky's Fate's Favor rerolls a low one): the unit, the roll, the lines; returns the roll to use.</summary>
        public Func<Unit, int, List<string>, int> AfterD20;
        /// <summary>In place of a Calamity (Wise rolls twice, Lucky adds an Enhancement); null = the usual one.</summary>
        public Func<Unit, string> CalamityHook;
        /// <summary>Before a hurt lands (Agile's Dodge): the target, the damage, who did it, the notes so far; true = it doesn't land.</summary>
        public Func<Unit, int, Unit, List<string>, bool> BeforeHurt;

        public int RollD20(Unit u, List<string> lines) { int r = RollD20Base(u, lines); return AfterD20 != null ? AfterD20(u, r, lines) : r; }

        /// <summary>d20(): Lucky Star, the Die Curse and the Die Blessing included.</summary>
        public int RollD20Base(Unit u, List<string> lines)
        {
            int r = Dice.Roll(20);
            if (r == 1 && u.Fx.Lucky > 0) { u.Fx.Lucky--; lines.Add($"Lucky Star: {u.Name} rerolls the 1."); r = Dice.Roll(20); }
            if (u.Fx.Curse) { u.Fx.Curse = false; if (r >= 2 && r <= 9) { lines.Add($"{RulesData.CalamityName(1)} turns the {r} into a 1."); r = 1; } }
            if (u.Fx.Bless) { u.Fx.Bless = false; if (r >= 11 && r <= 19) { lines.Add($"{RulesData.EnhancementName(12)} turns the {r} into a 20."); r = 20; } }
            return r;
        }

        public string Calamity(Unit u) => CalamityHook?.Invoke(u) ?? Calamity(u, null);

        /// <summary>A Calamity: <paramref name="forced"/> is the number when it was already rolled (Foresight's kept roll).</summary>
        public string Calamity(Unit u, int? forced)
        {
            int n = forced ?? Dice.Roll(12);
            Rolled?.Invoke(new RollShown { Attacker = u, Target = u, Faces = new List<(int, int)> { (12, n) }, Fumble = true, Label = "Calamity" });
            string name = RulesData.CalamityName(n), text = RulesData.CalamityText(n);   // the words: docs/calamities.md
            // the D12 blended with I Crit You Not's tables (N8, Nov 24): Weapon Broken, a random cooldown, stats, Life
            var notes = new List<string>();
            switch (n)
            {
                case 1: u.Fx.Curse = true; break;
                case 2: u.RoleDamage -= 2; break;
                case 3: u.Fx.Ankle = 2; break;
                case 4: { int i = Dice.Roll(u.Cooldown.Length) - 1; if (i < u.Cooldown.Length) u.Cooldown[i] += 2; break; }   // gremlins have no abilities: the roll still happens
                case 5: u.Fx.Winded = true; break;
                case 6: u.Fx.Exposed = true; break;
                case 7: u.St[u.Main] -= 1; notes.AddRange(Hurt(u, 1, null)); break;
                case 8: u.Fx.Fumble = true; break;
                case 9: notes.AddRange(Hurt(u, 3, null)); break;
                case 10: u.Def -= 1; break;
                case 11: u.St.S -= 1; break;
                default: u.St.P -= 1; u.St.E -= 1; u.St.S -= 1; u.St.C -= 1; notes.AddRange(Hurt(u, 3, null)); break;
            }
            return $"Calamity {n}, {name}: {u.Name} {text}.{(notes.Count > 0 ? " " + string.Join(" · ", notes) + "." : "")}";
        }

        public string Enhancement(Unit u)
        {
            int n = Dice.Roll(12);
            Rolled?.Invoke(new RollShown { Attacker = u, Target = u, Faces = new List<(int, int)> { (12, n) }, Crit = true, Label = "Enhancement" });
            string name = RulesData.EnhancementName(n), text = RulesData.EnhancementText(n);
            switch (n)
            {
                case 1: HealUnit(u, Dice.Roll(6) + Stat(u, Battle.Stat.E)); break;
                case 2: u.Fx.Fleet = 2; break;
                case 3: u.Fx.Keen = true; break;
                case 4: u.Max += 2; HealUnit(u, 2); break;
                case 5: u.Def++; break;
                case 6: for (int i = 0; i < u.Cooldown.Length; i++) u.Cooldown[i] = 0; break;
                case 7: u.Fx.Rally = true; break;
                case 8: u.Fx.Far = 2; break;
                case 9: u.St[u.Main] += 1; HealUnit(u, 3); break;
                case 10: u.St.P += 1; u.St.E += 1; u.St.S += 1; u.St.C += 1; break;
                case 11: if (Current == u) u.Actions++; break;
                default: u.Fx.Bless = true; break;
            }
            return $"Enhancement {n}, {name}: {u.Name} {text}.";
        }

        // ================================================================ combat core
        public bool Flanked(Unit t, Unit att)
        {
            var adj = Units.Where(x => x.Alive && x.Team == att.Team && Dist(x, t) == 1).ToList();
            if (adj.Count < 2) return false;
            var N = Grid.Neighbors(t.Pos);
            var idx = adj.Select(f => N.IndexOf(f.Pos)).ToList();
            return idx.Any(i => idx.Contains((i + 3) % 6));
        }

        public Modifiers Mods(Unit att, Unit tgt, Stat? statKey, StrikeSpec o = null)
        {
            o = o ?? new StrikeSpec();
            var m = new Modifiers();
            void Add(int n, string label) { if (n != 0) { m.Sum += n; m.Parts.Add(Signed(n) + " " + label); } }
            if (statKey.HasValue) Add(Stat(att, statKey.Value), StatName[statKey.Value]);
            Add(o.HitMod, o.HitLabel ?? "ability");
            if (Grid.Terrain(att.Pos).High && !Grid.Terrain(tgt.Pos).High) Add(1, "high ground");
            if (att.Fx.HitUp.HasValue) Add(att.Fx.HitUp.Value.Value, "rallied");
            if (att.Fx.Hit.HasValue) Add(att.Fx.Hit.Value.Value, "shaken");
            if (att.Fx.Rally) Add(1, RulesData.EnhancementName(7));
            if (att.Fx.Fumble) Add(-3, RulesData.CalamityName(8));
            if (Flanked(tgt, att)) Add(2, "flanking");
            if (tgt.Fx.Mark.HasValue && tgt.Team != att.Team) Add(2, "Marked");
            if (o.AllyBonus != 0 && AlliesOf(att).Any(a => a != att && Dist(a, tgt) == 1)) Add(o.AllyBonus, "ally close");
            Add(-FearPen(att), "Fear"); if (tgt.Team != att.Team && FearPen(tgt) >= 2) Add(1, "afraid");
            if (MoreHitMods != null) foreach (var (n, label) in MoreHitMods(att, tgt)) Add(n, label);
            m.Def = tgt.Def;
            void DAdd(int n, string label) { if (n != 0) { m.Def += n; m.DefParts.Add(Signed(n) + " " + label); } }
            if (tgt.Fx.DefUp.HasValue) DAdd(tgt.Fx.DefUp.Value.Value, "guarded");
            if (tgt.Fx.Def.HasValue) DAdd(tgt.Fx.Def.Value.Value, "weakened");
            if (!o.NoCover && Dist(att, tgt) > 1 && Grid.SightLine(att.Pos, tgt.Pos).Cover) DAdd(2, "cover");
            if (tgt.Fx.Exposed) DAdd(-2, "knocked down");
            return m;
        }

        /// <summary>Chance to hit, 0.05 to 0.95 (more if the ability crits early). hitP in the prototype.</summary>
        public double HitChance(Unit att, Unit tgt, StrikeSpec sp)
        {
            var m = Mods(att, tgt, sp.StatKey, sp);
            int need = m.Def - m.Sum;
            int crit = sp.CritMin > 0 ? sp.CritMin : 20;
            return Math.Max(Math.Max(1, 21 - crit), Math.Min(19, 20 - need)) / 20.0;
        }

        public int HealUnit(Unit t, int n) { int before = t.Life; t.Life = Math.Min(t.Max, t.Life + n); return t.Life - before; }

        public List<string> Hurt(Unit t, int n, Unit src)
        {
            var notes = new List<string>(); bool was = t.Alive;
            if (BeforeHurt != null && BeforeHurt(t, n, src, notes)) return notes;
            if (src != null && src.Team != t.Team) t.LastHitBy = src;
            t.Life = Math.Max(0, t.Life - n);
            if (t.Life == 0)
            {
                t.Alive = false; t.Out = "ko"; notes.Add($"{t.Name} is inspired and gives up");
                if (was) foreach (var u in Units) if (u.Alive) { var f = AddFear(u, u.Team == t.Team ? 1 : -1); if (f != null) notes.Add(f); }   // an ally down shakes you; a foe down steadies you
            }
            if (src != null && src.Alive && t.Fx.Thorns > 0)
            {
                int d = DiceMath.Sum(Dice, new[] { new DiceSpec(t.Fx.ThornsN > 0 ? t.Fx.ThornsN : 1, 6) });
                notes.Add($"thorns sting {src.Name} for {d}");
                notes.AddRange(Hurt(src, d, null));
            }
            AfterHurt?.Invoke(t, n, src, was, notes);
            return notes;
        }

        string Barbs(Unit att)
        {
            if (att.Fx.BarbsDice == null) return null;
            int d = DiceMath.Sum(Dice, att.Fx.BarbsDice); var n = Hurt(att, d, null);
            return $"Thorned Bulwark bites {att.Name} for {d}{(n.Count > 0 ? " · " + string.Join(" · ", n) : "")}.";
        }

        /// <summary>One attack, or several for multi-hit abilities. strike() in the prototype.</summary>
        public StrikeResult Strike(Unit att, Unit tgt, StrikeSpec sp)
        {
            var res = new StrikeResult();
            int hits = sp.Hits > 0 ? sp.Hits : 1, critMin = sp.CritMin > 0 ? sp.CritMin : 20;
            for (int i = 0; i < hits; i++)
            {
                if (!tgt.Alive || !att.Alive) break;
                var b = Barbs(att); if (b != null) res.Lines.Add(b);
                if (!att.Alive) break;
                var m = Mods(att, tgt, sp.StatKey, sp);
                int r = RollD20(att, res.Lines);
                att.Fx.Fumble = false;
                int total = r + m.Sum;
                bool crit = r != 1 && r >= critMin, hit = sp.Sure || (r != 1 && (crit || total > m.Def));
                Rolled?.Invoke(new RollShown { Attacker = att, Target = tgt, Faces = new List<(int, int)> { (20, r) }, Crit = crit, Fumble = r == 1 && !sp.Sure, Label = sp.Dice == null ? "roll" : "to hit" });
                string line = $"{sp.Label} → {tgt.Name}: rolled {r}{(m.Parts.Count > 0 ? " " + string.Join(" ", m.Parts) : "")} = {total} vs Defense {m.Def}{(m.DefParts.Count > 0 ? " (" + string.Join(", ", m.DefParts) + ")" : "")}";
                tgt.Fx.Exposed = false;
                if (r == 1 && !sp.Sure)
                {   // a natural 1: a miss and the Calamity (bosses roll no Calamities or Enhancements)
                    res.Lines.Add(line + " · natural 1, miss"); if (!att.Boss) res.Lines.Add(Calamity(att));
                    continue;
                }
                if (!hit) { res.Lines.Add(line + " · miss"); continue; }
                res.Hit = true;
                if (sp.Dice == null) { res.Lines.Add(line + " · " + (crit ? "CRIT" : "it works")); if (crit && !att.Boss) res.Lines.Add(Enhancement(att)); continue; }
                var dice = sp.Dice.ToList();
                if (att.Fx.Keen) dice[0] = dice[0].Plus(1);
                if (sp.ExtraDie != 0) dice[0] = dice[0].Plus(sp.ExtraDie);
                if (crit) dice = DiceMath.Crit(dice);
                int add = (sp.DmgStat.HasValue ? Stat(att, sp.DmgStat.Value) : 0) + sp.Bonus
                    + (att.Fx.DmgUp?.Value ?? 0) - (att.Fx.Weak?.Value ?? 0);
                var faces = DiceMath.Faces(Dice, dice);
                if (r == 20)
                {   // a natural 20: the crit's first set of dice show their highest faces (maximum damage); the extra crit dice still roll
                    int k = 0;
                    foreach (var d in dice) for (int j = 0; j < d.Count; j++, k++) if (j < d.Count / 2) faces[k] = (faces[k].sides, faces[k].sides);
                }
                Rolled?.Invoke(new RollShown { Attacker = att, Target = tgt, Faces = faces, Damage = true, Crit = crit, Label = "damage" });
                int dmg = Math.Max(1, faces.Sum(f => f.value) + add);
                string gnote = "";
                if (tgt.Fx.Guard && dmg > 1) { dmg -= 1; tgt.Fx.Guard = false; gnote = " (Defend took 1 off)"; }
                var notes = Hurt(tgt, dmg, att);
                if (r == 20) { var f = AddFear(tgt, 1); if (f != null) notes.Add(f); }   // a natural 20 shakes whoever it lands on
                res.Lines.Add(line + $" · {(crit ? (r == 20 ? "NATURAL 20, max damage! " : "CRIT! ") : "Hit, ")}{dmg} damage{gnote}{(notes.Count > 0 ? " · " + string.Join(" · ", notes) : "")}");
                if (crit && !att.Boss) res.Lines.Add(Enhancement(att));
            }
            return res;
        }

        public StrikeSpec WeaponSpec(Unit u) => new StrikeSpec
        { Label = u.Weapon, Dice = u.WeaponDice != null ? new List<DiceSpec>(u.WeaponDice) : new List<DiceSpec> { new DiceSpec(1, 6) }, StatKey = u.Main, DmgStat = u.Main, Bonus = u.RoleDamage };

        // ================================================================ effects
        public List<string> ApplyOn(Unit src, Unit t, OnHit on)
        {
            var n = new List<string>(); if (on == null || !t.Alive) return n;
            var fx = t.Fx;
            if (on.Weak is Timed wk) { fx.Weak = TimedFor(t, wk); n.Add($"deals {wk.Value} less for {Rds(wk.Rounds)}"); }
            if (on.Hit is Timed h) { fx.Hit = TimedFor(t, h); n.Add($"{h.Value} to hit for {Rds(h.Rounds)}"); }
            if (on.Def is Timed d) { fx.Def = TimedFor(t, d); n.Add($"{d.Value} Defense for {Rds(d.Rounds)}"); }
            if (on.Dot is Timed dot) { fx.Dot = TimedFor(t, dot); n.Add($"loses {dot.Value} Life a turn for {dot.Rounds} turns"); }
            if (on.HeldDice != null) { fx.HeldDice = on.HeldDice; fx.HeldRounds = on.HeldRounds; fx.Root = Math.Max(fx.Root, on.HeldRounds); n.Add($"held for {Rds(on.HeldRounds)} ({DiceMath.Text(on.HeldDice)} each turn)"); }
            if (on.Root > 0) { fx.Root = Math.Max(fx.Root, on.Root); n.Add($"can’t move for {Rds(on.Root)}"); }
            if (on.Stun > 0) { fx.Stun = Math.Max(fx.Stun, on.Stun); n.Add(on.Stun > 1 ? $"can’t act for {on.Stun} turns" : "loses the next turn"); }
            if (on.Last) { fx.Last = true; n.Add("acts last next round"); }
            if (on.Exposed) { fx.Exposed = true; n.Add("knocked down (next attack on it +2)"); }
            if (on.Slow is Timed sl) { fx.Slow = sl; n.Add($"Speed -{sl.Value}"); }
            if (on.Move is Timed mv) { fx.Move = TimedFor(t, mv); n.Add($"Move {mv.Value}"); }
            if (on.Charm is Timed ch) { fx.Charm = TimedFor(t, ch); n.Add($"{ch.Value} Charm"); }
            if (on.Talk > 0) { fx.Talk += on.Talk; n.Add($"+{on.Talk} to Talk it down"); }
            if (on.BarbsDice != null) { fx.BarbsDice = on.BarbsDice; fx.BarbsRounds = on.BarbsRounds; n.Add($"each attack it makes costs it {DiceMath.Text(on.BarbsDice)}"); }
            if (on.Mark > 0) { fx.Mark = TimedFor(t, new Timed(2, on.Mark)); n.Add($"Marked for {Rds(on.Mark)} (allies +2 to hit it)"); }
            if (on.Knock > 0) n.Add(Shove(src, t, on.Knock, +1));
            if (on.Pull > 0) n.Add(Shove(src, t, on.Pull, -1));
            return n.Where(s => !string.IsNullOrEmpty(s)).ToList();
        }

        /// <summary>Push (dir +1) or pull (dir -1) a unit, one hex at a time.</summary>
        public string Shove(Unit src, Unit t, int steps, int dir)
        {
            int moved = 0;
            for (int s = 0; s < steps; s++)
            {
                int d0 = Dist(src, t);
                var N = Grid.Neighbors(t.Pos).Where(h => HexGrid.Distance(src.Pos, h) == d0 + dir && !Grid.Terrain(h).Block && Occupied(h) == null && h != src.Pos).ToList();
                if (N.Count == 0) break;
                t.Pos = N[0]; moved++;
            }
            return moved > 0 ? $"{(dir > 0 ? "pushed back" : "pulled in")} {moved} hex{(moved > 1 ? "es" : "")}"
                : dir > 0 ? "can’t be pushed (something solid is behind)" : "can’t be pulled";
        }

        public string Cleanse(Unit t)
        {
            var fx = t.Fx; bool any = false;
            if (fx.Dot.HasValue) { fx.Dot = null; any = true; }
            if (fx.HeldDice != null) { fx.HeldDice = null; fx.HeldRounds = 0; any = true; }
            if (fx.Root > 0) { fx.Root = 0; any = true; }
            if (fx.Weak.HasValue) { fx.Weak = null; any = true; }
            if (fx.Charm.HasValue) { fx.Charm = null; any = true; }
            if (fx.BarbsDice != null) { fx.BarbsDice = null; fx.BarbsRounds = 0; any = true; }
            if (fx.Slow.HasValue) { fx.Slow = null; any = true; }
            if (fx.Exposed) { fx.Exposed = false; any = true; }
            if (fx.Hit is Timed h && h.Value < 0) { fx.Hit = null; any = true; }
            if (fx.Def is Timed d && d.Value < 0) { fx.Def = null; any = true; }
            if (fx.Move is Timed m && m.Value < 0) { fx.Move = null; any = true; }
            return any ? "their penalties" : "";
        }

        /// <summary>Heals and buffs from caster c onto t. buff() in the prototype.</summary>
        public List<string> Buff(Unit c, Unit t, Boon s)
        {
            if (s == null || !t.Alive) return new List<string>();
            var p = new List<string>();
            if (s.Heal.HasValue || s.HealFlat != 0)
            {
                int n = s.HealFlat != 0 ? s.HealFlat : RollShow(c, t, new[] { s.Heal.Value }, "heal") + (s.HealStat.HasValue ? Stat(c, s.HealStat.Value) : 0);
                p.Add($"heals {HealUnit(t, n)}");
            }
            if (s.Cleanse) { var had = Cleanse(t); if (had != "") p.Add("shakes off " + had); }
            if (s.DefUp is Timed du) { if (!t.Fx.DefUp.HasValue || t.Fx.DefUp.Value.Value <= du.Value) t.Fx.DefUp = TimedFor(t, du); p.Add($"+{du.Value} Defense for {Rds(du.Rounds)}"); }
            if (s.Def is Timed d) { t.Fx.Def = TimedFor(t, d); p.Add($"{d.Value} Defense until the next turn"); }
            if (s.DmgUp is Timed dm) { t.Fx.DmgUp = TimedFor(t, dm); p.Add($"+{dm.Value} damage for {Rds(dm.Rounds)}"); }
            if (s.HitUp is Timed hu) { t.Fx.HitUp = TimedFor(t, hu); p.Add($"+{hu.Value} to hit for {Rds(hu.Rounds)}"); }
            if (s.MoveUp is Timed mu) { t.Fx.MoveUp = TimedFor(t, mu); p.Add($"+{mu.Value} Move for {Rds(mu.Rounds)}"); }
            if (s.MoveNow != 0) { t.Fx.MoveNow = s.MoveNow; p.Add($"+{s.MoveNow} Move this turn"); }
            if (s.Thorns != 0) { t.Fx.Thorns = s.Thorns + (t == Current ? 1 : 0); t.Fx.ThornsN = s.ThornsN > 0 ? s.ThornsN : 1; p.Add($"wrapped in thorns ({t.Fx.ThornsN}d6) for {Rds(s.Thorns)}"); }
            return p.Count > 0 ? new List<string> { $"{t.Name}: {string.Join(", ", p)}." } : new List<string>();
        }

        public Unit MostHurt(Unit u, int R) =>
            AlliesOf(u).Where(x => Dist(x, u) <= R && x.Life < x.Max).OrderBy(a => (double)a.Life / a.Max).FirstOrDefault();

        // ================================================================ reach and targets
        public int MoveRange(Unit u)
        {
            if (u.Fx.Root > 0) return 0;
            return Math.Max(1, 3 + Stat(u, Battle.Stat.S) + u.Fx.Fleet - u.Fx.Ankle + (u.Fx.MoveUp?.Value ?? 0) + (u.Fx.Move?.Value ?? 0) + u.Fx.MoveNow);
        }
        public bool CanFreeMove(Unit u) => u.FreeMove && MoveRange(u) > 0;
        public Reach Reachable(Unit u, int budget) => Grid.Reachable(u.Pos, budget, h => Occupied(h, u) != null, u.Fx.Light);
        public bool InReach(Unit u, Unit f, int R) { int d = Dist(u, f); return d <= R && (d == 1 || Grid.SightLine(u.Pos, f.Pos).Ok); }
        public int WeaponRange(Unit u) => u.WeaponRange + (u.WeaponRange > 1 ? u.Fx.Far : 0);
        public List<Unit> WeaponTargets(Unit u) => EnemiesOf(u).Where(f => InReach(u, f, WeaponRange(u))).ToList();

        /// <summary>Where a leap or shadow step lands next to foe f, or null if it can't.</summary>
        public Hex? Landing(Unit u, Unit f, int n)
        {
            if (Dist(u, f) == 1) return u.Pos;
            Hex? best = null; int bd = 0;
            foreach (var h in Grid.Neighbors(f.Pos))
            {
                if (Grid.Terrain(h).Block || Occupied(h, u) != null) continue;
                int d = HexGrid.Distance(u.Pos, h);
                if (d <= n && (best == null || d < bd)) { best = h; bd = d; }
            }
            return best;
        }

        public List<Hex> FlyHexes(Unit u, int n)
        {
            var out_ = new List<Hex>();
            for (int r = 0; r < Grid.Rows; r++)
                for (int c = 0; c < Grid.Cols; c++)
                {
                    var h = new Hex(c, r); int d = HexGrid.Distance(u.Pos, h);
                    if (d >= 1 && d <= n && !Grid.Terrain(h).Block && Occupied(h) == null) out_.Add(h);
                }
            return out_;
        }

        public List<Unit> BurstFoes(Unit u, int radius, int max)
        {
            var f = EnemiesOf(u).Where(e => InReach(u, e, radius)).OrderBy(e => e.Life).ToList();
            return max > 0 ? f.Take(max).ToList() : f;
        }

        /// <summary>Units an ability can be used on. Flight picks a hex instead: see FlyHexes.</summary>
        public List<Unit> AbilityTargets(Unit u, AbilityData a)
        {
            switch (a.Kind)
            {
                case "self": case "aura": return new List<Unit> { u };
                case "burst": return BurstFoes(u, a.Radius, a.Max).Count > 0 ? new List<Unit> { u } : new List<Unit>();
                case "attacks": return WeaponTargets(u);
                case "ally": return AlliesOf(u).Where(x => Dist(u, x) <= a.Range).ToList();
                case "fly": return new List<Unit>();
            }
            int R = a.Range > 1 ? a.Range + u.Fx.Far : a.Range;
            if (a.Leap > 0 || a.Blink > 0) return EnemiesOf(u).Where(f => Landing(u, f, a.Leap > 0 ? a.Leap : a.Blink) != null).ToList();
            return EnemiesOf(u).Where(f => InReach(u, f, R)).ToList();
        }

        public bool AbilityReady(Unit u, int i) => !u.AbilityUsed && u.Cooldown[i] == 0;

        int FamReady(Unit u, string fam) { for (int i = 0; i < u.Abilities.Length; i++) if (u.Abilities[i].Fam == fam) return u.Cooldown[i] == 0 ? i : -1; return -1; }

        public List<ComboOption> ComboList(Unit u)
        {
            var out_ = new List<ComboOption>();
            foreach (var C in Rules.Combos)
                for (int s = 0; s < 2; s++)
                {
                    if (u.AbilityUsed) continue;
                    int i = FamReady(u, C.Pair[s]); if (i < 0) continue;
                    foreach (var p in AlliesOf(u))
                    {
                        if (p == u || p.Fx.Stun > 0 || p.Spent || Dist(p, u) > 4) continue;
                        int j = FamReady(p, C.Pair[1 - s]); if (j >= 0) out_.Add(new ComboOption { Combo = C, Partner = p, I = i, J = j });
                    }
                }
            return out_;
        }

        Unit HolderOf(Unit u, ComboOption K, string slot) => u.Abilities[K.I].Fam == slot ? u : K.Partner;

        public List<Unit> ComboTargets(Unit u, ComboOption K)
        {
            var C = K.Combo;
            if (C.Kind == "party") return new List<Unit> { u };
            if (C.Kind == "guard") return new List<Unit> { HolderOf(u, K, C.Holder) };
            if (C.Kind == "burst") return BurstFoes(u, C.Radius, C.Max).Count > 0 ? new List<Unit> { u } : new List<Unit>();
            if (C.Kind == "lifelight") return AlliesOf(u).Where(x => Dist(u, x) <= C.Range && x.Life < x.Max).ToList();
            int R = C.Range > 1 ? C.Range + u.Fx.Far : 1;
            return EnemiesOf(u).Where(f =>
            {
                if (C.AdjTo != null) return Dist(HolderOf(u, K, C.AdjTo), f) == 1;
                if (C.AdjEither) return Dist(u, f) == 1 || Dist(K.Partner, f) == 1;
                return InReach(u, f, R) && Dist(K.Partner, f) <= 6;
            }).ToList();
        }

        string TerrainNote(Hex h)
        {
            var t = Grid.Terrain(h);
            return t.Cover ? " (into the trees: cover +2)" : t.High ? " (onto the hill: +1 to hit from above)" : "";
        }

        /// <summary>Only the cover, high ground and distance parts of the CPU's spot score (the fixed-policy fixtures use this).</summary>
        public double SimpleSpotValue(Unit u, Hex h)
        {
            var t = Grid.Terrain(h); var foes = EnemiesOf(u);
            double v = (t.Cover ? 1.2 : 0) + (t.High ? 0.8 : 0);
            if (foes.Count > 0) v -= 0.35 * foes.Min(f => HexGrid.Distance(h, f.Pos));
            return v;
        }

        // ================================================================ doing things
        public List<string> Perform(Unit u, AbilityData a, Unit tgt, Hex? spot = null)
        {
            int idx = Array.IndexOf(u.Abilities, a); if (idx >= 0) u.Cooldown[idx] = Rules.TierCooldown[a.Tier] + 1;
            u.AbilityUsed = true;
            var L = new List<string>();
            if (a.Kind == "burst")
            {
                L.Add(a.Name);
                foreach (var f in BurstFoes(u, a.Radius, a.Max))
                {
                    var res = Strike(u, f, new StrikeSpec { Label = a.Name, Dice = new List<DiceSpec> { a.Dmg.Value }, StatKey = a.Stat, DmgStat = a.Stat });
                    L.AddRange(res.Lines);
                    if (res.Hit && f.Alive && a.On != null) { var n = ApplyOn(u, f, a.On); if (n.Count > 0) L.Add($"{f.Name}: {string.Join(", ", n)}."); }
                }
            }
            else if (a.Kind == "self" || a.Kind == "aura")
            {
                var grp = a.Kind == "self" ? new List<Unit> { u } : AlliesOf(u).Where(x => Dist(x, u) <= a.Radius).ToList();
                L.Add(a.Name);
                foreach (var t in grp) L.AddRange(Buff(u, t, a.Self));
            }
            else if (a.Kind == "ally")
            {
                L.Add($"{a.Name} → {(tgt == u ? "self" : tgt.Name)}");
                L.AddRange(Buff(u, tgt, a.Self));
            }
            else if (a.Kind == "fly")
            {
                var h = spot ?? throw new ArgumentException(a.Name + " needs a hex");
                u.Pos = h;
                var note = TerrainNote(h).Trim();
                L.Add($"{a.Name}: {u.Name} flies {(note != "" ? note : "to a new spot")}.");
                if (a.Self != null) L.AddRange(Buff(u, u, a.Self));
                if (a.Shot.HasValue)
                {
                    var T = WeaponTargets(u).OrderBy(x => x.Life).FirstOrDefault();
                    if (T != null) L.AddRange(Strike(u, T, new StrikeSpec { Label = "Free shot", Dice = new List<DiceSpec> { a.Shot.Value }, StatKey = a.ShotStat, DmgStat = a.ShotStat }).Lines);
                    else L.Add("No foe in range for the free shot.");
                }
            }
            else if (a.Kind == "attacks")
            {
                L.Add(a.Name);
                for (int k = 0; k < a.N && tgt.Alive && u.Alive; k++)
                {
                    int kk = k;
                    var sp = WeaponSpec(u).With(s => { s.Label = u.Weapon + " " + (kk + 1); s.HitMod = a.HitMod; s.HitLabel = a.Name; s.ExtraDie = a.ExtraDie; });
                    L.AddRange(Strike(u, tgt, sp).Lines);
                }
            }
            else
            {
                if (a.Leap > 0 || a.Blink > 0)
                {
                    var land = Landing(u, tgt, a.Leap > 0 ? a.Leap : a.Blink);
                    if (land.HasValue && land.Value != u.Pos) { u.Pos = land.Value; L.Add($"{u.Name} {(a.Leap > 0 ? "leaps" : "steps through the shadows")} next to {tgt.Name}."); }
                }
                var res = Strike(u, tgt, new StrikeSpec
                {
                    Label = a.Name, Dice = a.Dmg.HasValue ? new List<DiceSpec> { a.Dmg.Value } : null, StatKey = a.Stat, DmgStat = a.Stat,
                    Hits = a.Hits, HitMod = a.HitMod, HitLabel = a.Name, CritMin = a.CritMin, NoCover = a.NoCover, AllyBonus = a.AllyBonus,
                });
                L.AddRange(res.Lines);
                if (res.Hit && tgt.Alive && a.On != null) { var n = ApplyOn(u, tgt, a.On); if (n.Count > 0) L.Add($"{tgt.Name}: {string.Join(", ", n)}."); }
                if (res.Hit && a.MendAlly.HasValue) { var m = MostHurt(u, 4); if (m != null) L.AddRange(Buff(u, m, new Boon { Heal = a.MendAlly })); }
                if (a.Self != null) { var s = a.Self.Clone(); if (!res.Hit) { s.Heal = null; s.HealStat = null; } L.AddRange(Buff(u, u, s)); }
                if (a.FadeAfter > 0 && u.Alive)
                {
                    Hex? best = null; double bv = 0;
                    foreach (var h in FlyHexes(u, a.FadeAfter))
                    {
                        double v = SpotValue(u, h) - (EnemiesOf(u).Any(e => HexGrid.Distance(e.Pos, h) == 1) ? 2 : 0);
                        if (best == null || v > bv) { best = h; bv = v; }
                    }
                    if (best.HasValue) { u.Pos = best.Value; var note = TerrainNote(best.Value); L.Add($"{u.Name} vanishes and reappears{(note != "" ? note : " a few hexes away")}."); }
                }
            }
            return L;
        }

        public List<string> PerformCombo(Unit u, ComboOption K, Unit t)
        {
            var C = K.Combo; var partner = K.Partner;
            u.Cooldown[K.I] = Rules.TierCooldown[u.Abilities[K.I].Tier] + 1;
            partner.Cooldown[K.J] = Rules.TierCooldown[partner.Abilities[K.J].Tier] + 1;
            u.AbilityUsed = true;
            bool already = Order.IndexOf(partner) < Turn;
            partner.Spent = true;
            var L = new List<string> { $"Combo: {C.Name} · {u.Abilities[K.I].Name} + {partner.Name}’s {partner.Abilities[K.J].Name}" };
            var team = new StrikeSpec { StatKey = u.Main, HitMod = 2, HitLabel = "teamwork", Label = C.Name, Dice = C.Dice };
            if (C.Kind == "party")
            {
                int n = RollShow(u, u, C.Heal, "heal") + Stat(u, u.Main);
                foreach (var x in AlliesOf(u)) L.AddRange(Buff(u, x, new Boon { HealFlat = n, DefUp = C.Self.DefUp }));
            }
            else if (C.Kind == "guard") L.AddRange(Buff(u, t, C.Self));
            else if (C.Kind == "burst")
            {
                foreach (var f in BurstFoes(u, C.Radius, C.Max))
                {
                    var res = Strike(u, f, team);
                    L.AddRange(res.Lines);
                    if (res.Hit && f.Alive && C.On != null) { var n = ApplyOn(u, f, C.On); if (n.Count > 0) L.Add($"{f.Name}: {string.Join(", ", n)}."); }
                }
                if (C.AuraSelf != null) foreach (var x in AlliesOf(u).Where(x => Dist(x, u) <= C.AuraRadius)) L.AddRange(Buff(u, x, C.AuraSelf));
            }
            else if (C.Kind == "lifelight")
            {
                L.AddRange(Buff(u, t, new Boon { HealFlat = RollShow(u, t, C.Heal, "heal") }));
                var f = t.LastHitBy;
                if (f != null && f.Alive)
                {
                    int d = RollShow(u, f, C.Payback, "payback"); var n = Hurt(f, d, null);
                    L.Add($"The light lashes {f.Name} for {d}{(n.Count > 0 ? " · " + string.Join(" · ", n) : "")}.");
                }
            }
            else
            {
                var res = Strike(u, t, team.With(s => { s.CritMin = C.CritMin; s.Sure = C.Sure; s.Hits = C.Hits; }));
                L.AddRange(res.Lines);
                if (res.Hit && t.Alive && C.On != null) { var n = ApplyOn(u, t, C.On); if (n.Count > 0) L.Add($"{t.Name}: {string.Join(", ", n)}."); }
            }
            L.Add($"{partner.Name} gives {(already ? "their next turn" : "their turn this round")} to the Combo.");
            return L;
        }

        // ================================================================ rounds and turns
        public List<string> StartOfTurn(Unit u)
        {
            var L = new List<string>();
            if (u.Fx.Dot is Timed dot) { var n = Hurt(u, dot.Value, null); L.Add($"Poison: loses {dot.Value} Life{(n.Count > 0 ? " · " + string.Join(" · ", n) : "")}."); }
            if (u.Alive && u.Fx.HeldDice != null) { int d = DiceMath.Sum(Dice, u.Fx.HeldDice); var n = Hurt(u, d, null); L.Add($"Held tight: takes {d}{(n.Count > 0 ? " · " + string.Join(" · ", n) : "")}."); }
            return L;
        }

        static Timed? Tick(Timed? t) { if (!t.HasValue) return null; var v = t.Value; v.Rounds--; return v.Rounds <= 0 ? (Timed?)null : v; }

        /// <summary>The current unit's turn is over without a log line (Farluck's gremlins after a nibble).</summary>
        public void EndTurnQuietly(Unit u) { EndTurnTick(u); TurnDone = true; }

        public void EndTurnTick(Unit u)
        {
            var fx = u.Fx;
            fx.Hit = Tick(fx.Hit); fx.Weak = Tick(fx.Weak); fx.Def = Tick(fx.Def); fx.Dot = Tick(fx.Dot); fx.DefUp = Tick(fx.DefUp);
            fx.HitUp = Tick(fx.HitUp); fx.DmgUp = Tick(fx.DmgUp); fx.MoveUp = Tick(fx.MoveUp); fx.Move = Tick(fx.Move);
            fx.Charm = Tick(fx.Charm); fx.Mark = Tick(fx.Mark);
            if (fx.Thorns > 0) fx.Thorns--;
            if (fx.Root > 0) fx.Root--;
            if (fx.HeldDice != null && --fx.HeldRounds <= 0) { fx.HeldDice = null; fx.HeldRounds = 0; }
            if (fx.BarbsDice != null && --fx.BarbsRounds <= 0) { fx.BarbsDice = null; fx.BarbsRounds = 0; }
            fx.Exposed = false; fx.MoveNow = 0;
            for (int i = 0; i < u.Cooldown.Length; i++) u.Cooldown[i] = Math.Max(0, u.Cooldown[i] - 1);
            AfterTurnTick?.Invoke(u);
        }

        /// <summary>Starts a round: d20 + Speed for each living unit (minus Slow, "acts last" pushed back 40, tiny random tiebreak).
        /// A natural 1 on the Speed roll brings a Calamity and a natural 20 an Enhancement (N8, Dec 3); then two or more foes
        /// crowding a Keeper raise its Fear.</summary>
        public void NextRound()
        {
            Round++;
            var rolls = new List<(Unit u, int d, double s)>();
            foreach (var u in Units.Where(x => x.Alive))
            {   // the same rolls in the same order as before: the d20, then the tiny tiebreak
                int r = Dice.Roll(20);
                rolls.Add((u, r, r + Stat(u, Battle.Stat.S) - (u.Fx.Slow?.Value ?? 0) - (u.Fx.Last ? 40 : 0) + Dice.Next()));
                Rolled?.Invoke(new RollShown { Attacker = u, Target = u, Faces = new List<(int, int)> { (20, r) }, Speed = true, Label = $"speed {Signed(Stat(u, Battle.Stat.S) - (u.Fx.Slow?.Value ?? 0))}" });
            }
            Order = rolls.OrderByDescending(x => x.s).Select(x => x.u).ToList();
            foreach (var u in Order) { u.Fx.Last = false; u.Fx.Slow = Tick(u.Fx.Slow); }
            Turn = -1;
            Log.Add(new LogEntry { Text = $"Round {Round}: {string.Join(", ", Order.Select(u => u.Name))}." });
            foreach (var (u, d, _) in rolls)
                if ((d == 1 || d == 20) && !u.Boss)
                {
                    Log.Add(new LogEntry { Text = $"{u.Name} rolls a natural {d} for Speed." });
                    Log.Add(new LogEntry { Text = d == 20 ? Enhancement(u) : Calamity(u) });
                }
            foreach (var u in Units)
                if (u.Alive && EnemiesOf(u).Count(e => Dist(e, u) == 1) >= 2) { var f = AddFear(u, 1); if (f != null) Log.Add(new LogEntry { Text = $"Crowded by foes: {f}." }); }
        }

        /// <summary>
        /// Moves on to the next unit that can act and readies it (2 actions and a free Move), starting a new round when
        /// needed (call it to start the bout, and again whenever TurnDone is true). Turns lost to poison, stun or a Combo are logged and skipped. Returns null when the bout is over.
        /// </summary>
        public Unit Advance()
        {
            TurnDone = false;
            while (true)
            {
                if (CheckEnd()) return null;
                Turn++;
                if (Turn >= Order.Count) { if (BeforeRound != null && BeforeRound()) return null; NextRound(); continue; }
                var u = Order[Turn];
                if (!u.Alive) continue;
                var pre = StartOfTurn(u);
                string skip = null;
                if (!u.Alive) skip = "";
                else if (u.Fx.Stun > 0) { u.Fx.Stun--; skip = "Can’t act this turn."; }
                else if (u.Spent) { u.Spent = false; skip = "Gave this turn to a Combo."; }
                if (skip != null) { if (skip != "") pre.Add(skip); Say(u, pre); EndTurnTick(u); continue; }
                u.Actions = 2; u.FreeMove = true; u.AbilityUsed = false; u.Fx.Guard = false;
                if (u.Fx.Winded) { u.Actions = 1; u.Fx.Winded = false; pre.Add($"{RulesData.CalamityName(5)}: only 1 action this turn."); }
                Say(u, pre);
                return u;
            }
        }

        public string Winner { get; private set; }

        /// <summary>Ends the bout now (Farluck's garden: the plots lasted 4 rounds).</summary>
        public void EndBout(string winner) { Over = true; Winner = winner; }

        public bool CheckEnd()
        {
            if (Over) return true;
            var teams = Units.Select(u => u.Team).Distinct().ToList();
            var standing = teams.Where(t => Units.Any(u => u.Team == t && u.Alive)).ToList();
            if (standing.Count > 1) return false;
            Over = true; Winner = standing.FirstOrDefault();
            return true;
        }

        // ================================================================ actions (the current unit's turn)
        /// <summary>True once the current unit has nothing left to do; call Advance.</summary>
        public bool TurnDone { get; private set; }

        void Check(Unit u) { if (u != Current || Over || TurnDone) throw new InvalidOperationException("not " + u.Name + "'s turn"); }
        void NeedAction(Unit u) { Check(u); if (u.Actions <= 0) throw new InvalidOperationException(u.Name + " has no actions left"); }

        List<string> Finish(Unit u, List<string> lines, int cost)
        {
            Say(u, lines);
            u.Actions -= cost;
            if (CheckEnd()) { EndTurnTick(u); return lines; }
            if (!u.Alive || (u.Actions <= 0 && !CanFreeMove(u))) { EndTurnTick(u); TurnDone = true; }
            return lines;
        }

        /// <summary>Walks u to a reachable hex. toward: say it like the computer does ("Moves 3 hexes toward Rival Whisper").</summary>
        public List<string> Move(Unit u, Hex to, bool toward = false)
        {
            Check(u);
            bool free = u.FreeMove;
            if (!free && u.Actions <= 0) throw new InvalidOperationException(u.Name + " has no actions left");
            var R = Reachable(u, MoveRange(u));
            if (!R.Contains(to)) throw new InvalidOperationException(u.Name + " can't reach " + to);
            int n = R.PathTo(to).Count;
            string what = $"{n} hex{(n > 1 ? "es" : "")}";
            if (toward)
            {
                var nearest = EnemiesOf(u).OrderBy(e => HexGrid.Distance(e.Pos, to)).FirstOrDefault();
                what = "Moves " + what + (nearest != null ? " toward " + nearest.Name : "");
            }
            u.Pos = to;
            if (free) u.FreeMove = false;
            return Finish(u, new List<string> { $"{(free ? "Free move" : "Moves again")}: {what}{TerrainNote(to)}." }, free ? 0 : 1);
        }

        public List<string> Attack(Unit u, Unit t)
        {
            NeedAction(u);
            if (!WeaponTargets(u).Contains(t)) throw new InvalidOperationException(t.Name + " is out of reach");
            return Finish(u, Strike(u, t, WeaponSpec(u)).Lines, 1);
        }

        public List<string> Defend(Unit u)
        {
            NeedAction(u);
            u.Fx.Guard = true;
            return Finish(u, new List<string> { $"Defend: the next hit on {u.Name} does 1 less damage." }, 1);
        }

        public List<string> UseAbility(Unit u, int i, Unit target = null, Hex? spot = null)
        {
            NeedAction(u);
            if (!AbilityReady(u, i)) throw new InvalidOperationException(u.Abilities[i].Name + " is resting");
            var a = u.Abilities[i];
            if (a.Kind == "fly") { if (spot == null || !FlyHexes(u, a.Fly).Contains(spot.Value)) throw new InvalidOperationException("can't fly there"); }
            else
            {
                if (a.Kind == "self" || a.Kind == "aura" || a.Kind == "burst") target = u;
                if (target == null || !AbilityTargets(u, a).Contains(target)) throw new InvalidOperationException(a.Name + " can't target that");
            }
            return Finish(u, Perform(u, a, target, spot), 1);
        }

        public List<string> UseCombo(Unit u, ComboOption K, Unit target = null)
        {
            NeedAction(u);
            var valid = ComboTargets(u, K);
            if (K.Combo.Instant) target = valid.FirstOrDefault();
            if (target == null || !valid.Contains(target)) throw new InvalidOperationException(K.Combo.Name + " can't target that");
            return Finish(u, PerformCombo(u, K, target), 1);
        }

        /// <summary>An action done outside the usual ones (a Farluck Feature): its lines, paid for like any action.</summary>
        public List<string> Act(Unit u, List<string> lines, int cost = 1) { NeedAction(u); return Finish(u, lines, cost); }

        /// <summary>Ends u's turn. quiet: no log line (the computer's turns just stop).</summary>
        public List<string> EndTurn(Unit u, bool quiet = false)
        {
            Check(u);
            var L = quiet ? new List<string>() : new List<string> { "Ends the turn." };
            if (!quiet) Say(u, L);
            EndTurnTick(u); TurnDone = true;
            return L;
        }
    }
}
