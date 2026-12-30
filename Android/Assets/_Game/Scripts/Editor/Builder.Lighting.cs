using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        /// Moon, rim, camera-side fill, ambient, fog, reflections and post-processing. Used by every scene.
        static void BuildLighting(Transform parent)
        {
            Light Dir(string n, Vector3 euler, Color c, float i, LightShadows sh, uint layers)
            {
                var go = new GameObject(n); go.transform.SetParent(parent); go.transform.rotation = Quaternion.Euler(euler);
                var l = go.AddComponent<Light>(); l.type = LightType.Directional; l.color = c; l.intensity = i; l.shadows = sh;
                var a = go.AddComponent<UniversalAdditionalLightData>(); a.renderingLayers = layers; 
                return l;
            }
            var moon = Dir("Moon (key)", new Vector3(48f, 206f, 0f), new Color(0.82f, 0.89f, 1f), 0.70f, LightShadows.Soft, RL_World | RL_Characters);
            moon.shadowStrength = 0.82f; moon.shadowBias = 0.03f; moon.shadowNormalBias = 0.3f;
            RenderSettings.sun = moon;
            Dir("Front fill (no shadow)", new Vector3(34f, 18f, 0f), new Color(0.74f, 0.83f, 1f), 0.42f, LightShadows.None, RL_World | RL_Characters);
            Dir("Character rim (characters only)", new Vector3(24f, 158f, 0f), new Color(0.80f, 0.90f, 1f), 0.85f, LightShadows.None, RL_Characters);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.40f, 0.46f, 0.58f);
            RenderSettings.ambientEquatorColor = new Color(0.31f, 0.34f, 0.41f);
            RenderSettings.ambientGroundColor = new Color(0.16f, 0.165f, 0.19f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.050f, 0.070f, 0.118f); RenderSettings.fogStartDistance = 20f; RenderSettings.fogEndDistance = 78f;
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = NightCubemap();
            RenderSettings.reflectionIntensity = 1f;

            var vgo = new GameObject("Post Processing"); vgo.transform.SetParent(parent);
            var v = vgo.AddComponent<Volume>(); v.isGlobal = true; v.sharedProfile = PostProfile();
        }

        static VolumeProfile PostProfile()
        {
            const string path = SettingsDir + "/NightOps_Post.asset";
            AssetDatabase.DeleteAsset(path);
            var p = ScriptableObject.CreateInstance<VolumeProfile>(); AssetDatabase.CreateAsset(p, path);
            T Add<T>() where T : VolumeComponent { var c = p.Add<T>(true); c.name = typeof(T).Name; AssetDatabase.AddObjectToAsset(c, p); foreach (var x in c.parameters) x.overrideState = false; return c; }
            var tone = Add<Tonemapping>(); tone.mode.Override(TonemappingMode.ACES);
            var col = Add<ColorAdjustments>(); col.postExposure.Override(0.95f);
            var bloom = Add<Bloom>(); bloom.threshold.Override(1.05f); bloom.intensity.Override(0.38f); bloom.scatter.Override(0.55f); bloom.highQualityFiltering.Override(false); bloom.downscale.Override(BloomDownscaleMode.Quarter); bloom.maxIterations.Override(4);
            var vig = Add<Vignette>(); vig.intensity.Override(0.20f); vig.smoothness.Override(0.45f); vig.color.Override(new Color(0.01f, 0.015f, 0.03f));
            var grain = Add<FilmGrain>(); grain.type.Override(FilmGrainLookup.Thin1); grain.intensity.Override(0f); grain.response.Override(0.85f);
            EditorUtility.SetDirty(p); AssetDatabase.SaveAssets();
            return p;
        }

        /// Smooth navy gradient with a faint warm horizon, so damp patches and metal have something to reflect.
        static Cubemap NightCubemap()
        {
            const string path = SettingsDir + "/NightReflection.asset";
            var c = Load<Cubemap>(path);
            if (c != null) return c;
            const int n = 64;
            c = new Cubemap(n, TextureFormat.RGBAHalf, true);
            for (int f = 0; f < 6; f++)
                for (int mip = 0; mip < c.mipmapCount; mip++)
                {
                    int s = Mathf.Max(1, n >> mip); var px = new Color[s * s];
                    for (int y = 0; y < s; y++)
                        for (int x = 0; x < s; x++)
                        {
                            float a = (x + 0.5f) / s * 2 - 1, b = (y + 0.5f) / s * 2 - 1; Vector3 d;
                            switch ((CubemapFace)f)
                            {
                                case CubemapFace.PositiveX: d = new Vector3(1, -b, -a); break;
                                case CubemapFace.NegativeX: d = new Vector3(-1, -b, a); break;
                                case CubemapFace.PositiveY: d = new Vector3(a, 1, b); break;
                                case CubemapFace.NegativeY: d = new Vector3(a, -1, -b); break;
                                case CubemapFace.PositiveZ: d = new Vector3(a, -b, 1); break;
                                default: d = new Vector3(-a, -b, -1); break;
                            }
                            d.Normalize();
                            float up = Mathf.Clamp01(d.y), hor = Mathf.Exp(-Mathf.Abs(d.y) * 5f);
                            var col = Color.Lerp(new Color(0.10f, 0.14f, 0.23f), new Color(0.19f, 0.26f, 0.41f), Mathf.Sqrt(up)) + new Color(0.16f, 0.14f, 0.12f) * hor;
                            if (d.y < 0) col = Color.Lerp(col, new Color(0.05f, 0.065f, 0.10f), Mathf.Clamp01(-d.y * 3f));
                            px[y * s + x] = col;
                        }
                    c.SetPixels(px, (CubemapFace)f, mip);
                }
            c.Apply(false, false);
            AssetDatabase.CreateAsset(c, path);
            return c;
        }

        /// Cone mesh for the visible beam: starts exactly at the lens (z = 0) and opens along +Z.
        static Mesh BeamMesh()
        {
            const string path = Meshes + "/FlashCone.asset";
            const int seg = 48, rings = 12; const float len = 5f, r0 = 0.022f, half = 17f;
            var v = new List<Vector3>(); var nrm = new List<Vector3>(); var uv = new List<Vector2>(); var tr = new List<int>();
            float slope = Mathf.Tan(half * Mathf.Deg2Rad);
            for (int j = 0; j <= rings; j++)
            {
                float t = (float)j / rings, z = len * t * t, r = r0 + z * slope;
                for (int i = 0; i <= seg; i++)
                {
                    float a = i * Mathf.PI * 2 / seg; var d = new Vector3(Mathf.Cos(a), Mathf.Sin(a), 0);
                    v.Add(d * r + Vector3.forward * z); nrm.Add((d - Vector3.forward * slope).normalized); uv.Add(new Vector2((float)i / seg, z / len));
                }
            }
            for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++) { int a = j * (seg + 1) + i, b = a + seg + 1; tr.AddRange(new[] { a, b, a + 1, a + 1, b, b + 1 }); }
            var m = new Mesh { name = "FlashCone" }; m.SetVertices(v); m.SetNormals(nrm); m.SetUVs(0, uv); m.SetTriangles(tr, 0); m.RecalculateBounds();
            SaveMesh(m, path);
            return Load<Mesh>(path);
        }

        /// Adds the two-light flashlight, its lens glow and its soft cone to a rifle mount.
        static RifleFlashlight AddFlashlight(Transform owner, Transform mount)
        {
            var root = new GameObject("Flashlight"); root.transform.SetParent(owner, false);
            var fl = root.AddComponent<RifleFlashlight>(); fl.mount = mount;
            Light Spot(string n, float range, float angle, float inner, float intensity, LightShadows sh)
            {
                var g = new GameObject(n); g.transform.SetParent(root.transform, false);
                var l = g.AddComponent<Light>(); l.type = LightType.Spot; l.range = range; l.spotAngle = angle; l.innerSpotAngle = inner;
                l.color = new Color(1f, 0.95f, 0.85f); l.intensity = intensity; l.shadows = sh; l.shadowNearPlane = 0.25f; l.shadowStrength = 0.9f;
                var a = g.AddComponent<UniversalAdditionalLightData>(); a.renderingLayers = RL_World | RL_Characters;
                var aso = new SerializedObject(a); Set(aso, "m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierHigh); aso.ApplyModifiedPropertiesWithoutUndo();
                return l;
            }
            fl.mainBeam = Spot("Main beam", 19f, 44f, 12f, 170f, LightShadows.Soft);
            fl.mainBeam.cookie = Load<Texture2D>(Gen + "/FX_FlashCookie.png");
            fl.nearSpill = Spot("Near spill", 5f, 96f, 84f, 34f, LightShadows.None);
            fl.nearSpill.cookie = Load<Texture2D>(Gen + "/FX_SpillCookie.png");

            var cone = new GameObject("Beam cone"); cone.transform.SetParent(root.transform, false);
            cone.AddComponent<MeshFilter>().sharedMesh = BeamMesh();
            var mr = cone.AddComponent<MeshRenderer>(); mr.sharedMaterial = Load<Material>(Mats + "/FlashCone.mat"); mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false;
            fl.cone = mr;

            var lens = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(lens.GetComponent<Collider>());
            lens.name = "Lens glow"; lens.transform.SetParent(root.transform, false); lens.transform.localScale = Vector3.one * 0.05f;
            var lr = lens.GetComponent<MeshRenderer>(); lr.sharedMaterial = Load<Material>(Mats + "/FlashLens.mat"); lr.shadowCastingMode = ShadowCastingMode.Off;
            fl.lens = lr;
            fl.Align();
            return fl;
        }

        /// The exported Muzzle / FlashlightMount empties sit in the right place but do not point down the barrel.
        /// This adds clean children whose +Z is the real barrel direction, measured from the rifle mesh.
        static Transform AimPoint(Transform weapon, string exported, string clean)
        {
            var src = weapon.Find(exported);
            var mesh = weapon.GetComponent<MeshFilter>() ? weapon.GetComponent<MeshFilter>().sharedMesh : null;
            var muzzle = weapon.Find(weapon.name + "_Muzzle");
            Vector3 s = mesh.bounds.size; int ax = s.x > s.y ? (s.x > s.z ? 0 : 2) : (s.y > s.z ? 1 : 2);
            Vector3 axis = Vector3.zero; axis[ax] = Mathf.Sign(muzzle.localPosition[ax] - mesh.bounds.center[ax]);
            var t = new GameObject(clean).transform; t.SetParent(weapon, false);
            t.localPosition = src.localPosition;
            t.rotation = Quaternion.LookRotation(weapon.TransformDirection(axis), Vector3.up);
            return t;
        }
    }
}
