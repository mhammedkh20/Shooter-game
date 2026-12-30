using UnityEngine;

namespace BoneClan
{
    /// While he throws a grenade the rifle stays in his left hand, held by the handguard, then returns to the right hand.
    [DefaultExecutionOrder(155)]
    public class WeaponCarry : MonoBehaviour
    {
        public Transform weapon, leftHand; public Vector3 leftPosition; public Quaternion leftRotation = Quaternion.identity; public RifleFlashlight flashlight;
        Vector3 homePosition; Quaternion homeRotation; float k, hold; PlayerController pc;
        public float Weight => k;
        void Awake() { homePosition = weapon.localPosition; homeRotation = weapon.localRotation; pc = GetComponent<PlayerController>(); }
        void LateUpdate()
        {
            if (pc.grenades.Busy) hold = 0.42f; else hold -= Time.deltaTime; bool left = hold > 0f && !pc.health.Dead; k = Mathf.MoveTowards(k, left ? 1f : 0f, Time.deltaTime * 9f);
            weapon.localPosition = homePosition; weapon.localRotation = homeRotation; if (flashlight) { flashlight.body = k > 0.01f || pc.Rolling ? transform : null; flashlight.power = pc.Rolling && pc.RollProgress < 0.75f ? 0.22f : 1f; } if (k <= 0f) return;
            float s = k * k * (3f - 2f * k); weapon.SetPositionAndRotation(Vector3.Lerp(weapon.position, leftHand.TransformPoint(leftPosition), s), Quaternion.Slerp(weapon.rotation, leftHand.rotation * leftRotation, s));
        }
    }
}
