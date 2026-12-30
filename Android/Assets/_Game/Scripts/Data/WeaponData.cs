using UnityEngine;

namespace BoneClan
{
    [CreateAssetMenu(menuName = "BoneClan/Weapon Data")]
    public class WeaponData : ScriptableObject
    {
        public string displayName = "BC-17";
        public float roundsPerMinute = 600f;
        public int magazine = 30, reserve = 120, ammoPerWave = 60;
        public float damage = 22f, range = 60f, reloadTime = 1.15f;
        [Tooltip("Push on barrels and planks for every bullet")] public float impulse = 14f;

        [Header("Spread (degrees)")] public float spreadStill = 0.6f;
        public float spreadMoving = 2.4f, spreadPerShot = 0.55f, spreadMax = 4.5f, spreadRecovery = 9f, spreadAimMultiplier = 0.45f;

        [Header("Effects")] public float recoilKick = 1.1f;
        public float tracerWidth = 0.012f, tracerAlpha = 0.45f, tracerMin = 0.04f, tracerMax = 0.09f;
        public float muzzleTime = 0.05f, muzzleLightRange = 3.5f, muzzleLightIntensity = 5f;
        [Tooltip("Moments of the reload, 0-1")] public float magOutAt = 0.20f, magFreshAt = 0.50f, magInAt = 0.76f, boltAt = 0.90f;
        public float droppedMagazineLife = 12f;
    }
}
