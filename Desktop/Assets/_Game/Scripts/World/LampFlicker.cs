using UnityEngine;

namespace BoneClan
{
    /// Very small brightness changes, so the lamp posts feel alive.
    public class LampFlicker : MonoBehaviour
    {
        public Light lamp; public float amount = 0.05f; float peak, seed; void Awake() { peak = lamp.intensity; seed = Random.value * 50f; }
        void Update() { float t = Time.time; float dip = Mathf.PerlinNoise(t * 0.35f, seed) > 0.80f ? Mathf.PerlinNoise(t * 14f, seed) * 0.30f : 0f; lamp.intensity = peak * (1f - amount * Mathf.PerlinNoise(t * 6f, seed) - dip); }
    }
}
