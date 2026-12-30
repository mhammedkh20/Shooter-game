using UnityEngine;
using UnityEngine.AI;

namespace BoneClan
{
    /// Shakes, tips over and rolls when it is shot. Never explodes.
    [RequireComponent(typeof(Rigidbody))]
    public class BarrelProp : MonoBehaviour, IDamageable
    {
        public Rigidbody body; public NavMeshObstacle obstacle;
        [Tooltip("Enemy bullets push less, so they do not take my cover away")] public float enemyImpulseMax = 4f;
        float rollSound;

        void Awake() { body.sleepThreshold = 0.02f; }

        public void TakeDamage(in DamageInfo d)
        {
            float f = d.fromPlayer ? d.impulse : Mathf.Min(d.impulse, enemyImpulseMax); Vector3 dir = d.direction; dir.y = Mathf.Max(dir.y, -0.05f);
            body.WakeUp(); body.AddForceAtPosition(dir.normalized * f, d.point, ForceMode.Impulse);
        }

        void FixedUpdate()
        {
            if (body.IsSleeping()) return;
            if (transform.position.y < -3f) { body.position = Vector3.up; body.linearVelocity = Vector3.zero; }
            // lying on its side: rolling resistance, so it stops after 2-3 m
            Vector3 v = body.linearVelocity; v.y = 0f; float s = v.magnitude; if (s < 0.05f) return;
            body.AddForce(-v / s * Mathf.Min(1.75f, s / Time.fixedDeltaTime), ForceMode.Acceleration);
            rollSound -= s * Time.fixedDeltaTime; if (rollSound < 0f && s > 0.9f) { rollSound = 1.1f; AudioManager.Play("MetalPing", transform.position, 0.35f, 0.6f); }
        }
    }
}
