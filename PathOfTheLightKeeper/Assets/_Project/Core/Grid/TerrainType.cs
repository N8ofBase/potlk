using System.Collections.Generic;

namespace LightKeeper.Core.Grid
{
    /// <summary>One kind of ground. Mirrors the prototype's TER entries (hex-3v3.html).</summary>
    public sealed class TerrainType
    {
        public char Symbol { get; }
        public string Name { get; }
        /// <summary>Move cost to step onto this hex.</summary>
        public int Cost { get; }
        /// <summary>Can't be stood on or walked through (Rocks, Fence).</summary>
        public bool Block { get; }
        /// <summary>Blocks line of sight when strictly between attacker and target (Rocks).</summary>
        public bool BlocksSight { get; }
        /// <summary>Gives cover next to or under the target (Trees).</summary>
        public bool Cover { get; }
        /// <summary>Gives cover next to the target, but can't be stood in (Fence).</summary>
        public bool LowCover { get; }
        /// <summary>High ground (Hill).</summary>
        public bool High { get; }
        /// <summary>A lava crack (the Creek Caves): end a turn on it and it burns.</summary>
        public bool Lava { get; }

        public TerrainType(char symbol, string name, int cost, bool block = false, bool blocksSight = false,
            bool cover = false, bool lowCover = false, bool high = false, bool lava = false)
        {
            Symbol = symbol; Name = name; Cost = cost; Block = block; BlocksSight = blocksSight;
            Cover = cover; LowCover = lowCover; High = high; Lava = lava;
        }

        // The prototype's terrain table. Will move to data (StreamingAssets JSON) with the rest of the rules.
        public static readonly TerrainType Grass = new TerrainType('.', "Grass", 1);
        public static readonly TerrainType Trees = new TerrainType('T', "Trees", 2, cover: true);
        public static readonly TerrainType Hill = new TerrainType('H', "Hill", 2, high: true);
        public static readonly TerrainType Creek = new TerrainType('C', "Dry creek", 2);
        public static readonly TerrainType Rocks = new TerrainType('R', "Rocks", 1, block: true, blocksSight: true);
        public static readonly TerrainType Fence = new TerrainType('F', "Fence", 1, block: true, lowCover: true);
        // the Creek Caves' chamber by the Legion's seal
        public static readonly TerrainType LavaCrack = new TerrainType('L', "Lava crack", 1, lava: true);
        public static readonly TerrainType Glowvine = new TerrainType('V', "Glowvine", 2);
        public static readonly TerrainType Seal = new TerrainType('S', "The seal", 1, block: true, blocksSight: true);

        public static IReadOnlyDictionary<char, TerrainType> Standard { get; } = new Dictionary<char, TerrainType>
        {
            ['.'] = Grass, ['T'] = Trees, ['H'] = Hill, ['C'] = Creek, ['R'] = Rocks, ['F'] = Fence, ['L'] = LavaCrack, ['V'] = Glowvine, ['S'] = Seal,
        };
    }
}
