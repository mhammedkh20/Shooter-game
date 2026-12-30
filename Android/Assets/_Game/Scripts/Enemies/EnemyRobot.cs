using UnityEngine;

namespace BoneClan
{
    /// Slow walker. The turret follows me on its own, the eye brightens and the headlight sweeps to me before it fires three soft bolts.
    public class EnemyRobot : Enemy
    {
        public Transform turret, barrel, muzzle, eye; public Light headlight; public Renderer eyeGlow; public RobotBolt bolt; [Tooltip("Degrees per second, all the way round")] public float turretSpeed = 150f;
        public Vector3 turretForward = Vector3.forward, barrelForward = Vector3.forward;             // local axes, measured by the builder
        enum S { Walk, Charge, Fire, Rest } S state; int left; float next, ready, repath, charge, yaw, pitch, lost, steps, recoil, turn, servo, side = 1f, deadYaw; bool firing; Vector3 goal, barrelHome; MaterialPropertyBlock eyeBlock;
        static readonly int Speed = Animator.StringToHash("Speed"), Rate = Animator.StringToHash("Rate"), FireId = Animator.StringToHash("Fire"), DeathId = Animator.StringToHash("Death"), IdleId = Animator.StringToHash("Move"), Colour = Shader.PropertyToID("_Color");
        public override string StateName => state.ToString();
        public float TurretYaw => yaw; public bool Seen { get; private set; } public float HeadlightAngle { get; private set; }

        protected override void Awake() { base.Awake(); barrelHome = barrel.localPosition; eyeBlock = new MaterialPropertyBlock(); }
        public override void Spawn(Vector3 p, Quaternion r, float h, float s, float a, WaveConfig cfg, bool elite)
        { base.Spawn(p, r, h, s, a, cfg, elite); state = S.Walk; stateTime = 0f; ready = Time.time + 1f; repath = 0f; yaw = r.eulerAngles.y; pitch = charge = recoil = turn = servo = 0f; firing = false; side = Random.value < 0.5f ? 1f : -1f; barrel.localPosition = barrelHome; headlight.enabled = true; headlight.color = new Color(1f, 0.86f, 0.68f); animator.Play(IdleId, 0, Random.value); Eye(); }

        Vector3 Head => transform.position + Vector3.up * 1.45f * transform.localScale.y;
        protected override void Think(float dt)
        {
            Vector3 to = ToPlayer; float dist = to.magnitude; bool sees = CanShoot(Head); Seen = sees; Walk(dt, to, dist); Gun(dt, to, sees); Eye();
        }

        /// The legs never wait for the gun: it keeps walking around me, a little slower while it shoots.
        void Walk(float dt, Vector3 to, float dist)
        {
            float v = agent.velocity.magnitude; animator.SetFloat(Speed, Mathf.Lerp(animator.GetFloat(Speed), Mathf.Clamp01(v / 1.2f), 8f * dt)); animator.SetFloat(Rate, Mathf.Clamp(v / (1.9f * transform.localScale.x), 0.4f, 1.8f));
            steps += v * dt; if (steps > 0.68f) { steps = 0f; AudioManager.Play("RobotStep", transform.position); Fx.Dust(transform.position + transform.forward * 0.5f, 0.5f, 0.10f); }
            agent.speed = data.speed * speedScale * (state == S.Charge || state == S.Fire ? 0.6f : 1f); if (v > 0.2f) Face(agent.velocity, dt); repath -= dt; if (repath > 0f) return;
            repath = 1.6f; if (dist > 8f || !Clear(Head, P.Chest)) { Go(P.transform.position); return; }
            // close enough: circle around me, sometimes the other way
            if (Random.value < 0.25f) side = -side;
            for (int k = 0; k < 2; k++) { Vector3 on = Quaternion.AngleAxis(side * Random.Range(35f, 55f), Vector3.up) * -to.normalized * Random.Range(5.5f, 7.5f); if (Sample(P.transform.position + on, 1.2f, out goal) && Clear(goal + Vector3.up * 1.45f, P.Chest)) { Go(goal); return; } side = -side; }
            Go(P.transform.position);
        }

        /// The gun has its own mind: aim in any direction, 0.9 s warning, three bolts, pause.
        void Gun(float dt, Vector3 to, bool sees)
        {
            switch (state)
            {
                case S.Walk:
                    charge = Mathf.MoveTowards(charge, 0f, dt * 2f); if (sees && Time.time > ready) { state = S.Charge; stateTime = 0f; lost = 0f; AudioManager.Play("RobotCharge", transform.position); } break;
                case S.Charge:
                    charge = Mathf.Clamp01(stateTime / data.warning); lost = sees ? 0f : lost + dt; if (lost > 0.5f) { state = S.Walk; ready = Time.time + 0.6f; break; }
                    if (stateTime >= data.warning && sees && Mathf.Abs(Mathf.DeltaAngle(yaw, Yaw(to))) < 9f) { left = data.burst; next = 0f; state = S.Fire; stateTime = 0f; } break;
                case S.Fire:
                    charge = 1f; next -= dt; if (!sees) left = 0; if (left > 0 && next <= 0f) { next = data.burstInterval; left--; firing = true; } if (left <= 0 && next <= 0f && !firing) { state = S.Rest; stateTime = 0f; ready = Time.time + data.pause - 0.35f; } break;
                case S.Rest: charge = Mathf.MoveTowards(charge, 0f, dt * 3f); if (stateTime > 0.35f) { state = S.Walk; stateTime = 0f; } break;
            }
        }
        protected override void Idle() { animator.SetFloat(Speed, 0f); charge = 0f; }
        static float Yaw(Vector3 d) => Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;

