using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;

namespace LightKeeper.Core.Battle
{
    /// <summary>
    /// Farluck Farm's fights (farluck-battle.html, "Farluck Farm battle mode"): your Keeper alone at level 1 (one
    /// ability, no level 2 stat, the Role's starting Life) on the classic Sparring Field.
    /// <list type="bullet">
    /// <item>shed and well: three plague gremlins (6 Life, Defense 9, claws, Speed 1, no abilities).</item>
    /// <item>garden: defend 4 plots of 3 sprouts. Two gremlins start and two more arrive in round 2; a gremlin goes for
    /// the nearest plot and nibbles it (1 sprout) when it gets there. You win once the plots last 4 rounds.</item>
    /// <item>rotfang: Rotfang (22 Life, Defense 10, a 2d6 Rotting Bite at +1 to hit that leaves you Plagued, 1 Life a
    /// turn for 3 turns; a Screech every third round from round 2, -1 to hit for a round). Below half Life it calls two
    /// gremlins, once. The first time you drop below 10% Life, Cecil throws his salve: back to half your Life. A Hardy Keeper rolls
    /// D20 + 2 vs 12 to shake off the Plagued.</item>
    /// </list>
    /// The Creek Caves (mission 2) at level 2 (one ability, the level 2 stat, the Role's Life + its growth), with the cave's
    /// Fear on every roll: -1, -2 or -3 to yours at 3, 6 or 9, foes +1 to hit at 6; +1 every 3 rounds, +1 when a red cloak
    /// hits you, -1 when a foe is inspired. The Fear sigil's curse is -1 to hit more.
    /// <list type="bullet">
    /// <item>nest: two of Rotfang's kin in the Gremlin Nest.</item>
    /// <item>cloaks: two Red Cloaks (12 Life, Defense 10, Ember Lash 1d6 + Energy 2 at range 2) on the cave map by the
    /// Legion's seal (<see cref="CaveMap"/>): end a turn on a lava crack and it burns, 1 damage.</item>
    /// </list>
    /// Every number and line is the prototype's; FarluckFightParityTests replays its bouts.
    /// </summary>
    public sealed class FarluckFight
    {
        public sealed class Words { public string Title, Open, Win, WinText, Lose, Back; }
        public static readonly Dictionary<string, Words> Text = new Dictionary<string, Words>
        {
            ["shed"] = new Words { Title = "Battle at the seed shed", Open = "Plague gremlins burst out of the seed shed! Bring each one to 0 Life and it gives up and scurries off.",
                Win = "The gremlins scatter!", WinText = "Their fear melts away, and they scurry off into the fields, squeaking.", Lose = "The Castle Comet pulls you home. Your Pack stays behind by the shed.", Back = "Back to the farm" },
            ["well"] = new Words { Title = "Battle at the spring well", Open = "Gremlins pour out from under the oak roots! Tip: drink Cecil’s soup from an Item slot to heal.",
                Win = "The gremlins scatter!", WinText = "They flee into the brambles. One drops a soggy apple core.", Lose = "The Castle Comet pulls you home. Your Pack stays behind by the spring well.", Back = "Back to the well" },
            ["garden"] = new Words { Title = "The garden at dusk", Open = "Gremlins are after the last beans! Keep them off the plots for 4 rounds. Each gremlin that reaches a plot nibbles it.",
                Win = "The garden is saved!", WinText = "The last gremlin flees into the dark. The plots are scruffy, but alive.", Lose = "The Castle Comet pulls you home. Your Pack stays behind in the garden.", Back = "Back to the garden" },
            ["rotfang"] = new Words { Title = "Rotfang in the creek bed", Open = "Rotfang wakes, huge and sour, and lumbers out of its nest!",
                Win = "Rotfang is inspired!", WinText = "Its fear melts. It isn’t a monster after all, only a very old, very sick gremlin. It limps away upstream, toward the caves.", Lose = "The Castle Comet pulls you home. Your Pack stays behind in the creek bed.", Back = "Back to the creek bed" },
            ["nest"] = new Words { Title = "The Gremlin Nest", Open = "Rotfang’s kin squeal and scramble out of the nest!",
                Win = "The nest is cleared!", WinText = "The little gremlins flee deeper into the dark, squeaking.", Lose = "The Castle Comet pulls you home. Your Pack stays behind in the caves.", Back = "Back into the dark" },
            ["cloaks"] = new Words { Title = "The Legion’s seal", Open = "Two red cloaks turn from the seal. Heat rolls off them, and the dark seems to lean in.",
                Win = "The red cloaks are inspired!", WinText = "Their fire gutters out, and the Fear in the chamber thins.", Lose = "The Castle Comet pulls you home. Your Pack stays behind in the caves.", Back = "Back to the seal" },
        };

