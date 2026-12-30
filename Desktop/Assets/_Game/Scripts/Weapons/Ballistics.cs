using UnityEngine;

namespace BoneClan
{
    /// What happens when any bullet, bolt or blast meets the world.
    public static class Ballistics
    {
        static readonly RaycastHit[] hits = new RaycastHit[24];

        /// Nearest hit along a ray, ignoring one collider root.
        public static bool Cast(Vector3 from, Vector3 dir, float range, int mask, Transform ignore, out RaycastHit best)
        {
            best = default; float d = float.MaxValue; int n = Physics.RaycastNonAlloc(from, dir, hits, range, mask, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) if (hits[i].distance < d && !(ignore && hits[i].collider.transform.IsChildOf(ignore))) { d = hits[i].distance; best = hits[i]; }
            return d < float.MaxValue;
        }

        /// Effect, sound, hole, push and damage on a prop or on the ground.
        public static void HitWorld(Collider c, in DamageInfo d)
        {
            var s = SurfaceType.Of(c); bool ground = c.gameObject.layer == Layers.Ground;
            Fx.Impact(s, d.point, d.normal, c.transform, ground);
            AudioManager.Impact(s, d.point);
            var target = c.GetComponentInParent<IDamageable>(); if (target != null) target.TakeDamage(d);
        }
    }
}
