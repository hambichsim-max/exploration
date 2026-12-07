using BelowTheFlame.Core;
using BelowTheFlame.Dialogue;
using UnityEngine;

namespace BelowTheFlame.Visual
{
    /// <summary>
    /// 표현 전용 (로엔): 평소엔 애니메이터 기본 상태(가만히 선 자세)로 두고,
    /// 지정한 대화(waveOn, 예: 클리어 직전 Dlg_S9_Landed)가 화면에 뜨는 순간 손 흔드는 상태로 넘긴다.
    /// waveOn을 비우면 클리어 때 흔든다. 한 번 흔들기 시작하면 계속 흔든다.
    /// </summary>
    public class WaveOnDialogue : MonoBehaviour
    {
        [SerializeField] private Animator animator;
        [Tooltip("이 대화가 뜨면 손을 흔든다. 비우면 클리어 때")]
        [SerializeField] private DialogueData waveOn;
        [SerializeField] private string waveState = "Roen_Waving";
        [SerializeField] private float fade = 0.3f;

        private bool waving;

        private void Awake()
        {
            if (animator == null) animator = GetComponentInChildren<Animator>();
        }

        private void OnEnable() => GameEvents.GameStateChanged += OnState;
        private void OnDisable() => GameEvents.GameStateChanged -= OnState;

        private void Update()
        {
            if (waving || waveOn == null) return;
            var box = DialogueBox.Instance;
            if (box != null && box.IsPlaying && box.Current == waveOn) Wave();
        }

        // 대화를 못 잡았더라도 클리어 때는 흔든다
        private void OnState(GameState s)
        {
            if (s == GameState.Clear) Wave();
        }

        public void Wave()
        {
            if (waving || animator == null) return;
            waving = true;
            animator.speed = 1f;   // 석화로 멈춰 있었더라도 흔든다
            animator.CrossFadeInFixedTime(waveState, fade);
        }
    }
}
