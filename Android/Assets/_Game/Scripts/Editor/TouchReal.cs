using System.Collections;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using TP = UnityEngine.InputSystem.TouchPhase;

namespace BoneClan.EditorTools
{
    /// Real touch-screen events through the input system while the game runs at normal speed: title, both thumbs, every menu button.
    public static class TouchReal
    {
        public static string Result = ""; public static bool Done = true; static IEnumerator run; static Touchscreen ts; static int nid = 1; static readonly StringBuilder sb = new StringBuilder(); static double until; static int frame;
        static InputSettings.BackgroundBehavior oldB; static InputSettings.EditorInputBehaviorInPlayMode oldE;
        public static void Go()
        {
            Done = false; sb.Clear(); Result = ""; nid = 1; GameInput.Override = null; TouchControls.Fake = null; var S = InputSystem.settings; oldB = S.backgroundBehavior; oldE = S.editorInputBehaviorInPlayMode; S.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus; S.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            ts = InputSystem.AddDevice<Touchscreen>("TestTouch"); EditorApplication.isPaused = false; run = Steps(); EditorApplication.update += Tick;
        }
        static void Tick()
        {
            if (Time.unscaledTimeAsDouble < until || Time.frameCount < frame) return; bool more; try { more = run.MoveNext(); } catch (System.Exception e) { sb.AppendLine("STOPPED: " + e); more = false; }
            Result = sb.ToString(); if (more) { until = Time.unscaledTimeAsDouble + (float)run.Current; frame = Time.frameCount + 4; return; }
            EditorApplication.update -= Tick; InputSystem.RemoveDevice(ts); InputSystem.settings.backgroundBehavior = oldB; InputSystem.settings.editorInputBehaviorInPlayMode = oldE; Done = true;
        }
        static void Ev(int id, Vector2 p, TP ph) => InputSystem.QueueStateEvent(ts, new TouchState { touchId = id, phase = ph, position = p, pressure = 1f });
        static Vector2 At(Component c) { var r = (RectTransform)c.transform; return r.TransformPoint(r.rect.center); }
        static string St => GameManager.I.State.ToString();
        static void Say(bool ok, string s) => sb.AppendLine((ok ? "OK   " : "FAIL ") + s);
        static Menus M => Object.FindFirstObjectByType<Menus>();

        static IEnumerator Steps()
        {
            yield return 0.8f; bool title = St == "Title"; Ev(++nid, new Vector2(1170, 540), TP.Began); yield return 0.08f; Ev(nid, new Vector2(1170, 540), TP.Ended); yield return 0.2f; Say(title && St == "Playing", "tap on the title -> " + St);
            var T = TouchControls.I; var P = PlayerController.I; P.health.immortal = true; Vector2 m = At(T.moveBase), a = At(T.aimBase); int s0 = P.rifle.shots;
            Ev(101, m, TP.Began); yield return 0.05f; Ev(101, m + new Vector2(-155, 0), TP.Moved); yield return 0.5f; Say(P.Velocity.x < -7f && P.rifle.shots == s0, "left finger to its edge: speed " + P.Velocity.ToString("F1") + ", shots " + (P.rifle.shots - s0));
            Ev(102, a, TP.Began); yield return 0.05f; Ev(102, a + new Vector2(0, 150), TP.Moved); yield return 0.6f; int s1 = P.rifle.shots - s0; Say(s1 > 3 && P.Velocity.x < -3f && P.transform.forward.z > 0.9f, "both fingers: speed " + P.Velocity.ToString("F1") + ", shots " + s1 + ", faces " + P.transform.forward.ToString("F1"));
            Ev(101, m, TP.Ended); Ev(102, a, TP.Ended); yield return 0.1f; s0 = P.rifle.shots; yield return 0.4f; Say(P.Velocity.magnitude < 0.1f && P.rifle.shots == s0, "both up: speed " + P.Velocity.ToString("F1") + ", more shots " + (P.rifle.shots - s0));
            foreach (int again in new[] { 1, 2 }) { Ev(++nid, At(T.buttons[4]), TP.Began); yield return 0.08f; Ev(nid, At(T.buttons[4]), TP.Ended); yield return 0.2f; string p1 = St;
                if (again == 1)
                {
                    var mn = M; Vector2 h = At(mn.sensitivity.handleRect); float v0 = mn.sensitivity.value; Ev(++nid, h, TP.Began); yield return 0.05f; for (int k = 1; k < 6; k++) { Ev(nid, h + new Vector2(20f * k, 0), TP.Moved); yield return 0.03f; } Ev(nid, h + new Vector2(100, 0), TP.Ended); yield return 0.1f; Say(mn.sensitivity.value > v0 + 0.1f, "slider AIM HELP " + v0.ToString("F2") + " -> " + mn.sensitivity.value.ToString("F2")); mn.sensitivity.value = 1f;
                    Ev(++nid, At(mn.resume), TP.Began); yield return 0.08f; Ev(nid, At(mn.resume), TP.Ended); yield return 0.2f; Say(p1 == "Paused" && St == "Playing", "pause button -> " + p1 + ", RESUME -> " + St);
                }
                else { GameManager.I.AddScore(50); var r = At(M.restart); Ev(++nid, r, TP.Began); yield return 0.08f; Ev(nid, r, TP.Ended); yield return 1.2f; Say(p1 == "Paused" && St == "Playing" && GameManager.I.Score == 0, "pause button -> " + p1 + ", RESTART -> " + St + ", score " + GameManager.I.Score); }
            }
            P = PlayerController.I; P.health.immortal = false; var hurt = new DamageInfo { amount = 9999, kind = DamageKind.Bite, direction = Vector3.forward, normal = Vector3.up, point = P.Chest, origin = P.transform.position + Vector3.forward }; P.health.TakeDamage(hurt); for (int k = 0; k < 60 && St != "GameOver"; k++) yield return 0.1f; yield return 0.6f; string over = St; TestKit.Shot("Captures/phone_over.png", true, 2340, 1080);
            var rd = At(M.redeploy); Ev(++nid, rd, TP.Began); yield return 0.08f; Ev(nid, rd, TP.Ended); yield return 1.2f; Say(over == "GameOver" && St == "Playing" && !PlayerController.I.health.Dead, "dead -> " + over + ", REDEPLOY -> " + St);
        }
    }
}
