using UnityEngine;

namespace BoneClan
{
    /// Flashlight mounted on the rifle: a main beam, a weak near spill that lights the floor at his feet,
    /// a glowing lens and a faint cone that starts exactly at the lens. Follows the rifle in every animation.
    [DefaultExecutionOrder(200)]
    public class RifleFlashlight : MonoBehaviour
    {
        [Tooltip("Under the barrel, +Z along the barrel")] public Transform mount;
        public Light mainBeam;
        public Light nearSpill;
        public Renderer cone;
        public Renderer lens;
        public float mainTilt = 21f;
        public float spillTilt = 46f;
        public float coneTilt = 15f, spillRange = 5f;
        /// Set while the rifle is not aimed (grenade throw): the beam keeps pointing where the body looks.
        [System.NonSerialized] public Transform body;
        /// 1 = full light. Lower while he rolls over, so the lamp does not glare on his own back.
        [System.NonSerialized] public float power = 1f; float shown = 1f, mainFull, spillFull;
        [SerializeField] bool isOn = true;
        static readonly int CutId = Shader.PropertyToID("_Cut"); MaterialPropertyBlock block; float coneLength, cut = 2f;

        public bool IsOn => isOn;
        public Vector3 Origin => mount ? mount.position : transform.position;
        public Vector3 Direction => mainBeam ? mainBeam.transform.forward : transform.forward;

        void OnEnable() { Apply(); }
        public void SetOn(bool on) { isOn = on; Apply(); }
        public void Toggle() => SetOn(!isOn);

        void Apply()
        {
            if (mainBeam) mainBeam.enabled = isOn;
            if (nearSpill) nearSpill.enabled = isOn;
            if (cone) cone.enabled = isOn;
            if (lens) lens.enabled = isOn;
        }

        void LateUpdate() => Align();

        public void Align()
        {
            if (!mount) return;
            Vector3 f = body ? body.forward : mount.forward;
            Vector3 flat = new Vector3(f.x, 0f, f.z);
            if (flat.sqrMagnitude < 0.01f) return;                       // rifle points straight up or down: keep the last heading
            float yaw = Mathf.Atan2(flat.x, flat.z) * Mathf.Rad2Deg;
            transform.position = mount.position;
            if (Application.isPlaying) { if (mainFull <= 0f) { mainFull = mainBeam.intensity; spillFull = nearSpill ? nearSpill.intensity : 0f; } if (shown != power) { shown = Mathf.MoveTowards(shown, power, Time.deltaTime * 14f); mainBeam.intensity = mainFull * shown; if (nearSpill) nearSpill.intensity = spillFull * shown; } }
            if (mainBeam) mainBeam.transform.rotation = Quaternion.Euler(mainTilt, yaw, 0f);
            if (nearSpill)
            {
                nearSpill.transform.rotation = Quaternion.Euler(spillTilt, yaw, 0f);
                // this small light has no shadow of its own, so it must stop at a wall right in front of him
                float reach = spillRange, h = Mathf.Max(0.3f, transform.position.y);
                if (Application.isPlaying && Physics.Raycast(transform.position, flat.normalized, out var wall, spillRange, Layers.Props, QueryTriggerInteraction.Ignore)) reach = Mathf.Min(spillRange, Mathf.Sqrt((wall.distance + 0.35f) * (wall.distance + 0.35f) + h * h));
                nearSpill.range = Application.isPlaying ? Mathf.MoveTowards(nearSpill.range, reach, Time.deltaTime * 14f) : spillRange;
            }
            if (cone)
            {
                var rot = Quaternion.Euler(coneTilt, yaw, 0f); cone.transform.rotation = rot;
                if (!Application.isPlaying) return;
                if (block == null) { block = new MaterialPropertyBlock(); coneLength = Mathf.Max(0.1f, cone.GetComponent<MeshFilter>().sharedMesh.bounds.max.z * cone.transform.lossyScale.z); }
                float free = Physics.Raycast(transform.position, rot * Vector3.forward, out var stop, coneLength, Layers.Props, QueryTriggerInteraction.Ignore) ? stop.distance / coneLength : 2f;
                cut = free < cut ? free : Mathf.MoveTowards(cut, free, Time.deltaTime * 6f); block.SetFloat(CutId, cut); cone.SetPropertyBlock(block);
            }
        }
    }
}
