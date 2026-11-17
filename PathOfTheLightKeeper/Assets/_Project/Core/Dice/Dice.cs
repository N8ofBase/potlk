using System;
using System.Collections.Generic;
using System.Linq;

namespace LightKeeper.Core.Dice
{
    /// <summary>Anything that rolls a die. Battles get one seeded Mulberry32Dice; tests can pass a scripted one.</summary>
    public interface IDice
    {
        /// <summary>1..sides.</summary>
        int Roll(int sides);
        /// <summary>A double in [0, 1) (used for small tiebreaks, like initiative).</summary>
        double Next();
    }

    /// <summary>NdS, like the prototype's [n, d] pairs (e.g. [2, 8] is 2d8).</summary>
    public readonly struct DiceSpec : IEquatable<DiceSpec>
    {
        public readonly int Count, Sides;
        public DiceSpec(int count, int sides) { Count = count; Sides = sides; }
        public double Average => Count * (Sides + 1) / 2.0;
        public DiceSpec Times(int k) => new DiceSpec(Count * k, Sides);
        public DiceSpec Plus(int extra) => new DiceSpec(Count + extra, Sides);
        public override string ToString() => Count + "d" + Sides;
        public bool Equals(DiceSpec o) => Count == o.Count && Sides == o.Sides;
        public override bool Equals(object o) => o is DiceSpec d && Equals(d);
        public override int GetHashCode() => Count * 397 ^ Sides;
    }

    /// <summary>The prototype's dice helpers (hex-3v3.html rollDice, rollList, diceTxt, avgDice).</summary>
    public static class DiceMath
    {
        /// <summary>rollDice: every die in list order, summed. The order of rolls matters for replays.</summary>
        public static int Sum(IDice dice, IEnumerable<DiceSpec> list)
        {
            int s = 0;
            foreach (var d in list) for (int i = 0; i < d.Count; i++) s += dice.Roll(d.Sides);
            return s;
        }

        /// <summary>rollList: each die's face, in order (for showing the dice).</summary>
        public static List<(int sides, int value)> Faces(IDice dice, IEnumerable<DiceSpec> list)
        {
            var out_ = new List<(int, int)>();
            foreach (var d in list) for (int i = 0; i < d.Count; i++) out_.Add((d.Sides, dice.Roll(d.Sides)));
            return out_;
        }

        public static double Average(IEnumerable<DiceSpec> list) => list.Sum(d => d.Average);
        public static string Text(IEnumerable<DiceSpec> list) => string.Join("+", list.Select(d => d.ToString()));

        /// <summary>A crit doubles the number of every damage die.</summary>
        public static List<DiceSpec> Crit(IEnumerable<DiceSpec> list) => list.Select(d => d.Times(2)).ToList();
    }
}
