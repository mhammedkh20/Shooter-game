using UnityEngine;

namespace BoneClan
{
    /// Something left on the ground by a dead enemy: lies there, blinks before it disappears, slides to the player when he is near.
    public abstract class Pickup : MonoBehaviour
    {
        public float life = 22f, magnet = 2.6f, reach = 0.75f; public Transform visual; float born;

        protected virtual void OnEnable() { born = Time.time; if (visual) visual.gameObject.SetActive(true); }

        void Update()
        {
            float t = Time.time - born; Animate(t); bool blink = t > life - 4f && Mathf.Sin(t * 14f) < 0f; if (visual.gameObject.activeSelf == blink) visual.gameObject.SetActive(!blink);
            if (t > life) { Pool.Release(gameObject); return; }
            var p = PlayerController.I; if (!p || p.health.Dead || t < 0.35f || !Wanted(p)) return;
            Vector3 d = p.transform.position - transform.position; d.y = 0f; float m = d.magnitude;
            if (m < magnet) transform.position += d / Mathf.Max(m, 0.01f) * Mathf.Min(m, Mathf.Lerp(9f, 4f, m / magnet) * Time.deltaTime);
            if (m < reach) { Take(p); Pool.Release(gameObject); }
        }

        protected abstract void Animate(float t); protected abstract bool Wanted(PlayerController p); protected abstract void Take(PlayerController p);
    }
}
