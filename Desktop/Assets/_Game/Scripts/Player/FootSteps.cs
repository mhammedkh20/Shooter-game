using UnityEngine;

namespace BoneClan
{
    /// Follows the soles of both shoes. The step is heard, and the footprint appears, at the moment the sole touches the floor.
    /// Also lifts the body when a shoe would sink into the floor, and holds a shoe in place while it stands on the floor (no skating).
    [DefaultExecutionOrder(170)]
    public class FootSteps : MonoBehaviour
    {
        [System.Serializable] public struct Sole { public Transform bone; public Vector3 local; public int side; }
        [Tooltip("Points under the shoes, measured from the model by the builder")] public Sole[] soles;
        [Tooltip("The shoe has to come up this high (m) before it can make a new step")] public float armHeight = 0.035f;
        [Tooltip("Closer than this to the floor (m) looks like touching")] public float touch = 0.008f;
        [Tooltip("Thigh, shin, foot: left, then right")] public Transform[] legs; [Tooltip("A standing shoe is held in place up to this far (m) from the animation")] public float hold = 0.36f;
        readonly Vector3[] shift = new Vector3[2], anchor = new Vector3[2]; readonly int[] point = { -1, -1 }, lowest = new int[2];
        PlayerController pc; readonly float[] height = new float[2], before = new float[2]; readonly bool[] armed = new bool[2]; readonly Vector3[] at = new Vector3[2]; bool known;
        void Awake() { pc = GetComponent<PlayerController>(); }
        void OnEnable() { known = false; armed[0] = armed[1] = false; shift[0] = shift[1] = Vector3.zero; point[0] = point[1] = -1; }

        void Measure()
        {
            float floor = transform.position.y; height[0] = height[1] = 9f;
            for (int k = 0; k < soles.Length; k++) { Vector3 p = soles[k].bone.TransformPoint(soles[k].local); float h = p.y - floor; int s = soles[k].side; if (h < height[s]) { height[s] = h; at[s] = p; lowest[s] = k; } }
        }
        /// How far the lower shoe is under the floor right now. Called by the pose, before the rifle is aimed.
        public float Sunk() { Measure(); return Mathf.Max(0f, -Mathf.Min(height[0], height[1])); }

        /// After the lift: a shoe on the floor keeps its place in the world, the leg follows with a simple two-bone solve.
        public void Plant(bool walking)
        {
            float dt = Time.deltaTime; if (dt <= 0f) return; Measure(); bool on = walking && pc.Velocity.sqrMagnitude > 0.8f;
            for (int s = 0; s < 2; s++)
            {
                Vector3 p = at[s]; p.y = 0f;
                if (on && height[s] < 0.012f)
                {
                    if (point[s] != lowest[s]) { point[s] = lowest[s]; anchor[s] = p + shift[s]; }              // rolls from heel to toe: the new point is held where it is now
                    shift[s] = anchor[s] - p; if (shift[s].magnitude > hold) { shift[s] = shift[s].normalized * hold; anchor[s] = p + shift[s]; }
                }
                else { point[s] = -1; shift[s] *= Mathf.Exp(-(walking ? 13f : 20f) * dt); }
                if (shift[s].sqrMagnitude > 1e-6f) Reach(legs[s * 3], legs[s * 3 + 1], legs[s * 3 + 2], shift[s]);
            }
        }
        static void Reach(Transform hip, Transform knee, Transform foot, Vector3 by)
        {
            Quaternion keep = foot.rotation; Vector3 a = hip.position, b = knee.position, c = foot.position, t = c + by; float ab = Vector3.Distance(a, b), bc = Vector3.Distance(b, c), at = Mathf.Clamp(Vector3.Distance(a, t), Mathf.Abs(ab - bc) + 0.02f, (ab + bc) * 0.999f);
            Vector3 axis = Vector3.Cross(b - a, c - a); if (axis.sqrMagnitude < 1e-7f) axis = hip.right; axis.Normalize();
            float now = Vector3.Angle(a - b, c - b), want = Mathf.Acos(Mathf.Clamp((ab * ab + bc * bc - at * at) / (2f * ab * bc), -1f, 1f)) * Mathf.Rad2Deg;
            knee.rotation = Quaternion.AngleAxis(now - want, -axis) * knee.rotation; if (Mathf.Abs(Vector3.Angle(a - b, foot.position - b) - want) > 0.5f) knee.rotation = Quaternion.AngleAxis(2f * (now - want), axis) * knee.rotation;
            hip.rotation = Quaternion.FromToRotation(foot.position - a, t - a) * hip.rotation; foot.rotation = keep;
        }

        void LateUpdate()
        {
            float dt = Time.deltaTime; if (dt <= 0f || GameTime.Paused) return; Measure(); bool on = pc.Active && !pc.Rolling && pc.Body.isGrounded;
            for (int s = 0; s < 2; s++)
            {
                float fall = known ? (height[s] - before[s]) / dt : 0f; before[s] = height[s];
                if (!on) { armed[s] = pc.Rolling; continue; }                    // after a roll he lands on his feet: that is a step
                if (height[s] > armHeight) { armed[s] = true; if (fall >= 0f) continue; }
                // nearest frame to the touch: half a frame ahead, never half a frame late
                if (!armed[s] || height[s] + fall * dt * 0.5f > touch) continue;
                armed[s] = false; float v = pc.Velocity.magnitude; Vector3 p = at[s]; p.y = transform.position.y;
                AudioManager.Play("Step", p, pc.Running ? 1f : Mathf.Lerp(0.34f, 0.70f, v / pc.data.walkSpeed)); Fx.Step(p, transform.rotation, pc.Running);
            }
            known = true;
        }
    }
}
