using UnityEngine;

namespace BoneClan
{
    /// Hunts in packs from the dark and from the side. My flashlight makes it flinch, flee and take more damage.
    public class EnemyCreature : Enemy
    {
        enum S { Stalk, Rush, Windup, Recover, Flinch, Flee, Panic } S state; float litTime, repath, side, patience, biteAt, hissAt; Vector3 goal; float move;
        static readonly int Speed = Animator.StringToHash("Speed"), Rate = Animator.StringToHash("Rate"), MoveId = Animator.StringToHash("Move"), AttackId = Animator.StringToHash("Attack"), FlinchId = Animator.StringToHash("Flinch"), DeathId = Animator.StringToHash("Death");
        public const float RunNatural = 3.9f; public bool Lit { get; private set; } public override string StateName => state.ToString(); public static int Bites, FlankBites, Flinches;

        public override void Spawn(Vector3 p, Quaternion r, float h, float s, float a, WaveConfig cfg, bool elite)
        { base.Spawn(p, r, h, s, a, cfg, elite); state = S.Stalk; stateTime = litTime = repath = 0f; side = (id & 1) == 0 ? 1f : -1f; patience = Random.Range(1.2f, 3.2f); Lit = false; animator.Play(MoveId, 0, Random.value); foreach (var c in colliders) if (P) Physics.IgnoreCollision(P.Body, c, true); }

        bool InLight()
        {
            var f = P.flashlight; if (!f || !f.IsOn) return false; Vector3 d = Chest - f.Origin, flat = d; flat.y = 0f; Vector3 beam = f.Direction; beam.y = 0f;
            return flat.magnitude < data.lightRange && Vector3.Angle(beam, flat) < data.lightHalfAngle && Clear(f.Origin, Chest);
        }
        void Set(S s) { state = s; stateTime = 0f; repath = 0f; }

