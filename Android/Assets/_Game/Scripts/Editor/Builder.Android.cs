using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace BoneClan.EditorTools
{
    /// The phone version: smaller textures, Android settings and the installable file.
    public static partial class Builder
    {
        const string ApkPath = "Builds/Android/BONECLAN Night Ops.apk";

        [MenuItem("BoneClan/Steps/Phone Textures")]
        public static void PhoneTextures()
        {
            int n = 0; try { AssetDatabase.StartAssetEditing();
                foreach (var g in AssetDatabase.FindAssets("t:Texture2D", new[] { Models, Gen }))
                {
                    string p = AssetDatabase.GUIDToAssetPath(g); var ti = AssetImporter.GetAtPath(p) as TextureImporter; if (!ti) continue; string name = Path.GetFileNameWithoutExtension(p); bool ui = name.StartsWith("UI_");
                    var s = ti.GetPlatformTextureSettings("Android"); int size = name.StartsWith("Ground_") && !name.Contains("Detail") ? 2048 : 1024; var f = ui ? TextureImporterFormat.ASTC_4x4 : name.Contains("Normal") ? TextureImporterFormat.ASTC_5x5 : TextureImporterFormat.ASTC_6x6; int aniso = name.StartsWith("Ground_") ? 4 : 2;
                    if (s.overridden && s.maxTextureSize == size && s.format == f && ti.anisoLevel == aniso) continue; s.overridden = true; s.maxTextureSize = size; s.format = f; s.compressionQuality = 50; ti.SetPlatformTextureSettings(s); ti.anisoLevel = aniso; ti.SaveAndReimport(); n++;
                } } finally { AssetDatabase.StopAssetEditing(); }
            Debug.Log("[BoneClan] phone textures ready, changed " + n);
        }

        static void SetupAndroid()
        {
            var t = NamedBuildTarget.Android; PlayerSettings.productName = "BONECLAN Night Ops"; PlayerSettings.companyName = "BoneClan"; PlayerSettings.SetApplicationIdentifier(t, "com.boneclan.nightops"); PlayerSettings.bundleVersion = "0.1.0"; PlayerSettings.Android.bundleVersionCode = 1;
            PlayerSettings.SetScriptingBackend(t, ScriptingImplementation.IL2CPP); PlayerSettings.SetIl2CppCompilerConfiguration(t, Il2CppCompilerConfiguration.Release); PlayerSettings.SetManagedStrippingLevel(t, ManagedStrippingLevel.Low); PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64; PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel28;
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.Android, false); PlayerSettings.SetGraphicsAPIs(BuildTarget.Android, new[] { UnityEngine.Rendering.GraphicsDeviceType.Vulkan, UnityEngine.Rendering.GraphicsDeviceType.OpenGLES3 });
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation; PlayerSettings.allowedAutorotateToLandscapeLeft = PlayerSettings.allowedAutorotateToLandscapeRight = true; PlayerSettings.allowedAutorotateToPortrait = PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.Android.renderOutsideSafeArea = true; PlayerSettings.Android.optimizedFramePacing = true; PlayerSettings.SplashScreen.show = false; PlayerSettings.Android.useCustomKeystore = false; PlayerSettings.gcIncremental = true;
            var icon = AssetDatabase.LoadAssetAtPath<Texture2D>(IconPath); if (icon) PlayerSettings.SetIcons(NamedBuildTarget.Unknown, new[] { icon }, IconKind.Any);
            EditorUserBuildSettings.development = false; EditorUserBuildSettings.buildAppBundle = false; EditorUserBuildSettings.androidBuildSystem = AndroidBuildSystem.Gradle; EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene("Assets/_Game/Scenes/Arena.unity", true) }; AssetDatabase.SaveAssets();
        }

        /// The installable file for a phone. Signed with the test key only: good for trying it out, not for the store.
        [MenuItem("BoneClan/Build Android Test (APK)", priority = 61)]
        public static void BuildAndroidMenu() => BuildAndroid();
        public static string BuildAndroid()
        {
            SetupAndroid(); Directory.CreateDirectory(Path.GetDirectoryName(ApkPath)); var r = BuildPipeline.BuildPlayer(new BuildPlayerOptions { scenes = new[] { "Assets/_Game/Scenes/Arena.unity" }, locationPathName = ApkPath, target = BuildTarget.Android, options = BuildOptions.None });
            foreach (var d in Directory.GetDirectories(Path.GetDirectoryName(ApkPath))) if (d.EndsWith("_DoNotShip") || d.EndsWith("_BackUpThisFolder_ButDontShipItWithYourGame")) Directory.Delete(d, true);
            string s = r.summary.result == BuildResult.Succeeded ? "[BoneClan] android ready: " + ApkPath + ", " + (new FileInfo(ApkPath).Length / 1e6).ToString("F0") + " MB, " + r.summary.totalTime.TotalSeconds.ToString("F0") + " s" : "[BoneClan] android build " + r.summary.result + ", errors " + r.summary.totalErrors;
            if (r.summary.result == BuildResult.Succeeded) Debug.Log(s); else Debug.LogError(s); return s;
        }
    }
}
