using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace BoneClan
{
    /// Everything the three enemies share: health, white flash, knockback, death, pooling, and the "only when I can see you" rule.
    [RequireComponent(typeof(NavMeshAgent))]
    public abstract class Enemy : MonoBehaviour, IDamageable
    {
        public static readonly List<Enemy> Alives = new List<Enemy>(48);
        public EnemyData data;
        public NavMeshAgent agent;
        public Animator animator;
        public Collider[] colliders;
        public Renderer[] renderers;
        public Transform model;

        public bool Alive { get; private set; }
        public bool Elite { get; private set; }
        public float Health { get; private set; }
        public float MaxHealth { get; private set; }
        public float LastShown { get; protected set; } = -99f;
        public float Accuracy { get; private set; } = 1f;
        public Vector3 Chest => transform.position + Vector3.up * (data.chestHeight * transform.localScale.y);
        public Vector3 BarPoint => transform.position + Vector3.up * (data.barHeight * transform.localScale.y);
        public virtual string StateName => "";

        protected float speedScale = 1f, stateTime, flash, deadTime, animSpeed = 1f; protected Vector3 knock; Vector3 modelHome; bool ghost;
        static MaterialPropertyBlock block; static readonly int FlashId = Shader.PropertyToID("_Flash"), AccentId = Shader.PropertyToID("_Accent"); bool blockOn; static int serial; protected int id;
        /// Every shot of every enemy goes through here: (enemy, screen position of its chest). Used by the tests.
        public static System.Action<Enemy, Vector3> ShotLog;
        /// Tests only: enemies stay alive but do nothing.
        public static bool Hold;

        protected virtual void Awake() { modelHome = model.localPosition; id = serial++; if (block == null) block = new MaterialPropertyBlock(); }

        public virtual void Spawn(Vector3 p, Quaternion r, float healthScale, float speed, float accuracy, WaveConfig cfg, bool elite)
        {
            Elite = elite; Alive = true; ghost = false; MaxHealth = data.health * healthScale * (elite ? cfg.eliteHealth : 1f); Health = MaxHealth; speedScale = speed; Accuracy = accuracy; LastShown = -99f; knock = Vector3.zero; flash = 0f; deadTime = 0f;
            transform.localScale = Vector3.one * (elite ? cfg.eliteScale : 1f); model.localPosition = modelHome; foreach (var c in colliders) c.enabled = true; SetLayer(Layers.Enemy);
            transform.SetPositionAndRotation(p, r); agent.enabled = true; agent.Warp(p); agent.speed = data.speed * speedScale; agent.isStopped = false; agent.updateRotation = false; agent.avoidancePriority = 30 + Random.Range(0, 40);
            animator.Rebind(); animator.Update(0f); if (!Alives.Contains(this)) Alives.Add(this); Block();
        }

        protected virtual void OnDisable() { Alives.Remove(this); Alive = false; }
        void SetLayer(int l) { foreach (var r in renderers) r.gameObject.layer = l; }

        // ------------------------------------------------------------ the player, as the enemy sees him
        protected static PlayerController P => PlayerController.I;
        protected static bool Fighting => GameManager.Playing && P && !P.health.Dead;
        protected Vector3 ToPlayer { get { Vector3 d = P.transform.position - transform.position; d.y = 0f; return d; } }

        /// Rule 6: the chest must be inside the picture (3 % margin).
        public bool OnScreen(out Vector3 v)
        {
            var cam = Camera.main; v = cam ? cam.WorldToViewportPoint(Chest) : Vector3.zero;
            return cam && v.z > 0f && v.x > 0.03f && v.x < 0.97f && v.y > 0.03f && v.y < 0.97f;
        }
        public static bool Clear(Vector3 a, Vector3 b) { Vector3 d = b - a; return !Physics.Raycast(a, d.normalized, d.magnitude, Layers.Props, QueryTriggerInteraction.Ignore); }
        protected bool CanShoot(Vector3 eye) => Fighting && ToPlayer.magnitude <= data.range && OnScreen(out _) && Clear(eye, P.transform.position + Vector3.up * 1.5f);

        // ------------------------------------------------------------ damage
        public void TakeDamage(in DamageInfo d)
        {
            if (!Alive) return; float amount = d.amount * Multiplier(d, out bool strong); Health -= amount; flash = 1f; LastShown = Time.time; Block();
            Vector3 push = d.direction; push.y = 0f; knock += push.normalized * (d.kind == DamageKind.Explosion ? d.impulse : data.knockback);
            if (d.kind != DamageKind.Explosion) { var s = data.kind == EnemyKind.Robot ? Surface.Robot : data.kind == EnemyKind.Creature ? Surface.Creature : Surface.Soldier; Fx.Impact(s, d.point, d.normal, transform, false); AudioManager.Impact(s, d.point); }
            bool killed = Health <= 0f; if (d.fromPlayer) GameManager.I.PlayerHit(this, amount, strong, killed, d.kind == DamageKind.Explosion ? Chest : d.point);
            if (killed) Die(d); else OnHurt(d);
        }
        protected virtual float Multiplier(in DamageInfo d, out bool strong) { strong = false; return d.kind == DamageKind.Explosion ? data.explosionMultiplier : data.bulletMultiplier; }
        protected virtual void OnHurt(in DamageInfo d) { }
        protected virtual void OnDeath(in DamageInfo d) { }

        void Die(in DamageInfo d)
        {
            Alive = false; Alives.Remove(this); deadTime = 0f; foreach (var c in colliders) c.enabled = false; SetLayer(Layers.Debris); if (agent.isOnNavMesh) agent.isStopped = true; agent.enabled = false; OnDeath(d); GameManager.I.EnemyKilled(this);
        }

        // ------------------------------------------------------------ every frame
        protected virtual void Update()
        {
            float dt = Time.deltaTime; if (flash > 0f) { flash = Mathf.MoveTowards(flash, 0f, dt / 0.05f); Block(); }
            if (!Alive)
            {
                deadTime += dt; if (knock.sqrMagnitude > 0.01f && deadTime < 0.6f) { transform.position += knock * dt; knock = Vector3.Lerp(knock, Vector3.zero, 7f * dt); }
                if (deadTime > 3.2f) model.localPosition += Vector3.down * (0.55f * dt); if (deadTime > 4.8f) Pool.Release(gameObject); return;
            }
            stateTime += dt;
            if (knock.sqrMagnitude > 0.01f) { if (agent.isOnNavMesh) agent.Move(knock * dt); knock = Vector3.Lerp(knock, Vector3.zero, 9f * dt); }
            if (!Fighting) { if (agent.isOnNavMesh) agent.isStopped = true; Idle(); return; }
            if (Hold) { if (agent.isOnNavMesh) agent.isStopped = true; Idle(); return; }
            Think(dt);
        }
        protected abstract void Think(float dt); protected virtual void Idle() { }

        protected void Face(Vector3 dir, float dt, float scale = 1f) { dir.y = 0f; if (dir.sqrMagnitude > 0.01f) transform.rotation = Quaternion.RotateTowards(transform.rotation, Quaternion.LookRotation(dir), data.turnSpeed * scale * dt); }
        protected void Go(Vector3 p) { if (!agent.isOnNavMesh) return; agent.isStopped = false; agent.SetDestination(p); }
        protected void Stop() { if (agent.isOnNavMesh) { agent.isStopped = true; } }
        protected bool Arrived(float d = 0.6f) => !agent.isOnNavMesh || !agent.pathPending && agent.remainingDistance <= d;
        protected static bool Sample(Vector3 p, float r, out Vector3 on) { if (NavMesh.SamplePosition(p, out var h, r, NavMesh.AllAreas) && Mathf.Abs(h.position.x) < 19.2f && Mathf.Abs(h.position.z) < 19.2f) { on = h.position; return true; } on = p; return false; }

        protected virtual Color Accent => Elite ? new Color(1.5f, 0.10f, 0.05f) : Color.black;
        protected void Block()
        {
            var a = Accent; bool need = flash > 0f || a.maxColorComponent > 0.01f; if (!need && !blockOn) return; blockOn = need;
            if (!need) { foreach (var r in renderers) r.SetPropertyBlock(null); return; }
            foreach (var r in renderers) { r.GetPropertyBlock(block); block.SetFloat(FlashId, flash > 0f ? 0.055f * flash : 0f); block.SetColor(AccentId, a); r.SetPropertyBlock(block); }
        }

        /// The enemy whose chest is closest to the dot, if it is close enough and in the open.
        public static Enemy NearestToCursor(Camera cam, Vector2 px, float max)
        {
            Enemy best = null; float d = max;
            for (int i = 0; i < Alives.Count; i++)
            {
                var e = Alives[i]; Vector3 s = cam.WorldToScreenPoint(e.Chest); if (s.z <= 0f) continue; float m = Vector2.Distance(px, s); if (m < d) { d = m; best = e; }
            }
            return best;
        }
        public void ShowBar() => LastShown = Time.time;

        /// One hitscan bullet toward the player. Cover, real or personal, always wins.
        protected void Bullet(Vector3 muzzle, float inaccuracy, float width, float alpha)
        {
            Vector3 target = P.transform.position + Vector3.up * 1.15f, dir = (target - muzzle).normalized; Vector2 r = Random.insideUnitCircle * inaccuracy;
            dir = Quaternion.AngleAxis(r.x, Vector3.up) * Quaternion.AngleAxis(r.y * 0.5f, Vector3.Cross(Vector3.up, dir)) * dir; Vector3 end = muzzle + dir * 40f; Vector3 from = transform.position + Vector3.up * muzzle.y;
            var d = new DamageInfo { amount = data.damage, impulse = data.propImpulse, direction = dir, origin = transform.position, kind = DamageKind.Bullet };
            if (Ballistics.Cast(from, dir, 60f, Layers.EnemyShot, null, out var hit))
            {
                end = hit.point; d.point = hit.point; d.normal = hit.normal; var me = hit.collider.GetComponentInParent<PlayerHealth>(); if (me) me.TakeDamage(d); else Ballistics.HitWorld(hit.collider, d);
            }
            Fx.Tracer(muzzle, end, width, alpha, Random.Range(0.05f, 0.09f), true);
        }
    }
}
