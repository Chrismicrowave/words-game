using System;
using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class FellowshipBuild
{
    // Scoped to the synchronous review build. Do not bypass normal Steam build checks.
    public static bool BuildingReview { get; private set; }

    public static void Build()
    {
        var target = EditorUserBuildSettings.activeBuildTarget;
        bool web = target == BuildTarget.WebGL;
        if (!web && target != BuildTarget.StandaloneWindows64)
            throw new InvalidOperationException("Run with -buildTarget WebGL or Win64");
        string output = Path.GetFullPath(web ? "Builds/Review" : "Builds/FellowshipPC/Sticky Words.exe");
        string product = PlayerSettings.productName;
        var format = PlayerSettings.WebGL.compressionFormat;
        bool fallback = PlayerSettings.WebGL.decompressionFallback;
        bool threads = PlayerSettings.WebGL.threadsSupport;
        string template = PlayerSettings.WebGL.template;
        int width = PlayerSettings.defaultWebScreenWidth, height = PlayerSettings.defaultWebScreenHeight;
        string optimisation = EditorUserBuildSettings.GetPlatformSettings("WebGL", "CodeOptimization");
        try
        {
            // A dedicated product namespace isolates local review saves and PlayerPrefs.
            PlayerSettings.productName = "StickyWords Fellowship";
            if (web)
            {
                PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Gzip;
                PlayerSettings.WebGL.decompressionFallback = true;
                PlayerSettings.WebGL.threadsSupport = false;
                PlayerSettings.WebGL.template = "APPLICATION:Minimal";
                PlayerSettings.defaultWebScreenWidth = 1280;
                PlayerSettings.defaultWebScreenHeight = 720;
                EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", "BuildTimes");
            }
            BuildingReview = true;
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions {
                scenes = new[] { "Assets/Scenes/mainGame.unity" },
                target = target, locationPathName = output, options = BuildOptions.None,
                extraScriptingDefines = new[] { "FELLOWSHIP_REVIEW" }
            });
            if (report.summary.result != BuildResult.Succeeded)
                throw new Exception("Review build failed: " + report.summary.result);
            if (!web)
            {
                string lists = Path.Combine(Path.GetDirectoryName(output), "Lists");
                Directory.CreateDirectory(lists);
                foreach (string file in Directory.GetFiles("Tools/Lists", "*.txt"))
                {
                    string dest = Path.Combine(lists, Path.GetFileName(file));
                    if (!File.Exists(dest)) File.Copy(file, dest);
                }
            }
            Debug.Log("Fellowship review ready: " + output);
        }
        finally
        {
            BuildingReview = false;
            PlayerSettings.productName = product;
            if (web)
            {
                PlayerSettings.WebGL.compressionFormat = format;
                PlayerSettings.WebGL.decompressionFallback = fallback;
                PlayerSettings.WebGL.threadsSupport = threads;
                PlayerSettings.WebGL.template = template;
                PlayerSettings.defaultWebScreenWidth = width;
                PlayerSettings.defaultWebScreenHeight = height;
                EditorUserBuildSettings.SetPlatformSettings("WebGL", "CodeOptimization", optimisation);
            }
        }
    }
}
