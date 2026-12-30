using UnityEngine;

namespace BoneClan
{
    [CreateAssetMenu(menuName = "BoneClan/Grenade Data")]
    public class GrenadeData : ScriptableObject
    {
        public float minRange = 2f, maxRange = 14f, arcHeight = 2.6f;
        [Tooltip("Seconds between letting go of G and the grenade leaving the hand")] public float releaseDelay = 0.1f;
        public float fuse = 1.6f, cooldown = 5f;
        [Header("Explosion")] public float radius = 4.5f;
        public float damage = 120f, falloff = 1.5f;
        [Range(0, 1)] public float behindCover = 0.35f, selfDamage = 0.35f;
        public float barrelImpulse = 95f, enemyKnockback = 7f, breakWoodRadius = 3f;

        public float DamageAt(float d) => d >= radius ? 0f : damage * Mathf.Pow(1f - d / radius, falloff);
    }
}
