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
    /// The painted hall or room fills the screen; a dock along the bottom has the rooms, the Satchel and Journal drawers, the day
    /// and your coins, and a pill at the top says what to do next. Room actions are the room's own things (hover shows the name). The rules are Core/Castle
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
        string roomId;
        public string RoomId { get => roomId; private set { roomId = value; foreach (var m in dockMarks) m(); } }

        // the storybook look (N8, Nov 19): warm dark panels, gold edges, cream words (Look)
        public static readonly Color Void = Look.Night, Hall = Look.Panel, Stone = Look.Stone, Line = Look.PillEdge, Ink = Look.Cream,
            Soft = Ui.Hex("#c9b892"), Comet = Ui.Hex("#f0c04f"), Ember = Ui.Hex("#e2714b"), Frost = Ui.Hex("#82cbd9"), Leaf = Ui.Hex("#8fc274"), Edge = Ui.Hex("#8a6a3a");

        Canvas canvas;
        RectTransform root, main, side, topInfo, plotNote, stage, mainHolder, drawer, hudNext, dockRooms;
        const float DockH = 58;
        readonly List<Action> dockMarks = new List<Action>();   // re-tints the dock buttons when the screen or drawer changes
        ScrollRect mainScroll, sideScroll;
        RectTransform cardShadow; Image cardRing;   // the card's soft shadow and its edge (in the room's color)
        Text drawerTitle;
        /// <summary>The drawer open on the right: "rooms", "satchel", "journal", or null.</summary>
        public string DrawerOpen { get; private set; }
        string place = "Castle Comet";
        Dictionary<string, object> hots;
        List<string> iconNames;
        Texture2D iconAtlas;
        readonly Dictionary<string, Sprite> icons = new Dictionary<string, Sprite>();
        readonly HashSet<string> openGroups = new HashSet<string> { "Building" };
        string extra = "";   // the Barracks: "chest" or "table" shown under the room
        /// <summary>The card open over the room: "chest", "table", "list" or "".</summary>
        public string CardOpen => extra;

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
            if (Save.gear.Count > 0)
                foreach (var starter in new[] { Story.Role(Save.role)?.StarterWeapon, Story.Role(Save.role)?.StarterExtra })
                    if (!string.IsNullOrEmpty(starter) && !Save.gear.Contains(starter))
                    {   // a save from before a Role's starter gear changed (N8, Nov 19): it's in the chest now too
                        Save.gear.Add(starter); Save.Save();
                    }
            Save.fightGear = Rules.Fight(Save.weapon, Save.armor, Save.gearBonus);
            if (!Save.flags.Contains("gotPaste"))
            {   // the castle's old food: a few tins of Nutrient Paste wait in your chest (old saves get them too)
                Save.flags.Add("gotPaste");
                for (int i = 0; i < Dishes.StartingPaste; i++) S.dishes.Add(Dishes.Paste);
                Save.Save();
            }
            int seed = diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1;
            Dice = new Mulberry32Dice(seed);
            var hotText = Resources.Load<TextAsset>("Scenes/hotspots");
            hots = hotText != null ? (Dictionary<string, object>)Json.Parse(hotText.text) : new Dictionary<string, object>();
            iconNames = hots.TryGetValue("icons", out var ic) ? ((List<object>)ic).Cast<string>().ToList() : new List<string>();
            iconAtlas = Resources.Load<Texture2D>("Scenes/icons");
            BuildCanvas(seed);
            var go = Pending; Pending = null;
            if (SparringBattle.ReturnScene == SceneName) { BackFromBattle(); return; }
            if (FarluckView.Finished != null) { var r = FarluckView.Finished; FarluckView.Finished = null; BackFromFarluck(r); return; }
            if (Save.farluckTrip != null && !string.IsNullOrEmpty(Save.farluckTrip.type))
            {   // the game closed partway through a trip: what was saved after the last section comes home
                BackFromFarluck(Save.farluckTrip.ToResult());
                return;
            }
            ShowHall();
            if (!string.IsNullOrEmpty(go) && go != "close") Route(go);
        }

        static TextAsset Load(ref TextAsset field, string path)
        {
#if UNITY_EDITOR
            if (field == null) field = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path);
