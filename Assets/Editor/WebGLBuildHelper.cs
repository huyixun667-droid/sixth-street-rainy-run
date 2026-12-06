using System.IO;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace ZenlessRunner.Editor
{
    public static class WebGLBuildHelper
    {
        public static void BuildWebGL()
        {
            string outDir = @"C:\Users\Hu\.gemini\antigravity\brain\40ac05d9-372d-46a3-ad06-6387e1a68253\scratch\sixth-street-site\webgl";
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, true);
            }
            Directory.CreateDirectory(outDir);

            PlayerSettings.WebGL.compressionFormat = WebGLCompressionFormat.Disabled;
            PlayerSettings.WebGL.decompressionFallback = false;
            PlayerSettings.WebGL.template = "APPLICATION:Default";
            PlayerSettings.runInBackground = true;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/RunnerGreybox.unity" },
                locationPathName = outDir,
                target = BuildTarget.WebGL,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            Debug.Log($"WEBGL_BUILD_RESULT={summary.result} SIZE={summary.totalSize} ERRORS={summary.totalErrors} TIME={summary.totalTime.TotalSeconds:F1}s");
            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }

        public static void BuildWindows64()
        {
            string outDir = @"C:\Users\Hu\.gemini\antigravity\brain\40ac05d9-372d-46a3-ad06-6387e1a68253\scratch\win64_build";
            if (Directory.Exists(outDir))
            {
                Directory.Delete(outDir, true);
            }
            Directory.CreateDirectory(outDir);

            PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
            PlayerSettings.defaultScreenWidth = 1280;
            PlayerSettings.defaultScreenHeight = 720;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.runInBackground = true;

            var opts = new BuildPlayerOptions
            {
                scenes = new[] { "Assets/Scenes/RunnerGreybox.unity" },
                locationPathName = Path.Combine(outDir, "ZenlessRunner3D.exe"),
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary summary = report.summary;
            Debug.Log($"WIN64_BUILD_RESULT={summary.result} SIZE={summary.totalSize} ERRORS={summary.totalErrors} TIME={summary.totalTime.TotalSeconds:F1}s");
            if (summary.result != BuildResult.Succeeded)
            {
                EditorApplication.Exit(1);
            }
        }
    }
}
