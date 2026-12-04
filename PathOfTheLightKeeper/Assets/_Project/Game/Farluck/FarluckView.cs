using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Castle;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Farluck;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Dialog;
using LightKeeper.Game.Story;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightKeeper.Game.Farluck
{
    /// <summary>
    /// Farluck Farm (farluck-adventure.html): the painted scene with your Keeper walking in it, the verb bar (Walk, Look,
    /// Use, Talk, Take), the speech bubble and narration, Cecil's and the Narrator's dialog box, the Pack and Journal,
    /// and the Return Shard. The story is <see cref="FarluckAdventure"/>; the shed fight is the 3v3 field in its Farluck
    /// mode. When the trip ends, <see cref="Finished"/> holds the result and the castle takes it from there.
    /// </summary>
    public sealed class FarluckView : MonoBehaviour
    {
        public const string SceneName = "FarluckFarm";
        [Tooltip("Data/Farluck/farluck.json (read out of the prototype).")]
        public TextAsset farluckJson;
        [Tooltip("Data/Castle/castle.json (gear names for the bar and the Pack).")]
        public TextAsset castleJson;
        [Tooltip("0 = new idle thoughts each visit.")]
        public int diceSeed;

        /// <summary>Set by the castle before loading this scene: land at Cecil's hearth (a return trip).</summary>
        public static bool StartAtHearth;
        /// <summary>The trip in progress (kept while the shed fight runs in the battle scene).</summary>
        public static FarluckAdventure Trip;
        /// <summary>How the last trip ended, for the castle.</summary>
        public static FarluckResult Finished;
        /// <summary>A toast to show on arrival ("Wexler presses a Return Shard into your hand.").</summary>
        public static string Note;

        const float K = 1.25f, W = 960, H = 540;   // the stage: the prototype's 960 x 540 drawing, 1.25 times
        static readonly Color Ink = Ui.Hex("#f3ead6"), Soft = Ui.Hex("#c9bda5"), Comet = Ui.Hex("#e8c260"), Dark = Ui.Hex("#17120e"), Parch = Ui.Hex("#f1e4c4"), ParchInk = Ui.Hex("#3a2a18"), Line = Ui.Hex("#6b5634");

        public FarluckData Data { get; private set; }
        public FarluckAdventure Adv => Trip;
        public string Verb { get; private set; } = "Walk";
        GameSave save; IDice dice;
        Canvas canvas; RectTransform root, stage, spots, boxPanel, packWin, toastPanel, bubble;
        RawImage paint, dark; Image hero; Text chapter, where, fearText, bubbleText, toastTitle, toastText, label;
        static Texture2D darkTex;

        /// <summary>The dark's sheet: black, with a clear circle 190 drawing units across the middle (the prototype's mask) and a soft edge.</summary>
        static Texture2D DarkTexture()
        {
            if (darkTex != null) return darkTex;
            const int N = 512; darkTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp };
            float r0 = 190f / (2 * W) * N, r1 = r0 + 14f / (2 * W) * N; var px = new Color32[N * N];
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
            {
                float d = Mathf.Sqrt((x - N / 2f) * (x - N / 2f) + (y - N / 2f) * (y - N / 2f)), a = Mathf.Clamp01((d - r0) / (r1 - r0)) * .94f;
                px[y * N + x] = new Color32(4, 2, 8, (byte)(a * 255));
            }
            darkTex.SetPixels32(px); darkTex.Apply(); return darkTex;
        }
        readonly List<(Button b, string v)> verbButtons = new List<(Button, string)>();
        RectTransform slots;
        Vector2 heroPos, walkTarget; Action onArrive; bool walking, faceRight = true;
        string drawnScene; int saidSeen; float bubbleUntil, lastInput, lastThought;
        readonly Queue<(string, string)> toastQueue = new Queue<(string, string)>(); float toastUntil;
        bool leaving;

        void Start() => Setup();

        public void Setup()
        {
#if UNITY_EDITOR
            if (farluckJson == null) farluckJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Farluck/farluck.json");
#endif
            if (farluckJson == null) farluckJson = LightKeeper.Game.UI.GameData.Get("Assets/_Project/Data/Farluck/farluck.json");
            if (farluckJson == null) throw new InvalidOperationException("FarluckView needs Data/Farluck/farluck.json");
            Data = FarluckData.FromJson(farluckJson.text);
            save = GameSave.Load();
            dice = new Mulberry32Dice(diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1);
            if (Trip == null) Trip = new FarluckAdventure(Data, save.style, Math.Max(0, save.castle.returnShards), StartAtHearth, save.lifeform, save.role,
                save.castle.farluckFlags.Select(c => new KeyValuePair<string, int>(c.k, c.n)), save.castle.farluckKept.Select(c => new KeyValuePair<string, int>(c.k, c.n)), dice, null, save.feature);
            // the Creek Caves open 3 days after Cecil's story ends (N8, Nov 25)
            var c = save.castle; Trip.CavesOpen = c.caveDone || (c.farluckQuestDone && c.day >= c.questDoneDay + LightKeeper.Core.Castle.CastleRules.DaysBetweenMissions);
            Finished = null; leaving = false; savedFlags = string.Join(",", Trip.Flags.OrderBy(f => f));
            BuildUi();
            heroPos = new Vector2(Trip.HeroX, Trip.HeroY); drawnScene = null; saidSeen = 0;
            if (SparringBattle.ReturnScene == SceneName)
            {   // back from the shed fight
                bool won = SparringBattle.LastWinner == "A";
                SparringBattle.ReturnScene = null; SparringBattle.Lead = null; SparringBattle.Farluck = false;
                Trip.BattleClosed(won, SparringBattle.LastPlots, SparringBattle.LastFear); SparringBattle.LastPlots = null; SparringBattle.LastFear = null; heroPos = new Vector2(Trip.HeroX, Trip.HeroY);
            }
            if (!string.IsNullOrEmpty(Note)) { toastQueue.Enqueue(("Return Shard", Note)); Note = null; }
            lastInput = Time.unscaledTime;
            Refresh();
        }

        // ================================================================ building the screen
        // farluck-adventure.html's look: the painted scene fills a frame in your Role's color (gold line, gold corner emblems),
        // and a stone action bar runs along the bottom: your Keeper, Stats, Actions, Gear and items, and the Pack.
        const float BarH = 136, FrameW = 10;
        RectTransform art, frameBox; CanvasScaler scaler; RawImage backdrop;
        float visHalfW = W / 2, visHalfH = H / 2;   // how much of the drawing shows, in story units from its middle
        Image lifeFill; Text lifeText, statsHead; RectTransform statChips, gearRow; Text packCount;

        void BuildUi()
        {
            if (canvas != null) Ui.Kill(canvas.gameObject);
            canvas = Ui.MakeCanvas("Farluck Farm", Camera.main, 100);
            scaler = canvas.GetComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ConstantPixelSize;   // FitToScreen sizes it
            root = (RectTransform)canvas.transform;
            var back = Ui.Box(root, "Back", Dark); Ui.Stretch(back);
            var role = save.role ?? "Maverick";
            var frameColor = Ui.Hex(Data.RoleFrame.TryGetValue(role, out var fc) ? fc : "#a8821f");

            // the frame: Role color, a black line each side, a gold line just inside the outer edge
            frameBox = Ui.Box(root, "Frame"); Ui.Stretch(frameBox, 0, BarH, 0, 0);
            stage = Ui.Box(frameBox, "Stage", Color.black); Ui.Stretch(stage, FrameW, FrameW, FrameW, FrameW);
            stage.gameObject.AddComponent<RectMask2D>();
            Ui.Outline(frameBox, FrameW, frameColor); Ui.Outline(frameBox, 2, Color.black); Ui.Outline(frameBox, 2, Color.black, FrameW);
            Ui.Outline(frameBox, 2, new Color(Look.Gold.r, Look.Gold.g, Look.Gold.b, .85f), 4);

            // the drawing: the prototype's 960 x 540 scene at 1.25 (story coordinates times K), scaled to fill the frame and
            // cropped at the edges like the prototype's "slice" (FitToScreen)
            // behind the drawing: the same painting, dimmed, filling the frame when the window is too wide or tall to crop
            backdrop = Ui.Raw(stage, "Backdrop", null); backdrop.raycastTarget = false; backdrop.color = new Color(.32f, .3f, .28f, 1);
            backdrop.rectTransform.anchorMin = backdrop.rectTransform.anchorMax = backdrop.rectTransform.pivot = new Vector2(.5f, .5f);
            art = Ui.Box(stage, "Art"); art.anchorMin = art.anchorMax = art.pivot = new Vector2(.5f, .5f); art.sizeDelta = new Vector2(W * K, H * K);
            paint = Ui.Raw(art, "Painting", null); Ui.Stretch(paint.rectTransform);
            paint.raycastTarget = true;   // Ui.Raw makes pictures click-through; the ground must hear clicks to walk (N8, Dec 2)
            OnClicks(paint.gameObject, pd => ClickGround(pd), pd => ClickGround(pd));   // either button on the ground walks there
            spots = Ui.Box(art, "Spots"); Ui.Stretch(spots);
            // the caves' dark: a big black sheet with a soft hole that follows your Keeper (unlit chambers)
            dark = Ui.Raw(art, "Dark", DarkTexture()); dark.raycastTarget = false; dark.rectTransform.anchorMin = dark.rectTransform.anchorMax = new Vector2(0, 1);
            dark.rectTransform.pivot = new Vector2(.5f, .5f); dark.rectTransform.sizeDelta = new Vector2(2 * W * K, 2 * W * K); dark.gameObject.SetActive(false);
            hero = new GameObject("Hero", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); hero.transform.SetParent(art, false); hero.raycastTarget = false;
            hero.sprite = KeeperArt.Get(save.lifeform, save.role, save.skin); hero.preserveAspect = true;

            label = Ui.Label(art, "", 16, Ink, FontStyle.Bold, TextAnchor.MiddleCenter); label.raycastTarget = false;
            var lo = label.gameObject.AddComponent<Outline>(); lo.effectColor = Color.black; lo.effectDistance = new Vector2(1.5f, -1.5f);
            Ui.Pin(label.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(600, 24)); label.enabled = false;

            bubble = Ui.VBox(art, 0, new RectOffset(16, 16, 10, 11), TextAnchor.MiddleCenter); Look.Parch(bubble); bubble.pivot = new Vector2(.5f, 0); bubble.anchorMin = bubble.anchorMax = new Vector2(0, 1);
            bubbleText = Ui.Label(bubble, "", 16, ParchInk, FontStyle.Normal, TextAnchor.MiddleCenter); Ui.Size(bubbleText, 380);
            Ui.Fit(bubble); bubble.gameObject.SetActive(false);

            var plate = Ui.VBox(stage, 0, new RectOffset(12, 14, 6, 8)); plate.gameObject.AddComponent<Image>().color = new Color(.09f, .07f, .05f, .78f);
            Ui.Pin(plate, new Vector2(0, 1), new Vector2(14, -14), new Vector2(330, 54)); Ui.Fit(plate, true, false);
            chapter = Ui.Label(plate, "Chapter 1 · Farluck Farm", 17, Comet, FontStyle.Bold);
            where = Ui.Label(plate, "", 14, Ink);
            fearText = Ui.Label(plate, "", 14, Ui.Hex("#ffb08a")); fearText.gameObject.SetActive(false);

            // the talk box sits near the top of the scene, like the castle's (DrawBox)
            boxPanel = Ui.VBox(stage, 8, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft, true);
            boxPanel.anchorMin = boxPanel.anchorMax = boxPanel.pivot = new Vector2(.5f, 1); boxPanel.anchoredPosition = new Vector2(0, -34); boxPanel.sizeDelta = new Vector2(1000, 0);
            var fit = boxPanel.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;   // as tall as its words
            boxPanel.gameObject.SetActive(false);

            // the corner emblems, over the frame's corners
            var emblem = RoleLook.Emblem(role);
            for (int i = 0; i < 4; i++)
            {
                var ri = Ui.Raw(frameBox, "Corner " + i, emblem); ri.raycastTarget = false;
                bool right = i == 1 || i == 3, bottom = i >= 2; var rt = ri.rectTransform;
                rt.anchorMin = rt.anchorMax = new Vector2(right ? 1 : 0, bottom ? 0 : 1); rt.pivot = new Vector2(.5f, .5f);
                rt.sizeDelta = new Vector2(46, 46); rt.anchoredPosition = new Vector2(right ? -23 : 23, bottom ? 23 : -23);
                ri.uvRect = new Rect(right ? 1 : 0, bottom ? 1 : 0, right ? -1 : 1, bottom ? -1 : 1);
            }

            BuildBar(frameColor);

            toastPanel = Ui.VBox(root, 2, new RectOffset(16, 16, 11, 13)); Look.Frame(toastPanel, null, .95f); Ui.Pin(toastPanel, new Vector2(1, 1), new Vector2(-30, -30), new Vector2(380, 80)); toastPanel.pivot = new Vector2(1, 1);
            toastTitle = Ui.Label(toastPanel, "", 17, Comet, FontStyle.Bold); toastText = Ui.Label(toastPanel, "", 14, Ink); Ui.Fit(toastPanel, false, true);
            toastPanel.gameObject.SetActive(false);
            FitToScreen();
        }

        /// <summary>The stone action bar: Light Keeper, Stats, Actions, Gear and items, Pack (the prototype's bar).</summary>
        void BuildBar(Color roleColor)
        {
            var bar = Ui.Box(root, "Bar", Look.Night);
            bar.anchorMin = new Vector2(0, 0); bar.anchorMax = new Vector2(1, 0); bar.pivot = new Vector2(.5f, 0); bar.sizeDelta = new Vector2(0, BarH); bar.anchoredPosition = Vector2.zero;
            var top = Ui.Box(bar, "Stone", Look.Stone); Ui.Stretch(top, 0, BarH * .45f, 0, 0); top.GetComponent<Image>().raycastTarget = false;
            var edge = Ui.Box(bar, "Role edge", roleColor); edge.anchorMin = new Vector2(0, 1); edge.anchorMax = Vector2.one; edge.pivot = new Vector2(.5f, 1); edge.sizeDelta = new Vector2(0, 3);
            var gold = Ui.Box(bar, "Gold edge", Look.Gold); gold.anchorMin = new Vector2(0, 1); gold.anchorMax = Vector2.one; gold.pivot = new Vector2(.5f, 1); gold.sizeDelta = new Vector2(0, 2); gold.anchoredPosition = new Vector2(0, -3);
            var row = Ui.HBox(bar, 0, new RectOffset(0, 0, 8, 6), TextAnchor.MiddleCenter); Ui.Stretch(row, 0, 0, 0, 5);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;

            RectTransform Section(string head, float width, out Text headText)
            {
                var s = Ui.VBox(row, 5, new RectOffset(18, 18, 4, 4), TextAnchor.UpperLeft); if (width > 0) Ui.Size(s, width);
                var line = Ui.Box(s, "Divider", Color.black); line.anchorMin = new Vector2(1, 0); line.anchorMax = Vector2.one; line.pivot = new Vector2(1, .5f); line.sizeDelta = new Vector2(2, 0);
                line.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                headText = Ui.Label(s, head.ToUpperInvariant(), 12, Look.Gold, FontStyle.Bold);
                return s;
            }

            // your Keeper: a small figure, the name, Lifeform and Role, Style
            var who = Section("Light Keeper", 290, out _);
            var whoRow = Ui.HBox(who, 10, new RectOffset(0, 0, 0, 0));
            DialogPortraits.Head(Medal(whoRow, 70), KeeperArt.Get(save.lifeform, save.role, save.skin), save.lifeform, "#4a3c2b", 65);
            var names = Ui.VBox(whoRow, 2, new RectOffset(0, 0, 0, 0));
            Ui.Label(names, string.IsNullOrEmpty(save.heroName) ? "Your " + (save.role ?? "Keeper") : save.heroName, 18, Look.Cream, FontStyle.Bold);
            Ui.Label(names, $"{save.lifeform} {save.role}", 14, Soft);
            Ui.Label(names, "Style · " + (string.IsNullOrEmpty(save.style) ? "Serious" : save.style), 14, Soft);

            // Stats: Life, then Defense and the four stats (your main stat edged in gold)
            var stats = Section("Stats", 262, out statsHead);
            var lb = Ui.Box(stats, "Life", Ui.Hex("#3a1410")); Ui.Size(lb, 226, 20); Ui.Outline(lb, 1, Ui.Hex("#7a6040"));
            lifeFill = Ui.Box(lb, "Fill", Ui.Hex("#c0392b")).GetComponent<Image>();
            var lf = lifeFill.rectTransform; lf.anchorMin = Vector2.zero; lf.anchorMax = Vector2.one; lf.pivot = new Vector2(0, .5f); lf.offsetMin = new Vector2(1, 1); lf.offsetMax = new Vector2(-1, -1);
            lifeText = Ui.Label(lb, "", 13, Color.white, FontStyle.Bold, TextAnchor.MiddleCenter); Ui.Stretch(lifeText.rectTransform);
            statChips = Ui.HBox(stats, 5, new RectOffset(0, 0, 2, 0));

            // Actions: how the mouse works (N8, Nov 22: left click looks, right click uses). Dec 2: easier to read, a small mouse
            // with the button to press lit in gold, then the verb, then what it covers
            var acts = Section("Actions", 370, out _);
            var how = Ui.VBox(acts, 4, new RectOffset(0, 0, 3, 0));
            void How(int button, string verb, string does)
            {
                var r = Ui.HBox(how, 9, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
                var m = Ui.Raw(r, "Mouse", MouseTexture(button)); m.raycastTarget = false; Ui.Size(m, 15, 21);
                var v = Ui.Label(r, verb, 17, Look.Cream, FontStyle.Bold); Ui.Size(v, 48);
                Ui.Label(r, does, 14, Soft);
            }
            How(0, "Look", "left click anything");
            How(1, "Use", "right click: talk, take, open");
            How(0, "Walk", "click the ground or an arrow");

            // Gear and items: what you wear, your two Item slots, and the Return Shard
            var gearSec = Section("Gear and items", 0, out _);
            gearRow = Ui.HBox(gearSec, 7, new RectOffset(0, 0, 0, 0));
            slots = gearRow;

            // the Pack: a bag that opens your things, your gear and the Journal (I)
            var packSec = Section("Pack", 112, out _);
            var (pbox, pcontent, _) = Ui.Button(packSec, "Pack", Ui.Hex("#2a2016"), Look.Gold, OpenPack, new RectOffset(4, 4, 2, 2));
            Ui.Size(pbox, 76, 76);
            var bag = Ui.Raw(pcontent, "Bag", BagTexture()); bag.raycastTarget = false; Ui.Size(bag, 58, 58);
            packCount = Ui.Label(pbox, "", 12, Look.Cream, FontStyle.Bold, TextAnchor.LowerRight); packCount.raycastTarget = false;
            packCount.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; Ui.Stretch(packCount.rectTransform, 4, 2, 6, 2);
            var po = packCount.gameObject.AddComponent<Outline>(); po.effectColor = Color.black;
        }

        /// <summary>Sizes the screen for the window: the 1536 x 864 design scaled halfway between the window's width and height,
        /// never wider than the window (so the bar fits) nor so tall a short window has no scene; then the drawing fills the frame.</summary>
        public void FitToScreen()
        {
            if (canvas == null || scaler == null) return;
            var cam = canvas.worldCamera;
            float w = cam != null ? cam.pixelWidth : Screen.width, h = cam != null ? cam.pixelHeight : Screen.height;
            if (w <= 0 || h <= 0) return;
            float s = Ui.FitScale(w, h);
            if (Mathf.Abs(canvas.scaleFactor - s) > .0001f) { scaler.scaleFactor = s; canvas.scaleFactor = s; }
            float sw = w / s - 2 * FrameW, sh = h / s - BarH - 2 * FrameW;
            // fill the frame like the prototype's "slice", but crop at most a fifth of the height (sky and grass) and a tenth of the
            // width (the exits sit at the edges): past that (a very wide or tall window) the dimmed painting fills the rest
            float fw = sw / (W * K), fh = sh / (H * K), cover = Mathf.Max(fw, fh);
            float f = Mathf.Min(cover, fw * 1.1f, fh * 1.25f);
            if (art != null && f > 0)
            {
                art.localScale = new Vector3(f, f, 1);
                visHalfW = Mathf.Min(W / 2, sw / 2 / f / K); visHalfH = Mathf.Min(H / 2, sh / 2 / f / K);
                backdrop.rectTransform.sizeDelta = new Vector2(W * K, H * K) * cover * 1.04f;
            }
            if (packWin != null)
            {   // the Pack window shrinks to fit a small scene
                float ps = Mathf.Min(1, (sw - 20) / packWin.sizeDelta.x, (sh - 20) / packWin.sizeDelta.y);
                packWin.localScale = new Vector3(ps, ps, 1);
            }
        }

        void PaintVerbs()
        {
            foreach (var (b, v) in verbButtons)
            {   // the chosen verb is a gold pill
                var img = b.targetGraphic as Image; if (img != null) img.color = v == Verb ? Look.Gold : Look.PillFill;
                var t = b.GetComponentInChildren<Text>(); if (t != null) t.color = v == Verb ? Look.ParchmentInk : Ink;
            }
        }

        Vector2 ToStage(float x, float y) => new Vector2(x * K, -y * K);

        // ================================================================ drawing what the story says
        void Refresh()
        {
            var a = Adv;
            if (drawnScene != a.Scene.Id + "|" + string.Join(",", a.Flags.OrderBy(f => f))) DrawScene();
            if (a.SaidCount != saidSeen) { saidSeen = a.SaidCount; Speak(a.Said); }
            DrawBox(); DrawSlots();
            foreach (var t in a.Toasts) toastQueue.Enqueue(t);
            a.Toasts.Clear();
            if (a.LaterToasts.Count > 0) { StartCoroutine(Later(a.LaterToasts.ToList())); a.LaterToasts.Clear(); }
            if (a.BattleWaiting && !leaving) StartCoroutine(GoBattle());
            if (a.Result != null && !leaving) StartCoroutine(GoHome());
            SaveSection();
            PlaceHero();
        }

        IEnumerator Later(List<(string, string)> list) { foreach (var t in list) { yield return new WaitForSeconds(3.2f); toastQueue.Enqueue(t); } }

        /// <summary>The flags each newer scene's drawing changes with (matches the art list in tools/make_farluck_data.mjs).</summary>
        public static readonly Dictionary<string, string[]> PaintFlags = new Dictionary<string, string[]>
        {
            ["orchard"] = new[] { "bucketA", "maple", "night" }, ["spring"] = new[] { "bucketB", "rotfang", "night" }, ["kitchen"] = new[] { "souped", "dusk", "night" },
            ["garden"] = new[] { "garden", "night" }, ["creek"] = new[] { "thread2", "rotfang", "night" }, ["cavemouth"] = new[] { "night" },
            ["cave-nest"] = new[] { "nestWon" }, ["cave-rockfall"] = new[] { "rockMoved" }, ["cave-sigil"] = new[] { "sigilOut" }, ["cave-hollow"] = new[] { "trey" }, ["cave-seal"] = new[] { "cloaksWon" },
        };

        public string PaintingName()
        {
            var a = Adv; var id = a.Scene.Id; string night = a.Night ? "-night" : "";   // the time of day, the same on every outdoor screen (N8, Dec 3)
            if (id == "clearing") return "farluck-clearing" + (a.Flags.Contains("thread") ? "-taken" : "") + night;
            if (id == "lane") return "farluck-lane" + night;
            if (id == "yard") return "farluck-yard" + (a.Flags.Contains("cleared") ? "-cleared" + (a.CecilIndoors ? "-in" : "") : "") + night;   // -in: Cecil is in his kitchen
            // the newer scenes: farluck-<scene> plus each drawn flag that's set (tools/make_farluck_data.mjs bakes every mix)
            return "farluck-" + id + string.Concat(PaintFlags.TryGetValue(id, out var fl) ? fl.Where(f => f == "night" ? a.Night : a.Flags.Contains(f)).Select(f => "-" + f) : Enumerable.Empty<string>());
        }

        void DrawScene()
        {
            var a = Adv;
            if (drawnScene == null || !drawnScene.StartsWith(a.Scene.Id + "|")) heroPos = new Vector2(a.HeroX, a.HeroY);
            drawnScene = a.Scene.Id + "|" + string.Join(",", a.Flags.OrderBy(f => f));
            paint.texture = Resources.Load<Texture2D>("Farluck/" + PaintingName()); backdrop.texture = paint.texture;
            if (paint.texture == null) Debug.LogWarning("No Farluck painting " + PaintingName() + ". Rebake with tools/make_farluck_data.mjs.");
            where.text = a.Scene.Name;
            chapter.text = a.CaveId != null || a.Scene.Id == "cavemouth" ? "Mission 2 · The Creek Caves" : "Chapter 1 · Farluck Farm";
            Ui.Clear(spots);
            foreach (var h in a.Visible)
            {
                var hh = h;
                var spot = Ui.Box(spots, "Spot " + h.Id, new Color(1, 1, 1, 0)); Ui.Pin(spot, new Vector2(0, 1), ToStage(h.Rect[0], h.Rect[1]), new Vector2(h.Rect[2] * K, h.Rect[3] * K));
                OnClicks(spot.gameObject, pd => { LeftClickSpot(hh); WalkOnGround(pd, hh); }, pd => RightClickSpot(hh));
                var tr = spot.gameObject.GetComponent<EventTrigger>();
                var enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter }; enter.callback.AddListener(_ => ShowLabel(hh)); tr.triggers.Add(enter);
                var exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit }; exit.callback.AddListener(_ => label.enabled = false); tr.triggers.Add(exit);
                if (h.Exit != null)
                {   // a soft glow and a chevron at the scene's edge
                    bool east = h.CenterX > 480;
                    var chev = Ui.Label(spot, east ? "›" : "‹", 64, new Color(1, .96f, .78f, .8f), FontStyle.Bold, TextAnchor.MiddleCenter); chev.raycastTarget = false;
                    Ui.Stretch(chev.rectTransform);
                }
            }
            dark.transform.SetAsLastSibling(); hero.transform.SetAsLastSibling(); label.transform.SetAsLastSibling(); bubble.SetAsLastSibling(); boxPanel.SetAsLastSibling();
        }

        void ShowLabel(HotInfo h)
        {
            label.text = h.Name; label.enabled = true;
            label.rectTransform.anchoredPosition = ToStage(h.CenterX, Math.Max(20, h.Rect[1] - 14)) + new Vector2(-300, 12);
        }

        void PlaceHero()
        {
            float sc = .75f + (heroPos.y - 330) / 190 * .45f;
            var sp = hero.sprite;
            if (sp != null)
            {
                var size = sp.rect.size / sp.pixelsPerUnit * 30 / .42f * sc * K;   // the sprite is a board figure (30 px per unit at 0.42)
                hero.rectTransform.anchorMin = hero.rectTransform.anchorMax = new Vector2(0, 1);
                hero.rectTransform.pivot = new Vector2(sp.pivot.x / sp.rect.width, sp.pivot.y / sp.rect.height);
                hero.rectTransform.sizeDelta = size;
            }
            hero.rectTransform.anchoredPosition = ToStage(heroPos.x, heroPos.y);
            bool inCave = Adv.CaveId != null;
            dark.gameObject.SetActive(inCave && !Adv.CaveLit);
            if (dark.gameObject.activeSelf) dark.rectTransform.anchoredPosition = ToStage(heroPos.x, heroPos.y - 40);
            fearText.gameObject.SetActive(inCave);
            if (inCave) fearText.text = $"Fear {Adv.Fear} · {FarluckAdventure.FearState(Adv.Fear)}{(Adv.FearPen > 0 ? $" (-{Adv.FearPen} to your rolls)" : "")}";
            float bright = inCave ? 1 - .05f * Adv.Fear : 1; paint.color = new Color(bright, bright, bright, 1);
            backdrop.color = dark.gameObject.activeSelf ? Color.black : new Color(.32f * bright, .3f * bright, .28f * bright, 1);   // an unlit chamber stays dark at the sides too
            hero.rectTransform.localScale = new Vector3(faceRight ? 1 : -1, 1, 1);
            if (bubble.gameObject.activeSelf)
            {   // over your Keeper, kept inside the part of the drawing that shows
                float half = Mathf.Max(bubble.rect.width, 412) / 2 / K + 6;
                float lo = Mathf.Max(200, W / 2 - visHalfW + half), hi = Mathf.Min(760, W / 2 + visHalfW - half);
                float bx = lo <= hi ? Mathf.Clamp(heroPos.x, lo, hi) : W / 2;
                float by = Mathf.Max(Mathf.Max(150, H / 2 - visHalfH + 40 + bubble.rect.height / K), heroPos.y - 118 * sc);
                bubble.anchoredPosition = ToStage(bx, by) + new Vector2(0, 8);
            }
        }

        void Speak(string html)
        {
            var rich = DialogBox.ToRich(html ?? "");
            bubbleText.text = rich;
            bubble.gameObject.SetActive(true);
            bubbleUntil = Time.unscaledTime + Mathf.Max(3.5f, System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]*>", "").Length * .055f);
            PlaceHero();
        }

        // Cecil or the Narrator in a round gold medallion, their words in a parchment bubble with a double gold edge and a tail
        // toward them, the name on a ribbon, and your answers as dark pills under the bubble with their Style tags (N8, Dec 1).
        const float TalkMedal = 130, TalkGap = 22;
        static readonly Dictionary<string, Color> TalkStyle = new Dictionary<string, Color>
        {
            ["Serious"] = Ui.Hex("#9cc0e6"), ["Silly"] = Ui.Hex("#f0c25e"), ["Shy"] = Ui.Hex("#b4cf8e"), ["Smug"] = Ui.Hex("#d6a6e0"),
        };

        void DrawBox()
        {
            var b = Adv.Box;
            boxPanel.gameObject.SetActive(b != null);
            Ui.Clear(boxPanel);
            if (b == null) return;
            bubble.gameObject.SetActive(false);
            bool cecil = b.Who == "Cecil";

            // the speaker's medallion and the bubble, side by side, their bottoms level
            var row = Ui.Box(boxPanel, "Speaker");
            var rl = row.gameObject.AddComponent<HorizontalLayoutGroup>(); rl.spacing = TalkGap; rl.childAlignment = TextAnchor.LowerLeft;
            rl.childControlWidth = rl.childControlHeight = true; rl.childForceExpandWidth = false; rl.childForceExpandHeight = false;
            var medal = Ui.Box(row, "Medallion"); Ui.Size(medal, TalkMedal, TalkMedal);
            RectTransform Mid(RectTransform r, float size) { r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, .5f); r.sizeDelta = new Vector2(size, size); r.anchoredPosition = Vector2.zero; return r; }
            var disc = Mid(Ui.Box(medal, "Gold", Look.DeepGold), TalkMedal); var di = disc.GetComponent<Image>(); di.sprite = DialogBox.Circle(); di.raycastTarget = false;
            var hole = Mid(Ui.Box(medal, "Mask", Color.white), TalkMedal - 14); var hi = hole.GetComponent<Image>(); hi.sprite = DialogBox.Circle(); hi.raycastTarget = false;
            hole.gameObject.AddComponent<Mask>().showMaskGraphic = false;
            if (!cecil)
            {   // the Narrator's intuitive voice: N8's Mandala glowing on night blue, like the castle's crystal voice (N8, Dec 2)
                var sky = Ui.Raw(hole, "Night", Ui.Radial(Ui.Hex("#3a5078"), Ui.Hex("#1a2438"))); sky.raycastTarget = false; Mid(sky.rectTransform, TalkMedal - 14);
            }
            var face = Ui.Raw(hole, "Portrait", Resources.Load<Texture2D>(cecil ? "Farluck/face-cecil" : "crystal-voice")); face.raycastTarget = false;
            Mid(face.rectTransform, TalkMedal - 14);
            if (!cecil) face.uvRect = new Rect(.08f, .08f, .84f, .84f);   // a little closer, so the Mandala fills the medallion
            var rim = Mid(Ui.Box(medal, "Rim", Look.Gold), TalkMedal - 8); var ri = rim.GetComponent<Image>(); ri.sprite = DialogBox.CircleRing(); ri.raycastTarget = false;
            // the tail: a gold-edged diamond half hidden behind the bubble, pointing at the medallion
            foreach (var (name, size, c) in new[] { ("Tail edge", 34f, Look.DeepGold), ("Tail", 27f, Look.Parchment) })
            {
                var t = Ui.Box(row, name, c); t.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; t.GetComponent<Image>().raycastTarget = false;
                t.anchorMin = t.anchorMax = new Vector2(0, 0); t.pivot = new Vector2(.5f, .5f); t.sizeDelta = new Vector2(size, size);
                t.anchoredPosition = new Vector2(TalkMedal + TalkGap + 3, 46); t.localRotation = Quaternion.Euler(0, 0, 45);
            }
            var bub = Ui.RoundBox(row, "Bubble", Look.Parchment);
            var ble = Ui.Size(bub); ble.flexibleWidth = 1; ble.minHeight = TalkMedal;
            var bl = bub.gameObject.AddComponent<VerticalLayoutGroup>(); bl.padding = new RectOffset(28, 28, 30, 26); bl.spacing = 8;
            bl.childControlWidth = bl.childControlHeight = true; bl.childForceExpandWidth = true; bl.childForceExpandHeight = false;
            Ui.RoundEdge(bub, Look.DeepGold);
            var e2 = Ui.RoundEdge(bub, Look.Gold); Ui.Stretch(e2.rectTransform, 5, 5, 5, 5); e2.color = new Color(Look.Gold.r, Look.Gold.g, Look.Gold.b, .75f);
            if (b.Who != "Narrator")
            {   // the name ribbon on the bubble's top edge
                var ribbon = Ui.RoundBox(bub, "Ribbon", cecil ? Ui.Hex("#7a2e1c") : Look.Ribbon); ribbon.GetComponent<Image>().raycastTarget = false;
                ribbon.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                ribbon.anchorMin = ribbon.anchorMax = new Vector2(0, 1); ribbon.pivot = new Vector2(0, .5f); ribbon.anchoredPosition = new Vector2(26, 0);
                var rbl = ribbon.gameObject.AddComponent<HorizontalLayoutGroup>(); rbl.padding = new RectOffset(16, 16, 5, 6); rbl.spacing = 10; rbl.childAlignment = TextAnchor.LowerLeft;
                rbl.childControlWidth = rbl.childControlHeight = true; rbl.childForceExpandWidth = rbl.childForceExpandHeight = false;
                Ui.Fit(ribbon); Ui.RoundEdge(ribbon, Ui.Hex("#e2bc62", .8f));
                Ui.Label(ribbon, b.Who, 18, Look.Cream, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
                if (cecil) Ui.Label(ribbon, "Farluck Farm", 13, Ui.Hex("#f6ead0", .78f)).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            var words = Ui.Label(bub, DialogBox.ToRich(b.Text), 19, ParchInk); words.lineSpacing = 1.15f;

            // your answers: pills resting just under the bubble, lined up with it past the medallion
            var answers = Ui.VBox(boxPanel, 8, new RectOffset((int)(TalkMedal + TalkGap), 0, 6, 0), TextAnchor.UpperLeft, true);
            for (int i = 0; i < b.Options.Count; i++)
            {
                int k = i; var o = b.Options[i];
                var pill = Ui.RoundBox(answers, "Answer " + (i + 1), Look.PillFill);
                var fill = pill.GetComponent<Image>(); var edge = Ui.RoundEdge(pill, Look.PillEdge);
                var pl = pill.gameObject.AddComponent<HorizontalLayoutGroup>(); pl.padding = new RectOffset(16, 14, 10, 11); pl.spacing = 10; pl.childAlignment = TextAnchor.MiddleLeft;
                pl.childControlWidth = pl.childControlHeight = true; pl.childForceExpandWidth = false; pl.childForceExpandHeight = false;
                var btn = pill.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = fill; btn.onClick.AddListener(() => Answer(k));
                Look.Hover(pill.gameObject, fill, edge, Look.PillFill, Look.PillHot, Look.PillEdge, Look.GoldHot);
                var n = Ui.Label(pill, (i + 1).ToString(), 16, Look.Gold, FontStyle.Bold); Ui.Size(n, 14);
                var text = Ui.Label(pill, DialogBox.ToRich(o.Text).Replace("<color=#5a4630>", "<color=#d6c3a0>"), 16, Look.Cream); Ui.Size(text).flexibleWidth = 1;
                if (!string.IsNullOrEmpty(o.Style))
                {   // the Style tag, in its Style's color
                    var c = TalkStyle.TryGetValue(o.Style, out var sc) ? sc : Look.Gold;
                    var tag = Ui.RoundBox(pill, "Style", new Color(0, 0, 0, 0)); var tagEdge = Ui.RoundEdge(tag, c); var tel = tagEdge.gameObject.GetComponent<LayoutElement>() ?? tagEdge.gameObject.AddComponent<LayoutElement>(); tel.ignoreLayout = true;
                    var tl = tag.gameObject.AddComponent<HorizontalLayoutGroup>(); tl.padding = new RectOffset(9, 9, 2, 3); tl.childControlWidth = tl.childControlHeight = true; tl.childForceExpandWidth = tl.childForceExpandHeight = false; tl.childAlignment = TextAnchor.MiddleCenter; var tagLe = Ui.Size(tag); tagLe.flexibleWidth = 0;
                    Ui.Label(tag, o.Style, 13, c, FontStyle.Bold);
                }
            }
        }

        /// <summary>A square item slot (the prototype's gear slots): an icon, a short name under it, a count in the corner.</summary>
        RectTransform Square(Transform parent, float size, string icon, string name, bool on, Action click = null, int count = 0, string glyph = null, string tip = null)
        {
            var (box, content, b) = Ui.Button(parent, "Slot " + name, on ? Ui.Hex("#1d1610") : Ui.Hex("#15100c"), on ? Look.PillEdge : Ui.Hex("#3a2e20"), click ?? (() => { }), new RectOffset(3, 3, 4, 3));
            Ui.Size(box, size, size);
            var col = content.GetComponent<HorizontalLayoutGroup>(); if (col != null) col.childAlignment = TextAnchor.MiddleCenter;
            var stack = Ui.VBox(content, 1, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleCenter);
            var img = icon != null && on ? ItemArt.Icon(stack, icon, size * .46f) : null;
            if (img == null) { var g = Ui.Label(stack, glyph ?? "·", Mathf.RoundToInt(size * .3f), on ? Look.Cream : Ui.Hex("#5a4a36"), FontStyle.Bold, TextAnchor.MiddleCenter); g.raycastTarget = false; }
            var t = Ui.Label(stack, name, size >= 80 ? 12 : 11, on ? Ink : Ui.Hex("#6a5a44"), FontStyle.Normal, TextAnchor.MiddleCenter); t.raycastTarget = false;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; Ui.Size(t, size - 6);
            if (count > 1)
            {
                var n = Ui.Label(box, "x" + count, 12, Comet, FontStyle.Bold, TextAnchor.UpperRight); n.raycastTarget = false;
                n.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; Ui.Stretch(n.rectTransform, 2, 2, 5, 3);
            }
            if (!b.interactable || click == null) b.transition = Selectable.Transition.None;
            if (!string.IsNullOrEmpty(tip))
            {   // hover: what it is, in a tip just above the slot
                var tr = box.GetComponent<EventTrigger>() ?? box.gameObject.AddComponent<EventTrigger>();
                var en = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter }; en.callback.AddListener(_ => ShowTip(box, name, tip)); tr.triggers.Add(en);
                var ex = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit }; ex.callback.AddListener(_ => HideTip()); tr.triggers.Add(ex);
            }
            return box;
        }

        RectTransform tipPanel; Text tipTitle, tipText;

        /// <summary>The hover tip: the thing's name and what it is, just above the slot, kept on screen.</summary>
        public void ShowTip(RectTransform over, string title, string text)
        {
            if (tipPanel == null)
            {
                tipPanel = Ui.VBox(root, 3, new RectOffset(14, 14, 9, 11)); Look.Frame(tipPanel, Look.Night); Ui.Outline(tipPanel, 1, Look.Gold, 3);
                tipPanel.anchorMin = tipPanel.anchorMax = new Vector2(.5f, .5f); tipPanel.pivot = new Vector2(.5f, 0);
                var fit = tipPanel.gameObject.AddComponent<ContentSizeFitter>(); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
                tipTitle = Ui.Label(tipPanel, "", 16, Comet, FontStyle.Bold); tipText = Ui.Label(tipPanel, "", 14, Ink); Ui.Size(tipText, 280);
                foreach (var g in tipPanel.GetComponentsInChildren<Graphic>()) g.raycastTarget = false;
            }
            tipTitle.text = title; tipText.text = text;
            tipPanel.gameObject.SetActive(true); tipPanel.SetAsLastSibling();
            Canvas.ForceUpdateCanvases(); LayoutRebuilder.ForceRebuildLayoutImmediate(tipPanel);
            // just above the slot, in the canvas's own units, then kept inside the screen
            var top = root.InverseTransformPoint(over.TransformPoint(new Vector3((.5f - over.pivot.x) * over.rect.width, (1 - over.pivot.y) * over.rect.height, 0)));
            var half = root.rect.size / 2; float w = tipPanel.rect.width, h = tipPanel.rect.height;
            float x = Mathf.Clamp(top.x, -half.x + w / 2 + 8, half.x - w / 2 - 8), y = Mathf.Min(top.y + 6, half.y - h - 8);
            tipPanel.anchoredPosition = new Vector2(x, y);
        }

        public void HideTip() { if (tipPanel != null) tipPanel.gameObject.SetActive(false); }

        /// <summary>What a slot's thing is: the Pack thing's own words, or what a dish does.</summary>
        string ThingTip(string thing)
        {
            var t = FarluckAdventure.About(thing);
            if (t == null) { t = Dishes.Effect(Castle, thing); if (!string.IsNullOrEmpty(t)) t = char.ToUpper(t[0]) + t.Substring(1) + "."; }
            return string.IsNullOrEmpty(t) ? null : t;
        }

        string GearTip(string id, bool weapon)
        {
            if (id == null) return weapon ? "Nothing in hand. Put on a weapon at your chest in the Barracks." : "No armor on. Put some on at your chest in the Barracks.";
            int b = CastleRules.BonusOf(save.gearBonus, id);
            return weapon ? $"+{b} damage when you hit in a fight." : $"+{b} Defense: harder to hit in a fight.";
        }

        /// <summary>Cecil's soup as the castle names it once it's home (and in an Item slot).</summary>
        const string CecilSoup = "Cecil's Char Bean Soup";

        /// <summary>A bowl of Cecil's soup from the Pack into an Item slot: onto the same soup (up to 3), else an empty slot. Saved at once,
        /// so the fights' Eat buttons have it.</summary>
        public bool SoupToSlot()
        {
            lastInput = Time.unscaledTime;
            var ready = save.castle.ready;
            while (ready.Count < 2) ready.Add(new ReadySlot());
            int at = ready.FindIndex(r => !r.Empty && r.name == CecilSoup && r.n < CastleRules.ReadyStack);
            if (at < 0) at = ready.FindIndex(r => r.Empty);
            if (at < 0) { toastQueue.Enqueue(("Item slots full", "Both Item slots are full. Click Cecil's soup in a slot to put it back, or eat something first.")); return false; }
            if (!Adv.TakeOut(FarluckAdventure.Soup)) return false;
            ready[at] = new ReadySlot { name = CecilSoup, n = (ready[at].Empty ? 0 : ready[at].n) + 1 };
            save.Save(); RedrawPack();
            return true;
        }

        /// <summary>Cecil's soup from an Item slot back into the Pack.</summary>
        public void SoupToPack(int slot)
        {
            lastInput = Time.unscaledTime;
            var r = save.castle.ready.Count > slot ? save.castle.ready[slot] : null;
            if (r == null || r.Empty || r.name != CecilSoup) return;
            Adv.PutBack(FarluckAdventure.Soup, r.n); save.castle.ready[slot] = new ReadySlot();
            save.Save(); RedrawPack();
        }

        void RedrawPack() { DrawSlots(); if (packWin != null) { OpenPack(); OpenPack(); } }

        string SlotTip(ReadySlot r) => r != null && !r.Empty ? ThingTip(r.name) ?? "A dish for a fight." : "Empty. Pack a dish here at your chest in the Barracks.";

        void DrawSlots()
        {
            HideTip();
            Ui.Clear(slots);
            var weapon = save.Armed ? save.weapon : null;
            Square(slots, 64, weapon, weapon != null ? GearName(weapon) : (Data.RoleWeapon.TryGetValue(save.role ?? "", out var w) ? w : "Weapon"), true, null, 0, "⚔", GearTip(weapon, true));
            for (int i = 0; i < 2; i++)
            {
                var r = save.castle.ready.Count > i ? save.castle.ready[i] : null; bool has = r != null && !r.Empty;
                Square(slots, 64, has ? r.name : null, has ? r.name : "Item " + (i + 1), has, null, has ? r.n : 0, null, SlotTip(r));
            }
            int shards = Adv.PackCount(FarluckAdventure.Shard);
            Square(slots, 64, "shard", "Return Shard", shards > 0, () => { lastInput = Time.unscaledTime; if (walking) return; Adv.UseShard(); Refresh(); }, shards, null, FarluckAdventure.About(FarluckAdventure.Shard));
            DrawStats();
        }

        /// <summary>The bar's Stats: level, Life, Defense (with your armor) and the four stats.</summary>
        void DrawStats()
        {
            var s = Adv.Sheet(ArmorDef());
            statsHead.text = $"STATS · LEVEL {Adv.FightLevel}";
            lifeFill.rectTransform.anchorMax = new Vector2(s.Max > 0 ? Mathf.Clamp01(s.Life / (float)s.Max) : 1, 1);
            lifeText.text = $"Life {s.Life} / {s.Max}";
            Ui.Clear(statChips);
            void Chip(string big, string small, bool main)
            {
                var c = Ui.VBox(statChips, 0, new RectOffset(0, 0, 3, 3), TextAnchor.MiddleCenter); var ci = c.gameObject.AddComponent<Image>(); ci.color = Ui.Hex("#15100c"); ci.sprite = Ui.Rounded; ci.type = Image.Type.Sliced;
                Look.Edge(c, main ? Look.GoldHot : Look.PillEdge); Ui.Size(c, 40, 42);
                Ui.Label(c, big, 15, Look.Cream, FontStyle.Bold, TextAnchor.MiddleCenter); Ui.Label(c, small, 10, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
            }
            Chip(s.Def.ToString(), "Def", false);
            foreach (var k in new[] { "P", "E", "S", "C" })
                Chip((s.St[k] >= 0 ? "+" : "") + s.St[k], StatName(k).Substring(0, 3), k == s.Main);
            int n = Adv.Pack.Where(kv => kv.Key != FarluckAdventure.Shard).Sum(kv => 1);
            packCount.text = $"{n}/8";
        }

        string StatName(string k) => Data.StatNames.TryGetValue(k, out var n) && n.Length >= 3 ? n : k switch { "P" => "Power", "E" => "Energy", "S" => "Speed", _ => "Charm" };

        /// <summary>The Defense your armor adds: what the castle worked out when you put it on, else the armor's own bonus.</summary>
        int ArmorDef() => save.fightGear != null && !string.IsNullOrEmpty(save.fightGear.weapon) ? save.fightGear.def : string.IsNullOrEmpty(save.armor) ? 0 : CastleRules.BonusOf(save.gearBonus, save.armor);

        string GearName(string id)
        {
            var g = Castle?.Gear(id);
            var name = g != null ? g.Name : (id.Length > 0 ? char.ToUpper(id[0]) + id.Substring(1) : id);
            return $"{name} +{CastleRules.BonusOf(save.gearBonus, id)}";
        }

        CastleData castleData;
        CastleData Castle
        {
            get
            {
#if UNITY_EDITOR
                if (castleJson == null) castleJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Castle/castle.json");
#endif
                if (castleJson == null) castleJson = LightKeeper.Game.UI.GameData.Get("Assets/_Project/Data/Castle/castle.json");
                if (castleData == null && castleJson != null) castleData = CastleData.FromJson(castleJson.text);
                return castleData;
            }
        }

        /// <summary>The Pack (Diablo-style): what you wear and carry beside your Keeper, the bag's 8 spaces, your stats, the Journal.</summary>
        void OpenPack()
        {
            lastInput = Time.unscaledTime;
            HideTip();
            if (packWin != null) { Ui.Kill(packWin.gameObject); packWin = null; return; }
            packWin = Ui.Box(root, "Pack window"); Look.Frame(packWin, Look.Night); bubble.gameObject.SetActive(false); label.enabled = false;
            packWin.anchorMin = packWin.anchorMax = packWin.pivot = new Vector2(.5f, .5f); packWin.sizeDelta = new Vector2(1120, 560); packWin.anchoredPosition = new Vector2(0, BarH / 2); FitToScreen();
            Ui.Outline(packWin, 2, Look.Gold, 6);
            var title = Ui.Label(packWin, "Pack", 24, Comet, FontStyle.Bold); Ui.Pin(title.rectTransform, new Vector2(0, 1), new Vector2(28, -16), new Vector2(300, 32));
            var (cb, cc, _) = Ui.Button(packWin, "Close", Ui.Hex("#5a3e26"), Comet, OpenPack, new RectOffset(14, 14, 6, 7)); Look.Pill(cb); Ui.Label(cc, "Close  ✕", 15, Ink, FontStyle.Bold);
            Ui.Pin(cb, new Vector2(1, 1), new Vector2(-22, -16), new Vector2(110, 34)); cb.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;

            RectTransform Panel(string name, string head, float x, float w)
            {
                var pnl = Ui.Box(packWin, name, Ui.Hex("#15100c")); Ui.Pin(pnl, new Vector2(0, 1), new Vector2(x, -60), new Vector2(w, 476));
                var pim = pnl.GetComponent<Image>(); pim.sprite = Ui.Rounded; pim.type = Image.Type.Sliced; Look.Edge(pnl, Look.PillEdge);
                var ph = Ui.Label(pnl, head, 12, Look.Gold, FontStyle.Bold); Ui.Pin(ph.rectTransform, new Vector2(0, 1), new Vector2(16, -10), new Vector2(w - 32, 18));
                return pnl;
            }

            // left: your Keeper with what you wear and the Item slots around them
            var left = Panel("Equipped", "EQUIPPED", 24, 340);
            var glow = Ui.Raw(left, "Glow", Ui.SoftGlow(Ui.Hex("#e8c260"))); glow.color = new Color(1, 1, 1, .18f); glow.raycastTarget = false;
            Ui.Pin(glow.rectTransform, new Vector2(.5f, 1), new Vector2(0, -40), new Vector2(260, 260));
            var fig = new GameObject("Keeper", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); fig.transform.SetParent(left, false);
            fig.sprite = KeeperArt.Get(save.lifeform, save.role, save.skin); fig.preserveAspect = true; fig.raycastTarget = false;
            Ui.Pin(fig.rectTransform, new Vector2(.5f, 1), new Vector2(0, -44), new Vector2(160, 230));
            RectTransform At(RectTransform r, float x, float y) { Ui.Pin(r, new Vector2(0, 1), new Vector2(x, y), new Vector2(84, 84)); r.gameObject.AddComponent<LayoutElement>().ignoreLayout = true; return r; }
            var weapon = save.Armed ? save.weapon : null;
            At(Square(left, 84, weapon, weapon != null ? GearName(weapon) : "Weapon", weapon != null, null, 0, "⚔", GearTip(weapon, true)), 14, -60);
            var armor = string.IsNullOrEmpty(save.armor) ? null : save.armor;
            At(Square(left, 84, armor, armor != null ? GearName(armor) : "Armor", armor != null, null, 0, "⛨", GearTip(armor, false)), 242, -60);
            for (int i = 0; i < 2; i++)
            {
                var r = save.castle.ready.Count > i ? save.castle.ready[i] : null; bool has = r != null && !r.Empty;
                int slot = i; bool back = has && r.name == CecilSoup;
                At(Square(left, 84, has ? r.name : null, has ? r.name : "Item " + (i + 1), has, back ? () => SoupToPack(slot) : (Action)null, has ? r.n : 0, null,
                    SlotTip(r) + (back ? " Click to put it back in your Pack." : "")), i == 0 ? 14 : 242, -170);
            }
            var who = Ui.VBox(left, 3, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter); Ui.Pin(who, new Vector2(0, 1), new Vector2(14, -300), new Vector2(312, 160));
            Ui.Label(who, string.IsNullOrEmpty(save.heroName) ? "Your " + save.role : save.heroName, 20, Look.Cream, FontStyle.Bold, TextAnchor.UpperCenter);
            Ui.Label(who, $"{save.lifeform} {save.role}", 15, Soft, FontStyle.Normal, TextAnchor.UpperCenter);
            Ui.Label(who, "<i>Change what you wear at your chest in the Barracks.</i>", 13, Ui.Hex("#8a7a62"), FontStyle.Normal, TextAnchor.UpperCenter);

            // middle: your stats, one to a row
            var s = Adv.Sheet(ArmorDef());
            var mid = Panel("Stats", "STATS", 380, 284);
            var table = Ui.VBox(mid, 0, new RectOffset(0, 0, 0, 0)); Ui.Pin(table, new Vector2(0, 1), new Vector2(12, -38), new Vector2(260, 430));
            int rowN = 0;
            void Row(string name, string value, string note = null, bool gold = false)
            {
                var row = Ui.HBox(table, 8, new RectOffset(10, 10, 0, 0), TextAnchor.MiddleLeft); Ui.Size(row, 260, 34);
                row.gameObject.AddComponent<Image>().color = rowN++ % 2 == 0 ? new Color(1, 1, 1, .045f) : new Color(0, 0, 0, 0);
                var n = Ui.Label(row, name, 16, gold ? Comet : Ink, gold ? FontStyle.Bold : FontStyle.Normal); Ui.Size(n, 96);
                var v = Ui.Label(row, value, 17, gold ? Comet : Look.Cream, FontStyle.Bold, TextAnchor.MiddleRight); Ui.Size(v, 56);
                if (note != null) { var t = Ui.Label(row, note, 12, Soft); Ui.Size(t, 80); }
            }
            void Gap() { var g = Ui.Box(table, "Gap"); Ui.Size(g, 260, 10); var ln = Ui.Box(g, "Line", Ui.Hex("#3a2e20")); ln.anchorMin = new Vector2(0, .5f); ln.anchorMax = new Vector2(1, .5f); ln.sizeDelta = new Vector2(-20, 1); rowN = 0; }
            Row("Level", Adv.FightLevel.ToString());
            Row("Life", $"{s.Life} / {s.Max}");
            Row("Defense", s.Def.ToString(), ArmorDef() > 0 ? $"+{ArmorDef()} armor" : null);
            Gap();
            foreach (var k in new[] { "P", "E", "S", "C" }) Row(StatName(k), (s.St[k] >= 0 ? "+" : "") + s.St[k], k == s.Main ? "main stat" : null, k == s.Main);
            Gap();
            if (!string.IsNullOrEmpty(save.feature)) Row("Feature", "", save.feature);
            Row("Style", "", string.IsNullOrEmpty(save.style) ? "Serious" : save.style);

            // right: the bag's 8 spaces, then the Journal and cave map
            var right = Ui.VBox(packWin, 8, new RectOffset(0, 0, 0, 0)); Ui.Pin(right, new Vector2(0, 1), new Vector2(686, -60), new Vector2(410, 476));
            int used = Adv.Pack.Count(kv => kv.Key != FarluckAdventure.Shard);
            Ui.Label(right, $"CARRYING · {used}/8", 12, Look.Gold, FontStyle.Bold);
            var items = Adv.Pack.Where(kv => kv.Key != FarluckAdventure.Shard).ToList();
            int shards = Adv.PackCount(FarluckAdventure.Shard);
            for (int rr = 0; rr < 2; rr++)
            {
                var line = Ui.HBox(right, 8, new RectOffset(0, 0, 0, 0));
                for (int c = 0; c < 4; c++)
                {
                    int i = rr * 4 + c;
                    if (i < items.Count) { var key = items[i].Key; Square(line, 96, key, key, true, key == FarluckAdventure.Soup ? () => SoupToSlot() : (Action)null, items[i].Value, null, ThingTip(key)); }
                    else Square(line, 96, null, "", false);
                }
            }
            if (shards > 0) Ui.Label(right, $"Return Shard x{shards} · on your belt, in the bar", 13, Soft);
            var seen = FarluckAdventure.Cave.Where(kv => Adv.Flags.Contains("c_" + kv.Key)).ToList();
            if (seen.Count > 0)
            {   // the cave map: chambers you've seen, and the ways you haven't tried yet
                var unseen = seen.SelectMany(kv => kv.Value.Exits.Values).Where(x => x != "out" && !Adv.Flags.Contains("c_" + x)).Distinct().Count();
                Ui.Label(right, "Cave map: " + string.Join(", ", seen.Select(kv => kv.Value.Name).Distinct()) + (unseen > 0 ? $" (and {unseen} way{(unseen > 1 ? "s" : "")} you haven't tried)" : ""), 13, Ink);
            }
            Ui.Label(right, "JOURNAL", 12, Look.Gold, FontStyle.Bold);
            if (Adv.Journal.Count == 0) Ui.Label(right, "Nothing yet.", 14, Soft);
            foreach (var j in Adv.Journal.Skip(Math.Max(0, Adv.Journal.Count - 6))) Ui.Label(right, "• " + j, 14, Ink);
        }

        /// <summary>A round portrait with a gold rim, like the talk box's medallion; draw the face into the returned box.</summary>
        static RectTransform Medal(Transform parent, float size)
        {
            var disc = Ui.Box(parent, "Medal", Look.DeepGold); Ui.Size(disc, size, size);
            var img = disc.GetComponent<Image>(); img.sprite = DialogBox.Circle(); img.raycastTarget = false;
            var inner = Ui.Box(disc, "Face", Ui.Hex("#201810")); Ui.Stretch(inner, 2.5f, 2.5f, 2.5f, 2.5f);
            var ii = inner.GetComponent<Image>(); ii.sprite = DialogBox.Circle();
            inner.gameObject.AddComponent<Mask>().showMaskGraphic = true;
            var face = Ui.Box(inner, "Head"); Ui.Stretch(face);
            var rim = Ui.Raw(disc, "Rim", DialogBox.CircleRing().texture); Ui.Stretch(rim.rectTransform);
            rim.color = new Color(Look.GoldHot.r, Look.GoldHot.g, Look.GoldHot.b, .7f); rim.raycastTarget = false;
            return face;
        }

        static Texture2D bagTex;

        /// <summary>The Pack's leather bag, drawn once (a sack with a gold tie and buckle, outlined dark).</summary>
        static readonly Texture2D[] mouseTex = new Texture2D[2];
        /// <summary>A small mouse for the Actions: cream outline, the button to press (0 left, 1 right) filled gold.</summary>
        static Texture2D MouseTexture(int button)
        {
            if (mouseTex[button] != null) return mouseTex[button];
            const int Wd = 30, Ht = 42; float r = 13;
            var t = new Texture2D(Wd, Ht, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[Wd * Ht];
            Color32 line = Look.Cream, lit = Look.Gold, clear = new Color32(0, 0, 0, 0);
            // signed distance to a rounded rectangle 2..Wd-2 by 2..Ht-2
            float Sd(float x, float y)
            {
                float qx = Mathf.Abs(x - Wd / 2f) - (Wd / 2f - 2 - r), qy = Mathf.Abs(y - Ht / 2f) - (Ht / 2f - 2 - r);
                return Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - r;
            }
            float split = Ht * .58f;   // the buttons sit above this line (rows count up from the bottom)
            for (int y = 0; y < Ht; y++) for (int x = 0; x < Wd; x++)
            {
                float d = Sd(x + .5f, y + .5f); Color32 c = clear;
                bool inside = d < -1.6f, edge = d >= -1.6f && d <= .4f;
                bool top = y + .5f > split, left = x + .5f < Wd / 2f;
                bool divider = top && Mathf.Abs(x + .5f - Wd / 2f) < .9f || Mathf.Abs(y + .5f - split) < .9f;
                if (edge || inside && divider) c = line;
                else if (inside && top && (button == 0 ? left : !left)) c = lit;
                px[y * Wd + x] = c;
            }
            t.SetPixels32(px); t.Apply(); return mouseTex[button] = t;
        }

        static Texture2D BagTexture()
        {
            if (bagTex != null) return bagTex;
            const int N = 128, S = 3;
            bagTex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            bool Ell(float u, float v, float cx, float cy, float rx, float ry) => (u - cx) * (u - cx) / (rx * rx) + (v - cy) * (v - cy) / (ry * ry) <= 1;
            bool Body(float u, float v, float g) => (Ell(u, v, .5f, .40f, .37f + g, .32f + g) && v >= .08f - g)
                || (v >= .58f - g && v <= .80f + g && Mathf.Abs(u - .5f) <= Mathf.Lerp(.24f, .15f, (v - .58f) / .22f) + g)
                || Ell(u, v, .5f, .83f, .25f + g, .08f + g) || Ell(u, v, .36f, .88f, .07f + g, .06f + g) || Ell(u, v, .64f, .88f, .07f + g, .06f + g);
            Color leather = Ui.Hex("#8a5a32"), light = Ui.Hex("#b07a48"), line = Ui.Hex("#2a1a0e"), goldC = Ui.Hex("#d8a945");
            var px = new Color[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    Color acc = Color.clear; float hits = 0;
                    for (int sy = 0; sy < S; sy++)
                        for (int sx = 0; sx < S; sx++)
                        {
                            float u = (x + (sx + .5f) / S) / N, v = (y + (sy + .5f) / S) / N;
                            Color c;
                            if (Body(u, v, 0))
                            {
                                bool tie = v >= .66f && v <= .72f, buckle = Ell(u, v, .5f, .43f, .065f, .065f) && !Ell(u, v, .5f, .43f, .035f, .035f);
                                bool seam = Mathf.Abs(v - (.40f - .32f * .55f)) < .008f && Mathf.Abs(u - .5f) < .3f;
                                c = tie || buckle ? goldC : seam ? line : Color.Lerp(leather, light, Mathf.Clamp01((v - .1f) * .9f - (u - .3f) * .6f));
                            }
                            else if (Body(u, v, .035f)) c = line;
                            else continue;
                            acc += c; hits++;
                        }
                    px[y * N + x] = hits > 0 ? new Color(acc.r / hits, acc.g / hits, acc.b / hits, hits / (S * S)) : Color.clear;
                }
            bagTex.SetPixels(px); bagTex.Apply();
            return bagTex;
        }

        // ================================================================ input
        public void ClickSpot(HotInfo h)
        {
            lastInput = Time.unscaledTime;
            if (walking || Adv.Busy || Adv.Box != null || leaving) return;
            var v = Verb;
            if (v == "Look") { faceRight = h.CenterX >= heroPos.x; Adv.Act("Look", h.Id); Refresh(); return; }
            WalkTo(StandFor(h), () => { Face(h); Adv.Act(v, h.Id); Refresh(); });
        }

        /// <summary>A click on the ground: walk there (N8, Dec 2: from the click's own position, not the last pointer used).</summary>
        void ClickGround(PointerEventData pd)
        {
            lastInput = Time.unscaledTime;
            if (Adv.Busy || Adv.Box != null || leaving) return;
            if (StoryPoint(pd, out var x, out var y)) WalkTo(new Vector2(x, y), () => { Adv.HeroX = x; Adv.HeroY = y; });
        }

        /// <summary>Left click on a thing that lies on the walkable ground (the landing stones, footprints, the yard's corner): you
        /// look at it and walk to where you clicked, so the ground always walks (N8, Dec 2).</summary>
        void WalkOnGround(PointerEventData pd, HotInfo h)
        {
            if (h.Exit != null || walking || Adv.Busy || Adv.Box != null || leaving) return;
            if (!StoryPoint(pd, out var x, out var y, false)) return;
            var b = Adv.Scene.Bounds; if (y < b[1] || y > b[3]) return;   // up in the picture: just a look
            WalkTo(new Vector2(Mathf.Clamp(x, b[0], b[2]), y), () => { Adv.HeroX = Mathf.Clamp(x, b[0], b[2]); Adv.HeroY = y; Face(h); });
        }

        /// <summary>Where a click lands in story coordinates (clamped to where you can walk unless <paramref name="clamp"/> is off).</summary>
        bool StoryPoint(PointerEventData pd, out float x, out float y, bool clamp = true)
        {
            x = y = 0;
            var screen = pd != null ? pd.position : Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero;
            var cam = pd != null && pd.pressEventCamera != null ? pd.pressEventCamera : canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(art, screen, cam, out var p)) return false;
            var b = Adv.Scene.Bounds;   // the art layer's own units are the stage's: story coordinates times K, from its top-left
            x = (p.x + art.rect.width * art.pivot.x) / K; y = (-p.y + art.rect.height * (1 - art.pivot.y)) / K;
            if (clamp) { x = Mathf.Clamp(x, b[0], b[2]); y = Mathf.Clamp(y, b[1], b[3]); }
            return true;
        }

        /// <summary>Left and right clicks on a thing (a Button only hears the left one).</summary>
        static void OnClicks(GameObject go, Action<PointerEventData> left, Action<PointerEventData> right)
        {
            var tr = go.GetComponent<EventTrigger>() ?? go.AddComponent<EventTrigger>();
            var e = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            e.callback.AddListener(d => { var pd = d as PointerEventData; if (pd != null && pd.button == PointerEventData.InputButton.Right) right(pd); else if (pd == null || pd.button == PointerEventData.InputButton.Left) left(pd); });
            tr.triggers.Add(e);
        }

        /// <summary>Left click: look at it. An arrow (an exit) walks you on instead.</summary>
        public void LeftClickSpot(HotInfo h)
        {
            lastInput = Time.unscaledTime;
            if (walking || Adv.Busy || Adv.Box != null || leaving) return;
            if (h.Exit != null) { WalkTo(new Vector2(h.Stand[0], h.Stand[1]), () => { Adv.Act("Walk", h.Id); Refresh(); }); return; }
            faceRight = h.CenterX >= heroPos.x; Adv.Act("Look", h.Id); Refresh();
        }

        /// <summary>Right click: walk over and do the one thing it's for (use it, talk, take it; an arrow walks on).</summary>
        public void RightClickSpot(HotInfo h)
        {
            lastInput = Time.unscaledTime;
            if (walking || Adv.Busy || Adv.Box != null || leaving) return;
            WalkTo(StandFor(h), () => { Face(h); Adv.Activate(h.Id); Refresh(); });
        }

        public void Answer(int i) { lastInput = Time.unscaledTime; Adv.Answer(i); Refresh(); }
        public void SetVerb(string v) { Verb = v; PaintVerbs(); }
        public bool PackOpen => packWin != null;
        public void TogglePack() => OpenPack();
        /// <summary>Back from the shed fight without the battle scene (screenshots and tests).</summary>
        public void BackFromFight(bool won, int[] plots = null, int? fear = null) { StopAllCoroutines(); leaving = false; Adv.BattleClosed(won, plots, fear); heroPos = new Vector2(Adv.HeroX, Adv.HeroY); Refresh(); }
        public bool Leaving => leaving;

        /// <summary>Where you stand to use a spot (N8, Dec 2: more room between you and people and things). People get about two
        /// body widths; a small thing you would stand on top of (the well, the scarecrow) has you step to its side. Only the drawing
        /// moves: the story still puts you on its own stand point.</summary>
        Vector2 StandFor(HotInfo h)
        {
            var p = new Vector2(h.Stand[0], h.Stand[1]);
            if (h.Exit != null || h.Rect == null) return p;
            var b = Adv.Scene.Bounds;
            float x0 = h.Rect[0], x1 = h.Rect[0] + h.Rect[2], y1 = h.Rect[1] + h.Rect[3], cx = h.CenterX;
            bool person = PersonIds.Contains(h.Id);
            var others = Adv.Visible.Where(o => o.Id != h.Id && PersonIds.Contains(o.Id) && o.Rect != null).Select(o => o.CenterX).ToList();
            bool Clear(float x) => x >= b[0] + 20 && x <= b[2] - 20 && others.All(o => Mathf.Abs(o - x) >= PersonRoom);
            float left, right;
            if (person) { left = cx - PersonRoom; right = cx + PersonRoom; }
            else if (h.Rect[2] <= 160 && p.x > x0 - 10 && p.x < x1 + 10 && p.y < y1 + 60) { left = x0 - ThingRoom; right = x1 + ThingRoom; }
            else return p;
            bool fromLeft = heroPos.x < cx;   // the side you come from, unless it is blocked
            float first = fromLeft ? left : right, second = fromLeft ? right : left;
            return new Vector2(Clear(first) ? first : Clear(second) ? second : p.x, p.y);
        }
        static readonly HashSet<string> PersonIds = new HashSet<string> { "cecil", "kcecil", "cloaks", "trey" };
        const float PersonRoom = 100, ThingRoom = 45;
        void Face(HotInfo h) { faceRight = h.CenterX >= heroPos.x; PlaceHero(); }

        void WalkTo(Vector2 p, Action arrive)
        {
            walkTarget = p; onArrive = arrive; walking = true;
            if (Mathf.Abs(p.x - heroPos.x) > 1) faceRight = p.x > heroPos.x;
        }

        /// <summary>Finish any walk at once (tests and screenshots).</summary>
        public void Arrive() { if (!walking) return; heroPos = walkTarget; walking = false; var a = onArrive; onArrive = null; a?.Invoke(); PlaceHero(); }

        void Update()
        {
            if (Adv == null) return;
            FitToScreen();
            var kb0 = Keyboard.current;   // I opens and closes the Pack, Esc closes it
            if (kb0 != null && (kb0.iKey.wasPressedThisFrame || (packWin != null && kb0.escapeKey.wasPressedThisFrame))) OpenPack();
            if (walking)
            {
                var d = walkTarget - heroPos; float step = 260 * Time.deltaTime;
                if (d.magnitude <= step) Arrive(); else { heroPos += d.normalized * step; PlaceHero(); }
            }
            var kb = Keyboard.current;
            if (kb != null && Adv.Box != null)
                for (int i = 0; i < Adv.Box.Options.Count && i < 9; i++) if (kb[(Key)((int)Key.Digit1 + i)].wasPressedThisFrame) { Answer(i); break; }
            if (bubble.gameObject.activeSelf && Time.unscaledTime > bubbleUntil) bubble.gameObject.SetActive(false);
            if (toastPanel.gameObject.activeSelf && Time.unscaledTime > toastUntil) toastPanel.gameObject.SetActive(false);
            if (!toastPanel.gameObject.activeSelf && toastQueue.Count > 0)
            {
                var (t, s) = toastQueue.Dequeue(); toastTitle.text = t; toastText.text = DialogBox.ToRich(s);
                toastPanel.gameObject.SetActive(true); toastUntil = Time.unscaledTime + 3f;
            }
            // idle thoughts: after 12 quiet seconds, at most every 16
            bool quiet = !walking && !Adv.Busy && Adv.Box == null && packWin == null && !leaving;
            if (quiet && Time.unscaledTime - lastInput > 12 && Time.unscaledTime - lastThought > 16) { lastThought = Time.unscaledTime; Adv.IdleThought(dice); Refresh(); }
        }

        // ================================================================ leaving
        IEnumerator GoBattle()
        {
            leaving = true;
            yield return new WaitForSeconds(.9f);
            SparringBattle.Lead = new SparringBattle.TeamPick(save.lifeform, save.role, save.focus ?? "", save.skin) { pick1 = save.ability };
            SparringBattle.Farluck = true; SparringBattle.FarluckKind = Adv.FightKind; SparringBattle.FarluckName = null; SparringBattle.LastPlots = null; SparringBattle.LastFear = null;
            SparringBattle.FarluckLevel = Adv.FightLevel; SparringBattle.FarluckFear = Adv.FightFear; SparringBattle.FarluckCurse = Adv.FightCurse; SparringBattle.FarluckFeature = save.feature;
            SparringBattle.ReturnScene = SceneName; SparringBattle.LastWinner = null;
            if (Application.isPlaying) SceneManager.LoadScene("Sparring3v3_Prototype");
        }

        /// <summary>Every section you finish is saved (N8, Dec 2): when the story flags change, what the trip would bring home goes
        /// into the save, so closing the game partway loses nothing (the castle brings it home on its next start).</summary>
        void SaveSection()
        {
            var a = Adv; if (a.Result != null || a.BattleWaiting || save == null) return;
            var sig = string.Join(",", a.Flags.OrderBy(f => f));
            if (sig == savedFlags) return;
            savedFlags = sig; save.farluckTrip = FarluckTripSave.From(a.Snapshot()); save.Save();
        }
        string savedFlags;

        IEnumerator GoHome()
        {
            leaving = true;
            if (save != null) { save.farluckTrip = null; save.Save(); }   // the trip ends properly: the castle takes the result
            yield return new WaitForSeconds(.6f);
            Finished = Adv.Result; Trip = null; StartAtHearth = false;
            if (Application.isPlaying) SceneManager.LoadScene("CastleComet");
        }
    }
}
