using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BoneClan
{
    /// Title, pause and game-over screens.
    public class Menus : MonoBehaviour
    {
        public CanvasGroup title, pause, over; public TMP_Text overScore, overStats, overKills, bestLine, titleBest; public Slider volume, sensitivity; public TMP_Text volumeText, sensText, clickText; public Button resume, restart, quit, redeploy, quit2; GameManager gm; float shownAt;

        void Start()
        {
            gm = GameManager.I; gm.Changed += Changed; volume.value = AudioManager.Master; sensitivity.value = GameInput.Sensitivity; Labels();
            volume.onValueChanged.AddListener(v => { AudioManager.Master = v; Labels(); }); sensitivity.onValueChanged.AddListener(v => { GameInput.Sensitivity = v; Labels(); });
            Bind(resume, () => gm.Resume()); Bind(restart, () => gm.Restart()); Bind(quit, () => gm.Quit()); Bind(redeploy, () => gm.Restart()); Bind(quit2, () => gm.Quit()); titleBest.text = gm.Best > 0 ? "BEST  " + gm.Best.ToString("000000") + "     WAVE  " + gm.BestWave.ToString("00") : ""; Changed(gm.State);
        }
        void OnDestroy() { if (gm) gm.Changed -= Changed; }
        void Bind(Button b, System.Action a) => b.onClick.AddListener(() => { AudioManager.Play("Click", Vector3.zero); a(); });
        void Labels() { volumeText.text = Mathf.RoundToInt(volume.value * 100f) + "%"; sensText.text = sensitivity.value.ToString("0.00"); }
        static void Show(CanvasGroup g, bool on) { g.alpha = on ? 1f : 0f; g.interactable = g.blocksRaycasts = on; }
        void Changed(GameState s)
        {
            shownAt = Time.unscaledTime; Show(title, s == GameState.Title); Show(pause, s == GameState.Paused); Show(over, s == GameState.GameOver); if (s != GameState.GameOver) return;
            overScore.text = gm.Score.ToString("000000"); bestLine.text = gm.NewBest ? "NEW BEST SCORE" : "BEST  " + gm.Best.ToString("000000"); int t = Mathf.FloorToInt(gm.PlayTime); overStats.text = "WAVE  <color=#F2F0E6>" + gm.waves.Wave.ToString("00") + "</color>      TIME  <color=#F2F0E6>" + (t / 60).ToString("00") + ":" + (t % 60).ToString("00") + "</color>      KILLS  <color=#F2F0E6>" + gm.TotalKills + "</color>";
            overKills.text = "SOLDIERS  <color=#FFB840>" + gm.Kills[(int)EnemyKind.Soldier] + "</color>      ROBOTS  <color=#9DB7D6>" + gm.Kills[(int)EnemyKind.Robot] + "</color>      CREATURES  <color=#5FE3F2>" + gm.Kills[(int)EnemyKind.Creature] + "</color>";
        }
        void Update()
        {
            if (gm.State != GameState.Title) return; var c = clickText.color; c.a = 0.55f + 0.45f * Mathf.Sin(Time.unscaledTime * 3f); clickText.color = c; if (GameInput.Now.click && Time.unscaledTime - shownAt > 0.3f) { AudioManager.Play("Click", Vector3.zero); gm.Deploy(); }
        }
    }
}
