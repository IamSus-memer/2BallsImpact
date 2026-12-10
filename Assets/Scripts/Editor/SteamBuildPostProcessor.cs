#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.Callbacks;
using UnityEngine;

namespace ShadowFight2D.Editor
{
    public static class SteamBuildPostProcessor
    {
        [MenuItem("ShadowFight2D/Build/Build Windows 64-bit (Builds\\2BallsImpact)")]
        public static void BuildStandaloneWin64()
        {
            string buildDir = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Builds", "2BallsImpact"));
            Directory.CreateDirectory(buildDir);
            string exePath = Path.Combine(buildDir, "2BallsImpact.exe");

            string[] scenes = EditorBuildSettings.scenes
                .Where(s => s.enabled && !string.IsNullOrEmpty(s.path))
                .Select(s => s.path)
                .ToArray();
            if (scenes.Length == 0)
            {
                scenes = new[] { "Assets/Scenes/SampleScene.unity" };
            }

            BuildPlayerOptions opts = new BuildPlayerOptions
            {
                scenes = scenes,
                locationPathName = exePath,
                target = BuildTarget.StandaloneWindows64,
                options = BuildOptions.None
            };

            BuildReport report = BuildPipeline.BuildPlayer(opts);
            BuildSummary sum = report.summary;
            Debug.Log($"[ShadowFightBuild] Result={sum.result}, Errors={sum.totalErrors}, Warnings={sum.totalWarnings}, Size={sum.totalSize / (1024f * 1024f):F1} MB, Time={sum.totalTime.TotalSeconds:F1}s, Path={exePath}");
            if (Application.isBatchMode)
            {
                EditorApplication.Exit(sum.result == BuildResult.Succeeded ? 0 : 1);
            }
        }
        [PostProcessBuild(100)]
        public static void OnPostProcessBuild(BuildTarget target, string pathToBuiltProject)
        {
            if (target != BuildTarget.StandaloneWindows &&
                target != BuildTarget.StandaloneWindows64 &&
                target != BuildTarget.StandaloneLinux64 &&
                target != BuildTarget.StandaloneOSX)
            {
                return;
            }

            string buildDir = Path.GetDirectoryName(pathToBuiltProject);
            if (string.IsNullOrEmpty(buildDir) || !Directory.Exists(buildDir))
                return;

            string projectRootAppId = Path.Combine(Directory.GetCurrentDirectory(), "steam_appid.txt");
            string destAppId = Path.Combine(buildDir, "steam_appid.txt");

            if (File.Exists(projectRootAppId))
            {
                File.Copy(projectRootAppId, destAppId, true);
                Debug.Log($"[ShadowFight] Đã tự động copy 'steam_appid.txt' sang thư mục Build: {destAppId}");
            }
            else
            {
                File.WriteAllText(destAppId, "480");
                Debug.Log($"[ShadowFight] Đã tạo 'steam_appid.txt' (480) tại thư mục Build: {destAppId}");
            }
        }
    }
}
#endif