        /// <summary>The chamber by the Legion's seal: S the seal (a wall), L lava cracks, V Glowvine (slow going).</summary>
        public static readonly string[] CaveMap =
        {
            "SSSSSSSSSSSSSSS", "R....V...V....R", "..L....R....L..", ".....VV.VV.....", "R..L.......L..R",
            ".......L.......", "..R..V...V..R..", ".L...........L.", "....R.....R....", "RR...........RR",
        };
        public static bool UsesCaveMap(string kind) => kind == "cloaks";
        public bool Cave => Kind == "nest" || Kind == "cloaks";
        public readonly HashSet<Unit> Cloaks = new HashSet<Unit>();
        /// <summary>The cave's Fear meter (0 to 10), in and out of the fight.</summary>
        public int Fear { get; private set; }
        readonly bool curse;
        int FearPen => Fear >= 9 ? 3 : Fear >= 6 ? 2 : Fear >= 3 ? 1 : 0;
        void AddFear(int d) => Fear = Math.Max(0, Math.Min(10, Fear + d));

        public sealed class Plot { public Hex At; public int Left = 3; }

        public readonly Bout B;
        public readonly RulesData Rules;
        public readonly string Kind;
        public readonly Words Says;
        public readonly Unit You;
        public readonly List<Plot> Plots = new List<Plot>();
        public readonly HashSet<Unit> Gremlins = new HashSet<Unit>();
        public Unit Boss { get; private set; }
        int named;                          // the gremlins' running number (n)
        int screech, cecil;                 // G.screech, G.cecil
        bool called, reinforced;            // G.called, G.reinforced
        public int PlotsLeft => Plots.Sum(p => p.Left);
        public bool CecilHelped => cecil != 0;
        public bool Won => B.Over && B.Units.Any(u => u.Team == "A" && u.Alive);

