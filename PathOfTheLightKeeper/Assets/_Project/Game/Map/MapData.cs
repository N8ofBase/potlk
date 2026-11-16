using System;
using System.Collections.Generic;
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

        public IEnumerable<Hex> Starts(bool teamA)
        {
            foreach (var h in (teamA ? startA : startB) ?? Array.Empty<HexCoord>()) yield return h.ToHex();
        }
    }
}
