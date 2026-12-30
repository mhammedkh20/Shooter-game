using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BoneClan
{
    /// One small dot, nothing around it. Four tiny diagonal lines flash only when a bullet hits.
    [DefaultExecutionOrder(400)]
    public class CursorDot : MonoBehaviour
    {
        public RectTransform root, area; public Image dot, outline; public RectTransform[] ticks; public Image[] tickImages; public TMP_Text status; float mark, markLife, punch; int shots; Color now = Color.white; bool kill; int shown = -1;
        public Color DotColor => dot.color;
        void Start() { GameManager.I.HitMarker += Hit; }
        void OnDestroy() { if (GameManager.I) GameManager.I.HitMarker -= Hit; }
        void Hit(bool k) { if (kill && !k && mark > 0.1f) return; kill = k; markLife = mark = k ? 0.32f : 0.14f; }
        void LateUpdate()
        {
            bool on = GameManager.Playing && PlayerController.I && !PlayerController.I.health.Dead && (!TouchControls.On || TouchControls.Aiming && PlayerController.I.AimEnemy); if (root.gameObject.activeSelf != on) root.gameObject.SetActive(on); if (!on) return; var pc = PlayerController.I;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(area, GameInput.Now.cursor, null, out var p); root.anchoredPosition = p; bool hot = pc.AimEnemy || pc.Aiming; var c = hot ? new Color(1f, 0.36f, 0.14f) : Color.white; float a = pc.Running || pc.Rolling ? 0.45f : 1f; now = Color.Lerp(now, c, 1f - Mathf.Exp(-22f * Time.unscaledDeltaTime)); c = now; c.a = a; dot.color = c;
            if (pc.rifle.shots != shots) { shots = pc.rifle.shots; punch = 1f; } punch = Mathf.MoveTowards(punch, 0f, Time.unscaledDeltaTime * 9f); dot.rectTransform.localScale = outline.rectTransform.localScale = Vector3.one * (1f + 0.32f * punch); outline.color = new Color(0f, 0f, 0f, 0.55f * a);
            mark -= Time.unscaledDeltaTime; bool m = mark > 0f; float k = m ? mark / markLife : 0f; float r = (kill ? 15f : 11f) + (1f - k) * 3f; for (int i = 0; i < 4; i++) { if (tickImages[i].enabled != m) tickImages[i].enabled = m; if (!m) continue; float ang = (45f + 90f * i) * Mathf.Deg2Rad; ticks[i].anchoredPosition = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * r; ticks[i].sizeDelta = kill ? new Vector2(9f, 2.2f) : new Vector2(6.5f, 1.6f); var tc = kill ? new Color(1f, 0.20f, 0.14f) : Color.white; tc.a = k; tickImages[i].color = tc; }
            int s = pc.rifle.Reloading ? (TouchControls.On ? 0 : 1) : pc.rifle.Empty ? 2 : 0; if (s != shown) { shown = s; status.text = s == 1 ? "RELOADING" : s == 2 ? "NO AMMO" : ""; status.color = s == 2 ? new Color(1f, 0.36f, 0.22f) : new Color(1f, 0.78f, 0.34f); }
        }
    }
}
