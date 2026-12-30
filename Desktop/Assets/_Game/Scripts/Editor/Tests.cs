using System.Linq;
using System.Collections.Generic;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace BoneClan.EditorTools
{
    /// Measured play tests (Play Mode). Every method returns a short report with numbers.
    public static class Tests
    {
        static PlayerController P => PlayerController.I; static WaveManager W => GameManager.I.waves;
        static float F(float v) => Mathf.Round(v * 100f) / 100f;

        public static void Fresh(bool waves = false)
        {
            TestKit.Hand = new InputFrame { cursor = new Vector2(Screen.width * 0.5f, Screen.height * 0.6f) }; Enemy.Hold = false; Enemy.ShotLog = null; Time.captureFramerate = 60;
            GameManager.I.Restart(); TestKit.Step(4); if (GameManager.I.State == GameState.Title) GameManager.I.Deploy(); if (!waves) TestKit.NoWaves(); TestKit.Step(3); P.health.immortal = false;
        }
        static void Dark(System.Action a) { var c = Camera.main; int m = c.cullingMask; c.cullingMask = 0; try { a(); } finally { if (Camera.main) Camera.main.cullingMask = m; } }
        static void Clear() { foreach (var e in new List<Enemy>(Enemy.Alives)) Pool.Release(e.gameObject); }
        /// Turns every cover prop off except one, and returns them.
        static List<GameObject> Only(CoverProp keep) { var off = new List<GameObject>(); foreach (var c in Object.FindObjectsByType<CoverProp>(FindObjectsSortMode.None)) if (c != keep && c.protects) { c.gameObject.SetActive(false); off.Add(c.gameObject); } Physics.SyncTransforms(); return off; }

        // ------------------------------------------------------------ flashlight
        public static string Flashlight()
        {
            var sb = new StringBuilder(); Fresh(); var off = Only(null); var cam = Camera.main;
            foreach (var dir in new[] { Vector3.forward, Vector3.right, Vector3.back, new Vector3(-1, 0, 0.6f).normalized })
            {
                P.Teleport(new Vector3(1.2f, 0, -1.3f)); TestKit.Run(0.8f, () => TestKit.Point(P.transform.position + dir * 5f)); P.flashlight.SetOn(true); TestKit.Step(2); var on = Grab(cam); P.flashlight.SetOn(false); TestKit.Step(1); var no = Grab(cam); P.flashlight.SetOn(true);
                // light added on the floor, averaged over a strip 0.5 m wide
                var add = new List<float>(); for (float d = 0.1f; d < 8f; d += 0.1f) { float s = 0; int n = 0; for (int k = -2; k <= 2; k++) { Vector3 w = P.transform.position + dir * d + Vector3.Cross(Vector3.up, dir) * (k * 0.12f); var v = cam.WorldToViewportPoint(w); if (v.x < 0 || v.x > 1 || v.y < 0 || v.y > 1) continue; int x = (int)(v.x * (on.width - 1)), y = (int)(v.y * (on.height - 1)); s += on.GetPixel(x, y).grayscale - no.GetPixel(x, y).grayscale; n++; } if (n > 0) add.Add(s / n); }
                float max = 0; foreach (var a in add) max = Mathf.Max(max, a); int first = add.FindIndex(a => a > max * 0.25f), last = add.FindLastIndex(a => a > max * 0.25f); float dip = 0; for (int i = first + 3; i < last - 3; i++) { float l = 0, r = 0; for (int k = first; k < i; k++) l = Mathf.Max(l, add[k]); for (int k = i; k < last; k++) r = Mathf.Max(r, add[k]); dip = Mathf.Max(dip, (Mathf.Min(l, r) - add[i]) / max); }
                sb.AppendLine("beam " + dir.ToString("F1") + ": light on the floor starts " + F(0.1f + first * 0.1f) + " m from the feet, ends " + F(0.1f + last * 0.1f) + " m, strongest +" + (int)(max * 255) + ", biggest dip inside " + (int)(dip * 100) + "%"); Object.DestroyImmediate(on); Object.DestroyImmediate(no);
            }
            foreach (var o in off) o.SetActive(true); return sb.ToString();
        }
        static Texture2D Grab(Camera cam, int w = 1280, int h = 720)
        {
            var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var old = cam.targetTexture; cam.targetTexture = rt; cam.Render(); RenderTexture.active = rt; var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); RenderTexture.active = null; cam.targetTexture = old; RenderTexture.ReleaseTemporary(rt); return t;
        }

        // ------------------------------------------------------------ grenade
        public static string Grenade(int throws = 10)
        {
            var sb = new StringBuilder(); Fresh(); P.health.immortal = true; float worst = 0; int inside = 0;
            Dark(() =>
            {
                var rnd = new System.Random(7); for (int i = 0; i < throws; i++)
                {
                    Vector3 from = Vector3.zero, to = Vector3.zero; for (int g = 0; g < 400; g++) { from = new Vector3((float)rnd.NextDouble() * 26 - 13, 0, (float)rnd.NextDouble() * 26 - 13); float a = (float)rnd.NextDouble() * 360, d = Mathf.Lerp(2f, 14f, i / (throws - 1f)); to = from + Quaternion.Euler(0, a, 0) * Vector3.forward * d; if (Mathf.Abs(to.x) < 18 && Mathf.Abs(to.z) < 18 && !Physics.CheckSphere(from + Vector3.up, 0.8f, Layers.Props) && !Physics.CheckSphere(to + Vector3.up * 0.7f, 1.0f, Layers.Props)) break; }
                    P.Teleport(from); TestKit.Run(0.45f, () => TestKit.Point(to)); TestKit.Hand.grenade = true; TestKit.Run(1.1f, () => TestKit.Point(to)); Vector3 marker = P.grenades.marker.position; int n0 = GrenadeProjectile.Count; TestKit.Hand.grenade = false; int guard = 0; while (GrenadeProjectile.Count == n0 && guard++ < 400) TestKit.Step(1);
                    Vector3 e = GrenadeProjectile.LastExplosion - marker; e.y = 0; worst = Mathf.Max(worst, e.magnitude); if (e.magnitude <= 0.3f) inside++; sb.Append(F(Vector3.Distance(from, to)) + "m:" + F(e.magnitude) + "  "); guard = 0; Time.captureFramerate = 12; while (P.grenades.CooldownLeft > 0 && guard++ < 400) TestKit.Step(1); Time.captureFramerate = 60;
                }
            });
            return "grenade " + inside + "/" + throws + " within 0.30 m, worst " + F(worst) + " m\n" + sb;
        }

        public static string Blast()
        {
            var sb = new StringBuilder(); Fresh(); P.health.immortal = true; var data = P.grenades.data; var off = Only(null); Enemy.Hold = true;
            Dark(() =>
            {
                foreach (float d in new[] { 0.5f, 1.5f, 2.5f, 3.5f, 4.4f, 5f }) { Clear(); P.Teleport(new Vector3(-12, 0, -12)); var e = W.Extra(W.robot, new Vector3(d, 0, 0)); TestKit.Step(2); float h0 = e.Health, real = new Vector2(e.Chest.x, e.Chest.z).magnitude; Explosion.Detonate(new Vector3(0, 0.15f, 0), data); sb.Append(F(real) + "m robot -" + F(h0 - e.Health) + " (formula " + F(real < data.radius ? data.DamageAt(real) * 1.4f : 0) + ")  "); TestKit.Step(2); }
                Clear(); P.Teleport(new Vector3(1.5f, 0, 0)); TestKit.Step(2); float t0 = P.health.damageTaken; Explosion.Detonate(new Vector3(0, 0.15f, 0), data); sb.AppendLine(); sb.AppendLine("me at 1.5 m: -" + F(P.health.damageTaken - t0) + " (35% of " + F(data.DamageAt(1.5f)) + ")");
            });
            foreach (var o in off) o.SetActive(true);
            foreach (var c in CoverProp.All) if (c.name.StartsWith("StoneWall")) { off = Only(c); Physics.SyncTransforms(); var b = c.Bounds; Clear(); P.Teleport(new Vector3(-15, 0, -15)); Vector3 n = c.transform.forward; Vector3 mid = c.transform.position; var s = W.Extra(W.soldier, mid + n * 1.2f); TestKit.Step(2); float h = s.Health; Explosion.Detonate(mid - n * 1.2f + Vector3.up * 0.15f, data); float dist = Vector3.Distance(new Vector3(s.Chest.x, 0, s.Chest.z), mid - n * 1.2f); sb.AppendLine("soldier behind the stone wall at " + F(dist) + " m: -" + F(h - s.Health) + " (without cover " + F(data.DamageAt(dist)) + ")"); foreach (var o in off) o.SetActive(true); break; }
            Enemy.Hold = false; Clear(); return sb.ToString();
        }

        // ------------------------------------------------------------ cover: 200 shots per type, shooter and side
        public static string Cover(int shots = 200)
        {
            var sb = new StringBuilder(); Fresh(); P.health.immortal = true; Enemy.Hold = true; var bullet = typeof(Enemy).GetMethod("Bullet", BindingFlags.NonPublic | BindingFlags.Instance);
            Dark(() =>
            {
                foreach (var type in new[] { "Sandbag", "StoneWall", "Wood", "Barrel" })
                {
                    CoverProp prop = null; foreach (var c in CoverProp.All) if (c.protects && c.name.StartsWith(type)) { prop = c; break; }
                    if (!prop) { sb.AppendLine(type + ": NOT FOUND"); continue; }
                    var off = Only(prop); var wood = prop.GetComponentInParent<WoodBarrier>(); if (wood) wood.health = 1e9f; var rb = prop.GetComponentInParent<Rigidbody>(); if (rb) rb.isKinematic = true;
                    Vector3 home = prop.transform.position, mid = Vector3.zero; prop.transform.position = mid; Physics.SyncTransforms(); var bo = prop.Bounds; Vector3 n = prop.transform.forward; n.y = 0; n.Normalize(); if (type == "Barrel") n = Vector3.forward; mid = bo.center; mid.y = 0;
                    foreach (bool robot in new[] { false, true }) foreach (bool front in new[] { true, false })
                    {
                        Clear(); Vector3 me = mid - n * 1.25f; P.Teleport(me); TestKit.Step(2); Vector3 at = front ? mid + n * 8f : me - n * 8f; var e = W.Extra(robot ? W.robot : W.soldier, at); TestKit.Step(2); e.agent.enabled = false; e.transform.position = at; float d0 = P.health.damageTaken; int s0 = P.health.coverSaves; Physics.SyncTransforms();
                        for (int i = 0; i < shots; i++)
                        {
                            P.Teleport(me + Vector3.Cross(Vector3.up, n) * (Mathf.Sin(i * 0.7f) * (type == "Barrel" ? 0.05f : 0.6f)));
                            if (!robot) { bullet.Invoke(e, new object[] { at + Vector3.up * 1.35f, e.data.inaccuracy, 0.012f, 0.4f }); if (i % 10 == 0) TestKit.Step(1); }
                            else { Vector3 m = at + Vector3.up * 1.5f, dir = P.Chest - m; dir = Quaternion.AngleAxis(Random.Range(-1.6f, 1.6f), Vector3.up) * dir; Pool.Get(((EnemyRobot)e).bolt.gameObject, m, Quaternion.LookRotation(dir)).GetComponent<RobotBolt>().Launch(e, dir.normalized, e.data); TestKit.Step(1); }
                        }
                        if (robot) TestKit.Run(1.2f); float dmg = P.health.damageTaken - d0; sb.AppendLine(type + " x " + (robot ? "robot" : "soldier") + (front ? " FRONT" : " open side") + ": damage " + F(dmg) + " = " + F(dmg / e.data.damage) + " hits of " + shots + ", stopped by my cover rule " + (P.health.coverSaves - s0) + (front ? dmg <= 0 ? "  OK" : "  BAD" : dmg > 0 ? "  OK" : "  BAD"));
                    }
                    Clear(); prop.transform.position = home; if (rb) rb.isKinematic = false; if (wood) wood.health = 140f; foreach (var o in off) o.SetActive(true); Physics.SyncTransforms();
                }
            });
            Enemy.Hold = false; return sb.ToString();
        }

        // ------------------------------------------------------------ barrels and wood
        public static string Props()
        {
            var sb = new StringBuilder(); Fresh(); P.health.immortal = true;
            Dark(() =>
            {
                BarrelProp barrel = null; foreach (var b in Object.FindObjectsByType<BarrelProp>(FindObjectsSortMode.None)) { barrel = b; break; } var cp = barrel.GetComponentInChildren<CoverProp>(); var off = Only(cp); Vector3 home = barrel.transform.position;
                foreach (int burst in new[] { 1, 3, 8 })
                {
                    barrel.body.position = Vector3.zero; barrel.body.rotation = Quaternion.identity; barrel.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity); barrel.body.linearVelocity = barrel.body.angularVelocity = Vector3.zero; P.Teleport(new Vector3(0, 0, -5)); P.rifle.SetAmmo(30, 120); Vector3 top = new Vector3(0, 1.0f, -0.40f);
                    TestKit.Run(0.6f, () => TestKit.Point(top)); int s0 = P.rifle.shots, hits = 0, seen = s0; float tilt = 0, moved = 0; TestKit.Hand.fire = true; int guard = 0;
                    while (P.rifle.shots - s0 < burst && guard++ < 200) { TestKit.Point(barrel.body.worldCenterOfMass + new Vector3(0, 0.35f, -0.35f)); TestKit.Step(1); if (P.rifle.shots != seen) { seen = P.rifle.shots; if (P.rifle.lastHit.collider && P.rifle.lastHit.collider.GetComponentInParent<BarrelProp>()) hits++; } }
                    TestKit.Hand.fire = false; float shake = 0; TestKit.Run(3.5f, () => { tilt = Mathf.Max(tilt, Vector3.Angle(barrel.transform.up, Vector3.up)); Vector3 m = barrel.transform.position; m.y = 0; moved = Mathf.Max(moved, m.magnitude); shake = Mathf.Max(shake, barrel.body.angularVelocity.magnitude); });
                    sb.AppendLine("barrel, " + burst + " shots: hits " + hits + ", biggest tilt " + F(tilt) + " deg, moved " + F(moved) + " m, still moving " + F(barrel.body.linearVelocity.magnitude) + " m/s, path hole " + barrel.obstacle.carving);
                }
                barrel.body.position = home; barrel.transform.position = home; foreach (var o in off) o.SetActive(true);
                var woods = Object.FindObjectsByType<WoodBarrier>(FindObjectsSortMode.None); var w = woods[0]; off = Only(w.GetComponentInChildren<CoverProp>()); Vector3 n = w.transform.forward; P.Teleport(w.transform.position - n * 5f); P.rifle.SetAmmo(30, 120); TestKit.Run(0.7f, () => TestKit.Point(w.transform.position + Vector3.up * 0.8f)); int a = P.rifle.shots, g2 = 0; TestKit.Hand.fire = true; while (!w.Broken && g2++ < 400) TestKit.Step(1); TestKit.Hand.fire = false; sb.AppendLine("wood barrier broke after " + (P.rifle.shots - a) + " of my shots");
                foreach (var o in off) o.SetActive(true); var bp = Object.FindFirstObjectByType<BrokenPlanks>(); float t = Time.time; g2 = 0; while (bp && bp.gameObject.activeInHierarchy && g2++ < 700) TestKit.Step(1); sb.AppendLine("planks gone after " + F(Time.time - t) + " s");
                for (int i = 1; i < woods.Length && i < 3; i++) { float d = i == 1 ? 2.6f : 4.0f; Vector3 at = woods[i].transform.position - woods[i].transform.forward * d; Explosion.Detonate(at + Vector3.up * 0.15f, P.grenades.data); TestKit.Step(2); sb.AppendLine("grenade " + d + " m from wood: broken " + woods[i].Broken); }
            });
            return sb.ToString();
        }

        // ------------------------------------------------------------ everybody shoots only from inside the picture; standing still in wave 1
        public static string StandStill(int wave, float limit, bool light = true)
        {
            WaveManager.StartAt = wave; Fresh(true); WaveManager.StartAt = 1; P.flashlight.SetOn(light); int shots = 0, outside = 0; float t0 = -1; Enemy.ShotLog = (e, v) => { shots++; var c = Camera.main.WorldToViewportPoint(e.Chest); if (c.x < 0 || c.x > 1 || c.y < 0 || c.y > 1 || c.z < 0) outside++; }; float start = Time.time, first = -1, dead = -1; P.health.immortal = false; float h0 = P.health.damageTaken;
            Dark(() => { int guard = 0; while (Time.time - start < limit && guard++ < limit * 62) { TestKit.Point(P.transform.position + new Vector3(0, 0, 4)); TestKit.Step(1); if (t0 < 0 && !W.Break) t0 = Time.time; if (first < 0 && P.health.damageTaken > h0) first = Time.time; if (P.health.Dead) { dead = Time.time; break; } } });
            string r = "wave " + wave + " standing still: wave began at " + F(t0 - start) + " s, first damage at " + (first < 0 ? "never" : F(first - t0) + " s of the wave") + ", " + (dead < 0 ? "alive after " + F(Time.time - t0) + " s, health " + F(P.health.Health) : "died after " + F(dead - t0) + " s") + ", enemy shots " + shots + ", from outside the picture " + outside; Enemy.ShotLog = null; return r;
        }

        // ------------------------------------------------------------ pictures of every bullet impact, the reload and the blast
        public static string ImpactPictures()
        {
            Fresh(); P.health.immortal = true; Enemy.Hold = true; var sb = new StringBuilder(); int pic = 0;
            foreach (var type in new[] { "Sandbag", "StoneWall", "Wood", "Barrel", "Soldier", "Robot", "Creature" })
            {
                Clear(); Transform t = null; Vector3 aim; Enemy e = null; CoverProp prop = null;
                foreach (var c in CoverProp.All) if (c.protects && c.name.StartsWith(type) && Mathf.Abs(c.transform.position.x) < 13 && Mathf.Abs(c.transform.position.z) < 13) { prop = c; break; }
                if (prop) { t = prop.transform; aim = prop.Bounds.center + Vector3.up * 0.15f; P.Teleport(new Vector3(aim.x + 0.6f, 0, aim.z - prop.Bounds.extents.z - 4f)); }
                else { P.Teleport(new Vector3(0, 0, -6)); e = W.Extra(type == "Soldier" ? W.soldier : type == "Robot" ? W.robot : W.creature, new Vector3(0.6f, 0, -1.5f)); aim = e.Chest; }
                TestKit.Step(2); CameraRig.I.Snap(); TestKit.Run(0.5f, () => TestKit.Point(e ? e.Chest : aim)); P.rifle.SetAmmo(30, 90); int s0 = P.rifle.shots, g = 0; TestKit.Hand.fire = true; while (P.rifle.shots < s0 + 2 && g++ < 60) { TestKit.Point(e ? e.Chest : aim); TestKit.Step(1); } TestKit.Hand.fire = false; TestKit.Step(2);
                string f = "Captures/hit_" + pic++ + ".png"; TestKit.Shot(f, false, 1920, 1080); var v = Camera.main.WorldToViewportPoint(e ? e.Chest : aim); sb.AppendLine(f + " " + type + " " + F(v.x) + " " + F(v.y));
            }
            Enemy.Hold = false; Clear(); return sb.ToString();
        }
        public static string ActionPictures()
        {
            Fresh(); P.health.immortal = true; var sb = new StringBuilder(); P.Teleport(new Vector3(0, 0, -5)); TestKit.Step(2); CameraRig.I.Snap(); Vector3 at = new Vector3(2f, 1f, -1f); P.rifle.SetAmmo(4, 90); TestKit.Run(0.5f, () => TestKit.Point(at)); TestKit.Hand.reload = true; TestKit.Step(1); int k = 0; float t0 = Time.time;
            foreach (float at01 in new[] { 0.25f, 0.42f, 0.62f, 0.80f }) { while (P.rifle.ReloadProgress < at01 && P.rifle.Reloading) TestKit.Step(1); TestKit.Shot("Captures/act_" + k + ".png", false); var v = Camera.main.WorldToViewportPoint(P.Chest); sb.AppendLine("act_" + k++ + " " + F(v.x) + " " + F(v.y)); }
            TestKit.Run(1f); Vector3 to = new Vector3(-2.5f, 0, 1.5f); TestKit.Hand.grenade = true; TestKit.Run(0.9f, () => TestKit.Point(to)); TestKit.Hand.grenade = false; int n = GrenadeProjectile.Count, g = 0; while (GrenadeProjectile.Count == n && g++ < 300) TestKit.Step(1);
            foreach (int f in new[] { 1, 4, 10, 25 }) { TestKit.Step(f == 1 ? 1 : f == 4 ? 3 : f == 10 ? 6 : 15); TestKit.Shot("Captures/act_" + k + ".png", false); var v = Camera.main.WorldToViewportPoint(GrenadeProjectile.LastExplosion + Vector3.up * 0.5f); sb.AppendLine("act_" + k++ + " " + F(v.x) + " " + F(v.y)); }
            return sb.ToString();
        }

        // ------------------------------------------------------------ the three enemies, measured while they really play
        class Watch { public string state; public float since; }
        static void Free(Vector3 me) { Fresh(); P.health.immortal = true; P.Teleport(me); TestKit.Step(2); CameraRig.I.Snap(); }

        public static string Soldier(float seconds = 50f)
        {
            Free(new Vector3(0, 0, -5)); EnemySoldier.Reloads = 0; EnemySoldier.CoverMoves = 0; float top = 0, warnMin = 99, warnMax = 0, gapMin = 99, pauseMin = 99; int shots = 0, bursts = 0, big = 0, inBurst = 0, reloadedAfter = 0; float lastShot = -9, aimAt = -9; string st = "";
            Dark(() =>
            {
                var e = W.Extra(W.soldier, new Vector3(3, 0, 8)); Vector3 last = e.transform.position; bool first = false; Enemy.ShotLog = (x, v) => { float t = Time.time; if (first) { warnMin = Mathf.Min(warnMin, t - aimAt); warnMax = Mathf.Max(warnMax, t - aimAt); if (lastShot > 0) pauseMin = Mathf.Min(pauseMin, t - lastShot); bursts++; inBurst = 0; first = false; } else gapMin = Mathf.Min(gapMin, t - lastShot); inBurst++; big = Mathf.Max(big, inBurst); shots++; if (EnemySoldier.Reloads == 0) reloadedAfter++; lastShot = t; };
                TestKit.Run(seconds, () => { TestKit.Point(P.transform.position + Vector3.back * 4f); if (st != e.StateName) { st = e.StateName; if (st == "Aim") { aimAt = Time.time; first = true; } } Vector3 q = e.transform.position; if (Time.deltaTime > 0) top = Mathf.Max(top, new Vector2(e.agent.velocity.x, e.agent.velocity.z).magnitude); last = q; });
            });
            Enemy.ShotLog = null; Clear(); return "soldier: top speed " + F(top) + " m/s, warning " + F(warnMin) + "-" + F(warnMax) + " s, biggest burst " + big + ", gap in burst " + F(gapMin) + " s, shortest time between bursts " + F(pauseMin) + " s, bursts " + bursts + ", shots " + shots + " in " + seconds + " s, damage to me " + F(P.health.damageTaken) + ", blocked by cover " + P.health.coverSaves + ", reloads " + EnemySoldier.Reloads + " (first after " + reloadedAfter + " shots), moves to cover " + EnemySoldier.CoverMoves;
        }

        public static string Robot(float seconds = 30f)
        {
            Free(new Vector3(0, 0, -5)); float top = 0, warn = 99, gap = 99, pause = 99, lastShot = -9, chargeAt = -9, sweepMin = 99, sweepMax = -99, apart = 0, aimErr = 0; int shots = 0, big = 0, inBurst = 0; string st = ""; var sb = new StringBuilder();
            Dark(() =>
            {
                var e = (EnemyRobot)W.Extra(W.robot, new Vector3(2, 0, 9)); bool first = false; Enemy.ShotLog = (x, v) => { float t = Time.time; if (first) { warn = Mathf.Min(warn, t - chargeAt); if (lastShot > 0) pause = Mathf.Min(pause, t - lastShot); inBurst = 0; first = false; } else gap = Mathf.Min(gap, t - lastShot); inBurst++; big = Mathf.Max(big, inBurst); shots++; lastShot = t; aimErr = Mathf.Max(aimErr, Mathf.Abs(Mathf.DeltaAngle(e.TurretYaw, Mathf.Atan2(P.Chest.x - e.turret.position.x, P.Chest.z - e.turret.position.z) * Mathf.Rad2Deg))); };
                float t0 = Time.time; TestKit.Run(seconds, () =>
                {
                    float a = (Time.time - t0) * 0.5f; TestKit.Hand.move = new Vector2(Mathf.Cos(a), 0); TestKit.Point(P.transform.position + Vector3.back * 4f); if (st != e.StateName) { st = e.StateName; if (st == "Charge") { chargeAt = Time.time; first = true; } } top = Mathf.Max(top, new Vector2(e.agent.velocity.x, e.agent.velocity.z).magnitude); if (st == "Walk") { sweepMin = Mathf.Min(sweepMin, e.HeadlightAngle); sweepMax = Mathf.Max(sweepMax, e.HeadlightAngle); }
                    apart = Mathf.Max(apart, Mathf.Abs(Mathf.DeltaAngle(e.TurretYaw, e.transform.eulerAngles.y)));
                }); TestKit.Hand.move = Vector2.zero; Clear(); Enemy.Hold = true;
                foreach (bool behind in new[] { false, true }) { var r = W.Extra(W.robot, new Vector3(0, 0, 0)); TestKit.Step(2); r.transform.rotation = Quaternion.LookRotation(behind ? Vector3.forward : Vector3.back); float h = r.Health; r.TakeDamage(new DamageInfo { amount = 22, direction = Vector3.forward, normal = Vector3.back, point = r.Chest, origin = P.transform.position, kind = DamageKind.Bullet, fromPlayer = true }); sb.Append(behind ? ", from behind -" : ", from the front -").Append(F(h - r.Health)); Clear(); }
            });
            Enemy.Hold = false; Enemy.ShotLog = null; return "robot: top speed " + F(top) + " m/s, warning " + F(warn) + " s, bolts per burst " + big + ", gap " + F(gap) + " s, time between bursts " + F(pause) + " s, shots " + shots + ", turret error when firing " + F(aimErr) + " deg, turret turned up to " + F(apart) + " deg away from the body, headlight sweeps " + F(sweepMin) + ".." + F(sweepMax) + " deg" + sb + " (bullet 22)";
        }

        public static string Creature(float seconds = 25f)
        {
            var sb = new StringBuilder();
            foreach (bool light in new[] { true, false })
            {
                Free(new Vector3(0, 0, -5)); P.flashlight.SetOn(light); EnemyCreature.Bites = EnemyCreature.FlankBites = EnemyCreature.Flinches = 0; float top = 0, wind = 99, gap = 99, lastBite = -9, flinch = 0, fl = 0; string[] st = new string[3]; float[] ats = new float[3], since = new float[3]; Vector3[] from = new Vector3[3]; float d0 = P.health.damageTaken; var seen = new HashSet<string>();
                Dark(() =>
                {
                    var pack = new[] { W.Extra(W.creature, new Vector3(1, 0, 9)), W.Extra(W.creature, new Vector3(-1, 0, 9.6f)), W.Extra(W.creature, new Vector3(0, 0, 10.5f)) }; int bites = 0; float t0 = Time.time;
                    TestKit.Run(seconds, () =>
                    {
                        float a = Mathf.Sin((Time.time - t0) * 0.7f) * 80f; TestKit.Point(P.transform.position + Quaternion.Euler(0, a, 0) * Vector3.forward * 5f);
                        for (int k = 0; k < 3; k++) { var e = pack[k]; seen.Add(e.StateName); if (st[k] != e.StateName) { if (st[k] == "Flinch" && k == 0) flinch = Mathf.Max(flinch, Time.time - fl); if (e.StateName == "Flinch" && k == 0) fl = Time.time; if (st[k] == "Windup" && e.StateName == "Recover") wind = Mathf.Min(wind, Time.time - ats[k]); st[k] = e.StateName; if (st[k] == "Windup") ats[k] = Time.time; since[k] = Time.time; from[k] = e.transform.position; } else if (Time.time - since[k] > 0.25f) { if (st[k] == "Rush") top = Mathf.Max(top, Vector3.Distance(e.transform.position, from[k]) / (Time.time - since[k])); since[k] = Time.time; from[k] = e.transform.position; } }
                        if (EnemyCreature.Bites != bites) { bites = EnemyCreature.Bites; if (lastBite > 0) gap = Mathf.Min(gap, Time.time - lastBite); lastBite = Time.time; }
                    }); Clear();
                });
                sb.AppendLine("creatures, light " + (light ? "ON" : "OFF") + ": attack speed " + F(top) + " m/s, wind-up " + F(wind) + " s, bites " + EnemyCreature.Bites + " (" + EnemyCreature.FlankBites + " from side/back), damage " + F(P.health.damageTaken - d0) + ", flinches " + EnemyCreature.Flinches + " (" + F(flinch) + " s), states " + string.Join(",", seen));
            }
            Free(new Vector3(0, 0, -5)); Dark(() => { foreach (bool lit in new[] { false, true }) { Clear(); var e = (EnemyCreature)W.Extra(W.creature, new Vector3(0, 0, 0)); P.flashlight.SetOn(lit); TestKit.Run(0.25f, () => TestKit.Point(e.Chest)); float h = e.Health; e.TakeDamage(new DamageInfo { amount = 22, direction = Vector3.forward, normal = Vector3.back, point = e.Chest, origin = P.transform.position, kind = DamageKind.Bullet, fromPlayer = true }); sb.Append(lit ? "lit creature -" : "dark creature -").Append(F(h - e.Health)).Append("  "); } });
            Clear(); return sb.ToString();
        }

        // ------------------------------------------------------------ whole waves with a simple player who really shoots
        public static string Play(int wave, float limit, bool immortal = true)
        {
            WaveManager.StartAt = wave; Fresh(true); WaveManager.StartAt = 1; P.health.immortal = immortal; int shots = 0, outside = 0, peak = 0, total = 0; Enemy.ShotLog = (e, v) => { shots++; var c = Camera.main.WorldToViewportPoint(e.Chest); if (c.x < 0 || c.x > 1 || c.y < 0 || c.y > 1 || c.z < 0) outside++; }; var kinds = new Dictionary<string, int>(); var known = new HashSet<Enemy>(); int cleared = 0; System.Action<int> onClear = r => cleared = r; W.Cleared += onClear; float t0 = Time.time, began = -1, end = -1; int score0 = GameManager.I.Score; float slow = 1f;
            Dark(() =>
            {
                int guard = 0; while (Time.time - t0 < limit && guard++ < limit * 62)
                {
                    if (began < 0 && !W.Break) { began = Time.time; total = W.Hostiles; } peak = Mathf.Max(peak, Enemy.Alives.Count); slow = Mathf.Min(slow, Time.timeScale); foreach (var e in Enemy.Alives) if (known.Add(e)) { string k = e.data.kind + (e.Elite ? " ELITE" : ""); kinds.TryGetValue(k, out int n); kinds[k] = n + 1; }
                    Enemy t = null; float best = 99; foreach (var e in Enemy.Alives) { float d = Vector3.Distance(e.transform.position, P.transform.position); if (d < best && Enemy.Clear(P.transform.position + Vector3.up * 1.4f, e.Chest) && e.OnScreen(out _)) { best = d; t = e; } }
                    if (t) { TestKit.Point(t.Chest); TestKit.Hand.fire = true; } else { TestKit.Hand.fire = false; TestKit.Point(P.transform.position + new Vector3(Mathf.Sin(Time.time), 0, Mathf.Cos(Time.time)) * 5f); } if (P.rifle.Reserve < 30) P.rifle.AddAmmo(120);
                    TestKit.Step(1); if (cleared > 0) { end = Time.time; break; } if (P.health.Dead) break;
                }
            });
            W.Cleared -= onClear; Enemy.ShotLog = null; TestKit.Hand.fire = false; var sb = new StringBuilder("wave " + wave + ": planned " + total + " ("); foreach (var k in kinds) sb.Append(k.Key + " " + k.Value + ", "); sb.Append("), most alive " + peak + ", " + (end > 0 ? "cleared in " + F(end - began) + " s, reward " + cleared : P.health.Dead ? "DIED after " + F(Time.time - began) + " s" : "NOT cleared, left " + W.Hostiles) + ", score " + (GameManager.I.Score - score0) + ", kills " + GameManager.I.Kills[0] + "/" + GameManager.I.Kills[1] + "/" + GameManager.I.Kills[2] + ", enemy shots " + shots + " outside " + outside + ", slowest time " + F(slow) + ", damage to me " + F(P.health.damageTaken) + ", reloads " + EnemySoldier.Reloads); return sb.ToString();
        }

        // ------------------------------------------------------------ checklist pictures
        public static string Checklist()
        {
            var sb = new StringBuilder();
            // 4: behind each prop type
            Fresh(); P.health.immortal = true; int k = 0;
            foreach (var type in new[] { "Sandbag", "StoneWall", "Wood", "Barrel" })
            {
                CoverProp prop = null; foreach (var c in CoverProp.All) if (c.protects && c.name.StartsWith(type) && Mathf.Abs(c.transform.position.x) < 14 && Mathf.Abs(c.transform.position.z) < 14 && !Physics.CheckSphere(new Vector3(c.Bounds.center.x, 0.9f, c.Bounds.max.z + 0.55f), 0.38f, Layers.Props)) { prop = c; break; }
                if (!prop) { sb.AppendLine(type + ": no free place"); continue; }
                P.Teleport(new Vector3(prop.Bounds.center.x, 0, prop.Bounds.max.z + 0.50f)); TestKit.Step(2); CameraRig.I.Snap(); TestKit.Run(0.7f, () => TestKit.Point(P.transform.position + new Vector3(2.5f, 0, 4))); TestKit.Shot("Captures/hide_" + k + ".png", false); var v = Camera.main.WorldToViewportPoint(P.Chest); sb.AppendLine("hide_" + k++ + " " + type + " fade " + F(prop.Fade) + " at " + F(v.x) + " " + F(v.y));
            }
            // 11: every enemy and every elite up close
            Enemy.Hold = true; P.Teleport(new Vector3(0, 0, -6)); TestKit.Step(2); k = 0;
            foreach (bool elite in new[] { false, true }) foreach (var pre in new[] { W.soldier, W.robot, W.creature })
            {
                Clear(); var e = W.Extra(pre, new Vector3(1.2f, 0, -2.4f), elite); TestKit.Hand.aim = true; TestKit.Run(0.7f, () => TestKit.Point(new Vector3(-3f, 0, -2f))); TestKit.Shot("Captures/enemy_" + k + ".png", false); var v = Camera.main.WorldToViewportPoint(e.Chest); sb.AppendLine("enemy_" + k++ + " " + e.name + " elite " + elite + " hp " + F(e.MaxHealth) + " at " + F(v.x) + " " + F(v.y));
            }
            TestKit.Hand.aim = false; Clear(); Enemy.Hold = false;
            // 10: the light starts at the rifle in idle, walk, run and reload
            k = 0; foreach (var what in new[] { "idle", "walk", "run", "reload" })
            {
                P.Teleport(new Vector3(-1f, 0, -6)); TestKit.Hand.move = what == "walk" || what == "run" ? new Vector2(1, 0) : Vector2.zero; TestKit.Hand.run = what == "run"; if (what == "reload") { P.rifle.SetAmmo(4, 90); TestKit.Hand.reload = true; }
                float far = 0; TestKit.Run(0.75f, () => { TestKit.Point(P.transform.position + new Vector3(4, 0, 1.5f)); far = Mathf.Max(far, Vector3.Distance(P.flashlight.mainBeam.transform.position, P.flashlight.mount.position)); }); TestKit.Shot("Captures/light_" + k + ".png", false); var v = Camera.main.WorldToViewportPoint(P.Chest); sb.AppendLine("light_" + k++ + " " + what + ": beam start is " + F(far * 100) + " cm from the lamp on the rifle, at " + F(v.x) + " " + F(v.y));
            }
            TestKit.Hand.move = Vector2.zero; TestKit.Hand.run = false; return sb.ToString();
        }

        public static string Screens()
        {
            Fresh(true); P.health.immortal = true; TestKit.Run(2f); var sizes = new[] { new Vector2Int(1920, 1080), new Vector2Int(2560, 1440), new Vector2Int(3024, 1964) }; var sb = new StringBuilder(); W.Extra(W.robot, new Vector3(3, 0, 2)); TestKit.Run(1.6f, () => TestKit.Point(new Vector3(3, 1, 2)));
            foreach (var s in sizes) { TestKit.Shot("Captures/ui_" + s.x + ".png", true, s.x, s.y); sb.Append(s + " "); } GameManager.I.Pause(); TestKit.Step(30); TestKit.Shot("Captures/ui_pause.png", true, 3024, 1964); GameManager.I.Resume(); TestKit.Step(2); return sb.ToString();
        }

        // ------------------------------------------------------------ waves, score, pickups, menus
        static void Kill(Enemy e) { var d = new DamageInfo { amount = 9999, kind = DamageKind.Explosion, direction = Vector3.forward, normal = Vector3.up, point = e.Chest, origin = P.transform.position, fromPlayer = true }; e.TakeDamage(d); }
        public static string Rules()
        {
            var sb = new StringBuilder(); Fresh(true); P.health.immortal = false; var G = GameManager.I; float t0 = Time.time;
            // first wait, gate warning, first enemy
            while (W.Break && Time.time - t0 < 6) TestKit.Step(1); sb.AppendLine("first wave after " + F(Time.time - t0) + " s"); Gate gate = null; while (!gate && Time.time - t0 < 9) { TestKit.Step(1); foreach (var g in W.gates) if (g.Warning) gate = g; } float tw = Time.time; Vector3 gp = gate.glow.position; gp.y = 0; P.Teleport(Vector3.MoveTowards(gp, Vector3.zero, 7f)); TestKit.Point(gp); TestKit.Run(0.45f, () => TestKit.Point(gp + Vector3.up)); TestKit.Shot("Captures/gate_warning.png", true); TestKit.Hand.pause = true; TestKit.Step(20); TestKit.Shot("Captures/ui_pause.png", true, 3024, 1964); TestKit.Hand.pause = true; TestKit.Step(2);
            while (Enemy.Alives.Count == 0 && Time.time - tw < 4) TestKit.Step(1); sb.AppendLine("gate warning lasts " + F(Time.time - tw) + " s before the first soldier; gates used: " + W.gates.Length);
            Enemy.Hold = true; while (Enemy.Alives.Count < 4 && Time.time - t0 < 16) TestKit.Step(1); P.health.immortal = false; var hurt = new DamageInfo { amount = 60, kind = DamageKind.Bite, direction = Vector3.forward, normal = Vector3.up, point = P.Chest, origin = P.transform.position + Vector3.forward }; P.health.TakeDamage(hurt); TestKit.Step(2); float hp = P.health.Health; int res = P.rifle.Reserve; int s0 = G.Score;
            int got = 0; System.Action<int> on = r => got = r; W.Cleared += on; foreach (var e in new List<Enemy>(Enemy.Alives)) { Kill(e); TestKit.Step(4); } sb.AppendLine("4 kills: score " + (G.Score - s0) + " (100+125+150+175" + (got > 0 ? " + reward " + got : "") + "), combo now x" + F(G.Combo));
            float slow = 1, slowFrames = 0; for (int k = 0; k < 90; k++) { TestKit.Step(1); if (Time.timeScale > 0.05f && Time.timeScale < 0.95f) { slow = Mathf.Min(slow, Time.timeScale); slowFrames++; } } sb.AppendLine("slow motion on the last kill: speed " + F(slow) + ", for about " + F(slowFrames / 60f) + " s real"); sb.AppendLine("wave reward " + got + ", health " + F(hp) + " -> " + F(P.health.Health) + ", ammo reserve " + res + " -> " + P.rifle.Reserve + ", next wave in " + F(W.NextIn)); W.Cleared -= on;
            TestKit.Run(2.6f); sb.AppendLine("combo 2.6 s later x" + F(G.Combo)); Enemy.Hold = false;
            // how often a health pack is left
            Fresh(); Enemy.Hold = true; Dark(() => { foreach (var pre in new[] { W.soldier, W.robot, W.creature }) { int packs = 0, boxes = 0; for (int k = 0; k < 150; k++) { var e = W.Extra(pre, new Vector3(6, 0, 6)); foreach (var h in Object.FindObjectsByType<HealthPickup>(FindObjectsSortMode.None)) Pool.Release(h.gameObject); W.Killed(e); packs += Object.FindObjectsByType<HealthPickup>(FindObjectsSortMode.None).Length; foreach (var x in Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None)) { boxes++; Pool.Release(x.gameObject); } Pool.Release(e.gameObject); } sb.AppendLine(pre.data.kind + " leaves a health pack " + F(packs / 1.5f) + "% (wanted " + F(pre.data.pickupChance * 100) + "%), ammo " + F(boxes / 1.5f) + "% (wanted " + F(pre.data.ammoChance * 100) + "%)"); } foreach (var h in Object.FindObjectsByType<HealthPickup>(FindObjectsSortMode.None)) Pool.Release(h.gameObject); });
            P.Teleport(Vector3.zero); TestKit.Step(2); P.health.TakeDamage(hurt); hp = P.health.Health; Pool.Get(W.pickup, new Vector3(1.5f, 0, 0.6f), Quaternion.identity); TestKit.Step(3); CameraRig.I.Snap(); TestKit.Shot("Captures/pickup.png", true); TestKit.Run(1f); sb.AppendLine("walking near a health pack: health " + F(hp) + " -> " + F(P.health.Health));
            Fresh(); Enemy.Hold = true; P.Teleport(new Vector3(0, 0, -4)); TestKit.Step(2); foreach (var pre in new[] { W.soldier, W.robot, W.creature }) foreach (bool elite in new[] { false, true })
            {
                foreach (var x in Object.FindObjectsByType<Pickup>(FindObjectsSortMode.None)) Pool.Release(x.gameObject); float luck = pre.data.ammoChance; pre.data.ammoChance = 1f; var e = W.Extra(pre, new Vector3(0, 0, 3), elite); TestKit.Step(2); Kill(e); pre.data.ammoChance = luck; TestKit.Run(0.6f); var box = Object.FindObjectsByType<AmmoPickup>(FindObjectsSortMode.None); int before = P.rifle.Reserve; if (box.Length != 1) { sb.AppendLine(pre.data.kind + ": " + box.Length + " ammo boxes!"); continue; } if (!elite) TestKit.Shot("Captures/ammo_" + pre.data.kind + ".png", true);
                Vector3 at = box[0].transform.position; float gap = Vector3.Distance(at, e.transform.position); P.Teleport(at + Vector3.back * 1.8f); TestKit.Run(0.9f); sb.AppendLine(pre.data.kind + (elite ? " ELITE" : "") + " leaves an ammo box " + F(gap) + " m from the body: reserve " + before + " -> " + P.rifle.Reserve); P.Teleport(new Vector3(0, 0, -4)); TestKit.Run(0.4f);
            }
            Enemy.Hold = false;
            // pause, resume, restart, death
            TestKit.Hand.pause = true; TestKit.Step(2); string st = "pause: " + GameManager.I.State + " speed " + Time.timeScale; TestKit.Hand.pause = true; TestKit.Step(2); st += "; ESC again: " + GameManager.I.State + " speed " + Time.timeScale; GameManager.I.AddScore(50); TestKit.Hand.restart = true; TestKit.Step(6); st += "; F9: " + GameManager.I.State + " score " + GameManager.I.Score + " health " + P.health.Health; for (int k = 0; k < 4; k++) { P.health.TakeDamage(hurt); TestKit.Step(2); } st += "; dead " + P.health.Dead; for (int k = 0; k < 400 && GameManager.I.State != GameState.GameOver; k++) TestKit.Step(1); st += " -> " + GameManager.I.State; GameManager.I.Restart(); TestKit.Step(6); st += " -> redeploy " + GameManager.I.State + " health " + P.health.Health; sb.AppendLine(st); Enemy.Hold = false; return sb.ToString();
        }

        // ------------------------------------------------------------ several waves in one go; call again until it says DONE
        static int longClear, longShots, longOut, longGoal; static float longStart; static readonly StringBuilder longText = new StringBuilder(); static System.Action<int> longOn;
        public static string Long(int waves = 0, double seconds = 20)
        {
            if (waves > 0) { Fresh(true); P.health.immortal = true; longClear = longShots = longOut = 0; longGoal = waves; longText.Length = 0; longStart = Time.time; longOn = r => { longClear++; longText.Append("wave " + W.Wave + " clear at " + F(Time.time - longStart) + " s, score " + GameManager.I.Score + "; "); }; W.Cleared += longOn; Enemy.ShotLog = (e, v) => { longShots++; var c = Camera.main.WorldToViewportPoint(e.Chest); if (c.x < 0 || c.x > 1 || c.y < 0 || c.y > 1 || c.z < 0) longOut++; }; }
            var clock = System.Diagnostics.Stopwatch.StartNew(); Dark(() => { while (longClear < longGoal && clock.Elapsed.TotalSeconds < seconds) { Bot(); TestKit.Step(1); } }); bool done = longClear >= longGoal; if (done) { W.Cleared -= longOn; Enemy.ShotLog = null; TestKit.Hand.fire = false; }
            return (done ? "DONE " : "still running, wave " + W.Wave + ", alive " + Enemy.Alives.Count + " ") + longText + " enemy shots " + longShots + ", from outside the picture " + longOut + ", kills " + GameManager.I.Kills[0] + "/" + GameManager.I.Kills[1] + "/" + GameManager.I.Kills[2] + ", damage to me " + F(P.health.damageTaken);
        }
        static void Bot()
        {
            Enemy t = null; float best = 99; foreach (var e in Enemy.Alives) { float d = Vector3.Distance(e.transform.position, P.transform.position); if (d < best && Enemy.Clear(P.transform.position + Vector3.up * 1.4f, e.Chest) && e.OnScreen(out _)) { best = d; t = e; } }
            if (t) TestKit.Point(t.Chest); else TestKit.Point(P.transform.position + new Vector3(Mathf.Sin(Time.time), 0, Mathf.Cos(Time.time)) * 5f); TestKit.Hand.fire = t; if (P.rifle.Reserve < 30) P.rifle.AddAmmo(120);
        }

        // ------------------------------------------------------------ dodge roll, run and shoot, mouse, camera
        public static string Motion()
        {
            var sb = new StringBuilder(); Fresh(); P.Teleport(new Vector3(-3, 0, -6)); TestKit.Run(0.3f); var d = P.data; TestKit.Hand.move = Vector2.right; TestKit.Point(P.transform.position + Vector3.right * 6);
            // roll: length, time, safe part, pause
            TestKit.Run(0.4f, () => TestKit.Point(P.transform.position + Vector3.right * 6)); Vector3 from = P.transform.position; TestKit.Hand.roll = true; TestKit.Step(1); float t0 = Time.time; int safe = 0, frames = 0; float low = 9, high = -9; var hit = new DamageInfo { amount = 5, kind = DamageKind.Bite, direction = Vector3.forward, normal = Vector3.up, point = P.Chest, origin = P.transform.position + Vector3.forward }; int shots0 = P.rifle.shots; TestKit.Hand.fire = true; float d0 = P.health.damageTaken;
            while (P.Rolling && frames++ < 90) { if (P.Safe) { safe++; if (safe == 3) P.health.TakeDamage(hit); } TestKit.Hand.roll = true; TestKit.Step(1); }
            sb.AppendLine("roll: " + F(Vector3.Distance(from, P.transform.position)) + " m in " + F(Time.time - t0) + " s, safe for " + F(safe / 60f) + " s, damage while safe " + F(P.health.damageTaken - d0) + ", shots during the roll " + (P.rifle.shots - shots0)); float end = Time.time; while (P.rifle.shots == shots0 && Time.time - end < 1) TestKit.Step(1); sb.AppendLine("first shot " + F(Time.time - end) + " s after the roll"); TestKit.Hand.fire = false; TestKit.Hand.move = Vector2.zero; while (!P.Rolling && Time.time - t0 < 3) { TestKit.Hand.roll = true; TestKit.Step(1); } sb.AppendLine("next roll possible " + F(Time.time - t0) + " s after the first one began"); TestKit.Hand.roll = false; TestKit.Run(0.8f);
            // running, then the trigger
            P.Teleport(new Vector3(-8, 0, -6)); TestKit.Hand.move = Vector2.right; TestKit.Hand.run = true; TestKit.Run(0.6f, () => TestKit.Point(P.transform.position + Vector3.right * 6)); float run = P.Velocity.magnitude; shots0 = P.rifle.shots; t0 = Time.time; TestKit.Hand.fire = true; bool wrong = false; while (P.rifle.shots == shots0 && Time.time - t0 < 1) { TestKit.Point(P.transform.position + Vector3.right * 6); TestKit.Step(1); } sb.AppendLine("running at " + F(run) + " m/s, trigger pulled: first shot after " + F(Time.time - t0) + " s, running at that moment " + P.Running); TestKit.Run(0.3f, () => { TestKit.Point(P.transform.position + Vector3.right * 6); int s = P.rifle.shots; if (P.Running) wrong = true; }); TestKit.Hand.fire = false; t0 = Time.time; while (!P.Running && Time.time - t0 < 1) TestKit.Step(1); sb.AppendLine("still running while shooting " + wrong + ", runs on " + F(Time.time - t0) + " s after letting go"); TestKit.Hand.run = false; TestKit.Hand.move = Vector2.zero; TestKit.Run(0.5f);
            // reaction times and direction change
            P.Teleport(new Vector3(0, 0, -6)); TestKit.Hand.run = true; TestKit.Hand.move = Vector2.right; t0 = Time.time; while (P.Velocity.magnitude < d.runSpeed * 0.98f && Time.time - t0 < 1) TestKit.Step(1); float up = Time.time - t0; TestKit.Hand.move = Vector2.left; t0 = Time.time; while (P.Velocity.x > -d.runSpeed * 0.98f && Time.time - t0 < 1) TestKit.Step(1); float back = Time.time - t0; TestKit.Hand.move = Vector2.zero; t0 = Time.time; while (P.Velocity.magnitude > 0.05f && Time.time - t0 < 1) TestKit.Step(1); sb.AppendLine("0 to full run " + F(up) + " s, right to left at full run " + F(back) + " s, stop " + F(Time.time - t0) + " s"); TestKit.Hand.run = false;
            // mouse on an enemy, and the whole player always in the picture while he runs and rolls about
            Enemy.Hold = true; P.Teleport(Vector3.zero); var e = W.Extra(W.soldier, new Vector3(3, 0, 3)); TestKit.Run(0.5f, () => TestKit.Point(e.Chest)); float on = GameInput.Slow; TestKit.Point(e.Chest); TestKit.Hand.cursor += new Vector2(Screen.height * 0.2f, 0); TestKit.Step(1); sb.AppendLine("mouse speed: on an enemy x" + F(on) + ", away x" + F(GameInput.Slow)); Clear(); Enemy.Hold = false;
            float worst = 1; t0 = Time.time; TestKit.Hand.run = true; TestKit.Run(8f, () => { float a = (Time.time - t0) * 1.7f; TestKit.Hand.move = new Vector2(Mathf.Cos(a), Mathf.Sin(a * 1.3f)); TestKit.Hand.roll = true; TestKit.Hand.cursor = new Vector2(Mathf.Sin(a * 0.7f) > 0 ? Screen.width - 2 : 2, Mathf.Cos(a * 0.9f) > 0 ? Screen.height - 2 : 2); foreach (float y in new[] { 0f, 1.85f }) { var v = Camera.main.WorldToViewportPoint(P.transform.position + Vector3.up * y); worst = Mathf.Min(worst, Mathf.Min(Mathf.Min(v.x, 1 - v.x), Mathf.Min(v.y, 1 - v.y))); } }); TestKit.Hand.move = Vector2.zero; TestKit.Hand.run = false; sb.AppendLine("running and rolling about for 8 s with the mouse in the corners: smallest distance of the player to the picture edge " + F(worst * 100) + "%"); return sb.ToString();
        }

        /// Film strip of a roll, seen from the side and from the game camera.
        public static string RollPictures()
        {
            Fresh(); P.Teleport(new Vector3(-2, 0, -5)); TestKit.Hand.move = Vector2.right; TestKit.Run(0.5f, () => TestKit.Point(P.transform.position + Vector3.right * 6)); const int s = 400, n = 10; var cam = new GameObject("side cam").AddComponent<Camera>(); cam.fieldOfView = 26; cam.nearClipPlane = 0.05f; var li = new GameObject("light").AddComponent<Light>(); li.type = LightType.Directional; li.intensity = 1.5f; li.renderingLayerMask = -1; li.transform.rotation = Quaternion.Euler(40, 20, 0); li.enabled = false; var rt = new RenderTexture(s, s, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; cam.enabled = false; var sheet = new Texture2D(s * n, s * 2, TextureFormat.RGB24, false); var main = Camera.main;
            TestKit.Hand.roll = true; for (int k = 0; k < n; k++)
            {
                TestKit.Step(k == 0 ? 2 : 4); for (int row = 0; row < 2; row++) { Vector3 o = P.transform.position + Vector3.up * 0.75f; if (row == 0) { cam.fieldOfView = 26; cam.transform.position = o + new Vector3(0, 0.6f, -5.5f); } else { cam.fieldOfView = 14; cam.transform.position = o + (main.transform.position - o).normalized * 13f; } cam.transform.LookAt(o); li.enabled = row == 0; cam.Render(); RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, s, s), k * s, (1 - row) * s); RenderTexture.active = null; } li.enabled = false;
            }
            TestKit.Hand.move = Vector2.zero; sheet.Apply(); System.IO.File.WriteAllBytes("Captures/roll.png", sheet.EncodeToPNG()); foreach (var x in new Object[] { cam.gameObject, li.gameObject, sheet, rt }) Object.DestroyImmediate(x); return "ok";
        }

        // ------------------------------------------------------------ sound: writes down every sound of a heavy fight; Tools/check_mix.py mixes and measures it
        public static string Mix(float seconds = 14f, string file = "Captures/mix.txt")
        {
            var sb = new StringBuilder(); Fresh(); P.health.immortal = true; float t0 = Time.time, boom = 1f; int count = 0; var c = System.Globalization.CultureInfo.InvariantCulture;
            AudioManager.Log = (e, s) => { count++; float d = Vector3.Distance(s.transform.position, P.transform.position + Vector3.up * 1.6f), roll = 1f - Mathf.InverseLerp(6f, 46f, d); sb.AppendLine(string.Join(" ", e.name, s.clip.name, (Time.time - t0).ToString(c), (s.volume * Mathf.Lerp(1f, roll, e.spatial)).ToString(c), s.pitch.ToString(c), e.maxVoices.ToString())); };
            foreach (var q in new[] { W.soldier, W.soldier, W.soldier, W.robot, W.robot, W.creature, W.creature, W.creature }) W.Extra(q, new Vector3(Random.Range(-6f, 6f), 0, Random.Range(3f, 7f)));
            Dark(() => TestKit.Run(seconds, () => { Bot(); TestKit.Hand.fire = true; P.rifle.SetAmmo(Mathf.Max(P.rifle.Ammo, 2), 120); if (Enemy.Alives.Count < 6) W.Extra(Random.value < 0.5f ? W.soldier : W.creature, new Vector3(Random.Range(-6f, 6f), 0, 7f)); if (Time.time - t0 > boom) { boom += 1.6f; Explosion.Detonate(P.transform.position + new Vector3(Random.Range(-4f, 4f), 0.3f, 4f), null, 0.6f, false); } }));
            AudioManager.Log = null; TestKit.Hand.fire = false; System.IO.File.WriteAllText(file, sb.ToString()); return count + " sounds in " + F(Time.time - t0) + " s";
        }

        // ------------------------------------------------------------ feet: when does the shoe really touch the floor, when is the step heard, does the shoe slide
        public static string Feet(Vector2 move, Vector3 aim, bool run, bool rmb = false, float seconds = 2.4f, string dump = null)
        {
            Fresh(); P.Teleport(new Vector3(-move.x * 7f, 0, -move.y * 7f - (move.y == 0 ? 6f : 0f))); var an = P.GetComponent<SoldierPose>().animator; var parts = new List<(SkinnedMeshRenderer r, List<int>[] v)>(); var names = new[] { "Left", "Right" };
            foreach (var r in an.GetComponentsInChildren<SkinnedMeshRenderer>()) { var w = r.sharedMesh.boneWeights; var l = new[] { new List<int>(), new List<int>() }; for (int k = 0; k < w.Length; k++) { string b = r.bones[w[k].boneIndex0].name; if (b.Contains("Foot") || b.Contains("Toe")) l[b.Contains("Left") ? 0 : 1].Add(k); } if (l[0].Count > 0) parts.Add((r, l)); }
            var mesh = new Mesh(); var verts = new List<Vector3>(); int old = Time.captureFramerate; var sounds = new List<float>(); var csv = new StringBuilder(); var hs = new[] { new List<float>(), new List<float>() }; var pos = new[] { new List<Vector3>(), new List<Vector3>() }; var ts = new List<float>(); TestKit.Hand.move = move; TestKit.Hand.run = run; TestKit.Hand.aim = rmb; System.Action keep = () => TestKit.Point(P.transform.position + aim * 5f + Vector3.up * 1.3f); TestKit.Run(0.5f, keep); var c = System.Globalization.CultureInfo.InvariantCulture; Vector3 from = P.transform.position; float t0 = Time.time; var sole = P.GetComponent<FootSteps>().soles; var was = Enumerable.Repeat(Vector3.up, sole.Length).ToArray(); float slip = 0; int planted = 0;
            AudioManager.Log = (e, s) => { if (e.name == "Step") sounds.Add(Time.time); }; var bones = new[] { HumanBodyBones.LeftFoot, HumanBodyBones.LeftToes, HumanBodyBones.RightFoot, HumanBodyBones.RightToes }.Select(b => an.GetBoneTransform(b)).ToArray();
            Dark(() => TestKit.Run(seconds, () =>
            {
                keep(); ts.Add(Time.time); for (int k = 0; k < sole.Length; k++) { var q = sole[k].bone.TransformPoint(sole[k].local); float y = P.transform.position.y; if (was[k].y < 0.008f && q.y - y < 0.008f) { slip += new Vector2(q.x - was[k].x, q.z - was[k].z).magnitude / Time.deltaTime; planted++; } was[k] = new Vector3(q.x, q.y - y, q.z); } for (int side = 0; side < 2; side++) { float low = 9; Vector3 at = default; foreach (var (r, v) in parts) { r.BakeMesh(mesh, true); mesh.GetVertices(verts); var M = r.transform.localToWorldMatrix; foreach (int k in v[side]) { var q = M.MultiplyPoint3x4(verts[k]); if (q.y < low) { low = q.y; at = q; } } } hs[side].Add(low - P.transform.position.y); pos[side].Add(at); }
                if (dump != null) csv.AppendLine(string.Join(",", new[] { Time.time - t0, hs[0][hs[0].Count - 1], hs[1][hs[1].Count - 1], bones[0].position.y, bones[1] ? bones[1].position.y : 0, bones[2].position.y, bones[3] ? bones[3].position.y : 0 }.Select(x => x.ToString("F4", c))));
            }));
            AudioManager.Log = null; Time.captureFramerate = old; float speed = Vector3.Distance(from, P.transform.position) / (Time.time - t0); TestKit.Hand.move = Vector2.zero; TestKit.Hand.run = TestKit.Hand.aim = false; Object.DestroyImmediate(mesh); if (dump != null) System.IO.File.WriteAllText(dump, csv.ToString());
            var touch = new List<float>(); string mins = ""; for (int side = 0; side < 2; side++) { float min = hs[side].Min(); mins += F(min * 100) + ".." + F(hs[side].Max() * 100) + " "; bool up = false; for (int k = 1; k < ts.Count; k++) { if (hs[side][k] > min + 0.05f) up = true; else if (up && hs[side][k] <= 0.018f) { up = false; touch.Add(Mathf.Lerp(ts[k - 1], ts[k], Mathf.InverseLerp(hs[side][k - 1], hs[side][k], 0.018f))); } } }
            touch.Sort(); var diff = touch.Where(t => t > t0 + 0.05f && t < ts[ts.Count - 1] - 0.05f).Select(t => sounds.Count == 0 ? 999f : (sounds.OrderBy(x => Mathf.Abs(x - t)).First() - t) * 1000f).ToList();
            return F(speed) + " m/s, " + touch.Count + " touches (" + F(touch.Count / seconds) + "/s), " + sounds.Count + " sounds, sound minus touch ms: " + string.Join(" ", diff.Select(x => x.ToString("F0"))) + " | shoe slides " + F(slip / Mathf.Max(1, planted)) + " m/s, sole height cm " + mins;
        }

        /// Film strip from the side: run, walk, walk back, sideways.
        public static string StridePictures()
        {
            const int s = 300, n = 9; var cam = new GameObject("side cam").AddComponent<Camera>(); cam.nearClipPlane = 0.05f; cam.fieldOfView = 24; cam.enabled = false; var li = new GameObject("light").AddComponent<Light>(); li.type = LightType.Directional; li.intensity = 1.5f; li.renderingLayerMask = -1; li.transform.rotation = Quaternion.Euler(40, 20, 0); li.enabled = false; var rt = new RenderTexture(s, s, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; cam.targetTexture = rt; Object.DontDestroyOnLoad(cam.gameObject); Object.DontDestroyOnLoad(li.gameObject); var sheet = new Texture2D(s * n, s * 4, TextureFormat.RGB24, false); sheet.hideFlags = rt.hideFlags = HideFlags.HideAndDontSave; var aims = new[] { Vector3.right, Vector3.right, Vector3.left, Vector3.back };
            for (int row = 0; row < 4; row++)
            {
                Fresh(); P.Teleport(new Vector3(-7, 0, -11)); TestKit.Hand.move = Vector2.right; TestKit.Hand.run = row == 0; System.Action keep = () => TestKit.Point(P.transform.position + aims[row] * 5f + Vector3.up * 1.3f); TestKit.Run(0.6f, keep);
                for (int k = 0; k < n; k++) { keep(); TestKit.Step(row == 0 ? 4 : 6); Vector3 o = P.transform.position + Vector3.up * 0.85f; cam.transform.position = o + new Vector3(0, 0.1f, -5.2f); cam.transform.LookAt(o); li.enabled = true; cam.Render(); li.enabled = false; RenderTexture.active = rt; sheet.ReadPixels(new Rect(0, 0, s, s), k * s, (3 - row) * s); RenderTexture.active = null; }
            }
            TestKit.Hand.move = Vector2.zero; TestKit.Hand.run = false; sheet.Apply(); System.IO.File.WriteAllBytes("Captures/stride.png", sheet.EncodeToPNG()); foreach (var x in new Object[] { cam.gameObject, li.gameObject, sheet, rt }) Object.DestroyImmediate(x); return "ok";
        }

        public static string FadeTime()
        {
            Fresh(); P.health.immortal = true; var sb = new StringBuilder(); foreach (var type in new[] { "Wood", "Barrel" })
            {
                CoverProp prop = null; foreach (var c in CoverProp.All) if (c.protects && c.name.StartsWith(type) && Mathf.Abs(c.transform.position.x) < 14 && Mathf.Abs(c.transform.position.z) < 14 && !Physics.CheckSphere(new Vector3(c.Bounds.center.x, 0.9f, c.Bounds.max.z + 0.55f), 0.38f, Layers.Props)) { prop = c; break; } if (!prop) continue;
                P.Teleport(new Vector3(prop.Bounds.center.x, 0, prop.Bounds.max.z + 0.5f)); int n = 0; while (prop.Fade > 0.999f && n++ < 60) TestKit.Step(1); float t0 = Time.time; n = 0; while (prop.Fade > 0.351f && n++ < 60) TestKit.Step(1); sb.Append(type + " fades to " + F(prop.Fade) + " in " + F(Time.time - t0 + 1f / 60f) + " s, solid for bullets " + prop.GetComponentInChildren<Collider>().enabled + "; ");
            }
            return sb.ToString();
        }

        /// Look numbers and the comparison picture, straight after the start of the game.
        public static string Look() { Fresh(); TestKit.Run(1.2f, () => TestKit.Point(P.transform.position + new Vector3(3.5f, 0, 4.5f))); return Builder.Capture("Captures/look_final.png"); }

        /// The app icon: the white soldier in front of a dark navy tile.
        public static string Icon()
        {
            Fresh(); P.Teleport(new Vector3(0, 0, 0)); TestKit.Hand.light = true; TestKit.Run(0.8f, () => TestKit.Point(new Vector3(-5f, 0, -3.2f))); const int n = 1024; var cg = new GameObject("icon cam"); var c = cg.AddComponent<Camera>(); c.clearFlags = CameraClearFlags.SolidColor; c.backgroundColor = Color.clear; c.fieldOfView = 24f; c.cullingMask = 1 << LayerMask.NameToLayer("Player"); c.allowHDR = false; c.nearClipPlane = 0.05f;
            Vector3 head = P.transform.position + Vector3.up * 1.6f; foreach (var b in P.GetComponentsInChildren<Transform>()) if (b.name.ToLowerInvariant() == "head") head = b.position; Vector3 look = head + new Vector3(-0.12f, -0.20f, -0.05f); c.transform.position = look + new Vector3(-0.35f, 0.22f, -2.3f); c.transform.LookAt(look);
            var lights = new List<GameObject>(); foreach (var q in new[] { new Vector4(40, 50, 0, 0.75f), new Vector4(12, -150, 1, 1.1f) }) { var g = new GameObject("icon light"); var l = g.AddComponent<Light>(); l.type = LightType.Directional; l.intensity = q.w; l.color = q.z > 0 ? new Color(1f, 0.72f, 0.36f) : Color.white; g.transform.rotation = Quaternion.Euler(q.x, q.y, 0); l.renderingLayerMask = -1; lights.Add(g); }
            var rt = new RenderTexture(n, n, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 4 }; c.targetTexture = rt; c.Render(); RenderTexture.active = rt; var t = new Texture2D(n, n, TextureFormat.RGBA32, false); t.ReadPixels(new Rect(0, 0, n, n), 0, 0); t.Apply(); RenderTexture.active = null; System.IO.File.WriteAllBytes("Captures/icon_raw.png", t.EncodeToPNG()); c.targetTexture = null; Object.DestroyImmediate(cg); foreach (var g in lights) Object.DestroyImmediate(g); rt.Release(); Object.DestroyImmediate(rt); Object.DestroyImmediate(t); return "icon picture written";
        }
    }
}
