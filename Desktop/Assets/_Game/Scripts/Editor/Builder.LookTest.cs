using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoneClan.EditorTools
{
    /// One quick scene for approving the look: floor, player, one of each prop and enemy, new camera and light.
    public static partial class Builder
    {
        const string LookScene = Scenes + "/LookTest.unity";

        [MenuItem("BoneClan/Look Test/Build Scene")]
        public static void BuildLookTest()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("World").transform;
            BuildLighting(new GameObject("Lighting").transform);
            GroundPlane(world);

            // same places as Camera_Target.jpg (metres, player at the origin)
            Place("Prop_Sandbags", 3.64f, 2.70f, 0f, world);
            Place("Prop_Stone_Wall", 5.55f, 6.15f, 11f, world);
            Place("Prop_Wood_Barrier", -5.82f, 1.25f, -17f, world);
            Place("Prop_Barrel_Blue", -4.62f, -1.25f, 20f, world);
            Place("Prop_Barrel_Green", -3.48f, -1.78f, 75f, world);
            Place("Prop_Barrel_Brown", 5.15f, -0.35f, 140f, world);
            var gr = Place("Grenade", -3.33f, 0.85f, 30f, world); gr.transform.position += Vector3.up * 0.045f;

            var player = Actor("Player_White", "Humanoid_Anims", "Idle_Aim", 0, 0, 26f, world, 0.35f, 1.7f);
            var enemy = Actor("Enemy_Brown", "Humanoid_Anims", "Idle_Aim", 3.72f, 8.35f, 197f, world, 0.35f, 1.7f);
            Actor("Robot", "Robot", "Idle", -4.75f, 9.35f, 155f, world, 0.9f, 1.8f);
            var cr = Actor("Creature", "Creature", "Creature_Idle", -3.45f, 4.35f, 150f, world, 0.5f, 1.1f);
            cr.transform.position += Vector3.up * 0.1f;

            var weapon = Deep(player.transform, "Weapon_Player");
            AimPoint(weapon, "Weapon_Player_Muzzle", "Muzzle");
            AddFlashlight(player.transform, AimPoint(weapon, "Weapon_Player_FlashlightMount", "FlashlightMount"));

            LookDressing(world);

            var cd = Asset<CameraData>(DataDir + "/Camera.asset");
            var cgo = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = cgo.AddComponent<Camera>(); cgo.AddComponent<AudioListener>();
            SetupCamera(cam);
            var view = cd.Get(CameraView.Default); cam.fieldOfView = view.fov;
            var focus = CameraMath.Focus(cd, Vector3.zero, new Vector3(0.1f, 0, 4.1f), false);       // cursor near the sandbags, like the target picture
            cgo.transform.SetPositionAndRotation(CameraMath.Position(view, focus), CameraMath.Rotation(view));

            EditorSceneManager.SaveScene(scene, LookScene);
            AssetDatabase.SaveAssets();
            Debug.Log("[BoneClan] look test scene ready");
        }

        static void SetupCamera(Camera cam)
        {
            cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = RenderSettings.fogColor; cam.nearClipPlane = 0.3f; cam.farClipPlane = 120f; cam.allowHDR = true;
            var a = cam.gameObject.GetComponent<UniversalAdditionalCameraData>() ?? cam.gameObject.AddComponent<UniversalAdditionalCameraData>();
            a.renderPostProcessing = true; a.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; a.antialiasingQuality = AntialiasingQuality.High; a.dithering = true;
        }

        static void GroundPlane(Transform parent)
        {
            const float half = 60f; const int n = 24;
            var m = new Mesh { name = "Ground" }; var v = new Vector3[(n + 1) * (n + 1)]; var t = new int[n * n * 6]; int k = 0;
            for (int z = 0; z <= n; z++) for (int x = 0; x <= n; x++) v[z * (n + 1) + x] = new Vector3((float)x / n * 2 - 1, 0, (float)z / n * 2 - 1) * half;
            for (int z = 0; z < n; z++) for (int x = 0; x < n; x++) { int a = z * (n + 1) + x, b = a + n + 1; t[k++] = a; t[k++] = b; t[k++] = a + 1; t[k++] = a + 1; t[k++] = b; t[k++] = b + 1; }
            m.vertices = v; m.triangles = t; m.RecalculateNormals(); m.RecalculateBounds();
            SaveMesh(m, Meshes + "/Ground.asset");
            var go = new GameObject("Ground") { layer = LayerMask.NameToLayer("Ground") }; go.transform.SetParent(parent);
            go.AddComponent<MeshFilter>().sharedMesh = Load<Mesh>(Meshes + "/Ground.asset");
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Load<Material>(Mats + "/Ground.mat"); r.shadowCastingMode = ShadowCastingMode.Off;
            var bc = go.AddComponent<BoxCollider>(); bc.center = new Vector3(0, -0.5f, 0); bc.size = new Vector3(half * 2, 1, half * 2);
        }

        static GameObject Place(string model, float x, float z, float yaw, Transform parent)
        {
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Models + "/" + model + ".fbx"), parent);
            go.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0) * go.transform.rotation);
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>()) mf.gameObject.AddComponent<BoxCollider>();
            return go;
        }

        static GameObject Actor(string model, string clipFile, string clip, float x, float z, float yaw, Transform parent, float radius, float height)
        {
            var root = new GameObject(model); root.transform.SetParent(parent); root.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0));
            var go = (GameObject)PrefabUtility.InstantiatePrefab(Load<GameObject>(Models + "/" + model + ".fbx"), root.transform);
            go.transform.localPosition = Vector3.zero;
            string path = Anim + "/Look_" + model + ".controller";
            AssetDatabase.DeleteAsset(path);
            var ac = AnimatorController.CreateAnimatorControllerAtPath(path);
            var c = Clip(clipFile, clip); if (c == null) Debug.LogError("[BoneClan] missing clip " + clip);
            ac.layers[0].stateMachine.AddState(clip).motion = c;
            var an = go.GetComponent<Animator>(); an.runtimeAnimatorController = ac; an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in go.GetComponentsInChildren<Renderer>()) { r.renderingLayerMask = RL_World | RL_Characters; if (r is SkinnedMeshRenderer s) s.quality = SkinQuality.Bone4; }
            var cc = root.AddComponent<CapsuleCollider>(); cc.radius = radius; cc.height = height; cc.center = Vector3.up * height * 0.5f;
            return root;
        }

        static Transform Deep(Transform t, string name) => t.GetComponentsInChildren<Transform>(true).FirstOrDefault(x => x.name == name);

        /// Small no-collision pieces, clustered around the cover so the lanes stay clean.
        static void LookDressing(Transform world)
        {
            var src = Load<GameObject>(Models + "/Dressing.fbx"); var holder = new GameObject("Dressing").transform; holder.SetParent(world);
            var rnd = new System.Random(11); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
            void D(string n, float x, float z, float s = 1f)
            {
                var o = src.transform.Find("Dress_" + n); if (o == null) { Debug.LogError("[BoneClan] no dressing " + n); return; }
                var g = Object.Instantiate(o.gameObject, holder); g.name = n;
                g.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, R(0, 360), 0) * o.rotation); g.transform.localScale = o.localScale * (s * R(0.85f, 1.15f) * (n[0] == 'R' || n[0] == 'W' ? 1.3f : 1f));
            }
            // sandbags
            D("Rubble_3", 2.0f, 2.0f); D("Rubble_4", 4.9f, 1.95f); D("Weeds_0", 5.35f, 2.35f); D("Weeds_1", 1.95f, 3.0f); D("Rubble_5", 3.3f, 1.9f); D("Casings_0", 2.9f, 1.55f); D("Weeds_1", 4.2f, 3.4f);
            // stone barrier
            D("Rubble_2", 3.75f, 5.7f, 1.2f); D("Rubble_4", 5.6f, 5.25f, 1.1f); D("Weeds_2", 4.5f, 5.55f); D("Weeds_0", 7.2f, 5.1f); D("Rubble_3", 7.55f, 5.9f); D("Weeds_1", 6.4f, 5.3f);
            // wood barrier
            D("Rubble_3", -4.6f, 0.95f); D("Weeds_2", -6.7f, 0.55f); D("Weeds_0", -5.3f, 1.0f); D("Weeds_1", -4.55f, 1.85f); D("Plank_1", -5.8f, 0.2f); D("Rubble_5", -6.1f, 0.65f);
            // barrels
            D("Weeds_0", -5.35f, -1.35f); D("Rubble_2", -4.05f, -0.75f); D("Weeds_1", -2.85f, -1.65f); D("Rubble_4", -3.0f, -2.1f); D("Rubble_3", 4.45f, -0.75f); D("Weeds_2", 5.85f, -0.15f); D("Weeds_1", 4.55f, 0.1f); D("Rubble_5", 5.6f, -1.05f);
            // open floor: very little
            D("Paper_0", -1.5f, 2.6f); D("Cable_1", -1.9f, 7.2f); D("Rubble_5", 0.9f, 6.4f, 0.8f); D("Rubble_1", -2.3f, 5.9f, 0.7f); D("Paper_1", 1.6f, 9.8f); D("Weeds_1", -0.6f, 8.05f, 0.8f); D("Weeds_1", 0.05f, 11.95f, 0.9f);
            D("Rubble_2", -6.9f, 7.4f); D("Weeds_0", -7.4f, 8.0f); D("Plank_0", 1.9f, -1.9f); D("Rubble_4", 9.2f, 8.4f); D("Weeds_2", 8.6f, 9.1f); D("Rubble_3", -9.3f, 11.8f); D("Weeds_0", -9.8f, 11.2f);
        }

        // ------------------------------------------------------------------ capture + measurements (Play Mode)
        [MenuItem("BoneClan/Look Test/Capture And Measure")]
        public static void CaptureLook() => Debug.Log(Capture("Captures/look.png"));

        public static string Capture(string file, int w = 1920, int h = 1080)
        {
            var cam = Camera.main; Directory.CreateDirectory(Path.GetDirectoryName(file));
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); rt.Create();
            var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); cam.Render();
            RenderTexture.active = rt; var tex = new Texture2D(w, h, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, w, h), 0, 0); tex.Apply(); RenderTexture.active = null;
            File.WriteAllBytes(file, tex.EncodeToPNG());

            var px = tex.GetPixels32(); float Lum(int x, int y) { var c = px[y * w + x]; return 0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b; }
            int dark = 0; for (int i = 0; i < px.Length; i += 7) { var c = px[i]; if (0.2126f * c.r + 0.7152f * c.g + 0.0722f * c.b < 16) dark++; }
            var fl = Object.FindAnyObjectByType<RifleFlashlight>();
            var floor = new System.Collections.Generic.List<float>(); var body = new System.Collections.Generic.List<float>(); var near = new System.Collections.Generic.List<float>();
            int blown = 0, ground = LayerMask.NameToLayer("Ground");
            var smr = (GameObject.Find("Player") ?? GameObject.Find("Player_White")).GetComponentInChildren<SkinnedMeshRenderer>(); var pm = new Mesh(); smr.BakeMesh(pm, true);
            var pcol = new GameObject("tmp_probe"); pcol.transform.SetPositionAndRotation(smr.transform.position, smr.transform.rotation); pcol.transform.localScale = smr.transform.lossyScale; var mc = pcol.AddComponent<MeshCollider>(); mc.sharedMesh = pm; Physics.SyncTransforms();
            for (int y = 4; y < h; y += 8) for (int x = 4; x < w; x += 8)
            {
                var ray = cam.ScreenPointToRay(new Vector3(x, y));
                if (mc.Raycast(ray, out _, 100)) { float l = Lum(x, y); body.Add(l); if (l > 250) blown++; continue; }
                if (!Physics.Raycast(ray, out var hit, 200) || hit.collider.gameObject.layer != ground) continue;
                bool lit = false;
                if (fl && fl.IsOn) { var d = hit.point - fl.Origin; lit = d.magnitude < 19.5f && Vector3.Angle(fl.Direction, d) < 24f || d.magnitude < 5f && Vector3.Angle(fl.nearSpill.transform.forward, d) < 47f; }
                if (lit) continue;
                float lf = Lum(x, y); floor.Add(lf); if (new Vector2(hit.point.x - smr.transform.position.x, hit.point.z - smr.transform.position.z).magnitude < 1.6f) near.Add(lf);
            }
            if (floor.Count == 0 || body.Count == 0) return "[BoneClan] nothing measured: advance a few frames first";
            float min = float.MaxValue, max = float.MinValue; foreach (var vtx in pm.vertices) { var s = cam.WorldToScreenPoint(pcol.transform.TransformPoint(vtx)); min = Mathf.Min(min, s.y); max = Mathf.Max(max, s.y); }
            Object.DestroyImmediate(pcol); cam.targetTexture = old; Object.DestroyImmediate(rt); Object.DestroyImmediate(tex);
            float Med(System.Collections.Generic.List<float> l) { if (l.Count == 0) return 0; l.Sort(); return l[l.Count / 2]; }
            return $"[BoneClan] {file} pitch={cam.transform.eulerAngles.x:F1} fov={cam.fieldOfView:F0} | player height={(max - min) / h * 100:F1}% | floor median={Med(floor):F0} p10={floor[floor.Count / 10]:F0} p90={floor[floor.Count * 9 / 10]:F0} n={floor.Count} | under16={(float)dark / (px.Length / 7) * 100:F1}% | player median={Med(body):F0} floor beside={Med(near):F0} ratio={Med(body) / Mathf.Max(1, Med(near)):F2} blown={blown}/{body.Count}";
        }
    }
}
