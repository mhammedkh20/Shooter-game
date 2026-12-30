using UnityEngine;
using UnityEngine.UI;

namespace BoneClan
{
    /// Thin health bars above enemies: after a hit, or while the dot is on them. Fade after 3.5 s.
    public class EnemyBars : MonoBehaviour
    {
        public RectTransform template, area; public float showTime = 3.5f; struct Bar { public RectTransform r; public Image back, fill; public Enemy e; } Bar[] bars; Camera cam; public int Visible { get; private set; }
        void Awake() { bars = new Bar[40]; for (int k = 0; k < bars.Length; k++) { var r = Instantiate(template, area); bars[k].r = r; bars[k].back = r.GetComponent<Image>(); bars[k].fill = r.GetChild(0).GetComponent<Image>(); r.gameObject.SetActive(false); } template.gameObject.SetActive(false); }
        void LateUpdate()
        {
            if (!cam) cam = Camera.main; if (!cam) return; var pc = PlayerController.I; if (pc && pc.AimEnemy && GameManager.Playing) pc.AimEnemy.ShowBar(); int n = 0; var all = Enemy.Alives;
            for (int k = 0; k < all.Count && n < bars.Length; k++)
            {
                var e = all[k]; float age = Time.time - e.LastShown; if (age > showTime) continue; Vector3 s = cam.WorldToScreenPoint(e.BarPoint); if (s.z < 0f || s.y > Screen.height * 0.90f && Mathf.Abs(s.x - Screen.width * 0.5f) < Screen.width * 0.09f) continue;   // never over the wave text
                ref var b = ref bars[n++]; if (!b.r.gameObject.activeSelf) b.r.gameObject.SetActive(true);
                RectTransformUtility.ScreenPointToLocalPointInRectangle(area, s, null, out var p); b.r.anchoredPosition = p; float a = Mathf.Clamp01((showTime - age) / 0.6f); var c = e.Elite ? new Color(1f, 0.24f, 0.18f) : e.data.barColor; c.a = a; b.fill.color = c; b.back.color = new Color(0.02f, 0.03f, 0.05f, 0.62f * a); b.r.sizeDelta = new Vector2(e.Elite ? 84f : e.data.kind == EnemyKind.Robot ? 70f : 50f, 6f); b.fill.rectTransform.anchorMax = new Vector2(Mathf.Clamp01(e.Health / e.MaxHealth), 1f);
            }
            for (int k = n; k < bars.Length && bars[k].r.gameObject.activeSelf; k++) bars[k].r.gameObject.SetActive(false); Visible = n;
        }
    }
}
