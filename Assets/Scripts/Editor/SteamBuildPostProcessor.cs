#if UNITY_EDITOR
using System.IO;
using UnityEditor;
using UnityEditor.Callbacks;
using UnityEngine;

namespace ShadowFight2D.Editor
{
    public static class SteamBuildPostProcessor
    {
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
