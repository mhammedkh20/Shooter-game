using UnityEngine;

namespace BoneClan
{
    /// One owner for Time.timeScale: pause, hit-stop on kills and the short slow motion at the end of a wave.
    public class GameTime : MonoBehaviour
    {
        static GameTime i;
        public static bool Paused { get; private set; }
        float stop, slow, slowScale = 1f; const float FixedStep = 1f / 60f;

        void Awake() { i = this; Paused = false; Time.timeScale = 1f; Time.fixedDeltaTime = FixedStep; }
        void OnDestroy() { if (i == this) { i = null; Paused = false; Time.timeScale = 1f; Time.fixedDeltaTime = FixedStep; } }

        public static void SetPaused(bool p) { Paused = p; if (i) i.Apply(); }
        public static void HitStop(float seconds) { if (i) i.stop = Mathf.Max(i.stop, seconds); }
        public static void SlowMotion(float scale, float seconds) { if (i) { i.slowScale = scale; i.slow = seconds; } }
        public static void Clear() { if (i) { i.stop = i.slow = 0f; i.Apply(); } }

        void Update()
        {
            if (Paused) { Apply(); return; }
            float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f); stop -= dt; slow -= dt; Apply();
        }

        void Apply()
        {
            float s = Paused ? 0f : stop > 0f ? 0.04f : slow > 0f ? Mathf.Lerp(1f, slowScale, Mathf.Clamp01(slow / 0.25f)) : 1f;
            if (Time.timeScale != s) { Time.timeScale = s; Time.fixedDeltaTime = FixedStep * Mathf.Clamp(s, 0.25f, 1f); }
        }
    }
}
