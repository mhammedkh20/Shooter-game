using System.IO;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        const string AppPath = "Builds/macOS/BONECLAN Night Ops.app"; const string IconPath = "Assets/_Game/Art/Generated/AppIcon.png"; const long NeededFree = 10L * 1000 * 1000 * 1000;

        /// Command line: Unity -batchmode -quit -projectPath . -executeMethod BoneClan.EditorTools.Builder.BuildMacRelease   (add -lowdisk to build with less than 10 GB free)
        [MenuItem("BoneClan/Build macOS Release", priority = 60)]
        public static void BuildMacRelease() => Release(System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "-lowdisk") >= 0);

        public static string Release(bool lowDisk)
        {
            long free = new DriveInfo(Path.GetFullPath("Assets")).AvailableFreeSpace; if (free < NeededFree && !lowDisk) return Stop("only " + (free / 1e9).ToString("F1") + " GB free, 10 GB wanted. Nothing was built.");
            SetupRelease(); Directory.CreateDirectory(Path.GetDirectoryName(AppPath));
            var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/_Game/Scenes/Arena.unity" }, locationPathName = AppPath, target = BuildTarget.StandaloneOSX, options = BuildOptions.None }); if (r.summary.result != BuildResult.Succeeded) return Stop("build " + r.summary.result + ", errors " + r.summary.totalErrors);
            foreach (var d in Directory.GetDirectories(Path.GetDirectoryName(AppPath))) if (d.EndsWith("_DoNotShip") || d.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame")) Directory.Delete(d, true);
            string s = "[BoneClan] release ready: " + AppPath + ", " + (r.summary.totalSize / 1e6).ToString("F0") + " MB, " + r.summary.totalTime.TotalSeconds.ToString("F0") + " s"; Debug.Log(s); return s;
        }
        static string Stop(string why) { Debug.LogError("[BoneClan] release stopped: " + why); if (Application.isBatchMode) EditorApplication.Exit(1); return why; }

        static void SetupRelease()
        {
            PlayerSettings.productName = "BONECLAN Night Ops"; PlayerSettings.companyName = "BoneClan"; PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Standalone, "com.boneclan.nightops"); PlayerSettings.bundleVersion = "1.0.0"; PlayerSettings.macOS.buildNumber = "1";
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow; PlayerSettings.resizableWindow = true; PlayerSettings.defaultIsNativeResolution = true; PlayerSettings.SplashScreen.show = false; PlayerSettings.SetScriptingBackend(NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            EditorUserBuildSettings.development = false; EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "x64ARM64");      // Apple silicon + Intel
            var t = System.Type.GetType("UnityEditor.OSXStandalone.UserBuildSettings, UnityEditor.OSXStandalone.Extensions"); var p = t?.GetProperty("architecture"); if (p != null) p.SetValue(null, System.Enum.Parse(p.PropertyType, "x64ARM64"));
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Game/Scenes/Arena.unity", true) }; var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath); if (icon) { var n = PlayerSettings.GetIconSizes(NamedBuildTarget.Standalone, IconKind.Any).Length; var all = new Texture2D[n]; for (int k = 0; k < n; k++) all[k] = icon; PlayerSettings.SetIcons(NamedBuildTarget.Standalone, all, IconKind.Any); }
            AssetDatabase.SaveAssets();
        }
    }
}
