using System;
using System.IO;
using System.Linq;
using LightKeeper.Game.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Builds Scenes/Start.unity (the opening: narration, Create Your Past, the name, waking, the long mirror) as the
    /// first scene in the build, then walks the story without Play mode and saves screenshots to ../TestResults/story-*.png.
    /// Uses its own save file, never your real one. Menu: Light Keeper → Build the Opening.
    /// Batch: -executeMethod LightKeeper.EditorTools.StoryBuilder.BuildBatch
    /// </summary>
    public static class StoryBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/Start.unity";
        const int W = 1536, H = 864;

        [MenuItem("Light Keeper/Build the Opening")]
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
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);
            var flow = new GameObject("Story").AddComponent<StoryFlow>();
            flow.storyJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/story.json");
            flow.dialogJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Dialog/castle-comet.json");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Story] built " + ScenePath);
        }

        static void Shots(string dir)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameSave.PathOverride = Path.Combine(Path.GetTempPath(), "lightkeeper-story-shot.json");
            GameSave.Delete();
            var flow = UnityEngine.Object.FindAnyObjectByType<StoryFlow>();
            var cam = Camera.main;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Directory.CreateDirectory(dir);
            try
            {
                flow.diceSeed = 5;
                flow.Setup();
                void Shot(string name) { flow.Layout(); Canvas.ForceUpdateCanvases(); flow.Layout(); Canvas.ForceUpdateCanvases(); cam.Render(); cam.Render(); Save(rt, Path.Combine(dir, "story-" + name + ".png")); }

                flow.ShowOpening(0); Shot("1-love");
                flow.ShowOpening(3); Shot("2-peoples");
                flow.ShowOpening(8); Shot("3-title");
                flow.ShowPick(); flow.Draft.Lifeform = "Leyf"; flow.Draft.Skin = 1; flow.Draft.Role = "Maverick"; flow.ShowPick(); Shot("4-pick");
                flow.StartIntro(); Shot("5-intro");
                flow.Box.Choose(2); flow.Box.Choose(1); Shot("6-intro-step3");
                flow.Box.Choose(2); Shot("7-intro-end");
                flow.Box.Advance();               // the golden end: on to the name
                Shot("8-name");
                flow.ChooseName("Tamsin");
                Shot("9-future");
                flow.Save.phase = GameSave.Wake; flow.ShowBarracks("wake1"); Shot("10-wake");
                for (int k = 0; k < 12 && flow.Screen == "barracks"; k++) { if (flow.Box.Runner.Choices.Count > 0) flow.Box.Choose(0); else flow.Box.Advance(); }
                Shot("11-mirror");
                flow.MirrorTab = "feature"; flow.ShowMirror(true); Shot("11a-mirror-feature");
                flow.MirrorTab = "focus"; flow.ShowMirror(true); Shot("11c-mirror-focus");
                { var role = flow.Draft.Role; flow.Draft.Role = "Soul Seer"; flow.MirrorTab = "feature"; flow.ShowMirror(true); Shot("11b-mirror-soul-seer"); flow.Draft.Role = role; flow.MirrorTab = "look"; flow.ShowMirror(true); }   // Wise has the longest Feature words
                flow.Become(true, "Tamsin");
                Shot("12-mission");
                Debug.Log($"[Story] {flow.Save.heroName}: {flow.Save.lifeform} {flow.Save.role}, Style {flow.Save.style} from [{string.Join(",", flow.Save.votes)}], clues {flow.Save.clues.Count}, weapon {flow.Save.weapon}, phase {flow.Save.phase}");
            }
            finally
            {
                cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
                GameSave.Delete(); GameSave.PathOverride = null;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        static void Save(RenderTexture rt, string path)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev; UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[Story] wrote " + path);
        }
    }
}