        protected override void Think(float dt)
        {
            Vector3 to = ToPlayer; float dist = to.magnitude; bool dark = !P.flashlight.IsOn; bool was = Lit; Lit = InLight(); litTime = Lit ? litTime + dt : Mathf.Max(0f, litTime - dt * 0.7f); if (Lit || was) Block();
            float boost = dark ? data.darkSpeed : 1f, sp = data.speed * speedScale * boost; repath -= dt;
            if (Lit && !was && state != S.Flinch && state != S.Flee && state != S.Panic && state != S.Windup) Flinch();
            if (Lit && litTime > data.panicAfter && state != S.Panic) { Set(S.Panic); Hiss(); }
            switch (state)
            {
                case S.Stalk:                                                                     // circles outside the beam and looks for my side or my back
                    agent.speed = sp * 0.62f; patience -= dt * (dark ? 2f : 1f);
                    if (repath <= 0f) { repath = 0.45f; Vector3 from = -to / Mathf.Max(0.1f, dist); float ring = Mathf.Clamp(dist - 1.5f, dark ? 4f : 6.5f, 10f); Vector3 want = Quaternion.AngleAxis(side * 38f, Vector3.up) * from * ring; if (Sample(P.transform.position + want, 2.5f, out goal)) Go(goal); else side = -side; }
                    if (patience <= 0f && dist < 14f && (Flank() > 55f || dark || patience < -2.5f)) Set(S.Rush); break;
                case S.Rush:
                    agent.speed = sp; if (repath <= 0f) { repath = 0.15f; Vector3 behind = P.transform.position; if (dist > 4f) { float a = Vector3.SignedAngle(P.transform.forward, -to, Vector3.up); if (Mathf.Abs(a) < 75f && !dark) behind += Quaternion.AngleAxis(Mathf.Sign(a) * 100f, Vector3.up) * P.transform.forward * 3f; } Go(behind); }
                    if (dist < data.biteRange * transform.localScale.x && Time.time > biteAt) { Set(S.Windup); animator.CrossFadeInFixedTime(AttackId, 0.06f, 0, 0f); AudioManager.Play("CreatureHiss", transform.position, 0.6f, 1.15f); } else if (stateTime > 6f) { patience = 1.5f; Set(S.Stalk); } break;
                case S.Windup:
                    Stop(); Face(to, dt, 1.5f); if (stateTime >= data.biteWindup) { Bite(dist); biteAt = Time.time + data.biteCooldown; Set(S.Recover); } break;
                case S.Recover: Stop(); if (stateTime > 0.35f) { animator.CrossFadeInFixedTime(MoveId, 0.12f, 0, 0f); if (dist < 2.4f && Random.value < 0.7f) Set(S.Rush); else { patience = Random.Range(0.8f, 2f); side = -side; Set(S.Stalk); } } break;
                case S.Flinch: Stop(); Face(to, dt, 0.4f); if (stateTime >= data.flinchTime) { animator.CrossFadeInFixedTime(MoveId, 0.1f, 0, 0f); Set(S.Flee); } break;
                case S.Flee: agent.speed = sp * data.fleeSpeed; if (repath <= 0f) { repath = 0.35f; Escape(to); } if (stateTime > 1.3f && !Lit) { patience = Random.Range(0.6f, 1.8f); Set(S.Stalk); } break;
                case S.Panic: agent.speed = sp * data.fleeSpeed; if (repath <= 0f) { repath = 0.8f; if (CoverSpots.Find(this, P.transform.position, 5f, 24f, p => Sample(p, 1f, out var on) ? on : new Vector3(float.NaN, 0, 0), out goal)) Go(goal); else Escape(to); } if (stateTime > 2.2f && !Lit) { litTime = 0f; CoverSpots.Leave(this); patience = Random.Range(1f, 2.4f); Set(S.Stalk); } break;
            }
            if (state != S.Windup && state != S.Flinch && agent.velocity.sqrMagnitude > 0.1f) Face(agent.velocity, dt);
            move = Mathf.Lerp(move, agent.velocity.magnitude, 10f * dt); animator.SetFloat(Speed, Mathf.Clamp01(move / 1.4f)); animator.SetFloat(Rate, Mathf.Clamp(move / (RunNatural * transform.localScale.x), 0.7f, 2.1f));
        }
        float Flank() => Vector3.Angle(P.transform.forward, -ToPlayer);
        protected override void Idle() { move = Mathf.Lerp(move, 0f, 6f * Time.deltaTime); animator.SetFloat(Speed, move); }
        void Hiss() { if (Time.time < hissAt) return; hissAt = Time.time + 1.6f; AudioManager.Play("CreatureHiss", transform.position); }
        void Flinch() { Flinches++; Set(S.Flinch); Hiss(); animator.CrossFadeInFixedTime(FlinchId, 0.05f, 0, 0f); }
        void Escape(Vector3 to)
        {
            Vector3 beam = P.flashlight.Direction; beam.y = 0f; float a = Vector3.SignedAngle(beam, -to, Vector3.up); Vector3 out_ = Quaternion.AngleAxis(Mathf.Sign(a == 0 ? side : a) * 70f, Vector3.up) * (-to.normalized);
            if (Sample(transform.position + out_ * 5.5f, 3f, out goal) || Sample(transform.position - to.normalized * 4f, 3f, out goal)) Go(goal);
        }
        void Bite(float dist)
        {
            if (dist > data.biteRange * transform.localScale.x + 0.45f) return; Bites++; if (Flank() > 60f) FlankBites++; AudioManager.Play("CreatureBite", transform.position);
            P.health.TakeDamage(new DamageInfo { amount = data.damage, kind = DamageKind.Bite, origin = transform.position, point = P.Chest, direction = ToPlayer.normalized, normal = Vector3.up });
        }
        protected override float Multiplier(in DamageInfo d, out bool strong) { strong = Lit; return (d.kind == DamageKind.Explosion ? data.explosionMultiplier : data.bulletMultiplier) * (Lit ? data.litMultiplier : 1f); }
        protected override Color Accent => Elite ? base.Accent + (Lit ? new Color(0.1f, 0.7f, 0.9f) : Color.black) : Lit ? new Color(0.12f, 0.75f, 0.95f) * (0.8f + 0.4f * Mathf.Sin(Time.time * 26f)) : Color.black;
        protected override void OnDeath(in DamageInfo d) { Lit = false; CoverSpots.Leave(this); animator.CrossFadeInFixedTime(DeathId, 0.05f, 0, 0f); AudioManager.Play("CreatureDeath", transform.position); }
        protected override void OnDisable() { CoverSpots.Leave(this); base.OnDisable(); }
    }
}
