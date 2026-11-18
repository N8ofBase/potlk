using System;
using System.IO;
using System.Linq;
using LightKeeper.Game.Dialog;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Builds Scenes/CastleTalk.unity (talk to the Castle Comet folk) and takes screenshots of the dialog screen
    /// without Play mode. Menu: Light Keeper → Build Castle Talk Scene.
    /// Batch: -executeMethod LightKeeper.EditorTools.CastleTalkBuilder.BuildBatch (builds, then writes ../TestResults/talk-*.png).
    /// </summary>
    public static class CastleTalkBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/CastleTalk.unity";
        const int W = 1536, H = 864;

        [MenuItem("Light Keeper/Build Castle Talk Scene")]
        public static void BuildMenu() { Build(); Shots(Path.GetFullPath("../TestResults")); }

        public static void BuildBatch()
        {
            try { Build(); Shots(Path.GetFullPath("../TestResults")); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = new Color(.05f, .06f, .12f);
            camGo.transform.position = new Vector3(0, 0, -10);
            var talk = new GameObject("Castle Talk").AddComponent<CastleTalk>();
            talk.dialogJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Dialog/castle-comet.json");
            talk.rulesJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Rules/rules.json");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[CastleTalk] built " + ScenePath);
        }

        static void Shots(string dir)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            var talk = UnityEngine.Object.FindAnyObjectByType<CastleTalk>();
            var cam = Camera.main;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Directory.CreateDirectory(dir);
            talk.diceSeed = 11; talk.style = "Shy"; talk.lifeform = "Leyf"; talk.role = "Maverick";
            talk.Setup();
            Canvas.ForceUpdateCanvases();

            // 1. Wexler, with your Shy answer and his Charm check showing.
            talk.Box.Open("wexler");
            Shot(cam, rt, Path.Combine(dir, "talk-wexler.png"));
            // 2. Ask for his notes: the Charm roll decides his reply.
            int check = talk.Box.Runner.Choices.FindIndex(c => !c.IsStyle && c.Answer.Check > 0);
            talk.Box.Choose(check);
            Debug.Log("[CastleTalk] " + talk.Box.Runner.Text + " | " + string.Join(", ", talk.State.Clues));
            talk.RefreshNow(); Shot(cam, rt, Path.Combine(dir, "talk-check.png"));
            talk.Box.Close();

            // 3. No Style yet: the opening questions, then the Style picker.
            talk.style = ""; talk.Setup(); Canvas.ForceUpdateCanvases();
            talk.Box.Open("bruxanna");
            talk.Box.Choose(1); talk.Box.Choose(1); talk.Box.Choose(2);
            Shot(cam, rt, Path.Combine(dir, "talk-style.png"));
            talk.Box.Choose(0);
            Shot(cam, rt, Path.Combine(dir, "talk-bruxanna.png"));

            cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        static void Shot(Camera cam, RenderTexture rt, string path)
        {
            Canvas.ForceUpdateCanvases(); Canvas.ForceUpdateCanvases();
            cam.Render(); cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev; UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[CastleTalk] wrote " + path);
        }
    }
}
