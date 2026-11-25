using System;
using System.IO;
using System.Linq;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Map.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using LightKeeper.Core.Battle;
using UnityEngine;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Screenshots of the playable 3v3 without Play mode: plays turns through BattleFlow, then captures
    /// (1) your turn with Move chosen, (2) your turn with a target chosen if one is in reach, (3) the end banner.
    /// Menu: Light Keeper → Screenshot the Playable 3v3. Batch: -executeMethod LightKeeper.EditorTools.BattleShot.CaptureBatch
    /// Writes ../TestResults/battle-*.png and leaves the scene file unchanged.
    /// </summary>
    public static class BattleShot
    {
        const string ScenePath = "Assets/_Project/Scenes/Sparring3v3_Prototype.unity";

        [MenuItem("Light Keeper/Screenshot the Playable 3v3")]
        public static void CaptureMenu() => Capture(Path.GetFullPath("../TestResults"));

        public static void CaptureBatch()
        {
            try { Capture(Path.GetFullPath("../TestResults")); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Capture(string dir)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var map = UnityEngine.Object.FindAnyObjectByType<PrototypeMapView>() ?? throw new Exception("no PrototypeMapView in " + ScenePath);
            map.seed = 20261117; map.Build();
            var battle = map.gameObject.AddComponent<SparringBattle>();
            battle.diceSeed = 4242;
            battle.Setup();
            var f = battle.Flow;
            var cam = Camera.main;
            Directory.CreateDirectory(dir);
            // Render at the screenshot size from the start, so dice and captions are placed for this screen.
            rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt; battle.Refresh(); Canvas.ForceUpdateCanvases();

            // The round starts: everyone rolls Speed in front of them.
            battle.SnapFigures(); battle.DrawRollsNow();
            Shot(cam, battle, Path.Combine(dir, "battle-speed.png"));

            // Play the computer until it's your turn.
            void ToMyTurn() { int g = 0; while (!f.Over && !f.MyTurn && g++ < 200) { if (f.CpuTurn) while (f.CpuStep()) { } else f.NextTurn(); } }
            ToMyTurn();
            f.Press("move"); battle.SnapFigures(); battle.DrawRollsNow(); battle.Hud.ClearTrays();
            Shot(cam, battle, Path.Combine(dir, "battle-move.png"));
            // the same screen in odd window shapes: the field, frame and bar should all fit
            foreach (var (name, w, h) in new[] { ("battle-short-wide", 1864, 540), ("battle-tall", 1000, 1000) })
            {
                var keep = rt; rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt;
                battle.FitCamera(); battle.SnapFigures(); battle.Hud.ClearTrays();
                Shot(cam, battle, Path.Combine(dir, name + ".png"));
                cam.targetTexture = keep; rt.Release(); UnityEngine.Object.DestroyImmediate(rt); rt = keep;
                battle.FitCamera(); battle.SnapFigures();
            }

            // Walk toward the rivals, then pick something that has a target.
            var hexes = f.Targets().Hexes;
            if (hexes != null && hexes.Count > 0) f.Click(hexes.OrderBy(h => f.B.EnemiesOf(f.Current).Min(e => Core.Grid.HexGrid.Distance(e.Pos, h))).First());
            int guard = 0;
            while (!f.Over && guard++ < 400)
            {
                ToMyTurn(); if (f.Over) break;
                var on = f.Actions().Where(b => b.On && b.Act != "move" && b.Act != "end" && b.Act != "defend").ToList();
                var pick = on.FirstOrDefault(b => b.Act == "attack") ?? on.FirstOrDefault();
                if (pick != null && !f.Press(pick.Act) && f.Targets().Units.Count > 0) break;
                if (f.MyTurn) { if (f.Actions().First(b => b.Act == "move").On && f.Current.FreeMove) { f.Press("move"); var hx = f.Targets().Hexes; f.Click(hx.OrderBy(h => f.B.EnemiesOf(f.Current).Min(e => Core.Grid.HexGrid.Distance(e.Pos, h))).First()); } else f.Press("end"); }
            }
            battle.SnapFigures(); battle.DrawRollsNow(); battle.Hud.ClearTrays();
            Shot(cam, battle, Path.Combine(dir, "battle-target.png"));

            // Hit the first circled foe: the Keeper turns to face them and rolls in front of them.
            var tg = f.Targets().Units;
            if (tg.Count > 0) { var me = f.Current; f.Click(tg[0].Pos); battle.SnapFigures(); battle.DrawRollsNow(); Debug.Log($"[BattleShot] {me.Name} faces {(battle.FacesLeft(me) ? "left" : "right")} toward {tg[0].Name}"); }
            Shot(cam, battle, Path.Combine(dir, "battle-roll.png"));
            battle.Hud.ClearTrays();

            // the Calamity scroll, the garden fight's card, and Cecil speaking up (shown still, as they look once open)
            var who = f.Current ?? f.B.Units.First(u => u.Team == "A");
            var calRows = Enumerable.Range(1, 12).Select(x => (RulesData.CalamityName(x), RulesData.CalamityText(x))).ToList();
            var enhRows = Enumerable.Range(1, 12).Select(x => (RulesData.EnhancementName(x), RulesData.EnhancementText(x))).ToList();
            battle.Hud.ShowScrollStill(true, 2, who.Name, calRows, true, RoleLook.Frame(who.Role), false);
            Shot(cam, battle, Path.Combine(dir, "battle-scroll.png"));
            battle.Hud.ShowScrollStill(true, 2, who.Name, calRows, true, RoleLook.Frame(who.Role), true);
            Shot(cam, battle, Path.Combine(dir, "battle-scroll-reveal.png"));
            battle.Hud.ShowScrollStill(false, 7, who.Name, enhRows, true, RoleLook.Frame(who.Role), false);
            Shot(cam, battle, Path.Combine(dir, "battle-scroll-enhancement.png")); battle.Hud.HideScroll();
            battle.Hud.ShowCard(LightKeeper.Core.Battle.FarluckFight.Text["garden"].Title, SparringBattle.GardenCardText(4));
            Shot(cam, battle, Path.Combine(dir, "battle-garden-card.png")); battle.Hud.HideCard();
            battle.Hud.ShowSpeaker(Resources.Load<Texture2D>("Farluck/face-cecil"), "Cecil", "\"Hang on, friend! My grandmother's salve. Catch!\"", "He throws a jar of Snarp Root Salve from the bank! You heal 15 Life.");
            Shot(cam, battle, Path.Combine(dir, "battle-cecil.png")); battle.Hud.HideSpeaker();

            // play on to the next round's Speed rolls, with the two sides close: no die should cover a Keeper or another die
            {
                int round = f.B.Round, g2 = 0;
                while (!f.Over && f.B.Round == round && g2++ < 400)
                {
                    if (f.TurnFinished) { f.NextTurn(); continue; }
                    var u = f.Current; if (u == null) { f.NextTurn(); continue; }
                    if (u.Team == "A") { f.Cpu.TakeTurn(u); } else while (f.CpuStep()) { }
                }
                battle.SnapFigures(); battle.DrawRollsNow();
                Shot(cam, battle, Path.Combine(dir, "battle-speed-close.png"));
                battle.Hud.ClearTrays();
            }

            // Play it out (the computer for both sides), then the banner.
            f.CancelMode();
            guard = 0;
            while (!f.Over && guard++ < 2000)
            {
                if (f.TurnFinished) { f.NextTurn(); continue; }
                var u = f.Current; if (u == null) { f.NextTurn(); continue; }
                if (u.Team == "A") { f.Cpu.TakeTurn(u); } else while (f.CpuStep()) { }
            }
            battle.SnapFigures();
            var r = f.Result(); battle.Hud.ShowBanner(r.title, r.text);
            Shot(cam, battle, Path.Combine(dir, "battle-end.png"));
            Debug.Log($"[BattleShot] {r.title}: {r.text} Log lines: {f.B.Log.Count}");
            cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        const int W = 1536, H = 864;
        static RenderTexture rt;

        static void Shot(Camera cam, SparringBattle battle, string path)
        {
            int w = rt.width, h = rt.height;
            battle.Refresh();
            Canvas.ForceUpdateCanvases();
            battle.Refresh();
            Canvas.ForceUpdateCanvases();
            cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev;
            UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[BattleShot] wrote " + path);
        }
    }
}
