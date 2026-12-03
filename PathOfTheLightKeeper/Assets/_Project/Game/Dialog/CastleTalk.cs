using System;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Battle;
using LightKeeper.Core.Dialog;
using LightKeeper.Core.Dice;
using LightKeeper.Game.Battle;
using LightKeeper.Game.UI;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace LightKeeper.Game.Dialog
{
    /// <summary>
    /// A Castle Comet room to try the talk trees: the castle folk stand in a row (click one to talk), a column of
    /// buttons starts the special talks (waking up, Create Your Past, your room, the Kitchen...), and the Journal shows
    /// your Style, who has warmed to you, and your clues. Screens the talks lead to aren't built yet, except a
    /// practice bout ("battle"), which opens the playable 3v3.
    /// </summary>
    public sealed class CastleTalk : MonoBehaviour
    {
        /// <summary>Redraws the Journal now (it also follows along by itself while playing).</summary>
        public void RefreshNow() => RefreshJournal();

        [Tooltip("Data/Dialog/castle-comet.json (read out of the prototype).")]
        public TextAsset dialogJson;
        [Tooltip("Data/Rules/rules.json, for your Keeper's Charm.")]
        public TextAsset rulesJson;
        public string heroName = "Ash";
        public string lifeform = "Leyf", role = "Maverick";
        [Range(0, 3)] public int skin;
        [Tooltip("Empty: answer the three opening questions first. Or Serious, Silly, Shy, Smug.")]
        public string style = "";
        [Tooltip("Farluck Farm is done (some talks change after it).")]
        public bool farluckDone;
        [Tooltip("The Creek Caves are done: Treywind is awake and thanks you.")]
        public bool caveDone;
        public int diceSeed;

        public DialogData Data { get; private set; }
        public DialogState State { get; private set; }
        public DialogBox Box { get; private set; }

        static readonly string[] Folk = { "bruxanna", "wexler", "shnee", "faux", "treywind", "georgia", "tata", "meya", "sloan" };
        static readonly Color Ink = Ui.Hex("#2b1d10"), Gold = Ui.Hex("#c99a3c"), Pale = Ui.Hex("#f3e6c8"), Soft = Ui.Hex("#cdb98e"), Stone = Ui.Hex("#2a231d");
        static readonly Dictionary<string, string> Places = new Dictionary<string, string>
        {
            ["play:dig"] = "Shnee's dig", ["play:farm"] = "the Farm", ["play:kitchen"] = "the Kitchen", ["room:scrap"] = "the Scrap Yard",
            ["room:training"] = "the Training Ground", ["rest"] = "resting a night", ["future"] = "Create Your Future", ["avatar"] = "the long mirror",
            ["weapons"] = "the weapon rack", ["learn"] = "Treywind's lessons", ["yard"] = "the Courtyard", ["trip"] = "Farluck Farm",
        };

        Canvas canvas;
        RulesData rules;
        Text styleChip, warmText, clueText;
        int seen = -1;

        void Start() => Setup();

        public void Setup()
        {
            Data = DialogData.FromJson(Load(ref dialogJson, "Assets/_Project/Data/Dialog/castle-comet.json").text);
            rules = RulesData.FromJson(Load(ref rulesJson, "Assets/_Project/Data/Rules/rules.json").text);
            NewState();
            var cam = Camera.main;
            if (canvas != null) Ui.Kill(canvas.gameObject);
            canvas = Ui.MakeCanvas("Castle Talk", cam, 100);
            BuildRoom();
            Box = gameObject.GetComponent<DialogBox>() ?? gameObject.AddComponent<DialogBox>();
            int seed = diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1;
            Box.Build(canvas, new DialogRunner(Data, State, new Mulberry32Dice(seed), Charm));
            Box.HeroSkin = () => skin;
            Box.Exit -= OnExit; Box.Exit += OnExit;
            Box.Closed -= KeepTalk; Box.Closed += KeepTalk;
            RefreshJournal();
        }

        static TextAsset Load(ref TextAsset field, string path)
        {
#if UNITY_EDITOR
            if (field == null) field = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>(path);
#endif
            if (field == null) field = LightKeeper.Game.UI.GameData.Get(path);
            if (field == null) throw new InvalidOperationException("CastleTalk needs " + path);
            return field;
        }

        /// <summary>Use the Keeper from your save (the opening, Scenes/Start) instead of the Inspector fields, when there is one.</summary>
        [Tooltip("Talk as the Keeper you built in the opening (your save), when there is one.")]
        public bool useSave = true;
        Story.GameSave save;

        void NewState()
        {
            save = useSave && Story.GameSave.Exists ? Story.GameSave.Load() : null;
            if (save != null && save.heroName != null)
            {
                heroName = save.heroName; lifeform = save.lifeform; role = save.role; skin = save.skin; style = save.style ?? "";
                State = save.DialogState();
                if (farluckDone) State.Flags.Add("farluckDone");
                if (caveDone || save?.castle?.caveDone == true) State.Flags.Add("caveDone");
                return;
            }
            save = null;
            State = new DialogState { Name = heroName, Lifeform = lifeform, Role = role, Style = string.IsNullOrEmpty(style) ? null : style };
            if (farluckDone) State.Flags.Add("farluckDone");
            if (caveDone || save?.castle?.caveDone == true) State.Flags.Add("caveDone");
        }

        /// <summary>Your Keeper's Charm: Lifeform plus Role (the prototype's heroCharm).</summary>
        int Charm()
        {
            int c = 0;
            if (rules.Lifeforms.TryGetValue(lifeform, out var lf)) c += lf.C;
            if (rules.Roles.TryGetValue(role, out var r)) c += r.Bonus.C;
            return c;
        }

        /// <summary>Keeps what talking changed in your save.</summary>
        void KeepTalk() { if (save == null) return; save.Take(State); save.Save(); }

        void OnExit(string go)
        {
            if (go == "battle") { SceneManager.LoadScene("Sparring3v3_Prototype"); return; }
            Box.ShowToast($"Next: {(Places.TryGetValue(go, out var p) ? p : go)}. That screen isn't in Unity yet.");
        }

        // ================================================================ the room
        void BuildRoom()
        {
            var root = (RectTransform)canvas.transform;
            var sky = Ui.Raw(root, "Sky", Ui.Vertical(Ui.Hex("#171c35"), Ui.Hex("#0c0f1f"))); Ui.Stretch(sky.rectTransform);
            var rnd = new System.Random(7);
            for (int i = 0; i < 70; i++)
            {
                var s = Ui.Box(root, "Star", new Color(1, 1, 1, .25f + (float)rnd.NextDouble() * .5f));
                float z = 1 + (float)rnd.NextDouble() * 2;
                Ui.Pin(s, new Vector2((float)rnd.NextDouble(), .35f + .65f * (float)rnd.NextDouble()), Vector2.zero, new Vector2(z, z));
                s.GetComponent<Image>().raycastTarget = false;
            }
            var floor = Ui.Raw(root, "Floor", Ui.Vertical(Ui.Hex("#3a3226"), Ui.Hex("#1d1712")));
            floor.rectTransform.anchorMin = Vector2.zero; floor.rectTransform.anchorMax = new Vector2(1, .36f); floor.rectTransform.offsetMin = floor.rectTransform.offsetMax = Vector2.zero;

            var title = Ui.VBox(root, 2, new RectOffset(0, 0, 0, 0), TextAnchor.UpperCenter); Ui.Pin(title, new Vector2(.5f, 1), new Vector2(0, -22), new Vector2(700, 70));
            Ui.Label(title, "Castle Comet", 30, Pale, FontStyle.Bold, TextAnchor.UpperCenter);
            Ui.Label(title, "Click anyone to talk. Your Style adds one bonus answer.", 15, Soft, FontStyle.Normal, TextAnchor.UpperCenter);

            // The castle folk, standing on the floor.
            var row = Ui.HBox(root, 4, new RectOffset(0, 0, 0, 0), TextAnchor.LowerCenter);
            Ui.Pin(row, new Vector2(.5f, 0), new Vector2(0, 250), new Vector2(980, 230));
            foreach (var id in Folk) Figure(row, id);

            // Special talks.
            var left = Panel(root, "Talks", new Vector2(0, 1), new Vector2(18, -110), 250);
            Ui.Label(left, "TALKS", 12, Ui.Hex("#bfa77a"));
            void Talk(string label, Func<(string who, string key)> what) => Small(left, label, () => { var (w, k) = what(); Box.Open(w, k); });
            Talk("Wake up in the Barracks", () => ("bruxanna", "wake1"));
            Talk($"Create Your Past ({role})", () => ("past", role + "1"));
            Talk("After the long mirror", () => ("bruxanna", "mission1"));
            Talk("Wexler: Farluck Farm", () => ("wexler", "mission"));
            Talk("Back from Farluck", () => ("bruxanna", "salvage1"));
            Talk("The Kitchen", () => ("kitchen", "start"));
            Talk("Barracks Boutique", () => ("boutique", "start"));
            Talk("Your room", () => ("you", "start"));
            Small(left, "Start over (no Style)", () => { style = ""; useSave = false; NewState(); Box.Close(); Setup(); });

            // The Journal.
            var right = Panel(root, "Journal", new Vector2(1, 1), new Vector2(-18, -110), 300);
            Ui.Label(right, "JOURNAL", 12, Ui.Hex("#bfa77a"));
            styleChip = Small(right, "", () => Box.Open("narrator", "change"));
            Ui.Label(right, "Warmed to you", 13, Ui.Hex("#bfa77a"), FontStyle.Bold);
            warmText = Ui.Label(right, "", 14, Pale);
            Ui.Label(right, "Clues", 13, Ui.Hex("#bfa77a"), FontStyle.Bold);
            clueText = Ui.Label(right, "", 13, Pale);
        }

        RectTransform Panel(RectTransform root, string name, Vector2 anchor, Vector2 pos, float width)
        {
            var p = Ui.Box(root, name, new Color(15 / 255f, 10 / 255f, 6 / 255f, .82f));
            p.anchorMin = p.anchorMax = p.pivot = anchor; p.anchoredPosition = pos;
            Ui.Outline(p, 1, Gold);
            var v = p.gameObject.AddComponent<VerticalLayoutGroup>(); v.padding = new RectOffset(12, 12, 10, 12); v.spacing = 6;
            v.childControlWidth = v.childControlHeight = true; v.childForceExpandWidth = true; v.childForceExpandHeight = false;
            p.sizeDelta = new Vector2(width, 0); var f = p.gameObject.AddComponent<ContentSizeFitter>(); f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
            return p;
        }

        Text Small(Transform parent, string label, Action click)
        {
            var (b, content, _) = Ui.Button(parent, label, Ui.Hex("#3a2e24"), Ui.Hex("#6b5537"), click, new RectOffset(10, 10, 6, 7));
            return Ui.Label(content, label, 14, Pale);
        }

        void Figure(Transform row, string id)
        {
            var cell = Ui.Box(row, id, new Color(0, 0, 0, 0)); Ui.Size(cell, 104, 230);
            var sprite = KeeperArt.Cast(id);
            if (sprite != null)
            {
                // Just the figure: the middle 80 of the sprite's 110 drawing units, feet on the floor line.
                var img = Ui.Raw(cell, "Figure", sprite.texture);
                img.uvRect = new Rect(15f / 110, 0, 80f / 110, 1);
                var r = img.rectTransform; r.anchorMin = r.anchorMax = r.pivot = new Vector2(.5f, 0); r.sizeDelta = new Vector2(104, 104 * 136f / 80); r.anchoredPosition = new Vector2(0, 26);
            }
            var name = Ui.Label(cell, Data.People.TryGetValue(id, out var p) ? p.Name.Split(' ')[0] : id, 14, Pale, FontStyle.Bold, TextAnchor.LowerCenter);
            var nr = name.rectTransform; nr.anchorMin = new Vector2(0, 0); nr.anchorMax = new Vector2(1, 0); nr.pivot = new Vector2(.5f, 0); nr.sizeDelta = new Vector2(0, 20); nr.anchoredPosition = new Vector2(0, 2);
            var btn = cell.gameObject.AddComponent<Button>(); btn.targetGraphic = cell.GetComponent<Image>(); btn.transition = Selectable.Transition.None;
            btn.onClick.AddListener(() => Box.Open(id));
            var tr = cell.gameObject.AddComponent<EventTrigger>();
            void On(EventTriggerType t, Color c) { var e = new EventTrigger.Entry { eventID = t }; e.callback.AddListener(_ => name.color = c); tr.triggers.Add(e); }
            On(EventTriggerType.PointerEnter, Ui.Hex("#ffe2a0")); On(EventTriggerType.PointerExit, Pale);
        }

        // ================================================================ journal
        void RefreshJournal()
        {
            styleChip.text = State.Style != null ? $"Style: {State.Style}  (change)" : "Choose a Style";
            warmText.text = State.Warm.Count > 0 ? string.Join(", ", State.Warm.Select(w => Data.People.TryGetValue(w, out var p) ? p.Name : w)) : "No one yet.";
            clueText.text = State.Clues.Count > 0 ? string.Join("\n", State.Clues.Select(c => "• " + c)) : "None yet.";
            seen = Stamp();
        }

        int Stamp() => (State.Style ?? "").GetHashCode() ^ State.Warm.Count * 31 ^ State.Clues.Count * 1009;

        void Update() { if (State != null && Stamp() != seen) RefreshJournal(); }
    }
}
