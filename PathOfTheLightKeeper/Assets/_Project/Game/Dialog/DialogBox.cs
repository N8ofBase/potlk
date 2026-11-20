using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using LightKeeper.Core.Dialog;
using LightKeeper.Game.Battle;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightKeeper.Game.Dialog
{
    /// <summary>
    /// The talk window (N8, Nov 19: a storybook speech bubble): the speaker in a round gold medallion at the bottom left, their
    /// line in a parchment bubble with a double gold edge and a tail toward them, their name on a ribbon in their own color, and
    /// your answers as pills below (Style answers tagged in their Style's color, Charm checks with their DC). Then the Charm
    /// roll, and "click to continue". Drives a <see cref="DialogRunner"/>.
    /// The box keeps one size (it only grows for a line too long to fit, and then before it types), and the answers are laid
    /// out hidden while the line types, so nothing moves. Click anywhere or Space/Enter: finish typing, then go on. 1-9: pick an
    /// answer. Esc: close.
    /// </summary>
    public sealed class DialogBox : MonoBehaviour
    {
        static readonly Color Ink = Ui.Hex("#2b1d10"), Ink2 = Ui.Hex("#5a4630"), Edge = Ui.Hex("#8a6a3a"), Gold = Ui.Hex("#c99a3c"),
            DeepGold = Ui.Hex("#9a7228"), Parchment = Ui.Hex("#f4e7c9"), Cream = Ui.Hex("#f6ead0"),
            Accent = Ui.Hex("#7a2e1c"), Ok = Ui.Hex("#3d6b35"), Bad = Ui.Hex("#8a2f22"),
            PillFill = Ui.Hex("#1d1610", .94f), PillHot = Ui.Hex("#3a2b18", .97f), PillEdge = Ui.Hex("#7a6040"), PillEdgeHot = Ui.Hex("#e2bc62");
        // the Style tags, bright enough for the dark pills
        static readonly Dictionary<string, Color> StyleColor = new Dictionary<string, Color>
        {
            ["Serious"] = Ui.Hex("#9cc0e6"), ["Silly"] = Ui.Hex("#f0c25e"), ["Shy"] = Ui.Hex("#b4cf8e"), ["Smug"] = Ui.Hex("#d6a6e0"),
        };
        const float CharsPerSecond = 2 / .022f, CheckPause = 1.3f, ToastTime = 3.4f, Width = 1000, Medal = 150, Gap = 22;
        /// <summary>How far the speaker's bubble sits from the top, and the answers from the bottom (above a screen's dock).</summary>
        public float TopInset = 96, BottomInset = 22;

        public DialogRunner Runner { get; private set; }
        /// <summary>A screen the talk asked for ("play:dig", "room:scrap", "rest", "battle"...).</summary>
        public event Action<string> Exit;
        /// <summary>The talk closed.</summary>
        public event Action Closed;
        /// <summary>Which Create Your Past skin your Keeper wears (for your own portrait).</summary>
        public Func<int> HeroSkin = () => 0;
        /// <summary>Show this face instead of the speaker's (Create Your Past shows your own).</summary>
        public string FaceOverride;
        /// <summary>Show this name plate instead of the speaker's (Create Your Past shows the story's title), and its small line.</summary>
        public string PlateOverride, PlateSmallOverride;

        RectTransform root, back, box, pic, choices, toast, ribbon;
        Image ribbonFill;
        Text plate, plateSmall, line, roll, more, toastText;
        CanvasGroup choicesShown;
        string fullText = ""; float shown; int plainLength;
        float waitUntil = -1; bool rendered;
        float toastLeft;

        public bool IsOpen => Runner != null && Runner.IsOpen || waitUntil > 0;
        public bool Typing => shown < plainLength;
        /// <summary>Waiting after a Charm roll before the reply shows.</summary>
        public bool Pausing => waitUntil > 0;

        // ================================================================ building
        public void Build(Canvas canvas, DialogRunner runner)
        {
            Runner = runner;
            root = (RectTransform)canvas.transform;
            back = Ui.Box(root, "Dialog", new Color(6 / 255f, 8 / 255f, 18 / 255f, .55f)); Ui.Stretch(back);
            // a click anywhere finishes the typing or goes on (the answers still need their own click)
            var backBtn = back.gameObject.AddComponent<Button>(); backBtn.transition = Selectable.Transition.None;
            backBtn.onClick.AddListener(() => { if (Typing || Runner != null && Runner.WaitsForTap) Advance(); });

            // the speaker and their bubble near the top (N8): its top stays put, and it grows down for a long line
            box = Ui.Box(back, "Box", null);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, 1); box.anchoredPosition = new Vector2(0, -TopInset);
            var col = box.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(0, 0, 18, 0); col.childAlignment = TextAnchor.UpperLeft;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            box.sizeDelta = new Vector2(Width, 0); Ui.Fit(box, false, true);

            // the speaker's medallion and the bubble, side by side, their bottoms level
            var row = Ui.Box(box, "Speaker");
            var rl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); rl.spacing = Gap; rl.childAlignment = TextAnchor.LowerLeft;
            rl.childControlWidth = rl.childControlHeight = true; rl.childForceExpandWidth = false; rl.childForceExpandHeight = false;

            var medal = Ui.Box(row, "Medallion"); Ui.Size(medal, Medal, Medal);
            // fixed sizes from the middle (not stretched), so the portrait knows its size before the first layout pass
            RectTransform Mid(RectTransform r, float size) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.sizeDelta = new Vector2(size, size); r.anchoredPosition = Vector2.zero; return r; }
            var disc = Mid(Ui.Box(medal, "Gold", DeepGold), Medal); disc.GetComponent<Image>().sprite = Circle(); disc.GetComponent<Image>().raycastTarget = false;
            var hole = Mid(Ui.Box(medal, "Mask", Color.white), Medal - 14);
            var holeImg = hole.GetComponent<Image>(); holeImg.sprite = Circle(); holeImg.raycastTarget = false;
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            pic = Mid(Ui.Box(hole, "Portrait", Ui.Hex("#201810")), Medal - 14);
            var rim = Mid(Ui.Box(medal, "Rim", Gold), Medal - 8);
            var rimImg = rim.GetComponent<Image>(); rimImg.sprite = CircleRing(); rimImg.raycastTarget = false;

            // the tail: a gold-edged diamond half hidden behind the bubble, pointing at the medallion
            foreach (var (name, size, c) in new[] { ("Tail edge", 36f, DeepGold), ("Tail", 29f, Parchment) })
            {
                var t = Ui.Box(row, name, c); t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; t.GetComponent<Image>().raycastTarget = false;
                t.anchorMin = t.anchorMax = new Vector2(0, 0); t.pivot = new Vector2(.5f, .5f); t.sizeDelta = new Vector2(size, size);
                t.anchoredPosition = new Vector2(Medal + Gap + 3, 52); t.localRotation = Quaternion.Euler(0, 0, 45);
            }

            var bubble = Ui.RoundBox(row, "Bubble", Parchment);
            var bubbleLe = Ui.Size(bubble); bubbleLe.flexibleWidth = 1; bubbleLe.minHeight = Medal;
            var bl = bubble.gameObject.AddComponent<VerticalLayoutGroup>();
            bl.padding = new RectOffset(28, 28, 30, 30); bl.spacing = 8; bl.childControlWidth = bl.childControlHeight = true; bl.childForceExpandWidth = true; bl.childForceExpandHeight = false;
            Ui.RoundEdge(bubble, DeepGold);
            var e2 = Ui.RoundEdge(bubble, Gold); Ui.Stretch(e2.rectTransform, 5, 5, 5, 5); e2.color = new Color(Gold.r, Gold.g, Gold.b, .75f);
            var tapBtn = bubble.gameObject.AddComponent<Button>(); tapBtn.transition = Selectable.Transition.None; tapBtn.onClick.AddListener(Advance);

            // the name ribbon, sitting on the bubble's top edge
            ribbon = Ui.RoundBox(bubble, "Ribbon", Accent); ribbonFill = ribbon.GetComponent<Image>(); ribbonFill.raycastTarget = false;
            ribbon.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            ribbon.anchorMin = ribbon.anchorMax = new Vector2(0, 1); ribbon.pivot = new Vector2(0, .5f); ribbon.anchoredPosition = new Vector2(26, 0);
            var rbl = ribbon.gameObject.AddComponent<HorizontalLayoutGroup>(); rbl.padding = new RectOffset(16, 16, 5, 6); rbl.spacing = 10; rbl.childAlignment = TextAnchor.LowerLeft;
            rbl.childControlWidth = rbl.childControlHeight = true; rbl.childForceExpandWidth = rbl.childForceExpandHeight = false;
            Ui.Fit(ribbon);
            Ui.RoundEdge(ribbon, Ui.Hex("#e2bc62", .8f));
            plate = Ui.Label(ribbon, "", 18, Cream, FontStyle.Bold); plate.horizontalOverflow = HorizontalWrapMode.Overflow;
            plateSmall = Ui.Label(ribbon, "", 13, Ui.Hex("#f6ead0", .78f)); plateSmall.horizontalOverflow = HorizontalWrapMode.Overflow;

            line = Ui.Label(bubble, "", 19, Ink); line.lineSpacing = 1.15f;
            Ui.Size(line, -1, 56).minHeight = 56; line.GetComponent<LayoutElement>().preferredHeight = -1;
            roll = Ui.Label(bubble, "", 15, Ok, FontStyle.Bold);
            more = Ui.Label(bubble, "", 13, Ink2, FontStyle.Italic, TextAnchor.LowerRight);
            var moreLe = more.GetComponent<LayoutElement>(); if (moreLe == null) moreLe = more.gameObject.AddComponent<LayoutElement>(); moreLe.ignoreLayout = true;   // always in the bottom corner
            Ui.Pin(more.rectTransform, new Vector2(1, 0), new Vector2(-22, 10), new Vector2(240, 20)); more.rectTransform.pivot = new Vector2(1, 0);

            // your answers: pills under the bubble
            // your answers at the bottom, just above the screen's own bar (BottomInset); they grow upward
            choices = Ui.VBox(back, 8, new RectOffset(0, 0, 0, 0), TextAnchor.LowerLeft, true);
            choices.anchorMin = choices.anchorMax = choices.pivot = new Vector2(.5f, 0); choices.sizeDelta = new Vector2(Width - Medal - Gap, 0);
            choices.anchoredPosition = new Vector2((Medal + Gap) / 2, BottomInset); Ui.Fit(choices, false, true);
            choicesShown = choices.gameObject.AddComponent<CanvasGroup>();

            // Toasts: a parchment note at the top (warmed to you, your Style, a new clue).
            toast = Ui.Box(root, "Toast", null);
            toast.anchorMin = toast.anchorMax = toast.pivot = new Vector2(.5f, 1); toast.anchoredPosition = new Vector2(0, -60);
            var tb = Ui.Raw(toast, "Back", Ui.Vertical(Ui.Hex("#f3e6c8"), Ui.Hex("#e6d3a8"))); Ui.Stretch(tb.rectTransform); tb.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Outline(toast, 2, Ui.Hex("#c99a3c"));
            var tl = toast.gameObject.AddComponent<VerticalLayoutGroup>(); tl.padding = new RectOffset(14, 14, 8, 9); tl.childControlWidth = tl.childControlHeight = true;
            Ui.Fit(toast);
            toastText = Ui.Label(toast, "", 15, Ink); toastText.horizontalOverflow = HorizontalWrapMode.Overflow;
            toast.gameObject.SetActive(false);

            back.gameObject.SetActive(false);
        }

        // ================================================================ talking
        public void Open(string who, string key = "start")
        {
            Runner.Open(who, key);
            AfterStep();
        }

        /// <summary>Picks answer i (as the buttons and number keys do).</summary>
        public void Choose(int i)
        {
            if (Runner == null || !Runner.IsOpen || Pausing || i < 0 || i >= Runner.Choices.Count) return;
            if (Typing) { FinishTyping(); return; }
            Runner.Choose(i);
            var ev = Runner.TakeEvents();
            if (ev.rolls.Count > 0)
            {   // the prototype shows the roll, waits, then the reply
                Ui.Clear(choices);
                bool ok = ev.rolls.Last().EndsWith("Success!");
                roll.text = ev.rolls.Last(); roll.color = ok ? Ok : Bad; roll.gameObject.SetActive(true);
                more.text = ""; more.gameObject.SetActive(false);
                waitUntil = Time.unscaledTime + CheckPause;
                Handle(ev.exits, ev.toasts);
                rendered = false;
                if (!Application.isPlaying) { waitUntil = -1; Render(); }
                return;
            }
            Handle(ev.exits, ev.toasts);
            Render();
        }

        /// <summary>Click or Space: finish typing, or go on to the next line (or close).</summary>
        public void Advance()
        {
            if (Runner == null || Pausing) return;
            if (Typing) { FinishTyping(); return; }
            if (!Runner.IsOpen) return;
            Runner.Tap();
            AfterStep();
        }

        public void Close() { Runner?.Close(); waitUntil = -1; Render(); }

        public void FinishTyping() { shown = plainLength; line.text = Reveal(fullText, plainLength); ShowChoices(); }

        void AfterStep()
        {
            var ev = Runner.TakeEvents();
            Handle(ev.exits, ev.toasts);
            Render();
        }

        void Handle(List<string> exits, List<string> toasts)
        {
            foreach (var t in toasts) ShowToast(t);
            foreach (var x in exits) Exit?.Invoke(x);
        }

        /// <summary>How dark the screen behind the talk gets (the castle dims; the Create Your Past story doesn't).</summary>
        public void SetDim(float a) { var i = back.GetComponent<Image>(); i.color = new Color(6 / 255f, 8 / 255f, 18 / 255f, a); i.raycastTarget = true; }

        public void ShowToast(string msg)
        {
            toastText.text = ToRich(msg); toast.gameObject.SetActive(true); toast.SetAsLastSibling(); toastLeft = ToastTime;
        }

        // ================================================================ drawing
        void Render()
        {
            rendered = true;
            bool open = Runner.IsOpen;
            if (back.gameObject.activeSelf && !open) { back.gameObject.SetActive(false); Closed?.Invoke(); return; }
            back.gameObject.SetActive(open);
            if (!open) return;
            back.SetAsLastSibling(); if (toast.gameObject.activeSelf) toast.SetAsLastSibling();
            DialogPortraits.Fill(pic, FaceOverride ?? Runner.Face, Runner.Data, Runner.State, HeroSkin());
            string name = PlateOverride ?? Runner.SpeakerName, role = PlateOverride != null ? PlateSmallOverride ?? "" : Runner.SpeakerRole;
            plate.text = name; plateSmall.text = role ?? ""; plateSmall.gameObject.SetActive(!string.IsNullOrEmpty(role));
            ribbon.gameObject.SetActive(name != "");
            string face = FaceOverride ?? Runner.Face;
            ribbonFill.color = face != null && Runner.Data.People.TryGetValue(face, out var who) && face != "you"
                ? Color.Lerp(Ui.Hex(who.Hue), Color.black, .35f) : Accent;
            fullText = ToRich(Runner.Text);
            plainLength = Plain(fullText).Length;
            shown = Application.isPlaying ? 0 : plainLength;
            line.text = Reveal(fullText, (int)shown);
            roll.text = ""; roll.gameObject.SetActive(false);
            Ui.Clear(choices); more.text = ""; more.gameObject.SetActive(false);
            BuildChoices();
            choicesShown.alpha = 0; choicesShown.blocksRaycasts = false;
            // one size for every line; a line too long for it gets a taller box now, before it types, never while it types
            box.anchoredPosition = new Vector2(0, -TopInset); choices.anchoredPosition = new Vector2((Medal + Gap) / 2, BottomInset);
            LayoutRebuilder.ForceRebuildLayoutImmediate(box); LayoutRebuilder.ForceRebuildLayoutImmediate(choices);
            if (!Typing) ShowChoices();
        }

        /// <summary>Shows the answers (laid out hidden while the line typed), or "click to continue".</summary>
        void ShowChoices()
        {
            if (Runner == null || !Runner.IsOpen) return;
            if (Runner.WaitsForTap) { more.text = Runner.TapContinues ? "▼ click to continue" : "▼ click to close"; more.gameObject.SetActive(true); return; }
            choicesShown.alpha = 1; choicesShown.blocksRaycasts = true;
        }

        void BuildChoices()
        {
            int n = Runner.Choices.Count;
            if (n == 0) return;
            // up to 3 short answers share a row; longer ones go 2 to a row
            int longest = Runner.Choices.Max(c => (c.IsStyle ? (c.Style ?? "") + Blurb(c.Style) : Plain(ToRich(c.Answer.Text))).Length);
            int perRow = n <= 3 && longest <= 30 ? n : n == 1 ? 1 : 2;
            RectTransform rowBox = null;
            for (int i = 0; i < n; i++)
            {
                if (i % perRow == 0)
                {
                    rowBox = Ui.Box(choices, "Pills");
                    var h = rowBox.gameObject.AddComponent<HorizontalLayoutGroup>(); h.spacing = 10;
                    h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = false; h.childForceExpandHeight = true;
                }
                var c = Runner.Choices[i]; int idx = i;
                var pill = Ui.RoundBox(rowBox, "Answer " + (i + 1), PillFill);
                var le = Ui.Size(pill); le.preferredWidth = 1; le.flexibleWidth = 1;
                var edge = Ui.RoundEdge(pill, PillEdge);
                var pl = pill.gameObject.AddComponent<HorizontalLayoutGroup>(); pl.padding = new RectOffset(16, 14, 10, 11); pl.spacing = 10; pl.childAlignment = TextAnchor.MiddleLeft;
                pl.childControlWidth = pl.childControlHeight = true; pl.childForceExpandWidth = false; pl.childForceExpandHeight = false;
                var btn = pill.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = pill.GetComponent<Image>(); btn.onClick.AddListener(() => Choose(idx));
                Hoverable(pill.gameObject, pill.GetComponent<Image>(), edge);
                var k = Ui.Label(pill, $"{i + 1}", 16, Gold, FontStyle.Bold); Ui.Size(k, 14);
                string text = c.IsStyle
                    ? $"{(Runner.Node.Keep != null ? (c.Keep ? "Keep " : "Change to ") : "")}{c.Style} <i><color=#d6c3a0>{Blurb(c.Style)}</color></i>"
                    : PillRich(c.Answer.Text);
                var ans = Ui.Label(pill, text, 16, Cream);
                Ui.Size(ans).flexibleWidth = 1;
                string tag = c.IsStyle ? c.Style : c.Answer.Style;
                if (tag != null) Pill(pill, c.IsStyle ? "Style" : tag, StyleColor.TryGetValue(tag, out var sc) ? sc : Gold);
                if (!c.IsStyle && c.Answer.Check > 0) Pill(pill, $"Charm {c.Answer.Check}", PillEdgeHot);
            }
        }

        /// <summary>An answer's words for a dark pill: the italic asides go a soft gold instead of the bubble's brown.</summary>
        static string PillRich(string html) => (html ?? "").Replace("<em>", "<i><color=#d6c3a0>").Replace("</em>", "</color></i>");

        string Blurb(string style) => style != null && Runner.Data.StyleBlurbs.TryGetValue(style, out var b) ? b : "";

        static void Pill(Transform parent, string text, Color color)
        {
            // the pill stretches its children to its height (a long answer wraps to 2 lines), so the tag sits centered in a holder
            var holder = Ui.Box(parent, "TagHolder", null);
            var v = holder.gameObject.AddComponent<VerticalLayoutGroup>(); v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;
            Ui.Size(holder).flexibleWidth = 0;
            var p = Ui.Box(holder, "Tag", null);
            var ring = Ui.RoundEdge(p, color); ring.pixelsPerUnitMultiplier = 1.5f;   // the corners fit a 20px tag
            var h = p.gameObject.AddComponent<HorizontalLayoutGroup>(); h.padding = new RectOffset(9, 9, 0, 0); h.childAlignment = TextAnchor.MiddleCenter;
            h.childControlWidth = h.childControlHeight = true; h.childForceExpandWidth = h.childForceExpandHeight = false;
            var t = Ui.Label(p, text, 12, color, FontStyle.Bold, TextAnchor.MiddleCenter); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var le = Ui.Size(p, -1, 20); le.flexibleWidth = 0; le.flexibleHeight = 0;
        }

        static void Hoverable(GameObject go, Image bg, Image edge)
        {
            var tr = go.AddComponent<EventTrigger>();
            void On(EventTriggerType type, bool hot)
            {
                var e = new EventTrigger.Entry { eventID = type };
                e.callback.AddListener(_ => { bg.color = hot ? PillHot : PillFill; edge.color = hot ? PillEdgeHot : PillEdge; });
                tr.triggers.Add(e);
            }
            On(EventTriggerType.PointerEnter, true); On(EventTriggerType.PointerExit, false);
        }

        static Sprite circle, circleRing;
        /// <summary>A smooth white disc, for the medallion and its mask.</summary>
        static Sprite Circle() => circle != null ? circle : circle = Disc(128, 0);
        /// <summary>A thin ring just inside the disc's edge, for the medallion's rim.</summary>
        static Sprite CircleRing() => circleRing != null ? circleRing : circleRing = Disc(128, 3.5f);
        static Sprite Disc(int n, float ring)
        {
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = ring > 0 ? "Ring" : "Disc" };
            var px = new Color[n * n]; float r = n / 2f - 1;
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = new Vector2(x + .5f - n / 2f, y + .5f - n / 2f).magnitude;
                    float a = Mathf.Clamp01(r - d + .5f);
                    if (ring > 0) a *= Mathf.Clamp01(d - (r - ring) + .5f);
                    px[y * n + x] = new Color(1, 1, 1, a);
                }
            t.SetPixels(px); t.Apply();
            return Sprite.Create(t, new Rect(0, 0, n, n), new Vector2(.5f, .5f), 100);
        }

        // ================================================================ text
        /// <summary>The prototype's HTML in the line (em, b) as Unity rich text.</summary>
        public static string ToRich(string html) =>
            (html ?? "").Replace("<em>", "<i><color=#5a4630>").Replace("</em>", "</color></i>");

        static string Plain(string rich) { var sb = new StringBuilder(); bool tag = false; foreach (var ch in rich) { if (ch == '<') tag = true; else if (ch == '>') tag = false; else if (!tag) sb.Append(ch); } return sb.ToString(); }

        /// <summary>
        /// The first n letters shown and the rest laid out but clear, so the words don't jump around as they type.
        /// Open tags in the shown part are closed at the cut.
        /// </summary>
        public static string Reveal(string rich, int n)
        {
            var sb = new StringBuilder(); var open = new Stack<string>(); int seen = 0, i = 0;
            for (; i < rich.Length && seen < n; i++)
            {
                if (rich[i] == '<')
                {
                    int j = rich.IndexOf('>', i); var tag = rich.Substring(i, j - i + 1); i = j;
                    sb.Append(tag);
                    if (tag.StartsWith("</")) { if (open.Count > 0) open.Pop(); }
                    else open.Push("</" + tag.Substring(1).Split('=', '>')[0] + ">");
                    continue;
                }
                sb.Append(rich[i]); seen++;
            }
            while (open.Count > 0) sb.Append(open.Pop());
            if (i < rich.Length) sb.Append("<color=#00000000>").Append(Plain(rich.Substring(i))).Append("</color>");
            return sb.ToString();
        }

        // ================================================================ every frame
        void Update()
        {
            if (toastLeft > 0) { toastLeft -= Time.unscaledDeltaTime; if (toastLeft <= 0) toast.gameObject.SetActive(false); }
            if (Runner == null) return;
            if (Pausing && Time.unscaledTime >= waitUntil) { waitUntil = -1; Render(); }
            if (!back.gameObject.activeSelf || Pausing) return;
            if (Typing)
            {
                shown = Mathf.Min(plainLength, shown + CharsPerSecond * Time.unscaledDeltaTime);
                line.text = Reveal(fullText, (int)shown);
                if (!Typing) ShowChoices();
            }
            var kb = Keyboard.current; if (kb == null) return;
            if (kb.escapeKey.wasPressedThisFrame) { Close(); return; }
            if (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.numpadEnterKey.wasPressedThisFrame) { Advance(); return; }
            for (int d = 1; d <= 9; d++)
                if (kb[(Key)((int)Key.Digit1 + d - 1)].wasPressedThisFrame || kb[(Key)((int)Key.Numpad1 + d - 1)].wasPressedThisFrame) { Choose(d - 1); return; }
        }
    }
}