        /// <param name="kind">"shed" (the default), "well", "garden", "rotfang", or the caves' "nest" and "cloaks" (the cloaks' bout needs <see cref="CaveMap"/>).</param>
        /// <param name="name">Your Keeper's name; "You (Brawler)" when empty.</param>
        /// <param name="level">1, or 2 after Rotfang.</param>
        /// <param name="fear">The caves' Fear meter coming in (0 to 10); <paramref name="curse"/>: the Fear sigil's -1 to hit.</param>
        public FarluckFight(RulesData rules, Bout bout, KeeperSpec me, string kind = "shed", string name = null, int level = 1, int fear = 0, bool curse = false, string feature = null)
        {
            Feature = feature;
            Rules = rules; B = bout; Kind = Text.ContainsKey(kind ?? "") ? kind : "shed"; Says = Text[Kind];
            if (Cave) { Fear = Math.Max(0, Math.Min(10, fear)); this.curse = curse; }
            // you, at level 1 (or 2)
            You = B.BuildUnit(me, "A", 0, Kind == "garden" ? new Hex(5, 5) : Kind == "cloaks" ? new Hex(7, 8) : new Hex(3, 5));
            You.Abilities = new[] { You.Abilities[0] }; You.Cooldown = new[] { 0 };
            var R = rules.Roles[me.Role];
            if (level >= 2) You.Life = You.Max = R.Life + R.Grow; else { You.St[me.Level2] -= 1; You.Life = You.Max = R.Life; }
            if (Feature == "Hardy") You.Life = You.Max = You.Max + 4;
            You.Name = string.IsNullOrEmpty(name) ? $"You ({me.Role})" : (name.Length > 18 ? name.Substring(0, 18) : name);
            B.Units.Add(You);
            // the gremlins (and Rotfang)
            var starts = Kind == "rotfang" ? new[] { new Hex(11, 5) } : Kind == "garden" ? new[] { new Hex(11, 3), new Hex(11, 7) } : Kind == "nest" ? new[] { new Hex(10, 4), new Hex(10, 6) }
                : Kind == "cloaks" ? new[] { new Hex(5, 2), new Hex(9, 2) } : new[] { new Hex(10, 3), new Hex(11, 5), new Hex(10, 7) };
            for (int i = 0; i < starts.Length; i++)
            {
                var u = B.BuildUnit(Gremlin(), "B", i, starts[i]); MakeGremlin(u);
                if (Kind == "rotfang" && i == 0)
                {   // tuned Nov 18: +2 to hit; Nov 19: 22 Life; Nov 24 (N8): Defense 10 and +1 to hit (tools/sim_farluck_fights.mjs)
                    Boss = u; u.Boss = true; u.Life = u.Max = 22; u.Def = 10; u.St = new StatBlock { P = 1, E = 0, S = 0, C = 0 };
                    u.Weapon = "Rotting Bite"; u.WeaponDice = new List<DiceSpec> { new DiceSpec(2, 6) }; u.RoleDamage = -u.St.P; u.Name = "Rotfang";   // +P to hit, but the bite does only its dice
                }
                else if (Kind == "cloaks")
                {   // a Red Cloak: a creature of fire and lava, about a level 2 Keeper
                    Gremlins.Remove(u); Cloaks.Add(u);
                    u.Life = u.Max = 12; u.Def = 10; u.St = new StatBlock { P = 0, E = 2, S = 1, C = 0 }; u.Main = Stat.E;
                    u.Weapon = "Ember Lash"; u.WeaponRange = 2; u.WeaponDice = new List<DiceSpec> { new DiceSpec(1, 6) }; u.RoleDamage = 0; u.Color = "#8a1a14";
                    u.Lifeform = "Red Cloak"; u.Branch = "cloak"; u.Name = $"Red Cloak {++named}";
                }
                else u.Name = $"Plague Gremlin {++named}";
                B.Units.Add(u);
            }
            if (Kind == "garden") foreach (var (c, r) in new[] { (6, 5), (7, 5), (6, 6), (7, 6) }) Plots.Add(new Plot { At = new Hex(c, r) });
            B.Log.Add(new LogEntry { Text = Says.Open });
            if (Feature == "Mysterious") B.Log.Add(new LogEntry { Text = "Unseen: the foes can’t find you this round." });
            if (Kind == "garden") B.BeforeRound = GardenRound;
            if (Kind == "rotfang") B.AfterHurt = CecilWatches;
            if (Cave)
            {
                B.MoreHitMods = CaveHit; B.AfterHurt = CaveHurt; B.BeforeRound = CaveRound;
                if (Kind == "cloaks") B.AfterTurnTick = LavaBurns;
            }
            if (Feature == "Mysterious")
            {
                var hit0 = B.MoreHitMods; B.MoreHitMods = (a, t) => (hit0 != null ? hit0(a, t) : Enumerable.Empty<(int, string)>()).Concat(shadow.Contains(a) ? new[] { (2, "Shadowstep") } : new (int, string)[0]).ToList();
                var tick0 = B.AfterTurnTick; B.AfterTurnTick = u => { tick0?.Invoke(u); shadow.Remove(u); };
            }
            if (Feature == "Lucky" || Feature == "Wise") B.CalamityHook = KeepersCalamity;
            if (Feature == "Lucky") B.AfterD20 = FatesFavor;
            if (Feature == "Agile") B.BeforeHurt = Dodge;
        }

