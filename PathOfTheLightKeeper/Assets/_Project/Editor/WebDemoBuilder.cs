using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace LightKeeper.EditorTools
{
    /// <summary>
    /// The web demo for potlk.prismcortex.net: a WebGL build of the game (the opening, Castle Comet, Farluck Farm and its fights)
    /// in Builds/WebGL, Brotli-compressed with hashed file names. Upload it with tools/aws/deploy-web.ps1.
    /// Menu: Light Keeper → Build Web Demo. Batch (Editor closed):
    /// Unity.exe -batchmode -quit -projectPath .\PathOfTheLightKeeper -buildTarget WebGL -executeMethod LightKeeper.EditorTools.WebDemoBuilder.BuildBatch -logFile .\TestResults\webbuild.log
    /// </summary>
    public static class WebDemoBuilder
    {
        public const string OutDir = "Builds/WebGL";
        static readonly string[] Scenes =
        {
            "Assets/_Project/Scenes/Start.unity",
            "Assets/_Project/Scenes/CastleComet.unity",
            "Assets/_Project/Scenes/FarluckFarm.unity",
            "Assets/_Project/Scenes/Sparring3v3_Prototype.unity",
        };

        [MenuItem("Light Keeper/Build Web Demo")]
        public static void BuildMenu()
        {
            if (Build()) EditorUtility.RevealInFinder(Path.GetFullPath(OutDir));
        }

        public static void BuildBatch()
        {
            bool ok = false;
            try { ok = Build(); }
            catch (Exception e) { Debug.LogException(e); }
            EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build()
        {
            // the page's title; the old name comes back after, since the Editor's save folder is named after it
            string oldName = PlayerSettings.productName;
            PlayerSettings.productName = "Path of the Light Keeper";
            try { return BuildWeb(); }
            finally { PlayerSettings.productName = oldName; }
        }

        static bool BuildWeb()
        {
            PlayerSettings.defaultWebScreenWidth = 960; PlayerSettings.defaultWebScreenHeight = 540;   // 16:9, the shape the screens are laid out for, and small enough for a laptop
            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Brotli;
            PlayerSettings.WebGL.decompressionFallback = false;   // tools/aws/deploy-web.ps1 sends the headers instead
            PlayerSettings.WebGL.nameFilesAsHashes = true;        // a new build never mixes with cached old files
            PlayerSettings.WebGL.dataCaching = true;
            PlayerSettings.WebGL.exceptionSupport = WebGLExceptionSupport.ExplicitlyThrownExceptionsOnly;

            if (Directory.Exists(OutDir)) Directory.Delete(OutDir, true);
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = Scenes, locationPathName = OutDir, target = BuildTarget.WebGL, options = BuildOptions.None,
            });
            var s = report.summary;
            Debug.Log($"Web demo: {s.result}, {s.totalSize / (1024f * 1024f):0.0} MB, {s.totalErrors} errors, in {s.totalTime:mm\\:ss} → {Path.GetFullPath(OutDir)}");
            return s.result == BuildResult.Succeeded;
        }
    }
}
