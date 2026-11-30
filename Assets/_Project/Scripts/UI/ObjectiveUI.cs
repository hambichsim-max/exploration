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

        private void OnEnable() => GameEvents.ObjectiveChanged += Set;
        private void OnDisable() => GameEvents.ObjectiveChanged -= Set;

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
