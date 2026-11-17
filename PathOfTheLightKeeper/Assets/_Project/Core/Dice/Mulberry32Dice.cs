using System;

namespace LightKeeper.Core.Dice
{
    /// <summary>
    /// The balance sim's seeded RNG (mulberry32), verified against Core.Tests/Fixtures/rng.json.
    /// One per battle with a saved seed, so fights replay and tests stay stable.
    /// </summary>
    public sealed class Mulberry32Dice : IDice
    {
        uint s;
        public Mulberry32Dice(int seed) { s = unchecked((uint)seed); }

        /// <summary>A double in [0, 1), the same stream as the JS g().</summary>
        public double Next()
        {
            s = unchecked(s + 0x6D2B79F5u);
            uint t = unchecked((s ^ (s >> 15)) * (1u | s));
            t = unchecked((t + (t ^ (t >> 7)) * (61u | t)) ^ t);
            return (t ^ (t >> 14)) / 4294967296.0;
        }

        /// <summary>1..sides.</summary>
        public int Roll(int sides) => 1 + (int)Math.Floor(Next() * sides);
    }
}
