using UnityEngine;

namespace BoneClan
{
    /// Layer numbers and the masks used by every ray in the game.
    public static class Layers
    {
        public static readonly int Player = LayerMask.NameToLayer("Player"), Enemy = LayerMask.NameToLayer("Enemy"), PropStatic = LayerMask.NameToLayer("Prop_Static"),
            PropDynamic = LayerMask.NameToLayer("Prop_Dynamic"), Ground = LayerMask.NameToLayer("Ground"), Projectile = LayerMask.NameToLayer("Projectile"),
            Debris = LayerMask.NameToLayer("Debris"), Boundary = LayerMask.NameToLayer("Boundary");

        public static readonly int Props = 1 << PropStatic | 1 << PropDynamic;
        public static readonly int World = Props | 1 << Ground;
        public static readonly int PlayerShot = World | 1 << Enemy;
        public static readonly int EnemyShot = World | 1 << Player;
    }
}
