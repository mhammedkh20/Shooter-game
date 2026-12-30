using UnityEngine;

namespace BoneClan
{
    /// +25 HP. Hovers and glows softly.
    public class HealthPickup : Pickup
    {
        public float amount = 25f;
        protected override void Animate(float t) { visual.localPosition = Vector3.up * (0.45f + 0.06f * Mathf.Sin(t * 3f)); visual.localRotation = Quaternion.Euler(0f, t * 80f, 0f); }
        protected override bool Wanted(PlayerController p) => p.health.Fraction < 0.999f;
        protected override void Take(PlayerController p) { p.health.Heal(amount); AudioManager.Play("Pickup", transform.position); FloatingText.Show("+25 HP", p.transform.position + Vector3.up * 2f, new Color(0.55f, 1f, 0.62f), 1f); }
    }
}
