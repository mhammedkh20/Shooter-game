using UnityEngine;

namespace BoneClan
{
    /// Shared by the player and the enemy soldiers. Runs after the animation:
    /// 1) turns the hips toward the walking direction, so the legs always step the way he moves and never slide;
    /// 2) turns the chest until the barrel points exactly at the target.
    [DefaultExecutionOrder(150)]
    public class SoldierPose : MonoBehaviour
    {
        public Animator animator;
        [Tooltip("Child of the rifle, +Z along the barrel")] public Transform barrel;
        [Tooltip("Player only")] public FootSteps feet;
        [Header("Natural speed of the clips (m/s)")] public float walkNatural = 1.13f;
        public float backNatural = 0.93f, sideNatural = 0.86f, runNatural = 3.5f;

        [System.NonSerialized] public Vector3 velocity;            // world, set by the owner every frame
        [System.NonSerialized] public Vector3 aimAt;               // world point
        [System.NonSerialized] public float aimWeight = 1f;        // 0 = leave the animation alone
        [System.NonSerialized] public float kick;                  // degrees, recoil
        [System.NonSerialized] public bool frozen;                 // death
        [System.NonSerialized] public Vector3 lean;                // world direction, length = degrees (player only)
        [System.NonSerialized] public float roll = -1f;            // 0-1 through a dodge roll, below 0 = none
        [System.NonSerialized] public Vector3 rollDirection;

        static readonly int X = Animator.StringToHash("X"), Y = Animator.StringToHash("Y"), Rate = Animator.StringToHash("Rate");
        Transform hips, s0, s1, s2; float hipYaw, x, y, weight = 1f; bool backwards; Transform body; Vector3 home, leaning; Transform[] tuck, low; float tucked;

        void Awake()
        {
            hips = animator.GetBoneTransform(HumanBodyBones.Hips); s0 = animator.GetBoneTransform(HumanBodyBones.Spine);
            s1 = animator.GetBoneTransform(HumanBodyBones.Chest); s2 = animator.GetBoneTransform(HumanBodyBones.UpperChest); if (!s2) s2 = s1;
            body = animator.transform; home = body.localPosition; Transform B(HumanBodyBones b) => animator.GetBoneTransform(b);
            tuck = new[] { B(HumanBodyBones.LeftUpperLeg), B(HumanBodyBones.RightUpperLeg), B(HumanBodyBones.LeftLowerLeg), B(HumanBodyBones.RightLowerLeg), B(HumanBodyBones.Neck), B(HumanBodyBones.Head) };
            low = new[] { B(HumanBodyBones.Head), hips, s1, B(HumanBodyBones.LeftUpperArm), B(HumanBodyBones.RightUpperArm), B(HumanBodyBones.LeftLowerLeg), B(HumanBodyBones.RightLowerLeg), B(HumanBodyBones.LeftFoot), B(HumanBodyBones.RightFoot) };
        }

        public void ResetPose() { hipYaw = x = y = kick = tucked = 0f; roll = -1f; lean = leaning = Vector3.zero; weight = 1f; frozen = false; velocity = Vector3.zero; }

        void Update()
        {
            if (frozen) return;
            float dt = Time.deltaTime; if (dt <= 0f) return;
            Vector3 v = velocity / Mathf.Max(0.1f, transform.lossyScale.y); v.y = 0f; float speed = v.magnitude; float yaw = 0f, lx = 0f, ly = 0f;
            if (speed > 0.15f)
            {
                float a = Vector3.SignedAngle(transform.forward, v, Vector3.up);
                if (backwards ? Mathf.Abs(a) < 80f : Mathf.Abs(a) > 100f) backwards = !backwards;
                yaw = backwards ? Mathf.DeltaAngle(180f, a) : a;
                float side = Mathf.DeltaAngle(yaw, a); yaw = Mathf.Clamp(yaw, -85f, 85f); side = Mathf.DeltaAngle(yaw, a) * Mathf.Deg2Rad;
                lx = Mathf.Sin(side) * speed; ly = Mathf.Cos(side) * speed;
            }
            hipYaw = Mathf.Lerp(hipYaw, yaw, 1f - Mathf.Exp(-14f * dt)); float k = 1f - Mathf.Exp(-13f * dt); x = Mathf.Lerp(x, lx, k); y = Mathf.Lerp(y, ly, k);
            // the blend tree is laid out in natural speeds: whatever is faster is made up by playing it faster
            float m = Mathf.Sqrt(x * x + y * y); float walk = Mathf.Min(m, y < 0f ? backNatural : walkNatural);
            // up to a brisk walk only the walking clip is used (sped up): a half walk, half run blend makes the feet skate
            float natural = Mathf.Max(0.01f, Mathf.Lerp(walk, Mathf.Min(m, runNatural), Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(2.4f, 3.1f, m))));
            float sideShare = m > 0.01f ? Mathf.Abs(x) / m : 0f; natural = Mathf.Lerp(natural, Mathf.Min(natural, sideNatural), sideShare * sideShare);
            float s = m > 0.01f ? natural / m : 1f;
            animator.SetFloat(X, x * s); animator.SetFloat(Y, y * s); animator.SetFloat(Rate, m > 0.2f ? Mathf.Clamp(m / natural, 0.6f, 2.6f) : 1f);
        }

