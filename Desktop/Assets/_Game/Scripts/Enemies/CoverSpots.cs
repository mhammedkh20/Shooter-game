using System.Collections.Generic;
using UnityEngine;

namespace BoneClan
{
    /// Finds places behind props, on the side away from the player. One soldier per place.
    public static class CoverSpots
    {
        static readonly Dictionary<Enemy, CoverProp> taken = new Dictionary<Enemy, CoverProp>();
        public static void Clear() => taken.Clear();
        public static void Leave(Enemy e) => taken.Remove(e);

        public static bool Find(Enemy who, Vector3 threat, float minRange, float maxRange, System.Func<Vector3, Vector3> onMesh, out Vector3 spot, CoverProp not = null)
        {
            spot = default; float best = float.MaxValue; CoverProp chosen = null; Vector3 me = who.transform.position;
            foreach (var c in CoverProp.All)
            {
                if (!c.protects || c == not || taken.ContainsValue(c) && !(taken.TryGetValue(who, out var mine) && mine == c)) continue;
                var b = c.Bounds; Vector3 away = b.center - threat; away.y = 0f; float d = away.magnitude; if (d < minRange || d > maxRange) continue; away /= d;
                Vector3 p = b.center + away * (Mathf.Min(b.extents.x, b.extents.z) + Mathf.Abs(Vector3.Dot(away, Vector3.right)) * Mathf.Max(0f, b.extents.x - b.extents.z) + 0.75f); p.y = 0f; p = onMesh(p); if (float.IsNaN(p.x)) continue;
                float score = Vector3.Distance(me, p) + Mathf.Abs(d - 8f) * 0.7f + Random.value * 3f; if (score < best) { best = score; spot = p; chosen = c; }
            }
            if (!chosen) return false; taken[who] = chosen; return true;
        }
        public static CoverProp Of(Enemy e) => taken.TryGetValue(e, out var c) ? c : null;
    }
}
