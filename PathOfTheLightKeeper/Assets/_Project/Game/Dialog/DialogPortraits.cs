using System.Collections.Generic;
using LightKeeper.Core.Dialog;
using LightKeeper.Game.Battle;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightKeeper.Game.Dialog
{
    /// <summary>
    /// Dialog portraits, after castle-comet.html: the castle folk and you as a head-and-shoulders crop of the baked
    /// figure (faceSVG's viewBox), on a radial background in the being's hue; the narrator as the shared crystal face.
    /// </summary>
    public static class DialogPortraits
    {
        static readonly Dictionary<string, Texture2D> backs = new Dictionary<string, Texture2D>();
        static Texture2D crystal;

        /// <summary>The prototype's figure scale by Lifeform (SIZE).</summary>
        public static float SizeOf(string lifeform) => lifeform == "Melkin" ? .62f : lifeform == "Dimoneesh" ? .9f : 1f;

        /// <summary>Fills a square box with the portrait for face (a cast id, "you", or "narrator").</summary>
        public static void Fill(RectTransform box, string face, DialogData data, DialogState hero, int heroSkin)
        {
            Ui.Clear(box);
            if (box.GetComponent<RectMask2D>() == null) box.gameObject.AddComponent<RectMask2D>();
            float P = Mathf.Max(8, box.rect.width > 1 ? box.rect.width : 84);
            if (face == "narrator" || face == "past" || face == null)
            {
                // The crystal voice: N8's mandala crystal (Art/Dialog/Resources/crystal-voice.png) glowing on night blue.
                var voice = Resources.Load<Texture2D>("crystal-voice");
                if (voice != null)
                {
                    var sky = Ui.Raw(box, "Night", Back("#2a3a5a")); Ui.Stretch(sky.rectTransform);
                    var v = Ui.Raw(box, "Crystal voice", voice); Ui.Stretch(v.rectTransform);
                    v.uvRect = new Rect(.08f, .08f, .84f, .84f); // a little closer, so the mandala fills the frame
                }
                else { var n = Ui.Raw(box, "Crystal", Crystal()); Ui.Stretch(n.rectTransform); }
                return;
            }
            Sprite sprite; string lf;
            if (face != "you" && data.Cast.TryGetValue(face, out var c)) { sprite = KeeperArt.Cast(face); lf = c.Lifeform; }
            else { lf = hero.Lifeform ?? "Sapien"; sprite = KeeperArt.Get(lf, hero.Role ?? "Champion", heroSkin); }
            string hue = data.People.TryGetValue(face, out var p) ? p.Hue : "#4a3c2b";
            Head(box, sprite, lf, hue, P);
        }

        /// <summary>
        /// A head-and-shoulders crop of a baked figure (faceSVG's viewBox: x -34..38, y from -126*size, 64*size+8 tall,
        /// sliced into the square box) on a radial background in hue. Used by talk portraits and the pick cards.
        /// </summary>
        public static void Head(RectTransform box, Sprite sprite, string lifeform, string hue, float px = -1)
        {
            if (box.GetComponent<RectMask2D>() == null) box.gameObject.AddComponent<RectMask2D>();
            float P = px > 0 ? px : Mathf.Max(8, box.rect.width > 1 ? box.rect.width : 84);
            var bg = Ui.Raw(box, "Back", Back(hue)); Ui.Stretch(bg.rectTransform);
            if (sprite == null) return;
            float size = SizeOf(lifeform), top = -126 * size, h = 64 * size + 8, cx = 2, cy = top + h / 2;
            float s = P * Mathf.Max(1 / 72f, 1 / h); // px per drawing unit
            var img = new GameObject("Face", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(box, false); img.sprite = sprite; img.raycastTarget = false; img.preserveAspect = false;
            var r = img.rectTransform;
            r.anchorMin = r.anchorMax = new Vector2(.5f, .5f); r.pivot = new Vector2(0, 1);
            r.sizeDelta = new Vector2(110 * s, 136 * s);                      // the sprite's box: x -55..55, y -128..8
            r.anchoredPosition = new Vector2(-(cx + 55) * s, (cy + 128) * s);
        }

        static Texture2D Back(string hue)
        {
            if (backs.TryGetValue(hue, out var t) && t != null) return t;
            return backs[hue] = Ui.Radial(Ui.Hex(hue), Ui.Hex("#17120e"));
        }

        /// <summary>SHARED_FACES.narrator: a pale crystal on night blue.</summary>
        static Texture2D Crystal()
        {
            if (crystal != null) return crystal;
            const int N = 96, SS = 3;
            var poly = new[] { new Vector2(42, 12), new Vector2(62, 36), new Vector2(54, 74), new Vector2(30, 74), new Vector2(22, 36) };
            Color bg = Ui.Hex("#1d2633"), fill = Ui.Hex("#bfe4ff");
            crystal = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Crystal" };
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Color acc = Color.clear;
                    for (int sy = 0; sy < SS; sy++)
                        for (int sx = 0; sx < SS; sx++)
                        {
                            float vx = (x + (sx + .5f) / SS) / N * 84, vy = 84 - (y + (sy + .5f) / SS) / N * 84;
                            float edge = EdgeDist(vx, vy, poly);
                            Color c = InPoly(vx, vy, poly) ? (edge < .75f ? Color.white : fill) : (edge < .75f ? Color.white : bg);
                            acc += c;
                        }
                    px[y * N + x] = acc / (SS * SS);
                }
            crystal.SetPixels(px); crystal.Apply();
            return crystal;
        }

        static bool InPoly(float x, float y, Vector2[] p)
        {
            bool c = false;
            for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
                if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
            return c;
        }

        static float EdgeDist(float x, float y, Vector2[] p)
        {
            float best = float.MaxValue; var q = new Vector2(x, y);
            for (int i = 0; i < p.Length; i++)
            {
                var a = p[i]; var b = p[(i + 1) % p.Length]; var ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(q - a, ab) / ab.sqrMagnitude);
                best = Mathf.Min(best, (a + ab * t - q).magnitude);
            }
            return best;
        }
    }
}
