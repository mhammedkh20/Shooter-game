using UnityEngine;

namespace BoneClan
{
    public enum EnemyKind { Soldier, Robot, Creature }

    /// One asset per enemy type: EnemyData_Soldier, EnemyData_Robot, EnemyData_Creature.
    [CreateAssetMenu(menuName = "BoneClan/Enemy Data")]
    public class EnemyData : ScriptableObject
    {
        public EnemyKind kind;
        public float health = 70f, speed = 3.2f, turnSpeed = 420f;
        public int score = 100;
        [Range(0, 1)] public float pickupChance = 0.12f;
        [Tooltip("Rounds in the ammo it leaves on the ground")] public int ammoDrop = 30;
        [Tooltip("How often it leaves ammo, 0-1. Strong ones (elites) use at least 0.8 and leave double")] public float ammoChance = 0.35f;
        public Color barColor = new Color(1f, 0.72f, 0.25f);
        [Tooltip("Height of the point the player aims at")] public float chestHeight = 1.15f;
        public float barHeight = 2.05f;

        [Header("Ranged attack")] public float range = 13f;
        public int burst = 3;
        public float damage = 5f, burstInterval = 0.14f, pause = 1.7f, inaccuracy = 6.5f, warning = 0.7f, boltSpeed = 15f, propImpulse = 3.5f;
        public int magazine = 30; public float reloadTime = 2.1f;

        [Header("Damage taken")] public float bulletMultiplier = 1f, behindMultiplier = 1f, explosionMultiplier = 1f, litMultiplier = 1f;
        public float knockback = 1.1f;

        [Header("Bite")] public float biteRange = 1.55f, biteWindup = 0.45f, biteCooldown = 0.8f;

        [Header("Fear of the flashlight")] public float lightHalfAngle = 20f;
        public float lightRange = 17f, flinchTime = 0.45f, fleeSpeed = 1.15f, panicAfter = 1.2f, darkSpeed = 1.2f;
    }
}
