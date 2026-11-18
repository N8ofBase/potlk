using System;
using System.IO;
using System.Linq;
using LightKeeper.Game.Map.Prototype;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Builds Scenes/Sparring3v3_Prototype.unity: the Sparring Field drawn like the HTML prototype, with no asset packs.
    /// Menu: Light Keeper → Build Sparring Map (Prototype Look). Batch: -executeMethod LightKeeper.EditorTools.PrototypeMapBuilder.BuildBatch
    /// </summary>
    public static class PrototypeMapBuilder
    {
        const string MapPath = "Assets/_Project/Data/Maps/sparring-3v3.json";
        const string MatDir = "Assets/_Project/Art/Materials";
        const string MatPath = MatDir + "/VertexColorUnlit.mat";
        const string ScenePath = "Assets/_Project/Scenes/Sparring3v3_Prototype.unity";

        [MenuItem("Light Keeper/Build Sparring Map (Prototype Look)")]
        public static void BuildMenu() => Build(Path.GetFullPath("../TestResults/sparring-3v3-prototype.png"));

        public static void BuildBatch()
        {
            try { Build(Path.GetFullPath("../TestResults/sparring-3v3-prototype.png")); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build(string shot)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            Directory.CreateDirectory(MatDir); AssetDatabase.Refresh();
            var mat = AssetDatabase.LoadAssetAtPath<Material>(MatPath);
            if (mat == null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? throw new Exception("URP 2D unlit sprite shader not found");
                mat = new Material(shader) { name = "VertexColorUnlit" };
                AssetDatabase.CreateAsset(mat, MatPath);
            }

            var light = new GameObject("Global Light 2D").AddComponent<Light2D>();
            light.lightType = Light2D.LightType.Global;

            var go = new GameObject("Sparring Field (prototype look)");
            go.AddComponent<MeshRenderer>().sharedMaterial = mat;
            var view = go.AddComponent<PrototypeMapView>();
            view.mapJson = AssetDatabase.LoadAssetAtPath<TextAsset>(MapPath);
            view.Build();

            // Frame the prototype's viewBox (0 0 768 395).
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = SvgPainterColor("#55602e");
            cam.orthographicSize = 395f / 2 / 30f;
            camGo.transform.position = new Vector3(768f / 2 / 30f, -395f / 2 / 30f, -10);

            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.Where(s => s.path != ScenePath).ToList();
            scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();

            Directory.CreateDirectory(Path.GetDirectoryName(shot));
            Capture(cam, 1536, 790, shot);
            Debug.Log($"[PrototypeMapBuilder] built {ScenePath}, screenshot {shot}");
        }

        static Color SvgPainterColor(string hex) { ColorUtility.TryParseHtmlString(hex, out var c); return c; }

        static void Capture(Camera cam, int w, int h, string path)
        {
            var rt = new RenderTexture(w, h, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            cam.Render();
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev; cam.targetTexture = null;
            UnityEngine.Object.DestroyImmediate(rt); UnityEngine.Object.DestroyImmediate(tex);
        }
    }
}
