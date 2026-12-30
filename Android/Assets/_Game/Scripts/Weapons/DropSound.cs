using UnityEngine;

namespace BoneClan
{
    /// Something small that falls on the floor and is heard on every bounce, quieter each time (empty magazines).
    public class DropSound : MonoBehaviour
    {
        public string sound = "MagDrop"; public float volume = 1f; public int most = 3; int hits; float last;
        [System.NonSerialized] public float firstHit = -1f;            // tests
        void OnEnable() { hits = 0; last = -1f; firstHit = -1f; }
        void OnCollisionEnter(Collision c)
        {
            float v = c.relativeVelocity.magnitude; if (hits >= most || v < 0.7f || Time.time - last < 0.07f) return; last = Time.time; if (hits == 0) firstHit = Time.time;
            AudioManager.Play(sound, transform.position, volume * Mathf.Clamp(v / 4f, 0.25f, 1f) * Mathf.Pow(0.6f, hits), 1f + hits * 0.06f); hits++;
        }
    }
}
