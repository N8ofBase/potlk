using System;
using System.IO;
using System.Linq;
using LightKeeper.Core.Castle;
using LightKeeper.Game.Castle;
using LightKeeper.Game.Story;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// Builds Scenes/CastleComet.unity (the castle hub) into the build, then walks the castle without Play mode and saves
    /// screenshots to ../TestResults/castle-*.png. Uses its own save file, never your real one.
    /// Menu: Light Keeper → Build Castle Comet. Batch: -executeMethod LightKeeper.EditorTools.CastleHubBuilder.BuildBatch
    /// </summary>
    public static class CastleHubBuilder
    {
        const string ScenePath = "Assets/_Project/Scenes/CastleComet.unity";
        const int W = 1536, H = 864;

        [MenuItem("Light Keeper/Build Castle Comet")]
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
            var hub = new GameObject("Castle").AddComponent<CastleHub>();
            hub.castleJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Castle/castle.json");
            hub.dialogJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Dialog/castle-comet.json");
            hub.storyJson = AssetDatabase.LoadAssetAtPath<TextAsset>("Assets/_Project/Data/Story/story.json");
            EditorSceneManager.SaveScene(scene, ScenePath);
            var scenes = EditorBuildSettings.scenes.ToList();
            if (!scenes.Any(s => s.path == ScenePath)) scenes.Insert(Math.Min(1, scenes.Count), new EditorBuildSettingsScene(ScenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
            Debug.Log("[Castle] built " + ScenePath);
        }

        /// <summary>A Keeper who has been through the opening, with a little in the satchel.</summary>
        public static GameSave TestSave()
        {
            var s = new GameSave
            {
                phase = GameSave.Castle, heroName = "Tamsin", lifeform = "Leyf", role = "Maverick", skin = 2, style = "Shy", feature = "Pathfinder",
                weapon = "axe", armor = "clotharmor",
            };
            s.gear.Add("axe"); s.gear.Add("clotharmor");
            foreach (var m in new[] { "bruxanna", "wexler", "shnee", "faux", "kitchen", "treywind", "georgia", "tata", "meya", "sloan", "boutique" }) s.met.Add(m);
            s.warm.Add("faux");
            s.clues.Add("Wexler's notes: the hammering under the hill started when the gremlins came.");
            return s;
        }

        static void Shots(string dir)
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            GameSave.PathOverride = Path.Combine(Path.GetTempPath(), "lightkeeper-castle-shot.json");
            GameSave.Delete();
            var save = TestSave(); save.Save();
            var hub = UnityEngine.Object.FindAnyObjectByType<CastleHub>();
            var cam = Camera.main;
            var rt = new RenderTexture(W, H, 24) { antiAliasing = 8 };
            cam.targetTexture = rt;
            Directory.CreateDirectory(dir);
            try
            {
                hub.diceSeed = 7;
                hub.Setup();
                var S = hub.S;
                void Shot(string name)
                {
                    for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); foreach (var c in UnityEngine.Object.FindObjectsByType<Canvas>(FindObjectsInactive.Exclude)) LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)c.transform); }
                    cam.Render(); cam.Render(); Save(rt, Path.Combine(dir, "castle-" + name + ".png"));
                }

                hub.StandAt("barracks"); Shot("01-hall");
                hub.StandAt("farm"); Shot("02-hall-farm");
                hub.ShowRoom("farm"); Shot("03-build-farm");
                hub.ShowRoom("scrap"); Shot("04-scrap");
                hub.S.dugDay = 0; hub.StartDig();
                var t = hub.Dig.Target; hub.Dig.Dig((t.c + 3) % 7, t.r); hub.Dig.Dig(t.c, (t.r + 2) % 5); hub.ShowDig(); Shot("05-dig");
                hub.Dig.Dig(t.c, t.r); hub.ShowDig(); Shot("06-dig-found");
                // Scrap Yard level 4: dig straight down to the old vaults, then crack a boulder and light the Lantern
                S.SetLevel("scrap", 4); S.tier = 3; hub.S.dugDay = 0; hub.StartDig(); var dd = hub.Down;
                dd.ChooseTool("lantern"); hub.ShowDigDown(); Shot("06a-dig-down-start");
                for (int k = 0; k < 40 && dd.Layer < 3 && !dd.Over; k++) { var s = dd.B.Stars.First(p => !dd.B.Found.Contains(p)); dd.Dig(s.c, s.r); }
                var vault = dd.B; dd.Dig(vault.Boulders[0].c, vault.Boulders[0].r);
                dd.ArmLantern(); dd.Dig(vault.Stars[0].c, vault.Stars[0].r);
                for (int r = 0; r < vault.L.Rows && dd.Left > 3; r += 2) { var at = (c: (r * 3) % vault.L.Cols, r); if (!vault.Stars.Contains(at) && vault.Cache != at && !vault.Boulders.Contains(at)) dd.Dig(at.c, at.r); }
                hub.ShowDigDown(); Shot("06b-dig-down-vaults");
                S.SetLevel("scrap", 1); S.tier = 0;
                S.AddM("stone", 10); S.AddM("wood", 8); S.AddM("taroil", 3);
                hub.Rules.Build("farm"); hub.Rules.Build("kitchen");
                S.SetSeeds("gorgrain", 4); S.SetSeeds("charbean", 3); S.tier = 1; S.SetSeeds("jeewa", 2);
                hub.ShowFarm();
                var open = Enumerable.Range(0, S.plots.Count).Where(hub.Farm.Open).ToList();   // level 1: 4 dry plots
                foreach (var i in open) hub.Farm.Tap(i);                                         // plow them all
                hub.Farm.PickSeed("gorgrain"); hub.Farm.Tap(open[0]); hub.Farm.Tap(open[1]); hub.Farm.PickSeed("jeewa"); hub.Farm.Tap(open[2]);
                hub.Farm.Tap(open[0]); hub.Farm.Tap(open[2]);                                    // water two of the three
                hub.S.farluckQuestDone = true; hub.DoRest(); hub.Farm.Tap(open[1]); hub.ShowFarm(); Shot("07-farm");
                hub.Farm.Tap(open[0]); var res = hub.Farm.Result; hub.RedrawFarm(); Shot("08-farm-grown");
                S.AddM("stone", 10); S.AddM("wood", 7); S.AddM("taroil", 2); S.farluckDone = true;
                hub.Farm.Upgrade(); hub.ShowFarm(); hub.Farm.Upgrade(); hub.ShowFarm(); Shot("08b-farm-stream");
                hub.ShowRoom("farm"); Shot("08c-farm-room");
                S.SetCrop("gorgrain", 4); S.SetCrop("charbean", 3);
                hub.ShowKitchen(); Shot("09-kitchen");
                hub.S.cookedDay = 0; hub.StartCook(hub.Data.Recipe("porridge"));
                for (int f = 0; f < 280; f++) { hub.Cook.Holding = hub.Cook.Heat < hub.Cook.ZoneCenter; if (hub.Cook.CueOn && f % 9 == 0) hub.StirNow(); hub.StepCook(1 / 60f); }
                Shot("10-cook");
                for (int f = 0; f < 2000 && !hub.Cook.Done; f++) { hub.Cook.Holding = hub.Cook.Heat < hub.Cook.ZoneCenter; hub.StepCook(1 / 60f); }
                hub.StepCook(1 / 60f); Shot("11-cooked");
                // Kitchen level 3: Hearty Comet Stew (chop, two pots, season)
                S.SetLevel("kitchen", 3); S.tier = 3; foreach (var k in new[] { "quobulb", "snarproot", "halowart" }) S.SetCrop(k, 1); S.SetCrop("charbean", 2);
                hub.ShowKitchen(); Shot("11a-kitchen-levels");
                hub.S.cookedDay = 0; hub.StartCook(hub.Data.Recipe("stew"));
                for (int f = 0; f < 200; f++) { if (hub.Cook.ChopX > 48 && hub.Cook.ChopX < 52) hub.ChopNow(); hub.StepCook(1 / 60f); }
                Shot("11b-cook-chop");
                for (int f = 0; f < 2400 && hub.Cook.Stage != LightKeeper.Core.Castle.CookGame.Simmering; f++) hub.StepCook(1 / 60f);
                for (int f = 0; f < 600; f++) { hub.Cook.Holding = hub.Cook.Heat < hub.Cook.ZoneCenter; hub.Cook.Holding2 = hub.Cook.Heat2 < hub.Cook.ZoneCenter2; hub.StepCook(1 / 60f); }
                Shot("11c-cook-two-pots");
                for (int f = 0; f < 4000 && hub.Cook.Stage == LightKeeper.Core.Castle.CookGame.Simmering; f++) { hub.Cook.Holding = hub.Cook.Heat < hub.Cook.ZoneCenter; hub.Cook.Holding2 = hub.Cook.Heat2 < hub.Cook.ZoneCenter2; if (hub.Cook.CueOn) hub.StirNow(); hub.StepCook(1 / 60f); }
                for (int f = 0; f < 60; f++) hub.StepCook(1 / 60f);
                Shot("11d-cook-season");
                for (int f = 0; f < 1200 && !hub.Cook.Done; f++) { if (!hub.Cook.CallingSpices(hub.CookClock) && f % 20 == 0 && hub.Cook.Got < hub.Cook.Seq.Count) hub.SpiceNow(hub.Data.Spices.IndexOf(hub.Cook.Seq[hub.Cook.Got])); hub.StepCook(1 / 60f); }
                hub.StepCook(1 / 60f); Shot("11e-stew-done");
                S.SetLevel("kitchen", 1); S.tier = 1;
                hub.ShowRoom("barracks"); Shot("12-barracks");
                hub.ShowCourtyard(); Shot("13-courtyard");
                S.AddM("stone", 5); S.AddM("wood", 3); S.AddM("taroil", 2);
                hub.ShowRoom("open2"); Shot("14-choose");
                hub.Rules.BuildSection("open2", "forge"); S.AddM("oreGrerde", 3); S.AddM("skin", 2);
                hub.ShowRoom("open2"); hub.Box.Close(); Shot("15-forge");
                S.AddM("oreAbluza", 1); hub.OpenList("open2"); Shot("15b-forge-list");
                hub.ShowLoadout(); Shot("16-loadout");
                hub.OpenChest(); Shot("17-chest");
                Debug.Log($"[Castle] day {S.day}, coins {S.coins}, dishes [{string.Join(", ", S.dishes)}], built [{string.Join(", ", S.built)}], harvest: {res?.Text}");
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
            Debug.Log("[Castle] wrote " + path);
        }
    }

    /// <summary>The long hall painting is 4020 wide: keep it whole (Unity shrinks anything over 2048 by default).</summary>
    public sealed class SceneArtImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.Replace('\\', '/').Contains("/Art/Scenes/Resources/Scenes/")) return;
            var ti = (TextureImporter)assetImporter;
            if (assetPath.EndsWith("hall.png")) ti.maxTextureSize = 4096;
            if (assetPath.EndsWith("icons.png") || assetPath.Contains("door-")) { ti.mipmapEnabled = false; ti.alphaIsTransparency = true; }
        }
    }
}
