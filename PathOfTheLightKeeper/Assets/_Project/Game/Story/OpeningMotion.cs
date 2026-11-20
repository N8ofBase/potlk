using System.Collections.Generic;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.UI;

namespace LightKeeper.Game.Story
{
    /// <summary>
    /// The gentle motion over the opening's baked paintings (world-intro.html's tw, flick, streak and breathe animations,
    /// which the bake freezes): twinkling stars and motes, flickering eyes, rising embers, drifting comet dust and the
    /// crest's slow glow. Laid out in the painting's 960 x 540 pixels; Strength fades it in with the painting.
    /// </summary>
    public class OpeningMotion : MonoBehaviour
    {
        enum Kind { Twinkle, Flicker, Rise, Drift, Breathe }
        class Bit { public RawImage img; public Kind kind; public Vector2 at; public float size, alpha, phase, speed, travel; }

        readonly List<Bit> bits = new List<Bit>();
        RectTransform layer; float t;
        public float Strength = 1;
        static Texture glow;

        public void Show(RectTransform into, int scene)
        {
            layer = into; Clear(); t = 0;
            var r = new System.Random(1000 + scene);
            float R() => (float)r.NextDouble();
            Color white = Ui.Hex("#ffffff"), warm = Ui.Hex("#fff4d0"), ember = Ui.Hex("#ff9a3a"), red = Ui.Hex("#ff5a3a"), ice = Ui.Hex("#e8f6ff");
            void Stars(int n, float y1) { for (int i = 0; i < n; i++) Add(Kind.Twinkle, new Vector2(R() * 960, R() * y1), 3 + R() * 3, white, .55f + R() * .4f, R() * 6.3f, 2.1f); }
            switch (scene)
            {
                case 0:   // Love: warm motes in rings around the light
                    for (int i = 0; i < 46; i++) { float a = R() * 6.283f, d = 50 + R() * 400; Add(Kind.Twinkle, new Vector2(480 + Mathf.Cos(a) * d, 270 + Mathf.Sin(a) * d * .62f), 4 + R() * 4, warm, .9f, R() * 6.3f, 2.1f); }
                    Add(Kind.Breathe, new Vector2(480, 270), 260, warm, .32f, 0, .9f);
                    break;
                case 1: Stars(40, 540); Add(Kind.Breathe, new Vector2(480, 270), 200, warm, .3f, 0, .9f); break;   // the sparks
                case 2: Stars(40, 540); break;   // Talus
                case 3:   // the five peoples: dust in the evening light
                    for (int i = 0; i < 14; i++) Add(Kind.Rise, new Vector2(R() * 960, 200 + R() * 260), 4 + R() * 3, warm, .5f, R(), .05f + R() * .04f, 60);
                    break;
                case 4:   // red cloaks: stars at dusk and their eyes
                    Stars(16, 220);
                    foreach (var (x, y, s) in new[] { (440.8f, 284.4f, 1.2f), (538.1f, 270.8f, .9f), (593.7f, 258.4f, .7f) })
                        Add(Kind.Flicker, new Vector2(x, y), 16 * s, red, .9f, x * .01f, 3.9f);
                    break;
                case 5:   // the Legion's fire: embers
                    for (int i = 0; i < 34; i++) Add(Kind.Rise, new Vector2(R() * 960, 430 + R() * 60), 4 + R() * 4, ember, .9f, R(), .12f + R() * .12f, 260 + R() * 160);
                    break;
                case 6:   // the comet: stars and dust drifting off its tail
                    Stars(30, 540);
                    for (int i = 0; i < 26; i++) { float x = 330 - R() * 360; Add(Kind.Drift, new Vector2(x, 300 + (330 - x) * (.2f + R() * .35f) + (R() - .5f) * 40), 3 + R() * 3, ice, .7f, R(), .05f + R() * .05f, 160); }
                    break;
                case 7:   // the Light Keepers: sparkles and rising motes
                    foreach (var (x, y) in new[] { (400f, 250f), (560f, 230f), (440f, 180f), (530f, 320f) }) Add(Kind.Twinkle, new Vector2(x, y), 14, white, 1, x * .02f, 2.1f);
                    for (int i = 0; i < 18; i++) Add(Kind.Rise, new Vector2(300 + R() * 360, 300 + R() * 120), 4 + R() * 3, warm, .7f, R(), .06f + R() * .05f, 200);
                    break;
                case 8:   // the title: stars and the Mandala Crest's slow breath
                    Stars(44, 540);
                    Add(Kind.Breathe, new Vector2(480, 97), 300, Ui.Hex("#7fd8ff"), .38f, 0, .9f);
                    break;
            }
            Update();
        }

        public void Clear() { foreach (var b in bits) if (b.img != null) Ui.Kill(b.img.gameObject); bits.Clear(); }

        void Add(Kind kind, Vector2 at, float size, Color c, float alpha, float phase, float speed, float travel = 0)
        {
            if (glow == null) glow = Ui.SoftGlow(Color.white);
            var img = Ui.Raw(layer, kind.ToString(), glow); img.raycastTarget = false;
            var rt = img.rectTransform; rt.anchorMin = rt.anchorMax = new Vector2(0, 1); rt.pivot = new Vector2(.5f, .5f);
            rt.sizeDelta = new Vector2(size, size); rt.anchoredPosition = new Vector2(at.x, -at.y);
            img.color = new Color(c.r, c.g, c.b, 0);
            bits.Add(new Bit { img = img, kind = kind, at = at, size = size, alpha = alpha, phase = phase, speed = speed, travel = travel });
        }

        void Update()
        {
            t += Application.isPlaying ? Time.deltaTime : 0;
            foreach (var b in bits)
            {
                if (b.img == null) continue;
                float a = b.alpha; var rt = b.img.rectTransform;
                switch (b.kind)
                {
                    case Kind.Twinkle: a *= .25f + .75f * (.5f + .5f * Mathf.Cos(t * b.speed + b.phase)); break;
                    case Kind.Flicker: a *= .6f + .4f * (.5f + .5f * Mathf.Cos(t * b.speed + b.phase)); break;
                    case Kind.Breathe:
                        float s = .5f + .5f * Mathf.Sin(t * b.speed);
                        a *= .6f + .4f * s; rt.sizeDelta = Vector2.one * b.size * (1 + .05f * s);
                        break;
                    case Kind.Rise:
                    case Kind.Drift:
                        float p = Mathf.Repeat(b.phase + t * b.speed, 1);
                        a *= Mathf.Sin(p * Mathf.PI);   // fades in, then out, before it loops
                        var off = b.kind == Kind.Rise ? new Vector2(Mathf.Sin(p * 6 + b.phase * 9) * 8, -b.travel * p) : new Vector2(-b.travel * p, b.travel * .3f * p);
                        rt.anchoredPosition = new Vector2(b.at.x + off.x, -(b.at.y + off.y));
                        break;
                }
                var c = b.img.color; c.a = a * Strength; b.img.color = c;
            }
        }
    }
}
