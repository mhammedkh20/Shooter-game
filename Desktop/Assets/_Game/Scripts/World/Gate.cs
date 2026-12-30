using UnityEngine;

namespace BoneClan
{
    /// One enemy gate: warning lamp, soft ground glow, and the place where a group appears outside.
    public class Gate : MonoBehaviour
    {
        public Light warning; public Renderer[] lenses; public Transform spawn; public Transform glow; float left, seed, opens = -1f; MaterialPropertyBlock block; static readonly int Em = Shader.PropertyToID("_EmissionColor");
        public bool Warning => left > 0f;
        void Awake() { block = new MaterialPropertyBlock(); seed = Random.value * 10f; }
        public void Warn(float seconds) { left = seconds + 1.2f; opens = seconds; AudioManager.Play("GateAlarm", transform.position); Fx.GateGlow(glow.position); }
        void Update()
        {
            if (opens > 0f) { opens -= Time.deltaTime; if (opens <= 0.25f) { opens = -1f; AudioManager.Play("Spawn", transform.position); } }
            left -= Time.deltaTime; float t = Time.time; bool on = left > 0f;
            float k = on ? 0.35f + 0.65f * Mathf.Abs(Mathf.Sin(t * 7f)) : 0.10f + 0.03f * Mathf.PerlinNoise(t * 9f, seed) - (Mathf.PerlinNoise(t * 1.7f, seed + 5f) > 0.74f ? 0.07f : 0f);        // idle: a tired lamp that flickers a little
            warning.intensity = k * 26f; block.SetColor(Em, new Color(1f, 0.36f, 0.08f) * (k * 7f)); foreach (var r in lenses) r.SetPropertyBlock(block, r.sharedMaterials.Length - 1);
        }
    }
}
