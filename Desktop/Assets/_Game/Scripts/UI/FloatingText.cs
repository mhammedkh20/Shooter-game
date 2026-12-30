using TMPro;
using UnityEngine;

namespace BoneClan
{
    /// Small damage numbers and score, pooled.
    public class FloatingText : MonoBehaviour
    {
        static FloatingText i; public TMP_Text template; public RectTransform area; struct Item { public TMP_Text t; public Vector3 at; public float age, life, size, dx; public Color c; } Item[] items; int next; Camera cam; static readonly string[] digits = new string[400];
        void Awake() { i = this; items = new Item[36]; for (int k = 0; k < items.Length; k++) { var t = Instantiate(template, area); t.gameObject.SetActive(true); t.enabled = false; items[k].t = t; } template.gameObject.SetActive(false); }
        void OnDestroy() { if (i == this) i = null; }
        public static void Number(int n, Vector3 at, bool strong) { n = Mathf.Clamp(n, 0, 399); Show(digits[n] ?? (digits[n] = n.ToString()), at, strong ? new Color(1f, 0.78f, 0.34f) : new Color(0.94f, 0.95f, 0.97f), strong ? 0.95f : 0.8f); }
        public static void Show(string s, Vector3 at, Color c, float size) { if (!i) return; ref var it = ref i.items[i.next]; i.next = (i.next + 1) % i.items.Length; it.t.text = s; it.t.enabled = true; it.at = at; it.age = 0f; it.life = 0.7f; it.c = c; it.size = size; it.dx = Random.Range(-14f, 14f); i.Place(ref it); }      // placed at once, or it would flash in the middle of the screen for one frame
        void Place(ref Item it)
        {
            if (!cam) cam = Camera.main; if (!cam) return; float a = it.age / it.life; if (a >= 1f) { it.t.enabled = false; return; }
            Vector3 s = cam.WorldToScreenPoint(it.at); if (s.z < 0f) { it.t.enabled = false; return; } RectTransformUtility.ScreenPointToLocalPointInRectangle(area, s, null, out var p); it.t.rectTransform.anchoredPosition = p + new Vector2(it.dx * a, 14f + 34f * (1f - (1f - a) * (1f - a))); it.t.fontSize = 19f * it.size; var c = it.c; c.a = a < 0.55f ? 1f : 1f - (a - 0.55f) / 0.45f; it.t.color = c;
        }
        void LateUpdate()
        {
            if (!cam) cam = Camera.main; if (!cam) return;
            for (int k = 0; k < items.Length; k++)
            {
                ref var it = ref items[k]; if (!it.t.enabled) continue; it.age += Time.deltaTime; Place(ref it);
            }
        }
    }
}
