using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;

namespace LightKeeper.Core.Battle
{
    /// <summary>One thing the computer could do from where it stands, with its score.</summary>
    public sealed class CpuOption
    {
        public enum Kind { Attack, Ability, Combo }
        public Kind Type;
        public Unit Target;
        /// <summary>Flight's landing hex.</summary>
        public Hex? Spot;
        /// <summary>The ability slot (Type Ability).</summary>
        public int Slot = -1;
        public ComboOption Combo;
        public double Score;
        public override string ToString() => $"{Type} {(Type == Kind.Combo ? Combo.Combo.Name : Slot.ToString())} → {(Target?.Name ?? Spot?.ToString())} ({Score:0.00})";
    }

    /// <summary>The best hex to walk to and its score (bestMove in the prototype).</summary>
    public sealed class CpuMove
    {
        public Hex To; public double Value;
    }

    /// <summary>
    /// The computer player, ported rule for rule from hex-3v3.html "the computer": riderVal, evStrike, buffVal,
    /// evAbility, spotVal, bestMove, optionsHere and aiTurn. It scores every attack, ability and Combo it can use
    /// now, and every hex it can walk to, then acts, moves or defends. The weights are the prototype's: cover 1.2,
    /// high ground 0.8, distance -0.35 per hex, act when an option scores over 0.6, at most 8 steps a turn.
    /// CpuParityTests replays the prototype's own CPU-vs-CPU bouts line for line.
    /// </summary>
    public sealed class CpuAi
    {
        public const int MaxSteps = 8;
        public const double ActThreshold = 0.6, CoverWeight = 1.2, HighWeight = 0.8, DistanceWeight = 0.35;

        readonly Bout B;
        public CpuAi(Bout bout) { B = bout; }

        static int Dist(Unit a, Unit b) => Bout.Dist(a, b);

        // ================================================================ scoring
        /// <summary>What an attack's extra effects are worth on target t.</summary>
        public double RiderVal(OnHit on, Unit t)
        {
            if (on == null) return 0;
            double v = 0;
            if (on.Stun > 0) v += (t.Fx.Stun > 0 ? 1 : 7) * on.Stun;
            if (on.HeldDice != null) v += t.Fx.HeldDice != null ? 1 : 5 + DiceMath.Average(on.HeldDice) * on.HeldRounds * .6;
            if (on.Root > 0) v += t.Fx.Root > 0 ? .2 : 1.2 * on.Root * (t.WeaponRange > 1 ? .5 : 1);
            if (on.Weak is Timed w) v += w.Value * w.Rounds * .7;
            if (on.Hit is Timed h) v += -h.Value * h.Rounds * 1.1;
            if (on.Def is Timed d) v += -d.Value * d.Rounds * .9;
            if (on.Dot is Timed dot) v += t.Fx.Dot.HasValue ? .5 : dot.Value * dot.Rounds;
            if (on.Last) v += 1;
            if (on.Exposed) v += 1.5;
            if (on.Slow is Timed sl) v += .6 * sl.Rounds;
            if (on.Move is Timed mv) v += .5 * mv.Rounds;
            if (on.Knock > 0) v += .8;
            if (on.Pull > 0) v += .5;
            if (on.Charm.HasValue) v += .8;
            if (on.Talk > 0) v += 1 + (t.Life < t.Max / 2.0 ? 2 : 0);
            if (on.BarbsDice != null) v += 1.5 * on.BarbsRounds;
            return v;
        }

        /// <summary>Expected worth of a strike (damage, a likely knock-out, hurting the already hurt) and the chance to hit.</summary>
        public (double v, double p) EvStrike(Unit u, Unit t, StrikeSpec sp)
        {
            double p = sp.Sure ? 1 : B.HitChance(u, t, sp);
            if (sp.Dice == null) return (0, p);
            double avg = DiceMath.Average(sp.Dice) + (sp.DmgStat.HasValue ? B.Stat(u, sp.DmgStat.Value) : 0) + sp.Bonus
                + (u.Fx.DmgUp?.Value ?? 0) - (u.Fx.Weak?.Value ?? 0);
            int hits = sp.Hits > 0 ? sp.Hits : 1;
            double v = p * Math.Max(1, avg) * hits;
            if (avg * hits >= t.Life) v += 8 * p;
            v += (1 - (double)t.Life / t.Max) * 3 * p;
            return (v, p);
        }

