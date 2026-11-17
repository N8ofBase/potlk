using System;
using System.IO;
using System.Linq;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Map.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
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

            // Play the computer until it's your turn.
            void ToMyTurn() { int g = 0; while (!f.Over && !f.MyTurn && g++ < 200) { if (f.CpuTurn) while (f.CpuStep()) { } else f.NextTurn(); } }
            ToMyTurn();
            f.Press("move"); battle.SnapFigures();
            Shot(cam, battle, Path.Combine(dir, "battle-move.png"));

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
            battle.SnapFigures();
            Shot(cam, battle, Path.Combine(dir, "battle-target.png"));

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
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void Shot(Camera cam, SparringBattle battle, string path)
        {
            const int w = 1536, h = 864;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            battle.Refresh();
            Canvas.ForceUpdateCanvases();
            battle.Refresh();
            Canvas.ForceUpdateCanvases();
            cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[BattleShot] wrote " + path);
        }
    }
}
