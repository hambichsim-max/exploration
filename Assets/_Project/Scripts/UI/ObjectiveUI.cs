using BelowTheFlame.Core;
using TMPro;
using UnityEngine;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// 현재 목표 UI (UI_CurrentTarget). GameEvents.ObjectiveChanged를 받아 문구를 바꾸고 잠깐 강조한다.
    /// 빈 문구면 숨긴다.
    /// </summary>
    public class ObjectiveUI : MonoBehaviour
    {
        [SerializeField] private CanvasGroup root;
        [SerializeField] private TMP_Text text;
        [Tooltip("시작할 때 보여줄 목표. 비우면 숨긴 채로 시작")]
        [SerializeField] private string initialObjective = "";
        [SerializeField] private float pulseTime = 0.6f;

        public string Current { get; private set; } = "";
        private float pulseT = -1f;

        private Canvas canvas;

        private void OnEnable()
        {
            GameEvents.ObjectiveChanged += Set;
            GameEvents.GameStateChanged += OnState;
        }

        private void OnDisable()
        {
            GameEvents.ObjectiveChanged -= Set;
            GameEvents.GameStateChanged -= OnState;
        }

        // 이 캔버스(목표·퀘스트·안내 띠)는 HUD보다 위에 그려진다. 게임오버·일시정지·클리어 화면 위에 겹치지 않게
        // 그동안 캔버스만 끈다 (스크립트는 계속 돌아 이벤트를 받는다).
        private void OnState(GameState s)
        {
            if (canvas == null) canvas = GetComponentInParent<Canvas>(true);
            if (canvas == null) return;
            canvas = canvas.rootCanvas;
            canvas.enabled = s != GameState.GameOver && s != GameState.Paused && s != GameState.Clear;
        }

        private void Start() => Set(initialObjective);

        public void Set(string objective)
        {
            Current = objective ?? "";
            bool show = Current.Length > 0;
            if (text != null) text.text = Current;
            if (root != null) root.gameObject.SetActive(show);
            if (show) pulseT = 0f;
        }

        private void Update()
        {
            if (pulseT < 0f || root == null) return;
            pulseT += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(pulseT / pulseTime);
            root.alpha = k;
            root.transform.localScale = Vector3.one * Mathf.Lerp(1.08f, 1f, k);
            if (k >= 1f) pulseT = -1f;
        }
    }
}
