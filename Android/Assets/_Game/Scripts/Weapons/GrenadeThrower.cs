using UnityEngine;

namespace BoneClan
{
    /// Hold G: pin out, wound up, the marker shows where it lands. Let go: he throws, and it lands exactly there.
    [DefaultExecutionOrder(170)]
    public class GrenadeThrower : MonoBehaviour
    {
        public GrenadeData data;
        public Transform hand;
        public GameObject inHand;                   // model in his right hand while winding up
        public GrenadeProjectile projectile;
        public GameObject pinPrefab, leverPrefab;
        public LineRenderer arc;
        public Transform marker, blast;             // small bright ring, faint radius ring
        PlayerController pc; float readyAt, releaseAt = -1f; bool blocked; Vector3 target;

        public bool Holding { get; private set; }
        public bool Busy => Holding || releaseAt > 0f;
        public float Cooldown01 => Mathf.Clamp01((readyAt - Time.time) / data.cooldown);
        public float CooldownLeft => Mathf.Max(0f, readyAt - Time.time);
        public Vector3 Target => target;

        void Awake() { pc = GetComponentInParent<PlayerController>(); Show(false); if (inHand) inHand.SetActive(false); }

        void LateUpdate()
        {
            if (GameTime.Paused) return;
            var f = GameInput.Now;
            if (!pc.Active) { if (Busy) Cancel(); return; }
            if (!f.grenade) blocked = false;
            if (releaseAt > 0f) { if (Time.time >= releaseAt) Launch(); return; }
            if (!Holding && f.grenade && !blocked && Time.time >= readyAt) { Holding = true; if (inHand) inHand.SetActive(true); AudioManager.Play("Pin", hand.position); Fx.Debris(pinPrefab, hand.position, Random.rotation, pc.transform.right * 0.8f + Vector3.up * 1.2f, 9f, 3f); }
            if (!Holding) return;
            Aim();
            if (!f.grenade) { Holding = false; releaseAt = Time.time + data.releaseDelay; Show(false); PlayerAnimation.I.Release(); }
        }

        void Aim()
        {
            Vector3 d = pc.GroundPoint - pc.transform.position; d.y = 0f; float m = d.magnitude; d = m > 0.01f ? d / m : pc.transform.forward;
            target = pc.transform.position + d * Mathf.Clamp(m, data.minRange, data.maxRange);
            target.x = Mathf.Clamp(target.x, -19.4f, 19.4f); target.z = Mathf.Clamp(target.z, -19.4f, 19.4f); target.y = 0f;
            Show(true); Vector3 from = hand.position; float g = -Physics.gravity.y; Vector3 v = Solve(from, ref target, out float time);
            const int n = 28; if (arc.positionCount != n) arc.positionCount = n;
            for (int i = 0; i < n; i++) { float t = time * i / (n - 1); arc.SetPosition(i, from + v * t + 0.5f * g * t * t * Vector3.down); }
            marker.position = target + Vector3.up * 0.03f; blast.position = target + Vector3.up * 0.02f; blast.localScale = Vector3.one * data.radius * 2f;
            marker.localScale = Vector3.one * (0.55f + 0.04f * Mathf.Sin(Time.time * 8f));
        }

        /// Flies over props in the way by throwing higher. If that is not enough, the target moves to where it would really drop.
        Vector3 Solve(Vector3 from, ref Vector3 to, out float time)
        {
            Vector3 v = default; time = 0f;
            for (int k = 0; k < 3; k++)
            {
                Vector3 hit = to;
                for (int h = 0; h < 3; h++) { v = Velocity(from, to, out time, h * 0.5f); if (!Blocked(from, v, time, out hit)) return v; }
                to = new Vector3(hit.x, 0f, hit.z);
            }
            return v;
        }
        static bool Blocked(Vector3 from, Vector3 v, float time, out Vector3 drop)
        {
            const int n = 14; Vector3 a = from; drop = from;
            for (int i = 1; i <= n; i++)
            {
                float t = time * i / n; Vector3 b = from + v * t + 0.5f * t * t * Physics.gravity, d = b - a; float m = d.magnitude;
                if (Physics.SphereCast(a, 0.07f, d / m, out var hit, m, Layers.Props, QueryTriggerInteraction.Ignore)) { Vector3 back = -v; back.y = 0f; drop = hit.point + back.normalized * 0.45f; return true; }
                a = b;
            }
            return false;
        }

        /// Ballistic launch: highest point is arcHeight above the ground, touches the ground exactly at the target.
        public Vector3 Velocity(Vector3 from, Vector3 to, out float time, float higher = 0f)
        {
            float g = -Physics.gravity.y, r = 0.045f, top = Mathf.Max(data.arcHeight + higher, from.y + 0.25f), up = Mathf.Sqrt(2f * g * (top - from.y)), down = Mathf.Sqrt(2f * (top - r) / g);
            time = up / g + down; Vector3 flat = to - from; flat.y = 0f; return flat / time + Vector3.up * up;
        }

        void Launch()
        {
            releaseAt = -1f; readyAt = Time.time + data.cooldown; blocked = true; if (inHand) inHand.SetActive(false);
            Vector3 v = Solve(hand.position, ref target, out _); var g = Pool.Get(projectile.gameObject, hand.position, Random.rotation).GetComponent<GrenadeProjectile>(); g.Launch(data, v, target);
            Fx.Debris(leverPrefab, hand.position, Random.rotation, v * 0.25f + pc.transform.right * 1.2f, 12f, 3f);
        }

        public void Cancel() { Holding = false; releaseAt = -1f; blocked = true; Show(false); if (inHand) inHand.SetActive(false); }
        void Show(bool on) { if (arc && arc.enabled != on) arc.enabled = on; if (marker && marker.gameObject.activeSelf != on) marker.gameObject.SetActive(on); if (blast && blast.gameObject.activeSelf != on) blast.gameObject.SetActive(on); }
    }
}
