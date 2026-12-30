using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        static Shader Lit => Shader.Find("BoneClan/Prop");

        [MenuItem("BoneClan/Steps/3 Materials")]
        public static void BuildMaterials()
        {
            var map = new Dictionary<string, Material>();
            foreach (var g in AssetDatabase.FindAssets("_BaseColor t:Texture2D", new[] { ModelTex }))
            {
                string b = Path.GetFileNameWithoutExtension(AssetDatabase.GUIDToAssetPath(g)).Replace("_BaseColor", "");
                map[b + "_MAT"] = PbrMaterial(b);
            }
            map["Wood_Raw_MAT"] = Dressing("Wood_Raw", "Plank", new Color(1.55f, 1.45f, 1.3f), 0.2f, 0f);
            map["Rubble_MAT"] = Dressing("Rubble", "Rubble", new Color(0.78f, 0.79f, 0.84f), 0.18f, 0f);
            map["Plank_MAT"] = Dressing("Plank", "Plank", new Color(0.95f, 0.92f, 0.88f), 0.2f, 0f);
            map["Brass_MAT"] = Dressing("Brass", null, new Color(0.78f, 0.56f, 0.25f), 0.62f, 0.9f);
            map["AmmoPaint_MAT"] = Dressing("AmmoPaint", null, new Color(0.165f, 0.195f, 0.095f), 0.38f, 0.05f);
            map["AmmoDark_MAT"] = Dressing("AmmoDark", null, new Color(0.075f, 0.082f, 0.095f), 0.55f, 0.25f);
            map["AmmoCopper_MAT"] = Dressing("AmmoCopper", null, new Color(0.80f, 0.36f, 0.16f), 0.60f, 0.75f);
            map["AmmoMark_MAT"] = Dressing("AmmoMark", null, new Color(0.92f, 0.70f, 0.26f), 0.22f, 0f);
            foreach (var n in new[] { "AmmoPaint_MAT", "AmmoDark_MAT" }) { map[n].SetTexture("_BaseMap", null); map[n].SetTexture("_BumpMap", null); map[n].DisableKeyword("_NORMALMAP"); }
            map["Paper_MAT"] = Dressing("Paper", null, new Color(0.36f, 0.355f, 0.33f), 0.1f, 0f);
            map["Paper_MAT"].SetFloat("_Cull", 0);
            map["Cable_MAT"] = Dressing("Cable", null, new Color(0.035f, 0.038f, 0.045f), 0.42f, 0f);
            map["Concrete_MAT"] = Dressing("Concrete", "Concrete", new Color(0.70f, 0.69f, 0.68f), 0.18f, 0f);
            map["Steel_MAT"] = Dressing("Steel", "Metal", new Color(0.34f, 0.35f, 0.38f), 0.40f, 0.45f);
            map["Container_MAT"] = Dressing("Container", null, new Color(0.085f, 0.105f, 0.145f), 0.30f, 0.1f);
            map["Container_MAT"].SetTexture("_BaseMap", null); map["Container_MAT"].SetTexture("_BumpMap", null); map["Container_MAT"].DisableKeyword("_NORMALMAP");
            map["Crate_MAT"] = Dressing("Crate", "Plank", new Color(1.12f, 1.08f, 1.02f), 0.2f, 0f);
            map["Sand_MAT"] = Dressing("Sand", "Sand", new Color(0.50f, 0.49f, 0.47f), 0.05f, 0f);
            map["Tarp_MAT"] = Dressing("Tarp", "Rubble", new Color(0.20f, 0.23f, 0.21f), 0.24f, 0f);
            map["Tarp_MAT"].SetTexture("_BaseMap", null);
            map["LampLens_MAT"] = Glow("LampLens", new Color(1f, 0.80f, 0.52f) * 2.6f);
            map["WarnLens_MAT"] = Glow("WarnLens", new Color(1f, 0.42f, 0.10f) * 1.1f);
            map["Window_MAT"] = Glow("Window", new Color(0.95f, 0.66f, 0.34f) * 0.45f);
            var fence = Dressing("Fence", null, new Color(0.55f, 0.6f, 0.7f), 0.35f, 0.3f);
            fence.SetTexture("_BaseMap", Load<Texture2D>(Gen + "/Fence.png"));
            fence.SetFloat("_AlphaClip", 1); fence.SetFloat("_Cutoff", 0.4f); fence.EnableKeyword("_ALPHATEST_ON"); fence.SetFloat("_Cull", 0);
            fence.SetOverrideTag("RenderType", "TransparentCutout"); fence.renderQueue = (int)RenderQueue.AlphaTest;
            map["Fence_MAT"] = fence;
            var weeds = Dressing("Weeds", null, new Color(1.35f, 1.4f, 1.25f), 0.12f, 0f);
            weeds.SetTexture("_BaseMap", Load<Texture2D>(Gen + "/Weeds.png"));
            weeds.SetFloat("_AlphaClip", 1); weeds.SetFloat("_Cutoff", 0.4f); weeds.EnableKeyword("_ALPHATEST_ON"); weeds.SetFloat("_Cull", 0);
            weeds.SetOverrideTag("RenderType", "TransparentCutout"); weeds.renderQueue = (int)RenderQueue.AlphaTest;
            map["Weeds_MAT"] = weeds;

            foreach (var g in AssetDatabase.FindAssets("t:Model", new[] { Models }))
            {
                string p = AssetDatabase.GUIDToAssetPath(g);
                var mi = (ModelImporter)AssetImporter.GetAtPath(p);
                var known = mi.GetExternalObjectMap();
                var names = AssetDatabase.LoadAllAssetsAtPath(p).OfType<Renderer>().SelectMany(r => r.sharedMaterials).Where(m => m).Select(m => m.name).Distinct();
                bool changed = false;
                foreach (var n in names)
                    if (map.TryGetValue(n, out var target))
                    {
                        var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), n);
                        if (known.TryGetValue(id, out var cur) && cur == target) continue;       // already linked: no slow re-import
                        mi.AddRemap(id, target); changed = true;
                    }
                    else Debug.LogWarning("[BoneClan] no material for " + n + " in " + p);
                if (changed) mi.SaveAndReimport();
            }

            var gr = Mat("Ground", Shader.Find("BoneClan/Ground"));
            gr.SetTexture("_Data", Load<Texture2D>(Gen + "/Ground_Data.png"));
            gr.SetTexture("_TileNormal", Load<Texture2D>(Gen + "/Ground_Normal.png"));
            gr.SetTexture("_DetailNormal", Load<Texture2D>(Gen + "/Ground_Detail_Normal.png"));
            gr.SetTexture("_Macro", Load<Texture2D>(Gen + "/Ground_Macro.png"));
            gr.SetTexture("_Tyres", Load<Texture2D>(Gen + "/Ground_Tyres.png"));

            Mat("FlashCone", Shader.Find("BoneClan/BeamCone"));
            var lens = Mat("FlashLens", Shader.Find("Universal Render Pipeline/Unlit"));
            lens.SetColor("_BaseColor", new Color(1f, 0.95f, 0.85f) * 3.2f);
            AssetDatabase.SaveAssets();
            Debug.Log("[BoneClan] materials ready: " + map.Count);
        }

        static Material Mat(string name, Shader sh)
        {
            string path = Mats + "/" + name + ".mat";
            var m = Load<Material>(path);
            if (m == null) { m = new Material(sh); AssetDatabase.CreateAsset(m, path); }
            else m.shader = sh;
            m.enableInstancing = true;
            EditorUtility.SetDirty(m);
            return m;
        }

        static Material PbrMaterial(string b)
        {
            var m = Mat(b + "_MAT", Lit);
            Texture2D T(string s) => Load<Texture2D>(ModelTex + "/" + b + "_" + s + ".png");
            m.SetTexture("_BaseMap", T("BaseColor")); m.SetColor("_BaseColor", Color.white);
            m.SetTexture("_BumpMap", T("Normal")); m.SetFloat("_BumpScale", 1f); m.EnableKeyword("_NORMALMAP");
            m.SetTexture("_MetallicGlossMap", T("MetallicSmoothness")); m.SetFloat("_Smoothness", 1f); m.SetFloat("_Metallic", 1f); m.EnableKeyword("_METALLICSPECGLOSSMAP");
            // emission is on everywhere: the white hit flash uses it
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None;
            var em = T("Emission");
            m.SetTexture("_EmissionMap", em ? em : null);
            m.SetColor("_EmissionColor", em == null ? Color.black : b == "Creature" ? new Color(1.5f, 2.6f, 3.0f) : Color.white * 2.2f);
            return m;
        }

        static Material Glow(string name, Color c)
        {
            var m = Mat(name + "_MAT", Lit);
            m.SetColor("_BaseColor", new Color(0.10f, 0.09f, 0.08f)); m.SetFloat("_Smoothness", 0.6f); m.SetFloat("_Metallic", 0f);
            m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.None; m.SetColor("_EmissionColor", c);
            return m;
        }

        static Material Dressing(string name, string tex, Color c, float smooth, float metal)
        {
            var m = Mat(name + "_MAT", Lit);
            if (tex != null)
            {
                m.SetTexture("_BaseMap", Load<Texture2D>(Gen + "/" + tex + "_BaseColor.png"));
                m.SetTexture("_BumpMap", Load<Texture2D>(Gen + "/" + tex + "_Normal.png")); m.EnableKeyword("_NORMALMAP");
            }
            m.SetColor("_BaseColor", c); m.SetFloat("_Smoothness", smooth); m.SetFloat("_Metallic", metal);
            return m;
        }
    }
}