        /// After the animation: the turret turns freely, all the way round, whatever the legs do.
        void LateUpdate()
        {
            if (GameTime.Paused) return; barrel.localPosition = barrelHome;         // the clips do not write this bone's place, so it must be put back every frame
            if (!Alive) { turret.rotation = Quaternion.AngleAxis(deadYaw, transform.up) * turret.rotation; return; }
            float dt = Time.deltaTime; bool track = Fighting && Seen; Vector3 aim = track ? P.Chest - turret.position : transform.forward;
            // it sees me: straight onto me. It does not: the turret searches the whole circle.
            float before = yaw; if (track) yaw = Mathf.SmoothDampAngle(yaw, Yaw(aim), ref turn, 0.09f, turretSpeed, dt); else { turn = Mathf.MoveTowards(turn, (id & 1) == 0 ? 55f : -55f, 160f * dt); yaw += turn * dt; }
            Servo(Mathf.Abs(Mathf.DeltaAngle(before, yaw)) / Mathf.Max(dt, 0.0001f), dt);
            float wantPitch = track ? Mathf.Clamp(-Mathf.Atan2(aim.y, new Vector2(aim.x, aim.z).magnitude) * Mathf.Rad2Deg, -12f, 24f) : 0f; pitch = Mathf.MoveTowards(pitch, wantPitch, 50f * dt);
            Vector3 cur = turret.TransformDirection(turretForward); cur.y = 0f; turret.rotation = Quaternion.AngleAxis(Mathf.DeltaAngle(Yaw(cur), yaw), Vector3.up) * turret.rotation;
            Vector3 want = Quaternion.Euler(pitch, yaw, 0f) * Vector3.forward; barrel.rotation = Quaternion.FromToRotation(barrel.TransformDirection(barrelForward), want) * barrel.rotation;
            if (firing) { firing = false; Shoot(); }                                // here the barrel already points where it is drawn
            if (recoil > 0f) { barrel.position -= want * (0.12f * recoil * transform.localScale.x); recoil = Mathf.MoveTowards(recoil, 0f, dt * 6f); }
            // headlight: slow search left and right, then it swings onto me while it charges
            float sweep = Mathf.Sin(Time.time * 1.1f + id) * 32f, body = transform.eulerAngles.y, onMe = Mathf.Clamp(Mathf.DeltaAngle(body, track ? Yaw(ToPlayer) : body), -75f, 75f); HeadlightAngle = Mathf.Lerp(sweep, onMe, Mathf.SmoothStep(0f, 1f, charge * 1.6f));
            headlight.transform.rotation = Quaternion.Euler(17f, body + HeadlightAngle, 0f); headlight.intensity = Mathf.Lerp(26f, 60f, charge);
        }
        void Servo(float speed, float dt) { servo -= dt; if (speed > 70f && servo <= 0f) { servo = 1.1f; AudioManager.Play("Servo", turret.position); } }
        void Eye() { float pulse = 0.65f + 0.2f * Mathf.Sin(Time.time * 3f + id); float k = Mathf.Lerp(pulse, 3.4f, charge) * Mathf.InverseLerp(0.55f, 0f, Mathf.Cos(yaw * Mathf.Deg2Rad));                 // the view always looks along +Z: no glow through the back of the turret
             eyeBlock.SetColor(Colour, new Color(1f, 0.16f, 0.08f, Mathf.Clamp01(0.18f + 0.4f * charge)) * k); eyeGlow.SetPropertyBlock(eyeBlock); eyeGlow.transform.localScale = Vector3.one * Mathf.Lerp(0.26f, 0.48f, charge); }

        void Shoot()
        {
            if (!OnScreen(out var v)) { left = 0; return; } ShotLog?.Invoke(this, v); recoil = 1f; Vector3 lead = P.Velocity * 0.12f; Vector3 dir = P.Chest + lead - muzzle.position; float a = Random.Range(-1.6f, 1.6f) * Accuracy; dir = Quaternion.AngleAxis(a, Vector3.up) * dir;
            var b = Pool.Get(bolt.gameObject, muzzle.position, Quaternion.LookRotation(dir)).GetComponent<RobotBolt>(); b.Launch(this, dir.normalized, data); Fx.Muzzle(muzzle, 0.06f, 3.5f, 3f); AudioManager.Play("RobotShot", muzzle.position);
        }
        protected override float Multiplier(in DamageInfo d, out bool strong)
        {
            if (d.kind == DamageKind.Explosion) { strong = true; return data.explosionMultiplier; }
            Vector3 f = d.direction; f.y = 0f; strong = Vector3.Dot(f.normalized, transform.forward) > 0.45f; return strong ? data.behindMultiplier : data.bulletMultiplier;
        }
        protected override void OnDeath(in DamageInfo d) { headlight.enabled = false; charge = 0f; firing = false; deadYaw = Mathf.DeltaAngle(transform.eulerAngles.y, yaw); eyeBlock.SetColor(Colour, Color.clear); eyeGlow.SetPropertyBlock(eyeBlock); animator.CrossFadeInFixedTime(DeathId, 0.05f, 0, 0f); AudioManager.Play("RobotDeath", transform.position); Fx.RobotSparks(Chest, 14); Explosion.Detonate(Chest, null, 0.5f, false); }
    }
}
