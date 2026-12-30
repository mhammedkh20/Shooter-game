using UnityEngine;

namespace BoneClan
{
    /// Keeps the interface away from the camera hole and the round corners of the phone.
    public class SafeArea : MonoBehaviour
    {
        Rect last; int w, h; void OnEnable() { last = default; Update(); }
        void Update()
        {
            var s = Screen.safeArea; if (s == last && w == Screen.width && h == Screen.height || Screen.width < 1 || Screen.height < 1) return; last = s; w = Screen.width; h = Screen.height;
            var r = (RectTransform)transform; r.anchorMin = new Vector2(s.xMin / w, 0f); r.anchorMax = new Vector2(s.xMax / w, 1f); r.offsetMin = r.offsetMax = Vector2.zero;
        }
    }
}

