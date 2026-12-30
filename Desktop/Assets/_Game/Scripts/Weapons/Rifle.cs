using UnityEngine;

namespace BoneClan
{
    /// BC-17: full-auto hitscan rifle.
    [DefaultExecutionOrder(160)]
    public class Rifle : MonoBehaviour
    {
        public WeaponData data;
        [Tooltip("Barrel tip, +Z along the barrel")] public Transform muzzle;
        public Transform ejector;
        public GameObject magazine;                 // on the rifle
        public GameObject magazineInHand;           // fresh one in the left hand
        public GameObject magazinePrefab;           // physics copy that drops
        PlayerController pc;

        public int Ammo { get; private set; }
        public int Reserve { get; private set; }
        public bool Reloading { get; private set; }
        public float ReloadProgress { get; private set; }
        public float Spread { get; private set; }
        public bool Empty => Ammo <= 0 && Reserve <= 0;
        float next, bloom, dryAt; int stage;
        [System.NonSerialized] public int shots; [System.NonSerialized] public RaycastHit lastHit; [System.NonSerialized] public Vector3 lastOrigin, lastDirection;

        void Awake() { pc = GetComponentInParent<PlayerController>(); Ammo = data.magazine; Reserve = data.reserve; if (magazineInHand) magazineInHand.SetActive(false); }

        public void AddAmmo(int n) => Reserve += n;
        public void SetAmmo(int mag, int reserve) { Ammo = mag; Reserve = reserve; }

