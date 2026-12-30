using UnityEngine;

namespace BoneClan
{
    /// Ammo on the ground, left by some of the dead enemies: rifle magazines, or an open ammo can when it holds a lot.
    public class AmmoPickup : Pickup
    {
        [System.NonSerialized] public int rounds; public GameObject mags, can; public int canFrom = 45; public Light glow; float yaw; static readonly Color Amber = new Color(1f, 0.76f, 0.32f);
        protected override void OnEnable() { base.OnEnable(); yaw = Random.Range(-32f, 32f); Fill(rounds); Animate(0f); }        // small turn only: the open side always looks to the camera
        public void Fill(int n) { rounds = n; bool big = n >= canFrom; if (can.activeSelf != big) can.SetActive(big); if (mags.activeSelf == big) mags.SetActive(!big); }
        protected override void Animate(float t)
        {
            // falls out of the enemy, bounces once, then stays on the floor
            float y = t < 0.30f ? Mathf.Sin(t / 0.30f * Mathf.PI) * 0.55f : t < 0.46f ? Mathf.Sin((t - 0.30f) / 0.16f * Mathf.PI) * 0.10f : 0f; visual.localPosition = Vector3.up * y; visual.localRotation = Quaternion.Euler(t < 0.30f ? (0.30f - t) * 300f : 0f, yaw, 0f);
            visual.localScale = Vector3.one * Mathf.Clamp01(0.35f + t * 4f); if (glow) glow.intensity = 0.85f + 0.30f * Mathf.Sin(t * 3f);
        }
        protected override bool Wanted(PlayerController p) => true;
        protected override void Take(PlayerController p) { p.rifle.AddAmmo(rounds); AudioManager.Play("AmmoPickup", transform.position); FloatingText.Show("+" + rounds + " AMMO", p.transform.position + Vector3.up * 2f, Amber, 1f); }
    }
}
