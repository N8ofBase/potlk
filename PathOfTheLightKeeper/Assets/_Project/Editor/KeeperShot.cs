using System;
using System.IO;
using LightKeeper.Game.Battle;
using LightKeeper.Game.Map.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Screenshot of the prototype-look Sparring Field with Keepers standing on the start hexes (no Play mode needed).
    /// Menu: Light Keeper → Screenshot Keepers on the Sparring Field. Batch: -executeMethod LightKeeper.EditorTools.KeeperShot.CaptureBatch
    /// Writes ../TestResults/sparring-3v3-keepers.png and leaves the scene file unchanged.
    /// </summary>
    public static class KeeperShot
    {
        const string ScenePath = "Assets/_Project/Scenes/Sparring3v3_Prototype.unity";

        [MenuItem("Light Keeper/Screenshot Keepers on the Sparring Field")]
        public static void CaptureMenu() => Capture(Path.GetFullPath("../TestResults/sparring-3v3-keepers.png"));

        public static void CaptureBatch()
        {
            try { Capture(Path.GetFullPath("../TestResults/sparring-3v3-keepers.png")); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Capture(string path)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var map = UnityEngine.Object.FindAnyObjectByType<PrototypeMapView>() ?? throw new Exception("no PrototypeMapView in " + ScenePath);
            map.Build();
            var keepers = map.GetComponent<SparringKeepers>() ?? map.gameObject.AddComponent<SparringKeepers>();
            keepers.Place();
            foreach (var sr in keepers.GetComponentsInChildren<SpriteRenderer>())
                Debug.Log($"[KeeperShot] {sr.name}: {(sr.sprite != null ? sr.sprite.name + " " + sr.sprite.rect.size + " ppu " + sr.sprite.pixelsPerUnit : "MISSING")}");
            var cam = Camera.main ?? throw new Exception("no Main Camera in " + ScenePath);

            const int w = 1536, h = 790;
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 };
            // Render twice: in batch mode the first render after new sprites appear draws them all with one texture.
            cam.targetTexture = rt; cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
            // Reopen from disk so the added Keepers are never saved into the scene.
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Debug.Log("[KeeperShot] wrote " + path);
        }
    }
}
