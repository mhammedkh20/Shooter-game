using UnityEngine;

namespace BoneClan
{
    /// Slow heavy bolt, small and soft. Can be dodged; any prop stops it.
    public class RobotBolt : MonoBehaviour
    {
        Vector3 velocity, origin; float life, damage, impulse; const float Radius = 0.09f;
        public void Launch(Enemy from, Vector3 dir, EnemyData d) { velocity = dir * d.boltSpeed; origin = from.transform.position; damage = d.damage; impulse = d.propImpulse; life = 2.6f; }
        void Update()
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; life -= dt; if (life <= 0f) { Pool.Release(gameObject); return; } Vector3 step = velocity * dt; float m = step.magnitude;
            if (Physics.SphereCast(transform.position, Radius, step / m, out var hit, m, Layers.EnemyShot, QueryTriggerInteraction.Ignore))
            {
                var d = new DamageInfo { amount = damage, impulse = impulse, point = hit.point, normal = hit.normal, direction = velocity.normalized, origin = origin, kind = DamageKind.Bolt };
                var me = hit.collider.GetComponentInParent<PlayerHealth>(); if (me) me.TakeDamage(d); else Ballistics.HitWorld(hit.collider, d); Fx.Glow(hit.point, 0.45f, 0.10f, new Color(1f, 0.62f, 0.35f, 0.5f)); Pool.Release(gameObject); return;
            }
            transform.position += step;
        }
    }
}
