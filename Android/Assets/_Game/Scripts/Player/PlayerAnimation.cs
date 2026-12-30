using UnityEngine;
using UnityEngine.Animations.Rigging;

namespace BoneClan
{
    /// Chooses the upper-body state, fades the left-hand IK and hands the pose its aim point.
    [DefaultExecutionOrder(-20)]
    public class PlayerAnimation : MonoBehaviour
    {
        public static PlayerAnimation I { get; private set; }
        public Animator animator;
        public SoldierPose pose;
        public Rig leftHand;
        public TwoBoneIKConstraint leftHandIk;

        static readonly int Low = Animator.StringToHash("Low"), Aim = Animator.StringToHash("Aim"), ReloadId = Animator.StringToHash("Reload"), HoldId = Animator.StringToHash("Hold"),
            ReleaseId = Animator.StringToHash("Release"), HitId = Animator.StringToHash("Hit"), FireId = Animator.StringToHash("Fire"), DeathId = Animator.StringToHash("Death");
        PlayerController pc; int state; float busy, ik = 1f;
        public bool Dead { get; private set; }

        void Awake() { I = this; pc = GetComponent<PlayerController>(); state = Aim; }

        void Update()
        {
            if (Dead) { pose.frozen = true; leftHandIk.weight = 0f; return; }
            busy -= Time.deltaTime; pose.velocity = pc.Rolling ? Vector3.zero : pc.Velocity; pose.lean = pc.Rolling ? Vector3.zero : pc.Velocity / pc.data.runSpeed * pc.data.lean; pose.roll = pc.Rolling ? pc.RollProgress : -1f; pose.rollDirection = pc.RollDirection; pose.aimAt = pc.AimPoint;
            bool throwing = pc.grenades.Holding || state == ReleaseId && busy > 0f, reloading = pc.rifle.Reloading && !throwing;
            if (pc.grenades.Holding) Go(HoldId, 0.10f);
            else if (busy <= 0f)
            {
                if (reloading) { if (state != ReloadId) Go(ReloadId, 0.08f); }
                else Go(pc.Running || pc.Rolling ? Low : Aim, pc.Running || pc.Rolling ? 0.14f : 0.09f);
            }
            pose.aimWeight = throwing || pc.Running || pc.Rolling ? 0f : reloading ? 0.25f : 1f;
            float want = throwing || reloading ? 0f : 1f; ik = Mathf.MoveTowards(ik, want, Time.deltaTime * (want > ik ? 6f : 12f)); leftHandIk.weight = ik;
        }

        void Go(int s, float fade) { if (state == s) return; state = s; animator.CrossFadeInFixedTime(s, fade, 1, 0f); }

        public void Fire(float kick)
        {
            if (Dead) return;
            state = FireId; busy = 0.12f; animator.Play(FireId, 1, 0f); pose.kick = Mathf.Min(pose.kick + kick, 2.4f);
        }
        public void ReloadStart() { state = 0; }
        public void Release() { state = ReleaseId; busy = 0.62f; animator.CrossFadeInFixedTime(ReleaseId, 0.03f, 1, 0f); }
        public void Hit() { if (Dead || pc.rifle.Reloading || pc.grenades.Holding || busy > 0.2f) return; state = HitId; busy = 0.22f; animator.CrossFadeInFixedTime(HitId, 0.03f, 1, 0f); }
        public void Die() { Dead = true; animator.SetLayerWeight(1, 0f); animator.CrossFadeInFixedTime(DeathId, 0.08f, 0, 0f); }
    }
}
