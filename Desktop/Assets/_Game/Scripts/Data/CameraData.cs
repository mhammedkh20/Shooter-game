using System;
using UnityEngine;

namespace BoneClan
{
    public enum CameraView { Default, Aim, Wide }

    /// Every number of the angled 2.5D camera.
    [CreateAssetMenu(menuName = "BoneClan/Camera Data")]
    public class CameraData : ScriptableObject
    {
        [Serializable] public struct View { public float pitch, fov, distance; }

        public View defaultView = new View { pitch = 44f, fov = 38f, distance = 14f };
        public View aimView = new View { pitch = 44f, fov = 38f, distance = 12f };
        public View wideView = new View { pitch = 48f, fov = 38f, distance = 18f };

        [Tooltip("Seconds to blend from one view to another")] public float blendTime = 0.35f;
        [Tooltip("Metres the focus sits in front of the player (screen-up)")] public float screenUpOffset = 1.5f;
        [Range(0, 1)] public float cursorWeight = 0.35f;
        [Range(0, 1)] public float cursorWeightAim = 0.5f;
        public float smoothTime = 0.13f;
        [Tooltip("The view runs ahead of him: seconds of his own movement")] public float lookAhead = 0.14f;
        [Tooltip("Metres the view jumps back with every shot")] public float shotPush = 0.045f;

        [Tooltip("Size of every camera shake")] public float shakeScale = 0.22f;

        [Header("Focus limits, so the whole player always stays on screen")]
        public float maxUp = 3.6f;
        public float maxDown = 4.5f;
        public float maxSide = 5f;

        public View Get(CameraView v) => v == CameraView.Aim ? aimView : v == CameraView.Wide ? wideView : defaultView;
    }
}
