using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Castle;
using LightKeeper.Core.Data;
using LightKeeper.Core.Dialog;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Farluck;
using LightKeeper.Core.Hero;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Dialog;
using LightKeeper.Game.Farluck;
using LightKeeper.Game.Story;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightKeeper.Game.Castle
{
    /// <summary>
    /// Castle Comet, after castle-comet.html's hub: walk the main hall and go in through its doors; the Courtyard with
    /// the Teleportation Station; the Barracks (bed, chest, plans table, long mirror, loadout); the Scrap Yard, Farm and
    /// Kitchen with their minigames; building rooms when you have the makings, then choosing sections for the open plots.
    /// The side panel shows what to do next, your rooms, the satchel and the Journal. The rules are Core/Castle
    /// (checked against the prototype by CastleParityTests); the paintings are baked by tools/make_scene_art.mjs.
    /// </summary>
    public sealed partial class CastleHub : MonoBehaviour
    {
        public TextAsset castleJson, dialogJson, storyJson;
        [Tooltip("0 = new dice each time. Any other number replays the same rolls.")]
        public int diceSeed;

        /// <summary>Where to go on arrival, a talk exit like "room:scrap" or "trip" (set by the opening before it loads this scene).</summary>
        public static string Pending;
        const string SceneName = "CastleComet";

        public CastleData Data { get; private set; }
        public StoryData Story { get; private set; }
        public DialogData Talk { get; private set; }
        public GameSave Save { get; private set; }
        public CastleRules Rules { get; private set; }
        public CastleState S => Save.castle;
        public DialogBox Box { get; private set; }
        public IDice Dice { get; private set; }
        /// <summary>The screen showing: hall, room, build, choose, yard, loadout, rack, trip, dig, farm, kitchen.</summary>
        public string Screen { get; private set; }
        public string RoomId { get; private set; }

        public static readonly Color Void = Ui.Hex("#0c0f1f"), Hall = Ui.Hex("#171c35"), Stone = Ui.Hex("#262c4d"), Line = Ui.Hex("#3b4370"), Ink = Ui.Hex("#ede7d6"),
            Soft = Ui.Hex("#a8a6bd"), Comet = Ui.Hex("#f0c04f"), Ember = Ui.Hex("#e2714b"), Frost = Ui.Hex("#82cbd9"), Leaf = Ui.Hex("#8fc274"), Edge = Ui.Hex("#8a6a3a");

        Canvas canvas;
        RectTransform root, main, side, topInfo, plotNote;
        ScrollRect mainScroll, sideScroll;
        Dictionary<string, object> hots;
        List<string> iconNames;
        Texture2D iconAtlas, aura;
        readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        readonly HashSet<string> openGroups = new HashSet<string> { "Building" };
        string extra = "";   // the Barracks: "chest" or "table" shown under the room

        // ================================================================ setup
        void Start() => Setup();

        public void Setup()
        {
            Data = CastleData.FromJson(Load(ref castleJson, "Assets/_Project/Data/Castle/castle.json").text);
            Talk = DialogData.FromJson(Load(ref dialogJson, "Assets/_Project/Data/Dialog/castle-comet.json").text);
            Story = StoryData.FromJson(Load(ref storyJson, "Assets/_Project/Data/Story/story.json").text);
            Save = GameSave.Load();
            if (Save.castle == null || !Save.castle.started) Save.castle = CastleState.New(Data);
            Rules = new CastleRules(Data, S);
            int seed = diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1;
            Dice = new Mulberry32Dice(seed);
            var hotText = Resources.Load<TextAsset>("Scenes/hotspots");
            hots = hotText != null ? (Dictionary<string, object>)Json.Parse(hotText.text) : new Dictionary<string, object>();
            iconNames = hots.TryGetValue("icons", out var ic) ? ((List<object>)ic).Cast<string>().ToList() : new List<string>();
            iconAtlas = Resources.Load<Texture2D>("Scenes/icons");
            aura = Ui.SoftGlow(new Color(1, .9f, .62f, .32f));   // a soft warm oval on hover (the old one was bright and showed its square corners)
            BuildCanvas(seed);
            var go = Pending; Pending = null;
            if (SparringBattle.ReturnScene == SceneName) { BackFromBattle(); return; }
            if (FarluckView.Finished != null) { var r = FarluckView.Finished; FarluckView.Finished = null; BackFromFarluck(r); return; }
            ShowHall();
            if (!string.IsNullOrEmpty(go) && go != "close") Route(go);
        }

        static TextAsset Load(ref TextAsset field, string path)
        {
#if UNITY_EDITOR
            if (field == null) field = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path);
#endif
            if (field == null) throw new InvalidOperationException("CastleHub needs " + path);
            return field;
        }

        void BuildCanvas(int seed)
        {
            if (canvas != null) Ui.Kill(canvas.gameObject);
            canvas = Ui.MakeCanvas("Castle Comet", Camera.main, 100);
            root = (RectTransform)canvas.transform;
            var back = Ui.Raw(root, "Night", Ui.Radial(Ui.Hex("#1d2346"), Void, .3f, .2f)); Ui.Stretch(back.rectTransform);

            // top bar
            var top = Ui.Box(root, "Top", new Color(Hall.r, Hall.g, Hall.b, .96f)); Ui.Pin(top, new Vector2(0, 1), Vector2.zero, Vector2.zero);
            top.anchorMax = new Vector2(1, 1); top.sizeDelta = new Vector2(0, 56); Ui.Outline(top, 1, Line);
            var bar = Ui.HBox(top, 14, new RectOffset(20, 20, 8, 8)); Ui.Stretch(bar);
            Ui.Label(bar, "Castle Comet", 26, Comet, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
            topInfo = Ui.HBox(bar, 12, new RectOffset(0, 0, 0, 0)); Ui.Size(topInfo, 760);
            var nav = Ui.HBox(bar, 8, new RectOffset(0, 0, 0, 0));
            Btn(nav, "Hall", () => { CloseTalk(); ShowHall(); }, false, true, 14);
            Btn(nav, "Courtyard", () => { CloseTalk(); ShowCourtyard(); }, false, true, 14);
            Btn(nav, "Barracks", () => { CloseTalk(); ShowRoom("barracks"); }, false, true, 14);

            // main column (left) and side panel (right)
            var mainHolder = Ui.Box(root, "Main"); mainHolder.anchorMin = new Vector2(0, 0); mainHolder.anchorMax = new Vector2(1, 1);
            mainHolder.offsetMin = new Vector2(16, 12); mainHolder.offsetMax = new Vector2(-480, -64);
            main = Ui.Scroll(mainHolder, "Scroll", new RectOffset(0, 8, 4, 16), 10, out mainScroll); Ui.Stretch((RectTransform)main.parent);
            var sideHolder = Ui.Box(root, "Side", new Color(Hall.r, Hall.g, Hall.b, .94f)); sideHolder.anchorMin = new Vector2(1, 0); sideHolder.anchorMax = new Vector2(1, 1);
            sideHolder.pivot = new Vector2(1, .5f); sideHolder.offsetMin = new Vector2(-464, 12); sideHolder.offsetMax = new Vector2(-12, -64);
            Ui.Outline(sideHolder, 1, Line);
            side = Ui.Scroll(sideHolder, "Scroll", new RectOffset(14, 14, 12, 14), 8, out sideScroll); Ui.Stretch((RectTransform)side.parent);

            Box = gameObject.GetComponent<DialogBox>() ?? gameObject.AddComponent<DialogBox>();
            var state = Save.DialogState(); if (S.farluckDone) state.Flags.Add("farluckDone"); if (S.caveDone) state.Flags.Add("caveDone");
            Box.Build(canvas, new DialogRunner(Talk, state, new Mulberry32Dice(seed ^ 0x5bd1e995), () => HeroBuild.Stats(Story, Save.Sheet()).C));
            Box.HeroSkin = () => Save.skin;
            Box.Exit += OnExit;
            Box.Closed += OnTalkClosed;
            Box.Runner.Checked += (who, d, charm, dc, ok) => { if (ok && who == "shnee") { S.AddM("stone", 2); Keep(); } };
        }

        void Keep() { Save.Take(Box.Runner.State); Save.Save(); RefreshTop(); }

        // ================================================================ talking
        public void OpenTalk(string who, string key = "start") { Keep(); Box.Open(who, key); }
        void CloseTalk() { if (Box.IsOpen) Box.Close(); }

        void OnTalkClosed() { Keep(); RefreshSide(); }

        void OnExit(string go) { Keep(); Route(go); }

        /// <summary>Where a talk sends you (the prototype's route()).</summary>
        public void Route(string go)
        {
            if (go == null || go == "close") return;
            if (go == "rest") { DoRest(); return; }
            if (go.StartsWith("room:")) { ShowRoom(go.Substring(5)); return; }
            if (go.StartsWith("play:")) { StartGame(go.Substring(5)); return; }
            if (go.StartsWith("talk:")) { var p = go.Split(':'); OpenTalk(p[1], p.Length > 2 ? p[2] : "start"); return; }
            switch (go)
            {
                case "yard": ShowCourtyard(); return;
                case "weapons": ShowRack(); return;
                case "learn": ShowTeach(); return;
                case "battle": Battle(); return;
                case "trip": if (S.farluckDone) ShowTrip(); else StartFarluck(false); return;
                case "avatar": Mirror(); return;
            }
            Box.ShowToast("That isn't in Unity yet: " + go);
        }

        public void DoRest()
        {
            int grown = Rules.Rest(out int wilted); Keep();
            Box.ShowToast(CastleRules.RestMessage(S.day, grown, wilted));
            if (Screen == "farm") ShowFarm(); else RefreshSide();
        }

        // ================================================================ layout helpers
        void Clear(string screen)
        {
            Screen = screen; hallView = null; Ui.Clear(main); mainScroll.verticalNormalizedPosition = 1;
            RefreshSide();
        }

        public Button Btn(Transform parent, string text, Action click, bool primary = false, bool on = true, int size = 15)
        {
            var (b, content, btn) = Ui.Button(parent, text, primary ? Comet : Stone, primary ? Comet : Line, click, new RectOffset(14, 14, 8, 9));
            var t = Ui.Label(content, text, size, primary ? Void : Ink, FontStyle.Bold, TextAnchor.MiddleCenter); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!on) { btn.interactable = false; foreach (var g in b.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= .45f; g.color = c; } }
            return btn;
        }

        /// <summary>A row that wraps, like the prototype's .btns.</summary>
        public RectTransform Row(Transform parent, float width = 1020, float spacing = 8)
        {
            var r = Ui.Box(parent, "Row"); var f = r.gameObject.AddComponent<FlowLayout>(); f.width = width; f.spacing = spacing;
            return r;
        }

        public Text Words(Transform parent, string text, int size = 16, Color? color = null, FontStyle style = FontStyle.Normal) =>
            Ui.Label(parent, text, size, color ?? Ink, style);
        public Text Eyebrow(Transform parent, string text) => Ui.Label(parent, text.ToUpperInvariant(), 12, Soft, FontStyle.Bold);
        public Text Heading(Transform parent, string text, int size = 28) => Ui.Label(parent, text, size, Comet, FontStyle.Bold);

        /// <summary>A painted room: the 800 x 300 scene drawn 1040 wide, with its people and clickable spots.</summary>
        RectTransform SceneBox(string key, out RectTransform layer)
        {
            var holder = Ui.Box(main, "Scene " + key); Ui.Size(holder, 1040, 390);
            var frame = Ui.Box(holder, "Frame", Ui.Hex("#17120e")); Ui.Pin(frame, new Vector2(0, 1), Vector2.zero, new Vector2(1040, 390));
            var paint = key == "farm" && S.Level("farm") >= 3 ? "farm-stream" : key; // the spring channel runs once it is dug
            var img = Ui.Raw(frame, "Painting", Resources.Load<Texture2D>("Scenes/room-" + paint)); Ui.Stretch(img.rectTransform);
            if (img.texture == null) Debug.LogWarning("No painted room " + key + ". Rebake with tools/make_scene_art.mjs.");
            Ui.Outline(frame, 2, Color.black); Ui.Outline(frame, 2, Edge, -2);
            layer = Ui.Box(frame, "Layer"); Ui.Pin(layer, new Vector2(0, 1), Vector2.zero, new Vector2(800, 300)); layer.localScale = new Vector3(1.3f, 1.3f, 1);
            return holder;
        }

        /// <summary>Stands a baked figure in a scene: feet at (x, y) in scene units, at the prototype's charAt scale s.</summary>
        public static Image Figure(RectTransform parent, Sprite s, float x, float y, float k, bool faceLeft = false)
        {
            var img = new GameObject("Figure", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); img.sprite = s; img.raycastTarget = false; img.preserveAspect = true;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(.5f, 8f / 136f);
            r.sizeDelta = new Vector2(110 * k, 136 * k); r.anchoredPosition = new Vector2(x, -y);
            if (faceLeft) r.localScale = new Vector3(-1, 1, 1);
            return img;
        }

        /// <summary>A head-and-shoulders portrait cropped the prototype's way, with that person's own Lifeform.</summary>
        public void Face(RectTransform box, string who, float px)
        {
            var lf = who == "you" ? Save.lifeform : Talk.Cast.TryGetValue(who, out var c) ? c.Lifeform : "Sapien";
            var hue = Talk.People.TryGetValue(who, out var p) && !string.IsNullOrEmpty(p.Hue) ? p.Hue : "#4a3c2b";
            DialogPortraits.Head(box, Folk(who), lf, hue, px);
        }

        Sprite Hero => KeeperArt.Get(Save.lifeform, Save.role, Save.skin);
        Sprite Folk(string who) => who == "you" ? Hero : KeeperArt.Cast(who);

        /// <summary>A clickable spot over a scene: glows softly on hover, like the prototype's aura.</summary>
        void Hotspot(RectTransform layer, string label, float x, float y, float w, float h, Action click)
        {
            var spot = Ui.Box(layer, "Hot " + label); Ui.Pin(spot, new Vector2(0, 1), new Vector2(x - 18, -(y - 14)), new Vector2(w + 36, h + 28));
            spot.pivot = new Vector2(0, 1); spot.anchoredPosition = new Vector2(x - 18, -(y - 14));
            var glow = Ui.Raw(spot, "Aura", aura); Ui.Stretch(glow.rectTransform); glow.raycastTarget = true; glow.color = new Color(1, 1, 1, 0);
            var btn = spot.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = glow; btn.onClick.AddListener(() => click());
            var tr = spot.gameObject.AddComponent<EventTrigger>();
            void On(EventTriggerType t, float a) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => glow.color = new Color(1, 1, 1, a)); tr.triggers.Add(e); }
            On(EventTriggerType.PointerEnter, 1); On(EventTriggerType.PointerExit, 0);
        }

        List<Dictionary<string, object>> HotList(string group, string room) =>
            hots.TryGetValue(group, out var g) && ((Dictionary<string, object>)g).TryGetValue(room, out var l) ? ((List<object>)l).Cast<Dictionary<string, object>>().ToList() : new List<Dictionary<string, object>>();
        static float F(Dictionary<string, object> o, string k) => (float)(double)o[k];

        /// <summary>Draws a room's people and wires its clickable spots to the actions by name (the prototype's data-btn).</summary>
        void SceneSpots(RectTransform layer, string room, Dictionary<string, Action> act)
        {
            foreach (var h in HotList("rooms", room))
                if (act.TryGetValue((string)h["btn"], out var a)) Hotspot(layer, (string)h["label"], F(h, "x"), F(h, "y"), F(h, "w"), F(h, "h"), a);
            foreach (var f in HotList("figures", room))
            {
                var who = (string)f["who"]; float x = F(f, "x"), y = F(f, "y"), s = F(f, "s");
                Figure(layer, Folk(who), x, y, s, (bool)f["flip"]);
                if (act.TryGetValue((string)f["btn"], out var a)) Hotspot(layer, (string)f["label"], x - 34 * s, y - 120 * s, 68 * s, 124 * s, a);
            }
        }

        public Sprite Icon(string key)
        {
            if (icons.TryGetValue(key, out var s)) return s;
            int i = iconNames.IndexOf(Data.ItemName(key));
            if (i < 0 || iconAtlas == null) return icons[key] = null;
            int cols = 8, cell = iconAtlas.width / cols;
            s = Sprite.Create(iconAtlas, new Rect(i % cols * cell, iconAtlas.height - (i / cols + 1) * cell, cell, cell), new Vector2(.5f, .5f), 100);
            return icons[key] = s;
        }

        public Image IconImage(Transform parent, string key, float px)
        {
            var img = new GameObject("Icon", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(parent, false); img.sprite = Icon(key); img.preserveAspect = true; img.raycastTarget = false;
            Ui.Size(img, px, px);
            return img;
        }

        // ================================================================ top bar and side panel
        void RefreshTop()
        {
            if (topInfo == null) return;
            Ui.Clear(topInfo);
            Words(topInfo, $"Day <b>{S.day}</b>", 15, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            Words(topInfo, $"Icosa Coins <b>{S.coins}</b>", 15, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            Words(topInfo, $"Crit Shards <b>{S.shards}</b>", 15, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            Words(topInfo, $"{Save.heroName ?? "Light Keeper"}, a {Save.style ?? "Serious"} {Save.lifeform} {Save.role}", 15, Ink).horizontalOverflow = HorizontalWrapMode.Overflow;
        }

        public void RefreshSide()
        {
            RefreshTop();
            if (side == null) return;
            Ui.Clear(side);
            var next = Ui.Box(side, "Next", Ui.Hex("#2a2f52")); var nv = Ui.VBox(next, 2, new RectOffset(10, 10, 8, 9), TextAnchor.UpperLeft, true); Ui.Stretch(nv);
            var lg = next.gameObject.AddComponent<VerticalLayoutGroup>(); lg.padding = new RectOffset(10, 10, 8, 9); lg.childControlHeight = lg.childControlWidth = true; lg.childForceExpandWidth = true;
            Ui.Kill(nv.gameObject);
            Words(next, "<b>Next:</b> " + Rules.NextStep(false, Save.ability3 >= 0), 15, Ink);
            Ui.Outline(next, 1, Comet);

            Eyebrow(side, "Rooms");
            RoomButton("Courtyard", "Bruxanna and Wexler, at the Teleportation Station", "wexler", null, ShowCourtyard);
            foreach (var r in Data.Rooms.Select(r => Rules.Room(r.Id)).Where(r => Rules.PlotState(r) == CastleRules.Built))
                RoomButton(r.Name, r.Who == "you" ? "Bed, chest, table, mirror, loadout" : Talk.People.TryGetValue(r.Who, out var p) ? p.Name : r.Who, r.Who, r.Game != null ? "Minigame" : null, () => ShowRoom(r.Id));
            foreach (var r in Data.Rooms.Select(r => Rules.Room(r.Id)).Where(r => Rules.PlotState(r) == CastleRules.Buildable))
                RoomButton(r.Section ? "Open plot" : r.Name, r.Section ? "Choose what to build" : "Ready to build", null, "Build", () => ShowRoom(r.Id));
            plotNote = Ui.Box(side, "Plot note"); var pl = plotNote.gameObject.AddComponent<VerticalLayoutGroup>(); pl.childControlHeight = pl.childControlWidth = true;
            Words(plotNote, "Open plots wait for new rooms as the story goes on.", 13, Soft);

            Satchel();

            Eyebrow(side, "Journal");
            if (Save.clues.Count == 0) Words(side, "No clues yet. Some answers add one.", 13, Soft);
            foreach (var c in Save.clues) Words(side, "• " + c, 14, Ink);
            if (Save.warm.Count > 0)
            {
                Eyebrow(side, "Warmed to you");
                Words(side, string.Join(", ", Save.warm.Select(w => Talk.People.TryGetValue(w, out var p) ? p.Name : w)), 14, Leaf);
            }

            Eyebrow(side, "Demo only");
            Words(side, "Quests aren't built yet, so these stand in for exploring Talus.", 13, Soft);
            var demo = Row(side, 420, 6);
            if (S.tier + 1 < Data.Tiers.Count) { var nt = Data.Tiers[S.tier + 1]; Btn(demo, $"Discover {nt.Region} (Tier {nt.Tier})", () => { Rules.Discover(S.tier + 1); Keep(); Box.ShowToast($"Discovered {nt.Region}! New items unlocked, with a few to start."); Redraw(); }, false, true, 13); }
            Btn(demo, "Unlock everything and fill the satchel", () =>
            {
                for (int t = S.tier + 1; t < Data.Tiers.Count; t++) Rules.Discover(t);
                foreach (var c in Data.Crops) { S.SetSeeds(c.Key, S.Seeds(c.Key) + 3); S.SetCrop(c.Key, S.Crop(c.Key) + 3); }
                foreach (var m in Data.Mats) S.AddM(m.Key, 5);
                Keep(); Redraw();
            }, false, true, 13);
        }

        /// <summary>Shows a note under the room list (why a plot can't be opened yet).</summary>
        void PlotNote(string text) { if (plotNote == null) return; Ui.Clear(plotNote); Words(plotNote, text, 13, Ember); }

        void RoomButton(string name, string small, string face, string tag, Action click)
        {
            var (b, content, _) = Ui.Button(side, name, Stone, Line, () => { CloseTalk(); click(); }, new RectOffset(8, 8, 6, 6));
            content.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            var pic = Ui.Box(content, "Face", Ui.Hex("#3a2f25")); Ui.Size(pic, 40, 40);
            if (face != null) Face(pic, face, 40);
            var words = Ui.VBox(content, 0, new RectOffset(0, 0, 0, 0)); Ui.Size(words, 300);
            Ui.Label(words, name, 15, Ink, FontStyle.Bold);
            Ui.Label(words, small, 12, Soft);
            if (tag != null) { var t = Ui.Label(content, tag, 12, tag == "Build" ? Soft : Comet, FontStyle.Bold, TextAnchor.MiddleRight); Ui.Size(t, 64); }
        }

        void Satchel()
        {
            Eyebrow(side, "Satchel");
            Words(side, "Discovered: " + string.Join(", ", Data.Tiers.Where(t => t.Tier <= S.tier).Select(t => t.Region)) + ". Dark shapes are items you find in later regions of Talus.", 13, Soft);
            Group("Building", "for rooms and Trades", new[] { "stone", "wood", "taroil", "skin" }, S.M);
            Group("Ores", "for Metal Melting", Data.Colors.Select(c => "ore" + c), S.M);
            Group("Plasmas", "only found on Talus", Data.Colors.Select(c => "plasma" + c), S.M);
            Group("Trade goods", "Bone Bender and more", new[] { "bone", "lyr" }, S.M);
            Group("Seeds", "plant on the Farm", Data.Crops.Select(c => c.Key), S.Seeds);
            Group("Crops", "cook in the Kitchen", Data.Crops.Select(c => c.Key), S.Crop);
        }

        void Group(string title, string note, IEnumerable<string> keys, Func<string, int> count)
        {
            bool open = openGroups.Contains(title);
            var (b, content, _) = Ui.Button(side, title, Hall, Line, () => { if (!openGroups.Remove(title)) openGroups.Add(title); RefreshSide(); }, new RectOffset(8, 8, 5, 5));
            content.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            Ui.Label(content, (open ? "▾ " : "▸ ") + title, 14, Ink, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Label(content, note, 12, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!open) return;
            var grid = Row(side, 420, 6);
            foreach (var k in keys) Tile(grid, k, count(k));
        }

        public void Tile(Transform parent, string k, int n)
        {
            bool known = Rules.Known(k);
            var t = Ui.Box(parent, "Slot " + k);
            var bg = known ? Ui.Raw(t, "Back", Ui.Radial(Ui.Hex("#f6ecd2"), Ui.Hex("#d9c69c"), .5f, .4f)) : Ui.Raw(t, "Back", null);
            if (!known) bg.color = Hall;
            Ui.Stretch(bg.rectTransform); bg.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
            if (!known) Ui.Outline(t, 1, Line);
            var v = t.gameObject.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(3, 3, 5, 4); v.spacing = 1; v.childAlignment = TextAnchor.UpperCenter;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = false;
            Ui.Size(t, 64, 76);
            var img = IconImage(t, k, 38);
            if (!known) img.color = new Color(.25f, .25f, .3f, .7f);
            else if (n == 0) { img.color = new Color(1, 1, 1, .38f); }
            var name = Ui.Label(t, known ? Data.ItemName(k) : "Tier " + Data.TierOf(k).Tier, 10, known ? Ui.Hex("#2b1d10") : Soft, FontStyle.Normal, TextAnchor.UpperCenter);
            Ui.Size(name, 58);
            if (known)
            {
                var num = Ui.Label(t, n.ToString(), 12, Ui.Hex("#2b1d10"), FontStyle.Bold, TextAnchor.UpperRight);
                num.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
                Ui.Pin(num.rectTransform, new Vector2(1, 1), new Vector2(-5, -2), new Vector2(40, 18)); num.rectTransform.pivot = new Vector2(1, 1);
            }
        }

        /// <summary>Redraws whatever screen is showing (after the satchel changes).</summary>
        void Redraw()
        {
            switch (Screen)
            {
                case "hall": ShowHall(); break;
                case "room": ShowRoom(RoomId); break;
                case "yard": ShowCourtyard(); break;
                case "farm": ShowFarm(); break;
                case "kitchen": ShowKitchen(); break;
                default: RefreshSide(); break;
            }
        }

        // ================================================================ the hall: walk left and right, doors open off it
        const float HallGap = 280, HallStart = 220, Floor = 330, ViewH = 470;
        static float hallX = -1;
        RectTransform hallView, hallWorld, hero, heroBody, prompt;
        Text promptText; Button enterBtn; Text enterText;
        int walkDir, face = 1; float? targetX; string targetId, near; float walkT;
        float HallW => HallStart * 2 + (Data.HallOrder.Count - 1) * HallGap;
        float Spot(string id) => HallStart + Data.HallOrder.IndexOf(id) * HallGap;

        public void ShowHall()
        {
            Clear("hall");
            if (hallX < 0) hallX = Spot("barracks");
            var holder = Ui.Box(main, "Hall"); Ui.Size(holder, 1040, ViewH);
            hallView = Ui.Box(holder, "View", Ui.Hex("#0b0e1c")); Ui.Pin(hallView, new Vector2(0, 1), Vector2.zero, new Vector2(1040, ViewH));
            hallView.gameObject.AddComponent<RectMask2D>();
            float k = ViewH / 400f;
            hallWorld = Ui.Box(hallView, "World"); Ui.Pin(hallWorld, new Vector2(0, 1), Vector2.zero, new Vector2(HallW, 400)); hallWorld.localScale = new Vector3(k, k, 1);
            var bg = Ui.Raw(hallWorld, "Hall", Resources.Load<Texture2D>("Scenes/hall")); Ui.Stretch(bg.rectTransform);
            Ui.Outline(holder, 2, Edge);

            foreach (var id in Data.HallOrder)
            {
                float x = Spot(id); string door = id;
                if (id == "yard")
                {
                    Figure(hallWorld, KeeperArt.Cast("bruxanna"), x - 88, Floor, .62f);
                    Figure(hallWorld, KeeperArt.Cast("wexler"), x + 92, Floor, .62f, true);
                    DoorSpot(x - 120, 40, 240, Floor - 40, () => WalkTo(door));
                    continue;
                }
                var st = Rules.PlotState(id);
                var img = Ui.Raw(hallWorld, "Door " + id, Resources.Load<Texture2D>("Scenes/door-" + st));
                Ui.Pin(img.rectTransform, new Vector2(0, 1), new Vector2(x - 66, -96), new Vector2(132, 238)); img.rectTransform.pivot = new Vector2(0, 1); img.rectTransform.anchoredPosition = new Vector2(x - 66, -96);
                if (st == CastleRules.Built && id == "scrap") Figure(hallWorld, KeeperArt.Cast("shnee"), x + 96, Floor, .62f, true);
                if (st == CastleRules.Built && id == "farm") Figure(hallWorld, KeeperArt.Cast("faux"), x + 96, Floor, .62f, true);
                DoorSpot(x - 66, 100, 132, 232, () => WalkTo(door));
            }

            hero = Ui.Box(hallWorld, "You"); Ui.Pin(hero, new Vector2(0, 1), new Vector2(hallX, -Floor), Vector2.zero);
            var shadow = Ui.Raw(hero, "Shadow", Ui.Radial(new Color(0, 0, 0, .45f), new Color(0, 0, 0, 0), .5f, .5f)); Ui.Pin(shadow.rectTransform, new Vector2(.5f, .5f), new Vector2(0, -2), new Vector2(44, 10));
            heroBody = Ui.Box(hero, "Body"); Ui.Pin(heroBody, new Vector2(.5f, .5f), Vector2.zero, Vector2.zero);
            Figure(heroBody, Hero, 0, 0, .62f).rectTransform.anchorMin = new Vector2(.5f, .5f);
            foreach (var im in heroBody.GetComponentsInChildren<Image>()) { im.rectTransform.anchorMin = im.rectTransform.anchorMax = new Vector2(.5f, .5f); im.rectTransform.anchoredPosition = Vector2.zero; }

            prompt = Ui.Box(hallWorld, "Prompt", Comet); var pv = prompt.gameObject.AddComponent<HorizontalLayoutGroup>(); pv.padding = new RectOffset(12, 12, 4, 5);
            pv.childControlWidth = pv.childControlHeight = true; Ui.Fit(prompt); prompt.anchorMin = prompt.anchorMax = new Vector2(0, 1); prompt.pivot = new Vector2(.5f, 0);
            promptText = Ui.Label(prompt, "", 15, Void, FontStyle.Bold); promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            prompt.gameObject.SetActive(false);

            var ctl = Row(main);
            Hold(Btn(ctl, "◀  Left", null), -1);
            enterBtn = Btn(ctl, "Enter", () => Enter(near), true); enterText = enterBtn.GetComponentInChildren<Text>();
            Hold(Btn(ctl, "Right  ▶", null), 1);
            Words(main, "Arrow keys or A and D to walk, Up or Enter to go in. You can also click a door.", 14, Soft);
            near = "-"; targetX = null;
            StepHall(0);
        }

        void DoorSpot(float x, float y, float w, float h, Action click)
        {
            var r = Ui.Box(hallWorld, "Door spot"); Ui.Pin(r, new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, h)); r.pivot = new Vector2(0, 1); r.anchoredPosition = new Vector2(x, -y);
            var g = r.gameObject.AddComponent<Image>(); g.color = new Color(0, 0, 0, 0);
            r.gameObject.AddComponent<Button>().onClick.AddListener(() => click());
        }

        void Hold(Button b, int d)
        {
            var tr = b.gameObject.AddComponent<EventTrigger>();
            void On(EventTriggerType t, Action a) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => a()); tr.triggers.Add(e); }
            On(EventTriggerType.PointerDown, () => { targetX = null; walkDir = d; });
            On(EventTriggerType.PointerUp, () => { if (walkDir == d) walkDir = 0; });
            On(EventTriggerType.PointerExit, () => { if (walkDir == d) walkDir = 0; });
        }

        void WalkTo(string id) { targetId = id; targetX = Spot(id); }

        string NearDoor()
        {
            string best = null; float bd = 80;
            foreach (var id in Data.HallOrder) { float d = Mathf.Abs(Spot(id) - hallX); if (d < bd) { bd = d; best = id; } }
            return best;
        }

        string LabelFor(string id)
        {
            if (id == "yard") return "Courtyard";
            var r = Rules.Room(id); var st = Rules.PlotState(r);
            return st == CastleRules.Built ? r.Name : st == CastleRules.Buildable ? (r.Section ? "Choose what to build" : "Build the " + r.Name) : r.Id == "training" ? "Training Ground (rubble)" : "Open plot";
        }

        void Enter(string id)
        {
            if (string.IsNullOrEmpty(id) || id == "-") return;
            if (id == "yard") { ShowCourtyard(); return; }
            var r = Rules.Room(id);
            if (Rules.PlotState(r) == CastleRules.Open) { PlotNote(r.HasCost ? $"{r.Name}: build the {Rules.Room(r.Needs).Name} first." : r.Locked ?? r.Text); return; }
            ShowRoom(id);
        }

        /// <summary>One step of walking (the prototype's requestAnimationFrame loop): move, follow with the view, show the nearest door.</summary>
        public void StepHall(float dt)
        {
            if (hallView == null) return;
            float v = walkDir;
            if (targetX.HasValue)
            {
                float dx = targetX.Value - hallX;
                if (Mathf.Abs(dx) < 6) { var id = targetId; targetX = null; hallX = Spot(id); Enter(id); return; }
                v = Mathf.Sign(dx);
            }
            if (v != 0) face = (int)v;
            hallX = Mathf.Clamp(hallX + v * 300 * dt, 60, HallW - 60);
            float k = ViewH / 400f, viewW = 1040 / k;
            float camX = Mathf.Clamp(hallX - viewW / 2, 0, HallW - viewW);
            hallWorld.anchoredPosition = new Vector2(-camX * k, 0);
            walkT += dt;
            float bob = v != 0 ? -Mathf.Abs(Mathf.Sin(walkT * 1000 / 90)) * 4 : 0;
            hero.anchoredPosition = new Vector2(hallX, -Floor);
            heroBody.anchoredPosition = new Vector2(0, -bob); heroBody.localScale = new Vector3(face, 1, 1);
            var n = NearDoor();
            if (n != near)
            {
                near = n;
                enterBtn.interactable = n != null; enterText.text = n != null ? "Enter: " + LabelFor(n) : "Enter";
                prompt.gameObject.SetActive(n != null); if (n != null) promptText.text = LabelFor(n);
            }
            if (n != null) prompt.anchoredPosition = new Vector2(hallX, -(Floor - 98));
        }

        void Update()
        {
            if (Screen == "hall") { HallKeys(); StepHall(Mathf.Min(.04f, Time.deltaTime)); }
            if (Screen == "kitchen") StepCook();
        }

        void HallKeys()
        {
            var kb = Keyboard.current; if (kb == null || Box.IsOpen) return;
            if (kb.leftArrowKey.wasPressedThisFrame || kb.aKey.wasPressedThisFrame) { targetX = null; walkDir = -1; }
            if (kb.rightArrowKey.wasPressedThisFrame || kb.dKey.wasPressedThisFrame) { targetX = null; walkDir = 1; }
            if ((kb.leftArrowKey.wasReleasedThisFrame || kb.aKey.wasReleasedThisFrame) && walkDir < 0) walkDir = 0;
            if ((kb.rightArrowKey.wasReleasedThisFrame || kb.dKey.wasReleasedThisFrame) && walkDir > 0) walkDir = 0;
            if ((kb.upArrowKey.wasPressedThisFrame || kb.wKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame) && near != null && near != "-") Enter(near);
        }

        /// <summary>For tests and screenshots: stand at a door.</summary>
        public void StandAt(string id) { hallX = Spot(id); walkDir = 0; targetX = null; StepHall(0); }

        // ================================================================ rooms
        public void ShowRoom(string id)
        {
            var r = Rules.Room(id); if (r == null) { ShowHall(); return; }
            var st = Rules.PlotState(r);
            if (id != "barracks" && st == CastleRules.Open) { ShowHall(); PlotNote(r.HasCost ? $"{r.Name}: build the {Rules.Room(r.Needs).Name} first." : r.Text); return; }
            if (r.Section) { if (st == CastleRules.Built) ShowSection(r); else ShowChoose(r); return; }
            if (st == CastleRules.Buildable) { ShowBuild(r); return; }
            if (id != "barracks") extra = "";
            Clear("room"); RoomId = id;
            var who = r.Who; var tk = r.Talk ?? who;
            var acts = new Dictionary<string, Action>
            {
                ["talk"] = () => OpenTalk(tk), ["play"] = () => StartGame(r.Game), ["spar"] = Spar,
                ["rest"] = DoRest, ["chest"] = () => { extra = extra == "chest" ? "" : "chest"; ShowRoom("barracks"); },
                ["table"] = () => { extra = extra == "table" ? "" : "table"; ShowRoom("barracks"); }, ["mirror"] = Mirror, ["loadoutBtn"] = ShowLoadout,
            };
            SceneBox(id, out var layer); SceneSpots(layer, id, acts);
            Heading(main, r.Name);
            if (id == "barracks") Words(main, $"Your room, fashioned like a {Save.role ?? "Light Keeper"}'s quarters: a bed, a storage chest, a table and chair, and a long mirror. Off the common room, the long wooden table where the custodians eat their paste.");
            else Words(main, r.Text);
            if (Save.warm.Contains(who) && Data.Perks.TryGetValue(who, out var perk)) Words(main, perk, 15, Leaf);
            var row = Row(main);
            if (id == "barracks")
            {
                Btn(row, "Sleep in your bed", DoRest, true);
                Btn(row, "Open your chest", acts["chest"]);
                Btn(row, "Sit at the table", acts["table"]);
                Btn(row, "Look in the long mirror", Mirror);
                Btn(row, "Set your loadout", ShowLoadout);
            }
            else Btn(row, "Talk to " + (Talk.People.TryGetValue(who, out var p) ? p.Name : who), () => OpenTalk(tk));
            if (r.Game != null) Btn(row, Data.GameNames[r.Game], () => StartGame(r.Game), true);
            if (id == "training") Btn(row, S.trained ? "Practice battle again" : "Learn to battle", Spar, true);
            Btn(row, "Back to the castle", ShowHall);
            if (id == "barracks" && extra == "chest") Chest();
            if (id == "barracks" && extra == "table") PlansTable();
            if (who != "you" && !Box.Runner.State.Met.Contains(tk)) OpenTalk(tk);
        }

        void Chest()
        {
            var things = Save.gear.Select(g => Data.Gear(g)?.Name ?? g).Concat(S.dishes).ToList();
            Eyebrow(main, "Storage chest: 20 spaces");
            var grid = Row(main, 1020, 6);
            for (int i = 0; i < 20; i++)
            {
                var cell = Ui.Box(grid, "Space", i < things.Count ? Ui.Hex("#e6d3a8") : Hall); Ui.Size(cell, 120, 56);
                if (i >= things.Count) Ui.Outline(cell, 1, Line);
                var t = Ui.Label(cell, i < things.Count ? things[i] : "Empty", 12, i < things.Count ? Ui.Hex("#2b1d10") : Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
                Ui.Stretch(t.rectTransform, 4, 2, 4, 2);
            }
            if (things.Count > 20) Words(main, $"{things.Count - 20} more things are piled on top. The Boutique could add a bigger chest later.", 14, Ember);
            Words(main, "Materials and seeds are in your satchel.", 14, Soft);
        }

        void PlansTable()
        {
            Eyebrow(main, "Plans on the table: the Corridors of the Castle Comet");
            foreach (var c in Data.Corridors)
            {
                var row = Ui.HBox(main, 12, new RectOffset(4, 4, 2, 2), TextAnchor.UpperLeft);
                Ui.Size(Ui.Label(row, c.Name, 14, Ink, FontStyle.Bold), 220);
                Ui.Size(Ui.Label(row, c.Who, 14, Soft), 100);
                Ui.Size(Ui.Label(row, c.Text, 14, Ink), 520);
                var s = Rules.CorridorStatus(c);
                Ui.Size(Ui.Label(row, s, 14, s == "Built" ? Leaf : s == "You choose" ? Comet : Soft, FontStyle.Bold), 140);
            }
            Words(main, "From Bruxanna's plans (the 2021 Game Bible). You choose which sections to build on the open plots, once the Kitchen is up.", 13, Soft);
        }

        void CostChips(Transform parent, IEnumerable<KeyValuePair<string, int>> cost)
        {
            var row = Row(parent, 1020, 8);
            foreach (var c in cost)
            {
                bool ok = S.M(c.Key) >= c.Value;
                var chip = Ui.HBox(row, 6, new RectOffset(8, 10, 4, 4));
                chip.gameObject.AddComponent<Image>().color = Stone;
                IconImage(chip, c.Key, 26);
                Ui.Label(chip, $"{Data.MatName(c.Key)} {Mathf.Min(S.M(c.Key), c.Value)}/{c.Value}", 15, ok ? Leaf : Ember, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
        }

        void ShowBuild(RoomInfo r)
        {
            Clear("build"); RoomId = r.Id;
            bool ok = Rules.CanAfford(r.Cost);
            Eyebrow(main, "Open plot");
            Heading(main, "Build the " + r.Name);
            Words(main, r.Text, 16, Soft);
            Eyebrow(main, "The castle needs");
            CostChips(main, r.Cost);
            Words(main, ok ? "You have everything. Open the doors and the castle will form the room." : "Dig in the Scrap Yard for what's missing.", 15, Soft);
            var row = Row(main);
            Btn(row, "Open the doors", () =>
            {
                if (!Rules.Build(r.Id)) return;
                Keep();
                var names = r.Cost.Select(c => Data.MatName(c.Key).ToLowerInvariant()).ToList();
                var list = names.Count > 1 ? string.Join(", ", names.Take(names.Count - 1)) + " and " + names.Last() : names[0];
                ShowBuilt(r, $"You set the {list} at the doors and pull them open. The bare stone shimmers, and the {r.Name} forms in front of you.");
                Box.ShowToast($"The {r.Name} is built!");
            }, true, ok);
            if (!ok) Btn(row, "Go to the Scrap Yard", () => ShowRoom("scrap"));
            Btn(row, "Back to the castle", ShowHall);
        }

        void ShowBuilt(RoomInfo r, string text)
        {
            Clear("build");
            Eyebrow(main, "Castle Comet");
            Heading(main, "The " + r.Name + " is built");
            Words(main, text);
            var row = Row(main);
            Btn(row, "Step inside", () => ShowRoom(r.Id), true);
            Btn(row, "Back to the castle", ShowHall);
        }

        void ShowChoose(RoomInfo r)
        {
            Clear("choose"); RoomId = r.Id;
            Eyebrow(main, "Open plot");
            Heading(main, "Choose what to build here");
            Words(main, "The castle forms whatever you bring it the makings for. Pick a section. There are more sections than open plots for now, so choose what you want first.", 15, Soft);
            var grid = Row(main, 1020, 10);
            var left = Rules.SectionsLeft();
            if (left.Count == 0) Words(main, "Every section is built. More come with the story.", 15, Soft);
            foreach (var s in left)
            {
                bool ok = Rules.CanAfford(s.Cost);
                var card = Ui.VBox(grid, 6, new RectOffset(12, 12, 10, 12), TextAnchor.UpperLeft, true); card.gameObject.AddComponent<Image>().color = Stone; Ui.Size(card, 330);
                Ui.Outline(card, 1, Line);
                var who = Ui.HBox(card, 10, new RectOffset(0, 0, 0, 0));
                var pic = Ui.Box(who, "Face", Ui.Hex("#3a2f25")); Ui.Size(pic, 44, 44); Face(pic, s.Who, 44);
                var nm = Ui.VBox(who, 0, new RectOffset(0, 0, 0, 0)); Ui.Size(nm, 250);
                Ui.Label(nm, s.Name, 16, Ink, FontStyle.Bold); Ui.Label(nm, Talk.People.TryGetValue(s.Who, out var p) ? p.Name : s.Who, 12, Soft);
                Words(card, s.Text, 13, Soft);
                var costs = Row(card, 306, 6);
                foreach (var c in s.Cost) Ui.Label(costs, $"{Data.MatName(c.Key)} {Mathf.Min(S.M(c.Key), c.Value)}/{c.Value}", 13, S.M(c.Key) >= c.Value ? Leaf : Ember, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
                var key = s.Key;
                Btn(card, "Build the " + s.Name, () => { if (Rules.BuildSection(r.Id, key)) { Keep(); Box.ShowToast($"The {s.Name} is built!"); ShowRoom(r.Id); } }, ok, ok);
            }
            var row = Row(main);
            Btn(row, "Go to the Scrap Yard", () => ShowRoom("scrap"));
            Btn(row, "Back to the castle", ShowHall);
        }

        void ShowSection(RoomInfo r)
        {
            Clear("room"); RoomId = r.Id;
            var k = S.SectionOn(r.Id); var s = Data.Section(k); var tk = s.Talk ?? s.Who;
            SceneBox(s.Who, out var layer);
            Figure(layer, KeeperArt.Cast(s.Who), 400, 262, 1.2f);
            Hotspot(layer, "Talk", 400 - 40, 262 - 144, 80, 148, () => OpenTalk(tk));
            Heading(main, s.Name);
            Words(main, s.Text);
            var row = Row(main);
            var name = Talk.People.TryGetValue(s.Who, out var p) ? p.Name : s.Who;
            Btn(row, "Talk to " + name, () => OpenTalk(tk));
            Btn(row, "Back to the castle", ShowHall);
            if (k == "forge")
            {
                Eyebrow(main, $"What Georgia can make for a {Save.role}   (metal = any Ore, cloth = Skin)");
                foreach (var g in Data.Forge.Where(g => g.Roles.Contains(Save.role)))
                {
                    var line = Ui.HBox(main, 12, new RectOffset(4, 4, 2, 2));
                    Ui.Size(Ui.Label(line, g.Name, 15, Ink, FontStyle.Bold), 200);
                    Ui.Size(Ui.Label(line, string.Join(", ", g.Cost.Select(c => $"{c.Value} {Rules.CostName(c.Key)}")), 14, Soft), 300);
                    Ui.Size(Ui.Label(line, CastleRules.GearLine(g, st => Story.StatNames.TryGetValue(st, out var sn) ? sn : st), 14, Ink), 300);
                    if (Save.gear.Contains(g.Id)) Ui.Label(line, "Owned", 14, Leaf, FontStyle.Bold);
                    else { var gg = g; Btn(line, "Make", () => { if (Rules.Make(gg, Save.gear)) { Keep(); Box.ShowToast($"Georgia hands you a shiny new {gg.Name}. \"Simple.\""); ShowSection(r); } }, false, Rules.CanMake(g), 13); }
                }
            }
            if (k == "tavern")
            {
                Words(main, "Tata's brew and stage minigames come next. For now you can help wipe the tables once a day.", 15, Soft);
                Btn(Row(main), "Help out for a shift (+4 Icosa Coins)", () => { S.tavernDay = S.day; S.coins += 4; Keep(); Box.ShowToast("Tata pays you 4 Icosa Coins. \"Come back tomorrow!\""); ShowSection(r); }, false, S.tavernDay != S.day);
            }
            if (k == "boutique")
            {
                Words(main, $"You have <b>{S.coins}</b> Icosa Coins. Pick and buy Crit Dice styles at the long mirror; Bruxanna delivers.", 15, Soft);
                Btn(Row(main), "Choose your Crit Dice", Mirror, true);
            }
            if (k == "mystic" || k == "spiritual") Words(main, $"{s.Name} minigames come later. {name} is settling in.", 15, Soft);
            if (!Box.Runner.State.Met.Contains(tk)) OpenTalk(tk);
        }

        // ================================================================ the Courtyard and Talus
        public void ShowCourtyard()
        {
            Clear("yard");
            Eyebrow(main, "The heart of the castle");
            SceneBox("yard", out var layer);
            SceneSpots(layer, "yard", new Dictionary<string, Action> { ["tdown"] = ShowTrip, ["tw"] = () => OpenTalk("wexler"), ["tb"] = () => OpenTalk("bruxanna") });
            Heading(main, "Courtyard");
            Words(main, "An open courtyard inside the castle walls, with Talus big in the sky. In the middle, a ring of blue crystals hums on a stone dais: the Teleportation Station.");
            var row = Row(main);
            Btn(row, "Talk to Bruxanna", () => OpenTalk("bruxanna"), true);
            Btn(row, "Talk to Wexler", () => OpenTalk("wexler"));
            Btn(row, S.farluckDone ? "Go back down to Talus" : "Begin the Farluck Farm mission", () => { if (S.farluckDone) ShowTrip(); else OpenTalk("wexler", "mission"); }, true);
            if (S.anchors.Contains(FarluckHearth)) Btn(row, "To Cecil's hearth", () => StartFarluck(true));
            Btn(row, "Back to the castle", ShowHall);
        }

        /// <summary>After Farluck Farm: the rest of Talus isn't built yet, but Cecil's hearth is a way back down.</summary>
        void ShowTrip()
        {
            Clear("trip");
            Eyebrow(main, "Teleportation Station");
            Heading(main, "Go down to Talus");
            Words(main, S.anchors.Contains(FarluckHearth) ? "Cecil's hearth glows on the far side of the crystals. The rest of Talus is still to come." : "The rest of Talus is still to come.");
            LoadoutCard();
            var row = Row(main);
            if (S.anchors.Contains(FarluckHearth)) Btn(row, "Step through to Cecil's hearth", () => StartFarluck(true), true);
            Btn(row, "Change loadout in the Barracks", ShowLoadout);
            Btn(row, "Back to the Courtyard", ShowCourtyard, !S.anchors.Contains(FarluckHearth));
        }

        // ================================================================ Farluck Farm (showFarluck and the castle's mission messages)
        const string FarluckHearth = "farluck-hearth";

        /// <summary>Wexler's beam sets you down on Farluck Farm (or at Cecil's hearth, on a return trip).</summary>
        public void StartFarluck(bool atHearth)
        {
            CloseTalk();
            if (S.returnShards < 1) { S.returnShards = 1; FarluckView.Note = "Wexler presses a Return Shard into your hand."; }
            Keep();
            FarluckView.StartAtHearth = atHearth && S.anchors.Contains(FarluckHearth); FarluckView.Trip = null; FarluckView.Finished = null;
            SceneManager.LoadScene(FarluckView.SceneName);
        }

        /// <summary>A Pack item that came home: crops to the crops, materials to the materials (unpack).</summary>
        void Unpack(List<KeyValuePair<string, int>> pack)
        {
            foreach (var kv in pack)
            {
                var crop = Data.Crops.FirstOrDefault(c => c.Key == kv.Key || c.Name == kv.Key);
                if (crop != null) { S.SetCrop(crop.Key, S.Crop(crop.Key) + kv.Value); continue; }
                var mat = Data.Mats.FirstOrDefault(m => m.Key == kv.Key || m.Value == kv.Key);
                if (mat.Key != null) S.AddM(mat.Key, kv.Value);
            }
        }

        /// <summary>farluckGifts: Cecil's seeds, his soup and his recipe card, the first time you help him.</summary>
        string FarluckGifts(FarluckResult r)
        {
            S.farluckDone = true; S.tier = Math.Max(S.tier, 1);
            S.SetSeeds("gorgrain", S.Seeds("gorgrain") + r.Gorgrain); S.SetSeeds("charbean", S.Seeds("charbean") + r.Charbean);
            if (r.Jeewa > 0) S.SetSeeds("jeewa", S.Seeds("jeewa") + r.Jeewa);
            for (int i = 0; i < r.Soups; i++) S.dishes.Add("Cecil's Char Bean Soup");
            foreach (var k in r.Recipes.Append("soup")) if (!S.recipes.Contains(k)) S.recipes.Add(k);
            var card = "Cecil's recipe card: Char Bean Soup, the way his family makes it.";
            if (!Save.clues.Contains(card)) Save.clues.Add(card);
            return $"Cecil's thank-you gifts: {r.Gorgrain} Gorgrain seeds, {r.Charbean} Char Bean seeds, {r.Soups} bowls of his Char Bean Soup, and his recipe card.";
        }

        /// <summary>farluckProgress(d): the story flags ride along between trips; finishing the quest pays its rewards once; the Creek Caves wake Treywind.</summary>
        string FarluckProgress(FarluckResult r)
        {
            if (r.Flags.Count > 0 || r.Kept.Count > 0)
            {
                S.farluckFlags = r.Flags.Select(kv => new Count { k = kv.Key, n = kv.Value }).ToList();
                S.farluckKept = r.Kept.Select(kv => new Count { k = kv.Key, n = kv.Value }).ToList();
                S.level = Math.Max(S.level, r.Flags.Where(kv => kv.Key == "level").Select(kv => kv.Value).DefaultIfEmpty(1).Max());
            }
            if (r.Has("caveDone") && !S.caveDone)
            {
                S.caveDone = true; if (!S.built.Contains("training")) S.built.Add("training");
                var t = "Treywind is awake on the Comet, reborn as a Light Keeper. The Training Ground is open."; if (!Save.clues.Contains(t)) Save.clues.Add(t);
                return " Back on the Comet, someone is waiting for you: Treywind is awake! The Training Ground is open.";
            }
            if (!r.Has("done") || S.farluckQuestDone) return "";
            S.farluckQuestDone = true; S.tier = Math.Max(S.tier, 1); S.SetSeeds("jeewa", S.Seeds("jeewa") + 2);
            var c = "The creek is still dry. It starts in the caves up the creek bed, where Treywind went."; if (!Save.clues.Contains(c)) Save.clues.Add(c);
            return " Farluck Farm is safe: 2 Jeewa seeds and Grandmother's salve recipe come home with you.";
        }

        void BackFromFarluck(FarluckResult r)
        {
            if (r.Type == "ko")
            {
                bool dropped = r.Pack.Count > 0; Keep();
                ShowRoom("barracks");
                Box.ShowToast($"You wake on your bed in the Barracks with your loadout.{(dropped ? " Your Pack is still on Farluck Farm." : "")}");
                return;
            }
            Unpack(r.Pack); S.returnShards = r.ReturnShards;
            foreach (var a in r.Anchors) if (!S.anchors.Contains(a)) S.anchors.Add(a);
            if (r.Type == "close")
            {
                FarluckProgress(r); Keep(); ShowCourtyard();
                Box.ShowToast(r.Via == "shard" ? "Your Return Shard cracks, and the Comet pulls you home. Farluck Farm still needs you." : "Back on the Comet.");
                return;
            }
            foreach (var c in r.Clues) if (!Save.clues.Contains(c)) Save.clues.Add(c);
            bool first = !S.farluckDone;
            var msg = (r.Via == "hearth" ? "You step out of Cecil's hearth glow and onto the Comet. " : "Your Return Shard cracks, and the Comet pulls you home. ") + (first ? FarluckGifts(r) : "") + FarluckProgress(r);
            Keep(); ShowCourtyard();
            Box.ShowToast(msg.Trim());
            if (first) OpenTalk("bruxanna", "salvage1");
        }

        // ================================================================ loadout, weapon rack, practice battle, mirror
        void LoadoutCard()
        {
            var row = Row(main, 1020, 8);
            void Slot(string label, string value)
            {
                var c = Ui.VBox(row, 2, new RectOffset(10, 10, 6, 8), TextAnchor.UpperLeft, true); c.gameObject.AddComponent<Image>().color = Stone; Ui.Size(c, 240);
                Eyebrow(c, label); Ui.Label(c, value, 15, Ink, FontStyle.Bold);
            }
            Slot("Weapon", Data.Gear(Save.weapon ?? "")?.Name ?? "None");
            Slot("Armor", Data.Gear(Save.armor ?? "")?.Name ?? "None");
            Slot("Ready 1", CastleRules.ReadyText(S.ready[0]));
            Slot("Ready 2", CastleRules.ReadyText(S.ready[1]));
        }

        public void ShowLoadout()
        {
            Clear("loadout");
            Eyebrow(main, "Barracks");
            Heading(main, "Your loadout");
            Words(main, "This is everything you take down to Talus, plus an empty Pack for what you find. Weapon and armor stay equipped. Ready items are used up: free in the field, 1 action in combat.", 15, Soft);
            LoadoutCard();
            Eyebrow(main, "Weapon");
            var wr = Row(main);
            foreach (var g in Save.gear.Select(Data.Gear).Where(g => g != null && g.Slot == "weapon")) { var id = g.Id; Btn(wr, g.Name, () => { Save.weapon = id; Keep(); ShowLoadout(); }, Save.weapon == id, true, 14); }
            Eyebrow(main, "Armor");
            var ar = Row(main);
            Btn(ar, "None", () => { Save.armor = null; Keep(); ShowLoadout(); }, Save.armor == null, true, 14);
            foreach (var g in Save.gear.Select(Data.Gear).Where(g => g != null && g.Slot == "armor")) { var id = g.Id; Btn(ar, g.Name, () => { Save.armor = id; Keep(); ShowLoadout(); }, Save.armor == id, true, 14); }
            for (int slot = 0; slot < 2; slot++)
            {
                int sl = slot;
                Eyebrow(main, $"Ready {slot + 1}: up to 3 of one dish from your chest");
                var rr = Row(main);
                Btn(rr, "Empty", () => { Rules.Unready(sl); Keep(); ShowLoadout(); }, S.ready[sl].Empty, true, 14);
                var names = S.dishes.Concat(S.ready.Where(r => !r.Empty).Select(r => r.name)).Distinct().ToList();
                foreach (var n in names)
                {
                    var dish = n; bool on = S.ready[sl].name == dish;
                    Btn(rr, $"{dish} ({Rules.DishCount(dish) + (on ? S.ready[sl].n : 0)})", () => { Rules.SetReady(sl, dish, 3); Keep(); ShowLoadout(); }, on, true, 14);
                }
            }
            if (S.dishes.Count == 0 && S.ready.All(r => r.Empty)) Words(main, "No dishes yet. Cook something in the Kitchen to fill your Ready slots.", 14, Soft);
            Btn(Row(main), "Back to the Barracks", () => ShowRoom("barracks"), true);
        }

        void Spar() { if (Save.weapon != null) Battle(); else ShowRack(); }

        /// <summary>showTeach(): Treywind teaches one of your Focus's two level 3 abilities (after the Creek Caves).</summary>
        void ShowTeach()
        {
            CloseTalk(); Clear("teach");
            Eyebrow(main, "Training Ground");
            Heading(main, "Level 3: a second ability");
            Words(main, "Treywind runs you through two moves from your Focus. Pick the one that feels like you. You keep your first ability too.", 15, Soft);
            var grid = Row(main, 1020, 10);
            var picks = HeroBuild.Level3Picks(Story, Save.Sheet());
            for (int i = 0; i < picks.Count; i++)
            {
                var a = picks[i]; int k = i;
                var card = Ui.VBox(grid, 6, new RectOffset(12, 12, 10, 12), TextAnchor.UpperLeft, true); card.gameObject.AddComponent<Image>().color = Stone; Ui.Size(card, 300);
                Ui.Label(card, a.Name, 16, Ink, FontStyle.Bold);
                Ui.Label(card, a.Text, 13, Soft);
                Btn(card, Save.ability3 == k ? "Your pick" : "Learn " + a.Name, () =>
                {
                    bool first = Save.ability3 < 0; Save.ability3 = k; Keep();
                    Box.ShowToast(first ? $"Level 3! You learned {a.Name}." : $"You switched to {a.Name}."); ShowRoom("training");
                }, true);
            }
            Btn(Row(main), "Back", () => ShowRoom("training"));
        }

        void ShowRack()
        {
            Clear("rack");
            Eyebrow(main, "Training Ground");
            Heading(main, "The weapon rack");
            Words(main, $"Georgia's training weapons, from the Forge list. These fit a {Save.role}. You keep the one you pick, plus a set of Cloth Armor.", 15, Soft);
            var grid = Row(main, 1020, 10);
            foreach (var g in Data.Forge.Where(g => g.Slot == "weapon" && g.Roles.Contains(Save.role)))
            {
                var card = Ui.VBox(grid, 6, new RectOffset(12, 12, 10, 12), TextAnchor.UpperLeft, true); card.gameObject.AddComponent<Image>().color = Stone; Ui.Size(card, 240);
                Ui.Label(card, g.Name, 16, Ink, FontStyle.Bold);
                Ui.Label(card, CastleRules.GearLine(g, st => Story.StatNames.TryGetValue(st, out var sn) ? sn : st), 13, Soft);
                var id = g.Id;
                Btn(card, "Take the " + g.Name, () =>
                {
                    if (!Save.gear.Contains(id)) Save.gear.Add(id); if (!Save.gear.Contains("clotharmor")) Save.gear.Add("clotharmor");
                    Save.weapon = id; Save.armor ??= "clotharmor"; Keep(); Battle();
                }, true);
            }
            Btn(Row(main), "Back", () => ShowRoom("training"));
        }

        /// <summary>The practice battle: the 3v3 sparring field with your Keeper leading your team, then back here.</summary>
        void Battle()
        {
            Keep();
            SparringBattle.Lead = new SparringBattle.TeamPick(Save.lifeform, Save.role, Save.focus ?? "", Save.skin) { pick1 = Save.ability };
            SparringBattle.ReturnScene = SceneName; SparringBattle.LastWinner = null;
            SceneManager.LoadScene("Sparring3v3_Prototype");
        }

        void BackFromBattle()
        {
            bool won = SparringBattle.LastWinner == "A";
            SparringBattle.ReturnScene = null; SparringBattle.Lead = null;
            if (won && !S.trainWon) { S.trainWon = true; S.coins += 10; Box.ShowToast("Treywind yields! +10 Icosa Coins."); }
            S.trained = true; Keep();
            ShowRoom("training");
            if (won) OpenTalk("treywind", "done");
        }

        void Mirror()
        {
            Keep();
            StoryFlow.Request = "mirror";
            SceneManager.LoadScene("Start");
        }
    }
}
