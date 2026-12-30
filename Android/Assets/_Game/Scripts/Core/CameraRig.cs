using Unity.Cinemachine;
using UnityEngine;

namespace BoneClan
{
    /// Drives the Cinemachine camera: fixed angle, focus between the player and the cursor, three smooth views.
    [DefaultExecutionOrder(100)]
    public class CameraRig : MonoBehaviour
    {
        public static CameraRig I { get; private set; }
        public CameraData data;
        public CinemachineCamera vcam;
        public CinemachineBrain brain;
        public CinemachineImpulseSource impulse;
        public Transform player;
        [Tooltip("Holds the audio listener: sounds are heard from the player, not from 14 m above")] public Transform ears;
        [System.NonSerialized] public Vector3 cursorOnGround;
        [System.NonSerialized] public bool aiming, wide, titleOrbit;

        CameraData.View current; Vector3 focus, velocity, ahead, push; float blend = 1f; CameraView view, from; CameraData.View start;
        public Vector3 FocusPoint => focus;
        public CameraView View => view;

        void Awake() { I = this; current = start = data.defaultView; focus = player ? player.position : Vector3.zero; }
        void OnEnable() { I = this; }

        public void Snap()
        {
            view = Wanted(); current = data.Get(view); blend = 1f; velocity = ahead = push = Vector3.zero;
            current = data.Get(view); focus = Limited(CameraMath.Focus(data, player.position, cursorOnGround, aiming)); Apply();
        }

        CameraView Wanted() => aiming ? CameraView.Aim : wide ? CameraView.Wide : CameraView.Default;

        void LateUpdate()
        {
            if (!player) return;
            if (ears) ears.position = player.position + Vector3.up * 1.6f;
            float dt = Time.unscaledDeltaTime; if (GameTime.Paused) return;
            if (titleOrbit)
            {
                float t = Time.unscaledTime * 0.06f; current = data.wideView; view = CameraView.Wide; blend = 1f;
                focus = new Vector3(Mathf.Sin(t) * 6f, 0f, Mathf.Sin(t * 0.7f) * 4f + 2f); Apply(); return;
            }
            var w = Wanted();
            if (w != view) { view = w; start = current; blend = 0f; }
            if (blend < 1f)
            {
                blend = Mathf.Min(1f, blend + dt / Mathf.Max(0.01f, data.blendTime)); float k = blend * blend * (3f - 2f * blend); var to = data.Get(view);
                current.pitch = Mathf.Lerp(start.pitch, to.pitch, k); current.fov = Mathf.Lerp(start.fov, to.fov, k); current.distance = Mathf.Lerp(start.distance, to.distance, k);
            }
            // the view runs a little ahead of him, so he sees where he is going
            var pc = PlayerController.I; ahead = Vector3.Lerp(ahead, pc ? Vector3.ClampMagnitude(pc.Velocity, 7f) * data.lookAhead : Vector3.zero, 1f - Mathf.Exp(-6f * dt)); push = Vector3.Lerp(push, Vector3.zero, 1f - Mathf.Exp(-18f * dt));
            focus = Vector3.SmoothDamp(focus, Limited(CameraMath.Focus(data, player.position, cursorOnGround, aiming) + ahead), ref velocity, data.smoothTime, Mathf.Infinity, dt);
            focus = Limited(focus);                    // even when he runs, he never leaves the picture
            Apply();
        }

        Vector3 Limited(Vector3 f)
        {
            float aspect = brain && brain.OutputCamera ? brain.OutputCamera.aspect : 16f / 9f;
            return CameraMath.ClampToPlayer(data, player.position, f, CameraMath.SideLimit(data, current, f.z - player.position.z, aspect));
        }

        void Apply()
        {
            vcam.transform.SetPositionAndRotation(CameraMath.Position(current, focus + push), CameraMath.Rotation(current));
            var l = vcam.Lens; l.FieldOfView = current.fov; vcam.Lens = l;
            if (brain) brain.ManualUpdate();
        }

        /// A tiny push of the view against the shot.
        public static void Push(Vector3 d) { if (!I) return; d.y = 0f; I.push = Vector3.ClampMagnitude(I.push + d.normalized * I.data.shotPush, 0.14f); }

        /// Always subtle. 1 = explosion right next to the player.
        public static void Shake(float strength)
        {
            if (!I || !I.impulse || strength <= 0f) return;
            Vector2 r = Random.insideUnitCircle.normalized;
            I.impulse.GenerateImpulseWithVelocity(new Vector3(r.x, r.y, 0f) * Mathf.Min(strength, 1.2f) * I.data.shakeScale);
        }
    }
}
