using UnityEngine;

namespace BoneClan
{
    /// Movement, facing and the exact aim point under the cursor.
    [RequireComponent(typeof(CharacterController)), DefaultExecutionOrder(-50)]
    public class PlayerController : MonoBehaviour
    {
        public static PlayerController I { get; private set; }
        public PlayerData data;
        public PlayerHealth health;
        public Rifle rifle;
        public GrenadeThrower grenades;
        public RifleFlashlight flashlight;

        public CharacterController Body { get; private set; }
        public Vector3 Velocity => velocity;
        public bool Running { get; private set; }
        public bool Aiming { get; private set; }
        public bool Rolling => roll >= 0f;
        /// 0-1 through the roll.
        public float RollProgress => Mathf.Clamp01(roll / data.rollTime);
        public Vector3 RollDirection { get; private set; }
        /// The first part of a roll: nothing hurts him.
        public bool Safe => Rolling && roll < data.rollSafe;
        /// From this moment on the rifle is up and may fire.
        public float ReadyAt { get; private set; }
        public bool Active => GameManager.Playing && !health.Dead;
        /// Exact point the next bullet flies to, and what is under the dot.
        public Vector3 AimPoint { get; private set; }
        public Vector3 GroundPoint { get; private set; }
        public Enemy AimEnemy { get; private set; }
        public Collider AimCollider { get; private set; }
        public Vector3 Chest => transform.position + Vector3.up * 1.2f;

        Vector3 velocity; float fall, roll = -1f, rollReady, firedAt = -9f; Camera cam;

        void Awake() { I = this; Body = GetComponent<CharacterController>(); AimPoint = transform.position + transform.forward * 5f + Vector3.up * 1.3f; GroundPoint = transform.position + transform.forward * 5f; }

        void Update()
        {
            if (GameTime.Paused) return;
            var f = GameInput.Now; float dt = Time.deltaTime; bool on = Active;
            if (!cam) cam = Camera.main;
            if (on) { ReadCursor(f.cursor); CameraRig.I.cursorOnGround = GroundPoint; if (f.wide) CameraRig.I.wide = !CameraRig.I.wide; if (f.light) { flashlight.Toggle(); AudioManager.Play("Tick", transform.position, 0.6f); } }

            Vector2 mv = on ? Vector2.ClampMagnitude(f.move, 1f) : Vector2.zero;
            Aiming = on && f.aim; CameraRig.I.aiming = Aiming;
            if (on && f.roll && !Rolling && Time.time >= rollReady && !grenades.Busy) StartRoll(mv);
            // the trigger always wins: he drops out of the run, shoots, and runs on when I let go
            if (f.fire && !rifle.Reloading && !rifle.Empty) firedAt = Time.time;
            Running = on && f.run && !Aiming && !Rolling && mv.sqrMagnitude > 0.01f && !grenades.Holding && Time.time - firedAt > 0.16f;
            if (Running || Rolling) ReadyAt = Time.time + data.raiseTime;
            float speed = Running ? data.runSpeed : data.walkSpeed * (Aiming ? data.aimMultiplier : 1f);
            Vector3 want = new Vector3(mv.x, 0f, mv.y) * speed;
            float push = want.sqrMagnitude > 0.01f ? data.acceleration * (Vector3.Dot(velocity, want) < 0f ? data.turnBoost : 1f) : data.deceleration;
            velocity = Vector3.MoveTowards(velocity, want, push * dt);
            if (Rolling)
            {
                roll += dt; float k = RollProgress; velocity = RollDirection * Mathf.Lerp(data.rollSpeed, data.rollEndSpeed, k * k); if (roll >= data.rollTime || !on) { roll = -1f; Fx.Dust(transform.position, 0.6f, 0.12f); }
            }
            // slower mouse close to an enemy: easy to stay on him, no jump of the dot
            float near = on && AimEnemy ? 1f - Mathf.InverseLerp(0.35f, 1.4f, Vector2.Distance(f.cursor, cam.WorldToScreenPoint(AimEnemy.Chest)) / (data.enemySnapPixels * Screen.height / 1080f)) : 0f;
            GameInput.Slow = Mathf.Lerp(1f, data.mouseOnEnemy, near) * (Aiming ? data.mouseAiming : 1f);

            Vector3 look = Rolling ? RollDirection : Running ? velocity : AimPoint - transform.position; look.y = 0f;
            if (on && look.sqrMagnitude > 0.16f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(look), data.turnSpeed * (Rolling ? 1.6f : 1f) * dt);

            fall = Body.isGrounded ? -1.5f : fall - 20f * dt;
            if (Body.enabled)
            {
                var before = transform.position; Body.Move((velocity + Vector3.up * fall) * dt);
                Vector3 moved = transform.position - before; moved.y = 0f;
                if (dt > 0f && Body.collisionFlags.HasFlag(CollisionFlags.Sides)) velocity = Vector3.MoveTowards(velocity, moved / dt, 60f * dt);     // do not run on the spot against a wall
            }
            if (transform.position.y < -3f) Teleport(Vector3.zero);                      // safety net
        }

