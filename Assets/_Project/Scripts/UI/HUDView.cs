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
        [Tooltip("상호작용 안내 뒤 어두운 받침 (빛 위에서도 읽히게, T95). 비우면 글씨만 켜고 끈다")]
        [SerializeField] private GameObject interactPlate;
        [Tooltip("안내 앞 키 글자 색 (\"E · 줍기\" → E만 이 색으로)")]
        [SerializeField] private Color promptKeyColor = new Color(1f, 0.75f, 0.4f);

        [Header("화면")]
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject clearPanel;
        [SerializeField] private TMP_Text clearStatsText;

        [SerializeField] private float maxFuel = 100f;

        [Header("고대 화로 (T55)")]
        [Tooltip("화로 활성화 알림 (화면 중앙 위). 비우면 표시 안 함")]
        [SerializeField] private TMP_Text hearthNotice;
        [SerializeField] private float noticeSeconds = 4f;
        [SerializeField] private string noticeActivated = "고대 화로가 깨어났다";
        [Tooltip("처음 켠 화로에서만 덧붙이는 설명")]
        [SerializeField] private string noticeFirstHint = "화로 곁에 머물면 불꽃이 다시 차오른다";
        [Tooltip("충전 중 연료바 색 (기존 색과 번갈아 빛남)")]
        [SerializeField] private Color rechargeColor = new Color(1f, 0.78f, 0.35f);
        [Tooltip("충전 중 연료 숫자 뒤에 붙는 표시")]
        [SerializeField] private string rechargeSuffix = " ▲";

        [Header("문구 (코드 수정 없이 여기서 바꾼다)")]
        [SerializeField] private string lowLabel = "약불";
        [SerializeField] private string midLabel = "중불";
        [SerializeField] private string highLabel = "강불";
        [SerializeField] private string outLabel = "소화";
        [Tooltip("{0} = 불 상태, {1} = 보유 보급품, {2} = 최대 보급품")]
        [SerializeField] private string flameFormat = "{0} · 연료 {1}/{2}";
        [Tooltip("{0} = 분, {1} = 초(두 자리), {2} = 사망 횟수")]
        [SerializeField] private string clearStatsFormat = "클리어 시간 {0}:{1:00}\n사망 {2}회";
        [SerializeField] private int maxReserve = 2;

        private float fuelBarBaseAlpha = 1f;   // 에디터에서 정한 연료바 투명도 기준으로 점멸
        private Color fuelBarBaseColor = Color.white;
        private bool recharging;
        private int lastFuel = 100;
        private int hearthsShown;
        private float noticeUntil = -1f;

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
            GameEvents.RechargeStarted += OnRechargeStarted;
            GameEvents.RechargeStopped += OnRechargeStopped;
            GameEvents.HearthActivated += OnHearthActivated;
        }

        private void OnDisable()
        {
            GameEvents.RechargeStarted -= OnRechargeStarted;
            GameEvents.RechargeStopped -= OnRechargeStopped;
            GameEvents.HearthActivated -= OnHearthActivated;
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

        private void Awake()
        {
            if (fuelBar != null) { fuelBarBaseAlpha = fuelBar.color.a; fuelBarBaseColor = fuelBar.color; }
        }

        private void Start()
        {
            SetActive(pausePanel, false);
            SetActive(gameOverPanel, false);
            SetActive(clearPanel, false);
            OnPrompt(null);
            OnPuzzleProgress(null);
            if (hearthNotice != null) hearthNotice.gameObject.SetActive(false);
        }

        // ---------- 고대 화로 (T55) ----------

        private void OnRechargeStarted() { recharging = true; OnFuel(lastFuel); }
        private void OnRechargeStopped() { recharging = false; OnFuel(lastFuel); }

        /// <summary>화로 최초 활성화 알림. 이벤트 자체가 화로마다 한 번만 온다.</summary>
        private void OnHearthActivated(string hearthId, string zoneId)
        {
            hearthsShown++;
            if (hearthNotice == null) return;
            hearthNotice.text = hearthsShown == 1 && !string.IsNullOrEmpty(noticeFirstHint)
                ? noticeActivated + "\n<size=75%>" + noticeFirstHint + "</size>"
                : noticeActivated;
            hearthNotice.gameObject.SetActive(true);
            noticeUntil = Time.unscaledTime + noticeSeconds;
        }

        public bool IsRecharging => recharging;
        public bool IsNoticeVisible => hearthNotice != null && hearthNotice.gameObject.activeSelf;

        private void OnFuel(int v)
        {
            lastFuel = v;
            if (fuelText != null) fuelText.text = recharging ? v + rechargeSuffix : v.ToString();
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
            string m = extinguished ? outLabel : mode switch
            {
                FlameMode.Low => lowLabel,
                FlameMode.High => highLabel,
                _ => midLabel
            };
            flameText.text = string.Format(flameFormat, m, reserve, maxReserve);
        }

        private void OnHealth(int hp)
        {
            if (hearts == null) return;
            for (int i = 0; i < hearts.Length; i++) if (hearts[i] != null) hearts[i].enabled = i < hp;
        }

        private string promptText;

        private void OnPrompt(string p)
        {
            promptText = p;
            RefreshPrompt();
        }

        /// <summary>상호작용 안내는 플레이 중에만 보인다 (대화창과 겹치지 않게, T81).</summary>
        private void RefreshPrompt()
        {
            if (interactPrompt == null) return;
            bool playing = GameManager.Instance == null || GameManager.Instance.IsPlaying;
            bool show = playing && !string.IsNullOrEmpty(promptText);
            interactPrompt.gameObject.SetActive(show);
            if (interactPlate != null) interactPlate.SetActive(show);
            interactPrompt.text = FormatPrompt(promptText);
        }

        /// <summary>"E · 공고 줍기" → 키 글자만 강조 "[E] 공고 줍기".</summary>
        private string FormatPrompt(string p)
        {
            if (string.IsNullOrEmpty(p)) return "";
            int dot = p.IndexOf(" · ", System.StringComparison.Ordinal);
            if (dot <= 0 || dot > 6) return p;
            string key = p.Substring(0, dot);
            string rest = p.Substring(dot + 3);
            return $"<color=#{ColorUtility.ToHtmlStringRGB(promptKeyColor)}><b>[{key}]</b></color>  {rest}";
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
            RefreshPrompt();
            SetActive(pausePanel, s == GameState.Paused);
            SetActive(gameOverPanel, s == GameState.GameOver);
            SetActive(clearPanel, s == GameState.Clear);
            if (s == GameState.GameOver) deaths++;
            if (s == GameState.Clear && clearStatsText != null && GameManager.Instance != null)
            {
                float t = GameManager.Instance.GameTime;
                clearStatsText.text = string.Format(clearStatsFormat, (int)(t / 60), (int)(t % 60), deaths);
            }
        }

        // 연료 20 이하 점멸 (표현)
        private void Update()
        {
            if (hearthNotice != null && noticeUntil > 0f && Time.unscaledTime > noticeUntil)
            {
                hearthNotice.gameObject.SetActive(false);
                noticeUntil = -1f;
            }
            if (fuelBar == null) return;
            float a = fuelLow && !extinguished && !recharging ? 0.4f + 0.6f * Mathf.Abs(Mathf.Sin(Time.unscaledTime * 6f)) : 1f;
            // 충전 중: 따뜻한 색으로 천천히 맥동
            var c = recharging
                ? Color.Lerp(fuelBarBaseColor, rechargeColor, 0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 5f))
                : fuelBarBaseColor;
            c.a = fuelBarBaseAlpha * a; fuelBar.color = c;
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
