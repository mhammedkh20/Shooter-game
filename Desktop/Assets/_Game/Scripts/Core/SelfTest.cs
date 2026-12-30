using System.Collections;
using System.Text;
using UnityEngine;

namespace BoneClan
{
    /// Plays by itself and measures speed. In the finished app it only runs with the command line word -selftest.
    public class SelfTest : MonoBehaviour
    {
        public static string Report = ""; public static bool Busy;
        static readonly float[] frames = new float[40000];

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void FromCommandLine()
        {
            if (Application.isEditor) return; foreach (var a in System.Environment.GetCommandLineArgs()) if (a == "-selftest") { Make().StartCoroutine(Whole()); return; }
        }
        static SelfTest Make() { var g = new GameObject("SelfTest"); DontDestroyOnLoad(g); return g.AddComponent<SelfTest>(); }

        /// Speed with this many living enemies while a simple bot shoots.
        public static void Speed(int enemies, float seconds) { Busy = true; Make().StartCoroutine(Measure(enemies, seconds, false)); }

        static IEnumerator Whole()
        {
            yield return new WaitForSecondsRealtime(2f); GameManager.I.Deploy(); Debug.Log("[SelfTest] deployed"); var w = GameManager.I.waves; float limit = Time.realtimeSinceStartup + 20f;
            while (w.Wave < 1 && Time.realtimeSinceStartup < limit) yield return null; yield return new WaitForSecondsRealtime(4f);
            Debug.Log("[SelfTest] wave " + w.Wave + ", enemies alive " + Enemy.Alives.Count + ", player health " + PlayerController.I.health.Health); yield return Measure(25, 12f, true); Application.Quit();
        }

        static IEnumerator Measure(int enemies, float seconds, bool log)
        {
            Busy = true; var p = PlayerController.I; var w = GameManager.I.waves; w.StopSpawning(); p.health.immortal = true; int sync = QualitySettings.vSyncCount; QualitySettings.vSyncCount = 0; Time.captureFramerate = 0; var old = GameInput.Override; Vector2 aim = new Vector2(Screen.width, Screen.height) * 0.6f; bool fire = false;
            GameInput.Override = () => new InputFrame { cursor = aim, fire = fire }; int n = 0, gc0 = 0; long mem = 0; float t = 0f; int seen = 0;
            while (t < seconds + 2f)
            {
                while (Enemy.Alives.Count < enemies) { int k = seen++; float a = k * 2.4f; var pre = k % 6 == 0 ? w.robot : k % 3 == 1 ? w.creature : w.soldier; w.Extra(pre, new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (9f + k % 7)); }
                Enemy best = null; float d = 99f; for (int k = 0; k < Enemy.Alives.Count; k++) { var e = Enemy.Alives[k]; float m = (e.transform.position - p.transform.position).sqrMagnitude; if (m < d * d && e.OnScreen(out _)) { d = Mathf.Sqrt(m); best = e; } }
                fire = best; if (best) aim = Camera.main.WorldToScreenPoint(best.Chest); if (p.rifle.Reserve < 30) p.rifle.AddAmmo(120);
                if (t > 2f && n < frames.Length) { if (n == 0) { gc0 = System.GC.CollectionCount(0); mem = System.GC.GetTotalMemory(false); } frames[n++] = Time.unscaledDeltaTime; } t += Time.unscaledDeltaTime; yield return null;
            }
            mem = System.GC.GetTotalMemory(false) - mem; float sum = 0f; for (int k = 0; k < n; k++) sum += frames[k]; System.Array.Sort(frames, 0, n); float low = 0f; int c = Mathf.Max(1, n / 100); for (int k = n - c; k < n; k++) low += frames[k];
            var s = new StringBuilder(); s.Append("[SelfTest] ").Append(Screen.width).Append("x").Append(Screen.height).Append(", ").Append(enemies).Append(" enemies: average ").Append((n / sum).ToString("F0")).Append(" fps, middle frame ").Append((frames[n / 2] * 1000f).ToString("F1")).Append(" ms, slowest 1% ").Append((c / low).ToString("F0")).Append(" fps, worst frame ").Append((frames[n - 1] * 1000f).ToString("F1")).Append(" ms, memory clean-ups ").Append(System.GC.CollectionCount(0) - gc0).Append(", new memory ").Append((mem / 1024f / sum).ToString("F0")).Append(" KB per second, GPU ").Append(SystemInfo.graphicsDeviceName);
            Report = s.ToString(); if (log) Debug.Log(Report); GameInput.Override = old; QualitySettings.vSyncCount = sync; Busy = false;
        }
    }
}
