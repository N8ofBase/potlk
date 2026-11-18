using System;
using System.Collections.Generic;
using UnityEngine;

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// The Crit Dice, drawn from hex-3v3.html dieSVG() (its look follows the ICYN duel and Starvos dice): a faceted d20,
    /// a rounded d6 with pips, and d4/d8/d10/d12 shapes, with the body's diagonal gradient and darker edges. Your team
    /// rolls gold dice, the Rivals green (DICE_LOOK). Numbers other than d6 pips are drawn on top as text
    /// (<see cref="NumberColor"/>, <see cref="NumberY"/>). Textures are made once and cached.
    /// </summary>
    public static class DiceArt
    {
        const int N = 128, SS = 3;
        static readonly Color BodyA = RoleLook.Hex("#f0c04f"), NumA = RoleLook.Hex("#0c0f1f"), BodyB = RoleLook.Hex("#7f9e3a"), NumB = RoleLook.Hex("#16200a");
        static readonly Dictionary<string, Texture2D> cache = new Dictionary<string, Texture2D>();

        public static Color NumberColor(bool teamA) => teamA ? NumA : NumB;
        /// <summary>Where the number sits, 0 (top) to 1 (bottom), like the SVG text y / 100.</summary>
        public static float NumberY(int sides) => sides == 20 ? .55f : sides == 4 ? .66f : .52f;
        public static bool HasPips(int sides) => sides == 6;

        static Color Shade(Color c, float f) => new Color(Mathf.Min(1, c.r * f), Mathf.Min(1, c.g * f), Mathf.Min(1, c.b * f), 1);

        abstract class Layer { public abstract Color? At(float x, float y, Color body); }

        sealed class Fill : Layer
        {
            public Func<float, float, bool> Inside; public Color? Solid; public float Alpha = 1;
            public override Color? At(float x, float y, Color body)
            {
                if (!Inside(x, y)) return null;
                Color c;
                if (Solid.HasValue) c = Solid.Value;
                else
                {   // the SVG's linearGradient x1=0 y1=0 x2=1 y2=1: light, body at 55%, dark
                    float t = (x + y) / 200f;
                    c = t < .55f ? Color.Lerp(Shade(body, 1.25f), body, t / .55f) : Color.Lerp(body, Shade(body, .7f), (t - .55f) / .45f);
                }
                c.a *= Alpha; return c;
            }
        }

        sealed class Lines : Layer
        {
            public List<(Vector2 a, Vector2 b)> Segs = new List<(Vector2, Vector2)>(); public float Width = 2; public Color Color;
            public override Color? At(float x, float y, Color body)
            {
                var p = new Vector2(x, y);
                foreach (var (a, b) in Segs)
                {
                    var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    if ((a + ab * t - p).sqrMagnitude <= Width * Width / 4) return Color;
                }
                return null;
            }
        }

        static Vector2[] Pts(string s)
        {
            var nums = s.Replace(',', ' ').Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            var p = new Vector2[nums.Length / 2];
            for (int i = 0; i < p.Length; i++) p[i] = new Vector2(float.Parse(nums[2 * i], System.Globalization.CultureInfo.InvariantCulture), float.Parse(nums[2 * i + 1], System.Globalization.CultureInfo.InvariantCulture));
            return p;
        }

        static bool InPoly(float x, float y, Vector2[] p)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }

        static bool InRound(float x, float y, float x0, float y0, float x1, float y1, float r)
        {
            if (x < x0 || x > x1 || y < y0 || y > y1) return false;
            float cx = Mathf.Clamp(x, x0 + r, x1 - r), cy = Mathf.Clamp(y, y0 + r, y1 - r);
            return (x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r;
        }

        static Lines Outline(Vector2[] p, float w, Color c, bool closed = true)
        {
            var L = new Lines { Width = w, Color = c };
            for (int i = 0; i < p.Length - (closed ? 0 : 1); i++) L.Segs.Add((p[i], p[(i + 1) % p.Length]));
            return L;
        }

        static Color A(Color c, float a) { c.a = a; return c; }

        /// <summary>A die body (no number). value only matters for d6 pips.</summary>
        public static Texture2D Die(int sides, int value, bool teamA) => Die(sides, value, teamA ? BodyA : BodyB, NumberColor(teamA));

        /// <summary>A die in any body color (your Crit Dice look from the long mirror).</summary>
        public static Texture2D Die(int sides, int value, Color body, Color num)
        {
            if (sides != 6) value = 0;
            string key = $"{sides}/{value}/{ColorUtility.ToHtmlStringRGB(body)}/{ColorUtility.ToHtmlStringRGB(num)}";
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            var ed = A(Shade(body, .55f), 1);
            var L = new List<Layer>();
            if (sides == 20)
            {
                var hex = Pts("50,3 91,26.5 91,73.5 50,97 9,73.5 9,26.5");
                L.Add(new Fill { Inside = (x, y) => InPoly(x, y, hex) });
                void Facet(string pts, Color c, float a) { var p = Pts(pts); L.Add(new Fill { Inside = (x, y) => InPoly(x, y, p), Solid = c, Alpha = a }); }
                Facet("50,3 91,26.5 50,22 9,26.5", Color.white, .18f);
                Facet("9,26.5 23,67 9,73.5", Color.black, .2f);
                Facet("91,26.5 77,67 91,73.5", Color.black, .28f);
                Facet("9,73.5 23,67 50,97", Color.black, .26f);
                Facet("91,73.5 77,67 50,97", Color.black, .36f);
                Facet("50,22 77,67 23,67", Color.white, .1f);
                var e = Outline(hex, 1.4f * 1.3f, A(ed, .85f));
                foreach (var s in Outline(Pts("50,22 77,67 23,67"), 1.4f * 1.3f, ed).Segs) e.Segs.Add(s);
                foreach (var s in new[] { "50,22 9,26.5", "50,22 91,26.5", "50,22 50,3", "23,67 9,26.5", "23,67 9,73.5", "23,67 50,97", "77,67 91,26.5", "77,67 91,73.5", "77,67 50,97" })
                { var p = Pts(s); e.Segs.Add((p[0], p[1])); }
                L.Add(e);
            }
            else if (sides == 6)
            {
                L.Add(new Fill { Inside = (x, y) => InRound(x, y, 6, 6, 94, 94, 18) });
                L.Add(new Fill { Inside = (x, y) => InRound(x, y, 14, 14, 86, 86, 12), Solid = Color.white, Alpha = .08f });
                var P = new Dictionary<int, float[]>
                {
                    [1] = new float[] { 50, 50 }, [2] = new float[] { 30, 30, 70, 70 }, [3] = new float[] { 28, 28, 50, 50, 72, 72 },
                    [4] = new float[] { 30, 30, 70, 30, 30, 70, 70, 70 }, [5] = new float[] { 28, 28, 72, 28, 50, 50, 28, 72, 72, 72 },
                    [6] = new float[] { 30, 26, 70, 26, 30, 50, 70, 50, 30, 74, 70, 74 },
                };
                var pips = P[Mathf.Clamp(value, 1, 6)];
                L.Add(new Fill
                {
                    Solid = num,
                    Inside = (x, y) => { for (int i = 0; i < pips.Length; i += 2) if ((x - pips[i]) * (x - pips[i]) + (y - pips[i + 1]) * (y - pips[i + 1]) <= 64) return true; return false; },
                });
                // the rounded edge
                L.Add(new Fill { Solid = ed, Inside = (x, y) => InRound(x, y, 5, 5, 95, 95, 19) && !InRound(x, y, 7, 7, 93, 93, 17) });
            }
            else
            {
                var shape = Pts(sides == 4 ? "50,6 94,88 6,88" : sides == 8 ? "50,4 94,50 50,96 6,50" : sides == 10 ? "50,4 92,42 50,96 8,42" : "50,4 93,35 77,90 23,90 7,35");
                L.Add(new Fill { Inside = (x, y) => InPoly(x, y, shape) });
                var inner = new Vector2[shape.Length];
                for (int i = 0; i < shape.Length; i++) inner[i] = new Vector2(50, 50) + (shape[i] - new Vector2(50, 50)) * .8f;
                L.Add(Outline(inner, 1.3f, A(Color.white, .25f)));
                L.Add(Outline(shape, 2.6f, ed));
            }
            t = Render(L, body);
            t.name = "Die " + key;
            cache[key] = t;
            return t;
        }

        static Texture2D Render(List<Layer> layers, Color body)
        {
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Color acc = Color.clear;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            float vx = (x + (sx + .5f) / SS) / N * 100f, vy = 100f - (y + (sy + .5f) / SS) / N * 100f;
                            Color c = Color.clear;
                            foreach (var l in layers)
                            {
                                var s = l.At(vx, vy, body); if (!s.HasValue) continue;
                                var v = s.Value; float a = v.a, outA = a + c.a * (1 - a);
                                c = outA <= 0 ? Color.clear : new Color((v.r * a + c.r * c.a * (1 - a)) / outA, (v.g * a + c.g * c.a * (1 - a)) / outA, (v.b * a + c.b * c.a * (1 - a)) / outA, outA);
                            }
                            acc.r += c.r * c.a; acc.g += c.g * c.a; acc.b += c.b * c.a; acc.a += c.a;
                        }
                    px[y * N + x] = acc.a > 0 ? new Color(acc.r / acc.a, acc.g / acc.a, acc.b / acc.a, acc.a / (SS * SS)) : Color.clear;
                }
            tex.SetPixels(px); tex.Apply();
            return tex;
        }

        /// <summary>A soft round glow (the crit and fumble bursts): color in the middle, clear at the edge.</summary>
        public static Texture2D Glow(Color c)
        {
            string key = "glow/" + ColorUtility.ToHtmlStringRGBA(c);
            if (cache.TryGetValue(key, out var t) && t != null) return t;
            const int G = 64;
            t = new Texture2D(G, G, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Glow" };
            var px = new Color[G * G];
            for (int y = 0; y < G; y++)
                for (int x = 0; x < G; x++)
                {
                    float d = new Vector2(x + .5f - G / 2f, y + .5f - G / 2f).magnitude / (G / 2f);
                    var k = c; k.a *= Mathf.Clamp01(1 - d); px[y * G + x] = k;
                }
            t.SetPixels(px); t.Apply();
            cache[key] = t;
            return t;
        }
    }
}
