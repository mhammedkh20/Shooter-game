using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BoneClan
{
    public class Hud : MonoBehaviour
    {
        public CanvasGroup group; public Image[] segments; public RectTransform trail; public TMP_Text hp, wave, sub, score, combo, ammo, reserve, lightText, bannerTitle, bannerLine, grenadeText; public Image reload, grenadeRing, hurt; public Image grenadeIcon; public CanvasGroup banner;
        public Color green = new Color(0.45f, 0.95f, 0.55f), amber = new Color(1f, 0.72f, 0.25f), red = new Color(1f, 0.28f, 0.2f);
        float ammoFlash; float trailValue = 1f, hurtA, bannerT = -1f, shownScore; int lHp = -1, lWave = -1, lSub = -999, lScore = -1, lCombo = -1, lAmmo = -1, lRes = -1, lLight = -1, lGren = -1; GameManager gm;
        Color reserveColor;
        public float HurtAlpha => hurtA;

        void Start() { gm = GameManager.I; gm.waves.Announced += Banner; gm.waves.Cleared += Cleared; PlayerController.I.health.Hurt += Hurt; gm.Changed += Changed; reserveColor = reserve.color; Changed(gm.State); banner.alpha = 0f; hurt.color = Color.clear; }
        void OnDestroy() { if (gm) { gm.waves.Announced -= Banner; gm.waves.Cleared -= Cleared; gm.Changed -= Changed; } }
        void Changed(GameState s) { group.alpha = s == GameState.Playing || s == GameState.Paused ? 1f : 0f; }
        void Hurt(float v) { hurtA = Mathf.Min(0.085f, hurtA + 0.03f + v * 0.0025f); }
        void Banner(int w, string line) { bannerTitle.text = "WAVE " + w.ToString("00"); bannerLine.text = line; bannerT = 0f; }
        void Cleared(int reward) { bannerTitle.text = "WAVE CLEAR"; bannerLine.text = "+" + reward + "   +25 HP   +60 AMMO"; bannerT = 0f; }

        void Update()
        {
            var p = PlayerController.I; if (!p) return; float dt = Time.unscaledDeltaTime, f = p.health.Fraction;
            trailValue = f > trailValue ? f : Time.time - p.health.LastHit > 0.45f ? Mathf.MoveTowards(trailValue, f, dt * 0.55f) : trailValue; trail.anchorMin = new Vector2(Mathf.Min(f, trailValue), 0f); trail.anchorMax = new Vector2(trailValue, 1f); var c = f > 0.55f ? green : f > 0.28f ? amber : red; float seg = f * segments.Length;
            for (int k = 0; k < segments.Length; k++) { var sc = c; sc.a = Mathf.Clamp01(seg - k); segments[k].color = sc; }
            int v = Mathf.CeilToInt(p.health.Health); if (v != lHp) { lHp = v; hp.text = v.ToString(); }
            float base_ = f < 0.28f && !p.health.Dead ? 0.030f + 0.014f * Mathf.Sin(Time.unscaledTime * 4f) : 0f; hurtA = Mathf.MoveTowards(hurtA, base_, dt * 0.22f); hurt.color = new Color(0.78f, 0.05f, 0.04f, Mathf.Min(0.085f, hurtA));      // blended in linear light: 0.085 looks like about 30 %
           
            var w = gm.waves; int wv = w.Wave == 0 ? 0 : w.Wave; if (wv != lWave) { lWave = wv; wave.text = wv == 0 ? "STANDBY" : "WAVE " + wv.ToString("00"); } int s = w.Break ? -Mathf.CeilToInt(w.NextIn) - 1 : w.Hostiles; if (s != lSub) { lSub = s; sub.text = w.Break ? "NEXT WAVE IN <color=#FFB840>" + (-s - 1) + "</color>" : "HOSTILES <color=#FFB840>" + s + "</color>"; }
            shownScore = Mathf.MoveTowards(shownScore, gm.Score, Mathf.Max(60f, (gm.Score - shownScore) * 9f) * dt); int sc2 = Mathf.RoundToInt(shownScore); if (sc2 != lScore) { lScore = sc2; score.text = sc2.ToString("000000"); } int cb = gm.ComboLeft > 0f && gm.Combo > 1.01f ? Mathf.RoundToInt(gm.Combo * 100f) : 0; if (cb != lCombo) { lCombo = cb; combo.text = cb == 0 ? "" : "COMBO x" + (cb / 100f).ToString("0.00"); }
            var r = p.rifle; if (r.Ammo != lAmmo) { lAmmo = r.Ammo; ammo.text = r.Ammo.ToString(); ammo.color = r.Ammo <= 7 ? red : new Color(0.95f, 0.95f, 0.93f); } if (r.Reserve != lRes) { if (r.Reserve > lRes && lRes >= 0) ammoFlash = 1f; lRes = r.Reserve; reserve.text = "/ " + r.Reserve; } reload.fillAmount = r.Reloading ? r.ReloadProgress : 0f; if (ammoFlash >= 0f) { ammoFlash -= dt * 1.6f; float af = Mathf.Clamp01(ammoFlash); reserve.color = Color.Lerp(reserveColor, amber, af); reserve.rectTransform.localScale = Vector3.one * (1f + 0.18f * af); }
            int l = p.flashlight.IsOn ? 1 : 0; if (lightText && l != lLight) { lLight = l; lightText.text = l == 1 ? "<color=#F2F0E6>F</color>  LIGHT <color=#FFB840>ON</color>" : "<color=#F2F0E6>F</color>  LIGHT <color=#7C8798>OFF</color>"; }
            float cd = p.grenades.Cooldown01; grenadeRing.fillAmount = 1f - cd; bool ready = cd <= 0f; grenadeRing.color = ready ? amber : new Color(0.62f, 0.67f, 0.75f, 0.9f); grenadeIcon.color = new Color(1f, 1f, 1f, ready ? 0.95f : 0.35f); int g = ready ? 0 : Mathf.CeilToInt(p.grenades.CooldownLeft); if (g != lGren) { lGren = g; grenadeText.text = g == 0 ? "" : g.ToString(); }
            if (bannerT >= 0f) { bannerT += dt; banner.alpha = !GameManager.Playing ? 0f : Mathf.Clamp01(bannerT / 0.25f) * Mathf.Clamp01((2.9f - bannerT) / 0.6f); bannerTitle.characterSpacing = Mathf.Lerp(34f, 22f, Mathf.Clamp01(bannerT / 0.6f)); if (bannerT > 2.9f) { bannerT = -1f; banner.alpha = 0f; } }
        }
    }
}
