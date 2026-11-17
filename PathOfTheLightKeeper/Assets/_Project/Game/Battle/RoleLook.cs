using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// The battle frame's Role look, from the prototypes: ROLE_FRAME colors and the gold corner emblems (cornerSVG).
    /// The frame around the field and the top edge of the action bar take the color of whoever's turn it is.
    /// Emblems are drawn from the prototype's SVG shapes (40 x 40 viewBox) into small textures.
    /// </summary>
    public static class RoleLook
    {
        static readonly Dictionary<string, string> FrameHex = new Dictionary<string, string>
        {
            ["Maverick"] = "#3f6b45", ["Brawler"] = "#8a4a2a", ["Champion"] = "#a8821f", ["Soul Seer"] = "#5a4a8a", ["Whisper"] = "#3d4b5c",
        };
        public static readonly Color Gold = Hex("#e8c260"), Gold2 = Hex("#c99a3c");

        public static Color Hex(string h) { ColorUtility.TryParseHtmlString(h, out var c); return c; }
        public static Color Frame(string role) => Hex(role != null && FrameHex.TryGetValue(role, out var h) ? h : FrameHex["Champion"]);

        static readonly Dictionary<string, Texture2D> emblems = new Dictionary<string, Texture2D>();

        /// <summary>The Role's gold corner emblem (top-left corner; flip it for the other corners).</summary>
        public static Texture2D Emblem(string role)
        {
            role = role != null && FrameHex.ContainsKey(role) ? role : "Maverick";
            if (emblems.TryGetValue(role, out var t) && t != null) return t;
            Func<float, float, bool> inside = Shape(role);
            const int N = 96, S = 4;
            t = new Texture2D(N, N, TextureFormat.RGBA32, false) { name = "Emblem " + role, wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    int hits = 0;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                        {
                            float vx = (x + (sx + .5f) / S) / N * 40f, vy = 40f - (y + (sy + .5f) / S) / N * 40f; // texture rows go up, SVG y goes down
                            if (inside(vx, vy)) hits++;
                        }
                    var c = Gold; c.a = hits / (float)(S * S);
                    px[y * N + x] = c;
                }
            t.SetPixels32(px); t.Apply();
            emblems[role] = t;
            return t;
        }

        static bool InCircle(float x, float y, float cx, float cy, float r) => (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;

        static bool InPolygon(float x, float y, IList<Vector2> p)
        {
            bool c = false;
            for (int i = 0, j = p.Count - 1; i < p.Count; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }

        static List<Vector2> QuadPath(Vector2 start, params Vector2[] ctrlEnd)
        {
            var pts = new List<Vector2> { start }; var a = start;
            for (int k = 0; k < ctrlEnd.Length; k += 2)
            {
                var ctrl = ctrlEnd[k]; var b = ctrlEnd[k + 1];
                for (int i = 1; i <= 12; i++) { float t = i / 12f, u = 1 - t; pts.Add(u * u * a + 2 * u * t * ctrl + t * t * b); }
                a = b;
            }
            return pts;
        }

        static Func<float, float, bool> Shape(string role)
        {
            switch (role)
            {
                case "Brawler": // rounded square and two knuckle dots
                    return (x, y) => (x >= 6 && x <= 22 && y >= 6 && y <= 22 && !(Corner(x, y, 9, 9) || Corner(x, y, 19, 9) || Corner(x, y, 9, 19) || Corner(x, y, 19, 19)))
                        || InCircle(x, y, 30, 10, 5) || InCircle(x, y, 10, 30, 5);
                case "Champion": // a sun: disc and eight rays
                    return (x, y) =>
                    {
                        if (InCircle(x, y, 18, 18, 9)) return true;
                        for (int k = 0; k < 8; k++)
                        {
                            float a = -k * 45 * Mathf.Deg2Rad, dx = x - 18, dy = y - 18;
                            float rx = dx * Mathf.Cos(a) - dy * Mathf.Sin(a) + 18, ry = dx * Mathf.Sin(a) + dy * Mathf.Cos(a) + 18;
                            if (rx >= 17 && rx <= 19 && ry >= 2 && ry <= 9) return true;
                        }
                        return false;
                    };
                case "Soul Seer": // eight-point star
                {
                    var p = new[] { new Vector2(18, 2), new Vector2(22, 14), new Vector2(34, 18), new Vector2(22, 22), new Vector2(18, 34), new Vector2(14, 22), new Vector2(2, 18), new Vector2(14, 14) };
                    return (x, y) => InPolygon(x, y, p);
                }
                case "Whisper": // crescent moon: M30 6 A16 16 0 1 0 30 34 A12 12 0 1 1 30 6Z
                    return (x, y) => InCircle(x, y, 30 - Mathf.Sqrt(16 * 16 - 14 * 14), 20, 16) && !InCircle(x, y, 30, 20, 14);
                default: // Maverick: a leaf
                {
                    var p = QuadPath(new Vector2(8, 38), new Vector2(10, 10), new Vector2(38, 8), new Vector2(30, 22), new Vector2(20, 26), new Vector2(26, 30), new Vector2(8, 38));
                    return (x, y) => InPolygon(x, y, p);
                }
            }
        }

        /// <summary>Outside the rounded corner of radius 3 whose circle is centered at (cx, cy).</summary>
        static bool Corner(float x, float y, float cx, float cy)
        {
            bool inCornerBox = (cx < 14 ? x < cx : x > cx) && (cy < 14 ? y < cy : y > cy);
            return inCornerBox && !InCircle(x, y, cx, cy, 3);
        }
    }
}