        /// <summary>What a buff or heal is worth on t. healFlat stands for the prototype's { healFlat } boons.</summary>
        public double BuffVal(Unit u, Unit t, Boon s, double healFlat = 0)
        {
            if (s == null && healFlat <= 0) return 0;
            double v = 0;
            bool Near(int r) => B.EnemiesOf(u).Any(e => Dist(e, t) <= r);
            double flat = healFlat > 0 ? healFlat : s?.HealFlat ?? 0;
            if ((s != null && s.Heal.HasValue) || flat > 0)
            {
                double avg = flat > 0 ? flat
                    : s.Heal.Value.Count * (s.Heal.Value.Sides + 1) / 2.0 + (s.HealStat.HasValue ? B.Stat(u, s.HealStat.Value) : 0);
                int miss = t.Max - t.Life;
                v += miss >= avg * .6 ? Math.Min(miss, avg) * 1.1 : 0;
            }
            if (s == null) return v;
            var fx = t.Fx;
            if (s.Cleanse)
                v += new[] { fx.Dot.HasValue, fx.HeldDice != null, fx.Root > 0, fx.Weak.HasValue, fx.Charm.HasValue, fx.BarbsDice != null }.Count(x => x) * 2.5
                    + (fx.Hit.HasValue && fx.Hit.Value.Value < 0 ? 2 : 0);
            if (s.DefUp is Timed du && Near(5)) v += du.Value * du.Rounds * .8 * (fx.DefUp.HasValue ? .25 : 1);
            if (s.HitUp is Timed hu && Near(5)) v += hu.Value * hu.Rounds * (fx.HitUp.HasValue ? .2 : 1);
            if (s.DmgUp is Timed mu && Near(3)) v += mu.Value * mu.Rounds * 1.2 * (fx.DmgUp.HasValue ? .2 : 1);
            if (s.MoveUp.HasValue) v += Near(6) ? .3 : 1.2;
            if (s.Thorns > 0 && Near(3)) v += 3.5 * (fx.Thorns > 0 ? .2 : 1);
            return v;
        }

        public double EvAbility(Unit u, AbilityData a, Unit t)
        {
            switch (a.Kind)
            {
                case "self": return BuffVal(u, u, a.Self);
                case "aura": { double s = 0; foreach (var x in B.AlliesOf(u).Where(x => Dist(x, u) <= a.Radius)) s = s + BuffVal(u, x, a.Self); return s; }
                case "ally": return BuffVal(u, t, a.Self);
                case "burst":
                {
                    double s = 0;
                    foreach (var f in B.BurstFoes(u, a.Radius, a.Max))
                        s = s + EvStrike(u, f, new StrikeSpec { Dice = new List<DiceSpec> { a.Dmg.Value }, StatKey = a.Stat, DmgStat = a.Stat }).v;
                    return s;
                }
                case "attacks":
                    return EvStrike(u, t, B.WeaponSpec(u).With(sp => { sp.Dice = new List<DiceSpec> { new DiceSpec(1 + a.ExtraDie, 6) }; sp.HitMod = a.HitMod; sp.Hits = a.N; })).v;
                default:
                {
                    var E = EvStrike(u, t, new StrikeSpec
                    {
                        Dice = a.Dmg.HasValue ? new List<DiceSpec> { a.Dmg.Value } : null, StatKey = a.Stat, DmgStat = a.Stat, Hits = a.Hits,
                        HitMod = a.HitMod, CritMin = a.CritMin, NoCover = a.NoCover, AllyBonus = a.AllyBonus,
                    });
                    double v = E.v + E.p * RiderVal(a.On, t);
                    if (a.Self != null) v += BuffVal(u, u, a.Self) * (a.Self.Heal.HasValue ? E.p : 1);
                    if (a.MendAlly.HasValue) { var m = B.MostHurt(u, 4); if (m != null) v += E.p * BuffVal(u, m, new Boon { Heal = a.MendAlly }); }
                    return v;
                }
            }
        }

