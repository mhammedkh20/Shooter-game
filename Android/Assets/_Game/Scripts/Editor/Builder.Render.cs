using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        /// Characters hidden behind a prop: cool white outline-free silhouette for the player, dim orange for enemies.
        static void SilhouetteFeatures()
        {
            var rd = Load<UniversalRendererData>(SettingsDir + "/NightOps_Renderer.asset"); int player = 1 << LayerMask.NameToLayer("Player"), enemy = 1 << LayerMask.NameToLayer("Enemy");
            var sh = Shader.Find("BoneClan/Silhouette"); var white = Mat("Silhouette_Player", sh); white.SetColor("_Color", new Color(0.74f, 0.86f, 1f, 0.34f)); var orange = Mat("Silhouette_Enemy", sh); orange.SetColor("_Color", new Color(0.95f, 0.46f, 0.16f, 0.30f));
            void Feature(string n, int mask, Material m, int pass, RenderPassEvent at)
            {
                RenderObjects f = null; foreach (var x in rd.rendererFeatures) if (x && x.name == n) f = x as RenderObjects;
                if (!f) { f = ScriptableObject.CreateInstance<RenderObjects>(); f.name = n; AssetDatabase.AddObjectToAsset(f, rd); rd.rendererFeatures.Add(f); }
                f.settings.passTag = n; f.settings.Event = at; f.settings.filterSettings.RenderQueueType = RenderQueueType.Opaque; f.settings.filterSettings.LayerMask = mask; f.settings.overrideMode = RenderObjects.RenderObjectsSettings.OverrideMaterialMode.Material; f.settings.overrideMaterial = m; f.settings.overrideMaterialPassIndex = pass; f.settings.overrideDepthState = false; f.SetActive(true); f.Create(); EditorUtility.SetDirty(f);
            }
            Feature("Mark characters", player | enemy, white, 0, RenderPassEvent.AfterRenderingOpaques); Feature("Hidden player", player, white, 1, RenderPassEvent.AfterRenderingSkybox); Feature("Hidden enemies", enemy, orange, 1, RenderPassEvent.AfterRenderingSkybox);
            // keep the hidden id map in step with the list, otherwise Unity drops the features on reload
            var so = new SerializedObject(rd); var map = so.FindProperty("m_RendererFeatureMap"); map.arraySize = rd.rendererFeatures.Count; for (int k = 0; k < rd.rendererFeatures.Count; k++) if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(rd.rendererFeatures[k], out _, out long id)) map.GetArrayElementAtIndex(k).longValue = id; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(rd); AssetDatabase.SaveAssets();
        }
    }
}
