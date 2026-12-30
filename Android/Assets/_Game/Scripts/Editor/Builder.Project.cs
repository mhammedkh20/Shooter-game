using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        public static readonly string[] Layers = { "Player", "Enemy", "Prop_Static", "Prop_Dynamic", "Ground", "Projectile", "Debris", "Boundary" };
        /// Rendering layers: everything is on 1. Characters are also on 2, which is the only layer the rim light touches.
        public const uint RL_World = 1u, RL_Characters = 2u;

        [MenuItem("BoneClan/Steps/1 Project Settings")]
        public static void SetupProject()
        {
            Folders();
            PlayerSettings.runInBackground = true;
            PlayerSettings.colorSpace = ColorSpace.Linear;

            var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]);
            var layers = tm.FindProperty("layers");
            foreach (var n in Layers)
            {
                if (LayerMask.NameToLayer(n) >= 0) continue;
                for (int j = 6; j < 32; j++)
                {
                    var p = layers.GetArrayElementAtIndex(j);
                    if (string.IsNullOrEmpty(p.stringValue)) { p.stringValue = n; break; }
                }
                tm.ApplyModifiedProperties();
            }
            var rl = tm.FindProperty("m_RenderingLayers");
            if (rl != null)
            {
                if (rl.arraySize < 2) rl.arraySize = 2;
                rl.GetArrayElementAtIndex(0).stringValue = "World";
                rl.GetArrayElementAtIndex(1).stringValue = "Characters";
                tm.ApplyModifiedProperties();
            }

            int L(string n) => LayerMask.NameToLayer(n);
            void Ignore(string a, string b) => Physics.IgnoreLayerCollision(L(a), L(b), true);
            Ignore("Debris", "Player"); Ignore("Debris", "Enemy"); Ignore("Debris", "Projectile");
            Ignore("Boundary", "Enemy"); Ignore("Boundary", "Projectile"); Ignore("Projectile", "Projectile");

            // renderer: Forward+, one 4096 atlas for the moon and one for the few lamps + flashlight that cast shadows
            const string rpPath = SettingsDir + "/NightOps_RPAsset.asset", rdPath = SettingsDir + "/NightOps_Renderer.asset";
            if (Load<UniversalRendererData>(rdPath) == null) AssetDatabase.CopyAsset("Assets/Settings/PC_Renderer.asset", rdPath);
            if (Load<UniversalRenderPipelineAsset>(rpPath) == null) AssetDatabase.CopyAsset("Assets/Settings/PC_RPAsset.asset", rpPath);
            var rp = Load<UniversalRenderPipelineAsset>(rpPath);
            var rd = Load<UniversalRendererData>(rdPath);

            var so = new SerializedObject(rp);
            var list = so.FindProperty("m_RendererDataList"); list.arraySize = 1; list.GetArrayElementAtIndex(0).objectReferenceValue = rd;
            Set(so, "m_DefaultRendererIndex", 0);
            Set(so, "m_RequireDepthTexture", true);
            Set(so, "m_SupportsHDR", true);
            Set(so, "m_MSAA", 1);
            Set(so, "m_RenderScale", 0.8f);
            Set(so, "m_MainLightShadowmapResolution", 2048);
            Set(so, "m_AdditionalLightsRenderingMode", 1);
            Set(so, "m_AdditionalLightShadowsSupported", true);
            Set(so, "m_AdditionalLightsShadowmapResolution", 1024);
            Set(so, "m_ShadowDistance", 34f);
            Set(so, "m_ShadowCascadeCount", 1);
            Set(so, "m_Cascade2Split", 0.55f);
            Set(so, "m_ShadowDepthBias", 0.6f);
            Set(so, "m_ShadowNormalBias", 0.5f);
            Set(so, "m_SoftShadowsSupported", true);
            Set(so, "m_SoftShadowQuality", 1);
            Set(so, "m_SupportsLightLayers", true);
            Set(so, "m_ColorGradingMode", 0);
            so.ApplyModifiedPropertiesWithoutUndo();

            var rso = new SerializedObject(rd);
            Set(rso, "m_RenderingMode", 2);                                     // Forward+
            rso.ApplyModifiedPropertiesWithoutUndo();
            foreach (var f in rd.rendererFeatures)
            {
                if (f == null || f.GetType().Name != "ScreenSpaceAmbientOcclusion") continue;
                var fso = new SerializedObject(f);
                Set(fso, "m_Settings.AOMethod", 0); Set(fso, "m_Settings.Downsample", false); Set(fso, "m_Settings.AfterOpaque", false);
                Set(fso, "m_Settings.Source", 1); Set(fso, "m_Settings.Intensity", 1.7f); Set(fso, "m_Settings.DirectLightingStrength", 0.45f);
                Set(fso, "m_Settings.Radius", 0.42f); Set(fso, "m_Settings.Samples", 0); Set(fso, "m_Settings.BlurQuality", 0); Set(fso, "m_Settings.Falloff", 60f);
                fso.ApplyModifiedPropertiesWithoutUndo(); f.SetActive(false); EditorUtility.SetDirty(f);      // too heavy for phones
            }
            EditorUtility.SetDirty(rp); EditorUtility.SetDirty(rd);

            GraphicsSettings.defaultRenderPipeline = rp;
            int cur = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = rp;
                QualitySettings.globalTextureMipmapLimit = 0;
                QualitySettings.streamingMipmapsActive = false;
                QualitySettings.anisotropicFiltering = AnisotropicFiltering.Enable; QualitySettings.skinWeights = SkinWeights.FourBones;
                QualitySettings.vSyncCount = 1;
            }
            QualitySettings.SetQualityLevel(cur, true);
            var au = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/AudioManager.asset")[0]); foreach (var n in new[] { "m_DSPBufferSize", "m_RequestedDSPBufferSize" }) { var q = au.FindProperty(n); if (q != null) q.intValue = 512; } au.ApplyModifiedPropertiesWithoutUndo();      // sounds start right with the click
            AssetDatabase.SaveAssets();
            Debug.Log("[BoneClan] project settings ready");
        }
    }
}
