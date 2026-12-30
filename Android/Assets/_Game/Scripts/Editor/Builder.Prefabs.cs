using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Animations.Rigging;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoneClan.EditorTools
{
    public static partial class Builder
    {
        public const int RobotAgent = 1479372276;

        [MenuItem("BoneClan/Steps/6 Prefabs")]
        public static void BuildPrefabs()
        {
            RobotAgentType(); FxMaterials(); Props(); GrenadeAndDebris(); PlayerPrefab(); SoldierPrefab(); RobotPrefab(); CreaturePrefab(); PickupPrefab();
            AssetDatabase.SaveAssets(); Debug.Log("[BoneClan] prefabs ready");
        }

        // ------------------------------------------------------------ helpers
        static GameObject Model(string file, Transform parent, string child = null)
        {
            var src = Load<GameObject>(Models + "/" + file + ".fbx"); GameObject g;
            if (child == null) g = (GameObject)PrefabUtility.InstantiatePrefab(src, parent); else { var t = src.transform.Find(child); if (!t) { Debug.LogError("[BoneClan] missing " + file + "/" + child); return new GameObject(child); } g = Object.Instantiate(t.gameObject, parent); g.name = child; }
            g.transform.localPosition = Vector3.zero; return g;
        }
        static GameObject SavePrefab(GameObject g, string name) { string p = Prefabs + "/" + name + ".prefab"; var a = PrefabUtility.SaveAsPrefabAsset(g, p); Object.DestroyImmediate(g); return a; }
        static void LayerAll(GameObject g, int layer) { foreach (var t in g.GetComponentsInChildren<Transform>(true)) t.gameObject.layer = layer; }
        static GameObject Prefab(string n) => Load<GameObject>(Prefabs + "/" + n + ".prefab");
        static PhysicsMaterial Friction(string n, float f, float b) { string p = SettingsDir + "/" + n + ".physicMaterial"; var m = Load<PhysicsMaterial>(p); if (!m) { m = new PhysicsMaterial(n); AssetDatabase.CreateAsset(m, p); } m.dynamicFriction = m.staticFriction = f; m.bounciness = b; m.frictionCombine = PhysicsMaterialCombine.Average; EditorUtility.SetDirty(m); return m; }
        static Bounds Total(GameObject g) { var rs = g.GetComponentsInChildren<Renderer>(); var b = rs[0].bounds; foreach (var r in rs) b.Encapsulate(r.bounds); return b; }

        static void RobotAgentType()
        {
            if (Enumerable.Range(0, NavMesh.GetSettingsCount()).Any(i => NavMesh.GetSettingsByIndex(i).agentTypeID == RobotAgent)) return;
            var so = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/NavMeshAreas.asset")[0]); var s = so.FindProperty("m_Settings"); s.InsertArrayElementAtIndex(s.arraySize - 1); var e = s.GetArrayElementAtIndex(s.arraySize - 1);
            e.FindPropertyRelative("agentTypeID").intValue = RobotAgent; e.FindPropertyRelative("agentRadius").floatValue = 0.95f; e.FindPropertyRelative("agentHeight").floatValue = 2f; e.FindPropertyRelative("agentClimb").floatValue = 0.2f; var n = so.FindProperty("m_SettingNames"); n.InsertArrayElementAtIndex(n.arraySize); n.GetArrayElementAtIndex(n.arraySize - 1).stringValue = "Robot";
            s.GetArrayElementAtIndex(0).FindPropertyRelative("agentClimb").floatValue = 0.2f; s.GetArrayElementAtIndex(0).FindPropertyRelative("agentRadius").floatValue = 0.42f; so.ApplyModifiedPropertiesWithoutUndo();
        }

        static Material FxMat(string n, string tex, Color c, bool add = false, float soft = 0f, float lit = 0f, float offset = 0f, bool always = false)
        {
            var m = Mat(n, Shader.Find("BoneClan/Fx")); if (tex != null) m.SetTexture("_BaseMap", Load<Texture2D>(Gen + "/" + tex + ".png")); m.SetColor("_Color", c); m.SetFloat("_Soft", soft); m.SetFloat("_Lit", lit); m.SetFloat("_Src", 5); m.SetFloat("_Dst", add ? 1 : 10); m.SetFloat("_Offset", offset); m.SetFloat("_ZTest", always ? 8 : 4); m.renderQueue = 3000 + (offset != 0 ? -50 : 0); return m;
        }
        static void FxMaterials()
        {
            FxMat("Fx_Spark", "FX_Spark", new Color(2.2f, 1.9f, 1.5f), true); FxMat("Fx_Smoke0", "FX_Smoke_0", Color.white, false, 0.16f, 0.75f); FxMat("Fx_Fire", "FX_Smoke_0", new Color(2.3f, 0.92f, 0.16f), true, 0.2f); FxMat("Fx_Smoke1", "FX_Smoke_1", Color.white, false, 0.35f, 1f); FxMat("Fx_Star", "FX_Star", new Color(1.9f, 1.6f, 1.2f), true); FxMat("Fx_Soft", "FX_Soft", Color.white, true, 0.25f); FxMat("Fx_Shock", "FX_Shock", Color.white, true, 0f, 0f, -2f);
            FxMat("Fx_Tracer", null, new Color(1.35f, 1.2f, 1f), true); FxMat("Fx_HoleWood", "FX_Hole_Wood", new Color(0.55f, 0.58f, 0.66f), false, 0, 0, -2f); FxMat("Fx_HoleMetal", "FX_Hole_Metal", new Color(0.6f, 0.65f, 0.75f), false, 0, 0, -2f); FxMat("Fx_HoleStone", "FX_Hole_Stone", new Color(0.5f, 0.55f, 0.66f), false, 0, 0, -2f); FxMat("Fx_Scorch", "FX_Scorch", Color.white, false, 0, 0, -3f); FxMat("Fx_Foot", "FX_Foot", Color.white, false, 0, 0, -1f);
            FxMat("Fx_Ring", "FX_Ring", new Color(1f, 0.80f, 0.40f, 0.95f) * 1.3f, false, 0, 0, -4f); FxMat("Fx_Blast", "FX_Ring", new Color(1f, 0.80f, 0.45f, 0.20f), false, 0, 0, -4f); FxMat("Fx_Arc", null, new Color(1f, 0.84f, 0.55f, 0.55f)); FxMat("Fx_Eye", "FX_Soft", new Color(1f, 0.16f, 0.08f, 0.35f), true); FxMat("Fx_Bolt", "FX_Soft", new Color(1.5f, 0.80f, 0.42f, 0.85f), true); FxMat("Fx_Dust", "FX_Soft", new Color(1f, 0.82f, 0.58f, 0.5f), true);
            Glow("Pickup", new Color(0.18f, 1.0f, 0.42f) * 0.9f);
        }

        // ------------------------------------------------------------ props
        static void Props()
        {
            int stat = LayerMask.NameToLayer("Prop_Static"), dyn = LayerMask.NameToLayer("Prop_Dynamic"); var barrelMat = Friction("Barrel", 0.38f, 0.08f); var debrisMat = Friction("Debris", 0.5f, 0.25f);
            foreach (var n in new[] { "Blue", "Green", "Brown" })
            {
                var g = new GameObject("Barrel_" + n); var m = Model("Prop_Barrel_" + n, g.transform); var b = Total(m); float r = Mathf.Min(b.extents.x, b.extents.z) * 0.98f; float h = b.size.y;
                // a real cylinder shape (convex hull) so it stands, tips and rolls like a barrel
                var hull = new GameObject("Collider"); hull.transform.SetParent(g.transform, false); var mc = hull.AddComponent<MeshCollider>(); mc.sharedMesh = Cylinder(r, h, n); mc.convex = true; mc.sharedMaterial = barrelMat; hull.transform.localPosition = new Vector3(b.center.x, 0f, b.center.z);
                var rb = g.AddComponent<Rigidbody>(); rb.mass = 16f; rb.angularDamping = 0.8f; rb.linearDamping = 0.05f; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic; rb.centerOfMass = new Vector3(b.center.x, h * 0.5f, b.center.z);
                var o = g.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Capsule; o.center = new Vector3(0, h * 0.5f, 0); o.radius = r; o.height = h; o.carving = true; o.carveOnlyStationary = true; o.carvingTimeToStationary = 0.6f; o.carvingMoveThreshold = 0.2f;
                var bp = g.AddComponent<BarrelProp>(); bp.body = rb; bp.obstacle = o; g.AddComponent<SurfaceType>().surface = Surface.Metal; g.AddComponent<CoverProp>(); LayerAll(g, dyn); SavePrefab(g, g.name);
            }
            void Solid(string model, string name, Surface s, string child = null, bool cover = true)
            {
                var g = new GameObject(name); var m = Model(model, g.transform, child); foreach (var mf in m.GetComponentsInChildren<MeshFilter>()) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; c.convex = name != "Sandbags"; }
                g.AddComponent<SurfaceType>().surface = s; g.AddComponent<CoverProp>().protects = cover; LayerAll(g, stat);
                if (name == "WoodBarrier") { var w = g.AddComponent<WoodBarrier>(); w.brokenPrefab = Prefab("WoodBarrier_Broken"); var b = Total(m); var o = g.AddComponent<NavMeshObstacle>(); o.shape = NavMeshObstacleShape.Box; o.center = b.center; o.size = b.size; o.carving = true; o.carveOnlyStationary = false; var mod = g.AddComponent<Unity.AI.Navigation.NavMeshModifier>(); mod.ignoreFromBuild = true; }
                SavePrefab(g, name);
            }
            // broken barrier first: the whole one refers to it
            var bg = new GameObject("WoodBarrier_Broken"); var bm = Model("Prop_Wood_Barrier_Broken", bg.transform); var bodies = new List<Rigidbody>(); foreach (var mf in bm.GetComponentsInChildren<MeshFilter>()) { var c = mf.gameObject.AddComponent<MeshCollider>(); c.sharedMesh = mf.sharedMesh; c.convex = true; c.sharedMaterial = debrisMat; var rb = mf.gameObject.AddComponent<Rigidbody>(); rb.mass = 3f; rb.angularDamping = 0.6f; rb.interpolation = RigidbodyInterpolation.Interpolate; bodies.Add(rb); }
            var bp2 = bg.AddComponent<BrokenPlanks>(); bp2.planks = bodies.ToArray(); bp2.renderers = bg.GetComponentsInChildren<Renderer>(); LayerAll(bg, LayerMask.NameToLayer("Debris")); SavePrefab(bg, bg.name);
            Solid("Prop_Sandbags", "Sandbags", Surface.Sand); Solid("Prop_Stone_Wall", "StoneWall", Surface.Stone); Solid("Prop_Wood_Barrier", "WoodBarrier", Surface.Wood); Solid("Environment", "Crate_Large", Surface.Wood, "Env_Crate_L"); Solid("Environment", "Crate_Small", Surface.Wood, "Env_Crate_S");
        }
        static Mesh Cylinder(float r, float h, string id)
        {
            const int n = 14; var v = new Vector3[n * 2]; var t = new List<int>(); for (int i = 0; i < n; i++) { float a = i * Mathf.PI * 2 / n; v[i] = new Vector3(Mathf.Cos(a) * r, 0.005f, Mathf.Sin(a) * r); v[i + n] = v[i] + Vector3.up * (h - 0.01f); }
            for (int i = 0; i < n; i++) { int j = (i + 1) % n; t.AddRange(new[] { i, i + n, j, j, i + n, j + n }); if (i > 1) t.AddRange(new[] { 0, i - 1, i, n, n + i, n + i - 1 }); } var m = new Mesh { name = "BarrelHull_" + id, vertices = v, triangles = t.ToArray() }; m.RecalculateNormals(); m.RecalculateBounds(); SaveMesh(m, Meshes + "/BarrelHull_" + id + ".asset"); return Load<Mesh>(Meshes + "/BarrelHull_" + id + ".asset");
        }

        static GameObject Loose(string name, System.Action<Transform> build, float mass)
        {
            var g = new GameObject(name); build(g.transform); var b = Total(g); var bc = g.AddComponent<BoxCollider>(); bc.center = g.transform.InverseTransformPoint(b.center); bc.size = Vector3.Max(b.size, Vector3.one * 0.02f); bc.sharedMaterial = Load<PhysicsMaterial>(SettingsDir + "/Debris.physicMaterial"); var rb = g.AddComponent<Rigidbody>(); rb.mass = mass; rb.interpolation = RigidbodyInterpolation.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode.Continuous; LayerAll(g, LayerMask.NameToLayer("Debris")); return SavePrefab(g, name);
        }
        static void GrenadeAndDebris()
        {
            var g = new GameObject("Grenade"); var m = Model("Grenade", g.transform, "Grenade"); var c = Total(m).center; m.transform.localPosition -= c; LayerAll(g, LayerMask.NameToLayer("Projectile")); g.AddComponent<GrenadeProjectile>(); SavePrefab(g, "Grenade");
            Loose("Debris_Pin", t => { var x = Model("Grenade", t, "Grenade_Ring_Pin"); x.transform.localPosition -= Total(x).center; }, 0.05f); Loose("Debris_Lever", t => { var x = Model("Grenade", t, "Grenade_Spare_Parts"); x.transform.localPosition -= Total(x).center; }, 0.05f);
            foreach (var (n, file, mesh) in new[] { ("Debris_Magazine_Player", "Player_White", "Weapon_Player_Magazine"), ("Debris_Magazine_Enemy", "Enemy_Brown", "Weapon_Enemy_Old_Magazine") })
                Loose(n, t => { var s = Deep(Load<GameObject>(Models + "/" + file + ".fbx").transform, mesh); var x = new GameObject("Mesh"); x.transform.SetParent(t, false); x.transform.localScale = s.lossyScale; x.AddComponent<MeshFilter>().sharedMesh = s.GetComponent<MeshFilter>().sharedMesh; x.AddComponent<MeshRenderer>().sharedMaterials = s.GetComponent<MeshRenderer>().sharedMaterials; t.gameObject.AddComponent<DropSound>().volume = n.EndsWith("Player") ? 1f : 0.55f; }, 0.3f);
            var b = new GameObject("RobotBolt"); var q = GameObject.CreatePrimitive(PrimitiveType.Sphere); Object.DestroyImmediate(q.GetComponent<Collider>()); q.transform.SetParent(b.transform, false); q.transform.localScale = new Vector3(0.07f, 0.07f, 0.24f); var qr = q.GetComponent<MeshRenderer>(); qr.sharedMaterial = Glow("Bolt", new Color(1f, 0.62f, 0.30f) * 2.1f); qr.shadowCastingMode = ShadowCastingMode.Off;
            var tr = b.AddComponent<TrailRenderer>(); tr.time = 0.09f; tr.startWidth = 0.09f; tr.endWidth = 0f; tr.sharedMaterial = Load<Material>(Mats + "/Fx_Tracer.mat"); tr.startColor = new Color(1f, 0.6f, 0.3f, 0.35f); tr.endColor = new Color(1f, 0.5f, 0.25f, 0f); tr.shadowCastingMode = ShadowCastingMode.Off; tr.minVertexDistance = 0.05f; b.AddComponent<RobotBolt>(); LayerAll(b, LayerMask.NameToLayer("Projectile")); SavePrefab(b, "RobotBolt");
        }
        static void PickupPrefab()
        {
            var g = new GameObject("HealthPickup"); var v = new GameObject("Visual").transform; v.SetParent(g.transform, false); v.localPosition = Vector3.up * 0.45f; var mat = Load<Material>(Mats + "/Pickup_MAT.mat"); foreach (var s in new[] { new Vector3(0.30f, 0.10f, 0.09f), new Vector3(0.10f, 0.30f, 0.09f) }) { var c = GameObject.CreatePrimitive(PrimitiveType.Cube); Object.DestroyImmediate(c.GetComponent<Collider>()); c.transform.SetParent(v, false); c.transform.localScale = s; c.GetComponent<MeshRenderer>().sharedMaterial = mat; }
            var l = new GameObject("Glow").AddComponent<Light>(); l.transform.SetParent(v, false); l.type = LightType.Point; l.range = 2.4f; l.intensity = 1.6f; l.color = new Color(0.4f, 1f, 0.55f); l.shadows = LightShadows.None; g.AddComponent<HealthPickup>().visual = v; SavePrefab(g, "HealthPickup");

            // ammo: two rifle magazines with loose rounds, or an open ammo can (Tools/make_ammo.py)
            var a = new GameObject("AmmoPickup"); var av = new GameObject("Visual").transform; av.SetParent(a.transform, false);
            GameObject Kind(string child, float size) { var c = Model("Ammo", av, child); c.transform.localScale *= size; c.transform.localRotation = Quaternion.Euler(0, 180, 0) * c.transform.localRotation; foreach (var r in c.GetComponentsInChildren<Renderer>()) { r.renderingLayerMask = RL_World; r.shadowCastingMode = ShadowCastingMode.On; } return c; }
            var mags = Kind("Ammo_Mags", 1.75f); var can = Kind("Ammo_Can", 1.18f); can.SetActive(false);
            var al = new GameObject("Glow").AddComponent<Light>(); al.transform.SetParent(av, false); al.transform.localPosition = Vector3.up * 0.6f; al.type = LightType.Point; al.range = 1.8f; al.intensity = 0.9f; al.color = new Color(1f, 0.70f, 0.30f); al.shadows = LightShadows.None;
            var ap = a.AddComponent<AmmoPickup>(); ap.visual = av; ap.glow = al; ap.mags = mags; ap.can = can; ap.life = 28f; SavePrefab(a, "AmmoPickup");
        }

        // ------------------------------------------------------------ characters
        static Animator Rigged(GameObject root, string file, string controller, out GameObject model)
        {
            model = Model(file, root.transform); var an = model.GetComponent<Animator>(); an.runtimeAnimatorController = Load<RuntimeAnimatorController>(Anim + "/" + controller + ".controller"); an.applyRootMotion = false; an.cullingMode = AnimatorCullingMode.AlwaysAnimate;
            foreach (var r in model.GetComponentsInChildren<Renderer>()) { r.renderingLayerMask = RL_World | RL_Characters; if (r is SkinnedMeshRenderer s) { s.quality = SkinQuality.Bone4; s.updateWhenOffscreen = false; } } return an;
        }
        static void Sample(GameObject model, string file, string clip, float t) { var c = Clip(file, clip); c.SampleAnimation(model, c.length * t); }
        static Transform Empty(string n, Transform parent, Vector3 world) { var t = new GameObject(n).transform; t.SetParent(parent, false); t.position = world; return t; }

        static void PlayerPrefab()
        {
            var g = new GameObject("Player"); g.tag = "Player"; var an = Rigged(g, "Player_White", "Player", out var model); var T = model.transform; var weapon = Deep(T, "Weapon_Player"); var lh = Deep(T, "LeftHand"); var rh = Deep(T, "RightHand");
            var pd = DataAsset<PlayerData>("PlayerData"); var cc = g.AddComponent<CharacterController>(); cc.height = 1.8f; cc.radius = 0.36f; cc.center = new Vector3(0, 0.92f, 0); cc.skinWidth = 0.03f; cc.stepOffset = 0.2f; cc.slopeLimit = 45f; cc.minMoveDistance = 0f;
            var pc = g.AddComponent<PlayerController>(); pc.data = pd; var ph = g.AddComponent<PlayerHealth>(); ph.data = pd; pc.health = ph; g.AddComponent<SurfaceType>().surface = Surface.Player;
            var muzzle = AimPoint(weapon, "Weapon_Player_Muzzle", "Muzzle"); var mount = AimPoint(weapon, "Weapon_Player_FlashlightMount", "FlashlightMount"); pc.flashlight = AddFlashlight(g.transform, mount);
            // poses measured from the clips: how the rifle sits in the left hand, how the magazine sits in it during the reload
            Sample(model, "Humanoid_Anims", "Idle_Aim", 0f); var carry = g.AddComponent<WeaponCarry>(); carry.weapon = weapon; carry.leftHand = lh; carry.leftPosition = lh.InverseTransformPoint(weapon.position); carry.leftRotation = Quaternion.Inverse(lh.rotation) * weapon.rotation; carry.flashlight = pc.flashlight;
            var lhTarget = Deep(T, "LH_Target"); Debug.Log("[BoneClan] left hand to handguard target: " + Vector3.Distance(lhTarget.position, lh.position).ToString("F3") + " m"); lhTarget.position = lh.position; lhTarget.rotation = lh.rotation;
            var mag = Deep(T, "Weapon_Player_Magazine"); Sample(model, "Humanoid_Anims", "Reload", 0.80f); var spare = new GameObject("Fresh magazine"); spare.transform.SetParent(lh, false); spare.transform.SetPositionAndRotation(mag.position, mag.rotation); spare.transform.localScale = new Vector3(mag.lossyScale.x / lh.lossyScale.x, mag.lossyScale.y / lh.lossyScale.y, mag.lossyScale.z / lh.lossyScale.z); spare.AddComponent<MeshFilter>().sharedMesh = mag.GetComponent<MeshFilter>().sharedMesh; var sr = spare.AddComponent<MeshRenderer>(); sr.sharedMaterials = mag.GetComponent<MeshRenderer>().sharedMaterials; sr.renderingLayerMask = RL_World | RL_Characters; spare.SetActive(false);
            Sample(model, "Humanoid_Anims", "Grenade_Hold", 1f); var palm = Empty("GrenadeHand", rh, rh.position + (Deep(T, "RightHandMiddle1").position - rh.position) * 0.9f); var held = Model("Grenade", palm, "Grenade"); held.transform.position += palm.position - held.GetComponent<Renderer>().bounds.center; held.GetComponent<Renderer>().renderingLayerMask = RL_World | RL_Characters; held.SetActive(false);
            Sample(model, "Humanoid_Anims", "Idle_Aim", 0f);
            // Animation Rigging: Two Bone IK keeps the left hand on the handguard
            var rig = new GameObject("Rig").AddComponent<Rig>(); rig.transform.SetParent(T, false); var ikg = new GameObject("LeftHandIK"); ikg.transform.SetParent(rig.transform, false); var ik = ikg.AddComponent<TwoBoneIKConstraint>(); var d = ik.data; d.root = Deep(T, "LeftArm"); d.mid = Deep(T, "LeftForeArm"); d.tip = lh; d.target = lhTarget; d.hint = null; d.targetPositionWeight = 1f; d.targetRotationWeight = 1f; d.hintWeight = 0f; d.maintainTargetPositionOffset = d.maintainTargetRotationOffset = false; ik.data = d; var rbld = model.AddComponent<RigBuilder>(); rbld.layers.Clear(); rbld.layers.Add(new RigLayer(rig, true));
            var pose = g.AddComponent<SoldierPose>(); pose.animator = an; pose.barrel = muzzle; var steps = g.AddComponent<FootSteps>(); steps.soles = Soles(model); steps.legs = new[] { "LeftUpLeg", "LeftLeg", "LeftFoot", "RightUpLeg", "RightLeg", "RightFoot" }.Select(b => Deep(T, b)).ToArray(); if (steps.legs.Any(b => !b)) Debug.LogError("[BoneClan] leg bones not found"); pose.feet = steps; var pa = g.AddComponent<PlayerAnimation>(); pa.animator = an; pa.pose = pose; pa.leftHand = rig; pa.leftHandIk = ik;
            var rf = g.AddComponent<Rifle>(); rf.data = DataAsset<WeaponData>("WeaponData_BC17"); rf.muzzle = muzzle; rf.ejector = Empty("Ejector", weapon, weapon.GetComponent<Renderer>().bounds.center + Vector3.up * 0.03f); rf.magazine = mag.gameObject; rf.magazineInHand = spare; rf.magazinePrefab = Prefab("Debris_Magazine_Player"); pc.rifle = rf;
            var gt = g.AddComponent<GrenadeThrower>(); gt.data = DataAsset<GrenadeData>("GrenadeData"); gt.hand = palm; gt.inHand = held; gt.projectile = Prefab("Grenade").GetComponent<GrenadeProjectile>(); gt.pinPrefab = Prefab("Debris_Pin"); gt.leverPrefab = Prefab("Debris_Lever"); pc.grenades = gt;
            var aim = new GameObject("Grenade aim").transform; aim.SetParent(g.transform, false); var arc = new GameObject("Arc").AddComponent<LineRenderer>(); arc.transform.SetParent(aim, false); arc.sharedMaterial = Load<Material>(Mats + "/Fx_Arc.mat"); arc.widthMultiplier = 0.028f; arc.useWorldSpace = true; arc.shadowCastingMode = ShadowCastingMode.Off; arc.receiveShadows = false; arc.numCapVertices = 2; arc.enabled = false; arc.startColor = new Color(1, 1, 1, 0.15f); arc.endColor = Color.white; gt.arc = arc; gt.marker = Flat("Marker", aim, "Fx_Ring"); gt.blast = Flat("Blast radius", aim, "Fx_Blast");
            LayerAll(g, LayerMask.NameToLayer("Player")); SavePrefab(g, "Player");
        }
        /// Outline of both shoe soles in the standing pose: eight points per bone, kept in the space of the bone they move with.
        static FootSteps.Sole[] Soles(GameObject model)
        {
            var found = new List<FootSteps.Sole>(); var mesh = new Mesh();
            foreach (var r in model.GetComponentsInChildren<SkinnedMeshRenderer>())
            {
                r.BakeMesh(mesh, true); var v = mesh.vertices; var w = r.sharedMesh.boneWeights; var M = r.transform.localToWorldMatrix;
                foreach (var bone in new[] { "LeftFoot", "LeftToeBase", "RightFoot", "RightToeBase" })
                {
                    var b = r.bones.FirstOrDefault(x => x.name == bone); if (!b) continue; var under = Enumerable.Range(0, v.Length).Where(k => r.bones[w[k].boneIndex0] == b).Select(k => M.MultiplyPoint3x4(v[k])).Where(q => q.y < model.transform.position.y + 0.02f).ToList(); if (under.Count == 0) continue;
                    for (int k = 0; k < 8; k++) { var d = Quaternion.Euler(0, k * 45f, 0) * Vector3.forward; var q = under.OrderByDescending(x => Vector3.Dot(x, d) - x.y * 2f).First(); q.y = Mathf.Min(q.y, model.transform.position.y + 0.004f); found.Add(new FootSteps.Sole { bone = b, local = b.InverseTransformPoint(q), side = bone.StartsWith("Left") ? 0 : 1 }); }
                }
            }
            Object.DestroyImmediate(mesh); Debug.Log("[BoneClan] shoe sole points: " + found.Count); if (found.Count < 16) Debug.LogError("[BoneClan] soles not found"); return found.ToArray();
        }
        static Mesh Quad()
        {
            string p = Meshes + "/Quad.asset"; var m = Load<Mesh>(p); if (m) return m; m = new Mesh { name = "Quad", vertices = new[] { new Vector3(-.5f, -.5f), new Vector3(.5f, -.5f), new Vector3(-.5f, .5f), new Vector3(.5f, .5f) }, uv = new[] { Vector2.zero, Vector2.right, Vector2.up, Vector2.one }, colors = new[] { Color.white, Color.white, Color.white, Color.white }, triangles = new[] { 0, 2, 1, 1, 2, 3 } }; m.RecalculateNormals(); m.RecalculateBounds(); AssetDatabase.CreateAsset(m, p); return Load<Mesh>(p);
        }
        static Transform Flat(string n, Transform parent, string mat) { var t = new GameObject(n).transform; t.SetParent(parent, false); t.localRotation = Quaternion.Euler(90, 0, 0); t.gameObject.AddComponent<MeshFilter>().sharedMesh = Quad(); var r = t.gameObject.AddComponent<MeshRenderer>(); r.sharedMaterial = Load<Material>(Mats + "/" + mat + ".mat"); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; t.gameObject.SetActive(false); return t; }

        static void Common(Enemy e, GameObject g, GameObject model, Animator an, string data, float radius, float height, int agentType)
        {
            e.data = DataAsset<EnemyData>(data); e.animator = an; e.model = model.transform; e.renderers = model.GetComponentsInChildren<Renderer>(true); e.colliders = g.GetComponentsInChildren<Collider>(); var a = g.GetComponent<NavMeshAgent>(); e.agent = a; a.agentTypeID = agentType; a.radius = radius; a.height = height; a.speed = e.data.speed; a.acceleration = e.data.kind == EnemyKind.Creature ? 32f : e.data.kind == EnemyKind.Robot ? 7f : 16f; a.angularSpeed = 0f; a.stoppingDistance = 0.1f; a.autoBraking = e.data.kind != EnemyKind.Creature; a.obstacleAvoidanceType = ObstacleAvoidanceType.LowQualityObstacleAvoidance; a.updateRotation = false;
        }
        static void SoldierPrefab()
        {
            var g = new GameObject("Enemy_Soldier"); var an = Rigged(g, "Enemy_Brown", "Soldier", out var model); var c = g.AddComponent<CapsuleCollider>(); c.radius = 0.36f; c.height = 1.72f; c.center = Vector3.up * 0.88f; g.AddComponent<NavMeshAgent>(); var e = g.AddComponent<EnemySoldier>(); Common(e, g, model, an, "EnemyData_Soldier", 0.42f, 1.8f, 0);
            var w = Deep(model.transform, "Weapon_Enemy_Old"); e.muzzle = AimPoint(w, "Weapon_Enemy_Old_Muzzle", "Muzzle"); e.magazine = Deep(model.transform, "Weapon_Enemy_Old_Magazine").gameObject; e.magazinePrefab = Prefab("Debris_Magazine_Enemy"); var p = g.AddComponent<SoldierPose>(); p.animator = an; p.barrel = e.muzzle; e.pose = p; LayerAll(g, LayerMask.NameToLayer("Enemy")); SavePrefab(g, g.name);
        }

        /// World-space bounds of the vertices that belong mainly to one bone, in the bind pose.
        static Bounds Part(SkinnedMeshRenderer s, string bone)
        {
            int b = System.Array.FindIndex(s.bones, x => x.name == bone); var m = s.sharedMesh; var v = m.vertices; var w = m.boneWeights; bool any = false; Bounds r = default; var bind = m.bindposes[b]; var M = s.bones[b].localToWorldMatrix * bind; for (int i = 0; i < v.Length; i++) if (w[i].boneIndex0 == b) { var p = M.MultiplyPoint3x4(v[i]); if (!any) { r = new Bounds(p, Vector3.zero); any = true; } else r.Encapsulate(p); } if (!any) Debug.LogWarning("[BoneClan] no vertices on " + bone); return r;
        }
        static void RobotPrefab()
        {
            foreach (var n in new[] { "Robot" }) { var mi = (ModelImporter)AssetImporter.GetAtPath(Models + "/" + n + ".fbx"); if (!mi.isReadable) { mi.isReadable = true; mi.SaveAndReimport(); } }
            var g = new GameObject("Enemy_Robot"); var an = Rigged(g, "Robot", "Robot", out var model); var T = model.transform; var smr = model.GetComponentInChildren<SkinnedMeshRenderer>(); // on this model turret_base carries the whole turret and turret_head only carries the gun barrel
            var barrel = Deep(T, "turret_head"); var turret = Deep(T, "turret_base"); var bb = Part(smr, "turret_head"); var tb = Part(smr, "turret_base");
            void Box(Transform on, Vector3 c, Vector3 s) { var q = new GameObject("Hitbox"); q.transform.SetParent(on, false); q.transform.SetPositionAndRotation(c, Quaternion.identity); var bc = q.AddComponent<BoxCollider>(); bc.size = s; }
            Box(g.transform, new Vector3(0, 0.95f, 0f), new Vector3(0.95f, 0.75f, 1.75f)); Box(g.transform, new Vector3(0, 0.35f, 0f), new Vector3(1.35f, 0.7f, 1.6f)); Box(g.transform, new Vector3(0, 1.55f, 0.1f), new Vector3(0.7f, 0.5f, 0.8f));
            g.AddComponent<NavMeshAgent>(); var e = g.AddComponent<EnemyRobot>(); Common(e, g, model, an, "EnemyData_Robot", 0.95f, 2f, RobotAgent); e.turret = turret; e.barrel = barrel; e.turretForward = turret.InverseTransformDirection(Vector3.forward); e.barrelForward = barrel.InverseTransformDirection(Vector3.forward);
            var mz = Empty("Muzzle", barrel, new Vector3(bb.center.x, bb.center.y, bb.max.z)); mz.rotation = Quaternion.identity; e.muzzle = mz; e.bolt = Prefab("RobotBolt").GetComponent<RobotBolt>(); var ey = Empty("Eye", turret, new Vector3(-0.004f, 1.725f, 0.25f)); e.eye = ey;   // the middle of the red lens on the model (the sensor_eye bone sits beside it)
           
            var q2 = new GameObject("Eye glow"); q2.transform.SetParent(ey, false); q2.AddComponent<MeshFilter>().sharedMesh = Quad(); var er = q2.AddComponent<MeshRenderer>(); er.sharedMaterial = Load<Material>(Mats + "/Fx_Eye.mat"); er.shadowCastingMode = ShadowCastingMode.Off; q2.AddComponent<FaceCamera>().toward = 0.10f; e.eyeGlow = er;
            var hl = Empty("Headlight", Deep(T, "body"), new Vector3(0f, 1.12f, 0.95f)).gameObject.AddComponent<Light>(); hl.type = LightType.Spot; hl.range = 13f; hl.spotAngle = 34f; hl.innerSpotAngle = 12f; hl.intensity = 26f; hl.color = new Color(1f, 0.86f, 0.68f); hl.shadows = LightShadows.None; hl.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = RL_World | RL_Characters; e.headlight = hl;

            e.colliders = g.GetComponentsInChildren<Collider>(); LayerAll(g, LayerMask.NameToLayer("Enemy")); SavePrefab(g, g.name);
        }
        static void CreaturePrefab()
        {
            var g = new GameObject("Enemy_Creature"); var an = Rigged(g, "Creature", "Creature", out var model); model.transform.localPosition = Vector3.up * 0.1f; var c = g.AddComponent<CapsuleCollider>(); c.direction = 2; c.radius = 0.40f; c.height = 1.75f; c.center = new Vector3(0, 0.62f, 0.05f); g.AddComponent<NavMeshAgent>(); var e = g.AddComponent<EnemyCreature>(); Common(e, g, model, an, "EnemyData_Creature", 0.42f, 1.2f, 0); LayerAll(g, LayerMask.NameToLayer("Enemy")); SavePrefab(g, g.name);
        }
    }
}
