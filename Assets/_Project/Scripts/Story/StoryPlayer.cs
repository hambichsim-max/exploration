using System;
using System.Collections;
using BelowTheFlame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BelowTheFlame.Story
{
    /// <summary>
    /// 2D 스토리 컷 재생기 (프로토타입).
    /// 그림 한 장 + 자막, 팬/줌 모션, 페이드. 클릭·Space로 다음 컷, Esc로 전체 건너뛰기.
    /// 재생 중에는 GameState.Cutscene이라 게임플레이 틱이 멈춘다.
    ///
    /// UI 구성: 전체 화면 Canvas(정렬 순서 높게) > Root(CanvasGroup)
    ///   > Background(검정 Image) > Frame(RectMask2D) > PanelImage(Image, 화면보다 약간 크게)
    ///   > FlameOverlay(선택, 주황 Image) > Caption(TMP) > Hint(TMP, "클릭하여 계속 · Esc 건너뛰기")
    /// </summary>
    public class StoryPlayer : MonoBehaviour
    {
        public static StoryPlayer Instance { get; private set; }

        [SerializeField] private CanvasGroup root;
        [SerializeField] private RectTransform panelRect;
        [SerializeField] private Image panelImage;
        [SerializeField] private TMP_Text caption;
        [SerializeField] private Image flameOverlay;
        [SerializeField] private float zoomAmount = 0.12f;   // 줌 모션 크기
        [SerializeField] private float panAmount = 80f;      // 팬 모션 거리(px)

        public bool IsPlaying { get; private set; }

        /// <summary>자동 테스트에서 켠다: 타이틀과 컷을 건너뛰고 바로 다음 동작으로 넘어간다.</summary>
        public static bool DisabledForTests;

        private GameState stateBefore;

        // 재생 중에 들어온 요청은 버리지 않고 차례로 재생한다
        // (버리면 StoryTrigger가 '이미 봄'으로 기록해 다시는 볼 수 없게 된다)
        private readonly System.Collections.Generic.Queue<(StorySequence seq, Action done, bool restore)> pending =
            new System.Collections.Generic.Queue<(StorySequence, Action, bool)>();

        // 에디터에서 잡아 둔 그림 위치·크기·불빛 투명도. 모션은 이 값을 기준으로 더한다 (코드가 레이아웃을 덮어쓰지 않게)
        private Vector2 basePos;
        private Vector3 baseScale = Vector3.one;
        private float baseOverlayAlpha = 0.14f;

        private void Awake()
        {
            Instance = this;
            if (panelRect != null) { basePos = panelRect.anchoredPosition; baseScale = panelRect.localScale; }
            if (flameOverlay != null) baseOverlayAlpha = flameOverlay.color.a;
            if (root != null) { root.alpha = 0f; root.gameObject.SetActive(false); }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        /// <summary>시퀀스를 재생하고 끝나면 onFinished를 부른다. 재생 전 게임 상태로 돌아간다.</summary>
        public void Play(StorySequence seq, Action onFinished = null, bool restorePreviousState = true)
        {
            if (seq == null || DisabledForTests) { onFinished?.Invoke(); return; }
            if (IsPlaying) { pending.Enqueue((seq, onFinished, restorePreviousState)); return; }
            StartCoroutine(PlayRoutine(seq, onFinished, restorePreviousState));
        }

        private IEnumerator PlayRoutine(StorySequence seq, Action onFinished, bool restore)
        {
            IsPlaying = true;
            var gm = GameManager.Instance;
            stateBefore = gm != null ? gm.State : GameState.Playing;
            gm?.SetState(GameState.Cutscene);

            root.gameObject.SetActive(true);
            yield return Fade(0f, 1f, seq.fadeTime);

            bool skipped = false;
            foreach (var panel in seq.panels)
            {
                if (panel == null) continue;
                ShowPanel(panel);

                float t = 0f;
                // 한 프레임 넘겨서 이전 클릭이 바로 넘기지 않게
                yield return null;
                while (true)
                {
                    t += Time.unscaledDeltaTime;
                    ApplyMotion(panel, Mathf.Clamp01(t / Mathf.Max(0.01f, panel.motionTime)));
                    Flicker(panel);

                    if (EscPressed()) { skipped = true; break; }
                    if (NextPressed()) break;
                    yield return null;
                }
                if (skipped) break;
            }

            yield return Fade(1f, 0f, seq.fadeTime);
            root.gameObject.SetActive(false);
            IsPlaying = false;

            if (restore && gm != null) gm.SetState(stateBefore == GameState.Cutscene ? GameState.Playing : stateBefore);
            onFinished?.Invoke();

            // onFinished가 새 컷을 바로 재생하지 않았다면 기다리던 요청을 이어서 재생
            if (!IsPlaying && pending.Count > 0)
            {
                var next = pending.Dequeue();
                Play(next.seq, next.done, next.restore);
            }
        }

        private void ShowPanel(StoryPanel p)
        {
            panelImage.sprite = p.image;
            panelImage.enabled = p.image != null;
            caption.text = p.caption;
            panelRect.anchoredPosition = basePos;
            panelRect.localScale = baseScale;
            if (flameOverlay != null) flameOverlay.enabled = p.flameFlicker;
        }

        private void ApplyMotion(StoryPanel p, float k)
        {
            float e = Mathf.SmoothStep(0f, 1f, k);
            float panScale = 1f + zoomAmount; // 팬할 여유를 위해 살짝 크게 (에디터 기준 크기에 곱함)
            switch (p.motion)
            {
                case PanelMotion.ZoomIn: panelRect.localScale = baseScale * Mathf.Lerp(1f, 1f + zoomAmount, e); break;
                case PanelMotion.ZoomOut: panelRect.localScale = baseScale * Mathf.Lerp(1f + zoomAmount, 1f, e); break;
                case PanelMotion.PanLeft: Pan(panScale, new Vector2(panAmount, 0f), new Vector2(-panAmount, 0f), e); break;
                case PanelMotion.PanRight: Pan(panScale, new Vector2(-panAmount, 0f), new Vector2(panAmount, 0f), e); break;
                case PanelMotion.PanUp: Pan(panScale, new Vector2(0f, panAmount), new Vector2(0f, -panAmount), e); break;
                case PanelMotion.PanDown: Pan(panScale, new Vector2(0f, -panAmount), new Vector2(0f, panAmount), e); break;
            }
        }

        private void Pan(float scale, Vector2 from, Vector2 to, float e)
        {
            panelRect.localScale = baseScale * scale;
            panelRect.anchoredPosition = basePos + Vector2.Lerp(from, to, e);
        }

        private void Flicker(StoryPanel p)
        {
            if (flameOverlay == null || !p.flameFlicker) return;
            var c = flameOverlay.color;
            c.a = baseOverlayAlpha * (0.7f + 0.6f * Mathf.PerlinNoise(Time.unscaledTime * 3f, 0f));
            flameOverlay.color = c;
        }

        private IEnumerator Fade(float from, float to, float time)
        {
            float t = 0f;
            while (t < time)
            {
                t += Time.unscaledDeltaTime;
                root.alpha = Mathf.Lerp(from, to, t / time);
                yield return null;
            }
            root.alpha = to;
        }

        private static bool NextPressed()
        {
            var kb = Keyboard.current;
            var mouse = Mouse.current;
            return (mouse != null && mouse.leftButton.wasPressedThisFrame)
                   || (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame));
        }

        private static bool EscPressed()
        {
            var kb = Keyboard.current;
            return kb != null && kb.escapeKey.wasPressedThisFrame;
        }
    }
}
