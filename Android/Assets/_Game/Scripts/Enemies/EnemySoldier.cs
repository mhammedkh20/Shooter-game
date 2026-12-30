using UnityEngine;

namespace BoneClan
{
    /// Moves between cover, stops when he sees me, raises the rifle (warning), fires a short burst, then moves again. Reloads after about 30 shots.
    public class EnemySoldier : Enemy
    {
        public SoldierPose pose; public Transform muzzle; public GameObject magazine, magazinePrefab;
        enum S { Move, Aim, Burst, Strafe, Reload, Stagger }
        S state; int left, magazineLeft; float nextShot, ready, repath, lost, walked, blind; Vector3 goal, last; bool token; int upper;
        static readonly int Low = Animator.StringToHash("Low"), AimId = Animator.StringToHash("Aim"), ReloadId = Animator.StringToHash("Reload"), HitId = Animator.StringToHash("Hit"), FireId = Animator.StringToHash("Fire"), DeathId = Animator.StringToHash("Death");
        public static int Shooters; public static int ShootersMax = 2; public static int Reloads, CoverMoves;
        public override string StateName => state.ToString();
        Vector3 Eye => transform.position + Vector3.up * 1.5f * transform.localScale.y;

        public override void Spawn(Vector3 p, Quaternion r, float h, float s, float a, WaveConfig cfg, bool elite)
        { base.Spawn(p, r, h, s, a, cfg, elite); pose.ResetPose(); pose.aimWeight = 0f; animator.SetLayerWeight(1, 1f); magazineLeft = data.magazine - Random.Range(0, 8); upper = 0; state = S.Move; stateTime = 0f; ready = Time.time + Random.Range(0.2f, 0.9f); repath = 0f; token = false; last = p; walked = blind = 0f; if (magazine) magazine.SetActive(true); }
        protected override void OnDisable() { Release(); CoverSpots.Leave(this); base.OnDisable(); }

        void Upper(int s, float fade) { if (upper == s) return; upper = s; animator.CrossFadeInFixedTime(s, fade, 1, 0f); }
        void Set(S s) { state = s; stateTime = 0f; }
        bool Take() { if (token) return true; if (Shooters >= ShootersMax) return false; Shooters++; return token = true; }
        void Release() { if (token) { token = false; Shooters--; } }
        static Vector3 OnMesh(Vector3 p) => Sample(p, 0.9f, out var on) ? on : new Vector3(float.NaN, 0, 0);

        protected override void Think(float dt)
        {
            walked += Vector3.Distance(transform.position, last); last = transform.position; Vector3 to = ToPlayer; float dist = to.magnitude; pose.velocity = agent.velocity; pose.aimAt = P.Chest; bool sees = CanShoot(Eye); blind = sees ? 0f : blind + dt;
            switch (state)
            {
                case S.Move:
                    agent.speed = data.speed * speedScale; pose.aimWeight = dist < data.range + 3f ? 0.9f : 0f; Upper(dist < data.range + 3f ? AimId : Low, 0.2f);
                    Face(dist < data.range + 3f && Clear(Eye, P.Chest) ? to : agent.velocity.sqrMagnitude > 0.2f ? agent.velocity : to, dt); repath -= dt;
                    if (repath > 0.9f && Arrived()) repath = Random.Range(0.35f, 0.9f);                // a short look around, then on to the next place
                    if (repath <= 0f) { repath = blind > 2.2f ? 0.7f : Random.Range(2.2f, 3.4f); if (blind > 2.2f) Advance(to, dist); else PickPlace(to, dist); }
                    if (magazineLeft <= 0) { StartReload(); break; }
                    if (sees && Time.time > ready && (walked > 1.4f || stateTime > 1.6f) && Take()) { Stop(); Set(S.Aim); AudioManager.Play("Cloth", transform.position); } break;
                case S.Aim:                                                                     // the warning: rifle clearly up, standing still
                    Stop(); Face(to, dt, 1.4f); Upper(AimId, 0.1f); pose.aimWeight = 1f; lost = sees ? 0f : lost + dt; if (lost > 0.35f) { Release(); Set(S.Move); ready = Time.time + 0.5f; repath = 0f; break; }
                    if (stateTime >= data.warning && Vector3.Angle(transform.forward, to) < 12f) { left = Mathf.Min(data.burst, magazineLeft); nextShot = 0f; Set(S.Burst); } break;
                case S.Burst:
                    Stop(); Face(to, dt); if (!sees) { left = 0; } nextShot -= dt; if (left > 0 && nextShot <= 0f) { nextShot = data.burstInterval; left--; magazineLeft--; Shoot(); }
                    if (left <= 0 && nextShot <= 0f) { Release(); ready = Time.time + data.pause; if (magazineLeft <= 0) { StartReload(); break; } walked = 0f; repath = Random.Range(2f, 3f); if (Random.value < 0.55f) { MoveCover(dist); Set(S.Move); } else StartStrafe(to); } break;
                case S.Strafe:
                    agent.speed = data.speed * speedScale * 0.75f; Face(to, dt); Upper(AimId, 0.15f); pose.aimWeight = 1f; if (Arrived() || stateTime > 1.7f) { repath = 0f; Set(S.Move); } break;
                case S.Reload:
                    agent.speed = data.speed * speedScale * 0.8f; Upper(ReloadId, 0.1f); pose.aimWeight = 0.2f; Face(agent.velocity.sqrMagnitude > 0.3f && dist > 6f ? agent.velocity : to, dt); if (Arrived()) Stop();
                    if (magazine && magazine.activeSelf && stateTime > data.reloadTime * 0.26f && stateTime < data.reloadTime * 0.6f) { magazine.SetActive(false); Fx.Debris(magazinePrefab, magazine.transform.position, magazine.transform.rotation, Vector3.down * 0.5f, 3f, 5f); AudioManager.Play("MagOut", transform.position, 0.45f); }
                    if (magazine && !magazine.activeSelf && stateTime > data.reloadTime * 0.74f) { magazine.SetActive(true); AudioManager.Play("MagIn", transform.position, 0.45f); }
                    if (stateTime >= data.reloadTime) { magazineLeft = data.magazine; Reloads++; repath = 0f; Set(S.Move); } break;
                case S.Stagger: Stop(); Face(to, dt, 0.4f); if (stateTime > 0.24f) { repath = 0f; Set(S.Move); } break;
            }
        }
        protected override void Idle() { Release(); pose.velocity = Vector3.zero; pose.aimWeight = 0f; Upper(Low, 0.25f); }

