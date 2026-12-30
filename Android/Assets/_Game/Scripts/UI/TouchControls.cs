using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BoneClan
{
    /// Thumbs instead of mouse and keyboard. Left thumb walks, right thumb points the rifle and fires while it is pulled.
    /// There is no cursor to steer: the direction of the thumb picks the enemy, and the hidden cursor is put on him.
    public class TouchControls : MonoBehaviour
    {
        public struct Finger { public int id; public Vector2 pos; }
#if UNITY_ANDROID || UNITY_IOS
        public static bool On => I;
#else
        public static bool On => false;
#endif
        public static TouchControls I { get; private set; }
        /// Right thumb is pulled: the dot is shown on the enemy he shoots at.
        public static bool Aiming => I && I.firing;
        /// Tests put fingers here instead of the real screen.
        public static List<Finger> Fake;

        public Canvas canvas; public RectTransform area, moveBase, moveKnob, aimBase, aimKnob; public CanvasGroup group;
        [Tooltip("Roll, reload, grenade, light, pause")] public RectTransform[] buttons; public Image[] plates; public Image lightIcon;
        [Tooltip("Degrees to each side in which the rifle finds an enemy by itself")] public float assistAngle = 15f;
        [Tooltip("Pull of the thumb (0-1) that starts firing / running")] public float fireAt = 0.35f, runAt = 0.90f;
        [Tooltip("Thumb travel for the longest grenade throw, in interface units")] public float throwTravel = 170f;

        const int Roll = 0, Reload = 1, Grenade = 2, Lamp = 3, Pause = 4; const int None = -99999;
        readonly List<Finger> now = new List<Finger>(12); readonly List<int> known = new List<int>(12);
        int moveId = None, aimId = None, throwId = None; Vector2 moveFrom, aimFrom, throwFrom, moveHome, aimHome, look = Vector2.up, throwCursor; Vector3 walk = Vector3.forward; bool running, firing; float throwUntil; readonly float[] pressed = new float[5];
        public Enemy Target { get; private set; }

        void Awake() { I = this; moveHome = moveBase.anchoredPosition; aimHome = aimBase.anchoredPosition; }
        void OnDestroy() { if (I == this) I = null; }

        float Unit => canvas.scaleFactor;                                          // screen pixels per interface unit
        Vector2 Screen2(RectTransform r) => RectTransformUtility.WorldToScreenPoint(null, r.position);

        void Collect()
        {
            now.Clear(); if (Fake != null) { now.AddRange(Fake); return; }
            var ts = Touchscreen.current;
            if (ts != null) for (int i = 0; i < ts.touches.Count; i++) { var t = ts.touches[i]; if (t.press.isPressed || t.press.wasPressedThisFrame) now.Add(new Finger { id = t.touchId.ReadValue(), pos = t.position.ReadValue() }); }
#if UNITY_EDITOR
            var m = Mouse.current; if (m != null && m.leftButton.isPressed) now.Add(new Finger { id = -5, pos = m.position.ReadValue() });
#endif
        }
        bool Find(int id, out Vector2 p) { for (int i = 0; i < now.Count; i++) if (now[i].id == id) { p = now[i].pos; return true; } p = default; return false; }

        public InputFrame Read()
        {
            Collect(); var f = new InputFrame(); bool play = GameManager.Playing && PlayerController.I && !PlayerController.I.health.Dead; float u = Unit; int button = -1;
            var k = Keyboard.current; f.pause = k != null && k.escapeKey.wasPressedThisFrame;                  // the Back key of the phone
            for (int i = 0; i < now.Count; i++)
            {
                if (known.Contains(now[i].id)) continue; f.click = true; if (!play) continue; Vector2 p = now[i].pos;
                button = Hit(p, u); if (button >= 0) { pressed[button] = 1f; if (button == Grenade && throwId == None) { throwId = now[i].id; throwFrom = p; } else if (button == Roll) f.roll = true; else if (button == Reload) f.reload = true; else if (button == Lamp) f.light = true; else if (button == Pause) f.pause = true; continue; }
                if (p.x < Screen.width * 0.45f) { if (moveId == None) { moveId = now[i].id; moveFrom = Begin(moveBase, moveHome, p, u); } }
                else if (aimId == None && p.y < Screen.height * 0.80f) { aimId = now[i].id; aimFrom = Begin(aimBase, aimHome, p, u); }
            }
            known.Clear(); for (int i = 0; i < now.Count; i++) known.Add(now[i].id);
            if (group) group.alpha = play ? 1f : 0f;
            if (!play) { moveId = aimId = throwId = None; running = firing = false; Target = null; Rest(); f.cursor = new Vector2(Screen.width, Screen.height) * 0.5f; return f; }

            // left thumb
            float r = moveBase.rect.width * 0.5f * u; Vector2 mv = Vector2.zero;
            if (moveId != None && Find(moveId, out var mp)) { mv = (mp - moveFrom) / r; if (mv.magnitude > 1.35f) moveFrom = mp - mv.normalized * 1.35f * r; } else { moveId = None; moveBase.anchoredPosition = moveHome; }
            float mm = mv.magnitude; moveKnob.anchoredPosition = Vector2.ClampMagnitude(mv, 1f) * r / u * 0.72f; mv = mm < 0.12f ? Vector2.zero : mv / mm * Mathf.InverseLerp(0.12f, 0.70f, mm); f.move = mv; running = mm > (running ? runAt - 0.12f : runAt);

            // right thumb
            float ar = aimBase.rect.width * 0.5f * u; Vector2 av = Vector2.zero; if (aimId != None && Find(aimId, out var ap)) av = (ap - aimFrom) / ar; else { aimId = None; aimBase.anchoredPosition = aimHome; }
            float am = av.magnitude; aimKnob.anchoredPosition = Vector2.ClampMagnitude(av, 1f) * ar / u * 0.72f; if (am > 0.15f) look = av / am; firing = aimId != None && am > (firing ? fireAt - 0.10f : fireAt);

            // where the hidden cursor goes
            var pc = PlayerController.I; var cam = Camera.main; Vector2 me = cam.WorldToScreenPoint(pc.transform.position + Vector3.up * pc.data.aimPlaneHeight);
            if (aimId != None && am > 0.15f) { Target = Pick(cam, me, pc); f.cursor = Target ? (Vector2)cam.WorldToScreenPoint(Target.Chest) : me + look * (Screen.height * 0.42f); }
            else
            {
                Target = null; if (mv.sqrMagnitude > 0.02f) { walk = new Vector3(mv.x, 0f, mv.y).normalized; Vector2 ahead = cam.WorldToScreenPoint(pc.transform.position + walk * 4f + Vector3.up * pc.data.aimPlaneHeight); if ((ahead - me).sqrMagnitude > 1f) look = (ahead - me).normalized; }
                f.cursor = me + look * (Screen.height * 0.30f);
            }
            f.fire = firing; f.run = running && !firing;

            // grenade: drag away from the button, let go to throw. A short tap throws at the nearest enemy.
            if (throwId != None)
            {
                bool held = Find(throwId, out var tp); if (held) throwCursor = Throw(cam, pc, (tp - throwFrom) / (throwTravel * u)); else { throwId = None; throwUntil = Time.time + 0.30f; }
                f.grenade = held; f.cursor = throwCursor; f.fire = f.run = false;
            }
            else if (Time.time < throwUntil) { f.cursor = throwCursor; f.fire = f.run = false; }

            for (int i = 0; i < buttons.Length; i++) { bool hold = i == Grenade && throwId != None; pressed[i] = hold ? 1f : Mathf.MoveTowards(pressed[i], 0f, Time.unscaledDeltaTime * 5f); buttons[i].localScale = Vector3.one * (1f - 0.10f * pressed[i]); var c = plates[i].color; c.a = 0.55f + 0.35f * pressed[i]; plates[i].color = c; }
            if (lightIcon) lightIcon.color = pc.flashlight.IsOn ? new Color(1f, 0.72f, 0.25f) : new Color(0.62f, 0.68f, 0.77f);
            return f;
        }

        void Rest() { moveKnob.anchoredPosition = aimKnob.anchoredPosition = Vector2.zero; moveBase.anchoredPosition = moveHome; aimBase.anchoredPosition = aimHome; }

        int Hit(Vector2 p, float u)
        {
            int best = -1; float d = 1f; for (int i = 0; i < buttons.Length; i++) { float m = Vector2.Distance(p, Screen2(buttons[i])) / (buttons[i].rect.width * 0.5f * u + 9f * u); if (m < d) { d = m; best = i; } }
            return best;
        }

        /// The stick comes to the thumb. A touch on its ring counts from the middle, a touch elsewhere starts there.
        Vector2 Begin(RectTransform stick, Vector2 home, Vector2 p, float u)
        {
            stick.anchoredPosition = home; Vector2 c = Screen2(stick); float r = stick.rect.width * 0.5f * u; if (Vector2.Distance(p, c) < r * 1.10f) return c;
            float edge = r * 0.8f; Vector2 to = new Vector2(Mathf.Clamp(p.x, edge, Screen.width - edge), Mathf.Clamp(p.y, edge, Screen.height - edge)); stick.anchoredPosition = home + (to - c) / u; return p;
        }

        /// The enemy that fits best to the direction of the thumb. He keeps the present one unless another fits clearly better.
        Enemy Pick(Camera cam, Vector2 me, PlayerController pc)
        {
            Enemy best = null; float score = 99f, help = Mathf.Clamp(GameInput.Sensitivity01, 0f, 2.5f);
            for (int i = 0; i < Enemy.Alives.Count; i++)
            {
                var e = Enemy.Alives[i]; if (!e.Alive || !e.OnScreen(out _)) continue; float dist = Vector3.Distance(e.transform.position, pc.transform.position); if (dist > pc.rifle.data.range) continue;
                float a = Vector2.Angle(look, (Vector2)cam.WorldToScreenPoint(e.Chest) - me); bool same = e == Target; float max = (assistAngle + 14f / Mathf.Max(1f, dist)) * help * (same ? 1.35f : 1f); if (a > max) continue;
                float s = a + dist * 0.45f + (Enemy.Clear(pc.Chest, e.Chest) ? 0f : 9f) - (same ? 5f : 0f); if (s < score) { score = s; best = e; }
            }
            return best;
        }

        Vector2 Throw(Camera cam, PlayerController pc, Vector2 v)
        {
            Vector3 from = pc.transform.position, to; float m = v.magnitude, far = pc.grenades.data.maxRange;
            if (m < 0.15f)
            {
                Enemy near = null; float d = far; for (int i = 0; i < Enemy.Alives.Count; i++) { var e = Enemy.Alives[i]; float x = Vector3.Distance(e.transform.position, from); if (x < d && e.OnScreen(out _)) { d = x; near = e; } }
                to = near ? near.transform.position : from + pc.transform.forward * 6f;
            }
            else { Vector3 d = new Vector3(v.x, 0f, v.y / Mathf.Sin(cam.transform.eulerAngles.x * Mathf.Deg2Rad)).normalized; to = from + d * Mathf.Lerp(pc.grenades.data.minRange, far, Mathf.InverseLerp(0.15f, 1f, m)); }
            to.y = 0f; return cam.WorldToScreenPoint(to);
        }
    }
}
