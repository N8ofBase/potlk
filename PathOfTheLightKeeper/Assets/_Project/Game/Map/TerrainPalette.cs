using System;
using UnityEngine;
using UnityEngine.Tilemaps;

namespace LightKeeper.Game.Map
{
    /// <summary>Which painted tiles and decor stand for each terrain symbol. Art only: rules live in Core.</summary>
    [CreateAssetMenu(menuName = "Light Keeper/Terrain Palette", fileName = "TerrainPalette")]
    public sealed class TerrainPalette : ScriptableObject
    {
        [Serializable]
        public sealed class Entry
        {
            public char symbol = '.';
            [Tooltip("Base hex tiles; one is picked per hex from its position, so the map looks the same every time.")]
            public TileBase[] tiles = Array.Empty<TileBase>();
            [Tooltip("Optional sprites placed on top of the hex (rocks, fences).")]
            public Sprite[] decor = Array.Empty<Sprite>();
            [Tooltip("Size of the decor sprite on the hex (1 = as painted).")]
            public float decorScale = 1f;
        }

        public Entry[] entries = Array.Empty<Entry>();
        public Sprite startMarkerA;
        public Sprite startMarkerB;

        public Entry Find(char symbol)
        {
            foreach (var e in entries) if (e.symbol == symbol) return e;
            return null;
        }

        /// <summary>Stable pick from a list by hex position (no RNG: the board never reshuffles).</summary>
        public static T Pick<T>(T[] items, int c, int r) where T : class
        {
            if (items == null || items.Length == 0) return null;
            unchecked
            {
                uint h = (uint)(c * 73856093) ^ (uint)(r * 19349663);
                h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
                return items[h % (uint)items.Length];
            }
        }
    }
}
