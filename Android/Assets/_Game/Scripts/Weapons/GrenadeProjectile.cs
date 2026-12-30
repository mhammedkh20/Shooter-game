using UnityEngine;

namespace BoneClan
{
    /// Flies its own exact arc (same maths as the marker). Walls and enemies stop it; after the first touch it only settles.
    public class GrenadeProjectile : MonoBehaviour
    {
        public TrailRenderer trail;
        GrenadeData data; Vector3 velocity, target, spin; float fuse, tick; bool landed;
        public static Vector3 LastExplosion, LastTarget; public static int Count;

        public void Launch(GrenadeData d, Vector3 v, Vector3 to) { data = d; velocity = v; target = to; fuse = d.fuse; tick = 0.35f; landed = false; spin = Random.onUnitSphere * 520f; if (trail) trail.Clear(); }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime; fuse -= dt; tick -= dt;
            if (tick <= 0f) { tick = fuse < 0.6f ? 0.12f : 0.32f; AudioManager.Play("Tick", transform.position); }
            if (fuse <= 0f) { LastExplosion = transform.position; LastTarget = target; Count++; Explosion.Detonate(transform.position + Vector3.up * 0.15f, data); Pool.Release(gameObject); return; }
            if (landed && velocity.sqrMagnitude < 0.0004f) return;
            Vector3 g = Physics.gravity, step = velocity * dt + 0.5f * dt * dt * g; velocity += g * dt;
            if (Physics.SphereCast(transform.position, 0.045f, step.normalized, out var hit, step.magnitude, Layers.Props, QueryTriggerInteraction.Ignore))
            {
                transform.position = hit.point + hit.normal * 0.05f; velocity = Vector3.Reflect(velocity, hit.normal) * 0.28f; Bounce();
                var rb = hit.rigidbody; if (rb) rb.AddForceAtPosition(-hit.normal * 6f, hit.point, ForceMode.Impulse); return;
            }
            Vector3 p = transform.position + step;
            if (p.y <= 0.045f)
            {
                float over = (transform.position.y - 0.045f) / Mathf.Max(0.0001f, transform.position.y - p.y); p = Vector3.Lerp(transform.position, p, Mathf.Clamp01(over)); p.y = 0.045f;
                velocity = new Vector3(velocity.x * 0.03f, velocity.y < -0.8f ? -velocity.y * 0.22f : 0f, velocity.z * 0.03f); if (!landed || velocity.y > 0.5f) Bounce(); landed = true;
            }
            transform.position = p; transform.Rotate(spin * dt, Space.World); if (landed) spin *= 0.90f;
        }

        void Bounce() => AudioManager.Play("GrenadeBounce", transform.position);
    }
}
