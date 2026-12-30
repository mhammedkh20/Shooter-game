using UnityEngine;

namespace BoneClan
{
    /// Pure camera maths, shared by the game camera, the builder and the tests. World +Z is always "up" on the screen.
    public static class CameraMath
    {
        public static Vector3 Focus(CameraData d, Vector3 player, Vector3 cursorOnGround, bool aiming)
        {
            Vector3 toCursor = cursorOnGround - player; toCursor.y = 0f;
            Vector3 off = Vector3.forward * d.screenUpOffset + toCursor * (aiming ? d.cursorWeightAim : d.cursorWeight);
            off.x = Mathf.Clamp(off.x, -d.maxSide, d.maxSide);
            off.z = Mathf.Clamp(off.z, -d.maxDown, d.maxUp);
            return new Vector3(player.x + off.x, 0f, player.z + off.z);
        }

        public static Vector3 ClampToPlayer(CameraData d, Vector3 player, Vector3 focus) => ClampToPlayer(d, player, focus, d.maxSide);
        public static Vector3 ClampToPlayer(CameraData d, Vector3 player, Vector3 focus, float side)
        {
            focus.x = Mathf.Clamp(focus.x, player.x - side, player.x + side);
            focus.z = Mathf.Clamp(focus.z, player.z - d.maxDown, player.z + d.maxUp);
            return focus;
        }

        /// How far sideways the view may go so that the whole player stays on screen, also on narrow screens (16:10 MacBook).
        public static float SideLimit(CameraData d, CameraData.View v, float up, float aspect, float margin = 1.3f)
        {
            float depth = v.distance - up * Mathf.Cos(v.pitch * Mathf.Deg2Rad), half = depth * Mathf.Tan(v.fov * 0.5f * Mathf.Deg2Rad) * aspect;
            return Mathf.Clamp(half - margin, 1f, d.maxSide);
        }

        public static Quaternion Rotation(CameraData.View v) => Quaternion.Euler(v.pitch, 0f, 0f);
        public static Vector3 Position(CameraData.View v, Vector3 focus) => focus - Rotation(v) * Vector3.forward * v.distance;
    }
}