        void StartRoll(Vector2 mv)
        {
            Vector3 d = mv.sqrMagnitude > 0.01f ? new Vector3(mv.x, 0f, mv.y) : transform.forward; d.y = 0f; RollDirection = d.normalized; roll = 0f; rollReady = Time.time + data.rollCooldown;
            AudioManager.Play("Cloth", transform.position, 1.6f, 1.1f); Fx.Dust(transform.position, 0.7f, 0.14f);
        }

        public void Teleport(Vector3 p) { roll = -1f; Body.enabled = false; transform.position = p; velocity = Vector3.zero; fall = 0f; Body.enabled = true; }

        void ReadCursor(Vector2 px)
        {
            var ray = cam.ScreenPointToRay(px);
            GroundPoint = OnPlane(ray, 0f); Vector3 plane = OnPlane(ray, data.aimPlaneHeight);
            AimEnemy = null; AimCollider = null;
            bool solid = Physics.Raycast(ray, out var hit, 200f, Layers.PlayerShot, QueryTriggerInteraction.Ignore);
            if (solid) AimEnemy = hit.collider.GetComponentInParent<Enemy>();
            if (AimEnemy && !AimEnemy.Alive) AimEnemy = null;
            if (!AimEnemy) AimEnemy = Enemy.NearestToCursor(cam, px, data.enemySnapPixels * Screen.height / 1080f);
            if (AimEnemy) { AimPoint = AimEnemy.Chest; return; }
            // thumbs give a direction, not a place: a box beside that direction must not turn him away
            if (solid && TouchControls.On && hit.collider.gameObject.layer != Layers.Ground) { Vector3 h = hit.point - transform.position, w = plane - transform.position; h.y = w.y = 0f; if (Vector3.Angle(h, w) > 5f) solid = false; }
            if (solid && hit.collider.gameObject.layer != Layers.Ground) { AimCollider = hit.collider; AimPoint = hit.point; return; }
            AimPoint = plane;
        }

        static Vector3 OnPlane(Ray r, float y) => r.direction.y > -0.01f ? r.GetPoint(60f) : r.GetPoint((y - r.origin.y) / r.direction.y);

        void OnControllerColliderHit(ControllerColliderHit h)
        {
            var rb = h.rigidbody; if (!rb || rb.isKinematic || h.moveDirection.y < -0.4f) return;
            // give the barrel part of my own speed instead of a new force every frame: no jitter
            Vector3 dir = h.moveDirection; dir.y = 0f; float mine = Vector3.Dot(velocity, dir), its = Vector3.Dot(rb.linearVelocity, dir), want = mine * data.pushStrength;
            if (want > its) rb.AddForceAtPosition(dir * Mathf.Min((want - its) * rb.mass * 0.5f, 26f), h.point, ForceMode.Impulse);
        }
    }
}
