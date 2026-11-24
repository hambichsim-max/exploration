using BelowTheFlame.Core;
using UnityEngine;

namespace BelowTheFlame.World
{
    public enum TrapType { Spike, Pendulum }

    /// <summary>
    /// SYS-05 함정 2종. 피해 1, 피격 무적 1.2초(PlayerHealth), 자동 재작동.
    /// 가시: 감지 → 경고 0.6초 → 상승 → 복귀.
    /// 진자: GameTime 기준 주기 왕복 (일시정지 후에도 리듬 유지).
    /// 틱: World 그룹. 피해 판정은 hitbox(Trigger)에 붙인 TrapHitbox가 호출.
    /// </summary>
    public class TrapController : MonoBehaviour, ITickable, IResettable
    {
        [SerializeField] private TrapType type = TrapType.Spike;

        [Header("가시 발판")]
        [SerializeField] private Transform spikes;
        [SerializeField] private float warnTime = 0.6f;
        [SerializeField] private float raisedTime = 1.0f;   // 초안
        [SerializeField] private float rearmTime = 0.8f;    // 초안: 복귀 후 재작동 대기
        [SerializeField] private float spikeHeight = 0.6f;
        [SerializeField] private GameObject warningVisual;  // 바닥 발광
        [SerializeField] private AudioSource warningSound;  // 기계음

        [Header("진자")]
        [SerializeField] private Transform pivot;
        [SerializeField] private float period = 3f;         // 초안: 왕복 주기
        [SerializeField] private float maxAngle = 60f;
        [SerializeField] private float phaseOffset = 0f;    // 여러 진자 엇갈리게

        private enum SpikePhase { Idle, Warning, Raised, Rearm }
        private SpikePhase phase;
        private float timer;
        private Vector3 spikesDown;

        /// <summary>지금 피해를 주는 상태인가 (가시 상승 중, 진자는 항상).</summary>
        public bool IsDangerous => type == TrapType.Pendulum || phase == SpikePhase.Raised;

        private void Awake()
        {
            if (spikes != null) spikesDown = spikes.localPosition;
            SetSpikePhase(SpikePhase.Idle);
        }

        private void OnEnable() => GameManager.Register(TickGroup.World, this);
        private void OnDisable() => GameManager.Unregister(TickGroup.World, this);

        public void Tick(TickGroup group, float dt)
        {
            if (type == TrapType.Pendulum) { PendulumTick(); return; }

            if (phase == SpikePhase.Idle) return;
            timer -= dt;
            if (timer > 0f) return;
            switch (phase)
            {
                case SpikePhase.Warning: SetSpikePhase(SpikePhase.Raised); break;
                case SpikePhase.Raised: SetSpikePhase(SpikePhase.Rearm); break;
                case SpikePhase.Rearm: SetSpikePhase(SpikePhase.Idle); break;
            }
        }

        private void PendulumTick()
        {
            if (pivot == null) return;
            float t = GameManager.Instance.GameTime + phaseOffset;
            float angle = maxAngle * Mathf.Sin(2f * Mathf.PI * t / period);
            pivot.localRotation = Quaternion.Euler(0f, 0f, angle);
        }

        /// <summary>가시 발판 감지 Trigger (이 오브젝트의 Trigger 콜라이더).</summary>
        private void OnTriggerEnter(Collider other)
        {
            if (type != TrapType.Spike || phase != SpikePhase.Idle) return;
            if (!other.CompareTag("Player")) return;
            if (GameManager.Instance == null || !GameManager.Instance.IsPlaying) return;
            SetSpikePhase(SpikePhase.Warning);
        }

        private void SetSpikePhase(SpikePhase p)
        {
            phase = p;
            timer = p switch
            {
                SpikePhase.Warning => warnTime,
                SpikePhase.Raised => raisedTime,
                SpikePhase.Rearm => rearmTime,
                _ => 0f
            };
            if (warningVisual != null) warningVisual.SetActive(p == SpikePhase.Warning);
            if (p == SpikePhase.Warning && warningSound != null) warningSound.Play();
            if (spikes != null)
                spikes.localPosition = spikesDown + (p == SpikePhase.Raised ? Vector3.up * spikeHeight : Vector3.zero);
        }

        public void ResetState()
        {
            SetSpikePhase(SpikePhase.Idle);
            PendulumTick();
        }
    }
}
