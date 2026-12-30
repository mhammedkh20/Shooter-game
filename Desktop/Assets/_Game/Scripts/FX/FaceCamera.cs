using UnityEngine;

namespace BoneClan
{
    /// Keeps a small glow sprite turned toward the camera.
    [DefaultExecutionOrder(350)]
    public class FaceCamera : MonoBehaviour { [Tooltip("metres in front of its parent, toward the camera")] public float toward; static Camera cam; void LateUpdate() { if (!cam) cam = Camera.main; if (!cam) return; transform.rotation = cam.transform.rotation; if (toward > 0f) transform.position = transform.parent.position - cam.transform.forward * toward; } }
}