        /// <summary>
        /// How good u's current spot is: the best hit it could make from here (no flying, buffs or Combos; abilities still
        /// resting for one more round count half), plus cover and high ground, minus distance to the nearest foe.
        /// Ranged units dislike foes next to them, and so does anyone under a third of their Life.
        /// </summary>
        public double SpotVal(Unit u)
        {
            double best = 0;
            foreach (var t in B.WeaponTargets(u)) best = Math.Max(best, EvStrike(u, t, B.WeaponSpec(u)).v);
            for (int i = 0; i < u.Abilities.Length; i++)
            {
                var a = u.Abilities[i];
                if (u.Cooldown[i] > 1 || a.Kind == "fly" || a.Kind == "self" || a.Kind == "aura" || a.Kind == "ally") continue;
                foreach (var t in B.AbilityTargets(u, a))
                    if (t.Team != u.Team) best = Math.Max(best, EvAbility(u, a, t) * (u.Cooldown[i] != 0 ? .5 : 1));
            }
            var E = B.EnemiesOf(u);
            if (E.Count == 0) return best;
            int near = E.Min(e => Dist(e, u));
            int adj = E.Count(e => Dist(e, u) == 1);
            var ter = B.Grid.Terrain(u.Pos);
            double v = best + (ter.Cover ? CoverWeight : 0) + (ter.High ? HighWeight : 0) - near * DistanceWeight;
            if (u.WeaponRange > 1) v -= adj * 3;
            if (u.Life < u.Max / 3.0) v -= adj * 1.5;
            return v;
        }

        /// <summary>SpotVal as if u stood on h (the prototype's at()).</summary>
        public double SpotValAt(Unit u, Hex h) => At(u, h, () => SpotVal(u));

        static T At<T>(Unit u, Hex h, Func<T> f) { var o = u.Pos; u.Pos = h; try { return f(); } finally { u.Pos = o; } }

        /// <summary>The best hex u can walk to this move, or null if it can't move anywhere.</summary>
        public CpuMove BestMove(Unit u)
        {
            var R = B.Reachable(u, B.MoveRange(u));
            CpuMove best = null;
            foreach (var h in R.Cost.Keys.ToList())
            {
                double v = SpotValAt(u, h);
                if (best == null || v > best.Value) best = new CpuMove { To = h, Value = v };
            }
            return best;
        }

        /// <summary>Everything u could do from where it stands, best first.</summary>
        public List<CpuOption> OptionsHere(Unit u)
        {
            var o = new List<CpuOption>();
            foreach (var t in B.WeaponTargets(u)) o.Add(new CpuOption { Type = CpuOption.Kind.Attack, Target = t, Score = EvStrike(u, t, B.WeaponSpec(u)).v });
            for (int i = 0; i < u.Abilities.Length; i++)
            {
                var a = u.Abilities[i];
                if (u.Cooldown[i] != 0 || u.AbilityUsed) continue;
                if (a.Kind == "fly")
                {
                    double here = SpotVal(u); CpuOption best = null;
                    foreach (var h in B.FlyHexes(u, a.Fly))
                    {
                        double v = SpotValAt(u, h) - here + BuffVal(u, u, a.Self);
                        if (a.Shot.HasValue)
                            v += At(u, h, () => B.WeaponTargets(u).Select(t => EvStrike(u, t, new StrikeSpec
                            { Dice = new List<DiceSpec> { a.Shot.Value }, StatKey = a.ShotStat, DmgStat = a.ShotStat }).v).Aggregate(0.0, Math.Max));
                        if (best == null || v > best.Score) best = new CpuOption { Type = CpuOption.Kind.Ability, Slot = i, Spot = h, Score = v };
                    }
                    if (best != null) o.Add(best);
                    continue;
                }
                foreach (var t in B.AbilityTargets(u, a)) o.Add(new CpuOption { Type = CpuOption.Kind.Ability, Slot = i, Target = t, Score = EvAbility(u, a, t) });
            }
            foreach (var K in B.ComboList(u))
                foreach (var t in B.ComboTargets(u, K))
                    o.Add(new CpuOption { Type = CpuOption.Kind.Combo, Combo = K, Target = t, Score = ComboValue(u, K, t) - 5 });
            return o.OrderByDescending(x => x.Score).ToList(); // stable, like the prototype's sort
        }

