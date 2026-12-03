using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LightKeeper.Game.UI
{
    /// <summary>Small uGUI building helpers for screens built in code (boxes, labels, layouts, outlines, gradients).</summary>
    public static class Ui
    {
        static Font font;
        public static Font Font => font != null ? font : (font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"));

        public static Color Hex(string h, float a = 1) { ColorUtility.TryParseHtmlString(h, out var c); c.a *= a; return c; }

        public static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) UnityEngine.Object.Destroy(o); else UnityEngine.Object.DestroyImmediate(o); }

        public static void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); Kill(c); } }

        /// <summary>A Screen Space - Camera canvas scaled from 1536 x 864, plus an EventSystem if there is none.</summary>
        public static Canvas MakeCanvas(string name, Camera cam, int order)
        {
            var go = new GameObject(name, typeof(RectTransform));
            var c = go.AddComponent<Canvas>(); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = 1; c.sortingOrder = order;
            var s = go.AddComponent<CanvasScaler>(); s.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; s.referenceResolution = new Vector2(1536, 864); s.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;   // never less than the whole 16:9 layout, on any screen shape (the web page is 16:10)
            go.AddComponent<GraphicRaycaster>();
            if (UnityEngine.Object.FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            }
            return c;
        }

        public static RectTransform Box(Transform parent, string name, Color? color = null)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (color.HasValue) { var img = go.AddComponent<Image>(); img.color = color.Value; }
            return (RectTransform)go.transform;
        }

        /// <summary>The scale for a full-window screen designed at 1536 x 864 with a bar along the bottom: halfway between the
        /// window's width and height, but never wider than the window (the bar fits) nor so tall a short window has no room.</summary>
        public static float FitScale(float w, float h) => Mathf.Min(Mathf.Sqrt(w / 1536f * (h / 864f)), w / 1536f, h / (864f * .62f));

        public static void Stretch(RectTransform r, float left = 0, float bottom = 0, float right = 0, float top = 0)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
        }

        public static void Pin(RectTransform r, Vector2 anchor, Vector2 pos, Vector2 size)
        {
            r.anchorMin = r.anchorMax = r.pivot = anchor; r.anchoredPosition = pos; r.sizeDelta = size;
        }

        public static LayoutElement Size(Component c, float w = -1, float h = -1)
        {
            var le = c.GetComponent<LayoutElement>() ?? c.gameObject.AddComponent<LayoutElement>();
            if (w >= 0) le.preferredWidth = le.minWidth = w;
            if (h >= 0) le.preferredHeight = le.minHeight = h;
            return le;
        }

        /// <summary>A hollow rectangle: four strips, inset from the parent's edges.</summary>
        public static RectTransform Outline(Transform parent, float width, Color color, float inset = 0)
        {
            var e = Box(parent, "Edge"); Stretch(e, inset, inset, inset, inset);
            e.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            void Strip(Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
            {
                var s = Box(e, "Strip", color); s.anchorMin = aMin; s.anchorMax = aMax; s.offsetMin = offMin; s.offsetMax = offMax;
                s.GetComponent<Image>().raycastTarget = false;
            }
            Strip(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -width), Vector2.zero);
            Strip(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, width));
            Strip(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, width), new Vector2(width, -width));
            Strip(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-width, width), new Vector2(0, -width));
            return e;
        }

        public static void Tint(RectTransform outline, Color c) { foreach (var i in outline.GetComponentsInChildren<Image>(true)) i.color = c; }

        public static RectTransform VBox(Transform parent, float spacing, RectOffset pad, TextAnchor align = TextAnchor.UpperLeft, bool expandWidth = false)
        {
            var r = Box(parent, "V");
            var lg = r.gameObject.AddComponent<VerticalLayoutGroup>(); lg.spacing = spacing; lg.padding = pad; lg.childAlignment = align;
            lg.childControlWidth = lg.childControlHeight = true; lg.childForceExpandWidth = expandWidth; lg.childForceExpandHeight = false;
            return r;
        }

        public static RectTransform HBox(Transform parent, float spacing, RectOffset pad, TextAnchor align = TextAnchor.MiddleLeft)
        {
            var r = Box(parent, "H");
            var lg = r.gameObject.AddComponent<HorizontalLayoutGroup>(); lg.spacing = spacing; lg.padding = pad; lg.childAlignment = align;
            lg.childControlWidth = lg.childControlHeight = true; lg.childForceExpandWidth = lg.childForceExpandHeight = false;
            return r;
        }

        public static void Fit(Component c, bool w = true, bool h = true)
        {
            var f = c.GetComponent<ContentSizeFitter>() ?? c.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = w ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
            f.verticalFit = h ? ContentSizeFitter.FitMode.PreferredSize : ContentSizeFitter.FitMode.Unconstrained;
        }

        public static Text Label(Transform parent, string text, int size, Color color, FontStyle style = FontStyle.Normal, TextAnchor align = TextAnchor.UpperLeft)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>(); t.font = Font; t.fontSize = size; t.color = color; t.fontStyle = style; t.text = text;
            t.alignment = align; t.supportRichText = true; t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            return t;
        }

        /// <summary>A clickable filled box with an edge; content goes in the returned box (a padded row).</summary>
        public static (RectTransform box, RectTransform content, Button button) Button(Transform parent, string name, Color fill, Color edge, Action click, RectOffset pad = null)
        {
            var b = Box(parent, name, fill);
            Outline(b, 1, edge);
            var content = HBox(b, 6, pad ?? new RectOffset(10, 10, 6, 7)); Stretch(content);
            var lg = b.gameObject.AddComponent<HorizontalLayoutGroup>(); lg.childControlWidth = lg.childControlHeight = true; lg.childForceExpandWidth = false; lg.childForceExpandHeight = false;
            var btn = b.gameObject.AddComponent<Button>(); btn.targetGraphic = b.GetComponent<Image>();
            if (click != null) btn.onClick.AddListener(() => click());
            return (b, content, btn);
        }

        /// <summary>A copy of part of a texture (uv in 0..1, from the bottom left) whose edges fade out, so it can sit over the
        /// original and be scaled without a hard seam. Works on textures that aren't readable (it goes through the GPU).</summary>
        public static Texture2D FeatheredCrop(Texture src, Rect uv, float feather = .22f)
        {
            int w = Mathf.Clamp(Mathf.RoundToInt(src.width * uv.width), 8, 1024), h = Mathf.Clamp(Mathf.RoundToInt(src.height * uv.height), 8, 1024);
            var rt = RenderTexture.GetTemporary(w, h, 0, RenderTextureFormat.ARGB32);
            Graphics.Blit(src, rt, new Vector2(uv.width, uv.height), new Vector2(uv.x, uv.y));
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Lifted patch" };
            t.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            var px = t.GetPixels();
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float ex = Mathf.Min(x + .5f, w - x - .5f) / (w * feather), ey = Mathf.Min(y + .5f, h - y - .5f) / (h * feather);
                    float d = Mathf.Clamp01(Mathf.Min(ex, ey)), k = d * d * (3 - 2 * d);
                    px[y * w + x].a *= k;
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>A soft oval glow: color c in the middle, fading smoothly to clear well inside the edge (no square corners).</summary>
        public static Texture2D SoftGlow(Color c, int n = 128)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Soft glow" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n - .5f, dy = (y + .5f) / n - .5f, d = Mathf.Clamp01(Mathf.Sqrt(dx * dx + dy * dy) / .48f);
                    float k = 1 - d * d * (3 - 2 * d);   // smoothstep: full in the middle, clear by the edge
                    px[y * n + x] = new Color(c.r, c.g, c.b, c.a * k * k);
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        static Sprite rounded;
        /// <summary>A white rounded rectangle (radius 12) that 9-slices, for pills, chips and panels: set Image.type = Sliced and tint it.</summary>
        public static Sprite Rounded
        {
            get
            {
                if (rounded != null) return rounded;
                const int n = 48, r = 12;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Rounded" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        float cx = Mathf.Clamp(x + .5f, r, n - r), cy = Mathf.Clamp(y + .5f, r, n - r);
                        float d = new Vector2(x + .5f - cx, y + .5f - cy).magnitude;
                        px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(r - d + .5f));
                    }
                t.SetPixels(px); t.Apply();
                return rounded = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            }
        }

        static Sprite ring;
        /// <summary>The edge of <see cref="Rounded"/> alone (about 1.6px), 9-sliced, for card and button outlines.</summary>
        public static Sprite Ring
        {
            get
            {
                if (ring != null) return ring;
                const int n = 48, r = 12; const float w = 1.6f;
                var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Ring" };
                var px = new Color[n * n];
                for (int y = 0; y < n; y++)
                    for (int x = 0; x < n; x++)
                    {
                        // signed distance to the rounded square's edge (negative inside)
                        float qx = Mathf.Abs(x + .5f - n / 2f) - (n / 2f - r), qy = Mathf.Abs(y + .5f - n / 2f) - (n / 2f - r);
                        float sd = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
                        px[y * n + x] = new Color(1, 1, 1, Mathf.Clamp01(w / 2 + .5f - Mathf.Abs(sd + w / 2)));
                    }
                t.SetPixels(px); t.Apply();
                return ring = Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100, 0, SpriteMeshType.FullRect, new Vector4(r, r, r, r));
            }
        }

        /// <summary>A rounded outline in color c over the whole of parent (left out of its layout, no clicks).</summary>
        public static Image RoundEdge(Transform parent, Color c)
        {
            var img = new GameObject("Edge", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); Stretch(img.rectTransform);
            img.sprite = Ring; img.type = Image.Type.Sliced; img.color = c; img.raycastTarget = false;
            img.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            return img;
        }

        static readonly System.Collections.Generic.Dictionary<Texture, RenderTexture> blurred = new System.Collections.Generic.Dictionary<Texture, RenderTexture>();
        /// <summary>A soft, blurred copy of a picture (halved again and again, then drawn back up smooth), for backdrops. Kept per picture.</summary>
        public static Texture Blurred(Texture src, int width = 96)
        {
            if (src == null) return null;
            if (blurred.TryGetValue(src, out var done) && done != null && done.IsCreated()) return done;
            int w = src.width, h = src.height; Texture from = src; RenderTexture temp = null;
            while (w / 2 >= width)
            {
                w /= 2; h = Mathf.Max(4, h / 2);
                var rt = RenderTexture.GetTemporary(w, h, 0); rt.filterMode = FilterMode.Bilinear;
                Graphics.Blit(from, rt);
                if (temp != null) RenderTexture.ReleaseTemporary(temp);
                temp = rt; from = rt;
            }
            var result = new RenderTexture(w, h, 0) { filterMode = FilterMode.Bilinear, wrapMode = TextureWrapMode.Clamp, name = "Blurred " + src.name };
            result.Create(); Graphics.Blit(from, result);
            if (temp != null) RenderTexture.ReleaseTemporary(temp);
            return blurred[src] = result;
        }

        /// <summary>A rounded box in color c (see <see cref="Rounded"/>).</summary>
        public static RectTransform RoundBox(Transform parent, string name, Color c)
        {
            var b = Box(parent, name, c); var img = b.GetComponent<Image>(); img.sprite = Rounded; img.type = Image.Type.Sliced;
            return b;
        }

        /// <summary>A soft radial gradient (the prototype's portrait backgrounds: a color at 50% 35%, fading to dark).</summary>
        public static Texture2D Radial(Color inner, Color outer, float cx = .5f, float cy = .35f, int n = 64)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Radial" };
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + .5f) / n - cx, dy = 1 - (y + .5f) / n - cy, d = Mathf.Sqrt(dx * dx + dy * dy) / .75f;
                    px[y * n + x] = Color.Lerp(inner, outer, Mathf.Clamp01(d));
                }
            t.SetPixels(px); t.Apply();
            return t;
        }

        /// <summary>A vertical two-color gradient (parchment, stone).</summary>
        public static Texture2D Vertical(Color top, Color bottom, int n = 32)
        {
            var t = new Texture2D(1, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Vertical" };
            for (int y = 0; y < n; y++) t.SetPixel(0, y, Color.Lerp(bottom, top, y / (n - 1f)));
            t.Apply();
            return t;
        }

        /// <summary>A vertical scroll view; returns its content, a padded column that grows with what's in it.</summary>
        public static RectTransform Scroll(Transform parent, string name, RectOffset pad, float spacing, out ScrollRect scroll)
        {
            var view = Box(parent, name, new Color(0, 0, 0, 0));
            view.gameObject.AddComponent<RectMask2D>();
            scroll = view.gameObject.AddComponent<ScrollRect>();
            scroll.horizontal = false; scroll.scrollSensitivity = 40; scroll.movementType = ScrollRect.MovementType.Clamped;
            var content = Box(view, "Content");
            content.anchorMin = new Vector2(0, 1); content.anchorMax = new Vector2(1, 1); content.pivot = new Vector2(.5f, 1); content.sizeDelta = Vector2.zero;
            var lg = content.gameObject.AddComponent<VerticalLayoutGroup>(); lg.padding = pad; lg.spacing = spacing;
            lg.childControlWidth = lg.childControlHeight = true; lg.childForceExpandWidth = true; lg.childForceExpandHeight = false;
            content.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            scroll.viewport = view; scroll.content = content;
            return content;
        }

        public static RawImage Raw(Transform parent, string name, Texture tex)
        {
            var go = new GameObject(name, typeof(RectTransform), typeof(RawImage));
            go.transform.SetParent(parent, false);
            var r = go.GetComponent<RawImage>(); r.texture = tex; r.raycastTarget = false;
            return r;
        }
    }
}
