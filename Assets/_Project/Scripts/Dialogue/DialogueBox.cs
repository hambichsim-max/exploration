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
    /// 초상화·사진이 한 줄도 없는 대화는 대화창 없이 화면 아래 안내 띠(HintPanelUI)에 "이름: 대사"로 한 줄씩 띄운다.
    /// 재생 중에는 GameState.Dialogue라 게임플레이 틱(이동·연료 소모·몬스터)이 멈춘다.
    /// 넘기기(advanceAction, 기본 Space · 좌클릭 · 게임패드 A): 글자가 다 나오기 전이면 한 번에 다 보여주고,
    /// 다 나왔으면 다음 줄. 키는 Inspector에서 바꾼다. 액션은 대화 중에만 켜고 이벤트로 받는다(폴링 없음).
    /// 대화 중에는 GameManager가 Playing이 아니라 점프·공격·상호작용 틱이 돌지 않는다.
    /// </summary>
    public class DialogueBox : MonoBehaviour
    {
        public static DialogueBox Instance { get; private set; }

        [SerializeField] private InputAction advanceAction = new InputAction("Advance", InputActionType.Button);

        [SerializeField] private CanvasGroup root;
        [SerializeField] private Image portrait;
        [SerializeField] private TMP_Text speakerText;
        [SerializeField] private TMP_Text bodyText;
        [SerializeField] private GameObject nextHint;
        [Tooltip("초당 글자 수. 0이면 한 번에 보여준다")]
        [SerializeField] private float charsPerSecond = 30f;
        [SerializeField] private float fadeTime = 0.15f;
        [Header("사진 (DialogueLine.image). 비워 두면 실행할 때 화면 위쪽에 액자를 만든다")]
        [SerializeField] private CanvasGroup photoGroup;
        [SerializeField] private Image photo;
        [SerializeField] private Vector2 photoMaxSize = new Vector2(820f, 470f);

        public bool IsPlaying { get; private set; }

        /// <summary>대화창(초상화 패널)이 화면에 떠 있는지. 초상화·사진이 없는 대화는 패널 없이 안내 띠로 띄운다.</summary>
        public bool IsPanelVisible { get; private set; }

        /// <summary>테스트에서 입력 대신 호출한다.</summary>
        public void Advance() => advanceRequested = true;

        private bool advanceRequested;
        private readonly Queue<(DialogueData data, Action done)> pending = new Queue<(DialogueData, Action)>();

        private void Reset() => AddDefaultBindings();

        private void Awake()
        {
            Instance = this;
            if (root != null) { root.alpha = 0f; root.gameObject.SetActive(false); }
            if (advanceAction.bindings.Count == 0) AddDefaultBindings();
            advanceAction.performed += OnAdvance;
            if (photoGroup == null || photo == null) BuildPhotoFrame();
            if (photoGroup != null) { photoGroup.alpha = 0f; photoGroup.gameObject.SetActive(false); }
        }

        // 대화창과 같은 캔버스에 액자(어두운 테두리 + 사진)를 만든다. 대화창 위쪽 가운데.
        private void BuildPhotoFrame()
        {
            var canvas = root != null ? root.GetComponentInParent<Canvas>() : GetComponentInParent<Canvas>();
            if (canvas == null) return;

            var frameGo = new GameObject("DialoguePhoto", typeof(RectTransform), typeof(CanvasGroup), typeof(Image));
            var frame = (RectTransform)frameGo.transform;
            frame.SetParent(canvas.transform, false);
            frame.anchorMin = frame.anchorMax = new Vector2(0.5f, 0.5f);
            frame.pivot = new Vector2(0.5f, 0.5f);
            frame.anchoredPosition = new Vector2(0f, 110f);
            var bg = frameGo.GetComponent<Image>();
            bg.color = new Color(0.16f, 0.11f, 0.08f, 0.96f);
            bg.raycastTarget = false;
            photoGroup = frameGo.GetComponent<CanvasGroup>();
            photoGroup.blocksRaycasts = false;

            var picGo = new GameObject("Photo", typeof(RectTransform), typeof(Image));
            var pic = (RectTransform)picGo.transform;
            pic.SetParent(frame, false);
            pic.anchorMin = Vector2.zero; pic.anchorMax = Vector2.one;
            pic.offsetMin = new Vector2(14f, 14f); pic.offsetMax = new Vector2(-14f, -14f);
            photo = picGo.GetComponent<Image>();
            photo.preserveAspect = true;
            photo.raycastTarget = false;
        }

        private void ShowPhoto(Sprite s)
        {
            if (photoGroup == null || photo == null) return;
            if (s == null) { photoGroup.gameObject.SetActive(false); return; }
            photo.sprite = s;
            // 사진 비율대로 액자 크기를 맞춘다 (최대 photoMaxSize, 테두리 14px)
            float aspect = s.rect.width / Mathf.Max(1f, s.rect.height);
            float w = photoMaxSize.x, h = w / aspect;
            if (h > photoMaxSize.y) { h = photoMaxSize.y; w = h * aspect; }
            ((RectTransform)photoGroup.transform).sizeDelta = new Vector2(w + 28f, h + 28f);
            photoGroup.gameObject.SetActive(true);
            photoGroup.transform.SetAsLastSibling();
            photoGroup.alpha = root != null ? root.alpha : 1f;
        }

        private void AddDefaultBindings()
        {
            advanceAction.AddBinding("<Keyboard>/space");
            advanceAction.AddBinding("<Mouse>/leftButton");
            advanceAction.AddBinding("<Gamepad>/buttonSouth");
        }

        private void OnAdvance(InputAction.CallbackContext _) => advanceRequested = true;

        private void OnDisable() => advanceAction.Disable();

        private void OnDestroy()
        {
            advanceAction.performed -= OnAdvance;
            advanceAction.Disable();
            if (Instance == this) Instance = null;
        }

        public void Play(DialogueData data, Action onFinished = null)
        {
            if (data == null || data.lines == null || data.lines.Length == 0) { onFinished?.Invoke(); return; }
            if (IsPlaying) { pending.Enqueue((data, onFinished)); return; }
            StartCoroutine(PlayRoutine(data, onFinished));
        }

        /// <summary>지금 보여 주는 대화 (없으면 null). 연출 스크립트가 특정 대화가 뜨는 순간을 알 때 쓴다.</summary>
        public DialogueData Current { get; private set; }

        private IEnumerator PlayRoutine(DialogueData data, Action onFinished)
        {
            IsPlaying = true;
            Current = data;
            var gm = GameManager.Instance;
            gm?.SetState(GameState.Dialogue);

            // 초상화·사진이 한 줄도 없는 대화 (석화에서 풀린 NPC 등)는 대화창 없이 화면 아래 안내 띠로 한 줄씩 띄운다
            if (!HasPictures(data))
            {
                advanceAction.Enable();
                foreach (var line in data.lines)
                {
                    GameEvents.RaiseHint(string.IsNullOrEmpty(line.speaker) ? line.text : $"{line.speaker}: {line.text}");
                    yield return null;
                    advanceRequested = false;
                    while (!advanceRequested) yield return null;
                    advanceRequested = false;
                }
                advanceAction.Disable();
                GameEvents.RaiseHint(null);
                yield return FinishRoutine(gm, onFinished);
                yield break;
            }

            IsPanelVisible = true;
            if (root != null) root.gameObject.SetActive(true);
            advanceAction.Enable();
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
                    bool press = advanceRequested;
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

            advanceAction.Disable();
            yield return Fade(1f, 0f);
            if (root != null) root.gameObject.SetActive(false);
            ShowPhoto(null);
            IsPanelVisible = false;
            yield return FinishRoutine(gm, onFinished);
        }

        private static bool HasPictures(DialogueData data)
        {
            foreach (var line in data.lines)
                if (line.portrait != null || line.image != null) return true;
            return false;
        }

        private IEnumerator FinishRoutine(GameManager gm, Action onFinished)
        {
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
            Current = null;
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
            ShowPhoto(line.image);
        }

        private void SetHint(bool on)
        {
            if (nextHint != null) nextHint.SetActive(on);
        }

        private IEnumerator Fade(float from, float to)
        {
            if (root == null) yield break;
            for (float t = 0f; t < fadeTime; t += Time.unscaledDeltaTime)
            {
                root.alpha = Mathf.Lerp(from, to, t / fadeTime);
                if (photoGroup != null) photoGroup.alpha = root.alpha;
                yield return null;
            }
            root.alpha = to;
            if (photoGroup != null) photoGroup.alpha = to;
        }
    }
}
