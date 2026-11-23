using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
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
        RawImage paint, dark; Image hero; Text chapter, where, fearText, narr, bubbleText, toastTitle, toastText, label;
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
            if (farluckJson == null) throw new InvalidOperationException("FarluckView needs Data/Farluck/farluck.json");
            Data = FarluckData.FromJson(farluckJson.text);
            save = GameSave.Load();
            dice = new Mulberry32Dice(diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1);
            if (Trip == null) Trip = new FarluckAdventure(Data, save.style, Math.Max(0, save.castle.returnShards), StartAtHearth, save.lifeform, save.role,
                save.castle.farluckFlags.Select(c => new KeyValuePair<string, int>(c.k, c.n)), save.castle.farluckKept.Select(c => new KeyValuePair<string, int>(c.k, c.n)), dice, null, save.feature);
            Finished = null; leaving = false;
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
        void BuildUi()
        {
            if (canvas != null) Ui.Kill(canvas.gameObject);
            canvas = Ui.MakeCanvas("Farluck Farm", Camera.main, 100);
            // the screen is laid out on a 1536 x 864 page; Expand scales it to fit inside any window, centered, so a short wide
            // window (or a tall narrow one) shows all of it with dark space around instead of cutting off the bar
            canvas.GetComponent<CanvasScaler>().screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
            var back = Ui.Box(canvas.transform, "Back", Dark); Ui.Stretch(back);
            root = Ui.Box(canvas.transform, "Page"); Ui.Pin(root, new Vector2(.5f, .5f), Vector2.zero, new Vector2(1536, 864)); root.pivot = new Vector2(.5f, .5f);
            var frameColor = Ui.Hex(Data.RoleFrame.TryGetValue(save.role ?? "", out var fc) ? fc : "#a8821f");

            // the stage, framed in your Role's color
            float sw = W * K, sh = H * K, left = (1536 - sw) / 2, top = 18;
            var frame = Ui.Box(root, "Frame", frameColor); Ui.Pin(frame, new Vector2(0, 1), new Vector2(left - 6, -(top - 6)), new Vector2(sw + 12, sh + 12));
            stage = Ui.Box(root, "Stage", Color.black); Ui.Pin(stage, new Vector2(0, 1), new Vector2(left, -top), new Vector2(sw, sh));
            stage.gameObject.AddComponent<RectMask2D>();
            paint = Ui.Raw(stage, "Painting", null); Ui.Stretch(paint.rectTransform);
            var ground = paint.gameObject.AddComponent<Button>(); ground.transition = Selectable.Transition.None;
            ground.onClick.AddListener(() => ClickGround());
            spots = Ui.Box(stage, "Spots"); Ui.Stretch(spots);
            // the caves' dark: a big black sheet with a soft hole that follows your Keeper (unlit chambers)
            dark = Ui.Raw(stage, "Dark", DarkTexture()); dark.raycastTarget = false; dark.rectTransform.anchorMin = dark.rectTransform.anchorMax = new Vector2(0, 1);
            dark.rectTransform.pivot = new Vector2(.5f, .5f); dark.rectTransform.sizeDelta = new Vector2(2 * W * K, 2 * W * K); dark.gameObject.SetActive(false);
            hero = new GameObject("Hero", typeof(RectTransform), typeof(Image)).GetComponent<Image>(); hero.transform.SetParent(stage, false); hero.raycastTarget = false;
            hero.sprite = KeeperArt.Get(save.lifeform, save.role, save.skin); hero.preserveAspect = true;

            var plate = Ui.VBox(stage, 0, new RectOffset(12, 14, 6, 8)); plate.gameObject.AddComponent<Image>().color = new Color(.09f, .07f, .05f, .78f);
            Ui.Pin(plate, new Vector2(0, 1), new Vector2(14, -14), new Vector2(330, 54)); Ui.Fit(plate, true, false);
            chapter = Ui.Label(plate, "Chapter 1 · Farluck Farm", 17, Comet, FontStyle.Bold);
            where = Ui.Label(plate, "", 14, Ink);
            fearText = Ui.Label(plate, "", 14, Ui.Hex("#ffb08a")); fearText.gameObject.SetActive(false);

            label = Ui.Label(stage, "", 16, Ink, FontStyle.Bold, TextAnchor.MiddleCenter); label.raycastTarget = false;
            var lo = label.gameObject.AddComponent<Outline>(); lo.effectColor = Color.black; lo.effectDistance = new Vector2(1.5f, -1.5f);
            Ui.Pin(label.rectTransform, new Vector2(0, 1), Vector2.zero, new Vector2(600, 24)); label.enabled = false;

            bubble = Ui.VBox(stage, 0, new RectOffset(16, 16, 10, 11), TextAnchor.MiddleCenter); Look.Parch(bubble); bubble.pivot = new Vector2(.5f, 0); bubble.anchorMin = bubble.anchorMax = new Vector2(0, 1);
            bubbleText = Ui.Label(bubble, "", 16, ParchInk, FontStyle.Normal, TextAnchor.MiddleCenter); Ui.Size(bubbleText, 380);
            Ui.Fit(bubble); bubble.gameObject.SetActive(false);

            // under the stage: the narration line, the verbs, the slots, the Pack
            float y = top + sh + 12;
            narr = Ui.Label(root, "", 16, Ink); Ui.Pin(narr.rectTransform, new Vector2(0, 1), new Vector2(left, -y), new Vector2(sw, 46));
            var bar = Ui.HBox(root, 8, new RectOffset(0, 0, 0, 0)); Ui.Pin(bar, new Vector2(0, 1), new Vector2(left, -(y + 50)), new Vector2(sw, 56));
            foreach (var v in Data.Verbs)
            {
                var vv = v;
                var (box, content, b) = Ui.Button(bar, v, Ui.Hex("#2a2118"), Line, () => { Verb = vv; lastInput = Time.unscaledTime; PaintVerbs(); }, new RectOffset(18, 18, 10, 10));
                Look.Pill(box); Ui.Label(content, v, 18, Ink, FontStyle.Bold); verbButtons.Add((b, v));
                var tr = box.GetComponent<UnityEngine.EventSystems.EventTrigger>(); var ex = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = UnityEngine.EventSystems.EventTriggerType.PointerExit };
                ex.callback.AddListener(_ => PaintVerbs()); tr.triggers.Add(ex);   // the chosen verb stays gold after a hover
            }
            slots = Ui.HBox(bar, 6, new RectOffset(18, 0, 0, 0));
            var (pbox, pcontent, _) = Ui.Button(bar, "Pack", Ui.Hex("#5a3e26"), Comet, OpenPack, new RectOffset(18, 18, 10, 10));
            Look.Pill(pbox, true); Ui.Label(pcontent, "Pack and Journal", 16, Look.PillInk(true), FontStyle.Bold);
            PaintVerbs();

            // the dialog box sits low in the stage
            boxPanel = Ui.HBox(stage, 14, new RectOffset(20, 20, 16, 16), TextAnchor.UpperLeft); Look.Parch(boxPanel); boxPanel.anchorMin = new Vector2(0, 0); boxPanel.anchorMax = new Vector2(1, 0); boxPanel.pivot = new Vector2(.5f, 0);
            boxPanel.offsetMin = new Vector2(30, 18); boxPanel.offsetMax = new Vector2(-30, 18 + 160);
            var fit = boxPanel.gameObject.AddComponent<ContentSizeFitter>(); fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;   // as tall as its words
            boxPanel.gameObject.SetActive(false);

            toastPanel = Ui.VBox(root, 2, new RectOffset(16, 16, 11, 13)); Look.Frame(toastPanel, null, .95f); Ui.Pin(toastPanel, new Vector2(1, 1), new Vector2(-24, -30), new Vector2(380, 80)); toastPanel.pivot = new Vector2(1, 1);
            toastTitle = Ui.Label(toastPanel, "", 17, Comet, FontStyle.Bold); toastText = Ui.Label(toastPanel, "", 14, Ink); Ui.Fit(toastPanel, false, true);
            toastPanel.gameObject.SetActive(false);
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
            PlaceHero();
        }

        IEnumerator Later(List<(string, string)> list) { foreach (var t in list) { yield return new WaitForSeconds(3.2f); toastQueue.Enqueue(t); } }

        /// <summary>The flags each newer scene's drawing changes with (matches the art list in tools/make_farluck_data.mjs).</summary>
        public static readonly Dictionary<string, string[]> PaintFlags = new Dictionary<string, string[]>
        {
            ["orchard"] = new[] { "bucketA", "maple" }, ["spring"] = new[] { "bucketB", "rotfang" }, ["kitchen"] = new[] { "souped", "dusk" },
            ["garden"] = new[] { "garden" }, ["creek"] = new[] { "thread2", "rotfang" },
            ["cave-nest"] = new[] { "nestWon" }, ["cave-rockfall"] = new[] { "rockMoved" }, ["cave-sigil"] = new[] { "sigilOut" }, ["cave-hollow"] = new[] { "trey" }, ["cave-seal"] = new[] { "cloaksWon" },
        };

        public string PaintingName()
        {
            var a = Adv; var id = a.Scene.Id;
            if (id == "clearing") return "farluck-clearing" + (a.Flags.Contains("thread") ? "-taken" : "");
            if (id == "yard") return "farluck-yard" + (a.Flags.Contains("cleared") ? "-cleared" : "");
            // the newer scenes: farluck-<scene> plus each drawn flag that's set (tools/make_farluck_data.mjs bakes every mix)
            return "farluck-" + id + string.Concat(PaintFlags.TryGetValue(id, out var fl) ? fl.Where(a.Flags.Contains).Select(f => "-" + f) : Enumerable.Empty<string>());
        }

        void DrawScene()
        {
            var a = Adv;
            if (drawnScene == null || !drawnScene.StartsWith(a.Scene.Id + "|")) heroPos = new Vector2(a.HeroX, a.HeroY);
            drawnScene = a.Scene.Id + "|" + string.Join(",", a.Flags.OrderBy(f => f));
            paint.texture = Resources.Load<Texture2D>("Farluck/" + PaintingName());
            if (paint.texture == null) Debug.LogWarning("No Farluck painting " + PaintingName() + ". Rebake with tools/make_farluck_data.mjs.");
            where.text = a.Scene.Name;
            chapter.text = a.CaveId != null || a.Scene.Id == "cavemouth" ? "Mission 2 · The Creek Caves" : "Chapter 1 · Farluck Farm";
            Ui.Clear(spots);
            foreach (var h in a.Visible)
            {
                var hh = h;
                var spot = Ui.Box(spots, "Spot " + h.Id, new Color(1, 1, 1, 0)); Ui.Pin(spot, new Vector2(0, 1), ToStage(h.Rect[0], h.Rect[1]), new Vector2(h.Rect[2] * K, h.Rect[3] * K));
                var b = spot.gameObject.AddComponent<Button>(); b.transition = Selectable.Transition.None; b.onClick.AddListener(() => ClickSpot(hh));
                var tr = spot.gameObject.AddComponent<EventTrigger>();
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
            label.text = (Verb == "Walk" ? "" : Verb + " ") + h.Name; label.enabled = true;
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
            hero.rectTransform.localScale = new Vector3(faceRight ? 1 : -1, 1, 1);
            if (bubble.gameObject.activeSelf)
                bubble.anchoredPosition = ToStage(Mathf.Clamp(heroPos.x, 200, 760), Mathf.Max(150, heroPos.y - 118 * sc)) + new Vector2(0, 8);
        }

        void Speak(string html)
        {
            var rich = DialogBox.ToRich(html ?? "");
            narr.text = rich; bubbleText.text = rich;
            bubble.gameObject.SetActive(true);
            bubbleUntil = Time.unscaledTime + Mathf.Max(3.5f, System.Text.RegularExpressions.Regex.Replace(html ?? "", "<[^>]*>", "").Length * .055f);
            PlaceHero();
        }

        void DrawBox()
        {
            var b = Adv.Box;
            boxPanel.gameObject.SetActive(b != null);
            Ui.Clear(boxPanel);
            if (b == null) return;
            bubble.gameObject.SetActive(false);
            var face = Ui.Raw(boxPanel, "Face", Resources.Load<Texture2D>(b.Who == "Cecil" ? "Farluck/face-cecil" : "Farluck/face-narrator")); Ui.Size(face, 110, 110);
            Ui.Outline(face.rectTransform, 2, Look.DeepGold);
            var col = Ui.VBox(boxPanel, 6, new RectOffset(0, 0, 0, 0)); Ui.Size(col, 1000);
            if (b.Who != "Narrator") Ui.Label(col, b.Who, 18, Ui.Hex("#7a2a1a"), FontStyle.Bold);
            Ui.Label(col, DialogBox.ToRich(b.Text), 18, ParchInk);
            for (int i = 0; i < b.Options.Count; i++)
            {
                int k = i; var o = b.Options[i];
                var (box, content, _) = Ui.Button(col, "Answer " + (i + 1), Ui.Hex("#e6d3a8"), Line, () => Answer(k), new RectOffset(14, 14, 7, 8));
                Look.Pill(box);
                Ui.Label(content, $"<color=#c99a3c><b>{i + 1}</b></color>  {DialogBox.ToRich(o.Text).Replace("#5a4630", "#d6c3a0")}" + (o.Style != "" ? $"   <color=#f0c25e><i>{o.Style}</i></color>" : ""), 16, Look.Cream).horizontalOverflow = HorizontalWrapMode.Wrap;
            }
        }

        void DrawSlots()
        {
            Ui.Clear(slots);
            void Slot(string text, Action click, bool on = true, string icon = null)
            {
                var (box, content, b) = Ui.Button(slots, text, on ? Ui.Hex("#241b14") : Ui.Hex("#1a1410"), Line, click ?? (() => { }), new RectOffset(12, 12, 6, 6));
                Look.Pill(box); if (!on) box.GetComponent<Image>().color = Ui.Hex("#1a1410", .7f);
                if (icon != null) ItemArt.Icon(content, icon, 22);
                Ui.Label(content, text, 14, on ? Ink : Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            Slot((save.Armed ? "" : "⚔ ") + (save.Armed ? WeaponName(save.weapon) : (Data.RoleWeapon.TryGetValue(save.role ?? "", out var w) ? w : "Weapon")), null, true, save.weapon);
            for (int i = 0; i < 2; i++) { var r = save.castle.ready.Count > i ? save.castle.ready[i] : null; Slot(r != null && !r.Empty ? $"{r.name} x{r.n}" : "Item " + (i + 1), null, r != null && !r.Empty, r != null && !r.Empty ? r.name : null); }
            int shards = Adv.PackCount(FarluckAdventure.Shard);
            Slot(shards > 0 ? $"Return Shard x{shards}" : "Return Shard", () => { lastInput = Time.unscaledTime; if (walking) return; Adv.UseShard(); Refresh(); }, shards > 0, "shard");
            if (Adv.PackCount(FarluckAdventure.Charm) > 0) Slot("Cecil's Charm", () => { lastInput = Time.unscaledTime; if (walking) return; Adv.UseCharm(); Refresh(); }, true, "charm");
        }

        static string WeaponName(string id) => id.Length > 0 ? char.ToUpper(id[0]) + id.Substring(1) : id;

        void OpenPack()
        {
            lastInput = Time.unscaledTime;
            if (packWin != null) { Ui.Kill(packWin.gameObject); packWin = null; return; }
            packWin = Ui.VBox(root, 8, new RectOffset(24, 24, 18, 20)); Look.Frame(packWin); Ui.Pin(packWin, new Vector2(.5f, .5f), Vector2.zero, new Vector2(760, 420)); packWin.pivot = new Vector2(.5f, .5f);
            Ui.Label(packWin, "Pack", 22, Comet, FontStyle.Bold);
            var grid = Ui.HBox(packWin, 8, new RectOffset(0, 0, 0, 0));
            var items = Adv.Pack.Where(kv => kv.Key != FarluckAdventure.Shard).ToList();
            for (int i = 0; i < 8; i++)
            {
                var cell = Ui.VBox(grid, 2, new RectOffset(6, 6, 6, 6), TextAnchor.MiddleCenter); var ci = cell.gameObject.AddComponent<Image>(); ci.color = Look.Stone; ci.sprite = Ui.Rounded; ci.type = Image.Type.Sliced; Look.Edge(cell, Look.PillEdge); Ui.Size(cell, 82, 82);
                if (i < items.Count) { ItemArt.Icon(cell, items[i].Key, 36); Ui.Label(cell, items[i].Key, 11, Ink, FontStyle.Normal, TextAnchor.MiddleCenter); if (items[i].Value > 1) Ui.Label(cell, "x" + items[i].Value, 13, Comet, FontStyle.Bold, TextAnchor.MiddleCenter); }
            }
            var seen = FarluckAdventure.Cave.Where(kv => Adv.Flags.Contains("c_" + kv.Key)).ToList();
            if (seen.Count > 0)
            {   // the cave map: chambers you've seen, and the ways you haven't tried yet
                var unseen = seen.SelectMany(kv => kv.Value.Exits.Values).Where(x => x != "out" && !Adv.Flags.Contains("c_" + x)).Distinct().Count();
                Ui.Label(packWin, "Cave map: " + string.Join(", ", seen.Select(kv => kv.Value.Name).Distinct()) + (unseen > 0 ? $" (and {unseen} way{(unseen > 1 ? "s" : "")} you haven't tried)" : ""), 14, Ink);
            }
            Ui.Label(packWin, "Journal", 20, Comet, FontStyle.Bold);
            if (Adv.Journal.Count == 0) Ui.Label(packWin, "Nothing yet.", 15, Soft);
            foreach (var j in Adv.Journal) Ui.Label(packWin, "• " + j, 15, Ink);
            var (cb, cc, _) = Ui.Button(packWin, "Close", Ui.Hex("#5a3e26"), Comet, OpenPack, new RectOffset(16, 16, 7, 8)); Look.Pill(cb); Ui.Label(cc, "Close", 15, Ink, FontStyle.Bold);
        }

        // ================================================================ input
        public void ClickSpot(HotInfo h)
        {
            lastInput = Time.unscaledTime;
            if (walking || Adv.Busy || Adv.Box != null || leaving) return;
            var v = Verb;
            if (v == "Look") { faceRight = h.CenterX >= heroPos.x; Adv.Act("Look", h.Id); Refresh(); return; }
            WalkTo(new Vector2(h.Stand[0], h.Stand[1]), () => { Adv.Act(v, h.Id); Refresh(); });
        }

        void ClickGround()
        {
            lastInput = Time.unscaledTime;
            if (Adv.Busy || Adv.Box != null || leaving) return;
            var cam = canvas.worldCamera;
            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(stage, Pointer.current != null ? Pointer.current.position.ReadValue() : Vector2.zero, cam, out var p)) return;
            var b = Adv.Scene.Bounds;
            float x = Mathf.Clamp((p.x + stage.rect.width * stage.pivot.x) / K, b[0], b[2]), y = Mathf.Clamp((-p.y + stage.rect.height * (1 - stage.pivot.y)) / K, b[1], b[3]);
            WalkTo(new Vector2(x, y), () => { Adv.HeroX = x; Adv.HeroY = y; });
        }

        public void Answer(int i) { lastInput = Time.unscaledTime; Adv.Answer(i); Refresh(); }
        public void SetVerb(string v) { Verb = v; PaintVerbs(); }
        public bool PackOpen => packWin != null;
        public void TogglePack() => OpenPack();
        /// <summary>Back from the shed fight without the battle scene (screenshots and tests).</summary>
        public void BackFromFight(bool won, int[] plots = null, int? fear = null) { StopAllCoroutines(); leaving = false; Adv.BattleClosed(won, plots, fear); heroPos = new Vector2(Adv.HeroX, Adv.HeroY); Refresh(); }
        public bool Leaving => leaving;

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

        IEnumerator GoHome()
        {
            leaving = true;
            yield return new WaitForSeconds(.6f);
            Finished = Adv.Result; Trip = null; StartAtHearth = false;
            if (Application.isPlaying) SceneManager.LoadScene("CastleComet");
        }
    }
}
