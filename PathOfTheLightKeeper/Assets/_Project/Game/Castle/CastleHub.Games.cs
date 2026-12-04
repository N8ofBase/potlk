using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Castle;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Dialog;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace LightKeeper.Game.Castle
{
    /// <summary>The castle's minigames on screen: the Scrap Yard dig, the Farm and the Kitchen (rules in Core/Castle/CastleGames).</summary>
    public sealed partial class CastleHub
    {
        public DigGame Dig { get; private set; }
        public FarmGame Farm { get; private set; }
        public CookGame Cook { get; private set; }

        static readonly Color HexSand = Ui.Hex("#9a8a64"), HexDug = Ui.Hex("#4a3a26"), HexFound = Ui.Hex("#e8c260"), HexWater = Ui.Hex("#3f7fa6"), HexSoil = Ui.Hex("#6a4a2a"),
            HexWet = Ui.Hex("#4a321c"), HexLine = Ui.Hex("#1d140c"),
            HexRough = Ui.Hex("#8a7a54"), HexWilted = Ui.Hex("#5a4a3a"), HexCreek = Ui.Hex("#5e4a36"), HexWild = new Color(.24f, .35f, .18f, .55f);
        static Texture2D hexTex;

        public void StartGame(string game)
        {
            switch (game)
            {
                case "dig": StartDig(); break;
                case "farm": ShowFarm(); break;
                case "kitchen": ShowKitchen(); break;
                default: Box.ShowToast("No minigame " + game); break;
            }
        }

        /// <summary>The game's header: who runs the room, the room, the game, and the way back.</summary>
        void GameShell(string roomId, string title)
        {
            var r = Rules.Room(roomId); var accent = Accent(roomId);
            var head = Ui.HBox(main, 16, new RectOffset(0, 0, 0, 2), TextAnchor.MiddleLeft);
            var pic = Ui.RoundBox(head, "Face", Ui.Hex("#3a2f25")); Ui.Size(pic, 68, 68);
            pic.gameObject.AddComponent<Mask>().showMaskGraphic = true; Face(pic, r.Who, 68);
            Ui.RoundEdge(pic, accent);
            var words = Ui.VBox(head, 0, new RectOffset(0, 0, 2, 0)); Ui.Size(words, 744);
            Eyebrow(words, r.Name).color = accent; Heading(words, title, 30);
            Btn(head, "Back to the " + r.Name, () => ShowRoom(roomId));
            var rule = Ui.Box(main, "Rule", new Color(accent.r, accent.g, accent.b, .28f)); rule.gameObject.AddComponent<LayoutElement>().preferredHeight = 2;
        }

        /// <summary>A pointy-top hexagon with a dark edge (white, tinted per use).</summary>
        static Texture2D HexTexture()
        {
            if (hexTex != null) return hexTex;
            int w = 96, h = 110; hexTex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Hex" };
            var px = new Color[w * h]; float R = 54.5f, cx = w / 2f, cy = h / 2f;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float dx = Mathf.Abs(x + .5f - cx), dy = Mathf.Abs(y + .5f - cy);
                    // distance inside a pointy-top hexagon of circumradius R (negative outside)
                    float d = Mathf.Min(R * .866f - dx, R * .866f - (dx * .5f + dy * .866f));
                    float a = Mathf.Clamp01(d + .5f);
                    float edge = Mathf.Clamp01(3.5f - d);
                    var c = Color.Lerp(Color.white, new Color(.11f, .08f, .05f, 1), edge); c.a = a;
                    px[y * w + x] = c;
                }
            hexTex.SetPixels(px); hexTex.Apply();
            return hexTex;
        }

        static Texture2D starTex;
        /// <summary>A five-point star with a dark edge (white, tinted per use).</summary>
        static Texture2D StarTexture()
        {
            if (starTex != null) return starTex;
            int n = 64; starTex = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Star" };
            var pts = new Vector2[10];
            for (int i = 0; i < 10; i++) { float a = Mathf.PI / 2 + i * Mathf.PI / 5, rr = i % 2 == 0 ? 30 : 12.5f; pts[i] = new Vector2(32 + rr * Mathf.Cos(a), 33 + rr * Mathf.Sin(a)); }
            float Dist(Vector2 p)
            {   // signed distance to the star's outline: positive inside
                float best = float.MaxValue; bool inside = false;
                for (int i = 0, j = 9; i < 10; j = i++)
                {
                    Vector2 a = pts[i], b = pts[j];
                    if ((a.y > p.y) != (b.y > p.y) && p.x < (b.x - a.x) * (p.y - a.y) / (b.y - a.y) + a.x) inside = !inside;
                    var ab = b - a; float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    best = Mathf.Min(best, (p - (a + ab * t)).magnitude);
                }
                return inside ? best : -best;
            }
            var px = new Color[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float d = Dist(new Vector2(x + .5f, y + .5f));
                    var c = Color.Lerp(Color.white, new Color(.11f, .08f, .05f, 1), Mathf.Clamp01(2.5f - d)); c.a = Mathf.Clamp01(d + 2f);
                    px[y * n + x] = c;
                }
            starTex.SetPixels(px); starTex.Apply();
            return starTex;
        }

        /// <summary>A hexagon in a board at (x, y) center, size = circumradius in board units.</summary>
        (RawImage img, Button btn, Text label, Text sub) HexCell(RectTransform board, float x, float y, float size, Color fill, Action click)
        {
            var img = Ui.Raw(board, "Hex", HexTexture()); img.color = fill; img.raycastTarget = click != null;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(.5f, .5f);
            r.sizeDelta = new Vector2(size * 2 * 96 / 110f, size * 2); r.anchoredPosition = new Vector2(x, -y);
            Button btn = null;
            if (click != null) { btn = img.gameObject.AddComponent<Button>(); btn.targetGraphic = img; var cb = btn.colors; cb.highlightedColor = new Color(1.06f, 1.05f, 1.02f); btn.colors = cb; btn.onClick.AddListener(() => click()); }
            var label = Ui.Label(r, "", 20, Ui.Hex("#fff4d8"), FontStyle.Bold, TextAnchor.MiddleCenter); Ui.Stretch(label.rectTransform);
            label.gameObject.AddComponent<Outline>().effectColor = HexLine;
            var sub = Ui.Label(r, "", 11, Ui.Hex("#c9b38a"), FontStyle.Normal, TextAnchor.MiddleCenter); Ui.Pin(sub.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -size * .58f), new Vector2(size * 1.7f, 16));
            sub.gameObject.AddComponent<Outline>().effectColor = HexLine;
            return (img, btn, label, sub);
        }

        /// <summary>The column beside the last <see cref="Board"/>: the score, the roll and the buttons go here, so a game fits without scrolling.</summary>
        RectTransform beside; float besideW;

        RectTransform Board(float w, float h)
        {
            var area = Ui.HBox(main, 22, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            var holder = Ui.Box(area, "Board holder"); Ui.Size(holder, w + 26, h + 26);
            besideW = Mathf.Max(260, 1040 - (w + 26) - 22);
            beside = Ui.VBox(area, 10, new RectOffset(0, 0, 4, 0), TextAnchor.UpperLeft, true); Ui.Size(beside, besideW);
            var wrap = Ui.RoundBox(holder, "Board", Ui.Hex("#3e3222")); Ui.Pin(wrap, new Vector2(0, 1), Vector2.zero, new Vector2(w + 26, h + 26)); wrap.pivot = new Vector2(0, 1);
            var depth = Ui.Raw(wrap, "Depth", Ui.SoftGlow(new Color(.5f, .42f, .27f, .9f))); depth.raycastTarget = false; Ui.Stretch(depth.rectTransform, -30, -30, -30, -30);
            wrap.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(10, 10);
            Ui.RoundEdge(wrap, Edge);
            var b = Ui.Box(wrap, "Cells"); Ui.Pin(b, new Vector2(0, 1), new Vector2(13, -13), new Vector2(w, h)); b.pivot = new Vector2(0, 1);
            return b;
        }

        /// <summary>A D20 that tumbles in, in your Crit Dice colors (gold on a crit 20, ember on a 1).</summary>
        void RollDie(Transform parent, int value)
        {
            var body = value == 20 ? Frost : value == 1 ? Ember : Ui.Hex(Story.Dice.TryGetValue("body", out var bodies) ? bodies.FirstOrDefault(o => o.Key == Save.diceBody)?.Color ?? "#e8c260" : "#e8c260");
            var num = Ui.Hex(Story.Dice.TryGetValue("num", out var nums) ? nums.FirstOrDefault(o => o.Key == Save.diceNumbers)?.Color ?? "#1d140c" : "#1d140c");
            var die = Ui.Raw(parent, "D20", DiceArt.Die(20, value, body, num)); Ui.Size(die, 72, 72);
            if (Application.isPlaying) die.gameObject.AddComponent<Tumble>();
        }

        void ResultLine(GameResult res, Action again, string againText, RectTransform into = null, float width = 986)
        {
            var parent = into ?? main;
            var row = Ui.HBox(parent, 14, new RectOffset(0, 0, 4, 0), TextAnchor.MiddleLeft);
            if (res.Roll > 0) RollDie(row, res.Roll);
            var words = Ui.VBox(row, 4, new RectOffset(0, 0, 0, 0)); Ui.Size(words, width - (res.Roll > 0 ? 86 : 0));
            if (res.Lead != null) Ui.Label(words, res.Lead, 15, Soft);
            Ui.Label(words, res.Text, 17, Ink);
            var btns = Row(parent, width);
            Btn(btns, againText, again, true);
            Btn(btns, "Back to the castle", ShowHall);
        }

        // ================================================================ the Scrap Yard
        /// <summary>The dig in progress from Scrap Yard level 2 (null at level 1, which plays Dig).</summary>
        public DigDown Down { get; private set; }
        string digNote;

        string DigAgainText => Rules.DigsLeft > 0 ? $"Dig again ({Rules.DigsLeft} left today)" : "Dig again";

        public void StartDig()
        {
            if (Rules.DugToday) { Box.ShowToast("Shnee: \"" + Rules.NotToday("dug") + "\""); return; }   // three digs a day (N8, Dec 3)
            Rules.MarkDug(); Keep();
            digNote = null;
            if (S.Level("scrap") >= 2) { Dig = null; Down = new DigDown(Rules, Dice, Save.warm.Contains("shnee")); ShowDigDown(); }
            else { Down = null; Dig = new DigGame(Rules, Dice, Save.warm.Contains("shnee")); ShowDig(); }
        }

        /// <summary>The Scrap Yard's upgrade button, on the dig screen before the first dig.</summary>
        void ScrapUpButton()
        {
            var label = Rules.ScrapUpLabel; if (label == null) return;
            Wrap(Btn(beside, label, () =>
            {
                bool bought = Rules.UpgradeScrap(out var said); Keep();
                if (bought) { StartDig(); RefreshSide(); }   // the prototype starts a new dig at the new level
                digNote = said; if (Down != null) ShowDigDown(); else ShowDig();
            }));
        }

        /// <summary>A button as wide as the column beside the board, its words wrapping inside it (straight in the column, not in a
        /// wrapping row, so it keeps that width every time the screen redraws).</summary>
        Button Wrap(Button b)
        {
            var t = b.GetComponentInChildren<Text>(); if (t == null) return b;
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            float room = besideW - 40 - (b.GetComponentsInChildren<RawImage>().Length > 0 ? 40 : 0);
            var le = t.GetComponent<LayoutElement>(); if (le == null) le = t.gameObject.AddComponent<LayoutElement>();
            le.preferredWidth = le.minWidth = room;
            return b;
        }

        public void ShowDigDown()
        {
            Clear("dig", "scrap");
            var d = Down; var b = d.B; var L = b.L;
            GameShell("scrap", "Dig down");
            Words(main, "Find every star on a layer to climb down to the next, where the finds are rarer. Each star gives back 2 digs. Shnee's calls point to the nearest star; a hidden Cache sits somewhere too." +
                (L.Boulders > 0 ? " Boulders take 2 digs." : "") + (L.Cracks > 0 ? " Cracked patches cave in and cost a dig." : "") + " You keep everything you find.", 15, Soft);
            float size = 30, w = Mathf.Sqrt(3) * size;
            var board = Board(w * (L.Cols + .5f) + 12, size * 1.5f * (L.Rows - 1) + size * 2 + 12);
            Words(beside, $"Layer <b>{d.Layer + 1}</b>: {L.Name}\nStars <b>{b.Found.Count} of {L.Stars}</b>     Digs left: <b>{d.Left}</b>" + (d.Tool != null ? $"\nTool: <b>{d.ToolName(d.Tool)}</b>" : ""), 16, Soft);
            if (d.CanChooseTool)
            {
                foreach (var t in d.Tools) { var id = t.Id; Wrap(Btn(beside, t.Name + " · " + t.Text, () => { d.ChooseTool(id); digNote = d.Message; ShowDigDown(); }, d.Tool == id)); }
            }
            else if (d.CanUseRod) Btn(Row(beside, besideW), "Use the Dowsing Rod", () => { d.UseRod(); digNote = d.Message; ShowDigDown(); });
            else if (d.CanUseLantern) Btn(Row(beside, besideW), b.LanternArmed ? "Tap a patch to light it" : "Light the Lantern", () => { d.ArmLantern(); digNote = d.Message; ShowDigDown(); }, b.LanternArmed);
            for (int r = 0; r < L.Rows; r++)
                for (int c = 0; c < L.Cols; c++)
                {
                    float x = w * (c + .5f * (r & 1)) + w / 2 + 6, y = size * 1.5f * r + size + 6;
                    int cc = c, rr = r;
                    bool dug = b.Dug.TryGetValue((c, r), out var mark);
                    bool lit = !dug && b.Lit.TryGetValue((c, r), out mark);
                    bool boulder = !dug && b.Boulders.Contains((c, r)), cracked = b.Cracked.Contains((c, r)), crack = !dug && b.Cracks.Contains((c, r));
                    var fill = dug ? (mark == DigDown.StarMark || mark == DigDown.CacheMark ? HexFound : HexDug)
                        : boulder ? (cracked ? Ui.Hex("#8d8aa0") : Ui.Hex("#6c6f8f")) : crack ? Ui.Hex("#7a6a4a") : lit ? Ui.Hex("#2f4a3a") : HexSand;
                    var cell = HexCell(board, x, y, size, fill, dug || d.Over ? null : (Action)(() => { d.Dig(cc, rr); Keep(); digNote = d.Message; ShowDigDown(); }));
                    if (crack) cell.sub.text = "crack"; else if (boulder) cell.sub.text = cracked ? "cracked" : "boulder";
                    if (mark == null) continue;
                    if (mark == DigDown.StarMark)
                    {   // Unity's built-in font has no ★ or ◆
                        var star = Ui.Raw(cell.img.rectTransform, "Star", StarTexture()); star.color = lit ? Comet : Ui.Hex("#fff4d8");
                        Ui.Pin(star.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size * .9f, size * .9f));
                    }
                    else if (mark == DigDown.CacheMark)
                    {
                        var gem = Ui.Box(cell.img.rectTransform, "Cache", Ui.Hex("#82cbd9")); Ui.Pin(gem, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size * .55f, size * .55f));
                        gem.localRotation = Quaternion.Euler(0, 0, 45); Ui.Outline(gem, 2, HexLine, 0);
                    }
                    else { cell.label.text = mark; cell.label.color = mark == "!!!" ? Ui.Hex("#ff8a5a") : mark == "?" ? Comet : Ui.Hex("#c9b38a"); }
                }
            if (d.Over) ResultLine(new GameResult { Text = d.Message }, StartDig, DigAgainText, beside, besideW);
            else
            {
                if (!string.IsNullOrEmpty(digNote)) Words(beside, digNote, 16, Ink);
                if (!d.Started && d.Layer == 0) ScrapUpButton();
            }
        }

        public void ShowDig()
        {
            Clear("dig", "scrap");
            GameShell("scrap", "Dig the rubble");
            Words(main, $"Click a patch to dig. Shnee calls out how close you are: <b>...</b> is cold, <b>?</b> is warmer, <b>!!!</b> is right next to it. You have {Dig.Digs} digs. Find the cache to roll for loot: every dig you have left adds to your D20, and coins turn up on 18 to 20. No cache, no loot.", 15, Soft);
            float size = 34, w = Mathf.Sqrt(3) * size;
            var board = Board(w * (DigGame.Cols + .5f) + 12, size * 1.5f * (DigGame.Rows - 1) + size * 2 + 12);
            Words(beside, $"Digs left: <b>{Dig.Left}</b>", 18, Soft);
            for (int r = 0; r < DigGame.Rows; r++)
                for (int c = 0; c < DigGame.Cols; c++)
                {
                    float x = w * (c + .5f * (r & 1)) + w / 2 + 6, y = size * 1.5f * r + size + 6;
                    int cc = c, rr = r;
                    bool dug = Dig.Dug.TryGetValue((c, r), out var feel);
                    bool target = Dig.Over && !Dig.Found && (c, r) == Dig.Target;
                    var fill = dug ? (feel == DigGame.Feel.Found ? HexFound : HexDug) : HexSand;
                    var cell = HexCell(board, x, y, size, fill, dug || Dig.Over ? null : (Action)(() => { Dig.Dig(cc, rr); Keep(); ShowDig(); }));
                    if (dug && feel != DigGame.Feel.Found) { cell.label.text = DigGame.Mark(feel); cell.label.color = feel == DigGame.Feel.Hot ? Ui.Hex("#ff8a5a") : feel == DigGame.Feel.Warm ? Comet : Ui.Hex("#c9b38a"); }
                    if (target || dug && feel == DigGame.Feel.Found)
                    {   // the cache: a star (Unity's built-in font has no ★)
                        var star = Ui.Raw(cell.img.rectTransform, "Star", StarTexture()); star.color = target ? Comet : Ui.Hex("#fff4d8");
                        Ui.Pin(star.rectTransform, new Vector2(.5f, .5f), Vector2.zero, new Vector2(size * .9f, size * .9f));
                    }
                }
            if (Dig.Over) ResultLine(Dig.Result, StartDig, DigAgainText, beside, besideW);
            else
            {
                if (!string.IsNullOrEmpty(digNote)) Words(beside, digNote, 16, Ink);
                ScrapUpButton();
            }
        }

        // ================================================================ the Farm
        public void ShowFarm()
        {
            Clear("farm", "farm");
            var seed = Farm?.Seed;
            Farm = new FarmGame(Rules, Dice, Save.warm.Contains("faux"));
            if (seed != null && S.Seeds(seed) > 0) Farm.PickSeed(seed);
            DrawFarm(null);
        }

        /// <summary>Draws the farm again as it stands, with the last tap's result or message.</summary>
        public void RedrawFarm() => DrawFarm(Farm.Message);

        void DrawFarm(string message)
        {
            Clear("farm");
            GameShell("farm", "Tend the plots");
            Words(main, "Click rough ground to plow it, pick a seed, then click the plot to plant. A planted plot needs a bucket from the well each day, or it waits a night without growing. Rest a night in the Barracks. When a plot glows gold, harvest it within 2 days or it wilts.", 15, Soft);
            var seeds = Row(main, 1020, 6);
            var owned = Farm.OwnedSeeds();
            if (owned.Count == 0) Words(seeds, "No seeds yet. Find the cache in the Scrap Yard: the old supply crates hold seed pouches.", 14, Soft);
            foreach (var k in owned)
            {
                var key = k; var crop = Data.Crop(k); bool on = Farm.Seed == k;
                var (b, content, _) = Ui.Button(seeds, k, on ? Ui.Hex("#4a3f2c") : Stone, on ? Comet : Line, () => { Farm.PickSeed(key); DrawFarm(null); }, new RectOffset(10, 12, 5, 5)); Round(b, on ? Comet : Line);
                IconImage(content, k, 24);
                Ui.Label(content, $"{crop.Name} <b>{S.Seeds(k)}</b>", 14, Ink).horizontalOverflow = HorizontalWrapMode.Overflow;
                Ui.Label(content, $"{crop.Nights} {(crop.Nights == 1 ? "night" : "nights")}", 12, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            Words(main, $"Farm level <b>{Farm.Level}</b>     Day <b>{S.day}</b>     Buckets left today: <b>{S.buckets}</b>", 16, Soft);

            float size = Data.FarmSize;
            var board = Board(Data.FarmW, Data.FarmH);
            int pi = 0;
            for (int i = 0; i < Data.FarmCells.Count; i++)
            {
                float x = Data.FarmX[i], y = Data.FarmY[i];
                if (Data.FarmCells[i] == "water") { HexCell(board, x, y, size, Farm.Level >= 3 ? HexWater : HexCreek, null); continue; }
                int plot = pi++; var p = S.plots[plot];
                if (!Farm.Open(plot))
                {
                    var wild = HexCell(board, x, y, size, HexWild, null);
                    wild.sub.text = Farm.Sub(plot); Ui.Pin(wild.sub.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -4), new Vector2(size * 1.8f, 16));
                    continue;
                }
                var sub = Farm.Sub(plot);
                var fill = sub == "rough" ? HexRough : sub == "wilted" ? HexWilted : sub == "growing" ? HexWet : HexSoil;
                var cell = HexCell(board, x, y, size, fill, () => TapPlot(plot));
                if (!p.Empty)
                {
                    var icon = IconImage(cell.img.rectTransform, p.crop, p.ready ? 34 : 22);
                    var ir = icon.rectTransform; ir.anchorMin = ir.anchorMax = new Vector2(.5f, .5f); ir.anchoredPosition = new Vector2(0, p.ready ? 12 : 9); ir.sizeDelta = Vector2.one * (p.ready ? 34 : 22);
                    if (p.wilted) icon.color = new Color(1, 1, 1, .35f); else if (!p.ready) icon.color = new Color(1, 1, 1, .75f);
                    cell.label.text = Data.Crop(p.crop).Name; cell.label.fontSize = 12;
                    Ui.Pin(cell.label.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -8), new Vector2(size * 1.8f, 16));
                }
                if (p.ready && !p.wilted) { var ring = Ui.Outline(cell.img.rectTransform, 3, Comet, 6); ring.SetAsFirstSibling(); }
                else if (sub == "growing") { var ring = Ui.Outline(cell.img.rectTransform, 2, Ui.Hex("#2f6f9a"), 8); ring.SetAsFirstSibling(); }
                cell.sub.text = sub;
            }
            var btns = Row(main);
            Btn(btns, "Rest a night", DoRest);
            if (Farm.Up != null) Btn(btns, Farm.UpgradeLabel, () =>
            {
                bool bought = Farm.Upgrade(); var said = Farm.Message; Keep();
                if (bought) { Farm = new FarmGame(Rules, Dice, Save.warm.Contains("faux")); RefreshSide(); }
                DrawFarm(said);
            });
            if (Farm.Result != null) ResultLine(Farm.Result, ShowFarm, "Keep farming");
            else if (message != null) Words(main, message, 16, Ink);
        }

        void TapPlot(int i)
        {
            var t = Farm.Tap(i); Keep();
            DrawFarm(Farm.Message);
            if (t == FarmGame.Tapped.Harvested) RefreshSide();
        }

        // ================================================================ the Kitchen
        public void ShowKitchen()
        {
            Clear("kitchen", "kitchen"); Cook = null;
            GameShell("kitchen", "Cook a dish");
            var have = string.Join(", ", S.crops.Where(c => c.n > 0).Select(c => $"{Data.Crop(c.k).Name} {c.n}"));
            Words(main, $"Kitchen level <b>{S.Level("kitchen")}</b>. You have: {(have.Length > 0 ? have : "no crops yet")}. Pick a recipe.", 15, Soft);
            var grid = Row(main, 1020, 8);
            foreach (var r in Data.Recipes)
            {
                var card = Ui.VBox(grid, 3, new RectOffset(12, 12, 10, 10), TextAnchor.UpperLeft, true); Ui.Size(card, 320);
                var bg = card.gameObject.AddComponent<Image>(); bg.color = Stone; bg.sprite = Ui.Rounded; bg.type = Image.Type.Sliced; Ui.RoundEdge(card, Line);
                bool can = Rules.CanCook(r);
                if (!Rules.RecipeLearned(r))
                {
                    Ui.Label(card, r.Name, 16, Ink, FontStyle.Bold);
                    Ui.Label(card, S.farluckDone ? "Cecil of Farluck Farm knows this one" : "A recipe from Farluck Farm. Learn it there.", 13, Soft);
                    card.gameObject.AddComponent<CanvasGroup>().alpha = .45f; continue;
                }
                if (!Rules.RecipeKnown(r))
                {
                    Ui.Label(card, "Unknown recipe", 16, Ink, FontStyle.Bold);
                    Ui.Label(card, "Needs ingredients from " + Rules.RecipeRegion(r), 13, Soft);
                    card.gameObject.AddComponent<CanvasGroup>().alpha = .45f; continue;
                }
                Ui.Label(card, r.Name, 16, Ink, FontStyle.Bold);
                var needs = Row(card, 296, 6);
                foreach (var n in r.Needs)
                {
                    var chip = Ui.HBox(needs, 4, new RectOffset(0, 0, 0, 0)); IconImage(chip, n.Key, 20);
                    Ui.Label(chip, $"{n.Value} {Data.Crop(n.Key).Name}", 13, S.Crop(n.Key) >= n.Value ? Ink : Ember).horizontalOverflow = HorizontalWrapMode.Overflow;
                }
                Ui.Label(card, (r.Level > S.Level("kitchen") ? $"Needs Kitchen level {r.Level}. " : "") + r.Effect, 13, Soft);
                var recipe = r;
                var btn = card.gameObject.AddComponent<Button>(); btn.targetGraphic = bg; btn.interactable = can;
                btn.onClick.AddListener(() => StartCook(recipe));
                if (!can) card.gameObject.AddComponent<CanvasGroup>().alpha = .45f;
            }
            if (!Data.Recipes.Any(Rules.CanCook)) Words(main, "Nothing to cook yet. Grow some crops on the Farm first.", 15, Soft);
            if (Rules.KitchenUpLabel is string up) Btn(Row(main), up, () =>
            {
                bool bought = Rules.UpgradeKitchen(out var said); Keep();
                ShowKitchen(); if (bought) RefreshSide();
                Words(main, said, 16, Ink);
            });
        }

        public void StirNow() => Cook?.Stir(cookClock);
        public void ChopNow() => Cook?.Chop(cookClock);
        public void SpiceNow(int i) => Cook?.Spice(i, cookClock);
        public double CookClock => cookClock;
        RectTransform[] heatZones, heatMarkers; RectTransform chopItem; Image chopIcon;
        GameObject chopStage, simmerStage, seasonStage; Text cueText, statText, howText, spiceText; double cookClock; bool cookShown;

        public void StartCook(RecipeInfo r)
        {
            if (!Rules.CanCook(r)) return;
            if (Rules.CookedToday) { Box.ShowToast(Rules.NotToday("cooked")); return; }   // one cooking session a day (N8, Nov 25)
            Rules.MarkCooked();
            cookClock = 0;
            Cook = new CookGame(Rules, Dice, r, cookClock); Keep();
            Clear("kitchen", "kitchen"); cookShown = false;
            GameShell("kitchen", r.Name);
            howText = Words(main, "", 15, Soft);
            float W = 1000;

            // Chop: ingredients slide across; the knife's band is 40% to 60%
            var chop = Ui.VBox(main, 8, new RectOffset(0, 0, 0, 0)); chopStage = chop.gameObject;
            var board = Ui.RoundBox(chop, "Board", Ui.Hex("#5a3e26")); Ui.Size(board, W, 54); board.gameObject.AddComponent<RectMask2D>().softness = new Vector2Int(6, 6); Ui.RoundEdge(board, Edge);
            var knife = Ui.RoundBox(board, "Knife", new Color(.91f, .76f, .38f, .25f)); knife.anchorMin = new Vector2(.4f, 0); knife.anchorMax = new Vector2(.6f, 1); knife.offsetMin = knife.offsetMax = Vector2.zero; Ui.RoundEdge(knife, Comet);
            chopItem = Ui.Box(board, "Ingredient"); chopItem.anchorMin = chopItem.anchorMax = new Vector2(0, .5f); chopItem.sizeDelta = new Vector2(40, 40);
            chopIcon = IconImage(chopItem, r.Needs[0].Key, 36); var ir = chopIcon.rectTransform; ir.anchorMin = ir.anchorMax = new Vector2(.5f, .5f); ir.anchoredPosition = Vector2.zero; ir.sizeDelta = Vector2.one * 36;
            Btn(Row(chop), "Chop", ChopNow, true);

            // Simmer: one or two pots
            var sim = Ui.VBox(main, 8, new RectOffset(0, 0, 0, 0)); simmerStage = sim.gameObject;
            int pots = Cook.Lv.Pots; heatZones = new RectTransform[pots]; heatMarkers = new RectTransform[pots];
            for (int p = 0; p < pots; p++)
            {
                var holder = Ui.Box(sim, "Heat holder " + p); Ui.Size(holder, W, 58);
                var heat = Ui.Raw(holder, "Heat", HeatGradient()); Ui.Pin(heat.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(W, 54)); heat.rectTransform.pivot = new Vector2(0, 1);
                heat.gameObject.AddComponent<RectMask2D>(); Ui.Outline(heat.rectTransform, 1, Line);
                var zone = Ui.Box(heat.rectTransform, "Zone", new Color(.56f, .76f, .45f, .3f)); zone.anchorMin = new Vector2(0, 0); zone.anchorMax = new Vector2(0, 1); zone.pivot = new Vector2(0, .5f);
                Ui.Outline(zone, 2, Leaf);
                var mk = Ui.Box(heat.rectTransform, "Marker", Ink); mk.anchorMin = new Vector2(0, 0); mk.anchorMax = new Vector2(0, 1); mk.pivot = new Vector2(.5f, .5f); mk.sizeDelta = new Vector2(6, 8);
                heatZones[p] = zone; heatMarkers[p] = mk;
            }
            cueText = Ui.Label(sim, "", 22, Comet, FontStyle.Bold); Ui.Size(cueText, -1, 34);
            var row = Row(sim);
            for (int p = 0; p < pots; p++)
            {
                int pot = p;
                var bellows = Btn(row, pots == 2 ? $"Bellows {p + 1} ({(p == 0 ? "F" : "J")})" : "Bellows", null, true);
                var tr = bellows.gameObject.AddComponent<EventTrigger>();
                void On(EventTriggerType t, bool v) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => { if (Cook == null) return; if (pot == 0) Cook.Holding = v; else Cook.Holding2 = v; }); tr.triggers.Add(e); }
                On(EventTriggerType.PointerDown, true); On(EventTriggerType.PointerUp, false); On(EventTriggerType.PointerExit, false);
            }
            Btn(row, "Stir", StirNow);

            // Season: Bruxanna calls the spices, then you tap them back
            var sea = Ui.VBox(main, 8, new RectOffset(0, 0, 0, 0)); seasonStage = sea.gameObject;
            spiceText = Ui.Label(sea, "", 22, Comet, FontStyle.Bold); Ui.Size(spiceText, -1, 34);
            var spices = Row(sea);
            for (int i = 0; i < Data.Spices.Count; i++) { int k = i; Btn(spices, Data.Spices[i], () => SpiceNow(k)); }

            statText = Words(main, "", 16, Soft);
            DrawCook();
        }

        static Texture2D heatTex;
        static Texture2D HeatGradient()
        {
            if (heatTex != null) return heatTex;
            heatTex = new Texture2D(64, 1, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            Color a = Ui.Hex("#1f2a44"), b = Ui.Hex("#4b2a22"), c = Ui.Hex("#7a2a1a");
            for (int x = 0; x < 64; x++) { float t = x / 63f; heatTex.SetPixel(x, 0, t < .55f ? Color.Lerp(a, b, t / .55f) : Color.Lerp(b, c, (t - .55f) / .45f)); }
            heatTex.Apply(); return heatTex;
        }

        void DrawCook()
        {
            if (Cook == null || heatZones == null) return;
            float W = 1000; var c = Cook;
            chopStage.SetActive(c.Stage == CookGame.Chopping); simmerStage.SetActive(c.Stage == CookGame.Simmering); seasonStage.SetActive(c.Stage == CookGame.Seasoning);
            if (c.Stage == CookGame.Chopping)
            {
                howText.text = "Click <b>Chop</b> (or Space) as each ingredient slides under the knife.";
                chopItem.anchoredPosition = new Vector2((float)c.ChopX / 100 * W, 0);
                chopIcon.sprite = Icon(c.Recipe.Needs[c.ChopIndex % c.Recipe.Needs.Count].Key); chopIcon.color = c.Chopped(c.ChopIndex) ? new Color(1, 1, 1, .3f) : Color.white;
                statText.text = $"Chopped: <b>{c.ChopHits}</b> of {c.Lv.Chop}";
            }
            else if (c.Stage == CookGame.Simmering)
            {
                howText.text = c.Lv.Pots == 2 ? "Two pots! Hold <b>Bellows 1</b> (or F) and <b>Bellows 2</b> (or J) to keep both markers in their green bands. Click Stir when Bruxanna calls."
                    : "Hold <b>Bellows</b> (or the space bar) to raise the heat, let go to cool. Keep the marker in the green band" + (c.Lv.Narrow ? " (it narrows near the end)" : "") + ". When Bruxanna shouts <b>Stir!</b>, click Stir quickly.";
                for (int p = 0; p < heatZones.Length; p++)
                {
                    double zc = p == 0 ? c.ZoneCenter : c.ZoneCenter2, heat = p == 0 ? c.Heat : c.Heat2;
                    heatZones[p].anchoredPosition = new Vector2((float)(zc - c.ZoneWidth / 2) / 100 * W, 0); heatZones[p].sizeDelta = new Vector2((float)c.ZoneWidth / 100 * W, 0);
                    heatMarkers[p].anchoredPosition = new Vector2((float)heat / 100 * W, 0);
                }
                cueText.text = c.Cue;
                statText.text = $"Time: <b>{c.SecondsLeft:0.0}</b>s     In the green: <b>{c.Pct}</b>%     Stirs: <b>{c.Stirs}</b>";
            }
            else
            {
                howText.text = "Bruxanna calls out the spices. Then click them back in the same order.";
                spiceText.text = c.CallingSpices(cookClock) ? "Bruxanna calls: " + string.Join(", ", c.Seq) : "Your turn! Click the spices in order.";
                statText.text = $"Spices: <b>{c.Got}</b> of {c.Lv.Season}";
            }
        }

        /// <summary>One frame of cooking (from Update; tests and screenshots call it with their own time).</summary>
        public void StepCook(float dt = -1)
        {
            if (Cook == null || cookShown) return;
            var kb = Keyboard.current;
            if (kb != null && !Box.IsOpen)
            {
                if (Cook.Stage == CookGame.Chopping && kb.spaceKey.wasPressedThisFrame) ChopNow();
                if (Cook.Lv.Pots == 2)
                {
                    if (kb.fKey.wasPressedThisFrame) Cook.Holding = true; if (kb.fKey.wasReleasedThisFrame) Cook.Holding = false;
                    if (kb.jKey.wasPressedThisFrame) Cook.Holding2 = true; if (kb.jKey.wasReleasedThisFrame) Cook.Holding2 = false;
                }
                else if (Cook.Stage == CookGame.Simmering) { if (kb.spaceKey.wasPressedThisFrame) Cook.Holding = true; if (kb.spaceKey.wasReleasedThisFrame) Cook.Holding = false; }
            }
            cookClock += (dt < 0 ? Time.deltaTime : dt) * 1000;
            bool done = Cook.Step(cookClock);
            DrawCook();
            if (done)
            {
                cookShown = true; Keep();
                chopStage.SetActive(false); simmerStage.SetActive(false); seasonStage.SetActive(false); howText.text = "";
                ResultLine(Cook.Result, ShowKitchen, "Cook another");
                RefreshSide();
            }
        }
    }

    /// <summary>A die spinning in and settling.</summary>
    public sealed class Tumble : MonoBehaviour
    {
        float t;
        void Update()
        {
            t += Time.deltaTime; float k = Mathf.Clamp01(t / .6f), e = 1 - (1 - k) * (1 - k) * (1 - k);
            transform.localRotation = Quaternion.Euler(0, 0, (1 - e) * 540); transform.localScale = Vector3.one * Mathf.Lerp(.3f, 1, e);
            if (k >= 1) enabled = false;
        }
    }
}
