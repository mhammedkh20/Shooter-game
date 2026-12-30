using UnityEngine;

namespace BoneClan
{
    [CreateAssetMenu(menuName = "BoneClan/Player Data")]
    public class PlayerData : ScriptableObject
    {
        [Header("Movement (m/s)")] public float walkSpeed = 4.4f;
        public float runSpeed = 7.8f;
        public float aimMultiplier = 0.55f;
        public float acceleration = 42f, deceleration = 50f;
        [Tooltip("Turning round on the spot: this much more acceleration when the keys point the other way")] public float turnBoost = 1.7f;
        [Tooltip("Degrees per second")] public float turnSpeed = 900f;
        [Tooltip("Degrees the body leans into the movement")] public float lean = 7f;
        [Tooltip("Seconds between the end of a run or roll and the first shot")] public float raiseTime = 0.09f;
        [Tooltip("Force used to push barrels")] public float pushStrength = 0.75f;

        [Header("Dodge roll (Space)")] public float rollTime = 0.50f;
        public float rollSpeed = 10.6f, rollEndSpeed = 7.0f, rollCooldown = 1.0f;
        [Tooltip("Seconds from the start in which nothing hurts him")] public float rollSafe = 0.34f;

        [Header("Health")] public float maxHealth = 100f;
        public float regenPerSecond = 4f, regenDelay = 5f;

        [Header("Aiming")] public float aimPlaneHeight = 1.3f;
        [Tooltip("Pixels at 1080p: the cursor snaps to the chest of an enemy this close")] public float enemySnapPixels = 40f;
        [Tooltip("Mouse speed while the dot is on an enemy (1 = no help)")] [Range(0.5f, 1f)] public float mouseOnEnemy = 0.80f;
        [Tooltip("Mouse speed while holding the right button")] [Range(0.5f, 1f)] public float mouseAiming = 0.85f;

        [Header("Personal cover (rule 4)")] public float coverDistance = 2.5f;
        public float coverPointBlank = 1.5f;
        public float coverHeightLow = 0.45f, coverHeightHigh = 0.8f;
    }
}