        double ComboValue(Unit u, ComboOption K, Unit t)
        {
            var C = K.Combo;
            StrikeSpec Team() => new StrikeSpec { StatKey = u.Main, HitMod = 2, Dice = C.Dice };
            switch (C.Kind)
            {
                case "party":
                {
                    double s = 0, flat = DiceMath.Average(C.Heal) + B.Stat(u, u.Main);
                    foreach (var x in B.AlliesOf(u)) s = s + BuffVal(u, x, new Boon { DefUp = C.Self?.DefUp }, flat);
                    return s;
                }
                case "guard":
                    return B.EnemiesOf(u).Any(e => Dist(e, t) <= 2) ? BuffVal(u, t, new Boon { DefUp = C.Self?.DefUp }) + 5 : 0;
                case "burst":
                {
                    double s = 0;
                    foreach (var f in B.BurstFoes(u, C.Radius, C.Max)) { var E = EvStrike(u, f, Team()); s = s + E.v + E.p * RiderVal(C.On, f); }
                    double aura = 0;
                    if (C.AuraSelf != null) foreach (var x in B.AlliesOf(u).Where(x => Dist(x, u) <= C.AuraRadius)) aura = aura + BuffVal(u, x, C.AuraSelf);
                    return s + aura;
                }
                case "lifelight":
                    return BuffVal(u, t, null, DiceMath.Average(C.Heal)) + (t.LastHitBy != null && t.LastHitBy.Alive ? DiceMath.Average(C.Payback) : 0);
                default:
                {
                    var E = EvStrike(u, t, Team().With(sp => { sp.CritMin = C.CritMin; sp.Sure = C.Sure; sp.Hits = C.Hits; }));
                    return E.v + E.p * RiderVal(C.On, t);
                }
            }
        }

        // ================================================================ playing a turn
        /// <summary>
        /// One step of u's turn (one aiTurn loop pass): walk somewhere better, use the best option, or Defend.
        /// Returns false when there is nothing worth doing (the caller then ends the turn).
        /// </summary>
        public bool Step(Unit u)
        {
            bool canAct = u.Actions > 0;
            var best = canAct ? OptionsHere(u).FirstOrDefault() : null;
            var mv = u.Fx.Root == 0 && (u.FreeMove || canAct) ? BestMove(u) : null;
            double here = SpotVal(u);
            if (mv != null && u.FreeMove && mv.Value > here + 1 && !(best != null && best.Type == CpuOption.Kind.Combo && best.Score > 4)) B.Move(u, mv.To, true);
            else if (canAct && best != null && best.Score > ActThreshold) Do(u, best);
            else if (mv != null && u.FreeMove && mv.Value > here - .5) B.Move(u, mv.To, true);
            else if (canAct && !u.FreeMove && mv != null && mv.Value > here + 1.5) B.Move(u, mv.To, true);
            else if (canAct && !u.Fx.Guard) B.Defend(u);
            else return false;
            return true;
        }

        void Do(Unit u, CpuOption o)
        {
            switch (o.Type)
            {
                case CpuOption.Kind.Attack: B.Attack(u, o.Target); break;
                case CpuOption.Kind.Ability: B.UseAbility(u, o.Slot, o.Target, o.Spot); break;
                default: B.UseCombo(u, o.Combo, o.Target); break;
            }
        }

        /// <summary>Plays u's whole turn (up to 8 steps), then ends it if it isn't over already.</summary>
        public void TakeTurn(Unit u)
        {
            for (int s = 0; s < MaxSteps; s++)
            {
                if (!u.Alive || B.Over || B.TurnDone) return;
                if (!Step(u)) break;
            }
            if (!B.Over && !B.TurnDone) B.EndTurn(u, quiet: true);
        }
    }
}