        // ---------------------------------------------------------------- your Keeper's Feature (N8's picks, Nov 18)
        /// <summary>Your Keeper's Feature, and its once-a-fight action (null for the Features that are always on).</summary>
        public readonly string Feature;
        public string FeatureAction => Feature switch
        {
            "Powerful" => "Heavy Blow", "Perceptive" => "Weak Point", "Deadeye" => "Steady Aim", "Brave" => "Courage",
            "Gentle" => "Kind Hands", "Organic" => "Herbal Poultice", "Mysterious" => "Shadowstep", _ => null,
        };
        static readonly Dictionary<string, string> FeatureWords = new Dictionary<string, string>
        {
            ["Heavy Blow"] = "A weapon hit with +1d6 damage that shoves the foe 2 hexes.", ["Weak Point"] = "A weapon attack that ignores cover and Defend.",
            ["Steady Aim"] = "A weapon attack that can't miss (and can't crit).", ["Courage"] = "-2 Fear, and +1 to hit for 2 rounds.",
            ["Kind Hands"] = "Heal 1d6, and -1 Fear.", ["Herbal Poultice"] = "Heal 1d8 and cure Plagued.",
            ["Shadowstep"] = "Vanish and reappear up to 4 hexes away, with +2 to hit for the rest of the turn.",
        };
        /// <summary>The action for the bar (BattleFlow.Feature), or null for the Features that are always on.</summary>
        public FeatureHook Hook() => FeatureAction == null ? null : new FeatureHook
        {
            Name = FeatureAction, Feature = Feature, Text = FeatureWords[FeatureAction], Aim = FeatureAim, Ready = FeatureReady,
            Foes = u => B.WeaponTargets(u), Spots = ShadowSpots, Use = (u, t, h) => UseFeature(u, t, h),
        };
        /// <summary>"foe" (a weapon attack on a foe in reach), "spot" (Shadowstep: a hex), or "self".</summary>
        public string FeatureAim => FeatureAction switch { "Heavy Blow" => "foe", "Weak Point" => "foe", "Steady Aim" => "foe", "Shadowstep" => "spot", _ => "self" };
        public bool FeatureUsed { get; private set; }
        public bool FeatureReady(Unit u) => u == You && FeatureAction != null && !FeatureUsed && u.Actions > 0;
        readonly HashSet<Unit> shadow = new HashSet<Unit>();
        bool lucky1, dodged;
        static readonly int[] Mild = { 8, 4, 11, 6, 10, 9, 2, 3, 5, 7, 12, 1 };   // Calamities from mildest to worst

        string KeepersCalamity(Unit u)
        {
            if (u != You) return null;
            if (Feature == "Lucky") return B.Calamity(u, null) + " " + B.Enhancement(u);
            int a = B.Dice.Roll(12), b = B.Dice.Roll(12), keep = Array.IndexOf(Mild, a) <= Array.IndexOf(Mild, b) ? a : b;
            return $"Foresight ({a} or {b}, the milder): " + B.Calamity(u, keep);
        }

        int FatesFavor(Unit u, int r, List<string> lines)
        {
            if (u != You || lucky1 || r >= 10) return r;
            lucky1 = true; lines.Add($"Fate's Favor: {u.Name} rerolls the {r}."); return B.RollD20Base(u, lines);
        }

        bool Dodge(Unit t, int n, Unit src, List<string> notes)
        {
            if (t != You || dodged || src == null || src.Team == t.Team || n <= 0) return false;
            dodged = true; int r = B.Dice.Roll(20), sp = B.Stat(t, Stat.S), tot = r + sp;
            if (tot >= 10) { notes.Add($"Dodge! {t.Name} rolls Speed {r} + {sp} = {tot} vs 10 and takes none of it"); return true; }
            notes.Add($"Dodge fails (Speed {r} + {sp} = {tot} vs 10)"); return false;
        }

