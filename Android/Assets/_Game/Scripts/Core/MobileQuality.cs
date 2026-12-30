using TMPro;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace BoneClan
{
    /// Every phone is different: starts at a safe picture size and makes it a little smaller when the phone cannot hold 60 pictures per second.
    public class MobileQuality : MonoBehaviour
    {
        public TMP_Text label; public float start = 0.80f, least = 0.55f, most = 0.90f; static float scale; static bool simple; float sum, worst, good, ceiling = 1f; int n, slow; UniversalRenderPipelineAsset rp;
        void Start()
        {
            Screen.sleepTimeout = SleepTimeout.NeverSleep; rp = UniversalRenderPipeline.asset; if (scale <= 0f) scale = start; Apply();
        }
        void Apply()
        {
            if (Application.isEditor) return; rp.renderScale = scale; if (simple && PlayerController.I) PlayerController.I.flashlight.mainBeam.shadows = LightShadows.None;
        }
        void Update()
        {
            float dt = Time.unscaledDeltaTime; sum += dt; n++; if (sum < 1f) return; float ms = sum / n * 1000f; if (label) label.SetText("{0} FPS  {1}%", Mathf.RoundToInt(1000f / ms), Mathf.RoundToInt(scale * 100f)); sum = 0f; n = 0;
            if (!GameManager.Playing) { slow = 0; good = 0f; return; }
            if (ms > 17.8f) { good = 0f; if (++slow < 2) return; slow = 0; if (scale > least + 0.001f) { ceiling = scale - 0.01f; scale = Mathf.Max(least, scale - (ms > 22f ? 0.12f : 0.06f)); Apply(); } else if (!simple && ms > 20f) { simple = true; Apply(); } }
            else { slow = 0; if (++good > 12f && scale + 0.05f <= Mathf.Min(most, ceiling)) { good = 0f; scale += 0.05f; Apply(); } }
        }
    }
}
