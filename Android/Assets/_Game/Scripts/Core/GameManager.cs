using System;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace BoneClan
{
    public enum GameState { Title, Playing, Paused, GameOver }

    /// Game flow, score, combo and kill statistics.
    [DefaultExecutionOrder(-150)]
    public class GameManager : MonoBehaviour
    {
        public static GameManager I { get; private set; }
        public static bool Playing => I && I.State == GameState.Playing;
        static bool skipTitle;
        public WaveManager waves; public WaveConfig config;

        public GameState State { get; private set; }
        public int Score { get; private set; }
        public int Best { get; private set; }
        public int BestWave { get; private set; }
        public float Combo { get; private set; } = 1f;
        public float ComboLeft { get; private set; }
        public float PlayTime { get; private set; }
        public readonly int[] Kills = new int[3];
        public int TotalKills => Kills[0] + Kills[1] + Kills[2];
        public bool NewBest { get; private set; }
        public event Action<GameState> Changed;
        public event Action<bool> HitMarker;             // true = kill
        float overAt = -1f;

        void Awake()
        {
            I = this; Enemy.Alives.Clear(); CoverSpots.Clear(); EnemySoldier.Shooters = 0; EnemySoldier.Reloads = EnemySoldier.CoverMoves = 0; EnemyCreature.Bites = EnemyCreature.FlankBites = EnemyCreature.Flinches = 0;
            Best = PlayerPrefs.GetInt("bc_best", 0); BestWave = PlayerPrefs.GetInt("bc_bestwave", 0); Application.targetFrameRate = Application.isMobilePlatform ? 60 : -1; QualitySettings.maxQueuedFrames = Application.isMobilePlatform ? 2 : 1;      // the picture follows the mouse without waiting frames
        }
        void Start() { if (skipTitle) { skipTitle = false; Deploy(); } else Set(GameState.Title); }
        void OnDestroy() { if (I == this) I = null; }

        void Set(GameState s)
        {
            State = s; GameTime.SetPaused(s == GameState.Paused); GameInput.Capture(s == GameState.Playing); if (CameraRig.I) CameraRig.I.titleOrbit = s == GameState.Title; Changed?.Invoke(s);
        }

        public void Deploy() { if (State != GameState.Title) return; GameInput.CenterCursor(); Set(GameState.Playing); CameraRig.I.Snap(); waves.Begin(); }
        public void Pause() { if (State == GameState.Playing) Set(GameState.Paused); }
        public void Resume() { if (State == GameState.Paused) Set(GameState.Playing); }
        public void Restart() { skipTitle = true; GameTime.SetPaused(false); GameTime.Clear(); SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex < 0 ? 0 : SceneManager.GetActiveScene().buildIndex); }
        public void Quit()
        {
            PlayerPrefs.Save();
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void Update()
        {
            var f = GameInput.Now; if (f.restart && State != GameState.Title) { Restart(); return; }
            if (f.pause) { if (State == GameState.Playing) Pause(); else if (State == GameState.Paused) Resume(); }
            if (State == GameState.Playing)
            {
                if (!PlayerController.I.health.Dead) PlayTime += Time.deltaTime; if (ComboLeft > 0f) { ComboLeft -= Time.deltaTime; if (ComboLeft <= 0f) Combo = 1f; }
                if (overAt > 0f && Time.unscaledTime >= overAt) { overAt = -1f; Set(GameState.GameOver); }
            }
        }
        void OnApplicationFocus(bool focus) { if (!focus && State == GameState.Playing && GameInput.Override == null && !Application.isEditor) Pause(); }

        public void PlayerDied()
        {
            overAt = Time.unscaledTime + 2.4f; GameTime.SlowMotion(0.35f, 1.2f); NewBest = Score > Best; if (NewBest) { Best = Score; PlayerPrefs.SetInt("bc_best", Best); } if (waves.Wave > BestWave) { BestWave = waves.Wave; PlayerPrefs.SetInt("bc_bestwave", BestWave); } PlayerPrefs.Save();
        }

        public void PlayerHit(Enemy e, float amount, bool strong, bool kill, Vector3 at)
        {
            FloatingText.Number(Mathf.RoundToInt(amount), at + Vector3.up * 0.35f, strong); HitMarker?.Invoke(kill); AudioManager.Play(kill ? "Kill" : "Hit", at); if (kill) GameTime.HitStop(e.Elite ? 0.045f : 0.032f);
        }
        public void EnemyKilled(Enemy e)
        {
            Kills[(int)e.data.kind]++; if (ComboLeft > 0f) Combo += config.comboStep; ComboLeft = config.comboTime; int s = Mathf.RoundToInt(e.data.score * (e.Elite ? config.eliteScore : 1) * Combo); AddScore(s); FloatingText.Show("+" + s, e.BarPoint, new Color(1f, 0.80f, 0.36f), 1f);
            waves.Killed(e);
        }
        public void AddScore(int s) => Score += s;
    }
}
