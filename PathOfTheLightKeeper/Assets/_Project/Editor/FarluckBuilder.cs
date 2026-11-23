using System;
using System.IO;
using System.Linq;
using LightKeeper.Game.Farluck;
using LightKeeper.Game.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Builds Scenes/FarluckFarm.unity into the build, then plays the trip without Play mode (the red thread, the lane,
    /// Cecil, the shed, the gifts, the Pack and the hearth) and saves screenshots to ../TestResults/farluck-*.png.
    /// Uses its own save file, never your real one.
    /// Menu: Light Keeper → Build Farluck Farm. Batch: -executeMethod LightKeeper.EditorTools.FarluckBuilder.BuildBatch
    /// </summary>
    public static class FarluckBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/FarluckFarm.unity";
        const int W = 1536, H = 864;

        [MenuItem("Light Keeper/Build Farluck Farm")]
        public static void BuildMenu() { Build(); Shots(Path.GetFullPath("../TestResults")); }

        public static void BuildBatch()
        {
            try { Build(); Shots(Path.GetFullPath("../TestResults")); EditorApplication.Exit(0); }
            catch (Exception e) { Debug.LogException(e); EditorApplication.Exit(1); }
        }

        static void Build()
        {
            foreach (var png in Directory.GetFiles("Assets/_Project/Art/Farluck/Resources/Farluck", "*.png"))
                AssetDatabase.ImportAsset(png.Replace('\\', '/'), ImportAssetOptions.ForceUpdate);   // apply FarluckArtImport
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>(); camGo.AddComponent<UniversalAdditionalCameraData>();
            cam.orthographic = true; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Color.black;
            camGo.transform.position = new Vector3(0, 0, -10);
            var view = new GameObject("Farluck Farm").AddComponent<FarluckView>();
            view.farluckJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Farluck/farluck.json");
            view.castleJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Castle/castle.json");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath)) scenes.Add(new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Farluck] built " + ScenePath);
        }

        static void Shots(string dir)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameSave.PathOverride = Path.Combine(Path.GetTempPath(), "lightkeeper-farluck-shot.json");
            GameSave.Delete();
            var save = CastleHubBuilder.TestSave(); save.castle.returnShards = 1; save.Save();
            var view = UnityEngine.Object.FindAnyObjectByType<FarluckView>();
            var cam = Camera.main;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Directory.CreateDirectory(dir);
            try
            {
                FarluckView.Trip = null; FarluckView.StartAtHearth = false; view.diceSeed = 5;
                view.Setup();
                var a = view.Adv;
                void Shot(string name)
                {
                    view.FitToScreen();
                    for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)c.transform); }
                    cam.Render(); cam.Render(); Save(rt, Path.Combine(dir, "farluck-" + name + ".png"));
                }
                void Do(string verb, string spot) { view.SetVerb(verb); view.ClickSpot(a.Scene.HotSpot(spot)); view.Arrive(); }

                Shot("01-landing");
                void ShotAt(string name, int w, int h)
                {   // the same screen in an odd window shape: it should fit whole, centered, with dark space around
                    var keep = rt; rt = new RenderTexture(w, h, 24) { antiAliasing = 8 }; cam.targetTexture = rt;
                    Shot(name); cam.targetTexture = keep; rt.Release(); rt = keep;
                }
                ShotAt("00-short-wide", 1864, 540); ShotAt("00-tall", 1000, 1000);
                Do("Take", "thread"); Shot("02-red-thread");
                Do("Walk", "east"); Do("Look", "prints"); Shot("03-lane");
                Do("Walk", "east"); Shot("04-yard");
                Do("Talk", "cecil"); Shot("05-cecil");
                view.Answer(0); Do("Use", "shed"); Shot("06-shed-door");
                view.Answer(0); Shot("07-gremlins");
                view.BackFromFight(true); Shot("08-shed-cleared");
                Do("Talk", "cecil"); Shot("09-gifts");
                view.Answer(0); view.TogglePack(); Shot("10-pack");
                {   // hover the soup in the Pack: its tip says what it is
                    var slot = UnityEngine.Object.FindObjectsByType<RectTransform>(FindObjectsInactive.Exclude).FirstOrDefault(r => r.name == "Slot Char Bean Soup" && r.GetComponentInParent<Canvas>() != null && r.position.y > -999);
                    if (slot != null) UnityEngine.EventSystems.ExecuteEvents.Execute(slot.gameObject, new UnityEngine.EventSystems.PointerEventData(UnityEngine.EventSystems.EventSystem.current), UnityEngine.EventSystems.ExecuteEvents.pointerEnterHandler);
                    Shot("10b-pack-hover");
                }
                view.HideTip(); view.SoupToSlot(); Shot("10c-soup-in-slot");   // a bowl of Cecil's soup into Item 1
                view.SoupToPack(0);
                view.TogglePack(); Do("Use", "house"); Shot("11-hearth");
                Debug.Log($"[Farluck] flags {string.Join(",", a.Flags)}; pack {string.Join(", ", a.Pack.Select(kv => kv.Key + " " + kv.Value))}; journal {a.Journal.Count}");
            }
            finally
            {
                cam.targetTexture = null; UnityEngine.Object.DestroyImmediate(rt);
                FarluckView.Trip = null;
                GameSave.Delete(); GameSave.PathOverride = null;
                EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            }
        }

        static void Save(RenderTexture rt, string path)
        {
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            RenderTexture.active = prev; UnityEngine.Object.DestroyImmediate(tex);
            Debug.Log("[Farluck] wrote " + path);
        }
    }

    /// <summary>Farluck art: the gremlin and the faces keep their edges (no mipmaps) and their see-through parts.</summary>
    public sealed class FarluckArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Art/Farluck/Resources/Farluck/")) return;
            var ti = (TextureImporter)assetImporter;
            ti.mipmapEnabled = false; ti.alphaIsTransparency = true;
            if (assetPath.EndsWith("gremlin.png")) ti.isReadable = false;
        }
    }
}
