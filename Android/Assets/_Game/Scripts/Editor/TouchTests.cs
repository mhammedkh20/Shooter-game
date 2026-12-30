using System.Collections.Generic;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    /// Fake fingers on the real buttons.
    public static class TouchTests
    {
        static PlayerController P => PlayerController.I; static TouchControls T => TouchControls.I; static WaveManager W => GameManager.I.waves; static readonly List<TouchControls.Finger> F = new List<TouchControls.Finger>();
        static string N(float v) => v.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture); static string Ok(bool b) => b ? "OK   " : "FAIL ";
        static Vector2 At(RectTransform r) => RectTransformUtility.WorldToScreenPoint(null, r.position);
        static void Put(int id, Vector2 p) { Lift(id); F.Add(new TouchControls.Finger { id = id, pos = p }); }
        static void Lift(int id) => F.RemoveAll(x => x.id == id);
        static float R(RectTransform b) => b.rect.width * 0.5f * T.canvas.scaleFactor;
        static void Fresh(bool waves = false) { F.Clear(); Tests.Fresh(waves); GameInput.Override = null; TouchControls.Fake = F; TestKit.Step(2); P.health.immortal = true; }
        static void Down(int id, RectTransform b) { Put(id, At(b)); TestKit.Step(1); }
        static void Pull(int id, RectTransform b, Vector2 c, Vector2 dir, float k) => Put(id, c + dir * (k * R(b)));

        public static string Controls()
        {
            TestKit.Begin(); PlayModeWindow.SetViewType(PlayModeWindow.PlayModeViewTypes.GameView); PlayModeWindow.SetCustomRenderingResolution(2340, 1080, "Phone"); TestKit.Step(3); var s = new StringBuilder();
            // title: a tap starts the game
            F.Clear(); Fresh(); s.AppendLine("screen " + Camera.main.pixelWidth + "x" + Camera.main.pixelHeight + ", unit " + N(T.canvas.scaleFactor) + ", controls on " + TouchControls.On);
            // walk and run
            foreach (var (d, k, run) in new[] { (Vector2.right, 0.6f, false), (new Vector2(-0.6f, 0.8f), 1f, true), (Vector2.down, 1f, true) })
            {
                Fresh(); P.Teleport(Vector3.zero); Vector2 c = At(T.moveBase); Down(1, T.moveBase); Pull(1, T.moveBase, c, d, k); TestKit.Run(0.7f); Vector3 v = P.Velocity; float off = Vector2.Angle(d, new Vector2(v.x, v.z)); float look = Vector3.Angle(P.transform.forward, new Vector3(d.x, 0, d.y));
                Lift(1); TestKit.Run(0.4f); s.AppendLine(Ok(off < 3f && P.Velocity.magnitude < 0.1f && (run ? v.magnitude > 7f : v.magnitude < 4.5f && v.magnitude > 2f)) + "left thumb " + d + " x" + k + ": " + N(v.magnitude) + " m/s, " + N(off) + " deg off, looks " + N(look) + " deg off, after letting go " + N(P.Velocity.magnitude));
            }
            // aim: one soldier all around him, thumb direction with an error
            foreach (float err in new[] { 0f, 8f, 16f, 40f })
            {
                int hit = 0, all = 0, wrong = 0, shots = 0; Fresh(); Enemy.Hold = true;
                for (int a = 0; a < 360; a += 45)
                {
                    foreach (var o in new List<Enemy>(Enemy.Alives)) Pool.Release(o.gameObject); P.Teleport(Vector3.zero); P.rifle.SetAmmo(30, 120); var e = W.Extra(W.soldier, Quaternion.Euler(0, a, 0) * Vector3.forward * 4f); TestKit.Run(0.25f); Vector2 dir = ((Vector2)Camera.main.WorldToScreenPoint(e.Chest) - (Vector2)Camera.main.WorldToScreenPoint(P.transform.position + Vector3.up * 1.3f)).normalized; dir = Quaternion.Euler(0, 0, err) * dir;
                    Vector2 c = At(T.aimBase); int n0 = P.rifle.shots; float h0 = e.Health; Down(2, T.aimBase); Pull(2, T.aimBase, c, dir, 0.8f); TestKit.Run(0.55f); all++; shots += P.rifle.shots - n0; if (!e.Alive || e.Health < h0) hit++; Lift(2); int n1 = P.rifle.shots; TestKit.Step(2); n1 = P.rifle.shots; TestKit.Run(0.3f); if (P.rifle.shots != n1) wrong++;
                }
                Enemy.Hold = false; s.AppendLine(Ok(err > 20f ? hit <= 1 : hit == all && wrong == 0) + "thumb " + err + " deg beside the enemy: hit in " + hit + " of " + all + " directions, " + shots + " shots, kept firing after letting go " + wrong);
            }
            // two enemies: the thumb chooses
            { Fresh(); Enemy.Hold = true; P.Teleport(Vector3.zero); var a = W.Extra(W.soldier, new Vector3(3, 0, 0)); var b = W.Extra(W.soldier, new Vector3(-5, 0, 0)); TestKit.Run(0.2f); Vector2 c = At(T.aimBase); Down(2, T.aimBase); Pull(2, T.aimBase, c, Vector2.left, 0.8f); TestKit.Run(0.1f); bool l = T.Target == b; Pull(2, T.aimBase, c, Vector2.right, 0.8f); TestKit.Run(0.1f); s.AppendLine(Ok(l && T.Target == a) + "far enemy on the left chosen, then the near one on the right"); Enemy.Hold = false; }
            // both thumbs
            { Fresh(); P.Teleport(Vector3.zero); P.rifle.SetAmmo(30, 90); Vector2 cm = At(T.moveBase), ca = At(T.aimBase); Down(1, T.moveBase); Down(2, T.aimBase); Pull(1, T.moveBase, cm, Vector2.left, 1f); TestKit.Run(0.5f); bool ran = P.Running; Pull(2, T.aimBase, ca, Vector2.right, 0.9f); int n = P.rifle.shots; TestKit.Run(0.6f); int f = P.rifle.shots - n; float v = P.Velocity.x, look = Vector3.Angle(P.transform.forward, Vector3.right); bool stop = !P.Running; Lift(2); TestKit.Run(0.5f); s.AppendLine(Ok(ran && f > 3 && v < -4f && look < 12f && stop && P.Running) + "runs left, then walks left " + N(-v) + " m/s and fires right (" + f + " shots, looks " + N(look) + " deg off), runs on after letting go " + P.Running); Lift(1); }
            // buttons
            { Fresh(); P.Teleport(Vector3.zero); P.rifle.SetAmmo(5, 90); Down(3, T.buttons[0]); bool roll = P.Rolling; Lift(3); TestKit.Run(1.2f); Down(3, T.buttons[1]); bool re = P.rifle.Reloading; Lift(3); TestKit.Run(1.3f); bool full = P.rifle.Ammo == 30; bool lamp = P.flashlight.IsOn; Down(3, T.buttons[3]); bool sw = P.flashlight.IsOn != lamp; Lift(3); TestKit.Step(3); Down(3, T.buttons[3]); Lift(3); TestKit.Step(2); Down(3, T.buttons[4]); bool pa = GameManager.I.State == GameState.Paused; Lift(3); TestKit.Step(2); GameManager.I.Resume(); TestKit.Step(2); s.AppendLine(Ok(roll && re && full && sw && pa) + "roll " + roll + ", reload " + re + " full " + full + ", light " + sw + ", pause " + pa); }
            // grenade: drag, look where it lands
            foreach (var (d, k) in new[] { (Vector2.left, 0.5f), (new Vector2(-0.7f, 0.7f), 0.8f), (Vector2.up, 0.4f), (Vector2.zero, 0f) })
            {
                Fresh(); Enemy.Hold = true; P.Teleport(new Vector3(0, 0, -2)); var e = W.Extra(W.soldier, new Vector3(-5, 0, 2)); TestKit.Run(0.2f); Vector2 c = At(T.buttons[2]); Down(4, T.buttons[2]); Put(4, c + d * (k * T.throwTravel * T.canvas.scaleFactor)); TestKit.Run(0.5f); Vector3 mark = P.grenades.Target; Vector2 sd = (Vector2)Camera.main.WorldToScreenPoint(mark) - (Vector2)Camera.main.WorldToScreenPoint(P.transform.position); int n = GrenadeProjectile.Count; Lift(4); int g = 0; while (GrenadeProjectile.Count == n && g++ < 300) TestKit.Step(1); float miss = Vector2.Distance(new Vector2(mark.x, mark.z), new Vector2(GrenadeProjectile.LastExplosion.x, GrenadeProjectile.LastExplosion.z)); float off = k > 0 ? Vector2.Angle(sd, d) : Vector3.Distance(mark, e.transform.position); Enemy.Hold = false;
                s.AppendLine(Ok(GrenadeProjectile.Count > n && miss < 0.6f && off < 12f) + "grenade " + d + " x" + k + ": marker " + N(Vector3.Distance(mark, P.transform.position)) + " m away, " + N(off) + (k > 0 ? " deg off the thumb" : " m from the enemy (short tap)") + ", exploded " + N(miss) + " m from it");
            }
            // finger 1 up while finger 2 stays; a touch in the sky area does nothing bad
            { Fresh(); Vector2 ca = At(T.aimBase); Down(1, T.moveBase); Down(2, T.aimBase); Pull(2, T.aimBase, ca, Vector2.up, 0.9f); TestKit.Run(0.3f); Lift(1); TestKit.Run(0.2f); bool still = TouchControls.Aiming; Lift(2); TestKit.Step(2); s.AppendLine(Ok(still && !TouchControls.Aiming) + "one thumb up, the other goes on"); }
            F.Clear(); return s.ToString();
        }

        /// A bot that only has two thumbs plays real waves. Its right thumb is up to 9 degrees off.
        public static string Play(int waves, float seconds)
        {
            Fresh(true); P.health.immortal = false; int seen = 0, outside = 0; Enemy.ShotLog = (e, v) => { seen++; if (!e.OnScreen(out _)) outside++; }; Vector2 cm = At(T.moveBase), ca = At(T.aimBase); float t0 = Time.time, dmg; var rnd = new System.Random(4); float err = 0, next = 0; int shot = 0; Down(1, T.moveBase);
            TestKit.Run(seconds, () =>
            {
                if (P.health.Dead || W.Wave > waves) return; if (Time.time > next) { next = Time.time + 0.3f; err = (float)rnd.NextDouble() * 18f - 9f; } Enemy b = null; float d = 99; foreach (var e in Enemy.Alives) { float m = Vector3.Distance(e.transform.position, P.transform.position); if (m < d && e.OnScreen(out _)) { d = m; b = e; } }
                float a = (Time.time - t0) * 0.5f; Vector3 to = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 7f - P.transform.position; if (b && d < 5f) to = P.transform.position - b.transform.position; Vector2 mv = new Vector2(to.x, to.z).normalized; Pull(1, T.moveBase, cm, mv, 1f);
                if (b) { Vector2 dir = ((Vector2)Camera.main.WorldToScreenPoint(b.Chest) - (Vector2)Camera.main.WorldToScreenPoint(P.transform.position + Vector3.up * 1.3f)).normalized; Pull(2, T.aimBase, ca, Quaternion.Euler(0, 0, err) * dir, 0.85f); if (shot < 4 && d < 8f && Time.time - t0 > 6f + shot * 7f) { TestKit.Shot("Captures/touch_" + shot++ + ".png", true, 2340, 1080); } } else Lift(2);
            });
            dmg = P.health.damageTaken; Enemy.ShotLog = null; string r = "touch bot: wave " + W.Wave + " after " + N(Time.time - t0) + " s, kills " + GameManager.I.TotalKills + ", score " + GameManager.I.Score + ", health " + N(P.health.Health) + (P.health.Dead ? " DEAD" : "") + ", damage taken " + N(dmg) + ", enemy shots " + seen + ", from outside the picture " + outside; F.Clear(); return r;
        }
    }
}
// phone version
