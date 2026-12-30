using System.Collections.Generic;
using System.IO;
using Unity.AI.Navigation;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        public const string ArenaScene = Scenes + "/Arena.unity";
        const float Half = 20f, GateHalf = 2f;

        // x, z, turn. Roughly mirrored through the centre, three open lanes from the gates.
        static readonly (string p, float x, float z, float yaw)[] Cover =
        {
            ("Sandbags", 3.8f, 1.3f, 12f), ("Sandbags", -4.0f, -1.7f, -15f), ("Sandbags", -8.9f, 8.6f, 34f), ("Sandbags", 9.3f, -8.3f, 34f), ("Sandbags", 4.8f, 12.5f, -12f), ("Sandbags", -4.6f, -12.4f, -9f),
            ("StoneWall", 8.3f, 6.7f, -22f), ("StoneWall", -8.5f, -6.9f, -20f), ("StoneWall", -14.2f, 5.6f, 72f), ("StoneWall", 14.2f, -5.4f, 72f), ("StoneWall", -1.4f, 6.4f, 5f),
            ("WoodBarrier", -6.9f, 2.9f, -24f), ("WoodBarrier", 7.1f, -3.3f, -24f), ("WoodBarrier", -4.9f, 13.4f, 27f), ("WoodBarrier", 4.6f, -13.2f, 24f), ("WoodBarrier", 13.4f, 11.6f, -40f), ("WoodBarrier", -13.3f, -11.9f, -40f), ("WoodBarrier", 1.3f, -8.7f, 10f), ("WoodBarrier", 13.0f, 2.9f, 22f)
        };
        static readonly (string c, float x, float z, float yaw)[] Barrels =
        {
            ("Blue", -11.9f, 13.0f, 10f), ("Brown", -10.9f, 13.3f, 80f), ("Green", -11.5f, 12.1f, 150f), ("Green", 11.7f, -12.7f, 30f), ("Blue", 12.7f, -12.3f, 200f), ("Brown", 12.0f, -11.7f, 100f),
            ("Brown", 10.9f, 8.6f, 60f), ("Blue", 11.7f, 8.0f, 120f), ("Blue", -10.9f, -5.2f, 20f), ("Green", -11.7f, -4.6f, 310f), ("Green", 6.4f, 2.3f, 75f), ("Brown", 6.9f, 3.2f, 140f), ("Blue", -7.7f, -11.6f, 0f), ("Brown", -8.6f, -11.2f, 230f), ("Green", 17.3f, 5.6f, 45f)
        };
        static readonly (string c, float x, float z, float yaw)[] Crates =
        {
            ("Crate_Large", -17.6f, 13.6f, 8f), ("Crate_Small", -17.4f, 12.3f, 33f), ("Crate_Large", 17.5f, -13.4f, -10f), ("Crate_Small", 17.2f, -12.1f, 20f), ("Crate_Large", 9.0f, 17.8f, 14f), ("Crate_Large", -9.4f, -17.9f, -8f), ("Crate_Small", -8.1f, -18.2f, 28f), ("Crate_Small", -17.9f, -8.4f, 50f), ("Crate_Large", 17.7f, 9.9f, 5f)
        };

        [MenuItem("BoneClan/Steps/7 Arena Scene")]
        public static void BuildArena()
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); SilhouetteFeatures();
            var world = new GameObject("World").transform; var lights = new GameObject("Lighting").transform; BuildLighting(lights); GroundPlane(world);
            var gates = Walls(world); Limits(world); Props(world); Outside(world); ArenaDressing(world); ArenaLights(lights); NavMeshes(world);

            // ---- player, camera, systems
            var player = (GameObject)PrefabUtility.InstantiatePrefab(Prefab("Player")); player.transform.SetPositionAndRotation(new Vector3(0f, 0f, -5f), Quaternion.identity);
            var cam = Cameras(player.transform);
            var g = new GameObject("Game"); g.AddComponent<GameInput>(); g.AddComponent<GameTime>(); var gm = g.AddComponent<GameManager>(); var wm = g.AddComponent<WaveManager>(); var cfg = DataAsset<WaveConfig>("WaveConfig"); gm.waves = wm; gm.config = cfg; wm.config = cfg; wm.gates = gates;
            wm.soldier = Prefab("Enemy_Soldier").GetComponent<Enemy>(); wm.robot = Prefab("Enemy_Robot").GetComponent<Enemy>(); wm.creature = Prefab("Enemy_Creature").GetComponent<Enemy>(); wm.pickup = Prefab("HealthPickup"); wm.ammo = Prefab("AmmoPickup");
            new GameObject("Audio").AddComponent<AudioManager>(); Effects(); BuildUI();

            EditorSceneManager.SaveScene(scene, ArenaScene); EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ArenaScene, true) }; AssetDatabase.SaveAssets(); Debug.Log("[BoneClan] arena ready");
        }

        // ------------------------------------------------------------ helpers
        static GameObject Env(string n, Vector3 p, float yaw, Transform parent, float sx = 1f)
        {
            var src = Load<GameObject>(Models + "/Environment.fbx").transform.Find("Env_" + n); if (!src) { Debug.LogError("[BoneClan] no Env_" + n); return new GameObject(n); }
            var h = new GameObject(n).transform; h.SetParent(parent, false); h.SetPositionAndRotation(p, Quaternion.Euler(0, yaw, 0)); var g = Object.Instantiate(src.gameObject, h); g.name = "Mesh"; g.transform.localPosition = Vector3.zero; g.transform.localRotation = src.rotation; g.transform.localScale = src.localScale; h.localScale = new Vector3(sx, 1f, 1f); return h.gameObject;
        }
        static void Layer(GameObject g, string n) { int l = LayerMask.NameToLayer(n); foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = l; }
        static void Static(GameObject g) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) GameObjectUtility.SetStaticEditorFlags(t.gameObject, StaticEditorFlags.BatchingStatic); }
        static BoxCollider Box(GameObject g, Vector3 c, Vector3 s) { var b = g.AddComponent<BoxCollider>(); b.center = c; b.size = s; return b; }
        static void Blocker(Transform parent, string n, Vector3 c, Vector3 s) { var g = new GameObject(n) { layer = LayerMask.NameToLayer("Boundary") }; g.transform.SetParent(parent, false); g.transform.position = c; g.AddComponent<BoxCollider>().size = s; }

        // ------------------------------------------------------------ walls, gates, limits
        static Gate[] Walls(Transform world)
        {
            var root = new GameObject("Walls").transform; root.SetParent(world); var gates = new List<Gate>();
            // side: 0 north, 1 east, 2 south, 3 west. "along" runs along the wall
            for (int s = 0; s < 4; s++)
            {
                var turn = Quaternion.Euler(0, 90f * s, 0); bool gate = s != 2; string side = new[] { "North", "East", "South", "West" }[s];
                void Wall(float along, float scale)
                {
                    var g = Env("Wall", turn * new Vector3(along, 0, Half), 90f * s, root, scale); g.name = "Wall " + side + " " + along.ToString("0"); Box(g, new Vector3(0, 0.75f, 0), new Vector3(4.02f, 1.5f, 0.44f)); g.AddComponent<SurfaceType>().surface = Surface.Stone; g.AddComponent<CoverProp>().protects = false; Layer(g, "Prop_Static");
                }
                for (int k = 0; k < 10; k++) { float a = -18f + 4f * k; if (gate && Mathf.Abs(a) < 3f) continue; Wall(a, 1f); }
                if (gate)
                {
                    Wall(-3f, 0.5f); Wall(3f, 0.5f); var g = new GameObject("Gate " + side); g.transform.SetParent(root); g.transform.SetPositionAndRotation(turn * new Vector3(0, 0, Half), Quaternion.Euler(0, 90f * s + 180f, 0)); var lenses = new List<Renderer>();     // +Z of a gate looks into the arena
                    foreach (float a in new[] { -(GateHalf + 0.46f), GateHalf + 0.46f }) { var p = Env("GatePillar", turn * new Vector3(a, 0, Half), 90f * s, root); p.name = "Pillar " + side; Box(p, new Vector3(0, 1.35f, 0), new Vector3(0.92f, 2.7f, 0.92f)); p.AddComponent<SurfaceType>().surface = Surface.Stone; p.AddComponent<CoverProp>().protects = false; Layer(p, "Prop_Static"); lenses.Add(p.GetComponentInChildren<Renderer>()); }
                    var tr = Env("GateTrack", turn * new Vector3(0, 0, Half), 90f * s, root); Static(tr);
                    var gc = g.AddComponent<Gate>(); gc.lenses = lenses.ToArray(); var sp = new GameObject("Spawn").transform; sp.SetParent(g.transform, false); sp.localPosition = new Vector3(0, 0, -6.2f); gc.spawn = sp; var gl = new GameObject("Glow").transform; gl.SetParent(g.transform, false); gl.localPosition = new Vector3(0, 0.6f, 0.4f); gc.glow = gl;
                    var l = new GameObject("Warning light").AddComponent<Light>(); l.transform.SetParent(g.transform, false); l.transform.localPosition = new Vector3(0, 2.9f, 0.5f); l.type = LightType.Point; l.range = 7.5f; l.intensity = 2f; l.color = new Color(1f, 0.46f, 0.16f); l.shadows = LightShadows.None; l.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = RL_World | RL_Characters; gc.warning = l; gates.Add(gc);
                }
                var c = Env("WallCorner", turn * new Vector3(Half, 0, Half), 90f * s, root); Box(c, new Vector3(0, 0.85f, 0), new Vector3(0.7f, 1.7f, 0.7f)); c.AddComponent<SurfaceType>().surface = Surface.Stone; c.AddComponent<CoverProp>().protects = false; Layer(c, "Prop_Static");
            }
            return gates.ToArray();
        }

        /// Solid for the player, barrels and debris. Enemies and bullets pass (see the layer matrix in step 1).
        static void Limits(Transform world)
        {
            var root = new GameObject("Limits (invisible)").transform; root.SetParent(world);
            Blocker(root, "Gate blocker North", new Vector3(0, 2f, Half), new Vector3(5f, 4f, 0.44f)); Blocker(root, "Gate blocker East", new Vector3(Half, 2f, 0), new Vector3(0.44f, 4f, 5f)); Blocker(root, "Gate blocker West", new Vector3(-Half, 2f, 0), new Vector3(0.44f, 4f, 5f));
            float o = Half + 0.6f; foreach (float s in new[] { -1f, 1f }) { Blocker(root, "Outer fence Z", new Vector3(0, 4f, s * (o + 0.5f)), new Vector3(o * 2 + 3f, 8f, 1f)); Blocker(root, "Outer fence X", new Vector3(s * (o + 0.5f), 4f, 0), new Vector3(1f, 8f, o * 2 + 3f)); }
        }

        static void Props(Transform world)
        {
            var root = new GameObject("Cover").transform; root.SetParent(world); int n = 0;
            void Put(string prefab, float x, float z, float yaw) { var g = (GameObject)PrefabUtility.InstantiatePrefab(Prefab(prefab), root); g.transform.SetPositionAndRotation(new Vector3(x, 0, z), Quaternion.Euler(0, yaw, 0)); g.name = prefab + " " + (++n); }
            foreach (var c in Cover) Put(c.p, c.x, c.z, c.yaw); foreach (var b in Barrels) Put("Barrel_" + b.c, b.x, b.z, b.yaw); foreach (var c in Crates) Put(c.c, c.x, c.z, c.yaw);
        }

        // ------------------------------------------------------------ outside the walls
        static void Outside(Transform world)
        {
            var root = new GameObject("Outside").transform; root.SetParent(world);
            void Solid(string n, float x, float z, float yaw, Vector3 c, Vector3 s) { var g = Env(n, new Vector3(x, 0, z), yaw, root); Box(g, c, s); g.AddComponent<SurfaceType>().surface = n == "Container" ? Surface.Metal : Surface.Stone; Layer(g, "Prop_Static"); Static(g); }
            void Container(float x, float z, float yaw) => Solid("Container", x, z, yaw, new Vector3(0, 1.3f, 0), new Vector3(6.1f, 2.6f, 2.45f)); void Block(float x, float z, float yaw) => Solid("Block", x, z, yaw, new Vector3(0, 0.4f, 0), new Vector3(2.4f, 0.8f, 0.68f));
            void Look(string n, float x, float z, float yaw) => Static(Env(n, new Vector3(x, 0, z), yaw, root));
            Container(-8.5f, 25.2f, 6f); Container(9.2f, 26.4f, -9f); Container(15.8f, 24.6f, 82f); Container(-16.5f, 27.0f, -4f); Container(25.4f, 9.4f, 86f); Container(26.8f, -9.6f, 97f); Container(24.8f, -17.5f, 10f); Container(-25.6f, 9.0f, 92f); Container(-26.6f, -10.2f, 84f); Container(-25.4f, 17.6f, 4f); Container(12.5f, -25.6f, 5f); Container(-11.5f, -26.0f, -8f);
            Block(-4.2f, 23.0f, 12f); Block(4.6f, 23.4f, -16f); Block(23.4f, 4.4f, 80f); Block(23.0f, -4.7f, 101f); Block(-23.2f, 4.6f, 97f); Block(-23.6f, -4.4f, 84f); Block(2.4f, -23.6f, 7f); Block(-2.6f, -24.2f, -12f);
            for (int k = 0; k < 17; k++) { float a = -32f + 4f * k; Look("Fence", a, 33.5f, 0); Look("Fence", a, -33.5f, 180); Look("Fence", 33.5f, a, 90); Look("Fence", -33.5f, a, 270); }
            Look("Building", -15f, 43f, 180); Look("Building", 13f, 46f, 174); Look("Building", 34f, 41f, 200); Look("Building", 45f, 12f, 270); Look("Building", 44f, -14f, 262); Look("Building", -45f, 7f, 90); Look("Building", -43f, -17f, 96); Look("Building", -36f, 40f, 150);
            Look("Pole", -22.5f, 31f, 15); Look("Pole", 1.5f, 36f, 0); Look("Pole", 22.8f, 31.5f, -12); Look("Pole", 36f, 1f, 90); Look("Pole", -36f, -3f, 90); Look("Pole", 36.5f, 24f, 60); Look("Pole", -36f, 22f, 110);
            void Far(float x, float z, float yaw) { Look("LampPost", x, z, yaw); Spot(root, "Distant lamp", new Vector3(x, 5.1f, z) + Quaternion.Euler(0, yaw, 0) * Vector3.back * 1.45f, 75f, 11f, new Color(1f, 0.70f, 0.38f), 104f, LightShadows.None); }
            Far(-12.5f, 30f, 0); Far(12.8f, 31f, 0); Far(30f, 13f, 90); Far(30.5f, -13.5f, 90); Far(-30f, 13.5f, 270); Far(-30f, -13f, 270); Far(18f, -29f, 180); Far(-18f, -29f, 180);
        }

        static Light Spot(Transform parent, string n, Vector3 p, float intensity, float range, Color c, float angle, LightShadows sh)
        {
            var l = new GameObject(n).AddComponent<Light>(); l.transform.SetParent(parent, false); l.transform.SetPositionAndRotation(p, Quaternion.Euler(90, 0, 0)); l.type = LightType.Spot; l.spotAngle = angle; l.innerSpotAngle = angle * 0.3f; l.range = range; l.intensity = intensity; l.color = c; l.shadows = sh; l.shadowStrength = 0.75f; l.shadowNearPlane = 0.4f;
            var a = l.gameObject.AddComponent<UniversalAdditionalLightData>(); a.renderingLayers = RL_World | RL_Characters; var so = new SerializedObject(a); Set(so, "m_AdditionalLightsShadowResolutionTier", UniversalAdditionalLightData.AdditionalLightsShadowResolutionTierMedium); so.ApplyModifiedPropertiesWithoutUndo(); return l;
        }

        static void ArenaLights(Transform parent)
        {
            var world = GameObject.Find("World").transform; var dust = Load<Material>(Mats + "/Fx_Dust.mat");
            foreach (var c in new[] { new Vector2(1, 1), new Vector2(1, -1), new Vector2(-1, -1), new Vector2(-1, 1) })
            {
                Vector3 at = new Vector3(c.x * 17.9f, 0, c.y * 17.9f); float yaw = Mathf.Atan2(c.x, c.y) * Mathf.Rad2Deg; var post = Env("LampPost", at, yaw, world); post.name = "Lamp post"; Box(post, new Vector3(0, 2.6f, 0), new Vector3(0.36f, 5.2f, 0.36f)); post.AddComponent<SurfaceType>().surface = Surface.Metal; post.AddComponent<CoverProp>().protects = false; Layer(post, "Prop_Static");
                var head = at + Quaternion.Euler(0, yaw, 0) * new Vector3(0, 5.05f, -1.45f); var l = Spot(parent, "Corner lamp", head, 125f, 13.5f, new Color(1f, 0.70f, 0.38f), 118f, LightShadows.Soft); l.transform.rotation = Quaternion.LookRotation((Vector3.down * 3f - new Vector3(c.x, 0, c.y) * 0.55f).normalized); post.AddComponent<LampFlicker>().lamp = l;
                // gentle dust drifting through the light
                var g = new GameObject("Lamp dust"); g.transform.SetParent(parent, false); g.transform.position = head + Vector3.down * 2.3f; var p = g.AddComponent<ParticleSystem>(); p.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); var m = p.main; m.startLifetime = new ParticleSystem.MinMaxCurve(5f, 9f); m.startSize = new ParticleSystem.MinMaxCurve(0.018f, 0.045f); m.startSpeed = 0f; m.maxParticles = 90; m.prewarm = true; m.loop = true; m.startColor = new Color(1, 1, 1, 0.55f); m.simulationSpace = ParticleSystemSimulationSpace.World;
                var e = p.emission; e.rateOverTime = 9f; var s = p.shape; s.shapeType = ParticleSystemShapeType.Sphere; s.radius = 2.4f; s.scale = new Vector3(1, 0.9f, 1); var v = p.velocityOverLifetime; v.enabled = true; v.x = new ParticleSystem.MinMaxCurve(-0.10f, 0.14f); v.y = new ParticleSystem.MinMaxCurve(-0.07f, 0.03f); v.z = new ParticleSystem.MinMaxCurve(-0.08f, 0.08f); var no = p.noise; no.enabled = true; no.strength = 0.10f; no.frequency = 0.3f;
                var co = p.colorOverLifetime; co.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, 0.25f), new GradientAlphaKey(1, 0.75f), new GradientAlphaKey(0, 1) }); co.color = gr; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = dust; r.shadowCastingMode = ShadowCastingMode.Off;
            }
            // cool fills: centre, north and south
            foreach (var (z, i) in new[] { (0f, 26f), (13f, 20f), (-13f, 20f) }) { var l = Spot(parent, "Cool fill", new Vector3(0, 8f, z), i, 17f, new Color(0.60f, 0.76f, 1f), 128f, LightShadows.None); l.innerSpotAngle = 20f; }
        }

        // ------------------------------------------------------------ small pieces without collision
        static void ArenaDressing(Transform world)
        {
            var src = Load<GameObject>(Models + "/Dressing.fbx"); var env = Load<GameObject>(Models + "/Environment.fbx"); var holder = new GameObject("Dressing").transform; holder.SetParent(world); var rnd = new System.Random(20); float R(float a, float b) => a + (float)rnd.NextDouble() * (b - a); int count = 0;
            void D(string n, Vector3 p, float s = 1f)
            {
                bool e = n.StartsWith("Sand") || n.StartsWith("Tarp"); var o = e ? env.transform.Find("Env_" + n) : src.transform.Find("Dress_" + n); if (!o) { Debug.LogError("[BoneClan] no dressing " + n); return; } if (Mathf.Abs(p.x) > 19.6f || Mathf.Abs(p.z) > 19.6f) return;
                var g = Object.Instantiate(o.gameObject, holder); g.name = n; g.transform.SetPositionAndRotation(new Vector3(p.x, 0, p.z), Quaternion.Euler(0, R(0, 360), 0) * o.rotation); g.transform.localScale = o.localScale * (s * R(0.85f, 1.2f) * (n[0] == 'R' || n[0] == 'W' ? 1.25f : 1f)); if (n[0] == 'P' && n[1] == 'a' || n[0] == 'C') g.GetComponentInChildren<Renderer>().shadowCastingMode = ShadowCastingMode.Off; Static(g); count++;
            }
            string Pick(params string[] a) => a[rnd.Next(a.Length)]; string Mixed() => Pick("Rubble_1", "Rubble_2", "Rubble_3", "Rubble_4", "Rubble_5", "Weeds_0", "Weeds_1", "Weeds_2", "Weeds_1", "Weeds_2");
            foreach (var c in Cover)
            {
                float w = c.p == "Sandbags" ? 1.65f : c.p == "StoneWall" ? 1.8f : 1.2f, d = c.p == "Sandbags" ? 0.62f : c.p == "StoneWall" ? 0.52f : 0.30f; var q = Quaternion.Euler(0, c.yaw, 0); var at = new Vector3(c.x, 0, c.z);
                for (int k = 0; k < 6; k++) { float side = rnd.Next(2) == 0 ? -1f : 1f; D(Mixed(), at + q * new Vector3(R(-w, w), 0, side * (d + R(0.02f, 0.30f)))); }
                if (c.p == "Sandbags") { D("Sand_0", at + q * new Vector3(R(-1.1f, 1.1f), 0, -0.85f), 1.1f); D("Sand_1", at + q * new Vector3(R(-1.2f, 1.2f), 0, 0.8f)); D("Casings_0", at + q * new Vector3(R(-0.9f, 0.9f), 0, -1.35f)); }
                if (c.p == "WoodBarrier") D(Pick("Plank_0", "Plank_1"), at + q * new Vector3(R(-1f, 1f), 0, R(-1.1f, -0.7f)));
            }
            foreach (var b in Barrels) { float a = R(0, 6.28f); D(Mixed(), new Vector3(b.x + Mathf.Cos(a) * 0.62f, 0, b.z + Mathf.Sin(a) * 0.62f)); } foreach (var c in Crates) { float a = R(0, 6.28f); D(Mixed(), new Vector3(c.x + Mathf.Cos(a) * 0.9f, 0, c.z + Mathf.Sin(a) * 0.9f)); D(Pick("Plank_0", "Plank_1", "Rubble_3"), new Vector3(c.x - Mathf.Cos(a) * 1.2f, 0, c.z - Mathf.Sin(a) * 1.2f)); }
            for (int s = 0; s < 4; s++) for (int k = 0; k < 13; k++) { float along = -18.6f + 3.1f * k + R(-1f, 1f); if (s != 2 && Mathf.Abs(along) < 3.2f) continue; D(Mixed(), Quaternion.Euler(0, 90 * s, 0) * new Vector3(along, 0, 19.55f - R(0.05f, 0.55f))); }
            // the open floor stays clean: only paper, cable and a few cracks with grass
            foreach (var (n, x, z) in new[] { ("Paper_0", -1.5f, 2.2f), ("Cable_1", -2.6f, 9.6f), ("Paper_1", 1.6f, 9.4f), ("Cable_0", 11.4f, -1.2f), ("Paper_0", 5.6f, -7.0f), ("Paper_1", -12.0f, 0.8f), ("Weeds_1", 0.6f, 3.9f), ("Weeds_1", -9.4f, -1.0f), ("Rubble_5", 2.3f, -3.4f), ("Rubble_5", 9.6f, 1.0f), ("Cable_1", -15.6f, -2.6f), ("Paper_0", -0.6f, -15.2f), ("Rubble_1", -1.1f, -11.0f), ("Weeds_1", 15.6f, -9.4f), ("Paper_1", 8.0f, 14.4f), ("Casings_0", 1.2f, -5.8f), ("Tarp_0", -15.6f, 15.8f), ("Tarp_0", 15.9f, -16.0f), ("Tarp_0", 6.9f, 18.3f) }) D(n, new Vector3(x, 0, z));
            Debug.Log("[BoneClan] dressing pieces: " + count);
        }

        // ------------------------------------------------------------ navigation
        static void NavMeshes(Transform world)
        {
            Directory.CreateDirectory(Scenes + "/Arena"); AssetDatabase.Refresh(); Physics.SyncTransforms();
            foreach (var (n, id, r) in new[] { ("People", 0, 0.42f), ("Robot", RobotAgent, 0.95f) })
            {
                var g = new GameObject("NavMesh " + n); g.transform.SetParent(world); var s = g.AddComponent<NavMeshSurface>(); s.agentTypeID = id; s.collectObjects = CollectObjects.Volume; s.center = new Vector3(0, 2, 0); s.size = new Vector3(62, 8, 62); s.useGeometry = NavMeshCollectGeometry.PhysicsColliders; s.layerMask = 1 << LayerMask.NameToLayer("Ground") | 1 << LayerMask.NameToLayer("Prop_Static"); s.minRegionArea = 4f; s.overrideVoxelSize = true; s.voxelSize = 0.12f; s.BuildNavMesh();
                string p = Scenes + "/Arena/NavMesh_" + n + ".asset"; AssetDatabase.DeleteAsset(p); AssetDatabase.CreateAsset(s.navMeshData, p);
            }
        }

        // ------------------------------------------------------------ camera
        static Camera Cameras(Transform player)
        {
            var cgo = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = cgo.AddComponent<Camera>(); SetupCamera(cam); var brain = cgo.AddComponent<CinemachineBrain>(); brain.UpdateMethod = CinemachineBrain.UpdateMethods.ManualUpdate; brain.BlendUpdateMethod = CinemachineBrain.BrainUpdateMethods.LateUpdate; brain.IgnoreTimeScale = true; cgo.AddComponent<OcclusionFader>().player = player;
            var rig = new GameObject("Camera Rig"); var r = rig.AddComponent<CameraRig>(); r.data = DataAsset<CameraData>("Camera"); r.player = player; r.brain = brain; var v = new GameObject("Tactical camera").AddComponent<CinemachineCamera>(); v.transform.SetParent(rig.transform); var lens = v.Lens; lens.NearClipPlane = 0.3f; lens.FarClipPlane = 120f; lens.FieldOfView = r.data.defaultView.fov; v.Lens = lens; r.vcam = v;
            var li = v.gameObject.AddComponent<CinemachineImpulseListener>(); li.ChannelMask = 1; li.Gain = 1f; li.Use2DDistance = false; li.UseCameraSpace = true; li.ReactionSettings.AmplitudeGain = 0f;
            var im = rig.AddComponent<CinemachineImpulseSource>(); im.ImpulseDefinition = new CinemachineImpulseDefinition { ImpulseChannel = 1, ImpulseShape = CinemachineImpulseDefinition.ImpulseShapes.Bump, ImpulseDuration = 0.16f, ImpulseType = CinemachineImpulseDefinition.ImpulseTypes.Uniform }; r.impulse = im;
            var ears = new GameObject("Ears").AddComponent<AudioListener>(); ears.gameObject.AddComponent<MixLimiter>(); ears.transform.SetParent(rig.transform); ears.transform.position = player.position; r.ears = ears.transform;
            var view = r.data.defaultView; var f = CameraMath.Focus(r.data, player.position, player.position + Vector3.forward * 4f, false); cgo.transform.SetPositionAndRotation(CameraMath.Position(view, f), CameraMath.Rotation(view)); v.transform.SetPositionAndRotation(cgo.transform.position, cgo.transform.rotation); cam.fieldOfView = view.fov; return cam;
        }

        static void Effects()
        {
            var f = new GameObject("Effects").AddComponent<Fx>(); Material M(string n) => Load<Material>(Mats + "/" + n + ".mat"); f.spark = M("Fx_Spark"); f.smoke0 = M("Fx_Smoke0"); f.fire = M("Fx_Fire"); f.smoke1 = M("Fx_Smoke1"); f.star = M("Fx_Star"); f.soft = M("Fx_Soft"); f.shock = M("Fx_Shock"); f.tracer = M("Fx_Tracer"); f.holeWood = M("Fx_HoleWood"); f.holeMetal = M("Fx_HoleMetal"); f.holeStone = M("Fx_HoleStone"); f.scorch = M("Fx_Scorch"); f.foot = M("Fx_Foot"); f.casing = M("Brass_MAT"); f.chip = M("Rubble_MAT"); f.splinter = M("Wood_Raw_MAT"); f.quad = Quad(); f.casingMesh = CasingMesh(); f.chipMesh = Chunk("Chip", new Vector3(0.05f, 0.035f, 0.045f)); f.splinterMesh = Chunk("Splinter", new Vector3(0.10f, 0.012f, 0.02f));
        }
        static Mesh Chunk(string n, Vector3 s)
        {
            string p = Meshes + "/" + n + ".asset"; var o = new[] { new Vector3(-1, -.7f, -.8f), new Vector3(.8f, -1, -.9f), new Vector3(1, -.6f, .7f), new Vector3(-.8f, -.9f, 1), new Vector3(-.7f, .8f, -.6f), new Vector3(.9f, .6f, -.7f), new Vector3(.6f, 1, .8f), new Vector3(-.9f, .7f, .6f) }; int[] q = { 0, 4, 5, 1, 1, 5, 6, 2, 2, 6, 7, 3, 3, 7, 4, 0, 4, 7, 6, 5, 0, 1, 2, 3 }; var v = new List<Vector3>(); var uv = new List<Vector2>(); var t = new List<int>();
            for (int k = 0; k < 24; k += 4) { int b = v.Count; for (int j = 0; j < 4; j++) { v.Add(Vector3.Scale(o[q[k + j]], s * 0.5f)); uv.Add(new Vector2(j == 0 || j == 1 ? 0 : 0.2f, j == 1 || j == 2 ? 0.2f : 0)); } t.AddRange(new[] { b, b + 1, b + 2, b, b + 2, b + 3 }); }
            var m = new Mesh { name = n }; m.SetVertices(v); m.SetUVs(0, uv); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateTangents(); m.RecalculateBounds(); SaveMesh(m, p); return Load<Mesh>(p);
        }
        static Mesh CasingMesh()
        {
            string p = Meshes + "/Casing.asset"; const int n = 8; var v = new List<Vector3>(); var t = new List<int>(); for (int j = 0; j < 2; j++) for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v.Add(new Vector3(Mathf.Cos(a) * 0.011f, Mathf.Sin(a) * 0.011f, j * 0.052f - 0.026f)); }
            for (int i = 0; i < n; i++) { int k = (i + 1) % n; t.AddRange(new[] { i, k, i + n, k, k + n, i + n }); if (i > 1) t.AddRange(new[] { 0, i, i - 1, n, n + i - 1, n + i }); } var m = new Mesh { name = "Casing" }; m.SetVertices(v); m.SetTriangles(t, 0); m.RecalculateNormals(); m.RecalculateBounds(); SaveMesh(m, p); return Load<Mesh>(p);
        }
    }
}
