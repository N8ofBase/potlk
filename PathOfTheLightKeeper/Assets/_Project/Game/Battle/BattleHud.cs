using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Battle;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// The battle screen around the field, after hex-3v3.html's battle view: a frame in the active Keeper's Role color
    /// with that Role's gold corner emblems, the top plate (round and turn order), the hint strip, the caption over
    /// whoever acts, floating numbers, tooltips, the Chronicle, the end banner, and the bottom action bar (who, stats,
    /// actions). Built in code with uGUI on a Screen Space - Camera canvas, so camera screenshots include it.
    /// </summary>
    public sealed class BattleHud : MonoBehaviour
    {
        public const float RefW = 1536, RefH = 864, BarH = 128, FrameW = 10;
        static readonly Color Stone1 = RoleLook.Hex("#2a231d"), Stone2 = RoleLook.Hex("#17120e"), BarInk = RoleLook.Hex("#f3e6c8"),
            Muted = RoleLook.Hex("#bfa77a"), Soft = RoleLook.Hex("#cdb98e"), Edge = RoleLook.Hex("#6b5537"), BtnBg = RoleLook.Hex("#3a2e24"),
            Plate = new Color(15 / 255f, 10 / 255f, 6 / 255f, .82f), TeamA = RoleLook.Hex("#c9922c"), TeamB = RoleLook.Hex("#b5462a"),
            Paper = RoleLook.Hex("#f0e2c2"), Ink = RoleLook.Hex("#2b1d10"), Bad = RoleLook.Hex("#f2a08a"), Good = RoleLook.Hex("#a8d4f0");

        public Canvas Canvas { get; private set; }
        Font font;
        RectTransform trays, root, frame, bar, actsBox, orderBox, tagsBox, statsBox, pipsBox, caption, tip, banner, logWin, floats;
        RectTransform frameBorder; Image barEdge, lifeFill;
        RawImage[] corners = new RawImage[4];
        Text title, round, hint, whoName, whoSub, lifeText, captionText, tipText, bannerTitle, bannerText, logText, paceText;
        Action<string> onPress;
        string shownRole;

        // ================================================================ building
        public void Build(Camera cam, Action<string> press, Action again, Action newRivals, Action pace)
        {
            onPress = press;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            Canvas = gameObject.AddComponent<Canvas>();
            Canvas.renderMode = RenderMode.ScreenSpaceCamera; Canvas.worldCamera = cam; Canvas.planeDistance = 1; Canvas.sortingOrder = 30000;
            scaler = gameObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;   // FitTo sizes it from the window every frame
            gameObject.AddComponent<GraphicRaycaster>();
            if (FindAnyObjectByType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<InputSystemUIInputModule>();
            }
            root = (RectTransform)transform;

            // The frame around the field: Role color, a black line each side, a gold line just inside the outer edge.
            frame = Box(root, "Frame", null);
            Stretch(frame, 0, BarH, 0, 0);
            frameBorder = Outline(frame, "Role border", FrameW, Color.white);
            Outline(frame, "Black outer", 2, Color.black, 0);
            Outline(frame, "Black inner", 2, Color.black, FrameW);
            Outline(frame, "Gold line", 2, new Color(RoleLook.Gold2.r, RoleLook.Gold2.g, RoleLook.Gold2.b, .85f), 4);
            for (int i = 0; i < 4; i++)
            {
                var ri = new GameObject("Corner " + i, typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                ri.raycastTarget = false; ri.transform.SetParent(frame, false);
                var rt = ri.rectTransform; rt.sizeDelta = new Vector2(46, 46);
                bool right = i == 1 || i == 3, bottom = i >= 2;
                rt.anchorMin = rt.anchorMax = new Vector2(right ? 1 : 0, bottom ? 0 : 1);
                rt.pivot = new Vector2(.5f, .5f); rt.anchoredPosition = new Vector2(right ? -23 : 23, bottom ? 23 : -23); // the whole emblem on screen, over the frame corner
                ri.uvRect = new Rect(right ? 1 : 0, bottom ? 1 : 0, right ? -1 : 1, bottom ? -1 : 1);
                corners[i] = ri;
            }

            // Top plate: title, round, turn order.
            var plate = Panel(frame, "Top plate", Plate, RoleLook.Gold2);
            plate.anchorMin = plate.anchorMax = plate.pivot = new Vector2(0, 1); plate.anchoredPosition = new Vector2(FrameW + 14, -FrameW - 12);
            var pv = VBox(plate, 2, new RectOffset(12, 12, 5, 7));
            Fit(plate);
            title = Label(pv, "Sparring on the Comet", 17, BarInk, FontStyle.Bold);
            round = Label(pv, "", 13, Soft);
            orderBox = HBox(pv, 4, new RectOffset(0, 0, 2, 0));

            // Hint strip at the bottom of the field.
            var hs = Panel(frame, "Hint", Plate, RoleLook.Gold2);
            hs.anchorMin = hs.anchorMax = hs.pivot = new Vector2(.5f, 0); hs.anchoredPosition = new Vector2(0, FrameW + 10);
            var hv = VBox(hs, 0, new RectOffset(12, 12, 4, 5)); Fit(hs);
            hint = Label(hv, "", 14, BarInk); hint.alignment = TextAnchor.MiddleCenter;
            hv.GetComponent<LayoutElement>().preferredWidth = -1;

            trays = Box(root, "Dice", null); Stretch(trays, 0, 0, 0, 0);
            floats = Box(root, "Floats", null); Stretch(floats, 0, 0, 0, 0);

            // Caption bubble over whoever acts.
            caption = Panel(root, "Caption", new Color(20 / 255f, 14 / 255f, 9 / 255f, .92f), RoleLook.Gold2);
            caption.pivot = new Vector2(.5f, 0); caption.anchorMin = caption.anchorMax = Vector2.zero;
            var cv = VBox(caption, 2, new RectOffset(11, 11, 7, 8)); Fit(caption);
            captionText = Label(cv, "", 14, RoleLook.Hex("#f6ead0")); captionText.supportRichText = true;
            Wrap(captionText, 360);
            caption.gameObject.SetActive(false);

            // The action bar.
            bar = Box(root, "Action bar", Stone2);
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(.5f, 0); bar.sizeDelta = new Vector2(0, BarH); bar.anchoredPosition = Vector2.zero;
            var grad = Box(bar, "Stone", Stone1); Stretch(grad, 0, BarH * .45f, 0, 0);
            barEdge = Box(bar, "Role edge", Color.white).GetComponent<Image>(); var be = (RectTransform)barEdge.transform;
            be.anchorMin = new Vector2(0, 1); be.anchorMax = new Vector2(1, 1); be.pivot = new Vector2(.5f, 1); be.sizeDelta = new Vector2(0, 3);
            var gl = Box(bar, "Gold edge", RoleLook.Gold2); gl.anchorMin = new Vector2(0, 1); gl.anchorMax = new Vector2(1, 1); gl.pivot = new Vector2(.5f, 1); gl.sizeDelta = new Vector2(0, 2); gl.anchoredPosition = new Vector2(0, -3);
            var row = HBox(bar, 0, new RectOffset(0, 0, 6, 0)); Stretch(row, 0, 0, 0, 5);
            var rowLg = row.GetComponent<HorizontalLayoutGroup>(); rowLg.childAlignment = TextAnchor.MiddleCenter; rowLg.childForceExpandHeight = true; rowLg.childControlHeight = true;

            var who = Section(row, "Light Keeper", 210);
            whoName = Label(who, "", 16, BarInk, FontStyle.Bold);
            whoSub = Label(who, "", 12, Soft);
            tagsBox = Flow(who, 220);

            var stats = Section(row, "Stats", 0);
            var lb = Box(stats, "Life bar", RoleLook.Hex("#2a1612")); Layout(lb, 200, 18);
            Outline(lb, "edge", 1, Color.black);
            lifeFill = Box(lb, "Life", RoleLook.Hex("#c4402f")).GetComponent<Image>();
            var lf = (RectTransform)lifeFill.transform; lf.anchorMin = Vector2.zero; lf.anchorMax = new Vector2(1, 1); lf.pivot = new Vector2(0, .5f); lf.offsetMin = new Vector2(1, 1); lf.offsetMax = new Vector2(-1, -1);
            lifeText = Label(lb, "", 12, Color.white); Stretch((RectTransform)lifeText.transform, 0, 0, 0, 0); lifeText.alignment = TextAnchor.MiddleCenter;
            Kill(lifeText.GetComponent<LayoutElement>());
            statsBox = HBox(stats, 4, new RectOffset(0, 0, 2, 0));

            var acts = Section(row, "Actions", 0, out var actsHead);
            pipsBox = HBox(actsHead, 4, new RectOffset(8, 0, 0, 0));
            actsBox = Flow(acts, 620);

            var battle = Section(row, "Battle", 0);
            var bb = HBox(battle, 6, new RectOffset(0, 0, 0, 0));
            SmallButton(bb, "Chronicle", () => logWin.gameObject.SetActive(!logWin.gameObject.activeSelf), "Chronicle\nEvery roll and line of the bout.");
            paceText = SmallButton(bb, "Speed: Normal", () => pace?.Invoke(), "Computer speed\nHow fast the rivals take their turns.");

            // Chronicle window.
            logWin = Panel(root, "Chronicle", Paper, RoleLook.Hex("#8a6a3a"));
            logWin.anchorMin = logWin.anchorMax = logWin.pivot = new Vector2(.5f, .5f); logWin.sizeDelta = new Vector2(560, 420); logWin.anchoredPosition = new Vector2(0, 60);
            var lh = Label(logWin, "Chronicle", 18, Ink, FontStyle.Bold); Place((RectTransform)lh.transform, 14, -10, 300, 26);
            var close = SmallButton(logWin, "Close", () => logWin.gameObject.SetActive(false), null);
            var crt = (RectTransform)close.transform.parent.parent; crt.anchorMin = crt.anchorMax = crt.pivot = new Vector2(1, 1); crt.anchoredPosition = new Vector2(-10, -8);
            logText = Label(logWin, "", 13, Ink); logText.verticalOverflow = VerticalWrapMode.Truncate; logText.horizontalOverflow = HorizontalWrapMode.Wrap;
            var lt = (RectTransform)logText.transform; lt.anchorMin = Vector2.zero; lt.anchorMax = Vector2.one; lt.offsetMin = new Vector2(14, 12); lt.offsetMax = new Vector2(-14, -44);
            logText.alignment = TextAnchor.UpperLeft;
            logWin.gameObject.SetActive(false);

            // End banner.
            banner = Box(root, "Banner", new Color(0, 0, 0, .55f)); Stretch(banner, 0, BarH, 0, 0);
            var card = Panel(banner, "Card", Paper, RoleLook.Hex("#8a6a3a"));
            card.anchorMin = card.anchorMax = card.pivot = new Vector2(.5f, .5f);
            var bv = VBox(card, 10, new RectOffset(24, 24, 18, 20)); bv.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter; Fit(card);
            bannerTitle = Label(bv, "", 24, Ink, FontStyle.Bold); bannerTitle.alignment = TextAnchor.MiddleCenter;
            bannerText = Label(bv, "", 15, Ink); bannerText.alignment = TextAnchor.MiddleCenter; Wrap(bannerText, 340);
            var brow = HBox(bv, 10, new RectOffset(0, 0, 4, 0)); brow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            if (SparringBattle.Farluck) backLabel = BigButton(brow, "Back to the farm", () => UnityEngine.SceneManagement.SceneManager.LoadScene(SparringBattle.ReturnScene));
            else
            {
                BigButton(brow, "Same teams again", again);
                BigButton(brow, "New rivals", newRivals);
                if (SparringBattle.ReturnScene != null) backLabel = BigButton(brow, "Back to the castle", () => UnityEngine.SceneManagement.SceneManager.LoadScene(SparringBattle.ReturnScene));
            }
            banner.gameObject.SetActive(false);

            // Tooltip.
            tip = Panel(root, "Tip", Paper, Ink);
            tip.pivot = new Vector2(0, 1); tip.anchorMin = tip.anchorMax = Vector2.zero;
            var tv = VBox(tip, 0, new RectOffset(10, 10, 7, 8)); Fit(tip);
            tipText = Label(tv, "", 13, Ink); tipText.supportRichText = true; Wrap(tipText, 300);
            foreach (var g in tip.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            tip.gameObject.SetActive(false);
        }

        // ================================================================ updating
        /// <summary>The frame and bar edge take this Role's color, with its gold emblems in the corners.</summary>
        public void SetRole(string role)
        {
            if (role == shownRole) return; shownRole = role;
            var c = RoleLook.Frame(role);
            Tint(frameBorder, c); barEdge.color = c;
            var tex = RoleLook.Emblem(role);
            foreach (var ri in corners) ri.texture = tex;
        }

        public void SetPace(string label) => paceText.text = "Speed: " + label;

        public void SetTop(int roundNo, bool over, IList<Unit> order, Unit current, int turn)
        {
            round.text = over ? "The bout is over." : $"Round {roundNo}{RoundNote}";
            Clear(orderBox);
            for (int i = 0; i < order.Count; i++)
            {
                var u = order[i]; if (!u.Alive) continue;
                bool now = u == current && !over, done = i < turn;
                var chip = Panel(orderBox, "Chip", now ? RoleLook.Gold2 : RoleLook.Hex("#2a221a"), u.Team == "A" ? RoleLook.Gold2 : TeamB);
                var cl = HBox(chip, 0, new RectOffset(7, 7, 2, 3)); Fit(chip);
                var t = Label(cl, u.Name.Replace("Your ", ""), 12, now ? RoleLook.Hex("#22170d") : BarInk);
                if (done && !now) t.color = new Color(t.color.r, t.color.g, t.color.b, .5f);
            }
        }

        public void SetHint(string text) { hint.text = text ?? ""; hint.transform.parent.parent.gameObject.SetActive(!string.IsNullOrEmpty(text)); }

        /// <summary>Fills the bar for unit u, with flow's buttons (on only during your own turn).</summary>
        public void SetBar(BattleFlow flow, Unit u, bool yourTurn, float? shownLife = null)
        {
            bar.gameObject.SetActive(u != null);
            if (u == null) return;
            var B = flow.B;
            whoName.text = u.Name;
            whoSub.text = $"{u.Lifeform} · {u.Branch}{(yourTurn ? " · your turn" : "")}";
            Clear(tagsBox);
            foreach (var (good, text) in BattleFlow.Tags(u)) Tag(tagsBox, text, good);
            float life = shownLife ?? u.Life;   // waits for the dice, like the bars over the Keepers
            ((RectTransform)lifeFill.transform).anchorMax = new Vector2(Mathf.Clamp01(life / u.Max), 1);
            lifeText.text = $"Life {Mathf.RoundToInt(life)} / {u.Max}";
            Clear(statsBox);
            int def = u.Def + (u.Fx.DefUp?.Value ?? 0) + (u.Fx.Def?.Value ?? 0);
            Stat(statsBox, def.ToString(), "Def", false);
            foreach (var s in new[] { Core.Battle.Stat.P, Core.Battle.Stat.E, Core.Battle.Stat.S, Core.Battle.Stat.C })
                Stat(statsBox, B.Stat(u, s).ToString(), BattleFlow.StatWord(s).Substring(0, 3), s == u.Main);
            if (Core.Battle.Bout.Fears(u)) Stat(statsBox, u.Fear.ToString(), "Fear", false);   // 0 to 10: -1, -2, -3 to rolls at 3, 6, 9 (N8, Dec 3)
            Stat(statsBox, B.MoveRange(u).ToString(), "Move", false);
            Clear(pipsBox);
            Pip(pipsBox, u.FreeMove && u == B.Current); Spacer(pipsBox, 4);
            for (int i = 0; i < 2; i++) Pip(pipsBox, u == B.Current && i < u.Actions);
            Clear(actsBox);
            foreach (var a in flow.Actions(u)) ActButton(actsBox, a, flow.Mode == a.Act);
        }

        public void ShowCaption(Unit u, IList<string> lines, Vector2 screen)
        {
            if (lines == null || lines.Count == 0) { caption.gameObject.SetActive(false); return; }
            caption.gameObject.SetActive(true);
            captionText.text = (u != null ? $"<b><color=#ffe2a0>{u.Name}</color></b>\n" : "") + string.Join("\n", lines.Take(7));
            caption.GetComponent<Image>().color = new Color(20 / 255f, 14 / 255f, 9 / 255f, .92f);
            Tint((RectTransform)caption.Find("Edge"), u == null ? RoleLook.Gold2 : u.Team == "A" ? RoleLook.Gold2 : TeamB);
            LayoutRebuilder.ForceRebuildLayoutImmediate(caption);
            var p = ToCanvas(screen);
            var size = caption.rect.size; var R = root.rect.size;
            p.x = Mathf.Clamp(p.x, size.x / 2 + 8, R.x - size.x / 2 - 8);
            p.y = Mathf.Clamp(p.y, BarH + 8, R.y - size.y - 8);
            caption.anchoredPosition = p;
        }

        public void HideCaption() => caption.gameObject.SetActive(false);

        public void Float(Vector2 screen, string text, Color color)
        {
            var t = Label(floats, text, 20, color, FontStyle.Bold);
            Kill(t.GetComponent<LayoutElement>());
            var o = t.gameObject.AddComponent<Outline>(); o.effectColor = RoleLook.Hex("#efe5cc"); o.effectDistance = new Vector2(1.5f, -1.5f);
            var rt = (RectTransform)t.transform; rt.anchorMin = rt.anchorMax = Vector2.zero; rt.pivot = new Vector2(.5f, 0); rt.sizeDelta = new Vector2(160, 30);
            t.alignment = TextAnchor.LowerCenter;
            rt.anchoredPosition = ToCanvas(screen);
            t.gameObject.AddComponent<FloatUp>();
        }

        public void SetLog(IEnumerable<string> lines)
        {
            logText.text = string.Join("\n", lines.Reverse().Take(26));
        }

        public void ShowBanner(string titleText, string text)
        {
            bannerTitle.text = titleText; bannerText.text = text; banner.gameObject.SetActive(true);
            banner.SetAsLastSibling(); tip.SetAsLastSibling();
        }
        public void HideBanner() => banner.gameObject.SetActive(false);

        /// <summary>Added after "Round 2" on the top plate (the garden: " of 4 · 9 of 12 sprouts left").</summary>
        public string RoundNote = "";

        // ---------------------------------------------------------------- a fight's opening card, and someone speaking up
        RectTransform card, speaker; Text cardTitle, cardText, speakerWho, speakerLine, speakerNote; RawImage speakerFace;
        public bool CardOpen => card != null && card.gameObject.activeSelf;
        public bool SpeakerOpen => speaker != null && speaker.gameObject.activeSelf;

        /// <summary>The fight's opening card over the field: its title, what's going on, and how to win; "Fight!" closes it.</summary>
        public void ShowCard(string titleText, string text, string button = "Fight!")
        {
            if (card == null)
            {
                card = Box(root, "Fight card", new Color(0, 0, 0, .5f)); Stretch(card, 0, BarH, 0, 0);
                var paper = Panel(card, "Paper", Paper, RoleLook.Hex("#8a6a3a"));
                paper.anchorMin = paper.anchorMax = paper.pivot = new Vector2(.5f, .5f);
                var v = VBox(paper, 10, new RectOffset(28, 28, 20, 20)); v.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter; Fit(paper);
                cardTitle = Label(v, "", 24, Ink, FontStyle.Bold); cardTitle.alignment = TextAnchor.MiddleCenter;
                cardText = Label(v, "", 16, Ink); cardText.supportRichText = true; Wrap(cardText, 460);
                var row = HBox(v, 10, new RectOffset(0, 0, 6, 0)); row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
                BigButton(row, button, () => card.gameObject.SetActive(false));
            }
            cardTitle.text = titleText; cardText.text = text;
            card.gameObject.SetActive(true); card.SetAsLastSibling(); tip.SetAsLastSibling();
        }
        public void HideCard() { if (card != null) card.gameObject.SetActive(false); }

        /// <summary>Someone speaks up mid-fight (Cecil from the creek bank): their face, name and words, and what it did. A click closes it.</summary>
        public void ShowSpeaker(Texture face, string who, string line, string note)
        {
            if (speaker == null)
            {
                speaker = Panel(root, "Speaker", Paper, RoleLook.Hex("#8a6a3a"));
                speaker.anchorMin = speaker.anchorMax = speaker.pivot = new Vector2(.5f, 1); speaker.anchoredPosition = new Vector2(0, -96);
                var h = HBox(speaker, 16, new RectOffset(16, 22, 14, 14)); Fit(speaker);
                h.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                speakerFace = new GameObject("Face", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>(); speakerFace.transform.SetParent(h, false);
                var le = speakerFace.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.preferredHeight = 96; le.minWidth = le.minHeight = 96;
                var col = VBox(h, 4, new RectOffset(0, 0, 0, 0));
                speakerWho = Label(col, "", 18, RoleLook.Hex("#7a2a1a"), FontStyle.Bold);
                speakerLine = Label(col, "", 17, Ink); speakerLine.supportRichText = true; Wrap(speakerLine, 440);
                speakerNote = Label(col, "", 14, RoleLook.Hex("#2b5f82"), FontStyle.Bold); Wrap(speakerNote, 440);
                var more = Label(col, "▼ click to go on", 12, RoleLook.Hex("#6b5634"), FontStyle.Italic);
                var btn = speaker.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.onClick.AddListener(() => speaker.gameObject.SetActive(false));
            }
            speakerFace.texture = face; speakerFace.enabled = face != null;
            speakerWho.text = who; speakerLine.text = line; speakerNote.text = note ?? "";
            speaker.gameObject.SetActive(true); speaker.SetAsLastSibling(); tip.SetAsLastSibling();
        }
        public void HideSpeaker() { if (speaker != null) speaker.gameObject.SetActive(false); }

        // ---------------------------------------------------------------- the Calamity and Enhancement scroll
        // Like the I Crit You Not app's scroll (scrollPick): the whole table on parchment between two rods, a D12 at the foot
        // (your Keeper clicks it to roll; the computer rolls by itself), the rows flicker while it tumbles, the rolled row
        // lights up in the roller's Role color, then a reveal says what happened, and it rolls back up.
        RectTransform scroll, scrollBody, scrollRows, scrollReveal; LayoutElement scrollBodySize;
        Text scrollKind, scrollTitle, scrollHint, scrollDieNum, revealKind, revealName, revealWords; RawImage scrollDie; Button scrollDieBtn;
        readonly List<Image> scrollRowFills = new List<Image>(); readonly List<Text> scrollRowTexts = new List<Text>();
        bool scrollClicked;
        public bool ScrollOpen => scroll != null && scroll.gameObject.activeSelf;
        static readonly Color RowA = new Color(.59f, .39f, .16f, .11f), RowB = new Color(0, 0, 0, 0);

        void BuildScroll()
        {
            scroll = Box(root, "Scroll", null);
            scroll.anchorMin = scroll.anchorMax = scroll.pivot = new Vector2(.5f, 1); scroll.anchoredPosition = new Vector2(0, -70);
            var col = scroll.gameObject.AddComponent<VerticalLayoutGroup>(); col.childAlignment = TextAnchor.UpperCenter; col.spacing = -4;
            col.childControlWidth = col.childControlHeight = true; col.childForceExpandWidth = false; col.childForceExpandHeight = false;
            Fit(scroll);
            void Rod()
            {   // a wooden roller with gold knobs at both ends
                var rod = Box(scroll, "Rod", null); var le = rod.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = 700; le.preferredHeight = 22;
                var wood = Box(rod, "Wood", RoleLook.Hex("#7a5232")); wood.anchorMin = new Vector2(0, .5f); wood.anchorMax = new Vector2(1, .5f); wood.sizeDelta = new Vector2(-26, 18);
                var shine = Box(wood, "Shine", RoleLook.Hex("#9c6c42")); shine.anchorMin = new Vector2(0, .55f); shine.anchorMax = new Vector2(1, .85f); shine.offsetMin = shine.offsetMax = Vector2.zero;
                foreach (var x in new[] { 0f, 1f })
                {
                    var knob = Box(rod, "Knob", RoleLook.Gold2); knob.anchorMin = knob.anchorMax = new Vector2(x, .5f); knob.sizeDelta = new Vector2(24, 24);
                    knob.GetComponent<Image>().sprite = LightKeeper.Game.Dialog.DialogBox.Circle();
                }
            }
            Rod();
            scrollBody = Box(scroll, "Paper", Paper); scrollBody.gameObject.AddComponent<RectMask2D>();
            scrollBodySize = scrollBody.gameObject.AddComponent<LayoutElement>(); scrollBodySize.preferredWidth = 660;
            foreach (var x in new[] { 0f, 1f })
            {   // the paper's darker edges
                var e = Box(scrollBody, "Edge", RoleLook.Hex("#d9c39a")); e.anchorMin = new Vector2(x, 0); e.anchorMax = new Vector2(x, 1); e.pivot = new Vector2(x, .5f); e.sizeDelta = new Vector2(6, 0);
            }
            var v = VBox(scrollBody, 6, new RectOffset(24, 24, 12, 12)); v.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            v.anchorMin = new Vector2(0, 1); v.anchorMax = Vector2.one; v.pivot = new Vector2(.5f, 1); v.anchoredPosition = Vector2.zero; v.sizeDelta = Vector2.zero;
            var vf = v.gameObject.AddComponent<ContentSizeFitter>(); vf.verticalFit = ContentSizeFitter.FitMode.PreferredSize;   // the table sets how tall the open paper is
            scrollKind = Label(v, "", 13, Ink, FontStyle.Bold); scrollKind.alignment = TextAnchor.MiddleCenter;
            scrollTitle = Label(v, "", 26, Ink, FontStyle.Bold); scrollTitle.alignment = TextAnchor.MiddleCenter;
            // the table: 12 rows in two columns (1 to 6, then 7 to 12)
            scrollRows = HBox(v, 10, new RectOffset(0, 0, 0, 0));
            for (int c = 0; c < 2; c++)
            {
                var column = VBox(scrollRows, 2, new RectOffset(0, 0, 0, 0));
                for (int r = 0; r < 6; r++)
                {
                    var row = HBox(column, 8, new RectOffset(8, 8, 4, 4)); row.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
                    var fill = row.gameObject.AddComponent<Image>(); fill.sprite = Ui.Rounded; fill.type = Image.Type.Sliced; scrollRowFills.Add(fill);
                    var num = Label(row, (c * 6 + r + 1).ToString(), 15, RoleLook.Hex("#7a2a14"), FontStyle.Bold); num.alignment = TextAnchor.UpperRight; Ui.Size(num, 22);
                    var t = Label(row, "", 14, Ink); t.supportRichText = true; Wrap(t, 252); scrollRowTexts.Add(t);
                }
            }
            // the foot: the D12 and what to do
            var foot = HBox(v, 12, new RectOffset(0, 0, 2, 0)); foot.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleCenter;
            var dieBox = Box(foot, "D12", null); var dle = dieBox.gameObject.AddComponent<LayoutElement>(); dle.preferredWidth = dle.preferredHeight = 58;
            scrollDie = new GameObject("Die", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>(); scrollDie.transform.SetParent(dieBox, false); Stretch(scrollDie.rectTransform, 0, 0, 0, 0);
            scrollDieNum = Label(dieBox, "", 22, Color.white, FontStyle.Bold); scrollDieNum.alignment = TextAnchor.MiddleCenter;
            Kill(scrollDieNum.GetComponent<LayoutElement>()); Stretch((RectTransform)scrollDieNum.transform, 0, 4, 0, 0); scrollDieNum.raycastTarget = false;
            scrollDieBtn = dieBox.gameObject.AddComponent<Button>(); scrollDieBtn.targetGraphic = scrollDie; scrollDieBtn.onClick.AddListener(() => scrollClicked = true);
            scrollHint = Label(foot, "", 15, Ink, FontStyle.Bold);
            // the reveal over the paper once it's rolled
            scrollReveal = Panel(scrollBody, "Reveal", RoleLook.Hex("#fbf3df"), RoleLook.Gold2);
            scrollReveal.anchorMin = scrollReveal.anchorMax = scrollReveal.pivot = new Vector2(.5f, .5f);
            var rv = VBox(scrollReveal, 4, new RectOffset(26, 26, 14, 16)); rv.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter; Fit(scrollReveal);
            scrollReveal.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            revealKind = Label(rv, "", 14, Ink, FontStyle.Bold); revealKind.alignment = TextAnchor.MiddleCenter;
            revealName = Label(rv, "", 30, Ink, FontStyle.Bold); revealName.alignment = TextAnchor.MiddleCenter;
            revealWords = Label(rv, "", 17, Ink); revealWords.alignment = TextAnchor.MiddleCenter; revealWords.supportRichText = true; Wrap(revealWords, 420);
            Rod();
            foreach (var g in scroll.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            scrollDie.raycastTarget = true;
        }

        /// <summary>Sets the scroll up for one roll: the table, who rolls, nothing picked yet.</summary>
        void FillScroll(bool calamity, string who, IList<(string name, string words)> rows, bool teamA)
        {
            if (scroll == null) BuildScroll();
            var ink = calamity ? RoleLook.Hex("#8e2430") : RoleLook.Hex("#2f6b3a");
            scrollKind.text = who.ToUpperInvariant(); scrollTitle.text = calamity ? "Calamities" : "Enhancements"; scrollTitle.color = ink;
            for (int i = 0; i < 12; i++)
            {
                scrollRowTexts[i].text = i < rows.Count ? $"<b>{rows[i].name}</b>  {rows[i].words}" : "";
                scrollRowTexts[i].color = Ink; scrollRowFills[i].color = i % 2 == 0 ? RowA : RowB;
            }
            scrollDie.texture = DiceArt.Die(12, 12, teamA); scrollDieNum.color = DiceArt.NumberColor(teamA); scrollDieNum.text = "";
            scrollReveal.gameObject.SetActive(false);
            scroll.gameObject.SetActive(true); scroll.SetAsLastSibling(); if (tip != null) tip.SetAsLastSibling();
        }

        void PickRow(int n, Color hero, bool flick)
        {
            for (int i = 0; i < 12; i++)
            {
                bool on = i == n - 1;
                scrollRowFills[i].color = on ? (flick ? new Color(hero.r, hero.g, hero.b, .34f) : hero) : (i % 2 == 0 ? RowA : RowB);
                scrollRowTexts[i].color = on && !flick ? Color.white : Ink;
            }
            scrollDieNum.text = n.ToString();
        }

        void Reveal(bool calamity, int n, string name, string who, string words)
        {
            revealKind.text = (calamity ? "CALAMITY " : "ENHANCEMENT ") + n; revealKind.color = calamity ? RoleLook.Hex("#8e2430") : RoleLook.Hex("#2f6b3a");
            revealName.text = name; revealName.color = revealKind.color;
            revealWords.text = $"<b>{who}</b> {words}.";
            scrollReveal.gameObject.SetActive(true); scrollReveal.SetAsLastSibling();
        }

        float OpenHeight()
        {
            var content = (RectTransform)scrollBody.GetChild(2);
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(content);
            return LayoutUtility.GetPreferredHeight(content);
        }

        /// <summary>The whole roll on the scroll: it unrolls, waits for your click (mine) or rolls by itself, flickers through
        /// the rows, lands on n in the roller's color, reveals it, and rolls back up. pace scales the timing.</summary>
        public System.Collections.IEnumerator ScrollRoll(bool calamity, int n, string who, IList<(string name, string words)> rows, bool teamA, bool mine, Color hero, float pace)
        {
            FillScroll(calamity, who, rows, teamA);
            float full = OpenHeight(), t = 0;
            while (t < .35f) { t += Time.deltaTime; scrollBodySize.preferredHeight = full * Mathf.SmoothStep(0, 1, t / .35f); yield return null; }
            scrollBodySize.preferredHeight = full;
            scrollClicked = false; scrollDieBtn.interactable = mine;
            scrollHint.text = mine ? "Click the D12 to roll" : who + " rolls…";
            if (mine) { while (!scrollClicked) yield return null; }
            else yield return new WaitForSeconds(.7f * pace);
            scrollDieBtn.interactable = false; scrollHint.text = "Rolling…";
            var rng = new System.Random(n * 31 + rows.Count);
            for (float s = 0; s < 1.1f * pace; s += .085f) { PickRow(rng.Next(1, 13), hero, true); yield return new WaitForSeconds(.085f); }
            PickRow(n, hero, false); scrollHint.text = $"Rolled {n}";
            yield return new WaitForSeconds(.75f * pace);
            var (name, words) = rows[n - 1]; Reveal(calamity, n, name, who, words);
            yield return new WaitForSeconds(2f * pace);
            t = 0;
            while (t < .25f) { t += Time.deltaTime; scrollBodySize.preferredHeight = full * (1 - Mathf.SmoothStep(0, 1, t / .25f)); yield return null; }
            scroll.gameObject.SetActive(false);
        }

        /// <summary>The scroll as it looks once rolled, still (screenshots); revealed adds the result card over it.</summary>
        public void ShowScrollStill(bool calamity, int n, string who, IList<(string name, string words)> rows, bool teamA, Color hero, bool revealed)
        {
            FillScroll(calamity, who, rows, teamA); scrollBodySize.preferredHeight = OpenHeight();
            PickRow(n, hero, false); scrollHint.text = $"Rolled {n}";
            if (revealed) { var (name, words) = rows[n - 1]; Reveal(calamity, n, name, who, words); }
        }

        public void HideScroll() { if (scroll != null) scroll.gameObject.SetActive(false); }

        public void ShowTip(string text, Vector2 screen)
        {
            if (string.IsNullOrEmpty(text)) { HideTip(); return; }
            var parts = text.Split('\n');
            tipText.text = $"<b>{parts[0]}</b>" + (parts.Length > 1 ? "\n" + string.Join("\n", parts.Skip(1)) : "");
            tip.gameObject.SetActive(true); tip.SetAsLastSibling();
            LayoutRebuilder.ForceRebuildLayoutImmediate(tip);
            var p = ToCanvas(screen) + new Vector2(14, -18); var size = tip.rect.size; var R = root.rect.size;
            if (p.y - size.y < 8) p.y = ToCanvas(screen).y + size.y + 12;
            p.x = Mathf.Clamp(p.x, 8, R.x - size.x - 8); p.y = Mathf.Clamp(p.y, size.y + 8, R.y - 8);
            tip.anchoredPosition = p;
        }
        public void HideTip() { if (tip != null) tip.gameObject.SetActive(false); }

        CanvasScaler scaler;

        /// <summary>Sizes the screen for a window w x h pixels: the 1536 x 864 design scaled halfway between the window's
        /// width and height (as before), but never wider than the window, so the bar's buttons stay on screen in a tall or
        /// narrow window, and never so tall that a short window has no room left for the field.</summary>
        public void FitTo(float w, float h)
        {
            if (Canvas == null || scaler == null || w <= 0 || h <= 0) return;
            float s = Ui.FitScale(w, h);
            if (Mathf.Abs(Canvas.scaleFactor - s) > .0001f) { scaler.scaleFactor = s; Canvas.scaleFactor = s; }
        }

        /// <summary>The name on the top plate ("Sparring on the Comet", or where a Farluck fight is).</summary>
        public void SetTitle(string text) { if (title != null) title.text = text; }

        /// <summary>The bar height in screen pixels (so the camera can keep the field above it).</summary>
        public float BarPixels => BarH * (Canvas != null ? Canvas.scaleFactor : 1);
        public float FramePixels => FrameW * (Canvas != null ? Canvas.scaleFactor : 1);

        Vector2 ToCanvas(Vector2 screen) => screen / (Canvas != null && Canvas.scaleFactor > 0 ? Canvas.scaleFactor : 1);

        // ================================================================ Crit Dice trays
        /// <summary>
        /// A new tray of dice at a screen point (beside the roller, toward the target), like the prototype's showRoll.
        /// clearOthers: a new action's tray replaces the old ones; the round's Speed rolls all show at once.
        /// </summary>
        public RectTransform NewTray(Vector2 screen, bool clearOthers)
        {
            if (clearOthers) ClearTrays();
            var t = Box(trays, "Tray", null);
            var lg = t.gameObject.AddComponent<HorizontalLayoutGroup>(); lg.spacing = 4; lg.childAlignment = TextAnchor.MiddleCenter;
            lg.childControlWidth = lg.childControlHeight = true; lg.childForceExpandWidth = lg.childForceExpandHeight = false;
            var f = t.gameObject.AddComponent<ContentSizeFitter>(); f.horizontalFit = f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            t.anchorMin = t.anchorMax = Vector2.zero; t.pivot = new Vector2(.5f, .5f);
            t.anchoredPosition = ToCanvas(screen);
            t.gameObject.AddComponent<CanvasGroup>();
            t.gameObject.AddComponent<TrayLife>();
            return t;
        }

        /// <summary>Drops one die into a tray: it tumbles in from the roller's side, then shows its face.</summary>
        public void AddDie(RectTransform tray, int sides, int value, bool teamA, string label, bool crit, bool fumble, float sizePx, float tumbleSecs, float fromDir)
        {
            float dz = Mathf.Clamp(sizePx / (Canvas != null && Canvas.scaleFactor > 0 ? Canvas.scaleFactor : 1), 24, 52);
            var die = Box(tray, "d" + sides, null); Layout(die, dz, dz);
            if (crit || fumble)
            {
                var g = new GameObject("Glow", typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
                g.transform.SetParent(die, false); g.raycastTarget = false;
                g.texture = DiceArt.Glow(crit ? new Color(1, .86f, .47f, .85f) : new Color(.86f, .12f, .16f, .7f));
                var gr = g.rectTransform; gr.anchorMin = gr.anchorMax = new Vector2(.5f, .5f); gr.sizeDelta = new Vector2(dz * 1.6f, dz * 1.6f);
                g.gameObject.AddComponent<Burst>().delay = tumbleSecs * .6f;
            }
            var body = Box(die, "Body", null); Stretch(body, 0, 0, 0, 0);
            var img = body.gameObject.AddComponent<RawImage>(); img.raycastTarget = false;
            img.texture = DiceArt.Die(sides, value, teamA);
            if (fumble && sides == 20) img.color = new Color(.62f, .62f, .62f, 1);
            if (!DiceArt.HasPips(sides))
            {
                var n = Label(body, value.ToString(), Mathf.RoundToInt(dz * (value > 9 ? .42f : .48f)), DiceArt.NumberColor(teamA), FontStyle.Bold);
                Kill(n.GetComponent<LayoutElement>());
                var nr = (RectTransform)n.transform; nr.anchorMin = nr.anchorMax = new Vector2(.5f, 1 - DiceArt.NumberY(sides)); nr.sizeDelta = new Vector2(dz, dz * .6f);
                n.alignment = TextAnchor.MiddleCenter;
            }
            if (!string.IsNullOrEmpty(label))
            {
                var l = Label(die, label, 11, Color.white);
                Kill(l.GetComponent<LayoutElement>());
                var sh = l.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .9f); sh.effectDistance = new Vector2(1, -1);
                var lr = (RectTransform)l.transform; lr.anchorMin = lr.anchorMax = new Vector2(.5f, 0); lr.pivot = new Vector2(.5f, 1); lr.sizeDelta = new Vector2(120, 14); lr.anchoredPosition = new Vector2(0, -1);
                l.alignment = TextAnchor.UpperCenter;
            }
            var tumble = body.gameObject.AddComponent<Tumble>(); tumble.Init(tumbleSecs, -fromDir * 50);
            tray.GetComponent<TrayLife>().Hold(3f + tumbleSecs);
        }

        public void ClearTrays() { if (trays != null) Clear(trays); }

        // ================================================================ pieces
        void ActButton(RectTransform parent, ActButton a, bool pressed)
        {
            var bg = pressed ? RoleLook.Gold2 : a.Combo ? RoleLook.Hex("#4a3a1e") : BtnBg;
            var p = Panel(parent, a.Act, bg, pressed ? RoleLook.Hex("#ffe2a0") : a.Combo ? RoleLook.Gold2 : Edge);
            var v = VBox(p, 0, new RectOffset(9, 9, 4, 5)); Fit(p);
            var t1 = Label(v, a.Label, 14, pressed ? RoleLook.Hex("#22170d") : BarInk);
            var t2 = Label(v, a.Sub, 11, pressed ? RoleLook.Hex("#3a2a14") : Soft);
            var cg = p.gameObject.AddComponent<CanvasGroup>(); cg.alpha = a.On ? 1 : .4f;
            var b = p.gameObject.AddComponent<Button>(); b.targetGraphic = p.GetComponent<Image>(); b.interactable = a.On;
            var act = a.Act; b.onClick.AddListener(() => onPress?.Invoke(act)); Glow(p, pressed ? RoleLook.Hex("#ffe2a0") : a.Combo ? RoleLook.Gold2 : Edge);
            AddTip(p.gameObject, a.Tip + "\n" + (a.On ? a.Sub : "Not right now: " + a.Sub));
        }

        Text SmallButton(RectTransform parent, string text, Action click, string tipText)
        {
            var p = Panel(parent, text, BtnBg, Edge);
            var v = VBox(p, 0, new RectOffset(9, 9, 5, 6)); Fit(p);
            var t = Label(v, text, 13, BarInk);
            var b = p.gameObject.AddComponent<Button>(); b.targetGraphic = p.GetComponent<Image>(); b.onClick.AddListener(() => click?.Invoke()); Glow(p, Edge);
            if (tipText != null) AddTip(p.gameObject, tipText);
            return t;
        }

        Text backLabel;
        /// <summary>The way-back button's words (Farluck Farm: "Back to the farm" or "Wake on the Comet").</summary>
        public void SetBackLabel(string text) { if (backLabel != null) backLabel.text = text; }

        Text BigButton(RectTransform parent, string text, Action click)
        {
            var p = Panel(parent, text, RoleLook.Gold2, RoleLook.Hex("#8a6416"));
            var v = VBox(p, 0, new RectOffset(14, 14, 7, 8)); Fit(p);
            var t = Label(v, text, 15, RoleLook.Hex("#22170d"), FontStyle.Bold);
            var b = p.gameObject.AddComponent<Button>(); b.targetGraphic = p.GetComponent<Image>(); b.onClick.AddListener(() => click?.Invoke()); Glow(p, RoleLook.Hex("#8a6416"));
            return t;
        }

        void AddTip(GameObject go, string text)
        {
            var tr = go.AddComponent<EventTrigger>();
            var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(e => ShowTip(text, ((PointerEventData)e).position));
            var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => HideTip());
            tr.triggers.Add(enter); tr.triggers.Add(exit);
        }

        void Tag(RectTransform parent, string text, bool good)
        {
            var p = Panel(parent, "Tag", RoleLook.Hex("#2a221a"), good ? RoleLook.Hex("#6fa8c8") : TeamB);
            var v = HBox(p, 0, new RectOffset(5, 5, 1, 2)); Fit(p);
            Label(v, text, 11, good ? Good : Bad);
        }

        void Stat(RectTransform parent, string value, string name, bool main)
        {
            var p = Panel(parent, name, RoleLook.Hex("#2a221a"), main ? RoleLook.Gold2 : Edge);
            var v = VBox(p, 0, new RectOffset(4, 4, 2, 3)); Fit(p);
            v.GetComponent<VerticalLayoutGroup>().childAlignment = TextAnchor.UpperCenter;
            var a = Label(v, value, 16, BarInk, FontStyle.Bold); a.alignment = TextAnchor.MiddleCenter;
            var b = Label(v, name, 10, Muted); b.alignment = TextAnchor.MiddleCenter;
            p.gameObject.AddComponent<LayoutElement>().minWidth = 34;
        }

        void Pip(RectTransform parent, bool on)
        {
            var p = Panel(parent, "Pip", on ? RoleLook.Gold2 : new Color(0, 0, 0, 0), on ? RoleLook.Hex("#ffe2a0") : Muted);
            Layout(p, 10, 10);
        }

        void Spacer(RectTransform parent, float w) { var s = Box(parent, "Gap", null); Layout(s, w, 1); }

        RectTransform Section(RectTransform parent, string head, float width) => Section(parent, head, width, out _);

        RectTransform Section(RectTransform parent, string head, float width, out RectTransform headRow)
        {
            var s = Box(parent, head, null);
            var lg = s.gameObject.AddComponent<VerticalLayoutGroup>();
            lg.padding = new RectOffset(12, 12, 6, 6); lg.spacing = 5; lg.childAlignment = TextAnchor.MiddleLeft;
            lg.childControlWidth = true; lg.childControlHeight = true; lg.childForceExpandWidth = false; lg.childForceExpandHeight = false;
            var le = s.gameObject.AddComponent<LayoutElement>(); if (width > 0) le.preferredWidth = width;
            var line = Box(s, "Divider", Color.black); line.anchorMin = new Vector2(1, 0); line.anchorMax = new Vector2(1, 1); line.pivot = new Vector2(1, .5f); line.sizeDelta = new Vector2(2, 0);
            line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            headRow = HBox(s, 0, new RectOffset(0, 0, 0, 0));
            headRow.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            Label(headRow, head.ToUpperInvariant(), 11, Muted);
            return s;
        }

        // ================================================================ uGUI helpers
        static void Kill(UnityEngine.Object o) { if (o == null) return; if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        static void Clear(RectTransform t) { for (int i = t.childCount - 1; i >= 0; i--) { var c = t.GetChild(i).gameObject; c.SetActive(false); if (Application.isPlaying) Destroy(c); else DestroyImmediate(c); } }

        static RectTransform Box(Transform parent, string name, Color? color)
        {
            var go = new GameObject(name, typeof(RectTransform));
            go.transform.SetParent(parent, false);
            if (color.HasValue) { var img = go.AddComponent<Image>(); img.color = color.Value; }
            return (RectTransform)go.transform;
        }

        /// <summary>A filled box with a rounded edge (the storybook look, Look; small corners for the bar's chips and buttons).</summary>
        static RectTransform Panel(Transform parent, string name, Color fill, Color edge)
        {
            var p = Box(parent, name, fill);
            var img = p.GetComponent<Image>(); img.sprite = Ui.Rounded; img.type = Image.Type.Sliced; img.pixelsPerUnitMultiplier = 1.5f;
            Look.Edge(p, edge, 0, 1.5f);
            return p;
        }

        /// <summary>A button's edge lights gold on hover.</summary>
        static void Glow(RectTransform p, Color edge)
        {
            var e = p.Find("Edge")?.GetComponent<Image>(); if (e == null) return;
            Look.Hover(p.gameObject, null, e, Color.clear, Color.clear, edge, Look.GoldHot);
        }

        /// <summary>A hollow rectangle: four strips of the given width, inset from the parent's edges.</summary>
        static RectTransform Outline(RectTransform parent, string name, float width, Color color, float inset = 0)
        {
            var e = Box(parent, name, null); Stretch(e, inset, inset, inset, inset);
            void Strip(Vector2 aMin, Vector2 aMax, Vector2 offMin, Vector2 offMax)
            {
                var s = Box(e, "Strip", color); s.anchorMin = aMin; s.anchorMax = aMax; s.offsetMin = offMin; s.offsetMax = offMax;
                s.GetComponent<Image>().raycastTarget = false;
            }
            Strip(new Vector2(0, 1), new Vector2(1, 1), new Vector2(0, -width), Vector2.zero);          // top
            Strip(new Vector2(0, 0), new Vector2(1, 0), Vector2.zero, new Vector2(0, width));           // bottom
            Strip(new Vector2(0, 0), new Vector2(0, 1), new Vector2(0, width), new Vector2(width, -width)); // left
            Strip(new Vector2(1, 0), new Vector2(1, 1), new Vector2(-width, width), new Vector2(0, -width)); // right
            return e;
        }

        static void Tint(RectTransform outline, Color c) { foreach (var i in outline.GetComponentsInChildren<Image>(true)) i.color = c; }

        static void Stretch(RectTransform r, float left, float bottom, float right, float top)
        {
            r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one; r.offsetMin = new Vector2(left, bottom); r.offsetMax = new Vector2(-right, -top);
        }

        static void Place(RectTransform r, float x, float y, float w, float h)
        {
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, y); r.sizeDelta = new Vector2(w, h);
        }

        static void Layout(RectTransform r, float w, float h)
        {
            var le = r.gameObject.AddComponent<LayoutElement>(); le.preferredWidth = le.minWidth = w; le.preferredHeight = le.minHeight = h;
        }

        static void Fit(RectTransform r)
        {
            var f = r.gameObject.GetComponent<ContentSizeFitter>() ?? r.gameObject.AddComponent<ContentSizeFitter>();
            f.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var lg = r.GetComponent<HorizontalOrVerticalLayoutGroup>();
            if (lg == null)
            {   // a panel whose content is one child layout: let the panel lay it out
                var v = r.gameObject.AddComponent<VerticalLayoutGroup>(); v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = v.childForceExpandHeight = false;
            }
        }

        static RectTransform VBox(Transform parent, float spacing, RectOffset pad)
        {
            var r = Box(parent, "V", null);
            var lg = r.gameObject.AddComponent<VerticalLayoutGroup>(); lg.spacing = spacing; lg.padding = pad;
            lg.childControlWidth = true; lg.childControlHeight = true; lg.childForceExpandWidth = false; lg.childForceExpandHeight = false;
            r.gameObject.AddComponent<LayoutElement>();
            return r;
        }

        static RectTransform HBox(Transform parent, float spacing, RectOffset pad)
        {
            var r = Box(parent, "H", null);
            var lg = r.gameObject.AddComponent<HorizontalLayoutGroup>(); lg.spacing = spacing; lg.padding = pad;
            lg.childControlWidth = true; lg.childControlHeight = true; lg.childForceExpandWidth = false; lg.childForceExpandHeight = false;
            lg.childAlignment = TextAnchor.MiddleLeft;
            return r;
        }

        /// <summary>A wrapping row (buttons, tags) with a fixed width.</summary>
        RectTransform Flow(Transform parent, float width)
        {
            var r = Box(parent, "Flow", null);
            var fl = r.gameObject.AddComponent<FlowLayout>(); fl.spacing = 5; fl.width = width;
            return r;
        }

        Text Label(Transform parent, string text, int size, Color color, FontStyle style = FontStyle.Normal)
        {
            var go = new GameObject("Text", typeof(RectTransform));
            go.transform.SetParent(parent, false);
            var t = go.AddComponent<Text>(); t.font = font; t.fontSize = size; t.color = color; t.fontStyle = style; t.text = text;
            t.horizontalOverflow = HorizontalWrapMode.Overflow; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            t.alignment = TextAnchor.MiddleLeft;
            go.AddComponent<LayoutElement>();
            return t;
        }

        static void Wrap(Text t, float width)
        {
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            var le = t.GetComponent<LayoutElement>(); le.preferredWidth = width;
        }
    }

    /// <summary>Lays children out left to right, wrapping at a fixed width (like CSS flex-wrap).</summary>
    [RequireComponent(typeof(RectTransform))]
    public sealed class FlowLayout : UIBehaviour, ILayoutElement, ILayoutGroup
    {
        public float spacing = 5, width = 400;
        float height;

        public float minWidth => width; public float preferredWidth => width; public float flexibleWidth => 0;
        public float minHeight => height; public float preferredHeight => height; public float flexibleHeight => 0;
        public float maxWidth => width; public float maxHeight => height;
        public int layoutPriority => 1;

        public void CalculateLayoutInputHorizontal() { }
        public void CalculateLayoutInputVertical() => Arrange(false);
        // sizes go on in the horizontal pass too: a child's own layout (a button's padded row, a tile's column) runs right after
        // this and needs its real width then, or its words and icons are placed for the wrong width
        public void SetLayoutHorizontal() => Arrange(true);
        public void SetLayoutVertical() => Arrange(true);

        void OnTransformChildrenChanged() => LayoutRebuilder.MarkLayoutForRebuild((RectTransform)transform);

        void Arrange(bool set)
        {
            float x = 0, y = 0, rowH = 0;
            foreach (RectTransform c in transform)
            {
                if (!c.gameObject.activeSelf) continue;
                float w = LayoutUtility.GetPreferredWidth(c), h = LayoutUtility.GetPreferredHeight(c);
                if (x > 0 && x + w > width) { x = 0; y += rowH + spacing; rowH = 0; }
                if (set)
                {
                    c.anchorMin = c.anchorMax = c.pivot = new Vector2(0, 1);
                    c.sizeDelta = new Vector2(w, h); c.anchoredPosition = new Vector2(x, -y);
                }
                x += w + spacing; rowH = Mathf.Max(rowH, h);
            }
            height = y + rowH;
        }
    }

    /// <summary>Floating numbers: rise and fade, then go.</summary>
    public sealed class FloatUp : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime;
            transform.localPosition += Vector3.up * 30 * Time.deltaTime;
            var g = GetComponent<Graphic>(); var c = g.color; c.a = Mathf.Clamp01(2.2f - t * 1.6f); g.color = c;
            if (t > 1.4f) Destroy(gameObject);
        }
    }
}

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// A die tumbling in, after the prototype's CSS (@keyframes tumble): from the roller's side, spinning and small,
    /// it bounces past its spot, settles back and shows its face. Outside Play mode it sits still at the end.
    /// </summary>
    public sealed class Tumble : MonoBehaviour
    {
        float dur = .8f, fx, t;
        RectTransform rt; Graphic[] gs;

        public void Init(float seconds, float fromX)
        {
            dur = Mathf.Max(.01f, seconds); fx = fromX; rt = (RectTransform)transform; gs = GetComponentsInChildren<Graphic>(true);
            Pose(Application.isPlaying && seconds > 0 ? 0 : 1);
        }

        void Update() { if (rt == null) return; t += Time.deltaTime; Pose(Mathf.Clamp01(t / dur)); if (t >= dur) enabled = false; }

        static float Ease(float s) => 1 - Mathf.Pow(1 - s, 2.6f);

        void Pose(float k)
        {
            // keyframes: (time, x, y [up], spin [CSS degrees, clockwise], scale)
            Vector4 a, b; float s0, s1;
            if (k < .6f) { a = new Vector4(fx, 40, -560, .5f); b = new Vector4(0, -4, -30, 1.08f); s0 = 0; s1 = .6f; }
            else if (k < .8f) { a = new Vector4(0, -4, -30, 1.08f); b = new Vector4(0, 0, 8, .97f); s0 = .6f; s1 = .8f; }
            else { a = new Vector4(0, 0, 8, .97f); b = new Vector4(0, 0, 0, 1); s0 = .8f; s1 = 1; }
            var v = Vector4.LerpUnclamped(a, b, Ease((k - s0) / (s1 - s0)));
            rt.anchoredPosition = new Vector2(v.x, v.y);
            rt.localRotation = Quaternion.Euler(0, 0, -v.z);
            rt.localScale = Vector3.one * v.w;
            float alpha = Mathf.Clamp01(k / .15f);
            foreach (var g in gs) { var c = g.color; c.a = alpha; g.color = c; }
        }
    }

    /// <summary>The crit or fumble glow behind a die: grows and fades once the die lands.</summary>
    public sealed class Burst : MonoBehaviour
    {
        public float delay;
        float t;
        void Start() { if (Application.isPlaying) Set(0); }
        void Update()
        {
            t += Time.deltaTime; if (t < delay) { Set(0); return; }
            float k = Mathf.Clamp01((t - delay) / 1f); Set(k);
            if (k >= 1) enabled = false;
        }
        void Set(float k)
        {
            transform.localScale = Vector3.one * Mathf.Lerp(.4f, 1.5f, k);
            var g = GetComponent<Graphic>(); var c = g.color; c.a = t < delay ? 0 : 1 - k; g.color = c;
        }
    }

    /// <summary>A tray of dice stays a few seconds after its last die lands, then fades away.</summary>
    public sealed class TrayLife : MonoBehaviour
    {
        float left = 4, fade = .6f;
        public void Hold(float seconds) => left = Mathf.Max(left, seconds);
        void Update()
        {
            left -= Time.deltaTime; if (left > 0) return;
            fade -= Time.deltaTime;
            GetComponent<CanvasGroup>().alpha = Mathf.Clamp01(fade / .6f);
            if (fade <= 0) Destroy(gameObject);
        }
    }
}
