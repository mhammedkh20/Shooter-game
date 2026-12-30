using UnityEngine;

namespace BoneClan
{
    /// Health, regeneration and the personal cover rule: a prop close to the player takes the hit for him.
    public class PlayerHealth : MonoBehaviour, IDamageable
    {
        public PlayerData data;
        public float Health { get; private set; }
        public bool Dead { get; private set; }
        public float LastHit { get; private set; } = -99f;
        public float Fraction => Health / data.maxHealth;
        public event System.Action<float> Hurt;
        /// Counters used by the cover test.
        [System.NonSerialized] public float damageTaken; [System.NonSerialized] public int coverSaves, dodged; [System.NonSerialized] public bool immortal;

        void Awake() { Health = data.maxHealth; }

        void Update()
        {
            if (Dead || !GameManager.Playing) return;
            if (Time.time - LastHit > data.regenDelay && Health < data.maxHealth) Health = Mathf.Min(data.maxHealth, Health + data.regenPerSecond * Time.deltaTime);
        }

        public void Heal(float v) { if (!Dead) Health = Mathf.Min(data.maxHealth, Health + v); }

        /// Is one of my props standing between me and the shooter, close to me? Tested low and high, so sandbags count.
        public static CoverProp FindCover(PlayerData d, Vector3 me, Vector3 shooter, out RaycastHit hit)
        {
            hit = default; Vector3 to = shooter - me; to.y = 0f; float dist = to.magnitude;
            if (dist < d.coverPointBlank) return null;
            Vector3 dir = to / dist; float len = Mathf.Min(d.coverDistance, dist);
            for (int k = 0; k < 2; k++)
            {
                Vector3 from = me + Vector3.up * (k == 0 ? d.coverHeightLow : d.coverHeightHigh);
                if (!Physics.Raycast(from, dir, out hit, len, Layers.Props, QueryTriggerInteraction.Ignore)) continue;
                var c = hit.collider.GetComponentInParent<CoverProp>(); if (!c || !c.protects) continue;
                // report the side that faces the shooter, so dust and holes appear where the bullet really hits
                var back = new Ray(from + dir * (len + 1.5f), -dir); if (hit.collider.Raycast(back, out var front, len + 1.5f)) { front.point += Vector3.up * 0.15f; hit = front; }
                return c;
            }
            return null;
        }

        public void TakeDamage(in DamageInfo d)
        {
            if (Dead || !GameManager.Playing) return;
            if (PlayerController.I.Safe) { dodged++; return; }                     // rolled away under it
            if (d.kind == DamageKind.Bullet || d.kind == DamageKind.Bolt)
            {
                var cover = FindCover(data, transform.position, d.origin, out var hit);
                if (cover) { coverSaves++; var h = d; h.point = hit.point; h.normal = hit.normal; Ballistics.HitWorld(hit.collider, h); return; }
            }
            damageTaken += d.amount; LastHit = Time.time;
            if (!immortal) Health = Mathf.Max(0f, Health - d.amount);
            Hurt?.Invoke(d.amount); AudioManager.Play("PlayerHurt", transform.position); CameraRig.Shake(0.28f); PlayerAnimation.I.Hit();
            if (Health <= 0f) Die();
        }

        void Die()
        {
            Dead = true; PlayerController.I.grenades.Cancel(); PlayerAnimation.I.Die(); AudioManager.Play("BodyFall", transform.position); PlayerController.I.Body.enabled = false;
            GameManager.I.PlayerDied();
        }
    }
}