        /// <summary>Where Shadowstep can land: up to 4 hexes away, open and empty, with a foe in weapon reach from there (nearest first, then row by row).</summary>
        public List<Hex> ShadowSpots(Unit u)
        {
            var out_ = new List<(Hex h, int d)>(); var at = u.Pos;
            for (int r = 0; r < B.Grid.Rows; r++)
                for (int c = 0; c < B.Grid.Cols; c++)
                {
                    var h = new Hex(c, r); int d = HexGrid.Distance(at, h);
                    if (d < 1 || d > 4 || B.Grid.Terrain(h).Block || B.Occupied(h) != null) continue;
                    u.Pos = h; bool ok = B.WeaponTargets(u).Count > 0; u.Pos = at;
                    if (ok) out_.Add((h, d));
                }
            return out_.OrderBy(x => x.d).Select(x => x.h).ToList();
        }

        /// <summary>The Feature's action (useFeature): its lines. The caller pays the action.</summary>
        public List<string> UseFeature(Unit u, Unit t = null, Hex? spot = null)
        {
            FeatureUsed = true; var L = new List<string>(); var act = FeatureAction;
            if (FeatureAim == "foe")
            {
                var sp = B.WeaponSpec(u); sp.Label = act;
                if (act == "Heavy Blow") sp.Dice.Add(new DiceSpec(1, 6));
                if (act == "Steady Aim") { sp.Sure = true; sp.CritMin = 99; }
                if (act == "Weak Point") sp.NoCover = true;
                bool guard = act == "Weak Point" && t.Fx.Guard; if (guard) t.Fx.Guard = false;
                var res = B.Strike(u, t, sp); L.AddRange(res.Lines);
                if (guard && t.Alive && !t.Fx.Guard) t.Fx.Guard = true;
                if (act == "Heavy Blow" && res.Hit && t.Alive) L.Add($"{t.Name}: {B.Shove(u, t, 2, 1)}.");
            }
            else if (act == "Courage") { AddFear(-2); u.Fx.HitUp = B.TimedFor(u, new Timed(1, 2)); L.Add($"Courage: +1 to hit for 2 rounds{(Cave ? $", and Fear eases to {Fear}" : "")}."); }
            else if (act == "Kind Hands") { int h = B.HealUnit(u, B.Dice.Roll(6)); AddFear(-1); L.Add($"Kind Hands: heals {h}{(Cave ? $", and Fear eases to {Fear}" : "")}."); }
            else if (act == "Herbal Poultice") { int h = B.HealUnit(u, B.Dice.Roll(8)); bool sick = u.Fx.Dot.HasValue; u.Fx.Dot = null; L.Add($"Herbal Poultice: heals {h}{(sick ? " and cures the Plagued" : "")}."); }
            else if (act == "Shadowstep" && spot.HasValue) { int d = HexGrid.Distance(u.Pos, spot.Value); u.Pos = spot.Value; shadow.Add(u); L.Add($"Shadowstep: vanishes and reappears {d} hex{(d > 1 ? "es" : "")} away, +2 to hit this turn."); }
            return L;
        }

        /// <summary>The computer playing your Keeper uses the action the first time it fits (and the player's button does it the same way).</summary>
        bool CpuFeature(Unit u)
        {
            if (!FeatureReady(u)) return false;
            var T = B.WeaponTargets(u); var act = FeatureAction; List<string> L = null;
            if ((act == "Kind Hands" || act == "Herbal Poultice") && (u.Life <= u.Max / 2.0 || (act == "Herbal Poultice" && u.Fx.Dot.HasValue))) L = UseFeature(u);
            else if (act == "Courage" && T.Count > 0) L = UseFeature(u);
            else if (FeatureAim == "foe" && T.Count > 0) L = UseFeature(u, T[0]);
            else if (act == "Shadowstep" && T.Count == 0) { var S = ShadowSpots(u); if (S.Count > 0) L = UseFeature(u, null, S[0]); }
            if (L == null) return false;
            B.Say(u, L); u.Actions--;
            if (B.CheckEnd()) { B.EndTurnTick(u); phase = 3; }
            return true;
        }

        // ---------------------------------------------------------------- the caves
        IEnumerable<(int, string)> CaveHit(Unit att, Unit tgt)
        {
            if (att.Team == "A") { if (FearPen != 0) yield return (-FearPen, "Fear"); if (curse) yield return (-1, "Fear sigil"); }
            else if (Fear >= 6) yield return (1, "Fear");
        }

