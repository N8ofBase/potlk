using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using LightKeeper.Core.Battle;
using LightKeeper.Core.Castle;
using LightKeeper.Game.Story;
using LightKeeper.Core.Dice;
using LightKeeper.Core.Grid;
using LightKeeper.Game.Map.Prototype;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace LightKeeper.Game.Battle
{
    /// <summary>
    /// The playable 3v3 on the prototype-look field: your three Keepers against three computer Rivals, with the
    /// rules (Bout), the computer (CpuAi) and the turn flow (BattleFlow) from Core. Draws the Keepers, team rings,
    /// lit hexes, target circles and Life bars, reads the mouse, paces the computer's turns, and drives BattleHud.
    /// Added by itself to the prototype-look scene when you press Play.
    /// </summary>
    [RequireComponent(typeof(PrototypeMapView))]
    public sealed class SparringBattle : MonoBehaviour
    {
        /// <summary>Draws every Keeper where the rules have it, without animation (for screenshots).</summary>
        public void SnapFigures() { SpawnNew(); foreach (var u in Flow.B.Units) { drawnAt[u] = Foot(u.Pos); if (!u.Alive) figures[u].enabled = false; } Refresh(); }

        [Serializable]
        public sealed class TeamPick
        {
            public string lifeform = "Sapien", role = "Brawler", branch = "";
            [Range(0, 1)] public int pick1, pick3;
            [Range(0, 3), Tooltip("Create Your Past color.")] public int skin;
            public TeamPick() { }
            public TeamPick(string lf, string r, string b, int s) { lifeform = lf; role = r; branch = b; skin = s; }
        }

        [Tooltip("Data/Rules/rules.json (read out of the prototype).")]
        public TextAsset rulesJson;
        [Tooltip("Your three Keepers. Rivals are rolled at random, with at least one Combo.")]
        public TeamPick[] yourTeam =
        {
            new TeamPick("Lizerus", "Champion", "Honor", 1), new TeamPick("Dimoneesh", "Soul Seer", "Nature", 3), new TeamPick("Leyf", "Maverick", "Wayfinder", 0),
        };
        [Tooltip("0 = new dice each bout. Any other number replays the same rolls (the Console prints each seed).")]
        public int diceSeed;
        public enum Pace { Slow, Normal, Fast }
        public Pace pace = Pace.Normal;
        [Tooltip("Watch: the computer plays your team too.")]
        public bool watch;

        /// <summary>Set by the castle before loading this scene: your own Keeper leads your team.</summary>
        public static TeamPick Lead;
        /// <summary>Set by the castle: the end banner offers a way back to this scene.</summary>
        public static string ReturnScene;
        /// <summary>
        /// Set by Farluck Farm: one of its fights (farluck-battle.html, Core/Battle/FarluckFight): your Keeper alone at
        /// level 1 with one ability, on the classic Sparring Field. <see cref="FarluckKind"/> picks shed, well, garden or rotfang.
        /// </summary>
        public static bool Farluck;
        public static string FarluckKind = "shed", FarluckName;
        /// <summary>The caves: your level (2 after Rotfang), the Fear meter going in, and the Fear sigil's curse.</summary>
        public static int FarluckLevel = 1, FarluckFear;
        /// <summary>Your Keeper fights with the gear they have on (heroCfg in castle-comet.html): the weapon's name and reach, its
        /// bonus to damage, and the armor's bonus to Defense.</summary>
        static void WearGear(Unit u)
        {
            var g = u != null ? GameSave.Load().fightGear : null;
            if (g == null) return;
            if (!string.IsNullOrEmpty(g.weapon)) { u.Weapon = g.weapon; if (g.range > 0) u.WeaponRange = g.range; }
            u.RoleDamage += g.dmg; u.Def += g.def;
        }

        /// <summary>Your Item slots from the save: eating one heals and is saved at once (Farluck reloads the save after the fight).</summary>
        static ItemHook Larder(Bout bout)
        {
            var save = GameSave.Load();
            if (save.castle == null) return null;
            var ready = save.castle.ready;
            string Name(int i) => i < ready.Count && !ready[i].Empty ? ready[i].name : null;
            return new ItemHook
            {
                Name = Name, Count = i => Name(i) != null ? ready[i].n : 0, Text = i => Dishes.HealText(Name(i)),
                Use = (u, i) =>
                {
                    var dish = Name(i); var (n, sides, flat) = Dishes.Heal(dish);
                    var rolls = new List<int>(); int amount = flat;
                    for (int k = 0; k < n; k++) { int r = bout.Dice.Roll(sides); rolls.Add(r); amount += r; }
                    int before = u.Life; u.Life = Math.Min(u.Max, u.Life + amount);
                    ready[i].n--; if (ready[i].n <= 0) ready[i] = new ReadySlot();
                    save.Save();
                    var rolled = rolls.Count > 0 ? $" (rolls {string.Join(" + ", rolls)})" : "";
                    return new List<string> { $"{u.Name} eats the {dish}{rolled}: +{u.Life - before} Life." };
                },
            };
        }

        /// <summary>Your Keeper's Feature in Farluck's fights.</summary>
        public static string FarluckFeature;
        public static bool FarluckCurse;
        /// <summary>The cave fights' Fear meter when the fight ended (for Farluck Farm).</summary>
        public static int? LastFear;
        /// <summary>The garden's sprouts left on each plot when the fight ended (for Farluck Farm's harvest).</summary>
        public static int[] LastPlots;
        public FarluckFight Fight { get; private set; }
        /// <summary>Who won the last bout here (A is your team), for the castle.</summary>
        public static string LastWinner;

        public BattleFlow Flow { get; private set; }
        public BattleHud Hud { get; private set; }
        public int LastDiceSeed { get; private set; }

        PrototypeMapView map;
        RulesData rules;
        Camera cam;
        List<KeeperSpec> mine, rivals;
        readonly Dictionary<Unit, SpriteRenderer> figures = new Dictionary<Unit, SpriteRenderer>();
        readonly Dictionary<Unit, Vector2> drawnAt = new Dictionary<Unit, Vector2>(); // SVG px foot point as drawn now
        readonly Dictionary<Unit, bool> faceLeft = new Dictionary<Unit, bool>();
        readonly List<RollShown> rolls = new List<RollShown>(); // dice rolled but not shown yet
        RectTransform tray; Unit trayRoller;
        MeshFilter under, over;
        Mesh underMesh, overMesh;
        Hex? hover;
        Unit hoverUnit;
        IEnumerator busy;
        Coroutine loop;
        int logShown;

        float PaceK => pace == Pace.Slow ? 1.8f : pace == Pace.Fast ? .35f : 1f;

        // ================================================================ setup
        void Start()
        {
            Setup();
            loop = StartCoroutine(Run());
        }

        /// <summary>Builds everything and starts a new bout (also used by the screenshot tool, without Play mode).</summary>
        public void Setup(bool newField = false, bool newRivals = true)
        {
            map = GetComponent<PrototypeMapView>();
            cam = Camera.main;
            if (rules == null)
            {
                if (rulesJson == null) rulesJson = Resources.Load<TextAsset>("rules");
#if UNITY_EDITOR
                if (rulesJson == null) rulesJson = UnityEditor.AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Rules/rules.json");
#endif
                if (rulesJson == null) rulesJson = LightKeeper.Game.UI.GameData.Get("Assets/_Project/Data/Rules/rules.json");
                if (rulesJson == null) throw new InvalidOperationException("SparringBattle needs Data/Rules/rules.json in Rules Json");
                rules = RulesData.FromJson(rulesJson.text);
            }
            if (Farluck) map.randomMap = false;   // the prototype's own field
            var rows = Farluck && FarluckFight.UsesCaveMap(FarluckKind) ? FarluckFight.CaveMap : null;   // the cave by the Legion's seal
            if (map.RowsOverride != rows) { map.RowsOverride = rows; newField = true; }
            // The field: keep the one already rolled (just hide the start rings), or roll a new one.
            if (map.Grid == null || map.showStarts || newField)
            {
                int keep = map.seed;
                if (!newField && map.randomMap && map.seed == 0 && map.LastSeed != 0) map.seed = map.LastSeed;
                map.showStarts = false; map.Build(); map.seed = keep;
            }
            LastDiceSeed = diceSeed != 0 ? diceSeed : (Environment.TickCount ^ Guid.NewGuid().GetHashCode()) | 1;
            var dice = new Mulberry32Dice(LastDiceSeed);
            Debug.Log($"[Battle] dice seed {LastDiceSeed}, field seed {map.LastSeed}");
            mine = (Lead != null ? new[] { Lead }.Concat(yourTeam.Skip(1)) : yourTeam).Select(Spec).ToList();
            if (rivals == null || newRivals) rivals = BattleFlow.RandomRivals(rules, dice);
            var bout = new Bout(rules, map.Grid, dice);
            gremlins.Clear(); Fight = null;
            if (Farluck) { Fight = new FarluckFight(rules, bout, mine[0], FarluckKind, FarluckName, FarluckLevel, FarluckFear, FarluckCurse, FarluckFeature); foreach (var g in Fight.Gremlins) gremlins.Add(g); }
            else
            {
                bout.AddTeam("A", mine, map.Map.Starts(true).ToList(), "Your");
                bout.AddTeam("B", rivals, map.Map.Starts(false).ToList(), "Rival");
            }
            Flow = new BattleFlow(bout);
            if (Fight != null) { var fight = Fight; Flow.CustomStep = u => fight.Step(u, Flow.Cpu); Flow.Feature = fight.Hook(); Flow.Items = Larder(bout); }
            if (Lead != null) WearGear(Fight != null ? Fight.You : bout.Units.FirstOrDefault(x => x.Team == "A"));
            rolls.Clear(); faceLeft.Clear(); tray = null;
            bout.Rolled += r => rolls.Add(r);

            if (Hud == null)
            {
                var go = new GameObject("Battle HUD", typeof(RectTransform));
                Hud = go.AddComponent<BattleHud>();
                Hud.Build(cam, OnPress, () => Restart(false, false), () => Restart(true, true), CyclePace);
                Hud.SetPace(pace.ToString());
            }
            Hud.HideBanner(); Hud.HideCaption(); Hud.HideTip(); Hud.ClearTrays(); Hud.HideCard(); Hud.HideSpeaker(); Hud.HideScroll();
            Hud.SetTitle(Farluck ? FarluckTitle(FarluckKind) : "Sparring on the Comet");
            if (under == null) { under = Layer("Under Keepers", 50, out underMesh); over = Layer("Over Keepers", 5000, out overMesh); }
            foreach (var f in figures.Values) if (f != null) Kill(f.gameObject);
            figures.Clear(); drawnAt.Clear(); logShown = 0; shownLife.Clear(); cecilShown = false; holdLife = false;
            foreach (var u in bout.Units) Spawn(u);
            Flow.Begin();
            Refresh();
        }

        /// <summary>Where a Farluck fight is, for the top plate (the scene names from farluck.json).</summary>
        public static string FarluckTitle(string kind) => kind switch
        {
            "well" => "Farluck Farm · The spring well", "garden" => "Farluck Farm · The garden", "rotfang" => "Farluck Farm · The creek bed",
            "nest" => "The Creek Caves · Gremlin Nest", "cloaks" => "The Creek Caves · The Seal Chamber", _ => "Farluck Farm · The seed shed",
        };

        KeeperSpec Spec(TeamPick p)
        {
            var role = rules.Roles.ContainsKey(p.role) ? p.role : "Brawler"; var R = rules.Roles[role];
            var lf = rules.Lifeforms.ContainsKey(p.lifeform) ? p.lifeform : "Sapien";
            var branch = R.Branches.Contains(p.branch) ? p.branch : R.Branches[0];
            return new KeeperSpec(lf, role, branch, p.pick1, p.pick3, R.Main, p.skin);
        }

        MeshFilter Layer(string name, int order, out Mesh mesh)
        {
            var go = new GameObject(name, typeof(MeshFilter), typeof(MeshRenderer));
            go.transform.SetParent(transform, false);
            var mr = go.GetComponent<MeshRenderer>(); mr.sharedMaterial = GetComponent<MeshRenderer>().sharedMaterial; mr.sortingOrder = order;
            mesh = new Mesh { name = name };
            var mf = go.GetComponent<MeshFilter>(); mf.sharedMesh = mesh;
            return mf;
        }

        // ================================================================ Farluck Farm's shed fight
        readonly HashSet<Unit> gremlins = new HashSet<Unit>();
        static Sprite gremlinSprite;

        /// <summary>The plague gremlin, baked from farluck-adventure.html's gremlinArt (drawn at 0.78 on the board, feet at 15% up).</summary>
        static Sprite GremlinSprite()
        {
            if (gremlinSprite != null) return gremlinSprite;
            var tex = Resources.Load<Texture2D>("Farluck/gremlin");
            if (tex == null) { Debug.LogWarning("No gremlin art. Rebake with tools/make_farluck_data.mjs."); return null; }
            // 10 texture px per drawing unit, the drawing at 0.78 on a 30 px-per-unit board
            return gremlinSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, 6f / 40), 30 * 10 / .78f);
        }

        static Sprite cloakSprite;
        /// <summary>A red cloak, baked from farluck-adventure.html's cloakArt (5 texture px per unit, drawn at 0.45, feet 4 units up).</summary>
        static Sprite CloakSprite()
        {
            if (cloakSprite != null) return cloakSprite;
            var tex = Resources.Load<Texture2D>("Farluck/cloak");
            if (tex == null) { Debug.LogWarning("No red cloak art. Rebake with tools/make_farluck_data.mjs."); return GremlinSprite(); }
            return cloakSprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(.5f, 4f / 104), 30 * 5 / .45f);
        }

        void Spawn(Unit u)
        {
            var go = new GameObject(u.Name);
            go.transform.SetParent(transform, false);
            var sr = go.AddComponent<SpriteRenderer>();
            if (Fight != null && Fight.Gremlins.Contains(u)) gremlins.Add(u);   // reinforcements and Rotfang's helpers
            sr.sprite = Fight != null && Fight.Cloaks.Contains(u) ? CloakSprite() : gremlins.Contains(u) ? GremlinSprite() : KeeperArt.Get(u.Spec);
            if (Fight != null && u == Fight.Boss) go.transform.localScale = Vector3.one * 1.5f;   // Rotfang: a very big gremlin
            faceLeft[u] = u.Team != "A"; // the teams start facing each other
            figures[u] = sr;
            drawnAt[u] = Foot(u.Pos);
        }

        void Restart(bool newField, bool newRivals)
        {
            if (loop != null) StopCoroutine(loop);
            busy = null;
            Setup(newField, newRivals);
            if (Application.isPlaying) loop = StartCoroutine(Run());
        }

        void CyclePace() { pace = pace == Pace.Normal ? Pace.Fast : pace == Pace.Fast ? Pace.Slow : Pace.Normal; Hud.SetPace(pace.ToString()); }

        static void Kill(UnityEngine.Object o) { if (Application.isPlaying) Destroy(o); else DestroyImmediate(o); }

        // ================================================================ positions
        float Lift(Hex h) => map.Grid.Terrain(h).High ? 7 : 0;
        /// <summary>SVG px foot point of a Keeper on hex h (the prototype draws at the hex center, raised on hills).</summary>
        Vector2 Foot(Hex h) { var c = PrototypeMapView.Center(h); return new Vector2(c.x, c.y - Lift(h)); }
        Vector3 World(Vector2 px, float z = 0) => map.transform.TransformPoint(new Vector3(px.x / 30f, -px.y / 30f, z));
        Vector2 ToScreen(Vector2 px) => cam.WorldToScreenPoint(World(px));

        // ================================================================ the loop
        bool cecilShown;

        /// <summary>A Farluck fight's opening card: what's going on, and how to win. The garden spells out the crops.</summary>
        string CardText()
        {
            var w = Fight.Says;
            if (Fight.Kind == "garden") return GardenCardText(Fight.Plots.Count);
            return w.Open + (Fight.Kind == "rotfang" ? "\n\nBring Rotfang to 0 Life to calm it. Cecil is watching from the bank." : "");
        }

        /// <summary>The garden fight's card: how to protect the crops.</summary>
        public static string GardenCardText(int plots) =>
            "Gremlins are after the last beans!\n\n<b>Protect the crops</b>\n" +
            $"• The {plots} green plots in the middle hold 3 sprouts each.\n" +
            "• A gremlin that reaches a plot eats a sprout instead of fighting.\n" +
            "• Stand in their way, slow them down, or knock them out before they get there.\n" +
            "• Two more gremlins come in round 2.\n" +
            "• Hold out to the end of round 4 to win. Every sprout left is beans for Cecil.";

        IEnumerator Run()
        {
            if (Fight != null && Application.isPlaying)
            {   // the opening card waits for "Fight!" (Watch closes it by itself)
                Hud.ShowCard(Fight.Says.Title, CardText());
                float shown = 0;
                while (Hud.CardOpen && !(watch && (shown += Time.deltaTime) > 1.5f)) yield return null;
                Hud.HideCard();
            }
            while (true)
            {
                yield return PlayRolls(); // the round's Speed rolls
                if (Flow.Over)
                {
                    Refresh(); var r = Flow.Result(); LastWinner = Flow.B.Winner;
                    if (Fight != null)
                    {
                        bool won = Fight.Won; var w = Fight.Says;
                        LastWinner = won ? "A" : "B"; LastPlots = Fight.Kind == "garden" ? Fight.Plots.Select(p => p.Left).ToArray() : null; LastFear = Fight.Cave ? Fight.Fear : (int?)null;
                        string extra = Fight.Kind == "garden" && won ? $" {Fight.PlotsLeft} of {Fight.Plots.Count * 3} sprouts are left." : "";
                        r = won ? (w.Win, $"{w.WinText}{extra} {Flow.B.Round} rounds.") : ("Knocked out", $"{w.Lose} {Flow.B.Round} rounds.");
                        Hud.SetBackLabel(won ? w.Back : "Wake on the Comet");
                    }
                    Hud.ShowBanner(r.title, r.text); yield break;
                }
                if (Flow.CpuTurn || (watch && Flow.MyTurn))
                {
                    var u = Flow.Current;
                    Refresh(); Caption(u, NewLines().Append("Thinking…").ToList());
                    yield return Wait(.7f);
                    while (true)
                    {
                        var before = Snapshot();
                        bool did = Flow.CpuStep();
                        yield return Show(before);
                        if (!did || Flow.Over) break;
                        yield return Wait(.45f);
                    }
                    yield return Wait(.3f);
                }
                else if (Flow.MyTurn)
                {
                    Refresh(); var pre = NewLines(); if (pre.Count > 0) Caption(Flow.Current, pre); else Hud.HideCaption();
                    while (!Flow.Over && (Flow.MyTurn || busy != null))
                    {
                        if (busy != null) { var b = busy; yield return b; busy = null; Refresh(); }
                        else yield return null;
                    }
                    yield return Wait(.4f);
                }
                if (!Flow.Over) { Flow.NextTurn(); yield return PlayRolls(); var skipped = NewLines(); if (skipped.Count > 0 && !Flow.MyTurn) { Refresh(); Caption(null, skipped); yield return Wait(.9f); } }
            }
        }

        object Wait(float s) => new WaitForSeconds(s * PaceK);

        Dictionary<Unit, int> Snapshot() => Flow.B.Units.ToDictionary(u => u, u => u.Life);

        /// <summary>New log lines since last shown, as "Name: text" for other units' lines.</summary>
        List<string> NewLines()
        {
            var L = new List<string>(); var log = Flow.B.Log;
            for (; logShown < log.Count; logShown++) { var e = log[logShown]; L.Add(e.Unit == null || e.Unit == Flow.Current ? e.Text : e.Unit.Name + ": " + e.Text); }
            Hud.SetLog(log.Select(e => e.ToString()));
            return L;
        }

        void Caption(Unit u, List<string> lines)
        {
            SpawnNew();
            var at = u != null ? drawnAt[u] + new Vector2(0, -62) : new Vector2(384, 60);
            Hud.ShowCaption(u, lines, ToScreen(at));
        }

        /// <summary>After an action: the words over the actor, walking or hopping, Life numbers, and Keepers who give up.</summary>
        void SpawnNew() { foreach (var u in Flow.B.Units) if (!figures.ContainsKey(u)) Spawn(u); }

        IEnumerator Show(Dictionary<Unit, int> before)
        {
            SpawnNew();
            holdLife = true;   // the bars wait for the dice
            var actor = Flow.Current ?? Flow.B.Log.LastOrDefault(e => e.Unit != null)?.Unit;
            var lines = NewLines();
            var path = Flow.LastPath;
            foreach (var u in Flow.B.Units)
            {
                var to = Foot(u.Pos);
                if (drawnAt[u] == to) continue;
                if (u == actor && path != null && path.Count > 0)
                    foreach (var h in path) { yield return Glide(u, Foot(h), .15f); }
                else yield return Glide(u, to, .22f);
            }
            yield return PlayRolls();
            holdLife = false;   // the dice are down: the bars slide to the new Life
            if (lines.Count > 0) Caption(actor, lines);
            if (Fight != null && Fight.CecilHelped && !cecilShown && Application.isPlaying)
            {   // Cecil speaks up from the creek bank when his salve saves you
                cecilShown = true;
                var throws = lines.FirstOrDefault(l => l.Contains("Cecil throws"));
                Hud.ShowSpeaker(Resources.Load<Texture2D>("Farluck/face-cecil"), "Cecil", "\"Hang on, friend! The family salve. Catch!\"",
                    throws != null ? throws.Substring(throws.IndexOf("Cecil throws")).Replace("Cecil throws", "He throws").TrimEnd('.') + "." : null);
                float t = 0;
                while (Hud.SpeakerOpen && (t += Time.deltaTime) < (watch ? 1.5f : 6f)) yield return null;
                Hud.HideSpeaker();
            }
            foreach (var u in Flow.B.Units)
            {
                int d = before.TryGetValue(u, out var was) ? u.Life - was : 0;
                if (d < 0) Hud.Float(ToScreen(drawnAt[u] + new Vector2(0, -66)), d.ToString(), RoleLook.Hex("#a8321a"));
                else if (d > 0) Hud.Float(ToScreen(drawnAt[u] + new Vector2(0, -66)), "+" + d, RoleLook.Hex("#2b5f82"));
            }
            if (lines.Any(l => l.Contains(" · miss") || l.Contains("natural 1, miss")) && before.All(kv => kv.Key.Life == kv.Value))
            {
                var t = Flow.B.Units.FirstOrDefault(u => lines.Any(l => l.Contains("→ " + u.Name + ":")));
                if (t != null) Hud.Float(ToScreen(drawnAt[t] + new Vector2(0, -66)), "miss", RoleLook.Hex("#2c2416"));
            }
            Refresh();
            yield return Wait(.6f + .25f * Mathf.Min(4, lines.Count));
            foreach (var u in Flow.B.Units.Where(u => !u.Alive && figures[u].enabled)) yield return FadeOut(u);
        }

        // ================================================================ Crit Dice
        /// <summary>
        /// Shows the dice rolled since last time, in order, in front of whoever rolled them (prototype showRoll):
        /// the round's Speed rolls all at once, then each action's to-hit d20 in a new tray with its damage dice
        /// added beside it. Each roller turns to face their target first.
        /// </summary>
        IEnumerator PlayRolls()
        {
            SpawnNew();   // a gremlin that joined between rounds rolls Speed before anything else draws it
            while (rolls.Count > 0)
            {
                if (rolls[0].Speed)
                {
                    var group = rolls.TakeWhile(r => r.Speed).ToList(); rolls.RemoveRange(0, group.Count);
                    Hud.ClearTrays(); tray = null; placedTrays.Clear();
                    foreach (var r in group)
                    {
                        if (!figures[r.Attacker].enabled) continue;
                        AddFaces(Hud.NewTray(TraySpot(r.Attacker, null, out var dir), false), r, dir);
                    }
                    Refresh();
                    yield return Wait(.8f + .12f);
                    yield return Wait(1.1f); // time to read everyone's roll
                    continue;
                }
                var roll = rolls[0]; rolls.RemoveAt(0);
                var who = roll.Attacker;
                if (roll.Target != null && roll.Target != who) { Face(who, roll.Target); Refresh(); }
                bool fresh = tray == null || trayRoller != who || roll.Label == "to hit" || roll.Label == "roll" || roll.Label == "heal" || roll.Label == "payback";
                float d = 1;
                if (fresh) { placedTrays.Clear(); tray = Hud.NewTray(TraySpot(who, roll.Target, out d), true); trayRoller = who; }
                else d = faceLeft[who] ? -1 : 1;
                bool onScroll = roll.Label == "Calamity" || roll.Label == "Enhancement";
                if (!onScroll) { AddFaces(tray, roll, d); yield return Wait(.8f + .12f); }
                if ((roll.Label == "Calamity" || roll.Label == "Enhancement") && roll.Faces.Count > 0)
                {   // the D12 rolls on the scroll, like the I Crit You Not app: the whole table, the rows flicker, the rolled one lights up
                    bool cal = roll.Label == "Calamity"; int n = roll.Faces[0].Item2;
                    var rows = Enumerable.Range(1, 12).Select(k => cal ? (RulesData.CalamityName(k), RulesData.CalamityText(k)) : (RulesData.EnhancementName(k), RulesData.EnhancementText(k))).ToList();
                    bool teamA = who.Team == "A", mine = teamA && !watch;
                    if (Application.isPlaying) yield return Hud.ScrollRoll(cal, n, who.Name, rows, teamA, mine, RoleLook.Frame(who.Role), PaceK);
                    else Hud.ShowScrollStill(cal, n, who.Name, rows, teamA, RoleLook.Frame(who.Role), true);
                }
            }
        }

        void AddFaces(RectTransform t, RollShown r, float dir)
        {
            float size = 30 * PxScale(), secs = Application.isPlaying ? .8f * PaceK : 0;
            bool teamA = r.Attacker.Team == "A";
            for (int i = 0; i < r.Faces.Count; i++)
            {
                var (sides, value) = r.Faces[i];
                // the glow goes on the deciding die: a crit or natural-1 d20, or the Calamity and Enhancement d12
                bool deciding = i == 0 && (sides == 20 || sides == 12) && !r.Damage;
                Hud.AddDie(t, sides, value, teamA, i == 0 ? r.Label : null, deciding && r.Crit, deciding && r.Fumble, size, secs, dir);
            }
        }

        /// <summary>Screen pixels per prototype pixel (the prototype sizes dice and trays by its own scale).</summary>
        float PxScale() { var p = new Vector2(384, 200); return Mathf.Abs(ToScreen(p + Vector2.right).x - ToScreen(p).x); }

        readonly List<Vector2> placedTrays = new List<Vector2>();   // the trays showing now (screen points), so new ones don't land on them

        /// <summary>Where a roller's tray lands: beside them, toward the target (or the way they face). When that spot would cover
        /// another Keeper or a tray already showing (two neighbors facing each other both rolling Speed), it tries the other
        /// side, then above their head, then below their feet.</summary>
        Vector2 TraySpot(Unit u, Unit target, out float dir)
        {
            var f = drawnAt[u];
            dir = target != null && target != u ? Mathf.Sign(drawnAt[target].x - f.x) : 0;
            if (dir == 0) dir = faceLeft[u] ? -1 : 1;
            float k = PxScale(), side = 46 * Mathf.Max(.7f, k);
            var foot = ToScreen(f);
            var spots = new[] { (foot + new Vector2(dir * side, -4 * k), dir), (foot + new Vector2(-dir * side, -4 * k), -dir), (foot + new Vector2(0, 76 * k), dir), (foot + new Vector2(0, -34 * k), dir) };
            bool Free(Vector2 p)
            {
                foreach (var o in Flow.B.Units)
                {   // a figure stands from its feet up about 50 prototype pixels
                    if (o == u || !o.Alive || !figures[o].enabled) continue;
                    var of = ToScreen(drawnAt[o]);
                    if (Mathf.Abs(p.x - of.x) < 26 * k && p.y > of.y - 16 * k && p.y < of.y + 56 * k) return false;
                }
                foreach (var t in placedTrays) if (Mathf.Abs(p.x - t.x) < 44 * k && Mathf.Abs(p.y - t.y) < 40 * k) return false;
                return true;
            }
            var pick = spots[0];
            foreach (var sp in spots) if (Free(sp.Item1)) { pick = sp; break; }
            dir = pick.Item2; placedTrays.Add(pick.Item1);
            return pick.Item1;
        }

        void Face(Unit u, Unit target)
        {
            float dx = drawnAt[target].x - drawnAt[u].x;
            if (Mathf.Abs(dx) > .5f) faceLeft[u] = dx < 0;
        }

        /// <summary>Lays out every pending roll at once, still (for screenshots without Play mode).</summary>
        public void DrawRollsNow() { var e = PlayRolls(); while (e.MoveNext()) { } Refresh(); }

        /// <summary>Which way each Keeper faces (true = left), for tests.</summary>
        public bool FacesLeft(Unit u) => faceLeft[u];

        IEnumerator Glide(Unit u, Vector2 to, float secs)
        {
            var from = drawnAt[u]; float t = 0; secs *= Mathf.Min(1.4f, PaceK);
            if (Mathf.Abs(to.x - from.x) > .5f) faceLeft[u] = to.x < from.x; // face the way you walk
            while (t < secs) { t += Time.deltaTime; drawnAt[u] = Vector2.Lerp(from, to, Mathf.SmoothStep(0, 1, t / secs)); Refresh(); yield return null; }
            drawnAt[u] = to; Refresh();
        }

        IEnumerator FadeOut(Unit u)
        {
            var sr = figures[u]; float t = 0;
            while (t < .6f) { t += Time.deltaTime; sr.color = new Color(1, 1, 1, 1 - t / .6f); yield return null; }
            sr.enabled = false; Refresh();
        }

        // ================================================================ input
        /// <summary>Presses an action, as the action bar does.</summary>
        public void OnPress(string act)
        {
            if (!Flow.MyTurn || watch || busy != null) return;
            Hud.HideTip();
            var before = Snapshot();
            if (Flow.Press(act)) busy = Show(before);
            Refresh();
        }

        /// <summary>Clicks a hex for the chosen action, as the mouse does. True if the action happened.</summary>
        public bool ClickHex(Hex h)
        {
            if (!Flow.MyTurn || watch || busy != null || Flow.Mode == null) return false;
            var before = Snapshot();
            bool did = Flow.Click(h);
            if (did) busy = Show(before);
            Refresh();
            return did;
        }

        /// <summary>True while an action is still being shown (walking, numbers, captions).</summary>
        public bool Busy => busy != null;

        void Update()
        {
            if (Flow == null || cam == null) return;
            var mouse = Mouse.current; if (mouse == null) return;
            var sp = mouse.position.ReadValue();
            bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
            Unit unitHit = null;
            var newHover = overUi ? null : Pick(sp, out unitHit);
            if (newHover != hover || unitHit != hoverUnit)
            {
                hover = newHover; hoverUnit = unitHit;
                if (hoverUnit != null && Flow.Mode == null) Hud.ShowTip(UnitTip(hoverUnit), sp); else if (!overUi) Hud.HideTip();
                Refresh();
            }
            if (Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame) { Flow.CancelMode(); Refresh(); }
            if (mouse.rightButton.wasPressedThisFrame) { Flow.CancelMode(); Refresh(); }
            if (mouse.leftButton.wasPressedThisFrame && !overUi && hover.HasValue)
            {
                ClickHex(hover.Value);
            }
        }

        // Life bars show a Life that waits for the dice: while an action's dice tumble it holds, then it slides to the new
        // Life as the dice land (with the damage numbers). Outside Play mode (screenshots) the bars show Life as it is.
        readonly Dictionary<Unit, float> shownLife = new Dictionary<Unit, float>();
        bool holdLife;
        /// <summary>The Fear meter's color, over the Keepers and in the bar.</summary>
        public static readonly Color FearC = SvgPainter.Hex("#8a5ad0");
        public float ShownLife(Unit u) => Application.isPlaying && shownLife.TryGetValue(u, out var v) ? v : u.Life;

        void LateUpdate()
        {
            FitCamera();
            if (Flow == null || holdLife) return;
            bool moved = false;
            foreach (var u in Flow.B.Units)
            {
                if (!shownLife.TryGetValue(u, out var v)) { shownLife[u] = u.Life; continue; }
                if (Mathf.Approximately(v, u.Life)) continue;
                shownLife[u] = Mathf.MoveTowards(v, u.Life, Mathf.Max(6, u.Max * .9f) * Time.deltaTime / Mathf.Max(.35f, PaceK)); moved = true;
            }
            if (moved) Refresh();
        }

        /// <summary>Keeps the whole field in view inside the frame, above the action bar.</summary>
        public void FitCamera()
        {
            if (cam == null || Hud == null) return;
            Hud.FitTo(cam.pixelWidth, cam.pixelHeight);
            float W = cam.pixelWidth, H = cam.pixelHeight, bar = Hud.BarPixels, fr = Hud.FramePixels;
            float regionW = W - 2 * fr, regionH = H - bar - 2 * fr;
            if (regionW <= 0 || regionH <= 0) return;
            const float boxW = 768f / 30f, boxH = 395f / 30f;
            float unitsPerPx = Mathf.Max(boxW / regionW, boxH / regionH);
            cam.orthographicSize = H * unitsPerPx / 2;
            var center = World(new Vector2(384, 197.5f));
            float shiftPx = (bar) / 2; // the field's middle sits half the bar above the screen's middle
            cam.transform.position = new Vector3(center.x, center.y - shiftPx * unitsPerPx, cam.transform.position.z);
        }

        /// <summary>The hex under a screen point (a Keeper's whole figure counts as its hex).</summary>
        Hex? Pick(Vector2 screen, out Unit unit)
        {
            unit = null;
            SpawnNew();
            var w = cam.ScreenToWorldPoint(new Vector3(screen.x, screen.y, -cam.transform.position.z));
            var l = map.transform.InverseTransformPoint(w); var px = new Vector2(l.x * 30, -l.y * 30);
            foreach (var u in Flow.B.Units.Where(u => u.Alive).OrderByDescending(u => drawnAt[u].y))
            {
                var f = drawnAt[u];
                if (px.x >= f.x - 16 && px.x <= f.x + 16 && px.y >= f.y - 48 && px.y <= f.y + 6) { unit = u; return u.Pos; }
            }
            Hex? best = null; float bd = float.MaxValue;
            for (int r = 0; r < map.Grid.Rows; r++)
                for (int c = 0; c < map.Grid.Cols; c++)
                {
                    var h = new Hex(c, r); var ctr = Foot(h);
                    float dx = px.x - ctr.x, dy = (px.y - ctr.y) / .62f, d = dx * dx + dy * dy;
                    if (d < bd) { bd = d; best = h; }
                }
            return bd <= PrototypeMapView.HS * PrototypeMapView.HS ? best : null;
        }

        string UnitTip(Unit u)
        {
            var B = Flow.B;
            var s = $"{u.Name}\n{u.Lifeform} · {u.Branch}{(u.Team != "A" ? " · computer" : "")}\nLife {u.Life}/{u.Max} · Defense {u.Def} · Move {B.MoveRange(u)}\n"
                + string.Join(" · ", new[] { Stat.P, Stat.E, Stat.S, Stat.C }.Select(k => $"{BattleFlow.StatWord(k)} {B.Stat(u, k)}"))
                + $"\n{u.Weapon}: 1d6+{BattleFlow.StatWord(u.Main)}{(u.RoleDamage != 0 ? "+1" : "")}, range {u.WeaponRange}";
            for (int i = 0; i < u.Abilities.Length; i++)
                s += $"\n{u.Abilities[i].Name} ({(u.Cooldown[i] > 0 ? "resting " + u.Cooldown[i] : "ready")}{BattleFlow.RangeText(u.Abilities[i])})";
            var tags = BattleFlow.Tags(u);
            if (tags.Count > 0) s += "\n" + string.Join(", ", tags.Select(t => t.text));
            return s;
        }

        // ================================================================ drawing
        static readonly Color TeamA = SvgPainter.Hex("#c9922c"), TeamB = SvgPainter.Hex("#b5462a"), InkC = SvgPainter.Hex("#2c2416");

        static Vector2[] HexPts(float x, float y, float s)
        {
            var p = new Vector2[6];
            for (int i = 0; i < 6; i++) { float a = Mathf.PI / 3 * i; p[i] = new Vector2(x + s * Mathf.Cos(a), y + s * Mathf.Sin(a) * .62f); }
            return p;
        }

        /// <summary>Redraws Keepers, rings, lit hexes, target circles and Life bars, and the HUD, from the current state.</summary>
        public void Refresh()
        {
            if (Flow == null) return;
            var B = Flow.B; var cur = B.Current; bool over = B.Over;
            SpawnNew();
            var (targets, lit) = Flow.Targets();
            var U = new SvgPainter(); var O = new SvgPainter();
            if (Fight != null)
                foreach (var p in Fight.Plots)
                {   // the garden's plots: soil, a green edge, and a sprout for each one left
                    var c = Foot(p.At);
                    U.Shape(HexPts(c.x, c.y, PrototypeMapView.HS - 4), SvgPainter.Hex(p.Left > 0 ? "#5a3e26" : "#2a1a10", .33f), SvgPainter.Hex(p.Left > 0 ? "#8fc274" : "#6a5a3a"), 3);
                    for (int k = 0; k < p.Left; k++) U.Ellipse(c.x - 8 + k * 8, c.y - 3, 2.5f, 7, SvgPainter.Hex("#8fc274"), SvgPainter.Hex("#1d3a14"), 1);
                }

            if (lit != null)
                foreach (var h in lit)
                {
                    var c = Foot(h);
                    U.Shape(HexPts(c.x, c.y, PrototypeMapView.HS - 3), new Color(1, 1, 1, .33f), InkC, 1.5f);
                }
            if (hover.HasValue && Flow.MyTurn && Flow.Mode != null)
            {
                var c = Foot(hover.Value); U.Stroke(HexPts(c.x, c.y, PrototypeMapView.HS - 2), true, 2.5f, SvgPainter.Hex("#ffe2a0"));
            }

            foreach (var u in B.Units)
            {
                var sr = figures[u]; if (!u.Alive && !sr.enabled) continue;
                var f = drawnAt[u];
                sr.transform.position = World(f + new Vector2(0, 4), -0.01f);
                sr.sortingOrder = 100 + Mathf.RoundToInt(f.y);
                sr.flipX = faceLeft[u];
                if (!u.Alive) continue;
                var team = u.Team == "A" ? TeamA : TeamB;
                U.Ellipse(f.x, f.y + 4, 17, 7, new Color(0, 0, 0, .2f));
                U.Ellipse(f.x, f.y + 4, 19, 8, null, team, 3);
                if (u == cur && !over) U.Ellipse(f.x, f.y + 4, 25, 11, null, InkC, 2);
                if (u.Fx.Root > 0 || u.Fx.HeldDice != null) U.Ellipse(f.x, f.y + 2, 15, 5, null, SvgPainter.Hex("#4f6b3a"), 3);
                if (targets.Contains(u))
                    O.Ellipse(f.x, f.y - 14, 23, 24, null, cur != null && u.Team == cur.Team ? SvgPainter.Hex("#3f6f8f") : TeamB, 3);
                if (u == hoverUnit && targets.Contains(u)) O.Ellipse(f.x, f.y - 14, 26, 27, null, SvgPainter.Hex("#ffe2a0"), 2);
                // Life bar above the head.
                float w = 32, top = f.y - 58;
                O.Rect(f.x - w / 2, top, w, 5, SvgPainter.Hex("#2c2416", .6f));
                O.Rect(f.x - w / 2, top, w * Mathf.Clamp01(ShownLife(u) / u.Max), 5, team);
                if (u.Fear > 0) { O.Rect(f.x - w / 2, top + 6, w, 3, SvgPainter.Hex("#2c2416", .6f)); O.Rect(f.x - w / 2, top + 6, w * u.Fear / 10f, 3, FearC); }   // Fear, under the Life bar (N8, Dec 3)
            }
            U.ToMesh(underMesh); O.ToMesh(overMesh);

            // HUD: the frame follows whoever's turn it is; the bar shows your Keeper (yours during the rivals' turns).
            Hud.SetRole(cur?.Role ?? mine[0].Role);
            Hud.RoundNote = Fight != null && Fight.Kind == "garden" ? $" of 4 · {Fight.PlotsLeft} of {Fight.Plots.Count * 3} sprouts left" : "";
            Hud.SetTop(B.Round, over, B.Order, cur, B.Turn);
            var shown = cur != null && cur.Team == "A" && !over ? cur : B.Units.FirstOrDefault(x => x.Team == "A" && x.Alive) ?? B.Units.First(x => x.Team == "A");
            Hud.SetBar(Flow, shown, Flow.MyTurn && !watch, shown != null ? ShownLife(shown) : (float?)null);
            Hud.SetHint(Flow.Hint(hover));
            FitCamera();
        }
    }
}
