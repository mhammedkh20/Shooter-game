using UnityEngine;

namespace BoneClan
{
    public enum DamageKind { Bullet, Bolt, Explosion, Bite }

    public struct DamageInfo
    {
        public float amount, impulse;
        public Vector3 point, direction, normal;
        public DamageKind kind;
        public bool fromPlayer;
        /// Where the attacker stood: used by the cover rule.
        public Vector3 origin;
    }

    public interface IDamageable { void TakeDamage(in DamageInfo d); }
}