        void CaveHurt(Unit t, int n, Unit src, bool was, List<string> notes)
        {
            if (src != null && Cloaks.Contains(src) && t.Team == "A" && n > 0) { AddFear(1); notes.Add($"Fear rises to {Fear}"); }
            if (was && !t.Alive && t.Team == "B") { AddFear(-1); notes.Add($"Fear eases to {Fear}"); }
        }

        bool CaveRound()
        {
            if (B.Round > 0 && B.Round % 3 == 0 && !B.Over) { AddFear(1); B.Say(null, new[] { $"The dark presses closer. Fear {Fear}." }); }
            return false;
        }

        void LavaBurns(Unit u)
        {
            if (!u.Alive || !B.Grid.Terrain(u.Pos).Lava) return;
            var n = B.Hurt(u, 1, null);
            B.Say(u, new[] { $"The lava crack burns! 1 damage{(n.Count > 0 ? " · " + string.Join(" · ", n) : "")}." });
        }

        KeeperSpec Gremlin() { var W = Rules.Roles["Whisper"]; return new KeeperSpec("Melkin", "Whisper", W.Branches[0], 0, 0, W.Main); }

        void MakeGremlin(Unit u)
        {   // plague gremlin: small, quick, weak
            u.Abilities = new AbilityData[0]; u.Cooldown = new int[0]; u.Life = u.Max = 6; u.Def = 9;
            u.St = new StatBlock { P = 0, E = 0, S = 1, C = 0 }; u.Main = Stat.P; u.Weapon = "Claws"; u.WeaponRange = 1; u.RoleDamage = 0; u.Color = "#b3261e";
            u.Lifeform = "Plague"; u.Branch = "gremlin";
            Gremlins.Add(u);
        }

        /// <summary>addGremlin(c, r): one more gremlin joins the fight (it acts from the next round).</summary>
        Unit AddGremlin(Hex at)
        {
            int i = B.Units.Count(u => u.Team == "B");
            var u = B.BuildUnit(Gremlin(), "B", i, at); MakeGremlin(u); u.Id = "B" + (i + 1); u.Name = $"Plague Gremlin {++named}";
            B.Units.Add(u); return u;
        }

        /// <summary>The garden's nextRound: two more gremlins before round 2; after round 4 the plots have lasted.</summary>
        bool GardenRound()
        {
            if (B.Round == 1 && !reinforced) { reinforced = true; AddGremlin(new Hex(12, 2)); AddGremlin(new Hex(12, 8)); B.Say(null, new[] { "Two more gremlins scurry in from the dark!" }); }
            if (B.Round >= 4 && !B.Over) { B.EndBout(B.Units.Any(u => u.Team == "A" && u.Alive) ? "A" : "B"); return true; }
            return false;
        }

        /// <summary>Cecil watches from the bank: the first time your Keeper drops below 10% Life, his salve brings them back to half.</summary>
        void CecilWatches(Unit t, int n, Unit src, bool was, List<string> notes)
        {
            if (t.Team != "A" || !t.Alive || cecil != 0 || !(t.Life < t.Max * 0.1)) return;
            cecil = Math.Max(1, B.Round);
            int got = B.HealUnit(t, (int)Math.Ceiling(t.Max * 0.5) - t.Life);
            notes.Add($"Cecil throws a jar of Snarp Root Salve from the bank! {t.Name} heals {got} Life");
        }

        // ---------------------------------------------------------------- the computer's turns
        (int round, int turn) turnKey = (-1, -1);
        int phase, steps;
        Dictionary<Unit, int> lives;