        void LateUpdate()
        {
            if (frozen) return;
            if (Mathf.Abs(hipYaw) > 0.5f)
            {
                Turn(hips, Vector3.up, hipYaw); Turn(s0, Vector3.up, -hipYaw * 0.34f); Turn(s1, Vector3.up, s2 == s1 ? -hipYaw * 0.66f : -hipYaw * 0.33f); if (s2 != s1) Turn(s2, Vector3.up, -hipYaw * 0.33f);
            }
            Body();
            if (feet && roll < 0f && tucked <= 0f) { float up = feet.Sunk(); if (up > 0f) { moved = true; body.position += Vector3.up * up; } feet.Plant(true); } else if (feet) feet.Plant(false);      // shoes stay on the floor, not in it
            weight = Mathf.MoveTowards(weight, aimWeight, Time.deltaTime * (aimWeight > weight ? 9f : 7f));
            if (weight > 0.001f && barrel)
            {
                for (int i = 0; i < 2; i++)
                {
                    Vector3 to = aimAt - barrel.position; if (to.sqrMagnitude < 0.2f) to = transform.forward;
                    // never bend him further than a real torso can: the body turns for the rest
                    to = Vector3.RotateTowards(transform.forward, to.normalized, 0.70f, 0f);
                    var full = Quaternion.FromToRotation(barrel.forward, to); var part = Quaternion.Slerp(Quaternion.identity, full, weight * (i == 0 ? 0.55f : 1f));
                    var bone = i == 0 ? s0 : s2; bone.rotation = part * bone.rotation;
                }
            }
            if (kick > 0.01f) { Turn(s2, -transform.right, kick); kick = Mathf.Lerp(kick, 0f, 1f - Mathf.Exp(-22f * Time.deltaTime)); }
        }

        /// Leans the whole body a little into the movement, and turns it over once during a dodge roll.
        void Body()
        {
            if (roll < 0f && tucked <= 0f && lean.sqrMagnitude < 0.01f && leaning.sqrMagnitude < 0.01f) { if (moved) { moved = false; body.localPosition = home; body.localRotation = Quaternion.identity; } return; }
            float dt = Time.deltaTime; moved = true; body.localPosition = home; body.localRotation = Quaternion.identity; leaning = Vector3.Lerp(leaning, lean, 1f - Mathf.Exp(-9f * dt));
            float deg = leaning.magnitude; if (deg > 0.05f) { Vector3 axis = Vector3.Cross(Vector3.up, leaning / deg); body.RotateAround(transform.position, axis, deg); }
            tucked = Mathf.MoveTowards(tucked, roll >= 0f && roll < 0.80f ? 1f : 0f, dt * (roll >= 0f && roll < 0.80f ? 11f : 7.5f)); if (tucked <= 0f) return;
            float w = Mathf.SmoothStep(0f, 1f, tucked); Vector3 right = transform.right;
            Turn(s0, right, 26f * w); Turn(s1, right, 24f * w); if (s2 != s1) Turn(s2, right, 20f * w); Turn(tuck[4], right, 24f * w); Turn(tuck[5], right, 18f * w);
            Turn(tuck[0], right, -98f * w); Turn(tuck[1], right, -84f * w); Turn(tuck[2], right, 118f * w); Turn(tuck[3], right, 112f * w);
            if (roll >= 0f) { float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.04f, 0.92f, roll)); body.RotateAround(hips.position, Vector3.Cross(Vector3.up, rollDirection), 360f * a); }
            // whatever is lowest right now touches the floor
            float floor = 9f; for (int i = 0; i < low.Length; i++) floor = Mathf.Min(floor, low[i].position.y - (i >= 7 ? 0.09f : i == 0 ? 0.13f : 0.11f)); body.position += Vector3.up * ((transform.position.y - floor) * w);
        }
        bool moved;

        static void Turn(Transform t, Vector3 axis, float deg) => t.rotation = Quaternion.AngleAxis(deg, axis) * t.rotation;
    }
}
