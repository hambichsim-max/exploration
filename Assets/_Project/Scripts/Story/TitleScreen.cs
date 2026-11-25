using BelowTheFlame.Core;
using UnityEngine;
using UnityEngine.UI;

namespace BelowTheFlame.Story
{
    /// <summary>
    /// 타이틀 화면 (프로토타입, 게임 씬 안의 패널).
    /// 배경: 세계관 단면도(지상 / 지하세계 / 첫 불씨) + 로고 + 첫 불씨 깜빡임.
    /// 시작 → 프롤로그(S1, S2, S3) 재생 → Playing. 종료 → Application.Quit.
    /// 에디터에서 바로 테스트하려면 skipInEditor를 켠다.
    /// </summary>
    public class TitleScreen : MonoBehaviour
    {
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private Image firstFlameGlow;         // 단면도 아래 첫 불씨 위 주황 Glow
        [SerializeField] private StorySequence[] prologue;     // S1 세계, S2 재앙, S3 하강
        [SerializeField] private bool skipInEditor = false;

        private int prologueIndex;
        private float baseGlowAlpha = 0.6f;   // 에디터에서 정한 불빛 투명도를 기준으로 깜빡인다

        private void Awake()
        {
            if (firstFlameGlow != null) baseGlowAlpha = firstFlameGlow.color.a;
        }

        private void Start()
        {
            if (StoryPlayer.DisabledForTests) { titlePanel.SetActive(false); return; }
#if UNITY_EDITOR
            if (skipInEditor) { titlePanel.SetActive(false); return; }
#endif
            titlePanel.SetActive(true);
            GameManager.Instance?.SetState(GameState.Title);
        }

        private void Update()
        {
            if (firstFlameGlow == null || !titlePanel.activeSelf) return;
            var c = firstFlameGlow.color;
            c.a = baseGlowAlpha * (0.9f + 0.4f * Mathf.PerlinNoise(Time.unscaledTime * 2.5f, 0.3f));
            firstFlameGlow.color = c;
        }

        // 버튼 OnClick
        public void OnClickStart()
        {
            titlePanel.SetActive(false);
            StoryTrigger.ResetPlayed();   // 새 게임이면 회상 컷을 다시 본다
            prologueIndex = 0;
            PlayNextPrologue();
        }

        public void OnClickQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void PlayNextPrologue()
        {
            if (prologue == null || prologueIndex >= prologue.Length || StoryPlayer.Instance == null)
            {
                GameManager.Instance?.SetState(GameState.Playing);
                return;
            }
            var seq = prologue[prologueIndex++];
            StoryPlayer.Instance.Play(seq, PlayNextPrologue, restorePreviousState: false);
        }
    }
}