#endif
            if (field == null) field = LightKeeper.Game.UI.GameData.Get(path);
            if (field == null) throw new InvalidOperationException("CastleHub needs " + path);
            return field;
        }

        void BuildCanvas(int seed)
        {
            if (canvas != null) Ui.Kill(canvas.gameObject);
            canvas = Ui.MakeCanvas("Castle Comet", Camera.main, 100);
            root = (RectTransform)canvas.transform;
            var back = Ui.Raw(root, "Night", Ui.Radial(Ui.Hex("#1d2346"), Ui.Hex("#0c0f1f"), .3f, .2f)); Ui.Stretch(back.rectTransform);

            // the painted hall or room fills the screen; the other screens (building, loadout, minigames) sit on one card
            stage = Ui.Box(root, "Stage"); Ui.Stretch(stage);
            var shade = Ui.Raw(root, "Card shadow", Ui.SoftGlow(new Color(0, 0, 0, .8f))); shade.raycastTarget = false; cardShadow = shade.rectTransform;
            mainHolder = Ui.RoundBox(root, "Main", new Color(Hall.r, Hall.g, Hall.b, .9f)); mainHolder.anchorMin = new Vector2(.5f, 0); mainHolder.anchorMax = new Vector2(.5f, 1);
            mainHolder.pivot = new Vector2(.5f, .5f); mainHolder.sizeDelta = new Vector2(1120, 0); mainHolder.offsetMin = new Vector2(-560, DockH + 12); mainHolder.offsetMax = new Vector2(560, -70);
            main = Ui.Scroll(mainHolder, "Scroll", new RectOffset(36, 28, 26, 26), 12, out mainScroll); Ui.Stretch((RectTransform)main.parent, 0, 4, 0, 4);
            cardRing = Look.Edge(mainHolder, Look.DeepGold); Look.Edge(mainHolder, new Color(Look.Gold.r, Look.Gold.g, Look.Gold.b, .4f), 4);
            Canvas.willRenderCanvases -= FitCard; Canvas.willRenderCanvases += FitCard;

            // top center: the next thing to do, in one small pill
            hudNext = Ui.RoundBox(root, "Next", Void); Ui.Pin(hudNext, new Vector2(.5f, 1), new Vector2(0, -14), Vector2.zero);
            var nl = hudNext.gameObject.AddComponent<HorizontalLayoutGroup>(); nl.padding = new RectOffset(18, 18, 7, 9); nl.childControlWidth = nl.childControlHeight = true;
            Ui.Fit(hudNext); Look.Edge(hudNext, Look.DeepGold);

            // the dock along the bottom: the rooms on the left; the Satchel, the Journal, the day and your coins on the right
            var dock = Ui.Box(root, "Dock", Void); dock.anchorMin = new Vector2(0, 0); dock.anchorMax = new Vector2(1, 0); dock.pivot = new Vector2(.5f, 0); dock.sizeDelta = new Vector2(0, DockH); dock.anchoredPosition = Vector2.zero;
            // a gold rule along the top, with a faint second line under it (the double gold edge)
            foreach (var (y, c) in new[] { (0f, Look.DeepGold), (-4f, new Color(Look.Gold.r, Look.Gold.g, Look.Gold.b, .35f)) })
            { var dl = Ui.Box(dock, "Line", c); dl.anchorMin = new Vector2(0, 1); dl.anchorMax = new Vector2(1, 1); dl.pivot = new Vector2(.5f, 1); dl.sizeDelta = new Vector2(0, y == 0 ? 2 : 1); dl.anchoredPosition = new Vector2(0, y); dl.GetComponent<Image>().raycastTarget = false; }
            var dr = Ui.HBox(dock, 6, new RectOffset(14, 16, 8, 8)); Ui.Stretch(dr);
            dockRooms = Ui.HBox(dr, 4, new RectOffset(0, 0, 0, 0));
            var gap = Ui.Box(dr, "Gap"); Ui.Size(gap).flexibleWidth = 1;
            DockButton(dr, "Satchel", () => Drawer("satchel"), () => DrawerOpen == "satchel");
            DockButton(dr, "Journal", () => Drawer("journal"), () => DrawerOpen == "journal");
            topInfo = Ui.HBox(dr, 12, new RectOffset(14, 4, 0, 0));

            // the drawer: a solid panel on the right, above the dock, with the satchel or the Journal
            drawer = Ui.RoundBox(root, "Drawer", Hall); drawer.anchorMin = new Vector2(1, 0); drawer.anchorMax = new Vector2(1, 1); drawer.pivot = new Vector2(1, .5f);
            drawer.offsetMin = new Vector2(-470, DockH + 12); drawer.offsetMax = new Vector2(-16, -70);
            Look.Frame(drawer);
            var dh = Ui.HBox(drawer, 8, new RectOffset(20, 12, 12, 0)); dh.anchorMin = new Vector2(0, 1); dh.anchorMax = new Vector2(1, 1); dh.pivot = new Vector2(.5f, 1); dh.sizeDelta = new Vector2(0, 52);
            drawerTitle = Ui.Label(dh, "", 22, Comet, FontStyle.Bold); Ui.Size(drawerTitle, 370);
            var (xb, xc, _) = Ui.Button(dh, "Close", new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => Drawer(null), new RectOffset(10, 10, 2, 4));
            Ui.Label(xc, "✕", 20, Soft, FontStyle.Bold, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            var dv = Ui.Box(drawer, "Body"); Ui.Stretch(dv, 0, 8, 0, 56);
            side = Ui.Scroll(dv, "Scroll", new RectOffset(18, 18, 0, 14), 8, out sideScroll); Ui.Stretch((RectTransform)side.parent);
            drawer.gameObject.SetActive(false);

            Box = gameObject.GetComponent<DialogBox>() ?? gameObject.AddComponent<DialogBox>();
            var state = Save.DialogState(); if (S.farluckDone) state.Flags.Add("farluckDone"); if (S.caveDone) state.Flags.Add("caveDone");
            Box.Build(canvas, new DialogRunner(Talk, state, new Mulberry32Dice(seed ^ 0x5bd1e995), () => HeroBuild.Stats(Story, Save.Sheet()).C));
            Box.BottomInset = DockH + 14;   // (the answers now rest under the bubble; kept for screens that place things above the dock)
            Box.HeroSkin = () => Save.skin;
            Box.Exit += OnExit;
            Box.Closed += OnTalkClosed;
            Box.Runner.Checked += (who, d, charm, dc, ok) => { if (ok && who == "shnee") { S.AddM("stone", 2); Keep(); } };
        }

        void Keep() { Save.Take(Box.Runner.State); Save.fightGear = Rules.Fight(Save.weapon, Save.armor, Save.gearBonus); Save.Save(); RefreshTop(); }
        /// <summary>A gear piece's name with its bonus, "Stringbow +1".</summary>
        string GearName(LightKeeper.Core.Castle.GearInfo g) => $"{g.Name} +{CastleRules.BonusOf(Save.gearBonus, g.Id)}";

        // ================================================================ talking
        public void OpenTalk(string who, string key = "start") { Keep(); Box.Open(who, key); }
        void CloseTalk() { if (Box.IsOpen) Box.Close(); }

        void OnTalkClosed() { Keep(); RefreshSide(); }

        /// <summary>Opens a drawer ("satchel" or "journal"), or closes it (null, or the one already open).</summary>
        public void Drawer(string which)
        {
            DrawerOpen = which == DrawerOpen ? null : which;
            drawer.gameObject.SetActive(DrawerOpen != null);
            if (DrawerOpen != null) { drawer.SetAsLastSibling(); sideScroll.verticalNormalizedPosition = 1; }
            RefreshSide();
        }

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
                case "openchest": OpenChest(); return;
                case "trip":
                    if (!S.farluckDone && !Save.Armed)
                    {   // you gear up from your chest before the first trip
                        OpenChest(); Box.ShowToast("Wexler: \"Gear up first! Your weapon and armor are in your chest in the Barracks.\""); return;
                    }
                    if (S.farluckDone) ShowTrip(); else StartFarluck(false); return;
                case "avatar": Mirror(); return;
                case "redo": StartFarluck(S.anchors.Contains(FarluckHearth)); return;   // back down after a knockout
            }
            Box.ShowToast("That isn't in Unity yet: " + go);
        }

        public void DoRest()
        {
            if (!Rules.CanRest) { Box.ShowToast("Not yet. Farluck Farm needs you first: you can rest once Cecil's story is done."); return; }
            bool wasOpen = Rules.CavesOpen;
            int grown = Rules.Rest(out int wilted); Keep();
            var msg = CastleRules.RestMessage(S.day, grown, wilted);
            // the next mission is named only on the morning it opens (N8, Dec 2)
            if (!wasOpen && Rules.CavesOpen && !S.caveDone) msg += " " + CastleRules.CavesOpenNews;
            Box.ShowToast(msg);
            if (Screen == "farm") ShowFarm(); else RefreshSide();
        }

        // ================================================================ layout helpers
        void Clear(string screen, string room = null)
        {
            Screen = screen; hallView = null; Ui.Clear(main); Ui.Clear(stage); mainScroll.verticalNormalizedPosition = 1;
            mainHolder.gameObject.SetActive(true);
            if (room != null) RoomId = room;
            Backdrop(screen == "trip" ? "yard" : screen == "build" || screen == "choose" ? "hall" : RoomId ?? "hall");
            RefreshSide();
        }

        /// <summary>Each room's own color, for its card's edge, its name and the glow behind it.</summary>
        static Color Accent(string key) => key switch
        {
            "scrap" => Ui.Hex("#d9915a"), "farm" => Leaf, "kitchen" => Ui.Hex("#f0a65a"), "barracks" => Frost, "training" => Ember, "yard" => Frost, _ => Comet,
        };

        /// <summary>Behind a card (a minigame, the loadout, building): the room's painting, blurred and dimmed, with a glow in its color.</summary>
        void Backdrop(string key)
        {
            var accent = Accent(key);
            if (cardRing != null) cardRing.color = new Color(accent.r, accent.g, accent.b, .45f);
            if (Screen == "room" || Screen == "hall" || Screen == "yard") return;   // those draw the painting itself
            var paint = key == "farm" && S.Level("farm") >= 3 ? "farm-stream" : key;
            var tex = Resources.Load<Texture2D>(key == "hall" ? "Scenes/hall" : "Scenes/room-" + paint);
            if (tex == null) tex = Resources.Load<Texture2D>("Scenes/hall");
            if (tex == null) return;
            int soft = Mathf.RoundToInt(200 * Mathf.Max(1, (float)tex.width / tex.height / (16f / 9)));   // the same blur on screen for a wide painting (the hall)
            var art = Ui.Raw(stage, "Backdrop", Ui.Blurred(tex, soft)); art.raycastTarget = false; Ui.Stretch(art.rectTransform);
            var fit = art.gameObject.AddComponent<AspectRatioFitter>(); fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent; fit.aspectRatio = (float)tex.width / tex.height;
            var dim = Ui.Raw(stage, "Dim", Ui.Vertical(new Color(Void.r, Void.g, Void.b, .25f), new Color(Void.r, Void.g, Void.b, .6f))); dim.raycastTarget = false; Ui.Stretch(dim.rectTransform);
            var edge = Ui.Raw(stage, "Vignette", Ui.Radial(new Color(Void.r, Void.g, Void.b, 0), new Color(Void.r, Void.g, Void.b, .6f), .5f, .5f)); edge.raycastTarget = false; Ui.Stretch(edge.rectTransform);
            var glow = Ui.Raw(stage, "Glow", Ui.SoftGlow(new Color(accent.r, accent.g, accent.b, .2f))); glow.raycastTarget = false; Ui.Stretch(glow.rectTransform, -120, -80, -120, -80);
        }

        /// <summary>Before each draw: the card is as tall as what's on it (scrolling only past the screen), centered above the dock, with its shadow.</summary>
        void FitCard()
        {
            if (mainHolder == null || cardShadow == null || root == null) { Canvas.willRenderCanvases -= FitCard; return; }
            bool on = mainHolder.gameObject.activeSelf;
            if (cardShadow.gameObject.activeSelf != on) cardShadow.gameObject.SetActive(on);
            if (!on) return;
            float avail = root.rect.height - (DockH + 12) - 76;
            float h = Mathf.Clamp(main.rect.height + 8, 160, avail), y0 = DockH + 12 + (avail - h) * .5f;
            var size = new Vector2(1120, h);
            mainHolder.anchorMin = mainHolder.anchorMax = mainHolder.pivot = new Vector2(.5f, 0);
            if (mainHolder.sizeDelta != size) mainHolder.sizeDelta = size;
            if (mainHolder.anchoredPosition.y != y0) mainHolder.anchoredPosition = new Vector2(0, y0);
            var ss = size * 1.12f + new Vector2(90, 90);
            cardShadow.anchorMin = cardShadow.anchorMax = new Vector2(.5f, 0); cardShadow.pivot = new Vector2(.5f, .5f);
            cardShadow.sizeDelta = ss; cardShadow.anchoredPosition = new Vector2(0, y0 + h / 2 - 12);
        }

        public Button Btn(Transform parent, string text, Action click, bool primary = false, bool on = true, int size = 15, string icon = null)
        {
            var (b, content, btn) = Ui.Button(parent, text, Stone, Line, click, new RectOffset(icon != null ? 10 : 18, 18, icon != null ? 5 : 8, icon != null ? 6 : 9));
            Look.Pill(b, primary);
            if (icon != null) ItemArt.Icon(content, icon, size + 13);
            var t = Ui.Label(content, text, size, Look.PillInk(primary), FontStyle.Bold, TextAnchor.MiddleCenter); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!on) { btn.interactable = false; foreach (var g in b.GetComponentsInChildren<Graphic>()) { var c = g.color; c.a *= .45f; g.color = c; } }
            return btn;
        }

        /// <summary>Gives a Ui.Button rounded corners, and a rounded edge in color edge (none when null) in place of its square one.</summary>
        static void Round(RectTransform b, Color? edge)
        {
            var face = b.GetComponent<Image>(); face.sprite = Ui.Rounded; face.type = Image.Type.Sliced;
            var square = b.Find("Edge"); if (square != null) { square.gameObject.SetActive(false); Ui.Kill(square.gameObject); }
            if (edge.HasValue) Ui.RoundEdge(b, edge.Value);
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

        /// <summary>A painted room, full width (the 800 x 300 scene drawn 1536 wide) in the middle of the screen, with soft dark edges.</summary>
        RectTransform SceneBox(string key, out RectTransform layer)
        {
            mainHolder.gameObject.SetActive(false);
            const float W = 1536, H = W * 300 / 800;
            var frame = Ui.Box(stage, "Scene " + key, Ui.Hex("#17120e")); Ui.Pin(frame, new Vector2(.5f, .5f), new Vector2(0, DockH / 2 - 8), new Vector2(W, H));
            var paint = key == "farm" && S.Level("farm") >= 3 ? "farm-stream" : key; // the spring channel runs once it is dug
            var img = Ui.Raw(frame, "Painting", Resources.Load<Texture2D>("Scenes/room-" + paint)); Ui.Stretch(img.rectTransform);
            if (img.texture == null) Debug.LogWarning("No painted room " + key + ". Rebake with tools/make_scene_art.mjs.");
            SoftEdges(frame);
            layer = Ui.Box(frame, "Layer"); Ui.Pin(layer, new Vector2(0, 1), Vector2.zero, new Vector2(800, 300)); layer.localScale = new Vector3(W / 800, W / 800, 1);
            return frame;
        }

        /// <summary>Fades a scene's top and bottom into the night, so it doesn't sit in a hard box.</summary>
        void SoftEdges(RectTransform frame)
        {
            void Fade(bool top)
            {
                var clear = new Color(Void.r, Void.g, Void.b, 0);
                var f = Ui.Raw(frame, top ? "Fade top" : "Fade bottom", Ui.Vertical(top ? Void : clear, top ? clear : Void));
                var r = f.rectTransform; r.anchorMin = new Vector2(0, top ? 1 : 0); r.anchorMax = new Vector2(1, top ? 1 : 0); r.pivot = new Vector2(.5f, top ? 1 : 0);
                r.sizeDelta = new Vector2(0, 46); r.anchoredPosition = Vector2.zero; f.raycastTarget = false;
            }
            Fade(true); Fade(false);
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

        /// <summary>A clickable spot over a scene. On hover the thing grows a little (N8, Nov 19): a person scales up from their feet;
        /// a thing painted into the room is lifted out of the painting (a soft-edged copy of that patch) and magnified.</summary>
        void Hotspot(RectTransform layer, string label, float x, float y, float w, float h, Action click, Image figure = null)
        {
            var spot = Ui.Box(layer, "Hot " + label); Ui.Pin(spot, new Vector2(0, 1), new Vector2(x - 18, -(y - 14)), new Vector2(w + 36, h + 28));
            spot.pivot = new Vector2(0, 1); spot.anchoredPosition = new Vector2(x - 18, -(y - 14));
            // the click area: clear, on top
            var hit = spot.gameObject.AddComponent<Image>(); hit.color = new Color(0, 0, 0, 0);
            var btn = spot.gameObject.AddComponent<Button>(); btn.transition = Selectable.Transition.None; btn.targetGraphic = hit; btn.onClick.AddListener(() => click());
            var zoom = spot.gameObject.AddComponent<HoverZoom>();
            if (figure != null) zoom.Init(figure.rectTransform, 1.03f);
            else
            {
                var paint = layer.parent != null ? layer.parent.Find("Painting")?.GetComponent<RawImage>() : null;
                if (paint != null && paint.texture != null)
                {   // the patch of painting under the spot, drawn over it and scaled up from its middle; made on first hover
                    var lift = Ui.Raw(layer, "Lift " + label, null); lift.raycastTarget = false;
                    var lr = lift.rectTransform; lr.anchorMin = lr.anchorMax = new Vector2(0, 1); lr.pivot = new Vector2(.5f, .5f); lr.sizeDelta = spot.sizeDelta;
                    lr.anchoredPosition = spot.anchoredPosition + new Vector2(spot.sizeDelta.x / 2, -spot.sizeDelta.y / 2); lr.SetAsFirstSibling();
                    var uv = new Rect((x - 18) / 800f, 1 - (y - 14 + h + 28) / 300f, (w + 36) / 800f, (h + 28) / 300f);
                    zoom.Init(lr, 1.04f, lift, () => { if (lift.texture == null) lift.texture = Ui.FeatheredCrop(paint.texture, uv); });
                }
            }
            // the name tag: the layer is scaled up to fit the screen, so draw the words at their real size and scale the tag back down (no blur)
            float k = Mathf.Max(1, layer.localScale.x);
            var tag = Ui.RoundBox(spot, "Name", Void); tag.anchorMin = tag.anchorMax = new Vector2(.5f, 1); tag.pivot = new Vector2(.5f, 0); tag.anchoredPosition = new Vector2(0, 2);
            tag.localScale = new Vector3(1 / k, 1 / k, 1);
            var tl = tag.gameObject.AddComponent<HorizontalLayoutGroup>(); tl.padding = new RectOffset(Mathf.RoundToInt(9 * k), Mathf.RoundToInt(9 * k), Mathf.RoundToInt(3 * k), Mathf.RoundToInt(4 * k)); tl.childControlWidth = tl.childControlHeight = true; Ui.Fit(tag);
            var tt = Ui.Label(tag, label, Mathf.RoundToInt(11 * k), Ink, FontStyle.Bold); tt.horizontalOverflow = HorizontalWrapMode.Overflow; tag.GetComponent<Image>().raycastTarget = false;
            tag.gameObject.SetActive(false);
            var tr = spot.gameObject.AddComponent<EventTrigger>();
            void On(EventTriggerType t, float a) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => { zoom.Hover(a > 0); tag.gameObject.SetActive(a > 0); if (a > 0) spot.SetAsLastSibling(); }); tr.triggers.Add(e); }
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
                var fig = Figure(layer, Folk(who), x, y, s, (bool)f["flip"]);
                if (act.TryGetValue((string)f["btn"], out var a)) Hotspot(layer, (string)f["label"], x - 34 * s, y - 120 * s, 68 * s, 124 * s, a, fig);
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

        // ================================================================ the dock, the next-step pill and the drawers
        void RefreshTop()
        {
            if (topInfo == null) return;
            Ui.Clear(topInfo);
            Words(topInfo, $"Day <b>{S.day}</b>", 14, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            Words(topInfo, $"<color=#f0c04f><b>{S.coins}</b></color> Icosa Coins", 14, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            Words(topInfo, $"<b>{S.shards}</b> Crit Shards", 14, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Clear(hudNext);
            var nt = Words(hudNext, "<color=#f0c04f>Next</color>   " + Rules.NextStep(false, Save.ability3 >= 0, Save.Armed), 14, Ink);
            Ui.Size(nt, Mathf.Min(760, nt.preferredWidth + 2));
            Ui.Clear(dockRooms); dockMarks.Clear();
            DockButton(dockRooms, "Hall", () => { CloseTalk(); ShowHall(); }, () => Screen == "hall");
            DockButton(dockRooms, "Courtyard", () => { CloseTalk(); ShowCourtyard(); }, () => Screen == "yard" || Screen == "trip");
            foreach (var r in Data.Rooms.Select(r => Rules.Room(r.Id)).Where(r => Rules.PlotState(r) == CastleRules.Built))
            {
                var id = r.Id; var name = r.Section ? Data.Section(S.SectionOn(id))?.Name ?? r.Name : r.Name;
                DockButton(dockRooms, name, () => { CloseTalk(); ShowRoom(id); }, () => RoomId == id && Screen != "hall" && Screen != "yard" && Screen != "trip");
            }
            var open = Data.Rooms.Select(r => Rules.Room(r.Id)).Where(r => Rules.PlotState(r) == CastleRules.Buildable).ToList();
            if (open.Count > 0)
            {
                var first = open[0].Id;
                DockButton(dockRooms, open.Count > 1 ? $"+ Build ({open.Count})" : "+ Build", () => { CloseTalk(); ShowRoom(first); }, () => Screen == "build" || Screen == "choose", true);
            }
            foreach (var m in dockMarks) m();
        }

        /// <summary>A dock button: plain text, gold when it's where you are (or the drawer that's open).</summary>
        void DockButton(Transform parent, string text, Action click, Func<bool> on, bool accent = false)
        {
            var (b, content, _) = Ui.Button(parent, text, new Color(0, 0, 0, 0), new Color(0, 0, 0, 0), () => { click(); foreach (var m in dockMarks) m(); }, new RectOffset(14, 14, 9, 10));
            var img = b.GetComponent<Image>(); img.sprite = Ui.Rounded; img.type = Image.Type.Sliced;
            var edge = Look.Edge(b, new Color(0, 0, 0, 0));
            var t = Ui.Label(content, text, 15, Ink, FontStyle.Bold, TextAnchor.MiddleCenter); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            bool hot = false;
            void Mark()
            {   // the room you're in is a gold pill; the others light a gold edge on hover
                if (b == null) return; bool o = on();
                img.color = o ? Look.Gold : hot ? Look.PillHot : new Color(1, 1, 1, 0);
                edge.color = o ? Look.DeepGold : hot ? Look.GoldHot : new Color(0, 0, 0, 0);
                t.color = o ? Look.ParchmentInk : accent ? Comet : Ink;
            }
            var tr = b.gameObject.AddComponent<UnityEngine.EventSystems.EventTrigger>();
            foreach (var (ev, h) in new[] { (UnityEngine.EventSystems.EventTriggerType.PointerEnter, true), (UnityEngine.EventSystems.EventTriggerType.PointerExit, false) })
            { var e = new UnityEngine.EventSystems.EventTrigger.Entry { eventID = ev }; bool hh = h; e.callback.AddListener(_ => { hot = hh; Mark(); }); tr.triggers.Add(e); }
            dockMarks.Add(Mark); Mark();
        }

        /// <summary>Redraws the dock, the next-step pill and the open drawer (after the satchel, the rooms or the story change).</summary>
        public void RefreshSide()
        {
            RefreshTop();
            if (side == null) return;
            Ui.Clear(side);
            if (DrawerOpen == "satchel") { drawerTitle.text = "Satchel"; Satchel(); }
            else if (DrawerOpen == "journal") { drawerTitle.text = "Journal"; Journal(); }
        }

        void Journal()
        {
            Eyebrow(side, "Clues");
            if (Save.clues.Count == 0) Words(side, "No clues yet. Some answers add one.", 14, Soft);
            foreach (var c in Save.clues) Words(side, "• " + c, 14, Ink);
            if (Save.warm.Count > 0)
            {
                Eyebrow(side, "Warmed to you");
                foreach (var w in Save.warm)
                {
                    Words(side, Talk.People.TryGetValue(w, out var p) ? p.Name : w, 15, Leaf, FontStyle.Bold);
                    if (Data.Perks.TryGetValue(w, out var perk)) Words(side, perk, 13, Soft);
                }
            }
        }

        /// <summary>Why a plot can't be opened yet, as a toast.</summary>
        void PlotNote(string text) => Box.ShowToast(text);

        void Satchel()
        {
            Words(side, "Discovered: " + string.Join(", ", Data.Tiers.Where(t => t.Tier <= S.tier).Select(t => t.Region)) + ". Dark shapes are items you find in later regions of Talus.", 13, Soft);
            Group("Building", "for rooms and Trades", new[] { "stone", "wood", "taroil", "skin" }, S.M);
            Group("Ores", "for Metal Melting", Data.Colors.Select(c => "ore" + c), S.M);
            Group("Plasmas", "only found on Talus", Data.Colors.Select(c => "plasma" + c), S.M);
            Group("Trade goods", "Bone Bender and more", new[] { "bone", "lyr" }, S.M);
            Group("Seeds", "plant on the Farm", Data.Crops.Select(c => c.Key), S.Seeds);
            Group("Crops", "cook in the Kitchen", Data.Crops.Select(c => c.Key), S.Crop);

            Eyebrow(side, "Demo only");
            Words(side, "Quests aren't built yet, so these stand in for exploring Talus.", 13, Soft);
            var demo = Row(side, 400, 6);
            if (S.tier + 1 < Data.Tiers.Count) { var nt = Data.Tiers[S.tier + 1]; Btn(demo, $"Discover {nt.Region} (Tier {nt.Tier})", () => { Rules.Discover(S.tier + 1); Keep(); Box.ShowToast($"Discovered {nt.Region}! New items unlocked, with a few to start."); Redraw(); }, false, true, 13); }
            Btn(demo, "Unlock everything and fill the satchel", () =>
            {
                for (int t = S.tier + 1; t < Data.Tiers.Count; t++) Rules.Discover(t);
                foreach (var c in Data.Crops) { S.SetSeeds(c.Key, S.Seeds(c.Key) + 3); S.SetCrop(c.Key, S.Crop(c.Key) + 3); }
                foreach (var m in Data.Mats) S.AddM(m.Key, 5);
                Keep(); Redraw();
            }, false, true, 13);
        }

        void Group(string title, string note, IEnumerable<string> keys, Func<string, int> count)
        {
            bool open = openGroups.Contains(title);
            var (b, content, _) = Ui.Button(side, title, Hall, Line, () => { if (!openGroups.Remove(title)) openGroups.Add(title); RefreshSide(); }, new RectOffset(8, 8, 5, 5)); Round(b, Line);
            content.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            Ui.Label(content, (open ? "▾ " : "▸ ") + title, 14, Ink, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
            Ui.Label(content, note, 12, Soft).horizontalOverflow = HorizontalWrapMode.Overflow;
            if (!open) return;
            var grid = Row(side, 400, 6);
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
        const float HallGap = 280, HallStart = 220, Floor = 330, ViewW = 1536, ViewH = 640;
        static float hallX = -1;
        RectTransform hallView, hallWorld, hero, heroBody, prompt;
        Text promptText; Button enterBtn; Text enterText;
        int walkDir, face = 1; float? targetX; string targetId, near; float walkT;
        float HallW => HallStart * 2 + (Data.HallOrder.Count - 1) * HallGap;
        float Spot(string id) => HallStart + Data.HallOrder.IndexOf(id) * HallGap;

        public void ShowHall()
        {
            Clear("hall"); mainHolder.gameObject.SetActive(false); RoomId = null;
            if (hallX < 0) hallX = Spot("barracks");
            hallView = Ui.Box(stage, "Hall", Ui.Hex("#0b0e1c")); Ui.Pin(hallView, new Vector2(.5f, .5f), new Vector2(0, DockH / 2 - 8), new Vector2(ViewW, ViewH));
            hallView.gameObject.AddComponent<RectMask2D>();
            float k = ViewH / 400f;
            hallWorld = Ui.Box(hallView, "World"); Ui.Pin(hallWorld, new Vector2(0, 1), Vector2.zero, new Vector2(HallW, 400)); hallWorld.localScale = new Vector3(k, k, 1);
            var bg = Ui.Raw(hallWorld, "Hall", Resources.Load<Texture2D>("Scenes/hall")); Ui.Stretch(bg.rectTransform);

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

            prompt = Ui.RoundBox(hallWorld, "Prompt", Comet); var pv = prompt.gameObject.AddComponent<HorizontalLayoutGroup>(); pv.padding = new RectOffset(12, 12, 4, 5);
            prompt.gameObject.AddComponent<Button>().onClick.AddListener(() => Enter(near));
            pv.childControlWidth = pv.childControlHeight = true; Ui.Fit(prompt); prompt.anchorMin = prompt.anchorMax = new Vector2(0, 1); prompt.pivot = new Vector2(.5f, 0);
            promptText = Ui.Label(prompt, "", 15, Void, FontStyle.Bold); promptText.horizontalOverflow = HorizontalWrapMode.Overflow;
            prompt.gameObject.SetActive(false);
            SoftEdges(hallView);
            // a quiet hint, and arrows at the sides to hold for walking
            var hint = Ui.Label(stage, "A / D to walk  ·  Enter to go in  ·  or click a door", 13, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
            Ui.Pin(hint.rectTransform, new Vector2(.5f, 0), new Vector2(0, DockH + 14), new Vector2(600, 20));
            Hold(WalkArrow(-1), -1); Hold(WalkArrow(1), 1);
            near = "-"; targetX = null;
            StepHall(0);
        }

        /// <summary>A rounded arrow at the side of the hall: hold it to walk.</summary>
        Button WalkArrow(int d)
        {
            var (b, content, btn) = Ui.Button(stage, d < 0 ? "Walk left" : "Walk right", Void, new Color(0, 0, 0, 0), null, new RectOffset(0, 0, 0, 0));
            var img = b.GetComponent<Image>(); img.sprite = Ui.Rounded; img.type = Image.Type.Sliced;
            Ui.Pin(b, new Vector2(d < 0 ? 0 : 1, .5f), new Vector2(d * -22, DockH / 2 - 8), new Vector2(46, 64));
            Ui.Label(content, d < 0 ? "‹" : "›", 40, Comet, FontStyle.Bold, TextAnchor.MiddleCenter);
            return btn;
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
            float k = ViewH / 400f, viewW = ViewW / k;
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
            if (id != RoomId || Screen != "room") extra = "";   // a card (chest, plans, a section's list) only stays open in its own room
            var st = Rules.PlotState(r);
            if (id != "barracks" && st == CastleRules.Open) { ShowHall(); PlotNote(r.HasCost ? $"{r.Name}: build the {Rules.Room(r.Needs).Name} first." : r.Text); return; }
            if (r.Section) { if (st == CastleRules.Built) ShowSection(r); else ShowChoose(r); return; }
            if (st == CastleRules.Buildable) { ShowBuild(r); return; }
            if (id != "barracks") extra = "";
            Clear("room", id);
            var who = r.Who; var tk = r.Talk ?? who;
            var acts = new Dictionary<string, Action>
            {
                ["talk"] = () => OpenTalk(tk), ["play"] = () => StartGame(r.Game), ["spar"] = Spar,
                ["rest"] = DoRest, ["chest"] = () => { if (extra == "chest") { extra = ""; ShowRoom("barracks"); } else OpenChest(); },
                ["table"] = () => { extra = extra == "table" ? "" : "table"; ShowRoom("barracks"); }, ["mirror"] = Mirror, ["loadoutBtn"] = ShowLoadout,
            };
            SceneBox(id, out var layer); SceneSpots(layer, id, acts);
            RoomTitle(r.Name);
            if (id == "barracks" && extra == "chest") Card("Storage chest", Chest);
            if (id == "barracks" && extra == "table") Card("Plans on the table", PlansTable);
            if (who != "you" && !Box.Runner.State.Met.Contains(tk)) OpenTalk(tk);
        }

        /// <summary>The room's name at the top left of the painting.</summary>
        void RoomTitle(string name)
        {
            var t = Ui.Label(stage, name, 30, Comet, FontStyle.Bold); t.horizontalOverflow = HorizontalWrapMode.Overflow;
            var sh = t.gameObject.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, .8f); sh.effectDistance = new Vector2(2, -2);
            Ui.Pin(t.rectTransform, new Vector2(0, 1), new Vector2(26, -18), new Vector2(600, 40));
        }

        /// <summary>A solid card over the room (the chest, the plans, a section's list), with a close button.</summary>
        void Card(string title, Action<RectTransform> fill, float width = 900)
        {
            var shade = Ui.Box(stage, "Shade", new Color(Void.r, Void.g, Void.b, .5f)); Ui.Stretch(shade);
            shade.gameObject.AddComponent<Button>().onClick.AddListener(() => { extra = ""; Redraw(); });
            var card = Ui.RoundBox(stage, "Card " + title, Hall); Ui.Pin(card, new Vector2(.5f, .5f), new Vector2(0, DockH / 2), new Vector2(width, 0));
            Look.Frame(card);
            var v = card.gameObject.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(26, 26, 18, 22); v.spacing = 10; v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            card.gameObject.AddComponent<ContentSizeFitter>().verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            var head = Ui.HBox(card, 8, new RectOffset(0, 0, 0, 0));
            var ht = Heading(head, title, 22); Ui.Size(ht).flexibleWidth = 1;
            Btn(head, "Close", () => { extra = ""; Redraw(); }, false, true, 13);
            fill(card);
        }

        /// <summary>The chest: your gear and dishes. Click a weapon or armor to wear it, a dish to pack it in an Item slot (and back).</summary>
        void Chest(RectTransform main)
        {
            Words(main, "Click a weapon or armor to wear it. Click a dish to pack it in an Item slot for your next trip. Materials and seeds are in your Satchel.", 14, Soft);
            // What you wear and pack comes out of the chest (N8, Nov 20): it shows in the Wearing row above, and goes back in when you take it off.
            var worn = new List<(string icon, string name, string note, bool on, Action use)>();
            var things = new List<(string icon, string name, string note, bool on, Action use)>();
            string Does(LightKeeper.Core.Castle.GearInfo g, string id) => g.Slot == "weapon" ? $"+{CastleRules.BonusOf(Save.gearBonus, id)} damage" : $"+{CastleRules.BonusOf(Save.gearBonus, id)} Defense";
            foreach (var slot in new[] { "weapon", "armor" })
            {
                var id = slot == "weapon" ? Save.weapon : Save.armor; var g = id == null ? null : Data.Gear(id);
                if (g == null) { worn.Add((null, slot == "weapon" ? "No weapon" : "No armor", slot == "weapon" ? "Pick one from the chest" : "Pick some from the chest", false, null)); continue; }
                worn.Add((id, GearName(g), slot == "weapon" ? $"Wielding · {Does(g, id)}" : $"Wearing · {Does(g, id)} · click to take off", true, () =>
                {
                    if (slot == "weapon") { Box.ShowToast("Pick another weapon from the chest to swap."); return; }
                    Save.armor = null; Box.ShowToast($"You fold the {g.Name} back into the chest."); Keep(); Redraw();
                }));
            }
            for (int i = 0; i < S.ready.Count; i++)
            {
                var r = S.ready[i]; int slot = i;
                if (r.Empty) { worn.Add((null, $"Item {i + 1}", "Empty · click a dish", false, null)); continue; }
                worn.Add((r.name, r.name, $"x{r.n} · Item {i + 1} · click to unpack", true, () => { Rules.Unready(slot); Keep(); Redraw(); }));
            }
            foreach (var id in Save.gear.Distinct())
            {
                var g = Data.Gear(id); if (g == null) continue;
                var gid = id; bool weapon = g.Slot == "weapon";
                if (weapon ? Save.weapon == id : Save.armor == id) continue;   // it's on you, not in the chest
                things.Add((id, GearName(g), weapon ? $"Weapon · {Does(g, id)} · click to wield" : $"Armor · {Does(g, id)} · click to wear", false, () =>
                {
                    var was = weapon ? Save.weapon : Save.armor; var old = was == null ? null : Data.Gear(was);
                    if (weapon) { Save.weapon = gid; Box.ShowToast(old == null ? $"You take out the {g.Name}. It's yours to swing now." + (S.farluckDone ? "" : " Now go see Wexler in the Courtyard.") : $"You put the {old.Name} away and take the {g.Name}."); }
                    else { Save.armor = gid; Box.ShowToast(old == null ? $"You put on the {g.Name}." : $"You fold the {old.Name} into the chest and put on the {g.Name}."); }
                    Keep(); Redraw();
                }));
            }
            foreach (var grp in S.dishes.GroupBy(d => d))
            {
                var dish = grp.Key;
                things.Add((dish, dish, $"x{grp.Count()} · {Dishes.Effect(Data, dish)}", false, () =>
                {
                    int slot = S.ready.FindIndex(x => !x.Empty && x.name == dish);
                    if (slot < 0) slot = S.ready.FindIndex(x => x.Empty);
                    if (slot < 0) { Box.ShowToast("Both Item slots are full. Click one to unpack it first."); return; }
                    if (S.ready[slot].n >= CastleRules.ReadyStack) { Box.ShowToast($"Item {slot + 1} holds {CastleRules.ReadyStack} already."); return; }
                    Rules.SetReady(slot, dish, CastleRules.ReadyStack);
                    Keep(); Box.ShowToast($"{dish} goes in Item slot {slot + 1}."); Redraw();
                }));
            }
            void Cells(RectTransform grid, List<(string icon, string name, string note, bool on, Action use)> list, int spaces)
            {
                for (int i = 0; i < Math.Max(spaces, list.Count); i++)
                {
                    if (i >= list.Count || list[i].icon == null && list[i].use == null)
                    {
                        // an empty space (a Wearing slot that's empty still says what goes there)
                        var e = Ui.RoundBox(grid, "Space", new Color(Stone.r, Stone.g, Stone.b, .7f)); Ui.Size(e, 206, 64);
                        var ev = Ui.VBox(e, 1, new RectOffset(10, 10, 8, 8), TextAnchor.MiddleCenter); Ui.Stretch(ev);
                        Ui.Label(ev, i < list.Count ? list[i].name : "Empty", 12, i < list.Count ? Ink : Soft, i < list.Count ? FontStyle.Bold : FontStyle.Normal, TextAnchor.MiddleCenter);
                        if (i < list.Count) Ui.Label(ev, list[i].note, 11, Soft, FontStyle.Normal, TextAnchor.MiddleCenter);
                        continue;
                    }
                    var th = list[i];
                    var cell = Ui.RoundBox(grid, "Space", th.on ? Ui.Hex("#f3dc9a") : Ui.Hex("#e6d3a8")); Ui.Size(cell, 206, 64);
                    if (th.on) Ui.RoundEdge(cell, Comet);
                    var row = Ui.HBox(cell, 8, new RectOffset(8, 8, 6, 6), TextAnchor.MiddleLeft); Ui.Stretch(row);
                    if (ItemArt.Icon(row, th.icon, 46) == null) Ui.Size(Ui.Box(row, "No icon"), 46, 46);
                    var words = Ui.VBox(row, 1, new RectOffset(0, 0, 0, 0)); Ui.Size(words, 136);
                    Ui.Label(words, th.name, 13, Ui.Hex("#2b1d10"), FontStyle.Bold);
                    Ui.Label(words, th.note, 11, Ui.Hex("#6a4a2a"));
                    var b = cell.gameObject.AddComponent<Button>(); b.targetGraphic = cell.GetComponent<Image>(); var use = th.use; b.onClick.AddListener(() => use());
                    var cs = b.colors; cs.highlightedColor = new Color(1.06f, 1.05f, 1.02f); cs.pressedColor = new Color(.9f, .88f, .84f); b.colors = cs;
                }
            }
            Ui.Label(main, "WEARING AND PACKED", 12, Comet, FontStyle.Bold);
            Cells(Row(main, 848, 8), worn, 0);
            Ui.Label(main, $"STORAGE CHEST · {things.Count} of 20 spaces", 12, Comet, FontStyle.Bold);
            Cells(Row(main, 848, 8), things, 20);
            Btn(Row(main), "Open your loadout", ShowLoadout, true);
        }

        void PlansTable(RectTransform main)
        {
            Words(main, "Bruxanna's plans: the Corridors of the Castle Comet. You choose which sections to build on the open plots.", 14, Soft);
            foreach (var c in Data.Corridors)
            {
                var row = Ui.HBox(main, 12, new RectOffset(4, 4, 2, 2), TextAnchor.UpperLeft);
                Ui.Size(Ui.Label(row, c.Name, 14, Ink, FontStyle.Bold), 220);
                Ui.Size(Ui.Label(row, c.Who, 14, Soft), 100);
                Ui.Size(Ui.Label(row, c.Text, 14, Ink), 360);
                var s = Rules.CorridorStatus(c);
                Ui.Size(Ui.Label(row, s, 14, s == "Built" ? Leaf : s == "You choose" ? Comet : Soft, FontStyle.Bold), 140);
            }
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
            Clear("build", r.Id);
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
            Clear("choose", r.Id);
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
            Clear("room", r.Id);
            var k = S.SectionOn(r.Id); var s = Data.Section(k); var tk = s.Talk ?? s.Who;
            var name = Talk.People.TryGetValue(s.Who, out var p) ? p.Name : s.Who;
            SceneBox(s.Who, out var layer);
            var fig = Figure(layer, KeeperArt.Cast(s.Who), 400, 262, 1.2f);
            Hotspot(layer, "Talk to " + name, 400 - 40, 262 - 144, 80, 148, () => OpenTalk(tk), fig);
            RoomTitle(s.Name);
            string list = k == "forge" ? "What Georgia can make" : k == "tavern" ? "Help out at the Tavern" : k == "boutique" ? "Crit Dice styles" : null;
            if (list != null)
            {   // the section's list, behind one button at the bottom of the painting
                var (lb, lc, _) = Ui.Button(stage, list, Comet, Comet, () => { extra = "list"; ShowSection(r); }, new RectOffset(18, 18, 9, 10)); Round(lb, null);
                lb.GetComponent<Image>().sprite = Ui.Rounded; lb.GetComponent<Image>().type = Image.Type.Sliced; Ui.Fit(lb);
                Ui.Label(lc, list, 15, Void, FontStyle.Bold).horizontalOverflow = HorizontalWrapMode.Overflow;
                Ui.Pin(lb, new Vector2(.5f, 0), new Vector2(0, DockH + 18), Vector2.zero);
            }
            if (extra == "list" && list != null) Card(list, c => SectionList(c, r, k, s, name), 980);
            if (!Box.Runner.State.Met.Contains(tk)) OpenTalk(tk);
        }

        void SectionList(RectTransform main, RoomInfo r, string k, SectionInfo s, string name)
        {
            if (k == "forge")
            {
                Eyebrow(main, $"What Georgia can make for a {Save.role}   (metal = any Ore, cloth = Skin)");
                Words(main, $"Your starting gear is +1. Georgia's is +2 and up: the better the ore she melts down, the bigger the bonus (Grerde +2, Abluza +3, Yemillow +4...). She can also temper gear you own with {CastleRules.TemperOre} Ore of one color. A weapon's bonus adds to its damage, armor's to your Defense.", 13, Soft);
                foreach (var g in Data.Forge.Where(g => g.Roles.Contains(Save.role)))
                {
                    var line = Ui.HBox(main, 12, new RectOffset(4, 4, 2, 2));
                    var nameCell = Ui.HBox(line, 6, new RectOffset(0, 0, 0, 0)); Ui.Size(nameCell, 210);
                    ItemArt.Icon(nameCell, g.Id, 28); Ui.Label(nameCell, g.Name, 15, Ink, FontStyle.Bold);
                    Ui.Size(Ui.Label(line, string.Join(", ", g.Cost.Select(c => $"{c.Value} {Rules.CostName(c.Key)}")), 14, Soft), 280);
                    int now = Rules.ForgeBonus(g); bool have = Save.gear.Contains(g.Id), can = Rules.CanMake(g);
                    string what = g.Slot == "weapon" ? $"+{now} damage, range {g.Range}{(g.Def != 0 ? $", +{g.Def} Defense" : "")}" : $"+{now} Defense";
                    Ui.Size(Ui.Label(line, can ? what : what.Replace($"+{now} ", "+2 and up "), 14, Ink), 230);
                    var gg = g;
                    void Forge(string label) => Btn(line, label, () =>
                    {
                        if (!Rules.Make(gg, Save.gear, Save.gearBonus)) return;
                        Keep(); Box.ShowToast($"Georgia hands you a shiny new {GearName(gg)}. \"Simple.\""); Redraw();
                    }, false, can, 13);
                    var ore = have ? Rules.TemperWith(g.Id, Save.gearBonus) : null;
                    if (!have) Forge($"Make (+{now})");
                    else if (ore != null) Btn(line, $"Temper (+{Rules.TemperBonus(ore)})", () =>
                    {
                        if (!Rules.Temper(gg.Id, Save.gear, Save.gearBonus)) return;
                        Keep(); Box.ShowToast($"Georgia tempers your {gg.Name}. It's {GearName(gg).Substring(gg.Name.Length + 1)} now. \"Better.\""); Redraw();
                    }, false, true, 13);
                    else Ui.Label(line, "Owned " + GearName(g).Substring(g.Name.Length + 1), 14, Leaf, FontStyle.Bold);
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
                Btn(Row(main), "Choose your Crit Dice", () => Mirror("dice"), true);
            }
        }

        // ================================================================ the Courtyard and Talus
        public void ShowCourtyard()
        {
            Clear("yard"); RoomId = null;
            SceneBox("yard", out var layer);
            Action station = () => { if (S.farluckDone) ShowTrip(); else OpenTalk("wexler", "mission"); };
            SceneSpots(layer, "yard", new Dictionary<string, Action> { ["tdown"] = station, ["tw"] = () => OpenTalk("wexler"), ["tb"] = () => OpenTalk("bruxanna") });
            RoomTitle("Courtyard");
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
            S.farluckDone = true; if (!S.built.Contains("scrap")) S.built.Add("scrap"); S.tier = Math.Max(S.tier, 1);   // the Scrap Yard opens after Farluck (N8, Nov 25)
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
            S.farluckQuestDone = true; S.questDoneDay = S.day; S.tier = Math.Max(S.tier, 1); S.SetSeeds("jeewa", S.Seeds("jeewa") + 2);
            var c = "The creek is still dry. Something upstream still holds the water back."; if (!Save.clues.Contains(c)) Save.clues.Add(c);
            return " Farluck Farm is safe: 2 Jeewa seeds and Cecil's family salve recipe come home with you.";
        }

        void BackFromFarluck(FarluckResult r)
        {
            Save.farluckTrip = null;   // the trip is home: the mid-trip save has done its job
            Unpack(r.Pack); S.returnShards = Math.Max(r.ReturnShards, r.Type == "ko" ? 1 : 0);
            foreach (var a in r.Anchors) if (!S.anchors.Contains(a)) S.anchors.Add(a);
            if (r.Type == "ko")
            {   // knocked out: everything done on the farm stays done, the Pack comes home, and Bruxanna or Wexler checks on you
                // with more paste before sending you back down to walk to the fight again (N8, Dec 2)
                foreach (var c in r.Clues) if (!Save.clues.Contains(c)) Save.clues.Add(c);
                var gifts = !S.farluckDone && r.Has("gifts") ? FarluckGifts(r) : "";
                FarluckProgress(r); Rules.GivePaste(); Keep();
                ShowRoom("barracks");
                Box.ShowToast(("You wake on your bed in the Barracks. " + gifts).Trim());
                OpenTalk(UnityEngine.Random.value < .5f ? "bruxanna" : "wexler", "hurt");
                return;
            }
            if (r.Type == "close")
            {
                FarluckProgress(r); Keep(); ShowCourtyard();
                Box.ShowToast(r.Via == "shard" ? "Your Return Shard cracks, and the Comet pulls you home. Farluck Farm still needs you." : r.Via == "save" ? "Back on the Comet. Everything you did on Farluck Farm is saved." : "Back on the Comet.");
                return;
            }
            foreach (var c in r.Clues) if (!Save.clues.Contains(c)) Save.clues.Add(c);
            bool first = !S.farluckDone;
            var msg = (r.Via == "hearth" ? "You step out of Cecil's hearth glow and onto the Comet. " : r.Via == "save" ? "Back on the Comet. Everything you did on Farluck Farm is saved. " : "Your Return Shard cracks, and the Comet pulls you home. ") + (first ? FarluckGifts(r) : "") + FarluckProgress(r);
            Keep(); ShowCourtyard();
            Box.ShowToast(msg.Trim());
            if (first) OpenTalk("bruxanna", "salvage1");
        }

        // ================================================================ loadout, weapon rack, practice battle, mirror
        void LoadoutCard()
        {
            var row = Row(main, 1020, 8);
            void Slot(string label, string value, string icon)
            {
                var c = Ui.HBox(row, 8, new RectOffset(10, 10, 6, 6), TextAnchor.MiddleLeft);
                var ci = c.gameObject.AddComponent<Image>(); ci.color = Stone; ci.sprite = Ui.Rounded; ci.type = Image.Type.Sliced; Ui.RoundEdge(c, new Color(Frost.r, Frost.g, Frost.b, .35f)); Ui.Size(c, 240);
                if (ItemArt.Icon(c, icon, 40) == null) Ui.Size(Ui.Box(c, "No icon"), 40, 40);
                var w = Ui.VBox(c, 2, new RectOffset(0, 0, 0, 0)); Ui.Size(w, 170);
                Eyebrow(w, label); Ui.Label(w, value, 15, Ink, FontStyle.Bold);
            }
            var wg = Data.Gear(Save.weapon ?? ""); var ag = Data.Gear(Save.armor ?? "");
            Slot("Weapon", wg != null ? GearName(wg) : "None", Save.weapon);
            Slot("Armor", ag != null ? GearName(ag) : "None", Save.armor);
            Slot("Item 1", CastleRules.ReadyText(S.ready[0]), S.ready[0].Empty ? null : S.ready[0].name);
            Slot("Item 2", CastleRules.ReadyText(S.ready[1]), S.ready[1].Empty ? null : S.ready[1].name);
        }

        /// <summary>The Barracks with the storage chest open.</summary>
        public void OpenChest() { ShowRoom("barracks"); extra = "chest"; ShowRoom("barracks"); }
        /// <summary>A section room with its list open (what Georgia can make, and so on).</summary>
        public void OpenList(string id) { ShowRoom(id); extra = "list"; ShowRoom(id); }

        public void ShowLoadout()
        {
            Clear("loadout", "barracks");
            GameShell("barracks", "Your loadout");
            Words(main, "This is everything you take down to Talus, plus an empty Pack for what you find. Your weapon and armor stay on. In a fight, eat a dish from an Item slot for 1 action to heal.", 15, Soft);
            LoadoutCard();
            Eyebrow(main, "Weapon");
            var wr = Row(main);
            foreach (var g in Save.gear.Select(Data.Gear).Where(g => g != null && g.Slot == "weapon")) { var id = g.Id; Btn(wr, GearName(g), () => { Save.weapon = id; Keep(); ShowLoadout(); }, Save.weapon == id, true, 14, id); }
            Eyebrow(main, "Armor");
            var ar = Row(main);
            Btn(ar, "None", () => { Save.armor = null; Keep(); ShowLoadout(); }, string.IsNullOrEmpty(Save.armor), true, 14);
            foreach (var g in Save.gear.Select(Data.Gear).Where(g => g != null && g.Slot == "armor")) { var id = g.Id; Btn(ar, GearName(g), () => { Save.armor = id; Keep(); ShowLoadout(); }, Save.armor == id, true, 14, id); }
            for (int slot = 0; slot < 2; slot++)
            {
                int sl = slot;
                Eyebrow(main, $"Item {slot + 1}: up to 3 of one dish from your chest");
                var rr = Row(main);
                Btn(rr, "Empty", () => { Rules.Unready(sl); Keep(); ShowLoadout(); }, S.ready[sl].Empty, true, 14);
                var names = S.dishes.Concat(S.ready.Where(r => !r.Empty).Select(r => r.name)).Distinct().ToList();
                foreach (var n in names)
                {
                    var dish = n; bool on = S.ready[sl].name == dish;
                    Btn(rr, $"{dish} ({Rules.DishCount(dish) + (on ? S.ready[sl].n : 0)})", () => { Rules.SetReady(sl, dish, 3); Keep(); ShowLoadout(); }, on, true, 14, dish);
                }
            }
            if (S.dishes.Count == 0 && S.ready.All(r => r.Empty)) Words(main, "No dishes yet. Cook something in the Kitchen to fill your Item slots.", 14, Soft);
        }

        void Spar() { if (Save.Armed) Battle(); else ShowRack(); }

        /// <summary>showTeach(): Treywind teaches one of your Focus's two level 3 abilities (after the Creek Caves).</summary>
        void ShowTeach()
        {
            CloseTalk(); Clear("teach", "training");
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
            Clear("rack", "training");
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
                    Save.weapon = id; if (string.IsNullOrEmpty(Save.armor)) Save.armor = "clotharmor"; Keep(); Battle();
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

        void Mirror() => Mirror(null);
        /// <summary>The long mirror in the Start scene; "dice" opens it on the Crit Dice (the Boutique's button).</summary>
        void Mirror(string tab)
        {
            Keep();
            StoryFlow.Request = tab == "dice" ? "mirror:dice" : "mirror";
            SceneManager.LoadScene("Start");
        }
    }
}