        /// <summary>
        /// One step of a computer turn, with the fight's own moves around the usual CpuAi turn: a garden gremlin heads for
        /// a plot and nibbles it; Rotfang screeches first, then its bite leaves Plagued and it may call for help. True if
        /// something happened; false once the turn is over (it ends the turn itself).
        /// </summary>
        public bool Step(Unit u, CpuAi cpu)
        {
            if (turnKey != (B.Round, B.Turn)) { turnKey = (B.Round, B.Turn); phase = 0; steps = 0; lives = null; }
            if (phase == 0)
            {
                if (B.Over || !u.Alive || B.TurnDone) { phase = 3; return false; }
                if (Feature == "Mysterious" && B.Round == 1 && u.Team == "B") u.Actions = 0;   // Unseen: foes can't attack you in round 1
                phase = 1;
                if (CpuFeature(u)) return true;
                if (Pre(u)) return true;
            }
            if (phase == 1)
            {
                if (!B.TurnDone && !B.Over && u.Alive && steps < CpuAi.MaxSteps) { steps++; if (cpu.Step(u)) return true; }
                phase = 2;
            }
            if (phase == 2)
            {
                phase = 3; Post(u);
                if (!B.Over && !B.TurnDone) B.EndTurn(u, quiet: true);
            }
            return false;
        }

        /// <summary>A whole turn (tests): steps until it's over.</summary>
        public void TakeTurn(Unit u, CpuAi cpu) { for (int guard = 0; guard < 40 && Step(u, cpu); guard++) { } }

        bool Pre(Unit u)
        {
            if (Kind == "garden" && Gremlins.Contains(u))
            {
                var open = Plots.Where(p => p.Left > 0).ToList();
                if (open.Count == 0) return false;
                int Near(Plot p) => HexGrid.Distance(u.Pos, p.At);
                var plot = open.OrderBy(Near).First();
                bool moved = false;
                if (Near(plot) > 1 && u.Fx.Root == 0)
                {   // scurry toward the nearest plot (said over its head, not logged)
                    var R = B.Reachable(u, B.MoveRange(u)); Hex? best = null; int bd = int.MaxValue;
                    foreach (var h in R.Cost.Keys) { int d = HexGrid.Distance(h, plot.At); if (best == null || d < bd) { best = h; bd = d; } }
                    if (best != null) { u.Pos = best.Value; u.FreeMove = false; moved = true; }
                }
                if (Near(plot) <= 1)
                {
                    plot.Left--; B.Say(u, new[] { $"Nibbles a plot! ({PlotsLeft} left in the garden)" });
                    u.Actions = 0; B.EndTurnQuietly(u); phase = 3; return true;
                }
                return moved;
            }
            if (Kind == "rotfang" && u == Boss)
            {
                bool did = false;
                if (B.Round % 3 == 2 && screech != B.Round)
                {   // a Screech every third round, from round 2
                    screech = B.Round;
                    foreach (var x in B.Units.Where(x => x.Team == "A" && x.Alive)) x.Fx.Hit = new Timed(-1, 1);
                    B.Say(u, new[] { "Screech! A sour howl rings off the stones: your Keepers have -1 to hit for a round." }); u.Actions--; did = true;
                }
                lives = B.Units.Where(x => x.Team == "A").ToDictionary(x => x, x => x.Life);
                return did;
            }
            return false;
        }

        void Post(Unit u)
        {
            if (Kind != "rotfang" || u != Boss || lives == null) return;
            foreach (var kv in lives)
            {
                var x = kv.Key;
                if (!(x.Alive && x.Life < kv.Value && x.Fx.Dot == null)) continue;
                if (Feature == "Hardy" && x.Team == "A")
                {   // Hardy: +2 to shake off the Plagued
                    int r = B.Dice.Roll(20);
                    if (r + 2 >= 12) { B.Say(u, new[] { $"Hardy: {x.Name} rolls D20 {r} + 2 = {r + 2} vs 12 and shakes off the Plagued." }); continue; }
                }
                { x.Fx.Dot = new Timed(1, 3); B.Say(u, new[] { $"The Rotting Bite leaves {x.Name} Plagued: 1 Life a turn for 3 turns." }); }
            }
            if (!called && u.Life < u.Max / 2.0)
            {
                called = true;
                foreach (var h in B.Grid.Neighbors(u.Pos).Where(h => !B.Grid.Terrain(h).Block && B.Occupied(h) == null).Take(2).ToList()) AddGremlin(h);
                B.Say(u, new[] { "Rotfang squeals, and two gremlins come running to help it!" });
            }
        }
    }
}
