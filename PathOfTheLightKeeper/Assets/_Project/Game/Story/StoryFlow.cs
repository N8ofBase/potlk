using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Dialog;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Hero;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Dialog;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightKeeper.Game.Story
{
    /// <summary>
    /// The opening of the game, after castle-comet.html with world-intro.html and create-past.html:
    /// the opening narration (9 painted scenes ending on the title) → Create Your Past (pick a Lifeform, color and Role,
    /// then live the last day of that life; your answers choose your Style) → a new name → "Create Your Future" →
    /// waking in the Barracks with Bruxanna and Wexler → the long mirror (build your Light Keeper) → Bruxanna's mission.
    /// The paintings are baked by tools/make_scene_art.mjs; your Keeper is drawn over them from the baked sprites.
    /// Progress is saved (GameSave), so Play picks up where you left off.
    /// </summary>
    public sealed class StoryFlow : MonoBehaviour
    {
        public TextAsset storyJson, dialogJson;
        [Tooltip("Start the story over every time you press Play.")]
        public bool alwaysStartOver;
        public int diceSeed;

        public StoryData Story { get; private set; }
        public DialogData Talk { get; private set; }
        public GameSave Save { get; private set; }
        public DialogBox Box { get; private set; }
        /// <summary>The screen showing now: opening, pick, intro, name, future, barracks, mirror, end.</summary>
        public string Screen { get; private set; }
        public int OpeningIndex { get; private set; }
        public HeroSheet Draft { get; private set; }
        /// <summary>Set by the castle before loading this scene: "mirror" opens the long mirror on your Keeper ("mirror:dice" on its Crit Dice).</summary>
        public static string Request;
        public const string CastleScene = "CastleComet";

        static readonly Color Ink = Ui.Hex("#2b1d10"), Ink2 = Ui.Hex("#5a4630"), Pale = Ui.Hex("#f3e6c8"), Soft = Ui.Hex("#cdb98e"), Gold = Ui.Hex("#c99a3c"),
            Gold2 = Ui.Hex("#e8c260"), Accent = Ui.Hex("#7a2e1c"), Card = Ui.Hex("#2a221a"), CardOn = Ui.Hex("#4a3a24"), Edge = Ui.Hex("#6b5537"), Night = Ui.Hex("#17120e");

        Canvas canvas;
        RectTransform root, stage, behind, drift, motionLayer, figures, panel;
        RawImage sceneA, sceneB;
        OpeningMotion motion;
        string sceneShown;
        float fadeT = 1, driftT;
        Text typed; string typedFull = ""; float typedShown; int typedLen;
        string introKey;

        // ================================================================ setup
        void Start() => Setup();

        public void Setup()
        {
            Story = StoryData.FromJson(Load(ref storyJson, "Assets/_Project/Data/Story/story.json").text);
            Talk = DialogData.FromJson(Load(ref dialogJson, "Assets/_Project/Data/Dialog/castle-comet.json").text);
            if (alwaysStartOver) GameSave.Delete();
            Save = GameSave.Load();
            BuildCanvas();
            Resume();
        }

        static TextAsset Load(ref TextAsset field, string path)
        {
#if UNITY_EDITOR
            if (field == null) field = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path);
#endif
            if (field == null) field = LightKeeper.Game.UI.GameData.Get(path);
            if (field == null) throw new InvalidOperationException("StoryFlow needs " + path);
            return field;
        }

        /// <summary>Goes to the screen for the saved phase (the prototype's start-up).</summary>
        public void Resume()
        {
            if (Request != null && Request.StartsWith("mirror") && Save.phase == GameSave.Castle) { var tab = Request == "mirror:dice" ? "dice" : "look"; Request = null; OpenMirror(false, tab); return; }
            Request = null;
            if (Save.phase == GameSave.Castle && Application.isPlaying && Application.CanStreamedLevelBeLoaded(CastleScene)) { SceneManager.LoadScene(CastleScene); return; }
            switch (Save.phase)
            {
                case GameSave.Past: ShowPick(); break;
                case GameSave.Name: ShowName(); break;
                case GameSave.Future: ShowFuture(); break;
                case GameSave.Wake: ShowBarracks("wake1"); break;
                case GameSave.Avatar: OpenMirror(true); break;
                case GameSave.Castle: ShowBarracks("mission1"); break;
                default: ShowOpening(0); break;
            }
        }

        public void StartOver()
        {
            GameSave.Delete(); Save = new GameSave(); Save.Save();
            ShowOpening(0);
        }

        void BuildCanvas()
        {
            if (canvas != null) Ui.Kill(canvas.gameObject);
            canvas = Ui.MakeCanvas("Story", Camera.main, 100);
            root = (RectTransform)canvas.transform;
            var back = Ui.Box(root, "Black", Color.black); Ui.Stretch(back);

            // The stage: a 960 x 540 painting, scaled to cover the screen (preserveAspectRatio slice), drifting slowly.
            stage = Ui.Box(root, "Stage"); stage.anchorMin = stage.anchorMax = stage.pivot = new Vector2(.5f, .5f); stage.sizeDelta = new Vector2(960, 540);
            // The painting going away stays behind, held where its drift had got to, while the new one fades in over it.
            behind = Ui.Box(stage, "Behind"); Ui.Stretch(behind);
            sceneB = Ui.Raw(behind, "Scene B", null); Ui.Stretch(sceneB.rectTransform);
            drift = Ui.Box(stage, "Drift"); Ui.Stretch(drift);
            sceneA = Ui.Raw(drift, "Scene A", null); Ui.Stretch(sceneA.rectTransform);
            motionLayer = Ui.Box(drift, "Motion"); Ui.Stretch(motionLayer);
            motion = motionLayer.gameObject.AddComponent<OpeningMotion>();
            figures = Ui.Box(drift, "Figures"); Ui.Stretch(figures);

            // The frame: wood, a black line each side, a gold line, and gold leaves in the corners (world-intro.html).
            var frame = Ui.Box(root, "Frame"); Ui.Stretch(frame);
            Ui.Outline(frame, 10, Ui.Hex("#4a3a24")); Ui.Outline(frame, 2, Color.black); Ui.Outline(frame, 2, Color.black, 10); Ui.Outline(frame, 2, new Color(Gold.r, Gold.g, Gold.b, .85f), 4);
            for (int i = 0; i < 4; i++)
            {
                var c = Ui.Raw(frame, "Corner", RoleLook.Emblem("Maverick"));
                bool right = i == 1 || i == 3, bottom = i >= 2;
                Ui.Pin(c.rectTransform, new Vector2(right ? 1 : 0, bottom ? 0 : 1), new Vector2(right ? -23 : 23, bottom ? 23 : -23), new Vector2(46, 46));
                c.rectTransform.pivot = new Vector2(.5f, .5f);
                c.uvRect = new Rect(right ? 1 : 0, bottom ? 1 : 0, right ? -1 : 1, bottom ? -1 : 1);
            }
            panel = Ui.Box(root, "Panel"); Ui.Stretch(panel);

            Box = gameObject.GetComponent<DialogBox>() ?? gameObject.AddComponent<DialogBox>();
            int seed = diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1;
            Box.Build(canvas, new DialogRunner(Talk, Save.DialogState(), new Mulberry32Dice(seed), () => HeroBuild.Stats(Story, Save.Sheet()).C));
            Box.HeroSkin = () => Save.skin;
            Box.Exit += OnExit;
            Box.Closed += OnTalkClosed;
        }

        // ================================================================ the stage
        void Scene(string key, bool instant = false)
        {
            if (key == sceneShown) return;
            var tex = Resources.Load<Texture2D>("Scenes/" + key);
            if (tex == null) Debug.LogWarning("No painted scene " + key + ". Rebake with tools/make_scene_art.mjs.");
            // the old painting moves behind, exactly where it was on screen (its place and its drift so far)
            var ra = sceneA.rectTransform; var rb = sceneB.rectTransform;
            rb.anchorMin = ra.anchorMin; rb.anchorMax = ra.anchorMax; rb.sizeDelta = ra.sizeDelta; rb.anchoredPosition = ra.anchoredPosition;
            behind.localScale = drift.localScale; behind.anchoredPosition = drift.anchoredPosition;
            sceneB.texture = sceneA.texture; sceneB.color = sceneA.texture != null ? Color.white : Color.black;   // the very first painting fades up from black
            sceneA.texture = tex; sceneShown = key;
            bool room = key.StartsWith("room-");
            if (room) { Ui.Stretch(rb); behind.localScale = Vector3.one; behind.anchoredPosition = Vector2.zero; sceneB.texture = null; sceneB.color = Ui.Hex("#0b0910"); ra.anchorMin = new Vector2(0, .5f); ra.anchorMax = new Vector2(1, .5f); ra.sizeDelta = new Vector2(0, 360); ra.anchoredPosition = Vector2.zero; }
            else Ui.Stretch(ra);
            if (key.StartsWith("wi-") && int.TryParse(key.Substring(3), out int wi)) motion.Show(motionLayer, wi); else motion.Clear();
            fadeT = instant || !Application.isPlaying ? 1 : 0; driftT = instant || !Application.isPlaying ? 99 : 0;
            sceneA.color = new Color(1, 1, 1, fadeT);
            Ui.Clear(figures);
        }

        /// <summary>Stands a baked figure on the painting: feet at (x, y) in the painting's 960 x 540 pixels, at drawing scale k.</summary>
        Image Figure(Sprite s, float x, float y, float k, bool faceLeft = false)
        {
            var img = new GameObject("Figure", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            img.transform.SetParent(figures, false); img.sprite = s; img.raycastTarget = false;
            var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(0, 1); r.pivot = new Vector2(.5f, 8f / 136f);
            r.sizeDelta = new Vector2(110 * k, 136 * k); r.anchoredPosition = new Vector2(x, -y);
            if (faceLeft) r.localScale = new Vector3(-1, 1, 1);
            return img;
        }

        /// <summary>The scale to draw your Keeper's sprite at, when the prototype drew it at scale s (sprites have the Lifeform's size baked in).</summary>
        float HeroScale(float s, bool lifeformSized) => lifeformSized ? s : s / DialogPortraits.SizeOf(Save.lifeform);

        void LateUpdate() => Layout();

        /// <summary>Fits the painting to the screen and runs the fades, drift and typing (each frame; screenshots call it too).</summary>
        public void Layout()
        {
            if (root == null) return;
            if (Screen == "intro" && Box.Runner.IsOpen) IntroScene();
            var R = root.rect.size;
            float k = Mathf.Max(R.x / 960f, R.y / 540f);
            stage.localScale = new Vector3(k, k, 1);
            if (fadeT < 1) fadeT = Mathf.Min(1, fadeT + Time.deltaTime / 1.4f);
            float eased = fadeT * fadeT * (3 - 2 * fadeT);   // ease in and out, like the prototype's "opacity 1.4s ease"
            sceneA.color = new Color(1, 1, 1, eased); motion.Strength = eased;
            driftT += Time.deltaTime;
            float d = Mathf.Clamp01(driftT / 16f), e = 1 - (1 - d) * (1 - d);
            drift.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, e);
            drift.anchoredPosition = Vector2.Lerp(new Vector2(-9.6f, -5.4f), Vector2.zero, e);
            if (typed != null && typedShown < typedLen)
            {
                typedShown = Mathf.Min(typedLen, typedShown + Time.deltaTime / .028f * 2);
                typed.text = DialogBox.Reveal(typedFull, (int)typedShown);
            }
            Keys();
        }

        void Type(Text t, string html)
        {
            typed = t; typedFull = DialogBox.ToRich(html);
            typedLen = 0; bool inTag = false; foreach (var ch in typedFull) { if (ch == '<') inTag = true; else if (ch == '>') inTag = false; else if (!inTag) typedLen++; }
            typedShown = Application.isPlaying ? 0 : typedLen;
            t.text = DialogBox.Reveal(typedFull, (int)typedShown);
        }
        bool FinishTyping() { if (typed == null || typedShown >= typedLen) return false; typedShown = typedLen; typed.text = typedFull; return true; }

        void Keys()
        {
            var kb = Keyboard.current; if (kb == null || Box.IsOpen) return;
            if (EventSystem.current != null && EventSystem.current.currentSelectedGameObject != null && EventSystem.current.currentSelectedGameObject.GetComponent<InputField>() != null) return;
            if (Screen == "opening" && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)) NextOpening();
            if (Screen == "opening" && kb.escapeKey.wasPressedThisFrame) ShowPick();
        }

        // ================================================================ panels
        static RectOffset Pad => new RectOffset(18, 18, 14, 14);

        RectTransform Parchment(Vector2 anchor, Vector2 pos, float width)
        {
            var p = Ui.Box(panel, "Parchment"); p.anchorMin = p.anchorMax = p.pivot = anchor; p.anchoredPosition = pos; p.sizeDelta = new Vector2(width, 0);
            Look.Parch(p);   // the storybook look: parchment, rounded, double gold edge
            var v = p.gameObject.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(22, 22, 18, 18); v.spacing = 10;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            var f = p.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return p;
        }

        RectTransform Dark(Vector2 anchor, Vector2 pos, Vector2 size)
        {
            var p = Ui.Box(panel, "Panel"); p.anchorMin = p.anchorMax = p.pivot = anchor; p.anchoredPosition = pos; p.sizeDelta = size;
            Look.Frame(p, new Color(15 / 255f, 10 / 255f, 6 / 255f, 1f));
            return p;
        }

        (RectTransform box, Text label) Btn(Transform parent, string text, Action click, bool primary = true, int size = 16)
        {
            var (b, content, _) = Ui.Button(parent, text, primary ? Gold : Ui.Hex("#3a2e24"), primary ? Ui.Hex("#8a6416") : Edge, click, new RectOffset(18, 18, 8, 9));
            Look.Pill(b, primary);
            var t = Ui.Label(content, text, size, Look.PillInk(primary), FontStyle.Bold, TextAnchor.MiddleCenter);
            t.horizontalOverflow = HorizontalWrapMode.Overflow;
            return (b, t);
        }

        void Clear() { Ui.Clear(panel); typed = null; }

        // ================================================================ 1. the opening
        public void ShowOpening(int i)
        {
            Screen = "opening"; Save.phase = GameSave.Intro; Clear();
            OpeningIndex = Mathf.Clamp(i, 0, Story.Opening.Count - 1);
            Scene("wi-" + OpeningIndex, OpeningIndex == 0 && false);
            var box = Parchment(new Vector2(.5f, 0), new Vector2(0, 28), 760);
            var t = Ui.Label(box, "", 19, Ink); t.lineSpacing = 1.1f; Ui.Size(t, -1, 84).minHeight = 84;
            var row = Ui.HBox(box, 6, new RectOffset(0, 0, 0, 0)); Ui.Size(row).flexibleWidth = 1;
            for (int k = 0; k < Story.Opening.Count; k++) { var dot = Ui.Box(row, "Dot", k == OpeningIndex ? Look.Gold : Ui.Hex("#c9b38a")); Ui.Size(dot, 10, 10); dot.GetComponent<Image>().sprite = DialogBox.Circle(); }
            var gap = Ui.Box(row, "Gap"); Ui.Size(gap).flexibleWidth = 1;
            bool last = OpeningIndex == Story.Opening.Count - 1;
            Btn(row, last ? "Create your past ▸" : "Next ▸", NextOpening, last, 15);
            Type(t, Story.Opening[OpeningIndex].text);
            var skip = Btn(panel, "Skip ▸▸", ShowPick, false, 14).box;
            Ui.Pin(skip, new Vector2(1, 1), new Vector2(-28, -24), new Vector2(110, 34));
        }

        public void NextOpening()
        {
            if (FinishTyping()) return;
            if (OpeningIndex + 1 >= Story.Opening.Count) { ShowPick(); return; }
            ShowOpening(OpeningIndex + 1);
        }

        // ================================================================ 2. Create Your Past: who were you?
        public void ShowPick()
        {
            Screen = "pick"; Save.phase = GameSave.Past; Save.Save(); Clear();
            Draft = Draft ?? Save.Sheet();
            Scene("cp-pick");
            var box = Parchment(new Vector2(.5f, .5f), new Vector2(0, 0), 1180);
            Ui.Label(box, "Create Your Past", 26, Accent, FontStyle.Bold);
            Ui.Label(box, Story.Line("pickLead"), 15, Ink2);
            Ui.Label(box, "LIFEFORM", 13, Ink2, FontStyle.Bold);
            var lfRow = CardRow(box);
            foreach (var lf in Story.Lifeforms)
            {
                string n = lf.Name; bool on = Draft.Lifeform == n;
                PickCard(lfRow, KeeperArt.Get(n, "Folk", on ? Draft.Skin : 0), n, n, lf.Text, lf.BonusText, on, () => { Draft.Lifeform = n; Draft.Skin = 0; ShowPick(); });
            }
            var sw = Ui.HBox(box, 8, new RectOffset(0, 0, 0, 0)); Ui.Label(sw, "Color", 13, Ink2, FontStyle.Bold);
            var colors = Story.Lifeform(Draft.Lifeform).Colors;
            for (int c = 0; c < colors.Count; c++) { int ci = c; Swatch(sw, colors[c], Draft.Skin == c, () => { Draft.Skin = ci; ShowPick(); }); }
            Ui.Label(box, "ROLE", 13, Ink2, FontStyle.Bold);
            var roleRow = CardRow(box);
            foreach (var r in Story.Roles)
            {
                string n = r.Name; bool on = Draft.Role == n;
                PickCard(roleRow, KeeperArt.Get(Draft.Lifeform, n, Draft.Skin), Draft.Lifeform, n, r.Text, $"Life {r.Life}, {r.BonusText}", on, () => { Draft.Role = n; ShowPick(); });
            }
            var go = Ui.HBox(box, 10, new RectOffset(0, 0, 4, 0), TextAnchor.MiddleRight);
            Btn(go, "Skip to the castle", SkipPast, false, 14);
            Btn(go, $"Live your last day as a {Draft.Lifeform} {Draft.Role} ▸", StartIntro);
        }

        /// <summary>A row of pick cards, all as tall as the tallest.</summary>
        static RectTransform CardRow(Transform parent)
        {
            var row = Ui.HBox(parent, 8, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            row.GetComponent<HorizontalLayoutGroup>().childForceExpandHeight = true;
            return row;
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

        void PickCard(Transform row, Sprite s, string lifeform, string name, string text, string bonus, bool on, Action click)
        {
            var (b, content, _) = Ui.Button(row, name, Color.white, Color.clear, click, new RectOffset(10, 10, 10, 10));
            Ui.Size(b, 220);
            var square = b.Find("Edge"); if (square != null) Ui.Kill(square.gameObject);
            var fill = b.GetComponent<Image>(); fill.sprite = Ui.Rounded; fill.type = Image.Type.Sliced;
            Color fill0 = on ? Ui.Hex("#fff4d8") : new Color(1, 1, 1, .4f), fill1 = on ? fill0 : new Color(1, 1, 1, .7f);
            Color edge0 = on ? Look.Gold : new Color(Look.PillEdge.r, Look.PillEdge.g, Look.PillEdge.b, .55f);
            fill.color = fill0;
            var edge = Look.Edge(b, edge0);
            if (on) Look.Edge(b, new Color(Look.Gold.r, Look.Gold.g, Look.Gold.b, .45f), 3);   // the chosen card gets the double gold edge
            Look.Hover(b.gameObject, fill, edge, fill0, fill1, edge0, on ? Look.Gold : Look.GoldHot);
            var hl = content.GetComponent<HorizontalLayoutGroup>(); hl.childAlignment = TextAnchor.UpperLeft; hl.spacing = 9;
            DialogPortraits.Head(Medal(content, 56), s, lifeform, "#4a3c2b", 52);
            var words = Ui.VBox(content, 2, new RectOffset(0, 0, 0, 0)); Ui.Size(words, 136);
            Ui.Label(words, name, 15, on ? Accent : Ink, FontStyle.Bold);
            Ui.Label(words, text, 11, Ink2);
            Ui.Label(words, bonus, 11, Accent, FontStyle.Italic);
        }

        void Swatch(Transform row, string hex, bool on, Action click)
        {
            var (b, _, _) = Ui.Button(row, "Color", Ui.Hex(hex), Color.clear, click, new RectOffset(0, 0, 0, 0));
            var square = b.Find("Edge"); if (square != null) Ui.Kill(square.gameObject);
            b.GetComponent<Image>().sprite = DialogBox.Circle();
            Ui.Size(b, 28, 28);
            var ring = Ui.Raw(b, "Ring", DialogBox.CircleRing().texture); Ui.Stretch(ring.rectTransform, on ? -5 : 0, on ? -5 : 0, on ? -5 : 0, on ? -5 : 0);
            ring.color = on ? Look.Gold : new Color(Look.PillEdge.r, Look.PillEdge.g, Look.PillEdge.b, .6f); ring.raycastTarget = false;
            ring.gameObject.AddComponent<LayoutElement>().ignoreLayout = true;
        }

        void SkipPast()
        {
            Draft.PastLifeform = Draft.Lifeform; Draft.PastRole = Draft.Role; Draft.PastSkin = Draft.Skin;
            Save.SetSheet(Draft); Save.style = Save.style ?? "Serious"; Save.phase = GameSave.Avatar; Save.Save();
            OpenMirror(true);
        }

        // ================================================================ 3. the last day of your first life
        public void StartIntro()
        {
            Draft.PastLifeform = Draft.Lifeform; Draft.PastRole = Draft.Role; Draft.PastSkin = Draft.Skin;
            Save.SetSheet(Draft); Save.phase = GameSave.Past; Save.Save();
            Screen = "intro"; Clear(); introKey = null;
            var R = Story.Role(Save.role);
            var plate = Dark(new Vector2(0, 1), new Vector2(30, -28), new Vector2(400, 66));
            var pv = Ui.VBox(plate, 2, new RectOffset(20, 20, 11, 11), TextAnchor.MiddleLeft); Ui.Stretch(pv);
            Ui.Label(pv, R.IntroTitle, 18, Look.GoldHot, FontStyle.Bold); Ui.Label(pv, R.IntroPlace, 13, Look.Cream);
            Box.SetDim(0);
            Box.FaceOverride = "you"; Box.PlateOverride = R.IntroTitle; Box.PlateSmallOverride = "Your last day on Talus";
            RefreshRunnerHero();
            Box.Runner.Votes.Clear();
            Box.Open("past", R.Name + "1");
            IntroScene();
        }

        void IntroScene()
        {
            var key = Box.Runner.Key ?? "";
            if (key == introKey) return; introKey = key;
            int step = key.EndsWith("End") ? 4 : key.Length > 0 && char.IsDigit(key[key.Length - 1]) ? key[key.Length - 1] - '0' : 1;
            Scene($"cp-{Save.role.ToLowerInvariant().Replace(' ', '-')}-{step}");
            // create-past hero(): at (250, 452) on a painting shifted up 80, scale 1.55 (Melkin x .7), drawn at size 1.
            float k = 1.55f * (Save.lifeform == "Melkin" ? .7f : 1f);
            Figure(KeeperArt.Get(Save.lifeform, Save.role, Save.skin), 250, 452 - 80, HeroScale(k, false));
        }


        // ================================================================ 4. a new name
        public void ShowName()
        {
            Screen = "name"; Save.phase = GameSave.Name; Save.Save(); Clear();
            Box.SetDim(.55f); Box.FaceOverride = null; Box.PlateOverride = null;
            Scene("cp-name");
            Figure(KeeperArt.Get(Save.lifeform, Save.role, Save.skin), 480, 400 - 80, HeroScale(1.5f, false));
            var box = Parchment(new Vector2(.5f, 0), new Vector2(0, 28), 760);
            var head = Ui.HBox(box, 12, new RectOffset(0, 0, 0, 0), TextAnchor.UpperLeft);
            DialogPortraits.Head(Medal(head, 88), KeeperArt.Get(Save.lifeform, Save.role, Save.skin), Save.lifeform, "#4a3c2b", 83);
            var words = Ui.VBox(head, 6, new RectOffset(0, 0, 0, 0)); Ui.Size(words, 620);
            Ui.Label(words, "A new name", 18, Accent, FontStyle.Bold);
            Ui.Label(words, Story.Line("namePrompt"), 17, Ink);
            var row = Ui.HBox(words, 8, new RectOffset(0, 0, 0, 0));
            Ui.Label(row, "Name", 15, Ink2, FontStyle.Bold);
            var field = NameField(row, Save.heroName ?? "", "Your Light Keeper's name", 360);
            Btn(row, "Roll", () => { var ideas = Story.NameIdeas; string n; do n = ideas[UnityEngine.Random.Range(0, ideas.Count)]; while (n == field.text && ideas.Count > 1); field.text = n; }, false, 14);
            var note = Ui.Label(words, Story.Line("nameNote"), 13, Ink2);
            var go = Ui.HBox(box, 10, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleRight);
            Btn(go, "Wake on the Comet ▸", () =>
            {
                var n = HeroBuild.CleanName(field.text);
                if (n == null) { note.text = "Please choose a name of at least two letters."; note.color = Bad; return; }
                Save.heroName = n; Save.Save(); ShowFuture();
            });
        }
        static readonly Color Bad = Ui.Hex("#8a2f22");

        /// <summary>Names the Keeper and moves on, as the Wake button does (for tests).</summary>
        public bool ChooseName(string name)
        {
            var n = HeroBuild.CleanName(name); if (n == null) return false;
            Save.heroName = n; Save.Save(); ShowFuture(); return true;
        }

        InputField NameField(Transform parent, string value, string placeholder, float width)
        {
            var box = Ui.RoundBox(parent, "Name field", Ui.Hex("#fffaf0")); Ui.Size(box, width, 34);
            Look.Edge(box, Look.DeepGold);
            var text = Ui.Label(box, "", 17, Ink, FontStyle.Normal, TextAnchor.MiddleLeft); Ui.Stretch(text.rectTransform, 10, 2, 10, 2); text.supportRichText = false;
            var ph = Ui.Label(box, placeholder, 17, new Color(Ink2.r, Ink2.g, Ink2.b, .5f), FontStyle.Italic, TextAnchor.MiddleLeft); Ui.Stretch(ph.rectTransform, 10, 2, 10, 2);
            var f = box.gameObject.AddComponent<InputField>(); f.textComponent = text; f.placeholder = ph; f.characterLimit = 18; f.text = value;
            f.targetGraphic = box.GetComponent<Image>();
            return f;
        }

        // ================================================================ 5. Create Your Future
        public void ShowFuture()
        {
            Screen = "future"; Save.phase = GameSave.Future; Save.Save(); Clear();
            Scene("wi-6");
            var p = Dark(new Vector2(.5f, .5f), Vector2.zero, new Vector2(640, 330));
            var v = Ui.VBox(p, 10, new RectOffset(30, 30, 26, 26), TextAnchor.UpperCenter, true); Ui.Stretch(v);
            Ui.Label(v, "PART TWO", 13, Soft, FontStyle.Bold, TextAnchor.UpperCenter);
            Ui.Label(v, "Castle Comet", 40, Gold2, FontStyle.Bold, TextAnchor.UpperCenter);
            Ui.Label(v, "Create Your Future", 20, Pale, FontStyle.Italic, TextAnchor.UpperCenter);
            Ui.Label(v, Story.Line("future"), 17, Pale, FontStyle.Normal, TextAnchor.UpperCenter);
            var row = Ui.HBox(v, 0, new RectOffset(0, 0, 8, 0), TextAnchor.MiddleCenter);
            Btn(row, "Open your eyes", () => { Save.phase = GameSave.Wake; Save.Save(); ShowBarracks("wake1"); });
        }

        // ================================================================ 6. the Barracks
        public void ShowBarracks(string talk)
        {
            Screen = "barracks"; Clear();
            Box.SetDim(.55f); Box.FaceOverride = null; Box.PlateOverride = null;
            Scene("room-barracks");
            // sceneSVG("barracks"): you stand at (440, 252) in the 800 x 300 room, scale 1.2; the room is drawn 960 wide here.
            float k = 960f / 800f, top = (540 - 300 * k) / 2;
            Figure(KeeperArt.Get(Save.lifeform, Save.role, Save.skin), 440 * k, top + 252 * k, 1.2f * k);
            RefreshRunnerHero();
            if (talk != null) Box.Open("bruxanna", talk);
        }

        void RefreshRunnerHero()
        {
            var s = Box.Runner.State; s.Name = Save.heroName; s.Lifeform = Save.lifeform; s.Role = Save.role; s.Style = Save.style;
        }

        void OnExit(string go)
        {
            Save.Take(Box.Runner.State);
            if (go == "future")
            {   // Create Your Past ends: the runner set the Style from your answers
                Save.votes = Box.Runner.Votes.ToList(); Save.style = Box.Runner.State.Style; Save.Save();
                Box.FaceOverride = null; Box.PlateOverride = null;
                ShowName(); return;
            }
            if (go == "avatar") { Save.phase = GameSave.Avatar; Save.Save(); OpenMirror(true); return; }
            if (go == "battle") { Save.Save(); SceneManager.LoadScene("Sparring3v3_Prototype"); return; }
            Save.Save();
            ShowEnd(go);
        }

        void OnTalkClosed()
        {
            Save.Take(Box.Runner.State); Save.Save();
            if (Screen == "barracks" && Save.phase == GameSave.Castle && panel.childCount == 0) ShowEnd("close");
        }

        // ================================================================ 7. the long mirror
        /// <summary>Opens the mirror on the saved Keeper (ShowMirror redraws it while you choose).</summary>
        public void OpenMirror(bool first, string tab = "look") { Draft = Save.Sheet(); MirrorTab = tab; ShowMirror(first); }
        /// <summary>The mirror's open tab: "look", "feature", "focus", or "dice" (once the Barracks Boutique is built).</summary>
        public string MirrorTab = "look";
        InputField nameField;
        /// <summary>Keeps a name typed on the Look tab before the page redraws.</summary>
        void KeepName() { if (nameField != null) { var n = HeroBuild.CleanName(nameField.text); if (n != null) Draft.Name = n; } }

        /// <summary>A section's title and a line on what it is for.</summary>
        void SectionIntro(Transform parent, string title, string words)
        {
            Ui.Label(parent, title, 15, Gold2, FontStyle.Bold);
            Ui.Label(parent, words, 14, Soft).lineSpacing = 1.05f;
            var gap = Ui.Box(parent, "Gap"); Ui.Size(gap, -1, 4);
        }

        /// <summary>A big choice card (the Feature and ability cards): a column of words, gold when chosen.</summary>
        RectTransform BigCard(Transform parent, bool on, Action click, float width)
        {
            var (b, content, _) = Ui.Button(parent, "Card", on ? CardOn : Card, on ? Gold2 : Edge, click, new RectOffset(16, 16, 12, 12));
            var edge = Look.Pill(b);
            if (on) { var f0 = b.GetComponent<Image>(); f0.color = CardOn; edge.color = Gold2; Look.Hover(b.gameObject, f0, edge, CardOn, CardOn, Gold2, Gold2); }
            Ui.Size(b, width);
            content.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.UpperLeft;
            var v = Ui.VBox(content, 6, new RectOffset(0, 0, 0, 0)); Ui.Size(v, width - 32);
            return v;
        }

        public void ShowMirror(bool first)
        {
            Screen = "mirror"; Clear(); nameField = null;
            Box.SetDim(.55f);
            Draft = Draft ?? Save.Sheet();
            Draft.Style = Draft.Style ?? Save.style ?? "Serious";
            if (Draft.Focus == null || !Story.Role(Draft.Role).Focuses.Any(f => f.focus == Draft.Focus)) { Draft.Focus = Story.Role(Draft.Role).Focuses[0].focus; Draft.Ability = 0; }
            Scene("room-barracks"); Ui.Clear(figures);
            var body = Dark(new Vector2(.5f, .5f), Vector2.zero, new Vector2(1420, 780));
            var head = Ui.VBox(body, 2, new RectOffset(22, 22, 14, 0)); head.anchorMin = new Vector2(0, 1); head.anchorMax = new Vector2(1, 1); head.pivot = new Vector2(.5f, 1); head.sizeDelta = new Vector2(0, 70);
            Ui.Label(head, "THE BARRACKS, THE LONG MIRROR", 12, Soft, FontStyle.Bold);
            Ui.Label(head, first ? "Choose your new self" : "Your reflection", 26, Gold2, FontStyle.Bold);
            Ui.Label(head, first ? Story.Line("mirrorFirst") : "Change your look and your choices any time you're in the Barracks.", 14, Soft);

            // the form: tabs, each one fitting without a scroll (N8, Dec 2): your look, your Feature, your first ability by Focus,
            // and the Crit Dice once the Barracks Boutique is built
            bool boutique = Save.castle != null && Save.castle.sections.Any(p => p.v == "boutique");
            var tabs = new List<(string key, string label)> { ("look", "1  Look"), ("feature", "2  Feature"), ("focus", "3  First ability") };
            if (boutique) tabs.Add(("dice", "4  Crit Dice"));
            if (!tabs.Any(t => t.key == MirrorTab)) MirrorTab = "look";
            const float FormW = 960, FormTop = 92;
            var strip = Ui.HBox(body, 6, new RectOffset(0, 0, 0, 0), TextAnchor.LowerLeft);
            strip.anchorMin = strip.anchorMax = strip.pivot = new Vector2(0, 1); strip.anchoredPosition = new Vector2(16, -FormTop); strip.sizeDelta = new Vector2(FormW, 44);
            foreach (var (key, label) in tabs)
            {
                string k = key; bool on = MirrorTab == k;
                var (tb, tc, _) = Ui.Button(strip, label, on ? CardOn : Card, on ? Gold2 : Edge, () => { MirrorTab = k; ShowMirror(first); }, new RectOffset(18, 18, 9, 9));
                var te = Look.Pill(tb); if (on) { te.color = Gold2; Look.Hover(tb.gameObject, tb.GetComponent<Image>(), te, CardOn, CardOn, Gold2, Gold2); }
                Ui.Size(tb, 190);
                Ui.Label(tc, label, 16, on ? Gold2 : Pale, FontStyle.Bold, TextAnchor.MiddleCenter).horizontalOverflow = HorizontalWrapMode.Overflow;
            }
            var form = Ui.Box(body, "Form", new Color(0, 0, 0, .15f)); form.anchorMin = new Vector2(0, 0); form.anchorMax = new Vector2(0, 1); form.pivot = new Vector2(0, .5f);
            form.offsetMin = new Vector2(16, 16); form.offsetMax = new Vector2(16 + FormW, -FormTop - 52);
            Ui.Outline(form, 1, new Color(Edge.r, Edge.g, Edge.b, .6f));
            var page = Ui.VBox(form, 8, new RectOffset(16, 16, 14, 14), TextAnchor.UpperLeft, true); Ui.Stretch(page);
            float pageH = 780 - FormTop - 52 - 16 - 28 - 50;   // the form's inside height, less room for the Next button

            var past = new { lf = Save.pastLifeform, role = Save.pastRole };
            keptFeature ??= first ? "" : Save.feature;   // an older Keeper keeps the Feature they had, until they change Role
            var featList = Story.FeaturesFor(Draft.Role, keptFeature);
            if (!featList.Any(f => f.Name == Draft.Feature)) Draft.Feature = featList[0].Name;
            var roleColor = RoleLook.Frame(Draft.Role);

            if (MirrorTab == "look")
            {
                var nameRow = Ui.HBox(page, 10, new RectOffset(0, 0, 0, 4));
                Ui.Label(nameRow, "NAME", 13, Soft, FontStyle.Bold);
                nameField = NameField(nameRow, Draft.Name ?? Save.heroName ?? "", "Your new name", 320);
                nameField.onEndEdit.AddListener(v => { var n = HeroBuild.CleanName(v); if (n != null) Draft.Name = n; });

                Head(page, "LIFEFORM", past.lf != null ? "first life: " + past.lf : null);
                var lfRow = Ui.HBox(page, 6, new RectOffset(0, 0, 0, 0));
                foreach (var lf in Story.Lifeforms) { string n = lf.Name; Chip(lfRow, n, lf.BonusText, Draft.Lifeform == n, () => { KeepName(); Draft.Lifeform = n; Draft.Skin = 0; ShowMirror(first); }, KeeperArt.Get(n, "Folk", Draft.Lifeform == n ? Draft.Skin : 0), n, 180); }
                var sw = Ui.HBox(page, 8, new RectOffset(0, 0, 2, 4)); Ui.Label(sw, "COLOR", 13, Soft, FontStyle.Bold);
                var colors = Story.Lifeform(Draft.Lifeform).Colors;
                for (int c = 0; c < colors.Count; c++) { int ci = c; Swatch(sw, colors[c], Draft.Skin == c, () => { KeepName(); Draft.Skin = ci; ShowMirror(first); }); }

                Head(page, "ROLE", past.role != null ? "first life: " + past.role : null);
                var roleRow = Ui.HBox(page, 6, new RectOffset(0, 0, 0, 0));
                foreach (var r in Story.Roles) { string n = r.Name; Chip(roleRow, n, $"Life {r.Life}", Draft.Role == n, () => { KeepName(); if (Draft.Role != n) { Draft.Role = n; Draft.Focus = null; Draft.Ability = 0; var fs = Story.FeaturesFor(n); if (!fs.Any(f => f.Name == Draft.Feature)) Draft.Feature = fs[0].Name; keptFeature = ""; } ShowMirror(first); }, KeeperArt.Get(Draft.Lifeform, n, Draft.Skin), Draft.Lifeform, 180); }

                Head(page, "STYLE", Save.votes.Count > 0 && Save.style != null ? "your answers chose " + Save.style : null);
                var stRow = Ui.HBox(page, 6, new RectOffset(0, 0, 0, 0));
                foreach (var st in Talk.Styles) { string n = st; Chip(stRow, n, Talk.StyleBlurbs.TryGetValue(n, out var b) ? b : "", Draft.Style == n, () => { KeepName(); Draft.Style = n; ShowMirror(first); }, null, null, 228); }
            }
            else if (MirrorTab == "feature")
            {   // the Feature: big cards, two across, each with its one action per fight
                SectionIntro(page, "YOUR FEATURE", $"Something you were born good at. Pick 1 of {featList.Count} for a {Draft.Role}: +2 on matching rolls, and one action you can use once per fight. More come at level 10.");
                int rows = (featList.Count + 1) / 2;
                float cellH = Mathf.Min(170, (pageH - 86) / rows - 10);
                var grid = Ui.Box(page, "Features"); var gl = grid.gameObject.AddComponent<GridLayoutGroup>();
                gl.cellSize = new Vector2(456, cellH); gl.spacing = new Vector2(16, 10); gl.constraint = GridLayoutGroup.Constraint.FixedColumnCount; gl.constraintCount = 2;
                Ui.Size(grid, 928, rows * (cellH + 10));
                foreach (var f in featList)
                {
                    string n = f.Name; bool on = Draft.Feature == n;
                    var card = BigCard(grid, on, () => { Draft.Feature = n; ShowMirror(first); }, 456);
                    var top = Ui.HBox(card, 8, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
                    Ui.Label(top, n, 22, on ? Gold2 : Pale, FontStyle.Bold);
                    if (on) Ui.Label(top, "CHOSEN", 12, Gold2, FontStyle.Bold);
                    var act = Ui.HBox(card, 6, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleLeft);
                    Ui.Label(act, f.Action, 17, Gold2, FontStyle.Bold);
                    Ui.Label(act, "·  once per fight", 13, Color.Lerp(roleColor, Look.Cream, .55f), FontStyle.Bold);
                    Ui.Label(card, f.Text + ".", 15, Soft).lineSpacing = 1.05f;
                }
            }
            else if (MirrorTab == "focus")
            {   // the first ability: each Focus is its own column under a banner in your Role's color
                var focuses = Story.Role(Draft.Role).Focuses;
                SectionIntro(page, "YOUR FIRST ABILITY", $"A {Draft.Role} grows along {focuses.Count} Focuses. Pick 1 ability from any of them to start. Each level you can weave between them, and every 3 from one Focus earns a bonus.");
                var cols = Ui.HBox(page, 14, new RectOffset(0, 0, 4, 0), TextAnchor.UpperLeft);
                float colW = (928 - 14 * (focuses.Count - 1)) / Mathf.Max(1, focuses.Count);
                foreach (var (focus, picks) in focuses)
                {
                    bool mine = Draft.Focus == focus;
                    var col = Ui.VBox(cols, 0, new RectOffset(0, 0, 0, 10)); Ui.Size(col, colW, pageH - 96);
                    Look.Frame(col, new Color(0, 0, 0, .3f));
                    if (mine) Ui.Outline(col, 2, Gold2);
                    var banner = Ui.Box(col, "Banner", roleColor); Ui.Size(banner, colW, 54);
                    var bl = banner.gameObject.AddComponent<VerticalLayoutGroup>(); bl.padding = new RectOffset(14, 14, 6, 6); bl.childAlignment = TextAnchor.MiddleLeft;
                    bl.childControlWidth = bl.childControlHeight = true; bl.childForceExpandHeight = false;
                    Ui.Label(banner, "FOCUS", 11, new Color(1, 1, 1, .75f), FontStyle.Bold);
                    Ui.Label(banner, focus, 20, Look.Cream, FontStyle.Bold);
                    var inside = Ui.VBox(col, 8, new RectOffset(12, 12, 12, 0)); Ui.Size(inside, colW);
                    for (int i = 0; i < picks.Count; i++)
                    {
                        int ai = i; string fo = focus; bool on = mine && Draft.Ability == ai;
                        var card = BigCard(inside, on, () => { Draft.Focus = fo; Draft.Ability = ai; ShowMirror(first); }, colW - 24);
                        Ui.Label(card, picks[i].Name, 18, on ? Gold2 : Pale, FontStyle.Bold);
                        Ui.Label(card, picks[i].Text, 14, Soft);
                        if (on) Ui.Label(card, "YOUR FIRST ABILITY", 12, Gold2, FontStyle.Bold);
                    }
                }
            }
            else
            {   // the Crit Dice, once the Boutique is built
                SectionIntro(page, "CRIT DICE", "Your dice, in your colors. More styles are for sale at the Barracks Boutique.");
                foreach (var part in new[] { "body", "num", "finish" })
                {
                    Head(page, part == "body" ? "COLOR" : part == "num" ? "NUMBERS" : "FINISH", null);
                    RectTransform row;
                    if (part == "body")
                    {   // 12 colors: a grid of 4 across, so the names have room
                        row = Ui.Box(page, "Dice colors"); var g = row.gameObject.AddComponent<GridLayoutGroup>();
                        g.cellSize = new Vector2(226, 36); g.spacing = new Vector2(6, 6); g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = 4;
                        Ui.Size(row, 928, ((Story.Dice[part].Count + 3) / 4) * 42);
                    }
                    else row = Ui.HBox(page, 6, new RectOffset(0, 0, 0, 0));
                    foreach (var o in Story.Dice[part])
                    {
                        string key = o.Key; bool on = part == "body" ? Draft.DiceBody == key : part == "num" ? Draft.DiceNumbers == key : Draft.DiceFinish == key;
                        bool locked = o.Price > 0;
                        var (b, t) = Btn(row, o.Label + (locked ? $"  ({o.Price} coins)" : ""), () =>
                        {
                            if (locked) { Box.ShowToast($"{o.Label} costs {o.Price} Icosa Coins at the Barracks Boutique."); return; }
                            if (part == "body") Draft.DiceBody = key; else if (part == "num") Draft.DiceNumbers = key; else Draft.DiceFinish = key;
                            ShowMirror(first);
                        }, on, 12);
                        if (locked) b.gameObject.AddComponent<CanvasGroup>().alpha = .55f;
                        if (part == "body" && o.Color != null) { var sw2 = Ui.Box(t.transform.parent, "Swatch", Ui.Hex(o.Color)); Ui.Size(sw2, 14, 14); sw2.SetAsFirstSibling(); }
                    }
                }
            }

            // under the page: on to the next tab
            int at = tabs.FindIndex(t => t.key == MirrorTab);
            if (at < tabs.Count - 1)
            {
                var nav = Ui.HBox(body, 0, new RectOffset(0, 0, 0, 0), TextAnchor.MiddleRight);
                nav.anchorMin = nav.anchorMax = nav.pivot = new Vector2(0, 0); nav.anchoredPosition = new Vector2(16 + FormW - 16 - 260, 30); nav.sizeDelta = new Vector2(260, 40);
                var nextKey = tabs[at + 1].key;
                Btn(nav, "Next: " + tabs[at + 1].label.Substring(3) + "  ›", () => { KeepName(); MirrorTab = nextKey; ShowMirror(first); }, false, 14);
            }

            // the sheet
            var sheet = Ui.Box(body, "Sheet"); sheet.anchorMin = new Vector2(1, 0); sheet.anchorMax = new Vector2(1, 1); sheet.pivot = new Vector2(1, .5f);
            sheet.offsetMin = new Vector2(-16 - 420, 16); sheet.offsetMax = new Vector2(-16, -92);
            Look.Frame(sheet, new Color(0, 0, 0, .25f));
            var sv = Ui.VBox(sheet, 6, new RectOffset(16, 16, 12, 12), TextAnchor.UpperLeft, true); Ui.Stretch(sv);
            var mirror = Ui.Box(sv, "Mirror", Ui.Hex("#2a3a48")); Ui.Size(mirror, -1, 230);
            var glass = Ui.Raw(mirror, "Glass", Ui.Radial(Ui.Hex("#bfd6e8"), Ui.Hex("#2a3a48"))); Ui.Stretch(glass.rectTransform); glass.color = new Color(1, 1, 1, .5f);
            var me = KeeperArt.Get(Draft.Lifeform, Draft.Role, Draft.Skin);
            if (me != null)
            {
                var img = new GameObject("You", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
                img.transform.SetParent(mirror, false); img.sprite = me; img.preserveAspect = true; img.raycastTarget = false;
                var r = img.rectTransform; r.anchorMin = r.anchorMax = new Vector2(.5f, 0); r.pivot = new Vector2(.5f, 0); r.sizeDelta = new Vector2(186, 230); r.anchoredPosition = new Vector2(-20, 0);
            }
            var die = Ui.Raw(mirror, "Crit Die", DiceArt.Die(20, 20, Ui.Hex(Story.Dice["body"].First(o => o.Key == Draft.DiceBody).Color ?? "#f0c04f"), Ui.Hex(Story.Dice["num"].First(o => o.Key == Draft.DiceNumbers).Color ?? "#0c0f1f")));
            Ui.Pin(die.rectTransform, new Vector2(1, 0), new Vector2(-14, 14), new Vector2(54, 54)); die.rectTransform.pivot = new Vector2(1, 0);
            var dn = Ui.Label(die.rectTransform, "20", 20, Ui.Hex(Story.Dice["num"].First(o => o.Key == Draft.DiceNumbers).Color ?? "#0c0f1f"), FontStyle.Bold, TextAnchor.MiddleCenter); Ui.Stretch(dn.rectTransform, 0, 0, 0, 4);

            var st2 = HeroBuild.Stats(Story, Draft); var ab = HeroBuild.Ability(Story, Draft); var feat = Story.Feature(Draft.Feature);
            Ui.Label(sv, (Draft.Name ?? Save.heroName ?? $"{Draft.Lifeform} {Draft.Role}"), 22, Gold2, FontStyle.Bold);
            Ui.Label(sv, $"{Draft.Lifeform} {Draft.Role} · {Draft.Style} Style · {Draft.Feature}", 14, Soft);
            Ui.Label(sv, $"<b>Life {st2.Life}</b>   Defense {st2.Def}   Power {st2.P}   Energy {st2.E}   Speed {st2.S}   Charm {st2.C}{(st2.Damage != 0 ? $"   Damage +{st2.Damage}" : "")}", 14, Pale);
            Ui.Label(sv, $"<b>{ab.Name}</b> ({HeroBuild.FocusOf(Story, Draft)}): {ab.Text}", 13, Pale);
            if (feat != null) Ui.Label(sv, $"<b>{feat.Action}</b>: {feat.Text}.", 13, Pale);
            var go = Ui.HBox(sv, 8, new RectOffset(0, 0, 6, 0));
            Btn(go, first ? "Become this Light Keeper" : "Save", () => { KeepName(); Become(first, Draft.Name); });
            if (!first) Btn(go, "Back to the castle", () => ShowEnd("room:barracks"), false, 14);
        }

        void Head(Transform parent, string title, string small)
        {
            var row = Ui.HBox(parent, 8, new RectOffset(0, 0, 6, 0));
            Ui.Label(row, title, 13, Soft, FontStyle.Bold);
            if (small != null) Ui.Label(row, small, 12, Ui.Hex("#a8946a"), FontStyle.Italic);
        }

        string keptFeature;

        void Chip(Transform parent, string title, string info, bool on, Action click, Sprite face, string faceLifeform, float width)
        {
            var (b, content, _) = Ui.Button(parent, title, on ? CardOn : Card, on ? Gold2 : Edge, click, new RectOffset(10, 10, 7, 7));
            var edge = Look.Pill(b);
            if (on) { var face0 = b.GetComponent<Image>(); face0.color = CardOn; edge.color = Gold2; Look.Hover(b.gameObject, face0, edge, CardOn, CardOn, Gold2, Gold2); }
            if (width > 0) Ui.Size(b, width);
            content.GetComponent<HorizontalLayoutGroup>().childAlignment = TextAnchor.MiddleLeft;
            if (face != null) { var pic = Ui.Box(content, "Face", Ui.Hex("#201810")); Ui.Size(pic, 40, 40); DialogPortraits.Head(pic, face, faceLifeform, "#4a3c2b", 40); }
            var words = Ui.VBox(content, 1, new RectOffset(0, 0, 0, 0));
            if (width > 0) Ui.Size(words, width - (face != null ? 70 : 20));
            Ui.Label(words, title, 14, on ? Gold2 : Pale, FontStyle.Bold);
            if (!string.IsNullOrEmpty(info)) Ui.Label(words, info, 11, Soft);
        }

        /// <summary>Keeps the mirror's choices; the first time, also gives the starter gear and goes on to Bruxanna.</summary>
        public void Become(bool first, string typedName = null)
        {
            var n = HeroBuild.CleanName(typedName) ?? Draft.Name ?? Save.heroName;
            Draft.Name = n; Draft.Focus = HeroBuild.FocusOf(Story, Draft);
            Save.SetSheet(Draft);
            Box.Runner.State.Style = Draft.Style;
            if (first)
            {
                if (Save.gear.Count == 0) { var role = Story.Role(Draft.Role); Save.gear.Add(role.StarterWeapon); Save.gear.Add("clotharmor"); if (!string.IsNullOrEmpty(role.StarterExtra)) Save.gear.Add(role.StarterExtra); }   // in the chest: you put them on yourself
                Save.phase = GameSave.Castle; Save.Save();
                ShowBarracks("mission1");
            }
            else { Save.Save(); Box.ShowToast("Saved."); }
        }

        // ================================================================ 8. what's next
        bool leavingForCastle;   // the castle scene is loading: a talk closing in the same moment must not change where it opens

        public void ShowEnd(string go)
        {
            if (leavingForCastle) return;
            if (Application.isPlaying && Application.CanStreamedLevelBeLoaded(CastleScene)) { leavingForCastle = true; Castle.CastleHub.Pending = go; SceneManager.LoadScene(CastleScene); return; }
            Screen = "end"; Clear();
            var places = new Dictionary<string, string> { ["trip"] = "Farluck Farm", ["room:training"] = "the Training Ground", ["room:scrap"] = "the Scrap Yard", ["openchest"] = "your chest", ["close"] = "the castle" };
            var p = Dark(new Vector2(.5f, .5f), Vector2.zero, new Vector2(620, 300));
            var v = Ui.VBox(p, 10, new RectOffset(28, 28, 24, 24), TextAnchor.UpperCenter, true); Ui.Stretch(v);
            Ui.Label(v, $"{Save.heroName}, a {Save.lifeform} {Save.role}", 24, Gold2, FontStyle.Bold, TextAnchor.UpperCenter);
            Ui.Label(v, $"Next: {(places.TryGetValue(go, out var where) ? where : go)}. The Castle Comet hub and Farluck Farm are the next screens to build in Unity.", 16, Pale, FontStyle.Normal, TextAnchor.UpperCenter);
            var row = Ui.HBox(v, 10, new RectOffset(0, 0, 10, 0), TextAnchor.MiddleCenter);
            Btn(row, "Talk to the castle folk", () => SceneManager.LoadScene("CastleTalk"));
            Btn(row, "Look in the long mirror", () => OpenMirror(false), false, 14);
            Btn(row, "Start over", StartOver, false, 14);
        }
    }
}