        void PickPlace(Vector3 to, float dist)
        {
            if (CoverSpots.Find(this, P.transform.position, 4.5f, Mathf.Clamp(dist, 9f, 13f), OnMesh, out goal, Random.value < 0.5f ? CoverSpots.Of(this) : null)) { CoverMoves++; Go(goal); return; }
            Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * Random.Range(-4f, 4f); if (Sample(P.transform.position - to.normalized * Random.Range(6f, 9f) + side, 3f, out goal)) Go(goal); else Go(P.transform.position);
        }
        /// He has not seen me for a while (or I do not see him): he comes closer instead of waiting outside the picture.
        void Advance(Vector3 to, float dist)
        {
            CoverSpots.Leave(this); if (dist < 4.5f) { StartStrafe(to); return; }
            if (Sample(P.transform.position - to.normalized * Mathf.Max(4f, dist - 4f), 2.5f, out goal)) Go(goal); else Go(P.transform.position);
        }
        void MoveCover(float dist) { if (CoverSpots.Find(this, P.transform.position, 4.5f, 13f, OnMesh, out goal, CoverSpots.Of(this))) { CoverMoves++; Go(goal); } else StartStrafe(ToPlayer); }
        void StartStrafe(Vector3 to) { Vector3 side = Vector3.Cross(Vector3.up, to.normalized) * (Random.value < 0.5f ? -1f : 1f); for (int k = 0; k < 2; k++, side = -side) if (Sample(transform.position + side * Random.Range(2f, 3.4f) + to.normalized * Random.Range(-0.6f, 0.8f), 0.8f, out goal)) { Go(goal); break; } Set(S.Strafe); }
        void StartReload() { Release(); Set(S.Reload); if (CoverSpots.Find(this, P.transform.position, 5f, 16f, OnMesh, out goal)) Go(goal); AudioManager.Play("Cloth", transform.position); }

        void Shoot()
        {
            if (!OnScreen(out var v)) { left = 0; return; } ShotLog?.Invoke(this, v);
            Upper(0, 0f); animator.Play(FireId, 1, 0f); upper = FireId; pose.kick = 1.2f; Fx.Muzzle(muzzle, 0.05f, 3.2f, 3.2f); Fx.Casing(muzzle.position - muzzle.forward * 0.45f, transform.right); AudioManager.Play("EnemyShot", muzzle.position); Bullet(muzzle.position, data.inaccuracy * Accuracy, 0.012f, 0.40f);
        }
        protected override void OnHurt(in DamageInfo d) { if (d.kind != DamageKind.Explosion && (state == S.Reload || Random.value > 0.45f)) return; Release(); if (magazine) magazine.SetActive(true); Upper(HitId, 0.03f); ready = Mathf.Max(ready, Time.time + 0.45f); Set(S.Stagger); }
        protected override void OnDeath(in DamageInfo d) { Release(); CoverSpots.Leave(this); pose.frozen = true; if (magazine) magazine.SetActive(true); animator.SetLayerWeight(1, 0f); if (d.direction.sqrMagnitude > 0.1f) { Vector3 f = -d.direction; f.y = 0f; transform.rotation = Quaternion.LookRotation(f); } animator.CrossFadeInFixedTime(DeathId, 0.06f, 0, 0f); AudioManager.Play("Death", transform.position); AudioManager.Play("BodyFall", transform.position); }
    }
}
