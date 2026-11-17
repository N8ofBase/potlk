using System;
using System.Collections.Generic;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;
using UnityEngine;

namespace LightKeeper.Game.Map
{
    [Serializable]
    public struct HexCoord
    {
        public int c, r;
        public Hex ToHex() => new Hex(c, r);
    }

    /// <summary>A battle map as stored in Data/Maps/*.json (flat-top odd-q rows, like the prototypes).</summary>
    [Serializable]
    public sealed class MapData
    {
        public string id;
        public string name;
        public string[] rows;
        public HexCoord[] startA;
        public HexCoord[] startB;

        public static MapData FromJson(string json)
        {
            var m = JsonUtility.FromJson<MapData>(json);
            if (m == null || m.rows == null || m.rows.Length == 0) throw new FormatException("map JSON has no rows");
            return m;
        }

        public HexGrid ToGrid() => new HexGrid(rows);

        /// <summary>A freshly rolled field (Core MapGenerator). seed 0 rolls a new one; usedSeed replays it.</summary>
        public static MapData Roll(int seed, out int usedSeed)
        {
            usedSeed = seed != 0 ? seed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1;
            var g = MapGenerator.Generate(new Mulberry32Dice(usedSeed));
            HexCoord C(Hex h) => new HexCoord { c = h.C, r = h.R };
            return new MapData
            {
                id = "random-" + usedSeed, name = "Sparring Field", rows = g.Rows,
                startA = Array.ConvertAll(g.StartA, C), startB = Array.ConvertAll(g.StartB, C),
            };
        }

        /// <summary>The map a view should draw: a rolled one when random is on, otherwise the JSON file.</summary>
        public static MapData Load(bool random, int seed, TextAsset json, out int usedSeed)
        {
            usedSeed = 0;
            if (!random && json != null) return FromJson(json.text);
            var m = Roll(seed, out usedSeed);
            Debug.Log($"[Map] rolled a new field, seed {usedSeed} (type it into Seed to get this map again)");
            return m;
        }

        public IEnumerable<Hex> Starts(bool teamA)
        {
            foreach (var h in (teamA ? startA : startB) ?? Array.Empty<HexCoord>()) yield return h.ToHex();
        }
    }
}
