using BelowTheFlame.Core;
using BelowTheFlame.Fire;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// 9장 HUD. 배경 없이 화면 모서리에 작게. 이벤트만 구독한다(매 프레임 폴링 X, 점멸만 Update).
    /// 몬스터 탐지 상태는 표시하지 않는다(눈 발광·경고음으로 전달).
    /// </summary>
    public class HUDView : MonoBehaviour
    {
        [Header("모서리 HUD")]
        [SerializeField] private Image[] hearts;          // 3개
        [SerializeField] private Image fuelBar;           // Image Type = Filled
        [SerializeField] private TMP_Text fuelText;       // "68"
        [SerializeField] private TMP_Text flameText;      // "중불 · 연료 1/2"
        [SerializeField] private TMP_Text zoneText;       // "봉인의 회랑"
        [SerializeField] private TMP_Text puzzleText;     // "석판 1 / 3 활성화"

        [Header("중앙")]
        [SerializeField] private TMP_Text interactPrompt; // "E · 석판 회전"

        [Header("화면")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject clearPanel;
        [SerializeField] private TMP_Text clearStatsText;

        [SerializeField] private float maxFuel = 100f;

        private bool fuelLow;
        private FlameMode mode = FlameMode.Mid;
        private int reserve;
        private int deaths;
        private bool extinguished;

        private void OnEnable()
        {
            GameEvents.FuelChanged += OnFuel;
            GameEvents.FuelLow += OnFuelLow;
            GameEvents.FlameModeChanged += OnMode;
            GameEvents.ReserveChanged += OnReserve;
            GameEvents.Extinguished += OnExtinguished;
            GameEvents.Relit += OnRelit;
            GameEvents.HealthChanged += OnHealth;
            GameEvents.InteractPromptChanged += OnPrompt;
            GameEvents.ZoneEntered += OnZone;
            GameEvents.PuzzleProgress += OnPuzzleProgress;
            GameEvents.GameStateChanged += OnState;
        }

        private void OnDisable()
        {
            GameEvents.FuelChanged -= OnFuel;
            GameEvents.FuelLow -= OnFuelLow;
            GameEvents.FlameModeChanged -= OnMode;
            GameEvents.ReserveChanged -= OnReserve;
            GameEvents.Extinguished -= OnExtinguished;
            GameEvents.Relit -= OnRelit;
            GameEvents.HealthChanged -= OnHealth;
            GameEvents.InteractPromptChanged -= OnPrompt;
            GameEvents.ZoneEntered -= OnZone;
            GameEvents.PuzzleProgress -= OnPuzzleProgress;
            GameEvents.GameStateChanged -= OnState;
        }

        private void Start()
        {
            SetActive(pausePanel, false);
            SetActive(gameOverPanel, false);
            SetActive(clearPanel, false);
            OnPrompt(null);
            OnPuzzleProgress(null);
        }

        private void OnFuel(int v)
        {
            if (fuelText != null) fuelText.text = v.ToString();
            if (fuelBar != null) fuelBar.fillAmount = v / maxFuel;
            if (v > 20) fuelLow = false;
        }

        private void OnFuelLow() => fuelLow = true;
        private void OnMode(FlameMode m) { mode = m; RefreshFlame(); }
        private void OnReserve(int r) { reserve = r; RefreshFlame(); }
        private void OnExtinguished() { extinguished = true; RefreshFlame(); }
        private void OnRelit() { extinguished = false; RefreshFlame(); }

        private void RefreshFlame()
        {
            if (flameText == null) return;
            string m = extinguished ? "소화" : mode switch
            {
                FlameMode.Low => "약불",
                FlameMode.High => "강불",
                _ => "중불"
            };
            flameText.text = $"{m} · 연료 {reserve}/2";
        }

        private void OnHealth(int hp)
        {
            if (hearts == null) return;
            for (int i = 0; i < hearts.Length; i++) if (hearts[i] != null) hearts[i].enabled = i < hp;
        }

        private void OnPrompt(string p)
        {
            if (interactPrompt == null) return;
            interactPrompt.gameObject.SetActive(!string.IsNullOrEmpty(p));
            interactPrompt.text = p ?? "";
        }

        private void OnZone(string z) { if (zoneText != null) zoneText.text = z; }

        private void OnPuzzleProgress(string s)
        {
            if (puzzleText == null) return;
            puzzleText.gameObject.SetActive(!string.IsNullOrEmpty(s));
            puzzleText.text = s ?? "";
        }

        private void OnState(GameState s)
        {
            SetActive(pausePanel, s == GameState.Paused);
            SetActive(gameOverPanel, s == GameState.GameOver);
            SetActive(clearPanel, s == GameState.Clear);
            if (s == GameState.GameOver) deaths++;
            if (s == GameState.Clear && clearStatsText != null && GameManager.Instance != null)
            {
                float t = GameManager.Instance.GameTime;
                clearStatsText.text = $"클리어 시간 {(int)(t / 60)}:{(int)(t % 60):00}\n사망 {deaths}회";
            }
        }

        // 연료 20 이하 점멸 (표현)
        private void Update()
        {
            if (fuelBar == null) return;
            float a = fuelLow && !extinguished ? 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            var c = fuelBar.color; c.a = a; fuelBar.color = c;
        }

        // 버튼 연결용
        public void OnClickResume() => GameManager.Instance.SetState(GameState.Playing);
        public void OnClickRestart() => GameManager.Instance.RestartFromCheckpoint();
        /// <summary>클리어 화면: 처음부터 다시 (씬 다시 불러오기).</summary>
        public void OnClickRestartGame() =>
            UnityEngine.SceneManagement.SceneManager.LoadScene(UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex);
        public void OnClickQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private static void SetActive(GameObject go, bool on) { if (go != null) go.SetActive(on); }
    }
}
