using UnityEngine;

namespace BoneClan
{
    public enum Surface { Stone, Wood, Metal, Sand, Soldier, Creature, Robot, Player }

    /// Tells bullets which effect and sound to play.
    public class SurfaceType : MonoBehaviour
    {
        public Surface surface;
        public static Surface Of(Collider c) { var s = c ? c.GetComponentInParent<SurfaceType>() : null; return s ? s.surface : Surface.Stone; }
    }
}
