using System.Collections.Generic;
using UnityEngine;

namespace BoneClan
{
    /// Small, clean blast: damage with falloff, less behind solid cover, pushes barrels and planks, breaks wood.
    public static class Explosion
    {
        static readonly Collider[] found = new Collider[96]; static readonly HashSet<Object> done = new HashSet<Object>();

        public static void Detonate(Vector3 at, GrenadeData d, float scale = 1f, bool hurts = true)
        {
            Fx.Explosion(at, scale); AudioManager.Play("Explosion", at, scale); AudioManager.Duck();
            var pc = PlayerController.I; if (pc) CameraRig.Shake(0.95f * scale * Mathf.Clamp01(1f - Vector3.Distance(pc.transform.position, at) / 22f));
            if (!hurts) return;
            done.Clear(); int n = Physics.OverlapSphereNonAlloc(at, d.radius, found, ~0, QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var c = found[i]; var enemy = c.GetComponentInParent<Enemy>();
                if (enemy)
                {
                    if (!enemy.Alive || !done.Add(enemy)) continue;
                    Vector3 p = enemy.Chest; float dist = Flat(p - at); var info = Info(d, at, p, dist);
                    info.amount = d.DamageAt(dist) * (Blocked(at, p) ? d.behindCover : 1f); info.impulse = d.enemyKnockback * (1f - dist / d.radius); if (info.amount > 0.5f) enemy.TakeDamage(info); continue;
                }
                var me = c.GetComponentInParent<PlayerHealth>();
                if (me)
                {
                    if (!done.Add(me)) continue;
                    Vector3 p = me.transform.position + Vector3.up; float dist = Flat(p - at); var info = Info(d, at, p, dist); info.amount = d.DamageAt(dist) * d.selfDamage * (Blocked(at, p) ? d.behindCover : 1f); if (info.amount > 0.5f) me.TakeDamage(info); continue;
                }
                var wood = c.GetComponentInParent<WoodBarrier>(); if (wood) { if (done.Add(wood)) { Vector3 p = c.ClosestPoint(at); if (Flat(p - at) <= d.breakWoodRadius) wood.Break(at, 5.5f); } continue; }
                var rb = c.attachedRigidbody; if (rb && !rb.isKinematic && done.Add(rb)) { Vector3 v = rb.worldCenterOfMass - at; float dist = v.magnitude; v.y = Mathf.Max(v.y, 0f) + 0.55f * dist; rb.WakeUp(); rb.AddForceAtPosition(v.normalized * (Mathf.Min(rb.mass, 16f) / 16f * d.barrelImpulse * Mathf.Clamp01(1.1f - dist / d.radius)), rb.worldCenterOfMass + Vector3.up * 0.12f, ForceMode.Impulse); }
            }
        }

        static DamageInfo Info(GrenadeData d, Vector3 at, Vector3 p, float dist) => new DamageInfo { kind = DamageKind.Explosion, fromPlayer = true, point = p, origin = at, direction = (p - at).normalized, normal = Vector3.up };
        static float Flat(Vector3 v) { v.y = 0f; return v.magnitude; }
        static bool Blocked(Vector3 a, Vector3 b) { a.y = 0.45f; b.y = Mathf.Min(b.y, 0.9f); Vector3 d = b - a; return Physics.Raycast(a, d.normalized, d.magnitude, Layers.Props, QueryTriggerInteraction.Ignore); }
    }
}
