using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace BelowTheFlame.Story.Mural
{
    /// <summary>
    /// 벽화 기억 연출 전체 흐름. 벽화는 페이지로 묶인다 (기본 1·2 / 3·4 / 5).
    /// 1) 불(커서)로 지금 벽화를 비추면 선이 서서히 빛난다. 많이 비출수록 인물이 강조된다.
    /// 2) 다 밝히면 그 벽화 아래에 불꽃 정령이 내레이션 말풍선을 띄운다.
    /// 3) 다음 벽화가 흐릿하게 나타나 숨쉰다(다음 페이지면 화면 오른쪽에 살짝 걸친다).
    ///    포인터를 그 위로 가져가야 넘어간다.
    /// 4) 마지막 벽화까지 밝히면 다섯 장이 한 줄로 모이고 벽 전체가 따뜻하게 빛난다.
    /// </summary>
    public class MuralSequence : MonoBehaviour
    {
        [Header("벽화 (순서대로)")]
        public MuralPanel[] panels;
        [Tooltip("페이지마다 몇 장씩 보여 줄지. 합이 벽화 수와 같아야 한다.")]
        public int[] pageSizes = { 2, 2, 1 };
        [Tooltip("벽화들을 담은 띠. 이걸 옮겨 다음 페이지로 넘어간다.")]
        public RectTransform strip;
        [Tooltip("한 페이지에 두 장일 때 두 벽화 중심의 x 간격")]
        public float pairSpacing = 900f;
        [Tooltip("페이지 사이 거리")]
        public float pageWidth = 1920f;
        [Tooltip("벽화 중심 높이")]
        public float muralY = 50f;
        [Tooltip("다음 페이지 벽화가 화면 오른쪽에 걸쳐 보이는 폭")]
        public float peekWidth = 300f;
        public float slideDuration = 1.3f;

        [Header("커서")]
        public FlameCursor flameCursor;

        [Header("내레이션 말풍선")]
        public RectTransform bubbleRoot;
        public CanvasGroup bubbleGroup;
        public TMP_Text bubbleText;
        public RectTransform spirit;
        [Tooltip("말풍선 위치: 방금 밝힌 벽화 중심 x + 이 값")]
        public Vector2 bubbleOffset = new Vector2(60f, 0f);
        [Tooltip("말풍선 높이 (화면 기준)")]
        public float bubbleY = -350f;
        [Tooltip("말풍선이 뜬 뒤 다음 벽화가 나타나기까지")]
        public float teaserDelay = 0.6f;

        [Header("안내 문구")]
        public CanvasGroup hintGroup;
        [Tooltip("비워 두면 hintGroup 오브젝트의 TMP를 쓴다")]
        public TMP_Text hintText;
        [Tooltip("다음 벽화가 나타나 기다리는 동안 보여 줄 문구")]
        [TextArea(1, 3)] public string nextHint = "빛나는 다음 벽화로 불빛을 옮겨 보세요";

        private bool startHintShowing;
        private Coroutine hintRoutine;

        [Header("피날레")]
        public Image background;
        public Color backgroundStart = new Color(0.62f, 0.6f, 0.58f);
        public Color backgroundEnd = new Color(1f, 0.8f, 0.6f);
        public Image warmOverlay;
        public RectTransform emberLayer;
        public Sprite emberSprite;
        [TextArea(2, 4)] public string finaleText = "잊고 있던 기억이\n불빛 속에서 되살아납니다";
        public Vector2 finaleBubblePos = new Vector2(60f, -350f);
        [Tooltip("피날레에서 다섯 장을 한 줄로 놓을 때 벽화 사이 틈")]
        public float finaleGap = 110f;
        public float finaleDelay = 3.2f;

        [Header("끝난 뒤")]
        [Tooltip("Build Settings에 등록된 다음 씬 이름. 비워 두면 이 씬에 머문다")]
        public string nextSceneName = "Stage1";
        [Tooltip("피날레 문구가 뜬 뒤 다음 씬으로 넘어가기까지")]
        public float nextSceneDelay = 6f;

        public int CurrentIndex { get; private set; }
        public bool Finished { get; private set; }

        private int[] pageOf;
        private Vector2[] homePos;
        private bool waitingForNext;
        private float nextReadyTime;
        private Coroutine bubbleRoutine, slideRoutine;

        private void Start()
        {
            if (background != null) background.color = backgroundStart;
            if (warmOverlay != null) SetAlpha(warmOverlay, 0f);
            if (bubbleGroup != null) bubbleGroup.alpha = 0f;
            if (hintGroup != null) hintGroup.alpha = 0f;

            Layout();
            for (int i = 0; i < panels.Length; i++)
            {
                panels[i].Revealed += OnPanelRevealed;
                panels[i].SetState(i == 0 ? MuralPanel.State.Active : MuralPanel.State.Hidden, true);
            }
            CurrentIndex = 0;
            strip.anchoredPosition = new Vector2(PageX(0), 0f);
            if (hintGroup != null)
            {
                if (hintText == null) hintText = hintGroup.GetComponentInChildren<TMP_Text>();
                startHintShowing = true;
                hintRoutine = StartCoroutine(Fade(hintGroup, 0f, 1f, 0.8f, 0.3f));
            }
        }

        /// <summary>페이지 구성대로 벽화를 띠 위에 배치한다.</summary>
        private void Layout()
        {
            pageOf = new int[panels.Length];
            homePos = new Vector2[panels.Length];
            int idx = 0;
            for (int p = 0; p < pageSizes.Length && idx < panels.Length; p++)
            {
                int n = Mathf.Max(1, pageSizes[p]);
                for (int k = 0; k < n && idx < panels.Length; k++, idx++)
                {
                    float x = p * pageWidth + (k - (n - 1) * 0.5f) * pairSpacing;
                    pageOf[idx] = p;
                    homePos[idx] = new Vector2(x, muralY);
                    panels[idx].Rect.anchoredPosition = homePos[idx];
                }
            }
            for (; idx < panels.Length; idx++)
            {
                pageOf[idx] = pageSizes.Length;
                homePos[idx] = new Vector2(pageSizes.Length * pageWidth, muralY);
                panels[idx].Rect.anchoredPosition = homePos[idx];
            }
        }

        private float PageX(int page) { return -page * pageWidth; }

        private void Update()
        {
            if (flameCursor == null || panels == null) return;
            Vector2 pos = flameCursor.ScreenPosition;
            for (int i = 0; i < panels.Length; i++)
                panels[i].TickLight(pos, null, i == CurrentIndex && slideRoutine == null);

            // 처음 안내는 첫 벽화를 조금 밝히면 사라진다
            if (startHintShowing && panels[0].Progress > 0.15f)
            {
                startHintShowing = false;
                SetHint(null, false);
            }

            if (waitingForNext && Time.time >= nextReadyTime)
            {
                var next = panels[CurrentIndex + 1];
                if (next.CurrentState == MuralPanel.State.Teaser && next.Contains(flameCursor.RawPointer(), null))
                    GoToNext();
            }

            if (spirit != null && !float.IsNaN(spiritBaseY))
                spirit.anchoredPosition = new Vector2(spirit.anchoredPosition.x, spiritBaseY + Mathf.Sin(Time.time * 2.2f) * 6f);
        }

        private float spiritBaseY = float.NaN;

        private void Awake()
        {
            if (spirit != null) spiritBaseY = spirit.anchoredPosition.y;
        }

        private void OnPanelRevealed(MuralPanel p)
        {
            int i = System.Array.IndexOf(panels, p);
            if (i != CurrentIndex) return;
            // 말풍선은 방금 밝힌 벽화 아래, 화면 기준 위치
            float screenX = homePos[i].x + PageX(pageOf[i]);
            ShowBubble(p.narration, new Vector2(screenX + bubbleOffset.x, bubbleY + bubbleOffset.y));
            if (i < panels.Length - 1) StartCoroutine(ShowTeaserLater(i + 1));
            else StartCoroutine(Finale());
        }

        private IEnumerator ShowTeaserLater(int next)
        {
            yield return new WaitForSeconds(teaserDelay);
            panels[next].SetState(MuralPanel.State.Teaser);
            if (pageOf[next] != pageOf[CurrentIndex])
            {
                // 다음 페이지 첫 벽화가 오른쪽 가장자리에 걸치도록 띠를 조금 민다
                var canvasRect = (RectTransform)strip.parent;
                float half = canvasRect.rect.width * 0.5f;
                float nextLeft = homePos[next].x - panels[next].Rect.rect.width * 0.5f;
                float x = (half - peekWidth) - nextLeft;
                if (slideRoutine != null) StopCoroutine(slideRoutine);
                slideRoutine = StartCoroutine(SlideTo(Mathf.Min(x, strip.anchoredPosition.x), 1f, 1.1f));
                MoveBubbleBy(x - strip.anchoredPosition.x, 1.1f);
            }
            waitingForNext = true;
            nextReadyTime = Time.time + 0.3f;
            SetHint(nextHint, true);
        }

        private void GoToNext()
        {
            waitingForNext = false;
            HideBubble();
            SetHint(null, false);
            int prevPage = pageOf[CurrentIndex];
            CurrentIndex++;
            panels[CurrentIndex].SetState(MuralPanel.State.Active);
            if (pageOf[CurrentIndex] != prevPage)
            {
                // 이전 페이지 벽화는 페이지가 넘어가며 화면 밖으로 나간다
                if (slideRoutine != null) StopCoroutine(slideRoutine);
                slideRoutine = StartCoroutine(SlideTo(PageX(pageOf[CurrentIndex]), 1f, slideDuration));
            }
        }

        private IEnumerator SlideTo(float x, float scale, float duration)
        {
            Vector2 a = strip.anchoredPosition; float s0 = strip.localScale.x;
            for (float t = 0; t < 1f; t += Time.deltaTime / duration)
            {
                float k = Smooth(t);
                strip.anchoredPosition = Vector2.Lerp(a, new Vector2(x, 0f), k);
                strip.localScale = Vector3.one * Mathf.Lerp(s0, scale, k);
                yield return null;
            }
            strip.anchoredPosition = new Vector2(x, 0f);
            strip.localScale = Vector3.one * scale;
            slideRoutine = null;
        }

        // ── 말풍선 ─────────────────────────────────────────

        private void ShowBubble(string text, Vector2 pos)
        {
            if (bubbleRoot == null) return;
            if (bubbleRoutine != null) StopCoroutine(bubbleRoutine);
            bubbleText.text = text;
            bubbleRoot.anchoredPosition = pos;
            bubbleRoutine = StartCoroutine(PopBubble());
        }

        private IEnumerator PopBubble()
        {
            float baseScale = bubbleBaseScale;
            for (float t = 0; t < 1f; t += Time.deltaTime / 0.45f)
            {
                bubbleGroup.alpha = Smooth(t);
                bubbleRoot.localScale = Vector3.one * baseScale * Mathf.LerpUnclamped(0.85f, 1f, BackOut(t));
                yield return null;
            }
            bubbleGroup.alpha = 1f; bubbleRoot.localScale = Vector3.one * baseScale;
            bubbleRoutine = null;
        }

        private float bubbleBaseScale
        {
            get { if (_bubbleScale <= 0f) _bubbleScale = bubbleRoot.localScale.x > 0 ? bubbleRoot.localScale.x : 1f; return _bubbleScale; }
        }
        private float _bubbleScale = -1f;

        private void MoveBubbleBy(float dx, float dur)
        {
            if (bubbleRoot == null) return;
            StartCoroutine(MoveRoutine(bubbleRoot, bubbleRoot.anchoredPosition + new Vector2(dx, 0f), dur));
        }

        private IEnumerator MoveRoutine(RectTransform rt, Vector2 to, float dur)
        {
            Vector2 a = rt.anchoredPosition;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                rt.anchoredPosition = Vector2.Lerp(a, to, Smooth(t));
                yield return null;
            }
            rt.anchoredPosition = to;
        }

        private void HideBubble()
        {
            if (bubbleGroup == null) return;
            if (bubbleRoutine != null) StopCoroutine(bubbleRoutine);
            bubbleRoutine = StartCoroutine(Fade(bubbleGroup, bubbleGroup.alpha, 0f, 0.35f, 0f));
        }

        // ── 안내 문구 ───────────────────────────────────────

        /// <summary>안내 문구를 바꿔 띄우거나(show) 감춘다. text가 null이면 문구는 그대로 둔다.</summary>
        private void SetHint(string text, bool show)
        {
            if (hintGroup == null) return;
            if (hintRoutine != null) StopCoroutine(hintRoutine);
            if (show)
            {
                startHintShowing = false;
                if (text != null && hintText != null) hintText.text = text;
                hintRoutine = StartCoroutine(Fade(hintGroup, hintGroup.alpha, 1f, 0.5f, 0.6f));
            }
            else hintRoutine = StartCoroutine(Fade(hintGroup, hintGroup.alpha, 0f, 0.4f, 0f));
        }

        // ── 피날레 ─────────────────────────────────────────

        private IEnumerator Finale()
        {
            float bs = bubbleBaseScale;
            yield return new WaitForSeconds(finaleDelay);
            HideBubble();
            if (slideRoutine != null) { StopCoroutine(slideRoutine); slideRoutine = null; }

            // 다섯 장이 한 줄로 모이며 벽 전체가 보이도록 물러난다
            var canvasRect = (RectTransform)strip.parent;
            int n = panels.Length;
            var from = new Vector2[n]; var to = new Vector2[n];
            // 벽화마다 폭이 달라서(5번은 넓다) 실제 폭 + 간격으로 한 줄을 만든다
            float total = 0f;
            for (int i = 0; i < n; i++) total += panels[i].Rect.rect.width + (i > 0 ? finaleGap : 0f);
            float cursor = -total * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float w = panels[i].Rect.rect.width;
                from[i] = panels[i].Rect.anchoredPosition;
                to[i] = new Vector2(cursor + w * 0.5f, muralY);
                cursor += w + finaleGap;
            }
            float scale = Mathf.Min(1f, (canvasRect.rect.width - 120f) / total);
            Vector2 s0 = strip.anchoredPosition; float sc0 = strip.localScale.x;
            foreach (var p in panels) if (p.CurrentState != MuralPanel.State.Revealed) p.SetState(MuralPanel.State.Revealed, true);

            StartCoroutine(Embers());
            for (float t = 0; t < 1f; t += Time.deltaTime / 3.2f)
            {
                float k = Smooth(t);
                // 띠는 화면 기준 원점으로, 벽화는 한 줄 자리로
                strip.anchoredPosition = Vector2.Lerp(s0, Vector2.zero, k);
                strip.localScale = Vector3.one * Mathf.Lerp(sc0, scale, k);
                for (int i = 0; i < n; i++)
                {
                    // 띠가 옮겨지는 동안 화면에 보이던 자리에서 한 줄 자리로 자연스럽게
                    Vector2 screenFrom = s0 + from[i] * sc0;
                    Vector2 screenTo = to[i] * scale;
                    Vector2 screen = Vector2.Lerp(screenFrom, screenTo, k);
                    float curScale = strip.localScale.x;
                    panels[i].Rect.anchoredPosition = (screen - strip.anchoredPosition) / curScale;
                    panels[i].SetAfterglow(k);
                }
                if (background != null) background.color = Color.Lerp(backgroundStart, backgroundEnd, k);
                if (warmOverlay != null) SetAlpha(warmOverlay, k * 0.4f);
                yield return null;
            }
            foreach (var p in panels) p.SetAfterglow(1f);

            bubbleRoot.localScale = Vector3.one * bs;
            ShowBubble(finaleText, finaleBubblePos);
            Finished = true;

            float until = Time.time + nextSceneDelay;
            while (string.IsNullOrEmpty(nextSceneName) || Time.time < until)
            {
                if (warmOverlay != null) SetAlpha(warmOverlay, 0.36f + Mathf.Sin(Time.time * 1.3f) * 0.05f);
                yield return null;
            }
            if (Application.CanStreamedLevelBeLoaded(nextSceneName))
            {
                yield return StartCoroutine(FadeToBlack(1.2f));
                SceneManager.LoadScene(nextSceneName);
            }
            else Debug.LogError("MuralSequence: '" + nextSceneName + "' 씬이 Build Settings에 없습니다", this);
        }

        private IEnumerator FadeToBlack(float dur)
        {
            var go = new GameObject("FadeOut", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(transform, false);
            go.transform.SetAsLastSibling();
            var rt = (RectTransform)go.transform;
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero;
            var img = go.GetComponent<Image>(); img.raycastTarget = false;
            for (float t = 0; t < 1f; t += Time.deltaTime / dur) { img.color = new Color(0, 0, 0, Smooth(t)); yield return null; }
            img.color = Color.black;
        }

        private IEnumerator Embers()
        {
            if (emberLayer == null || emberSprite == null) yield break;
            var rect = emberLayer.rect;
            while (true)
            {
                var go = new GameObject("Ember", typeof(RectTransform), typeof(Image));
                go.transform.SetParent(emberLayer, false);
                var img = go.GetComponent<Image>();
                img.sprite = emberSprite; img.raycastTarget = false;
                if (warmOverlay != null) img.material = warmOverlay.material;
                var rt = (RectTransform)go.transform;
                float size = Random.Range(8f, 26f);
                rt.sizeDelta = new Vector2(size, size);
                rt.anchoredPosition = new Vector2(Random.Range(rect.xMin, rect.xMax), rect.yMin - 20f);
                StartCoroutine(Ember(rt, img));
                yield return new WaitForSeconds(Random.Range(0.04f, 0.12f));
            }
        }

        private IEnumerator Ember(RectTransform rt, Image img)
        {
            float life = Random.Range(3.5f, 6.5f);
            float speed = Random.Range(90f, 200f);
            float sway = Random.Range(10f, 40f), phase = Random.Range(0f, 6.28f);
            Vector2 p0 = rt.anchoredPosition;
            Color c = new Color(1f, Random.Range(0.55f, 0.8f), 0.3f, 0f);
            for (float t = 0; t < life; t += Time.deltaTime)
            {
                float k = t / life;
                rt.anchoredPosition = p0 + new Vector2(Mathf.Sin(t * 1.7f + phase) * sway, t * speed);
                c.a = Mathf.Sin(k * Mathf.PI) * 0.9f;
                img.color = c;
                yield return null;
            }
            Destroy(rt.gameObject);
        }

        // ── 유틸 ───────────────────────────────────────────

        private static IEnumerator Fade(CanvasGroup g, float a, float b, float dur, float delay)
        {
            if (delay > 0) yield return new WaitForSeconds(delay);
            for (float t = 0; t < 1f; t += Time.deltaTime / dur)
            {
                g.alpha = Mathf.Lerp(a, b, Smooth(t));
                yield return null;
            }
            g.alpha = b;
        }

        private static void SetAlpha(Graphic g, float a) { var c = g.color; c.a = a; g.color = c; }
        private static float Smooth(float t) { t = Mathf.Clamp01(t); return t * t * (3 - 2 * t); }
        private static float BackOut(float t)
        {
            t = Mathf.Clamp01(t) - 1f;
            const float s = 1.70158f;
            return t * t * ((s + 1f) * t + s) + 1f;
        }
    }
}
