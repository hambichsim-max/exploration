using System.Collections.Generic;
using System.Text;
using BelowTheFlame.Core;
using BelowTheFlame.Quest;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.UI
{
    /// <summary>
    /// 목표 UI 아래 퀘스트 목록 (T93). 진행 중인 퀘스트마다 칸 하나:
    ///   제목 / · 목표 문구 (필요 개수가 2 이상이면 "1 / 2"), 끝난 목표는 흐리게 줄을 긋는다.
    /// 끝난 퀘스트는 "완료"로 잠깐 보였다가 사라진다. 보일 퀘스트가 없으면 목록 전체가 사라진다.
    /// 상태는 QuestManager에서 읽기만 한다 (GameEvents.QuestsChanged마다 다시 그림).
    /// </summary>
    public class QuestListUI : MonoBehaviour
    {
        [Tooltip("칸들이 들어갈 곳 (VerticalLayoutGroup). 비우면 자기 자신")]
        [SerializeField] private RectTransform container;
        [SerializeField] private TMP_FontAsset font;
        [SerializeField] private Color background = new Color(0.12f, 0.08f, 0.06f, 0.72f);
        [Tooltip("칸 틀 (9-slice 스프라이트). 비우면 background 색 사각형")]
        [SerializeField] private Sprite frame;
        [Tooltip("틀 테두리 두께 배율의 역수 (2x로 그린 틀이면 2)")]
        [SerializeField] private float framePixelsPerUnit = 2f;
        [Tooltip("틀 안쪽 여백 (왼쪽, 오른쪽, 위, 아래). 왼쪽은 구리 띠를 피한다")]
        [SerializeField] private Vector4 framePadding = new Vector4(44f, 26f, 16f, 18f);
        [SerializeField] private Color titleColor = new Color(1f, 0.72f, 0.4f);
        [SerializeField] private Color textColor = new Color(1f, 0.93f, 0.82f);
        [SerializeField] private Color doneColor = new Color(0.62f, 0.57f, 0.5f);
        [SerializeField] private float titleSize = 24f;
        [SerializeField] private float lineSize = 22f;
        [Tooltip("완료된 퀘스트가 목록에 남아 있는 시간 (초)")]
        [SerializeField] private float completedLinger = 2.5f;
        [SerializeField] private float fadeTime = 0.35f;

        private class Entry
        {
            public GameObject go;
            public CanvasGroup group;
            public TMP_Text text;
            public float shownAt;
            public float lingerLeft = -1f;   // 완료 후 남은 표시 시간. 대화·일시정지 중엔 줄지 않는다
        }

        private readonly Dictionary<string, Entry> entries = new Dictionary<string, Entry>();
        private readonly HashSet<string> retired = new HashSet<string>();   // 완료 표시까지 끝나 내려간 퀘스트
        private readonly List<string> scratch = new List<string>();

        private RectTransform Container => container != null ? container : (RectTransform)transform;

        private void OnEnable()
        {
            GameEvents.QuestsChanged += Refresh;
            Refresh();
        }

        private void OnDisable() => GameEvents.QuestsChanged -= Refresh;

        public int VisibleCount => entries.Count;

        public void Refresh()
        {
            var qm = QuestManager.Instance;
            if (qm == null) return;
            foreach (var s in qm.All)
            {
                string id = s.Data.Id;
                entries.TryGetValue(id, out var e);
                if (s.Status == QuestStatus.NotStarted || retired.Contains(id)) continue;
                if (e == null) entries[id] = e = Create(id);
                if (s.Status == QuestStatus.Completed && e.lingerLeft < 0f) e.lingerLeft = completedLinger;
                e.text.text = Describe(s);
            }
            SetVisible(entries.Count > 0);
        }

        // 자기 자신은 끄지 않는다 (꺼지면 이벤트를 못 받는다)
        private void SetVisible(bool v)
        {
            if (Container != transform) Container.gameObject.SetActive(v);
        }

        private string Describe(QuestState s)
        {
            var q = s.Data;
            var sb = new StringBuilder();
            bool done = s.Status == QuestStatus.Completed;
            sb.Append($"<size={titleSize}><color=#{Hex(titleColor)}>{q.title}</color>");
            if (done) sb.Append($"  <color=#{Hex(doneColor)}>완료</color>");
            sb.Append("</size>");
            int current = s.CurrentIndex;
            for (int i = 0; i < q.objectives.Length; i++)
            {
                if (q.sequential && i > current) break;
                var o = q.objectives[i];
                bool od = s.IsObjectiveDone(i);
                string count = o.required > 1 ? $"  {s.Progress[i]} / {o.required}" : "";
                sb.Append($"\n<size={lineSize}>");
                if (od) sb.Append($"<color=#{Hex(doneColor)}><s>· {o.text}{count}</s></color>");
                else sb.Append($"<color=#{Hex(textColor)}>· {o.text}{count}</color>");
                sb.Append("</size>");
            }
            return sb.ToString();
        }

        private Entry Create(string id)
        {
            var go = new GameObject("Quest_" + id, typeof(RectTransform), typeof(Image), typeof(CanvasGroup), typeof(VerticalLayoutGroup));
            go.transform.SetParent(Container, false);
            var img = go.GetComponent<Image>();
            img.raycastTarget = false;
            var lg = go.GetComponent<VerticalLayoutGroup>();
            if (frame != null)
            {
                img.sprite = frame;
                img.type = Image.Type.Sliced;
                img.pixelsPerUnitMultiplier = framePixelsPerUnit;
                img.color = Color.white;
                lg.padding = new RectOffset((int)framePadding.x, (int)framePadding.y, (int)framePadding.z, (int)framePadding.w);
            }
            else
            {
                img.color = background;
                lg.padding = new RectOffset(22, 22, 10, 12);
            }
            lg.childControlWidth = lg.childControlHeight = true;
            lg.childForceExpandWidth = true;
            lg.childForceExpandHeight = false;

            var tgo = new GameObject("Text", typeof(RectTransform), typeof(TextMeshProUGUI));
            tgo.transform.SetParent(go.transform, false);
            var t = tgo.GetComponent<TextMeshProUGUI>();
            if (font != null) t.font = font;
            t.fontSize = lineSize;
            t.lineSpacing = 6f;
            t.alignment = TextAlignmentOptions.TopLeft;
            t.textWrappingMode = TextWrappingModes.Normal;
            t.raycastTarget = false;

            var g = go.GetComponent<CanvasGroup>();
            g.alpha = 0f;
            g.blocksRaycasts = false;
            return new Entry { go = go, group = g, text = t, shownAt = Time.unscaledTime };
        }

        private void Update()
        {
            if (entries.Count == 0) return;
            float now = Time.unscaledTime;
            var gm = GameManager.Instance;
            bool playing = gm == null || gm.State == GameState.Playing;
            scratch.Clear();
            foreach (var kv in entries)
            {
                var e = kv.Value;
                float a = Mathf.Clamp01((now - e.shownAt) / Mathf.Max(0.01f, fadeTime));
                if (e.lingerLeft >= 0f)
                {
                    if (playing) e.lingerLeft = Mathf.Max(0f, e.lingerLeft - Time.unscaledDeltaTime);
                    a = Mathf.Min(a, Mathf.Clamp01(e.lingerLeft / Mathf.Max(0.01f, fadeTime)));
                    if (e.lingerLeft <= 0f) scratch.Add(kv.Key);
                }
                e.group.alpha = a;
            }
            foreach (var id in scratch)
            {
                Destroy(entries[id].go);
                entries.Remove(id);
                retired.Add(id);
            }
            if (scratch.Count > 0) SetVisible(entries.Count > 0);
        }

        private static string Hex(Color c) => ColorUtility.ToHtmlStringRGB(c);
    }
}
