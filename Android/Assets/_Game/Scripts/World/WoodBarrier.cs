using UnityEngine;

namespace BoneClan
{
    /// 140 HP. Breaks into real planks that fly away from the shot and fade after a few seconds.
    public class WoodBarrier : MonoBehaviour, IDamageable
    {
        public float health = 140f; public GameObject brokenPrefab; public float plankLife = 7.5f;
        [Range(0, 1)] public float enemyDamage = 0.6f;
        public bool Broken { get; private set; }
        public void TakeDamage(in DamageInfo d) { if (Broken) return; health -= d.amount * (d.fromPlayer ? 1f : enemyDamage); if (health <= 0f) Break(d.point - d.direction * 0.6f, 2.6f); }

        public void Break(Vector3 from, float force)
        {
            if (Broken) return; Broken = true;
            Fx.ReleaseDecals(transform); AudioManager.Play("WoodBreak", transform.position); Fx.WoodBurst(transform.position + Vector3.up * 0.7f);
            var g = Pool.Get(brokenPrefab, transform.position, transform.rotation); g.GetComponent<BrokenPlanks>().Explode(from, force, plankLife); gameObject.SetActive(false);
        }
    }
}
