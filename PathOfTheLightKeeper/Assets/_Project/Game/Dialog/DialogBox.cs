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
    /// The talk window, after castle-comet.html's .dlg: a parchment box at the bottom of the screen with the speaker's
    /// portrait and name, the line typed out, numbered answers (Style answers tagged in their Style's color, Charm
    /// checks with their DC), the Charm roll, and "click to continue". Drives a <see cref="DialogRunner"/>.
    /// The box keeps one size (it only grows for a line too long to fit, and then before it types), and the answers are laid
    /// out hidden while the line types, so nothing moves. Click anywhere or Space/Enter: finish typing, then go on. 1-9: pick an
    /// answer. Esc: close.
    /// </summary>
    public sealed class DialogBox : MonoBehaviour
    {
        static readonly Color Ink = Ui.Hex("#2b1d10"), Ink2 = Ui.Hex("#5a4630"), Edge = Ui.Hex("#8a6a3a"), Gold = Ui.Hex("#c99a3c"),
            Accent = Ui.Hex("#7a2e1c"), Hover = Ui.Hex("#fff4d8"), Ok = Ui.Hex("#3d6b35"), Bad = Ui.Hex("#8a2f22");
        static readonly Dictionary<string, Color> StyleColor = new Dictionary<string, Color>
        {
            ["Serious"] = Ui.Hex("#35577a"), ["Silly"] = Ui.Hex("#8a5a12"), ["Shy"] = Ui.Hex("#5d6e45"), ["Smug"] = Ui.Hex("#6e3f73"),
        };
        const float CharsPerSecond = 2 / .022f, CheckPause = 1.3f, ToastTime = 3.4f, Width = 760, Height = 330;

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

        RectTransform root, back, box, pic, choices, toast;
        Text plate, line, roll, more, toastText;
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

            box = Ui.Box(back, "Box", null);
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(.5f, 0); box.anchoredPosition = new Vector2(0, 20);
            var parch = Ui.Raw(box, "Parchment", Ui.Vertical(Ui.Hex("#f3e6c8"), Ui.Hex("#e6d3a8"))); Ui.Stretch(parch.rectTransform);
            parch.raycastTarget = true; parch.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            Ui.Outline(box, 2, Ink, -2); Ui.Outline(box, 3, Edge);
            var tapBtn = box.gameObject.AddComponent<Button>(); tapBtn.transition = Selectable.Transition.None; tapBtn.onClick.AddListener(Advance);
            var col = box.gameObject.AddComponent<VerticalLayoutGroup>();
            col.padding = new RectOffset(16, 16, 14, 14); col.spacing = 10; col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = true; col.childForceExpandHeight = false;
            box.sizeDelta = new Vector2(Width, Height);

            var head = Ui.HBox(box, 12, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            pic = Ui.Box(head, "Portrait", Ui.Hex("#201810")); Ui.Size(pic, 84, 84);
            var picEdge = Ui.Outline(pic, 2, Gold); picEdge.SetAsLastSibling();
            var words = Ui.VBox(head, 2, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft, true);
            Ui.Size(words, 628); words.GetComponent<LayoutElement>().flexibleWidth = 1;
            plate = Ui.Label(words, "", 18, Accent, FontStyle.Bold);
            line = Ui.Label(words, "", 17, Ink); line.lineSpacing = 1.15f;
            Ui.Size(line, -1, 52).minHeight = 52; line.GetComponent<LayoutElement>().preferredHeight = -1;

            choices = Ui.VBox(box, 4, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft, true);
            choicesShown = choices.gameObject.AddComponent<CanvasGroup>();
            roll = Ui.Label(box, "", 15, Ok, FontStyle.Bold);
            more = Ui.Label(box, "", 13, Ink2, FontStyle.Normal, TextAnchor.LowerRight);
            var moreLe = more.GetComponent<LayoutElement>(); if (moreLe == null) moreLe = more.gameObject.AddComponent<LayoutElement>(); moreLe.ignoreLayout = true;   // always in the bottom corner
            Ui.Pin(more.rectTransform, new Vector2(1, 0), new Vector2(-16, 10), new Vector2(240, 20)); more.rectTransform.pivot = new Vector2(1, 0);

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
            pic.GetChild(pic.childCount - 1).SetAsLastSibling();
            string name = PlateOverride ?? Runner.SpeakerName, role = PlateOverride != null ? PlateSmallOverride ?? "" : Runner.SpeakerRole;
            plate.text = name != "" ? $"{name}  <size=13><color=#5a4630>{role}</color></size>" : "";
            plate.gameObject.SetActive(name != "");
            fullText = ToRich(Runner.Text);
            plainLength = Plain(fullText).Length;
            shown = Application.isPlaying ? 0 : plainLength;
            line.text = Reveal(fullText, (int)shown);
            roll.text = ""; roll.gameObject.SetActive(false);
            Ui.Clear(choices); more.text = ""; more.gameObject.SetActive(false);
            BuildChoices();
            choicesShown.alpha = 0; choicesShown.blocksRaycasts = false;
            // one size for every line; a line too long for it gets a taller box now, before it types, never while it types
            LayoutRebuilder.ForceRebuildLayoutImmediate(box);
            box.sizeDelta = new Vector2(Width, Mathf.Max(Height, LayoutUtility.GetPreferredHeight(box) + 24));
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
            for (int i = 0; i < Runner.Choices.Count; i++)
            {
                var c = Runner.Choices[i]; int idx = i;
                var (row, content, btn) = Ui.Button(choices, "Answer " + (i + 1), new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => Choose(idx), new RectOffset(10, 10, 6, 7));
                btn.transition = Selectable.Transition.None;
                var edge = (RectTransform)row.Find("Edge");
                Hoverable(row.gameObject, row.GetComponent<Image>(), edge);
                var k = Ui.Label(content, $"{i + 1}.", 16, Ink2); Ui.Size(k, 22);
                string text = c.IsStyle
                    ? $"{(Runner.Node.Keep != null ? (c.Keep ? "Keep " : "Change to ") : "")}{c.Style} <i><color=#8a4a6a>{Blurb(c.Style)}</color></i>"
                    : ToRich(c.Answer.Text);
                var ans = Ui.Label(content, text, 16, Ink);
                Ui.Size(ans).flexibleWidth = 1;
                string tag = c.IsStyle ? c.Style : c.Answer.Style;
                if (tag != null) Pill(content, c.IsStyle ? "Style" : tag, StyleColor.TryGetValue(tag, out var sc) ? sc : Ink2);
                if (!c.IsStyle && c.Answer.Check > 0) { var ck = Ui.Label(content, $"Charm {c.Answer.Check}", 12, Accent, FontStyle.Bold); Ui.Size(ck, 64); }
            }
        }

        string Blurb(string style) => Runner.Data.StyleBlurbs.TryGetValue(style, out var b) ? b : "";

        static void Pill(Transform parent, string text, Color color)
        {
            // the row stretches its children to its height (a long answer wraps to 2 lines), so the pill sits centered in a holder
            var holder = Ui.Box(parent, "TagHolder", null);
            var v = holder.gameObject.AddComponent<VerticalLayoutGroup>(); v.childAlignment = TextAnchor.MiddleCenter;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;
            Ui.Size(holder).flexibleWidth = 0;
            var p = Ui.Box(holder, "Tag", null);
            Ui.Outline(p, 1, color);
            var h = p.gameObject.AddComponent<HorizontalLayoutGroup>(); h.padding = new RectOffset(7, 7, 1, 2); h.childControlWidth = h.childControlHeight = true;
            var t = Ui.Label(p, text, 12, color, FontStyle.Bold); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Size(p).flexibleWidth = 0;
        }

        static void Hoverable(GameObject go, Image bg, RectTransform edge)
        {
            var tr = go.AddComponent<EventTrigger>();
            void On(EventTriggerType type, bool hot)
            {
                var e = new EventTrigger.Entry { eventID = type };
                e.callback.AddListener(_ => { bg.color = hot ? Hover : new Color(0, 0, 0, 0); Ui.Tint(edge, hot ? Edge : new Color(0, 0, 0, 0)); });
                tr.triggers.Add(e);
            }
            On(EventTriggerType.PointerEnter, true); On(EventTriggerType.PointerExit, false);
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
