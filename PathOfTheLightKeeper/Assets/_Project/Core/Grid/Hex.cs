using System;

namespace LightKeeper.Core.Grid
{
    /// <summary>A hex in odd-q offset coordinates: column C, row R. Odd columns sit half a hex lower (flat-top).</summary>
    public readonly struct Hex : IEquatable<Hex>
    {
        public readonly int C, R;
        public Hex(int c, int r) { C = c; R = r; }

        public bool Equals(Hex o) => C == o.C && R == o.R;
        public override bool Equals(object obj) => obj is Hex o && Equals(o);
        public override int GetHashCode() => (C * 397) ^ R;
        public static bool operator ==(Hex a, Hex b) => a.Equals(b);
        public static bool operator !=(Hex a, Hex b) => !a.Equals(b);
        /// <summary>"c,r", the same key the prototypes use.</summary>
        public override string ToString() => C + "," + R;
    }

    /// <summary>Cube coordinates (X + Y + Z == 0).</summary>
    public readonly struct Cube : IEquatable<Cube>
    {
        public readonly int X, Y, Z;
        public Cube(int x, int y, int z) { X = x; Y = y; Z = z; }

        public bool Equals(Cube o) => X == o.X && Y == o.Y && Z == o.Z;
        public override bool Equals(object obj) => obj is Cube o && Equals(o);
        public override int GetHashCode() => (X * 397) ^ (Y * 31) ^ Z;
        public override string ToString() => "(" + X + "," + Y + "," + Z + ")";
    }
}
