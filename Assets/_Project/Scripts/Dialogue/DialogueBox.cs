using System;
using System.Collections;
using System.Collections.Generic;
using BelowTheFlame.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace BelowTheFlame.Dialogue
{
    /// <summary>
    /// NPC 대화창 (UI_NpcDialogue). 왼쪽 초상화 + 이름표, 오른쪽 대사.
    /// 재생 중에는 GameState.Dialogue라 게임플레이 틱(이동·연료 소모·몬스터)이 멈춘다.
    /// Space · E · 클릭: 글자가 다 나오기 전이면 한 번에 다 보여주고, 다 나왔으면 다음 줄.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        public static DialogueBox Instance { get; private set; }

        [SerializeField] private CanvasGroup root;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private GameObject nextHint;
        [Tooltip("초당 글자 수. 0이면 한 번에 보여준다")]
        [SerializeField] private float charsPerSecond = 30f;
        [SerializeField] private float fadeTime = 0.15f;

        public bool IsPlaying { get; private set; }

        /// <summary>테스트에서 입력 대신 호출한다.</summary>
        public void Advance() => advanceRequested = true;

        private bool advanceRequested;
        private readonly Queue<(DialogueData data, Action done)> pending = new Queue<(DialogueData, Action)>();

        private void Awake()
        {
            Instance = this;
            if (root != null) { root.alpha = 0f; root.gameObject.SetActive(false); }
        }

        private void OnDestroy()
        {
            if (Instance == this) Instance = null;
        }

        public void Play(DialogueData data, Action onFinished = null)
        {
            if (data == null || data.lines == null || data.lines.Length == 0) { onFinished?.Invoke(); return; }
            if (IsPlaying) { pending.Enqueue((data, onFinished)); return; }
            StartCoroutine(PlayRoutine(data, onFinished));
        }

        private IEnumerator PlayRoutine(DialogueData data, Action onFinished)
        {
            IsPlaying = true;
            var gm = GameManager.Instance;
            gm?.SetState(GameState.Dialogue);

            if (root != null) root.gameObject.SetActive(true);
            yield return Fade(0f, 1f);

            foreach (var line in data.lines)
            {
                ShowLine(line);
                // 트리거를 연 E·Space가 같은 프레임에 첫 줄을 넘기지 않게 한 프레임 쉰다
                yield return null;
                advanceRequested = false;

                int total = line.text != null ? line.text.Length : 0;
                if (bodyText != null) bodyText.maxVisibleCharacters = charsPerSecond > 0f ? 0 : total;
                float shown = charsPerSecond > 0f ? 0f : total;
                SetHint(shown >= total);

                while (true)
                {
                    bool press = advanceRequested || PressedThisFrame();
                    advanceRequested = false;
                    if (shown < total)
                    {
                        shown = press ? total : shown + charsPerSecond * Time.unscaledDeltaTime;
                        if (bodyText != null) bodyText.maxVisibleCharacters = Mathf.FloorToInt(shown);
                        if (shown >= total) SetHint(true);
                    }
                    else if (press) break;
                    yield return null;
                }
            }

            yield return Fade(1f, 0f);
            if (root != null) root.gameObject.SetActive(false);

            // 다음 대화가 줄 서 있으면 상태를 Playing으로 돌리지 않고 이어서 재생
            if (pending.Count > 0)
            {
                IsPlaying = false;
                onFinished?.Invoke();
                var next = pending.Dequeue();
                StartCoroutine(PlayRoutine(next.data, next.done));
                yield break;
            }

            if (gm != null && gm.State == GameState.Dialogue) gm.SetState(GameState.Playing);
            IsPlaying = false;
            onFinished?.Invoke();
        }

        private void ShowLine(DialogueLine line)
        {
            if (speakerText != null) speakerText.text = line.speaker;
            if (bodyText != null) bodyText.text = line.text;
            if (portrait != null)
            {
                portrait.sprite = line.portrait;
                portrait.enabled = line.portrait != null;
            }
        }

        private void SetHint(bool on)
        {
            if (nextHint != null) nextHint.SetActive(on);
        }

        private static bool PressedThisFrame()
        {
            var kb = Keyboard.current;
            if (kb != null && (kb.spaceKey.wasPressedThisFrame || kb.eKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame)) return true;
            var m = Mouse.current;
            return m != null && m.leftButton.wasPressedThisFrame;
        }

        private IEnumerator Fade(float from, float to)
        {
            if (root == null) yield break;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                root.alpha = Mathf.Lerp(from, to, t / fadeTime);
                yield return null;
            }
            root.alpha = to;
        }
    }
}
