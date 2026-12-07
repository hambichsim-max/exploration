using System;
using BelowTheFlame.Core;
using BelowTheFlame.Dialogue;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// 진행 문구와 안내 문구를 나눠 띄운다.
    ///   - GameEvents.PuzzleProgress (퍼즐 진행·수집 개수 등) → 목표 UI 아래 알림 칸 (퀘스트 칸 위).
    ///   - GameEvents.HintChanged (HintTrigger: 조작 안내, "불꽃: …" 같은 혼잣말·외침) → 화면 아래 안내 띠.
    ///     대화창 너비에 맞추고, 대화창이 떠 있으면 대화창 바로 위로 올라간다.
    ///     앞에 이름이 붙은 말이면 이름을 강조색으로 칠하고 작은 초상화를 띄운다.
    /// 빈 문구면 그 칸을 숨긴다. 칸이 꺼져도 이벤트를 받도록 이 컴포넌트는 칸 밖(부모)에 둔다.
    /// </summary>
    public class HintPanelUI : MonoBehaviour
    {
        [Serializable]
        public struct SpeakerPortrait
        {
            public string name;
            public Sprite portrait;
        }

        [Header("알림 칸 (목표 아래)")]
        [SerializeField] private GameObject panel;
        [SerializeField] private CanvasGroup group;
        [SerializeField] private TMP_Text text;

        [Header("안내 띠 (화면 아래)")]
        [SerializeField] private RectTransform speechBar;
        [SerializeField] private CanvasGroup speechGroup;
        [SerializeField] private TMP_Text speechText;
        [SerializeField] private Image speechPortrait;
        [Tooltip("이름별 작은 초상화. 이름이 \"로엔 (멀리서)\"처럼 길어도 앞부분이 같으면 쓴다. 없으면 그림 칸을 숨긴다")]
        [SerializeField] private SpeakerPortrait[] portraits = new SpeakerPortrait[0];
        [Tooltip("대화창이 없을 때 띠 아래쪽 높이 (화면 아래 기준, 대화창 테두리 아래 끝과 같은 높이)")]
        [SerializeField] private float aloneY = 35f;
        [Tooltip("대화창이 떠 있을 때 띠 아래쪽 높이 (대화창 테두리 위 끝 + 간격)")]
        [SerializeField] private float aboveDialogueY = 404f;
        [SerializeField] private float moveSpeed = 12f;

        [SerializeField] private Color nameColor = new Color(1f, 0.72f, 0.4f);
        [SerializeField] private float fadeTime = 0.3f;
        [Tooltip("이름으로 볼 앞부분 최대 글자 수")]
        [SerializeField] private int maxNameLength = 12;

        private float panelShownAt = -1f, barShownAt = -1f;

        private void OnEnable()
        {
            GameEvents.PuzzleProgress += SetProgress;
            GameEvents.HintChanged += SetHint;
        }

        private void OnDisable()
        {
            GameEvents.PuzzleProgress -= SetProgress;
            GameEvents.HintChanged -= SetHint;
        }

        private void Start()
        {
            if (panelShownAt < 0f) SetProgress(null);
            if (barShownAt < 0f) SetHint(null);
            SnapBar();
        }

        public void SetProgress(string s)
        {
            bool show = !string.IsNullOrEmpty(s);
            Show(panel, show);
            if (!show) return;
            if (text != null) text.text = s;
            panelShownAt = Time.unscaledTime;
            if (group != null) group.alpha = 0f;
        }

        public void SetHint(string s)
        {
            bool show = !string.IsNullOrEmpty(s) && speechBar != null;
            Show(speechBar != null ? speechBar.gameObject : null, show);
            if (!show) return;

            int i = s.IndexOf(": ", StringComparison.Ordinal);
            bool named = i > 0 && i <= maxNameLength;
            Sprite p = null;
            if (named)
            {
                string name = s.Substring(0, i);
                p = FindPortrait(name);
                speechText.text = $"<color=#{ColorUtility.ToHtmlStringRGB(nameColor)}>{name}</color>{s.Substring(i)}";
            }
            else speechText.text = s;
            if (speechPortrait != null)
            {
                speechPortrait.sprite = p;
                speechPortrait.gameObject.SetActive(p != null);
            }
            barShownAt = Time.unscaledTime;
            if (speechGroup != null) speechGroup.alpha = 0f;
            SnapBar();
        }

        private Sprite FindPortrait(string name)
        {
            foreach (var p in portraits)
                if (!string.IsNullOrEmpty(p.name) && name.StartsWith(p.name, StringComparison.Ordinal)) return p.portrait;
            return null;
        }

        private static void Show(GameObject go, bool v)
        {
            if (go != null && go.activeSelf != v) go.SetActive(v);
        }

        private float TargetY
        {
            get
            {
                var box = DialogueBox.Instance;
                return box != null && box.IsPanelVisible ? aboveDialogueY : aloneY;
            }
        }

        private void SnapBar()
        {
            if (speechBar == null) return;
            var p = speechBar.anchoredPosition;
            speechBar.anchoredPosition = new Vector2(p.x, TargetY);
        }

        private void Update()
        {
            if (group != null && panelShownAt >= 0f)
                group.alpha = Mathf.Clamp01((Time.unscaledTime - panelShownAt) / Mathf.Max(0.01f, fadeTime));
            if (speechBar == null || !speechBar.gameObject.activeSelf) return;
            if (speechGroup != null && barShownAt >= 0f)
                speechGroup.alpha = Mathf.Clamp01((Time.unscaledTime - barShownAt) / Mathf.Max(0.01f, fadeTime));
            var pos = speechBar.anchoredPosition;
            float y = Mathf.Lerp(pos.y, TargetY, 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime));
            speechBar.anchoredPosition = new Vector2(pos.x, y);
        }
    }
}
