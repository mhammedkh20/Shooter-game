using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace BoneClan
{
    /// Every visual effect of the game. One particle system per kind, emitted by hand: light, clean, no allocations.
    public class Fx : MonoBehaviour
    {
        static Fx i;
        public Material spark, fire, smoke0, smoke1, star, soft, shock, tracer, holeWood, holeMetal, holeStone, scorch, foot, casing, chip, splinter;
        public Mesh casingMesh, chipMesh, splinterMesh, quad;
        public int maxDecals = 60;

        ParticleSystem pSpark, pFire, pDust, pSmoke, pStar, pGlow, pShock, pCasing, pChip, pSplinter, pBlood, pFoot;
        struct Line { public LineRenderer r; public float t, life, alpha; } Line[] lines; int nextLine;
        struct Flash { public Light l; public float t, life, peak; } Flash[] flashes; int nextFlash;
        class Decal { public Transform t, owner; public MeshRenderer r; public float born, life, alpha; public bool on; } Decal[] decals; int nextDecal;
        struct Loose { public GameObject g; public float end; } readonly List<Loose> loose = new List<Loose>(64);
        static MaterialPropertyBlock block; static readonly int ColorId = Shader.PropertyToID("_Color");

        void Awake()
        {
            i = this; block = new MaterialPropertyBlock();
            pSpark = Make("Sparks", spark, 300, 1.4f, ParticleSystemRenderMode.Stretch); var sr = pSpark.GetComponent<ParticleSystemRenderer>(); sr.velocityScale = 0.035f; sr.lengthScale = 1.6f; Shrink(pSpark);
            pDust = Make("Dust", smoke0, 260, 0.05f, ParticleSystemRenderMode.Billboard); Grow(pDust, 0.55f, 1f, 0f); Drag(pDust, 2.6f);
            pSmoke = Make("Smoke", smoke1, 160, -0.03f, ParticleSystemRenderMode.Billboard); Grow(pSmoke, 0.45f, 1f, 0f); Drag(pSmoke, 1.9f);
            pBlood = Make("Puffs", smoke0, 160, 0.35f, ParticleSystemRenderMode.Billboard); Grow(pBlood, 0.4f, 1f, 0f); Drag(pBlood, 3.5f);
            pFire = Make("Fire", fire, 60, -0.12f, ParticleSystemRenderMode.Billboard); Shrink(pFire); Drag(pFire, 3f);
            pStar = Make("Muzzle", star, 60, 0f, ParticleSystemRenderMode.Billboard); pGlow = Make("Glow", soft, 80, 0f, ParticleSystemRenderMode.Billboard); Shrink(pGlow);
            pShock = Make("Ground ring", shock, 12, 0f, ParticleSystemRenderMode.HorizontalBillboard); Grow(pShock, 0.12f, 1f, 0f); pFoot = Make("Footprints", foot, 120, 0f, ParticleSystemRenderMode.HorizontalBillboard); Grow(pFoot, 1f, 1f, 0f);
            pCasing = MakeMesh("Casings", casing, casingMesh, 120, 1.9f, 0.32f); pChip = MakeMesh("Chips", chip, chipMesh, 200, 1.7f, 0.25f); pSplinter = MakeMesh("Splinters", splinter, splinterMesh, 200, 1.5f, 0.2f);

            lines = new Line[28];
            for (int k = 0; k < lines.Length; k++)
            {
                var r = new GameObject("Tracer").AddComponent<LineRenderer>(); r.transform.SetParent(transform); r.sharedMaterial = tracer; r.positionCount = 2; r.useWorldSpace = true; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.textureMode = LineTextureMode.Stretch; r.enabled = false; lines[k].r = r;
            }
            flashes = new Flash[8];
            for (int k = 0; k < flashes.Length; k++)
            {
                var l = new GameObject("Flash light").AddComponent<Light>(); l.transform.SetParent(transform); l.type = LightType.Point; l.shadows = LightShadows.None; l.enabled = false; l.gameObject.AddComponent<UniversalAdditionalLightData>().renderingLayers = 3u; flashes[k].l = l;
            }
            decals = new Decal[maxDecals];
            for (int k = 0; k < maxDecals; k++)
            {
                var g = new GameObject("Decal"); g.transform.SetParent(transform); g.AddComponent<MeshFilter>().sharedMesh = quad; var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.enabled = false; decals[k] = new Decal { t = g.transform, r = r };
            }
        }
        void OnDestroy() { if (i == this) i = null; }

        // ------------------------------------------------------------ building blocks
        ParticleSystem Make(string n, Material m, int max, float gravity, ParticleSystemRenderMode mode)
        {
            var g = new GameObject(n); g.transform.SetParent(transform); g.SetActive(false); var p = g.AddComponent<ParticleSystem>(); var a = p.main; a.simulationSpace = ParticleSystemSimulationSpace.World; a.maxParticles = max; a.gravityModifier = gravity; a.playOnAwake = true; a.loop = true; a.startSpeed = 0f; a.scalingMode = ParticleSystemScalingMode.Local;
            var e = p.emission; e.enabled = false; var s = p.shape; s.enabled = false; var r = g.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = m; r.renderMode = mode; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.maxParticleSize = 3f; g.SetActive(true); return p;
        }
        ParticleSystem MakeMesh(string n, Material m, Mesh mesh, int max, float gravity, float bounce)
        {
            var p = Make(n, m, max, gravity, ParticleSystemRenderMode.Mesh); var r = p.GetComponent<ParticleSystemRenderer>(); r.mesh = mesh; r.alignment = ParticleSystemRenderSpace.World; r.receiveShadows = true;
            var a = p.main; a.startRotation3D = true; var c = p.collision; c.enabled = true; c.type = ParticleSystemCollisionType.Planes; var floor = new GameObject(n + " floor").transform; floor.SetParent(transform); floor.position = Vector3.up * 0.012f; c.AddPlane(floor); c.bounce = bounce; c.dampen = 0.35f; c.radiusScale = 0.1f; c.lifetimeLoss = 0f;
            var ro = p.rotationOverLifetime; ro.enabled = true; ro.separateAxes = true; ro.x = ro.y = ro.z = new ParticleSystem.MinMaxCurve(5f, AnimationCurve.EaseInOut(0, 1, 0.35f, 0)); var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, 1), new Keyframe(0.9f, 1), new Keyframe(1, 0))); return p;
        }
        static void Grow(ParticleSystem p, float from, float a0, float a1)
        {
            var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0, from, 0, 2.2f), new Keyframe(1, 1))); var c = p.colorOverLifetime; c.enabled = true;
            var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(a0, 0), new GradientAlphaKey(a0 * 0.75f, 0.35f), new GradientAlphaKey(a1, 1) }); c.color = g;
        }
        static void Shrink(ParticleSystem p) { var z = p.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1f, AnimationCurve.EaseInOut(0, 1, 1, 0)); }
        static void Drag(ParticleSystem p, float d) { var l = p.limitVelocityOverLifetime; l.enabled = true; l.dampen = 0f; l.drag = d; l.multiplyDragByParticleSize = false; l.multiplyDragByParticleVelocity = false; l.limit = 100f; }

        static void Emit(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c, float rot = -999f)
        {
            var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c }; e.rotation = rot < -900f ? Random.Range(0f, 360f) : rot; p.Emit(e, 1);
        }
        static void EmitMesh(ParticleSystem p, Vector3 at, Vector3 v, float size, float life, Color c) { var e = new ParticleSystem.EmitParams { position = at, velocity = v, startSize = size, startLifetime = life, startColor = c, rotation3D = Random.insideUnitSphere * 180f }; p.Emit(e, 1); }
        static Vector3 Cone(Vector3 n, float spread, float a, float b) => (n + Random.insideUnitSphere * spread).normalized * Random.Range(a, b);

        // ------------------------------------------------------------ shooting
        public static void Tracer(Vector3 a, Vector3 b, float width, float alpha, float life, bool enemy = false)
        {
            if (!i) return; float len = Vector3.Distance(a, b); if (len < 0.8f) return;
            ref var l = ref i.lines[i.nextLine]; i.nextLine = (i.nextLine + 1) % i.lines.Length;
            Vector3 d = (b - a) / len; float from = Random.Range(0.25f, Mathf.Min(2.2f, len * 0.35f)); l.r.SetPosition(0, a + d * from); l.r.SetPosition(1, b); l.r.widthMultiplier = width; l.t = 0f; l.life = life; l.alpha = alpha; l.r.enabled = true; i.Tint(ref l, enemy);
        }
        void Tint(ref Line l, bool enemy) { var c = enemy ? new Color(1f, 0.72f, 0.46f) : new Color(1f, 0.86f, 0.62f); c.a = l.alpha * (1f - l.t / l.life); l.r.startColor = new Color(c.r, c.g, c.b, c.a * 0.25f); l.r.endColor = c; }

        public static void Muzzle(Transform m, float time, float range, float intensity)
        {
            if (!i) return; Emit(i.pStar, m.position + m.forward * 0.07f, Vector3.zero, Random.Range(0.30f, 0.40f), time, new Color(1f, 0.83f, 0.52f, 0.95f)); Emit(i.pSmoke, m.position + m.forward * 0.12f, m.forward * 0.9f + Vector3.up * 0.25f, 0.22f, 0.45f, new Color(0.75f, 0.77f, 0.8f, 0.10f)); Light(m.position + m.forward * 0.15f, range, intensity, time * 1.3f, new Color(1f, 0.66f, 0.34f));
        }
        public static void Light(Vector3 p, float range, float intensity, float life, Color c)
        { if (!i) return; ref var f = ref i.flashes[i.nextFlash]; i.nextFlash = (i.nextFlash + 1) % i.flashes.Length; f.l.transform.position = p; f.l.range = range; f.l.color = c; f.l.intensity = f.peak = intensity; f.t = 0f; f.life = life; f.l.enabled = true; }
        public static void Casing(Vector3 p, Vector3 right) { if (i) EmitMesh(i.pCasing, p, right * Random.Range(1.4f, 2.1f) + Vector3.up * Random.Range(1.6f, 2.3f) + Random.insideUnitSphere * 0.3f, 1f, 6f, Color.white); }
        /// Small glowing dot that travels with a robot bolt: soft, never a laser.
        public static void Glow(Vector3 p, float size, float life, Color c) { if (i) Emit(i.pGlow, p, Vector3.zero, size, life, c); }

        // ------------------------------------------------------------ impacts
        public static void Impact(Surface s, Vector3 p, Vector3 n, Transform on, bool ground)
        {
            if (!i) return; Vector3 q = p + n * 0.13f;                         // puffs start just outside the surface, not inside it
            switch (s)
            {
                case Surface.Wood: for (int k = 0; k < 6; k++) EmitMesh(i.pSplinter, q, Cone(n, 0.8f, 1.2f, 3.2f), Random.Range(0.8f, 1.5f), Random.Range(1.2f, 2.2f), Color.white); Emit(i.pDust, q, n * 0.8f, 0.5f, 0.55f, new Color(0.80f, 0.64f, 0.46f, 0.55f)); Hole(i.holeWood, p, n, on, 0.13f); break;
                case Surface.Metal: for (int k = 0; k < 6; k++) Emit(i.pSpark, p + n * 0.03f, Cone(n, 0.8f, 2f, 5f), Random.Range(0.035f, 0.055f), Random.Range(0.14f, 0.30f), new Color(1f, 0.80f, 0.48f, 1f), 0); Emit(i.pGlow, q, Vector3.zero, 0.34f, 0.06f, new Color(1f, 0.78f, 0.5f, 0.55f)); Hole(i.holeMetal, p, n, on, 0.085f); break;
                case Surface.Sand: for (int k = 0; k < 3; k++) Emit(i.pDust, q, Cone(n, 0.5f, 0.5f, 1.6f), Random.Range(0.34f, 0.6f), Random.Range(0.45f, 0.8f), new Color(1f, 0.86f, 0.63f, 0.75f)); break;
                case Surface.Soldier: case Surface.Player: Blood(p, n, new Color(0.50f, 0.045f, 0.04f, 0.85f)); break;
                case Surface.Creature: Blood(p, n, new Color(0.04f, 0.36f, 0.44f, 0.85f)); break;
                case Surface.Robot: for (int k = 0; k < 7; k++) Emit(i.pSpark, p + n * 0.03f, Cone(n, 0.9f, 2f, 5.5f), Random.Range(0.035f, 0.06f), Random.Range(0.14f, 0.32f), new Color(1f, 0.74f, 0.40f, 1f), 0); Emit(i.pGlow, q, Vector3.zero, 0.36f, 0.06f, new Color(1f, 0.72f, 0.4f, 0.55f)); break;
                default: for (int k = 0; k < 4; k++) EmitMesh(i.pChip, q, Cone(n, 0.8f, 1f, 3f), Random.Range(0.8f, 1.5f), Random.Range(1.2f, 2.2f), Color.white); for (int k = 0; k < 2; k++) Emit(i.pDust, q, Cone(n, 0.4f, 0.5f, 1.2f), Random.Range(0.4f, 0.6f), Random.Range(0.5f, 0.75f), new Color(0.82f, 0.85f, 0.90f, 0.48f)); Emit(i.pSpark, p + n * 0.03f, Cone(n, 0.7f, 2f, 4f), 0.045f, 0.16f, new Color(1f, 0.85f, 0.6f, 0.7f), 0); Hole(i.holeStone, p, n, on, 0.14f); break;
            }
        }
        static void Blood(Vector3 p, Vector3 n, Color c) { for (int k = 0; k < 3; k++) Emit(i.pBlood, p + n * 0.12f, Cone(n, 0.7f, 0.5f, 1.9f), Random.Range(0.22f, 0.42f), Random.Range(0.28f, 0.48f), c); }

        // ------------------------------------------------------------ decals (never more than 60)
        static void Hole(Material m, Vector3 p, Vector3 n, Transform on, float size) => Place(m, p + n * 0.006f, n, on, size * Random.Range(0.85f, 1.15f), 25f, 1f);
        static void Place(Material m, Vector3 p, Vector3 n, Transform on, float size, float life, float alpha)
        {
            var d = i.decals[i.nextDecal]; i.nextDecal = (i.nextDecal + 1) % i.decals.Length; if (!d.t) return;
            d.t.SetParent(i.transform, false); d.t.SetPositionAndRotation(p, Quaternion.LookRotation(-n, Random.onUnitSphere)); d.t.localScale = Vector3.one * size; if (on && on.gameObject.layer == Layers.PropDynamic) d.t.SetParent(on, true);
            d.r.sharedMaterial = m; d.r.SetPropertyBlock(null); d.r.enabled = true; d.born = Time.time; d.life = life; d.alpha = alpha; d.on = true; d.owner = on;
        }
        /// Before a prop disappears, its bullet holes go back to the pool.
        public static void ReleaseDecals(Transform root) { if (!i) return; foreach (var d in i.decals) if (d.on && d.t && d.owner && d.owner.IsChildOf(root)) { d.t.SetParent(i.transform, false); d.r.enabled = false; d.on = false; } }

        // ------------------------------------------------------------ bigger things
        public static void Explosion(Vector3 p, float s)
        {
            if (!i) return; Vector3 f = new Vector3(p.x, 0.03f, p.z);
            Emit(i.pGlow, p + Vector3.up * 0.35f, Vector3.zero, 3.2f * s, 0.09f, new Color(1f, 0.80f, 0.52f, 1f));
            for (int k = 0; k < 9; k++) Emit(i.pFire, p + Random.insideUnitSphere * 0.38f * s + Vector3.up * 0.35f, Cone(Vector3.up * 0.8f, 0.9f, 0.8f, 2.6f) * s, Random.Range(1.0f, 1.7f) * s, Random.Range(0.20f, 0.38f), new Color(1f, Random.Range(0.72f, 1f), 1f, 0.75f));
            Emit(i.pShock, f, Vector3.zero, 6.5f * s, 0.34f, new Color(1f, 0.88f, 0.7f, 0.20f), 0);
            for (int k = 0; k < 12; k++) Emit(i.pSpark, p + Vector3.up * 0.15f, Cone(Vector3.up, 1f, 3f, 8f) * s, Random.Range(0.03f, 0.05f), Random.Range(0.25f, 0.6f), new Color(1f, 0.72f, 0.38f, 0.9f), 0);
            for (int k = 0; k < 9; k++) Emit(i.pSmoke, p + Random.insideUnitSphere * 0.5f * s + Vector3.up * 0.3f, Cone(Vector3.up * 0.7f, 0.9f, 0.4f, 1.7f) * s, Random.Range(1.3f, 2.1f) * s, Random.Range(1.1f, 1.7f), new Color(0.66f, 0.68f, 0.72f, 0.40f));
            for (int k = 0; k < 10; k++) { var o = Random.insideUnitCircle.normalized; Emit(i.pDust, f + new Vector3(o.x, 0.12f, o.y) * 0.5f, new Vector3(o.x, 0.12f, o.y) * Random.Range(2f, 4f) * s, 0.9f * s, Random.Range(0.6f, 1f), new Color(0.66f, 0.66f, 0.68f, 0.26f)); }
            for (int k = 0; k < 7; k++) EmitMesh(i.pChip, p, Cone(Vector3.up, 0.9f, 2.5f, 5.5f), Random.Range(0.7f, 1.6f), 2.4f, Color.white);
            Light(p + Vector3.up * 0.8f, 9f * s, 34f * s, 0.20f, new Color(1f, 0.68f, 0.36f)); Place(i.scorch, f, Vector3.up, null, 2.6f * s, 28f, 0.9f);
        }
        public static void WoodBurst(Vector3 p)
        { if (!i) return; for (int k = 0; k < 16; k++) EmitMesh(i.pSplinter, p + Random.insideUnitSphere * 0.5f, Cone(Vector3.up * 0.4f, 1f, 1.5f, 4.5f), Random.Range(0.8f, 1.7f), 2.4f, Color.white); for (int k = 0; k < 7; k++) Emit(i.pDust, p + Random.insideUnitSphere * 0.5f, Random.insideUnitSphere, Random.Range(0.7f, 1.2f), Random.Range(0.6f, 1.1f), new Color(0.72f, 0.60f, 0.46f, 0.24f)); }
        public static void RobotSparks(Vector3 p, int n) { if (!i) return; for (int k = 0; k < n; k++) Emit(i.pSpark, p, Cone(Vector3.up, 1f, 2f, 6f), Random.Range(0.03f, 0.055f), Random.Range(0.2f, 0.5f), new Color(1f, 0.76f, 0.42f, 0.95f), 0); Emit(i.pSmoke, p, Vector3.up * 0.7f, 0.9f, 1.4f, new Color(0.35f, 0.36f, 0.4f, 0.28f)); }
        /// at = the place where the shoe touches the floor
        public static void Step(Vector3 at, Quaternion rot, bool run)
        {
            if (!i) return; at.y += 0.018f; Emit(i.pFoot, at, Vector3.zero, 0.34f, 7f, new Color(1, 1, 1, 0.42f), rot.eulerAngles.y);
            if (run) for (int k = 0; k < 2; k++) Emit(i.pDust, at + Vector3.up * 0.06f, Random.insideUnitSphere * 0.35f + Vector3.up * 0.3f - rot * Vector3.forward * 0.6f, Random.Range(0.35f, 0.55f), Random.Range(0.5f, 0.8f), new Color(0.66f, 0.69f, 0.75f, 0.17f));
        }
        public static void GateGlow(Vector3 p) { if (i) Emit(i.pGlow, p, Vector3.zero, 3.4f, 1.0f, new Color(1f, 0.45f, 0.14f, 0.10f)); }
        public static void Dust(Vector3 p, float size, float a) { if (i) Emit(i.pDust, p, Vector3.up * 0.4f, size, 0.9f, new Color(0.7f, 0.72f, 0.76f, a)); }

        /// Pooled physics debris: magazines, pins, levers.
        public static void Debris(GameObject prefab, Vector3 p, Quaternion r, Vector3 v, float spin, float life)
        { if (!i || !prefab) return; var g = Pool.Get(prefab, p, r); var b = g.GetComponent<Rigidbody>(); if (b) { b.position = p; b.rotation = r; b.linearVelocity = v; b.angularVelocity = Random.insideUnitSphere * spin; } i.loose.Add(new Loose { g = g, end = Time.time + life }); }

        void Update()
        {
            float dt = Time.deltaTime, now = Time.time;
            for (int k = 0; k < lines.Length; k++) { ref var l = ref lines[k]; if (!l.r.enabled) continue; l.t += dt; if (l.t >= l.life) l.r.enabled = false; else Tint(ref l, false); }
            for (int k = 0; k < flashes.Length; k++) { ref var f = ref flashes[k]; if (!f.l.enabled) continue; f.t += dt; if (f.t >= f.life) f.l.enabled = false; else { float a = 1f - f.t / f.life; f.l.intensity = f.peak * a * a; } }
            for (int k = 0; k < decals.Length; k++)
            {
                var d = decals[k]; if (!d.on || !d.t) continue; float left01 = (d.born + d.life - now) / 3f;
                if (left01 <= 0f) { d.r.enabled = false; d.on = false; d.t.SetParent(transform, false); } else if (left01 < 1f) { block.SetColor(ColorId, new Color(1, 1, 1, left01 * d.alpha)); d.r.SetPropertyBlock(block); }
            }
            for (int k = loose.Count - 1; k >= 0; k--)
            {
                float t = loose[k].end - now; var g = loose[k].g;
                if (t <= 0f) { g.transform.localScale = Vector3.one; Pool.Release(g); loose[k] = loose[loose.Count - 1]; loose.RemoveAt(loose.Count - 1); } else if (t < 0.4f) g.transform.localScale = Vector3.one * (t / 0.4f);
            }
        }
        public static int LiveDecals { get { int n = 0; if (i) foreach (var d in i.decals) if (d.on) n++; return n; } }
    }
}