        void LateUpdate()                           // after the pose, so the shot leaves the barrel exactly where it is drawn
        {
            if (GameTime.Paused) return;
            float dt = Time.deltaTime; var f = GameInput.Now; bool on = pc.Active;
            bloom = Mathf.Max(0f, bloom - data.spreadRecovery * dt);
            float moving = Mathf.Clamp01(pc.Velocity.magnitude / pc.data.walkSpeed);
            Spread = Mathf.Min(data.spreadMax, Mathf.Lerp(data.spreadStill, data.spreadMoving, moving) + bloom) * (pc.Aiming ? data.spreadAimMultiplier : 1f);
            if (!on) { if (Reloading) EndReload(false); return; }
            if (Reloading) { StepReload(dt); return; }
            if (pc.grenades.Busy) return;
            if (f.reload || Ammo <= 0 && Reserve > 0 && Time.time > next) { StartReload(); if (Reloading) return; }
            if (!f.fire || pc.Running || pc.Rolling || Time.time < pc.ReadyAt) return;
            if (Ammo <= 0) { if (Time.time > dryAt) { dryAt = Time.time + 0.28f; AudioManager.Play("DryFire", muzzle.position); } return; }
            if (Time.time < next) return;
            if (Vector3.Angle(Flat(pc.transform.forward), Flat(pc.AimPoint - pc.transform.position)) > 35f) return;       // still turning toward the dot
            next = Mathf.Max(next + 60f / data.roundsPerMinute, Time.time + 60f / data.roundsPerMinute * 0.5f); Shoot();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// Where the bullet starts. Behind low cover the shot is raised just above it; inside a wall it starts at the chest.
        public Vector3 Origin(Vector3 target)
        {
            Vector3 root = pc.transform.position, m = muzzle.position, chest = root + Vector3.up * 1.25f;
            Vector3 dir = Flat(target - root); float dist = dir.magnitude; if (dist < 0.01f) return m; dir /= dist;
            float top = 0f;
            for (int k = 0; k < 2; k++)
                if (Ballistics.Cast(root + Vector3.up * (k == 0 ? 0.45f : 0.95f), dir, Mathf.Min(1.9f, dist - 0.2f), Layers.Props, null, out var low))
                {
                    var c = low.collider.GetComponentInParent<CoverProp>();
                    if (c && c.protects && low.collider != pc.AimCollider && low.collider.bounds.max.y < 1.6f) top = Mathf.Max(top, low.collider.bounds.max.y);
                }
            if (top > 0f) { m.y = Mathf.Max(m.y, top + 0.10f); chest.y = m.y; }
            Vector3 toMuzzle = m - chest;
            return Physics.Raycast(chest, toMuzzle.normalized, toMuzzle.magnitude, Layers.Props, QueryTriggerInteraction.Ignore) ? chest : m;
        }

        void Shoot()
        {
            Ammo--; shots++; Vector3 target = pc.AimPoint, from = Origin(target), dir = (target - from).normalized;
            if (Vector3.Dot(dir, pc.transform.forward) < 0.2f) dir = pc.transform.forward;          // dot is right on top of him
            Vector2 r = Random.insideUnitCircle * Spread * 0.5f; dir = Quaternion.AngleAxis(r.x, Vector3.up) * Quaternion.AngleAxis(r.y, Vector3.Cross(Vector3.up, dir)) * dir;
            bloom = Mathf.Min(data.spreadMax, bloom + data.spreadPerShot); lastOrigin = from; lastDirection = dir;
            Vector3 end = from + dir * data.range;
            if (Ballistics.Cast(from, dir, data.range, Layers.PlayerShot, null, out var hit))
            {
                end = hit.point; lastHit = hit;
                var d = new DamageInfo { amount = data.damage, impulse = data.impulse, point = hit.point, normal = hit.normal, direction = dir, origin = pc.transform.position, kind = DamageKind.Bullet, fromPlayer = true };
                var e = hit.collider.GetComponentInParent<Enemy>(); if (e) e.TakeDamage(d); else Ballistics.HitWorld(hit.collider, d);
            }
            else lastHit = default;
            Fx.Tracer(muzzle.position, end, data.tracerWidth, data.tracerAlpha, Random.Range(data.tracerMin, data.tracerMax));
            Fx.Muzzle(muzzle, data.muzzleTime, data.muzzleLightRange, data.muzzleLightIntensity); Fx.Casing(ejector ? ejector.position : transform.position, pc.transform.right);
            AudioManager.Play("Shot", muzzle.position); CameraRig.Shake(0.045f); CameraRig.Push(-dir); PlayerAnimation.I.Fire(data.recoilKick);
        }

        public void StartReload()
        {
            if (Reloading || Ammo >= data.magazine || Reserve <= 0) return;
            Reloading = true; ReloadProgress = 0f; stage = 0; PlayerAnimation.I.ReloadStart();
        }

        void StepReload(float dt)
        {
            ReloadProgress += dt / data.reloadTime;
            if (stage == 0 && ReloadProgress > data.magOutAt)
            {
                stage = 1; AudioManager.Play("MagOut", transform.position); magazine.SetActive(false);
                Vector3 side = pc.transform.right; if (side.z > 0.05f) side = -side;       // to the side the camera sees, not behind his body
                Fx.Debris(magazinePrefab, magazine.transform.position, magazine.transform.rotation, pc.Velocity * 0.35f + side * 1.5f + pc.transform.forward * 0.5f + Vector3.down * 0.8f, 9f, data.droppedMagazineLife);
            }
            if (stage == 1 && ReloadProgress > data.magFreshAt) { stage = 2; magazineInHand.SetActive(true); }
            if (stage == 2 && ReloadProgress > data.magInAt) { stage = 3; magazineInHand.SetActive(false); magazine.SetActive(true); AudioManager.Play("MagIn", transform.position); }
            if (stage == 3 && ReloadProgress > data.boltAt) { stage = 4; AudioManager.Play("Reload", transform.position); }
            if (ReloadProgress >= 1f) EndReload(true);
        }

        void EndReload(bool done)
        {
            Reloading = false; magazine.SetActive(true); magazineInHand.SetActive(false);
            if (done) { int n = Mathf.Min(data.magazine - Ammo, Reserve); Ammo += n; Reserve -= n; next = Time.time; }
        }
    }
}
